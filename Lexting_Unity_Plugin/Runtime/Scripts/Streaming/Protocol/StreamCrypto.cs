using System;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace SpatialGestureText.Streaming
{
    public static class StreamCrypto
    {
        static readonly BigInteger P = BigInteger.Pow(2, 255) - 19;
        static readonly BigInteger A24 = 121665;

        public static byte[] RandomBytes(int count)
        {
            var bytes = new byte[count];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(bytes);
            return bytes;
        }

        public static void CreateKeyPair(out byte[] privateKey, out byte[] publicKey)
        {
            privateKey = RandomBytes(32);
            Clamp(privateKey);
            publicKey = PublicFromPrivate(privateKey);
        }

        public static byte[] PublicFromPrivate(byte[] privateKey)
        {
            if (privateKey == null || privateKey.Length != 32)
                throw new ArgumentException("privateKey");
            return X25519(privateKey, BasePoint());
        }

        public static byte[] SharedSecret(byte[] privateKey, byte[] peerPublic)
        {
            if (privateKey == null || privateKey.Length != 32)
                throw new ArgumentException("privateKey");
            if (peerPublic == null || peerPublic.Length != 32)
                throw new ArgumentException("peerPublic");
            var secret = X25519(privateKey, peerPublic);
            var nonzero = 0;
            for (var i = 0; i < secret.Length; i++)
                nonzero |= secret[i];
            if (nonzero == 0)
                throw new CryptographicException("X25519 shared secret is zero.");
            return secret;
        }

        public static byte[] Hkdf(byte[] ikm, byte[] salt, byte[] info, int length)
        {
            if (salt == null || salt.Length == 0)
                salt = new byte[32];
            byte[] prk;
            using (var extract = new HMACSHA256(salt))
                prk = extract.ComputeHash(ikm);
            var output = new byte[length];
            var previous = Array.Empty<byte>();
            var offset = 0;
            byte counter = 1;
            while (offset < length)
            {
                using (var expand = new HMACSHA256(prk))
                {
                    var block = new byte[previous.Length + info.Length + 1];
                    Buffer.BlockCopy(previous, 0, block, 0, previous.Length);
                    Buffer.BlockCopy(info, 0, block, previous.Length, info.Length);
                    block[block.Length - 1] = counter;
                    previous = expand.ComputeHash(block);
                }
                var take = Math.Min(previous.Length, length - offset);
                Buffer.BlockCopy(previous, 0, output, offset, take);
                offset += take;
                counter++;
            }
            return output;
        }

        public static byte[] Hmac(byte[] key, byte[] data)
        {
            using (var hmac = new HMACSHA256(key))
                return hmac.ComputeHash(data);
        }

        public static bool FixedEquals(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length)
                return false;
            var diff = 0;
            for (var i = 0; i < a.Length; i++)
                diff |= a[i] ^ b[i];
            return diff == 0;
        }

        public static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text ?? "");

        public static string NewPairingCode()
        {
            var bytes = RandomBytes(4);
            var value = BitConverter.ToUInt32(bytes, 0) % 1000000u;
            return value.ToString("D6");
        }

        public static byte[] IdentityFromPublic(byte[] publicKey)
        {
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(publicKey);
                var id = new byte[StreamConstants.IdentityBytes];
                Buffer.BlockCopy(hash, 0, id, 0, id.Length);
                return id;
            }
        }

        public static byte[] AesGcmEncrypt(byte[] key, byte[] nonce, byte[] plaintext, byte[] aad)
        {
            var ciphertext = new byte[plaintext.Length];
            var tag = Gcm(key, nonce, plaintext, aad, ciphertext, true);
            var output = new byte[ciphertext.Length + tag.Length];
            Buffer.BlockCopy(ciphertext, 0, output, 0, ciphertext.Length);
            Buffer.BlockCopy(tag, 0, output, ciphertext.Length, tag.Length);
            return output;
        }

        public static byte[] AesGcmDecrypt(byte[] key, byte[] nonce, byte[] ciphertextAndTag, byte[] aad)
        {
            if (ciphertextAndTag == null || ciphertextAndTag.Length < StreamConstants.TagBytes)
                throw new CryptographicException("truncated");
            var cipherLen = ciphertextAndTag.Length - StreamConstants.TagBytes;
            var ciphertext = new byte[cipherLen];
            var tag = new byte[StreamConstants.TagBytes];
            Buffer.BlockCopy(ciphertextAndTag, 0, ciphertext, 0, cipherLen);
            Buffer.BlockCopy(ciphertextAndTag, cipherLen, tag, 0, tag.Length);
            var plaintext = new byte[cipherLen];
            var expected = Gcm(key, nonce, ciphertext, aad, plaintext, false);
            if (!FixedEquals(expected, tag))
                throw new CryptographicException("tag");
            return plaintext;
        }

        static byte[] Gcm(byte[] key, byte[] nonce, byte[] input, byte[] aad, byte[] output, bool encrypt)
        {
            if (key == null || key.Length != 32)
                throw new ArgumentException("key");
            if (nonce == null || nonce.Length != 12)
                throw new ArgumentException("nonce");
            aad = aad ?? Array.Empty<byte>();
            var h = AesBlock(key, new byte[16]);
            var j0 = new byte[16];
            Buffer.BlockCopy(nonce, 0, j0, 0, 12);
            j0[15] = 1;
            var counter = (byte[])j0.Clone();
            for (var offset = 0; offset < input.Length; offset += 16)
            {
                Increment(counter);
                var stream = AesBlock(key, counter);
                var n = Math.Min(16, input.Length - offset);
                for (var i = 0; i < n; i++)
                    output[offset + i] = (byte)(input[offset + i] ^ stream[i]);
            }
            var cipherForTag = encrypt ? output : input;
            var s = GHash(h, aad, cipherForTag);
            var tagMask = AesBlock(key, j0);
            var tag = new byte[16];
            for (var i = 0; i < 16; i++)
                tag[i] = (byte)(s[i] ^ tagMask[i]);
            return tag;
        }

        static byte[] GHash(byte[] h, byte[] aad, byte[] cipher)
        {
            var y = new byte[16];
            Absorb(y, h, aad);
            Absorb(y, h, cipher);
            var lengths = new byte[16];
            WriteUInt64(lengths, 0, (ulong)aad.Length * 8);
            WriteUInt64(lengths, 8, (ulong)cipher.Length * 8);
            Xor(y, lengths);
            return Mul(y, h);
        }

        static void Absorb(byte[] y, byte[] h, byte[] data)
        {
            for (var offset = 0; offset < data.Length; offset += 16)
            {
                var block = new byte[16];
                var n = Math.Min(16, data.Length - offset);
                Buffer.BlockCopy(data, offset, block, 0, n);
                Xor(y, block);
                var next = Mul(y, h);
                Buffer.BlockCopy(next, 0, y, 0, 16);
            }
        }

        static byte[] Mul(byte[] x, byte[] y)
        {
            var z = new byte[16];
            var v = (byte[])y.Clone();
            for (var i = 0; i < 128; i++)
            {
                if (((x[i / 8] >> (7 - (i % 8))) & 1) != 0)
                    Xor(z, v);
                var lsb = (v[15] & 1) != 0;
                ShiftRight(v);
                if (lsb)
                    v[0] ^= 0xe1;
            }
            return z;
        }

        static void ShiftRight(byte[] block)
        {
            var carry = 0;
            for (var i = 0; i < 16; i++)
            {
                var next = block[i] & 1;
                block[i] = (byte)((block[i] >> 1) | (carry << 7));
                carry = next;
            }
        }

        static void Increment(byte[] counter)
        {
            for (var i = 15; i >= 12; i--)
            {
                counter[i]++;
                if (counter[i] != 0)
                    break;
            }
        }

        static byte[] AesBlock(byte[] key, byte[] block)
        {
            using (var aes = Aes.Create())
            {
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.None;
                aes.Key = key;
                using (var encryptor = aes.CreateEncryptor())
                    return encryptor.TransformFinalBlock(block, 0, 16);
            }
        }

        static void Xor(byte[] target, byte[] other)
        {
            for (var i = 0; i < 16; i++)
                target[i] ^= other[i];
        }

        static void WriteUInt64(byte[] buffer, int offset, ulong value)
        {
            for (var i = 7; i >= 0; i--)
            {
                buffer[offset + i] = (byte)(value & 0xff);
                value >>= 8;
            }
        }

        static byte[] BasePoint()
        {
            var point = new byte[32];
            point[0] = 9;
            return point;
        }

        static void Clamp(byte[] key)
        {
            key[0] &= 248;
            key[31] &= 127;
            key[31] |= 64;
        }

        static byte[] X25519(byte[] scalar, byte[] uBytes)
        {
            var k = (byte[])scalar.Clone();
            Clamp(k);
            var x1 = DecodeU(uBytes);
            var x2 = BigInteger.One;
            var z2 = BigInteger.Zero;
            var x3 = x1;
            var z3 = BigInteger.One;
            var swap = 0;
            for (var t = 254; t >= 0; t--)
            {
                var kt = (k[t / 8] >> (t % 8)) & 1;
                swap ^= kt;
                Cswap(swap, ref x2, ref x3);
                Cswap(swap, ref z2, ref z3);
                swap = kt;

                var a = Mod(x2 + z2);
                var aa = Mod(a * a);
                var b = Mod(x2 - z2);
                var bb = Mod(b * b);
                var e = Mod(aa - bb);
                var c = Mod(x3 + z3);
                var d = Mod(x3 - z3);
                var da = Mod(d * a);
                var cb = Mod(c * b);
                x3 = Mod((da + cb) * (da + cb));
                z3 = Mod(x1 * Mod((da - cb) * (da - cb)));
                x2 = Mod(aa * bb);
                z2 = Mod(e * Mod(aa + A24 * e));
            }
            Cswap(swap, ref x2, ref x3);
            Cswap(swap, ref z2, ref z3);
            var result = Mod(x2 * BigInteger.ModPow(z2, P - 2, P));
            return EncodeU(result);
        }

        static void Cswap(int swap, ref BigInteger a, ref BigInteger b)
        {
            if (swap == 0)
                return;
            var tmp = a;
            a = b;
            b = tmp;
        }

        static BigInteger DecodeU(byte[] bytes)
        {
            var copy = (byte[])bytes.Clone();
            copy[31] &= 127;
            // RFC 7748 u-coordinates are little-endian. The third argument is isBigEndian.
            return Mod(new BigInteger(copy, true, false));
        }

        static byte[] EncodeU(BigInteger value)
        {
            value = Mod(value);
            var raw = value.ToByteArray(true, false);
            var output = new byte[32];
            Buffer.BlockCopy(raw, 0, output, 0, Math.Min(32, raw.Length));
            return output;
        }

        static BigInteger Mod(BigInteger value)
        {
            value %= P;
            if (value < 0)
                value += P;
            return value;
        }
    }
}
