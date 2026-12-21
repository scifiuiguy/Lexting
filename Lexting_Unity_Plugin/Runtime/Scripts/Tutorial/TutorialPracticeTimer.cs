using SpatialGestureText.Utilities;
using SpatialGestureText.Zones;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialGestureText.Tutorial
{
    /// <summary>
    /// Drill clock just above the output field, right edge aligned with that field.
    /// Starts at the first actionable prompt and stops when the drill finishes.
    /// A saved best sits above that clock, same size and right edge, and does not tick.
    /// </summary>
    public class TutorialPracticeTimer : MonoBehaviour
    {
        private const float GapAboveField = 12f;
        private const float GapAboveTimer = 8f;
        private const int TimerFontSize = 90;
        private static readonly Vector2 TimerSize = new Vector2(360f, 120f);
        private static readonly Vector2 BestSize = new Vector2(560f, 120f);

        private Text _label;
        private RectTransform _rect;
        private Text _bestLabel;
        private RectTransform _bestRect;
        private string _bestKey;
        private bool _running;
        private float _elapsed;
        private float _stoppedAt;

        public float Elapsed => _running ? _elapsed : _stoppedAt;
        public bool IsRunning => _running;

        public void ShowAndReset(string bestKey)
        {
            EnsureLabel();
            _bestKey = bestKey;
            _elapsed = 0f;
            _stoppedAt = 0f;
            _running = false;
            RefreshLabel();
            RefreshBestLabel();
            SetVisible(true);
            Place();
        }

        public void StartClock()
        {
            EnsureLabel();
            _elapsed = 0f;
            _stoppedAt = 0f;
            _running = true;
            RefreshLabel();
            RefreshBestLabel();
            SetVisible(true);
        }

        public float StopClock()
        {
            if (_running)
            {
                _stoppedAt = _elapsed;
                _running = false;
            }

            RefreshLabel();
            return _stoppedAt;
        }

        /// <summary>Re-reads the saved best after a finish, without restarting the clock.</summary>
        public void RefreshBest()
        {
            EnsureLabel();
            RefreshBestLabel();
            Place();
        }

        public void Hide()
        {
            _running = false;
            SetVisible(false);
        }

        private void LateUpdate()
        {
            if (_rect == null || !_rect.gameObject.activeSelf)
                return;
            if (_running)
            {
                _elapsed += Time.deltaTime;
                RefreshLabel();
            }

            Place();
        }

        private void RefreshLabel()
        {
            if (_label != null)
                _label.text = TutorialPracticeBestTimes.FormatTimer(Elapsed);
        }

        private void RefreshBestLabel()
        {
            if (_bestLabel == null || _bestRect == null)
                return;

            if (TutorialPracticeBestTimes.TryGetLabel(_bestKey, out var best))
            {
                _bestLabel.text = "Best: " + best;
                _bestRect.gameObject.SetActive(_rect != null && _rect.gameObject.activeSelf);
            }
            else
            {
                _bestLabel.text = "";
                _bestRect.gameObject.SetActive(false);
            }
        }

        private void SetVisible(bool on)
        {
            if (_rect != null)
                _rect.gameObject.SetActive(on);
            if (!on)
            {
                if (_bestRect != null)
                    _bestRect.gameObject.SetActive(false);
                return;
            }

            RefreshBestLabel();
        }

        private void EnsureLabel()
        {
            if (_label != null)
                return;

            _rect = CreateLabelCanvas("PracticeTimerCanvas", "PracticeTimer", TimerSize, out _label);
            _bestRect = CreateLabelCanvas("PracticeBestCanvas", "PracticeBest", BestSize, out _bestLabel);
            _bestRect.gameObject.SetActive(false);
        }

        private RectTransform CreateLabelCanvas(string canvasName, string textName, Vector2 size, out Text label)
        {
            var canvasGo = new GameObject(canvasName);
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 20;
            var rect = canvasGo.GetComponent<RectTransform>();
            rect.sizeDelta = size;

            var textGo = new GameObject(textName);
            textGo.transform.SetParent(canvasGo.transform, false);
            label = textGo.AddComponent<Text>();
            label.alignment = TextAnchor.LowerRight;
            label.color = TutorialManager.PracticePromptGrey;
            label.fontSize = TimerFontSize;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;
            var font = FindOutputFont();
            if (font != null)
                label.font = font;
            else
                label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf")
                              ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            var textRect = label.rectTransform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;
            return rect;
        }

        private void Place()
        {
            if (_rect == null)
                return;

            var fieldRect = FindOutputFieldRect();
            var canvasRect = fieldRect != null
                ? fieldRect.GetComponentInParent<Canvas>()?.GetComponent<RectTransform>()
                : null;
            if (fieldRect == null || canvasRect == null)
                return;

            // Parent into the output canvas so the clock uses the same scale as the field.
            // The previous world canvas at 0.001 was about a third of that scale, and the
            // outer 1920-wide frame sat well to the right of the white field.
            PlaceOnField(_rect, canvasRect, fieldRect, TimerSize, GapAboveField);

            if (_bestRect != null && _bestRect.gameObject.activeSelf)
            {
                var timerTop = GapAboveField + TimerSize.y + GapAboveTimer;
                PlaceOnField(_bestRect, canvasRect, fieldRect, BestSize, timerTop);
            }
        }

        private static void PlaceOnField(
            RectTransform rect,
            RectTransform canvasRect,
            RectTransform fieldRect,
            Vector2 size,
            float gapAboveField)
        {
            if (rect.parent != canvasRect)
                rect.SetParent(canvasRect, false);

            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(1f, 0f);
            rect.sizeDelta = size;

            var corners = new Vector3[4];
            fieldRect.GetWorldCorners(corners);
            var topRight = canvasRect.InverseTransformPoint(corners[2]);
            rect.anchoredPosition = new Vector2(topRight.x, topRight.y + gapAboveField);
        }

        private static RectTransform FindOutputFieldRect()
        {
            var printer = Lexting.printer;
            if (printer != null && printer.TryGetPrimaryField(out var field) && field != null)
                return field.GetComponent<RectTransform>();

            var canvas = ZoneTextingDemoCanvas.Instance;
            if (canvas == null)
                return null;
            var named = canvas.OutputRoot.GetComponentsInChildren<RectTransform>(true);
            for (var i = 0; i < named.Length; i++)
            {
                if (named[i] != null && named[i].name == "InputField")
                    return named[i];
            }

            return null;
        }

        private static Font FindOutputFont()
        {
            var printer = Lexting.printer;
            if (printer == null)
                return null;
            if (printer.displays != null)
            {
                for (var i = 0; i < printer.displays.Count; i++)
                {
                    if (printer.displays[i] != null && printer.displays[i].font != null)
                        return printer.displays[i].font;
                }
            }

            if (printer.fields != null)
            {
                for (var i = 0; i < printer.fields.Count; i++)
                {
                    var field = printer.fields[i];
                    if (field != null && field.textComponent != null && field.textComponent.font != null)
                        return field.textComponent.font;
                }
            }

            return null;
        }
    }
}
