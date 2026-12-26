using SpatialGestureText.Input;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WindowsInput;
using WindowsInput.Native;
using System.Runtime.InteropServices;
using System.Diagnostics;
using SpatialGestureText.Utilities;
using SpatialGestureText.Interfaces;
using SpatialGestureText.Tutorial;
using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Streaming;
//using System.Windows.Forms;
//using UnityEngine.UI.Mod;

namespace SpatialGestureText.LetterCube
{
    public class LextingOutputManager : Singleton<LextingOutputManager>
    {

        #region vars
        #region private vars
        /// <summary>
        /// the length of the remaining string following caret position right after a delete command
        /// </summary>
        private int _numCharsAfterDeletionIndex;

        /// <summary>
        /// the remaining string following caret position right after a delete command executes
        /// </summary>
        private string _newSuffix;

        /// <summary>
        /// used to restore caretPosition whenever CurrentOutputValue updates, since several update actions cause
        /// the caret to mistakenly jump to the end of the string in Unity's default InputField
        /// </summary>
        private int _caretPositionCache;

        /// <summary>
        /// A cached reference to what will be the current word's new length immediately after
        /// the replacement operation
        /// </summary>
        private int _newWordLength;

        /// <summary>
        /// Stores state of single-char capitalization for the next letter to be appended to CurrentOutputValue
        /// </summary>
        private bool _capsOne;

        /// <summary>
        /// A cache of the current output change requested from anywhere else in the interface
        /// </summary>
        private string _output;

        /// <summary>
        /// Values used to time-lock the BackWord function temporarily so it can't double-execute by mistake
        /// </summary>
        private float _timeSinceLastBackWord = 0;
        private float _backWordMinRepeatInterval = 0.2f;
        private string _backWordRestoreBefore = "";
        private string _backWordRestoreAfter = "";
        private float _backWordRestoreUntil;
        private float _pairingAppendTime = -999f;
        private float _pairingGrabReleaseTime = -999f;
        private float _pairingHandsOpenSince = -999f;
        private bool _pairingLetterGrabHeld;
        private float _streamTextGrewAt = -999f;
        private int _streamTrackedLength;
        private const float PairingBackWordSettleSeconds = 0.75f;

        /// <summary>
        /// Macro (and other multi-space) finalization previews must be replaced by exact length;
        /// <see cref="SubtractWord"/> only strips back to the last space and breaks phrases like "I can ".
        /// </summary>
        private int _finalizationPreviewLength;

        /// <summary>True only after caret gestures (not programmatic field sync).</summary>
        private bool _caretPositionOwnedByUser;

        private int _selectionAnchorCache;

        /// <summary>Quest receiver clipboard — gesture highlight does not sync to <see cref="InputField"/> selection indices.</summary>
        private string _internalTextClipboard;

        /// <summary>Insert index for gesture-initiated mid-buffer typing; otherwise append at <see cref="CurrentOutputValue"/> end.</summary>
        private int _outputInsertIndex = -1;

        private bool _syncingReceivers;
        public bool IsSyncingReceivers => _syncingReceivers;
        #endregion private vars
        #region public vars

        public enum CapsState
        {
            lower,
            CapsOne,
            CapsAll
        }

        /// <summary>
        /// The current state of capitalization of all incoming input characters 
        /// (lower - all input will be lowercase, CapsOne - capitalize only the next letter, CapsAll - capitalize all input) 
        /// </summary>
        public CapsState capsState;

        /// <summary>
        /// A list of all Unity UI text labels that are currently subscribed to receive real-time text entry input
        /// </summary>
        [HideInInspector] public List<Text> displays = new List<Text>();

        /// <summary>
        /// A list of all Unity UI Input Fields that are currently subscribed to receive real-time text entry input
        /// </summary>
        [HideInInspector] public List<InputField> fields = new List<InputField>();

        /// <summary>
        /// The current string value that should be refreshed in real time if this manager is printing manually
        /// to receiving fields and displays
        /// </summary>
        public string CurrentOutputValue { get; private set; }

        /// <summary>
        /// If true, the current selected platform is submitting key codes to windowsKeySim rather than printing 
        /// output manually to receiving displays and fields
        /// </summary>
        public bool isSendingKeysToWindows;

        /// <summary>
        /// When true, this build streams text-entry events to a paired Windows PC and hides the output canvas.
        /// Leave false for the public tutorial APK.
        /// </summary>
        public bool streamTextToPc;

        /// <summary>
        /// An API used to submit Windows ASCII keyboard invocation commands when broadcasting to a Windows PC via LAN or PC app
        /// </summary>
        public InputSimulator windowsKeySim;

        /// <summary>
        /// if true, at least one active element exists that is capable of receiving text output right now
        /// </summary>
        public bool isActive => displays.Count + fields.Count > 0;

        /// <summary>
        /// the characters immediately preceding the first input char during word mode (up to the first found space)
        /// </summary>
        [HideInInspector] public string prefix = "";

        /// <summary>
        /// If true, it's the Lexting equivalent of SHIFT key held down. False is SHIFT key released.
        /// </summary>
        [HideInInspector] public bool shift;

        /// <summary>
        /// if true, shift is toggled on but alt and ctrl are not
        /// </summary>
        public bool shiftSolo => shift && !alt && !ctrl;

        /// <summary>
        /// If true, it's the Lexting equivalent of ALT key held down. False is ALT key released.
        /// </summary>
        [HideInInspector] public bool alt;

        public bool altSolo => alt && !shift && !ctrl;

        /// <summary>
        /// If true, it's the Lexting equivalent of ctrl key held down. False is ctrl key released.
        /// </summary>
        [HideInInspector] public bool ctrl;

        /// <summary>
        /// if true, ctrl is toggled on but alt and shift are not
        /// </summary>
        public bool ctrlSolo => ctrl && !alt && !shift;

        #region Third-Party Integration events
        /// <summary>
        /// Events that trigger when the specified key is invoked... 3rd parties can use these to extend 
        /// keyboard commands, e.g. any app that integrates Lexting may want to do something unique when the 
        /// "Undo" trigger executes.
        /// </summary>
        public SpatialGestureEvent OnTab = new SpatialGestureEvent();
        public SpatialGestureEvent OnAltTab = new SpatialGestureEvent();
        public SpatialGestureEvent OnAltShiftTab = new SpatialGestureEvent();
        public SpatialGestureEvent OnEnter = new SpatialGestureEvent();
        public SpatialGestureEvent OnDelete = new SpatialGestureEvent();
        public SpatialGestureEvent OnBackspace = new SpatialGestureEvent();
        /// <summary>
        /// Upon execution, provides the number of characters in the word that was just removed from output
        /// </summary>
        public SpatialGestureEvent<int> OnBackWord = new SpatialGestureEvent<int>();
        public SpatialGestureEvent OnUndo = new SpatialGestureEvent();
        public SpatialGestureEvent OnRedo = new SpatialGestureEvent();
        /// <summary>
        /// Upon execution, provides the arrow key direction (up/down/left/right) the caret just moved by one character or line,
        /// and provides the new caret index position in the currently focused input field (relevant to Unity SDK only)
        /// </summary>
        public SpatialGestureEvent<ArrowKey> OnCursorMove = new SpatialGestureEvent<ArrowKey>();

        /// <summary>
        /// Upon execution, provides the arrow key direction the caret just moved while highlighting a character or line,
        /// and provides the current highlighted string
        /// </summary>
        public SpatialGestureEvent<ArrowKey, string> OnCursorShiftMove = new SpatialGestureEvent<ArrowKey, string>();

        /// <summary>
        /// Upon execution, provides the arrow key direction the caret just moved to highlight a word, and provides the number of 
        /// characters in that word, and provides the currently highlighted string
        /// </summary>
        public SpatialGestureEvent<ArrowKey, int, string> OnCursorShiftWordMove = new SpatialGestureEvent<ArrowKey, int, string>();

        /// <summary>
        /// Upon execution, if true, shift was just toggled on, otherwise off
        /// </summary>
        public SpatialGestureEvent<bool> OnAlt = new SpatialGestureEvent<bool>();

        /// <summary>
        /// Upon execution, if true, shift was just toggled on, otherwise off
        /// </summary>
        public SpatialGestureEvent<bool> OnCtrl = new SpatialGestureEvent<bool>();


        /// <summary>
        /// Upon execution, if true, shift was just toggled on, otherwise off
        /// </summary>
        public SpatialGestureEvent<bool> OnShift = new SpatialGestureEvent<bool>();

        /// <summary>
        /// Upon execution, if true, caps lock was just toggled on, otherwise off. This event is triggered both
        /// when caps is left on, and when it is on for a single character.
        /// </summary>
        public SpatialGestureEvent<bool> OnCaps = new SpatialGestureEvent<bool>();

        public SpatialGestureEvent<string> OnKey = new SpatialGestureEvent<string>();
        #endregion Third-Party Integration events

        #endregion public vars
        #endregion vars

        #region init
        private void Awake()
        {
            windowsKeySim = new InputSimulator();
            CurrentOutputValue = "";
            EnsureCaretGestureController();

            RegisterAllEventsAndActions();

            //UnitTest_ReplaceAcrossLan();
        }

        private void Start()
        {
            if (streamTextToPc)
                StreamRuntime.Begin(this);
        }

        public void ClearOutputBuffer()
        {
            CurrentOutputValue = "";
            ResetFinalizationPreviewTracking();
            ResetTypingCaretToEnd();
            UpdateAllReceivers();
        }

        void NotifyStreamOutput()
        {
            if (!streamTextToPc || StreamRuntime.Instance == null)
                return;
            RejectBackWordRestore();
            var text = CurrentOutputValue ?? "";
            if (text.Length > _streamTrackedLength)
                _streamTextGrewAt = Time.time;
            else if (text.Length < _streamTrackedLength)
            {
                // 216 and 217 ignored the fist-open gestures and the PC still lost the key.
                // 218's growth window still left the shorten itself unguarded. Keep the stack
                // so a later miss names the caller instead of another gesture guess.
                UnityEngine.Debug.Log($"Stream shortened {_streamTrackedLength}->{text.Length} '{text}'\n{StackTraceUtility.ExtractStackTrace()}");
            }
            _streamTrackedLength = text.Length;
            StreamRuntime.Instance.NotifyOutput(text, EffectiveCaretIndex(), _selectionAnchorCache);
        }

        /// <summary>
        /// Back-word deleted the PC text, then the same pre-delete string came back and was typed
        /// again. Keep the shortened buffer when that exact snapshot returns with no new insert.
        /// </summary>
        private void ArmBackWordRestoreGuard(string before)
        {
            before ??= "";
            var after = CurrentOutputValue ?? "";
            if (after == before)
                return;
            _backWordRestoreBefore = before;
            _backWordRestoreAfter = after;
            _backWordRestoreUntil = Time.time + 0.35f;
        }

        private void RejectBackWordRestore()
        {
            if (Time.time > _backWordRestoreUntil)
                return;
            if ((CurrentOutputValue ?? "") != _backWordRestoreBefore)
                return;
            CurrentOutputValue = _backWordRestoreAfter;
        }

        bool StreamHotkey(StreamEventType type)
        {
            if (!streamTextToPc || !StreamRuntime.CanSend)
                return false;
            StreamRuntime.Instance.NotifyHotkey(type);
            return true;
        }
        /// <summary>Scene has no prefab for caret gestures; attach next to output manager (Singleton does not auto-spawn).</summary>
        private void EnsureCaretGestureController()
        {
            if (FindObjectOfType<LextingCaretGestureController>() != null)
                return;
            gameObject.AddComponent<LextingCaretGestureController>();
        }

        #endregion init

        //private void Awake()
        //{
        //    if (GetComponent<Text>().enabled)
        //    {
        //        // Used as a debugging console - if needed, toggle it on in Inspector
        //        Text output = GetComponent<Text>();
        //        RegisterOutput(ref output);
        //    }
        //}

        //private void Start()
        //{
        //    StartCoroutine(UNITTEST_SendToAllOutputs());
        //}

        #region loops
        private void Update()
        {
            #region unit tests
            //if (unitTest_notepadText)
            //{
            //    unitTest_notepadText = false;
            //    this.WaitS(5, () => {
            //        string test = notePadTextRetriever.GetControlText();
            //    });
            //}
            #endregion unit tests


            //_targetDirection = _motionRoot.transform.position - HeadMarker.Instance.transform.position;
            //_lookConfidence = Vector3.Dot(HeadMarker.Instance.transform.forward, _targetDirection.normalized);

            //if (_lookConfidence < 0)
            //    _isMoving = true;

            NoteLetterGrabForBackWord();

            //if (_isMoving)
            //{
            //    _horizontalForward = -1 * Vector3.Cross(Vector3.up, Vector3.Cross(Vector3.up, HeadMarker.Instance.transform.forward));
            //    _targetPosition = HeadMarker.Instance.transform.position + _horizontalForward * _cameraDepthDistance;
            //    _motionRoot.transform.position = Vector3.Lerp(_motionRoot.transform.position, _targetPosition, _rootMotionDampeningFactor);
            //    if (_lookConfidence > 0.95f)
            //        _isMoving = false;
            //}
            //_targetRotation = Quaternion.LookRotation(_targetDirection);
            //_motionRoot.transform.rotation = Quaternion.Lerp(_motionRoot.transform.rotation, _targetRotation, _rootMotionDampeningFactor);
        }

        private void LateUpdate()
        {
            if (_syncingReceivers || fields.Count == 0)
                return;
            SyncReceiverCaretVisuals();
        }

        #endregion loops

        #region event handlers
        private void RegisterAllEventsAndActions()
        {
            this.Wait(()=>Lexting.input.Ready(), () =>
            {
                this.Subscribe(Lexting.input.OnOppositeMiddleToPalmTouch, (right) => BackWordGesture());
            });
        }

        /// <summary>
        /// Connect a receiver text display to the zoning text output source
        /// </summary>
        public void RegisterOutput(ref Text _display)
        {
            displays?.Add(_display);
        }

        /// <summary>
        /// Disconnect a registered text display from the zoning text output source
        /// </summary>
        public void UnregisterOutput(ref Text _display)
        {
            if (displays.Contains(_display))
                displays.Remove(_display);
        }

        /// <summary>
        /// Connect a receiver text input field to the zoning text output source
        /// </summary>
        public void RegisterOutput(ref InputField _field)
        {
            fields?.Add(_field);
            if (!streamTextToPc)
            {
                EventSystem.current.SetSelectedGameObject(_field.gameObject, null);
                _field.OnPointerClick(new PointerEventData(EventSystem.current));
                _field.ActivateInputField();
            }
            _field.MoveTextEnd(false);
            _field.lineType = InputField.LineType.MultiLineNewline;
            _field.readOnly = false;
            _field.shouldHideMobileInput = true;
            if (_field.caretWidth < 1)
                _field.caretWidth = 2;
            _field.caretBlinkRate = 0f;
            var caretVisual = _field.GetComponent<LextingGestureCaretVisual>();
            if (caretVisual == null)
                caretVisual = _field.gameObject.AddComponent<LextingGestureCaretVisual>();
            caretVisual.Bind(_field);
            ResetTypingCaretToEnd();
        }

        /// <summary>
        /// Disconnect a registered text input field from the zoning text output source
        /// </summary>
        public void UnregisterOutput(ref InputField _field)
        {
            if (fields.Contains(_field))
                fields.Remove(_field);
        }

        /// <summary>
        /// Disconnect all connected string vars from the text output source
        /// </summary>
        public void UnregisterAll()
        {
            displays?.Clear();
            fields?.Clear();
        }
        #endregion event handlers

        #region helper methods
        public void UpdateOutputs(string newOutput)
        {
            UpdateOutputsWithoutServerRefresh(newOutput);

            // don't refresh when streaming until final word submission
            //if (Lexting.inputManager.isDesktop)
            //    LextingStreamClient._.Instance.AppendServerRpc(newOutput);
        }

        public void UpdateOutputsWithoutServerRefresh(string newOutput)
        {
            RefreshCapsState(ref newOutput);
            CurrentOutputValue = newOutput;
            UpdateAllReceivers();
            if (TutorialPracticeSession.CaretControlBlocked)
                ResetTypingCaretToEnd();
        }

        public void ReplaceOutput(int numCharsToRemove, string newCharsToAppend, string currentWord)
        {
            RefreshCapsState(ref newCharsToAppend);

            // Third and fourth letters replace the whole in-progress comp ("qu" → "qui"), not one character.
            // Do not strip by prev.Length when the buffer tail ≠ prev — that desyncs receiver from compLiteral.
            if (IsAssemblyOwningTail())
                EnsureWordModeSlot();
            if (_wordModeSlotStart >= 0)
            {
                // The comp lives in the gap, including its trailing space. Replacing that whole span
                // keeps the following word intact. Inserting at the caret wrote into that word
                // ("quic" held on the cube, "qupn" or "qthe" in the output).
                SetWordModeSlotContents(prefix + newCharsToAppend, appendToExisting: false);
                UpdateAllReceivers();
                return;
            }

            SubtractWord(false);
            CurrentOutputValue += prefix + newCharsToAppend;
            ResetTypingCaretToEnd();
            UpdateAllReceivers();

            //if (Lexting.inputManager.isDesktop)
            //    LextingStreamClient._.Instance.AppendServerRpc(newCharsToAppend);
        }

        /// <summary>
        /// Deletes an optional number of characters from the end of CurrentOutputValue
        /// </summary>
        /// <param name="charsToRemove">the number of characters to remove from CurrentOutputValue</param>
        public void RemoveOutput(int charsToRemove)
        {
            if (StreamingHoldShortenBlocked())
                return;
            if (CurrentOutputValue.Length < charsToRemove)
            {
                CurrentOutputValue = "";
                return;
            }
            else CurrentOutputValue = CurrentOutputValue.Substring(0, CurrentOutputValue.Length - 1);
            ResetTypingCaretToEnd();
            UpdateAllReceivers();

            // don't refresh when streaming until final word submission
            //if (Lexting.inputManager.isDesktop)
            //    LextingStreamClient._.Instance.RemoveServerRpc(charsToRemove);
        }

        /// <summary>
        /// DEPRECATED
        /// </summary>
        public void ClearPrefix()
        {
            prefix = "";
        }

        /// <summary>
        /// Appends a new string to the end of CurrentOutputManager
        /// </summary>
        /// <param name="newOutputAddon">new string to append</param>
        /// <param name="first">if true, the first letter of the current about-to-be-assembled word 
        /// is the first char in newOutputAddon (needed to properly handle capsState)</param>
        public void AppendOutputs(string newOutputAddon, bool first)
        {
            if (first || capsState == CapsState.CapsAll)
                RefreshCapsState(ref newOutputAddon);

            // Pairing digits must stay in typed order. A leftover mid-string caret reversed the code.
            if (StreamRuntime.IsPairing)
            {
                ResetTypingCaretToEnd();
                _pairingAppendTime = Time.time;
            }

            // First letter of a cube word stays on the tail unless the user has placed the caret
            // or word mode already opened a gap for it. Resetting every first letter sent that key to the end.
            // Once assembly is active, resetting also closed the gap and appended a spare copy of the
            // letter at the buffer end ("quick " in place, and the next word became "qthe ").
            if (first && _wordModeSlotStart < 0 && !IsAssemblyOwningTail() && !HasGestureTypingTarget())
                ResetTypingCaretToEnd();

            if (TutorialPracticeSession.CaretControlBlocked)
                HoldPracticeCaretAtEnd();

            _backWordRestoreUntil = 0f;
            int lengthBeforeAppend = CurrentOutputValue?.Length ?? 0;
            AppendTypingOutput(newOutputAddon);
            // Stamp growth here as well as in NotifyStreamOutput. A streamed key that never
            // reached the notify path still has to open the post-release shorten window.
            if (streamTextToPc && (CurrentOutputValue?.Length ?? 0) > lengthBeforeAppend)
                _streamTextGrewAt = Time.time;
            UpdateAllReceivers();
            if (TutorialPracticeSession.CaretControlBlocked)
                HoldPracticeCaretAtEnd();
            if (isSendingKeysToWindows && !string.IsNullOrEmpty(newOutputAddon))
                windowsKeySim.Keyboard.TextEntry(newOutputAddon);

            if (newOutputAddon.Contains(" "))
                prefix = "";
        }

        /// <summary>Normal typing path — append at end unless user explicitly moved caret via gestures.</summary>
        private void AppendTypingOutput(string text)
        {
            if (string.IsNullOrEmpty(text))
                return;
            if (IsAssemblyOwningTail())
            {
                // Seat any letters already typed at the caret, then write into that slot.
                // Tail-append here left a spare letter on the buffer end and no space before the next word.
                EnsureWordModeSlot();
                if (_wordModeSlotStart >= 0)
                {
                    string chunk = LextingCaretLayout.EnsureTrailingWordPunctuation(text);
                    SetWordModeSlotContents(chunk, appendToExisting: true);
                    return;
                }
                CurrentOutputValue += LextingCaretLayout.EnsureTrailingWordPunctuation(text);
                ResetTypingCaretToEnd();
                return;
            }
            if (TryGetOwnedSelection(out int selStart, out int selEnd))
            {
                var value = CurrentOutputValue ?? "";
                CurrentOutputValue = value.Substring(0, selStart) + text + value.Substring(selEnd);
                PlaceCaretAfterGestureInsert(selStart, text.Length);
                return;
            }
            if (ShouldInsertAtGestureCaret())
            {
                int at = Mathf.Clamp(_caretPositionCache, 0, CurrentOutputValue.Length);
                if (_gestureTypedRunStart < 0)
                    _gestureTypedRunStart = at;
                CurrentOutputValue = CurrentOutputValue.Insert(at, text);
                _caretPositionCache = at + text.Length;
                _outputInsertIndex = _caretPositionCache;
                // A collapsed caret must stay collapsed. Leaving the anchor behind made the next
                // backspace delete the span between them instead of the character before the bar.
                _selectionAnchorCache = _caretPositionCache;
            }
            else
            {
                CurrentOutputValue += text;
                ResetTypingCaretToEnd();
            }
        }

        private void PlaceCaretAfterGestureInsert(int at, int insertedLength)
        {
            _gestureTypedRunStart = at;
            _caretPositionOwnedByUser = true;
            _caretPositionCache = at + insertedLength;
            _selectionAnchorCache = _caretPositionCache;
            _outputInsertIndex = _caretPositionCache;
        }

        private bool HasGestureTypingTarget()
        {
            if (IsAssemblyOwningTail() || !_caretPositionOwnedByUser)
                return false;
            if (TryGetOwnedSelection(out _, out _))
                return true;
            int len = CurrentOutputValue?.Length ?? 0;
            return _caretPositionCache >= 0 && _caretPositionCache < len;
        }

        private bool ShouldInsertAtGestureCaret() =>
            !TutorialPracticeSession.CaretControlBlocked
            && !IsAssemblyOwningTail()
            && _caretPositionOwnedByUser
            && _caretPositionCache >= 0
            && _caretPositionCache < (CurrentOutputValue?.Length ?? 0);

        /// <summary>Highlight from a caret gesture. A collapsed caret is not a selection, so backspace stays one character.</summary>
        private bool TryGetOwnedSelection(out int start, out int end)
        {
            start = end = 0;
            if (!_caretPositionOwnedByUser || string.IsNullOrEmpty(CurrentOutputValue))
                return false;
            int len = CurrentOutputValue.Length;
            int anchor = Mathf.Clamp(_selectionAnchorCache, 0, len);
            int focus = Mathf.Clamp(_caretPositionCache, 0, len);
            if (anchor == focus)
                return false;
            start = Mathf.Min(anchor, focus);
            end = Mathf.Max(anchor, focus);
            return end > start;
        }

        /// <summary>Selection for COPY/CUT — gesture-owned range first (Quest), then native InputField.</summary>
        private bool TryGetSelectionForEdit(out string selected, out int anchor, out int focus)
        {
            selected = null;
            anchor = focus = 0;
            if (TryGetOwnedSelection(out int start, out int end))
            {
                selected = (CurrentOutputValue ?? "").Substring(start, end - start);
                anchor = _selectionAnchorCache;
                focus = _caretPositionCache;
                return true;
            }
            if (!TryGetPrimaryField(out var field))
                return false;
            selected = LextingCaretLayout.GetSelectedText(field);
            if (string.IsNullOrEmpty(selected))
                return false;
            anchor = field.selectionAnchorPosition;
            focus = field.selectionFocusPosition;
            return true;
        }

        private void StoreClipboard(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                ClearClipboard();
                return;
            }
            _internalTextClipboard = text;
            GUIUtility.systemCopyBuffer = text;
        }

        private void ClearClipboard()
        {
            _internalTextClipboard = "";
            GUIUtility.systemCopyBuffer = "";
        }

        private string ReadClipboard()
        {
            if (!string.IsNullOrEmpty(_internalTextClipboard))
                return _internalTextClipboard;
            return GUIUtility.systemCopyBuffer;
        }

        private void DeleteOwnedSelectionAndPlaceCaret()
        {
            if (!TryGetOwnedSelection(out int start, out int end))
                return;
            var text = CurrentOutputValue ?? "";
            CurrentOutputValue = text.Substring(0, start) + text.Substring(Mathf.Min(end, text.Length));
            _gestureTypedRunStart = -1;
            NotifyUserCaretEdit(start, start);
            UpdateAllReceivers();
        }

        /// <summary>Pull letters just typed at the caret back out so word mode can seat them in the new gap.</summary>
        private string ExtractGestureTypedRun()
        {
            int runStart = _gestureTypedRunStart;
            _gestureTypedRunStart = -1;
            var text = CurrentOutputValue ?? "";
            if (runStart < 0 || text.Length == 0)
                return "";
            int start = Mathf.Clamp(runStart, 0, text.Length);
            int end = Mathf.Clamp(_caretPositionCache, start, text.Length);
            if (end <= start)
                return "";
            string run = text.Substring(start, end - start);
            CurrentOutputValue = text.Substring(0, start) + text.Substring(end);
            _caretPositionCache = start;
            _selectionAnchorCache = start;
            _outputInsertIndex = start;
            return run;
        }

        /// <summary>
        /// Open a slot for the in-progress word. The slot always contains that word plus its trailing
        /// space, from the moment word mode begins, so the next word does not elide ("quthe").
        /// A caret already before the next word's first letter inserts here. Otherwise the slot opens
        /// after the word the caret is in.
        /// </summary>
        private void OpenWordModeGap(int caret, string typed)
        {
            typed ??= "";
            var text = CurrentOutputValue ?? "";
            caret = Mathf.Clamp(caret, 0, text.Length);
            string interim = WithInterimTrailingSpace(typed);
            // The caret is in the gap before this word's first letter, immediately after the
            // previous word's trailing space. That space belongs to the previous word, so the
            // new word starts here. Do not jump to the end of the word ahead.
            if (IsCaretBeforeFirstLetter(text, caret))
            {
                CurrentOutputValue = text.Substring(0, caret) + interim + text.Substring(caret);
                _wordModeSlotStart = caret;
                _wordModeSlotEnd = caret + interim.Length;
                FinishWordModeSlotOpen();
                return;
            }

            int wordEnd = WordEndForCaret(text, caret);
            int lineLimit = text.IndexOf('\n', wordEnd);
            if (lineLimit < 0)
                lineLimit = text.Length;
            int nextWord = NextWordStart(text, wordEnd, lineLimit);

            if (nextWord < 0)
            {
                bool endsWithSpace = lineLimit > 0 && (text[lineLimit - 1] == ' ' || text[lineLimit - 1] == '\t');
                string head = text.Substring(0, lineLimit);
                string tail = text.Substring(lineLimit);
                if (!endsWithSpace && head.Length > 0)
                    head += " ";
                CurrentOutputValue = head + interim + tail;
                _wordModeSlotStart = head.Length;
                _wordModeSlotEnd = head.Length + interim.Length;
            }
            else
            {
                string gap = text.Substring(wordEnd, nextWord - wordEnd);
                int punct = 0;
                while (punct < gap.Length && !IsTokenBoundary(gap[punct]))
                    punct++;
                // The separator before the new word stays outside the slot. The new word's own
                // trailing space is inside it, so later updates clear and replace both together.
                string rebuilt = gap.Substring(0, punct) + " " + interim;
                CurrentOutputValue = text.Substring(0, wordEnd) + rebuilt + text.Substring(nextWord);
                _wordModeSlotStart = wordEnd + punct + 1;
                _wordModeSlotEnd = _wordModeSlotStart + interim.Length;
            }

            FinishWordModeSlotOpen();
        }

        private void FinishWordModeSlotOpen()
        {
            _caretPositionOwnedByUser = true;
            _caretPositionCache = _wordModeSlotEnd;
            _selectionAnchorCache = _wordModeSlotEnd;
            _outputInsertIndex = _wordModeSlotEnd;
            _gestureTypedRunStart = -1;
        }

        /// <summary>Open the gap around letters already typed at the caret, if assembly has not opened one yet.</summary>
        private void EnsureWordModeSlot()
        {
            if (_wordModeSlotStart >= 0 || !IsAssemblyOwningTail())
                return;
            SeatExtractedWord(ExtractGestureTypedRun());
        }

        private void SeatExtractedWord(string typed)
        {
            if (string.IsNullOrEmpty(typed))
            {
                var text = CurrentOutputValue ?? "";
                int caret = Mathf.Clamp(_caretPositionCache, 0, text.Length);
                // Unfinished tail ("th" with no space yet) is the in-progress word. The slot must
                // contain it. Opening a gap after it left the finished word stacked on top ("th the ").
                if (caret >= text.Length)
                    typed = TakeUnfinishedTailToken();
            }
            var current = CurrentOutputValue ?? "";
            OpenWordModeGap(Mathf.Clamp(_caretPositionCache, 0, current.Length), typed ?? "");
        }

        /// <summary>Pull a trailing token that has no closing space into the word-mode slot.</summary>
        private string TakeUnfinishedTailToken()
        {
            var text = CurrentOutputValue ?? "";
            if (text.Length == 0)
                return "";
            char last = text[text.Length - 1];
            if (last == ' ' || last == '\n' || last == '\t')
                return "";
            int i = text.Length - 1;
            while (i > 0 && !IsTokenBoundary(text[i - 1]))
                i--;
            if (!IsWordChar(text[i]))
                return "";
            string tail = text.Substring(i);
            CurrentOutputValue = text.Substring(0, i);
            _caretPositionCache = CurrentOutputValue.Length;
            _selectionAnchorCache = _caretPositionCache;
            _outputInsertIndex = _caretPositionCache;
            return tail;
        }

        /// <summary>Empty until the first letter; otherwise the word plus one trailing space, unless it already ends in punctuation.</summary>
        private static string WithInterimTrailingSpace(string word)
        {
            word ??= "";
            if (word.Length == 0)
                return " ";
            char last = word[word.Length - 1];
            if (last == ' ' || last == '\n' || last == '\t' || ".!?,:;\"'".IndexOf(last) >= 0)
                return word;
            return word + " ";
        }

        private static string StripOneTrailingSpace(string value)
        {
            if (string.IsNullOrEmpty(value) || value[value.Length - 1] != ' ')
                return value ?? "";
            return value.Substring(0, value.Length - 1);
        }

        /// <summary>A finished word ("the ", "the.") replaces the slot. A single new letter appends.</summary>
        private static bool IsFullInterimWord(string word)
        {
            if (string.IsNullOrEmpty(word) || word.Length < 2)
                return false;
            char last = word[word.Length - 1];
            return last == ' ' || last == '\n' || last == '\t' || ".!?,:;\"'".IndexOf(last) >= 0;
        }

        /// <summary>Caret index is the boundary before a word's first letter, after the prior word's space.</summary>
        private static bool IsCaretBeforeFirstLetter(string text, int caret)
        {
            if (string.IsNullOrEmpty(text) || caret < 0 || caret >= text.Length)
                return false;
            if (!IsWordChar(text[caret]))
                return false;
            return LextingCaretLayout.StartOfWordAt(text, caret) == caret;
        }

        private static int WordEndForCaret(string text, int caret)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            caret = Mathf.Clamp(caret, 0, text.Length);
            if (caret >= text.Length || IsTokenBoundary(text[caret]) || !IsWordChar(text[caret]))
            {
                int i = caret;
                while (i > 0 && IsTokenBoundary(text[i - 1]))
                    i--;
                return i;
            }
            return LextingCaretLayout.EndOfWordAt(text, caret);
        }

        private static int NextWordStart(string text, int from, int limit)
        {
            int i = Mathf.Clamp(from, 0, text.Length);
            limit = Mathf.Clamp(limit, 0, text.Length);
            while (i < limit && !IsWordChar(text[i]))
                i++;
            if (i >= limit || !IsWordChar(text[i]))
                return -1;
            return i;
        }

        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '\'' || c == '_';

        /// <summary>
        /// Replace the interim span. A new letter joins the letters already in the slot; a finished
        /// word replaces them. The trailing space stays inside the span so it is cleared with the letters.
        /// </summary>
        private void SetWordModeSlotContents(string word, bool appendToExisting)
        {
            if (_wordModeSlotStart < 0)
                return;
            word ??= "";
            var text = CurrentOutputValue ?? "";
            int start = Mathf.Clamp(_wordModeSlotStart, 0, text.Length);
            int end = Mathf.Clamp(_wordModeSlotEnd, start, text.Length);
            string letters = StripOneTrailingSpace(text.Substring(start, end - start));
            bool replace = !appendToExisting || IsFullInterimWord(word);
            string slot = WithInterimTrailingSpace(replace ? word : letters + word);
            CurrentOutputValue = text.Substring(0, start) + slot + text.Substring(end);
            _wordModeSlotStart = start;
            _wordModeSlotEnd = start + slot.Length;
            _caretPositionOwnedByUser = true;
            _caretPositionCache = _wordModeSlotEnd;
            _selectionAnchorCache = _wordModeSlotEnd;
            _outputInsertIndex = _wordModeSlotEnd;
        }

        private void ReplaceWordModeSlot(string word)
        {
            SetWordModeSlotContents(word, appendToExisting: false);
        }

        private void ClearWordModeSlotContents()
        {
            if (_wordModeSlotStart < 0)
                return;
            var text = CurrentOutputValue ?? "";
            int start = Mathf.Clamp(_wordModeSlotStart, 0, text.Length);
            int end = Mathf.Clamp(_wordModeSlotEnd, start, text.Length);
            CurrentOutputValue = text.Substring(0, start) + text.Substring(end);
            _wordModeSlotEnd = start;
            _caretPositionOwnedByUser = true;
            _caretPositionCache = start;
            _selectionAnchorCache = start;
            _outputInsertIndex = start;
        }

        /// <summary>Back-word during assembly removes the in-progress word and the space that was inside the slot.</summary>
        private void CollapseWordModeGap()
        {
            ClearWordModeSlotContents();
            CloseWordModeSlot();
            _caretPositionOwnedByUser = true;
        }

        private void CloseWordModeSlot()
        {
            _wordModeSlotStart = -1;
            _wordModeSlotEnd = -1;
        }

        /// <summary>After the word commits, sit on the following word, or at the end when there isn't one.</summary>
        public void PlaceCaretAfterWordMode()
        {
            int len = CurrentOutputValue?.Length ?? 0;
            if (_wordModeSlotStart >= 0)
            {
                // The trailing space is inside the slot, so the index just past the slot is the
                // following word, or the end of the output when there isn't one.
                int caret = Mathf.Clamp(_wordModeSlotEnd, 0, len);
                CloseWordModeSlot();
                _gestureTypedRunStart = -1;
                if (caret >= len)
                {
                    ResetTypingCaretToEnd();
                    return;
                }
                _caretPositionOwnedByUser = true;
                _caretPositionCache = caret;
                _selectionAnchorCache = caret;
                _outputInsertIndex = caret;
                if (!_syncingReceivers)
                    SyncReceiverCaretVisuals();
                return;
            }
            if (_caretPositionOwnedByUser && _caretPositionCache < len)
                return;
            ResetTypingCaretToEnd();
        }

        /// <summary>Word assembly, scroll, or the spatial list owns the tail. A lone letter drag does not.</summary>
        private static bool IsAssemblyOwningTail()
        {
            if (Lexting.assembler != null
                && (Lexting.assembler.isWordAssemblyActive || Lexting.assembler.isWordScrollActive))
                return true;
            return Lexting.finalizer != null && Lexting.finalizer.isSpatialListActive;
        }

        /// <summary>Cube word assembly / finalization — buffer is always programmatic tail append.</summary>
        private static bool IsPrinterDrivingWordOutput()
        {
            if (Lexting.assembler != null
                && (Lexting.assembler.isWordAssemblyActive || Lexting.assembler.isWordScrollActive))
                return true;
            if (Lexting.finalizer != null && Lexting.finalizer.isSpatialListActive)
                return true;
            var rightLine = Lexting.controllers != null ? Lexting.rhLine : null;
            var leftLine = Lexting.controllers != null ? Lexting.lhLine : null;
            return (rightLine != null && rightLine.isLineTracingActive)
                   || (leftLine != null && leftLine.isLineTracingActive);
        }

        /// <summary>True when caret gestures placed the caret off the append tail (or a selection exists).</summary>
        private bool HasGestureCaretForBackWord()
        {
            if (!_caretPositionOwnedByUser)
                return false;
            int len = CurrentOutputValue?.Length ?? 0;
            if (_selectionAnchorCache != _caretPositionCache)
                return true;
            return _caretPositionCache > 0 && _caretPositionCache < len;
        }

        private static bool IsTokenBoundary(char c) => c == ' ' || c == '\n' || c == '\t';

        private static int StartOfTokenAt(string text, int index)
        {
            if (string.IsNullOrEmpty(text))
                return 0;
            index = Mathf.Clamp(index, 0, text.Length);
            int i = index;
            while (i > 0 && !IsTokenBoundary(text[i - 1]))
                i--;
            return i;
        }

        public void NotifyUserCaretEdit(int caretIndex, int selectionAnchor)
        {
            if (TutorialPracticeSession.CaretControlBlocked)
            {
                HoldPracticeCaretAtEnd();
                return;
            }

            int len = CurrentOutputValue?.Length ?? 0;
            caretIndex = Mathf.Clamp(caretIndex, 0, len);
            selectionAnchor = Mathf.Clamp(selectionAnchor, 0, len);
            bool moved = caretIndex != _caretPositionCache || selectionAnchor != _selectionAnchorCache;
            _caretPositionOwnedByUser = true;
            _caretPositionCache = caretIndex;
            _selectionAnchorCache = selectionAnchor;
            _outputInsertIndex = caretIndex;
            _gestureTypedRunStart = -1;
            if (moved && (caretIndex != _caretMoveAudioFocus || selectionAnchor != _caretMoveAudioAnchor))
            {
                _caretMoveAudioFocus = caretIndex;
                _caretMoveAudioAnchor = selectionAnchor;
                PlayCaretStepAudio();
            }
            if (moved)
                PushReceiverCaretVisual();
            NotifyStreamOutput();
        }

        private static void PlayCaretStepAudio() => Lexting.audio?.Play(CaretStepHoverAudio);

        /// <summary>Call when secondary-pinch drag engages so tail typing caret does not steal the session.</summary>
        public void BeginGestureCaretDragSession()
        {
            _caretPositionOwnedByUser = true;
            _lastAppliedCaretFocus = int.MinValue;
            _lastAppliedCaretAnchor = int.MinValue;
        }

        private void PushReceiverCaretVisual()
        {
            SyncReceiverCaretVisuals();
            if (_caretVisualRetryCoroutine != null)
                StopCoroutine(_caretVisualRetryCoroutine);
            _caretVisualRetryCoroutine = StartCoroutine(ReapplyCaretVisualAfterUnityTextSync());
        }

        private IEnumerator ReapplyCaretVisualAfterUnityTextSync()
        {
            yield return null;
            SyncReceiverCaretVisuals();
            yield return new WaitForEndOfFrame();
            SyncReceiverCaretVisuals();
            _caretVisualRetryCoroutine = null;
        }

        /// <summary>Called when dual-hand word assembly begins.</summary>
        public void OnWordAssemblyBegan()
        {
            // The second grab may already have opened the slot so its letter would not
            // land after the chord. Seating again would pull that slot apart.
            if (_wordModeSlotStart >= 0)
            {
                UpdateAllReceivers();
                return;
            }

            // Letters already typed at the caret become the slot, including a tail "th".
            // The slot is "th ", so the finished word replaces it. Putting "th" back and then
            // opening a gap after it left "th the ".
            string typed = ExtractGestureTypedRun();
            if (TryGetOwnedSelection(out _, out _))
                DeleteOwnedSelectionAndPlaceCaret();

            SeatExtractedWord(typed);
            UpdateAllReceivers();
        }

        private void DeleteSelectionInBuffer(int anchor, int focus, bool prefixSpaceIfNeeded)
        {
            int start = Mathf.Min(anchor, focus);
            int end = Mathf.Max(anchor, focus);
            if (end <= start)
                return;
            var text = CurrentOutputValue ?? "";
            CurrentOutputValue = text.Substring(0, start) + text.Substring(end);
            if (prefixSpaceIfNeeded && start < CurrentOutputValue.Length
                && (start == 0 || !IsTokenBoundary(CurrentOutputValue[start - 1]))
                && !IsTokenBoundary(CurrentOutputValue[start]))
            {
                CurrentOutputValue = CurrentOutputValue.Insert(start, " ");
                start++;
            }
            _outputInsertIndex = start;
            _caretPositionCache = start;
        }

        public bool TryGetPrimaryField(out InputField field)
        {
            if (fields.Count > 0)
            {
                field = fields[0];
                return true;
            }
            field = null;
            return false;
        }

        public void ResetTypingCaretToEnd()
        {
            ApplyCaretAtEnd(closeWordSlot: true);
        }

        /// <summary>
        /// Intro and practice keep the caret at the end. Word assembly replaces one slot,
        /// so closing that slot on every hover appended each interim ("qu qui quic quick").
        /// </summary>
        public void HoldPracticeCaretAtEnd()
        {
            bool preserveSlot = _wordModeSlotStart >= 0 && IsAssemblyOwningTail();
            ApplyCaretAtEnd(closeWordSlot: !preserveSlot);
        }

        private void ApplyCaretAtEnd(bool closeWordSlot)
        {
            _outputInsertIndex = CurrentOutputValue.Length;
            _caretPositionOwnedByUser = false;
            _caretPositionCache = _outputInsertIndex;
            _selectionAnchorCache = _caretPositionCache;
            _gestureTypedRunStart = -1;
            if (closeWordSlot)
                CloseWordModeSlot();
            _lastAppliedCaretFocus = int.MinValue;
            _lastAppliedCaretAnchor = int.MinValue;
            if (!_syncingReceivers)
                SyncReceiverCaretVisuals();
        }

        /// <summary>
        /// Our bar is the caret. Quest's InputField caret stays at index 0 after programmatic text,
        /// which reads as the start of the output when the overlay is hidden.
        /// Hidden during word assembly / finalization, when the tail preview owns the text.
        /// </summary>
        private bool ShouldShowGestureCaretOnReceivers()
        {
            // The gap caret stays visible while the word is built. Hiding it let the field caret
            // appear at the end of the output as soon as word mode began.
            if (_wordModeSlotStart >= 0)
                return true;
            if (Lexting.assembler != null
                && (Lexting.assembler.isWordAssemblyActive || Lexting.assembler.isWordScrollActive))
                return false;
            if (Lexting.finalizer != null && Lexting.finalizer.isSpatialListActive)
                return false;
            return true;
        }

        private int CaretIndexForReceivers()
        {
            int len = CurrentOutputValue?.Length ?? 0;
            if (TutorialPracticeSession.CaretControlBlocked)
                return len;
            if (_wordModeSlotStart >= 0)
                return Mathf.Clamp(_caretPositionCache, 0, len);
            if (_caretPositionOwnedByUser && !IsAssemblyOwningTail())
                return Mathf.Clamp(_caretPositionCache, 0, len);
            return len;
        }

        private void ApplyCaretToField(InputField field)
        {
            if (field == null)
                return;
            int len = field.text?.Length ?? 0;
            int focus = Mathf.Clamp(CaretIndexForReceivers(), 0, len);
            bool gestureCaret = ShouldShowGestureCaretOnReceivers();
            int anchor = Mathf.Clamp(_selectionAnchorCache, 0, len);
            bool hasSelection = gestureCaret && anchor != focus;

            // Do not ActivateInputField / SetCaret here. On Quest that shoves the caret to index 0
            // and can rewrite the trailing word space onto the front of the word.
            var overlay = field.GetComponent<LextingGestureCaretVisual>();
            overlay?.Present(focus, anchor, gestureCaret, hasSelection);
        }

        /// <summary>Refresh InputField caret/selection; align field text to buffer when needed.</summary>
        public void SyncReceiverCaretVisuals()
        {
            if (fields.Count == 0)
                return;
            bool wasSyncing = _syncingReceivers;
            _syncingReceivers = true;
            try
            {
                foreach (InputField field in fields)
                {
                    if (field == null || !field.isActiveAndEnabled)
                        continue;
                    if (field.text != CurrentOutputValue)
                        field.text = CurrentOutputValue;
                    ApplyCaretToField(field);
                }
            }
            finally
            {
                _syncingReceivers = wasSyncing;
            }
        }

        /// <summary>Dual-hand assembly, scroll, or either line trace — caret/delete always track the live tail.</summary>
        private static bool IsWordModeEditingActive() => IsPrinterDrivingWordOutput();

        public void SendArrow(ArrowKey key)
        {
            foreach (InputField field in fields)
            {
                if (field.IsActive())
                {
                    
                }
            }
        }

        private void UpdateAllReceivers()
        {
            RejectBackWordRestore();
            _syncingReceivers = true;
            try
            {
                foreach (Text display in displays)
                    display.text = CurrentOutputValue;
                foreach (InputField field in fields)
                {
                    field.text = CurrentOutputValue;
                    ApplyCaretToField(field);
                    if (!_caretPositionOwnedByUser)
                    {
                        int caret = CaretIndexForReceivers();
                        _caretPositionCache = caret;
                        _selectionAnchorCache = caret;
                    }
                    if (!streamTextToPc && EventSystem.current != null)
                        EventSystem.current.SetSelectedGameObject(field.gameObject, null);
                }
            }
            finally
            {
                _syncingReceivers = false;
                _receiverEchoIgnoreUntilFrame = Time.frameCount + 1;
            }
            if (_caretPositionOwnedByUser)
                StartCoroutine(ReapplyCaretVisualAfterUnityTextSync());
            NotifyStreamOutput();
        }

        private int _receiverEchoIgnoreUntilFrame;
        private int _caretMoveAudioFocus = -2;
        private int _caretMoveAudioAnchor = -2;
        private int _lastAppliedCaretFocus = int.MinValue;
        private int _lastAppliedCaretAnchor = int.MinValue;
        /// <summary>Start of letters typed at a placed caret before word mode opens its gap.</summary>
        private int _gestureTypedRunStart = -1;
        /// <summary>In-progress word plus its trailing space. -1 when no gap is open.</summary>
        private int _wordModeSlotStart = -1;
        private int _wordModeSlotEnd = -1;
        private Coroutine _caretVisualRetryCoroutine;

        private const string CaretStepHoverAudio = "Hoverclick_Soft";

        public void OnReceiverTextChangedFromUi()
        {
            // The streaming canvas is hidden. A Quest InputField echo must not wipe the pairing code.
            if (StreamRuntime.IsPairing)
                return;
            // Hidden streaming field can echo the pre-delete string. Copying that back made
            // back-word restore the PC text a moment after the delete landed.
            if (streamTextToPc)
                return;
            if (Time.frameCount <= _receiverEchoIgnoreUntilFrame)
                return;
            if (IsPrinterDrivingWordOutput())
                return;
            if (!TryGetPrimaryField(out var field))
                return;
            CurrentOutputValue = field.text ?? "";
            RejectBackWordRestore();
        }

        /// <summary>
        /// DEPRECATED
        /// </summary>
        private string _singleLetterAddon = "";
        public void ConfirmSingleLetterEntry(bool right)
        {
            //_singleLetterAddon = TwoZoneTrigger.currentHighlightedLetter(right);
            //if (_singleLetterAddon != " ")
            //    prefix += _singleLetterAddon;
        }

        /// <summary>
        /// Capitalizes either the current pending word or the first letter of the current pending word based upon current caps state,
        /// then refreshes caps state if necessary
        /// </summary>
        public void RefreshCapsState(ref string currentPendingOutput)
        {
            if (capsState != CapsState.lower)
            {
                if (capsState == CapsState.CapsOne)
                {
                    if (!string.IsNullOrEmpty(currentPendingOutput))
                        currentPendingOutput = currentPendingOutput.FirstUpper();
                    // if user input single letter or 2 letters w/ 1 hand, no need to keep CapsOne on for potential assembly refresh
                    if (!Lexting.assembler.isWordAssemblyActive)
                    {
                        this.WaitF(1,()=>this.Wait(()=>LextingController.dragOver, () => {
                            capsState = CapsState.lower;
                            OnCaps?.I(false);
                        }));
                    }
                }
                else currentPendingOutput = currentPendingOutput.ToUpper();
            }
        }
        #endregion helper methods

        private const float BackWordClickVolume = 1f;
        private const float CharBackspaceClickVolume = 0.5f;

        private void PlayBackspaceClickAudio(float volumeScale = BackWordClickVolume)
        {
            Lexting.audio.Play("BackspaceClick", volumeScale);
        }

        #region Hotkey functions
        /// <summary>Word assembly tail trim — no user backspace audio (avoid false positives while dragging).</summary>
        public void RemoveLastTypedCharacterForAssembly()
        {
            // Pairing digits are committed on grab. A return-to-start trim would erase that digit.
            if (StreamRuntime.IsPairing)
                return;
            // A one-hand drag still trims the second letter on return-to-start. A one-character
            // buffer has no second letter, and that trim deleted the streamed key while the
            // fist was still closed. Pairing already skips this path for the same reason.
            if (StreamingHoldShortenBlocked()
                && (CurrentOutputValue?.Length ?? 0) <= 1
                && _wordModeSlotStart < 0)
                return;
            if (string.IsNullOrEmpty(CurrentOutputValue))
                return;
            if (_wordModeSlotStart >= 0 && _wordModeSlotEnd > _wordModeSlotStart)
            {
                var text = CurrentOutputValue;
                int start = Mathf.Clamp(_wordModeSlotStart, 0, text.Length);
                int end = Mathf.Clamp(_wordModeSlotEnd, start, text.Length);
                // The trailing space stays. Delete the letter before it, not the following word.
                int letterEnd = end;
                if (letterEnd > start && text[letterEnd - 1] == ' ')
                    letterEnd--;
                if (letterEnd <= start)
                    return;
                CurrentOutputValue = text.Remove(letterEnd - 1, 1);
                _wordModeSlotEnd = end - 1;
                _caretPositionOwnedByUser = true;
                _caretPositionCache = _wordModeSlotEnd;
                _selectionAnchorCache = _wordModeSlotEnd;
                _outputInsertIndex = _wordModeSlotEnd;
                UpdateAllReceivers();
                return;
            }
            int caret = Mathf.Clamp(_caretPositionCache, 0, CurrentOutputValue.Length);
            if (_gestureTypedRunStart >= 0 && _caretPositionOwnedByUser && caret > _gestureTypedRunStart)
            {
                CurrentOutputValue = CurrentOutputValue.Remove(caret - 1, 1);
                _caretPositionCache = caret - 1;
                _selectionAnchorCache = _caretPositionCache;
                _outputInsertIndex = _caretPositionCache;
                if (_caretPositionCache <= _gestureTypedRunStart)
                    _gestureTypedRunStart = -1;
                UpdateAllReceivers();
                return;
            }
            CurrentOutputValue = CurrentOutputValue.Substring(0, CurrentOutputValue.Length - 1);
            ResetTypingCaretToEnd();
            UpdateAllReceivers();
        }

        public void BackSpace()
        {
            //ReplaceOutput(1, "", "");

            if (isSendingKeysToWindows && !streamTextToPc)
                windowsKeySim.Keyboard.KeyPress(VirtualKeyCode.BACK);
            else if (!string.IsNullOrEmpty(CurrentOutputValue))
            {
                if (StreamingHoldShortenBlocked())
                    return;
                PlayBackspaceClickAudio(CharBackspaceClickVolume);
                RemoveOutput(1);
            }
        }

        public void BackWord()
        {
            this.TLock(ref _timeSinceLastBackWord, _backWordMinRepeatInterval, () => {
                // Point-to-cancel still calls this while the other fist is closed. The
                // streaming grab-release settle belongs on the BackWord gesture only.
                if (TryPairingBackWord())
                    return;
                PlayBackspaceClickAudio();
                var before = CurrentOutputValue ?? "";
                SubtractWord(true);
                ArmBackWordRestoreGuard(before);
            });
        }

        public void BackWordGesture()
        {
            this.TLock(ref _timeSinceLastBackWord, _backWordMinRepeatInterval, () => {
                if (TryConsumeBackWordDuringGrabSettle())
                    return;
                PlayBackspaceClickAudio();
                var before = CurrentOutputValue ?? "";
                if (Lexting.assembler.isWordAssemblyActive || Lexting.finalizer.isSpatialListActive)
                    SubtractWord(true);
                else if (TryGetOwnedSelection(out _, out _))
                    DeleteOwnedSelectionAndPlaceCaret();
                else if (HasGestureCaretForBackWord())
                    BackWordAtCaret();
                else
                    SubtractWord(true);
                ArmBackWordRestoreGuard(before);
            });
        }

        /// <summary>
        /// Pairing codes have no spaces, so a normal BackWord would wipe the whole entry.
        /// Grab release can also look like BackWord. Build 193 cleared because the ignore window
        /// started at append. Build 195 still cleared after the 0.45s release window: Quest keeps
        /// opening the fist after Insert ends, and that late BackWord deleted the digit.
        /// Ignore BackWord until both hands have been open for 0.75s.
        /// After pairing the same fist-open used to BackWord the word that word-mode release
        /// had just committed, and streaming showed that deletion on the PC.
        /// </summary>
        private bool TryConsumeBackWordDuringGrabSettle()
        {
            if (StreamRuntime.IsPairing)
                return TryPairingBackWord();
            if (!streamTextToPc)
                return false;
            NoteLetterGrabForBackWord();
            return GrabReleaseBackWordSettling() || RecentStreamGrowth();
        }

        /// <summary>
        /// Pairing ignores BackWord for 0.75s after the last character, not only while the
        /// grab flag is set. Streaming dropped that window in 216, so a release that never
        /// looked like Insert still deleted the key on the PC.
        /// </summary>
        private bool RecentStreamGrowth() =>
            streamTextToPc && Time.time - _streamTextGrewAt < PairingBackWordSettleSeconds;

        /// <summary>True while a letter grab is held or the fists are still opening after one.</summary>
        private bool GrabReleaseBackWordSettling()
        {
            if (!streamTextToPc && !StreamRuntime.IsPairing)
                return false;
            return _pairingLetterGrabHeld
                || Time.time - _pairingGrabReleaseTime < PairingBackWordSettleSeconds
                || _pairingHandsOpenSince < 0f
                || Time.time - _pairingHandsOpenSince < PairingBackWordSettleSeconds;
        }

        /// <summary>
        /// Streaming hides the headset canvas, so a grab-release delete shows up on the PC.
        /// Point-to-cancel, list close, and bilateral delete all consult this same window.
        /// </summary>
        public bool StreamingReleaseSettling()
        {
            if (!streamTextToPc || StreamRuntime.IsPairing)
                return false;
            NoteLetterGrabForBackWord();
            return GrabReleaseBackWordSettling() || RecentStreamGrowth();
        }

        /// <summary>
        /// Streamed keys vanished while the fist was still closed, and again after it opened.
        /// A live drag line is not permission to shorten: pairing already skips return-to-start
        /// for that reason. Assembly, scroll, or the word list still rewrite the tail for
        /// preview, aa, point-to-cancel, and dual-release commit.
        /// </summary>
        private bool StreamingHoldShortenBlocked()
        {
            if (!StreamingReleaseSettling())
                return false;
            return !IsAssemblyOwningTail();
        }

        private bool TryPairingBackWord()
        {
            if (!StreamRuntime.IsPairing)
                return false;
            NoteLetterGrabForBackWord();
            if (GrabReleaseBackWordSettling()
                || Time.time - _pairingAppendTime < PairingBackWordSettleSeconds)
                return true;
            BackSpace();
            return true;
        }

        private void NoteLetterGrabForBackWord()
        {
            // Pairing used to be the only grab-release BackWord guard. After the code
            // landed, word-mode release opened both fists and BackWord deleted the commit.
            if (!StreamRuntime.IsPairing && !streamTextToPc)
            {
                _pairingLetterGrabHeld = false;
                _pairingHandsOpenSince = -999f;
                return;
            }
            bool grab = LextingHandGrabMetrics.IsLetterGrabActive(true)
                || LextingHandGrabMetrics.IsLetterGrabActive(false)
                || Lexting.handState(true) == HandGestureState.Insert
                || Lexting.handState(false) == HandGestureState.Insert;
            if (grab)
            {
                _pairingLetterGrabHeld = true;
                _pairingHandsOpenSince = -999f;
                return;
            }
            if (_pairingLetterGrabHeld)
                _pairingGrabReleaseTime = Time.time;
            _pairingLetterGrabHeld = false;
            if (_pairingHandsOpenSince < 0f)
                _pairingHandsOpenSince = Time.time;
        }

        /// <summary>Quest InputField often leaves <see cref="InputField.caretPosition"/> at 0 when text is set from code; use this for gestures.</summary>
        public int EffectiveCaretIndex() => CaretIndexForReceivers();

        /// <summary>README back-word at caret (not tail-of-buffer).</summary>
        public void BackWordAtCaret()
        {
            if (!TryGetPrimaryField(out var field))
            {
                SubtractWord(true);
                return;
            }
            var text = CurrentOutputValue ?? "";
            int caret = EffectiveCaretIndex();
            if (string.IsNullOrEmpty(text))
                return;

            int deleteStart;
            int deleteEnd = caret;
            // Gap before the first letter marks the prior word, not the word forward of the caret.
            // Delete that prior word and the one space after it. Do not also eat the space before it —
            // that jammed the following word against the word before the one that was removed.
            if (caret < text.Length && caret > 0 && !IsTokenBoundary(text[caret])
                && LextingCaretLayout.StartOfWordAt(text, caret) == caret)
            {
                deleteEnd = caret;
                deleteStart = StartOfTokenAt(text, caret - 1);
            }
            else
            {
                int probe = caret < text.Length ? caret : text.Length - 1;
                if (IsTokenBoundary(text[probe]))
                {
                    int j = probe;
                    while (j > 0 && IsTokenBoundary(text[j]))
                        j--;
                    probe = j;
                }
                deleteStart = caret > 0 ? LextingCaretLayout.StartOfWordAt(text, probe) : 0;
                deleteEnd = LextingCaretLayout.EndOfWordAt(text, probe);
                // One trailing space only. A newline stays so the next line is not pulled up.
                if (deleteEnd < text.Length && (text[deleteEnd] == ' ' || text[deleteEnd] == '\t'))
                    deleteEnd++;
            }

            deleteStart = Mathf.Clamp(deleteStart, 0, text.Length);
            deleteEnd = Mathf.Clamp(deleteEnd, 0, text.Length);
            if (deleteEnd <= deleteStart)
            {
                SubtractWord(true);
                return;
            }

            CurrentOutputValue = text.Substring(0, deleteStart) + text.Substring(deleteEnd);
            // deleteStart is where the following word now begins. ResetTypingCaretToEnd() sent the caret
            // to the buffer end instead of leaving it there.
            _outputInsertIndex = deleteStart;
            _caretPositionOwnedByUser = true;
            _caretPositionCache = deleteStart;
            _selectionAnchorCache = deleteStart;
            OnBackWord?.I(deleteEnd - deleteStart);
            UpdateAllReceivers();
        }

        public void SubtractWord(bool withRefresh)
        {
            // Pairing codes have no spaces, so the no-space branch below would wipe the digit
            // that was just typed. BackWord already deletes one digit through TryPairingBackWord.
            if (StreamRuntime.IsPairing)
                return;
            if (StreamingHoldShortenBlocked())
                return;
            if (_wordModeSlotStart >= 0 && IsAssemblyOwningTail())
            {
                if (withRefresh)
                    CollapseWordModeGap();
                else
                    ClearWordModeSlotContents();
                if (withRefresh)
                    UpdateOutputsWithoutServerRefresh(CurrentOutputValue);
                return;
            }
            if (!CurrentOutputValue.Contains(" ") && !CurrentOutputValue.Contains("\n"))
                CurrentOutputValue = "";
            else
            {
                if (CurrentOutputValue.Substring(CurrentOutputValue.Length - 1, 1).Equals(" "))
                    CurrentOutputValue = CurrentOutputValue.Substring(0, CurrentOutputValue.Length - 1);
                else if (CurrentOutputValue.Substring(CurrentOutputValue.Length - 1, 1).Equals("\n"))
                    CurrentOutputValue = CurrentOutputValue.Substring(0, CurrentOutputValue.Length - 2);
                CurrentOutputValue = CurrentOutputValue.Substring(0, CurrentOutputValue.LastIndexOfAny(new char[] { ' ', '\n' }) + 1);
            }

            _finalizationPreviewLength = 0;

            ResetTypingCaretToEnd();
            if (withRefresh)
                UpdateOutputsWithoutServerRefresh(CurrentOutputValue);
        }

        public void ResetFinalizationPreviewTracking()
        {
            _finalizationPreviewLength = 0;
        }

        /// <summary>
        /// Swap the in-progress finalization string without growing the buffer (macro phrases with internal spaces).
        /// </summary>
        public void ReplaceFinalizationPreview(string newPreview, bool first)
        {
            if (_wordModeSlotStart >= 0)
            {
                var preview = newPreview ?? "";
                if (first || capsState == CapsState.CapsAll)
                    RefreshCapsState(ref preview);
                ReplaceWordModeSlot(preview);
                _finalizationPreviewLength = Mathf.Max(0, _wordModeSlotEnd - _wordModeSlotStart);
                UpdateAllReceivers();
                if (isSendingKeysToWindows && !string.IsNullOrEmpty(newPreview))
                    windowsKeySim.Keyboard.TextEntry(newPreview);
                return;
            }
            if (_finalizationPreviewLength > 0 && !string.IsNullOrEmpty(CurrentOutputValue))
            {
                var remove = Mathf.Min(_finalizationPreviewLength, CurrentOutputValue.Length);
                CurrentOutputValue = CurrentOutputValue.Substring(0, CurrentOutputValue.Length - remove);
                if (isSendingKeysToWindows && remove > 0)
                {
                    for (var i = 0; i < remove; i++)
                        windowsKeySim.Keyboard.KeyPress(VirtualKeyCode.BACK);
                }
            }

            if (string.IsNullOrEmpty(newPreview))
            {
                _finalizationPreviewLength = 0;
                UpdateAllReceivers();
                return;
            }

            var addon = newPreview;
            if (first || capsState == CapsState.CapsAll)
                RefreshCapsState(ref addon);

            CurrentOutputValue += addon;
            _outputInsertIndex = CurrentOutputValue.Length;
            _caretPositionOwnedByUser = false;
            _finalizationPreviewLength = addon.Length;
            UpdateAllReceivers();

            if (isSendingKeysToWindows && !string.IsNullOrEmpty(addon))
                windowsKeySim.Keyboard.TextEntry(addon);
        }

        public void EndFinalizationPreview()
        {
            _finalizationPreviewLength = 0;
        }

        public void Delete()
        {
            if (StreamingHoldShortenBlocked())
                return;
            if (isSendingKeysToWindows)
            {
                // invoke DELETE key
                
            }
            else if (fields.Count > 0 && fields[0].caretPosition < CurrentOutputValue.Length)
            {
                _caretPositionCache = fields[0].caretPosition;
                _numCharsAfterDeletionIndex = CurrentOutputValue.Length - fields[0].caretPosition;
                _newSuffix = CurrentOutputValue.Substring(fields[0].caretPosition, _numCharsAfterDeletionIndex);
                ReplaceOutput(_numCharsAfterDeletionIndex, _newSuffix.Substring(1,_newSuffix.Length-1), _newSuffix);
                foreach (var field in fields)
                    field.caretPosition = _caretPositionCache;
            }
        }

        /// <summary>One space at the caret, or at the end when the caret has not been placed.</summary>
        public void InsertSpace()
        {
            AppendOutputs(" ", false);
        }

        public void Enter()
        {
            if (isSendingKeysToWindows && !streamTextToPc)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.RETURN);
            }
            else if (streamTextToPc && StreamHotkey(StreamEventType.Enter))
            {
            }
            else if (fields.Count > 0 || displays.Count > 0)
                AppendOutputs("\n",false);
        }

        public void Undo()
        {
            if (StreamHotkey(StreamEventType.Undo))
                return;
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_Z);
            }
        }

        public void Redo()
        {
            if (StreamHotkey(StreamEventType.Redo))
                return;
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_Y);
            }
        }

        public void Tab()
        {
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.TAB);
            }   
        }

        public void ToggleAlt()
        {
            alt = !alt;
            ToggleKeyHandler.Instance.ToggleVisibility(ToggleKeyHandler.ToggleKeyType.alt, alt);
            OnAlt?.I(alt);
        }

        public void ToggleShift()
        {
            shift = !shift;
            ToggleKeyHandler.Instance.ToggleVisibility(ToggleKeyHandler.ToggleKeyType.shift, shift);
            OnShift?.I(shift);
            // Shift-only layer: sticky caps until shift is toggled off (CapsAll path in AppendOutputs / RefreshCapsState).
            if (!alt && !ctrl)
            {
                if (shift)
                {
                    capsState = CapsState.CapsAll;
                    OnCaps?.I(true);
                }
                else if (capsState == CapsState.CapsAll)
                {
                    capsState = CapsState.lower;
                    OnCaps?.I(false);
                }
            }
        }

        public void ToggleCtrl()
        {
            ctrl = !ctrl;
            ToggleKeyHandler.Instance.ToggleVisibility(ToggleKeyHandler.ToggleKeyType.ctrl, ctrl);
            OnShift?.I(ctrl);
        }

        public void AltTab()
        {

        }

        public void AltShiftTab()
        {

        }

        public void CapitalizeNextLetter()
        {
            capsState = CapsState.CapsOne;
            OnCaps?.I(true);
        }

        public void ToggleCaps()
        {
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.KeyPress(VirtualKeyCode.CAPITAL);
            }
            else 
            {
                if (capsState != CapsState.CapsAll)
                    capsState = CapsState.CapsAll;
                else capsState = CapsState.lower;
            }
        }

        public void Escape()
        {
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.KeyPress(VirtualKeyCode.ESCAPE);
            }
        }

        public void Copy()
        {
            if (StreamHotkey(StreamEventType.Copy))
                return;
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_C);
                return;
            }
            if (!TryGetSelectionForEdit(out var selected, out _, out _))
            {
                ClearClipboard();
                return;
            }
            StoreClipboard(selected);
        }

        public void Paste()
        {
            if (StreamHotkey(StreamEventType.Paste))
                return;
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_V);
                return;
            }
            var clip = ReadClipboard();
            if (string.IsNullOrEmpty(clip))
                return;
            AppendTypingOutput(clip);
            UpdateAllReceivers();
        }

        public void Cut()
        {
            if (streamTextToPc && StreamRuntime.CanSend)
            {
                StreamRuntime.Instance.SetSuppressMirror(true);
                CutLocal();
                StreamRuntime.Instance.SetSuppressMirror(false);
                StreamRuntime.Instance.NotifyHotkey(StreamEventType.Cut);
                return;
            }
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_X);
                return;
            }
            CutLocal();
        }

        void CutLocal()
        {
            if (!TryGetSelectionForEdit(out var selected, out int anchor, out int focus))
                return;
            StoreClipboard(selected);
            DeleteSelectionInBuffer(anchor, focus, prefixSpaceIfNeeded: false);
            _selectionAnchorCache = _caretPositionCache;
            UpdateAllReceivers();
        }

        public void ToggleBold()
        {
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_B);
            }
        }

        public void ToggleItalics()
        {
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_C);
            }
        }

        public void ToggleUnderline()
        {
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_U);
            }
        }

        /// <summary>Deprecated hotkey slot — caret is gesture-driven in 0.5.</summary>
        public void MoveCursor() { }

        /// <summary>Deprecated hotkey slot — caret is gesture-driven in 0.5.</summary>
        public void DragCursor() { }

        /// <summary>Deprecated hotkey slot — caret is gesture-driven in 0.5.</summary>
        public void DragWordHighlight() { }

        public void SelectAll()
        {
            if (StreamHotkey(StreamEventType.SelectAll))
            {
                if (!TryGetPrimaryField(out var streamField))
                    return;
                int streamLen = streamField.text?.Length ?? 0;
                LextingCaretLayout.SetSelection(streamField, 0, streamLen);
                NotifyUserCaretEdit(streamLen, 0);
                return;
            }
            if (isSendingKeysToWindows)
            {
                windowsKeySim.Keyboard.ModifiedKeyStroke(VirtualKeyCode.CONTROL, VirtualKeyCode.VK_A);
                return;
            }
            if (!TryGetPrimaryField(out var field))
                return;
            int len = field.text?.Length ?? 0;
            LextingCaretLayout.SetSelection(field, 0, len);
            NotifyUserCaretEdit(len, 0);
        }

        public void DeleteSelectionOrBackspaceChar()
        {
            if (IsWordModeEditingActive())
                return;
            if (StreamingHoldShortenBlocked())
                return;
            // A real highlight deletes that span only. A collapsed caret still deletes the one
            // character before the bar — a stale anchor used to eat a different span in the middle.
            if (TryGetOwnedSelection(out _, out _))
            {
                PlayBackspaceClickAudio(CharBackspaceClickVolume);
                DeleteOwnedSelectionAndPlaceCaret();
                return;
            }
            var text = CurrentOutputValue ?? "";
            int caret = Mathf.Clamp(EffectiveCaretIndex(), 0, text.Length);
            if (caret <= 0 || text.Length == 0)
                return;
            PlayBackspaceClickAudio(CharBackspaceClickVolume);
            int at = caret - 1;
            CurrentOutputValue = text.Remove(at, 1);
            if (at < (CurrentOutputValue?.Length ?? 0))
                NotifyUserCaretEdit(at, at);
            else
                ResetTypingCaretToEnd();
            UpdateAllReceivers();
        }

        public void ApplyCaretArrowStep(ArrowKey key, bool shift, bool ctrl, bool shiftCtrlWord)
        {
            if (!TryGetPrimaryField(out var field))
                return;
            if (field.text != CurrentOutputValue)
                field.text = CurrentOutputValue;
            LextingCaretLayout.EnsureTextGenerator(field);
            int caret = EffectiveCaretIndex();
            LextingCaretLayout.SetCaret(field, caret);
            int focus = caret;
            int anchor = caret;
            if ((shift || shiftCtrlWord)
                && _caretPositionOwnedByUser
                && _selectionAnchorCache != _caretPositionCache)
                anchor = _selectionAnchorCache;
            string text = CurrentOutputValue ?? "";

            if (shiftCtrlWord)
            {
                focus = key switch
                {
                    ArrowKey.left => LextingCaretLayout.PreviousWordBoundary(text, focus),
                    ArrowKey.right => LextingCaretLayout.NextWordBoundary(text, focus),
                    ArrowKey.up => LextingCaretLayout.LineUpCharacterPosition(field, focus, false),
                    ArrowKey.down => LextingCaretLayout.LineDownCharacterPosition(field, focus, false),
                    _ => focus
                };
                LextingCaretLayout.SetSelection(field, anchor, focus);
                var wordLen = Mathf.Abs(focus - anchor);
                OnCursorShiftWordMove?.I(key, wordLen, LextingCaretLayout.GetSelectedText(field));
            }
            else if (ctrl)
            {
                focus = key switch
                {
                    ArrowKey.left => LextingCaretLayout.PreviousWordBoundary(text, focus),
                    ArrowKey.right => LextingCaretLayout.NextWordBoundary(text, focus),
                    ArrowKey.up => LextingCaretLayout.LineUpCharacterPosition(field, focus, true),
                    ArrowKey.down => LextingCaretLayout.LineDownCharacterPosition(field, focus, true),
                    _ => focus
                };
                LextingCaretLayout.SetCaret(field, focus);
                OnCursorMove?.I(key);
            }
            else if (shift)
            {
                focus = StepCaret(field, focus, key);
                LextingCaretLayout.SetSelection(field, anchor, focus);
                OnCursorShiftMove?.I(key, LextingCaretLayout.GetSelectedText(field));
            }
            else
            {
                focus = StepCaret(field, focus, key);
                LextingCaretLayout.SetCaret(field, focus);
                OnCursorMove?.I(key);
            }

            if (shift || shiftCtrlWord)
                NotifyUserCaretEdit(focus, anchor);
            else
                NotifyUserCaretEdit(focus, focus);
        }

        public void ApplyCaretDragToIndex(int index, bool selecting, int selectionAnchor)
        {
            if (!TryGetPrimaryField(out var field))
                return;
            if (field.text != CurrentOutputValue)
                field.text = CurrentOutputValue;
            index = LextingCaretLayout.ClampIndex(field, index);
            selectionAnchor = LextingCaretLayout.ClampIndex(field, selectionAnchor);
            int anchor = selecting ? selectionAnchor : index;
            NotifyUserCaretEdit(index, anchor);
            _lastAppliedCaretFocus = index;
            _lastAppliedCaretAnchor = anchor;
            SyncReceiverCaretVisuals();
        }

        private static int StepCaret(InputField field, int focus, ArrowKey key)
        {
            return key switch
            {
                ArrowKey.left => Mathf.Max(0, focus - 1),
                ArrowKey.right => Mathf.Min(field.text.Length, focus + 1),
                ArrowKey.up => LextingCaretLayout.LineUpCharacterPosition(field, focus, false),
                ArrowKey.down => LextingCaretLayout.LineDownCharacterPosition(field, focus, false),
                _ => focus
            };
        }
        #endregion Hotkey functions

        #region unit tests
        public void UNITTEST_DeletionCommand()
        {
            CurrentOutputValue = "This is a test.";
            UpdateAllReceivers();
            if (fields.Count > 0)
            {
                fields[0].caretPosition = 3;
            }
        }

        /// <summary>
        /// to repro: try to type the words "the quick "
        /// current result: 
        ///     When you move rHand from q to k (on its way toward c), output should become "the quk".
        ///     Instead, it becomes "thquk" by deleting too many preceding chars on the server-side only.
        /// This method simulates that execution pattern while debuggers can run on both client & server
        /// in two simultaneous instances of Unity. This method executes on client. Server is standing by.
        /// </summary>
        public void UnitTest_ReplaceAcrossLan()
        {
            this.WaitS(10, () => {
                ReplaceOutput(2, "quk", "qu");
            });
        }
        #endregion unit tests
    }
}


