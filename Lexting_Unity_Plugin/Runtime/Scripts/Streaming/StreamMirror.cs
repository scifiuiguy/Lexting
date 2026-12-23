using System;

namespace SpatialGestureText.Streaming
{
    /// <summary>
    /// Streaming is write-only. The PC document can be a huge Word file, so this
    /// emits keystrokes from local edit deltas and never Select-Alls the remote body.
    /// </summary>
    public sealed class StreamMirror
    {
        readonly StreamClient _client;
        string _text = "";
        string _committed = "";
        int _caret;
        int _anchor;

        public StreamMirror(StreamClient client)
        {
            _client = client;
        }

        public void Adopt(string text, int caret, int anchor)
        {
            _text = text ?? "";
            // An empty adopt is a snapshot reset. Keep the already-sent prefix so the next
            // Push cannot replay that prefix into a newly focused PC field.
            if (_text.Length > 0)
                _committed = _text;
            _caret = caret;
            _anchor = anchor;
        }

        public void Push(string text, int caret, int anchor)
        {
            text = text ?? "";
            caret = Clamp(caret, text.Length);
            anchor = Clamp(anchor, text.Length);
            // 200 typed the Notepad sentence into X. The headset buffer still held that
            // sentence, and an empty mirror snapshot sent the whole buffer into the newly
            // focused field. Recover the already-sent prefix, then diff. A StartsWith-only
            // guard treated a back-word as brand-new text and typed the deleted span back.
            if (_text.Length == 0 && _committed.Length > 0)
            {
                _text = _committed;
                _caret = Clamp(_caret, _text.Length);
                _anchor = Clamp(_anchor, _text.Length);
            }
            if (text != _text)
                EmitTextDelta(_text, text);
            MoveCaret(caret, anchor);
            _text = text;
            _committed = text;
        }

        public void SendHotkey(StreamEventType type)
        {
            _client.SendEvent(type);
        }

        void EmitTextDelta(string oldText, string newText)
        {
            var prefix = 0;
            var oldLen = oldText.Length;
            var newLen = newText.Length;
            while (prefix < oldLen && prefix < newLen && oldText[prefix] == newText[prefix])
                prefix++;
            var oldEnd = oldLen;
            var newEnd = newLen;
            while (oldEnd > prefix && newEnd > prefix && oldText[oldEnd - 1] == newText[newEnd - 1])
            {
                oldEnd--;
                newEnd--;
            }

            var remove = oldEnd - prefix;
            var added = newText.Substring(prefix, newEnd - prefix);
            // 198 treated any non-append edit as Select All + retype. A drifted caret then
            // rewrote the Notepad body, which produced the jq tail and the later overwrite.
            MoveCaret(prefix + remove, prefix + remove);
            for (var i = 0; i < remove; i++)
                _client.SendEvent(StreamEventType.Backspace);
            if (added.Length > 0)
                _client.SendEvent(StreamEventType.Text, added);
            _caret = prefix + added.Length;
            _anchor = _caret;
        }

        void MoveCaret(int caret, int anchor)
        {
            if (caret == _caret && anchor == _anchor)
                return;

            if (anchor == caret)
            {
                Step(_caret, caret, false);
            }
            else
            {
                if (_anchor != _caret)
                    Step(_caret, _anchor, false);
                Step(_anchor, anchor, false);
                Step(anchor, caret, true);
            }
            _caret = caret;
            _anchor = anchor;
        }

        void Step(int from, int to, bool selecting)
        {
            var delta = to - from;
            var key = delta < 0
                ? (selecting ? StreamEventType.SelectLeft : StreamEventType.Left)
                : (selecting ? StreamEventType.SelectRight : StreamEventType.Right);
            var count = Math.Abs(delta);
            for (var i = 0; i < count; i++)
                _client.SendEvent(key);
        }

        static int Clamp(int value, int length)
        {
            if (value < 0)
                return 0;
            if (value > length)
                return length;
            return value;
        }
    }
}
