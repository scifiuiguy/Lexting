using SpatialGestureText.Debugging;
using SpatialGestureText.Hotkeys;
using SpatialGestureText.Input;
using SpatialGestureText.Interfaces;
using SpatialGestureText.LetterCube;
using SpatialGestureText.Streaming;
using SpatialGestureText.Tutorial;
using SpatialGestureText.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using static SpatialGestureText.Hotkeys.LextingHotkeyManager;

namespace SpatialGestureText.TwoZoneCube
{
    /// <summary>
    /// A single trigger among a collection of triggers in a two-by-two-by-two grid pattern
    /// </summary>
	public class TwoZoneTrigger : MonoBehaviour, ITrigger
    {
        #region vars
        #region public vars
        [HideInInspector] public TwoZoneCubeControllers controllerParent;

        public IController controller { get; set; }

        /// <summary>
        /// The half of the controller dedicated to just this hand
        /// </summary>
        [HideInInspector]
        public TwoZoneCubeController subcontroller;

        /// <summary>
        /// the hard-coded index representing spatial location of this trigger in the UI
        /// </summary>
        [SerializeField] public int index;

        public int Index {
            get {
                return index;
            }
        }

        /// <summary>
        /// the most recently hovered letter
        /// </summary>
        public static string currentRightHighlightedLetter = "", currentLeftHighlightedLetter = "";
        public static string currentHighlightedLetter(bool right) => right ? currentRightHighlightedLetter : currentLeftHighlightedLetter;

        /// <summary>
        /// Has this trigger been toggled to a visibly highlighted color different from its neutral color?
        /// </summary>
        public bool isHighlightedByRight { get; set; }
        public bool isHighlightedByLeft { get; set; }

        /// <summary>
        /// Is that hand currently hovering inside this trigger? Note that this is different from isHighlighted 
        /// because up to two zones per hand can be highlighted during word assembly mode, but only one per hand
        /// can be hovered.
        /// </summary>
        public bool isHoveredByRight { get; set; }
        public bool isHoveredByLeft { get; set; }

        public bool IsReady() => this.Ready();

        public Transform center => transform;

        public bool IsCenter => transform.name.Equals("CenterZone");

        public bool IsHotkey => IsCenter && _matrixStateIndexOffset == 0
            && ((_right && Lexting.rhRotState == CubeRotationState.relax) || (!_right && Lexting.lhRotState == CubeRotationState.relax));

        public bool IsCapsFirst => IsCenter && _matrixStateIndexOffset == 0
            && ((_right && Lexting.rhRotState == CubeRotationState.pronate) || (!_right && Lexting.lhRotState == CubeRotationState.pronate));

        public bool IsMatrixState => IsCenter
            && ((_right && Lexting.rhRotState == CubeRotationState.supinate) || (!_right && Lexting.lhRotState == CubeRotationState.supinate));

        public bool IsAlpha => !(IsHotkey || IsCapsFirst || IsMatrixState) && _matrixStateIndexOffset == 0;

        /// <summary>
        /// A string representation of the matrix display state from the hotkey manager (specifies whether matrix is alpha, #s, or special)
        /// </summary>
        public string matrixDisplayState { get; set; }
        #endregion public vars
        #region private vars

        /// <summary>
        /// True when this trigger belongs to the right-hand subcontroller.
        /// Assigned only by <see cref="TwoZoneCubeController"/> before <see cref="Init"/>; false when <see cref="subcontroller"/> is unset.
        /// </summary>
        private bool _right => subcontroller != null && subcontroller.IsRight;

        /// <summary>
        /// controls bump-scale when trigger activates
        /// </summary>
        private TwoZoneTriggerScaler _scaler;

        /// <summary>
        /// refreshes text display of this trigger's letter based upon user hand rotation input
        /// </summary>
        private LetterSwitcher _letterSwitcher;

        /// <summary>
        /// highlighted mesh that signifies hover for this trigger when visible
        /// </summary>
        private TwoZoneTriggerHighlight _highlight;

        /// <summary>
        /// Cached rotation state of the current hand
        /// </summary>
        private CubeRotationState _currentRotationState => Lexting.rotState(_right);

        /// <summary>
        /// Cached rotation state of the non-current hand
        /// </summary>
        private CubeRotationState _otherRotationState => Lexting.rotState(!_right);

        /// <summary>
        /// Cached current highlight state store at time of latest highlight change.
        /// If right hand just entered or exited, this is isHighlightedByRight, 
        /// otherwise it is isHighlightedByLeft.
        /// </summary>
        private bool _isHighlighted => (_right) ? isHighlightedByRight : isHighlightedByLeft;

        /// <summary>
        /// Cached current hover state at time of latest hover change. If right hand just entered or exited,
        /// this is isHoveredByRight, otherwise it is isHoveredByLeft.
        /// </summary>
        private bool _isHovered => (_right) ? isHoveredByRight : isHoveredByLeft;

        /// <summary>
        /// The drag handler assigned to this trigger's subcontroller (either right or left)
        /// </summary>
        private CubeDragLineVisualizer _dragLine => Lexting.line(_right);

        
        private static int _currentRightStartingIndex;

        private static int _currentLeftStartingIndex;

        /// <summary>Pose letter on the grab-start cell, captured when tracing begins.</summary>
        private static string _currentRightStartingLetter = "";

        private static string _currentLeftStartingLetter = "";

        /// <summary>
        /// if right hand just activated this trigger, this is currentRightHighlightedLetter, otherwise currentLeftHighlightedLetter
        /// </summary>
        private string _currentHighlightedLetter {
            get {
                return (_right) ? currentRightHighlightedLetter : currentLeftHighlightedLetter;
            }
            set {
                if (_right) currentRightHighlightedLetter = value;
                else currentLeftHighlightedLetter = value;
            }
        }

        private string _audioSourceName;

        /// <summary>
        /// if true, this trigger is able to show x or z when user gestures forward palm pose
        /// </summary>
        private bool _hasOverflow => index <= 1;

        /// <summary>
        /// An offset to shift the available chars for this zone into the subset appropriate for the current matrix type
        /// e.g. offset is 0 if matrix state is "Alpha" and offset is 3 if matrix state is "Numbers"
        /// </summary>
        private int _matrixStateIndexOffset = 0;

        /// <summary>Two-zone index where single-hand drag began (word assembly); used to keep start cell highlighted for the whole drag.</summary>
        private static int _dragStartTwoZoneIndexRight = -1, _dragStartTwoZoneIndexLeft = -1;

        #endregion private vars
        #endregion vars

        #region init
        private void Awake()
        {
            matrixDisplayState = "->Numbers";
            index = transform.parent.GetSiblingIndex();
            _scaler = transform.GetComponentInParent<TwoZoneTriggerScaler>();
            this.Ch(ref _letterSwitcher, ref _highlight);
            controller = LextingController.Instance;
        }

        /// <summary>
        /// Called by <see cref="TwoZoneCubeController"/> after assigning <see cref="subcontroller"/>.
        /// Waits until that ref is non-null (same-frame or next) before subscribing, per parent/child contract (QA-M3-047).
        /// </summary>
        public void Init()
        {
            this.Wait(() => subcontroller != null, RegisterAllEventsAndActions);
        }

        /// <summary>
        /// Re-resolve view components if <see cref="Awake"/> did not find them (e.g. hierarchy timing).
        /// </summary>
        private void EnsureViewComponents()
        {
            if (_letterSwitcher == null || _highlight == null)
                this.Ch(ref _letterSwitcher, ref _highlight);
        }
        #endregion init

        #region event handlers
        private void RegisterAllEventsAndActions()
        {
            this.GetGestures(
                (right, current, previous) => {/*trigger state*/},
                (right, current, previous) =>
                {// rotation state
                    if (right != _right || !_isHovered) return;
                    // A cell that missed HandleExit can stay hovered. Pronating for L then
                    // also ran the U cell and wrote P, so toll previewed as topl/tolp.
                    if (!IsCurrentTriggerForHand()) return;

                    if (current == CubeRotationState.forward && !_hasOverflow)
                        return;
                    else
                    {
                        EnsureViewComponents();
                        if (_letterSwitcher == null) return;
                        if (current == CubeRotationState.forward && _hasOverflow)
                            _currentHighlightedLetter = _letterSwitcher.LetterForRotation(current, _matrixStateIndexOffset);
                        else
                        {
                            if (IsHotkey)
                                _currentHighlightedLetter = "HotKey";
                            else if (IsCapsFirst)
                                _currentHighlightedLetter = "Caps_1st";
                            else if (IsMatrixState)
                                _currentHighlightedLetter = matrixDisplayState;
                            else if ((int)current <= 3)
                                // Numbers/special used to blank the highlight here because IsAlpha is false.
                                // A grab that also rotates then inserted "" and the pairing digit never stuck.
                                _currentHighlightedLetter = _letterSwitcher.LetterForRotation(current, _matrixStateIndexOffset);
                        }
                        UpdateWordAssembler();
                    }
                }
            );

            this.Subscribe(Lexting.hotkeys.OnMatrixDisplayStateChanged, (newMatrixState) => {
                _matrixStateIndexOffset = newMatrixState switch
                {
                    MatrixDisplayState.alpha => 0,
                    MatrixDisplayState.numbers => 3,
                    MatrixDisplayState.special => 6,
                    _ => throw new NotImplementedException()
                };

                if (!IsMatrixState) return;
                matrixDisplayState = newMatrixState switch
                {
                    MatrixDisplayState.alpha => "->Numbers",
                    MatrixDisplayState.numbers => "->Special",
                    MatrixDisplayState.special => "->Alpha",
                    _ => throw new NotImplementedException()
                };
            });
        }

        /// <summary>
        /// A helper for both regular TriggerEnter and ReturnTriggerEnterMethods
        /// </summary>
        public void HandleTriggerEnter(bool right)
        {
            //if (TwoZoneGrabState.firstReady(_right) && IsCenter)
            //{
            //    LogOutputReceiver.Instance.Log("Just dragged into center... ignoring hover.");
            //    return; // skip center zone if dragging into it from elsewhere
            //}

            // WaitUntil always slips a frame, even when the parent already assigned this cube.
            // Fast drags then released before the 3rd/4th letter landed in the grab.
            WhenSubcontrollerReady(() =>
            {
                if (right != subcontroller.IsRight) return;
                EnsureViewComponents();
                _highlight?.Toggle(true);
                _letterSwitcher?.ToggleMaterial(true);
                UpdateHoverEntryState();
                UpdateWordAssembler();
                UpdateFinalizer();
                _audioSourceName = IsCenter ? "Hoverclick_Hard" : "Hoverclick_Soft";
                Lexting.audio.Play(_audioSourceName);
            });
        }

        /// <summary>
        /// Since a point cursor just exited this trigger, update the word assembler if word entry mode is active.
        /// </summary>
        /// <param name="right">if true, right hand just exited this zone, otherwise left did</param>
        public void HandleExit(bool right)
        {
            WhenSubcontrollerReady(() =>
            {
                if (right != subcontroller.IsRight) return;
                // Hover can remain after highlight was cleared. Returning here left U hovered,
                // and the next pronate wrote P into a word that never visited that node.
                if (!_isHovered && !_isHighlighted) return;

                // Line trace: leaving drag-start for another cell — keep start highlight (destinations clear on exit).
                // Applies to single- and two-hand drags; do not require the other hand idle (that broke two-hand).
                int startIdx = _right ? _dragStartTwoZoneIndexRight : _dragStartTwoZoneIndexLeft;
                int destIdx = _right ? TwoZoneCubeController.currentRightTriggerIndex : TwoZoneCubeController.currentLeftTriggerIndex;
                if (_dragLine.isLineTracingActive && startIdx >= 0 && index == startIdx && destIdx != startIdx)
                {
                    UpdateHoverExitState();
                    return;
                }

                bool wasCurrent = IsCurrentTriggerForHand();
                ResetProperties();
                UpdateHoverExitState();
                if (wasCurrent)
                    _currentHighlightedLetter = "";
            });
        }
        #endregion event handlers

        #region helper methods
        private void UpdateHoverEntryState()
        {
            EnsureViewComponents();
            if (_letterSwitcher == null) return;

            if (_right)
            {
                isHighlightedByRight = true;
                isHoveredByRight = true;
            }
            else
            {
                isHighlightedByLeft = true;
                isHoveredByLeft = true;
            }

            _currentHighlightedLetter = LetterForCurrentPose() ?? "";
             
           // Debug.Log($"TwoZoneTrigger {_right} _currentHighlightedLetter: {_currentHighlightedLetter}");
            //if (right && (int)SpatialGestureInput.Instance.currentRightRotationState <= 2)
            //    _currentHighlightedLetter = _letterSwitcher.letters[(int)SpatialGestureInput.Instance.currentRightRotationState];
            //else if (!right && (int)SpatialGestureInput.Instance.currentLeftRotationState <= 2)
            //    _currentHighlightedLetter = _letterSwitcher.letters[(int)SpatialGestureInput.Instance.currentLeftRotationState];
        }

        private void UpdateHoverExitState()
        {
            isHoveredByRight = false;
            isHoveredByLeft = false;
        }

        public void ResetTrigger()
        {
            ResetTrigger(false);
        }

        public void ResetTrigger(bool forceClearVisuals)
        {
            // WaitUntil always slips a frame. Drag-end re-hover then ran first, and this
            // reset landed afterward and cleared the node the hand was still on. The next
            // grab could print o, but o→c on that same node never reached the preview.
            WhenSubcontrollerReady(() =>
            {
                var controllers = LextingController.Instance as TwoZoneCubeControllers;
                if (controllers == null || !controllers.isActiveAndEnabled)
                {
                    ResetProperties();
                    if (forceClearVisuals)
                        ClearDragStartIndexForHand();
                    return;
                }

                var activeTrigger = _right ? controllers.currentRightTrigger : controllers.currentLeftTrigger;
                if (!forceClearVisuals && activeTrigger != null && activeTrigger.Index == index)
                    return;
                ResetProperties();
                if (forceClearVisuals)
                    ClearDragStartIndexForHand();
            });
        }

        private void ClearDragStartIndexForHand()
        {
            if (subcontroller == null) return;
            if (_right)
                _dragStartTwoZoneIndexRight = -1;
            else
                _dragStartTwoZoneIndexLeft = -1;
        }

        private void ResetProperties()
        {
            _highlight?.Toggle(false);
            _letterSwitcher?.ToggleMaterial(false);
            isHighlightedByRight = false;
            isHighlightedByLeft = false;
            // Reset used to clear highlight only. Hover stayed true, so a later pronate
            // still treated this cell as live and could overwrite the current letter.
            isHoveredByRight = false;
            isHoveredByLeft = false;
        }

        private bool IsCurrentTriggerForHand()
        {
            var current = _right
                ? TwoZoneCubeController.currentRightTrigger
                : TwoZoneCubeController.currentLeftTrigger;
            return current == this;
        }

        #region Word Assembly Helpers

        /// <summary>
        /// Refreshes the assembler's state based on fresh trigger input
        /// </summary>
        public void UpdateWordAssembler()
        {
            var tm = TutorialManager.Instance;
            if (tm != null && tm.IsSingleLetterTutorialTypingStep)
                return;
            // Pairing is a digit code. Return-to-start would delete the digit that was just typed.
            if (StreamRuntime.IsPairing)
                return;

            if (!IsCurrentTriggerForHand())
                return;

            // Use this cell's pose, not the shared hand letter. A stale hovered cell
            // could rewrite that shared letter after this cell had already chosen L.
            var letter = LetterForCurrentPose() ?? "";
            if (_dragLine.isLineTracingActive && letter.Length == 1)
            {
                _currentHighlightedLetter = letter;
                if (TwoZoneGrabState.firstReady(_right)) // Is this not the first letter to be submitted for this hand?
                {
                    if (!TwoZoneGrabState.first(_right).Equals(letter)) // if the next letter isn't the same...
                        Lexting.assembler.AddLetter(_right, letter);
                    else if (TwoZoneGrabState.compSingleReady(_right))                     // if it is, the hand just returned to start...
                    {
                        // A one-character streamed key has no second letter to take back.
                        // Return-to-start here deleted that key while the fist was still closed.
                        // A real one-hand drag has already appended the second letter.
                        var streamed = Lexting.printer != null ? Lexting.printer.CurrentOutputValue : null;
                        if (Lexting.printer == null
                            || !Lexting.printer.streamTextToPc
                            || (streamed?.Length ?? 0) > 1
                            || (Lexting.assembler != null && Lexting.assembler.isWordAssemblyActive))
                            Lexting.assembler.SubtractLetter(_right);
                    }
                    else if (Lexting.assembler.isWordAssemblyActive
                        && TwoZoneGrabState.firstReady(!_right)
                        && TwoZoneGrabState.secondReady(!_right))
                        Lexting.assembler.AddLetter(_right, letter);
                }
                else Lexting.assembler.AddLetter(_right, letter);

                _dragLine.currentTwoZoneIndex = index;
            }
        }

        private void UpdateFinalizer()
        {
            if (Lexting.finalizer.isSpatialListActive)
            {
                if (!_right)
                { 
                    if (IsAlpha)
                        Lexting.finalizer.SelectWord(index);
                }
                else Lexting.finalizer.SelectPunctuation(index);
            }
        }

        #endregion Word Assembly Helpers

        public void SetStartingIndex(bool right)
        {
            // Capture the grab-time letter now. Release flush used to re-read this cell's
            // pose later, so a CAPS_1ST palm recovery that left the cursor on U wrote Uh.
            var startLetter = LetterForCurrentPose() ?? "";
            if (right)
            {
                _currentRightStartingIndex = TwoZoneCubeController.currentRightTriggerIndex;
                _dragStartTwoZoneIndexRight = _currentRightStartingIndex;
                _currentRightStartingLetter = startLetter;
            }
            else
            {
                _currentLeftStartingIndex = TwoZoneCubeController.currentLeftTriggerIndex;
                _dragStartTwoZoneIndexLeft = _currentLeftStartingIndex;
                _currentLeftStartingLetter = startLetter;
            }
        }

        public static int StartingIndex(bool right) =>
            right ? _currentRightStartingIndex : _currentLeftStartingIndex;

        public static string StartingLetter(bool right) =>
            right ? _currentRightStartingLetter : _currentLeftStartingLetter;

        /// <summary>Letter under this cell for the current wrist pose, without waiting for hover enter.</summary>
        public string LetterForCurrentPose()
        {
            EnsureViewComponents();
            if (IsHotkey)
                return "HotKey";
            if (IsCapsFirst)
                return "Caps_1st";
            if (IsMatrixState)
                return matrixDisplayState;
            if (_letterSwitcher == null)
                return _currentHighlightedLetter ?? "";
            if (_currentRotationState == CubeRotationState.forward && _hasOverflow)
                return _letterSwitcher.LetterForRotation(_currentRotationState, _matrixStateIndexOffset);
            var letters = _letterSwitcher.letters;
            if (letters == null || letters.Count == 0)
                return _currentHighlightedLetter ?? "";
            int slot = (int)_currentRotationState <= 2
                ? (int)_currentRotationState + _matrixStateIndexOffset
                : 1;
            if (slot < 0 || slot >= letters.Count)
                return _currentHighlightedLetter ?? "";
            return letters[slot];
        }

        private void WhenSubcontrollerReady(UnityAction action)
        {
            if (subcontroller != null)
                action();
            else
                this.Wait(() => subcontroller != null, action);
        }

        public void ToggleHighlightOn(bool right)
        {
            this.Wait(() => subcontroller != null, () =>
            {
                if (right != subcontroller.IsRight) return;
                EnsureViewComponents();
                _highlight?.Toggle(true);
            });
        }

        public void Bump(UnityAction callback)
        {
            _scaler?.Bump(callback);
        }
        #endregion helper methods

        #region Unit Tests

        #endregion Unit Tests
    }
}
