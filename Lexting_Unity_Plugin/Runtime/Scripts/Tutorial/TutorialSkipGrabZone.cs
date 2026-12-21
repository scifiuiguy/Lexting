using Pixelplacement;
using SpatialGestureText.Input;
using SpatialGestureText.LetterCube;
using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using UnityEngine;

namespace SpatialGestureText.Tutorial
{
    /// <summary>
    /// SKIP cell: hover and activation follow <see cref="HandCursor"/> (same affordance as cube zones).
    /// While a hand hovers skip (after arm delay), widget zone hover is suspended for that hand until exit.
    /// </summary>
    public class TutorialSkipGrabZone : MonoBehaviour
    {
        private const float ArmDelaySeconds = 0.5f;
        private const float CursorHitMaxDistance = 0.03f;

        private static bool _rightBlocksWidget;
        private static bool _leftBlocksWidget;
        private static bool _cursorOverSkipRight;
        private static bool _cursorOverSkipLeft;

        private MeshRenderer _cellRenderer;
        private TwoZoneTriggerHighlight _highlight;
        private TutorialSkipCellLabel _cellLabel;
        private TwoZoneTriggerScaler _scaler;
        private bool _highlightShown;
        private bool _skipConfirmPending;
        private float _armedAt;
        private static TutorialSkipGrabZone _live;

        public static bool BlocksWidgetHover(bool right) => right ? _rightBlocksWidget : _leftBlocksWidget;

        public static bool SuppressesCubeHover(bool right)
        {
            if (right ? _cursorOverSkipRight : _cursorOverSkipLeft)
                return true;
            // Gesture can fire before this frame's Update writes the hover flag.
            return _live != null && _live.CursorOverThisCell(right);
        }

        public static void ReleaseAllWidgetBlocks()
        {
            _rightBlocksWidget = false;
            _leftBlocksWidget = false;
            _cursorOverSkipRight = false;
            _cursorOverSkipLeft = false;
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
            _live = this;
            _armedAt = Time.time + ArmDelaySeconds;
            _skipConfirmPending = false;
            _cursorOverSkipRight = false;
            _cursorOverSkipLeft = false;
            _highlightShown = false;
            ClearWidgetBlocks();
            _highlight?.Toggle(false);
            _cellLabel?.SetHovered(false);
        }

        private void OnDisable()
        {
            if (_live == this)
                _live = null;
            _cursorOverSkipRight = false;
            _cursorOverSkipLeft = false;
            ClearWidgetBlocks();
            _highlight?.Toggle(false);
            _highlightShown = false;
            _cellLabel?.SetHovered(false);
        }

        private static void ClearWidgetBlocks()
        {
            _rightBlocksWidget = false;
            _leftBlocksWidget = false;
        }

        private void Start()
        {
            this.Wait(() => Lexting.inputManager != null && Lexting.inputManager.hasHead, RegisterGestures);
        }

        private void Update()
        {
            if (!IsCellInteractable())
                return;

            if (Time.time < _armedAt)
                return;

            var bounds = _cellRenderer.bounds;
            UpdateCursorHover(true, CursorOverSkipCell(bounds, HandCursor.rightPosition));
            UpdateCursorHover(false, CursorOverSkipCell(bounds, HandCursor.leftPosition));
        }

        private bool IsCellInteractable()
        {
            return _cellRenderer != null
                   && _cellRenderer.enabled
                   && isActiveAndEnabled
                   && Lexting.controllers != null
                   && Lexting.controllers.gameObject.activeInHierarchy;
        }

        private void RegisterGestures()
        {
            this.GetGestures(OnGestureChanged);
        }

        private void OnGestureChanged(bool right, HandGestureState current, HandGestureState previous)
        {
            if (Time.time < _armedAt)
                return;

            // Close while the cursor is on Skip. Bump now, not on release, and do not wait
            // for the cube letter that still matches this hand's direction.
            if (current == HandGestureState.Insert
                && previous != HandGestureState.Insert
                && CursorOverThisCell(right))
            {
                if (right)
                    _cursorOverSkipRight = true;
                else
                    _cursorOverSkipLeft = true;
                SetWidgetBlock(right, true);
                SuspendWidgetHoverForHand(right);
                ConfirmSkipSelection();
            }
        }

        private void ConfirmSkipSelection()
        {
            if (_skipConfirmPending)
                return;
            _skipConfirmPending = true;
            Lexting.audio?.Play("SelectionClick");
            if (_scaler == null)
                _scaler = GetComponentInParent<TwoZoneTriggerScaler>();
            // Dismiss only from the bump callback so the shrink plays before the cell is hidden.
            if (_scaler != null)
                _scaler.Bump(OnSkipBumpFinished);
            else
                BumpThen(transform, OnSkipBumpFinished);
        }

        private void OnSkipBumpFinished()
        {
            _skipConfirmPending = false;
            GetComponent<TutorialDismissControls>()?.SkipThisSession();
        }

        private static void BumpThen(Transform target, UnityEngine.Events.UnityAction callback)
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
            var was = IsCursorOverSkip(right);
            if (was == inside)
                return;

            if (right)
                _cursorOverSkipRight = inside;
            else
                _cursorOverSkipLeft = inside;

            if (inside)
            {
                SetWidgetBlock(right, true);
                SuspendWidgetHoverForHand(right);
            }
            else
            {
                if (GetWidgetBlock(right))
                {
                    SetWidgetBlock(right, false);
                    RestoreWidgetHoverForHand(right);
                }
            }

            RefreshHighlight();
        }

        private void RefreshHighlight()
        {
            if (Time.time < _armedAt)
                return;

            var on = _cursorOverSkipRight || _cursorOverSkipLeft;
            if (_highlight == null || on == _highlightShown)
                return;
            _highlightShown = on;
            _highlight.Toggle(on);
            _cellLabel?.SetHovered(on);
            if (on)
                Lexting.audio?.Play("Hoverclick_Hard");
        }

        private bool IsCursorOverSkip(bool right) => right ? _cursorOverSkipRight : _cursorOverSkipLeft;

        private bool CursorOverThisCell(bool right)
        {
            if (!IsCellInteractable() || Time.time < _armedAt)
                return false;
            var cursor = right ? HandCursor.rightPosition : HandCursor.leftPosition;
            return CursorOverSkipCell(_cellRenderer.bounds, cursor);
        }

        private static bool GetWidgetBlock(bool right) => right ? _rightBlocksWidget : _leftBlocksWidget;

        private static void SetWidgetBlock(bool right, bool block)
        {
            if (right)
                _rightBlocksWidget = block;
            else
                _leftBlocksWidget = block;
        }

        public static bool CursorOverCell(Bounds bounds, Vector3 cursorWorld) =>
            CursorOverSkipCell(bounds, cursorWorld);

        private static bool CursorOverSkipCell(Bounds bounds, Vector3 cursorWorld)
        {
            if (!CursorWithinHitRange(bounds, cursorWorld))
                return false;

            // Touching 0.052 m keys share a 0.03 m hit slop, so a center hover used to
            // claim every neighbor. Keep the SKIP reach, but only the nearest key wins.
            return IsNearestActiveTutorialCell(bounds, cursorWorld);
        }

        private static bool CursorWithinHitRange(Bounds bounds, Vector3 cursorWorld)
        {
            if (cursorWorld.sqrMagnitude < 1e-8f)
                return false;

            var cube = TwoZoneCubeControllers.Instance?.transform;
            if (cube == null)
                return false;

            // Skip sits below the widget; do not steal hover while the cursor is on the cube stack.
            if (cursorWorld.y > cube.position.y - 0.05f)
                return false;

            var closest = bounds.ClosestPoint(cursorWorld);
            return (cursorWorld - closest).sqrMagnitude <= CursorHitMaxDistance * CursorHitMaxDistance;
        }

        private static bool IsNearestActiveTutorialCell(Bounds bounds, Vector3 cursorWorld)
        {
            var selfDist = (cursorWorld - bounds.ClosestPoint(cursorWorld)).sqrMagnitude;
            var selfCenterDist = (cursorWorld - bounds.center).sqrMagnitude;

            foreach (var skip in Object.FindObjectsByType<TutorialSkipGrabZone>(FindObjectsInactive.Exclude))
            {
                if (skip == null || !skip.isActiveAndEnabled || skip._cellRenderer == null)
                    continue;
                if (BeatsThisCell(skip._cellRenderer.bounds, bounds, cursorWorld, selfDist, selfCenterDist))
                    return false;
            }

            foreach (var button in Object.FindObjectsByType<TutorialPracticeButton>(FindObjectsInactive.Exclude))
            {
                if (button == null || !button.isActiveAndEnabled)
                    continue;
                var renderer = button.GetComponent<MeshRenderer>();
                if (renderer == null || !renderer.enabled)
                    continue;
                if (BeatsThisCell(renderer.bounds, bounds, cursorWorld, selfDist, selfCenterDist))
                    return false;
            }

            return true;
        }

        private static bool BeatsThisCell(
            Bounds other,
            Bounds self,
            Vector3 cursorWorld,
            float selfDist,
            float selfCenterDist)
        {
            if ((other.center - self.center).sqrMagnitude < 1e-10f)
                return false;
            if (!CursorWithinHitRange(other, cursorWorld))
                return false;

            var otherDist = (cursorWorld - other.ClosestPoint(cursorWorld)).sqrMagnitude;
            if (otherDist < selfDist - 1e-8f)
                return true;
            if (otherDist > selfDist + 1e-8f)
                return false;

            var otherCenterDist = (cursorWorld - other.center).sqrMagnitude;
            return otherCenterDist < selfCenterDist - 1e-8f;
        }

        private static void SuspendWidgetHoverForHand(bool right)
        {
            var trigger = right ? TwoZoneCubeController.currentRightTrigger : TwoZoneCubeController.currentLeftTrigger;
            if (trigger is TwoZoneTrigger zone)
                zone.HandleExit(right);
        }

        private static void RestoreWidgetHoverForHand(bool right)
        {
            var controllers = Lexting.controllers;
            if (controllers == null || !controllers.isActiveAndEnabled)
                return;
            var sub = right ? controllers.right : controllers.left;
            if (sub == null || !sub.isActiveAndEnabled)
                return;
            sub.RefreshHoverAfterDragEnded();
        }
    }
}
