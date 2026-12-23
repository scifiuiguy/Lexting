using System;
using System.IO;
using System.Security.Cryptography;
using SpatialGestureText.Streaming;

namespace LextingBackgroundService
{
    sealed class PcSecretStore
    {
        readonly string _path;

        public byte[] StaticPrivate;
        public byte[] StaticPublic;
        public byte[] PeerIdentity;
        public byte[] PeerPublic;
        public byte[] PairingSalt;
        public bool TypingEnabled = true;

        public bool IsPaired => PeerPublic != null && PeerPublic.Length == StreamConstants.PublicKeyBytes;

        public PcSecretStore()
        {
            var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Lexting");
            Directory.CreateDirectory(dir);
            _path = Path.Combine(dir, "stream.dpapi");
        }

        public void LoadOrCreate()
        {
            if (File.Exists(_path))
            {
                try
                {
                    var protectedBytes = File.ReadAllBytes(_path);
                    var plain = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
                    Read(plain);
                    RepairPublicKey();
                    return;
                }
                catch
                {
                }
            }
            StreamCrypto.CreateKeyPair(out StaticPrivate, out StaticPublic);
            PeerIdentity = null;
            PeerPublic = null;
            PairingSalt = null;
            Save();
        }

        public void Save()
        {
            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(StaticPrivate);
                writer.Write(StaticPublic);
                writer.Write(IsPaired);
                if (IsPaired)
                {
                    writer.Write(PeerIdentity);
                    writer.Write(PeerPublic);
                    writer.Write(PairingSalt ?? new byte[16]);
                }
                writer.Write(TypingEnabled);
                var plain = stream.ToArray();
                var protectedBytes = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser);
                File.WriteAllBytes(_path, protectedBytes);
            }
        }

        void RepairPublicKey()
        {
            // Builds before the little-endian X25519 fix stored a public key that did not match the private key.
            var repaired = StreamCrypto.PublicFromPrivate(StaticPrivate);
            if (StaticPublic != null && StreamCrypto.FixedEquals(StaticPublic, repaired))
                return;
            StaticPublic = repaired;
            Unpair();
        }

        public void Unpair()
        {
            PeerIdentity = null;
            PeerPublic = null;
            PairingSalt = null;
            Save();
        }

        void Read(byte[] plain)
        {
            using (var stream = new MemoryStream(plain))
            using (var reader = new BinaryReader(stream))
            {
                StaticPrivate = reader.ReadBytes(32);
                StaticPublic = reader.ReadBytes(32);
                var paired = reader.ReadBoolean();
                if (paired)
                {
                    PeerIdentity = reader.ReadBytes(StreamConstants.IdentityBytes);
                    PeerPublic = reader.ReadBytes(StreamConstants.PublicKeyBytes);
                    PairingSalt = reader.ReadBytes(16);
                }
                TypingEnabled = reader.ReadBoolean();
            }
        }
    }
}
