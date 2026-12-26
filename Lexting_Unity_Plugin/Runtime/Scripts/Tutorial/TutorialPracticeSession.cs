using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using SpatialGestureText.Zones;
using System;
using System.Collections;
using System.Collections.Generic;
using UniRx;
using UnityEngine;
using UnityEngine.UI;

namespace SpatialGestureText.Tutorial
{
    /// <summary>
    /// Runs Alphabet, Word, and Sentence Practice from the practice-menu events.
    /// </summary>
    public partial class TutorialPracticeSession : MonoBehaviour
    {
        private const float PrecursorSeconds = 3f;
        private const float GazeErrorSeconds = 0.8f;
        private static readonly Color ErrorRed = new Color(0.85f, 0.2f, 0.2f, 1f);

        public static TutorialPracticeSession Instance { get; private set; }

        /// <summary>
        /// Intro and practice drills append at the end. Caret gestures stay off, and the
        /// caret is forced back to the last character after every output write.
        /// </summary>
        public static bool CaretControlBlocked
        {
            get
            {
                var tutorial = TutorialManager.Instance;
                if (tutorial != null && !tutorial.tutorialCompleted
                    && !TutorialManager.StreamingSuppressesTutorial)
                    return true;
                return Instance != null && (Instance._alphabetActive || Instance._wordActive);
            }
        }

        private TutorialPracticeTimer _timer;
        private bool _hooksBound;
        private bool _alphabetActive;
        private bool _wordActive;
        private bool _acceptingLetters;
        private bool _finished;
        private int _promptIndex;
        private string _accepted = "";
        private string _currentPrompt = "";
        private IDisposable _precursorWait;
        private Coroutine _gazeErrorRoutine;
        private Coroutine _wrongLetterRoutine;
        private readonly List<Text> _flashTexts = new List<Text>();
        private readonly List<Color> _flashColors = new List<Color>();

        public static TutorialPracticeSession Ensure()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject("TutorialPracticeSession");
            return go.AddComponent<TutorialPracticeSession>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _timer = gameObject.AddComponent<TutorialPracticeTimer>();
        }

        private void Start()
        {
            this.Wait(() => TutorialPracticeMenu.Instance != null, BindMenu);
        }

        private void OnDestroy()
        {
            UnbindMenu();
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (_wordActive)
            {
                UpdateWordDrill();
                return;
            }

            if (!_alphabetActive)
                return;
            if (Lexting.printer == null)
                return;

            KeepCaretAtEnd();
            if (_finished || !_acceptingLetters)
                return;

            var output = Lexting.printer.CurrentOutputValue ?? "";
            if (output == _accepted)
                return;

            // Caps or a stray edit can land after the insert gate. Keep the drill string exact.
            if (string.Equals(output, NextAcceptedOutput(), StringComparison.OrdinalIgnoreCase))
            {
                AcceptCurrentLetter();
                return;
            }

            RejectWrongLetter();
        }

        /// <summary>
        /// Called from cube insert before the letter is appended.
        /// True lets freestyle and other drills type normally.
        /// </summary>
        public bool TryAcceptLetterInsert(bool right, string letter)
        {
            if (_wordActive)
            {
                if (_wordDrill != TutorialPracticeDrill.WordRandom)
                    StartClockOnFirstGrab();
                return true;
            }

            if (!_alphabetActive)
                return true;
            if (!_acceptingLetters || _finished)
                return false;

            // The user starts the time trial. The clock stays at 0:00 until this first grab.
            StartClockOnFirstGrab();

            if (NeedsGazeGate() && !IsGazingAtOutput())
            {
                ShowGazeError();
                return false;
            }

            if (!HandMatchesPrompt(right) || !LetterMatchesPrompt(letter))
            {
                RejectWrongLetter();
                return false;
            }

            return true;
        }

        private void BindMenu()
        {
            if (_hooksBound)
                return;
            var menu = TutorialPracticeMenu.Instance;
            if (menu == null)
                return;

            _hooksBound = true;
            menu.OnAlphabetPracticeOpened.AddListener(StartAlphabet);
            menu.OnTryAgain.AddListener(OnTryAgain);
            menu.OnPracticeBack.AddListener(StopDrillToMenu);
            menu.OnPracticeMenuShown.AddListener(StopDrillToMenu);
            menu.OnWordPracticeOpened.AddListener(StopDrillToMenu);
            menu.OnWordEasyOpened.AddListener(StartWordEasy);
            menu.OnWordHardOpened.AddListener(StartWordHard);
            menu.OnWordRandomOpened.AddListener(StartWordRandom);
            menu.OnSentencePracticeOpened.AddListener(StartSentence);
            menu.RefreshBestTimeLabels();
        }

        private void UnbindMenu()
        {
            var menu = TutorialPracticeMenu.Instance;
            if (!_hooksBound || menu == null)
                return;
            menu.OnAlphabetPracticeOpened.RemoveListener(StartAlphabet);
            menu.OnTryAgain.RemoveListener(OnTryAgain);
            menu.OnPracticeBack.RemoveListener(StopDrillToMenu);
            menu.OnPracticeMenuShown.RemoveListener(StopDrillToMenu);
            menu.OnWordPracticeOpened.RemoveListener(StopDrillToMenu);
            menu.OnWordEasyOpened.RemoveListener(StartWordEasy);
            menu.OnWordHardOpened.RemoveListener(StartWordHard);
            menu.OnWordRandomOpened.RemoveListener(StartWordRandom);
            menu.OnSentencePracticeOpened.RemoveListener(StartSentence);
            _hooksBound = false;
        }

        private void OnTryAgain()
        {
            var menu = TutorialPracticeMenu.Instance;
            if (menu == null)
                return;
            if (menu.CurrentDrill == TutorialPracticeDrill.Alphabet)
                StartAlphabet();
            else if (menu.CurrentDrill == TutorialPracticeDrill.WordEasy)
                StartWordEasy();
            else if (menu.CurrentDrill == TutorialPracticeDrill.WordHard)
                StartWordHard();
            else if (menu.CurrentDrill == TutorialPracticeDrill.WordRandom)
                StartWordRandom();
            else if (menu.CurrentDrill == TutorialPracticeDrill.Sentence)
                StartSentence();
        }

        private void StartAlphabet()
        {
            StopRoutines();
            _alphabetActive = true;
            _wordActive = false;
            _finished = false;
            _acceptingLetters = false;
            _promptIndex = 0;
            _accepted = "";
            ClearPracticeOutput();
            KeepCaretAtEnd();
            DeactivateWordMode();

            _timer.ShowAndReset(TutorialPracticeBestTimes.AlphabetKey);
            if (TutorialPracticeBestTimes.TryGetLabel(TutorialPracticeBestTimes.AlphabetKey, out var best))
            {
                ShowPrompt("Your previous best time was " + best + ". See if you can beat it!");
                _precursorWait = this.CancellableWaitS(PrecursorSeconds, BeginAlphabetPrompts);
                return;
            }

            BeginAlphabetPrompts();
        }

        private void BeginAlphabetPrompts()
        {
            if (!_alphabetActive || _finished)
                return;
            _acceptingLetters = true;
            ShowCurrentPrompt();
        }

        private void StartClockOnFirstGrab()
        {
            if (_timer != null && !_timer.IsRunning && !_finished)
                _timer.StartClock();
        }

        private void StopDrillToMenu()
        {
            if (!_alphabetActive && !_wordActive && !_finished)
            {
                HideChrome();
                return;
            }

            _alphabetActive = false;
            _wordActive = false;
            _finished = false;
            _acceptingLetters = false;
            StopRoutines();
            HideChrome();
            ClearPracticeOutput();
            DeactivateWordMode();
        }

        private void ShowCurrentPrompt()
        {
            _currentPrompt = PromptCopy(_promptIndex);
            ShowPrompt(_currentPrompt);
        }

        private void AcceptCurrentLetter()
        {
            if (_gazeErrorRoutine != null)
            {
                StopCoroutine(_gazeErrorRoutine);
                _gazeErrorRoutine = null;
                RestoreOutputColors();
                TwoZoneCubeWordDisplayHandler.ClearErrorPreview();
            }

            _accepted = NextAcceptedOutput();
            if (Lexting.printer != null && Lexting.printer.CurrentOutputValue != _accepted)
                Lexting.printer.UpdateOutputs(_accepted);
            KeepCaretAtEnd();

            _promptIndex++;
            if (_promptIndex >= 52)
            {
                FinishAlphabet();
                return;
            }

            ShowCurrentPrompt();
        }

        private void FinishAlphabet()
        {
            _acceptingLetters = false;
            _finished = true;
            var seconds = _timer.StopClock();
            TutorialPracticeBestTimes.SaveIfFastest(TutorialPracticeBestTimes.AlphabetKey, seconds);
            _timer.RefreshBest();
            TutorialPracticeMenu.Instance?.RefreshBestTimeLabels();
            ShowPrompt("Great job! You finished the whole alphabet in "
                       + TutorialPracticeBestTimes.FormatBest(seconds)
                       + ". Would you like to try again?");
            TutorialPracticeMenu.Instance?.NotifyDrillFinished();
        }

        private void ShowGazeError()
        {
            Lexting.audio?.Play("BackspaceClick");
            // The user is looking at the cube, so the gaze sentence belongs on the cube preview.
            TwoZoneCubeWordDisplayHandler.ShowErrorPreview("Try without looking down", ErrorRed);
            FlashOutputRed();
            if (_gazeErrorRoutine != null)
                StopCoroutine(_gazeErrorRoutine);
            _gazeErrorRoutine = StartCoroutine(RestorePromptAfterGazeError());
        }

        private IEnumerator RestorePromptAfterGazeError()
        {
            yield return new WaitForSeconds(GazeErrorSeconds);
            RestoreOutputColors();
            TwoZoneCubeWordDisplayHandler.ClearErrorPreview();
            _gazeErrorRoutine = null;
        }

        private void RejectWrongLetter()
        {
            if (_wrongLetterRoutine != null)
                return;
            Lexting.audio?.Play("BackspaceClick");
            FlashOutputRed();
            _wrongLetterRoutine = StartCoroutine(RevertWrongLetter());
        }

        private IEnumerator RevertWrongLetter()
        {
            yield return new WaitForSeconds(0.25f);
            if (Lexting.printer != null)
                Lexting.printer.UpdateOutputs(_accepted);
            KeepCaretAtEnd();
            RestoreOutputColors();
            _wrongLetterRoutine = null;
        }

        private bool NeedsGazeGate()
        {
            // First a with the left hand, then a with the right. Gate starts at b.
            return _promptIndex >= 2;
        }

        private bool HandMatchesPrompt(bool right)
        {
            var expectRight = (_promptIndex % 2) == 1;
            return right == expectRight;
        }

        private bool LetterMatchesPrompt(string letter)
        {
            if (string.IsNullOrEmpty(letter) || letter.Length != 1)
                return false;
            return char.ToLowerInvariant(letter[0]) == ExpectedLetter();
        }

        private char ExpectedLetter()
        {
            return (char)('a' + (_promptIndex / 2));
        }

        private string NextAcceptedOutput()
        {
            return _accepted + ExpectedLetter();
        }

        private static string PromptCopy(int promptIndex)
        {
            var letter = (char)('a' + (promptIndex / 2));
            var right = (promptIndex % 2) == 1;
            if (promptIndex == 0)
                return "Type the letter 'a' with the left hand.";
            if (promptIndex == 1)
                return "Good, now type 'a' with the right hand.";
            return "Good, now type '" + letter + "' with the " + (right ? "right" : "left") + ".";
        }

        private bool IsGazingAtOutput()
        {
            if (Lexting.head == null || !Lexting.head.Ready())
                return false;

            // A 30° cone around the canvas center still covered looking down at the hands.
            // The letter commits only when the look ray hits the output field.
            if (!TryGetOutputFieldCorners(out var corners))
                return false;

            var head = Lexting.head.transform;
            var ray = new Ray(head.position, head.forward);
            var plane = new Plane(corners[0], corners[3], corners[1]);
            if (!plane.Raycast(ray, out var enter) || enter <= 0f)
                return false;

            var hit = ray.GetPoint(enter);
            var right = corners[3] - corners[0];
            var up = corners[1] - corners[0];
            var width = right.magnitude;
            var height = up.magnitude;
            if (width < 1e-4f || height < 1e-4f)
                return false;

            right /= width;
            up /= height;
            var local = hit - corners[0];
            var x = Vector3.Dot(local, right);
            var y = Vector3.Dot(local, up);
            var slackDegrees = TutorialManager.Instance != null
                ? TutorialManager.Instance.practiceGazeThresholdDegrees
                : 6f;
            // Older scenes still serialize the previous 30° center-cone. That much slack
            // around the field again covers looking down at the hands.
            slackDegrees = Mathf.Clamp(slackDegrees, 0f, 8f);
            var slack = Mathf.Tan(slackDegrees * Mathf.Deg2Rad) * enter;
            return x >= -slack && x <= width + slack && y >= -slack && y <= height + slack;
        }

        private static bool TryGetOutputFieldCorners(out Vector3[] corners)
        {
            corners = null;
            var printer = Lexting.printer;
            if (printer == null || !printer.TryGetPrimaryField(out var field) || field == null)
                return false;

            var rect = field.GetComponent<RectTransform>();
            if (rect == null)
                return false;

            corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return true;
        }

        private void ShowPrompt(string body)
        {
            TutorialManager.Instance?.ShowPracticePrompt(body);
        }

        private void HideChrome()
        {
            _timer?.Hide();
            TutorialManager.Instance?.HidePracticePrompt();
            RestoreOutputColors();
            TwoZoneCubeWordDisplayHandler.ClearErrorPreview();
        }

        private void ClearPracticeOutput()
        {
            if (Lexting.printer != null)
                Lexting.printer.UpdateOutputs("");
        }

        private static void KeepCaretAtEnd()
        {
            // Closing the word slot here made every hover append another interim word.
            Lexting.printer?.HoldPracticeCaretAtEnd();
        }

        private static void DeactivateWordMode()
        {
            if (Lexting.assembler != null
                && (Lexting.assembler.isWordAssemblyActive || Lexting.assembler.isWordScrollActive))
                Lexting.assembler.DeactivateWordAssembler();
        }

        private void StopRoutines()
        {
            _precursorWait?.Dispose();
            _precursorWait = null;
            if (_gazeErrorRoutine != null)
            {
                StopCoroutine(_gazeErrorRoutine);
                _gazeErrorRoutine = null;
            }

            TwoZoneCubeWordDisplayHandler.ClearErrorPreview();

            if (_wrongLetterRoutine != null)
            {
                StopCoroutine(_wrongLetterRoutine);
                _wrongLetterRoutine = null;
            }
        }

        private void FlashOutputRed()
        {
            RestoreOutputColors();
            CollectOutputTexts();
            for (var i = 0; i < _flashTexts.Count; i++)
            {
                _flashColors.Add(_flashTexts[i].color);
                _flashTexts[i].color = ErrorRed;
            }
        }

        private void RestoreOutputColors()
        {
            for (var i = 0; i < _flashTexts.Count && i < _flashColors.Count; i++)
            {
                if (_flashTexts[i] != null)
                    _flashTexts[i].color = _flashColors[i];
            }

            _flashTexts.Clear();
            _flashColors.Clear();
        }

        private void CollectOutputTexts()
        {
            _flashTexts.Clear();
            var printer = Lexting.printer;
            if (printer == null)
                return;
            if (printer.displays != null)
            {
                for (var i = 0; i < printer.displays.Count; i++)
                {
                    if (printer.displays[i] != null)
                        _flashTexts.Add(printer.displays[i]);
                }
            }

            if (printer.fields == null)
                return;
            for (var i = 0; i < printer.fields.Count; i++)
            {
                var field = printer.fields[i];
                if (field != null && field.textComponent != null)
                    _flashTexts.Add(field.textComponent);
            }
        }
    }
}
