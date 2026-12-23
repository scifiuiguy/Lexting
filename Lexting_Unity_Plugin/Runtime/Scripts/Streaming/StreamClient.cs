using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using UnityEngine;

namespace SpatialGestureText.Streaming
{
    public sealed class StreamClient : IDisposable
    {
        readonly StreamSecretStore _store;
        readonly UdpClient _udp;
        IPEndPoint _pc;
        StreamSessionKeys _session;
        byte[] _ephPrivate;
        byte[] _ephPublic;
        byte[] _pcEphPublic;
        string _saltText = "";
        ulong _sequence;
        public string Status { get; private set; } = "Idle";
        public bool SessionReady => _session != null && _store.IsPaired;

        public StreamClient(StreamSecretStore store)
        {
            _store = store;
            _udp = new UdpClient(0);
            _udp.EnableBroadcast = true;
            _udp.Client.ReceiveTimeout = 1;
            _udp.Client.Blocking = false;
        }

        public bool TryDiscover(out string host)
        {
            host = "";
            var probe = Encoding.ASCII.GetBytes(StreamConstants.DiscoveryProbe);
            var sent = 0;
            foreach (var target in DiscoveryTargets())
            {
                try
                {
                    _udp.Send(probe, probe.Length, target);
                    sent++;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("Lexting stream discovery send " + target.Address + ": " + ex.Message);
                }
            }
            if (sent == 0)
            {
                Status = "Discovery failed";
                Debug.LogWarning("Lexting stream discovery: no broadcast target accepted the probe");
                return false;
            }
            // Quest Wi-Fi often drops 255.255.255.255. Subnet broadcast plus a short wait
            // is what actually finds the PC, so the pairing screen can ask for the 6-digit code.
            var until = DateTime.UtcNow.AddMilliseconds(700);
            while (DateTime.UtcNow < until)
            {
                if (TryReceive(out var packet, out var remote) && packet.Type == StreamPacketType.DiscoverReply)
                {
                    _pc = new IPEndPoint(remote.Address, StreamConstants.Port);
                    host = remote.Address.ToString();
                    Status = "Found " + host;
                    Debug.Log("Lexting stream discovery found " + host);
                    return true;
                }
            }
            if (!string.IsNullOrEmpty(_store.LastHost))
                return TryUseHost(_store.LastHost, out host);
            Status = "No PC found";
            Debug.Log("Lexting stream discovery missed the PC");
            return false;
        }

        static List<IPEndPoint> DiscoveryTargets()
        {
            var targets = new List<IPEndPoint>();
            var seen = new HashSet<string>();
            try
            {
                foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up)
                        continue;
                    foreach (var addr in nic.GetIPProperties().UnicastAddresses)
                    {
                        if (addr.Address.AddressFamily != AddressFamily.InterNetwork)
                            continue;
                        if (IPAddress.IsLoopback(addr.Address))
                            continue;
                        var broadcast = BroadcastAddress(addr.Address, addr.IPv4Mask)
                            ?? Prefix24Broadcast(addr.Address);
                        if (broadcast == null)
                            continue;
                        var key = broadcast.ToString();
                        if (!seen.Add(key))
                            continue;
                        targets.Add(new IPEndPoint(broadcast, StreamConstants.Port));
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Lexting stream discovery interfaces: " + ex.Message);
            }
            if (seen.Add(IPAddress.Broadcast.ToString()))
                targets.Add(new IPEndPoint(IPAddress.Broadcast, StreamConstants.Port));
            return targets;
        }

        static IPAddress BroadcastAddress(IPAddress address, IPAddress mask)
        {
            if (address == null || mask == null)
                return null;
            var ip = address.GetAddressBytes();
            var bits = mask.GetAddressBytes();
            if (ip.Length != 4 || bits.Length != 4)
                return null;
            // /32 links such as Tailscale have no LAN broadcast.
            if (bits[0] == 255 && bits[1] == 255 && bits[2] == 255 && bits[3] == 255)
                return null;
            var broadcast = new byte[4];
            for (var i = 0; i < 4; i++)
                broadcast[i] = (byte)(ip[i] | ~bits[i]);
            return new IPAddress(broadcast);
        }

        static IPAddress Prefix24Broadcast(IPAddress address)
        {
            var ip = address.GetAddressBytes();
            if (ip.Length != 4)
                return null;
            return new IPAddress(new byte[] { ip[0], ip[1], ip[2], 255 });
        }

        public bool TryUseHost(string host, out string resolved)
        {
            resolved = host;
            if (!IPAddress.TryParse(host, out var address))
            {
                Status = "Bad IP";
                return false;
            }
            _pc = new IPEndPoint(address, StreamConstants.Port);
            Status = "Using " + host;
            return true;
        }

        public bool BeginHandshake(string code)
        {
            if (_pc == null)
                return false;
            StreamCrypto.CreateKeyPair(out _ephPrivate, out _ephPublic);
            _saltText = string.IsNullOrEmpty(code) && _store.IsPaired
                ? Convert.ToBase64String(ResumeSalt(_store.PeerPublic, _store.StaticPublic))
                : (code ?? "");
            var hello = new StreamPacket
            {
                Type = StreamPacketType.PairHello,
                Payload = StreamPayload.PairHello(
                    StreamCrypto.IdentityFromPublic(_store.StaticPublic),
                    _store.StaticPublic,
                    _ephPublic,
                    string.IsNullOrEmpty(code) && _store.IsPaired ? "" : code)
            };
            var helloBytes = hello.Encode();
            for (var attempt = 0; attempt < 3; attempt++)
            {
                _udp.Send(helloBytes, helloBytes.Length, _pc);
                var until = DateTime.UtcNow.AddSeconds(1);
                while (DateTime.UtcNow < until)
                {
                    if (!TryReceive(out var packet, out _) || packet.Type != StreamPacketType.PairReply)
                        continue;
                    if (!StreamPayload.TryReadPairReply(packet.Payload, out _, out var pcStatic, out var pcEph, out var mac))
                        continue;
                    if (_store.IsPaired && !StreamCrypto.FixedEquals(pcStatic, _store.PeerPublic))
                        continue;
                    _pcEphPublic = pcEph;
                    _session = StreamSessionKeys.Derive(
                        _store.StaticPrivate,
                        _ephPrivate,
                        pcStatic,
                        pcEph,
                        _saltText,
                        true);
                    var expected = _session.PairMac(_ephPublic, pcEph, pcStatic, _saltText);
                    if (!StreamCrypto.FixedEquals(expected, mac))
                    {
                        _session = null;
                        Status = "Pairing check failed";
                        return false;
                    }
                    _store.PeerPublic = pcStatic;
                    _store.PeerIdentity = StreamCrypto.IdentityFromPublic(pcStatic);
                    _store.LastHost = _pc.Address.ToString();
                    _store.Save();
                    SendConfirm();
                    SendConfirm();
                    SendConfirm();
                    Status = "Paired";
                    return true;
                }
            }
            Status = "Pairing timed out";
            return false;
        }

        public void SendEvent(StreamEventType type, string text = "")
        {
            if (_session == null || _pc == null)
                return;
            _sequence++;
            var plain = StreamPayload.EncodeEvent(type, text);
            var nonce = StreamCrypto.RandomBytes(StreamConstants.NonceBytes);
            var identity = StreamCrypto.IdentityFromPublic(_store.StaticPublic);
            var cipher = StreamCrypto.AesGcmEncrypt(_session.SendKey, nonce, plain, identity);
            Send(new StreamPacket
            {
                Type = StreamPacketType.Session,
                Payload = StreamPayload.Session(identity, _sequence, nonce, cipher)
            });
        }

        void SendConfirm()
        {
            _sequence++;
            var plain = StreamPayload.EncodeEvent(StreamEventType.Escape, "");
            var nonce = StreamCrypto.RandomBytes(StreamConstants.NonceBytes);
            var identity = StreamCrypto.IdentityFromPublic(_store.StaticPublic);
            var cipher = StreamCrypto.AesGcmEncrypt(_session.SendKey, nonce, plain, identity);
            Send(new StreamPacket
            {
                Type = StreamPacketType.PairConfirm,
                Payload = StreamPayload.Session(identity, _sequence, nonce, cipher)
            });
        }

        static byte[] ResumeSalt(byte[] peerPublic, byte[] localPublic)
        {
            var data = new byte[peerPublic.Length + localPublic.Length];
            Buffer.BlockCopy(peerPublic, 0, data, 0, peerPublic.Length);
            Buffer.BlockCopy(localPublic, 0, data, peerPublic.Length, localPublic.Length);
            var hash = StreamCrypto.Hmac(peerPublic, data);
            var salt = new byte[16];
            Buffer.BlockCopy(hash, 0, salt, 0, 16);
            return salt;
        }

        bool TryReceive(out StreamPacket packet, out IPEndPoint remote)
        {
            packet = null;
            remote = null;
            try
            {
                if (_udp.Available <= 0)
                    return false;
                remote = new IPEndPoint(IPAddress.Any, 0);
                var bytes = _udp.Receive(ref remote);
                return StreamPacket.TryDecode(bytes, out packet);
            }
            catch
            {
                return false;
            }
        }

        void Send(StreamPacket packet)
        {
            var bytes = packet.Encode();
            _udp.Send(bytes, bytes.Length, _pc);
        }

        public void Dispose()
        {
            _udp.Dispose();
        }
    }
}
