# Motorcycle Physics & Vehicle Dynamics

> **Status**: Designed
> **Author**: Game Designer Agent
> **Last Updated**: 2026-11-12
> **Last Verified**: 2026-11-12
> **Implements Pillar**: Authentic Visceral Motorcycle Feel & Accessible Mastery

---

## Summary

The Motorcycle Physics & Vehicle Dynamics system simulates authentic single-track two-wheeled handling across Street/Sport, Supersport Track, and Adventure Touring motorcycles in Unity 6.3 LTS. It governs engine torque and 6-speed gearbox delivery, speed-dependent countersteering and lean equilibrium, combined-slip Pacejka tyre grip with live rain/wetness scaling, telescopic front and monoshock rear suspension forces, wheelie/stoppie longitudinal weight transfer, and a tunable stability assist layer—all driven by externalized `ScriptableObject` profiles.

> **Quick reference** — Layer: `Core` · Priority: `MVP` · Key deps: `Input & Assists (ABS/TCS/EBS)`, `Road & World Streaming`

---

## Overview

Motorcycle Physics & Vehicle Dynamics is the core simulation engine that turns player throttle, front/rear brake, clutch, gearshift, tuck, and steering inputs into believable two-wheeled motion on asphalt, FIA circuit kerbs, tunnel concrete, and mountain gravel shoulders. Unlike four-wheeled car physics, a motorcycle cannot steer purely by turning its front wheel at speed; it must countersteer to initiate body roll, balance centrifugal force against gravity and tyre camber thrust at up to 50° lean angles, transfer weight sharply across two small tyre contact patches under acceleration or braking, and react honestly when rain slicks the road. All vehicle parameters live in modular `ScriptableObject` assets so designers and the 3D Garage upgrade pipeline can tune distinct bike archetypes without modifying code.

---

## Player Fantasy

When riding in MOTO VERSE, the player should feel the **visceral razor's edge between raw mechanical power and graceful balance** (MDA Aesthetics: **Sensation**, **Challenge**, **Fantasy**, **Discovery**):

- **Cornering Mastery (Competence & Flow):** Flicking a sportbike through a countersteer snap into a 48° golden-hour track apex (REF-01), feeling the suspension settle onto the bump-stops, and rolling smoothly onto the throttle as the bike stands itself up out of the turn.
- **Weight & Danger (Sensation):** Feeling the front forks dive under trail-braking into a city intersection, the front tyre lightening over cresting mountain asphalt, and the rear tyre squirming softly under throttle on rain-soaked night streets (REF-06) before Traction Control or rider counter-input catches it.
- **Machine Identity (Autonomy):** Immediately distinguishing a razor-sharp 14,500 RPM Supersport (REF-05) from a torque-rich Streetfighter (REF-02/03) or a long-travel Adventure Tourer soaking up mountain road imperfections (REF-04).

---

## Detailed Design

### Core Rules

1. **Deterministic Physics Sub-Stepping:** The simulation executes in `FixedUpdate` at `120 Hz` (`dt = 0.008333 s`, or `60 Hz` Unity fixed timestep with `2x` internal physics sub-steps per fixed frame, `dt_sub = 0.008333 s`) to prevent high-speed tyre slip oscillation, suspension chatter, and countersteer PID instability.
2. **Rigid Body & Mechanical Hierarchy:**
   - The chassis root uses a single Unity `Rigidbody` with an explicit inertia tensor (`I_xx` roll, `I_yy` pitch, `I_zz` yaw) and dynamically adjusted Center of Mass (`CoM`) offset based on rider tuck/hang-off state (`tuckFactor in [0, 1]`).
   - Visual and ray/sphere-cast wheel assemblies follow the mechanical hierarchy established in REF-02: `SteeringPivot -> TripleClamp -> FrontForkUpper -> FrontForkLower (slides along rake axis) -> FrontWheelPivot (spin) + BrakeCaliper (fixed to fork lower)`, and `SwingarmPivot -> RearWheelPivot`.
3. **Terrain-Normal Raycast/Spherecast Grounding:** Front and rear wheel contact is sampled via multi-ray or `SphereCast` along each suspension strut axis (`phi_rake` for front, swingarm arc vertical for rear) returning hit distance, surface normal `n_hit`, surface material ID (`Asphalt`, `WetPuddle`, `CircuitKerb`, `ConcreteTunnel`, `GravelShoulder`), and local road velocity.
4. **Powertrain & Sequential 6-Speed Gearbox:**
   - Neutral (`0`) and Gears `1–6` with sequential up/down shifting (`shiftDuration = 0.08–0.14 s` torque-cut quickshifter on sport/track bikes, `0.18 s` clutch blip on touring bikes).
   - Engine RPM tracks rear wheel angular velocity through the active gear ratio and final drive when clutch is engaged (`c = 1`), and blends smoothly toward free-rev throttle RPM when clutch is pulled (`c < 1`) or during downshift rev-matching.
   - Closed-throttle engine braking generates negative wheel torque proportional to RPM; **EBS (Engine Brake Control)** clamps negative slip ratio so aggressive downshifts do not lock the rear tyre.
5. **Dual-Regime Steering (Low-Speed Direct vs. High-Speed Countersteer):**
   - Below `v_cs_low` (`3.0 m/s` / `10.8 km/h`), steering input directly turns the front fork toward `delta_max_low` (`±28°`) while roll angle stays upright near `0°` (`<= 8°`) for parking-lot/pit-lane maneuverability.
   - Above `v_cs_high` (`10.0 m/s` / `36.0 km/h`), steering input sets a speed- and wetness-clamped `theta_target` lean angle (`±50°` Supersport, `±45°` Street, `±38°` ADV). A closed-loop countersteering controller rotates the front fork *opposite* the desired lean (`delta_fork < 0` to lean right) to swing the contact patches out from under the CoM, then settles `delta_fork` slightly *into* the turn once equilibrium lean is reached.
6. **Combined-Slip Tyre Model & Wetness Scaling:**
   - Longitudinal force `F_x` (from drive/brake torque vs. slip ratio `kappa`) and lateral force `F_y` (from slip angle `alpha` plus motorcycle camber thrust `F_camber`) are computed independently via Pacejka Magic Formula curves, scaled by load-sensitive normal force `F_z` and surface/wetness friction `mu_eff`, then clamped inside the **Friction Ellipse** (`u_util <= 1.0`).
   - Road wetness (`0.0` dry to `1.0` heavy rain, supplied by `ISurfaceConditionProvider`) smoothly lowers peak grip to `0.65x–0.78x` depending on tyre compound (`Slick`, `StreetSport`, `DualSport`) and introduces speed-dependent hydroplaning penalty above `v_hydro` in deep puddles.
7. **Independent Front/Rear Brakes & Rider Aids (ABS / TCS / EBS):**
   - Player controls separate front brake (`u_brake_f`) and rear brake (`u_brake_r`), or optional unified braking preset in Input settings.
   - **ABS** pulses/scales brake torque whenever wheel slip ratio falls below `-kappa_abs_thresh` (`-0.14`) and caps front brake torque if rear load drops below `F_z_rear_min_ebs` (anti-stoppie).
   - **TCS** scales engine throttle torque whenever rear longitudinal slip ratio exceeds `+kappa_tcs_thresh` (`+0.12`) or lean-adjusted slip limit, and applies anti-wheelie cut if pitch angle exceeds `psi_wheelie_tcs_max`.
8. **Wheelie, Stoppie & Crash Thresholds:**
   - Dynamic pitch torque around the grounded axle allows natural power wheelies when front normal load hits `0` and stoppies when rear normal load hits `0` (if EBS/anti-stoppie is disabled or set to Sport/Off).
   - Exceeding `theta_crash` (`±68°` roll) or `psi_crash` (`+72°` loop-out wheelie / `-60°` endo stoppie) or high-impulse head-on impact (`Delta_v > v_crash_impact`) triggers the `Crashed` state, detaching/ragdolling visual rider via `Rider IK` and initiating fast recovery respawn.
9. **Externalized ScriptableObject Architecture:** Every numeric constant is stored in five modular `ScriptableObject` assets per bike (`EnginePowertrainConfigSO`, `BikeChassisConfigSO`, `SuspensionConfigSO`, `TyreCompoundConfigSO`, `StabilityAssistConfigSO`) under `Assets/Data/Physics/`. Zero magic numbers in C# simulation scripts.

### States and Transitions

| State | Entry Condition | Exit Condition | Behavior |
|-------|----------------|----------------|----------|
| **Standstill** | `v < 0.8 m/s` and `throttle < 0.05` and grounded | `throttle >= 0.05` or `v >= 0.8 m/s` or grade roll > `0.8 m/s` | Virtual kickstand/foot-down stabilization keeps roll clamped within `±2°`; parking brake holds against gentle slopes; engine idles at `RPM_idle`. |
| **LowSpeedManoeuvre** | `0.8 m/s <= v < 10.0 m/s` and grounded | `v < 0.8 m/s` (to Standstill) or `v >= 10.0 m/s` (to HighSpeedLean) | Blends smoothly (`w_cs`) from direct fork steering to countersteer lean; lean angle ceiling scales up with speed; rider puts inside foot out at walking pace. |
| **HighSpeedLean** | `v >= 10.0 m/s` and both wheels grounded | `v < 10.0 m/s` (to LowSpeedManoeuvre), `F_z_front == 0` (to Wheelie), `F_z_rear == 0` (to Stoppie), or both `F_z == 0` (to Airborne) | Full countersteer-to-lean control, camber thrust, high-speed gyroscopic stabilization, aerodynamic drag/downforce, and rider hang-off CoM shift. |
| **Wheelie** | `F_z_front <= 0` and `F_z_rear > 0` and `psi_pitch > 2.5°` | `F_z_front > 0` (soft touchdown) or `psi_pitch > psi_crash` (to Crashed) or `F_z_rear == 0` (to Airborne) | Pitch pivots around rear contact patch; front fork extends to `x_travel = 0`; front brake/lateral steering authority drops to zero; rear brake or throttle modulation controls pitch. |
| **Stoppie** | `F_z_rear <= 0` and `F_z_front > 0` and `psi_pitch < -2.5°` | `F_z_rear > 0` (touchdown) or `psi_pitch < -psi_endo_crash` (to Crashed) or `F_z_front == 0` (to Airborne) | Pitch pivots around front contact patch; rear suspension extends fully; front tyre carries 100% normal load; releasing front brake restores rear contact. |
| **Airborne** | Both `F_z_front == 0` and `F_z_rear == 0` for `> 0.05 s` | Either wheel regains ground contact | Suspension extends to full droop; mid-air pitch/roll gyro control (`omega_air_pitch`, `omega_air_roll`) responds lightly to stick/brake/throttle; landing checks suspension impulse. |
| **Sliding / Lowside** | `abs(alpha_rear) > 0.35 rad` or `abs(theta) > theta_max + 6°` while grounded | Slip recovers `< 0.20 rad` (to HighSpeedLean) or `abs(theta) > theta_crash` (to Crashed) | Rear tyre saturates friction ellipse; Stability Assist applies counter-yaw damping if enabled; sparks/scrape SFX trigger if chassis/peg colliders touch asphalt. |
| **Crashed** | `abs(theta) > theta_crash`, loop-out/endo, or impact impulse `> J_crash` | Respawn timer (`1.8 s`) completes | Physics switches to free rigidbody tumble with drag; input locked; Mission/Camera/Rider IK notified of crash event; resets upright at nearest safe road spline node. |

### Interactions with Other Systems

| Connected System | Direction | Interface & Data Contract | Responsibility |
|------------------|-----------|---------------------------|----------------|
| **Input & Assists (ABS/TCS/EBS)** | Physics ← Input | `BikeControlFrame` (`steer`, `throttle`, `frontBrake`, `rearBrake`, `clutch`, `shiftUp`, `shiftDown`, `tuck`) + `AssistPreset` (`absLevel`, `tcsLevel`, `ebsLevel`, `stabilityLevel`) | Input shapes raw sticks/triggers; Physics executes closed-loop ABS/TCS/EBS modulation and outputs intervention booleans. |
| **Road & World Streaming** | Physics ← World | `SurfaceContactSample` (`surfaceId`, `muRoadType`, `bumpHeight`, `bankingNormal`, `isPitLaneSpeedLimited`) | World provides road colliders, surface material tags, and spline recovery points on crash. |
| **Weather & Day/Night** | Physics ← Weather (via `ISurfaceConditionProvider`) | `roadWetness` (`0.0–1.0`), `windVector` (crosswind force in Mountain gorge) | Weather updates global wetness scalar; Physics scales tyre friction (`0.65x–0.78x`) and applies subtle lateral wind pressure. |
| **3D Garage & Upgrades** | Physics ← Garage | `BikeLoadoutData` selecting/modifying `EnginePowertrainConfigSO`, `BikeChassisConfigSO`, `SuspensionConfigSO`, `TyreCompoundConfigSO` | Garage swaps active bike archetype and part multipliers; Physics instantiates `ResolvedBikeSpec` on spawn/exit garage. |
| **Camera System** | Physics → Camera | `BikeTelemetrySnapshot` (`speedMs`, `leanDeg`, `pitchDeg`, `yawRate`, `frontCompression`, `isWheelie`, `isCrashed`) | Camera reads telemetry for speed-FOV, lean horizon tilt, and suspension shake. |
| **Rider IK & Animation** | Physics → Rider IK | `BikeTelemetrySnapshot` + `steerForkAngleDeg`, `tuckFactor`, `targetLeanDeg`, `throttle`, `frontBrake`, `gear` | Rider IK positions hands/feet/torso hang-off and triggers shift/crash animations. |
| **Audio System** | Physics → Audio | `BikeTelemetrySnapshot` (`rpm`, `rpmNormalized`, `throttleLoad`, `gear`, `slipRatioRear`, `slipAngleFront`, `slipAngleRear`, `suspVelFront`, `suspVelRear`, `surfaceId`) | Audio synthesizes engine harmonics, exhaust pops, tyre screech/wet hiss, and suspension bottoming thuds. |
| **UI Toolkit HUD/Menus** | Physics → UI | `BikeTelemetrySnapshot` (`speedKmh`, `rpm`, `rpmRedline`, `gear`, `absActive`, `tcsActive`, `ebsActive`, `leanDeg`) | HUD updates circular tach/speedometer, gear readout, and assist warning lamps. |
| **Traffic AI & Mission Modes** | Physics → Traffic/Missions | `BikeWorldPose` (position, velocity vector, forward speed, `isCrashed`, current road spline progress) | Traffic evaluates near-misses/avoidance; Missions validate checkpoints, speed traps, and race lap times. |

---

## Formulas

> **Unit Convention:** All internal physics formulas operate in strict SI units (`m`, `s`, `kg`, `N`, `N·m`, `rad`, `rad/s`). Conversions to player-facing units (`km/h = v * 3.6`, `deg = rad * 180 / pi`) occur only at the `BikeTelemetrySnapshot` boundary.

### 1. Engine Torque, RPM & Gearbox Transmission

```
omega_w      = v_wheel_rear / R_r
RPM_wheel    = (omega_w * 60 / (2 * pi)) * g_i * g_final
RPM_free     = RPM_idle + u_throttle * (RPM_launch - RPM_idle)
RPM_target   = lerp(RPM_free, clamp(RPM_wheel, RPM_idle, RPM_max), c_clutch)
RPM_next     = clamp(RPM + (RPM_target - RPM) * (1 - exp(-dt / tau_rpm)), RPM_idle, RPM_max)

if (RPM_next >= RPM_max and revCutTimer <= 0): revCutActive = true
if (RPM_next <= RPM_max - RPM_hyst): revCutActive = false

T_drive_eng  = (revCutActive ? 0 : u_throttle * T_peak * f_torque(RPM_next / RPM_max))
T_brake_eng  = (1 - u_throttle) * T_eng_brake_max * ((RPM_next - RPM_idle) / (RPM_max - RPM_idle))
T_engine     = T_drive_eng - max(0, T_brake_eng)
T_wheel_raw  = T_engine * g_i * g_final * eta_drivetrain * c_clutch
F_drive_raw  = T_wheel_raw / R_r
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `v_wheel_rear` | float | `0.0 – 105.0 m/s` | Physics state | Linear tangential speed of rear wheel (`omega_w * R_r`) |
| `R_r` | float | `0.28 – 0.34 m` | `BikeChassisConfigSO` | Loaded rear tyre rolling radius |
| `g_i` | float | `0.0` (N), `0.95 – 2.80` | `EnginePowertrainConfigSO` | Gear ratio for active gear `i in {0..6}` |
| `g_final` | float | `2.30 – 3.20` | `EnginePowertrainConfigSO` | Final drive sprocket ratio (`rearTeeth / frontTeeth`) |
| `c_clutch` | float | `0.0 – 1.0` | Calculated | Clutch engagement (`0` = disengaged/neutral/shift cut, `1` = locked) |
| `RPM_idle`, `RPM_max` | float | `1100–1500`, `9000–15500` | `EnginePowertrainConfigSO` | Idle floor and redline ceiling |
| `tau_rpm` | float | `0.03 – 0.12 s` | `EnginePowertrainConfigSO` | Crankshaft inertia lag constant |
| `T_peak` | float | `65.0 – 210.0 N·m` | `EnginePowertrainConfigSO` | Peak crankshaft torque |
| `f_torque(x)` | curve | `0.25 – 1.00` | `EnginePowertrainConfigSO` | Normalized `AnimationCurve` torque lookup vs. `RPM / RPM_max` |
| `eta_drivetrain` | float | `0.86 – 0.94` | `EnginePowertrainConfigSO` | Chain/gearbox mechanical efficiency |

- **Expected output range:** `F_drive_raw` from `-1,800 N` (heavy closed-throttle engine braking in Gear 1) to `+5,200 N` (full-throttle launch in Gear 1 on Supersport).
- **Edge case:** In Neutral (`i = 0`, `g_0 = 0`), force `c_clutch = 0` so `RPM_target = RPM_free` and `T_wheel_raw = 0` without dividing by zero.
- **Worked Example (Hero Street/Sportbike matching REF-03 HUD: `118 km/h`, Gear `4`):**
  - Given `v_wheel_rear = 118 / 3.6 = 32.78 m/s`, `R_r = 0.31 m`, `g_4 = 1.55`, `g_final = 2.88`, `c_clutch = 1.0`, `u_throttle = 0.60`, `T_peak = 114 N·m`, `RPM_max = 12,000`, `eta_drivetrain = 0.90`, and `f_torque(0.376) = 0.72`:
  - `omega_w = 32.78 / 0.31 = 105.74 rad/s` (`1,009.8 rpm` wheel).
  - `RPM_wheel = 1,009.8 * 1.55 * 2.88 = 4,507.6 rpm` (`RPM / RPM_max = 0.376`).
  - `T_engine = 0.60 * 114 * 0.72 - (1 - 0.60) * 14 * (4507.6 - 1300) / (12000 - 1300) = 49.25 - 1.68 = 47.57 N·m` (with engine braking active only when `u_throttle < 0.02`: `T_engine = 49.25 N·m`).
  - `T_wheel_raw = 49.25 * 1.55 * 2.88 * 0.90 * 1.0 = 197.87 N·m`.
  - `F_drive_raw = 197.87 / 0.31 = 638.3 N`.

---

### 2. Countersteering & Target Lean Angle

```
v_safe         = max(v_forward, 0.0)
w_cs           = smoothstep(v_cs_low, v_cs_high, v_safe)
theta_max_eff  = theta_max_bike * (1 - k_wet_lean * wetness * assistLevel) * clamp(v_safe / v_full_lean, 0.16, 1.0)
theta_target   = sign(u_steer) * pow(abs(u_steer), gamma_steer) * theta_max_eff

delta_direct   = u_steer * delta_max_low * (1 - w_cs)
e_theta        = theta_target - theta
delta_cs       = w_cs * clamp(-k_p_cs * e_theta + k_d_cs * theta_dot + k_ss * theta, -delta_max_high, delta_max_high)
delta_fork     = delta_direct + delta_cs

I_xx * theta_ddot = m * g * h_cm * sin(theta) - (F_y_front + F_y_rear) * h_cm * cos(theta)
                    + k_cs_roll * v_safe * (-delta_cs) + tau_stab_assist
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `u_steer` | float | `-1.0 – +1.0` | `BikeControlFrame` | Player horizontal steer input (`+1` = right) |
| `v_cs_low`, `v_cs_high` | float | `2.5–4.0`, `8.0–12.0 m/s` | `BikeChassisConfigSO` | Speed window blending direct steer to countersteer |
| `theta_max_bike` | float | `0.66 – 0.87 rad` (`38–50°`) | `BikeChassisConfigSO` | Maximum mechanical lean angle (pegs/fairing limit) |
| `gamma_steer` | float | `1.0 – 1.8` | `StabilityAssistConfigSO` | Input exponent (`> 1.0` gives finer mid-stick precision) |
| `theta`, `theta_dot` | float | `±1.2 rad`, `±4.0 rad/s` | Physics state | Current chassis roll angle (`+` right) and roll rate |
| `k_p_cs`, `k_d_cs`, `k_ss` | float | `0.10–0.28`, `0.02–0.08`, `0.06–0.18` | `BikeChassisConfigSO` | Countersteer P/D gains and steady-state into-turn gain |
| `delta_max_low`, `delta_max_high` | float | `0.49 rad` (`28°`), `0.14 rad` (`8°`) | `BikeChassisConfigSO` | Steering lock bounds at low vs. highway speeds |

- **Expected output range:** `theta_target` within `[-0.87, +0.87] rad` (`±50°`); `delta_fork` within `[-0.49, +0.49] rad`.
- **Steady-state cornering equilibrium:** At constant lean `theta` and speed `v`, `tan(theta_eq) = v^2 / (g * R_turn)`.
- **Edge case:** At `v_safe < 0.8 m/s` (`Standstill`), `delta_cs = 0` and virtual kickstand torque holds `theta` within `±0.035 rad` (`±2°`) so the bike never tips over at red lights.
- **Worked Example (REF-01 Track Sportbike initiating a 50° right turn at `126 km/h` = `35.0 m/s`, dry track):**
  - Given `theta_max_bike = 50° (0.8727 rad)`, `wetness = 0.0`, `v_full_lean = 12.0 m/s`, `u_steer = +1.0`, `k_p_cs = 0.18`, `k_d_cs = 0.04`, `k_ss = 0.12`, `delta_max_high = 8.0° (0.1396 rad)`:
  - At turn-in (`theta = 0°`, `theta_dot = 0`, `w_cs = 1.0`): `theta_target = +0.8727 rad`, `e_theta = +0.8727 rad`.
    `delta_cs = clamp(-0.18 * 0.8727 + 0 + 0, -0.1396, 0.1396) = -0.1396 rad` (`-8.0°` sharp LEFT countersteer to kick the wheels left and roll the bike right).
  - At steady-state apex (`theta = 45° = 0.7854 rad`, `e_theta = 0`, `theta_dot = 0`):
    `delta_cs = +0.12 * 0.7854 = +0.0942 rad` (`+5.4°` settled INTO the right turn), giving turn radius `R_turn = 35^2 / (9.81 * tan(45°)) = 124.9 m` (`1.00 g` lateral acceleration).

---

### 3. Longitudinal & Lateral Tyre Grip (with Rain/Wetness Multiplier)

```
mu_surface  = mu_compound * mu_road_type * (1 - (1 - k_rain_min) * wetness)
mu_hydro    = 1 - k_hydro * max(0.0, wetness - 0.75) * clamp((v_long - v_hydro) / 15.0, 0.0, 1.0)
mu_eff      = mu_surface * mu_hydro

v_x_safe    = max(abs(v_long), 0.5)
kappa       = clamp((omega_w * R_w - v_long) / v_x_safe, -1.0, 1.0)
alpha       = atan2(-v_lat, v_x_safe)

f_pacejka(x, B, C, E) = sin(C * atan(B * x - E * (B * x - atan(B * x))))
F_peak      = mu_eff * F_z * pow(max(F_z, 1.0) / F_z_nom, -lambda_load)

F_x_raw     = F_peak * f_pacejka(kappa, B_x, C_x, E_x)
F_camber    = k_camber * F_z * mu_eff * sin(theta)
F_y_raw     = F_peak * f_pacejka(alpha, B_y, C_y, E_y) + F_camber

u_util      = sqrt((F_x_raw / max(F_peak, 1.0))^2 + (F_y_raw / max(F_peak, 1.0))^2)
if (u_util > 1.0):
    F_x = F_x_raw / u_util
    F_y = F_y_raw / u_util
else:
    F_x = F_x_raw
    F_y = F_y_raw
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `mu_compound` | float | `0.92 – 1.25` | `TyreCompoundConfigSO` | Dry compound base grip (`0.92` Dual-Sport, `1.05` Street, `1.25` Slick) |
| `mu_road_type` | float | `0.65 – 1.05` | `SurfaceContactSample` | Surface multiplier (`1.0` Asphalt, `0.95` Concrete, `0.78` Gravel) |
| `wetness` | float | `0.0 – 1.0` | `ISurfaceConditionProvider` | Global rain/puddle wetness scalar from Weather system |
| `k_rain_min` | float | `0.65 – 0.78` | `TyreCompoundConfigSO` | Wet-grip retention floor at `wetness = 1.0` (`0.65` Slick, `0.74` Street, `0.78` Dual-Sport) |
| `k_hydro`, `v_hydro` | float | `0.25`, `22.0 m/s` | `TyreCompoundConfigSO` | Puddle hydroplaning severity and onset speed (`79.2 km/h`) |
| `F_z`, `F_z_nom` | float | `0 – 4,500 N`, `1,350 N` | Suspension solver | Instantaneous tyre normal load and nominal reference load |
| `lambda_load` | float | `0.06 – 0.12` | `TyreCompoundConfigSO` | Tyre load-sensitivity exponent |
| `k_camber` | float | `0.65 – 0.85` | `TyreCompoundConfigSO` | Camber thrust coefficient from motorcycle lean angle `theta` |
| `B, C, E` | float | `B: 10–16, C: 1.4–1.9, E: 0.4–0.9` | `TyreCompoundConfigSO` | Pacejka Magic Formula shape factors (longitudinal `x` & lateral `y`) |

- **Expected output range:** `mu_eff` ranges from `0.48` (gravel/wet) to `1.25` (warm dry slicks); `sqrt(F_x^2 + F_y^2) <= F_peak` whenever `F_z > 0`.
- **Edge case:** `v_x_safe = max(abs(v_long), 0.5)` prevents division-by-zero at standstill; when `F_z <= 0` (airborne/wheelie/stoppie), immediately return `F_x = 0, F_y = 0`.
- **Worked Example (REF-06 Rainy Night City Street — Street Sport rear tyre at `25.0 m/s` = `90 km/h`, `wetness = 0.90`, `theta = 25°`, `F_z = 1,400 N`):**
  - Given `mu_compound = 1.05`, `mu_road_type = 1.0`, `k_rain_min = 0.74`, `F_z_nom = 1,350 N`, `lambda_load = 0.08`, `k_camber = 0.75`, `v_hydro = 22.0 m/s`, `k_hydro = 0.25`:
  - `mu_surface = 1.05 * 1.0 * (1 - (1 - 0.74) * 0.90) = 1.05 * 0.766 = 0.8043`.
  - `mu_hydro = 1 - 0.25 * (0.90 - 0.75) * ((25.0 - 22.0) / 15.0) = 1 - 0.0075 = 0.9925`.
  - `mu_eff = 0.8043 * 0.9925 = 0.7983` (~76% of dry `1.05` grip).
  - `F_peak = 0.7983 * 1400 * (1400 / 1350)^(-0.08) = 1117.6 * 0.9971 = 1,114.4 N`.
  - With slip values yielding `f_pacejka_x = 0.92` (`F_x_raw = 1,025.2 N`) and `f_pacejka_y = 0.60` plus `F_camber = 0.75 * 1400 * 0.7983 * sin(25°) = 354.2 N` (`F_y_raw = 668.6 + 354.2 = 1,022.8 N`):
  - `u_util = sqrt((1025.2 / 1114.4)^2 + (1022.8 / 1114.4)^2) = 1.2995 > 1.0`.
  - Friction ellipse clamped forces: `F_x = 1025.2 / 1.2995 = 788.9 N`, `F_y = 1022.8 / 1.2995 = 787.1 N`.

---

### 4. Suspension Spring-Damper Forces

```
x_comp   = clamp(L_free - L_hit, 0.0, x_travel)
x_dot    = (x_comp - x_comp_prev) / dt
c_eff    = (x_dot >= 0.0) ? c_bump : c_rebound
F_stop   = k_stop * max(0.0, x_comp - 0.85 * x_travel)^2
F_strut  = max(0.0, F_preload + k_spring * x_comp + c_eff * x_dot + F_stop)
F_z      = (L_hit < L_free) ? F_strut * cos(phi_strut) : 0.0
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `L_free` | float | `0.25 – 0.45 m` | `SuspensionConfigSO` | Unloaded strut/wheel ray length |
| `x_travel` | float | `0.11 – 0.23 m` | `SuspensionConfigSO` | Max compression travel (`0.12 m` Sport, `0.22 m` ADV REF-04) |
| `F_preload` | float | `200 – 650 N` | `SuspensionConfigSO` | Static spring preload force |
| `k_spring` | float | `12,000 – 45,000 N/m` | `SuspensionConfigSO` | Linear spring rate (`Front` 15–22k, `Rear` 30–45k equiv.) |
| `c_bump`, `c_rebound` | float | `900–2,800`, `1,400–3,800 N·s/m` | `SuspensionConfigSO` | Asymmetric compression and rebound damping coefficients |
| `k_stop` | float | `2.0e6 – 6.0e6 N/m^2` | `SuspensionConfigSO` | Progressive hydraulic bottoming bump-stop stiffness |
| `phi_strut` | float | `0.0 – 0.47 rad` (`0–27°`) | `BikeChassisConfigSO` | Strut angle vs. road normal (`phi_rake` front, `~0°` rear equiv.) |

- **Expected output range:** `F_strut` from `0 N` (airborne) to `6,500 N` (hard landing on bump-stop).
- **Edge case:** During rapid rebound (`x_dot << 0`), `F_preload + k_spring * x_comp + c_rebound * x_dot` could go negative; `max(0.0, ...)` prevents the suspension from pulling the bike downward toward the road like glue.
- **Worked Example (REF-02/03 Inverted Front Fork under moderate city braking):**
  - Given `k_spring = 18,000 N/m`, `F_preload = 350 N`, `x_travel = 0.120 m`, `phi_strut = 24°` (`cos(24°) = 0.9135`), `c_bump = 1,600 N·s/m`, `x_comp = 0.075 m` (`< 0.102 m` so `F_stop = 0`), `x_dot = +0.25 m/s`:
  - `F_strut = max(0, 350 + 18000 * 0.075 + 1600 * 0.25 + 0) = 350 + 1350 + 400 = 2,100 N`.
  - `F_z_front = 2100 * 0.9135 = 1,918.4 N`.

---

### 5. Wheelie & Stoppie Pitch Dynamics

```
F_aero_drag  = 0.5 * rho_air * C_dA(tuckFactor) * v_long^2
F_x_net      = F_x_rear + F_x_front - F_aero_drag
F_z_f_stat   = m * g * (b / L_wb)
F_z_r_stat   = m * g * ((L_wb - b) / L_wb)
Delta_F_z    = (F_x_net * h_cm(tuckFactor) + F_aero_lift_moment) / L_wb

F_z_f_dyn    = max(0.0, F_z_f_stat - Delta_F_z)
F_z_r_dyn    = max(0.0, F_z_r_stat + Delta_F_z)

// Wheelie pitch acceleration (active when F_z_f_dyn == 0 and F_z_r_dyn > 0)
I_yy_rear    = I_yy_cm + m * (b^2 + h_cm^2)
tau_wheelie  = F_x_rear * h_cm - m * g * (b * cos(psi) - h_cm * sin(psi)) - c_pitch * psi_dot - tau_tcs_antiwheelie
psi_ddot_w   = tau_wheelie / I_yy_rear

// Stoppie pitch acceleration (active when F_z_r_dyn == 0 and F_z_f_dyn > 0)
a_cg         = L_wb - b
I_yy_front   = I_yy_cm + m * (a_cg^2 + h_cm^2)
tau_stoppie  = -abs(F_x_front) * h_cm + m * g * (a_cg * cos(abs(psi)) - h_cm * sin(abs(psi))) - c_pitch * psi_dot + tau_ebs_antistoppie
psi_ddot_s   = tau_stoppie / I_yy_front
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `m` | float | `220 – 340 kg` | `BikeChassisConfigSO` | Combined wet motorcycle + rider mass |
| `L_wb`, `b`, `h_cm` | float | `1.38–1.56 m`, `0.68–0.82 m`, `0.48–0.68 m` | `BikeChassisConfigSO` | Wheelbase, rear-axle-to-CoM distance, CoM height (`h_cm` drops ~12% at `tuckFactor = 1`) |
| `I_yy_cm` | float | `45 – 75 kg·m^2` | `BikeChassisConfigSO` | Pitch moment of inertia around CoM |
| `psi`, `psi_dot` | float | `-1.05 – +1.25 rad`, `±6.0 rad/s` | Physics state | Pitch angle (`+` nose up / wheelie, `-` nose down / stoppie) |
| `c_pitch` | float | `140 – 260 N·m·s/rad` | `BikeChassisConfigSO` | Aerodynamic/chassis pitch damping |
| `tau_tcs_antiwheelie`, `tau_ebs_antistoppie` | float | `0 – 1,500 N·m` | Assist controller | Torque cap/counter-intervention when TCS/EBS is active |

- **Expected output range:** `psi_ddot` within `[-12.0, +10.0] rad/s^2`.
- **Edge case:** At balance-point wheelie (`b * cos(psi) == h_cm * sin(psi)`, i.e. `psi ≈ 52.3°` for `b=0.75, h=0.58`), gravity torque reverses sign and pulls the bike backward into loop-out; TCS Anti-Wheelie intervenes above `psi_wheelie_tcs_max` (`18°`) when enabled, and `psi > +72°` triggers `Crashed`.
- **Worked Example (Hard 1st-gear launch wheelie with TCS Off):**
  - Given `m = 270 kg`, `g = 9.81 m/s^2`, `L_wb = 1.44 m`, `b = 0.75 m`, `h_cm = 0.58 m`, `I_yy_cm = 55 kg·m^2`, `c_pitch = 180 N·m·s/rad`:
  - `I_yy_rear = 55 + 270 * (0.75^2 + 0.58^2) = 55 + 242.7 = 297.7 kg·m^2`.
  - Wheelie lift threshold (`Delta_F_z = F_z_f_stat` at `psi = 0`):
    `F_wheelie_thresh = 270 * 9.81 * (0.75 / 0.58) = 3,425.0 N`.
  - With `F_x_rear = 3,900 N` at `psi = 0.05 rad` (`2.86°`), `psi_dot = +0.20 rad/s`:
    `tau_gravity = 270 * 9.81 * (0.75 * cos(0.05) - 0.58 * sin(0.05)) = 2648.7 * (0.7491 - 0.0290) = 1,907.3 N·m`.
    `tau_drive = 3900 * 0.58 = 2,262.0 N·m`.
    `tau_wheelie = 2262.0 - 1907.3 - 180 * 0.20 = +318.7 N·m`.
    `psi_ddot_w = 318.7 / 297.7 = +1.071 rad/s^2` (front wheel lifts cleanly).

---

### 6. Stability Assist

```
tau_damp    = -k_roll_damp * (1 + k_v_damp * v_safe) * theta_dot
tau_upright = -k_upright * (1 - abs(u_steer)) * theta
tau_gyro    = k_gyro * (v_safe / v_ref) * (theta_target - theta)

alpha_excess = max(0.0, abs(alpha_rear) - alpha_slide_thresh)
tau_yaw_stab = -assistLevel * k_yaw_damp * sign(alpha_rear) * alpha_excess

tau_stab_assist = assistLevel * (tau_damp + tau_upright + tau_gyro)
```

| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `assistLevel` | float | `0.0 – 1.0` | `AssistPreset` | Player assist strength (`0.0` Pro Sim, `0.65` Standard, `1.0` Beginner) |
| `k_roll_damp` | float | `70 – 160 N·m·s/rad` | `StabilityAssistConfigSO` | Base roll-rate damping preventing speed wobble |
| `k_v_damp` | float | `0.015 – 0.040 s/m` | `StabilityAssistConfigSO` | Speed-scaling multiplier for high-speed stability |
| `k_upright` | float | `150 – 320 N·m/rad` | `StabilityAssistConfigSO` | Self-righting torque when `u_steer == 0` |
| `k_gyro`, `v_ref` | float | `100 – 220 N·m/rad`, `25.0 m/s` | `StabilityAssistConfigSO` | Gyroscopic/trail alignment gain toward `theta_target` |
| `alpha_slide_thresh`, `k_yaw_damp` | float | `0.18–0.24 rad`, `600–1400 N·m/rad` | `StabilityAssistConfigSO` | Rear slide threshold (`~12°`) and counter-yaw drift-catch gain |

- **Expected output range:** `tau_stab_assist` within `[-450, +450] N·m`; `tau_yaw_stab` within `[-500, +500] N·m`.
- **Edge case:** When `assistLevel == 0.0` (Pro Sim mode), `tau_stab_assist = 0` and `tau_yaw_stab = 0`, leaving only physical wheel gyroscopic precession and fork trail geometry to stabilize the bike—requiring authentic throttle/countersteer catch on highsides.
- **Worked Example (Highway cruise stabilization at `v = 30.0 m/s` = `108 km/h`, `u_steer = 0`, `theta = 10° = 0.1745 rad`, `theta_dot = -0.30 rad/s`, `assistLevel = 0.70`):**
  - Given `k_roll_damp = 110`, `k_v_damp = 0.025`, `k_upright = 240`, `k_gyro = 160`, `v_ref = 25.0`, `theta_target = 0.0`:
  - `tau_damp = -110 * (1 + 0.025 * 30.0) * (-0.30) = -110 * 1.75 * (-0.30) = +57.75 N·m`.
  - `tau_upright = -240 * (1 - 0) * 0.1745 = -41.88 N·m`.
  - `tau_gyro = 160 * (30.0 / 25.0) * (0 - 0.1745) = -33.50 N·m`.
  - `tau_stab_assist = 0.70 * (57.75 - 41.88 - 33.50) = 0.70 * (-17.63) = -12.34 N·m` (gently damps roll wobble while pulling the bike upright toward `0°`).

---

## Edge Cases

| Scenario | Expected Behavior | Rationale |
|----------|------------------|-----------|
| **Zero speed / Standstill (`v < 0.8 m/s`)** | `v_x_safe = max(abs(v_long), 0.5)` prevents NaN in `kappa` and `alpha`; virtual kickstand locks roll within `±2°`; gentle slope holding brake engages automatically when `throttle == 0`. | Prevents division-by-zero NaNs and eliminates frustrating low-speed tip-overs at traffic lights or start gantries. |
| **Reverse / Rollback on steep Mountain grade** | Holding `rearBrake` or `frontBrake` holds the bike stationary on grades up to `25°`. Releasing brakes on steep uphill causes slow rollback (`<= -2.5 m/s`) with foot-paddle animation; reverse button applies `-1.2 m/s` walk-back speed when `v < 0.5 m/s`. | Supports realistic stopping/starting on Region C mountain switchbacks without unintended downhill runaway. |
| **Simultaneous full throttle + full front brake (burnout/stoppie)** | Friction ellipse prioritizes longitudinal brake force at front (`u_brake_f`) while rear drive torque overcomes rear static load (`F_z_r_dyn` drops), producing a controlled standing burnout or rolling stoppie if `TCS`/`EBS` are Off; if `TCS` is On, throttle is cut while brakes are held. | Prevents physics fighting between forces and enables expressive stunt play when assists are disabled. |
| **Mid-air launch & hard crest landing (Mountain crests / Circuit kerbs)** | While airborne (`F_z_front == 0 && F_z_rear == 0`), wheel forces zero out; wheel spin coasts down via rolling drag (`0.98/s`) unless throttle revs rear wheel in air (inducing slight gyro pitch-up torque); landing clamps `x_dot` bump impulse via progressive bump-stop (`F_stop`), crashing only if `x_dot > 6.5 m/s` AND `abs(theta) > 40°`. | Prevents vertical skyrocket bounces on suspension bottom-out and rewards crest landings cleanly. |
| **Heavy rain deep puddles (`wetness >= 0.85` at `> 110 km/h`)** | `mu_hydro` smoothly reduces peak grip in puddle zones (`SurfaceId == WetPuddle`) and triggers audio hydro-hiss + haptic pulse; `ABS`/`TCS` intervention frequency rises visibly on HUD lamps; Stability Assist prevents instant snap lowside. | Makes REF-06 rainy night driving genuinely tense and tactical without feeling unfair or random. |
| **Extreme frame-rate drop (`dt > 0.05 s`)** | Sub-stepping caps accumulated frame delta at `0.05 s` (`max 6 sub-steps` at `0.00833 s`) and clamps spring/PID derivatives so physics cannot explode after an OS hitch or shader compile. | Protects 60 FPS stability (`project.yaml`) and avoids physics tunneling through traffic or guardrails. |
| **Wall-riding / Barrier-grinding exploit (Circuit tyre walls & Mountain guardrails)** | Lateral scraping impulse against road barriers applies Coulomb wall friction (`mu_wall = 0.45`) slowing forward speed proportionally to normal impact force and adds destabilizing roll kick if impact angle `> 18°`. | Eliminates Sirlin-style degenerate barrier-grinding faster than proper braking and apex leaning. |

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| **Input & Assists (ABS/TCS/EBS)** | Physics depends on Input | Consumes `BikeControlFrame` and `AssistPreset` each fixed tick; returns assist activation flags in telemetry. |
| **Road & World Streaming** | Physics depends on World | Queries road colliders, surface friction tags (`SurfaceContactSample`), and crash recovery spline nodes. |
| **Weather & Day/Night** | Physics depends on Weather *(via `ISurfaceConditionProvider`)* | Reads global `roadWetness` (`0.0–1.0`) and optional gorge crosswind vector without coupling to Weather VFX/lighting. |
| **3D Garage & Upgrades** | Garage depends on Physics | Consumes `ScriptableObject` physics configs to calculate garage stat previews and injects upgraded part modifiers at spawn. |
| **Camera System** | Camera depends on Physics | Consumes `BikeTelemetrySnapshot` (`speedMs`, `leanDeg`, `pitchDeg`, `frontCompression`, `isCrashed`). |
| **Rider IK & Animation** | Rider IK depends on Physics | Consumes `BikeTelemetrySnapshot`, `steerForkAngleDeg`, `tuckFactor`, and crash/shift triggers. |
| **Audio System** | Audio depends on Physics | Consumes `RPM`, `throttleLoad`, `gear`, wheel slip ratios/angles, suspension velocities, and `surfaceId`. |
| **UI Toolkit HUD/Menus** | UI depends on Physics | Consumes `speedKmh`, `RPM`, `gear`, `leanDeg`, and `absActive` / `tcsActive` / `ebsActive` flags. |
| **Traffic AI** | Traffic depends on Physics | Reads player `BikeWorldPose` (position, velocity, forward vector) for lane yielding and near-miss detection. |
| **Mission & Race Modes** | Missions depend on Physics | Reads `BikeWorldPose`, `speedKmh`, and `isCrashed` for checkpoint/lap timing and DNF/reset rules. |

---

## Tuning Knobs

All tuning knobs are externalized to `ScriptableObject` assets under `Assets/Data/Physics/<BikeArchetype>/` (`EnginePowertrainConfigSO`, `BikeChassisConfigSO`, `SuspensionConfigSO`, `TyreCompoundConfigSO`, `StabilityAssistConfigSO`). Default values below represent the **Hero Street/Sportbike** (REF-02/03); archetype deltas for **Supersport Track** (REF-01/05) and **Adventure Touring** (REF-04) are noted.

### Feel Knobs (Moment-to-Moment Handling)

| Parameter | SO Asset & Field | Current Value (Street) | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|------------------------|------------|-------------------|-------------------|-----------|
| `k_p_cs` | `BikeChassisConfigSO.countersteerP` | `0.18` | `0.10 – 0.28` | Faster, snappier lean initiation | Sluggish, heavy turn-in | Balances quick city chicane flicks without nervous twitchiness. |
| `gamma_steer` | `StabilityAssistConfigSO.steerExponent` | `1.35` | `1.00 – 1.80` | Finer precision near center; aggressive outer stick | Linear 1:1 stick-to-lean | Gives thumbsticks smooth mid-corner adjustments at `150+ km/h`. |
| `k_roll_damp` | `StabilityAssistConfigSO.rollDamp` | `110 N·m·s/rad` | `70 – 160` | Heavy, planted stability; slower snap transitions | Twitchier, livelier roll | Eliminates speed wobble while preserving organic countersteer feel. |
| `k_upright` | `StabilityAssistConfigSO.uprightReturn` | `240 N·m/rad` | `150 – 320` | Bike snaps upright faster on stick release | Holds lean angle longer ("set and forget") | Matches rider expectation of natural self-centering out of turns. |
| `c_bump` / `c_rebound` | `SuspensionConfigSO.frontBump/Rebound` | `1,600 / 2,200 N·s/m` | `900–2,800 / 1,400–3,800` | Firmer, race-track poise; less dive | Plusher bump absorption; more brake dive | Keeps front chassis composed under braking (`ADV`: `1,250 / 1,750`). |
| `k_camber` | `TyreCompoundConfigSO.camberThrust` | `0.75` | `0.65 – 0.85` | Stronger effortless carving at high lean | Requires more slip angle (`alpha`) to hold line | Captures authentic motorcycle rounded-profile tyre turning feel. |

### Curve Knobs (Archetype Power, Grip & Geometry Scaling)

| Parameter | SO Asset & Field | Current Value (Street) | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|------------------------|------------|-------------------|-------------------|-----------|
| `T_peak` | `EnginePowertrainConfigSO.peakTorqueNm` | `114 N·m` | `65 – 210 N·m` | Harder acceleration, easier power wheelies | Tamer launches, less rear wheelspin | Matches 1000cc Streetfighter benchmark (`Supersport`: `128 N·m`, `ADV`: `98 N·m`). |
| `RPM_max` | `EnginePowertrainConfigSO.redlineRpm` | `12,000 rpm` | `9,000 – 15,500` | Wider gear bands, higher-pitched scream | Earlier shifts, lower-revving torque feel | Differentiates Street (`12k`), Supersport (`14.5k`), and ADV (`9.5k`). |
| `theta_max_bike` | `BikeChassisConfigSO.maxLeanDeg` | `45°` | `38° – 50°` | Higher cornering speed ceiling | Earlier peg-scrape / lean limit | Distinguishes `Supersport` (`50°`, REF-01) from `Street` (`45°`) and `ADV` (`38°`). |
| `mu_compound` | `TyreCompoundConfigSO.dryFrictionMu` | `1.05` | `0.92 – 1.25` | Higher peak acceleration, braking, and cornering G | Earlier slides, longer braking distances | Separates `Dual-Sport` (`0.92`), `Street` (`1.05`), and `Slick` (`1.25`). |
| `k_rain_min` | `TyreCompoundConfigSO.wetRetention` | `0.74` | `0.65 – 0.78` | Safer wet-weather confidence | Punishing wet slides (`Slick` = `0.65`) | Implements REF-06 `0.65x–0.78x` rain grip reduction target. |
| `k_spring` | `SuspensionConfigSO.frontSpringRate` | `18,000 N/m` | `12,000 – 45,000` | Resists bottoming on track braking | Absorbs rough mountain terrain (`ADV`: `13,500`) | Pairs with `x_travel` (`0.12 m` Street/Sport vs. `0.22 m` ADV). |

### Gate Knobs (Thresholds, Aids & Safety Caps)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|---------------|-----------|-------------------|-------------------|-----------|
| `v_cs_low` / `v_cs_high` | `BikeChassisConfigSO.csBlendSpeeds` | `3.0 / 10.0 m/s` | `2.5–4.0 / 8.0–12.0` | Delays countersteer onset to higher speed | Countersteering engages at walking pace | Smooth transition between pit/city stops and open-road riding. |
| `kappa_abs_thresh` | `StabilityAssistConfigSO.absSlipThreshold` | `-0.14` | `-0.08 – -0.22` | Allows deeper trail-brake slip before ABS pulse | Ultra-early ABS intervention, longer stops | Sits just beyond Pacejka dry peak (`-0.12`) for crisp braking. |
| `kappa_tcs_thresh` | `StabilityAssistConfigSO.tcsSlipThreshold` | `+0.12` | `+0.06 – +0.20` | Permits controlled rear power-slides on exit | Instant throttle cut on any slip | Gives Sport TCS slight exit drift while catching sudden wet spin. |
| `psi_wheelie_tcs_max` | `StabilityAssistConfigSO.antiWheelieDeg` | `18.0°` | `8.0° – 35.0°` | Higher wheelie allowance with TCS On | Keeps front wheel planted under full throttle | Allows dramatic acceleration lift without accidental loop-outs. |
| `theta_crash` | `BikeChassisConfigSO.crashLeanDeg` | `68.0°` | `62.0° – 75.0°` | More forgiving recovery from extreme leans | Immediate lowside crash past max lean | Leaves an `18°` recovery margin past `50°` max lean for saves. |

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
|-------|----------------|---------------|----------|
| **Engine Rev & Gearshift** | Subtle chassis torque rock on rev; exhaust flame/heat shimmer on redline upshift | Continuous RPM/load-mapped engine synth + quickshifter pop/exhaust crackle | High |
| **Hard Lean (`> 40°`)** | Knee slider sparks/asphalt dust trail on `50°` track lean (REF-01); rider hang-off IK | Wind pitch shift + deep tyre tread roar | High |
| **Tyre Slip / Slide** | Rear tyre smoke (dry) or water spray wake (wet); fork chatter micro-vibration | Rubber scrub squeal (dry) vs. wet hiss (rain) modulated by `kappa` / `alpha` | High |
| **Suspension Compression & Bottoming** | `FrontForkLower` slides along rake axis; subtle camera dip | Hydraulic fork compression whoosh; metallic thud on `F_stop > 0` | Medium |
| **ABS / TCS / EBS Intervention** | HUD warning lamps blink (`ABS` / `TCS` / `EBS`); subtle brake lever finger pulse in first-person | Rapid hydraulic ABS solenoid chatter; TCS ignition-cut flutter | High |
| **Wheelie / Stoppie** | Dynamic pitch around axle; headlight beam lifts/dips on road (REF-06) | Front/rear tyre touchdown chirp on landing | Medium |

---

## Game Feel

### Feel Reference

> Should capture the **committed weight and countersteer snap of *Ride 4 / MotoGP* blended with the forgiving road-flow readability of *Forza Horizon* / *Driveclub Bikes*** — deliberate turn-in commitment, readable tyre grip limits, and exhilarating speed sense. **Anti-reference:** NOT weightless, instant-pivot arcade bike steering (like *GTA V* motorcycles where wheels snap sideways with zero countersteer inertia) and NOT hyper-punishing zero-assist sim ice-skating on every slight lean throttle touch.

### Input Responsiveness

| Action | Max Input-to-Response Latency (ms) | Frame Budget (at 60fps) | Notes |
|--------|-----------------------------------|------------------------|-------|
| Steer → Countersteer Fork Motion | `<= 16.6 ms` | `1 frame` | Immediate visual fork kick on next fixed sub-step |
| Steer → Noticeable Chassis Roll Initiation | `<= 33.3 ms` | `2 frames` | Countersteer torque initiates roll cleanly |
| Throttle / Brake → RPM & Suspension Pitch Reaction | `<= 16.6 ms` | `1 frame` | Instant torque curve & weight transfer response |
| Gearshift Command → Torque Cut & Engagement | `<= 16.6 ms` | `1 frame` | Quickshifter cut starts immediately on button press |

### Animation Feel Targets

| Event / Transition | Startup | Active Window | Recovery | Feel Goal | Notes |
|--------------------|---------|---------------|----------|-----------|-------|
| Quickshifter Upshift | `0 ms` | `80–120 ms` torque cut | `40 ms` torque ramp | Crisp mechanical snap | No prolonged power bog |
| Side-to-Side Chicane Flip (`-45°` to `+45°`) | `30 ms` countersteer | `380–480 ms` roll sweep | `90 ms` apex settle | Athletic, weighty fluidity | Tuned via `k_p_cs` and `I_xx` |
| Standstill Foot-Down to Roll-Off | `0 ms` | `0–250 ms` | `150 ms` peg mount | Grounded, natural launch | Seamless into `LowSpeedManoeuvre` |

### Impact Moments

| Impact Type | Duration (ms) | Effect Description | Configurable? |
|-------------|--------------|-------------------|---------------|
| Gearshift / Redline Cut | `80 ms` | Micro pitch-forward nod + subtle camera FOV punch + controller trigger click | Yes |
| Suspension Bottoming / Kerb Hit | `120 ms` | High-frequency vertical camera impulse + heavy controller rumble | Yes |
| Crash / Highside Impact | `250 ms` | Camera detach + directional shake + brief `0.35x` slow-mo impact peak (`180 ms`) | Yes |

### Weight and Responsiveness Profile

- **Weight:** Medium-heavy planted mass (`240–300 kg` total)—bikes feel anchored to the asphalt via suspension travel and inertia rather than floating above it.
- **Player Control:** High mid-corner adjustability via throttle/trail-braking/lean modulation, balanced by realistic countersteer inertia when reversing lean direction (`-45°` to `+45°`).
- **Snap Quality:** Smooth analog lean progression paired with crisp, tactile gearshifts and ABS/TCS pulses.
- **Acceleration Model:** Simulation-derived torque-curve ramp-up per gear (instant throttle response at high RPM, authentic build from low RPM), with realistic aerodynamic drag ceiling and closed-throttle engine braking deceleration.
- **Failure Texture:** Fair and legible—slides telegraph via tyre audio, progressive rear yaw drift, and HUD TCS/ABS lamps `0.3–0.6 s` before a lowside or crash threshold is crossed.

### Feel Acceptance Criteria

- [ ] Playtesters describe cornering as "planted, weighty, and predictable" rather than "floaty", "twitchy", or "on rails."
- [ ] Chicane transitions (`+40°` to `-40°`) feel responsive within `0.5 s` without speed-wobble oscillation afterwards.
- [ ] Switching from Street Sport to Adventure Touring (REF-04) and Supersport Track (REF-01/05) produces an unmistakably distinct sensation in acceleration, braking dive, suspension travel, and lean ceiling.
- [ ] Rainy night riding (REF-06) noticeably requires earlier braking and gentler throttle out of corners without feeling arbitrary or uncontrollable.

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
|-------------|-----------------|-----------------|-----------|
| Speed (`km/h` / `mph`) & Active Gear (`N`, `1–6`) | Bottom-right circular HUD gauge (REF-03/04/05) | Every render frame (`60 Hz`, smoothed) | Always visible during riding |
| Engine RPM Arc & Redline Flash | Bottom-right radial tach ring | Every render frame (`60 Hz`) | Always visible; flashes at `RPM >= 0.92 * RPM_max` |
| `ABS` / `TCS` / `EBS` Status & Active Blink | Bottom-right HUD pill badges | Event-driven + `20 Hz` blink | Solid when enabled, bright amber pulse during active slip/pitch intervention |
| Lean Angle Telemetry *(optional toggle)* | Below tach / Track HUD | `30 Hz` | Shown in Track Mode / telemetry overlay |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| `BikeControlFrame` & `AssistPreset` (`ABS/TCS/EBS`) | `design/gdd/input-assists.md` *(planned)* | Input curves and assist toggle presets | Data dependency |
| Road surface tags & spline recovery nodes | `design/gdd/road-world-streaming.md` *(planned)* | `SurfaceContactSample` and spline respawn points | Data dependency |
| Global `roadWetness` (`0.0–1.0`) | `design/gdd/weather-day-night.md` *(planned)* | `ISurfaceConditionProvider.RoadWetness` | Data dependency |
| `BikeTelemetrySnapshot` for camera rig | `design/gdd/camera-system.md` *(planned)* | `speedMs`, `leanDeg`, `pitchDeg`, `isCrashed` | Ownership handoff |
| `BikeTelemetrySnapshot` for IK pose | `design/gdd/rider-ik-animation.md` *(planned)* | `steerForkAngleDeg`, `tuckFactor`, `targetLeanDeg` | Ownership handoff |
| `BikeTelemetrySnapshot` for powertrain/tyre SFX | `design/gdd/audio-system.md` *(planned)* | `rpm`, `throttleLoad`, `kappa`, `alpha`, `surfaceId` | Ownership handoff |
| Garage upgrade modifiers & stat calculation | `design/gdd/3d-garage-upgrades.md` *(planned)* | `ScriptableObject` bike physics config schemas | Rule dependency |

---

## Acceptance Criteria

- [ ] **Powertrain Accuracy:** Hero Street/Sportbike reaches `118 km/h` in Gear 4 at `~4,500 rpm` (`±5%`) and matches the worked formula output (`F_drive_raw = 638.3 N` at `60%` throttle) in an automated unit/edit-mode test.
- [ ] **Countersteer Verification:** At `v = 35 m/s` (`126 km/h`), commanding `+1.0` right steer causes `delta_fork` to pulse negative (`< 0°` left) for `60–180 ms` before settling positive (`> 0°` right) as `theta` converges onto `theta_target` within `±1.5°`.
- [ ] **Friction Circle & Wetness Scaling:** Under `wetness = 0.90` on Street tyres (`k_rain_min = 0.74`), measured peak tyre force matches `0.76x` (`±2%`) of dry grip, and combined `sqrt(F_x^2 + F_y^2)` never exceeds `F_peak`.
- [ ] **Suspension & Weight Transfer:** Full front braking at `100 km/h` compresses front forks proportionally to `Delta_F_z` without bottoming oscillation; releasing brakes rebounds smoothly in `< 0.4 s` with zero negative normal force.
- [ ] **Wheelie / Stoppie & Aids:** Disabling TCS permits a controllable Gear 1 power wheelie above `3,425 N` rear thrust; enabling TCS caps pitch at `<= 18°`. Enabling ABS prevents front wheel lock (`kappa >= -0.16`) on wet asphalt.
- [ ] **Performance Budget:** Single player motorcycle physics tick (`120 Hz` sub-stepped) completes in `<= 0.35 ms` CPU time on target PC hardware within the `16.6 ms` (`60 FPS`) frame budget (`project.yaml`).
- [ ] **Data-Driven Compliance:** Zero hardcoded vehicle/tyre/suspension constants in C#; swapping between Street, Supersport, and Adventure `ScriptableObject` sets updates all dynamics cleanly at runtime.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|------------|
| Should Pro Sim mode (`assistLevel = 0`) allow manual clutch-kick wheelies in Gear 2–3, or rely strictly on throttle/weight shift? | Game Designer | Before Input GDD (`#1`) | Pending Input & Assists GDD design |
| Does Adventure Touring require a dedicated off-road gravel tyre sub-profile for Region C unpaved shoulders? | Game Designer / Level Designer | Before Vertical Slice | Pending Region C road shoulder layout |
| Should fuel consumption (seen on REF-04 HUD) affect vehicle mass `m` dynamically or remain purely a Range/Pit mechanic? | Systems Designer | Before Alpha | Pending Economy & Mission fuel scope |
