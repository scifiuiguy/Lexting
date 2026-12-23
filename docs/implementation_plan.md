# Lexting implementation plan (0.0.1 → 0.9.0 beta roadmap)

This document is the **living roadmap** for reviving the Unity prototype, stabilizing XR integration, and shipping a **Meta Start** competition entry. It intentionally stays **out of** [`README.md`](../README.md); update this file as milestones firm up.

**Primary QA device:** Meta **Quest 2** (same hardware used for the original prototype).  
**Reference scene (today):** [`main_01_twozone.unity`](../Lexting_Unity/Assets/Lexting/_Scenes/main_01_twozone.unity) — dual-volume typing widget, dictionary, hotkeys, tutorial hooks. After **Milestone 2**, the same scene ships **inside** the single UPM package (reference scenes/prefabs folder — not a separate download or optional Samples import).

**Sprint window:** **2026-11-01** → **2026-11-19** (Meta Start deadline).  
**Polish cutoff:** **2026-11-15** — from this date forward, scope is **tutorial / submission presentation** only unless a **P0** Quest blocker appears.

---

## Version map (intent, not release tags yet)

| Version | Meaning |
|--------|---------|
| **0.0.1** | Repository snapshot *as archived* (~2021 prototype + monolithic `Lexting_Unity/` tree). May not install or run on a Quest 2 without repair work. |
| **0.1.0** | **Milestone 1** — **Unity 6** upgrade on the legacy `Lexting_Unity/` tree + Quest 2 build; typing behavior matches the last known-good prototype (“as I left it”). Enables **`com.unity.pipeline`** (Cursor Unity MCP) on the monolith. |
| **0.2.0** | **Milestone 2** — Lexting ships as **one Unity package** (runtime, embedded SimpleJSON/Surge/UniRx, default dictionary, reference scenes/prefabs). **One-way extract** from monolith; Quest QA uses a **greenfield host** (new project, not in open repo)—never reintegrate the package into `Lexting_Unity/`. Delete monolith when stable. |
| **0.3.0** | **Milestone 3** — Refreshed XR UPM stack; **OpenXR-first** Quest path documented and implemented; legacy Oculus Integration retired or quarantined (engine already on **Unity 6** from M1). |
| **0.4.0** | **Milestone 4** — Meta Start submission quality (**beta**): in-app **`TutorialManager`** onboarding operational, stable **`tutorial_demo.apk`**, known limitations documented (in-app flow only—not the judges’ product demo video; see **M9**). |
| **0.5.0** | **Milestone 5 — Caret & cursor control** — Implement **2D caret** placement, movement, and selection (hotkey matrix + **single-hand** gestures in README **Caret Control Gesture**); unblocks COPY/CUT and related hotkeys currently **pending in beta**. |
| **0.6.0** | **Milestone 6 — Practice tutorials** — After the intro tutorial, three drills in the old **SKIP** slot: **Alphabet Practice**, **Word Practice** (Easy / Hard / Random), and **Sentence Practice**. Timers, best times, and gaze-at-output gating are specified below. |
| **0.7.0** | **Milestone 7 — Long-word drill-down** — The nine four-letter roots that still have more than eight headwords (**comp**, **comm**, **cons**, **cont**, **disc**, **inte**, **port**, **reco**, **tran**) can all be reached from the eight-node finalizer. |
| **0.8.0** | **Milestone 8 — PC streaming** — Quest typing is assembled on the headset and sent as text-entry data to a new lightweight Windows background service, which types those characters with `SendInput`. The network path is reimplemented from scratch, with pairing and authenticated encryption. |
| **0.9.0** | **Milestone 9 — Lexting Setup Wizard** — Editor **Lexting** menu command for integrators; **plus** **`3-minute Meta Start product demo video`** (re-submit / re-edit **~2021 widget** footage for current rules—**not** the in-app tutorial capture). **Final milestone** in this roadmap. |

**Version policy:** Each milestone bumps **`Lexting_Unity_Plugin/package.json`** to its target **0.x** line. **`1.0.0` is not a milestone target**—Meta Start and this roadmap stay **beta** until a later **stable / GA** release (post-roadmap). Patch releases (`0.1.x` … `0.9.x`) are expected during each milestone for Quest-side iteration.

---

## Target repository layout (after Milestone 2)

| Path | Role | In open repo |
|------|------|----------------|
| **`Lexting_Unity_Plugin/`** | Single UPM package: runtime + editor assemblies, `SpatialGestureText`, default dictionary Resources, **embedded** third-party source (SimpleJSON, Surge subset, **UniRx 6.2.2**—not integrator UPM), reference **Scenes/** and **Prefabs/** (`main_01_twozone`, QWERTY sim, hand/XR tests). **`Releases/`** — Meta Start **`tutorial_demo.apk`** + release README (APK via GitHub Releases; gitignored). One install via Package Manager. | **Yes** |
| **Greenfield Quest host** *(e.g. private `Lexting_Unity_Sample/` on disk)* | **New** Unity project created from scratch to simulate a **3rd party** installing only the plugin (+ documented platform UPM). **`ProjectSettings`**, Android keystore, OpenXR/Oculus loader pins, build scripts, Meta Start branding. References the package via `file:` or Git URL. **Never** wire the package back into `Lexting_Unity/`. **Not** published in the open repo. | **No** |
| **`Lexting_Unity/`** | Monolithic donor during M1/M2 extract only. **One-way migration:** copy content out, validate in greenfield host, then **delete** from default branch—no reintegration, no dual-tree compile. Optional git tag `pre-plugin-monolith` before removal. | Remove after M2 exit criteria |

**Package consumption:** add once in `Packages/manifest.json` or Package Manager UI, e.g. `"com.lexting.spatialgesturetext": "file:../Lexting_Unity_Plugin"` (final package id TBD). Reference scenes open from **Packages/** in the Project window.

---

## Cross-cutting assumptions

- **Keep (embedded in plugin, pinned snapshots):** [SimpleJSON](https://github.com/Bunny83/SimpleJSON), [Pixelplacement Surge](https://github.com/Pixelplacement/Surge) (subset), [UniRx](https://github.com/neuecc/UniRx) **6.2.2** — **must ship inside `Lexting_Unity_Plugin/`** so integrators are not sent hunting UPM/Asset Store for matching versions. **`package.json` lists Unity/platform deps only** (Input System, XR Management, OpenXR, etc.), not UniRx/SimpleJSON/Surge. Integrator docs: **do not add a second UniRx** (or duplicate SimpleJSON/Surge) in the host project—embedded copies define the supported versions.
- **Surge:** tweens via `TweenUtils` and direct `Tween.*` calls; validate on **Unity 6** during **Milestone 1** reopen; replace if broken (still embedded until replaced).
- **Leap (reference only):** Monolith **`Assets/Plugins/LeapMotion/`** stays out of the package; vendored **`Runtime/Scripts/Input/Leap/`** + **`LEXTING_FOUND_LEAP_SDK`** paths are **deprecated in M3 but not deleted**—kept as a **template** for future non-OpenXR hand SDKs (see M3 workstream 6).
- **Engine baseline:** **Milestone 1** upgrades the monolith from archived **Unity 2022.3.19f1** to **Unity 6** LTS (exact 6.x patch recorded in [`ProjectVersion.txt`](../Lexting_Unity/ProjectSettings/ProjectVersion.txt) after upgrade). **Milestone 2** locks the same minimum Unity version in plugin `package.json`; device builds run from the **greenfield host** project.
- **Risk focus:** **Milestone 1** now includes the **editor upgrade** (highest one-shot risk); **Milestone 3** focuses on **UPM XR refresh** and **OpenXR conformity** on an already-Unity-6 tree. Prototype *behavior* stays locked across M1 device parity; **Milestone 2** changes packaging only (see [Platform targets in README](../README.md#platform-strategy)).
- **Agent tooling:** After Unity 6 + `unity pipeline install`, pin Cursor MCP to `Lexting_Unity` (`unity mcp configure cursor --project-path …`) for live Editor inspection during M1 Quest debugging.
- **Out of sprint scope unless time:** UniRx replacement, Surge → DOTween migration, deprecated letter-cube path, MLAPI/streaming revival.

---

<details>
<summary><b>Milestone 1 — Unity 6 upgrade + Quest 2 baseline restore</b></summary>

**Target version:** `0.1.0`  
**Goal:** Open the project on **Unity 6**, restore a running **Android/Quest** build that **operates exactly as you left it** (~5 years ago): dual-volume word entry, dictionary filtering, conjugation/finalization, hotkeys, hand cursor, and in-scene tutorial *as it existed then* (polish comes in Milestone 4).

**Suggested window:** **2026-11-01 → 2026-11-08** (hard stop if slipping: cut everything except “opens on Unity 6, loads, tracks hands, types words”).

**Host project:** existing **`Lexting_Unity/`** only—no package split yet.

### Definition of done

- [x] Project upgraded to **Unity 6** LTS; [`ProjectVersion.txt`](../Lexting_Unity/ProjectSettings/ProjectVersion.txt) updated (**6000.0.60f1**); Editor + **Android** player compile (blocking build issues addressed: `OVRExternalComposition`, `OVRGradleGeneration`, duplicate `OVRPlugin.aar` on Android).
- [x] **`com.unity.pipeline`** installed; Cursor MCP pinned to `Lexting_Unity`; Pipeline **reachable** when the Editor is open (`unity command … editor status` / `build run`).
- [x] Project opens on Unity 6 without blocking compile errors for **Android** player.
- [x] APK installs on **Quest 2** (sideload); app **launches and loads** `main_01_twozone` (first verified **`lexting_002.apk`**; ongoing device QA through **`lexting_028.apk`**).
- [x] `LextingInputModuleManager` on **`QUEST_HANDS`** (enum `0`) in `main_01_twozone`; reference rig is **`XRRig`** + Unity **XR Hands** (`HandVisualizer`) — see local [`bugs/quest2_baseline_log.md`](../bugs/quest2_baseline_log.md) (gitignored).
- [x] End-to-end smoke test on device (signed off on Quest 2; see [`bugs/QA/`](../bugs/QA/) + baseline log):
  - [x] Hover **nodes** in both **volumes** via **hand cursor** (builds **025–028**; label tint + center-ring exit fixes landed)
  - [x] Grab/drag word assembly (up to four letters across hands) — acceptable for M1; path highlight polish tracked ([`BUG-20261102-c4d8`](../bugs/BUG-20261102-c4d8.md))
  - [x] Dictionary filter + word list behavior
  - [x] Finalization / conjugation gesture path ([`conjugation_algorithm.md`](conjugation_algorithm.md))
  - [x] Hotkeys (tab, backspace, shift/caps, etc.) via `LextingHotkeyManager` — Enter/Escape wired; many matrix hotkeys still non-operational on Quest (see README)
  - [x] Text reaches subscribed UI (`LextingOutputManager` / `InputField`) — grab/typing works; label lag vs output noted in baseline log
- [x] **Regression log:** local [`bugs/quest2_baseline_log.md`](../bugs/quest2_baseline_log.md) + per-build **`bugs/QA/QA-<build>-*.md`** ([`bugs/bugs_workflow.md`](../bugs/bugs_workflow.md); gitignored).

**M1 exit met** (Quest 2 smoke checklist passed, build **028** era). **M2 (`0.2.0`)**, **M3 (`0.3.0`)** (OpenXR-first plugin + greenfield smoke build **005**), and **M4 (`0.4.0`)** (22-step in-app tutorial + Meta Start **`tutorial_demo.apk`**) exited. **Active milestone: M5 (`0.5.0`)** — caret & cursor control. Optional M1 gap: **workstream 5** screen recording.

### Skeletal workstreams

1. **Unity 6 upgrade** — [x] Hub upgrade, package resolve, Android IL2CPP build green; Pipeline installed; Editor/`main_01_twozone` usable.
2. **Toolchain** — [~] Android/Quest deploy path works (Unity-bundled `adb`, sideload); Quest APK **`applicationIdentifier`** **`com.lexting.spatialgesturetext`** (greenfield sample; monolith scripts may still reference legacy `com.octest.qwerty_sim_16` until updated); Android min SDK **24+** on OpenXR path (see baseline log).
3. **Build & deploy** — [x] Quest APK from Unity 6 (monolith: `Lexting_Unity/build_quest.ps1`; **M2 greenfield:** `tools/build_quest.ps1` → `Lexting_Unity_Sample`); install (`tools/install_quest.ps1`, package **`com.lexting.spatialgesturetext`**); post-install QA (`bugs/tools/quest_install_qa.ps1`, `qa_close_session.ps1`); **`main_01_twozone`** enabled in greenfield build settings.
4. **Runtime parity — XR Hands on XRRig** — [x] App boots on device; hands + grab/typing exercised on Quest through build **028**:
   - [x] **Keep:** [`XRRig.prefab`](../Lexting_Unity/Assets/Lexting/Prefabs/XRRig.prefab) (`LeftHand` / `RightHand` anchors), runtime **`HandMarker`**, sample **`HandVisualizer`**, gesture stack in **`OculusHandInput`** (transform-based grab/rotation, not OVR pinch APIs).
   - [x] **Fix:** **`OculusHandInput.BindHandNodes`** — runtime fallback: if no **`OVRCustomSkeleton`** under anchors → bind joint transforms from **`HandVisualizer/*Hand(Clone)`** (waits for clones); fixes left **`XRHandTrackingEvents`**, left palm path, joint **`Find`** roots. **`LEXTING_FOUND_OCULUS_SDK`** no longer forces the OVR-only branch when the scene uses XRRig.
   - [x] **Rotation / hover:** shared [`QuestHandRotationMapping.cs`](../Lexting_Unity/Assets/Lexting/Scripts/Input/QuestHandRotationMapping.cs); [`HandCursor`](../Lexting_Unity/Assets/Lexting/Scripts/TwoZoneCube/HandCursor.cs) center-ring exit; [`LetterSwitcher`](../Lexting_Unity/Assets/Lexting/Scripts/TwoZoneCube/LetterSwitcher.cs) hover label tint.
   - [x] **Verify:** **`XRHandSubsystem`** active with **OpenXR + Meta Quest Support** on device (**`010+`** builds); hands track and drive typing. Full OpenXR-first *documentation* and loader policy remain **M3**; bind path is validated for M1.
   - **Constraint (unchanged):** do not roll back to **`Lexting_OVRCameraRig` / OVRHandPrefab** for M1 unless fallback fails on device.
5. **Baseline capture** — [ ] Screen recording + comparison notes (text log + QA reports only so far).

**Exit criterion:** Project runs on **Unity 6**, and you would confidently say *“this is the same app I shipped on Quest 2 back then,”* even if the upgrade needed surgery to get there.

</details>

---

<details>
<summary><b>Milestone 2 — Unity plugin packaging</b></summary>

**Target version:** `0.2.0`  
**Goal:** Reformat the codebase so **Lexting is one installable Unity package**, not an app buried inside a mega-project. Typing UI, default dictionary, input adapters, utilities, **scenes, and prefabs** all live under **`Lexting_Unity_Plugin/`**. Day-to-day Quest APK builds move to a **greenfield host** project (not in the open repo) that references **only** the package—simulating a 3rd-party install.

**Suggested window:** **2026-11-08 → 2026-11-12** (start only after Milestone 1 exit criterion is met; may slip Meta Start calendar if split takes longer—prefer a **minimal** plugin cut that preserves behavior over a perfect asmdef graph).

**Prerequisite:** Milestone 1 Quest checklist passes on the **legacy** tree (so regressions from the move are attributable to packaging, not unknown drift).

### Migration strategy (one-way only)

This milestone is **extract → validate → delete**, not “turn the monolith into a package consumer.”

1. **Extract** — Copy (or move in git) Lexting content from **`Lexting_Unity/`** into **`Lexting_Unity_Plugin/`** UPM layout (`package.json`, Runtime/Editor asmdefs, Scenes/Prefabs/Resources). The monolith is a **donor** during extract; do **not** add a `file:` package reference to **`Lexting_Unity/Packages/manifest.json`** or attempt to run both trees in one project (duplicate types / double refs).
2. **Greenfield host** — Create a **new** Unity project from scratch (maintainer-local, e.g. `Lexting_Unity_Sample/`). Install **only** the plugin plus documented platform packages (XR, Input System, Meta/OpenXR as in integrator README). Use this host for compile fixes and **Quest smoke**—it stands in for “someone cloned the repo and added the package.”
3. **Retire monolith** — When the greenfield host is **100% stable** (M1 device checklist on Quest 2), **remove `Lexting_Unity/`** from the default branch. Optional tag **`pre-plugin-monolith`** before deletion for forensic archive. **No** merge-back of the package into the old project at any point.

### What moves into the plugin vs the greenfield host

| **Plugin (`Lexting_Unity_Plugin/`, in git)** | **Greenfield host (not in open repo)** |
|---------------------------------------------|----------------------------------------|
| `SpatialGestureText` runtime + editor scripts | **`ProjectSettings`**, Android keystore, company/product IDs |
| English dictionary Resources, conjugation data | XR Management / OpenXR loader **project** configuration |
| **Embedded third-party source** (see below)—SimpleJSON, Surge subset, UniRx **6.2.2** | Optional maintainer scripts (`build_quest`, `install_quest`) |
| **Reference content:** `main_01_twozone`, QWERTY_Sim, hand/XR test scenes, prefabs (XRRig reference, UI prefabs) | Meta Start one-off branding / capture settings |
| `package.json`, asmdefs, integrator README, **`ThirdPartyNotices.md`** | `manifest.json` `file:` → plugin (or Git URL) |

**Monolith paths that must land in the plugin (not only `Assets/Lexting/`):**

| Monolith source | Plugin destination (typical) |
|-----------------|------------------------------|
| `Assets/Lexting/` (scripts, scenes, prefabs, Resources, Surge, SimpleJSON) | `Runtime/`, `Editor/`, `Scenes/`, `Prefabs/`, `Runtime/ThirdParty/…` |
| `Assets/Plugins/UniRx/` (Scripts + asmdef; **exclude** Examples and `Assets/UniRxTests/`) | `Runtime/ThirdParty/UniRx/` |
| **`Assets/Wispy Sky/`** (see **Wispy Skybox** below)—materials + textures referenced by reference scenes | `Runtime/ThirdParty/WispySky/` or `Content/Sky/` (subset only if embed approved) |

**Explicitly not in the plugin:** bulk **`Assets/Oculus/`** Integration (host pulls Meta/XR via UPM); MECH and unrelated monolith noise; **`Wispy Sky/Extras/`** (206MB PSD/EXR source art) unless explicitly needed. Host project declares platform packages; plugin declares **API-level** XR/Input dependencies integrators need.

### Embedded third-party dependencies & licenses

Integrators **must not** be required to resolve UniRx, SimpleJSON, or Surge from UPM or the Asset Store. Those libraries ship **inside the package** as pinned source snapshots so behavior and compile surface stay under Lexting control (avoid “latest UniRx” integration hell).

| Library | Pin / location today | License | Ship in plugin |
|---------|----------------------|---------|----------------|
| SimpleJSON | `Assets/Lexting/Scripts/ThirdParty/` | MIT ([Bunny83/SimpleJSON](https://github.com/Bunny83/SimpleJSON)) | Source + upstream **LICENSE** file |
| Surge (subset) | `Assets/Lexting/Scripts/ThirdParty/Pixelplacement/Surge/` | MIT (`License.txt` already in tree) | Subset used by Lexting + **License.txt** |
| UniRx | `Assets/Plugins/UniRx/` — **6.2.2** per `ReadMe.txt` | MIT ([neuecc/UniRx](https://github.com/neuecc/UniRx)); portions from Rx.NET/mono | Runtime scripts + asmdef; **LICENSE** text; no Examples/tests in shipping tree |

#### Wispy Skybox (reference-scene look — **license gate**, not MIT)

**Product need:** `main_01_twozone` (and some other reference scenes) use **`WispySkyboxMat`** from [`Assets/Wispy Sky/`](Lexting_Unity/Assets/Wispy%20Sky/) (`guid` on `WispySkyboxMat.mat`). Integrators should open those scenes with the same sky look without hunting Asset Store dependencies—**if** redistribution is permitted.

**What is in the repo today:** [`ReadMe.txt`](Lexting_Unity/Assets/Wispy%20Sky/ReadMe.txt) only (publisher link). **No** standalone LICENSE/EULA file ships with the folder; rights come from the [Unity Asset Store listing](https://assetstore.unity.com/packages/2d/textures-materials/sky/wispy-skybox-21737) (**Mundus**, free, **Standard Unity Asset Store EULA**, store label **Extension Asset**).

**Redistribution vs code libraries:** This is **not** like SimpleJSON/Surge/UniRx. The [standard EULA](https://unity.com/legal/as-terms) allows use when the asset is **incorporated into a Licensed Product** (a game/app with substantial original content) and **not** when end users can **extract or download the raw asset** separately ([Asset Store EULA FAQ](https://assetstore.unity.com/browse/eula-faq)). Publishing skybox `.tif`/materials inside an **open UPM package on GitHub** is **not clearly allowed** without publisher/Unity written permission—it is closer to sublicensing art than embedding in a shipped APK.

| Outcome | Action |
|---------|--------|
| **Embed in plugin (preferred UX)** | Obtain **written redistribution OK** from **Mundus** (or Unity Asset Store support) for including a **minimal subset** in `Lexting_Unity_Plugin/` (e.g. `WispySkyboxMat` + cubemap/mobile mats + `Textures/` actually referenced; **no** `Demo/`, **no** `Extras/` PSD). Record permission + EULA pointer in **`ThirdPartyNotices.md`**. |
| **Embed not granted (default integrator path)** | **Do not** commit Wispy files to the open repo. Integrators install **[Wispy Skybox](https://assetstore.unity.com/packages/2d/textures-materials/sky/wispy-skybox-21737)** via **Package Manager → My Assets** (documented in README Getting Started). Alternatives: CC0/self-authored sky in scenes, or maintainer-only local copy for builds. |
| **Quest APK / store build** | Using Wispy **inside a built player** you ship is the normal “Licensed Product” path **for licensees who obtained the asset**—distinct from **repackaging source art in the SDK**. |

**M2 checklist item:** resolve Wispy **before** treating reference scenes as done; do not assume embed until legal gate passes.

**Attribution:** Add **`ThirdPartyNotices.md`** (or `LICENSE-THIRD-PARTY`) at plugin root: name, pinned version, license, source URL, and “included as vendored snapshot / subset” where applicable. Plugin README links to it; store/submission packaging (M3) reuses the same file.

### Definition of done

- [x] **`Lexting_Unity_Plugin/package.json`** exists with valid name, version `0.2.0`, Unity minimum; **dependencies = Unity/platform packages only** (Input System, XR Management, OpenXR, etc.—exact list in plugin README). **No** UniRx/SimpleJSON/Surge entries in `dependencies`.
- [ ] Plugin compiles in the **greenfield host** with **no** `Assets/Lexting/` or monolith-only paths referenced.
- [x] Reference **scenes and prefabs** ship inside the package (visible under **Packages/** after install); **`main_01_twozone`** only (legacy test scenes stay in monolith until retired).
- [ ] **Greenfield host** documented in `docs/local_quest_host.md` (or private maintainer notes): Unity version, manifest snippet, platform UPM list, Quest build flow — **not** shipped in the open repo; host passes the **Milestone 1 device checklist** on Quest 2.
- [x] **`ThirdPartyNotices.md`** complete; integrator README warns against adding duplicate UniRx/SimpleJSON/Surge.
- [ ] **Wispy Skybox** — legal gate closed: either **embedded subset** with documented Asset Store EULA + permission (if obtained), or **documented substitute / integrator install step** so `main_01_twozone` is valid in the greenfield host.
- [x] Documented **migration map**: [`docs/plugin_migration_map.md`](plugin_migration_map.md) (Wispy **not** embedded—My Assets).
- [ ] **`Lexting_Unity/`** monolith retired **when maintainer chooses** (optional tag `pre-plugin-monolith` before local delete). Not required for **`0.2.0`** exit if the plugin + greenfield host build Quest.
- [ ] Root [`README.md`](../README.md) reflects single-package install (refresh at cutover).

### Skeletal workstreams

1. **Inventory** — list every assembly under `Assets/Lexting/` **and** `Assets/Plugins/UniRx/`; trace **scene skybox refs** to `Assets/Wispy Sky/`; mark plugin vs reference scenes/prefabs vs delete (deprecated letter cube, streaming, UniRx tests, Wispy Demo/Extras, etc.).
2. **Package skeleton** — `package.json`, asmdef boundaries (Runtime / Editor / embedded UniRx), folder layout for Scenes/Prefabs/Resources/ThirdParty.
3. **Extract & fix references** — one-way copy into plugin; update Resources load paths; scene/prefab GUIDs live in the plugin tree; wire Runtime asmdefs to embedded UniRx only.
4. **Greenfield host bootstrap** — **new** Unity project (not the monolith): ProjectSettings/XR/keystore, `manifest.json` → plugin; Quest APK smoke.
5. **Stabilize** — all feature work happens in **`Lexting_Unity_Plugin/`**; monolith receives **no** further edits after extract starts (except emergency M1 hotfix until host parity).
6. **Retire monolith** — delete **`Lexting_Unity/`** on default branch when greenfield host is stable; tag archive if desired.

**Exit criterion:** Open repo contains a complete **`Lexting_Unity_Plugin/`**; greenfield host references **only** the package and produces a Quest APK; **new feature work** lands in the plugin, not the monolith. Monolith may remain on branch until maintainer deletes it locally.

</details>

---

<details>
<summary><b>Milestone 3 — XR refresh & OpenXR conformity</b></summary>

**Target version:** `0.3.0`  
**Goal:** Modernize **XR SDKs** on the **Unity 6** baseline from Milestone 1, then converge on a **single OpenXR-first path** on Quest 2—without changing Lexting typing semantics. Work happens in **`Lexting_Unity_Plugin`** and the **greenfield host** after Milestone 2; the monolith is gone after M2 exit.

**Suggested window:** **2026-11-10 → 2026-11-14** (overlap with late Milestone 2 is OK for *research*; land OpenXR cutover only after the plugin host compiles and Milestone 1 parity is green on the sample).

### M3 go-ahead decisions (2026-11-04)

| # | Decision |
|---|----------|
| 1 | Reference scene + shipping path use **`InputMode.OPEN_XR`** once the adapter is wired. **`OPEN_XR`** is the mode for **any OpenXR-conformant rig** (Meta Quest, PC VR, etc.)—including third-party **Meta/Oculus-style XRRig** prefabs when the host uses the **OpenXR** loader, not a separate Quest-only enum. **M9** wizard defaults to **`OPEN_XR`** and **drops `QUEST_*` from the mode picker**; docs tell devs to choose **`OPEN_XR`** for Meta and other OpenXR runtimes. |
| 2 | Keep **`QUEST_*`** enum values **until M9** (obsolete, not removed in M3); **collapse/remove `QUEST_*` in M9** with wizard + enum cleanup. |
| 3 | **Migrate** **`LextingInputModuleManager`** to a **single** head / left / right **Transform** trio (scene + prefab save). |
| 4 | Rename adapter **`OculusHandInput`** → **`OpenXRHandInput`** (move out of `OculusIntegration/`). |
| 5 | **OVR skeleton** fallback: **deprecate, do not delete** (same policy as Leap reference)—not required for greenfield Quest APKs. |
| 6 | **M3 exit:** adapter wired + **maintainer greenfield smoke** on Quest; **full M1 / build 028 checklist not required** to close M3. |
| 7 | Ship **`v0.3.0`** GitHub Release + bump **`package.json`** after smoke passes. |
| 8 | **Docs:** update **`README.md` version badge only** (no milestone/platform section refresh in M3). Known gaps live in **`docs/`** / ADR. |
| 9 | **Scope:** **`Lexting_Unity_Plugin`** + local greenfield host only; monolith not kept green for M3. |
| 10 | **Setup wizard:** **M9** only (confirmed). |
| 11 | **Leap (and reference adapters) off Quest APK:** ensure **no Leap IL** in Android player—**`LEXTING_FOUND_LEAP_SDK` off** on Android; wrap files in **`#if`**, and **comment out entire classes/files** if anything still pulls Leap into the build. Verify with a greenfield APK build (optional: inspect player assembly / logcat). |

### Baseline → target

| Layer | After Milestone 1 | Milestone 3 target |
|--------|-------------------|---------------------|
| **Unity Editor** | **Unity 6** LTS (monolith, then plugin + sample) | Same; minimum version locked in plugin `package.json` |
| **Quest runtime** | Meta loader + legacy **`Assets/Oculus/`** Integration (`OculusHandInput`, `QUEST_*` modes) — whatever still boots post–Unity 6 upgrade | **OpenXR** as primary loader; Quest validated on **Meta’s OpenXR runtime** |
| **Hand data** | OVR / mixed samples (`UnityEngine.XR.Hands` in places) | One **documented adapter** into **`SpatialGestureInput`** (poses, pinch/grab, wrist orientation for conjugation) |
| **UPM XR stack** | Whatever Unity 6 migration resolved in M1 ([`manifest.json`](../Lexting_Unity/Packages/manifest.json)) | Refreshed **OpenXR**, **XR Management**, **XR Hands**, **XR Interaction Toolkit**, and Meta/Oculus UPM packages aligned to OpenXR-first Quest builds |
| **Legacy defines** | `LEXTING_FOUND_OCULUS_SDK`, auto symbol postprocessor | Replaced or simplified—no dependency on embedded `OVRSkeleton` asset search for daily builds |

### SDK refresh scope

Refresh and document versions together (plugin `package.json` **dependencies** + sample **manifest**; avoid duplicate/conflicting pins):

- **`com.unity.xr.openxr`** — current feature set for Android/Quest; enable hand-tracking / interaction extensions needed for Lexting gestures.
- **`com.unity.xr.management`** — loader order: OpenXR primary for Quest Android builds.
- **`com.unity.xr.hands`** — align with OpenXR hand subsystem where used (e.g. visualizers, future adapter).
- **`com.unity.xr.interaction.toolkit`** — bump to Unity-6-compatible release; keep only what the sample rig actually uses.
- **`com.unity.xr.oculus`** (and/or **Meta XR** all-in-one package if adopted) — **host-only** support packages, not a second parallel typing stack.
- **`com.unity.inputsystem`** — align with Unity 6; QWERTY demo / any new Input System usage.
- **Embedded `Assets/Oculus/` Integration** — inventory → **remove or quarantine** from sample once OpenXR path covers hand tracking; no new features on OVR-only code.
- **Leap (in package)** — **deprecate, do not delete:** keep **`LeapHandInput`**, **`LextingLeap*Marker`**, and **`LEAP_*`** `InputMode` values behind **`#if LEXTING_FOUND_LEAP_SDK`**; document in ADR as the **reference adapter pattern** (bind SDK → **`LextingHand`** → events → **`SpatialGestureInput`**). Not required for Quest/OpenXR shipping; may never ship for Leap again.
- **Third-party in plugin** — UniRx, Surge: re-verify on Unity 6 if M1 left gaps; log blockers in ADR if they force a deferral.

### OpenXR conformity (product + code)

- **`InputMode.OPEN_XR`** is the **blessed** path for reference scene, M3 exit, and Milestone 4 Meta Start demo; **`QUEST_*`** stays in enum until **M9** collapse (obsolete in M3).
- **`SpatialGestureInput`** remains the **only** front door for typing logic; OpenXR/session/hand updates flow through **one adapter** (new or refactored class—name captured in ADR).
- **Gesture parity checklist** on Quest 2: pinch/grab, dual-hand word mode, wrist conjugation poses, hand cursor stability—same as Milestone 1, new stack underneath.
- **Honest README delta:** what is truly “OpenXR-first SDK” vs “OpenXR loader + legacy C# still migrating” at `0.3.0`.

### Questions this milestone must answer

- What actually drove **`SpatialGestureInput`** on the **2022/OVR** baseline, and what is the **minimal OpenXR data** to reproduce it?
- Which **`Assets/Oculus/`** assets are still required after UPM OpenXR + Meta runtime are refreshed?
- Which XR packages live in **plugin `package.json`** (API surface) vs **sample manifest only** (loaders, platform settings)?
- Does **Unity 6** require rendering/UI pipeline changes (e.g. URP settings, uGUI) in the sample scene for Quest?
- Where should **`LextingDefineSymbolsPostprocessor`** go—plugin editor, sample only, or deleted in favor of explicit asmdef/package dependencies?

### Definition of done

- [x] **Sample + plugin compile on Unity 6** (inherited from M1/M2); XR-related package pins documented in plugin [`package.json`](../Lexting_Unity_Plugin/package.json) (Input System, XR Management, OpenXR, XR Hands, XRI, Oculus UPM). Maintainer host `Packages/manifest.json` mirrors the same XR pins (host gitignored; see [`docs/plugin_migration_map.md`](plugin_migration_map.md)).
- [x] **UPM refresh complete** — plugin + host on Unity **6000.0.60f1** pins (e.g. OpenXR **1.15.1**, XR Management **4.5.1**, XR Hands **1.5.0**, XRI **3.0.8**); no stale 2022-only XR package pins on the shipping plugin path.
- [x] **Quest 2 Android build** from **local host** (package-only import) using **OpenXR** loader (+ Meta Quest Support / hand tracking on host); **`main_01_twozone`** in build settings; first greenfield APK **`tutorial_demo.apk`** (build **001**, release **v0.2.0**). Full M1 gesture checklist on this stack not yet signed off (see below).
- [x] **Architecture decision record** ([`docs/xr_integration_adr.md`](xr_integration_adr.md)): primary Quest path, packages + versions, adapter diagram, **`InputMode`** wiring table, legacy/disabled modes, validation status (**`OPEN_XR`** mode gaps explicitly open for M3).
- [x] Input module enum + scene wiring **documented** — ADR **`InputMode` → wiring** table; reference scene **`OPEN_XR`** + **`head_OXR`** trio.
- [x] **Leap reference adapter — deprecated, retained** — **`[Obsolete]`** on **`LeapHandInput`**; Android strips **`LEXTING_FOUND_LEAP_SDK`**; sources remain **`#if`**-gated.
- [x] **Oculus Integration cruft — isolated for OpenXR Quest** — **`OpenXRHandInput`**; OVR skeleton + **`SimpleOculusHandInput`** deprecated, **`#if LEXTING_FOUND_OCULUS_SDK`**; **`QUEST_*`** enum retained until M9.
- [x] Quest 2 **greenfield smoke** on **`OPEN_XR`** + **`OpenXRHandInput`** (typing, hands, load scene)—file issues in local [`bugs/`](../bugs/) as needed. Full M1 / build **028** parity checklist is **follow-up**, not a gate for M3 exit.
- [x] **Known gaps** — [`docs/known_gaps.md`](known_gaps.md). **README:** version badge **`0.4.0`**.

### Skeletal workstreams

1. **UPM / SDK inventory** — diff M1 manifest vs OpenXR-first target; upgrade in controlled commits; note Meta Quest setup doc links.
2. **OpenXR spike** — Quest 2 device session: loader, hand tracking, compare joint/wrist data to archived OVR baseline recordings from Milestone 1.
3. **Adapter & input manager** — **rename** to **`OpenXRHandInput`**; wire **`OPEN_XR`** (attach adapter, **`InitHandEventBindings`** / generalize subscriptions); **migrate** manager to **one** head/hand Transform trio; set **`main_01_twozone`** to **`OPEN_XR`**.
4. **Legacy deprecate (not delete)** — **OVR skeleton** + **`SimpleOculusHandInput`**: mark deprecated like Leap; keep **`#if LEXTING_FOUND_OCULUS_SDK`** for Standalone/monolith reference only. No embedded **`Assets/Oculus/`** in package. **`QUEST_*`** enum retained until M9.
5. **Validation & docs** — Milestone 1 checklist on device; ADR + optional README platform section update.
6. **Leap → template** — **`[Obsolete]`** + ensure Quest APK excludes Leap (**`#if`**, **comment out whole classes** if needed); ADR template section (done).
7. [x] **Release** — plugin **`0.3.0`**, greenfield APK build **005** → **`Releases/tutorial_demo.apk`**, **`gh release v0.3.0`** after smoke.

**Exit criterion:** Greenfield Quest smoke on **`OPEN_XR`** + **`OpenXRHandInput`**; map in ADR; **`0.3.0`** published. Full **028** parity and **`QUEST_*` removal** deferred to post-smoke QA and **M9**.

**Schedule note:** If full OpenXR cutover cannot finish before **11/15**, Milestone 4 may ship on a **documented interim** stack (e.g. Unity 6 + temporary OVR adapter)—only with explicit ADR approval; default goal is OpenXR-primary for `0.3.0`.

</details>

---

<details>
<summary><b>Milestone 4 — Meta Start delivery (polish mode)</b></summary>

**M4 exit met (2026-11-07):** **`0.4.0`** shipped — 22-step **`TutorialManager`**, SKIP, checkmark polish, hover letter fix, speed-test menu hidden; greenfield Quest smoke signed off for Meta Start submission build.

**Target version:** `0.4.0` (**beta** — Meta Start submission; not `1.0.0`)  
**Goal:** Competition-ready **`tutorial_demo.apk`**: **`TutorialManager`** reliably onboards new users on Quest. **Authoritative design (22 steps, indices 0–21, copy, validation):** [`in_app_tutorial.md`](in_app_tutorial.md).

**Scope note:** The **~3-minute Meta Start product demo video** (widget / core typing—not in-app onboarding) is **Milestone 9** work; M4 exit was **`0.4.0`** + in-app tutorial only.

**Polish mode starts:** **2026-11-15**  
**Submission deadline:** **2026-11-19**

**Suggested window:** **2026-11-04 → 2026-11-19** (tutorial repair + smoke can start immediately after M3; **feature freeze** for polish on 11/15).

### M4 go-ahead decisions (2026-11-04)

| # | Decision |
|---|----------|
| 1 | **`TutorialManager` is P0** — **22 steps (0–21)** per [`in_app_tutorial.md`](in_app_tutorial.md): ready pose, grab demos, typing **`t`/`th`/`the`/`fox`**, rotation poses, Back-Word, Word Mode **`the`/`tantalize`**, finalization, wrap-up. **Device QA** is the remaining gate (not re-building the page count). Timed read-ahead pages (e.g. step 9 intro, step 13, step 21) stay **by design**. |
| 2 | **Meta Start video** — **deferred to M9** (was listed under M4 scope); see Milestone 9 **product demo video** tasks. |
| 3 | **Exit path** — **22-step** device smoke → UX polish → **full Quest smoke** → ship **`0.4.0`**. Primary triggers = **grab/rotation/output** per [`in_app_tutorial.md`](in_app_tutorial.md) (not pop-gun pages). |
| 4 | **Skip** — **skip only** (no restart): **stop pending tutorial coroutines**, **dismiss overlay**, fire same completion path as finish so **typing / post-tutorial menu** can proceed. |
| 5 | **Don’t show again** — **`PlayerPrefs`** (or equivalent) OK for `0.4.0`; may revisit persistence later. |
| 6 | **Speed test** — **hide or disable** middle menu option for M4 (implementation was never finished; see below). |
| 7 | **Tutorial demo hands** — **`TutorialHand_Left` / `TutorialHand_Right`** + open/closed pose prefabs under **`TutorialGroup`**; steps **0–2** show animated hints + checkmarks; **3+** fade hands/chrome. Visibility tied to **`_motionRoot`** — see **initial depth snap** (decision 8). |
| 8 | **Output UI distance (M3)** — **`ZoneTextingDemoCanvas.EnsureInitialWorldDepth`** / **`SnapToCameraDepthNow`** world-snaps **`_motionRoot`** when head is ready (same formula as look-away reposition). Follow lerp still runs after snap; tune only if tutorial still reads too close/far in QA. |

### Tutorial implementation inventory (code — 2026-11-07)

| # | Step (index) | Advance / validation (summary) | Code |
|---|--------------|--------------------------------|------|
| 1 | 0 — Ready | Palms facing **1 s** | [x] |
| 2 | 1 — Left grab | Live **Insert** + demo hand + left checkmark | [x] |
| 3 | 2 — Right grab | Right **Insert** + checkmark; summon widget + **SKIP** | [x] |
| 4 | 3 — Type `t` | Output **`t`** | [x] |
| 5 | 4 — Supinate | **`CubeRotationState.supinate`** | [x] |
| 6 | 5 — Type `h` → **`th`** | Output match + revert | [x] |
| 7 | 6 — Pronate | **`pronate`** | [x] |
| 8 | 7 — Type `e` → **`the`** | Output match + revert | [x] |
| 9 | 8 — FOX intro | Scripted **`the`→`fo`** + **7 s** read-ahead | [x] |
| 10 | 9 — Palm forward | **`forward`** | [x] |
| 11 | 10 — Type `x` → **`fox`** | Skip **10–11** if **`fox`** early | [x] |
| 12 | 11 — Back-Word | Output clears **`fox`** | [x] |
| 13 | 12 — WM intro | **7 s** auto-advance | [x] |
| 14 | 13–15 — WM **`the`** | Dual hold **T+H**, release autofill | [x] |
| 15 | 16–18 — WM **`tantalize`** | Hold/drag **N** / **T**, release rules | [x] |
| 16 | 19–20 — Finalization | Open left; conjugated **`tantalize`** commit | [x] |
| 17 | 21 — Wrap-up | **7 s** → **`OnTutorialCompleted`** → post-menu | [x] |
| — | **SKIP** (step 3+) | **`JumpToWrapUpFromSkip`** → step **21** (session only) | [x] |
| — | **Don’t show again** | **`PlayerPrefs`** via **`EndTutorialFromSkip(dontShowAgain: true)`** (optional scene hook; not on default SKIP UI) | [x] |

Authoritative step copy and edge cases: master table in [`in_app_tutorial.md`](in_app_tutorial.md).

### Definition of done

- [x] **Tutorial — demo hands & checkmarks** — **`TutorialHand_*`** prefabs; procedural open/closed poses; **`TutorialCheckMarkHandler`** stroke; fade at step **3+**. Residual polish = device legibility only.
- [x] **Tutorial — output canvas initial depth** — **`ZoneTextingDemoCanvas`**: one-time **`EnsureInitialWorldDepth`** when head tracking is ready (fixes ~3–5 m cold start from M3). Optional: freeze follow during tutorial if QA still reports snap jitter.
- [x] **Tutorial — walkthrough smoke (device)** — Quest 2 pass **all 22 steps** **0→21** (or **SKIP→21**); ongoing regressions in local [`bugs/QA/`](../bugs/QA/).
- [x] **Tutorial — skip** — Runtime **SKIP** grab zone + **`JumpToWrapUpFromSkip`**; coroutine cancel; **`OnTutorialCompleted`** path (see [`in_app_tutorial.md`](in_app_tutorial.md)).
- [x] **Tutorial — don’t show again (code)** — **`PlayerPrefs`** suppresses re-run on launch when opted in; default shipped UI is **skip-only**.
- [x] **Tutorial — state machine (core)** — 22-step **`EnterStep`** flow, output flash/revert, FOX/tantalize blocks, step **19/20/21** handoff guards. Continue filing regressions in [`bugs/`](../bugs/).
- [x] **Tutorial — UX pass** — copy/pacing/legibility on device after full smoke; audio levels as needed.
- [x] **Tutorial — triggers (shipped)** — **Grab**, rotation classifier, output gating, WM/finalization validators, Back-Word; pop-gun **not** the primary advance path. **`OpenXRHandInput`** tutorial pop-gun code remains for legacy/unit paths only.
- [x] **Speed test — hide for M4** — remove or disable **`HighlightableZoneController`** menu index **1** (`OnActivateSpeedTest`); no live subscribers today (see **Speed test inventory** below).
- [x] **Full build smoke** — after tutorial fixes: dual-volume typing, word mode, hotkeys, output receivers, load **`main_01_twozone`** on greenfield host; no P0 regressions vs M3 **`0.3.0`** baseline.
- [x] **Build label** — **`0.4.0`** UPM + repo-root **`Releases/tutorial_demo.apk`** (refresh APK on host after `tools/build_quest.ps1`); **`Releases/README.md`** + GitHub Release **`v0.4.0`**.
- [x] **Known issues** — one-page list (lighting, dictionary, PC keyboard / passthrough out of scope, tutorial edge cases deferred, etc.).

### Skeletal workstreams (priority order)

1. ~~**M4 tutorial + Meta Start delivery**~~ — **exited `0.4.0` (2026-11-07)**.
2. **M5 caret/cursor** — see Milestone 5 below (active).
3. **M6 practice tutorials** — see Milestone 6 below.
4. **M7 long-word drill-down** — see Milestone 7 below.
5. **M8 PC streaming** — see Milestone 8 below.
6. **M9 Setup Wizard** — see Milestone 9 below.

**Exit criterion (met):** First-time user can **complete or skip** the in-app tutorial on Quest 2, then use dual-volume typing in **`main_01_twozone`**; speed-test menu hidden; **`0.4.0`** published.

### Tutorial smoke checklist (device — fill in during M4)

**Use the master step table in [`in_app_tutorial.md`](in_app_tutorial.md)** (22 indices **0–21**). Below is a **sign-off grid**; mark **Pass** per build in [`bugs/QA/`](../bugs/QA/).

| Phase | Steps (index) | Pass |
|-------|----------------|------|
| Launch | Overlay + step **0** copy; demo hands visible; canvas at expected depth | |
| Grab hints | **1–2** grabs + checkmarks; widget + output live step **3**; **SKIP** appears | |
| Typing + poses | **3–8** (`t`, rotations, `th`, `the`) + output revert flashes | |
| FOX block | **9–11** (timed **9**, forward **10**, `x` / skip-ahead to **12**) | |
| Back-Word | **12** clears **`fox`** | |
| Word Mode `the` | **13–15** | |
| Word Mode `tantalize` | **16–18** hold/drag; early-release resets | |
| Finalization | **19–20**; conjugated commit; no stuck **19→20→21** | |
| Wrap-up | **21** timer → freestyle; floater menu; **`tutorialCompleted`** | |
| Skip | From step **3+**: **SKIP** → **21** → same dismiss path as finish | |
| Regression | Post-tutorial dual-volume typing + word mode | |
| Re-launch | Optional: **`dontShowAgain`** / **`PlayerPrefs`** if scene hook authored | |

### Output UI motion (M3 note — tutorial hands)

**Components:** **`TextOutputCanvas`** root → **`ZoneTextingDemoCanvas`** (`Runtime/Scripts/Zones/ZoneTextingDemoCanvas.cs`); **`_motionRoot`** → **`TutorialGroup`** / **`TutorialManager`** / **`TutorialHand_*`** nested prefabs.

**M3 editor change:** **`main_01_twozone`** prefab instance **`[EXAMPLE_OUTPUT_UI]`** overrides **`m_LocalPosition.z`** to **~13.56** (intent: ~**12 m** from rig at start).

**Runtime behavior (still active):** **`ZoneTextingDemoCanvas`** only **lerps to the true 12 m world target** while **`_isMoving`** — set when **`_lookConfidence < 0`** (user **not** looking at the UI). If the user **faces the tutorial at launch**, **`_isMoving` stays false** and the canvas **never** gets the **`head + horizontalForward × 12`** snap on that frame.

**Observed on Quest (build 005):** **Start distance ~3–5 m**, not 12 m. **Turn ~90°** (look away → **`_isMoving`**) → canvas **repositions to ~12 m**; turn back → **another ~12 m** reset, **noticeably farther** than the initial pose. So **editor `m_LocalPosition.z ≈ 13.56`** on the world-space **`RectTransform`** does **not** match the script’s **12 m world** formula (scale / rect / anchor vs **`transform.position`** lerp).

**Likely link to “missing” demo hands:** Tutorial + **`TutorialHand_*`** ride **`_motionRoot`**; wrong **startup** distance/scale vs post-reposition **12 m** can hide skinned hint meshes until after a gaze-triggered reset.

**M4 fix (code):** [x] **`EnsureInitialWorldDepth`** / **`SnapMotionRootToCameraDepth`** on head-ready (same world formula as look-away reposition). Optional follow-up: **freeze follow during `TutorialManager`** if QA still reports motion distraction.

### Speed test inventory (plugin — M4: hide menu item)

- **`SpeedTestManager`** (`Runtime/Scripts/SpeedTests/`) — WPM timed test UI: scrollable prompt text, `Compare()` vs `InputField`, **`RunTest()` / `StopTest()`**; **`Awake` does not auto-start** (init coroutines commented out).
- **`HighlightableZoneController`** — post-tutorial floater menu: index **0** typing tutorial, **1** **`OnActivateSpeedTest`**, **2** freestyle. **`OnActivateSpeedTest` has no active subscribers** (only commented hook in deprecated **`CubeController`**).
- **`TextOutputCanvas.prefab`** — **`SpeedTestPanel`** / **`SpeedTestDisplay`** UI exists but is not wired into a complete M4 flow.
- **M4 intent:** **Hide/disable menu option 1** so judges only see working paths.

</details>

---

<details>
<summary><b>Milestone 5 — Caret & cursor control (word-processing input)</b></summary>

**Target version:** `0.5.0`  
**Goal:** Ship **2D caret** placement, movement, and text selection so Lexting is a **word-processing** input path—not append-only typing. Unblocks hotkeys (COPY, CUT, SELECT ALL, etc.) that the root README marks **pending in beta** until caret control exists. Product spec lives in README **2D Cursor/Caret Control** and **Caret Control Gesture (TBD)** ([`README.md`](../README.md#control-basics)); this milestone implements that spec in code, with a phased exit so Quest typing QA is not blocked on every advanced gesture on day one.

**Horizontal mapping (README):** configurable hand travel spans the **width of the focused `InputField` receiver**, not a character count—default ~8″ for full-line caret sweep, ~5″ for pronated word-jump drag. Caret index at each X uses Unity text layout (`TextGenerator` / `UICharInfo.cursorPos`, line breaks)—same family as existing line up/down helpers on **`ZoneFieldOutputReceiver`**.

**Accessibility (README):** every caret gesture is **single-hand** (left or right); no required dual-hand chords for movement, selection, or word jump.

**Prerequisite:** Milestone 4 exit (**`0.4.0`**) — dual-volume word mode + finalization stable on Quest 2.

**Locked product/engineering decisions (2026-12-14):** Full README gestures for **`0.5.0`** exit; Quest **`InputField`** primary; no caret mode toggle (gestures anytime except during word-mode/finalization grabs); hotkey **`u`/`p`/`q`** deprecated; **`CubeRotationState.forward`** = README overflow; transient SHIFT/CTRL badges via **`ToggleKeyHandler.SetCaretGestureOverlay`**; append caret = end of active token span; bilateral middle-tip char delete.

**Code anchors (stubs today):**

| Area | Location |
|------|-----------|
| Caret / selection API surface | **`LextingOutputManager`** — `MoveCursor`, `DragCursor`, `DragWordHighlight`, `_caretPositionCache`; events **`OnCursorMove`**, **`OnCursorShiftMove`**, **`OnCursorShiftWordMove`** |
| Hotkey matrix hooks | **`LextingHotkeyManager`** — caret hotkey path; **`LaunchMouse`** stub (legacy 3-zone PC pointer—reconcile with caret drag or defer) |
| Integrator callbacks (docs) | README SDK example — `cursorMoveCallback`, `cursorShiftMoveCallback`, `cursorShiftWordMoveCallback` (overflow / **Shift+Ctrl** word-highlight drag) |
| Modifier feedback (gestures) | **SHIFT** / **CTRL** badges above UI — show for duration of matching secondary-pinch-hold drag, hide on release (README); wire to existing pose detection (**supinate** / **pronate** / **overflow** palm-forward) |
| Receiver layout / hit tests | **`ZoneFieldOutputReceiver`** — `cachedTextGenerator`, line/char geometry (caret X from field width) |

### Product behavior (README → engineering)

**Phase A — Core caret (required for `0.5.0` exit):**

- [x] **Caret index** tracked consistently in **`LextingOutputManager`** and subscribed **`InputField`** receivers (no spurious jump-to-end on refresh—see existing `_caretPositionCache` intent).
- [x] **Arrow-key semantics** on device + Windows keystroke path: left/right one character; up/down one line (multiline **`InputField`** / streamed host). *(Quest: **`ApplyCaretArrowStep`** + gesture tap/drag; Windows host: COPY/CUT/PASTE/SELECT ALL via **`windowsKeySim`**; streamed arrow keystrokes still thin.)*
- [ ] **Caret control mode** via hotkey matrix (README: Caret accessed via Hotkey) with visible mode indicator; exit without breaking word-mode assembly. *(**N/A for `0.5.0` exit** — 2026-12-14 lock: no mode toggle; secondary-pinch gestures anytime.)*
- [x] **Selection range** (start/end) for COPY/CUT/PASTE; wire existing **`Copy()` / `Cut()`** on Windows path; Unity receiver path updates highlighted substring.
- [x] **`SelectAll`** wired end-to-end on hotkey **`d`** matrix slot (already routed in **`LextingHotkeyManager`**).
- [x] **Word mode + caret:** when caret is mid-word, entering word mode moves caret to **end of word** for insert-after; when a range is selected, word mode **deletes selection** and prefixes a space before the new word **only if one is not already there** (README). *(Shipped: mid-buffer **word-mode gap** + slot replace—supersedes README “jump to end of word” copy; selection delete + gap open in **`OnWordAssemblyBegan`**.)*
- [x] **Back-Word at caret (README):** delete the word the caret marks (including trailing space when applicable); when caret sits **before the first letter** of a word, back-word targets the **prior word + space**, not the word ahead; target advances once the caret moves one character into the new word.

**Phase B — Gestures (target same milestone; may trail Phase A in device QA):**

All gestures below work on **either hand** alone. Wrist pose + cube-side context come from the same volumes used for typing (see README **Caret Control Gesture**).

- [x] **Secondary-pinch-hold + drag (entry):** instant caret control without hotkey menu (README).
- [x] **Secondary-pinch tap (quick release) — one arrow step:** direction from **that hand’s** wrist pose + **cursor side** in its cube UI—relaxed + cursor on left half → Left; relaxed + right half → Right; pronated → Down; supinated → Up (README).
- [x] **Secondary-pinch-hold + drag, relaxed:** ΔX on the active line (receiver-width mapping, default ~8″ span); ΔY jumps line-by-line on a **small fixed Y interval** (README).
- [x] **Secondary-pinch-hold + drag, supinated:** **Shift+arrow** selection—horizontal drag extends selection to caret start; vertical drag selects through lines above/below between caret current and anchor; **SHIFT badge** visible above UI for drag duration, hidden on release (README).
- [x] **Secondary-pinch-hold + drag, pronated:** **Ctrl+arrow word jump**—default **5″** ΔX mapped to receiver viewport width, stepping caret to progressive word starts; **CTRL badge** visible for drag duration, hidden on release (README).
- [x] **Secondary-pinch-hold + drag, overflow orientation (palm forward):** **Shift+Ctrl+arrow**—word-by-word caret jump with highlight from anchor to current (X and Y, same interval semantics as other drags); **SHIFT + CTRL badges** both visible for drag duration, hidden on release (README); route through **`OnCursorShiftWordMove`** / equivalent selection APIs.
- [x] **Single-character delete:** **middle-finger-tip to middle-finger-tip** touch (README); distinct from back-word.
- [x] **Back-Word gesture** semantics at caret documented above; integrate with existing back-word path when caret mode is active.

**Explicitly out of Phase A scope:** `LaunchMacros` emoji menu (remains stub); PC streaming (M8).

### Definition of done

- [ ] Quest 2 smoke: type sentence → enter **caret mode** → move/select/edit using **one hand only** (relaxed move, supinated shift-select + **SHIFT badge**, pronated word-jump + **CTRL badge**, overflow **Shift+Ctrl** highlight + both badges per README) → **COPY**/**CUT**/**PASTE** (or Windows host equivalent) → resume word mode without corrupting output buffer.
- [x] **`OnCursorMove` / `OnCursorShiftMove` / `OnCursorShiftWordMove`** fire with documented payloads for integrators.
- [ ] README **pending in beta** hotkey note narrowed: list which hotkeys ship in **`0.5.0`** vs still deferred.
- [x] Short **`docs/caret_control.md`** (or expanded README subsection pointer): mode entry, **single-hand** gesture table (relaxed / supinate / pronate / **overflow** × drag/tap), **SHIFT/CTRL badge** rules, cube-side arrow mapping, **width-based X mapping** (8″ vs 5″ spans), integrator callbacks.
- [x] **`package.json`** → **`0.5.0`** when exit criterion met. *(Shipped on **`v0.5.0`**, Quest build **163**.)*

### Skeletal workstreams

1. **Caret state model** — single source of truth for index + selection + sync to all receivers / `windowsKeySim`; horizontal gestures normalize to **receiver width**, then resolve index from layout (not chars-per-inch).
2. **Hotkey matrix** — caret mode toggle; arrow/shift/word-jump actions; ungate COPY/CUT/PASTE/SELECT ALL.
3. **Gesture layer** — secondary-pinch + middle-finger-tip chords on **`OpenXRHandInput`** (or shared gesture bus); map wrist pose (**relaxed / supinate / pronate / overflow palm-forward**) + **per-hand cube cursor side** to arrow / Shift / Ctrl / **Shift+Ctrl** semantics; **modifier badges** tied to active drag pose; **no dual-hand caret chords**; avoid fighting word-assembly grabs.
4. **Word-mode handoff** — predicates shared with **`CubeWordAssemblyController`** / finalizer (selection delete, caret-at-word-end).
5. **Device QA** — checklist derived from README gesture section; regression on M4 tutorial path after caret ships.

**Exit criterion:** README’s caret story is **implemented for core editing** (Phase A + enough Phase B to select/copy/edit a typed paragraph on Quest or streamed PC); hotkeys are no longer blanket-**pending** solely due to missing caret.

</details>

---

<details>
<summary><b>Milestone 6 — Practice tutorials</b></summary>

**Target version:** `0.6.0`  
**Goal:** After the intro tutorial ends, offer three timed drills in the slot where **SKIP** was: alphabet, word mode, and a full sentence. Product copy for readers lives in the root README under [Tutorials](../README.md#tutorials). The learning-curve page only summarizes that row.

**Prerequisite:** Intro tutorial dismiss (complete or **SKIP** → wrap-up). **SKIP** hides first. **2 seconds** later the practice row appears.

### Shared chrome

Buttons use the same center-key style as **SKIP** (clone, hover, grab bump). The row is centered on the position **SKIP** occupied.

| Moment | Buttons, left to right |
|--------|------------------------|
| Practice menu | **Alphabet Practice**, **Word Practice**, **Sentence Practice** |
| A drill is running | one **BACK** button |
| A drill is finished | **BACK** (left), **TRY AGAIN** (right) |
| Word Practice chosen, before a mode starts | **BACK**, **EASY**, **HARD**, **RANDOM** |

Keys keep **SKIP**’s geometry. The three practice names print as the drill word, then **Practice**, on two lines. A best time sits under that. Font size may shrink if the words are too big. The mesh size does not change.

The row stays up during freestyle. After the intro has been finished or skipped once, later launches show it again even when the intro itself is skipped.

**BACK** from Alphabet Practice, Sentence Practice, or the word-mode row returns to the three practice buttons. **BACK** from Easy, Hard, or Random returns to the word-mode row (**BACK**, **EASY**, **HARD**, **RANDOM**). **TRY AGAIN** restarts that same drill (the same word mode, when the drill was Easy, Hard, or Random).

### First task — practice button menu

Build only the button tree and its transitions. Do not start alphabet prompts, word lessons, the sentence lesson, the gaze gate, the timer, or best-time storage until every transition below is wired and can be grabbed on device.

Each grab, and the delayed show after the intro, raises one event. The menu listens to those events and swaps the visible group. Drill code will subscribe to the same events later. `OnDrillFinished` is raised by the drill when that work exists; until then a debug call may raise it so **BACK** / **TRY AGAIN** can be tested with no lesson running.

| From | Trigger | Buttons shown | Event |
|------|---------|---------------|--------|
| Intro dismissed (**SKIP** already hidden) | **2 s** later | **Alphabet Practice**, **Word Practice**, **Sentence Practice** | `OnPracticeMenuShown` |
| Practice menu | grab **Alphabet Practice** | **BACK** | `OnAlphabetPracticeOpened` |
| Practice menu | grab **Word Practice** | **BACK**, **EASY**, **HARD**, **RANDOM** | `OnWordPracticeOpened` |
| Word mode row | grab **BACK** | practice menu | `OnPracticeBack` |
| Practice menu | grab **Sentence Practice** | **BACK** | `OnSentencePracticeOpened` |
| Word mode row | grab **EASY** | **BACK** | `OnWordEasyOpened` |
| Word mode row | grab **HARD** | **BACK** | `OnWordHardOpened` |
| Word mode row | grab **RANDOM** | **BACK** | `OnWordRandomOpened` |
| Alphabet or Sentence drill | grab **BACK** | practice menu | `OnPracticeBack` |
| Easy, Hard, or Random drill | grab **BACK** | word mode row | `OnPracticeBack`, then `OnWordPracticeOpened` |
| Running drill | `OnDrillFinished` (drill, or a debug raise) | **BACK**, **TRY AGAIN** | menu handles `OnDrillFinished` |
| Finished row | grab **TRY AGAIN** | **BACK** | `OnTryAgain` for the drill that just finished |
| Alphabet or Sentence finished row | grab **BACK** | practice menu | `OnPracticeBack` |
| Easy, Hard, or Random finished row | grab **BACK** | word mode row | `OnPracticeBack`, then `OnWordPracticeOpened` |

- [x] **Menu tree.** All rows in the table swap the **SKIP**-style buttons and raise the named event.

**Timer:** aligned just above the top-right of the output canvas. It stays at **`0:00`** through the best-time precursor and the first prompt, then starts on the first grab so the user can begin the time trial. From **10:00** onward it shows two-digit minutes (**`XX:XX`**). It stops when the drill is finished. The stopped time is the completion time.

**Best time:** store the fastest completion in **PlayerPrefs**. Show it under the button label, inside the button, as zero-padded **`XX:XX`**, only after that drill has been completed at least once.

| Button | Best time |
|--------|-----------|
| Alphabet Practice | alphabet drill |
| Word Practice → **EASY** | easy sentence |
| Word Practice → **HARD** | hard sentence |
| Word Practice → **RANDOM** | none (a new word every run) |
| Sentence Practice | sentence drill |

**Retry precursor:** if a best time exists, the first message is **“Your previous best time was XX:XX. See if you can beat it!”** for **3 seconds**, then the drill’s real first message. Random has no precursor.

### Alphabet Practice

Grabbing **Alphabet Practice** replaces the row with **BACK** and runs one letter prompt at a time, both hands, **a** through **z**:

1. “Type the letter 'a' with the left hand.”
2. “Good, now type 'a' with the right hand.”
3. “Good, now type 'b' with the left.”
4. Continue the same “Good, now type …” pattern through **z** with the right hand.

Accepted letters stay in the output, both hands included, so the field grows **a**, **aa**, **aab**, **aabb**, and so on through **z** twice. A rejected gaze attempt adds nothing.

**Gaze gate, from the first `b` prompt onward.** The user may look down before typing. The letter commits only while the look ray hits the output field. If gaze misses that field at the typing grab:

- Do not commit the letter.
- Turn the cube UI preview red and show **“Try without looking down”**. The output-canvas prompt stays on the current letter.
- Play an error sound.
- Stay on the same prompt.

A small serialized slack past the field edge is tunable on device. The three practice names stay at the key’s original font size; a best time adds a third line by growing the label canvas vertically.

**Finish** (both hands have typed **z**): “Great job! You finished the whole alphabet in XX:XX. Would you like to try again?” Replace **BACK** with **BACK** and **TRY AGAIN**. Save the time if it is the fastest.

### Word Practice

Grabbing **Word Practice** replaces the three practice buttons with **BACK**, **EASY**, **HARD**, and **RANDOM**. **EASY** and **HARD** show their best time under the label. **RANDOM** does not. **BACK** on this row returns to the practice menu without starting a mode.

Easy and Hard use one **BACK** button, the shared timer, red mistake feedback like the intro tutorial, and **BACK** / **TRY AGAIN** at the end. Random uses one **BACK** button and the same mistake feedback, with no timer. **BACK** from a mode, running or finished, returns to **BACK** / **EASY** / **HARD** / **RANDOM**. Every prompted word must be entered correctly **10 times** before the next word. Those ten commits are appended, so the field grows across the reps. The field clears when the lesson advances to the next word.

**Easy.** The sentence is **“the quick brown fox jumped over the lazy dog”**, one word at a time. Each prompt is **Type the word 'the' using word mode (grab w/ both hands together). Type 'the' 10 times to continue.**, with the current word in the quotes.

**Hard.** Same drill shape for **“The incredible feeling of entering ridiculously long words is exhilarating!”** Each prompt uses the Easy form, with the current word in the quotes. The first word is **the**, so **CAPS_1ST** is not required. The last word is **exhilarating**, with no punctuation. Most of the later words need finalization (word choice or conjugation).

**Random.** Pick one word at random from the longer-words dictionary and require **10** correct entries. Each prompt uses the Easy form, with that word in the quotes. After those 10 entries, clear the field and serve another random word. Keep going until **BACK**. No timer, no best time, no precursor, and no **TRY AGAIN** finish.

### Sentence Practice

One pass, same timer / **BACK** / best-time / **TRY AGAIN** rules as the alphabet drill. The target sentence is **“The quick brown fox jumped over the lazy dog.”**

Messages guide the user to:

- Use **CAPS_1ST** so the sentence begins with **“The ”**.
- Type the rest of the sentence in word mode.
- End with a period after **dog**. The **dog.** prompt stays on the word instruction until **dog** is grabbed and Finalization Mode opens. If **g** is in the right hand, a second message says **g** and **.** share a slot, so the right hand leaves that slot and re-enters it to select the period.

### Definition of done

- [x] **Button menu first.** The [practice button menu](#first-task--practice-button-menu) transitions are all live, each raises its event, and no drill content is started before that task is done.
- [x] **SKIP** hides on intro dismiss; **2 s** later the three practice buttons occupy that center.
- [x] Alphabet drill: **a–z**, both hands, in order; gaze gate from **b** onward; red preview **“Try without looking down”** plus an error sound; no letter commit while gaze is off the output.
- [x] Shared timer, stop on finish, **PlayerPrefs** fastest time, under-label **`XX:XX`**, 3-second precursor on later attempts. When a best exists, a static **Best: XX:XX** label sits above the timer on the same right edge.
- [x] Word Practice mode row (**BACK** / **EASY** / **HARD** / **RANDOM**); 10 appended entries per word; easy sentence; hard sentence **“the incredible feeling of entering ridiculously long words is exhilarating”**; random word from the longer-words dictionary with no stored time, timer, or **TRY AGAIN**.
- [x] Sentence drill: **CAPS_1ST** for **The**, period via leave-and-re-enter on the **g** / **.** slot.
- [x] **BACK** from Alphabet, Sentence, or the word-mode row restores the three practice buttons. **BACK** from Easy, Hard, or Random restores the word-mode row. **TRY AGAIN** restarts the drill just finished.
- [x] **`package.json`** → **`0.6.0`** when the exit criterion is met.

**Exit criterion:** On Quest, finishing or skipping the intro tutorial reveals the three practice buttons, and each drill can be completed, timed, exited with **BACK**, and replayed with **TRY AGAIN**, with best times shown only where this section says they persist.

</details>

---

<details>
<summary><b>Milestone 7 — Long-word drill-down</b></summary>

**Target version:** `0.7.0`  
**Goal:** Every longer-dictionary headword can be reached in word mode. Nine four-letter roots still have more than eight headwords, so the eight-node finalizer cannot show them all.

**Roots (headword counts after the conjugation-duplicate pass):** **inte** 23, **comp** 25, **cons** 20, **cont** 17, **tran** 13, **comm** 11, **disc** 10, **port** 10, **reco** 9. The lists live in the README **Long-Word Drill-Down** section. `transmission` is a noun on **transmit**, not its own headword.

**Drill-down:** After four letters, a root with more than eight headwords groups by the fifth letter.

- One headword for that fifth letter shows the full word.
- More than one shows the five letters plus **`...`**.
- The left hand hovers the node. Interim output shows the node text, including **`...`**. Release on a stem commits the first headword in that group.
- A grab-release of the hand that is still open drills into the left-hand hover. That hand may be the left or the right. The release does not also cycle, and it leaves the hand open for a later cycle tap.
- A page with more than eight choices shows seven nodes and a final **`...`** node for the rest. **`port`** has nine fifth-letter choices. **`trans`** has 12 headwords and does not take a sixth letter; drilling **trans...** pages those headwords.

**inte / intx:** **`inte`** does not take a sixth letter. Its first page is **integer**, **integration**, **intel**, **intend**, **intense**, and **inter...**. Drilling **inter...** shows **interact**, **interest**, **interim**, **interior**, **intermediate**, **interpret**, and **interracial**. **`intx`** holds the other **inter** headwords: **interface**, **interfere**, **intern...**, **intersect**, **interstate**, **interval**, **intervene**, and **interview**. Drilling **intern...** shows **intern**, **internal**, **international**, and **internet**. **`intx`** uses normal punctuation, not macro **+** / **-**. **`trans`** is 12 headwords after **transmission** was folded into **transmit**, so it is not called out as a sixth-letter case. **`port`** is nine choices when the bare word **port** sits beside eight different fifth letters; typing the fifth letter leaves at most two.

### Definition of done

- [x] Finalization groups each of the nine roots by the next letter instead of showing only the first eight headwords. **`inte`** uses the custom **inter...** page in the next items.
- [x] A fifth letter with one headword shows that word. A fifth letter with several shows the five-letter stem plus **`...`**.
- [x] A grab-release of the open hand drills into the stem under the left-hand hover and does not also cycle. The hand is open again when the drill ends.
- [x] **`inte`** shows **inter...** for the inter words that stay on that path. **`intx`** shows the rest, with **intern...** and normal punctuation. **`trans`** does not take a sixth letter.
- [x] Every headword under the nine roots can be typed on Quest.
- [x] README **Long-Word Drill-Down** matches the shipped grouping.
- [x] **`package.json`** → **`0.7.0`** when the exit criterion is met.

**Exit criterion:** On Quest, each of the nine roots can reach every headword listed for it. **`inter`** headwords are reachable from **`inte`** or **`intx`**.

</details>

---

<details>
<summary><b>Milestone 8 — PC streaming</b></summary>

**Target version:** `0.8.0`  
**Goal:** Text typed in the Quest app is assembled on the headset and delivered to a paired Windows PC, where a lightweight background process types those characters as keyboard input.

**Prerequisite:** Milestone 7 (`0.7.0`) Quest typing, including long-word drill-down, stays the local path. Streaming is a serialized scene flag, off by default. With the flag off, the public tutorial APK types locally and keeps the in-headset output canvas.

### Current state

`LextingStream_Quest.unity` connects to `LextingStreamServer` on TCP/UDP port `12525` and sends index-tip positions, gesture states, and rotation states. Those packets are unencrypted and unauthenticated. `LextingStreamServer` relays hand packets from client 1 to client 2. Windows typing in the old prototype ran inside a Unity player: `LextingOutputManager` called `windowsKeySim` when `isSendingKeysToWindows` was on, after that player had assembled the text. The `[PC]` half of `LextingStream_Quest.unity` is inactive, and the gesture-receive calls that would drive typing are commented out. The `0.7.0` APK leaves this connection closed. MLAPI send sites in `LextingOutputManager` and `CubeWordAssemblyController` are commented out.

`LextingStreamServer`, the deprecated UDP client under `Streaming/deprecated/`, and the MLAPI scripts stay as reference. The `0.8.0` path is a new protocol, a Quest text-entry sender, and `LextingBackgroundService`.

### Product shape

| Piece | Behavior |
|-------|----------|
| **Quest APK** | Streaming is a serialized scene flag. With the flag off, typing stays local and the output canvas stays visible. With the flag on, the build is passthrough: the widget and hand cursors stay, the output canvas is hidden, and text-entry events go to the paired PC as soon as each letter, word, or punctuation mark lands. Backspace, Enter, caret movement, selection, copy, cut, paste, undo, and redo go with them when the current gestures produce those actions. |
| **`LextingBackgroundService`** | New C# program on current .NET. It runs in the logged-in Windows user session as a tray process the user starts when needed, so `SendInput` reaches the user's desktop. It receives UDP packets from the paired headset and immediately types the contained characters. Stop and unpair live on the tray. |
| **Pairing** | First pairing uses a one-time headset screen. The PC shows a short-lived code and a QR code. The headset discovers the service on the LAN, with manual IP as a fallback. After pairing, a streaming build has no ongoing Quest controls. Each side stores the other's identity and ignores unpaired senders. |
| **Off switch** | The scene flag turns streaming off for a build. The PC tray can stop typing and unpair. The public `tutorial_demo.apk` ships with the flag off. |

### Security

The old packets can be read by anyone who can see the LAN traffic, and port `12525` accepts a client with no pairing check. The new path treats keystroke data as secret.

- **Pair before any text is sent.** The pairing code is short-lived and separate from the session key.
- **Handshake.** Use ephemeral ECDH, or DTLS / TLS 1.3 if that transport is chosen. Each pairing gets fresh session keys. Forward secrecy keeps earlier sessions encrypted if a stored identity later leaks.
- **Authenticated encryption.** Every text packet uses AES-GCM or ChaCha20-Poly1305, a fresh nonce, and a sequence number. The receiver drops packets with a bad tag, a repeated nonce, or a stale sequence number.
- **Identity on every packet.** The PC types only for the paired headset. The headset sends only to the paired PC.
- **Stored secrets.** The PC identity is protected with Windows DPAPI for the user account. The headset identity stays in the app's private storage.
- **Least data.** Packets carry committed text-entry events: characters, and the editing keys the product chooses to support (backspace, enter, and the caret keys if those are in scope). Dictionary contents, hand poses, and the interim preview stay on the headset unless a later decision adds a specific event.
- **Receiver hygiene.** Listen on the configured LAN endpoint. Rate-limit. Drop malformed packets. Keep plaintext keystrokes out of logs.
- **Visible control.** The user can see that the typer is running and can stop it, including after pairing.
- **Wi-Fi encryption.** WPA2 or WPA3 stays recommended alongside packet encryption, because other devices on the LAN can still observe or inject traffic.
- **Endpoint risk.** A compromised PC or headset, or a shared screen, remains outside what packet encryption can cover.

### Tasks

- [ ] Specify the text-entry packet: event types, UTF-8 or UTF-16 payload, sequence number, and the editing keys included in `0.8.0`.
- [ ] Implement the Quest sender in the plugin. Hook it to committed output from `LextingOutputManager` (and word assembly where a commit produces the final string). Send text-entry events only.
- [ ] Add a serialized streaming flag, default off. When the flag is on, hide the output canvas and show a one-time pairing screen until the headset is paired.
- [ ] Create `LextingBackgroundService` as a new C# / .NET project. UDP receive, pairing, decrypt, then `SendInput` for each accepted text event. Run in the interactive user session.
- [ ] Implement pairing, ephemeral key exchange, authenticated encryption, replay rejection, and identity checks on both sides.
- [ ] Store the PC secret with DPAPI and the headset secret in private app storage. Provide unpair on both sides.
- [ ] Add the PC stop control and confirm the process types only while running and paired.
- [ ] Document install, pairing, firewall/port, start, stop, and unpair for `LextingBackgroundService`.
- [ ] Quest + Windows QA: pair, type letters, a finalized word, backspace, and a short sentence; confirm the focused Windows field receives the same text. Confirm an unpaired sender, a replayed packet, and a modified packet type nothing. Confirm local Quest typing still works with streaming off.
- [ ] Ship the new protocol, Quest sender, and `LextingBackgroundService`. Keep MLAPI, NGO, and `LextingStreamServer` off the shipping path. Remove or quarantine leftover send sites only after the new path passes QA.
- [ ] **`package.json`** → **`0.8.0`** when the exit criterion is met.

### Definition of done

- [ ] Quest assembles text locally and, when streaming is on, sends committed text-entry events on the new protocol.
- [ ] `LextingBackgroundService` receives those events over UDP and types them on Windows with `SendInput`, in the user session. The PC runs this background process in place of a Unity player.
- [ ] Pairing is required. Text packets are authenticated and encrypted. Replay, tampering, and unpaired senders type nothing.
- [ ] Streaming off leaves `0.7.0` Quest typing unchanged, including the in-headset output canvas.
- [ ] A streaming build hides the output canvas and types on the PC as each character lands, including the editing keys in scope.
- [ ] The user can stop the PC typer. Plaintext keystrokes stay out of logs.
- [ ] Install and pairing steps are documented.
- [ ] **`package.json`** → **`0.8.0`** when the exit criterion is met.

**Exit criterion:** On a paired Quest and Windows PC, typing on the headset enters the same characters into the focused Windows field through `LextingBackgroundService`. An unpaired, replayed, or altered packet types nothing. With streaming off, the Quest app still types locally and the PC receives nothing.

</details>

---

<details>
<summary><b>Milestone 9 — Lexting Setup Wizard (integrator DX)</b></summary>

**Target version:** `0.9.0`  
**Goal:** Third-party devs open **their** scene, run one **Lexting** menu command, and get a working Lexting stack without hand-wiring XR anchors or hunting prefabs. When automation cannot succeed, the tool reports **actionable validation errors and warnings** (Console + optional dialog / report window)—not silent failure.

**Parallel track (marketing):** **`3-minute Meta Start product demo video`** — **~2021** dual-volume / word-mode capture; **re-submit or lightly re-edit** for current Meta Start rules and refresh README / submission link when the final URL is set. **Not** a recording of the in-app **`TutorialManager`** slides (see [`in_app_tutorial.md`](in_app_tutorial.md) vs product demo).

**Suggested window:** **After Milestone 8**.

**Prerequisite:** Milestone 2 plugin layout (Runtime + **Editor** asmdef), Milestone 3 **`OpenXRHandInput`** + **`OPEN_XR`** reference scene. Milestone 8 PC streaming ships first on the calendar; the wizard uses the same plugin layout and OpenXR scene path.

**Input mode (M9):** Setup wizard **only offers `OPEN_XR`** for XR hand tracking (Meta Quest, Steam Frame, etc.—any OpenXR-conformant host). **`QUEST_*` modes removed from wizard UI** and **collapsed/removed from `InputMode` enum** in M9; until then M3/M4 use **`OPEN_XR`** in reference scene while obsolete **`QUEST_*`** values remain for serialized compatibility.

### Product shape

| Surface | Behavior |
|---------|----------|
| **Menu: Lexting → Setup Scene…** | Operates on the **active scene** (saved or dirty). Idempotent where possible: re-run updates wiring instead of duplicating `[INPUTS]` / duplicate rigs. |
| **Menu: Lexting → Validate Scene** *(optional split)* | Read-only pass; same rules as setup validation without mutating hierarchy. |
| **Auto setup (best effort)** | **Prerequisite:** integrator scene already has an **XR player rig** (OpenXR loader configured). Discover or create: **`[INPUTS]`** + **`LextingInputModuleManager`** with **`InputMode.OPEN_XR`** (including Meta/Oculus-branded XRRig prefabs—OpenXR session, not **`QUEST_*`**). Bind **head / left / right hand** from **`XROrigin`** / XRI (**error** if no rig). **Do not** parent the dual-volume widget into the saved scene—runtime bootstrap only. **No `QUEST_*` in wizard mode list (M9).** |
| **Manual integrator hooks (unchanged)** | **`ZoneFieldOutputReceiver`** / **`ZoneTextOutputReceiver`** on each output target—integrator **enables/disables the receiver component** (or GameObject) to choose which field or label is live; see **Widget & output lifecycle** below. No automatic **`InputField`** focus wiring ( **`Text`** has no focus callbacks). |

### Widget & output lifecycle (integrator UX — ship in M9)

**Problem (prototype today):** Reference scenes keep the dual-volume widget in-scene and “summon” via gesture (`ControllerActivated`); there is **no** hide-at-idle or **InputField**-driven show flow. **`LextingOutputManager`** **broadcasts** the same string to every enabled receiver—integrators need a documented, supported pattern for real apps.

**Widget bootstrap (serialized on `LextingInputModuleManager`, wizard sets default):**

| Option | Behavior |
|--------|----------|
| **At scene load** | Runtime bootstrap **`Instantiate`**s the package widget prefab(s) **disabled / hidden** (no typing interaction, cursors off) until the integrator or Lexting API shows it. |
| **On first output receiver `OnEnable`** | Defer **`Instantiate`** until the **first** **`ZoneFieldOutputReceiver`** or **`ZoneTextOutputReceiver`** enables—still starts **hidden/disabled** until show rules fire. |

Integrator picks one mode via **`LextingInputModuleManager`** (enum or bool pair—exact API TBD in **`setup_wizard.md`**). Wizard + reference sample should demonstrate **at scene load (hidden)** as the default for new projects.

**Show / hide / dismiss:** Replace reliance on index-finger summon alone for 3rd-party apps—expose a small runtime API (and/or events) to **show**, **hide**, and **dismiss** the widget, wired to **`ControllerActivated`**, calibration, and cursor/volume visibility. Reference demo may keep gesture summon; integrator docs treat **explicit show** as primary.

**Output targeting (manual per object — intentional):**

- **Do not** auto-enable/disable receivers from **`InputField`** select/deselect callbacks in the SDK—**`Text`** labels will not get parallel focus events.
- **Do** document that devs **toggle each receiver’s enabled state** (or GameObject active) when the user focuses a field—only **one** enabled **`InputField`** receiver at a time unless they intentionally mirror text to multiple targets.
- Optional **Getting Started** snippet: pseudo-code “on field A focused → enable receiver A, disable B/C” (maintainer updates README **in M9 only** when this ships—not during M2).

### Validation (errors vs warnings)

**Errors (setup aborts or incomplete — must fix):**

- No XR Management / OpenXR (or documented legacy path) configured for the active build target.
- No **`XROrigin`** / XR player rig / head transform in the scene (integrator must add their rig **before** running the wizard).
- Hand tracking required for chosen mode but subsystem / anchors missing after auto setup.
- Duplicate conflicting **`LextingInputModuleManager`** or broken references after partial run.
- Plugin assemblies or Resources prefabs missing (package not installed correctly).

**Warnings (scene may run; fix recommended):**

- Legacy **`QUEST_*`** mode still set on **`[INPUTS]`** (wizard should set **`OPEN_XR`**); embedded **`Assets/Oculus/`** Integration detected.
- **`InputField`** / UI text targets present without **`ZoneFieldOutputReceiver`**.
- Multiple XR rigs in scene; wizard bound the first match—user should confirm.
- Tutorial / demo-only objects in a production integrator scene.
- Scene not saved after mutation.

Validation output should name **GameObject paths**, **component types**, and **fix hints** (e.g. “Enable hand tracking in OpenXR settings”, “Add Package X”).

### Definition of done

- [ ] **Editor assembly** under **`Lexting_Unity_Plugin/Editor/`** (or equivalent) with **`LextingSetupWizard`** (name TBD) and menu items registered via **`MenuItem("Lexting/…")`**.
- [ ] **Setup Scene** command implements discovery + bind + runtime widget bootstrap wiring per ADR from Milestone 3; **no** requirement to open **`main_01_twozone`** for basic integration.
- [ ] **Validate Scene** (combined or separate) lists all errors/warnings; CI-friendly optional **exit code** or log format documented for future automation.
- [ ] **Unit / Edit Mode tests** where feasible (transform discovery, idempotent second run); manual QA checklist on blank XRI template + reference sample scene.
- [ ] **[`README.md`](../README.md) Getting Started** updated: primary path = install package → open your scene → **Lexting → Setup Scene** → add output receivers → build; **plus** widget bootstrap mode, **manual receiver enable/disable on focus**, and show/hide widget API (no **`InputField`** auto-focus magic in the SDK).
- [ ] **Decision log** entry + short **`docs/setup_wizard.md`** (integrator-facing): what the wizard does, what it cannot do, troubleshooting table.
- [ ] **`LextingInputModuleManager`** exposes **widget bootstrap timing** (scene load vs first receiver **`OnEnable`**) and default **hidden/disabled** instantiate; wizard persists choice on **`[INPUTS]`**.
- [ ] **Runtime widget bootstrap** creates widget **hidden/disabled** per manager setting; **show / hide / dismiss** API documented (replace gesture-only summon for integrators).
- [ ] **`setup_wizard.md` + Getting Started:** integrators **enable one `ZoneFieldOutputReceiver` / `ZoneTextOutputReceiver` at a time** via component **`enabled`** (or GameObject active)—manual focus routing; explain broadcast behavior when multiple receivers stay enabled.
- [ ] **3-minute product demo video (Meta Start)** — finalize **widget / core typing** submission clip (~2021 asset or re-edit); update root **README** “tutorial video” / Meta Start link when URL is known (**independent of Setup Wizard code**).
- [ ] **`package.json`** → **`0.9.0`** when the exit criterion is met.

### Skeletal workstreams

1. **Scene inventory & rules engine** — classify objects (XR rig, existing Lexting roots, UI fields); ordered mutation plan.
2. **Rig discovery & binding** — XRI / XROrigin heuristics on **integrator-owned** rig; populate **`LextingInputModuleManager`** slots for active mode; fail validation if ambiguous or missing.
3. **Runtime widget bootstrap** — **`Instantiate`** package prefab(s) (`TwoZoneCube`, output manager, hotkeys, etc.) **hidden/disabled** per **`LextingInputModuleManager`** (scene load vs first receiver **`OnEnable`**); head-relative spawn from existing controller offsets; **show/hide/dismiss** API; wizard ensures serialized hook on **`[INPUTS]`** is valid.
4. **Output & focus contract** — document **manual receiver toggle** per focused **`InputField`** / active **`Text`**; no SDK **`InputField`** focus auto-wiring (integrators control **`enabled`** per receiver; simultaneous multi-target output is intentional broadcast behavior if they enable multiple receivers).
5. **Validation UI** — Console + modal or **`EditorWindow`** report; copy-to-clipboard for support.
6. **Docs & README** — wizard-first narrative + widget lifecycle + receiver enable/disable pattern (**Getting Started** update **only when M9 ships**).
7. **Meta Start product demo video** — ~3 min **widget** demo (not in-app tutorial); submission metadata + README link.

### Stretch goal (same milestone, not required for `0.9.0` exit)

**OpenXR-direct poses — no rig Transform wiring on the integrator’s player controller.**

Assuming **OpenXR** as the runtime, it should be feasible for Lexting to **poll view (head) and hand (or controller) poses from the active OpenXR session**—via Unity’s OpenXR / **XR Hands** (and/or documented extensions)—and feed **`SpatialGestureInput`** without serializing **head / left hand / right hand** references into **`LextingInputModuleManager`** or requiring the wizard to discover anchors on the dev’s **XR Origin** hierarchy.

| If delivered | Integrator scene after wizard |
|--------------|-------------------------------|
| **Baseline M9** | **`[INPUTS]`** + manager with **Transform** refs into **their** rig (README path today). |
| **Stretch** | **`[INPUTS]`** + **`InputMode.OPEN_XR`** (and output receivers only); Lexting owns pose read each frame/tick from OpenXR—**no** Lexting components on the player rig beyond what their template already has for rendering/local XR. |

**Engineering notes (planning only—no README change until shipped):**

- Reuse / extend Milestone 3 **OpenXR adapter** so **`LextingInputModuleManager`** can operate in a **“OpenXR session poses”** mode with null or ignored rig **Transform** slots when the stretch path is active.
- Wizard validation shifts: require **OpenXR loader + hand tracking capable session** (project/scene), not “bind these three transforms.”
- Fallback: keep rig-reference mode for non-OpenXR, legacy **`QUEST_*`**, or runtimes where joint data is only exposed on tracked **`Transform`**s.
- Risk: pose space (tracking vs. player vs. stage), latency vs. existing **HandMarker** / cursor smoothing, and parity with conjugation wrist orientation—needs Quest 2 checklist on stretch path before calling it default.

**Stretch definition of done (optional checkboxes):**

- [ ] Runtime path documented in ADR + **`setup_wizard.md`**; README Getting Started updated **only when** stretch ships as default.
- [ ] **`OPEN_XR`** pose-only mode passes Milestone 1 gesture checklist on Quest 2 without **`LextingInputModuleManager`** head/hand **Transform** assignments.
- [ ] Setup wizard **Setup Scene** succeeds on XRI template with **no** rig binding step when stretch mode is enabled.

**Exit criterion:** A developer with a stock **Unity 6 + OpenXR + XRI** template project, package installed, runs **Lexting → Setup Scene** once, adds **`ZoneFieldOutputReceiver`** to their **`InputField`**, **enables that receiver when the field is focused** (others disabled), **shows the widget** via documented API when typing should begin, and reaches typable volumes in Play Mode on device or in editor play (per supported mode)—without assigning nine transform fields by hand and without leaving the widget visible at scene load unless they chose otherwise.

</details>

---

## Calendar (at a glance)

| Dates | Focus |
|--------|--------|
| **11/01 – 11/08** | Milestone 1 — **Unity 6** upgrade + Quest 2 baseline parity (`Lexting_Unity/`) |
| **11/08 – 11/12** | Milestone 2 — single Unity package; retire monolith |
| **11/10 – 11/14** | Milestone 3 — UPM XR refresh, OpenXR Quest path (plugin + local host) |
| **11/04 – 11/14** | Milestone 4 — **`TutorialManager`** manual mode, trigger smoke, UX pass |
| **11/15 – 11/19** | **Polish mode** — full build smoke, submission packaging, **`0.4.0` beta** release; video confirm/reuse |
| **Post–11/19** | **Milestone 5** — caret & cursor control (`0.5.0`) |
| **After M5** | **Milestone 6** — practice tutorials (`0.6.0`); alphabet, word, sentence |
| **After M6** | **Milestone 7** — long-word drill-down (`0.7.0`); nine roots that still exceed eight headwords |
| **After M7** | **Milestone 8** — PC streaming (`0.8.0`); Quest text entry to a Windows background service |
| **After M8** | **Milestone 9** — Lexting Setup Wizard (`0.9.0`); integrator menu + validation |

*Calendar is aggressive:* if Milestone 2 slips, compress XR work (Milestone 3) to what is required for the demo path only, or ship Meta Start from a **thin** sample while finishing plugin extraction on a branch. **Milestone 9 is explicitly last** and does not block Meta Start submission.

---

## After roadmap milestones (future stable `1.0.0`)

Work below is **out of scope** for Milestones 1–9 (`0.1.0`–`0.9.0` beta). **`1.0.0`** means a later **stable / GA** SDK—not Meta Start submission.

- Publish plugin to a registry (OpenUPM / Git URL) instead of `file:` only.
- Harden **Lexting OpenXR SDK** boundary inside the plugin (input adapter surface).
- Replace **UniRx** (`EventUtils` / `AsyncUtils`) with modern Unity patterns.
- Evaluate **Surge** replacement (DOTween, Unity animations, or minimal custom tweens).
- Unreal reference host, additional OEM runtimes from [README platform table](../README.md#platform-strategy).

*(Integrator scene setup is **in scope** as **Milestone 9**, not an open-ended post-roadmap item.)*

---

<details>
<summary><b>Decision log (append as you go)</b></summary>

| Date | Decision | Notes |
|------|----------|--------|
| 2026-11-01 | Plan created | Initial three milestones: Quest parity → XR conformity → Meta Start polish. |
| 2026-11-01 | Four milestones | Insert **Milestone 2 — Unity plugin packaging** after baseline restore; renumber XR → M3, Meta Start → M4. Target: one `Lexting_Unity_Plugin` in git; private local Quest host only; retire `Lexting_Unity/`. |
| 2026-11-01 | Milestone 3 scope | **UPM XR SDK refresh** + **OpenXR-first** Quest conformity (not OVR-only patch). |
| 2026-11-01 | Unity 6 → M1 | **`unity pipeline install` requires Unity 6+**; editor upgrade moved from M3 into **Milestone 1** so Quest baseline + Cursor MCP share one reopen. |
| 2026-11-01 | Quest boot on `002` | Disabled embedded **`AndroidOpenXR/OVRPlugin.aar`** for Android; **`lexting_002.apk`** loads **`main_01_twozone`** on Quest 2; hands still broken (see baseline log). |
| 2026-11-01 | CLI build/install | Added **`build_quest.ps1`** (Pipeline `build run`) and **`install_quest.ps1`** (latest `lexting_NNN.apk` sideload). |
| 2026-11-01 | Package-only public repo | Scenes/prefabs inside one plugin package; **no** public `Lexting_Unity_Sample`—Quest host project is maintainer-local only. |
| 2026-11-01 | No Samples~ import step | Reference scenes ship in the package tree; install once via Package Manager (not Unity’s optional **Samples → Import** copy workflow). |
| 2026-11-01 | Milestone 5 — Setup Wizard | **Final roadmap milestone** (`1.1.0`): **Lexting** Editor menu (**Setup Scene** + validation) for third-party integrators; auto rig/Lexting bootstrap when possible; errors/warnings when not. Post–Meta Start; README becomes wizard-first. |
| 2026-11-01 | M5 stretch: OpenXR poses | **Optional:** poll head/hand from **OpenXR session** (XR Hands / extensions) so integrators need **no** Lexting **Transform** wiring on their player controller; baseline M5 still rig-bind via wizard; README unchanged until stretch ships. |
| 2026-11-02 | Quest QA workflow | `bugs/QA/QA-<build>-*.md` naming, per-bug Description/Status blocks, carry-forward + `qa_close_session.ps1`; install script warns if QA Enter skipped. |
| 2026-11-02 | Device fixes (M1) | Hover label tint (`LetterSwitcher`); center hover stuck (`HandCursor` threshold exit); compile fixes for player build (`OculusHandInput` / serialization). Verified through **`lexting_028.apk`**. |
| 2026-11-04 | Milestone version map | **Sequential 0.x beta:** M3 **`0.3.0`**, M4 Meta Start **`0.4.0`**, M5 wizard **`0.5.0`**. **`1.0.0`** reserved for post-roadmap stable/GA—not Meta Start. (Earlier plan used M3=`0.5.0`, M4=`1.0.0` to mirror “launch” semver.) |
| 2026-11-04 | M3 Leap scope | **Deprecate, do not delete** in-package Leap adapter/marker code; keep as **reference template** for future hand-tracking SDKs; Quest shipping excludes Leap via defines. |
| 2026-11-04 | M3 go-ahead | **`OPEN_XR`** + **`OpenXRHandInput`**; single Transform trio; **`QUEST_*` until M5**; smoke exit + **`v0.3.0`** release; README badge only; Leap/OVR **deprecated not deleted**; Leap off APK via **`#if`** + comment-out classes if needed. |
| 2026-11-04 | M4 go-ahead | **Tutorial-first** Meta Start path: fix **`TutorialManager`** (manual progression, trigger/state bugs), structured tutorial smoke, UX pass, full build smoke, **`0.4.0`**; **legacy ~2021 demo video may suffice**; no new demo script / capture unless required. |
| 2026-11-04 | M4 UX / video | **Skip only** (no restart); optional **don’t-show-again** on load; video = **reuse + re-upload/edit** for 2026 rules. **Baseline review:** tutorial pop-guns today come from **`SpatialGestureInput` unit-test coroutines**; **`OpenXRHandInput` pop-gun detection is commented out** — M4 must wire real gestures before manual smoke sign-off. |
| 2026-11-04 | M4 scope clarify | **Meta Start video ≠ in-app tutorial** (product/widget demo). Walk through **`TutorialManager` as built** before manual-only/timer changes; **skip** cancels coroutines + dismisses; **`PlayerPrefs`** for don’t-show-again; **speed test** menu hide (unfinished **`SpeedTestManager`**). **Don’t commit** this plan until M4 done. |
| 2026-11-04 | M4 tutorial hands | Build **005** / **`0.3.0`**: animated **`TutorialHand_Left`/`Right`** hint hands **missing** (likely M3 scene cleanup). M4 P0: diff monolith **`main_01_twozone`** + **`TextOutputCanvas`** and restore prefab instances. |
| 2026-11-04 | M4 canvas vs hands | M3 scene **local Z ≈ 13.56** does **not** yield **12 m** at runtime; **~3–5 m** at start until **`_isMoving`** (look away) runs **`ZoneTextingDemoCanvas`** world snap — explains **farther reset** vs start and possibly **missing demo hands**. |
| 2026-11-03 | M5 widget & output lifecycle | Hidden/disabled widget bootstrap (scene load vs first receiver **`OnEnable`**) toggle on **`LextingInputModuleManager`**; show/hide API; integrators **manually enable/disable** output receivers per focus—no **`InputField`** auto-focus in SDK. README Getting Started updated when M5 ships. |
| 2026-11-03 | M5 passthrough / Netcode | Replace MLAPI **`LextingNetworkManager`** stack with **Unity Netcode for GameObjects** for **`QUEST_*_PASSTHROUGH`** PC typing; **migrate archived PC server** into delivery; keep **`Lexting_Unity`** monolith until NGO port references old **`Streaming/MLAPI/`**; removing scene **`LextingNetworkManager`** is safe (no active code refs). |
| 2026-11-07 | M4 exit / M5 video | **`0.4.0`** shipped with in-app tutorial only; **3-minute Meta Start product demo video** moved from M4 definition of done to **M5** (parallel marketing track with Setup Wizard). |
| 2026-12-13 | M5 / M6 version split | Insert **M5 `0.5.0` caret & cursor** (README stubbed caret/hotkeys); former **Setup Wizard** milestone bumped to **M6 `0.6.0`** (final roadmap milestone at that date). Historical decision-log rows may still say “M5 wizard.” |
| 2026-12-18 | M6 practice / M7 wizard | **Setup Wizard** and the Meta Start product-demo video move to **M7 `0.7.0`**. **M6 `0.6.0`** is the three post-intro practice tutorials (alphabet, word, sentence). |
| 2026-12-18 | M6 practice rules | Practice keys match **SKIP** geometry and wrap their labels. The row stays up in freestyle and returns on later launches. Alphabet output accumulates (**a**, **aa**, **aab**…). Word reps append, then the field clears for the next word. Word-mode row is **BACK** / **EASY** / **HARD** / **RANDOM**. Hard sentence: **“The incredible feeling of entering ridiculously long words is exhilarating!”** |
| 2026-12-19 | M6 alphabet drill | Alphabet Practice runs **a–z** on both hands, gates gaze from **b**, and uses the shared timer, **XX:XX** best time, precursor, **BACK**, and **TRY AGAIN**. Word and sentence drills are still menu-only. |
| 2026-12-19 | M6 alphabet notes | Practice prompts use the intro grey. The timer is readable, right-aligned with the output field, and sits just above it. Caret control is off during the intro and practice drills, and the caret stays at the end. Practice names print as **Alphabet** / **Practice** (same split for Word and Sentence). |
| 2026-12-19 | M6 alphabet label / gaze | A best-time third line grows the practice label canvas and keeps the original font size. The gaze gate requires the look ray to hit the output field, so looking down at the hands rejects the letter. |
| 2026-12-19 | M6 gaze error on cube | **“Try without looking down”** renders on the cube word preview, because the user is looking at the cube rather than the output canvas. |
| 2026-12-19 | M6 best label by timer | When a best time exists, **Best: XX:XX** sits above the drill timer, same size and right edge, and does not tick. |
| 2026-12-19 | M6 timer starts on grab | The drill clock stays at **0:00** until the first grab, so the user starts the time trial. |
| 2026-12-19 | M6 word drills | Easy, Hard, and Random run 10 appended commits per word, then clear the field. **jumped** adds a finalization follow-up. Random picks one longer-dictionary word and stores no best time. |
| 2026-12-19 | M6 easy word copy | Easy prompts are one line: **Type the word 'the' using word mode (grab w/ both hands together).** |
| 2026-12-19 | M6 easy reps / key color | Easy adds **Type 'the' 10 times to continue.** Practice key labels stay white, matching SKIP. |
| 2026-12-19 | M6 word error on commit | Word practice judges the released word. A lone **t** or a quick **th** stays in the field and does not flash red. |
| 2026-12-19 | M6 word slot during practice | Practice still keeps the caret at the end, and word assembly keeps its slot, so each hover replaces the interim word. |
| 2026-12-19 | M6 hard word copy | Hard prompts use the Easy form: **Type the word 'the' using word mode (grab w/ both hands together). Type 'the' 10 times to continue.** The first word does not require **CAPS_1ST**. |
| 2026-12-19 | M6 exhilarating commit | **exhilarate** is spelled correctly. Hard accepts the word-mode commit **exhilarating **, with no punctuation. |
| 2026-12-19 | M6 hard first word | Hard starts with **the**. **CAPS_1ST** is not required, and **The** still counts. |
| 2026-12-19 | M6 hard last word | Hard ends with **exhilarating**. Word practice does not require a bang or a period on that word. |
| 2026-12-19 | M6 random word copy | Random prompts use the Easy form, with the chosen word in the quotes. |
| 2026-12-20 | M6 random continuous | Random has no timer. After each word’s 10 entries, it serves another word and does not show **TRY AGAIN**. |
| 2026-12-20 | M6 sentence drill | Sentence Practice types **The quick brown fox jumped over the lazy dog.** once. **CAPS_1ST** starts **The**, and the last word ends with a period. |
| 2026-12-20 | M6 sentence period prompt | The **dog.** prompt stays on the word instruction until Finalization opens. The leave-and-reenter period note appears only when **g** is in the right hand. |
| 2026-12-20 | M6 CAPS_1ST first The | **CAPS_1ST** does not start a drag line. A letter queued before the first letter exists is dropped when that grab ends, so the first **The** is not **Thu** or **Thud**. |
| 2026-12-20 | M6 shipped | **0.6.0** Quest build **186**, published as **`tutorial_demo.apk`**. |
| 2026-12-21 | M7 drill-down / M8 wizard | Long-word drill-down is **M7 `0.7.0`**. Setup Wizard, NGO passthrough, and the Meta Start product-demo video move to **M8 `0.8.0`**. Nine roots still exceed eight headwords: **comp**, **comm**, **cons**, **cont**, **disc**, **inte**, **port**, **reco**, **tran**. |
| 2026-12-21 | M7 shipped | **0.7.0** Quest build **189**, published as **`tutorial_demo.apk`**. |
| 2026-12-21 | M8 streaming / M9 wizard | **M8 `0.8.0`** is PC streaming only: reimplement the network from scratch, send assembled text-entry data from the Quest APK, and type it on Windows through a new lightweight background service, with pairing and authenticated encryption. Setup Wizard, widget-lifecycle integrator work, the OpenXR pose stretch, and the Meta Start product-demo video move to **M9 `0.9.0`**. |
| 2026-12-21 | M8 streaming decisions | Streaming is a scene flag, off for the public tutorial APK. A streaming build hides the output canvas and sends text as it lands, plus backspace, Enter, caret, selection, and clipboard hotkeys. First pairing is a one-time screen with a typed code and QR, LAN discovery, and manual IP fallback. The PC app is a tray process. |
| 2026-12-13 | M5 caret gestures | README **Caret Control Gesture** — all caret gestures **single-hand**; pose × secondary-pinch (tap / hold-drag) maps to arrow, Shift-select, Ctrl word-jump, **overflow Shift+Ctrl** word highlight; **SHIFT/CTRL badges** on drag per pose; char delete = middle-finger-tip touch; dual-hand caret chords **removed** from spec. |
| | | |

</details>

---

## Related docs

- [`README.md`](../README.md) — product overview, architecture, OpenXR-first strategy  
- [`conjugation_algorithm.md`](conjugation_algorithm.md) — word mode and finalization (demo/tutorial reference)  
- [`docs/caret_control.md`](caret_control.md) — *(Milestone 5)* caret mode, **single-hand** gesture matrix, integrator callbacks *(create with M5)*
- Root README [Tutorials](../README.md#tutorials) — *(Milestone 6)* intro plus alphabet, word, and sentence drills
- [`setup_wizard.md`](setup_wizard.md) — *(Milestone 9)* integrator menu command, validation rules, troubleshooting *(create with M9)*
- [`pc_streaming.md`](pc_streaming.md) — *(Milestone 8)* Windows service, pairing, and the Quest streaming flag  
- Local Quest QA + bug tracker: [`bugs/bugs_workflow.md`](../bugs/bugs_workflow.md), [`bugs/quest2_baseline_log.md`](../bugs/quest2_baseline_log.md) (gitignored `bugs/`)
