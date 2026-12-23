using System;

namespace SpatialGestureText.Streaming
{
    public sealed class StreamSessionKeys
    {
        public byte[] SendKey;
        public byte[] ReceiveKey;
        public byte[] PairMacKey;

        public static StreamSessionKeys Derive(
            byte[] localStaticPrivate,
            byte[] localEphPrivate,
            byte[] peerStaticPublic,
            byte[] peerEphPublic,
            string pairingCode,
            bool localIsHeadset)
        {
            var eph = StreamCrypto.SharedSecret(localEphPrivate, peerEphPublic);
            var stat = StreamCrypto.SharedSecret(localStaticPrivate, peerStaticPublic);
            var ikm = new byte[eph.Length + stat.Length];
            Buffer.BlockCopy(eph, 0, ikm, 0, eph.Length);
            Buffer.BlockCopy(stat, 0, ikm, eph.Length, stat.Length);
            var salt = StreamCrypto.Utf8(pairingCode ?? "");
            var headsetToPc = StreamCrypto.Hkdf(ikm, salt, StreamCrypto.Utf8("lexting-h2p"), 32);
            var pcToHeadset = StreamCrypto.Hkdf(ikm, salt, StreamCrypto.Utf8("lexting-p2h"), 32);
            return new StreamSessionKeys
            {
                SendKey = localIsHeadset ? headsetToPc : pcToHeadset,
                ReceiveKey = localIsHeadset ? pcToHeadset : headsetToPc,
                PairMacKey = StreamCrypto.Hkdf(ikm, salt, StreamCrypto.Utf8("lexting-pair-mac"), 32)
            };
        }

        public byte[] PairMac(byte[] headsetEph, byte[] pcEph, byte[] pcStatic, string code)
        {
            var codeBytes = StreamCrypto.Utf8(code);
            var data = new byte[headsetEph.Length + pcEph.Length + pcStatic.Length + codeBytes.Length];
            var offset = 0;
            Buffer.BlockCopy(headsetEph, 0, data, offset, headsetEph.Length);
            offset += headsetEph.Length;
            Buffer.BlockCopy(pcEph, 0, data, offset, pcEph.Length);
            offset += pcEph.Length;
            Buffer.BlockCopy(pcStatic, 0, data, offset, pcStatic.Length);
            offset += pcStatic.Length;
            Buffer.BlockCopy(codeBytes, 0, data, offset, codeBytes.Length);
            return StreamCrypto.Hmac(PairMacKey, data);
        }
    }
}
