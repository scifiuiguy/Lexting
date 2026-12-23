namespace SpatialGestureText.Streaming
{
    public static class StreamConstants
    {
        public const int Port = 17825;
        public const byte Version = 1;
        public const int MaxPacketBytes = 1200;
        public const int PairingCodeDigits = 6;
        public const int PublicKeyBytes = 32;
        public const int NonceBytes = 12;
        public const int TagBytes = 16;
        public const int IdentityBytes = 8;
        public static readonly byte[] Magic = { (byte)'L', (byte)'X', (byte)'T', (byte)'8' };
        public const string DiscoveryProbe = "LEXTING-DISCOVER";
        public const string QrPrefix = "LXT8|";
    }

    public enum StreamPacketType : byte
    {
        Discover = 1,
        DiscoverReply = 2,
        PairHello = 3,
        PairReply = 4,
        PairConfirm = 5,
        Session = 6,
        Unpair = 7
    }

    public enum StreamEventType : byte
    {
        Text = 1,
        Backspace = 2,
        Delete = 3,
        Enter = 4,
        Left = 5,
        Right = 6,
        Up = 7,
        Down = 8,
        Home = 9,
        End = 10,
        SelectLeft = 11,
        SelectRight = 12,
        SelectUp = 13,
        SelectDown = 14,
        WordLeft = 15,
        WordRight = 16,
        SelectWordLeft = 17,
        SelectWordRight = 18,
        Copy = 19,
        Cut = 20,
        Paste = 21,
        Undo = 22,
        Redo = 23,
        SelectAll = 24,
        Tab = 25,
        Escape = 26
    }
}
