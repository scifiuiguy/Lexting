using System;
using System.Runtime.InteropServices;

namespace LextingBackgroundService
{
    static class WindowsTyper
    {
        const uint InputKeyboard = 1;
        const uint KeyeventfKeyup = 0x0002;
        const uint KeyeventfUnicode = 0x0004;
        const ushort VkBack = 0x08;
        const ushort VkTab = 0x09;
        const ushort VkReturn = 0x0D;
        const ushort VkShift = 0x10;
        const ushort VkControl = 0x11;
        const ushort VkEscape = 0x1B;
        const ushort VkEnd = 0x23;
        const ushort VkHome = 0x24;
        const ushort VkLeft = 0x25;
        const ushort VkUp = 0x26;
        const ushort VkRight = 0x27;
        const ushort VkDown = 0x28;
        const ushort VkDelete = 0x2E;
        static readonly int InputSize = Marshal.SizeOf<Input>();

        public static void TypeText(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            foreach (var ch in text)
            {
                if (ch == '\n')
                {
                    Tap(VkReturn, false, false);
                    continue;
                }
                SendUnicode(ch, false);
                SendUnicode(ch, true);
            }
        }

        public static void Tap(ushort vk, bool shift, bool ctrl)
        {
            if (ctrl)
                Key(VkControl, false);
            if (shift)
                Key(VkShift, false);
            Key(vk, false);
            Key(vk, true);
            if (shift)
                Key(VkShift, true);
            if (ctrl)
                Key(VkControl, true);
        }

        public static void Backspace() => Tap(VkBack, false, false);
        public static void Delete() => Tap(VkDelete, false, false);
        public static void Enter() => Tap(VkReturn, false, false);
        public static void Left(bool shift, bool ctrl) => Tap(VkLeft, shift, ctrl);
        public static void Right(bool shift, bool ctrl) => Tap(VkRight, shift, ctrl);
        public static void Up(bool shift) => Tap(VkUp, shift, false);
        public static void Down(bool shift) => Tap(VkDown, shift, false);
        public static void Home() => Tap(VkHome, false, false);
        public static void End() => Tap(VkEnd, false, false);
        public static void Copy() => Tap((ushort)'C', false, true);
        public static void Cut() => Tap((ushort)'X', false, true);
        public static void Paste() => Tap((ushort)'V', false, true);
        public static void Undo() => Tap((ushort)'Z', false, true);
        public static void Redo() => Tap((ushort)'Y', false, true);
        public static void SelectAll() => Tap((ushort)'A', false, true);
        public static void Tab() => Tap(VkTab, false, false);
        public static void Escape() => Tap(VkEscape, false, false);

        static void SendUnicode(char ch, bool up)
        {
            Send(new Input
            {
                type = InputKeyboard,
                U = new InputUnion
                {
                    ki = new KeyboardInput
                    {
                        wVk = 0,
                        wScan = ch,
                        dwFlags = KeyeventfUnicode | (up ? KeyeventfKeyup : 0)
                    }
                }
            });
        }

        static void Key(ushort vk, bool up)
        {
            Send(new Input
            {
                type = InputKeyboard,
                U = new InputUnion
                {
                    ki = new KeyboardInput
                    {
                        wVk = vk,
                        dwFlags = up ? KeyeventfKeyup : 0
                    }
                }
            });
        }

        static void Send(Input input)
        {
            // x64 SendInput expects a 40-byte INPUT. A union that only held KEYBDINPUT
            // measured 32 bytes, so every keystroke was rejected and Notepad stayed empty.
            if (SendInput(1, new[] { input }, InputSize) == 0)
                System.Diagnostics.Debug.WriteLine("Lexting SendInput failed: " + Marshal.GetLastWin32Error());
        }

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint nInputs, Input[] pInputs, int cbSize);

        [StructLayout(LayoutKind.Sequential)]
        struct Input
        {
            public uint type;
            public InputUnion U;
        }

        [StructLayout(LayoutKind.Explicit)]
        struct InputUnion
        {
            [FieldOffset(0)] public MouseInput mi;
            [FieldOffset(0)] public KeyboardInput ki;
            [FieldOffset(0)] public HardwareInput hi;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MouseInput
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct KeyboardInput
        {
            public ushort wVk;
            public ushort wScan;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct HardwareInput
        {
            public uint uMsg;
            public ushort wParamL;
            public ushort wParamH;
        }
    }
}
