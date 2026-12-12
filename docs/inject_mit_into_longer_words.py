#!/usr/bin/env python3
"""Merge MIT-only lemmas into longer_words_2x2x2.json (dictionary-ready records)."""
import json
import re
from pathlib import Path

ROOT = Path(r"f:\Lexting\Lexting_Unity_Plugin")
LONGER_PATH = ROOT / "Runtime/Scripts/EnglishDictionaries/Resources/longer_words_2x2x2.json"
MIT_PATH = ROOT / "Runtime/Resources/mit10000_json.json"
MISSING_LIST = Path(r"f:\Lexting\docs\temp_mit_not_in_longer_words.txt")


def load_missing_lemmas() -> set[str]:
    lemmas = set()
    for line in MISSING_LIST.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if not line or line.startswith("-") or line.startswith("MIT") or line.startswith("Comparison"):
            continue
        if line.startswith("longer_words") or line.startswith("In MIT") or line.startswith("Note:"):
            continue
        lemmas.add(line.lower())
    return lemmas


def parse_string_field(block: str, name: str) -> str | None:
    m = re.search(rf'"{name}"\s*:\s*(null|"((?:\\.|[^"\\])*)")', block)
    if not m:
        return None
    if m.group(1) == "null":
        return None
    return m.group(2).replace('\\"', '"')


def parse_other_field(block: str) -> list[str] | None:
    m = re.search(r'"other"\s*:\s*(null|\[)', block)
    if not m or m.group(1) == "null":
        return None
    arr_start = m.end() - 1
    depth = 0
    for idx in range(arr_start, len(block)):
        ch = block[idx]
        if ch == "[":
            depth += 1
        elif ch == "]":
            depth -= 1
            if depth == 0:
                inner = block[arr_start + 1 : idx]
                return re.findall(r'"((?:\\.|[^"\\])*)"', inner)
    return None


def parse_mit_records(text: str) -> dict[str, dict]:
    records: dict[str, dict] = {}
    pos = 0
    while True:
        m = re.search(r'"word"\s*:\s*"((?:\\.|[^"\\])*)"', text[pos:])
        if not m:
            break
        word = m.group(1).replace('\\"', '"')
        abs_start = pos + m.start()
        block_start = text.rfind("{", 0, abs_start)
        block_end = text.find("}", abs_start)
        if block_start < 0 or block_end < 0:
            pos = abs_start + 1
            continue
        block = text[block_start : block_end + 1]
        wc_m = re.search(r'"wordClass"\s*:\s*(\d+)', block)
        wc = int(wc_m.group(1)) if wc_m else 1
        records[word.lower()] = {
            "word": word,
            "wordClass": wc,
            "plural": parse_string_field(block, "plural"),
            "past": parse_string_field(block, "past"),
            "progressive": parse_string_field(block, "progressive"),
            "other": parse_other_field(block),
        }
        pos = block_end + 1
    return records


def proper_noun_plural(word: str, mit_plural: str | None) -> str | None:
    if mit_plural and not mit_plural.endswith("'s"):
        return mit_plural
    if word.endswith("s"):
        return word
    return word + "s"


def mit_to_longer(rec: dict) -> dict:
    word = rec["word"]
    wc = rec["wordClass"]
    plural = rec["plural"]
    past = rec["past"]
    prog = rec["progressive"]
    other = rec["other"] or []

    entry = {
        "default": word,
        "verbSingular": None,
        "verbPlural": None,
        "verbParticiple": None,
        "verbPast": None,
        "nounSingular": None,
        "nounPlural": None,
        "adj": None,
        "adv": None,
    }

    if wc == 0:
        if past or prog:
            entry["verbSingular"] = word
            entry["verbPlural"] = plural
            entry["verbParticiple"] = prog
            entry["verbPast"] = past
            if other:
                entry["nounSingular"] = other[0]
                if len(other) > 1:
                    entry["nounPlural"] = other[1]
        else:
            entry["nounSingular"] = word
            entry["nounPlural"] = plural
    elif wc == 1:
        entry["nounSingular"] = word
        entry["nounPlural"] = plural
    elif wc == 2:
        entry["adj"] = word
        entry["adv"] = plural
    elif wc == 3:
        entry["adv"] = word
    elif wc == 4:
        entry["nounSingular"] = word
        entry["nounPlural"] = proper_noun_plural(word, plural)
    # wc == 5: function words — default only, all conjugation slots null

    return entry


def sort_key(default: str):
    return default.casefold(), default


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


def conjugation_fingerprint(entry: dict) -> tuple:
    def norm_val(v):
        if v is None:
            return None
        if isinstance(v, list):
            return tuple(norm_val(x) for x in v)
        return v

    return tuple(norm_val(entry.get(k)) for k in CONJ_KEYS)


def dedupe_entries(entries: list[dict]) -> list[dict]:
    """Drop records that share lemma (case-insensitive) and identical conjugation slots."""
    groups: dict[str, list[dict]] = {}
    order: list[str] = []
    for entry in entries:
        default = entry.get("default")
        if not isinstance(default, str) or not default.strip():
            continue
        key = default.lower()
        if key not in groups:
            order.append(key)
            groups[key] = []
        groups[key].append(entry)

    kept: list[dict] = []
    for key in order:
        cluster = groups[key]
        by_fp: dict[tuple, list[dict]] = {}
        for entry in cluster:
            fp = conjugation_fingerprint(entry)
            by_fp.setdefault(fp, []).append(entry)
        for fp_cluster in by_fp.values():
            fp_cluster.sort(
                key=lambda e: (not e["default"][:1].isupper(), e["default"])
            )
            kept.append(fp_cluster[0])
    return kept


def main():
    missing = load_missing_lemmas()
    mit_text = MIT_PATH.read_text(encoding="utf-8")
    mit_by_lower = parse_mit_records(mit_text)

    with open(LONGER_PATH, encoding="utf-8") as f:
        data = json.load(f)

    existing_lower = {
        e["default"].lower()
        for e in data["longerWords"]
        if isinstance(e.get("default"), str) and e["default"].strip()
    }

    added = 0
    skipped_no_mit = []
    for lemma_lower in sorted(missing):
        if lemma_lower in existing_lower:
            continue
        rec = mit_by_lower.get(lemma_lower)
        if not rec:
            skipped_no_mit.append(lemma_lower)
            continue
        data["longerWords"].append(mit_to_longer(rec))
        existing_lower.add(lemma_lower)
        added += 1

    data["longerWords"] = dedupe_entries(data["longerWords"])
    data["longerWords"].sort(key=lambda e: sort_key(e["default"]))

    with open(LONGER_PATH, "w", encoding="utf-8", newline="\n") as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
        f.write("\n")

    print(f"Added {added} entries")
    print(f"Skipped (no MIT record): {len(skipped_no_mit)}")
    print(f"Total longerWords: {len(data['longerWords'])}")
    if skipped_no_mit[:5]:
        print("Sample skipped:", skipped_no_mit[:5])

    json.load(open(LONGER_PATH, encoding="utf-8"))
    print("JSON validation: OK")


if __name__ == "__main__":
    main()