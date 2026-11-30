# Camera System

> **Status**: Designed
> **Author**: Game Designer Agent
> **Last Updated**: 2026-11-12
> **Last Verified**: 2026-11-12
> **Implements Pillar**: Authentic Visceral Motorcycle Feel & Dynamic Atmospheric Immersion

---

## Summary

The Camera System translates motorcycle velocity, lean angle, pitch (wheelie/stoppie), suspension compression, and crash events into responsive, motion-sickness-safe viewpoints using **Unity 6 Cinemachine 3.x** (`Unity.Cinemachine.CinemachineCamera`, `Follow`, `LookAt`, `Priority`, `CinemachineImpulseSource`). It provides five distinct camera modes—**Chase**, **Close Chase**, **Helmet Visor**, **Handlebar / TFT**, and **3D Garage Orbital**—alongside a dedicated **Crash Cam Detach** state, speed-linked FOV curves, horizon-roll clamping, kerb/bottoming impulses, and geometry de-occlusion.

> **Quick reference** — Layer: `Presentation` · Priority: `MVP` · Key deps: `Motorcycle Physics`, `Input & Assists (ABS/TCS/EBS)`

---

## Overview

A motorcycle leans up to `50°` into corners, dives under front braking, lifts its nose under power, and threads tight urban traffic and mountain tunnels. A naive rigid-attached camera either feels lifelessly stiff or rolls `50°` with the chassis and induces immediate motion sickness. The MOTO VERSE Camera System solves this by decoupling camera roll from chassis roll via a configurable anti-nausea horizon cap, scaling FOV smoothly with forward airspeed, projecting subtle look-ahead yaw into corners, and firing tactile `CinemachineImpulseSource` jolts on suspension bottoming and FIA kerbs. All camera switching is orchestrated purely through Unity 6 Cinemachine 3.x `CinemachineCamera.Priority` values and `CinemachineBrain` blend definitions—never legacy `CinemachineVirtualCamera` components.

---

## Player Fantasy

The Camera System delivers the **visceral sensation of 150+ km/h speed, razor-sharp apex commitment, and intimate mechanical connection** (MDA Aesthetics: **Sensation**, **Fantasy**, **Discovery**):

- **Third-Person Flow (`Chase` / `Close Chase`):** Framing the rider's `48°` knee-down hang-off (`REF-01`) and clearcoat tank reflections (`REF-03`, `REF-05`) while widening FOV and trailing slightly behind the rear tyre as acceleration builds.
- **First-Person Immersion (`Helmet Visor` / `Handlebar TFT`):** Feeling the wind rush past the helmet chinbar, watching the `DashCluster_Screen` TFT tach sweep and `Lever_Brake_R` pull under trail braking (`REF-02`), while the horizon stays comfortably readable.
- **Showroom Pride (`3D Garage Orbital`):** Orbiting smoothly around the parked hero machine under studio softboxes (`REF-02`) to inspect anodized gold fork stanchions, perforated brake rotors, and custom clearcoat paint.

---

## Detailed Design

### Core Rules

1. **Unity 6 Cinemachine 3.x Architecture (No Legacy APIs):**
   - Every camera rig uses `Unity.Cinemachine.CinemachineCamera` (from `com.unity.cinemachine` 3.x). **Never** use deprecated `CinemachineVirtualCamera`, `CinemachineFreeLook`, or `GetCinemachineComponent<T>()` legacy patterns.
   - A single `CinemachineBrain` on the `MainCamera` resolves the active `CinemachineCamera` by highest integer `Priority` and executes smooth `CinemachineBlendDefinition` transitions (`0.25 s` EaseInOut between riding views; `0.05 s` Cut/FastBlend on Crash Detach).
   - Each camera rig binds its `Follow` and `LookAt` transforms to dedicated proxy anchors on `HeroBike_Root` or `Rider_Rig` rather than raw physics colliders, preventing `FixedUpdate` / `Update` jitter (`Interpolation` on `Rigidbody` + `CinemachineBrain.UpdateMethod = SmartUpdate`).
2. **Five Primary Camera Modes:**
   - **Chase (`Priority = 10` when active):** Standard 3rd-person view (`3.40 m` behind, `1.38 m` above rear axle) with speed-dependent distance pullback, `12°` horizon roll cap, and `10–14°` corner look-ahead yaw.
   - **Close Chase (`Priority = 10` when active):** Aggressive low-slung 3rd-person view (`2.25 m` behind, `1.12 m` above rear axle) emphasizing rear tyre slip, exhaust heat shimmer, and peripheral road speed (`REF-01`, `REF-03`).
   - **Helmet Visor (`Priority = 10` when active):** First-person view anchored to `Rider_Head_VisorMount` (`0.08 m` forward of head pivot). Inherits rider aero-tuck height drop and `LookAhead_Apex_Pivot` turn anticipation, with horizon roll strictly clamped (`±15°` default, user-configurable `0°–25°`) and subtle visor edge vignette/raindrop overlay.
   - **Handlebar / TFT (`Priority = 10` when active):** Rigid-damped cockpit camera anchored to `Chassis_Main` behind the windscreen (`0.18 m` behind `TripleClamp_Upper`, `0.26 m` above tank). Frames `DashCluster_Screen`, `Handlebars_Assembly`, `Lever_Clutch_L`, and `Lever_Brake_R` (`REF-02`) for diegetic telemetry riding.
   - **3D Garage Orbital (`Priority = 20` in Garage state):** Uses `CinemachineOrbitalFollow` + `CinemachineRotationComposer` orbiting `HeroBike_Root` center (`1.8–4.2 m` zoom radius, `5°–65°` vertical pitch clamp, `0°–360°` yaw). Supports smooth sub-target focus shifts (Engine, Front Fork/Caliper, Exhaust, Rear Wheel) when selecting upgrade categories.
3. **Speed-Linked FOV Curve:**
   - Instantaneous target FOV is computed from forward speed `v_forward` (`m/s`), bike tuck state, and gearshift/redline micro-punch, then exponentially smoothed (`tau_fov`) to eliminate jarring snap-zooms under hard braking.
4. **Horizon-Roll Clamping (Anti-Motion-Sickness Cap):**
   - Camera roll `phi_cam` tracks a damped fraction (`k_roll_follow`) of chassis roll `theta` (`±50°`), hard-clamped to `±phi_roll_max` (`±12°` Chase/Close Chase, `±15°` Helmet Visor, `±18°` Handlebar) and scaled by the user's Accessibility `Horizon Roll Scale` (`0.0–1.0`).
5. **Suspension & Kerb Impulse (`CinemachineImpulseSource`):**
   - A `CinemachineImpulseSource` on `HeroBike_Root` emits directional impulses received by `CinemachineImpulseListener` on active riding cameras:
     - *Bottoming / Hard Landing Impulse:* Fires when `F_stop > 0` or vertical suspension velocity `x_dot` exceeds `v_susp_impulse_thresh` (`1.8 m/s`).
     - *FIA Kerb / Gravel Rumble:* Continuous micro-impulse (`18–28 Hz`) modulated by `v_forward` while `SurfaceId == CircuitKerb` or `GravelShoulder`.
6. **Geometry Collision Avoidance (`CinemachineDeoccluder`):**
   - Chase, Close Chase, and Garage Orbital cameras use `CinemachineDeoccluder` (sphere-cast radius `0.22 m` against `Environment` / `Road` layers, ignoring `Traffic` / `Rider` / `PlayerBike`) to pull inward smoothly inside tight rock tunnels (`Region C`) or near city walls (`Region A`), plus a hard floor clamp (`y_cam >= y_ground + 0.35 m`) so extreme `50°` leans never clip the camera under the asphalt.
7. **Crash Cam Detach:**
   - When `BikeTelemetrySnapshot.isCrashed` transitions `false -> true`, `Cam_Crash_Detach` (`Priority = 50`) activates at the active camera's last world position (pushed `+0.6 m` upward and `-1.2 m` back along velocity if clear of walls), sets `Follow = null` (frozen world anchor or slow `0.8 m/s` drift), sets `LookAt = Rider_Pelvis_Ragdoll`, triggers a `0.25 s` directional `CinemachineImpulseSource` impact shake, and holds until respawn (`1.8 s`) restores the prior riding camera's priority.

### States and Transitions

| State | Active `CinemachineCamera` | `Priority` | Entry Condition | Exit Condition | Behavior |
|-------|---------------------------|------------|-----------------|----------------|----------|
| **Riding_Chase** | `Cam_Chase` | `10` | Default riding start or Camera Cycle key | Camera Cycle key or `isCrashed` or Garage entry | `3.40 m` follow, speed FOV, `±12°` roll cap, de-occlusion active. |
| **Riding_CloseChase** | `Cam_CloseChase` | `10` | Camera Cycle from `Chase` | Camera Cycle key or `isCrashed` or Garage entry | `2.25 m` low follow, stronger speed FOV (`+16°`), `±12°` roll cap. |
| **Riding_HelmetVisor** | `Cam_HelmetVisor` | `10` | Camera Cycle from `CloseChase` | Camera Cycle key or `isCrashed` or Garage entry | First-person `Rider_Head_VisorMount`, apex look-ahead, `±15°` roll cap, visor rain layer on. |
| **Riding_Handlebar** | `Cam_Handlebar` | `10` | Camera Cycle from `HelmetVisor` | Camera Cycle key or `isCrashed` or Garage entry | Cockpit mount behind windscreen, frames `DashCluster_Screen`, switches HUD to Diegetic mode. |
| **Crash_Detach** | `Cam_Crash_Detach` | `50` | `BikeTelemetrySnapshot.isCrashed == true` | Respawn completes (`isCrashed == false`) | Detaches `Follow`, `LookAt` tracks ragdoll/bike, fires crash impulse, blends back to prior riding state. |
| **Garage_Orbital** | `Cam_Garage_Orbital` | `20` | Enter 3D Garage / Pit Bay | Exit Garage to Free-Ride / Race | `CinemachineOrbitalFollow` mouse/stick orbit + zoom, auto-slow-orbit after `8 s` idle. |

### Interactions with Other Systems

| Connected System | Direction | Interface & Data Contract | Responsibility |
|------------------|-----------|---------------------------|----------------|
| **Motorcycle Physics** | Camera ← Physics | `BikeTelemetrySnapshot` (`speedMs`, `leanDeg`, `pitchDeg`, `yawRate`, `frontCompression`, `suspVelFront`, `suspVelRear`, `surfaceId`, `isWheelie`, `isCrashed`, `shiftTriggered`) | Drives speed FOV, horizon roll, kerb/bottoming impulses, and Crash Cam detach. |
| **Input & Assists (ABS/TCS/EBS)** | Camera ← Input | `cameraCyclePressed`, `lookBackHeld`, `lookHorizontal`, `orbitDelta`, `orbitZoom` | Cycles the 4 riding views, activates rear-view mirror/look-back snap, and orbits Garage camera. |
| **Rider IK & Animation** | Camera ← Rider IK | `Rider_Head_VisorMount`, `Rider_Pelvis_Ragdoll`, `tuckFactor` | Provides exact head transform for `Helmet Visor` and ragdoll target for `Crash_Detach`. |
| **UI Toolkit HUD/Menus** | Camera → UI | `ActiveCameraModeChanged(CameraMode)` event | Switches between Screen-Space HUD (Chase/Close Chase) and Diegetic TFT / minimal HUD (`Handlebar`, `Helmet Visor`). |
| **Weather & Day/Night** | Camera ← Weather | `roadWetness`, `rainIntensity` | Enables/scales screen-space raindrop visor droplets exclusively when `ActiveMode == HelmetVisor`. |
| **3D Garage & Upgrades** | Camera ← Garage | `GarageFocusTarget` (`FullBike`, `Engine`, `FrontFork`, `Exhaust`, `RearWheel`) | Smoothly interpolates `Cam_Garage_Orbital` `LookAt` and zoom radius to frame selected upgrade parts. |

---

## Formulas

> **Unit Convention:** All internal camera math uses SI units (`m`, `s`, `rad`, `rad/s`) and converts to Unity degrees (`deg = rad * 180 / pi`) only when writing `CinemachineCamera.Lens.FieldOfView` or transform Euler angles.

### 1. Speed-Linked FOV & Pullback Curve

```
u_v          = clamp((v_forward - v_fov_min) / (v_fov_max - v_fov_min), 0.0, 1.0)
s_v          = u_v * u_v * (3.0 - 2.0 * u_v)
FOV_target   = FOV_base + k_fov_scale * delta_FOV_max * s_v + delta_FOV_tuck * tuckFactor + FOV_punch
FOV_current  = FOV_current + (FOV_target - FOV_current) * (1.0 - exp(-dt / tau_fov))

d_follow     = d_base + delta_d_speed * s_v
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `v_forward` | float | `0.0 – 95.0 m/s` | `BikeTelemetrySnapshot.speedMs` | Forward motorcycle speed (`0–342 km/h`) |
| `v_fov_min`, `v_fov_max` | float | `5.0 m/s`, `75.0 m/s` | `CameraRigConfigSO` | Speed window for FOV expansion (`18–270 km/h`) |
| `FOV_base` | float | `60.0° – 72.0°` | `CameraProfileSO` | Base vertical FOV (`60°` Chase, `64°` Close, `72°` Helmet, `68°` Handlebar) |
| `delta_FOV_max` | float | `8.0° – 18.0°` | `CameraProfileSO` | Max speed-induced FOV expansion (`14°` Chase, `16°` Close, `10°` Helmet) |
| `k_fov_scale` | float | `0.0 – 1.0` | User Accessibility Settings | Player-configurable Speed FOV Intensity multiplier |
| `delta_FOV_tuck` | float | `0.0° – 3.0°` | `CameraProfileSO` | Subtle extra FOV stretch when in full aero tuck |
| `FOV_punch` | float | `-1.5° – +2.0°` | Transient impulse | Decaying `80 ms` micro-FOV kick on redline upshift |
| `tau_fov` | float | `0.12 – 0.25 s` | `CameraRigConfigSO` | Exponential smoothing time constant (`0.18 s` default) |
| `d_base`, `delta_d_speed` | float | `2.25–3.40 m`, `0.35–0.65 m` | `CameraProfileSO` | Base chase distance and high-speed longitudinal pullback |

- **Expected output range:** `FOV_current` spans `60.0°` (standstill Chase) to `84.0°` (full-speed Close Chase / Helmet Visor).
- **Worked Example (`Cam_Chase` at `180 km/h` = `50.0 m/s`, `tuckFactor = 0.8`, `k_fov_scale = 1.0`):**
  - `u_v = (50.0 - 5.0) / (75.0 - 5.0) = 45 / 70 = 0.6429`.
  - `s_v = 0.6429^2 * (3 - 2 * 0.6429) = 0.4133 * 1.7142 = 0.7085`.
  - `FOV_target = 60.0 + 1.0 * 14.0 * 0.7085 + 2.0 * 0.8 + 0 = 60.0 + 9.92 + 1.60 = 71.52°`.
  - `d_follow = 3.40 + 0.50 * 0.7085 = 3.75 m`.

---

### 2. Horizon-Roll Clamping & Corner Look-Ahead

```
phi_raw      = k_roll_follow * theta_bike * k_horizon_access
phi_clamped  = clamp(phi_raw, -phi_roll_max * k_horizon_access, +phi_roll_max * k_horizon_access)
phi_cam      = phi_cam + (phi_clamped - phi_cam) * (1.0 - exp(-dt / tau_roll))

psi_look     = clamp(k_yaw_look * theta_bike + k_yaw_rate * yaw_rate, -psi_look_max, +psi_look_max)
psi_cam_off  = psi_cam_off + (psi_look - psi_cam_off) * (1.0 - exp(-dt / tau_yaw))
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `theta_bike` | float | `-0.873 – +0.873 rad` (`±50°`) | `BikeTelemetrySnapshot.leanDeg` | Current chassis roll angle (`+` right lean) |
| `k_roll_follow` | float | `0.22 – 0.45` | `CameraProfileSO` | Fraction of bike lean transferred to camera roll (`0.26` Chase, `0.35` Helmet) |
| `phi_roll_max` | float | `0.175 – 0.314 rad` (`10°–18°`) | `CameraProfileSO` | Hard anti-motion-sickness horizon roll ceiling (`12°` Chase, `15°` Helmet, `18°` Handlebar) |
| `k_horizon_access` | float | `0.0 – 1.0` | User Accessibility Settings | `0.0` = Locked Horizon (`0°` roll); `1.0` = Standard roll cap |
| `tau_roll` | float | `0.08 – 0.16 s` | `CameraRigConfigSO` | Roll damping time constant (`0.11 s`) |
| `psi_look_max` | float | `0.14 – 0.28 rad` (`8°–16°`) | `CameraProfileSO` | Max corner-apex yaw anticipation (`12°` Chase, `14°` Helmet) |

- **Expected output range:** `phi_cam` never exceeds `±12°` in Chase/Close Chase or `±15°` in default Helmet Visor, even at `±50°` Supersport lean (`REF-01`).
- **Worked Example (Supersport at `48°` right lean = `+0.8378 rad`, `Cam_Chase`, `k_roll_follow = 0.26`, `phi_roll_max = 12° = 0.2094 rad`, `k_horizon_access = 1.0`):**
  - `phi_raw = 0.26 * 0.8378 * 1.0 = +0.2178 rad` (`+12.48°`).
  - `phi_clamped = clamp(0.2178, -0.2094, +0.2094) = +0.2094 rad` (`+12.0°` capped).

---

### 3. Suspension Bottoming & Kerb Impulse Magnitude

```
// Bottoming / landing impulse (one-shot trigger with 0.12 s cooldown)
J_susp    = k_imp_susp * clamp((abs(x_dot_susp) - v_susp_thresh) / 4.0, 0.0, 1.0) * k_shake_access

// Continuous kerb / gravel rumble (modulated at f_kerb = 22 Hz)
A_kerb    = (isOnKerbOrGravel ? 1.0 : 0.0) * k_imp_kerb * clamp(v_forward / 40.0, 0.15, 1.0) * k_shake_access
imp_y     = A_kerb * sin(2 * pi * f_kerb * t)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `x_dot_susp` | float | `-8.0 – +8.0 m/s` | `BikeTelemetrySnapshot.suspVelFront/Rear` | Instantaneous suspension compression velocity |
| `v_susp_thresh` | float | `1.5 – 2.2 m/s` | `CameraRigConfigSO` | Minimum bump velocity required to fire a jolt (`1.8 m/s`) |
| `k_imp_susp`, `k_imp_kerb` | float | `0.15–0.45`, `0.04–0.12` | `CameraRigConfigSO` | Impulse amplitude scalars for `CinemachineImpulseSource` |
| `k_shake_access` | float | `0.0 – 1.0` | User Accessibility Settings | Player Camera Shake scale (`0.0` = Off) |

---

## Edge Cases

| Edge Case | Handling Rule | Rationale |
|-----------|---------------|-----------|
| **Low Tunnel Ceiling / Narrow Alley (`Region C` / `Region A`)** | `CinemachineDeoccluder` pulls `Cam_Chase` / `Cam_CloseChase` forward along the look ray (`minDistance = 0.85 m`, `dampingInto = 0.05 s`, `dampingOut = 0.35 s`) and ignores `Traffic`/`Player` layers so passing cars never snap the camera. | Prevents camera clipping behind tunnel rock arches or flickering when filtering past SUVs. |
| **Extreme `50°` Lean Ground Clipping** | Enforce a world-space floor clamp `camPos.y >= roadHitY + 0.35 m` after `CinemachineCamera` pipeline evaluation. | Guarantees the camera lens never dips beneath the wet asphalt surface during deep knee-down turns. |
| **Look-Back Camera (`LookBack` held)** | Pressing Look-Back temporarily activates `Cam_RearView` (`Priority = 15`, `0.05 s` fast cut) mounted `1.8 m` ahead of the tail looking `-Z` backward; releasing returns instantly to prior riding view. | Essential for checking closing AI traffic or race rivals without rotating the chase rig through `180°`. |
| **Crash Inside Tight Tunnel or Against Wall** | `Cam_Crash_Detach` performs a `SphereCast(r = 0.25 m)` from `HeroBike_Root` to its desired detach offset; if blocked, it clamps to `85%` of hit distance and uses `LookAt` on the rider/bike. | Avoids spawning the crash camera inside solid cliff geometry. |
| **Wheelie / Stoppie Pitch (`±45°`)** | Camera pitch follows only `0.35x` of chassis pitch `psi_pitch` (clamped `±14°` in Chase, `±25°` in Helmet), keeping the horizon and upcoming road visible during `18°–40°` wheelies. | Prevents the player from staring purely at the sky or asphalt during stunts. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| **Motorcycle Physics** | Camera depends on Physics | Reads `BikeTelemetrySnapshot` (`speedMs`, `leanDeg`, `pitchDeg`, `yawRate`, `suspVelFront/Rear`, `surfaceId`, `isCrashed`). |
| **Input & Assists (ABS/TCS/EBS)** | Camera depends on Input | Reads Camera Cycle, Look-Back, and Garage Orbit/Zoom actions. |
| **Rider IK & Animation** | Camera depends on Rider IK | Reads `Rider_Head_VisorMount` transform and `tuckFactor` for `Helmet Visor`, and ragdoll pelvis for `Crash_Detach`. |
| **UI Toolkit HUD/Menus** | UI depends on Camera | Subscribes to `CameraMode` changes to toggle between Screen-Space HUD and Diegetic TFT mode. |
| **Weather & Day/Night** | Camera depends on Weather | Reads `rainIntensity` for `Helmet Visor` droplet post-process/overlay. |
| **3D Garage & Upgrades** | Garage depends on Camera | Commands `Cam_Garage_Orbital` priority and part focus targets. |

---

## Tuning Knobs

All camera parameters live in `CameraRigConfigSO` and per-view `CameraProfileSO` assets under `Assets/Data/Camera/`.

### Feel Knobs (Framing & Motion)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|---------------|------------|-------------------|-------------------|-----------|
| `d_base` (Chase) | `CameraProfileSO_Chase.baseDistance` | `3.40 m` | `2.80 – 4.20 m` | Bike feels smaller; wider traffic awareness | Intimate, dramatic bike silhouette | Balances `REF-03` bike presence with traffic sightlines. |
| `tau_fov` | `CameraRigConfigSO.fovSmoothTime` | `0.18 s` | `0.10 – 0.35 s` | Slower, cinematic FOV breathing | Snappier acceleration zoom | Prevents nausea during rapid throttle/brake cycling. |
| `k_roll_follow` | `CameraProfileSO_Chase.rollFollowFactor` | `0.26` | `0.00 – 0.50` | Stronger cornering tilt sensation | Flatter, more horizon-locked feel | Conveys `50°` lean drama without disorientation. |
| `k_yaw_look` | `CameraProfileSO_Chase.apexLookGain` | `0.22` | `0.00 – 0.35` | Camera swings further toward corner apex | Camera stays rigidly behind tail | Helps player read upcoming mountain hairpins (`REF-04`). |

### Curve Knobs (FOV & Distance Scaling)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|---------------|------------|-------------------|-------------------|-----------|
| `FOV_base` (Chase) | `CameraProfileSO_Chase.baseFovDeg` | `60.0°` | `55.0° – 68.0°` | Wider peripheral view at low speed | Tighter telephoto bike compression | Matches standard PC 16:9 motorsport framing. |
| `delta_FOV_max` | `CameraProfileSO_Chase.speedFovDelta` | `14.0°` | `6.0° – 20.0°` | Extreme warp-speed sensation at `250+ km/h` | Calmer speed progression | Delivers `REF-01`/`REF-05` high-speed adrenaline. |
| `delta_d_speed` | `CameraProfileSO_Chase.speedPullback` | `0.50 m` | `0.00 – 1.00 m` | Bike recedes further at top speed | Constant framing distance | Gives subtle acceleration "push back into seat" feel. |

### Gate Knobs (Safety Caps & Thresholds)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|---------------|------------|-------------------|-------------------|-----------|
| `phi_roll_max` (Chase) | `CameraProfileSO_Chase.maxRollDeg` | `12.0°` | `0.0° – 20.0°` | More dramatic lean tilt | Stricter anti-nausea cap | Hard motion-sickness safety ceiling. |
| `phi_roll_max` (Helmet) | `CameraProfileSO_Helmet.maxRollDeg` | `15.0°` | `0.0° – 25.0°` | Closer to raw helmet tilt | Flatter horizon in first-person | Protects first-person comfort during `50°` leans. |
| `v_susp_thresh` | `CameraRigConfigSO.impulseVelocityMin` | `1.8 m/s` | `1.0 – 3.0 m/s` | Only big landings trigger shake | Small road bumps trigger shake | Keeps `CinemachineImpulseSource` crisp, not noisy. |

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| **Camera View Switch** | `0.25 s` smooth `CinemachineBrain` blend; switching to `Helmet Visor` enables subtle helmet chinbar/visor rim & raindrop refraction | Audio listener/bus shifts smoothly between external exhaust mix and muffled `Helmet_Interior` low-pass filter | High |
| **Redline Upshift** | `+1.5°` `80 ms` FOV micro-punch (`FOV_punch`) | Quickshifter exhaust pop | Medium |
| **Kerb / Suspension Bottoming** | High-frequency vertical `CinemachineImpulseSource` jolt | Low-frequency suspension thud / kerb rumble | High |
| **Crash Detach** | `Cam_Crash_Detach` `Priority = 50` + directional impact shake + optional `0.35x` `180 ms` impact peak | Impact crunch + scrape SFX | High |

---

## Game Feel

### Feel Reference

> Should capture the **committed, speed-reactive chase framing and visceral helmet-cam apex anticipation of *Ride 5* / *MotoGP*, paired with the silky-smooth horizon stability of *Forza Horizon 5*** — exhilarating velocity without jitter or nausea. **Anti-reference:** NOT a rigidly parented `1:1` chassis-locked camera that rolls `50°` upside-down on hairpins, and NOT a rubber-banded arcade camera that lags 2 seconds behind bike yaw.

### Input Responsiveness

| Action | Max Input-to-Response Latency (ms) | Frame Budget (at 60fps) | Notes |
|--------|-----------------------------------|------------------------|-------|
| Camera Cycle Key → Blend Start | `<= 16.6 ms` | `1 frame` | Immediate `Priority` swap in `Update` |
| Look-Back Key → Rear View Active | `<= 16.6 ms` | `1 frame` | `0.05 s` fast cut for instant traffic check |
| Garage Orbit Mouse/Stick → Camera Motion | `<= 16.6 ms` | `1 frame` | Direct `CinemachineOrbitalFollow` input |

### Feel Acceptance Criteria

- [ ] Playtesters can ride a 10-minute Mountain + City session in `Helmet Visor` and `Chase` at `45–50°` lean without reporting horizon-roll nausea.
- [ ] Accelerating from `0` to `220 km/h` produces an unmistakable, smooth rush of speed via FOV and pullback without jittering under `FixedUpdate` physics steps.

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| **Active Camera Toast** (`CHASE` / `CLOSE` / `HELMET` / `HANDLEBAR`) | Bottom-center subtle pill (`1.5 s` auto-fade) | On camera switch | Shown briefly when cycling cameras |
| **HUD Mode Sync** | Screen-Space HUD vs Diegetic `DashCluster_Screen` | Event-driven on `CameraMode` change | `Handlebar` defaults to Diegetic-only; `Chase` uses Screen-Space HUD |
| **Accessibility Sliders** | Settings > Camera & Comfort (`Horizon Roll Cap`, `Speed FOV`, `Camera Shake`) | Real-time preview / on apply | Always accessible from Pause & Main Menu |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| `BikeTelemetrySnapshot` | [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) | `speedMs`, `leanDeg`, `suspVelFront`, `isCrashed` | Data dependency |
| `Rider_Head_VisorMount` & `tuckFactor` | [rider-ik-animation-gdd.md](file:///E:/MOTO-VERSE/design/gdd/rider-ik-animation-gdd.md) | First-person head anchor & ragdoll target | Transform dependency |
| `DashCluster_Screen` & `HeroBike_Root` pivots | [ASSET_PRODUCTION_STRATEGY.md](file:///E:/MOTO-VERSE/design/art/ASSET_PRODUCTION_STRATEGY.md) | Section 4.1 mechanical hierarchy | Rigging contract |
| `Helmet_Interior` audio filter | `design/gdd/audio-system-gdd.md` *(planned)* | `CameraMode` bus state | Event handoff |
| HUD Diegetic vs Screen-Space toggle | `design/gdd/ui-toolkit-hud-gdd.md` *(planned)* | `ActiveCameraModeChanged` event | UI state sync |

---

## Acceptance Criteria

- [ ] **Unity 6 Cinemachine 3.x Compliance:** All camera rigs use `Unity.Cinemachine.CinemachineCamera` (`Follow`, `LookAt`, `Priority`, `CinemachineImpulseSource`); zero references to deprecated `CinemachineVirtualCamera` exist in code or prefabs.
- [ ] **All Five Views + Crash Cam Functional:** Cycling switches cleanly through `Chase`, `Close Chase`, `Helmet Visor`, and `Handlebar / TFT`; Garage loads `3D Garage Orbital`; `isCrashed == true` activates `Cam_Crash_Detach` (`Priority = 50`) and restores the prior view on respawn.
- [ ] **Speed FOV Accuracy:** At `v = 50.0 m/s` (`180 km/h`) with `tuckFactor = 0.8` and `k_fov_scale = 1.0`, `Cam_Chase` converges to `71.5° ± 0.5°` smoothly without frame-to-frame oscillation.
- [ ] **Horizon-Roll Clamping:** At `±50°` chassis lean (`theta_bike`), `Cam_Chase` roll stays within `±12.0°` and `Cam_HelmetVisor` stays within `±15.0°` (or `0.0°` when `k_horizon_access = 0.0`).
- [ ] **Geometry De-Occlusion:** Driving through `Region C` tunnels and leaning `50°` next to `Region G` FIA kerbs never clips the camera through walls or below `roadHitY + 0.35 m`.
- [ ] **Performance Budget:** Camera rig update + `CinemachineBrain` + `CinemachineDeoccluder` completes in `<= 0.15 ms` CPU per frame at `60 FPS` (`1920x1080`) with zero per-frame GC allocations.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|------------|
| Should `Photo Mode` (post-Alpha) reuse `Cam_Garage_Orbital` with a free-fly sphere boundary, or add a dedicated 6th `CinemachineCamera`? | Game Designer | Before Full Vision | Deferred to Full Vision scope |
| Should `Helmet Visor` render a subtle 3D chinbar mesh or purely a 2D/shader vignette frame for maximum FOV clarity? | Art Director / UX Designer | Before Vertical Slice | Pending Milestone A PlayMode test |
