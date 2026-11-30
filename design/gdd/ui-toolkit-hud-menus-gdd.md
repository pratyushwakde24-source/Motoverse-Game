# UI Toolkit HUD/Menus

> **Status**: Designed
> **Author**: Game Designer & UX Designer Agents
> **Last Updated**: 2026-11-12
> **Last Verified**: 2026-11-12
> **Implements Pillar**: Authentic Visceral Motorcycle Feel & Dynamic Atmospheric Immersion

---

## Summary

The UI Toolkit HUD/Menus system renders all screen-space telemetry, navigation, race/mission overlays, and interactive menus (Main Menu, Pause, Settings, 3D Garage Overlay) using Unity 6.3 LTS UI Toolkit (`UIDocument`, `.uxml`, `.uss`, `UnityEngine.UIElements`). Grounded in the Art Bible (`REF-03`–`REF-06`) and `ui-code.md`, it enforces a strict read-only ViewModel architecture where UI **never** owns or directly mutates gameplay state—communicating exclusively via `IEventBus` commands and immutable snapshots (`BikeTelemetrySnapshot`, `AssistPreset`)—while guaranteeing zero per-frame string GC allocations, a `>= 16 px` font floor at 1080p, zero color-only cues, `<= 2.5 Hz` warning flash safety, and seamless Mouse + Keyboard/Gamepad navigation.

> **Quick reference** — Layer: `Presentation` · Priority: `MVP` · Key deps: `Motorcycle Physics`, `Input & Assists (ABS/TCS/EBS)`, `Mission & Race Modes`, `Economy & Progression`, `3D Garage & Upgrades`, `Weather & Day/Night`, `Save Persistence`

---

## Overview

At 150–260 km/h on a motorcycle, a rider has less than `200 ms` to glance at speed, gear, redline, and electronic aid intervention without losing sight of an approaching hairpin or braking traffic. UI Toolkit HUD/Menus solves this by pairing a peripheral, high-contrast motorsport instrument HUD (leaving the central `60%` of the viewport completely unobstructed) with clean, responsive UXML/USS menus for mode selection, control/assist tuning, and 3D Garage customization. Built exclusively on Unity UI Toolkit (`UIDocument` + `PanelSettings`, never legacy UGUI `Canvas` or `OnGUI`), every HUD label uses quantized dirty-checking and pre-cached visual queries so 60 FPS gameplay experiences zero UI garbage-collection spikes, while full localization String Tables, colorblind backup glyphs, and `16 px` minimum typography keep every screen accessible from `1280×720` to `3840×2160`.

---

## Player Fantasy

The player should feel like they are **reading a precision factory-superbike TFT dash and motorsport race-control feed**—crisp, immediate, and never getting between rider and road (MDA Aesthetics: **Sensation**, **Challenge**, **Fantasy**, **Submission**):

- **Peripheral Motorsport Clarity (Sensation & Flow):** Sweeping the eyes to the bottom-right circular tach/speedometer (`REF-03`, `REF-05`) reads `158 km/h`, Gear `4`, and an amber-to-crimson redline arc in a single `150 ms` glance without text jitter (`tabular-nums`).
- **Diegetic vs. Chase Harmony (Fantasy):** Dropping into First-Person Helmet/Handlebar cam hides redundant screen-space speed/tach widgets so the bike's 3D triple-clamp TFT dash takes center stage (`Art Bible §7.3`), while Chase Cam restores crisp `#0D1117` @ `78%` slate-backed gauges that stay readable against midday concrete (`REF-03`), sunset glare (`REF-05`), and rainy night reflections (`REF-06`).
- **Effortless Menu & Garage Flow (Autonomy):** Navigating Pause, Settings, or the 3D Garage with a gamepad D-pad, keyboard arrows, or mouse feels instant and tactile (`80–120 ms` transitions, unmistakable `#3DA9DC` + `#F4F7FA` focus rings).

---

## Detailed Design

### Core Rules

1. **Strict Read-Only UI & `IEventBus` Command Pattern (`ui-code.md`):**
   - `MotoVerse.UI` presenters **never** hold mutable references to physics, economy, save, or garage state and **never** mutate gameplay variables directly.
   - Presenters subscribe to read-only state snapshots (`BikeTelemetrySnapshot`, `AssistPreset`, `MissionHudSnapshot`, `GaragePreviewSnapshot`) and dispatch user intent strictly as typed commands over `IEventBus` (e.g., `RequestPauseCommand`, `RequestAssistPresetCommand`, `RequestRebindCommand`, `RequestGaragePartEquipCommand`, `PlayUiAudioEvent`).
   - All user-facing strings resolve via Unity Localization String Tables (`#LOC_KEY`); zero hardcoded English display literals in C# or UXML.

2. **UI Toolkit Exclusivity & Zero-GC Hot Path:**
   - All runtime HUD and menus render through `UIDocument` with `.uxml` templates, `.uss` stylesheets, and a shared `PanelSettings` (`Scale With Screen Size`, reference `1920×1080`, `Match = 0.5`).
   - `OnEnable()` queries and caches all `VisualElement`, `Label`, `Button`, and custom `RadialGaugeElement` (`MeshGenerationContext` / `generateVisualContent`) references once. **Never** call `Q<>()` inside `Update()`.
   - **Zero Per-Frame String Allocations:** Numeric HUD labels (`speedKmh`, `gear`, `rpm`, `lapTime`, `distance`) compare quantized integers (`lastDisplayedSpeedInt`, `lastDisplayedGear`, `lastDisplayedCentisecond`) and only update `.text` when the displayed integer actually changes, using pre-allocated `char[]` / `StringBuilder` formatters or cached gear strings (`"N"`, `"1"`–`"6"`).

3. **Screen-Space HUD Real Estate & Camera Policy (`REF-03`–`REF-06`, `Art Bible §7`):**
   - Center `60%` of the `1920×1080` viewport is **strictly unobstructed** during riding.
   - **Chase / Far Cameras:** Full Screen-Space HUD active (toggleable to **Clean/Photo Mode** via hotkey).
   - **First-Person Helmet / Handlebar Camera (`Art Bible §7.3`):** Screen-space bottom-right tach/speedometer auto-hides so the 3D Diegetic Bike TFT Dash carries speed/RPM/gear, while minimal race-mode essentials (Lap/Pos, Minimap if enabled) remain optional.
   - **HUD Clusters (at `1920×1080`, backed by `#0D1117` @ `78%` opacity, `1 px` `#2B3544` border):**
     - **Bottom-Right (Primary Telemetry Cluster):** Circular/Arc Tachometer (`0–75%` `#F4F7FA`, `75–88%` `#F5A623` shift warning, `88–100%` `#FF2E3B` redline), Speed (`48–56 px` Bold `tabular-nums`, `km/h` or `mph`), Gear (`32–36 px` ExtraBold), `ABS` / `TCS` / `EBS` pill badges (`16–18 px` Medium), Fuel bar + Fuel-pump icon, and optional Lean Angle readout (`30 Hz` Track HUD).
     - **Top-Left (or Bottom-Left in Mountain Mode):** Circular Minimap (`200×200 px`) with rotating/north-up toggle, player directional arrowhead (`▲` with `#0D1117` halo), rival/traffic dots, dashed-motion route ribbon, and `LAP 1/3` / `POS 4/8` / `Distance` (`20–24 px` SemiBold).
     - **Top-Center / Top-Right:** Compass Ribbon (`W NW N NE E`) in Free-Ride/Expedition, or Split-Time Delta / Mission Objective Card in Race/Mission modes.
     - **Bottom-Left:** Contextual Control Hints (auto-fades out after `6.0 s` of clean riding; swaps KBM/Gamepad glyphs immediately on `OnInputDeviceChanged`).

4. **Typography & Accessibility Floor (`Art Bible §4.5`, `§7.2`, `ui-code.md`):**
   - **Font:** Geometric condensed motorsport sans-serif (*Rajdhani* / *Barlow Condensed*, SIL OFL) with `font-variant-numeric: tabular-nums` on all numeric counters.
   - **Hard Font Floor:** Minimum **`16 px`** at `1920×1080` for all critical/readable text (`ABS/TCS/EBS` pills, minimap distance, hints, menu labels). User HUD Scale slider supports `100%`, `115%`, and `130%`.
   - **Zero Color-Only Cues:**
     - **Redline:** Pulsing segmented arc + vibrating shift-up chevron icon (`▲`).
     - **`ABS` / `TCS` / `EBS` Intervention:** Pill badge flashes with **solid inverted background** + crisp icon/text border change (`<= 2.5 Hz`).
     - **Split-Time Delta:** Explicit `+` / `-` sign + upward (`▲`) / downward (`▼`) triangle glyph alongside Emerald (`#1FC765`) / Crimson (`#FF2E3B`).
     - **Start Gantry / Tunnel / Checkpoints:** Numeric countdown + `"GO"` label; `▼` chevron vs `✕` cross glyph; solid ring vs broken/crossed gate icon.
     - **Low Fuel / Hazard Warning:** Dedicated fuel-pump icon + `"LOW FUEL"` localized text + pulsing border (`<= 2.5 Hz`).
   - **Photosensitivity & Motion Safety:** All warning flashes (`ABS/TCS/EBS`, `LOW FUEL`, redline) are hard-clamped at **`<= 2.5 Hz`** (`>= 400 ms` period). Enabling **"Steady Glow / Reduce Motion"** in Accessibility replaces pulsing with solid high-contrast illumination and disables non-essential UI slide animations.

5. **Dual-Input Menu Navigation & Information Architecture:**
   - Every interactive screen (`MainMenu`, `PauseMenu`, `Settings`, `GarageOverlay`, `ModalDialog`) supports **Mouse pointer** AND **Keyboard/Gamepad D-pad** navigation (`NavigationMoveEvent`, `NavigationSubmitEvent`, `NavigationCancelEvent`) with `3 px` `#3DA9DC` + `#F4F7FA` outer halo focus rings.
   - **Menu Hierarchy (MVP → Alpha Ready):**
     - **Main Menu:** `Ride (Free Ride / Select Mode)` · `3D Garage` · `Settings` · `Quit`
     - **Pause Menu:** `Resume` · `Restart` · `Assist Quick-Tune` · `Clean/Photo HUD` · `Settings` · `Exit to Main Menu`
     - **Settings (5 Tabs via `LB/RB` or Click):** `Controls & Rebind` · `Assists (ABS/TCS/EBS)` · `Display & Graphics` · `Audio` · `Accessibility (Scale, Colorblind Mode, Steady Glow, Subtitles)`
     - **3D Garage Overlay:** Left-rail category/part list (`Archetype`, `Powertrain`, `Suspension`, `Tyres`, `Paint/Livery`) + Bottom-right stat delta card (`0–100 km/h`, `Top Speed`, `Peak Torque`, `Weight`, `Max Lean`) keeping the center bike unobstructed for `GarageOrbit` camera inspection.

---

### States and Transitions

| State | Entry Condition | Exit Condition | Behavior |
| :--- | :--- | :--- | :--- |
| **BootSplash** | App launch before `Bootstrap` finishes | `MainMenu` ready | Displays static/minimalist logo; non-blocking async preload of `PanelSettings` & String Tables. |
| **MainMenu** | Boot completes or player exits ride | Player starts Ride or enters Garage | Blurred/dimmed (`-0.8 EV`) live 3D garage/world backdrop; `UI` Action Map active; `HUD` document hidden. |
| **RidingHUD_Full** | Gameplay unpaused in Chase/Far camera | Camera switches to Helmet/Tank, `Pause`, or `CleanHUD` | All peripheral HUD clusters active (`60 Hz` gauge smoothing); center `60%` clear; control hints auto-fade at `6.0 s`. |
| **RidingHUD_Diegetic** | Camera switches to First-Person Helmet / Handlebar | Camera switches back to Chase/Far or `Pause` | Screen-space bottom-right tach/speedo hidden; 3D bike TFT dash displays live speed/RPM/gear; optional minimap/lap card preserved. |
| **RidingHUD_CleanPhoto** | Player toggles Clean/Photo HUD hotkey | Hotkey toggled again or `Pause` | All screen-space HUD hidden for pure cinematic riding (`REF-01`). |
| **Paused** | `Pause` pressed or controller disconnected | `Resume`, `Restart`, or `Exit to Main Menu` | `PauseMenu` UXML shown over dimmed backdrop; `UI` Action Map active; riding HUD dimmed/hidden; audio UI focus clicks enabled. |
| **SettingsModal** | Opened from `MainMenu` or `Paused` | `Back / Cancel` | Tabbed settings UI; dispatches `InputSettingsDTO`, `AssistPreset`, `AccessibilitySettingsDTO`, and graphics changes via `IEventBus`. |
| **GarageUI** | Player enters `3D Garage & Upgrades` | Exit Garage | Renders unobtrusive side/bottom UXML cards over live 3D Pit Bay (`REF-02`); `GarageOrbit` + `UI` maps active. |

---

### Interactions with Other Systems

| Connected System | Direction | Interface & Data Contract | Responsibility |
| :--- | :--- | :--- | :--- |
| **Motorcycle Physics** | Physics → UI | `BikeTelemetrySnapshot` (`speedKmh`, `rpm`, `rpmNormalized`, `rpmRedline`, `gear`, `leanDeg`, `absActive`, `tcsActive`, `ebsActive`, `isCrashed`) | Drives tachometer arc, speed/gear numerals, lean readout, and assist intervention pills. |
| **Input & Assists** | Input ↔ UI | `AssistPreset`, `ActiveInputDevice`, `UI` Action Map, Rebind status via `IEventBus` | UI displays active device glyphs & assist levels; dispatches preset/rebind commands back to `MotoVerse.Input`. |
| **Mission & Race Modes** | Missions → UI | `MissionHudSnapshot` (`modeType`, `lap`, `totalLaps`, `position`, `totalRacers`, `lapTimeMs`, `splitDeltaMs`, `gantryState`) | Renders countdown gantry, lap/position header, split deltas (`+`/`-` + `▲`/`▼`), and checkpoint distance. |
| **Road & World Streaming** | World → UI | `SplineMinimapData` + `BikeWorldPose` (position, heading) | Supplies road ribbon geometry for the `200×200 px` circular minimap and compass bearing. |
| **3D Garage & Upgrades** | Garage ↔ UI | `GarageCatalogViewModel` & `BikeSpecStatDelta` via `IEventBus` | UI renders bike/part cards and stat bars; dispatches equip/paint commands without mutating inventory. |
| **Economy & Progression** | Economy → UI | `WalletBalanceSnapshot` (currency, reputation tier) | Displays player funds/reputation in Garage & Post-Race summary. |
| **Audio System** | UI → Audio | `PlayUiAudioEvent` (`Click`, `Hover`, `Confirm`, `Cancel`, `Error`, `PresetSwitch`) via `IEventBus` | Triggers UI SFX through Audio Mixer without `MotoVerse.UI` referencing `AudioSource` directly. |
| **Save Persistence** | Persistence ↔ UI | `AccessibilitySettingsDTO` (`hudScale`, `colorblindMode`, `steadyGlow`, `speedUnit`, `subtitles`) | Loads/saves UI & accessibility preferences. |

---

## Formulas

> **Unit Convention:** UI layout dimensions use `px` at the `1920×1080` reference resolution. Angular sweeps use degrees (`deg`), and timing uses seconds (`s`) or Hz (`1/s`).

### 1. Tachometer Arc Sweep, Smoothing & Color-Zone Mapping

```
// 1. Exponential 60 Hz display smoothing (eliminates raw 120 Hz needle jitter)
alpha_smooth   = 1.0 - exp(-dt / tau_tach)
rpm_disp_norm  = clamp(lerp(rpm_disp_norm, rpmNormalized, alpha_smooth), 0.0, 1.0)

// 2. Angular sweep across a 240-degree motorsport arc (-120° to +120°)
theta_arc_deg  = theta_arc_start + rpm_disp_norm * theta_arc_span

// 3. Semantic Color Zone + Non-Color Shift Indicator
// Zone 0 (0.00 - 0.75): #F4F7FA (Crisp White)
// Zone 1 (0.75 - 0.88): #F5A623 (Amber Shift Warning)
// Zone 2 (0.88 - 1.00): #FF2E3B (Crimson Redline + Shift-Up Icon ▲ active)
shiftIconVisible = (rpm_disp_norm >= 0.88)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `rpmNormalized` | float | `0.0 – 1.0` | `BikeTelemetrySnapshot` | Instantaneous `RPM / RPM_max` |
| `tau_tach` | float | `0.025 – 0.080 s` | `HudConfigSO` | Tachometer needle/arc smoothing time constant (default `0.040 s`) |
| `theta_arc_start`, `theta_arc_span` | float | `-120°`, `240°` | `HudConfigSO` | Start angle and total sweep of the circular tachometer |

- **Expected output range:** `rpm_disp_norm` in `[0.0, 1.0]`; `theta_arc_deg` in `[-120°, +120°]`.
- **Worked Example (Supersport upshift approach: `rpm_disp_norm_prev = 0.80`, `rpmNormalized = 0.92`, `dt = 0.01667 s`, `tau_tach = 0.040 s`):**
  - `alpha_smooth = 1.0 - exp(-0.01667 / 0.040) = 1.0 - exp(-0.41675) = 1.0 - 0.6592 = 0.3408`.
  - `rpm_disp_norm = 0.80 + (0.92 - 0.80) * 0.3408 = 0.8409`.
  - `theta_arc_deg = -120° + 0.8409 * 240° = +81.8°` (Zone 1 `#F5A623` Amber; transitions to Zone 2 `#FF2E3B` + `▲` icon once `>= 0.88`).

---

### 2. Warning Flash Frequency Clamping (`<= 2.5 Hz` Safety Cap)

```
f_flash     = min(f_flash_requested, 2.5)          // Hard photosensitivity ceiling (Hz)
period_s    = 1.0 / max(f_flash, 0.1)
phase       = frac(time_unscaled / period_s)       // [0.0, 1.0)
flash_on    = steadyGlowEnabled ? true : (phase < 0.5)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `f_flash_requested` | float | `0.5 – 2.5 Hz` | `HudConfigSO` | Desired warning blink rate (default `2.0 Hz`) |
| `steadyGlowEnabled` | bool | `true / false` | `AccessibilitySettingsDTO` | Replaces flashing with solid high-contrast state |

- **Expected output range:** Effective flash rate strictly `<= 2.5 Hz` (`period_s >= 0.40 s`).
- **Worked Example (`f_flash_requested = 2.0 Hz`, `steadyGlowEnabled = false`, `time_unscaled = 1.30 s`):**
  - `f_flash = min(2.0, 2.5) = 2.0 Hz`, `period_s = 0.50 s`.
  - `phase = frac(1.30 / 0.50) = frac(2.60) = 0.60`.
  - `0.60 < 0.5` is `false` → warning badge renders its **normal** state for the second half of the `500 ms` cycle.

---

### 3. Dynamic Font & HUD Scale Resolution Mapping

```
scale_res   = min(screenWidth / 1920.0, screenHeight / 1080.0)
font_px_eff = max(16.0, base_font_px_1080p) * hudUserScale
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `base_font_px_1080p` | float | `16.0 – 56.0 px` | `.uss` stylesheet | Reference font size at `1920×1080` (floor `16.0 px`) |
| `hudUserScale` | float | `1.00, 1.15, 1.30` | `AccessibilitySettingsDTO` | Player-selectable HUD magnification |

- **Expected output range:** At `1080p` (`hudUserScale = 1.00`), no HUD/menu font ever renders below `16.0 px`.
- **Worked Example (`Assist Pill Badge`, `base_font_px_1080p = 16.0 px`, `hudUserScale = 1.15`):**
  - `font_px_eff = max(16.0, 16.0) * 1.15 = 18.4 px` at `1080p` (`36.8 px` physical pixels on a `3840×2160` 4K display via `PanelSettings` scaling).

---

### 4. Minimap Speed-Adaptive Zoom Radius

```
t_zoom      = clamp((speedKmh - 30.0) / (220.0 - 30.0), 0.0, 1.0)
map_radius  = lerp(r_map_min, r_map_max, t_zoom)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `speedKmh` | float | `0.0 – 340.0 km/h` | `BikeTelemetrySnapshot` | Current bike speed (`km/h`) |
| `r_map_min`, `r_map_max` | float | `90 m`, `260 m` | `HudConfigSO` | World radius shown inside `200×200 px` minimap |

- **Worked Example (`speedKmh = 125.0 km/h`, `r_map_min = 90 m`, `r_map_max = 260 m`):**
  - `t_zoom = (125.0 - 30.0) / 190.0 = 0.500`.
  - `map_radius = lerp(90, 260, 0.500) = 175.0 m` (gives ~`5.0 s` of upcoming turn preview at `125 km/h`).

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
| :--- | :--- | :--- |
| **Speed/RPM fluctuating around integer boundary (`119.99 ↔ 120.01 km/h`)** | Apply `0.4 km/h` hysteresis on integer display transitions only if oscillating rapidly, or quantize to `int` (`Mathf.RoundToInt`) and update `.text` strictly when `newInt != lastInt`. | Eliminates rapid digit flicker and guarantees `0 B` string GC when cruising at steady speed. |
| **Ultrawide (`21:9`, `3440×1440`) or `1280×720` minimum resolution** | Root `.uss` container uses safe-zone margins (`24 px` / `2%` inset) and `flex-grow` corner anchors so corner clusters stay pinned cleanly without overlapping the center `60%` riding corridor or clipping off-screen. | Enforces `ui-code.md` min/max resolution compatibility. |
| **Gamepad focus lost when clicking empty background with mouse** | `NavigationMoveEvent` automatically re-focuses the last valid/default `Button` in the active screen if `panel.focusController.focusedElement == null`. | Prevents keyboard/gamepad-only users from getting stranded with no visible focus ring. |
| **Colorblind Mode (`Protanopia` / `Deuteranopia` / `Tritanopia`) active** | Switches semantic USS class on root `VisualElement` (`.cb-deutan`, `.cb-protan`, `.cb-tritan`) swapping Red/Green pairs to high-contrast Blue/Orange/White **while retaining** all mandatory `+`/`-`/`▲`/`▼`/`✕` non-color glyphs. | Guarantees readability for all color-vision deficiencies (`Art Bible §4.5`). |
| **Localization string longer than English (`+35%` German/Russian text expansion)** | All menu buttons and HUD cards use `flex-shrink: 1`, `white-space: normal` (menus) or `text-overflow: ellipsis` (fixed-width race tags) with tested `20%–35%` padding headroom. | Prevents clipped or overlapping localized labels. |
| **Rapid Pause/Unpause spam** | Transition animations (`80–120 ms`) cancel cleanly on state change and snap immediately if `steadyGlowEnabled` / `reduceMotion` is active. | Keeps UI responsive and never blocks the game thread. |

---

## Dependencies

| System | Direction | Nature of Dependency |
| :--- | :--- | :--- |
| **Motorcycle Physics** | UI depends on Physics | Reads `BikeTelemetrySnapshot` (`speedKmh`, `rpm`, `gear`, `leanDeg`, `absActive`, `tcsActive`, `ebsActive`) for HUD gauges. |
| **Input & Assists (ABS/TCS/EBS)** | UI ↔ Input | Consumes `UI` Action Map, `ActiveInputDevice`, and `AssistPreset`; dispatches rebind & preset commands via `IEventBus`. |
| **Mission & Race Modes** | UI depends on Missions | Reads `MissionHudSnapshot` (countdown gantry, lap, position, split delta, checkpoint markers). |
| **Road & World Streaming** | UI depends on World | Reads local road spline geometry for `200×200 px` minimap rendering. |
| **Economy & Progression** | UI depends on Economy | Reads currency/reputation balances for Garage and Post-Race screens. |
| **3D Garage & Upgrades** | UI ↔ Garage | Reads `GarageCatalogViewModel` & stat deltas; dispatches equip/paint commands via `IEventBus`. |
| **Weather & Day/Night** | UI depends on Weather | Reads current time-of-day / weather state for HUD/Mode Select summary badges. |
| **Save Persistence** | UI ↔ Persistence | Reads/writes `AccessibilitySettingsDTO` (`hudScale`, `colorblindMode`, `steadyGlow`, `speedUnit`). |
| **Audio System** | UI → Audio | Emits `PlayUiAudioEvent` via `IEventBus` for focus, submit, cancel, and error sounds. |

---

## Tuning Knobs

All HUD timing and layout thresholds live in `Assets/MotoVerse/Settings/HudConfigSO.asset` (`ScriptableObject`) and `.uss` custom properties.

### Feel Knobs (Animation & Gauge Responsiveness)

| Parameter | SO / USS Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `tau_tach` | `HudConfigSO.tachSmoothingSec` | `0.040 s` | `0.025 – 0.080 s` | Slower, heavier analog-style needle glide | Instantaneous raw RPM snap (can jitter) | Smooths 120 Hz physics micro-oscillations at 60 FPS. |
| `menuTransitionMs` | `--mv-anim-snap-ms` | `100 ms` | `0 – 180 ms` | Slower, more cinematic panel fades | Instant snappy transitions | Matches `Art Bible §7.1` `80–120 ms` motorsport snap. |
| `controlHintFadeSec` | `HudConfigSO.hintAutoFadeSec` | `6.0 s` | `3.0 – 12.0 s` | Hints stay on screen longer | Clears peripheral clutter sooner | Gives new riders time to read controls before clearing view. |

### Curve Knobs (Minimap & Scale)

| Parameter | SO / USS Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `r_map_min` / `r_map_max` | `HudConfigSO.minimapRadiusRange` | `90 / 260 m` | `60–120 / 200–350 m` | Broader route overview; less street detail | Tighter local turn detail; shorter lookahead | Scales lookahead with speed (`~5 s` preview). |
| `hudUserScale` | `AccessibilitySettingsDTO.hudScale` | `1.00` | `1.00 – 1.30` | Larger HUD text/gauges for couch/accessibility | Compact corner footprint | Supports `100% / 115% / 130%` accessibility scaling. |

### Gate Knobs (Safety Caps & Thresholds)

| Parameter | SO / USS Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `f_flash` | `HudConfigSO.warningFlashHz` | `2.0 Hz` | `0.5 – 2.5 Hz` *(hard cap)* | Faster urgency blink (never `> 2.5 Hz`) | Calmer, slower warning pulse | Enforces photosensitivity safety ceiling (`<= 2.5 Hz`). |
| `minFontPx1080p` | `--mv-font-floor` | `16 px` | `16 – 20 px` | Larger minimum readable text | **Prohibited `< 16 px`** | Hard accessibility floor at `1920×1080`. |
| `rpmShiftWarn` / `rpmRedline` | `HudConfigSO.rpmZoneThresholds` | `0.75 / 0.88` | `0.70–0.80 / 0.85–0.94` | Later amber/redline shift cues | Earlier shift warning | Matches `Art Bible §4.4` tachometer color zones. |

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback (via `IEventBus`) | Priority |
| :--- | :--- | :--- | :--- |
| **Button Focus / D-Pad Move** | `3 px` `#3DA9DC` + `#F4F7FA` outer halo focus ring; subtle `1.02x` scale | `PlayUiAudioEvent.FocusTick` | High |
| **Confirm / Equip / Preset Select** | `80 ms` highlight flash; ViewModel state updates | `PlayUiAudioEvent.Confirm` | High |
| **Redline Reached (`>= 0.88`)** | Tach arc turns `#FF2E3B`; shift-up icon (`▲`) pulses (`<= 2.5 Hz`) | Engine limiter + optional shift-beep | High |
| **Split Time Gain / Loss** | `#1FC765` (`-0.214s ▼`) vs `#FF2E3B` (`+0.340s ▲`) toast for `2.5 s` | Subtle telemetry chime (gain vs loss pitch) | Medium |

---

## Game Feel

- **Zero-Friction Glanceability:** At `150+ km/h`, speed (`48–56 px` Bold) and gear (`32–36 px` ExtraBold) must be legible in `< 200 ms` peripheral vision without shifting gaze off the corner apex.
- **Tactile Menu Snappiness:** Every button press or D-pad step responds within `1 frame` (`16.6 ms`) with synchronized focus ring + `FocusTick` audio; no slow modal fade walls (`<= 100 ms`).

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
| :--- | :--- | :--- | :--- |
| Speed (`km/h`/`mph`), Gear (`N`, `1–6`), RPM Arc | Bottom-right circular HUD cluster (`REF-03/04/05`) | `60 Hz` (dirty-checked strings) | Visible in Chase/Far cams; hidden in Helmet cam |
| `ABS` / `TCS` / `EBS` Pills & Fuel Bar | Bottom-right cluster below speed/gear | Event-driven + `<= 2.5 Hz` flash | Solid when enabled; inverted solid flash on active intervention |
| Circular Minimap (`200×200 px`) & `LAP` / `POS` | Top-left (or Bottom-left in Mountain Mode) | `30–60 Hz` | Visible when Minimap enabled; hidden in Clean/Photo HUD |
| Compass Ribbon / Mission Card / Split Delta | Top-center / Top-right | Event-driven + `30 Hz` | Context-sensitive to Free-Ride vs Mission/Circuit |
| Contextual Control Hints | Bottom-left | Event-driven (`OnInputDeviceChanged`) | Auto-fades after `6.0 s` of clean riding |

---

## Cross-References

| This Document References | Target GDD / Doc | Specific Element Referenced | Nature |
| :--- | :--- | :--- | :--- |
| `BikeTelemetrySnapshot` | [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) | `speedKmh`, `rpm`, `gear`, `absActive`, `tcsActive`, `ebsActive`, `leanDeg` | Data consumer |
| `AssistPreset`, `UI` Action Map, Rebinding | [input-assists-gdd.md](file:///E:/MOTO-VERSE/design/gdd/input-assists-gdd.md) | `AssistPreset`, `ActiveInputDevice`, interactive rebind flow | Bidirectional command & display |
| HUD Palette, `>= 16 px` floor, Colorblind Cues | [art-bible.md](file:///E:/MOTO-VERSE/design/art/art-bible.md) | Sections `4.4`, `4.5`, `7.1`, `7.2`, `7.3` | Visual & UX standard |
| `UIDocument`, `MotoVerse.UI.asmdef`, banned UGUI | [UNITY_6_TECHNICAL_BLUEPRINT.md](file:///E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md) | UI Toolkit pipeline, zero-GC & `.asmdef` rules | Technical guardrail |

---

## Acceptance Criteria

- [ ] **Read-Only UI Compliance (`ui-code.md`):** Code inspection & `.asmdef` verify `MotoVerse.UI` never mutates Physics, Economy, or Garage state directly—all mutations dispatch through `IEventBus` commands.
- [ ] **Zero-GC Gameplay HUD:** Unity Profiler PlayMode test during 60 seconds of active riding (`1920×1080 @ 60 FPS`) records `0 B` per-frame managed string/UI GC allocations when speed/gear values hold steady, and zero `Q<>()` calls in `Update()`.
- [ ] **Typography & Resolution Scaling:** Automated/manual layout verification at `1280×720`, `1920×1080`, and `3840×2160` confirms zero clipped localized text, center `60%` viewport unobstructed, and computed font size `>= 16 px` at `1080p`.
- [ ] **Zero Color-Only Cues & Photosensitivity:** Inspection of all HUD/menu UXMLs confirms mandatory non-color glyphs (`▲`, `▼`, `✕`, `+`/`-`, inverted `ABS/TCS/EBS` pills, `"LOW FUEL"` icon+text), functional Colorblind modes, and warning flashes clamped `<= 2.5 Hz` (with Steady Glow override).
- [ ] **Full Dual-Input Navigation:** Every Main Menu, Pause, Settings, Rebind, and Garage screen is 100% operable using Keyboard-only, Gamepad-only, and Mouse-only with visible `#3DA9DC` + `#F4F7FA` focus rings.
- [ ] **Zero Banned UI APIs:** Static scan confirms zero `UnityEngine.UI` (`Canvas`, `Text`, `Image`) or `OnGUI` usage in runtime UI scripts.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
| :--- | :--- | :--- | :--- |
| Should the `200×200 px` circular minimap render via a pre-baked vector/USS spline mesh or a lightweight orthographic `RenderTexture`? | Lead Programmer / Technical Artist | Before Phase 2 Prototype | Proposed: Lightweight UI Toolkit `MeshGenerationContext` vector spline renderer to avoid extra camera draw calls. |
| Should `Clean/Photo HUD` toggle cycle `Full → Minimal (Speed+Gear only) → Off` or strictly `Full ↔ Off`? | UX Designer | Before Vertical Slice | Proposed: 3-state cycle (`Full → Minimal → Off`) bound to `F10` / `Hold D-Pad Down`. |
