using SimpleJSON;
using SpatialGestureText.Data;
using SpatialGestureText.EnglishDictionaries;
using SpatialGestureText.Hotkeys;
using SpatialGestureText.Input;
using SpatialGestureText.Interfaces;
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
            if (_leftDragHandler.isLineTracingActive && !isWordAssemblyActive && !IsSingleLetterTutorialTyping())
            {
                isWordAssemblyActive = true;
                Lexting.printer.OnWordAssemblyBegan();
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
                _leftLetterEpoch++;
                return;
            }

            // Must set on the tracing hand's trigger; was wrongly using currentRightTrigger (QA-M3-050).
            var trigger = LextingController.Instance != null ? LextingController.Instance.currentLeftTrigger : null;
            if (trigger == null)
                return;
            trigger.SetStartingIndex(false);
            if (_rightDragHandler.isLineTracingActive && !isWordAssemblyActive && !IsSingleLetterTutorialTyping())
            {
                isWordAssemblyActive = true;
                Lexting.printer.OnWordAssemblyBegan();
            }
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

            if (right)
                this.Wait(() => _rightDragHandler.isLineTracingActive, init);
            else this.Wait(() => _leftDragHandler.isLineTracingActive, init);
        }

        /// <summary>
        /// Drag was active in both hands and has just been released by the first hand.
        /// Toggle drag capability off and turn list scroll on.
        /// </summary>
        public void HandleFourLetterSubmission(bool right)
        {
            // Cube label uses grab comp; list may be stale from flip-path dictionary (e.g. look → loog/loogie).
            RebuildWordListFromGrabComp();
            isWordScrollActive = true;
            LextingWordListController.Instance.ShowList(true);
            _leadingController.ToggleCharDisplay(false);
            timeSinceListDisplayBegan = Time.time;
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

            UpdateFullWord(true);
            DeactivateWordAssembler();
            _leadingController.FlashCubeHighlight(true);
        }

        private void OnIndexPointing(bool right)
        {
            if (isWordAssemblyActive)
            {
                Lexting.printer.BackWord();
                DeactivateWordAssembler();
            }
        }
        #endregion event handlers

        #region helper methods
        public void DeactivateWordAssembler()
        {
            _leadingController.ResetAllTriggers();
            FinishDeactivation();
        }

        public void DeactivateWordAssembler(bool right)
        {
            _leadingController.ResetAllTriggers(right);
            FinishDeactivation();
        }

        private void FinishDeactivation()
        {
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
            tempWordList.Clear();
            int limit = 8;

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
            };

            // Schedule 2nd letter for this hand to be added only after first letter has been initialized by OnOutputBegan:
            this.Wait(() => TwoZoneGrabState.firstReady(right), add);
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
        #endregion helper methods

        #region Unit Tests

        #endregion Unit Tests
    }
}
