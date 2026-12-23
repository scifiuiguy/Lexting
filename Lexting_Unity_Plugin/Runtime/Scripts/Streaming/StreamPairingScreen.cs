using SpatialGestureText.LetterCube;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialGestureText.Streaming
{
    public sealed class StreamPairingScreen : MonoBehaviour
    {
        Text _status;
        Text _entry;
        Text _help;
        string _mode = "wait";
        string _host = "";

        public string Mode => _mode;
        public string Host => _host;

        public static StreamPairingScreen Create()
        {
            var root = new GameObject("LextingStreamPairing");
            var screen = root.AddComponent<StreamPairingScreen>();
            screen.Build();
            return screen;
        }

        public void SetStatus(string status)
        {
            if (_status != null)
                _status.text = status;
        }

        public void SetEntry(string entry)
        {
            if (_entry != null)
                _entry.text = entry ?? "";
        }

        public void SetMode(string mode)
        {
            _mode = mode;
        }

        public void SetHost(string host)
        {
            _host = host ?? "";
        }

        public void SetHelp(string help)
        {
            if (_help != null)
                _help.text = help ?? "";
        }

        void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            gameObject.AddComponent<CanvasScaler>();
            var rect = gameObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(800, 420);
            rect.localScale = Vector3.one * 0.0015f;

            var panel = CreateUi("Panel", transform);
            var panelImage = panel.gameObject.AddComponent<Image>();
            panelImage.color = new Color(0.08f, 0.09f, 0.12f, 0.92f);
            Stretch(panel);

            _status = CreateText("Status", panel, 36, new Vector2(0, 120), new Vector2(740, 140));
            _entry = CreateText("Entry", panel, 48, new Vector2(0, -10), new Vector2(740, 80));
            _help = CreateText("Help", panel, 28, new Vector2(0, -130), new Vector2(740, 120));
            SetHelp("Type the 6-digit code from the PC pairing window.");
            SetStatus("Looking for Lexting on this network");
            SetEntry("");
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (cam == null)
                return;
            transform.position = cam.transform.position + cam.transform.forward * 1.2f;
            transform.rotation = Quaternion.LookRotation(transform.position - cam.transform.position);
        }

        static RectTransform CreateUi(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        static Text CreateText(string name, Transform parent, int size, Vector2 pos, Vector2 dim)
        {
            var rect = CreateUi(name, parent);
            rect.sizeDelta = dim;
            rect.anchoredPosition = pos;
            var text = rect.gameObject.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (text.font == null)
                text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
