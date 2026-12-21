using Pixelplacement;
using SpatialGestureText.Input;
using SpatialGestureText.LetterCube;
using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using UnityEngine;
using UnityEngine.Events;

namespace SpatialGestureText.Tutorial
{
    /// <summary>
    /// One practice-menu key. Grab bumps it, then tells the menu. Cube letters do not also bump.
    /// </summary>
    public class TutorialPracticeButton : MonoBehaviour
    {
        private const float ArmDelaySeconds = 0.5f;

        private TutorialPracticeMenu _menu;
        private TutorialPracticeButtonId _id;
        private MeshRenderer _cellRenderer;
        private TwoZoneTriggerHighlight _highlight;
        private TutorialSkipCellLabel _cellLabel;
        private TwoZoneTriggerScaler _scaler;
        private bool _highlightShown;
        private bool _confirmPending;
        private bool _hoverRight;
        private bool _hoverLeft;
        private float _armedAt;

        public TutorialPracticeButtonId Id => _id;

        public void Init(TutorialPracticeMenu menu, TutorialPracticeButtonId id)
        {
            _menu = menu;
            _id = id;
        }

        private void Awake()
        {
            _cellRenderer = GetComponent<MeshRenderer>();
            _highlight = GetComponentInChildren<TwoZoneTriggerHighlight>(true);
            _cellLabel = GetComponentInChildren<TutorialSkipCellLabel>(true);
            _scaler = GetComponentInParent<TwoZoneTriggerScaler>();
        }

        private void OnEnable()
        {
            _armedAt = Time.time + ArmDelaySeconds;
            _confirmPending = false;
            _hoverRight = false;
            _hoverLeft = false;
            _highlightShown = false;
            _highlight?.Toggle(false);
            _cellLabel?.SetHovered(false);
        }

        private void OnDisable()
        {
            if (_hoverRight)
                SetHover(true, false);
            if (_hoverLeft)
                SetHover(false, false);
            _highlight?.Toggle(false);
            _highlightShown = false;
            _cellLabel?.SetHovered(false);
        }

        private void Start()
        {
            this.Wait(() => Lexting.inputManager != null && Lexting.inputManager.hasHead, RegisterGestures);
        }

        private void Update()
        {
            if (!IsInteractable() || Time.time < _armedAt)
                return;

            var bounds = _cellRenderer.bounds;
            UpdateCursorHover(true, TutorialSkipGrabZone.CursorOverCell(bounds, HandCursor.rightPosition));
            UpdateCursorHover(false, TutorialSkipGrabZone.CursorOverCell(bounds, HandCursor.leftPosition));
        }

        public bool CursorOver(bool right)
        {
            if (!IsInteractable() || Time.time < _armedAt)
                return false;
            var cursor = right ? HandCursor.rightPosition : HandCursor.leftPosition;
            return TutorialSkipGrabZone.CursorOverCell(_cellRenderer.bounds, cursor);
        }

        private void RegisterGestures()
        {
            this.GetGestures(OnGestureChanged);
        }

        private void OnGestureChanged(bool right, HandGestureState current, HandGestureState previous)
        {
            if (Time.time < _armedAt || _menu == null)
                return;
            if (current != HandGestureState.Insert || previous == HandGestureState.Insert)
                return;
            if (!CursorOver(right))
                return;

            SetHover(right, true);
            var trigger = right ? TwoZoneCubeController.currentRightTrigger : TwoZoneCubeController.currentLeftTrigger;
            if (trigger is TwoZoneTrigger zone)
                zone.HandleExit(right);
            Confirm();
        }

        private void Confirm()
        {
            if (_confirmPending)
                return;
            _confirmPending = true;
            Lexting.audio?.Play("SelectionClick");
            if (_scaler == null)
                _scaler = GetComponentInParent<TwoZoneTriggerScaler>();
            if (_scaler != null)
                _scaler.Bump(OnBumpFinished);
            else
                BumpThen(transform, OnBumpFinished);
        }

        private void OnBumpFinished()
        {
            _confirmPending = false;
            if (_menu != null && isActiveAndEnabled)
                _menu.NotifyGrabbed(_id);
        }

        private static void BumpThen(Transform target, UnityAction callback)
        {
            const float shrink = 0.8f;
            var rest = target.localScale;
            Tween.LocalScale(target, rest * shrink, 0.05f, 0, Tween.EaseIn, Tween.LoopType.None, null, () =>
            {
                Tween.LocalScale(target, rest, 0.05f, 0, Tween.EaseOut, Tween.LoopType.None, null, () => callback?.I());
            });
        }

        private void UpdateCursorHover(bool right, bool inside)
        {
            var was = right ? _hoverRight : _hoverLeft;
            if (was == inside)
                return;
            SetHover(right, inside);
            RefreshHighlight();
        }

        private void SetHover(bool right, bool inside)
        {
            if (right)
                _hoverRight = inside;
            else
                _hoverLeft = inside;
            _menu?.NotifyHover(right, inside);
        }

        private void RefreshHighlight()
        {
            var on = _hoverRight || _hoverLeft;
            if (_highlight == null || on == _highlightShown)
                return;
            _highlightShown = on;
            _highlight.Toggle(on);
            _cellLabel?.SetHovered(on);
            if (on)
                Lexting.audio?.Play("Hoverclick_Hard");
        }

        private bool IsInteractable()
        {
            return _cellRenderer != null
                   && _cellRenderer.enabled
                   && isActiveAndEnabled
                   && Lexting.controllers != null
                   && Lexting.controllers.gameObject.activeInHierarchy;
        }
    }
}
