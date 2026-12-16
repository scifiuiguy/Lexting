using SpatialGestureText.Utilities;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialGestureText
{
    /// <summary>
    /// Handles visibility for the toggle keys (alt, shift, and ctrl) at the bottom of thUI
    /// </summary>
    public class ToggleKeyHandler : Singleton<ToggleKeyHandler>
    {
        private const string ModifierKeysResourceRoot = "ModifierKeys";

        private CanvasGroup[] _groups;
        private bool _stickyAlt;
        private bool _stickyShift;
        private bool _stickyCtrl;
        private bool _caretOverlayShift;
        private bool _caretOverlayCtrl;

        public enum ToggleKeyType
        { 
            alt, shift, ctrl
        }

        private void Awake()
        {
            this.Chs(ref _groups);
            BindModifierKeySprites();
        }

        /// <summary>
        /// Scene Image refs used legacy sprite GUIDs that are not reliable in the UPM layout; load from Resources at runtime.
        /// </summary>
        private void BindModifierKeySprites()
        {
            foreach (var image in GetComponentsInChildren<Image>(true))
            {
                var sprite = image.gameObject.name switch
                {
                    "Alt" => Resources.Load<Sprite>($"{ModifierKeysResourceRoot}/alt"),
                    "Shift" => Resources.Load<Sprite>($"{ModifierKeysResourceRoot}/shift"),
                    "Ctrl" => Resources.Load<Sprite>($"{ModifierKeysResourceRoot}/ctrl"),
                    _ => null
                };
                if (sprite != null)
                    image.sprite = sprite;
            }
        }

        public void ToggleVisibility(ToggleKeyType type, bool on)
        {
            switch (type)
            {
                case ToggleKeyType.alt: _stickyAlt = on; break;
                case ToggleKeyType.shift: _stickyShift = on; break;
                case ToggleKeyType.ctrl: _stickyCtrl = on; break;
            }
            RefreshVisibility();
        }

        /// <summary>Transient SHIFT/CTRL badges during caret pinch-drag (does not toggle sticky hotkey modifiers).</summary>
        public void SetCaretGestureOverlay(bool shift, bool ctrl)
        {
            _caretOverlayShift = shift;
            _caretOverlayCtrl = ctrl;
            RefreshVisibility();
        }

        private void RefreshVisibility()
        {
            _groups[(int)ToggleKeyType.alt].alpha = _stickyAlt ? 1 : 0;
            _groups[(int)ToggleKeyType.shift].alpha = (_stickyShift || _caretOverlayShift) ? 1 : 0;
            _groups[(int)ToggleKeyType.ctrl].alpha = (_stickyCtrl || _caretOverlayCtrl) ? 1 : 0;
        }
    }
}
