using SimpleJSON;
using SpatialGestureText.Data;
using SpatialGestureText.EnglishDictionaries;
using SpatialGestureText.Hotkeys;
using SpatialGestureText.Input;
using SpatialGestureText.Interfaces;
using SpatialGestureText.Streaming;
using SpatialGestureText.Tutorial;
using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using System;
using System.Collections;
using System.Collections.Generic;
//using System.Diagnostics;
using System.IO;

using UnityEditor;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace SpatialGestureText.LetterCube
{
    /// <summary>
    /// Controls the construction of a word that will be submitted to output when a drag gesture is complete
    /// </summary>
    public class CubeWordAssemblyController : Singleton<CubeWordAssemblyController>
    {
        #region private vars
        [SerializeField] private CubeDragLineVisualizer _rightDragHandler, _leftDragHandler;
        private IController _leadingController;

        /// <summary>
        /// Actions that prevent race conditions during the addition of letters to the TwoZoneGrabState structure
        /// in a variety of sequences from user's hands
        /// </summary>
        /// <summary>
        /// index iterators, always reset upon use, cached to cut down on mem garbage 
        /// </summary>
        private int _i, _j, _k;

        private string _previousComp = "";
        private string _previousCompLiteral = "";
        private int _rightLetterEpoch;
        private int _leftLetterEpoch;

        /// <summary>
        /// a cached reference of the word provided by the word list controller during final submission
        /// </summary>
        private string _finalWord;
        #endregion private vars

        #region public vars

        #region data model vars
        public List<JSONNode> tempWordList = new List<JSONNode>();
        public List<JSONNode> wordList = new List<JSONNode>();
        #endregion data model vars

        #region state vars
        public bool UnitTestWordListConstruction;
        public bool isWordAssemblyActive;
        public bool isWordScrollActive;

        // used to detect quick double-release during word submission (commit list index 0)
        public float timeSinceListDisplayBegan;

        private const float QuickFinalizationCommitWindowSeconds = 0.2f;

        /// <summary>
        /// True from the grab of a drill-down until the frame after its release.
        /// That release is the drill, so it must not also cycle conjugation.
        /// </summary>
        public bool DrillDownHoldsCycle { get; private set; }

        private bool _drillGrabArmed;
        private bool _drillGrabHandIsRight;
        private int _drillHoldEpoch;
        private Coroutine _streamingPointCancel;

        public SpatialGestureEvent OnWordAssemblyBecameInactive = new SpatialGestureEvent();


        #endregion state vars
        #endregion public vars

        #region init
        private void Awake()
        {

            TwoZoneGrabState.Clear();
            LextingDictionary.InitializeEnglishWordDatabase();
            LextingMacroDictionary.Initialize();
            RegisterAllEventsAndActions();

            //LextingDictionary.UnitTest_PageableRecordGetters();
        }
        #endregion init

        #region loops and timers
        //private void Update()
        //{
        //    #region Unit Tests
        //    if (UnitTestWordListConstruction)
        //    {
        //        UnitTestWordListConstruction = false;
        //        ConstructWordList();
        //    }
        //    #endregion Unit Tests
        //}
        #endregion loops and timers

        #region event handlers
        private void RegisterAllEventsAndActions()
        {
            this.Wait(() => LextingController.Instance.IsReady(), () => {
                _leadingController = LextingController.Instance;
                this.Subscribe(_rightDragHandler.LineTracingActivated, OnRightLineTracingActivated);
                this.Subscribe(_leftDragHandler.LineTracingActivated, OnLeftLineTracingActivated);
                this.Subscribe(_leadingController.OutputBegan, OnOutputBegan);
                this.Subscribe(Lexting.input.OnHandTrackingToggled, (on) => {});
                this.Subscribe(Lexting.input.OnIndexPointing, OnIndexPointing);
            });
        }

        private void OnRightLineTracingActivated(bool on)
        {
            //Debug.Log(string.Format("OnRightLineTracingActivated - " +
            //    "_leftDragHandler.isLineTracingActive? {0} " +
            //    "isWordAssemblyActive? {1}",
            //    _leftDragHandler.isLineTracingActive,
            //    isWordAssemblyActive));

            if (!on)
            {
                // Apply the cell this hand is still on before dropping queued waits. Release
                // used to increment the epoch first, so a fast 3rd/4th letter never entered the grab.
                FlushLiveLetterIntoGrab(true);
                // Drop letters queued while this grab had no first letter yet. Those waits
                // are not cancelled, and the next grab would otherwise apply them.
                _rightLetterEpoch++;
                return;
            }

            // A center-key tap used to start this line before the trigger was assigned.
            var trigger = LextingController.Instance != null ? LextingController.Instance.currentRightTrigger : null;
            if (trigger == null)
                return;
            trigger.SetStartingIndex(true);
            if (_leftDragHandler.isLineTracingActive && !isWordAssemblyActive && !IsSingleLetterTutorialTyping()
                && !StreamRuntime.IsPairing)
            {
                BeginWordAssembly();
            }
        }

        private void OnLeftLineTracingActivated(bool on)
        {
            //Debug.Log(string.Format("OnLeftLineTracingActivated - " +
            //    "_righttDragHandler.isLineTracingActive? {0} " +
            //    "isWordAssemblyActive? {1}",
            //    _rightDragHandler.isLineTracingActive,
            //    isWordAssemblyActive));

            if (!on)
            {
                FlushLiveLetterIntoGrab(false);
                _leftLetterEpoch++;
                return;
            }

            // Must set on the tracing hand's trigger; was wrongly using currentRightTrigger (QA-M3-050).
            var trigger = LextingController.Instance != null ? LextingController.Instance.currentLeftTrigger : null;
            if (trigger == null)
                return;
            trigger.SetStartingIndex(false);
            if (_rightDragHandler.isLineTracingActive && !isWordAssemblyActive && !IsSingleLetterTutorialTyping()
                && !StreamRuntime.IsPairing)
            {
                BeginWordAssembly();
            }
        }

        /// <summary>
        /// Second-hand insert can land before that hand's drag line starts. Begin assembly
        /// here so the letter is written into the word slot instead of after it.
        /// </summary>
        public void TryBeginWordAssemblyFromGrab(bool right)
        {
            if (isWordAssemblyActive || IsSingleLetterTutorialTyping() || StreamRuntime.IsPairing)
                return;

            var otherLine = right ? _leftDragHandler : _rightDragHandler;
            if (otherLine == null || !otherLine.isLineTracingActive)
                return;

            var trigger = LextingController.Instance != null
                ? (right ? LextingController.Instance.currentRightTrigger : LextingController.Instance.currentLeftTrigger) as TwoZoneTrigger
                : null;
            trigger?.SetStartingIndex(right);
            BeginWordAssembly();
        }

        private void BeginWordAssembly()
        {
            isWordAssemblyActive = true;
            Lexting.printer.OnWordAssemblyBegan();
        }

        /// <summary>
        /// Initializes the assembler when the first letter of an assembly has just been submitted.
        /// </summary>
        /// <param name="right">if true, the right hand submitted the first letter, otherwise left did.</param>
        /// <param name="outputLetter">the first letter of the new assembly</param>
        private void OnOutputBegan(bool right, string outputLetter)
        {

            if (!Lexting.input.inputActive) return;
            if (IsSingleLetterTutorialTyping())
                return;
            // Pairing appends digits at the tail. Assembler return-to-start would erase them.
            if (StreamRuntime.IsPairing)
                return;
            var epoch = right ? _rightLetterEpoch : _leftLetterEpoch;
            // Local closure: a shared field let the second hand replace the first hand's pending init.
            UnityAction init = () => {
                if ((right ? _rightLetterEpoch : _leftLetterEpoch) != epoch)
                    return;
                _previousComp = TwoZoneGrabState.comp;

                TwoZoneGrabState.SetCurrent(right, true, outputLetter);
                if (!string.IsNullOrEmpty(TwoZoneGrabState.comp))
                    ConstructWordList();

                if (TwoZoneGrabState.comp.Length == 3)
                {
                    _previousComp = TwoZoneGrabState.compSingle(!right) + outputLetter;
                    RefreshInProgressWordOutput(right);
                }
            };

            // Insert already chose this letter. Waiting for the drag line left firstReady
            // false for a frame, so the 3rd/4th letter wait missed a fast release.
            init();
        }

        /// <summary>
        /// Drag was active in both hands and has just been released by the first hand.
        /// Toggle drag capability off and turn list scroll on.
        /// </summary>
        public void HandleFourLetterSubmission(bool right)
        {
            // Hover and AddLetter can still be a frame behind the hands. Read the live cells
            // before the dictionary rebuild, including a 3rd/4th swap such as quci → quic.
            FlushLiveGrabLetters();
            // Cube label uses grab comp; list may be stale from flip-path dictionary (e.g. look → loog/loogie).
            RebuildWordListFromGrabComp();
            isWordScrollActive = true;
            LextingWordListController.Instance.ShowList(true);
            _leadingController.ToggleCharDisplay(false);
            timeSinceListDisplayBegan = Time.time;
            ResetDrillDownState();
            _leftDragHandler.ResetStateToIdle(true);
            _rightDragHandler.ResetStateToIdle(true);
        }

        /// <summary>
        /// Refreshes the entire current word being assembled.
        /// </summary>
        /// <param name="final">if true, this is the final submission of a change for this word</param>
        private void UpdateFullWord(bool final)
        {
            if (final && DidReleaseBothQuickly())
            {
                TryUpdateFastWord();
                return;
            }

            TryUpdateFastWord();
            TryUpdateRegularWord(final);
        }

        /// <summary>
        /// User may have selected an empty slot in the spatial list or released both hands simultaneously.
        /// in either case, they want the default unconjugated first found word. This method provides it.
        /// </summary>
        private void TryUpdateFastWord()
        {
            if ((Lexting.finalizer.currentWord == null
                    || string.IsNullOrEmpty(Lexting.finalizer.currentWord.text)
                    || DidReleaseBothQuickly()) && Lexting.finalizer.wordList.Count > 0)
            {
                if (Lexting.finalizer.UsesMacroOutput())
                    Lexting.finalizer.PushLiveFinalizationPreviewForAssembler(
                        TwoZoneWordListController.Instance.GetDefaultFirstWord());
                else
                {
                    var word = TwoZoneWordListController.Instance.GetDefaultFirstWord();
                    Lexting.printer.SubtractWord(false);
                    Lexting.printer.AppendOutputs(word, true);
                }
            }
        }

        /// <summary>
        /// Refreshes output during word assembly based upon the latest change in user's hand position or orientation.
        /// </summary>
        /// <param name="final">if true, this is the final submission of a change for this word.</param>
        private void TryUpdateRegularWord(bool final)
        {
            if (Lexting.finalizer.isSpatialListActive
                    && Lexting.finalizer.currentWordObject.wordNode != null)
            {
                if (Lexting.finalizer.UsesMacroOutput())
                {
                    _finalWord = TwoZoneWordListController.Instance.GetConjugatedPunctuatedWord(final);
                    if (final)
                    {
                        Lexting.finalizer.CommitMacroFinalizationToPrinter(_finalWord);
                        if (Lexting.inputManager.isDesktop)
                            Lexting.printer.RefreshCapsState(ref _finalWord);
                    }
                    else
                        Lexting.finalizer.PushLiveFinalizationPreviewForAssembler(_finalWord);
                }
                else
                {
                    Lexting.printer.SubtractWord(false);
                    if (final)
                    {
                        _finalWord = TwoZoneWordListController.Instance.GetConjugatedPunctuatedWord(final);
                        Lexting.printer.AppendOutputs(_finalWord, true);

                        if (Lexting.inputManager.isDesktop)
                        {
                            Lexting.printer.RefreshCapsState(ref _finalWord);
                            //LextingStreamClient._.Instance.AppendServerRpc(_finalWord);
                        }
                    }
                    else
                        Lexting.printer.AppendOutputs(TwoZoneWordListController.Instance.GetConjugatedPunctuatedWord(final), true);
                }
            }
        }

        /// <summary>
        /// Both hands released soon after finalization opened — commit word list index 0, not hover/conjugation carry-over.
        /// </summary>
        private bool DidReleaseBothQuickly()
        {
            if (Lexting.rhState == HandGestureState.Insert || Lexting.lhState == HandGestureState.Insert)
                return false;

            return Time.time - timeSinceListDisplayBegan < QuickFinalizationCommitWindowSeconds;
        }

        /// <summary>
        /// Drag was active in both hands but it has just been released by the last hand.
        /// Output the currently selected word and turn off the word assembler.
        /// </summary>
        public void HandleFullWordSubmission()
        {
            //string logOutput = "HandleFullWordSubmission - about to output full word - " +
            //    " current output: " + LextingOutputManager.Instance.CurrentOutputValue +
            //    " currentScrollIndex: " + _currentScrollIndex +
            //    " current word: " + currentWord +
            //    " wordList: ";
            //if (wordList.Count > 0)
            //    for (_i = 0; _i < wordList.Count; _i++)
            //        logOutput += " " + _i + ":" + wordList[i]["default"].Value;
            //Debug.Log(((logOutput.Length > 0) ? logOutput : logOutput + "empty"));

           // Debug.Log("FullWordSubmission executed.");

            ResetDrillDownState();
            UpdateFullWord(true);
            DeactivateWordAssembler();
            _leadingController.FlashCubeHighlight(true);
        }

        /// <summary>
        /// The open hand has closed while the other stays closed. Remember a drill if the
        /// left hand is on a stem. The drill itself waits for the matching release.
        /// </summary>
        public void BeginDrillGrab(bool right)
        {
            if (Lexting.finalizer == null || !Lexting.finalizer.isSpatialListActive || Lexting.finalizer.isMacroFinalization)
                return;

            var node = Lexting.finalizer.currentWordObject.wordNode;
            if (!IsDrillable(node))
                return;
            if (_drillGrabArmed)
                return;

            _drillGrabArmed = true;
            _drillGrabHandIsRight = right;
            DrillDownHoldsCycle = true;
            AcknowledgeDrillGrab();
        }

        /// <summary>
        /// The stem under the left hover shows "...". Bump that node and play the
        /// selection cue so the grab is acknowledged before the release drills.
        /// </summary>
        private static void AcknowledgeDrillGrab()
        {
            Lexting.audio?.Play("SelectionClick");
            TwoZoneCubeController.currentLeftTrigger?.Bump(() => { });
        }

        /// <summary>
        /// Grab-release of the same hand, with the other still closed. Drill into the
        /// current left-hand hover and leave that hand open so a later cycle tap is separate.
        /// </summary>
        public void CompleteDrillRelease(bool right)
        {
            if (!_drillGrabArmed)
                return;
            if (right != _drillGrabHandIsRight)
            {
                ReleaseDrillHoldNextFrame();
                return;
            }
            if (Lexting.finalizer == null || !Lexting.finalizer.isSpatialListActive || Lexting.finalizer.isMacroFinalization)
            {
                ReleaseDrillHoldNextFrame();
                return;
            }

            var node = Lexting.finalizer.currentWordObject.wordNode;
            if (IsDrillable(node))
                EnterDrillDown(node);
            ReleaseDrillHoldNextFrame();
        }

        private void OnIndexPointing(bool right)
        {
            if (!isWordAssemblyActive)
                return;

            // 216 skipped this cancel only after both fists had opened. The first hand
            // opening still matched pointing while the other fist stayed closed, and
            // BackWord deleted the word that release was keeping. Wait to see whether
            // the other hand also opens. A real cancel leaves that fist closed.
            if (Lexting.printer != null && Lexting.printer.streamTextToPc)
            {
                if (_streamingPointCancel != null)
                    StopCoroutine(_streamingPointCancel);
                _streamingPointCancel = StartCoroutine(ConfirmStreamingPointCancel());
                return;
            }

            Lexting.printer.BackWord();
            DeactivateWordAssembler();
        }

        private IEnumerator ConfirmStreamingPointCancel()
        {
            yield return new WaitForSeconds(0.75f);
            _streamingPointCancel = null;
            if (!isWordAssemblyActive)
                yield break;
            bool otherStillGrabbing =
                LextingHandGrabMetrics.IsLetterGrabActive(true)
                || LextingHandGrabMetrics.IsLetterGrabActive(false)
                || Lexting.handState(true) == HandGestureState.Insert
                || Lexting.handState(false) == HandGestureState.Insert;
            if (!otherStillGrabbing)
                yield break;
            Lexting.printer.BackWord();
            DeactivateWordAssembler();
        }
        #endregion event handlers

        #region helper methods
        public void DeactivateWordAssembler()
        {
            // Close finalization before restoring hover. ResetAllTriggers re-enters the
            // current left node, and SelectWord while the list is still open replaced the
            // just-committed default with the word on that letter node (an → ant, all → Allah).
            // Hover still has to come back afterward so a same-node rotation can type (ouch).
            FinishDeactivation();
            _leadingController.ResetAllTriggers();
        }

        public void DeactivateWordAssembler(bool right)
        {
            FinishDeactivation();
            _leadingController.ResetAllTriggers(right);
        }

        private void FinishDeactivation()
        {
            if (_streamingPointCancel != null)
            {
                StopCoroutine(_streamingPointCancel);
                _streamingPointCancel = null;
            }
            TwoZoneGrabState.Clear();
            tempWordList.Clear();
            isWordAssemblyActive = false;
            isWordScrollActive = false;
            Lexting.finalizer.ShowList(false);
            // Caret sits on the following word, or at the end when this word was the last.
            // Drop any pinch that the releasing grab still looks like, so it cannot drag the caret to 0.
            SpatialGestureText.LextingCaretGestureController.Instance?.CancelDragAfterWordCommit();
            Lexting.printer.PlaceCaretAfterWordMode();
            if (_leadingController != null)
                _leadingController.ToggleCharDisplay(true);
            timeSinceListDisplayBegan = 0;
            ResetDrillDownState();
            OnWordAssemblyBecameInactive?.I();
        }

        /// <summary>
        /// As soon as drag is confirmed begun in both hands, we add all the possible words that start with
        /// the first two entry letters to a new list and display the top entry as potential output for the user.
        /// Later, as the user types, the list will contract to fewer options as this method gets
        /// called each time either hand creates a change in the search string. Each time the search string
        /// gest longer, this method filters down to fewer total results.
        /// </summary>
        private void ConstructWordList()
        {
            //Debug.Log("word list construction primed - currentWord: " + currentWord);
            //Debug.Log("current word length is " + currentWord.Length + " and isWordAssemblyActive is " + isWordAssemblyActive);
            if (!isWordAssemblyActive) return;
            // Finalizer list is fixed at first hand release (RebuildWordListFromGrabComp); re-running macro/dict here during scroll/conjugation can re-open tt over they.
            if (isWordScrollActive)
                return;

            if (TwoZoneGrabState.compLiteral.Length >= 2)
            {
                var comp = TwoZoneGrabState.compLiteral;
                ClearStaleMacroFinalizationUnlessTriggerComp(comp);
                if (TryOpenMacroFinalizationForComp(comp))
                    return;
                if (TryRefreshWordListForGrabComp(applyTranspositionCorrection: true, mutateGrabOnTranspose: false, out _))
                    Lexting.finalizer.UpdateWordList(tempWordList);
            }
        }

        /// <summary>
        /// Dictionary filter for current grab comp; optional swap of 3rd/4th when only the transposed form matches
        /// (e.g. loko → look). When the true comp is in the dictionary (look), the first search succeeds and no flip runs.
        /// </summary>
        private bool TryRefreshWordListForGrabComp(
            bool applyTranspositionCorrection,
            bool mutateGrabOnTranspose,
            out bool transpositionCorrected)
        {
            transpositionCorrected = false;
            var exact = TwoZoneGrabState.compLiteral;
            if (exact.Length < 2)
                return false;

            if (RefreshWordList(exact))
                return true;

            if (!applyTranspositionCorrection || exact.Length < 4)
                return false;

            var altComp = TwoZoneGrabState.compWithFlippedSeconds;
            if (string.IsNullOrEmpty(altComp)
                || string.Equals(exact, altComp, StringComparison.OrdinalIgnoreCase)
                || !RefreshWordList(altComp))
                return false;

            // During live drag, do not swap grab seconds (hands stay on K/O); swap only at finalization entry.
            if (mutateGrabOnTranspose)
                TwoZoneGrabState.FlipSeconds();
            transpositionCorrected = true;
            return true;
        }

        /// <summary>
        /// Macro triggers (e.g. <c>aa</c>) are checked before dictionary so short triggers are not buried by lemmas (Aaron).
        /// If macro mode is still active but the comp is no longer an exact trigger (e.g. <c>thye</c> after <c>tt</c>), drop it so dictionary conjugation cannot append macro previews.
        /// </summary>
        private static void ClearStaleMacroFinalizationUnlessTriggerComp(string comp)
        {
            if (Lexting.finalizer.isMacroFinalization
                && !LextingMacroDictionary.TryGetTrigger(comp, out _))
                Lexting.finalizer.ClearMacroFinalizationModeIfActive();
        }

        /// <summary>
        /// Registered macro trigger — checked before dictionary lookup on the same comp (aa vs Aaron).
        /// </summary>
        private static bool TryOpenMacroFinalizationForComp(string comp)
        {
            if (string.IsNullOrEmpty(comp) || comp.Length < 2)
                return false;
            if (!LextingMacroDictionary.TryGetTrigger(comp, out var macroTrigger))
                return false;

            Lexting.finalizer.UpdateMacroWordList(macroTrigger);
            return true;
        }

        /// <summary>
        /// Get all words from the dictionary that match the provided 2-, 3-, or 4-digit search string.
        /// </summary>
        /// <param name="word"></param>
        /// <returns></returns>
        private bool RefreshWordList(string word)
        {
            // intx is not a dictionary prefix. It opens the second inter page, with normal punctuation.
            if (string.Equals(word, "intx", StringComparison.OrdinalIgnoreCase))
            {
                if (!LoadPreparedWords("inte"))
                    return false;
                ReplaceWordListWithDrillPage(BuildIntxFinalizationPage(tempWordList));
                return tempWordList.Count > 0;
            }

            if (!LoadPreparedWords(word))
                return false;

            // inte does not use fifth-letter grouping. inter... holds only the words that stay on this path.
            if (string.Equals(word, "inte", StringComparison.OrdinalIgnoreCase))
                ReplaceWordListWithDrillPage(BuildInteFinalizationPage(tempWordList));
            else if (word.Length >= 4 && tempWordList.Count > 8)
                ReplaceWordListWithDrillPage(BuildGroupedDrillPage(tempWordList, 5));
            return tempWordList.Count > 0;
        }

        private bool LoadPreparedWords(string word)
        {
            tempWordList.Clear();
            // Four-letter overflow roots need the full set so drill-down can group them.
            // Shorter comps keep the eight-result cap used by the live list.
            int limit = word.Length >= 4 ? 256 : 8;

            if (word.Length == 2)
                LextingDictionary.GetTwoLetterWords(ref tempWordList, word, limit);

            // 2-letter comps (e.g. th) must still drill the 3-letter dictionary (the); 4-letter comps must not.
            if (word.Length == 2 || word.Length == 3)
                LextingDictionary.DrillDownGet(ref tempWordList, word, LextingDictionary.threeLetterDictionary, limit);

            if (word.Length >= 4)
                LextingDictionary.DrillDownGet(ref tempWordList, word, LextingDictionary.longerWordDictionary, limit);
            else
                LextingDictionary.DrillDownGet(ref tempWordList, word, LextingDictionary.longerWordDictionary, limit);

            FilterWordListToCompPrefix(word);
            PrepareWordListForFinalization(word);
            return tempWordList.Count > 0;
        }

        private static readonly string[] LemmaConjugationKeys =
        {
            "verbSingular", "verbPlural", "verbParticiple", "verbPast",
            "nounSingular", "nounPlural", "adj", "adv",
        };

        /// <summary>
        /// One UI row per conjugation family: clone dictionary rows (never mutate shared nodes),
        /// drop records with identical conjugation slots, and set <c>default</c> to the shortest
        /// surface form that matches the user's comp (e.g. laz→lazy, lazi→laziness).
        /// </summary>
        private void PrepareWordListForFinalization(string comp)
        {
            if (tempWordList.Count == 0)
                return;

            var prefix = comp.ToLowerInvariant();
            var seenFamilies = new HashSet<string>();
            var prepared = new List<JSONNode>();

            foreach (var source in tempWordList)
            {
                var familyKey = LemmaFamilyFingerprint(source);
                if (!seenFamilies.Add(familyKey))
                    continue;

                var node = JSON.Parse(source.ToString());
                var listLemma = PickListLemmaForPrefix(node, prefix);
                if (!string.IsNullOrEmpty(listLemma))
                    node["default"] = listLemma;
                prepared.Add(node);
            }

            prepared.Sort(CompareWordListDisplayOrder);

            tempWordList.Clear();
            tempWordList.AddRange(prepared);
        }

        /// <summary>Finalizer index 0 = shortest lemma; longer matches sort toward higher indices.</summary>
        private static int CompareWordListDisplayOrder(JSONNode a, JSONNode b)
        {
            var da = a["default"]?.Value ?? "";
            var db = b["default"]?.Value ?? "";
            var byLength = da.Length.CompareTo(db.Length);
            if (byLength != 0)
                return byLength;
            return string.Compare(da, db, StringComparison.OrdinalIgnoreCase);
        }

        private static string LemmaFamilyFingerprint(JSONNode node)
        {
            var parts = new List<string>();
            foreach (var key in LemmaConjugationKeys)
                CollectLemmaForms(node[key], parts);
            // Bare headwords with no conjugation slots used to share one empty fingerprint,
            // so interstate was dropped as a duplicate of interim and never reached intx.
            if (parts.Count == 0)
                CollectLemmaForms(node["default"], parts);
            parts.Sort(StringComparer.OrdinalIgnoreCase);
            return string.Join("\0", parts);
        }

        private static void CollectLemmaForms(JSONNode field, List<string> parts)
        {
            if (field == null || field.IsNull)
                return;
            if (field.IsArray)
            {
                foreach (JSONNode child in field.AsArray)
                    CollectLemmaForms(child, parts);
                return;
            }
            if (field.IsString && !string.IsNullOrEmpty(field.Value))
                parts.Add(field.Value.ToLowerInvariant());
        }

        private static string PickListLemmaForPrefix(JSONNode node, string prefix)
        {
            string best = null;
            foreach (var key in LemmaConjugationKeys)
                Consider(node[key]);
            Consider(node["default"]);

            void Consider(JSONNode field)
            {
                if (field == null || field.IsNull)
                    return;
                if (field.IsArray)
                {
                    foreach (JSONNode child in field.AsArray)
                        Consider(child);
                    return;
                }
                if (!field.IsString)
                    return;
                var value = field.Value;
                if (string.IsNullOrEmpty(value)
                    || !value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return;

                if (best == null
                    || value.Length < best.Length
                    || (value.Length == best.Length
                        && string.Compare(value, best, StringComparison.OrdinalIgnoreCase) < 0))
                    best = value;
            }

            return best ?? node["default"]?.Value;
        }

        /// <summary>
        /// Drill-down buckets can over-collect; keep only lemmas that actually start with the user's comp prefix.
        /// </summary>
        private void FilterWordListToCompPrefix(string comp)
        {
            if (comp.Length < 2)
                return;

            var prefix = comp.ToLowerInvariant();
            for (var i = tempWordList.Count - 1; i >= 0; i--)
            {
                if (!RecordHasFormWithPrefix(tempWordList[i], prefix))
                    tempWordList.RemoveAt(i);
            }
        }

        private static bool RecordHasFormWithPrefix(JSONNode node, string prefix)
        {
            if (node == null)
                return false;

            var found = false;
            foreach (var key in LemmaConjugationKeys)
                found |= FormStartsWithPrefix(node[key], prefix);
            found |= FormStartsWithPrefix(node["default"], prefix);
            return found;
        }

        private static bool FormStartsWithPrefix(JSONNode field, string prefix)
        {
            if (field == null || field.IsNull)
                return false;
            if (field.IsArray)
            {
                foreach (JSONNode child in field.AsArray)
                {
                    if (FormStartsWithPrefix(child, prefix))
                        return true;
                }
                return false;
            }
            return field.IsString
                && !string.IsNullOrEmpty(field.Value)
                && field.Value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Rebuild finalizer choices from current grab comp (tutorial / stale-list recovery).</summary>
        public void RebuildWordListFromGrabComp()
        {
            var comp = TwoZoneGrabState.compLiteral;
            ClearStaleMacroFinalizationUnlessTriggerComp(comp);
            if (TryOpenMacroFinalizationForComp(comp))
                return;

            if (TryRefreshWordListForGrabComp(applyTranspositionCorrection: true, mutateGrabOnTranspose: true, out _))
            {
                Lexting.finalizer.UpdateWordList(tempWordList);
                return;
            }

            if (string.IsNullOrEmpty(comp) || comp.Length < 2)
                return;

            if (LextingMacroDictionary.TryGetTrigger(comp, out var macroTrigger))
            {
                Lexting.finalizer.UpdateMacroWordList(macroTrigger);
                return;
            }

            UpdateFinalizerWithSyntheticWord(comp);
        }

        private void UpdateFinalizerWithSyntheticWord(string word)
        {
            tempWordList.Clear();
            var node = new JSONObject();
            node["default"] = word;
            tempWordList.Add(node);
            Lexting.finalizer.UpdateWordList(tempWordList);
        }

        /// <summary>
        /// While word assembly is active, this method updates the latter two of the
        /// first four letters in the current word as each cursor drags into them.
        /// For example, User wants to spell "INTRODUCE". Drag begins w/ right hand on I 
        /// and left hand on N. Right drags into T. Left drags into R.
        /// The triggers for T and R each call this method respectively
        /// to update output. If User drags backward to return to I or N, previous submission 
        /// from that hand (T or R) is subtracted from output via this method too.
        /// This method also handles adding/updating the 2nd letter of single-hand drag input.
        /// </summary>
        public void AddLetter(bool right, string newLetter)
        {
            if (newLetter.Equals(" ")) return;

            var epoch = right ? _rightLetterEpoch : _leftLetterEpoch;
            // Local closure: a shared field let one hand replace the other hand's pending letter.
            UnityAction add = () => {
                if ((right ? _rightLetterEpoch : _leftLetterEpoch) != epoch)
                    return;
                var line = right ? _rightDragHandler : _leftDragHandler;
                if (line == null || !line.isLineTracingActive)
                    return;

                ApplySecondLetter(right, newLetter);
            };

            var drag = right ? _rightDragHandler : _leftDragHandler;
            // WaitUntil always slips a frame. Apply now when this grab already has its first letter.
            if (TwoZoneGrabState.firstReady(right) && drag != null && drag.isLineTracingActive)
                add();
            else
                this.Wait(() => TwoZoneGrabState.firstReady(right), add);
        }

        private void ApplySecondLetter(bool right, string newLetter)
        {
            _previousComp = TwoZoneGrabState.comp;
            _previousCompLiteral = TwoZoneGrabState.compLiteral;
            if (TwoZoneGrabState.returned(right, newLetter))
            {
                // Same cell as start counts as second letter when the other hand already has its second (LOKO left O).
                if (isWordAssemblyActive
                    && TwoZoneGrabState.firstReady(!right)
                    && TwoZoneGrabState.secondReady(!right))
                    TwoZoneGrabState.SetCurrent(right, false, newLetter);
                else
                    TwoZoneGrabState.SetCurrent(right, false, "");
            }
            else {
                if (TwoZoneGrabState.compSingleReady(right))
                    TwoZoneGrabState.currentReloaded = true;
                TwoZoneGrabState.SetCurrent(right, false, newLetter);
            }
            RefreshInProgressWordOutput(right);
        }

        /// <summary>
        /// Copy each hand's current cell into the grab. Used at release so a letter the
        /// cursor already reached is not lost to a pending hover or AddLetter wait.
        /// Skip once finalization is open: a later flush would undo a 3rd/4th flip.
        /// </summary>
        public void FlushLiveGrabLetters()
        {
            FlushLiveLetterIntoGrab(false);
            FlushLiveLetterIntoGrab(true);
        }

        private void FlushLiveLetterIntoGrab(bool right)
        {
            if (!isWordAssemblyActive || isWordScrollActive)
                return;
            if (Lexting.finalizer != null && Lexting.finalizer.isSpatialListActive)
                return;
            if (IsSingleLetterTutorialTyping() || StreamRuntime.IsPairing)
                return;

            var live = LiveLetter(right);
            if (string.IsNullOrEmpty(live) || live.Length != 1)
                return;

            if (!TwoZoneGrabState.firstReady(right))
            {
                // First letter is the grab-start cell, not wherever the cursor sat at release.
                // Falling back to the live cell after CAPS_1ST turned a missed T into U.
                var start = StartLetter(right);
                if (string.IsNullOrEmpty(start) || start.Length != 1)
                    start = live;
                TwoZoneGrabState.SetCurrent(right, true, start);
                if (!string.IsNullOrEmpty(TwoZoneGrabState.comp))
                    ConstructWordList();
            }

            if (!TwoZoneGrabState.firstReady(right))
                return;
            if (string.Equals(live, TwoZoneGrabState.second(right), StringComparison.Ordinal))
                return;
            // Sitting on the start cell is not a 4th letter. Dual-release fox used to
            // append f because the F hand never left F while the other hand already had x.
            // LOKO still records a return-to-start during the drag in UpdateWordAssembler.
            if (string.Equals(live, TwoZoneGrabState.first(right), StringComparison.Ordinal)
                && !TwoZoneGrabState.secondReady(right))
                return;

            ApplySecondLetter(right, live);
        }

        private static string LiveLetter(bool right)
        {
            var trigger = (right
                ? TwoZoneCubeController.currentRightTrigger
                : TwoZoneCubeController.currentLeftTrigger) as TwoZoneTrigger;
            if (trigger != null)
            {
                var pose = trigger.LetterForCurrentPose();
                if (!string.IsNullOrEmpty(pose))
                    return pose;
            }

            return TwoZoneTrigger.currentHighlightedLetter(right) ?? "";
        }

        private static string StartLetter(bool right)
        {
            var recorded = TwoZoneTrigger.StartingLetter(right);
            if (!string.IsNullOrEmpty(recorded) && recorded.Length == 1)
                return recorded;

            var roots = Lexting.controllers;
            var cube = roots == null ? null : (right ? roots.right : roots.left);
            var trigger = cube != null ? cube.TriggerAt(TwoZoneTrigger.StartingIndex(right)) : null;
            return trigger != null ? trigger.LetterForCurrentPose() : "";
        }


        
        public void SubtractLetter(bool right)
        {
            _previousComp = TwoZoneGrabState.comp;
            _previousCompLiteral = TwoZoneGrabState.compLiteral;
            if (!string.IsNullOrEmpty(TwoZoneGrabState.second(right)))
                TwoZoneGrabState.ReturnSecond(right);
            RefreshInProgressWordOutput(right);
        }

        /// <summary>
        /// While hands continue dragging during word assembly, 3rd and 4th input characters can change
        /// or be removed, necessitating a refresh of the latest displayed result. This method causes that refresh.
        /// </summary>
        private void RefreshInProgressWordOutput(bool right)
        {
            ConstructWordList();
            // 3 use cases: 1) a 2-hand unique comp is ready, or 2) a hand returned to its start, or 3) a 1-hand comp is ready,  
            if (!isWordScrollActive
                && (TwoZoneGrabState.compReady || TwoZoneGrabState.compLiteral.Length >= 4)
                && (!TwoZoneGrabState.comp.Equals(_previousComp)
                    || !TwoZoneGrabState.compLiteral.Equals(_previousCompLiteral)))
                RefreshTwoHandComp();  // use case 1
            else if (TwoZoneGrabState.returnedThisFrame && !TwoZoneGrabState.compSingleReadySolo(right))
                RefreshHandReturnToStart();     // use case 2
            else if (TwoZoneGrabState.compSingleReadySolo(right) || TwoZoneGrabState.returnedThisFrame)
            {
                if (TwoZoneGrabState.currentReloaded)
                    RefreshSingleHandReplacesSecondLetter(right);   // use case 3a
                else
                    RefreshSingleHandAddsSecondLetter(right);      // use case 3b
            }
        }

        private void RefreshSingleHandReplacesSecondLetter(bool right)
        {
            //if (Lexting.printer.CurrentOutputValue.Length > 0)
            //    LogOutputReceiver.Instance.Log($"Assembler RefreshSingleHandReplacesSecondLetter about to replace " +
            //        $"{Lexting.printer.CurrentOutputValue.Substring(Lexting.printer.CurrentOutputValue.Length - 1)} " +
            //        $"with {TwoZoneGrabState.compSingle(right).Substring(1)}");
            //else LogOutputReceiver.Instance.Log("Assembler RefreshSingleHandReplacesSecondLetter failed to replace output: output is empty");
            Lexting.printer.RemoveLastTypedCharacterForAssembly();
            TwoZoneGrabState.currentReloaded = false;
            Lexting.printer.AppendOutputs(TwoZoneGrabState.compSingle(right).Substring(1), false);
            TwoZoneGrabState.OnGrabStateChanged?.I();
        }

        private void RefreshHandReturnToStart()
        {
            //if (Lexting.printer.CurrentOutputValue.Length > 0)
            //    LogOutputReceiver.Instance.Log($"Assembler RefreshHandReturnToStart about to remove " +
            //        $"{Lexting.printer.CurrentOutputValue.Substring(Lexting.printer.CurrentOutputValue.Length - 1)}");
            //else LogOutputReceiver.Instance.Log("Assembler RefreshSingleHandReplacesSecondLetter failed to replace output: output is empty");
            Lexting.printer.RemoveLastTypedCharacterForAssembly();
            TwoZoneGrabState.returnedThisFrame = false;
            TwoZoneGrabState.OnGrabStateChanged?.I();
        }

        private void RefreshSingleHandAddsSecondLetter(bool right)
        {
            //LogOutputReceiver.Instance.Log($"Assembler Refreshsinglehandaddssecondletter about to add " +
            //        $"{TwoZoneGrabState.compSingle(right).Substring(1)}");
            Lexting.printer.AppendOutputs(TwoZoneGrabState.compSingle(right).Substring(1), false);
            TwoZoneGrabState.OnGrabStateChanged?.I();
        }

        private void RefreshTwoHandComp()
        {
            var next = AssemblyDisplayComp(TwoZoneGrabState.compLiteral, TwoZoneGrabState.comp);
            var prev = AssemblyDisplayComp(_previousCompLiteral, _previousComp);
            Lexting.printer.ReplaceOutput(prev.Length, next, prev);
        }

        /// <summary>Prefer literal comp when it carries a repeated start letter dropped from <see cref="TwoZoneGrabState.comp"/>.</summary>
        private static string AssemblyDisplayComp(string literal, string honorReturnComp)
        {
            if (!string.IsNullOrEmpty(literal) && literal.Length > (honorReturnComp?.Length ?? 0))
                return literal;
            return string.IsNullOrEmpty(honorReturnComp) ? literal : honorReturnComp;
        }

        private static bool IsSingleLetterTutorialTyping()
        {
            var tm = TutorialManager.Instance;
            return tm != null && tm.IsSingleLetterTutorialTypingStep;
        }

        private void ResetDrillDownState()
        {
            _drillHoldEpoch++;
            _drillGrabArmed = false;
            DrillDownHoldsCycle = false;
        }

        /// <summary>
        /// Keep the cycle hold through the release frame. CycleWord and this method can
        /// run in either order on the same gesture.
        /// </summary>
        private void ReleaseDrillHoldNextFrame()
        {
            var epoch = ++_drillHoldEpoch;
            _drillGrabArmed = false;
            this.WaitF(1, () =>
            {
                if (epoch != _drillHoldEpoch)
                    return;
                DrillDownHoldsCycle = false;
            });
        }

        private static bool IsDrillable(JSONNode node)
        {
            return node != null
                && node["drillMembers"] != null
                && node["drillMembers"].IsArray
                && node["drillMembers"].Count > 0;
        }

        private void EnterDrillDown(JSONNode node)
        {
            var members = new List<JSONNode>();
            foreach (JSONNode member in node["drillMembers"].AsArray)
                members.Add(member);

            List<JSONNode> page;
            if (node["drillContinue"] != null && node["drillContinue"].AsBool)
                page = PageDrillNodes(members);
            else if (node["drillFlat"] != null && node["drillFlat"].AsBool)
                page = PageDrillNodes(members);
            else if (string.Equals(node["drillStem"]?.Value, "inter", StringComparison.OrdinalIgnoreCase))
                page = BuildGroupedDrillPage(members, 6);
            else
                page = PageDrillNodes(members);

            ReplaceWordListWithDrillPage(page);
            Lexting.finalizer.UpdateWordList(tempWordList);
            Lexting.finalizer.SelectWord(TwoZoneCubeController.currentLeftTriggerIndex);
            // A dual open after drill-down must commit the hovered word, not list index 0.
            timeSinceListDisplayBegan = 0f;
        }

        private void ReplaceWordListWithDrillPage(List<JSONNode> page)
        {
            tempWordList.Clear();
            tempWordList.AddRange(page);
        }

        /// <summary>
        /// Group headwords by the next letter. One word shows in full. Several show the stem plus "...".
        /// A page that still exceeds eight nodes keeps seven and puts the rest behind "...".
        /// </summary>
        private List<JSONNode> BuildGroupedDrillPage(List<JSONNode> words, int stemLen)
        {
            var order = new List<string>();
            var groups = new Dictionary<string, List<JSONNode>>(StringComparer.OrdinalIgnoreCase);
            foreach (var word in words)
            {
                var key = DrillGroupKey(word, stemLen);
                if (!groups.TryGetValue(key, out var bucket))
                {
                    bucket = new List<JSONNode>();
                    groups[key] = bucket;
                    order.Add(key);
                }
                bucket.Add(word);
            }

            order.Sort(StringComparer.OrdinalIgnoreCase);
            var nodes = new List<JSONNode>();
            foreach (var key in order)
            {
                var bucket = groups[key];
                nodes.Add(bucket.Count == 1 ? bucket[0] : MakeStemNode(key, bucket));
            }
            return PageDrillNodes(nodes);
        }

        private static string DrillGroupKey(JSONNode node, int stemLen)
        {
            var word = (node["default"]?.Value ?? "").ToLowerInvariant();
            if (word.Length <= stemLen)
                return word;
            return word.Substring(0, stemLen);
        }

        private static JSONNode MakeStemNode(string stem, List<JSONNode> members)
        {
            members.Sort(CompareWordListDisplayOrder);
            return MakeStemNodeInOrder(stem, members, false);
        }

        /// <summary>
        /// inte keeps integer, integration, intel, intend, and intense on the first page.
        /// inter... opens only the inter words that are not moved to intx.
        /// </summary>
        private static List<JSONNode> BuildInteFinalizationPage(List<JSONNode> prepared)
        {
            var page = new List<JSONNode>();
            AddHeadword(page, prepared, "integer");
            AddHeadword(page, prepared, "integration");
            AddHeadword(page, prepared, "intel");
            AddHeadword(page, prepared, "intend");
            AddHeadword(page, prepared, "intense");
            page.Add(MakeFlatStem(prepared, "inter",
                "interact", "interest", "interim", "interior", "intermediate", "interpret", "interracial"));
            return page;
        }

        /// <summary>
        /// intx is the second inter page. intern... is the only stem. Punctuation stays the normal right-hand set.
        /// </summary>
        private static List<JSONNode> BuildIntxFinalizationPage(List<JSONNode> prepared)
        {
            var page = new List<JSONNode>();
            AddHeadword(page, prepared, "interface");
            AddHeadword(page, prepared, "interfere");
            page.Add(MakeFlatStem(prepared, "intern", "intern", "internal", "international", "internet"));
            AddHeadword(page, prepared, "intersect");
            AddHeadword(page, prepared, "interstate");
            AddHeadword(page, prepared, "interval");
            AddHeadword(page, prepared, "intervene");
            AddHeadword(page, prepared, "interview");
            return page;
        }

        private static void AddHeadword(List<JSONNode> page, List<JSONNode> prepared, string headword)
        {
            var node = FindHeadword(prepared, headword);
            if (node != null)
                page.Add(node);
            else
                Debug.LogWarning("Finalization page is missing headword " + headword);
        }

        private static JSONNode FindHeadword(List<JSONNode> prepared, string headword)
        {
            foreach (var node in prepared)
            {
                if (string.Equals(node["default"]?.Value, headword, StringComparison.OrdinalIgnoreCase))
                    return node;
            }
            return null;
        }

        private static JSONNode MakeFlatStem(List<JSONNode> prepared, string stem, params string[] headwords)
        {
            var members = new List<JSONNode>();
            foreach (var headword in headwords)
            {
                var node = FindHeadword(prepared, headword);
                if (node != null)
                    members.Add(node);
                else
                    Debug.LogWarning("Drill-down stem " + stem + " is missing headword " + headword);
            }
            return MakeStemNodeInOrder(stem, members, true);
        }

        private static JSONNode MakeStemNodeInOrder(string stem, List<JSONNode> members, bool flat)
        {
            var node = JSON.Parse(members[0].ToString());
            node["drillLabel"] = stem + "...";
            node["drillStem"] = stem;
            if (flat)
                node["drillFlat"] = true;
            var arr = new JSONArray();
            foreach (var member in members)
                arr.Add(member);
            node["drillMembers"] = arr;
            return node;
        }

        private static List<JSONNode> PageDrillNodes(List<JSONNode> nodes)
        {
            if (nodes == null || nodes.Count <= 8)
                return nodes ?? new List<JSONNode>();

            var page = nodes.GetRange(0, 7);
            var rest = nodes.GetRange(7, nodes.Count - 7);
            var source = FirstCommitNode(rest[0]);
            var cont = JSON.Parse(source.ToString());
            cont["default"] = source["default"];
            cont["drillLabel"] = "...";
            cont["drillContinue"] = true;
            var arr = new JSONArray();
            foreach (var node in rest)
                arr.Add(node);
            cont["drillMembers"] = arr;
            page.Add(cont);
            return page;
        }

        private static JSONNode FirstCommitNode(JSONNode node)
        {
            if (IsDrillable(node))
                return FirstCommitNode(node["drillMembers"][0]);
            return node;
        }
        #endregion helper methods

        #region Unit Tests

        #endregion Unit Tests
    }
}
