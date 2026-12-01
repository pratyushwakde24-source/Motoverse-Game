# MOTO-VERSE — HUD Responsive & UI Toolkit Specification

**Owner:** Agent B — HUD & UI Toolkit Lead  
**Engine:** Unity 6.3 LTS (URP 17.3) — UI Toolkit (`UIDocument`, UXML, USS)  
**Source Files:**
- `Assets/MotoVerse/UI/MotoHud.uxml`
- `Assets/MotoVerse/UI/MotoHud.uss`
- `Assets/MotoVerse/Scripts/UI/MotoHudPresenter.cs`
- `Assets/MotoVerse/Scripts/UI/HudResponsiveLayoutMath.cs`
- `Assets/MotoVerse/Scripts/UI/HudTelemetryMath.cs`
- `Assets/MotoVerse/Scripts/UI/HudConfigSO.cs`

---

## 1. UXML Element Name Contracts

All element `name` attributes in `MotoHud.uxml` are queried once in `MotoHudPresenter.BindVisualTree()` and cached. **Do not rename these elements** without updating `MotoHudPresenter.cs`:

| Element Name | Element Type | Purpose |
|---|---|---|
| `hud-root` | `VisualElement` | Root container; receives scale, colorblind, motion, and responsive layout USS classes. |
| `top-left-cluster` | `VisualElement` | Container for debug toggle button and telemetry drawer. |
| `debug-toggle-btn` | `Button` | Focusable toggle for the physics telemetry drawer (`[F3]`). |
| `debug-panel` | `VisualElement` | Collapsible physics telemetry drawer (`debug-panel--hidden`). |
| `dbg-title` | `Label` | Debug drawer header label. |
| `dbg-lean-key` / `dbg-lean-val` | `Label` | Current lean angle row. |
| `dbg-target-lean-key` / `dbg-target-lean-val` | `Label` | Target lean angle row. |
| `dbg-slip-key` / `dbg-slip-val` | `Label` | Rear tire slip ratio row. |
| `dbg-susp-key` / `dbg-susp-val` | `Label` | Front/rear suspension compression row. |
| `dbg-fz-key` / `dbg-fz-val` | `Label` | Front/rear normal load (N) row. |
| `dbg-state-badges` | `VisualElement` | Container for `dbg-grounded-badge` and `dbg-wheelie-badge`. |
| `dbg-grounded-badge` | `Label` | Grounded / airborne state pill. |
| `dbg-wheelie-badge` | `Label` | Wheelie / level state pill. |
| `telemetry-cluster` | `VisualElement` | Primary rider HUD cluster (tachometer, speed, gear, RPM bar, assist pills). |
| `tach-container` | `VisualElement` | Wrapper for radial tachometer arc and center readout. |
| `tach-arc` | `RadialTachometerElement` | Custom `VisualElement` drawing the radial RPM arc. |
| `tach-center` | `VisualElement` | Center digital readout stack inside the tachometer arc. |
| `speed-value` | `Label` | Integer speed readout (zero-GC pre-allocated lookup `0..399`). |
| `speed-unit` | `Label` | Speed unit label (`KM/H`). |
| `gear-value` | `Label` | Gear indicator (`N`, `1`–`6`). |
| `shift-up-glyph` | `Label` | Redline shift-up indicator (`▲`), toggled via `shift-up-glyph--hidden`. |
| `rpm-value` | `Label` | Numeric RPM readout (50 RPM step buckets, zero-GC). |
| `rpm-unit` | `Label` | RPM unit label (`RPM`). |
| `rpm-bar-track` | `VisualElement` | Linear RPM bar background track. |
| `rpm-bar-fill` | `VisualElement` | Linear RPM bar fill scaled via `StyleScale` (`rpm-zone-warn`, `rpm-zone-redline`). |
| `assist-row` | `VisualElement` | Horizontal container for electronic rider aid pills. |
| `badge-abs` | `Label` | ABS status pill. |
| `badge-tcs` | `Label` | TCS status pill. |
| `badge-ebs` | `Label` | EBS status pill. |

---

## 2. Responsive Layout Profiles & USS Classes

`HudResponsiveLayoutMath.ComputeProfile(int screenW, int screenH)` classifies the viewport with zero allocations. `MotoHudPresenter.Update()` checks `Screen.width` / `Screen.height` before telemetry updates and swaps USS classes on `hud-root` via `EnableInClassList` only when the profile changes.

| `HudResponsiveProfile` | USS Class | Classification Rule | Layout Behavior |
|---|---|---|---|
| `Desktop16x9` | `layout-desktop` | Landscape (`W >= H`), `aspect < 2.05`, `W >= 1280` and `H >= 700` (e.g. `1920x1080`) | Default `24px` padding; `telemetry-cluster` anchored bottom-right (`right: 24px; bottom: 24px; width: 280px`). Default class on `hud-root` in `MotoHud.uxml`. |
| `Ultrawide21x9` | `layout-ultrawide` | Landscape (`W >= H`), `aspect >= 2.05` (e.g. `2560x1080`, `3440x1440`) | `24px 64px` horizontal padding; `telemetry-cluster` inset `right: 64px; bottom: 24px` to keep primary cluster within ergonomic peripheral FOV. |
| `MobileLandscape` | `layout-mobile-landscape` | Landscape (`W >= H`), `aspect < 2.05`, and (`W <= 1279` or `H <= 699`) (e.g. `960x540`) | Compact HUD (`NeedsCompactHud == true`). `telemetry-cluster` centered at bottom (`left: 50%; translate: -50% 0; width: 220px; bottom: 12px`), smaller `tach-container` (`180x150`), reduced speed/gear font sizes. |
| `MobilePortrait` | `layout-mobile-portrait` | Portrait (`H > W`, e.g. `1080x1920`) | Compact HUD (`NeedsCompactHud == true`). Vertical stack (`padding: 48px 16px 24px 16px`); `telemetry-cluster` switches to `position: relative`, centered at bottom with `max-width: 320px`. |

---

## 3. Mobile Touch-Zone Clearance

In `.layout-mobile-landscape`:
- `hud-root` applies `padding: 12px 20%;` so top-level flow elements stay clear of the outer **20% left** and **20% right** screen edges reserved for mobile thumb controls (steering / lean left, throttle / brake right).
- `.telemetry-cluster` is `220px` wide and horizontally centered (`left: 50%; translate: -50% 0`), leaving the left and right 20% touch zones completely unobstructed.
- All non-interactive HUD elements use `picking-mode="Ignore"` so touch input passes through to gameplay/touch controls.

---

## 4. Safe-Area Rules

`HudResponsiveLayoutMath.GetSafeAreaTopFraction(HudResponsiveProfile profile, float safeAreaTop, float screenH)`:
- Returns `0f` if `screenH <= 0f` or `safeAreaTop <= 0f`.
- Otherwise returns `Mathf.Clamp01(safeAreaTop / screenH)`, representing the normalized top-inset fraction for notches, Dynamic Island, or status bars.
- `.layout-mobile-portrait` provides a `48px` top padding baseline to clear standard mobile status bars when no additional dynamic inset is applied.

---

## 5. Colorblind Modes & Accessibility

Configured via `MotoHudPresenter.SetAccessibility(...)` and `HudConfigSO`:
- **HUD Scale:** `hud-scale-100`, `hud-scale-115`, `hud-scale-130` (scales `.telemetry-cluster` from `transform-origin: right bottom` or `center bottom`).
- **Reduce Motion:** `reduce-motion` sets `transition-duration: 0ms` on `.debug-panel`; `steadyGlowEnabled` disables warning flash oscillation.
- **Photosensitivity Flash Clamp:** `HudTelemetryMath.EvaluateWarningFlashOn` clamps flash frequency to `[0.1, 2.5] Hz`.
- **Colorblind Palettes (USS CSS Custom Properties on `hud-root`):**

| Mode | USS Class | `--mv-accent-cyan` | `--mv-warn-amber` | `--mv-danger-red` | `--mv-ok-green` |
|---|---|---|---|---|---|
| `None` | `cb-none` | `#3DA9DC` | `#F5A623` | `#FF2E3B` | `#1FC765` |
| `Deuteranopia` | `cb-deuteranopia` | `#3DA9DC` | `#F4F7FA` | `#FF6B00` | `#3DA9DC` |
| `Protanopia` | `cb-protanopia` | `#3DA9DC` | `#F4F7FA` | `#FF6B00` | `#3DA9DC` |
| `Tritanopia` | `cb-tritanopia` | `#2EE59D` | `#FF7B9C` | `#FF2E3B` | `#1FC765` |

---

## 6. ABS / TCS / EBS Assist Pill States & Zero-GC Policy

Each assist pill (`badge-abs`, `badge-tcs`, `badge-ebs`) represents 3 discrete states:

| State | Meaning | USS Class | Glyph Prefix | Pre-cached Default Strings |
|---|---|---|---|---|
| `0` | Off / Disabled (`AssistLevel <= 0.01`) | `assist-pill--off` | `○` | `"○ ABS"`, `"○ TCS"`, `"○ EBS"` |
| `1` | Armed (Enabled, not intervening) | `assist-pill--armed` | `●` | `"● ABS"`, `"● TCS"`, `"● EBS"` |
| `2` | Intervening (Active & flash phase ON) | `assist-pill--intervening` | `▲` | `"▲ ABS"`, `"▲ TCS"`, `"▲ EBS"` |

**Zero-GC Guarantee:**
- `HudTelemetryMath.PopulateAssistPillCache` pre-populates 3-element `string[]` caches per badge during `BindVisualTree()` (reusing static interned arrays for `"ABS"`, `"TCS"`, `"EBS"`).
- `MotoHudPresenter.Update()` performs **0 B** of managed heap allocations during steady-state gameplay, state transitions of speed/gear/RPM/assist pills, and responsive profile checks.
