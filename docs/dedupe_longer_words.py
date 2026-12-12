#!/usr/bin/env python3
"""Remove duplicate longer_words entries per Lexting dedupe rules."""
import json
from collections import defaultdict
from pathlib import Path

LONGER_PATH = Path(
    r"f:\Lexting\Lexting_Unity_Plugin\Runtime\Scripts\EnglishDictionaries\Resources\longer_words_2x2x2.json"
)

CONJ_KEYS = [
    "verbSingular",
    "verbPlural",
    "verbParticiple",
    "verbPast",
    "nounSingular",
    "nounPlural",
    "adj",
    "adv",
]


def norm_val(v):
    if v is None:
        return None
    if isinstance(v, list):
        return tuple(norm_val(x) for x in v)
    return v


def conjugation_fingerprint(entry: dict) -> tuple:
    return tuple(norm_val(entry.get(k)) for k in CONJ_KEYS)


def indices_to_remove(entries: list[dict]) -> set[int]:
    """Return indices to drop within a case-insensitive lemma group."""
    by_fp: dict[tuple, list[tuple[int, dict]]] = defaultdict(list)
    for idx, entry in enumerate(entries):
        by_fp[conjugation_fingerprint(entry)].append((idx, entry))

    remove: set[int] = set()
    for cluster in by_fp.values():
        if len(cluster) <= 1:
            continue
        # Identical conjugation slots: keep one record (prefer capitalized default for ties).
        cluster.sort(
            key=lambda t: (
                not t[1]["default"][:1].isupper(),
                t[0],
            )
        )
        for idx, _ in cluster[1:]:
            remove.add(idx)
    return remove


def main():
    with open(LONGER_PATH, encoding="utf-8") as f:
        data = json.load(f)

    words = data["longerWords"]
    groups: dict[str, list[int]] = defaultdict(list)
    for i, entry in enumerate(words):
        default = entry.get("default")
        if isinstance(default, str) and default.strip():
            groups[default.lower()].append(i)

    all_remove: set[int] = set()
    for lemma_lower, idxs in groups.items():
        if len(idxs) <= 1:
            continue
        group_entries = [words[i] for i in idxs]
        local_remove = indices_to_remove(group_entries)
        for local_i in local_remove:
            all_remove.add(idxs[local_i])

    if not all_remove:
        print("No duplicates to remove.")
        return

    kept = [e for i, e in enumerate(words) if i not in all_remove]
    data["longerWords"] = kept

    with open(LONGER_PATH, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
        f.write("\n")

    print(f"Removed {len(all_remove)} duplicate entries")
    print(f"Total longerWords: {len(kept)}")
    json.load(open(LONGER_PATH, encoding="utf-8"))
    print("JSON validation: OK")


if __name__ == "__main__":
    main()