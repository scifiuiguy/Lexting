using SpatialGestureText.EnglishDictionaries;
using SpatialGestureText.LetterCube;
using SpatialGestureText.TwoZoneCube;
using SimpleJSON;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpatialGestureText.Tutorial
{
    /// <summary>Grab/drag copy and dictionary checks for Word Practice.</summary>
    public static class TutorialWordCopy
    {
        public const int RepsPerWord = 10;

        public static readonly string[] EasyWords =
        {
            "the", "quick", "brown", "fox", "jumped", "over", "the", "lazy", "dog"
        };

        public static readonly string[] HardWords =
        {
            "the", "incredible", "feeling", "of", "entering", "ridiculously", "long", "words", "is", "exhilarating"
        };

        public static readonly string[] SentenceWords =
        {
            "The", "quick", "brown", "fox", "jumped", "over", "the", "lazy", "dog."
        };

        public static string Stem(string target)
        {
            if (string.IsNullOrEmpty(target))
                return "";
            var end = target.Length;
            while (end > 0 && !char.IsLetter(target[end - 1]))
                end--;
            return target.Substring(0, end);
        }

        public static string Chord(string target)
        {
            var stem = Stem(target).ToLowerInvariant();
            if (stem.Length <= 2)
                return stem;
            // jumped is jump + past tense. The chord is the first four letters of the lemma family.
            if (string.Equals(stem, "jumped", StringComparison.Ordinal))
                return "jump";
            if (string.Equals(stem, "feeling", StringComparison.Ordinal))
                return "feel";
            if (string.Equals(stem, "entering", StringComparison.Ordinal))
                return "ente";
            if (string.Equals(stem, "ridiculously", StringComparison.Ordinal))
                return "ridi";
            if (string.Equals(stem, "words", StringComparison.Ordinal))
                return "word";
            if (string.Equals(stem, "exhilarating", StringComparison.Ordinal))
                return "exhi";
            return stem.Length <= 4 ? stem : stem.Substring(0, 4);
        }

        public static bool NeedsFinalization(string target)
        {
            var stem = Stem(target);
            if (string.IsNullOrEmpty(stem))
                return false;
            if (stem != stem.ToLowerInvariant())
                return true;
            if (target.Length > stem.Length)
                return true;

            EnsureDictionary();
            var chord = Chord(target);
            var fallback = DualReleaseDefault(chord);
            return !string.Equals(fallback, stem, StringComparison.OrdinalIgnoreCase);
        }

        public static string WordPrompt(string target)
        {
            var word = target ?? "";
            return "Type the word '" + word + "' using word mode (grab w/ both hands together). Type '"
                   + word + "' 10 times to continue.";
        }

        public static string SentencePrompt(string target)
        {
            var word = target ?? "";
            var line = "Type the word '" + word + "' using word mode (grab w/ both hands together).";
            if (string.Equals(word, "The", StringComparison.Ordinal))
                line += " Turn a palm down on the center node and grab CAPS_1ST.";
            return line;
        }

        /// <summary>
        /// Shown only after dog is grabbed and Finalization opens with g in the right hand.
        /// g and . share a slot, so that hand has to leave the slot and enter it again.
        /// A left-hand g leaves the right hand free to choose the period directly.
        /// </summary>
        public static string SentencePeriodPrompt()
        {
            return "The letter g shares its slot with ., so leave that slot and enter it again to type the period.";
        }

        public static string Prompt(string target, int repIndex)
        {
            var stem = Stem(target);
            var chord = Chord(target);
            var needsFinal = NeedsFinalization(target);
            var parts = new List<string>();
            parts.Add("Type " + target + " (" + (repIndex + 1) + " of " + RepsPerWord + ").");

            if (stem.Length > 0 && char.IsUpper(stem[0]))
                parts.Add("Turn a palm down on the center node and grab CAPS_1ST.");

            if (chord.Length >= 1)
                parts.Add("Grab " + LetterHint(chord[0]) + " with the left.");
            if (chord.Length >= 2)
                parts.Add("Grab " + LetterHint(chord[1]) + " with the right. Hold both.");
            if (chord.Length >= 3)
                parts.Add("Drag the left to " + LetterHint(chord[2]) + ".");
            if (chord.Length >= 4)
                parts.Add("Drag the right to " + LetterHint(chord[3]) + ".");

            if (needsFinal)
                parts.Add("Keep holding, then open the left hand to enter Finalization Mode.");
            else
                parts.Add("Let go with both hands. Lexting will autofill the word.");

            return string.Join(" ", parts);
        }

        public static string FinalizationFollowUp(string target)
        {
            var stem = Stem(target);
            if (string.Equals(stem, "jumped", StringComparison.OrdinalIgnoreCase))
            {
                return "You're in Finalization Mode. Pick jump on the left. Turn both palms up for the past tense jumped. Choose a space on the right, then release.";
            }

            var punct = target.Length > stem.Length ? target.Substring(stem.Length) : "";
            var punctCopy = string.IsNullOrEmpty(punct)
                ? "Choose a space on the right, then release."
                : "Choose " + punct + " on the right, then release.";
            return "You're in Finalization Mode. Pick the root for " + stem + " on the left, set the wrist pose for that form, " + punctCopy;
        }

        public static string PickRandomLongerWord()
        {
            EnsureDictionary();
            var words = new List<string>();
            CollectLongerPracticeWords(words);
            if (words.Count == 0)
                return "practice";
            return words[UnityEngine.Random.Range(0, words.Count)];
        }

        public static string ExpectedCommit(string target)
        {
            if (string.IsNullOrEmpty(target))
                return "";
            // Word mode always commits a trailing space, including after punctuation.
            if (target[target.Length - 1] == ' ')
                return target;
            return target + " ";
        }

        private static string DualReleaseDefault(string chord)
        {
            if (string.IsNullOrEmpty(chord) || chord.Length < 2)
                return "";

            var results = new List<JSONNode>();
            if (chord.Length == 2)
                LextingDictionary.GetTwoLetterWords(ref results, chord, 8);
            if (chord.Length == 2 || chord.Length == 3)
                LextingDictionary.DrillDownGet(ref results, chord, LextingDictionary.threeLetterDictionary, 8);
            LextingDictionary.DrillDownGet(ref results, chord, LextingDictionary.longerWordDictionary, 8);
            if (results.Count == 0)
                return "";

            string best = null;
            for (var i = 0; i < results.Count; i++)
            {
                var lemma = results[i]?["default"]?.Value;
                if (string.IsNullOrEmpty(lemma))
                    continue;
                if (!lemma.StartsWith(chord, StringComparison.OrdinalIgnoreCase) && chord.Length >= 3)
                    continue;
                if (best == null
                    || lemma.Length < best.Length
                    || (lemma.Length == best.Length && string.Compare(lemma, best, StringComparison.OrdinalIgnoreCase) < 0))
                    best = lemma;
            }

            return best ?? "";
        }

        private static readonly string[] LongerPracticeKeys =
        {
            "default",
            "verbSingular", "verbPlural", "verbParticiple", "verbPast",
            "nounSingular", "nounPlural", "adj", "adv",
        };

        /// <summary>
        /// Random practice used to draw only headwords, so a family such as help never
        /// asked for helping, helped, or helpful. Include every letter-only conjugation.
        /// </summary>
        private static void CollectLongerPracticeWords(List<string> words)
        {
            var asset = Resources.Load<TextAsset>("longer_words_2x2x2");
            if (asset == null)
                return;
            var array = JSON.Parse(asset.text)?["longerWords"];
            if (array == null)
                return;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < array.Count; i++)
            {
                var entry = array[i];
                if (entry == null)
                    continue;
                for (var k = 0; k < LongerPracticeKeys.Length; k++)
                    CollectPracticeForms(entry[LongerPracticeKeys[k]], seen, words);
            }
        }

        private static void CollectPracticeForms(JSONNode field, HashSet<string> seen, List<string> words)
        {
            if (field == null || field.IsNull)
                return;
            if (field.IsArray)
            {
                foreach (JSONNode child in field.AsArray)
                    CollectPracticeForms(child, seen, words);
                return;
            }

            var form = field.Value;
            if (string.IsNullOrEmpty(form) || form.Length < 4 || !IsLetterOnly(form))
                return;
            if (!seen.Add(form))
                return;
            words.Add(form);
        }

        private static bool IsLetterOnly(string value)
        {
            for (var i = 0; i < value.Length; i++)
            {
                if (!char.IsLetter(value[i]))
                    return false;
            }

            return true;
        }

        private static void EnsureDictionary()
        {
            if (LextingDictionary.longerWordDictionary.Count == 0
                || LextingDictionary.twoLetterDictionary.Count == 0)
                LextingDictionary.InitializeEnglishWordDatabase();
        }

        private static string LetterHint(char letter)
        {
            var upper = char.ToUpperInvariant(letter).ToString();
            var pose = PoseForLetter(letter);
            if (string.IsNullOrEmpty(pose))
                return upper;
            return upper + " (" + pose + ")";
        }

        private static string PoseForLetter(char letter)
        {
            var want = char.ToLowerInvariant(letter).ToString();
            var switchers = UnityEngine.Object.FindObjectsByType<LetterSwitcher>(FindObjectsInactive.Exclude);
            for (var i = 0; i < switchers.Length; i++)
            {
                var letters = switchers[i] != null ? switchers[i].letters : null;
                if (letters == null)
                    continue;
                for (var n = 0; n < letters.Count; n++)
                {
                    if (!string.Equals(letters[n], want, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (n == 0)
                        return null;
                    if (n == 1)
                        return "palm down";
                    if (n == 2)
                        return "palm up";
                    if (n >= 9)
                        return "palm forward";
                }
            }

            return null;
        }
    }
}
