using System;
using System.IO;
using System.Text;

namespace SpatialGestureText.Streaming
{
    public sealed class StreamPacket
    {
        public StreamPacketType Type;
        public byte[] Payload = Array.Empty<byte>();

        public byte[] Encode()
        {
            var payload = Payload ?? Array.Empty<byte>();
            var bytes = new byte[8 + payload.Length];
            Buffer.BlockCopy(StreamConstants.Magic, 0, bytes, 0, 4);
            bytes[4] = StreamConstants.Version;
            bytes[5] = (byte)Type;
            bytes[6] = (byte)(payload.Length & 0xff);
            bytes[7] = (byte)((payload.Length >> 8) & 0xff);
            Buffer.BlockCopy(payload, 0, bytes, 8, payload.Length);
            return bytes;
        }

        public static bool TryDecode(byte[] bytes, out StreamPacket packet)
        {
            packet = null;
            if (bytes == null || bytes.Length < 8)
                return false;
            for (var i = 0; i < 4; i++)
            {
                if (bytes[i] != StreamConstants.Magic[i])
                    return false;
            }
            if (bytes[4] != StreamConstants.Version)
                return false;
            var length = bytes[6] | (bytes[7] << 8);
            if (length < 0 || 8 + length != bytes.Length)
                return false;
            var payload = new byte[length];
            Buffer.BlockCopy(bytes, 8, payload, 0, length);
            packet = new StreamPacket
            {
                Type = (StreamPacketType)bytes[5],
                Payload = payload
            };
            return true;
        }
    }

    public static class StreamPayload
    {
        public static byte[] DiscoverReply(byte[] pcIdentity, bool paired, string hostHint)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(pcIdentity ?? new byte[StreamConstants.IdentityBytes]);
                writer.Write(paired);
                writer.Write(hostHint ?? "");
                return stream.ToArray();
            }
        }

        public static bool TryReadDiscoverReply(byte[] payload, out byte[] pcIdentity, out bool paired, out string hostHint)
        {
            pcIdentity = null;
            paired = false;
            hostHint = "";
            try
            {
                using (var stream = new MemoryStream(payload))
                using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
                {
                    pcIdentity = reader.ReadBytes(StreamConstants.IdentityBytes);
                    paired = reader.ReadBoolean();
                    hostHint = reader.ReadString();
                    return pcIdentity.Length == StreamConstants.IdentityBytes;
                }
            }
            catch
            {
                return false;
            }
        }

        public static byte[] PairHello(byte[] headsetIdentity, byte[] headsetStaticPub, byte[] headsetEphPub, string code)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(headsetIdentity);
                writer.Write(headsetStaticPub);
                writer.Write(headsetEphPub);
                writer.Write(code ?? "");
                return stream.ToArray();
            }
        }

        public static bool TryReadPairHello(byte[] payload, out byte[] headsetIdentity, out byte[] headsetStaticPub, out byte[] headsetEphPub, out string code)
        {
            headsetIdentity = null;
            headsetStaticPub = null;
            headsetEphPub = null;
            code = "";
            try
            {
                using (var stream = new MemoryStream(payload))
                using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
                {
                    headsetIdentity = reader.ReadBytes(StreamConstants.IdentityBytes);
                    headsetStaticPub = reader.ReadBytes(StreamConstants.PublicKeyBytes);
                    headsetEphPub = reader.ReadBytes(StreamConstants.PublicKeyBytes);
                    code = reader.ReadString();
                    return headsetIdentity.Length == StreamConstants.IdentityBytes
                        && headsetStaticPub.Length == StreamConstants.PublicKeyBytes
                        && headsetEphPub.Length == StreamConstants.PublicKeyBytes;
                }
            }
            catch
            {
                return false;
            }
        }

        public static byte[] PairReply(byte[] pcIdentity, byte[] pcStaticPub, byte[] pcEphPub, byte[] mac)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(pcIdentity);
                writer.Write(pcStaticPub);
                writer.Write(pcEphPub);
                writer.Write(mac);
                return stream.ToArray();
            }
        }

        public static bool TryReadPairReply(byte[] payload, out byte[] pcIdentity, out byte[] pcStaticPub, out byte[] pcEphPub, out byte[] mac)
        {
            pcIdentity = null;
            pcStaticPub = null;
            pcEphPub = null;
            mac = null;
            try
            {
                using (var stream = new MemoryStream(payload))
                using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
                {
                    pcIdentity = reader.ReadBytes(StreamConstants.IdentityBytes);
                    pcStaticPub = reader.ReadBytes(StreamConstants.PublicKeyBytes);
                    pcEphPub = reader.ReadBytes(StreamConstants.PublicKeyBytes);
                    mac = reader.ReadBytes(32);
                    return pcIdentity.Length == StreamConstants.IdentityBytes
                        && pcStaticPub.Length == StreamConstants.PublicKeyBytes
                        && pcEphPub.Length == StreamConstants.PublicKeyBytes
                        && mac.Length == 32;
                }
            }
            catch
            {
                return false;
            }
        }

        public static byte[] Session(byte[] senderIdentity, ulong sequence, byte[] nonce, byte[] ciphertext)
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream, Encoding.UTF8, true))
            {
                writer.Write(senderIdentity);
                writer.Write(sequence);
                writer.Write(nonce);
                writer.Write(ciphertext.Length);
                writer.Write(ciphertext);
                return stream.ToArray();
            }
        }

        public static bool TryReadSession(byte[] payload, out byte[] senderIdentity, out ulong sequence, out byte[] nonce, out byte[] ciphertext)
        {
            senderIdentity = null;
            sequence = 0;
            nonce = null;
            ciphertext = null;
            try
            {
                using (var stream = new MemoryStream(payload))
                using (var reader = new BinaryReader(stream, Encoding.UTF8, true))
                {
                    senderIdentity = reader.ReadBytes(StreamConstants.IdentityBytes);
                    sequence = reader.ReadUInt64();
                    nonce = reader.ReadBytes(StreamConstants.NonceBytes);
                    var length = reader.ReadInt32();
                    if (length < StreamConstants.TagBytes || length > StreamConstants.MaxPacketBytes)
                        return false;
                    ciphertext = reader.ReadBytes(length);
                    return senderIdentity.Length == StreamConstants.IdentityBytes
                        && nonce.Length == StreamConstants.NonceBytes
                        && ciphertext.Length == length;
                }
            }
            catch
            {
                return false;
            }
        }

        public static byte[] EncodeEvent(StreamEventType type, string text)
        {
            var body = StreamCrypto.Utf8(text);
            var payload = new byte[3 + body.Length];
            payload[0] = (byte)type;
            payload[1] = (byte)(body.Length & 0xff);
            payload[2] = (byte)((body.Length >> 8) & 0xff);
            Buffer.BlockCopy(body, 0, payload, 3, body.Length);
            return payload;
        }

        public static bool TryReadEvent(byte[] payload, out StreamEventType type, out string text)
        {
            type = 0;
            text = "";
            if (payload == null || payload.Length < 3)
                return false;
            type = (StreamEventType)payload[0];
            var length = payload[1] | (payload[2] << 8);
            if (3 + length != payload.Length)
                return false;
            text = Encoding.UTF8.GetString(payload, 3, length);
            return true;
        }

        public static string BuildQr(string host, int port, string code, byte[] pcStaticPub)
        {
            return StreamConstants.QrPrefix + host + "|" + port + "|" + code + "|" + Convert.ToBase64String(pcStaticPub);
        }

        public static bool TryParseQr(string qr, out string host, out int port, out string code, out byte[] pcStaticPub)
        {
            host = "";
            port = 0;
            code = "";
            pcStaticPub = null;
            if (string.IsNullOrEmpty(qr) || !qr.StartsWith(StreamConstants.QrPrefix, StringComparison.Ordinal))
                return false;
            var parts = qr.Split('|');
            if (parts.Length != 5)
                return false;
            host = parts[1];
            if (!int.TryParse(parts[2], out port))
                return false;
            code = parts[3];
            try
            {
                pcStaticPub = Convert.FromBase64String(parts[4]);
            }
            catch
            {
                return false;
            }
            return pcStaticPub.Length == StreamConstants.PublicKeyBytes && code.Length == StreamConstants.PairingCodeDigits;
        }
    }
}
