using UnityEngine;

namespace SpatialGestureText.Tutorial
{
    /// <summary>Fastest practice-drill completions. Random word mode stores nothing.</summary>
    public static class TutorialPracticeBestTimes
    {
        public const string AlphabetKey = "Lexting_PracticeBest_Alphabet";
        public const string WordEasyKey = "Lexting_PracticeBest_WordEasy";
        public const string WordHardKey = "Lexting_PracticeBest_WordHard";
        public const string SentenceKey = "Lexting_PracticeBest_Sentence";

        public static bool TryGet(string key, out float seconds)
        {
            seconds = 0f;
            if (string.IsNullOrEmpty(key) || !PlayerPrefs.HasKey(key))
                return false;
            seconds = PlayerPrefs.GetFloat(key, -1f);
            return seconds >= 0f;
        }

        public static bool TryGetLabel(string key, out string label)
        {
            label = null;
            if (!TryGet(key, out var seconds))
                return false;
            label = FormatBest(seconds);
            return true;
        }

        /// <summary>Saves when there is no previous time, or when <paramref name="seconds"/> is faster.</summary>
        public static bool SaveIfFastest(string key, float seconds)
        {
            if (string.IsNullOrEmpty(key) || seconds < 0f)
                return false;
            if (TryGet(key, out var previous) && seconds >= previous)
                return false;
            PlayerPrefs.SetFloat(key, seconds);
            PlayerPrefs.Save();
            return true;
        }

        public static string KeyFor(TutorialPracticeDrill drill)
        {
            switch (drill)
            {
                case TutorialPracticeDrill.Alphabet:
                    return AlphabetKey;
                case TutorialPracticeDrill.WordEasy:
                    return WordEasyKey;
                case TutorialPracticeDrill.WordHard:
                    return WordHardKey;
                case TutorialPracticeDrill.Sentence:
                    return SentenceKey;
                default:
                    return null;
            }
        }

        /// <summary>Zero-padded <c>XX:XX</c> for button labels, precursors, and finish copy.</summary>
        public static string FormatBest(float seconds)
        {
            var total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            var minutes = total / 60;
            var secs = total % 60;
            return minutes.ToString("00") + ":" + secs.ToString("00");
        }

        /// <summary>Running timer: <c>0:00</c> until ten minutes, then <c>XX:XX</c>.</summary>
        public static string FormatTimer(float seconds)
        {
            var total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            var minutes = total / 60;
            var secs = total % 60;
            if (minutes >= 10)
                return minutes.ToString("00") + ":" + secs.ToString("00");
            return minutes + ":" + secs.ToString("00");
        }
    }
}
