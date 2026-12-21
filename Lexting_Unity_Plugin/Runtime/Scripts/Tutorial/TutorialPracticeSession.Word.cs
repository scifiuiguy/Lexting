using SpatialGestureText.LetterCube;
using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using System;
using UnityEngine;

namespace SpatialGestureText.Tutorial
{
    public partial class TutorialPracticeSession
    {
        private TutorialPracticeDrill _wordDrill;
        private string[] _wordTargets = Array.Empty<string>();
        private int _wordIndex;
        private int _wordRep;
        private string _wordAccepted = "";
        private bool _wordGestureOpen;
        private bool _sentencePeriodPromptShown;

        private void StartWordEasy()
        {
            StartWordDrill(TutorialPracticeDrill.WordEasy, TutorialWordCopy.EasyWords, TutorialPracticeBestTimes.WordEasyKey);
        }

        private void StartWordHard()
        {
            StartWordDrill(TutorialPracticeDrill.WordHard, TutorialWordCopy.HardWords, TutorialPracticeBestTimes.WordHardKey);
        }

        private void StartWordRandom()
        {
            StartWordDrill(
                TutorialPracticeDrill.WordRandom,
                new[] { TutorialWordCopy.PickRandomLongerWord() },
                null);
        }

        private void StartSentence()
        {
            StartWordDrill(
                TutorialPracticeDrill.Sentence,
                TutorialWordCopy.SentenceWords,
                TutorialPracticeBestTimes.SentenceKey);
        }

        private void StartWordDrill(TutorialPracticeDrill drill, string[] targets, string bestKey)
        {
            StopRoutines();
            _alphabetActive = false;
            _wordActive = true;
            _finished = false;
            _acceptingLetters = false;
            _wordDrill = drill;
            _wordTargets = targets ?? Array.Empty<string>();
            _wordIndex = 0;
            _wordRep = 0;
            _wordAccepted = "";
            _wordGestureOpen = false;
            _sentencePeriodPromptShown = false;
            ClearPracticeOutput();
            KeepCaretAtEnd();
            DeactivateWordMode();

            // Random is open-ended practice. It has no clock and no finish row.
            if (drill == TutorialPracticeDrill.WordRandom)
                _timer.Hide();
            else
                _timer.ShowAndReset(bestKey);
            if (!string.IsNullOrEmpty(bestKey)
                && TutorialPracticeBestTimes.TryGetLabel(bestKey, out var best))
            {
                ShowPrompt("Your previous best time was " + best + ". See if you can beat it!");
                _precursorWait = this.CancellableWaitS(PrecursorSeconds, BeginWordPrompts);
                return;
            }

            BeginWordPrompts();
        }

        private void BeginWordPrompts()
        {
            if (!_wordActive || _finished)
                return;
            _acceptingLetters = true;
            ShowWordPrompt();
        }

        private void UpdateWordDrill()
        {
            if (Lexting.printer == null)
                return;

            KeepCaretAtEnd();
            if (_finished || !_acceptingLetters)
                return;

            // A lone t, or th grabbed together, is the chord in progress. Judging it
            // deleted those letters while the grab still remembered them, so release
            // could not commit the word. Judge only after the grab has closed.
            if (WordGestureOpen())
            {
                _wordGestureOpen = true;
                if (_wrongLetterRoutine != null)
                {
                    StopCoroutine(_wrongLetterRoutine);
                    _wrongLetterRoutine = null;
                    RestoreOutputColors();
                }

                if (_wordDrill != TutorialPracticeDrill.WordRandom)
                    StartClockOnFirstGrab();
                UpdateSentencePeriodPrompt();
                return;
            }

            var output = Lexting.printer.CurrentOutputValue ?? "";
            if (output == _wordAccepted)
            {
                _wordGestureOpen = false;
                RestoreSentenceWordPrompt();
                return;
            }

            var expected = _wordAccepted + TutorialWordCopy.ExpectedCommit(CurrentWordTarget());
            // Hard starts with the, not The. CAPS_1ST is not required, and a capital The still counts.
            if (output == expected
                || (_wordDrill == TutorialPracticeDrill.WordHard
                    && _wordIndex == 0
                    && string.Equals(output, expected, StringComparison.OrdinalIgnoreCase)))
            {
                _wordGestureOpen = false;
                AcceptWordCommit();
                return;
            }

            // Still letters, not a submitted word. Leave them for the rest of the grab.
            // A fast release can close the grab between frames, so a finished word is
            // judged even if this drill never saw the grab open.
            if (!IsSubmittedWord(output))
                return;

            _wordGestureOpen = false;
            RejectWrongWord();
        }

        private static bool WordGestureOpen()
        {
            if (Lexting.assembler != null
                && (Lexting.assembler.isWordAssemblyActive || Lexting.assembler.isWordScrollActive))
                return true;
            if (Lexting.finalizer != null && Lexting.finalizer.isSpatialListActive)
                return true;
            if (Lexting.controllers != null)
            {
                if (Lexting.lhLine != null && Lexting.lhLine.isLineTracingActive)
                    return true;
                if (Lexting.rhLine != null && Lexting.rhLine.isLineTracingActive)
                    return true;
            }

            return !string.IsNullOrEmpty(TwoZoneGrabState.comp)
                   || !string.IsNullOrEmpty(TwoZoneGrabState.compLiteral);
        }

        /// <summary>A released word ends in a space or punctuation. Bare letters are still the chord.</summary>
        private bool IsSubmittedWord(string output)
        {
            if (string.IsNullOrEmpty(output) || output.Length <= _wordAccepted.Length)
                return false;
            if (!output.StartsWith(_wordAccepted, StringComparison.Ordinal))
                return true;

            var added = output.Substring(_wordAccepted.Length);
            if (added.Length == 0)
                return false;
            var last = added[added.Length - 1];
            return last == ' ' || ".!?,:;\"'".IndexOf(last) >= 0;
        }

        private void AcceptWordCommit()
        {
            _wordAccepted += TutorialWordCopy.ExpectedCommit(CurrentWordTarget());
            if (Lexting.printer != null && Lexting.printer.CurrentOutputValue != _wordAccepted)
                Lexting.printer.UpdateOutputs(_wordAccepted);
            KeepCaretAtEnd();

            _wordRep++;
            var repsNeeded = _wordDrill == TutorialPracticeDrill.Sentence
                ? 1
                : TutorialWordCopy.RepsPerWord;
            if (_wordRep < repsNeeded)
            {
                ShowWordPrompt();
                return;
            }

            _wordRep = 0;
            _wordIndex++;
            _wordGestureOpen = false;
            _sentencePeriodPromptShown = false;

            // Sentence practice keeps the growing sentence. Word drills clear for the next word.
            if (_wordDrill == TutorialPracticeDrill.Sentence)
            {
                if (_wordIndex >= _wordTargets.Length)
                {
                    FinishWordDrill();
                    return;
                }

                ShowWordPrompt();
                return;
            }

            _wordAccepted = "";
            ClearPracticeOutput();
            KeepCaretAtEnd();

            if (_wordDrill == TutorialPracticeDrill.WordRandom)
            {
                _wordTargets = new[] { TutorialWordCopy.PickRandomLongerWord() };
                _wordIndex = 0;
                ShowWordPrompt();
                return;
            }

            if (_wordIndex >= _wordTargets.Length)
            {
                FinishWordDrill();
                return;
            }

            ShowWordPrompt();
        }

        private void FinishWordDrill()
        {
            _acceptingLetters = false;
            _finished = true;
            var seconds = _timer.StopClock();
            var bestKey = TutorialPracticeBestTimes.KeyFor(_wordDrill);
            if (!string.IsNullOrEmpty(bestKey))
            {
                TutorialPracticeBestTimes.SaveIfFastest(bestKey, seconds);
                _timer.RefreshBest();
                TutorialPracticeMenu.Instance?.RefreshBestTimeLabels();
            }

            ShowPrompt("Great job! You finished in "
                       + TutorialPracticeBestTimes.FormatBest(seconds)
                       + ". Would you like to try again?");
            TutorialPracticeMenu.Instance?.NotifyDrillFinished();
        }

        private void ShowWordPrompt()
        {
            _sentencePeriodPromptShown = false;
            if (_wordDrill == TutorialPracticeDrill.Sentence)
                ShowPrompt(TutorialWordCopy.SentencePrompt(CurrentWordTarget()));
            else
                ShowPrompt(TutorialWordCopy.WordPrompt(CurrentWordTarget()));
        }

        /// <summary>
        /// The dog. word prompt stays up through the grab. The period note replaces it
        /// only after Finalization opens with g still in the right hand.
        /// </summary>
        private void UpdateSentencePeriodPrompt()
        {
            if (_wordDrill != TutorialPracticeDrill.Sentence || _sentencePeriodPromptShown)
                return;
            var target = CurrentWordTarget();
            if (string.IsNullOrEmpty(target) || target[target.Length - 1] != '.')
                return;
            if (Lexting.finalizer == null || !Lexting.finalizer.isSpatialListActive)
                return;
            if (!GrabbedSentenceStem() || !RightHandHoldingG())
                return;

            _sentencePeriodPromptShown = true;
            ShowPrompt(TutorialWordCopy.SentencePeriodPrompt());
        }

        private void RestoreSentenceWordPrompt()
        {
            if (!_sentencePeriodPromptShown)
                return;
            ShowWordPrompt();
        }

        private bool GrabbedSentenceStem()
        {
            var stem = TutorialWordCopy.Stem(CurrentWordTarget());
            if (string.IsNullOrEmpty(stem))
                return false;

            var current = Lexting.finalizer != null && Lexting.finalizer.currentWord != null
                ? Lexting.finalizer.currentWord.text
                : "";
            if (string.Equals(TutorialWordCopy.Stem(current), stem, StringComparison.OrdinalIgnoreCase))
                return true;

            var grabbed = (TwoZoneGrabState.first(false) ?? "")
                          + (TwoZoneGrabState.second(false) ?? "")
                          + (TwoZoneGrabState.first(true) ?? "")
                          + (TwoZoneGrabState.second(true) ?? "");
            for (var i = 0; i < stem.Length; i++)
            {
                if (grabbed.IndexOf(stem[i].ToString(), StringComparison.OrdinalIgnoreCase) < 0)
                    return false;
            }

            return true;
        }

        private static bool RightHandHoldingG()
        {
            if (Lexting.rhState != HandGestureState.Insert)
                return false;

            var live = TwoZoneTrigger.currentRightHighlightedLetter ?? "";
            if (live.Length == 1)
                return string.Equals(live, "g", StringComparison.OrdinalIgnoreCase);

            var second = TwoZoneGrabState.second(true);
            var letter = !string.IsNullOrEmpty(second) ? second : (TwoZoneGrabState.first(true) ?? "");
            return string.Equals(letter, "g", StringComparison.OrdinalIgnoreCase);
        }

        private string CurrentWordTarget()
        {
            if (_wordIndex < 0 || _wordIndex >= _wordTargets.Length)
                return "";
            return _wordTargets[_wordIndex] ?? "";
        }

        private void RejectWrongWord()
        {
            if (_wrongLetterRoutine != null)
                return;
            Lexting.audio?.Play("BackspaceClick");
            FlashOutputRed();
            TwoZoneGrabState.Clear();
            DeactivateWordMode();
            _wrongLetterRoutine = StartCoroutine(RevertWrongWord());
        }

        private System.Collections.IEnumerator RevertWrongWord()
        {
            yield return new WaitForSeconds(0.25f);
            if (Lexting.printer != null)
                Lexting.printer.UpdateOutputs(_wordAccepted);
            KeepCaretAtEnd();
            RestoreOutputColors();
            _wrongLetterRoutine = null;
        }
    }
}
