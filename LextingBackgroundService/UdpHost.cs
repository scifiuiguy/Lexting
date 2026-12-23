using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using SpatialGestureText.Streaming;

namespace LextingBackgroundService
{
    sealed class UdpHost : IDisposable
    {
        readonly PcSecretStore _store;
        readonly Action<string> _status;
        readonly UdpClient _udp;
        readonly object _gate = new object();
        string _pairingCode = "";
        DateTime _pairingExpires = DateTime.MinValue;
        byte[] _pendingEphPrivate;
        byte[] _pendingHeadsetStatic;
        byte[] _pendingHeadsetIdentity;
        byte[] _pendingSalt;
        StreamSessionKeys _session;
        ulong _lastSequence;
        int _pairAttempts;
        DateTime _pairWindow = DateTime.UtcNow;
        byte[] _pendingHeadsetEph;
        string _pendingCode = "";
        StreamPacket _pendingReply;

        public string PairingCode => _pairingCode;
        public bool PairingOpen => DateTime.UtcNow < _pairingExpires;

        public UdpHost(PcSecretStore store, Action<string> status)
        {
            _store = store;
            _status = status;
            _udp = new UdpClient(StreamConstants.Port);
            _udp.EnableBroadcast = true;
        }

        public void BeginPairing()
        {
            lock (_gate)
            {
                _pairingCode = StreamCrypto.NewPairingCode();
                _pairingExpires = DateTime.UtcNow.AddMinutes(5);
                _session = null;
                _lastSequence = 0;
                _pendingReply = null;
                _pendingHeadsetEph = null;
                _pendingCode = "";
            }
            _status("Pairing code " + _pairingCode);
        }

        public void StopTyping()
        {
            _store.TypingEnabled = false;
            _store.Save();
            _status("Typing stopped");
        }

        public void StartTyping()
        {
            _store.TypingEnabled = true;
            _store.Save();
            _status("Typing on");
        }

        public void Unpair()
        {
            lock (_gate)
            {
                _session = null;
                _store.Unpair();
            }
            BeginPairing();
            _status("Unpaired");
        }

        public void Pump()
        {
            while (_udp.Available > 0)
            {
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] datagram;
                try
                {
                    datagram = _udp.Receive(ref remote);
                }
                catch (SocketException)
                {
                    return;
                }
                if (datagram == null || datagram.Length == 0 || datagram.Length > StreamConstants.MaxPacketBytes)
                    continue;
                try
                {
                    Handle(datagram, remote);
                }
                catch
                {
                }
            }
        }

        void Handle(byte[] datagram, IPEndPoint remote)
        {
            if (datagram.Length == StreamConstants.DiscoveryProbe.Length
                && Encoding.ASCII.GetString(datagram) == StreamConstants.DiscoveryProbe)
            {
                ReplyDiscovery(remote);
                return;
            }
            if (!StreamPacket.TryDecode(datagram, out var packet))
                return;
            switch (packet.Type)
            {
                case StreamPacketType.Discover:
                    ReplyDiscovery(remote);
                    break;
                case StreamPacketType.PairHello:
                    HandlePairHello(packet.Payload, remote);
                    break;
                case StreamPacketType.PairConfirm:
                    HandlePairConfirm(packet.Payload);
                    break;
                case StreamPacketType.Session:
                    HandleSession(packet.Payload);
                    break;
            }
        }

        void ReplyDiscovery(IPEndPoint remote)
        {
            var reply = new StreamPacket
            {
                Type = StreamPacketType.DiscoverReply,
                Payload = StreamPayload.DiscoverReply(
                    StreamCrypto.IdentityFromPublic(_store.StaticPublic),
                    _store.IsPaired,
                    LocalAddress())
            };
            Send(reply, remote);
        }

        void HandlePairHello(byte[] payload, IPEndPoint remote)
        {
            if (!StreamPayload.TryReadPairHello(payload, out var headsetId, out var headsetStatic, out var headsetEph, out var code))
                return;
            lock (_gate)
            {
                if (DateTime.UtcNow - _pairWindow > TimeSpan.FromMinutes(1))
                {
                    _pairWindow = DateTime.UtcNow;
                    _pairAttempts = 0;
                }
                // A retried hello from the same headset must not burn the attempt budget.
                var retry = _pendingReply != null
                    && _pendingHeadsetEph != null
                    && StreamCrypto.FixedEquals(_pendingHeadsetStatic, headsetStatic)
                    && StreamCrypto.FixedEquals(_pendingHeadsetEph, headsetEph)
                    && _pendingCode == (code ?? "");
                if (!retry)
                {
                    _pairAttempts++;
                    if (_pairAttempts > 8)
                        return;
                }

                string saltText;
                if (_store.IsPaired
                    && StreamCrypto.FixedEquals(headsetStatic, _store.PeerPublic)
                    && string.IsNullOrEmpty(code))
                {
                    saltText = Convert.ToBase64String(_store.PairingSalt ?? ResumeSalt(_store.StaticPublic, headsetStatic));
                }
                else if (PairingOpen && code == _pairingCode)
                {
                    saltText = code;
                }
                else
                {
                    return;
                }

                if (retry)
                {
                    Send(_pendingReply, remote);
                    return;
                }

                StreamCrypto.CreateKeyPair(out _pendingEphPrivate, out var pcEphPublic);
                _pendingHeadsetStatic = headsetStatic;
                _pendingHeadsetIdentity = headsetId;
                _pendingHeadsetEph = headsetEph;
                _pendingCode = code ?? "";
                _pendingSalt = StreamCrypto.Utf8(saltText);
                _session = StreamSessionKeys.Derive(
                    _store.StaticPrivate,
                    _pendingEphPrivate,
                    headsetStatic,
                    headsetEph,
                    saltText,
                    false);
                var mac = _session.PairMac(headsetEph, pcEphPublic, _store.StaticPublic, saltText);
                _pendingReply = new StreamPacket
                {
                    Type = StreamPacketType.PairReply,
                    Payload = StreamPayload.PairReply(
                        StreamCrypto.IdentityFromPublic(_store.StaticPublic),
                        _store.StaticPublic,
                        pcEphPublic,
                        mac)
                };
                Send(_pendingReply, remote);
            }
        }

        void HandlePairConfirm(byte[] payload)
        {
            lock (_gate)
            {
                if (_session == null || _pendingHeadsetStatic == null)
                    return;
                if (!StreamPayload.TryReadSession(payload, out var sender, out var sequence, out var nonce, out var cipher))
                    return;
                if (!StreamCrypto.FixedEquals(sender, _pendingHeadsetIdentity))
                    return;
                byte[] plain;
                try
                {
                    plain = StreamCrypto.AesGcmDecrypt(_session.ReceiveKey, nonce, cipher, sender);
                }
                catch
                {
                    return;
                }
                if (!StreamPayload.TryReadEvent(plain, out var type, out _) || type != StreamEventType.Escape)
                    return;
                if (!_store.IsPaired || !StreamCrypto.FixedEquals(_store.PeerPublic, _pendingHeadsetStatic))
                {
                    _store.PeerPublic = _pendingHeadsetStatic;
                    _store.PeerIdentity = StreamCrypto.IdentityFromPublic(_pendingHeadsetStatic);
                    _store.PairingSalt = ResumeSalt(_store.StaticPublic, _pendingHeadsetStatic);
                    _store.Save();
                }
                _pairingExpires = DateTime.MinValue;
                _lastSequence = sequence;
                _status("Paired");
            }
        }

        void HandleSession(byte[] payload)
        {
            StreamSessionKeys session;
            lock (_gate)
            {
                if (!_store.IsPaired || !_store.TypingEnabled || _session == null)
                    return;
                session = _session;
            }
            if (!StreamPayload.TryReadSession(payload, out var sender, out var sequence, out var nonce, out var cipher))
                return;
            if (_store.PeerIdentity != null && !StreamCrypto.FixedEquals(sender, _store.PeerIdentity))
                return;
            if (sequence <= _lastSequence)
                return;
            byte[] plain;
            try
            {
                plain = StreamCrypto.AesGcmDecrypt(session.ReceiveKey, nonce, cipher, sender);
            }
            catch
            {
                return;
            }
            if (!StreamPayload.TryReadEvent(plain, out var type, out var text))
                return;
            _lastSequence = sequence;
            Apply(type, text);
        }

        static void Apply(StreamEventType type, string text)
        {
            switch (type)
            {
                case StreamEventType.Text: WindowsTyper.TypeText(text); break;
                case StreamEventType.Backspace: WindowsTyper.Backspace(); break;
                case StreamEventType.Delete: WindowsTyper.Delete(); break;
                case StreamEventType.Enter: WindowsTyper.Enter(); break;
                case StreamEventType.Left: WindowsTyper.Left(false, false); break;
                case StreamEventType.Right: WindowsTyper.Right(false, false); break;
                case StreamEventType.Up: WindowsTyper.Up(false); break;
                case StreamEventType.Down: WindowsTyper.Down(false); break;
                case StreamEventType.Home: WindowsTyper.Home(); break;
                case StreamEventType.End: WindowsTyper.End(); break;
                case StreamEventType.SelectLeft: WindowsTyper.Left(true, false); break;
                case StreamEventType.SelectRight: WindowsTyper.Right(true, false); break;
                case StreamEventType.SelectUp: WindowsTyper.Up(true); break;
                case StreamEventType.SelectDown: WindowsTyper.Down(true); break;
                case StreamEventType.WordLeft: WindowsTyper.Left(false, true); break;
                case StreamEventType.WordRight: WindowsTyper.Right(false, true); break;
                case StreamEventType.SelectWordLeft: WindowsTyper.Left(true, true); break;
                case StreamEventType.SelectWordRight: WindowsTyper.Right(true, true); break;
                case StreamEventType.Copy: WindowsTyper.Copy(); break;
                case StreamEventType.Cut: WindowsTyper.Cut(); break;
                case StreamEventType.Paste: WindowsTyper.Paste(); break;
                case StreamEventType.Undo: WindowsTyper.Undo(); break;
                case StreamEventType.Redo: WindowsTyper.Redo(); break;
                case StreamEventType.SelectAll: WindowsTyper.SelectAll(); break;
                case StreamEventType.Tab: WindowsTyper.Tab(); break;
                case StreamEventType.Escape: WindowsTyper.Escape(); break;
            }
        }

        void Send(StreamPacket packet, IPEndPoint remote)
        {
            var bytes = packet.Encode();
            _udp.Send(bytes, bytes.Length, remote);
        }

        public static byte[] ResumeSalt(byte[] pcStaticPublic, byte[] headsetStaticPublic)
        {
            var data = new byte[pcStaticPublic.Length + headsetStaticPublic.Length];
            Buffer.BlockCopy(pcStaticPublic, 0, data, 0, pcStaticPublic.Length);
            Buffer.BlockCopy(headsetStaticPublic, 0, data, pcStaticPublic.Length, headsetStaticPublic.Length);
            var hash = StreamCrypto.Hmac(pcStaticPublic, data);
            var salt = new byte[16];
            Buffer.BlockCopy(hash, 0, salt, 0, 16);
            return salt;
        }

        public static string LocalAddress()
        {
            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    socket.Connect("8.8.8.8", 65530);
                    var end = socket.LocalEndPoint as IPEndPoint;
                    return end != null ? end.Address.ToString() : "127.0.0.1";
                }
            }
            catch
            {
                return "127.0.0.1";
            }
        }

        public void Dispose()
        {
            _udp.Dispose();
        }
    }
}
