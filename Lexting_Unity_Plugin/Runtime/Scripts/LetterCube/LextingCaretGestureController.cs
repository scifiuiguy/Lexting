using SpatialGestureText.LetterCube;
using SpatialGestureText.Streaming;
using SpatialGestureText.Tutorial;
using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using UniRx;
using UniRx.Triggers;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialGestureText
{
    /// <summary>
    /// README 0.5 caret gestures: secondary-pinch (middle–thumb) tap and hold-drag per wrist pose.
    /// Blocked during word-mode / finalization line traces.
    /// </summary>
    public class LextingCaretGestureController : Singleton<LextingCaretGestureController>
    {
        [SerializeField] private float secondaryPinchMaxDistance = 0.095f;
        [SerializeField] private float tapMaxDuration = 0.28f;
        [SerializeField] private float dragEngageHoldSeconds = 0.08f;
        [SerializeField] private float horizontalSpanMeters = 0.2032f;
        [SerializeField] private float wordJumpSpanMeters = 0.127f;
        [SerializeField] private float lineHopMeters = 0.018f;
        [SerializeField] private float bilateralMiddleTipMaxDistance = 0.06f;
        [SerializeField] private float charDeleteRepeatLockSeconds = 0.25f;

        private bool _dragActive;
        private bool _rightHandDrag;
        private int _dragSelectionAnchor;
        private Vector3 _dragOriginWorld;
        private float _pinchDownTime;
        private bool _pinchWasDown;
        private int _lastLineHopStep;
        private int _dragStartLine;
        private float _lastCharDeleteTime;
        private bool _dragEngaged;
        private bool _rightHandPinching;
        private CubeRotationState _pinchPose;
        private bool _bilateralDeleteLatched;
        private float _ignorePinchUntil;
        private bool _letterGrabHeld;

        /// <summary>Cube insert/audio must not fire while caret secondary-pinch is active (non-grab).</summary>
        public static bool SuppressesCubeLetterInsert(bool right)
        {
            if (TutorialPracticeSession.CaretControlBlocked)
                return false;
            if (LextingHandGrabMetrics.IsCaretSecondaryPinchPose(
                    right, LextingHandGrabMetrics.DefaultSecondaryPinchMaxDistance, allowDuringLineTrace: true))
                return true;
            if (Lexting.line(right).isLineTracingActive)
                return false;
            return right ? _cubeSuppressRight : _cubeSuppressLeft;
        }

        private static bool _cubeSuppressRight;
        private static bool _cubeSuppressLeft;

        private void Start()
        {
            this.Wait(() => Lexting.input.Ready(), () =>
            {
                this.UpdateAsObservable().Subscribe(_ => Frame()).AddTo(this);
            });
        }

        /// <summary>Word assembly / finalization — no caret or pinch-driven cube suppress.</summary>
        public static bool CaretGesturesAllowedGlobally()
        {
            // Intro and practice drills append at the end. A mid-string caret made the next
            // correct letter insert early, so the drill rejected it.
            if (TutorialPracticeSession.CaretControlBlocked)
                return false;
            // Pairing is a short code. A stray caret insert scrambled the digits.
            if (StreamRuntime.IsPairing)
                return false;
            if (Lexting.assembler == null || Lexting.finalizer == null)
                return false;
            if (Lexting.assembler.isWordAssemblyActive || Lexting.assembler.isWordScrollActive)
                return false;
            if (Lexting.finalizer.isSpatialListActive)
                return false;
            return true;
        }

        public static bool CaretGesturesAllowed() => CaretGesturesAllowedGlobally();

        private void Frame()
        {
            // Single-letter grab release still looks like a caret pinch, same as word commit.
            // Without this, the caret jumped behind the last digit and the next number inserted in front.
            bool letterGrab = LextingHandGrabMetrics.IsLetterGrabActive(true)
                || LextingHandGrabMetrics.IsLetterGrabActive(false);
            if (_letterGrabHeld && !letterGrab)
                CancelDragAfterWordCommit();
            _letterGrabHeld = letterGrab;

            bool globalAllowed = CaretGesturesAllowedGlobally();
            // Classify pinch even when OpenXR grab started a letter drag line — CancelFalseGrabLineTrace clears it below.
            bool pinchAllowed = globalAllowed && Time.time >= _ignorePinchUntil;
            bool rightPinch = pinchAllowed && MatchesCaretPinch(true) && !ThumbMiddleReleased(true);
            bool leftPinch = pinchAllowed && MatchesCaretPinch(false) && !ThumbMiddleReleased(false);
            // Pairing blocks caret moves, and grab release starts the pinch-ignore window. Still tear
            // down a false line on that release so the assembler cannot delete the digit just typed.
            bool pairing = StreamRuntime.IsPairing;
            bool rightCancel = rightPinch || (pairing && MatchesCaretPinch(true) && !ThumbMiddleReleased(true));
            bool leftCancel = leftPinch || (pairing && MatchesCaretPinch(false) && !ThumbMiddleReleased(false));
            CancelFalseGrabLineTrace(true, rightCancel);
            CancelFalseGrabLineTrace(false, leftCancel);
            _cubeSuppressRight = rightPinch;
            _cubeSuppressLeft = leftPinch;

            if (!globalAllowed)
            {
                EndDragIfActive(clearPinchState: true);
                _cubeSuppressRight = false;
                _cubeSuppressLeft = false;
                _pinchWasDown = false;
                return;
            }

            // Only the hand that started the drag can keep it alive. The other hand's resting
            // thumb–middle distance otherwise reads as a pinch and the caret never releases.
            bool pinchDown = _dragActive
                ? (_rightHandDrag ? rightPinch : leftPinch)
                : (rightPinch || leftPinch);

            if (!pinchDown)
            {
                // A release inside the tap window is the arrow key, even if the hold timer already
                // passed the old 0.08s drag start. That start flashed SHIFT and ate palm-up.
                if (_pinchWasDown && !_dragEngaged && Time.time - _pinchDownTime <= tapMaxDuration)
                    FireTapArrow(_rightHandPinching);
                if (_pinchWasDown || _dragEngaged || _dragActive)
                    EndDragIfActive(clearPinchState: true);
                if (TryBilateralMiddleCharDelete())
                    return;
                _pinchWasDown = false;
                return;
            }

            if (!_pinchWasDown)
            {
                _pinchDownTime = Time.time;
                _dragEngaged = false;
                _rightHandPinching = rightPinch && !leftPinch ? true : !rightPinch && leftPinch ? false : Lexting.rhRotState != CubeRotationState.relax;
                _rightHandDrag = _rightHandPinching;
                _pinchPose = Lexting.rotState(_rightHandPinching);
            }
            else if (!_dragEngaged && Time.time - _pinchDownTime > Mathf.Max(dragEngageHoldSeconds, tapMaxDuration))
            {
                // Drag starts only after the quick-release window. Overlap made every palm-up tap a SHIFT drag.
                _dragEngaged = true;
                BeginDrag(_rightHandDrag);
            }

            if (_dragEngaged && _dragActive)
                UpdateDrag(_rightHandDrag);

            _pinchWasDown = true;
        }

        /// <summary>Grab release often still looks like a pinch. Ignore it so the caret stays after the letter or word.</summary>
        public void CancelDragAfterWordCommit()
        {
            _ignorePinchUntil = Time.time + 0.45f;
            _pinchWasDown = false;
            _dragEngaged = false;
            _dragActive = false;
            _bilateralDeleteLatched = true;
            ToggleKeyHandler.Instance?.SetCaretGestureOverlay(false, false);
        }

        private static bool ThumbMiddleReleased(bool right)
        {
            var hand = Lexting.input.hand(right);
            if (!hand.middleTip.Ready() || !hand.thumbTip.Ready())
                return false;
            return Vector3.Distance(hand.middleTip.position, hand.thumbTip.position) > 0.04f;
        }

        private bool MatchesCaretPinch(bool right) =>
            LextingHandGrabMetrics.IsCaretSecondaryPinchPose(
                right, secondaryPinchMaxDistance, allowDuringLineTrace: true);

        /// <summary>OpenXR palm grab during thumb–middle pinch can start letter drag; tear it down so caret tap/drag can run.</summary>
        private static void CancelFalseGrabLineTrace(bool right, bool caretPinch)
        {
            if (!caretPinch)
                return;
            var dragLine = Lexting.line(right);
            if (dragLine == null || !dragLine.isLineTracingActive)
                return;
            dragLine.ResetStateToIdle(refreshExternalState: true);
        }

        private void BeginDrag(bool right)
        {
            _dragActive = true;
            _rightHandDrag = right;
            _dragOriginWorld = DragSampleWorld(right);
            _lastLineHopStep = 0;
            Lexting.printer.BeginGestureCaretDragSession();
            if (Lexting.printer.TryGetPrimaryField(out var field))
            {
                _dragSelectionAnchor = Lexting.printer.EffectiveCaretIndex();
                if (field.text != Lexting.printer.CurrentOutputValue)
                    field.text = Lexting.printer.CurrentOutputValue;
                LextingCaretLayout.EnsureTextGenerator(field);
                int lineProbe = _dragSelectionAnchor;
                int len = field.text?.Length ?? 0;
                if (len > 0 && lineProbe >= len)
                    lineProbe = len - 1;
                _dragStartLine = LextingCaretLayout.DetermineCharacterLine(
                    lineProbe, field.textComponent.cachedTextGenerator);
            }
            ApplyModifierOverlay(right);
        }

        private void EndDragIfActive(bool clearPinchState = false)
        {
            _dragEngaged = false;
            if (!_dragActive)
                return;
            _dragActive = false;
            ToggleKeyHandler.Instance?.SetCaretGestureOverlay(false, false);
        }

        private void ApplyModifierOverlay(bool right)
        {
            var pose = Lexting.rotState(right);
            bool shift = pose == CubeRotationState.supinate;
            bool ctrl = pose == CubeRotationState.pronate;
            if (pose == CubeRotationState.forward)
            {
                shift = true;
                ctrl = true;
            }
            ToggleKeyHandler.Instance?.SetCaretGestureOverlay(shift, ctrl);
        }

        private void UpdateDrag(bool right)
        {
            ApplyModifierOverlay(right);
            var pose = Lexting.rotState(right);
            var cube = Lexting.controller(right).transform;
            var delta = DragSampleWorld(right) - _dragOriginWorld;
            float alongX = Vector3.Dot(delta, cube.right);
            float alongY = Vector3.Dot(delta, cube.up);

            if (!Lexting.printer.TryGetPrimaryField(out var field))
                return;
            LextingCaretLayout.EnsureTextGenerator(field);

            if (pose == CubeRotationState.pronate || pose == CubeRotationState.forward)
            {
                string text = field.text ?? "";
                int origin = Mathf.Clamp(_dragSelectionAnchor, 0, text.Length);
                int target = WordJumpIndex(text, origin, alongX);
                if (pose == CubeRotationState.forward)
                    target = WordJumpOnLine(field, text, target, alongY);
                // Palm-down moves the caret. Palm-forward highlights every character the hop crosses.
                Lexting.printer.ApplyCaretDragToIndex(target, pose == CubeRotationState.forward, _dragSelectionAnchor);
                return;
            }

            int hopY = Mathf.RoundToInt(alongY / lineHopMeters);
            _lastLineHopStep = hopY;
            int lineIndex = Mathf.Max(0, _dragStartLine - hopY);
            int caretIndex = CaretIndexFromHandDelta(field, lineIndex, alongX, horizontalSpanMeters);
            bool selecting = pose == CubeRotationState.supinate;
            Lexting.printer.ApplyCaretDragToIndex(caretIndex, selecting, _dragSelectionAnchor);
        }

        /// <summary>Word starts across the 5″ span. Zero hand delta stays on the pinch-down caret.</summary>
        private int WordJumpIndex(string text, int origin, float alongX)
        {
            int steps = Mathf.Clamp(Mathf.RoundToInt(alongX / wordJumpSpanMeters * 16f), -32, 32);
            int target = origin;
            if (steps > 0)
            {
                for (int i = 0; i < steps; i++)
                    target = LextingCaretLayout.NextWordBoundary(text, target);
            }
            else if (steps < 0)
            {
                for (int i = 0; i < -steps; i++)
                    target = LextingCaretLayout.PreviousWordBoundary(text, target);
            }
            return target;
        }

        /// <summary>Palm-forward also changes line, then sits on the word start there.</summary>
        private int WordJumpOnLine(InputField field, string text, int target, float alongY)
        {
            int hops = Mathf.RoundToInt(alongY / lineHopMeters);
            if (hops > 0)
            {
                for (int i = 0; i < hops; i++)
                    target = LextingCaretLayout.LineUpCharacterPosition(field, target, false);
            }
            else if (hops < 0)
            {
                for (int i = 0; i < -hops; i++)
                    target = LextingCaretLayout.LineDownCharacterPosition(field, target, false);
            }
            return LextingCaretLayout.WordStartAtCaret(text, target);
        }

        /// <summary>
        /// Character steps from the caret at pinch-down. Re-hitting the line from a normalized X
        /// landed several characters before the post-word caret (the trailing space has no glyph).
        /// </summary>
        private int CaretIndexFromHandDelta(InputField field, int lineIndex, float alongX, float fullSpanMeters)
        {
            LextingCaretLayout.LineCaretRange(field, _dragStartLine, out int startFirst, out int startLast);
            int origin = Mathf.Clamp(_dragSelectionAnchor, startFirst, startLast);
            int slots = Mathf.Max(1, startLast - startFirst);
            float span = Mathf.Max(0.01f, fullSpanMeters);
            // fullSpanMeters is the hand travel that covers the whole line, so a full left drag reaches the first character.
            int delta = Mathf.RoundToInt(alongX / span * slots);
            int lineCount = field.textComponent.cachedTextGenerator.lineCount;
            lineIndex = lineCount == 0 ? 0 : Mathf.Clamp(lineIndex, 0, lineCount - 1);
            LextingCaretLayout.LineCaretRange(field, lineIndex, out int first, out int last);
            return Mathf.Clamp(first + (origin - startFirst) + delta, first, last);
        }

        private Vector3 DragSampleWorld(bool right)
        {
            var hand = Lexting.input.hand(right);
            return hand.middleTip.Ready() ? hand.middleTip.position : hand.wrist.position;
        }

        private void FireTapArrow(bool right)
        {
            var pose = _pinchPose;
            ArrowKey key;
            if (pose == CubeRotationState.pronate)
                key = ArrowKey.down;
            else if (pose == CubeRotationState.supinate)
                key = ArrowKey.up;
            else if (pose == CubeRotationState.forward)
            {
                float side = CursorSideInCube(right);
                key = side < 0.5f ? ArrowKey.left : ArrowKey.right;
                Lexting.printer.ApplyCaretArrowStep(key, shift: false, ctrl: false, shiftCtrlWord: true);
                return;
            }
            else
            {
                float side = CursorSideInCube(right);
                key = side < 0.5f ? ArrowKey.left : ArrowKey.right;
            }
            Lexting.printer.ApplyCaretArrowStep(key, shift: false, ctrl: false, shiftCtrlWord: false);
        }

        /// <summary>
        /// Same left/right split as the 2x2x2 hover grid: dot of the cursor against this cube's right axis.
        /// Zone pivots sit off the cube origin, so one hand's triggers all fell on a single side.
        /// </summary>
        private float CursorSideInCube(bool right)
        {
            var cube = Lexting.controller(right);
            if (cube == null)
                return 0.5f;
            Vector3 cursor = right ? HandCursor.rightPosition : HandCursor.leftPosition;
            if (cursor.sqrMagnitude < 1e-8f)
                return 0.5f;
            float along = Vector3.Dot(cursor - cube.transform.position, cube.transform.right);
            return along <= 0f ? 0.25f : 0.75f;
        }

        private bool TryBilateralMiddleCharDelete()
        {
            if (!CaretGesturesAllowed())
                return false;
            // Dual-hand letter grabs can read as middle tips touching. That deleted "t" and
            // then "h" while the fists were still closed, before word mode could start.
            if (LextingHandGrabMetrics.IsLetterGrabActive(true)
                || LextingHandGrabMetrics.IsLetterGrabActive(false)
                || Lexting.handState(true) == HandGestureState.Insert
                || Lexting.handState(false) == HandGestureState.Insert)
                return false;
            // Insert can drop for a few frames while the fist still looks closed. The drag
            // line is still the letter grab, and 202 kept that key by blocking this delete.
            if ((Lexting.rhLine != null && Lexting.rhLine.isLineTracingActive)
                || (Lexting.lhLine != null && Lexting.lhLine.isLineTracingActive))
                return false;
            // 216 ignored BackWord after release, and each key still vanished on the PC.
            // Opening the fists can bring the middle tips together and delete that character.
            // Keep the during-grab block above; this only covers the opening after it.
            if (Lexting.printer != null && Lexting.printer.StreamingReleaseSettling())
                return false;
            var r = Lexting.input.rightHand;
            var l = Lexting.input.leftHand;
            // A dropped joint read must not clear the latch. That retriggered delete on the next frame
            // and walked the index away from the bar, so later deletes hit characters in the middle.
            if (!r.middleTip.Ready() || !l.middleTip.Ready())
                return _bilateralDeleteLatched;
            float tipDist = Vector3.Distance(r.middleTip.position, l.middleTip.position);
            if (tipDist > Mathf.Max(0.12f, bilateralMiddleTipMaxDistance * 2f))
                _bilateralDeleteLatched = false;
            if (tipDist > bilateralMiddleTipMaxDistance)
                return false;
            if (_bilateralDeleteLatched || Time.time - _lastCharDeleteTime < charDeleteRepeatLockSeconds)
                return true;
            float wristSep = Vector3.Distance(WristSampleWorld(true), WristSampleWorld(false));
            // Reject bad joint reads: tips “touching” while wrists stay far apart (common during cube word mode).
            if (wristSep > Mathf.Max(0.45f, tipDist * 7f))
                return false;
            _bilateralDeleteLatched = true;
            _lastCharDeleteTime = Time.time;
            Lexting.printer.DeleteSelectionOrBackspaceChar();
            return true;
        }

        private static Vector3 WristSampleWorld(bool right)
        {
            var hand = Lexting.input.hand(right);
            if (hand.trackingWrist.Ready())
                return hand.trackingWrist.position;
            if (hand.wrist.Ready())
                return hand.wrist.position;
            return hand.middleTip.Ready() ? hand.middleTip.position : Vector3.zero;
        }
    }
}