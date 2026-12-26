using System.Collections;
using SpatialGestureText.LetterCube;
using SpatialGestureText.Tutorial;
using SpatialGestureText.Zones;
using UnityEngine;

namespace SpatialGestureText.Streaming
{
    public sealed class StreamRuntime : MonoBehaviour
    {
        public static StreamRuntime Instance { get; private set; }
        public static bool CanSend => Instance != null && Instance._ready;
        public static bool IsPairing => Instance != null && Instance._pairing;

        StreamSecretStore _store;
        StreamClient _client;
        StreamMirror _mirror;
        StreamPairingScreen _screen;
        LextingOutputManager _printer;
        bool _ready;
        bool _pairing;
        bool _suppressMirror;

        public static void Begin(LextingOutputManager printer)
        {
            if (Instance != null)
                return;
            var go = new GameObject("LextingStreamRuntime");
            DontDestroyOnLoad(go);
            var runtime = go.AddComponent<StreamRuntime>();
            runtime._printer = printer;
            runtime.StartCoroutine(runtime.Run());
        }

        void Awake()
        {
            Instance = this;
        }

        public void NotifyOutput(string text, int caret, int anchor)
        {
            if (_pairing)
            {
                HandlePairingInput(text);
                return;
            }
            if (_ready && !_suppressMirror)
                _mirror.Push(text, caret, anchor);
        }

        public void SetSuppressMirror(bool suppress)
        {
            _suppressMirror = suppress;
        }

        public void NotifyHotkey(StreamEventType type)
        {
            if (!_ready)
                return;
            _suppressMirror = true;
            _mirror.SendHotkey(type);
            if (_printer != null)
                _mirror.Adopt(_printer.CurrentOutputValue, _printer.EffectiveCaretIndex(), _printer.EffectiveCaretIndex());
            _suppressMirror = false;
        }

        IEnumerator Run()
        {
            _store = new StreamSecretStore();
            _store.LoadOrCreate();
            _client = new StreamClient(_store);
            _mirror = new StreamMirror(_client);
            StartCoroutine(HideOutputCanvas());
            StartCoroutine(StreamPassthrough.EnableWhenReady());

            if (_store.IsPaired)
            {
                string host = "";
                for (var attempt = 0; attempt < 4 && string.IsNullOrEmpty(host); attempt++)
                {
                    if (_client.TryDiscover(out host))
                        break;
                    yield return new WaitForSeconds(0.2f);
                }
                if (string.IsNullOrEmpty(host) && !string.IsNullOrEmpty(_store.LastHost))
                    _client.TryUseHost(_store.LastHost, out host);
                if (!string.IsNullOrEmpty(host) && _client.BeginHandshake(""))
                {
                    EnterStreaming();
                    yield break;
                }
            }

            _pairing = true;
            _screen = StreamPairingScreen.Create();
            _screen.SetMode("wait");
            _screen.SetHelp("Type the 6-digit code from the PC pairing window.");
            _screen.SetStatus("Looking for Lexting on this network");
            string found = "";
            for (var attempt = 0; attempt < 6 && string.IsNullOrEmpty(found); attempt++)
            {
                if (_client.TryDiscover(out found))
                    break;
                yield return new WaitForSeconds(0.25f);
            }
            if (!string.IsNullOrEmpty(found))
            {
                _screen.SetHost(found);
                _screen.SetMode("code");
                _screen.SetHelp("Type the 6-digit code from the PC pairing window.");
                _screen.SetStatus("Found " + found + ". Type the 6-digit PC code.");
                if (_printer != null)
                    HandlePairingInput(_printer.CurrentOutputValue);
            }
            else
            {
                _screen.SetMode("ip");
                _screen.SetHelp("Type the PC IP address, then the 6-digit code.");
                _screen.SetStatus("No PC found. Type the PC IP address.");
            }
            yield break;
        }

        void HandlePairingInput(string text)
        {
            text = (text ?? "").Trim();
            if (_screen == null)
                return;
            _screen.SetEntry(text);
            if (_screen.Mode == "wait")
                return;
            if (_screen.Mode == "ip")
            {
                if (LooksLikeIp(text) && _client.TryUseHost(text, out var host))
                {
                    _screen.SetHost(host);
                    _screen.SetMode("code");
                    _screen.SetHelp("Type the 6-digit code from the PC pairing window.");
                    _screen.SetStatus("Using " + host + ". Type the 6-digit PC code.");
                    ClearPrinter();
                }
                return;
            }
            var qrHost = "";
            var qrCode = "";
            if (StreamPayload.TryParseQr(text, out qrHost, out _, out qrCode, out _))
            {
                _client.TryUseHost(qrHost, out _);
                TryFinishPairing(qrCode);
                return;
            }
            if (text.Length == StreamConstants.PairingCodeDigits && IsDigits(text))
                TryFinishPairing(text);
        }

        void TryFinishPairing(string code)
        {
            if (_client.BeginHandshake(code))
            {
                _pairing = false;
                if (_screen != null)
                    Destroy(_screen.gameObject);
                ClearPrinter();
                EnterStreaming();
                return;
            }
            _screen.SetStatus(_client.Status + ". Type the code again.");
            ClearPrinter();
        }

        void EnterStreaming()
        {
            _ready = true;
            TutorialManager.Instance?.BypassTutorialForStreaming();
            // Adopt the live headset buffer without sending it. An empty snapshot here made the
            // next edit treat the whole hidden buffer as new text for the focused PC field.
            var text = _printer != null ? (_printer.CurrentOutputValue ?? "") : "";
            var caret = _printer != null ? _printer.EffectiveCaretIndex() : 0;
            _mirror.Adopt(text, caret, caret);
            StartCoroutine(HideOutputCanvas());
        }

        IEnumerator HideOutputCanvas()
        {
            yield return new WaitUntil(() => ZoneTextingDemoCanvas.Instance != null);
            // Keep the Canvas enabled so the InputField text generator still lays out glyphs.
            // Disabling it left caret hits at index 0, which inserted the next digit in front.
            var group = ZoneTextingDemoCanvas.Instance.GetComponent<CanvasGroup>();
            if (group != null)
            {
                group.alpha = 0f;
                group.interactable = false;
                group.blocksRaycasts = false;
            }
        }

        void ClearPrinter()
        {
            if (_printer == null)
                return;
            _printer.ClearOutputBuffer();
        }

        static bool IsDigits(string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                if (text[i] < '0' || text[i] > '9')
                    return false;
            }
            return true;
        }

        static bool LooksLikeIp(string text)
        {
            var parts = text.Split('.');
            if (parts.Length != 4)
                return false;
            for (var i = 0; i < 4; i++)
            {
                if (!int.TryParse(parts[i], out var n) || n < 0 || n > 255)
                    return false;
            }
            return true;
        }

        void OnDestroy()
        {
            _client?.Dispose();
            if (Instance == this)
                Instance = null;
        }
    }
}
