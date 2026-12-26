using SpatialGestureText;
using SpatialGestureText.Hotkeys;
using SpatialGestureText.Input;
using SpatialGestureText.Interfaces;
using SpatialGestureText.LetterCube;
using SpatialGestureText.Tutorial;
using SpatialGestureText.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SpatialGestureText.TwoZoneCube
{
    /// <summary>
    /// A controller for either the right or left hand of the two-zone cube controller,
    /// which enables that hand to drive character entry via zone triggers in a 2x2x2 grid formation.
    /// </summary>
    public class TwoZoneCubeController : MonoBehaviour
    {
        #region private vars
        /// <summary>
        /// if true, the right hand operates this cube, otherwise left
        /// </summary>
        [SerializeField] private bool _right;
        public bool IsRight => _right;
        

        public TwoZoneCharacterDisplayHandler charDisplayHandler;
        
        private Vector3 _currentHandDirection;

        /// <summary>
        /// cached ref of either right or left current upon status change
        /// </summary>
        private string _currentHighlightedLetter;

        /// <summary>
        /// cached ref to either right or left drag line visualizer upon status change
        /// </summary>
        private CubeDragLineVisualizer _currentDragLineVisualizer;

        /// <summary>
        /// cached ref to the drag line visualizer that is opposite of current
        /// </summary>
        private CubeDragLineVisualizer _otherDragLineVisualizer;

        /// <summary>
        /// converts a 3-axis index to a 1-axis index, which enables the convenience of handling
        /// the elements of a 2x2x2 grid as though they're elements in a simply array
        /// </summary>
        private int[][][] _conversionGrid = new int[][][] {
                                                new int[2][] {new int[2] { 4, 6 }, new int[2] { 2, 0 }},
                                                new int[2][] {new int[2] { 5, 7 }, new int[2] { 3, 1 }}
                                            };

        private ITrigger[] _triggers;

        private bool _pcMouseActive;

        /// <summary>
        /// cached ref of either right or left current at time of status change
        /// </summary>
        private ITrigger _currentTrigger;

        private struct InsertParams
        {
            public bool right;
            public ITrigger currentTrigger;
            public string currentHighlightedLetter;
            public CubeRotationState currentRotationState;
            public CubeDragLineVisualizer currentDragHandler;
        }

        /// <summary>
        /// A cache of the parameters sent to the InsertNewLetter method. We store these in a temp cache if the insert method attempts
        /// to execute while a hotkey is also potentially about to execute
        /// </summary>
        private InsertParams _temporaryParamCache;

        /// <summary>
        /// Delays insert of the first inserted char while hands are positioned for a potential hotkey insertion, so that if 
        /// the hotkey gets inserted within a time threshold after letter insertion began, the letter insertion is cancelled
        /// in favor of the hotkey. Vice versa, if the hotkey fails to execute, the letter insertion goes through with a slight delay.
        /// </summary>
        private IDisposable _insertionDelay;

        /// <summary>Guards duplicate OnStateChanged listeners (Quest logcat showed 3× insert per grab).</summary>
        private static int _insertDedupeFrame = -1;
        private static bool _insertDedupeRight;
        private static string _insertDedupeLetter;
        private static int _releaseDedupeFrame = -1;
        private static bool _releaseDedupeRight;

        private bool _isMatrixState => _currentHighlightedLetter.Equals("->Alpha") || _currentHighlightedLetter.Equals("->Numbers") || _currentHighlightedLetter.Equals("->Special");
        /// <summary>Center-key quick tap / hotkey drag (shared across left/right subcontrollers).</summary>
        private static bool _hotkeyQuickPressPending;
        private static bool _hotkeyQuickPressPromoted;
        private static bool _hotkeyQuickPressChord;
        private static bool _hotkeyQuickPressHandIsRight;
        private static int _hotkeyQuickPressArmedFrame = -1;
        private static float _hotkeyQuickPressArmedTime = -1f;
        /// <summary>Ignore a release that arrives with the grab. A real quick tap is still short, but not one tracking frame.</summary>
        private const float HotkeyQuickPressMinHoldSeconds = 0.12f;
        #endregion private vars

        #region public vars
        public static int currentRightTriggerIndex, currentLeftTriggerIndex;
        public static ITrigger currentRightTrigger, currentLeftTrigger;

        public int currentTriggerIndex;

        public bool inBounds;
        #endregion public vars

        #region init
        private void Awake()
        {
            this.ChsFE(ref _triggers, (trigger) => {
                (trigger as TwoZoneTrigger).subcontroller = this;
                (trigger as TwoZoneTrigger).Init();
            });
            charDisplayHandler = GetComponentInChildren<TwoZoneCharacterDisplayHandler>();
            charDisplayHandler.controller = this;
            RegisterAllEventsAndActions();
        }

        private void Start()
        {
#if UNITY_EDITOR
            this.WaitS(1, () => Lexting.controllers.ControllerActivated.I(true));
#endif
        }
        #endregion init

        #region event handlers
        private bool _checkingActivity;
        private void RegisterAllEventsAndActions()
        {
            this.Subscribe(Lexting.hotkeys.OnHotkey, (hotkeySuccess)=> 
            {
                if (!Lexting.hotkeys.isHotkeyAvailable) return;
                Debug.Log($"TwoZoneCubeController received OnHotkey event with success: {hotkeySuccess}");
                if (hotkeySuccess)
                    _insertionDelay?.Dispose();
            });

            // gesture state updates
            this.GetGestures(
                // discrete hand pose or button-press changes:
                (right, current, previous) => 
                { 
                    //InitActivityChecker();

                    //Debug.Log(string.Format($"TwoZoneCubeController state changed: right? {right} - newState {current} - previousState {previous} " +
                    //    $"hasHover? {LextingPositionController.Instance.hasHover} - inputActive {Lexting.input.inputActive} - " +
                    //    $"pcMouseActive? {_pcMouseActive}"));

                    if (right != _right /*|| !inBounds*/) return;

                    if (Lexting.controllers == null || !Lexting.controllers.gameObject.activeInHierarchy)
                        return;

                    var positionController = LextingPositionController.Instance;
                    if (positionController == null)
                        return;

                    if (positionController.hasHover || !Lexting.input.inputActive || _pcMouseActive) return;
                    // Cursor direction can still name a letter (U) while the hand is on Skip
                    // or a practice key. That grab belongs to the key under the cursor.
                    if (TutorialSkipGrabZone.SuppressesCubeHover(right)
                        || TutorialPracticeMenu.SuppressesCubeHover(right))
                        return;
                    TwoZoneCubeControllers.Instance.currentTrigger =  (right) ? TwoZoneCubeController.currentRightTrigger : TwoZoneCubeController.currentLeftTrigger;
                    _currentHighlightedLetter = LiveLetterForGrab(right);
                    _currentDragLineVisualizer = (right) ? Lexting.rhLine : Lexting.lhLine;
                    _otherDragLineVisualizer = (right) ? Lexting.lhLine : Lexting.rhLine;

                    //Debug.Log(string.Format($"OnStateChanged - right? {right} - newState {current} - previousState {previous} " +
                    //    $"current trigger assigned? {TwoZoneCubeControllers.Instance.currentTrigger != null} - current letter {_currentHighlightedLetter}"));

                    if (Lexting.assembler.isWordAssemblyActive || Lexting.finalizer.isSpatialListActive)
                    {
                        if (CheckFourLetterActivation(right, current, previous))
                            Lexting.assembler.HandleFourLetterSubmission(right);
                        else if (CheckSimultaneousWordCommit(right, current, previous))
                        {
                            // Both hands opened together. The other fist is already open, so
                            // four-letter entry cannot wait for a still-closed hand. Cancelling
                            // here left "quic " in the slot and sentence practice rejected it.
                            Lexting.assembler.HandleFourLetterSubmission(right);
                            Lexting.assembler.HandleFullWordSubmission();
                        }
                        else if (CheckFullWordSubmission(right, current, previous))
                            Lexting.assembler.HandleFullWordSubmission();
                        else if (CheckAssemblyCancellation())
                        {
                            Debug.Log("Cancellation tripped.");
                            Lexting.assembler.DeactivateWordAssembler();
                            return;
                        }

                        // Drill-down is a grab-release of the open hand, same shape as a cycle tap.
                        // The left-hand hover chooses the stem. Either hand may be the one that taps.
                        if (Lexting.finalizer.isSpatialListActive)
                        {
                            var otherClosed = Lexting.handState(!right) == HandGestureState.Insert;
                            if (current == HandGestureState.Insert && previous != HandGestureState.Insert && otherClosed)
                                Lexting.assembler.BeginDrillGrab(right);
                            else if (current != HandGestureState.Insert && previous == HandGestureState.Insert && otherClosed)
                                Lexting.assembler.CompleteDrillRelease(right);
                        }
                    }
                    
                    RefreshHotkeyQuickPressChord(right);

                    // Insert only on the grab edge. A repeated Insert event used to type the
                    // same cell again after word mode had already committed.
                    if (Lexting.controllers.currentTrigger != null
                        && current == HandGestureState.Insert
                        && previous != HandGestureState.Insert)
                        InsertNewLetter(right, current, previous);
                    else if (CheckTwoCharacterSubmission(right, current, previous))
                    {
                        // Single-letter release never cleared the grab. The next grab then
                        // looked like a return-to-start and trimmed the new streamed key
                        // while that fist was still closed.
                        TwoZoneGrabState.Clear();
                        HandleTwoCharacterSubmission(right, current, previous);
                    }
                },
                (right, current, previous) =>
                {
                    if (right != _right) return;
                    // CAPS_1ST is a palm-down grab on center. Immediate hover can lock the
                    // lower cell (U) while the palm recovers; resampling on relax lands T.
                    if (Lexting.printer != null
                        && Lexting.printer.capsState == LextingOutputManager.CapsState.CapsOne)
                        HandCursor.PulseHover(right);
                }
            );

            // the cursor moved from one zone to another
            int hoverUpdateTally = 0;
            this.Subscribe(HandCursor.OnHoverUpdate, (right, inCenter) =>
            {
                if (right != _right || (inCenter && TwoZoneGrabState.firstReady(right))) return;
                if (TutorialSkipGrabZone.SuppressesCubeHover(right))
                    return;
                hoverUpdateTally++;
                //LogOutputReceiver.Instance.Log(
                //  $"OnHoverUpdate: tally: {hoverUpdateTally}\ninCenter? {inCenter}\nfirst ready? {TwoZoneGrabState.firstReady(right)}");
                if (inCenter)
                    currentTriggerIndex = 8;
                else
                {
                    _currentHandDirection = (right) ? HandCursor.hoverDirectionRight : HandCursor.hoverDirectionLeft;
                    currentTriggerIndex = 
                        _conversionGrid[ConvertAxisDotProductToIndex(_currentHandDirection.x)]
                                       [ConvertAxisDotProductToIndex(_currentHandDirection.y)]
                                       [ConvertAxisDotProductToIndex(_currentHandDirection.z)];
                }

                bool alreadyHovered = false;
                if (right)
                {
                    alreadyHovered = currentTriggerIndex == currentRightTriggerIndex;
                    currentRightTriggerIndex = currentTriggerIndex;
                }
                else
                {
                    alreadyHovered = currentTriggerIndex == currentLeftTriggerIndex;
                    currentLeftTriggerIndex = currentTriggerIndex;
                }

                SelectTriggerByIndex(right, (right) ? currentRightTriggerIndex : currentLeftTriggerIndex);
                PromoteHotkeyQuickPressIfDragged();
            });

            // Is the cursor outside its cube entirely?
            this.Subscribe(HandCursor.OnHoverBoundaryUpdate, (right, _inBounds) => {
                if (right != _right) return;
                inBounds = _inBounds;
            });
        }

        private void InitActivityChecker()
        {
            if (!Lexting.input.inputActive && !_checkingActivity)
            {
                _checkingActivity = true;
                ActivityChecker();
                this.WaitS(3, () => {
                    if (!inBounds && tally > 11)
                    {
                        if (Lexting.assembler.isWordAssemblyActive)
                            Lexting.assembler.DeactivateWordAssembler();
                        if (Lexting.finalizer.isSpatialListActive)
                            Lexting.finalizer.ShowList(false);
                    }
                    tally = 0;
                    _checkingActivity = false;
                });
            }
        }

        private int tally = 0;
        private void ActivityChecker()
        {
            tally++;
            this.WaitS(0.2f, () => {
                if (tally > 12 || tally == 0) return;
                else {
                    if (!Lexting.input.inputActive)
                        tally++;
                    ActivityChecker();
                }
            });
        }
        #endregion event handlers

        #region helpers
        #region hover helpers
        private int ConvertAxisDotProductToIndex(float axisDotProduct)
        {
            if (axisDotProduct <= 0)
                return 0;
            else return 1;
        }

        private void SelectTriggerByIndex(bool right, int index)
        {
            var t = FindTriggerByIndex(right, index);
            if (t != null)
                t.HandleTriggerEnter(right);
        }

        private ITrigger FindTriggerByIndex(bool right, int index)
        {
            if (_triggers == null || _triggers.Length == 0)
                return null;

            if (right) currentRightTrigger?.HandleExit(right);
            else currentLeftTrigger?.HandleExit(right);

            ITrigger chosen = null;
            foreach (var trigger in _triggers)
            {
                var zone = trigger as TwoZoneTrigger;
                if (zone == null)
                    continue;
                // Exit every other cell, not only the previous current. A missed exit
                // left U hovered while the cursor was on L, so toll previewed as topl.
                if (zone.index != index)
                    zone.HandleExit(right);
                else
                    chosen = zone;
            }
            if (chosen != null)
            {
                if (right) currentRightTrigger = chosen;
                else currentLeftTrigger = chosen;
            }
            return chosen;
        }

        /// <summary>Letter the current cell would type for this wrist pose.</summary>
        private static string LiveLetterForGrab(bool right)
        {
            var trigger = (right
                ? currentRightTrigger
                : currentLeftTrigger) as TwoZoneTrigger;
            if (trigger != null)
            {
                var pose = trigger.LetterForCurrentPose();
                if (!string.IsNullOrEmpty(pose))
                {
                    if (right) TwoZoneTrigger.currentRightHighlightedLetter = pose;
                    else TwoZoneTrigger.currentLeftHighlightedLetter = pose;
                    return pose;
                }
            }

            return (right
                ? TwoZoneTrigger.currentRightHighlightedLetter
                : TwoZoneTrigger.currentLeftHighlightedLetter) ?? "";
        }

        public TwoZoneTrigger TriggerAt(int index)
        {
            if (_triggers == null)
                return null;
            foreach (var trigger in _triggers)
            {
                var zone = trigger as TwoZoneTrigger;
                if (zone != null && zone.index == index)
                    return zone;
            }
            return null;
        }
        #endregion hover helpers

        #region selection/release helpers
        /// <summary>
        /// Appends the currently hovered trigger's letter to current output
        /// </summary>
        /// <param name="right">if true, right hand submitted the letter</param>
        /// <param name="currentTrigger">the trigger whose letter is to be inserted</param>
        /// <param name="currentHighlightedLetter">the letter to be inserted</param>
        /// <param name="currentRotationState">the rotation state of the hand inserting the letter</param>
        /// <param name="currentDragHandler">the drag handler of the hand that's inserting the letter</param>
        private void InsertNewLetter(bool right, HandGestureState current, HandGestureState previous)
        {
            if (LextingCaretGestureController.SuppressesCubeLetterInsert(right))
                return;
            if (Lexting.finalizer.isSpatialListActive) return;

            var tutorial = TutorialManager.Instance;
            if (tutorial != null && !tutorial.TryConsumeTutorialTypingInsert())
                return;
            // Alphabet gaze / hand / letter gate. Must run before the letter is appended.
            var practice = TutorialPracticeSession.Instance;
            _currentHighlightedLetter = LiveLetterForGrab(right);
            if (practice != null && !practice.TryAcceptLetterInsert(right, _currentHighlightedLetter))
                return;

            var letter = _currentHighlightedLetter ?? "";
            if (Time.frameCount == _insertDedupeFrame
                && _insertDedupeRight == right
                && _insertDedupeLetter == letter)
                return;
            _insertDedupeFrame = Time.frameCount;
            _insertDedupeRight = right;
            _insertDedupeLetter = letter;

            Lexting.audio.Play("SelectionClick");
            if (string.Equals(_currentHighlightedLetter, "Caps_1st", StringComparison.Ordinal))
            {
                Lexting.printer.CapitalizeNextLetter();
                HandCursor.PulseHover(right);
            }
            else if (_isMatrixState)
                Lexting.hotkeys.CycleMatrix();
            else if (string.Equals(_currentHighlightedLetter, "[ENTER]", StringComparison.Ordinal))
                Lexting.printer.Enter();
            else if (TryArmCenterHotkeyGrab(right))
            {
                // Center relax: arm quick tap (space on release only) or hotkey drag when the other fist is already closed.
            }
            else
            {
                var trigger = Lexting.controllers?.currentTrigger as TwoZoneTrigger;
                // Center is hotkey / caps / matrix / enter. Never type its label on the grab.
                if (trigger != null && (trigger.IsHotkey || trigger.IsCenter))
                    return;
                //Debug.Log($"TwoZoneCubeController - InsertNewLetter {_currentHighlightedLetter} " +
                //    $"L rot state: {Lexting.lhRotState} R rot state: {Lexting.rhRotState}");
                if (Lexting.printer.isActive)
                {
                    // The second grab can insert before this hand's drag line starts assembly.
                    // Open the word slot first so that letter joins the chord. Otherwise it
                    // stays a plain tail letter, the aa macro rewrites the slot to "a ", and
                    // the stray "a" is still sitting after it.
                    if (_otherDragLineVisualizer != null && _otherDragLineVisualizer.isLineTracingActive)
                        Lexting.assembler?.TryBeginWordAssemblyFromGrab(right);
                    Lexting.printer.AppendOutputs(
                        _currentHighlightedLetter, !_otherDragLineVisualizer.isLineTracingActive);
                    tutorial?.ConfirmTutorialTypingInsertCommitted();
                }
                Lexting.controllers.OutputBegan?.I(right, _currentHighlightedLetter);
                _currentDragLineVisualizer.currentTwoZoneIndex =
                    (Lexting.controllers.currentTrigger as TwoZoneTrigger).index;

            }
            Lexting.controllers.currentTrigger?.Bump(() => { });
        }

        private void HandleTwoCharacterSubmission(bool right, HandGestureState current, HandGestureState previous)
        {
            // Same triple listener as letter insert. Without this, a center-key tap ran
            // ExecuteHotkey("HotKey") three times and wrote three spaces.
            if (Time.frameCount == _releaseDedupeFrame && _releaseDedupeRight == _right)
            {
                ClearHotkeyQuickPressState();
                return;
            }
            _releaseDedupeFrame = Time.frameCount;
            _releaseDedupeRight = _right;

            if (!IsReleaseTransition(current, previous))
                return;

            if (!OwnsDualHandHotkeyRelease())
                return;

            TwoZoneGrabState.Clear();
            try
            {
                // A dragged hotkey wins. A center quick-tap space is only the release of a fist that stayed on center.
                if (Lexting.hotkeys != null && Lexting.hotkeys.isHotkeyAvailable)
                    Lexting.hotkeys.ExecuteHotkey(_currentHighlightedLetter ?? "");
                else if (ShouldInsertHotkeyQuickPressSpace(current, previous, right))
                    Lexting.printer.InsertSpace();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            ClearHotkeyQuickPressState();
        }

        private static bool IsReleaseTransition(HandGestureState current, HandGestureState previous) =>
            previous == HandGestureState.Insert && current != HandGestureState.Insert;

        private bool TryArmCenterHotkeyGrab(bool right)
        {
            var trigger = Lexting.controllers?.currentTrigger as TwoZoneTrigger;
            bool centerHotkey = trigger != null && trigger.IsHotkey
                || string.Equals(_currentHighlightedLetter, "HotKey", StringComparison.Ordinal);
            if (!centerHotkey)
                return false;
            ArmHotkeyQuickPress(right);
            if (_hotkeyQuickPressChord)
                BeginHotkeySelectorFromCenter(right);
            return true;
        }

        private static void ArmHotkeyQuickPress(bool right)
        {
            _hotkeyQuickPressPending = true;
            _hotkeyQuickPressPromoted = false;
            _hotkeyQuickPressHandIsRight = right;
            _hotkeyQuickPressChord = Lexting.handState(!right) == HandGestureState.Insert;
            _hotkeyQuickPressArmedFrame = Time.frameCount;
            _hotkeyQuickPressArmedTime = Time.unscaledTime;
            Lexting.hotkeys?.DisarmHotkeySelector();
        }

        private static void BeginHotkeySelectorFromCenter(bool right)
        {
            if (_hotkeyQuickPressHandIsRight != right)
                return;
            _hotkeyQuickPressPromoted = true;
            _hotkeyQuickPressPending = false;
            var line = Lexting.line(right);
            if (line == null || Lexting.hotkeys == null)
                return;
            int idx = right ? currentRightTriggerIndex : currentLeftTriggerIndex;
            if (idx < 0)
                idx = 8;
            line.BeginTracingFromHotkey(idx);
            Lexting.hotkeys.ActivateHotkeySelector(right, line);
        }

        private static void RefreshHotkeyQuickPressChord(bool right)
        {
            if (!_hotkeyQuickPressPending || _hotkeyQuickPressPromoted)
                return;
            if (right == _hotkeyQuickPressHandIsRight)
                return;
            if (Lexting.handState(right) != HandGestureState.Insert)
                return;
            _hotkeyQuickPressChord = true;
            // Second fist closed for a dual-hand hotkey — arm the selector on the center hand, not a space.
            BeginHotkeySelectorFromCenter(_hotkeyQuickPressHandIsRight);
        }

        private bool OwnsDualHandHotkeyRelease()
        {
            if (_hotkeyQuickPressPending && !_hotkeyQuickPressPromoted)
                return _hotkeyQuickPressHandIsRight == _right;
            if (Lexting.hotkeys != null && Lexting.hotkeys.isHotkeyAvailable)
                return Lexting.hotkeys.SelectorHandIsRight == _right;
            return true;
        }

        private static bool ShouldInsertHotkeyQuickPressSpace(
            HandGestureState current, HandGestureState previous, bool right)
        {
            if (!_hotkeyQuickPressPending
                || _hotkeyQuickPressPromoted
                || _hotkeyQuickPressChord
                || _hotkeyQuickPressHandIsRight != right
                || !IsReleaseTransition(current, previous)
                || Time.frameCount <= _hotkeyQuickPressArmedFrame
                || _hotkeyQuickPressArmedTime < 0f
                || Time.unscaledTime - _hotkeyQuickPressArmedTime < HotkeyQuickPressMinHoldSeconds)
                return false;
            // Still on the center key. Leaving it is a hotkey drag, even if the selector did not arm.
            int zone = right ? currentRightTriggerIndex : currentLeftTriggerIndex;
            if (zone != 8)
                return false;
            var hands = OpenXRHandInput.Instance;
            if (hands != null && !hands.IsHandClearlyOpen(right))
                return false;
            return true;
        }

        private static void ClearHotkeyQuickPressState()
        {
            _hotkeyQuickPressPending = false;
            _hotkeyQuickPressPromoted = false;
            _hotkeyQuickPressChord = false;
            _hotkeyQuickPressArmedTime = -1f;
        }

        /// <summary>
        /// The center-key hold has moved onto a letter zone. That is a hotkey drag, not a space.
        /// </summary>
        private void PromoteHotkeyQuickPressIfDragged()
        {
            if (!_hotkeyQuickPressPending || _hotkeyQuickPressHandIsRight != _right)
                return;
            try
            {
                if (Lexting.handState(_right) != HandGestureState.Insert)
                    return;
                if (currentTriggerIndex == 8)
                    return;

                BeginHotkeySelectorFromCenter(_right);
            }
            catch (Exception e)
            {
                // This runs inside the hover subscription. A throw here used to drop every later hover for this hand.
                Debug.LogException(e);
            }
        }
        private bool CheckFourLetterActivation(bool right, HandGestureState newState, HandGestureState previousState)
        {
            //Debug.Log(((right) ? "Right " : "Left ") + " checking for letter activation - " +
            //        $"newState: {newState} - previousState: {previousState} - " +
            //        $"isWordAssemblyActive: {Lexting.assembler.isWordAssemblyActive} - " +
            //        $"isWordScrollActive: {Lexting.assembler.isWordScrollActive}");
            return previousState == HandGestureState.Insert && newState != HandGestureState.Insert &&
                    Lexting.handState(!right) == HandGestureState.Insert &&
                    Lexting.assembler.isWordAssemblyActive &&
                    !Lexting.finalizer.isSpatialListActive;
        }

        private bool CheckSimultaneousWordCommit(bool right, HandGestureState newState, HandGestureState previousState)
        {
            return previousState == HandGestureState.Insert && newState != HandGestureState.Insert &&
                    Lexting.handState(!right) != HandGestureState.Insert &&
                    Lexting.assembler.isWordAssemblyActive &&
                    !Lexting.finalizer.isSpatialListActive;
        }

        private bool CheckFullWordSubmission(bool right, HandGestureState newState, HandGestureState previousState)
        {
            //Debug.Log($"Checking full word submission: isSpatialListActive? {Lexting.finalizer.isSpatialListActive}" +
            //    $"newState: {newState} other state: {Lexting.handState(!right) != HandGestureState.Insert}");
            return Lexting.finalizer.isSpatialListActive && newState != HandGestureState.Insert &&
                Lexting.handState(!right) != HandGestureState.Insert;
        }

        private bool CheckTwoCharacterSubmission(bool right, HandGestureState newState, HandGestureState previousState)
        {
            return newState != HandGestureState.Insert &&
                    previousState == HandGestureState.Insert &&
                    Lexting.lhState != HandGestureState.Insert &&
                    Lexting.rhState != HandGestureState.Insert &&
                    !Lexting.assembler.isWordAssemblyActive;
        }

        private bool CheckAssemblyCancellation()
        {
            return Lexting.lhState != HandGestureState.Insert &&
                   Lexting.rhState != HandGestureState.Insert &&
                   (Lexting.assembler.isWordAssemblyActive || Lexting.finalizer.isSpatialListActive);
        }
        #endregion selection/release helpers

        public void ResetAllTriggers()
        {
            foreach (var trigger in _triggers)
                trigger.ResetTrigger();
            // QA-M3-046: after release, every node unhovers except the one still under the cursor.
            // Skipping the current cell is not enough if a prior reset already cleared its hover.
            int idx = _right ? currentRightTriggerIndex : currentLeftTriggerIndex;
            SelectTriggerByIndex(_right, idx);
        }

        /// <summary>
        /// After single-hand drag ends, stale highlights can remain on cells that never received a matching exit.
        /// Clears non-current zones for this hand, then re-applies hover for the zone under the cursor.
        /// </summary>
        public void RefreshHoverAfterDragEnded()
        {
            if (!isActiveAndEnabled || _triggers == null || _triggers.Length == 0)
                return;
            // forceClearVisuals: cells still under the cursor never got HandleExit — must clear anyway (QA-M3-048).
            foreach (var trigger in _triggers)
                trigger.ResetTrigger(true);
            int idx = _right ? currentRightTriggerIndex : currentLeftTriggerIndex;
            SelectTriggerByIndex(_right, idx);
        }
        #endregion helpers
    }
}