using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialGestureText.LetterCube
{
    /// <summary>
    /// Draws caret/selection from TextGenerator — Unity <see cref="InputField"/> caret often stays at tail on Quest when set from code.
    /// </summary>
    [DisallowMultipleComponent]
    public class LextingGestureCaretVisual : MonoBehaviour
    {
        private static readonly Color CaretColor = new Color(0f, 0.6277771f, 1f, 1f);
        private static readonly Color SelectionColor = new Color(0.65882355f, 0.80784315f, 1f, 0.75f);

        private InputField _field;
        private RectTransform _caretBar;
        private Image _caretImage;
        private RectTransform _selectionBox;
        private Image _selectionImage;
        private readonly List<RectTransform> _selectionSegments = new List<RectTransform>();
        private int _savedCaretWidth = 2;

        public void Bind(InputField field)
        {
            _field = field;
            if (_field != null)
                _savedCaretWidth = Mathf.Max(1, _field.caretWidth);
            EnsureGraphics();
        }

        private void Start()
        {
            // The selection graphic is created in Awake at the default rect size, anchored to the
            // bottom left, and it is not hidden until the first real drag. Clear it here so this
            // runs after that graphic exists.
            ClearStartupSelection();
        }

        private void ClearStartupSelection()
        {
            if (_field != null)
            {
                _field.selectionAnchorPosition = 0;
                _field.selectionFocusPosition = 0;
                _field.caretPosition = 0;
            }
            EnsureGraphics();
            if (_selectionBox != null && _selectionSegments.Count == 0)
                _selectionSegments.Add(_selectionBox);
            HideSelectionSegments();
        }

        public void Present(int focus, int anchor, bool gestureCaretActive, bool hasSelection)
        {
            if (_field == null)
                return;
            EnsureGraphics();

            if (!gestureCaretActive)
            {
                HideOverlay();
                if (_field.caretWidth < 1)
                    _field.caretWidth = _savedCaretWidth;
                return;
            }

            _field.caretWidth = 0;
            LextingCaretLayout.EnsureTextGenerator(_field);
            var textRect = _field.textComponent.rectTransform;

            if (hasSelection && anchor != focus)
                PlaceSelection(textRect, anchor, focus);
            else
                HideSelectionSegments();

            PlaceCaretBar(textRect, focus);
            _caretBar.gameObject.SetActive(true);
        }

        private void HideOverlay()
        {
            if (_caretBar != null)
                _caretBar.gameObject.SetActive(false);
            HideSelectionSegments();
        }

        private void HideSelectionSegments()
        {
            for (int i = 0; i < _selectionSegments.Count; i++)
            {
                if (_selectionSegments[i] != null)
                    _selectionSegments[i].gameObject.SetActive(false);
            }
        }

        private RectTransform SelectionSegment(int index, RectTransform parent)
        {
            if (_selectionSegments.Count == 0 && _selectionBox != null)
                _selectionSegments.Add(_selectionBox);
            while (_selectionSegments.Count <= index)
                _selectionSegments.Add(CreateBar(parent, "GestureSelectionBox", SelectionColor, 0f));
            return _selectionSegments[index];
        }

        private void EnsureGraphics()
        {
            if (_field?.textComponent == null)
                return;
            var parent = _field.textComponent.rectTransform;
            if (_caretBar == null)
            {
                _caretBar = CreateBar(parent, "GestureCaretBar", CaretColor, 5f);
                _caretImage = _caretBar.GetComponent<Image>();
            }
            if (_selectionBox == null)
            {
                _selectionBox = CreateBar(parent, "GestureSelectionBox", SelectionColor, 0f);
                _selectionImage = _selectionBox.GetComponent<Image>();
            }
        }

        private static RectTransform CreateBar(RectTransform parent, string name, Color color, float width)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, 0f);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            if (width > 0f)
                rect.sizeDelta = new Vector2(width, 0f);
            else
            {
                // Default RectTransform size is 100×100 at the bottom-left anchor, which reads as
                // a handful of highlighted spaces before any text exists.
                rect.sizeDelta = Vector2.zero;
                go.SetActive(false);
            }
            return rect;
        }

        private void PlaceCaretBar(RectTransform textRect, int focus)
        {
            Vector2 pos;
            float height;
            if (!LextingCaretLayout.TryGetCaretBarRect(_field, focus, out pos, out height))
            {
                pos = LextingCaretLayout.CursorLocalPosition(_field, focus);
                height = FallbackCaretLineHeight(_field);
            }

            _caretBar.anchoredPosition = LextingCaretLayout.MeshLocalToAnchoredPosition(
                textRect, pos, _caretBar.anchorMin);
            _caretBar.sizeDelta = new Vector2(_savedCaretWidth, height);
        }

        private static float FallbackCaretLineHeight(InputField field)
        {
            var gen = field.textComponent.cachedTextGenerator;
            var text = field.textComponent;
            if (text.resizeTextForBestFit)
                return gen.fontSizeUsedForBestFit / text.pixelsPerUnit;
            return text.fontSize;
        }

        private void PlaceSelection(RectTransform textRect, int anchor, int focus)
        {
            int start = Mathf.Min(anchor, focus);
            int end = Mathf.Max(anchor, focus);
            var gen = _field.textComponent.cachedTextGenerator;
            int len = _field.text?.Length ?? 0;
            if (start == end || len == 0 || gen.lineCount == 0)
            {
                HideSelectionSegments();
                return;
            }

            int lineA = LextingCaretLayout.DetermineCharacterLine(Mathf.Clamp(start, 0, len - 1), gen);
            int lineB = LextingCaretLayout.DetermineCharacterLine(Mathf.Clamp(end - 1, 0, len - 1), gen);
            if (lineB < lineA)
            {
                int swap = lineA;
                lineA = lineB;
                lineB = swap;
            }

            int used = 0;
            for (int line = lineA; line <= lineB; line++)
            {
                if (!LextingCaretLayout.TryGetLineSelectionRect(_field, start, end, line,
                        out Vector2 bottomLeft, out float width, out float height))
                    continue;
                var box = SelectionSegment(used++, textRect);
                box.gameObject.SetActive(true);
                box.anchoredPosition = LextingCaretLayout.MeshLocalToAnchoredPosition(
                    textRect, bottomLeft, box.anchorMin);
                box.sizeDelta = new Vector2(width, height);
            }

            for (int i = used; i < _selectionSegments.Count; i++)
            {
                if (_selectionSegments[i] != null)
                    _selectionSegments[i].gameObject.SetActive(false);
            }
        }
    }
}