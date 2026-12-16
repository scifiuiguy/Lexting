# Caret control (0.5.0)

Product copy lives in [README — Caret Control Gesture](../README.md#control-basics). This note is the engineering companion.

## Entry and conflicts

- **No separate caret mode toggle.** Secondary-pinch (middle finger to thumb) tap/drag drives the caret when word-mode / finalization grabs are **not** active.
- Hotkey matrix slots **CURSOR / SELECT LETTERS / SELECT WORDS** (`u` / `p` / `q`) are **deprecated** (no-ops); gestures replace them.
- **COPY / CUT / PASTE / SELECT ALL** use the hotkey matrix when a selection exists (Quest: `GUIUtility.systemCopyBuffer` + buffer edits).

## Gestures (single hand)

| Wrist pose (`CubeRotationState`) | Secondary-pinch tap | Secondary-pinch hold + drag |
|----------------------------------|---------------------|-----------------------------|
| `relax` | Arrow L/R from cube cursor side | Caret on line; Y hops lines (~18 mm per step) |
| `supinate` | Up arrow | Shift+arrow selection; **SHIFT** badge |
| `pronate` | Down arrow | Ctrl word jump (~5″ span); **CTRL** badge |
| `forward` (overflow) | Shift+Ctrl word step L/R by cube side | Shift+Ctrl word highlight; **both** badges |

Horizontal drag maps hand ΔX along the cube **right** axis to the subscribed **`InputField`** text viewport width (default ~8″ full-line span). Character index uses `TextGenerator` layout (`LextingCaretLayout`).

**Char delete:** left and right **middle fingertips** touch (bilateral).

**Caret step audio:** each new caret/selection index plays **`Hoverclick_Soft`** (same as letter zone hover).

## Code map

| Area | Script |
|------|--------|
| Buffer, selection, clipboard, arrows | `LextingOutputManager` |
| Layout / hit tests | `LextingCaretLayout` |
| OpenXR gesture loop | `LextingCaretGestureController` (bootstrapped from `LextingOutputManager.Awake`) |
| Letter grab vs caret pinch | `OpenXRHandInput` — four-finger palm curl vs `OVRHand.GetFingerIsPinching(Middle)` |
| Modifier badges | `ToggleKeyHandler.SetCaretGestureOverlay` |
| Receiver hook | `ZoneFieldOutputReceiver.OnFieldChanged` (does not copy `InputField` → buffer; Quest echo guard) |
| Visible caret on Quest | `LextingGestureCaretVisual` — draws bar/selection from `TextGenerator` (native `InputField` caret unreliable) |
| Word-mode handoff | `LextingOutputManager.HandleWordModeEnter` |

## Integrator callbacks

Subscribe via `EventUtils` / `LextingOutputManager`:

- `OnCursorMove` — `ArrowKey`
- `OnCursorShiftMove` — `ArrowKey`, selected text
- `OnCursorShiftWordMove` — `ArrowKey`, word length, selected text