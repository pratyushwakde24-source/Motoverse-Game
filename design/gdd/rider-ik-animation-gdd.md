# Rider IK & Animation

> **Status**: Designed
> **Author**: Game Designer Agent
> **Last Updated**: 2026-11-12
> **Last Verified**: 2026-11-12
> **Implements Pillar**: Authentic Visceral Motorcycle Feel & Meaningful Machine Identity

---

## Summary

The Rider IK & Animation system drives procedural Humanoid limb placement, weight transfer, and secondary motion on the player rider using **Unity `Animator`** paired with **`com.unity.animation.rigging`** (`RigBuilder`, `TwoBoneIKConstraint`, `MultiAimConstraint`). It supports three motorcycle archetype posture profiles (**`SportTuck`**, **`StreetNeutral`**, **`AdventureUpright`**) and dynamically solves handlebar grip & brake/clutch finger IK, footpeg IK, speed aero tuck, inside knee-drop hang-off (`45–50°` lean decoupled from chassis roll), apex look-ahead via `LookAhead_Apex_Pivot`, low-speed foot-down dab (`< 6–10 km/h`), and instant crash ragdoll transitions.

> **Quick reference** — Layer: `Presentation` · Priority: `MVP` · Key deps: `Motorcycle Physics`, `Input & Assists (ABS/TCS/EBS)`

---

## Overview

A motorcycle rider is not a rigid statue glued to the saddle. At walking speed, the rider drops an inside boot to balance (`< 6–10 km/h`); at `180 km/h` down a straight, the rider tucks their chest onto the tank to cheat the wind (`REF-05`); and in a `48°` track apex (`REF-01`), the rider slides their hips inward off the seat, drops their inside knee toward the asphalt, counter-rotates their upper torso, and turns their helmet toward the corner exit—all while their hands remain locked to rotating clip-ons (`Steering_Pivot`) and their fingers modulate `Lever_Brake_R` and `Lever_Clutch_L` (`REF-02`). By decoupling rider hang-off kinematics from raw chassis roll via `com.unity.animation.rigging` constraints anchored to `HeroBike_Root` mount points (`ASSET_PRODUCTION_STRATEGY.md` Section 4.1), a single Humanoid rider rig adapts seamlessly across Street, Supersport, and Adventure motorcycles.

---

## Player Fantasy

The Rider IK & Animation system brings **athletic motorsport choreography and physical weight transfer** to life (MDA Aesthetics: **Sensation**, **Fantasy**, **Challenge**):

- **Apex Hang-Off (`SportTuck`, `REF-01`):** Watching the rider shift off the saddle and kiss the FIA kerb with a knee slider at `50°` lean while looking cleanly through the corner exit.
- **Cockpit Tactility (`StreetNeutral`, `REF-02`):** Seeing gloved fingers pull the anodized brake lever (`Lever_Brake_R`) and twist the right throttle grip smoothly in first-person or close-chase views.
- **Command & Balance (`AdventureUpright`, `REF-04`):** Sitting tall over wide touring bars in alpine switchbacks and smoothly planting a boot on the tarmac when rolling to a stop at a city intersection (`REF-03`, `REF-06`).

---

## Detailed Design

### Core Rules

1. **Unity Animator + Animation Rigging Stack:**
   - Base locomotion, gearshift foot-tap, and posture idle poses run on a standard Unity Humanoid `Animator` (`CullingMode = CullUpdateTransforms`, `UpdateMode = Normal`, max 4-bone skin weights per vertex per `art-bible.md` Section 8.2).
   - `RigBuilder` executes two ordered `Rig` layers after `Animator` evaluation:
     - `Rig_PostureAndHangOff`: Pelvis lateral/vertical offset, spine aero-tuck pitch, upper-torso counter-roll, and `MultiAimConstraint` on Head/Neck targeting `LookAhead_Apex_Pivot`.
     - `Rig_LimbIK`: Four `TwoBoneIKConstraint` solvers for Left/Right Hands (`IK_Hand_L`, `IK_Hand_R`) and Left/Right Feet (`IK_Foot_L`, `IK_Foot_R`), plus finger-curl sub-rig for `Lever_Clutch_L` and `Lever_Brake_R`.
2. **Three Archetype Posture Profiles (`RiderPostureProfileSO`):**
   - **`SportTuck` (Supersport Track — `REF-01`, `REF-05`):** High rearset footpegs, low clip-on bars, base torso forward pitch `34°` (deepening to `54°` in full aero tuck), aggressive hip hang-off (`y_hip_max = 0.22 m`), full inside knee-drop (`45–50°` lean).
   - **`StreetNeutral` (Street / Sport — `REF-02`, `REF-03`):** Mid-set footpegs, neutral sport bars, base torso forward pitch `18°` (deepening to `38°` in tuck), moderate hang-off (`y_hip_max = 0.15 m`).
   - **`AdventureUpright` (Adventure Touring — `REF-04`):** Low/forward pegs, wide high handlebars, base torso pitch `8°` (deepening to `22°` in tuck), minimal hip hang-off (`y_hip_max = 0.08 m`) with wide-elbow counter-leaning style.
3. **Grip & Lever Finger IK (`TwoBoneIKConstraint`):**
   - Left and right hand IK targets bind directly to `IK_Hand_L` and `IK_Hand_R` (children of `Handlebars_Assembly` under `Steering_Pivot`), ensuring hands track `±32°` low-speed steering lock and `±8°` high-speed countersteer with zero grip slippage.
   - Right wrist adds a local X-axis throttle twist (`0°` to `-28°` proportional to `u_throttle`).
   - Index/middle finger bones blend between open-grip pose and lever-pull pose driven by `u_clutch` (`Lever_Clutch_L`, `0°–18°`) and `u_brake_f` (`Lever_Brake_R`, `0°–18°`), with a subtle `18 Hz` `±2°` haptic micro-flutter when `absActive == true`.
4. **Footpeg IK & Low-Speed Foot-Down Dab (`< 6–10 km/h`):**
   - At riding speeds (`v_forward >= 2.78 m/s` / `10 km/h`), both feet remain locked (`weight = 1.0`) to `IK_Foot_L` and `IK_Foot_R` (with a `140 ms` upward ankle-toe tap animation on `shiftTriggered`).
   - Below `v_dab_start` (`2.78 m/s` = `10 km/h`), the inside turn foot (or **left foot** when `abs(u_steer) < 0.15` at standstill `< 0.8 m/s`) smoothly blends its `TwoBoneIKConstraint` target from the footpeg to a ground-raycasted `IK_Foot_GroundDab` anchor (`y = roadHitY + soleOffset`), reaching full planted dab below `v_dab_full` (`1.67 m/s` = `6 km/h`).
5. **Speed Aero Tuck:**
   - Driven by `tuckFactor` in `[0, 1]` (manual `tuck` input OR automatic speed-tuck ramp between `v_tuck_start = 25.0 m/s` / `90 km/h` and `v_tuck_full = 50.0 m/s` / `180 km/h` when `abs(theta_bike) < 12°`).
   - Pitches spine/chest down toward the tank, lowers `IK_Pelvis_Seat` slightly rearward/downward, and pulls elbow `TwoBoneIKConstraint.hint` targets inward toward the fairings.
6. **Inside Knee-Drop Hang-Off (Decoupled from Chassis Roll):**
   - Rider lateral hip offset `y_hip` and upper-torso counter-roll `phi_torso` are computed independently of `Chassis_Main` roll `theta_bike`:
     - As `abs(theta_bike)` rises from `12°` to `50°`, `IK_Pelvis_Seat` slides laterally toward the inside of the turn (`0.08–0.22 m`), the inside knee hint target pushes outward/downward to open the hip (`REF-01`), and the upper torso counter-rotates (`phi_torso`) back toward vertical so the rider's weight sits *inside* the bike's center of gravity while the helmet remains level.
7. **Apex Look-Ahead (`LookAhead_Apex_Pivot`):**
   - `MultiAimConstraint` (Head weight `0.75`, Neck weight `0.25`) aims at `LookAhead_Apex_Pivot`, placed `1.5–2.5 s` ahead along the instantaneous cornering arc (`R_turn = v^2 / (g * tan(|theta_bike|))`), clamped to ergonomic neck limits (`±55°` yaw, `±25°` pitch, `±15°` roll).
8. **Crash Ragdoll Transition:**
   - When `isCrashed` becomes `true`, `RigBuilder.enabled = false` and `Animator.enabled = false` within the same frame; all `12` humanoid ragdoll `Rigidbody` / `CharacterJoint` limbs activate (`isKinematic = false`), inheriting `v_bike + cross(omega_bike, r_limb)` velocity. On respawn (`1.8 s`), ragdoll bodies reset to `isKinematic = true` and `Animator` + `RigBuilder` re-enable cleanly.

### States and Transitions

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| **Standstill_FootDab** | `v_forward < 0.8 m/s` and grounded | `v_forward >= 0.8 m/s` | Left foot planted on ground raycast (`IK_Foot_GroundDab`); right foot on rear brake peg; upright idle breathing. |
| **LowSpeed_DabBlend** | `0.8 m/s <= v_forward < 2.78 m/s` (`10 km/h`) | `v_forward < 0.8` or `>= 2.78 m/s` | Inside foot (or left foot) smoothly retracts from ground dab to `IK_Foot_L/R` peg as speed passes `6–10 km/h`. |
| **Normal_Cruise** | `v_forward >= 2.78 m/s` and `abs(theta_bike) < 12°` and `tuckFactor < 0.25` | `abs(theta_bike) >= 12°` or `tuckFactor >= 0.25` or `isCrashed` | Both feet locked to pegs; relaxed profile posture (`SportTuck` / `StreetNeutral` / `AdventureUpright`); subtle wind buffeting above `120 km/h`. |
| **Aero_Tuck** | `tuckFactor >= 0.25` and `abs(theta_bike) < 22°` | `tuckFactor < 0.25` or `abs(theta_bike) >= 22°` or `isCrashed` | Spine pitches forward toward tank, elbows tuck inward, helmet lowers behind windscreen (`REF-05`). |
| **Corner_HangOff** | `abs(theta_bike) >= 12°` and `v_forward >= 2.78 m/s` | `abs(theta_bike) < 12°` or `isCrashed` | Pelvis shifts inward (`y_hip`), inside knee opens toward apex (`45–50°` knee-down in `SportTuck`), `LookAhead_Apex_Pivot` leads helmet gaze. |
| **Crashed_Ragdoll** | `BikeTelemetrySnapshot.isCrashed == true` | Respawn timer (`1.8 s`) completes | `RigBuilder` + `Animator` off; ragdoll physics active with inherited bike momentum. |

### Interactions with Other Systems

| Connected System | Direction | Interface & Data Contract | Responsibility |
|------------------|-----------|---------------------------|----------------|
| **Motorcycle Physics** | Rider IK ← Physics | `BikeTelemetrySnapshot` (`speedMs`, `leanDeg`, `yawRate`, `steerForkAngleDeg`, `tuckFactor`, `throttle`, `frontBrake`, `clutch`, `gear`, `absActive`, `shiftTriggered`, `isCrashed`) | Drives all IK offsets, tuck, hang-off, lever pulls, foot dab, and ragdoll trigger. |
| **Input & Assists (ABS/TCS/EBS)** | Rider IK ← Input | `BikeControlFrame.tuck` (manual aero tuck toggle/hold) | Allows manual straight-line tucking below `90 km/h`. |
| **Camera System** | Rider IK → Camera | `Rider_Head_VisorMount` transform, `Rider_Pelvis_Ragdoll` transform | Anchors `Helmet Visor` camera to animated/tucked helmet and `Crash_Detach` `LookAt` to ragdoll. |
| **3D Garage & Upgrades** | Rider IK ← Garage | Active bike's `RiderPostureProfileSO` (`SportTuck`, `StreetNeutral`, `AdventureUpright`) | Swaps rider posture profile and suit archetype when changing motorcycles. |

---

## Formulas

> **Unit Convention:** All internal solver math uses SI units (`m`, `s`, `rad`, `rad/s`), converting to degrees (`deg = rad * 180 / pi`) only for Unity local Euler bone offsets.

### 1. Inside Knee-Drop Hang-Off & Torso Counter-Roll (Decoupled from Chassis Lean)

```
u_lean       = clamp((abs(theta_bike) - theta_hang_start) / (theta_hang_full - theta_hang_start), 0.0, 1.0)
s_lean       = u_lean * u_lean * (3.0 - 2.0 * u_lean)
sgn          = sign(theta_bike)   // +1 right turn, -1 left turn

y_hip_target = sgn * y_hip_max * s_lean * (1.0 - 0.35 * tuckFactor)
phi_torso    = -sgn * phi_counter_max * s_lean
y_knee_hint  = sgn * y_knee_max * s_lean

y_hip        = y_hip + (y_hip_target - y_hip) * (1.0 - exp(-dt / tau_hang))
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `theta_bike` | float | `-0.873 – +0.873 rad` (`±50°`) | `BikeTelemetrySnapshot.leanDeg` | Chassis roll angle from Motorcycle Physics |
| `theta_hang_start`, `theta_hang_full` | float | `0.21 rad` (`12°`), `0.785 rad` (`45°`) | `RiderPostureProfileSO` | Lean thresholds where hang-off begins and reaches full extension |
| `y_hip_max` | float | `0.08 – 0.22 m` | `RiderPostureProfileSO` | Max lateral pelvis shift (`0.22` SportTuck, `0.15` Street, `0.08` ADV) |
| `phi_counter_max` | float | `0.14 – 0.31 rad` (`8°–18°`) | `RiderPostureProfileSO` | Upper-torso counter-roll toward vertical |
| `y_knee_max` | float | `0.10 – 0.38 m` | `RiderPostureProfileSO` | Lateral inside-knee pole-vector flare (`0.38 m` SportTuck knee-down) |
| `tau_hang` | float | `0.10 – 0.18 s` | `RiderPostureProfileSO` | Smooth hip/torso transition time constant (`0.13 s`) |

- **Expected output range:** `y_hip` within `[-0.22, +0.22] m`; `phi_torso` within `[-18°, +18°]` counter to `theta_bike`.
- **Worked Example (`SportTuck` at `48°` right lean = `+0.8378 rad`, `tuckFactor = 0.0`):**
  - `u_lean = clamp((0.8378 - 0.2094) / (0.7854 - 0.2094), 0, 1) = clamp(1.091, 0, 1) = 1.0`, `s_lean = 1.0`.
  - `y_hip_target = +1 * 0.22 * 1.0 = +0.22 m` (hips shifted `22 cm` inside right turn).
  - `phi_torso = -18.0°` counter-roll (helmet/shoulders sit at `48° - 18° = 30°` world roll instead of `48°`).
  - `y_knee_hint = +0.38 m` (right knee flares out toward asphalt/kerb per `REF-01`).

---

### 2. Low-Speed Foot-Down Dab Blend (`< 6–10 km/h`)

```
w_dab        = 1.0 - smoothstep(v_dab_full, v_dab_start, v_forward)
isLeftDab    = (abs(theta_bike) < 0.035 && abs(u_steer) < 0.15) ? true : (u_steer < 0.0)

// Active dabbing foot blends from peg IK target to raycasted ground target:
pos_foot_ik  = lerp(IK_Foot_Peg.position, IK_Foot_GroundDab.position, w_dab)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `v_forward` | float | `0.0 – 95.0 m/s` | `BikeTelemetrySnapshot.speedMs` | Forward speed (`1.67 m/s` = `6 km/h`, `2.78 m/s` = `10 km/h`) |
| `v_dab_full`, `v_dab_start` | float | `1.67 m/s`, `2.78 m/s` | `RiderIKConfigSO` | Speed window (`6–10 km/h`) for foot-down dab extension |
| `w_dab` | float | `0.0 – 1.0` | Calculated | `1.0` = boot planted on asphalt; `0.0` = boot locked on footpeg |

- **Expected output range:** `w_dab = 1.0` at standstill (`0 m/s`), `w_dab = 0.5` at `2.22 m/s` (`8 km/h`), `w_dab = 0.0` above `2.78 m/s` (`10 km/h`).

---

### 3. Apex Look-Ahead Target (`LookAhead_Apex_Pivot`)

```
t_look       = clamp(t_look_base + k_look_speed * v_forward, 1.5, 2.5)
d_arc        = max(v_forward, 4.0) * t_look
psi_apex     = clamp(yaw_rate * t_look * k_apex_gain, -psi_neck_max, +psi_neck_max)

// Local offset in HeroBike_Root horizontal plane:
pivot_local  = (d_arc * sin(psi_apex), y_eye_height, d_arc * cos(psi_apex))
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `t_look` | float | `1.5 – 2.5 s` | `RiderIKConfigSO` | Forward gaze look-ahead time horizon (`art-bible.md` §5.3) |
| `yaw_rate` | float | `-2.5 – +2.5 rad/s` | `BikeTelemetrySnapshot.yawRate` | Current motorcycle turn rate |
| `psi_neck_max` | float | `0.96 rad` (`55°`) | `RiderIKConfigSO` | Ergonomic helmet yaw clamp |

---

## Edge Cases

| Edge Case | Handling Rule | Rationale |
|-----------|---------------|-----------|
| **Rapid Chicane Flip (`-45°` to `+45°` in `0.45 s`)** | `tau_hang = 0.13 s` critically damps `y_hip` and `y_knee_hint` transitions; `IK_Pelvis_Seat` passes smoothly through center saddle without snapping. | Matches `motorcycle-physics-gdd.md` chicane feel target (`380–480 ms`) without popping limbs. |
| **Full `±32°` Steering Lock at Walking Pace** | `TwoBoneIKConstraint` max reach check clamps `IK_Pelvis_Seat` forward/yaw lean slightly (`+0.05 m` toward bar) if `distance(shoulder, IK_Hand) > 0.96 * armLength`. | Prevents elbow hyper-extension/locking when turning handlebars to full lock in parking/pit bays. |
| **Foot Dab Over Steep Curb or Pothole** | `IK_Foot_GroundDab` raycasts downward `0.60 m` from hip-side offset against `Road`/`Environment` layers; if no ground hit (e.g., airborne off cliff), `w_dab` forces `0.0` (feet return to pegs). | Prevents rider's leg from stretching infinitely into empty air during jumps. |
| **Crash While `CameraMode == HelmetVisor`** | `Cam_Crash_Detach` immediately takes `Priority = 50` on the same frame ragdoll activates, preventing first-person camera spinning wildly inside the tumbling helmet. | Protects player from severe motion sickness on crashes. |
| **Distant AI Track Rivals (`> 30 m`)** | AI rival bikes disable `RigBuilder` (`enabled = false`) beyond `30 m` and use lightweight Animator-only lean blend trees. | Saves CPU skinning/IK cost across 7 track rivals (`16.6 ms` frame budget). |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| **Motorcycle Physics** | Rider IK depends on Physics | Reads `BikeTelemetrySnapshot`, `steerForkAngleDeg`, `tuckFactor`, `isCrashed`, and shift/ABS events. |
| **Input & Assists (ABS/TCS/EBS)** | Rider IK depends on Input | Reads `BikeControlFrame.tuck` for manual aero tuck. |
| **Camera System** | Camera depends on Rider IK | Reads `Rider_Head_VisorMount` (`Helmet Visor`) and `Rider_Pelvis_Ragdoll` (`Crash_Detach`). |
| **3D Garage & Upgrades** | Rider IK depends on Garage | Receives active `RiderPostureProfileSO` (`SportTuck`, `StreetNeutral`, `AdventureUpright`) on bike swap. |

---

## Tuning Knobs

All rider IK parameters are stored in `RiderIKConfigSO` and per-archetype `RiderPostureProfileSO` assets under `Assets/Data/RiderIK/`.

### Feel & Posture Knobs

| Parameter | SO Asset & Field | Current Value (`StreetNeutral`) | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|--------------------------------|------------|-------------------|-------------------|-----------|
| `y_hip_max` | `RiderPostureProfileSO.maxHipOffsetM` | `0.15 m` | `0.06 – 0.25 m` | More dramatic MotoGP hang-off | Rider stays centered on seat | Differentiates `SportTuck` (`0.22 m`) from `ADV` (`0.08 m`). |
| `phi_counter_max` | `RiderPostureProfileSO.maxCounterRollDeg` | `12.0°` | `0.0° – 22.0°` | Upper body stays more upright in turns | Body leans locked with bike | Creates authentic rider weight-inside-bike silhouette. |
| `tau_hang` | `RiderPostureProfileSO.hangSmoothTime` | `0.13 s` | `0.08 – 0.25 s` | Lazier, heavier weight shift | Snappier, twitchier hip slide | Matches `0.45 s` chicane transition timing. |
| `v_tuck_start/full` | `RiderIKConfigSO.autoTuckSpeedsMs` | `25.0 / 50.0 m/s` | `20–35 / 40–65` | Auto-tuck engages only at extreme speed | Rider tucks early at city speeds | Keeps upright posture in city (`REF-03`), tucked at track speed (`REF-05`). |

### Gate Knobs (Thresholds)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|---------------|-----------|-------------------|-------------------|-----------|
| `theta_hang_start` | `RiderPostureProfileSO.hangStartDeg` | `12.0°` | `8.0° – 18.0°` | Hang-off only in deep corners | Rider shifts hips on gentle bends | Avoids restless hip fidgeting on straight highways. |
| `v_dab_full/start` | `RiderIKConfigSO.footDabSpeedsMs` | `1.67 / 2.78 m/s` | `1.2–2.0 / 2.4–3.5` | Foot stays down longer as bike accelerates | Foot snaps onto peg sooner | Matches natural `6–10 km/h` walking-pace balance. |

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| **Inside Knee-Drop (`> 42°`)** | Knee slider skims asphalt; triggers subtle friction spark/dust VFX when `theta_bike >= 46°` (`REF-01`) | Subtle slider scrape hiss (track only) | High |
| **Gearshift (`shiftTriggered`)** | Left boot performs crisp `140 ms` upward/downward toe-tap on `IK_Foot_L` | Quickshifter mechanical click / exhaust pop | Medium |
| **Brake / Clutch Input** | `Lever_Brake_R` / `Lever_Clutch_L` rotate `0°–18°` synchronized with index/middle finger curl (`REF-02`) | Hydraulic ABS solenoid chatter on `absActive` | High |
| **Crash Ragdoll** | Instant `RigBuilder` release + ragdoll tumble | Impact thud + leather slide | High |

---

## Game Feel

### Feel Reference

> Should capture the **athletic, weight-shifting hang-off kinematics of *Ride 5* / *MotoGP***—hands never sliding off grips, knees opening cleanly into apexes, and boots planting naturally at stops. **Anti-reference:** NOT rigid mannequin riders welded to the tank at `50°` lean, and NOT floaty IK limbs that detach from handlebars during full-lock U-turns.

### Feel Acceptance Criteria

- [ ] Switching bikes between `SportTuck`, `StreetNeutral`, and `AdventureUpright` produces an immediately recognizable rider silhouette in `Chase` and `3D Garage` views.
- [ ] Slowing to a stop at a city intersection smoothly drops the left boot onto the asphalt (`< 6–10 km/h`) without clipping through the ground.

---

## UI Requirements

*(No dedicated HUD widgets owned by Rider IK; telemetry like `tuckFactor` and `leanDeg` is surfaced by UI Toolkit HUD/Menus via `BikeTelemetrySnapshot`.)*

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| `BikeTelemetrySnapshot` | [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) | `speedMs`, `leanDeg`, `steerForkAngleDeg`, `tuckFactor`, `isCrashed` | Data dependency |
| `Rider_Head_VisorMount` & ragdoll pelvis | [camera-system-gdd.md](file:///E:/MOTO-VERSE/design/gdd/camera-system-gdd.md) | `Helmet Visor` & `Crash_Detach` targets | Ownership handoff |
| `IK_Hand_L/R`, `IK_Foot_L/R`, `LookAhead_Apex_Pivot` | [ASSET_PRODUCTION_STRATEGY.md](file:///E:/MOTO-VERSE/design/art/ASSET_PRODUCTION_STRATEGY.md) | Section 4.1 Hero Bike hierarchy | Rigging contract |
| `art-bible.md` Section 5 & 8.2 | [art-bible.md](file:///E:/MOTO-VERSE/design/art/art-bible.md) | Archetype silhouettes, LOD0 `<= 35k` tris, 4-bone skinning | Art & perf budget |

---

## Acceptance Criteria

- [ ] **Animation Rigging Compliance:** Rider uses Unity `Animator` + `com.unity.animation.rigging` (`RigBuilder`, `TwoBoneIKConstraint`, `MultiAimConstraint`) bound to `IK_Hand_L/R`, `IK_Foot_L/R`, `IK_Pelvis_Seat`, and `LookAhead_Apex_Pivot`.
- [ ] **All Three Posture Profiles:** Swapping `RiderPostureProfileSO` (`SportTuck`, `StreetNeutral`, `AdventureUpright`) updates torso pitch, elbow spread, and hang-off limits cleanly at runtime.
- [ ] **Grip & Lever Lock:** Hands stay within `<= 0.005 m` of `IK_Hand_L/R` through full `±32°` steering lock and `±50°` lean; index/middle fingers track `u_brake_f` and `u_clutch` (`0°–18°`).
- [ ] **Knee-Drop Hang-Off Decoupling:** At `48°` right lean in `SportTuck`, `IK_Pelvis_Seat` shifts `+0.22 m` right, upper torso counter-rolls `-18°`, and inside knee flares `+0.38 m` without clipping the fuel tank.
- [ ] **Low-Speed Foot Dab:** Below `1.67 m/s` (`6 km/h`), `w_dab == 1.0` plants the boot on `roadHitY`; above `2.78 m/s` (`10 km/h`), `w_dab == 0.0` locks both boots onto `IK_Foot_L/R`.
- [ ] **Crash Ragdoll & Performance:** On `isCrashed == true`, `RigBuilder` disables and ragdoll activates in `<= 1 frame`; player IK solve completes in `<= 0.40 ms` CPU at `60 FPS` (`<= 35k` tris LOD0, `FourBones` skinning).

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|------------|
| Should `AdventureUpright` support a dedicated "Stand on Pegs" toggle or auto-stand over rough gravel shoulders in Region C? | Game Designer | Before Vertical Slice | Pending Region C off-road shoulder scope |
| Should `Helmet Visor` view hide the rider's own head/helmet mesh (keeping torso/arms visible) via camera culling mask or dedicated LOD? | Technical Artist | Before Milestone A | Pending Milestone A PlayMode rig test |
