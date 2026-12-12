using SimpleJSON;
using SpatialGestureText.Input;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpatialGestureText.EnglishDictionaries
{
    /// <summary>
    /// Loads macro_groups.json and resolves trigger → group → modifier → conjugation phrases.
    /// </summary>
    public static class LextingMacroDictionary
    {
        private static Dictionary<string, JSONNode> _triggersByComp;
        private static bool _initialized;

        public static void Initialize()
        {
            if (_initialized)
                return;

            _triggersByComp = new Dictionary<string, JSONNode>(StringComparer.OrdinalIgnoreCase);
            var asset = Resources.Load<TextAsset>("macro_groups");
            if (asset != null)
            {
                var root = JSON.Parse(asset.text);
                var triggers = root["macroTriggers"];
                if (triggers != null)
                {
                    foreach (JSONNode entry in triggers.AsArray)
                    {
                        var key = entry["trigger"]?.Value;
                        if (string.IsNullOrEmpty(key))
                            continue;
                        _triggersByComp[key.ToLowerInvariant()] = entry;
                    }
                }
            }
            else
                Debug.LogWarning("LextingMacroDictionary: macro_groups.json not found in Resources.");

            _initialized = true;
        }

        public static bool TryGetTrigger(string comp, out JSONNode trigger)
        {
            Initialize();
            trigger = null;
            if (string.IsNullOrEmpty(comp) || comp.Length < 2 || comp.Length > 4)
                return false;
            return _triggersByComp.TryGetValue(comp.ToLowerInvariant(), out trigger);
        }

        /// <summary>
        /// Maps left-volume UI slot (0–7) to an index in trigger.groups, or -1 when the slot is blank.
        /// </summary>
        public static int ResolveGroupIndexForUiSlot(int uiSlot, int groupCount)
        {
            if (uiSlot < 0 || uiSlot > 7 || groupCount <= 0)
                return -1;

            if (groupCount == 4)
            {
                if (uiSlot < 4)
                    return uiSlot;
                return new[] { 2, 3, 0, 1 }[uiSlot - 4];
            }

            return uiSlot < groupCount ? uiSlot : -1;
        }

        public static void BuildFinalizerWordNodes(JSONNode trigger, List<JSONNode> into)
        {
            into.Clear();
            if (trigger == null || trigger["groups"] == null)
                return;

            var groups = trigger["groups"].AsArray;
            var groupCount = groups.Count;

            for (var slot = 0; slot < 8; slot++)
            {
                var node = new JSONObject();
                node["isMacroSlot"] = true;
                node["macroTrigger"] = trigger;
                var groupIndex = ResolveGroupIndexForUiSlot(slot, groupCount);
                node["macroGroupIndex"] = groupIndex;
                if (groupIndex >= 0 && groupIndex < groupCount)
                    node["default"] = groups[groupIndex]["label"].Value;
                else
                    node["default"] = "";
                into.Add(node);
            }
        }

        public static string GetPhrase(JSONNode trigger, int groupIndex, bool plus, ConjugationState conjugation)
        {
            if (trigger == null || groupIndex < 0)
                return "";

            var groups = trigger["groups"];
            if (groups == null || groupIndex >= groups.Count)
                return "";

            var group = groups[groupIndex];
            var table = plus ? group["plus"] : group["minus"];
            if (table == null)
                return "";

            var key = ConjugationStateToMacroKey(conjugation);
            if (string.IsNullOrEmpty(key) || table[key] == null)
                return "";

            return table[key].Value;
        }

        public static string ConjugationStateToMacroKey(ConjugationState state)
        {
            switch (state)
            {
                case ConjugationState.firstSingularVerb: return "verbSingular";
                case ConjugationState.thirdSignularVerb: return "verbPlural";
                case ConjugationState.presentProgressiveVerb: return "verbParticiple";
                case ConjugationState.pastVerb: return "verbPast";
                case ConjugationState.singularNoun: return "nounSingular";
                case ConjugationState.pluralNoun: return "nounPlural";
                case ConjugationState.possessiveNoun: return "possessiveNoun";
                case ConjugationState.adjective: return "adj";
                case ConjugationState.adverb: return "adv";
                default: return "";
            }
        }
    }
}