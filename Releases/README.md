# Quest demo build

| File | Purpose |
|------|---------|
| **`tutorial_demo.apk`** | Ready-to-run Quest app: in-app tutorial and dual-volume typing demo (matches the public tutorial video). |

Download **`tutorial_demo.apk`** from this folder or from the repo’s **GitHub Releases** page when published. Sideload onto Quest 2 (or compatible headset) with your usual developer tools.

| Version | Date | Notes |
|---------|------|--------|
| **0.7.0** | 2026-12-21 | Quest build **189** — long-word drill-down so every headword under the nine overflow roots can be typed. |
| **0.6.0** | 2026-12-20 | Quest build **186** — Alphabet, Word (Easy / Hard / Random), and Sentence practice after the intro. |
| **0.5.1** | 2026-12-18 | Quest build **166** — intro hands close on an early grab; Skip bumps on that grab and does not also bump the letter under the cursor. |
| **0.5.0** | 2026-12-16 | Quest build **163** — single-hand caret, cut / copy / paste, hotkey quick-tap space on release, hotkey name in the word preview. Previous demo kept as **`v0-4-0-release.apk`**. |
| **0.4.0** | 2026-11-07 | Meta Start submission build — **22-step** in-app tutorial (`TutorialManager`), **SKIP**, checkmark stroke polish, speed-test menu hidden, hover letter display fix. Rebuild on greenfield host with `tools/build_quest.ps1` to refresh the APK after package **`0.4.0`**. |
| **0.3.0** | 2026-11-04 | Greenfield build **005** — OpenXR-first path, **`OpenXRHandInput`**. |
| **0.2.0** | 2026-11-03 | Greenfield build **001** — first package-only Quest APK. |

## 0.7.0

- **Unity:** 6000.7.1f1 (IL2CPP, Android).
- **Package id:** `com.lexting.spatialgesturetext` (Player / UPM **`0.7.0`**).
- **Build:** **189** (`lexting_189.apk`), published as **`tutorial_demo.apk`**.
- **Content:** Word-mode finalization groups the nine roots that have more than eight headwords (**comp**, **comm**, **cons**, **cont**, **disc**, **inte**, **port**, **reco**, **tran**). A fifth letter with one headword shows that word. A fifth letter with several shows the stem plus **`...`**. Grab and release the open hand to drill into the left-hand hover. **`inte`** uses **inter...**, and **`intx`** holds the other **inter** headwords, including **intern...**.

## 0.6.0

- **Unity:** 6000.7.1f1 (IL2CPP, Android).
- **Package id:** `com.lexting.spatialgesturetext` (Player / UPM **`0.6.0`**).
- **Build:** **186** (`lexting_186.apk`), published as **`tutorial_demo.apk`**.
- **Content:** After the intro, **Alphabet Practice**, **Word Practice** (Easy, Hard, Random), and **Sentence Practice**. Timed drills keep a best time. **BACK** leaves a drill. **TRY AGAIN** replays a finished drill. Random has no timer and serves the next word. Sentence starts with **CAPS_1ST** for **The** and ends with a period on **dog.**

## 0.5.1

- **Unity:** 6000.0.60f1 (IL2CPP, Android).
- **Package id:** `com.lexting.spatialgesturetext` (Player / UPM **`0.5.1`**).
- **Build:** **166** (`lexting_166.apk`), published as **`tutorial_demo.apk`**.
- **Content:** An intro grab before the hand-close demo closes that hand immediately (left and right). Skip plays the key shrink on the grab, then advances. A letter still under that hand's cursor, such as U, does not bump or insert.

## 0.5.0

- **Unity:** 6000.0.60f1 (IL2CPP, Android).
- **Package id:** `com.lexting.spatialgesturetext` (Player / UPM **`0.5.0`**).
- **Build:** **163** (`lexting_163.apk`), published as **`tutorial_demo.apk`**.
- **Content:** caret placement and selection, cut / copy / paste on the receiver, center-key space only on a quick release, hotkey names float up in the word preview.

## 0.4.0

- **Unity:** 6000.0.60f1 (IL2CPP, Android).
- **Package id:** `com.lexting.spatialgesturetext` (Player / UPM **`0.4.0`**).
- **Content:** UPM `com.lexting.spatialgesturetext` — reference scene **`main_01_twozone`** with **`InputMode.OPEN_XR`**, Meta Quest OpenXR + hand tracking, full onboarding per [`docs/in_app_tutorial.md`](../docs/in_app_tutorial.md).
- **Scope:** M4 Meta Start **beta**; tutorial complete or skip → dual-volume typing + floater menu (typing tutorial / freestyle).

## 0.3.0 (build 005)

- **Content:** OpenXR-first shipping demo; full M1 / monolith build **028** parity checklist remains follow-up QA.

## 0.2.0 (build 001)

- First greenfield package-only APK; superseded by **0.3.0** for device testing.

Sideload: `adb install -r -d tutorial_demo.apk` (developer mode + USB debugging).
