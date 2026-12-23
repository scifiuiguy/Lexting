using System;
using System.IO;
using UnityEngine;

namespace SpatialGestureText.Streaming
{
    public sealed class StreamSecretStore
    {
        readonly string _path;

        public byte[] StaticPrivate;
        public byte[] StaticPublic;
        public byte[] PeerPublic;
        public byte[] PeerIdentity;
        public string LastHost = "";

        public bool IsPaired => PeerPublic != null && PeerPublic.Length == StreamConstants.PublicKeyBytes;

        public StreamSecretStore()
        {
            _path = Path.Combine(Application.persistentDataPath, "lexting_stream.bin");
        }

        public void LoadOrCreate()
        {
            if (File.Exists(_path))
            {
                try
                {
                    Read(File.ReadAllBytes(_path));
                    RepairPublicKey();
                    return;
                }
                catch
                {
                }
            }
            StreamCrypto.CreateKeyPair(out StaticPrivate, out StaticPublic);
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
                }
                writer.Write(LastHost ?? "");
                File.WriteAllBytes(_path, stream.ToArray());
            }
        }

        void RepairPublicKey()
        {
            // Builds before the little-endian X25519 fix stored a public key that did not match the private key.
            var repaired = StreamCrypto.PublicFromPrivate(StaticPrivate);
            if (StaticPublic != null && StreamCrypto.FixedEquals(StaticPublic, repaired))
                return;
            StaticPublic = repaired;
            PeerPublic = null;
            PeerIdentity = null;
            Save();
        }

        public void Unpair()
        {
            PeerPublic = null;
            PeerIdentity = null;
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
                }
                LastHost = reader.ReadString();
            }
        }
    }
}
