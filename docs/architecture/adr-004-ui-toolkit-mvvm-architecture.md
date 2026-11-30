# ADR-004: Runtime UI Architecture — UI Toolkit (UXML/USS) + MVVM Pattern

## Status

Proposed

> **Ownership Rule:** Only the user, or `technical-director` on the user's explicit confirmation, may move this ADR to `Accepted`. Pending user final confirmation via `/architecture-decision accept ADR-004`.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director (CCGS Subagent) — drafted for user review and final confirmation.

## Summary

*MOTO VERSE* requires a high-frequency riding HUD (circular RPM/speedometer, gear, `ABS/TCS/EBS` pips, minimap, compass, split timers) and responsive 3D Garage/Main/Pause menus without Canvas rebuild spikes or per-frame GC allocations. This ADR adopts **Unity UI Toolkit (`UIDocument`, UXML, USS)** with a strict **MVVM** architecture inside `MotoVerse.UI`, isolating UI from mutable game state, eliminating per-frame string allocations, and enforcing `16px` minimum text floor and colorblind-safe telemetry palettes.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | UI |
| **Layer** | Presentation |
| **Knowledge Risk** | HIGH |
| **References Consulted** | `my-game/docs/engine-reference/unity/VERSION.md`, `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/docs/engine-reference/unity/modules/ui.md`, `my-game/docs/engine-reference/unity/deprecated-apis.md`, `my-game/docs/engine-reference/unity/breaking-changes.md`, `my-game/.agents/plugins/ccgs/rules/ui-code.md`, `my-game/.agents/plugins/ccgs/rules/engine-code.md`, `E:/MOTO-VERSE/design/gdd/systems-index.md`, `E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md`, `E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md` |
| **Post-Cutoff APIs Used** | `UnityEngine.UIElements.UIDocument`, `VisualElement`, UXML/USS runtime UI (`ui.md`, `current-best-practices.md`) |
| **Verification Required** | Profile `HudView` at `1920x1080 @ 60 FPS` during high-speed riding to verify `0 B` managed GC allocation per frame and confirm gamepad focus navigation across all Main Menu, Pause, Settings, and 3D Garage screens. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | `ADR-005` (Composition Root & `IEventBus` for command dispatch and ViewModel injection) |
| **Enables** | `UI Toolkit HUD/Menus` GDD, `HUD & Menus` Epic, `3D Garage UI` Epic |
| **Blocks** | `Phase 2 Minimal Telemetry HUD`, `UI Toolkit UX Specs` |
| **Ordering Note** | Presentation-layer decision; depends on `MotoVerse.Contracts` & `IEventBus` (`ADR-005`) so `MotoVerse.UI` never references `MotoVerse.Physics` or `MotoVerse.Economy` directly. |

## Context

### Problem Statement
*MOTO VERSE* displays live `60 Hz` telemetry (speed `km/h`, radial RPM arc, gear `N/1–6`, `ABS`/`TCS`/`EBS` intervention lamps, fuel, minimap, compass ribbon, lap splits per `REF-03`, `REF-04`, `REF-05`) alongside orbital 3D Pit Garage overlays (`REF-02`, `REF-05`). Traditional UGUI `Canvas` layouts suffer dirty-rect rebuild spikes when text/gauges update every frame, while naive `$"..."` string interpolation in `Update()` creates continuous GC pressure violating `engine-code.md`. Additionally, `ui-code.md` mandates zero game-state ownership in UI, full keyboard/mouse + gamepad navigation, localization, and colorblind/scalable-text accessibility.

### Current State
No UI assets or scripts exist yet (`Stage: Concept`). [UNITY_6_TECHNICAL_BLUEPRINT.md](file:///E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md) bans `UnityEngine.UI` (UGUI) for new runtime UI in favor of UI Toolkit.

### Constraints
- **Unity 6.3 LTS (`ui.md`, `deprecated-apis.md`):** UGUI `Canvas`/`Text`/`Image` are legacy/deprecated for new projects; UI Toolkit (`UIDocument`, UXML, USS) is production-ready and recommended.
- **UI Code Rules (`ui-code.md`):** UI must never own or directly mutate game state; all user-facing strings must go through localization; support KB/M + Gamepad; skippable animations; UI sounds triggered via audio events; scalable text and colorblind modes mandatory.
- **Zero-GC Hot Path (`engine-code.md`):** Zero per-frame heap allocations during `60 Hz` HUD updates.
- **Accessibility Baseline:** Enforce a **`16px` minimum font-size floor** at `1080p` (scalable up to `1.25×` via USS root class modifiers) and distinct icon/shape + high-contrast colorblind-safe indicators for `ABS`/`TCS`/`EBS` and minimap markers.

### Requirements
1. Strict compile-time isolation: `MotoVerse.UI.asmdef` references **only** `MotoVerse.Contracts` and `MotoVerse.Input`.
2. Zero per-frame string GC allocations for `SpeedKmh`, `GearIndex`, `EngineRpm`, and lap timers.
3. Full dual-input support (Gamepad D-pad/stick focus ring + KB/M pointer) using Input System `UI` action map (`ADR-005`).
4. Colorblind presets (`None`, `Deuteranopia`, `Protanopia`, `Tritanopia`) and text-scale classes (`scale-100`, `scale-115`, `scale-125`) applied globally via USS root classes.

## Decision

Adopt **UI Toolkit (`UIDocument`, UXML, USS)** with a strict **MVVM (Model-View-ViewModel)** pattern in `MotoVerse.UI`:

- **Compile-Time Isolation:** `MotoVerse.UI` depends **only** on `MotoVerse.Contracts` and `MotoVerse.Input`. Read-only state snapshots (`BikeTelemetrySnapshot`, `IMissionReadModel`, `IEconomyReadModel`, `IGarageReadModel`) are injected by `MotoVerse.Bootstrap`, and user actions (equip part, change aid preset, pause, restart) are dispatched exclusively as command structs over `IEventBus` (`ui-code.md`).
- **Cached Query & Dirty-Threshold Zero-GC Formatting:**
  - `UIDocument` presenters query and cache all `VisualElement`, `Label`, `Button`, and custom radial `VisualElement` (Vector API `Painter2D` for RPM arc) references once in `OnEnable()`.
  - `HudViewModel` caches last-rendered integer values (`_lastSpeedInt`, `_lastGearIndex`, `_lastSecondsTenths`) and uses pre-allocated `string[]` lookup tables (`"0"`..`"399"`, `"N"`, `"1"`..`"6"`) or `char[]` span formatting (`TryFormat`) so **0 bytes** are allocated during steady-state riding frames.
- **USS Accessibility & Localization:**
  - Root `PanelSettings` targets `1920x1080` (`Scale With Screen Size`, `Match Width Or Height = 0.5`).
  - Base USS enforces `font-size >= 16px` on all readable labels/buttons and supports `.text-scale-115` / `.text-scale-125` and `.cb-deuteranopia` / `.cb-protanopia` / `.cb-tritanopia` USS theme classes.
  - Every static text element binds a localization key (`loc-key`) resolved via `ILocalizationProvider` rather than hardcoded English literals (`ui-code.md`).

### Architecture Diagram

```text
  MotoVerse.Physics / Missions / Garage
        │ (Read-Only Snapshot / State)          ▲ (Command Structs via IEventBus)
        ▼                                       │
  ┌─────────────────── MotoVerse.UI (MVVM) ───────────────────┐
  │  HudViewModel / GarageViewModel / MenuViewModel           │
  │  • Caches previous values (integer dirty-check, 0 B GC)   │
  │  • Resolves loc keys & colorblind palette tokens          │
  └──────────────────────────┬────────────────────────────────┘
                             │ Binds cached VisualElements
                             ▼
  ┌──────────────────── UIDocument Views ─────────────────────┐
  │  • HudView.uxml + HudStyles.uss (Tach Painter2D, Pips)    │
  │  • GarageView.uxml / MainMenu.uxml / PauseSettings.uxml   │
  │  • Audio feedback via IEventBus (UiSoundTriggeredEvent)   │
  └───────────────────────────────────────────────────────────┘
```

### Key Interfaces

```csharp
namespace MotoVerse.Contracts {
    public interface IUIScreenService {
        void ShowScreen(string screenId);
        void PushOverlay(string overlayId);
        void PopOverlay();
        void ApplyAccessibility(float textScale, ColorblindMode mode, bool reduceMotion);
    }

    public readonly struct UiSoundTriggeredEvent {
        public readonly byte SoundCueId; // Hover, Click, Back, Error, EquipPart
    }
}
```

### Implementation Guidelines
- **Must** keep `MotoVerse.UI.asmdef` referencing **only** `MotoVerse.Contracts` and `MotoVerse.Input` (never `MotoVerse.Physics`, `MotoVerse.Economy`, `MotoVerse.Garage`, or `UnityEngine.UI`).
- **Must** cache all `rootVisualElement.Q<T>(name)` lookups in `OnEnable()` and unregister all `clicked` / `IEventBus` callbacks in `OnDisable()`.
- **Must** enforce `font-size >= 16px` in all `.uss` files and avoid `$"..."` allocations on per-frame `60 Hz` HUD updates.
- **Must never** call `AudioSource.Play` directly from UI scripts; publish `UiSoundTriggeredEvent` over `IEventBus` (`ui-code.md`).

## Alternatives Considered

### Alternative 1: UGUI (`Canvas` + `TextMeshPro`)
- **Description:** Traditional Unity GameObject-based `Canvas` hierarchy with `TextMeshProUGUI` and `Image` radial fills.
- **Pros:** Mature editor WYSIWYG tooling and extensive third-party asset store examples.
- **Cons:** Explicitly deprecated/legacy for new projects in Unity 6 (`deprecated-apis.md`, `ui.md`); `Canvas` mesh rebuilds on frequent `60 Hz` tach/timer updates cause CPU/GC spikes; styling themes (colorblind/text-scale) require manual prefab/component wiring instead of cascading USS stylesheets.
- **Estimated Effort:** Similar setup, higher long-term maintenance for responsive themes and GC hygiene.
- **Rejection Reason:** Deprecated for new Unity 6 projects (`ui.md`) and inferior styling/retained-mode performance compared to UI Toolkit.

### Alternative 2: Direct MonoBehaviour Polling (No MVVM / No Contract Isolation)
- **Description:** Let HUD scripts hold direct references to `MotorcyclePhysicsController` and `GarageManager` and mutate fields on button clicks.
- **Pros:** Fewer interfaces to write initially.
- **Cons:** Violates `ui-code.md` (UI owns/mutates state), creates circular `.asmdef` dependencies, and makes unit testing UI logic without a full 3D scene impossible.
- **Estimated Effort:** Saves ~2 days initially, causes severe refactoring debt.
- **Rejection Reason:** Violates `ui-code.md` and `systems-index.md` acyclic architecture.

## Consequences

### Positive
- Retained-mode UI Toolkit rendering eliminates Canvas dirty-rebuild spikes at `60 FPS`.
- Global USS classes make colorblind modes, `16px+` text scaling, and reduced-motion preferences trivial to enforce across every screen.
- `EditMode` NUnit tests can verify `HudViewModel` / `GarageViewModel` formatting and command emission without loading scenes.

### Negative
- UI Toolkit's visual UI Builder has a steeper learning curve for complex radial gauges (`Painter2D` vector API) than UGUI radial `Image.fillAmount`.
- World-space 3D diegetic markers (e.g., race checkpoint distance pips) require projecting world positions to panel coordinates or keeping minimal lightweight renderers.

### Neutral
- Requires discipline to keep all UI strings in localization tables from day one (`ui-code.md`).

## Risks

- **Per-Frame GC from Timer/Speed String Formatting:** Uncached `float.ToString("F3")` on lap timers (`00:12.846`, `REF-05`) allocates strings every frame. *Mitigation:* Format lap timers via pre-allocated `char[]` buffer or `StringBuilder` / `Span<char>` only when millisecond digit changes, verified in Unity Profiler.
- **Gamepad Focus Loss Between Overlays:** Pushing Pause or Modal dialogs can drop UI focus on controller. *Mitigation:* Centralize focus-stack tracking in `UIScreenService` so every pushed/popped screen explicitly calls `element.Focus()` on its default interactive control.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `systems-index.md` (#7) & `REF-03/04/05` | Circular tach/speedo, gear, `ABS/TCS/EBS` pips, minimap, compass, split timers at `60 Hz` | `UIDocument` + `Painter2D` radial tach + zero-GC `HudViewModel`. |
| `motorcycle-physics-gdd.md` (UI Requirements) | `60 Hz` speed/RPM/gear + `20 Hz` assist blink without frame drops | Cached `VisualElement` updates driven by `BikeTelemetrySnapshot` and `AidTriggeredEvent`. |
| `ui-code.md` | UI never owns state; KB/M + Gamepad; colorblind & scalable text | `MotoVerse.UI` restricted to `MotoVerse.Contracts`; USS `.cb-*` and `.text-scale-*` classes with `16px` floor. |

## Performance Implications
- **CPU:** `< 0.3 ms/frame` for HUD updates; **0 B/frame** managed heap allocation during steady-state riding.
- **Memory:** Shared UXML/USS PanelSettings; vector `Painter2D` gauges reduce large sprite atlas VRAM footprint.
- **Load Time:** Negligible (< 50 ms for PanelSettings & UXML parse).

## Migration Plan
Greenfield project: scaffold `MotoVerse.UI` with `HudView.uxml` + `HudViewModel` during Phase 2 MVP prototype, then expand to Main Menu, Pause/Settings, and 3D Garage overlays.

**Rollback plan:** None required for pipeline; individual complex widgets (if any `Painter2D` performance edge case arises) can fall back to pre-baked sprite/shader-driven `VisualElement` backgrounds within UI Toolkit.

## Validation Criteria
1. Unity Profiler confirms **0 B** GC allocations per frame from `MotoVerse.UI` over 60 seconds of riding.
2. All interactive menus pass 100% keyboard-only and gamepad-only navigation checks without mouse fallback.
3. Automated USS linter / inspection confirms zero font sizes `< 16px` and all colorblind/text-scale modes render legibly at `1920x1080`.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-005-composition-root-event-bus-boot.md](file:///E:/MOTO-VERSE/docs/architecture/adr-005-composition-root-event-bus-boot.md)
- [UNITY_6_TECHNICAL_BLUEPRINT.md](file:///E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md)
