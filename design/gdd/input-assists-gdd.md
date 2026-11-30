# Input & Assists (ABS/TCS/EBS)

> **Status**: Designed
> **Author**: Game Designer & UX Designer Agents
> **Last Updated**: 2026-11-12
> **Last Verified**: 2026-11-12
> **Implements Pillar**: Authentic Visceral Motorcycle Feel & Accessible Mastery

---

## Summary

The Input & Assists (ABS/TCS/EBS) system is the Foundation-layer bridge between player hardware (`com.unity.inputsystem` v1.11+) and the motorcycle simulation. It captures raw gamepad, keyboard/mouse, and steering-wheel/pedal inputs across strictly isolated Action Maps (`Riding`, `UI`, `GarageOrbit`), shapes analog triggers and thumbsticks with deadzones, power curves, and speed-sensitive attenuation, applies progressive attack/release smoothing for digital keyboard keys, manages interactive control rebinding, and packages player-selected rider-aid levels (`ABS`, `TCS`, `EBS`, `Stability Assist`) into immutable `BikeControlFrame` and `AssistPreset` contracts for `Motorcycle Physics` without creating circular assembly dependencies.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None` *(consumed by `Motorcycle Physics`, `Camera System`, `Rider IK & Animation`, `UI Toolkit HUD/Menus`, `Save Persistence`)*

---

## Overview

Riding a two-wheeled motorcycle at 150+ km/h demands razor-sharp micro-adjustments on corner entry and forgiving, predictable modulation on wet asphalt—whether the player is using an analog DualSense/Xbox controller or a digital WASD keyboard. Input & Assists normalizes all supported input devices into a deterministic, device-agnostic `BikeControlFrame` every update/fixed tick while exposing four independent electronic rider aids (`ABS`, `TCS`, `EBS`, `Stability Assist`) bundled into curated `AssistPreset` profiles. By placing input shaping and preset configuration in `MotoVerse.Input` (referencing only `MotoVerse.Core`) and executing closed-loop wheel-slip/pitch intervention inside `MotoVerse.Physics` via `IAssistModulator`, the architecture guarantees zero circular dependencies, zero legacy `UnityEngine.Input` calls, and immediate haptic/HUD feedback when electronic aids intervene.

---

## Player Fantasy

The player should feel **effortless, surgical command over a 200+ kg machine**—able to dial in as much or as little electronic safety net as matches their skill and mood (MDA Aesthetics: **Sensation**, **Challenge**, **Autonomy**, **Competence**):

- **Precision Cornering (Competence & Flow):** Gently tipping a thumbstick or feathering a keyboard tap smoothly initiates countersteer lean without nervous twitching at 240 km/h, while trail-braking deep into a hairpin feels linear and controllable on analog triggers.
- **Electronic Safety Net vs. Raw Mechanical Edge (Autonomy):** Beginners can ride wet night city streets (`REF-06`) with `ABS`, `TCS`, and `Stability Assist` catching sudden slides, while veterans can drop to `Pro Sim` (`0.0` assists) to pull clutch-kick power wheelies, lock the rear tyre into hairpins, and tame raw 14,500 RPM torque by hand.
- **Tactile Feedback (Sensation):** When `ABS` pulses the front caliper or `TCS` trims rear wheelspin over a wet kerb, the player feels crisp trigger/rumble pulses synchronized with the HUD warning lamp and audio chatter.

---

## Detailed Design

### Core Rules

1. **Unity Input System Exclusivity (`com.unity.inputsystem` v1.11+):**
   - All hardware polling uses a generated C# wrapper (`MotoInputActions`) compiled from `Assets/MotoVerse/Settings/MotoInputActions.inputactions`.
   - Legacy `UnityEngine.Input.*` APIs are **strictly prohibited** across all runtime assemblies.
   - `MotoVerse.Input` publishes a read-only `BikeControlFrame` struct and current `AssistPreset` struct into `MotoVerse.Core` contracts each frame/fixed tick.

2. **Three Strictly Isolated Action Maps:**
   - **`Riding` Action Map:** Active only during unpaused gameplay (`FreeRide`, `Mission`, `CircuitRace`). Contains:
     - `Steer` (1D Axis, `-1.0` Left to `+1.0` Right)
     - `Throttle` (1D Axis, `0.0` to `1.0`)
     - `FrontBrake` (1D Axis, `0.0` to `1.0`)
     - `RearBrake` (1D Axis, `0.0` to `1.0`)
     - `Clutch` (1D Axis, `0.0` Engaged to `1.0` Pulled; digital fallback snaps to `1.0` with `0.08 s` smooth release)
     - `ShiftUp` / `ShiftDown` (Button, rising-edge buffered for `100 ms` across `FixedUpdate`)
     - `RiderTuck` (Button / Hold Axis `0.0`–`1.0`, toggles or holds aerodynamic tank tuck)
     - `CameraSwitch` (Button, cycles Chase Far → Chase Near → Helmet Visor → Tank)
     - `LookBack` (Button, rear-view snap)
     - `HeadlightFlash` / `Horn` (Button, contextual city/traffic cue)
     - `RespawnReset` (Button, hold `0.8 s` to reset upright on nearest road spline)
     - `Pause` (Button, transitions Action Map from `Riding` → `UI`)
   - **`UI` Action Map:** Active in Main Menu, Pause Menu, Settings, and Modal Dialogs. Contains `Navigate` (2D Vector), `Submit`, `Cancel`, `Point`, `Click`, `ScrollWheel`, `TabPrev`, `TabNext`. When `UI` is active, `Riding` is disabled and `BikeControlFrame` zeros out (`throttle = 0`, `steer = 0`, `frontBrake = 0`, `rearBrake = 0`) so menu navigation never leaks inputs to the motorcycle.
   - **`GarageOrbit` Action Map:** Active in `3D Garage & Upgrades` (`Garage_PitBay`). Contains `OrbitCamera` (2D Vector), `ZoomCamera` (1D Axis), `RevEngineDemo` (Button, stationary showroom rev), `ToggleLights` (Button), and `BackToMenu` (Button), alongside `UI` navigation for part lists.

3. **Device Detection & Seamless Hot-Switching:**
   - The system tracks `ActiveInputDevice` (`KeyboardMouse` vs `Gamepad`) automatically on the last non-deadzone input event, emitting an `OnInputDeviceChanged` event via `IEventBus` so HUD control hints swap glyphs (`[W/S]` vs `[RT/LT]`) within 1 frame without requiring a menu toggle.

4. **Analog Shaping vs. Keyboard Progressive Smoothing:**
   - **Gamepad / Analog Pedals:** Raw stick `x_raw` passes through radial/axial deadzone (`dz_steer`), non-linear power curve (`gamma_steer`), and speed-dependent steering ceiling attenuation (`atten(v)`) so full stick deflection at `220 km/h` requests smooth, controlled lean rates rather than violent snap-overs. Triggers (`Throttle`, `FrontBrake`, `RearBrake`) apply trigger deadzone (`dz_trigger`) and optional exponential curve (`gamma_brake`, `gamma_throttle`).
   - **Keyboard (Digital `0` or `1`):** Digital inputs pass through an asymmetric attack/release integrator (`r_attack`, `r_release`) in `Update`/`FixedUpdate` before entering the speed-attenuation stage. Releasing a steer key returns toward `0.0` faster than initial turn-in (`r_steer_release > r_steer_attack`) so countersteering corrections feel crisp and never mushy.
   - **Opposite-Key Cancellation (SOCD):** Pressing `SteerLeft` + `SteerRight` simultaneously resolves to `0.0` (neutral) or last-input priority (configurable; default: **Neutral `0.0`**).

5. **Optional Unified Braking & Auto-Shift Accessibility:**
   - **Unified Braking (`unifiedBraking = true`):** Pressing `FrontBrake` automatically blends proportional rear brake (`u_brake_r = max(u_brake_r_raw, k_unified_rear * u_brake_f)`), allowing one-trigger braking on casual/accessibility presets while preserving manual independent rear trail-braking when `unifiedBraking = false`.
   - **Auto-Shift (`autoShift = true`):** Dispatches `shiftUp` when `RPM >= 0.94 * RPM_max` (with `0.35 s` cooldown) and `shiftDown` when `RPM <= 0.38 * RPM_max` in Gears `2–6`. Manual `ShiftUp`/`ShiftDown` inputs always override immediately.

6. **Assist Preset Architecture (`AssistPreset`):**
   - Exposes four continuous/stepped levels (`0.0–1.0` or discrete `0/1/2/3` mapped to normalized scalars) inside `AssistPreset`:
     - `absLevel` (`Off = 0.0`, `Sport = 0.5`, `Full = 1.0`) — Anti-lock Braking System & anti-stoppie front-brake modulation.
     - `tcsLevel` (`Off = 0.0`, `Sport = 0.5`, `Rain/Full = 1.0`) — Traction Control System & anti-wheelie torque cut.
     - `ebsLevel` (`Off = 0.0`, `Low = 0.5`, `High = 1.0`) — Engine Brake Control preventing rear wheel lock on aggressive downshifts.
     - `stabilityLevel` (`0.0` Pro Sim to `1.0` Beginner) — Counter-yaw and roll-rate damping scale passed to `Motorcycle Physics`.
   - **Curated Presets:**

| Preset Name | `absLevel` | `tcsLevel` | `ebsLevel` | `stabilityLevel` | `unifiedBraking` | `autoShift` | Target Player |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| **Beginner (Street Safe)** | `1.0` (Full) | `1.0` (Full) | `1.0` (High) | `1.00` | `true` | `true` | First-time riders, keyboard casual play |
| **Standard (Sport)** *(Default)* | `1.0` (Full) | `0.5` (Sport) | `0.5` (Low) | `0.65` | `false` | `false` | Core MOTO VERSE balance—authentic lean with fair slide catch |
| **Track (Pro)** | `0.5` (Sport) | `0.25` (Track) | `0.25` (Low) | `0.25` | `false` | `false` | Circuit time-attackers wanting trail-brake & exit drift |
| **Pro Sim (Raw)** | `0.0` (Off) | `0.0` (Off) | `0.0` (Off) | `0.00` | `false` | `false` | Sim purists; full wheelies, stoppies, and manual slip control |
| **Custom** | User `0.0–1.0` | User `0.0–1.0` | User `0.0–1.0` | User `0.0–1.0` | User bool | User bool | Any manual slider adjustment switches preset label to `Custom` |

7. **Full Interactive Rebinding:**
   - Supports per-action rebinding for both Keyboard+Mouse and Gamepad bindings via `InputActionRebindingExtensions.PerformInteractiveRebinding()`.
   - Blocks reserved system keys (`Escape`, `F12` screenshot) and detects binding conflicts within the same Action Map, prompting the user to **Swap** or **Cancel**.
   - Rebind overrides serialize as JSON strings (`SaveBindingOverridesAsJson()`) through `Save Persistence`.

8. **Closed-Loop Haptics & Trigger Feedback:**
   - `Input & Assists` subscribes to `BikeTelemetrySnapshot` updates and drives controller dual-motor rumble (`lowFreq`, `highFreq`) for `absActive`, `tcsActive`, `ebsActive`, kerb/suspension bottoming impacts, and `rpmNormalized >= 0.92` redline vibration, scaled by user `hapticIntensity` (`0.0–1.0`).

---

### States and Transitions

| State | Entry Condition | Exit Condition | Behavior |
| :--- | :--- | :--- | :--- |
| **Disabled (Boot)** | App startup before `MotoVerse.Bootstrap` initializes `InputService` | `Bootstrap` loads saved bindings & `AssistPreset` | All Action Maps disabled; outputs zeroed `BikeControlFrame`. |
| **RidingActive** | Scene enters gameplay & unpaused | `Pause` pressed, `Crashed` input-lock, or Garage/Menu entered | `Riding` map enabled; `UI` & `GarageOrbit` disabled; full analog/keyboard shaping & `BikeControlFrame` emission active. |
| **InputLocked (Crash / Countdown)** | `BikeTelemetrySnapshot.isCrashed == true` or Race Start Gantry countdown (`3-2-1`) | Respawn completes or Gantry `GO` fires | `Riding` steering/throttle/brake inputs suppressed (`0.0`); `Throttle` allowed *only* for stationary launch revving during Race Countdown (`clutch` held). |
| **MenuUIActive** | Pause pressed, Main Menu, Settings, or Modal opened | Resume / Back to Gameplay | `UI` map enabled; `Riding` disabled; `BikeControlFrame` smoothly zeroes over `0.05 s` and haptics stop immediately. |
| **GarageOrbitActive** | Player enters `3D Garage & Upgrades` bay | Exit Garage to World/Menu | `GarageOrbit` + `UI` maps enabled; `Riding` disabled; `RevEngineDemo` triggers stationary audio/tach rev without moving chassis. |
| **RebindingCapture** | Player clicks "Rebind" on a control row in Settings | Valid key/button pressed, conflict resolved, or `Cancel` (`Esc` / `2.0 s` timeout) | All Action Maps paused; `PerformInteractiveRebinding` listens exclusively for target device class; validates conflicts before committing. |

---

### Interactions with Other Systems

| Connected System | Direction | Interface & Data Contract | Responsibility |
| :--- | :--- | :--- | :--- |
| **Motorcycle Physics** | Input → Physics | `BikeControlFrame` (`steer`, `throttle`, `frontBrake`, `rearBrake`, `clutch`, `shiftUp`, `shiftDown`, `tuck`) + `AssistPreset` (`absLevel`, `tcsLevel`, `ebsLevel`, `stabilityLevel`) | Input shapes raw sticks/keys/triggers; Physics executes closed-loop `IAssistModulator` slip/pitch clamping. |
| **Motorcycle Physics** | Physics → Input | `BikeTelemetrySnapshot` (`speedMs`, `rpmNormalized`, `absActive`, `tcsActive`, `ebsActive`, `suspVelFront`, `surfaceId`, `isCrashed`) | Input uses `speedMs` for high-speed steering attenuation, `isCrashed` for input lock, and assist flags for controller haptics. |
| **Camera System** | Input → Camera | `CameraSwitch`, `LookBack`, `GarageOrbit` (`OrbitCamera`, `ZoomCamera`) via `IEventBus` | Triggers camera rig transitions and 3D Garage orbital look without coupling Camera to raw device APIs. |
| **Rider IK & Animation** | Input → Rider IK | `BikeControlFrame.tuck`, `steer`, `frontBrake`, `clutch` | Drives tuck posture blend, handlebar steer rotation, and brake/clutch finger lever pull (`REF-02`). |
| **UI Toolkit HUD/Menus** | Input ↔ UI | `UI` Action Map events + `ActiveInputDevice` + `AssistPreset` read-only ViewModel + Rebind commands via `IEventBus` | UI displays active preset/bindings and dispatches preset-change or rebind commands back to `MotoVerse.Input`. |
| **Save Persistence** | Input ↔ Persistence | `InputSettingsDTO` (`bindingOverridesJson`, `assistPreset`, `steerSensitivity`, `deadzone`, `hapticIntensity`, `unifiedBraking`, `autoShift`) | Persists custom bindings and assist preferences across sessions. |

---

## Formulas

> **Unit Convention:** Normalized control axes operate in `[-1.0, +1.0]` (steering) or `[0.0, 1.0]` (throttle, brakes, clutch). Speed attenuation uses `v` in `m/s` (`km/h / 3.6`).

### 1. Analog Stick Deadzone, Power Curve & High-Speed Attenuation

```
// 1. Axial Deadzone Remap
x_dz = (abs(x_raw) <= dz_steer) ? 0.0 : sign(x_raw) * ((abs(x_raw) - dz_steer) / (1.0 - dz_steer))

// 2. Non-Linear Power Sensitivity Curve
x_curved = sign(x_dz) * pow(abs(x_dz), gamma_steer)

// 3. Speed-Dependent Steering Attenuation (prevents twitchy snap-lean at 200+ km/h)
t_v        = clamp((v - v_atten_start) / (v_atten_end - v_atten_start), 0.0, 1.0)
k_v_atten  = lerp(1.0, k_atten_min, t_v * t_v * (3.0 - 2.0 * t_v))

u_steer_analog = clamp(x_curved * k_v_atten, -1.0, 1.0)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `x_raw` | float | `-1.0 – +1.0` | `InputAction` (`Steer`) | Raw thumbstick X axis |
| `dz_steer` | float | `0.02 – 0.20` | `InputSettingsSO` | Inner stick deadzone (default `0.08`) |
| `gamma_steer` | float | `1.00 – 2.20` | `InputSettingsSO` | Power-curve exponent (default `1.35`, matches `motorcycle-physics-gdd.md`) |
| `v` | float | `0.0 – 95.0 m/s` | `BikeTelemetrySnapshot` | Current bike speed (`m/s`) |
| `v_atten_start`, `v_atten_end` | float | `15.0 m/s`, `75.0 m/s` | `InputSettingsSO` | Speed range (`54–270 km/h`) over which max steering authority tapers |
| `k_atten_min` | float | `0.55 – 0.90` | `InputSettingsSO` | Minimum high-speed steering authority scale (default `0.72`) |

- **Expected output range:** `u_steer_analog` in `[-1.0, +1.0]`.
- **Edge case:** If `dz_steer >= 0.95`, clamp `dz_steer` to `0.50` to prevent division by zero or dead stick.
- **Worked Example (Highway cornering at `v = 45.0 m/s` = `162 km/h`, `x_raw = +0.54`, `dz_steer = 0.08`, `gamma_steer = 1.35`, `v_atten_start = 15.0`, `v_atten_end = 75.0`, `k_atten_min = 0.72`):**
  - `x_dz = (0.54 - 0.08) / (1.0 - 0.08) = 0.46 / 0.92 = +0.500`.
  - `x_curved = 0.500 ^ 1.35 = +0.3923`.
  - `t_v = (45.0 - 15.0) / (75.0 - 15.0) = 30.0 / 60.0 = 0.500`.
  - Smoothstep: `0.5^2 * (3 - 2 * 0.5) = 0.25 * 2.0 = 0.500`.
  - `k_v_atten = lerp(1.0, 0.72, 0.500) = 0.860`.
  - `u_steer_analog = +0.3923 * 0.860 = +0.337` (requests a smooth ~34% target lean angle rather than an abrupt twitch).

---

### 2. Keyboard Progressive Smoothing (Digital-to-Analog Integrator)

```
// Target digital input: x_key in {-1.0, 0.0, +1.0}
if (x_key == 0.0 or sign(x_key) != sign(u_steer_kb)):
    rate = r_steer_release     // Fast return to center / counter-correction
else:
    rate = r_steer_attack * lerp(1.0, k_kb_speed_scale, t_v)

max_step   = rate * dt
u_steer_kb = moveTowards(u_steer_kb, x_key * k_v_atten, max_step)

// Throttle / Brake digital smoothing (x_tb in {0.0, 1.0})
rate_tb    = (x_tb > u_tb_kb) ? r_tb_attack : r_tb_release
u_tb_kb    = moveTowards(u_tb_kb, x_tb, rate_tb * dt)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `x_key` | float | `-1, 0, +1` | `Keyboard` bindings | Net digital steer (`Right - Left`) |
| `r_steer_attack` | float | `2.0 – 5.5 /s` | `InputSettingsSO` | Keyboard steer ramp-in speed (default `3.4 /s`, ~`0.29 s` full lock) |
| `r_steer_release` | float | `4.0 – 9.0 /s` | `InputSettingsSO` | Keyboard center-return / countersteer speed (default `6.0 /s`) |
| `k_kb_speed_scale` | float | `0.45 – 0.85` | `InputSettingsSO` | Slows keyboard ramp at high speed (default `0.60`) |
| `r_tb_attack`, `r_tb_release` | float | `3.5–8.0 /s`, `6.0–12.0 /s` | `InputSettingsSO` | Throttle/brake keyboard ramp rates (default `5.0 /s` attack, `9.0 /s` release) |

- **Expected output range:** `u_steer_kb` in `[-1.0, +1.0]`; `u_tb_kb` in `[0.0, 1.0]`.
- **Edge case:** `dt` clamped to `<= 0.05 s` so frame hitches never jump `u_steer_kb` instantaneously.
- **Worked Example (Player taps `D` for `0.10 s` from `0.0` at `v = 15.0 m/s`, `t_v = 0.0`, `k_v_atten = 1.0`, `r_steer_attack = 3.4 /s`, `dt = 0.01667 s` per frame for 6 frames):**
  - Per frame step: `3.4 * 0.01667 = 0.0567`.
  - After 6 frames (`0.10 s`): `u_steer_kb = 6 * 0.0567 = +0.340` (~`15.3°` lean on a `45°` Street bike—smooth, controllable urban lane change).
  - Releasing `D`: `r_steer_release = 6.0 /s` → `0.100` per frame → returns to `0.0` in `3.4` frames (`~57 ms`).

---

### 3. Trigger Shaping & Unified Braking Split

```
t_dz   = (u_raw <= dz_trigger) ? 0.0 : (u_raw - dz_trigger) / (1.0 - dz_trigger)
u_trig = pow(clamp(t_dz, 0.0, 1.0), gamma_trig)

if (unifiedBraking):
    u_brake_f = u_trig_front
    u_brake_r = max(u_trig_rear, k_unified_rear * u_trig_front)
else:
    u_brake_f = u_trig_front
    u_brake_r = u_trig_rear
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `dz_trigger` | float | `0.00 – 0.15` | `InputSettingsSO` | Trigger deadzone (default `0.04`) |
| `gamma_trig` | float | `0.85 – 1.50` | `InputSettingsSO` | Trigger curve (`1.0` linear throttle, `1.15` progressive brake) |
| `k_unified_rear` | float | `0.30 – 0.65` | `AssistPreset` | Proportion of front brake applied to rear in Unified Braking mode (default `0.45`) |

- **Expected output range:** `u_brake_f`, `u_brake_r` in `[0.0, 1.0]`.
- **Worked Example (`u_raw = 0.616` on `FrontBrake`, `dz_trigger = 0.04`, `gamma_trig = 1.15`, `unifiedBraking = true`, `k_unified_rear = 0.45`, `u_trig_rear = 0.0`):**
  - `t_dz = (0.616 - 0.04) / 0.96 = 0.600`.
  - `u_brake_f = 0.600 ^ 1.15 = 0.556`.
  - `u_brake_r = max(0.0, 0.45 * 0.556) = 0.250`.

---

### 4. Haptic Feedback Intensity Mapping

```
h_abs  = absActive ? (0.45 + 0.35 * sin_pulse(20 Hz)) : 0.0
h_tcs  = tcsActive ? 0.30 : 0.0
h_red  = (rpmNormalized >= 0.92) ? 0.15 * ((rpmNormalized - 0.92) / 0.08) : 0.0

rumble_low  = clamp(hapticIntensity * (h_abs * 0.8 + h_tcs * 0.6 + h_bump), 0.0, 1.0)
rumble_high = clamp(hapticIntensity * (h_abs + h_red + h_surface), 0.0, 1.0)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `hapticIntensity` | float | `0.0 – 1.0` | `InputSettingsSO` | Global player haptic slider (default `0.80`) |
| `absActive`, `tcsActive` | bool | `true / false` | `BikeTelemetrySnapshot` | Live intervention flags from `Motorcycle Physics` |
| `rpmNormalized` | float | `0.0 – 1.0` | `BikeTelemetrySnapshot` | `RPM / RPM_max` |

- **Expected output range:** `rumble_low`, `rumble_high` in `[0.0, 1.0]`.
- **Worked Example (`absActive = true`, `sin_pulse = 1.0`, `tcsActive = false`, `rpmNormalized = 0.70`, `h_bump = 0.0`, `h_surface = 0.05`, `hapticIntensity = 0.80`):**
  - `h_abs = 0.45 + 0.35 = 0.80`, `h_tcs = 0.0`, `h_red = 0.0`.
  - `rumble_low = 0.80 * (0.80 * 0.8) = 0.512`.
  - `rumble_high = 0.80 * (0.80 + 0.05) = 0.680`.

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
| :--- | :--- | :--- |
| **Controller disconnected mid-ride** | Immediately detects `InputDeviceChange.Disconnected`; zeroes `BikeControlFrame` throttle/steer and triggers `Pause` action map + non-blocking "Controller Disconnected" modal in `UI Toolkit` (unless Keyboard input is pressed to continue). | Prevents the bike from driving into a wall or cliff at 180 km/h if a battery dies. |
| **Simultaneous Keyboard + Gamepad input** | Last non-deadzone device wins per frame; inactive device does not overwrite `BikeControlFrame` with `0.0`. | Allows seamless hot-switching without fighting stick drift vs resting keyboard. |
| **Opening Pause Menu while holding full lean & throttle** | Switching `Riding` → `UI` immediately zeroes `BikeControlFrame`; on Resume, `u_steer_kb` resets to `0.0` and analog inputs sample fresh live state. | Prevents unintended steering spikes or stuck throttle on unpause. |
| **Rebinding a key already bound in `Riding` map** | Conflict detector flags the existing action, disables saving until player chooses **Swap Bindings** or **Cancel**, and never leaves an essential action (`SteerLeft/Right`, `Throttle`, `FrontBrake`, `Pause`) unbound. | Guarantees the player can never soft-lock controls. |
| **Rapid ShiftUp/ShiftDown double-tap** | Rising-edge input buffer (`100 ms` window) queues at most 1 pending shift per `FixedUpdate` tick, discarding spam beyond 1 queued shift. | Prevents accidental 6th-to-1st money-shifts from controller bounce. |
| **Alt-Tab / Window Focus Lost** | `Application.focusChanged(false)` zeroes `BikeControlFrame`, silences controller haptics (`SetMotorSpeeds(0, 0)`), and requests Pause via `IEventBus`. | Prevents stuck motor rumble on desk and runaway bikes while alt-tabbed. |

---

## Dependencies

| System | Direction | Nature of Dependency |
| :--- | :--- | :--- |
| **Motorcycle Physics** | Physics depends on Input | Consumes `BikeControlFrame` & `AssistPreset`; returns `BikeTelemetrySnapshot` (`speedMs`, `absActive`, `tcsActive`, `ebsActive`, `isCrashed`). |
| **Camera System** | Camera depends on Input | Consumes `CameraSwitch`, `LookBack`, and `GarageOrbit` camera actions via `IEventBus`. |
| **Rider IK & Animation** | Rider IK depends on Input | Reads `BikeControlFrame.tuck`, `steer`, `frontBrake`, `clutch` for lever finger & posture blending. |
| **UI Toolkit HUD/Menus** | UI depends on Input | Consumes `UI` Action Map, `ActiveInputDevice` glyphs, and `AssistPreset` state; dispatches rebind & preset-change commands. |
| **Save Persistence** | Input depends on Persistence *(via DTO)* | Serializes/deserializes `InputSettingsDTO` (`bindingOverridesJson`, `AssistPreset`, sensitivity/deadzone knobs). |

---

## Tuning Knobs

All tuning knobs live in `Assets/MotoVerse/Settings/InputSettingsSO.asset` (`ScriptableObject`) and user-overridable `InputSettingsDTO`.

### Feel Knobs (Responsiveness & Smoothing)

| Parameter | SO Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `dz_steer` | `steerDeadzone` | `0.08` | `0.02 – 0.20` | Ignores more stick drift; wider center dead spot | Tighter center response; risks stick-drift wobble | Standard tolerance for worn Hall/potentiometer sticks. |
| `gamma_steer` | `steerExponent` | `1.35` | `1.00 – 2.20` | Finer micro-lean precision near center | Linear 1:1 stick-to-lean angle | Matches `motorcycle-physics-gdd.md` (`1.35`). |
| `r_steer_attack` | `keyboardSteerAttack` | `3.4 /s` | `2.0 – 5.5 /s` | Faster keyboard lean initiation | Slower, heavier keyboard turn-in | Lets WASD players flick chicanes without instant binary snap. |
| `r_steer_release` | `keyboardSteerRelease` | `6.0 /s` | `4.0 – 9.0 /s` | Snappier upright self-centering on key release | Floatier, lingering lean after releasing key | Prevents over-leaning out of urban corners on keyboard. |

### Curve Knobs (Speed Attenuation & Trigger Progression)

| Parameter | SO Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `k_atten_min` | `highSpeedSteerScale` | `0.72` | `0.55 – 0.90` | More aggressive lean authority at 220+ km/h | Calmer, steadier high-speed highway tracking | Keeps Region G sunset straightaways (`REF-05`) composed. |
| `gamma_trig` | `brakeTriggerExponent` | `1.15` | `0.85 – 1.50` | More travel for light trail-braking modulation | Immediate heavy front bite on light pull | Prevents accidental front lockups when `ABS` is `Sport` or `Off`. |
| `k_unified_rear` | `unifiedRearBrakeRatio` | `0.45` | `0.30 – 0.65` | Stronger rear stabilization during single-trigger braking | More front-biased dive | Balanced 70/30–65/35 motorcycle braking split. |

### Gate Knobs (Buffers, Timeouts & Caps)

| Parameter | SO Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `shiftBufferMs` | `shiftInputBufferMs` | `100 ms` | `50 – 160 ms` | Forgiving shift queuing right before rev-limit | Requires frame-exact shift timing | Ensures quickshifter presses never drop across `FixedUpdate` boundaries. |
| `respawnHoldSec` | `resetHoldDuration` | `0.80 s` | `0.40 – 1.50 s` | Harder to trigger accidental track reset | Faster recovery from awkward stuck geometry | Prevents accidental resets during frantic button presses. |
| `rebindTimeoutSec` | `rebindTimeoutSeconds` | `5.0 s` | `3.0 – 10.0 s` | Longer wait before cancelling hung rebind | Quicker abort if player walks away | Keeps Settings UI responsive. |

---

## Visual/Audio Requirements

| Event | Visual Feedback (via HUD/Rider) | Audio Feedback (via Audio System) | Priority |
| :--- | :--- | :--- | :--- |
| **ABS / TCS / EBS Intervention** | Bottom-right HUD pill badge (`ABS` / `TCS` / `EBS`) inverts/flashes (`<= 2.5 Hz`) | Handled by `Motorcycle Physics` + `Audio System` (solenoid chatter / ignition cut) | High |
| **Hot-Switch Device (KBM ↔ Gamepad)** | Bottom-left contextual control hints swap keycaps/button glyphs within 1 frame | None (silent) | Medium |
| **Rebinding Capture / Conflict** | Settings row pulses `"Press any key..."`; conflict modal highlights conflicting action | Subtle UI focus tick on capture; soft error tone on reserved-key rejection | High |
| **Assist Preset Changed** | Preset badge updates (`Beginner` / `Standard` / `Track` / `Pro Sim` / `Custom`) | Crisp mechanical switch click (`IEventBus` UI audio event) | Medium |

---

## Game Feel

- **Latency Target:** Raw hardware input to `BikeControlFrame` update must complete in `<= 1 frame` (`<= 16.6 ms` at 60 FPS) with zero managed heap allocations per frame.
- **Analog vs. Digital Parity:** Keyboard `r_steer_attack` (`3.4 /s`) and `r_steer_release` (`6.0 /s`) must allow a keyboard player to complete a Region G chicane (`+40°` to `-40°`) cleanly without speed wobble, while analog stick players retain finer micro-apex control.

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
| :--- | :--- | :--- | :--- |
| Active Assist Preset & `ABS/TCS/EBS` State | Bottom-right HUD & Pause Quick-Tune | Event-driven (`OnAssistPresetChanged`) | Always visible in HUD |
| Contextual Control Hints (Device-Specific) | Bottom-left HUD | Event-driven (`OnInputDeviceChanged`) | Auto-fades after `6.0 s` of clean riding |
| Full Control Rebinding & Sensitivity Sliders | Settings → Controls & Assists Screen | Interactive | Accessible from Main Menu & Pause Menu |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
| :--- | :--- | :--- | :--- |
| `BikeControlFrame`, `AssistPreset`, `BikeTelemetrySnapshot` | [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) | Control & telemetry contracts, `gamma_steer = 1.35`, `IAssistModulator` | Bidirectional contract |
| `UI` Action Map, Rebinding Screen, HUD Assist Badges | [ui-toolkit-hud-menus-gdd.md](file:///E:/MOTO-VERSE/design/gdd/ui-toolkit-hud-menus-gdd.md) | `UIDocument` control hints, Settings Controls tab, `ABS/TCS/EBS` pills | Presentation & command link |
| Unity 6.3 `com.unity.inputsystem` v1.11+ & `MotoVerse.Input` | [UNITY_6_TECHNICAL_BLUEPRINT.md](file:///E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md) | `.asmdef` Foundation layer, banned `UnityEngine.Input` guardrail | Technical constraint |

---

## Acceptance Criteria

- [ ] **Zero Legacy Input:** Static scan confirms zero references to `UnityEngine.Input` across `Assets/MotoVerse/Scripts/`; all bindings route through `MotoInputActions` (`com.unity.inputsystem`).
- [ ] **Action Map Isolation:** While `UI` or `GarageOrbit` is active, pressing `W/A/S/D` or moving the left thumbstick produces `BikeControlFrame` values of `0.0` (`steer`, `throttle`, `frontBrake`, `rearBrake`).
- [ ] **Analog & Keyboard Shaping:** EditMode unit tests verify `u_steer_analog = +0.337` (`±0.005`) at `v = 45 m/s`, `x_raw = +0.54`, and keyboard `u_steer_kb` ramps smoothly at `3.4 /s` attack / `6.0 /s` release without overshoot.
- [ ] **Rebinding & Conflict Detection:** PlayMode test rebinds `Throttle` to a new key, verifies `SaveBindingOverridesAsJson()` persistence, and confirms conflicting binds trigger Swap/Cancel without leaving `Throttle` unbound.
- [ ] **Assist Preset Propagation:** Switching between `Beginner`, `Standard`, `Track`, and `Pro Sim` updates `AssistPreset` (`absLevel`, `tcsLevel`, `ebsLevel`, `stabilityLevel`) immediately and reflects on HUD badges and `Motorcycle Physics` intervention behavior.
- [ ] **Zero-GC Hot Path:** `MotoVerse.Input` update loop produces `0 B` managed GC allocation per frame during active riding.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
| :--- | :--- | :--- | :--- |
| Should `Pro Sim` (`assistLevel = 0`) expose a dedicated manual clutch-kick binding on Gamepad (`LB` / `L1`) by default or keep `Clutch` optional? | Game Designer | Before Phase 2 Prototype | Proposed: Bind `Clutch` to `LB`/`L1` (Gamepad) and `Left Shift` (Keyboard) by default; optional in `Beginner`/`Standard`. |
| Should DualSense adaptive trigger resistance (via platform extension) be scoped for Vertical Slice or deferred to Full Vision? | Lead Programmer | Before Alpha | Deferred post-MVP; standard `DualShockGamepad` / `Gamepad` dual-motor rumble in MVP. |
