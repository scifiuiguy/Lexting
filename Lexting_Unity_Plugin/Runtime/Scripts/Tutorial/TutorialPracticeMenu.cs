using SpatialGestureText.TwoZoneCube;
using SpatialGestureText.Utilities;
using System.Collections.Generic;
using UnityEngine;

namespace SpatialGestureText.Tutorial
{
    public enum TutorialPracticeButtonId
    {
        AlphabetPractice,
        WordPractice,
        SentencePractice,
        Back,
        Easy,
        Hard,
        Random,
        TryAgain
    }

    /// <summary>Which drill <see cref="TutorialPracticeMenu.OnTryAgain"/> should restart. None on the menus.</summary>
    public enum TutorialPracticeDrill
    {
        None,
        Alphabet,
        Sentence,
        WordEasy,
        WordHard,
        WordRandom
    }

    /// <summary>
    /// Practice-key groups under the cube. Grabs swap groups and raise events.
    /// <see cref="TutorialPracticeSession"/> starts the drills from those events.
    /// </summary>
    public class TutorialPracticeMenu : MonoBehaviour
    {
        private const float MenuMarginBelowWidget = 0.12f;

        private static readonly TutorialPracticeButtonId[] PracticeMenuIds =
        {
            TutorialPracticeButtonId.AlphabetPractice,
            TutorialPracticeButtonId.WordPractice,
            TutorialPracticeButtonId.SentencePractice
        };

        private static readonly TutorialPracticeButtonId[] WordModeIds =
        {
            TutorialPracticeButtonId.Back,
            TutorialPracticeButtonId.Easy,
            TutorialPracticeButtonId.Hard,
            TutorialPracticeButtonId.Random
        };

        private static readonly TutorialPracticeButtonId[] DrillIds =
        {
            TutorialPracticeButtonId.Back
        };

        private static readonly TutorialPracticeButtonId[] FinishedIds =
        {
            TutorialPracticeButtonId.Back,
            TutorialPracticeButtonId.TryAgain
        };

        public static TutorialPracticeMenu Instance { get; private set; }

        public SpatialGestureEvent OnPracticeMenuShown = new SpatialGestureEvent();
        public SpatialGestureEvent OnAlphabetPracticeOpened = new SpatialGestureEvent();
        public SpatialGestureEvent OnWordPracticeOpened = new SpatialGestureEvent();
        public SpatialGestureEvent OnSentencePracticeOpened = new SpatialGestureEvent();
        public SpatialGestureEvent OnWordEasyOpened = new SpatialGestureEvent();
        public SpatialGestureEvent OnWordHardOpened = new SpatialGestureEvent();
        public SpatialGestureEvent OnWordRandomOpened = new SpatialGestureEvent();
        public SpatialGestureEvent OnPracticeBack = new SpatialGestureEvent();
        public SpatialGestureEvent OnDrillFinished = new SpatialGestureEvent();
        public SpatialGestureEvent OnTryAgain = new SpatialGestureEvent();

        public TutorialPracticeDrill CurrentDrill { get; private set; } = TutorialPracticeDrill.None;

        private readonly List<TutorialPracticeButton> _buttons = new List<TutorialPracticeButton>();
        private TutorialSkipControlsLayout _layout;
        private int _hoverRight;
        private int _hoverLeft;
        private bool _built;
        private bool _showRequested;

        public static bool SuppressesCubeHover(bool right)
        {
            var menu = Instance;
            if (menu == null || !menu.isActiveAndEnabled)
                return false;
            if (right ? menu._hoverRight > 0 : menu._hoverLeft > 0)
                return true;
            // Gesture can fire before this frame's hover Update.
            for (var i = 0; i < menu._buttons.Count; i++)
            {
                var button = menu._buttons[i];
                if (button != null && button.gameObject.activeInHierarchy && button.CursorOver(right))
                    return true;
            }

            return false;
        }

        /// <summary>2 seconds after the intro has dismissed.</summary>
        public static void ShowAfterIntro()
        {
            if (TutorialManager.StreamingSuppressesTutorial)
                return;
            TutorialPracticeSession.Ensure();
            Ensure().RequestShow();
        }

        /// <summary>Later launch whose intro is already skipped.</summary>
        public static void ShowForReturningSession()
        {
            if (TutorialManager.StreamingSuppressesTutorial)
                return;
            TutorialPracticeSession.Ensure();
            Ensure().RequestShow();
        }

        /// <summary>Streaming has no output panel, so the practice row must stay down.</summary>
        public static void HideForStreaming()
        {
            if (Instance == null)
                return;
            Instance._showRequested = false;
            Instance.gameObject.SetActive(false);
        }

        /// <summary>Drill code, or a debug call, asks for the BACK / TRY AGAIN row.</summary>
        public void NotifyDrillFinished()
        {
            if (!_built)
                return;
            if (CurrentDrill == TutorialPracticeDrill.None)
                CurrentDrill = TutorialPracticeDrill.Alphabet;
            Show(FinishedIds);
            OnDrillFinished.I();
        }

        public void NotifyGrabbed(TutorialPracticeButtonId id)
        {
            switch (id)
            {
                case TutorialPracticeButtonId.AlphabetPractice:
                    CurrentDrill = TutorialPracticeDrill.Alphabet;
                    Show(DrillIds);
                    OnAlphabetPracticeOpened.I();
                    break;
                case TutorialPracticeButtonId.WordPractice:
                    CurrentDrill = TutorialPracticeDrill.None;
                    Show(WordModeIds);
                    OnWordPracticeOpened.I();
                    break;
                case TutorialPracticeButtonId.SentencePractice:
                    CurrentDrill = TutorialPracticeDrill.Sentence;
                    Show(DrillIds);
                    OnSentencePracticeOpened.I();
                    break;
                case TutorialPracticeButtonId.Easy:
                    CurrentDrill = TutorialPracticeDrill.WordEasy;
                    Show(DrillIds);
                    OnWordEasyOpened.I();
                    break;
                case TutorialPracticeButtonId.Hard:
                    CurrentDrill = TutorialPracticeDrill.WordHard;
                    Show(DrillIds);
                    OnWordHardOpened.I();
                    break;
                case TutorialPracticeButtonId.Random:
                    CurrentDrill = TutorialPracticeDrill.WordRandom;
                    Show(DrillIds);
                    OnWordRandomOpened.I();
                    break;
                case TutorialPracticeButtonId.Back:
                    // Word Easy/Hard/Random sit under the word-mode row. BACK returns
                    // there so another mode can be picked without leaving Word Practice.
                    var returnToWordModes = IsWordDrill(CurrentDrill);
                    CurrentDrill = TutorialPracticeDrill.None;
                    if (returnToWordModes)
                    {
                        Show(WordModeIds);
                        OnPracticeBack.I();
                        OnWordPracticeOpened.I();
                    }
                    else
                    {
                        Show(PracticeMenuIds);
                        OnPracticeBack.I();
                    }
                    break;
                case TutorialPracticeButtonId.TryAgain:
                    Show(DrillIds);
                    OnTryAgain.I();
                    break;
            }
        }

        public void NotifyHover(bool right, bool inside)
        {
            if (right)
                _hoverRight = Mathf.Max(0, _hoverRight + (inside ? 1 : -1));
            else
                _hoverLeft = Mathf.Max(0, _hoverLeft + (inside ? 1 : -1));
        }

        private static TutorialPracticeMenu Ensure()
        {
            if (Instance != null)
                return Instance;

            var go = new GameObject("TutorialPracticeControls");
            return go.AddComponent<TutorialPracticeMenu>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _layout = gameObject.AddComponent<TutorialSkipControlsLayout>();
            _layout.MarginBelowWidget = MenuMarginBelowWidget;
            if (GetComponent<TutorialSkipCursorRange>() == null)
                gameObject.AddComponent<TutorialSkipCursorRange>();
            gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void RequestShow()
        {
            if (TutorialManager.StreamingSuppressesTutorial)
                return;
            if (_showRequested && _built && gameObject.activeSelf)
                return;
            _showRequested = true;
            gameObject.SetActive(true);
            if (_built)
            {
                Show(PracticeMenuIds);
                OnPracticeMenuShown.I();
                return;
            }

            this.Wait(CanBuild, BuildAndShow);
        }

        private static bool IsWordDrill(TutorialPracticeDrill drill)
        {
            return drill == TutorialPracticeDrill.WordEasy
                   || drill == TutorialPracticeDrill.WordHard
                   || drill == TutorialPracticeDrill.WordRandom;
        }

        private static bool CanBuild()
        {
            return Lexting.controllers != null
                   && Lexting.controllers.gameObject.activeInHierarchy
                   && TutorialSkipZoneFactory.FindWidgetCenterZoneTransform() != null;
        }

        private void BuildAndShow()
        {
            if (_built)
                return;

            var cube = Lexting.controllers.transform;
            var layoutParent = cube.parent != null ? cube.parent : cube;
            transform.SetParent(layoutParent, false);

            CreateButton(TutorialPracticeButtonId.AlphabetPractice, "Alphabet\nPractice");
            CreateButton(TutorialPracticeButtonId.WordPractice, "Word\nPractice");
            CreateButton(TutorialPracticeButtonId.SentencePractice, "Sentence\nPractice");
            CreateButton(TutorialPracticeButtonId.Back, "BACK");
            CreateButton(TutorialPracticeButtonId.Easy, "EASY");
            CreateButton(TutorialPracticeButtonId.Hard, "HARD");
            CreateButton(TutorialPracticeButtonId.Random, "RANDOM");
            CreateButton(TutorialPracticeButtonId.TryAgain, "TRY AGAIN");
            _built = true;
            Show(PracticeMenuIds);
            var range = GetComponent<TutorialSkipCursorRange>();
            if (range != null)
            {
                range.enabled = false;
                range.enabled = true;
            }

            OnPracticeMenuShown.I();
        }

        private void CreateButton(TutorialPracticeButtonId id, string label)
        {
            var root = TutorialSkipZoneFactory.TryCreateLabeledCell(transform, id + "_Scaler", label);
            if (root == null)
            {
                Debug.LogWarning($"{nameof(TutorialPracticeMenu)}: could not clone a key for {label}.");
                return;
            }

            var zone = root.transform.childCount > 0 ? root.transform.GetChild(0).gameObject : root;
            var button = zone.GetComponent<TutorialPracticeButton>() ?? zone.AddComponent<TutorialPracticeButton>();
            button.Init(this, id);
            _buttons.Add(button);
        }

        private void Show(TutorialPracticeButtonId[] ids)
        {
            _hoverRight = 0;
            _hoverLeft = 0;
            for (var i = 0; i < _buttons.Count; i++)
            {
                var button = _buttons[i];
                if (button == null)
                    continue;
                var show = false;
                for (var j = 0; j < ids.Length; j++)
                {
                    if (ids[j] != button.Id)
                        continue;
                    show = true;
                    break;
                }

                var scaler = button.transform.parent != null ? button.transform.parent.gameObject : button.gameObject;
                scaler.SetActive(show);
            }

            gameObject.SetActive(true);
            _layout?.SyncToWidget();
            if (ids == PracticeMenuIds || ids == WordModeIds)
                RefreshBestTimeLabels();
        }

        public void RefreshBestTimeLabels()
        {
            for (var i = 0; i < _buttons.Count; i++)
            {
                var button = _buttons[i];
                if (button == null)
                    continue;
                var label = button.GetComponentInChildren<TutorialSkipCellLabel>(true)
                            ?? button.GetComponentInParent<TutorialSkipCellLabel>();
                if (label == null)
                    continue;

                string key = null;
                if (button.Id == TutorialPracticeButtonId.AlphabetPractice)
                    key = TutorialPracticeBestTimes.AlphabetKey;
                else if (button.Id == TutorialPracticeButtonId.Easy)
                    key = TutorialPracticeBestTimes.WordEasyKey;
                else if (button.Id == TutorialPracticeButtonId.Hard)
                    key = TutorialPracticeBestTimes.WordHardKey;
                else if (button.Id == TutorialPracticeButtonId.SentencePractice)
                    key = TutorialPracticeBestTimes.SentenceKey;

                if (key != null && TutorialPracticeBestTimes.TryGetLabel(key, out var best))
                    label.SetBestTime(best);
                else
                    label.SetBestTime(null);
            }
        }
    }
}
