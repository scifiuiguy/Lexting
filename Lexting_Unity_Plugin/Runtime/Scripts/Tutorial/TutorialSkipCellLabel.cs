using SpatialGestureText.TwoZoneCube;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialGestureText.Tutorial
{
    /// <summary>
    /// Static SKIP label on the skip cell — same white/black + material swap as <see cref="LetterSwitcher"/>.
    /// </summary>
    public class TutorialSkipCellLabel : MonoBehaviour
    {
        private const int HoverTextRenderQueue = 4000;

        private Text _letterDisplay;
        private Material _neutralMat;
        private Material _highlightTextMaterial;
        private Color _neutralColor = Color.white;
        private Color _highlightedColor = Color.black;
        private bool _isHighlighted;
        private string _caption = "SKIP";
        private string _bestTime;
        private int _baseFontSize;
        private Vector2 _baseTextSize;
        private Vector2 _baseCanvasSize;
        private bool _capturedBase;

        public void Configure(Text letterDisplay, LetterSwitcher styleSource, string label = "SKIP", bool wrap = false)
        {
            _letterDisplay = letterDisplay;
            if (_letterDisplay == null)
                return;

            _caption = string.IsNullOrEmpty(label) ? "SKIP" : label;
            _bestTime = null;
            // Explicit newlines stay put. Best-fit wrap on "Alphabet Practice" pulled
            // "Practice" onto the first line once a best time was added underneath.
            ApplyCaptionText(wrap || _caption.IndexOf('\n') >= 0);
            // Practice keys clone a cube letter. That capture used to pick up a grey
            // runtime tint; SKIP and the practice labels stay white until hover.
            _neutralColor = Color.white;
            _neutralMat = styleSource != null ? styleSource.NeutralLabelMaterial : _letterDisplay.material;

            if (styleSource?.HighlightedLabelMaterial != null)
            {
                _highlightTextMaterial = Object.Instantiate(styleSource.HighlightedLabelMaterial);
                _highlightTextMaterial.renderQueue = HoverTextRenderQueue;
            }

            if (_neutralMat != null)
                ApplyLetterMaterial(_neutralMat);
            _letterDisplay.color = _neutralColor;
            _isHighlighted = false;
        }

        /// <summary>Best time sits under the caption, inside the same key. Null hides it.</summary>
        public void SetBestTime(string bestTime)
        {
            _bestTime = string.IsNullOrEmpty(bestTime) ? null : bestTime;
            ApplyCaptionText(_caption.IndexOf(' ') >= 0 || _caption.IndexOf('\n') >= 0 || _bestTime != null);
        }

        private void ApplyCaptionText(bool wrap)
        {
            if (_letterDisplay == null)
                return;

            _letterDisplay.text = _bestTime == null ? _caption : _caption + "\n" + _bestTime;
            if (!wrap)
                return;

            // The cloned key rect is one line tall (font 300 in a 300-high rect). Best-fit
            // shrank Alphabet / Practice / 00:08 to fit. Grow the label canvas instead and
            // keep the original font size. The key mesh stays Skip-sized.
            CaptureBaseSize();
            var lineCount = 1;
            for (var i = 0; i < _letterDisplay.text.Length; i++)
            {
                if (_letterDisplay.text[i] == '\n')
                    lineCount++;
            }

            _letterDisplay.alignment = TextAnchor.MiddleCenter;
            _letterDisplay.horizontalOverflow = HorizontalWrapMode.Overflow;
            _letterDisplay.verticalOverflow = VerticalWrapMode.Overflow;
            _letterDisplay.resizeTextForBestFit = false;
            _letterDisplay.fontSize = _baseFontSize;
            FitVerticalSpace(lineCount);
        }

        private void CaptureBaseSize()
        {
            if (_capturedBase || _letterDisplay == null)
                return;

            _baseFontSize = _letterDisplay.fontSize;
            _baseTextSize = _letterDisplay.rectTransform.rect.size;
            var canvas = _letterDisplay.GetComponentInParent<Canvas>();
            var canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;
            _baseCanvasSize = canvasRect != null ? canvasRect.rect.size : _baseTextSize;
            _capturedBase = true;
        }

        private void FitVerticalSpace(int lineCount)
        {
            // preferredHeight is taller than fontSize * lines, so size from that or the last line clips.
            var needed = Mathf.Max(
                _baseTextSize.y,
                Mathf.Max(
                    _letterDisplay.preferredHeight,
                    lineCount * _baseFontSize * Mathf.Max(1f, _letterDisplay.lineSpacing)));
            var textRect = _letterDisplay.rectTransform;
            textRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, needed);

            var canvas = _letterDisplay.GetComponentInParent<Canvas>();
            var canvasRect = canvas != null ? canvas.GetComponent<RectTransform>() : null;
            if (canvasRect != null)
                canvasRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(_baseCanvasSize.y, needed));
        }

        public void SetHovered(bool on)
        {
            if (_letterDisplay == null || _isHighlighted == on)
                return;

            _isHighlighted = on;
            _letterDisplay.color = on ? _highlightedColor : _neutralColor;
            if (on && _highlightTextMaterial != null)
                ApplyLetterMaterial(_highlightTextMaterial);
            else if (_neutralMat != null)
                ApplyLetterMaterial(_neutralMat);
        }

        private void ApplyLetterMaterial(Material mat)
        {
            if (_letterDisplay == null || mat == null)
                return;
            _letterDisplay.material = mat;
        }
    }
}
