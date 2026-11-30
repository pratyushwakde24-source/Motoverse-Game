# ADR-002: Motorcycle Physics Simulation — Custom Raycast/Spherecast Suspension + Tire Friction/Lean Model vs. Unity WheelCollider

## Status

Accepted

> **Ownership Rule:** Moved from `Proposed` to `Accepted` on 2026-11-12 following Phase 1 reconciliation (`120 Hz` tick rate and canonical `ScriptableObject` schema alignment), `unity-specialist` Unity 6.3 LTS compatibility review, and explicit user authorization.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director & Unity Specialist (CCGS Subagents) — reviewed, reconciled, and accepted per user Phase 1 review directive.

## Summary

Unity's built-in `WheelCollider` is engineered for four-wheeled vehicles with flat contact patches and fights two-wheeled lean camber, countersteering roll inertia, and high-speed kerb traversal. This ADR recommends a **Custom Spherecast/Multi-Ray Suspension + Custom Tire Friction/Lean Solver** driving a single PhysX 5.1 `Rigidbody`, configured entirely via modular `ScriptableObject` profiles for Street, Supersport, and Adventure Touring bikes, while documenting the extra upfront engineering and tuning cost honestly.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | Physics |
| **Layer** | Core |
| **Knowledge Risk** | MEDIUM |
| **References Consulted** | `my-game/docs/engine-reference/unity/modules/physics.md`, `my-game/docs/engine-reference/unity/breaking-changes.md`, `my-game/docs/engine-reference/unity/deprecated-apis.md`, `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/.agents/plugins/ccgs/rules/engine-code.md`, `my-game/.agents/plugins/ccgs/rules/gameplay-code.md`, `E:/MOTO-VERSE/design/gdd/game-concept.md`, `E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md` |
| **Post-Cutoff APIs Used** | None (uses PhysX 5.1 `Rigidbody`, `CollisionDetectionMode.ContinuousDynamic`, `Physics.defaultSolverIterations = 8`, `Physics.SphereCastNonAlloc`, `Physics.RaycastNonAlloc` per `physics.md` and `breaking-changes.md`) |
| **Verification Required** | Phase 2 PlayMode physics prototype validating: (1) high-speed stability `> 220 km/h` without solver jitter, (2) `45–50°` lean carving & countersteering feel (`REF-01`), (3) smooth FIA kerb & ramp climb (`REF-05`), (4) wheelie/stoppie pitch transfer, (5) `0.65×–0.78×` wet-road grip scaling (`REF-06`), and (6) zero GC allocations in `FixedUpdate`. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None (consumes `Foundation` input and `Core.Weather` via interfaces) |
| **Enables** | `ADR-007` (Camera lean/dive framing), `ADR-008` (Rider IK hang-off & fork visual compression), `ADR-009` (Weather grip coupling) |
| **Blocks** | `Phase 2 Playable Motorcycle Prototype`, `Motorcycle Physics System GDD`, `Motorcycle Physics & Electronic Aids Epics` |
| **Ordering Note** | Core-layer decision; must be ratified before Phase 2 physics spike and before authoring `Motorcycle Physics` GDD formulas. |

## Context

### Problem Statement
*MOTO VERSE*'s primary differentiator (Pillar 1: *Tactile Two-Wheel Commitment*) is authentic motorcycle handling across three distinct machine archetypes (Street Sportbike, Supersport Track, Adventure Touring) at speeds ranging from `0` to `280+ km/h`, with deep `45–50°` cornering lean (`REF-01`), visible fork dive under braking (`REF-02`), wheelies/stoppies, FIA kerb riding (`REF-05`), and wet-asphalt traction loss mitigated by toggleable `ABS`, `TCS`, and `EBS` (`REF-06`). Standard `WheelCollider` components exhibit well-known instability, thin-raycast curb snagging, and unnatural anti-roll coupling on single-track two-wheelers. We must choose the physics solver architecture before building the Phase 2 prototype or writing GDD formulas.

### Current State
No vehicle physics code exists yet (`Stage: Concept`). [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md) explicitly flags `Raycast Suspension vs. WheelCollider` as Technical Risk #2 and Open Question #1 to resolve before locking systems.

### Constraints
- **Unity 6.3 PhysX 5.1 (`physics.md`, `breaking-changes.md`):** Default solver iterations increased from `6` to `8`; `Rigidbody.AddForce` / `AddTorque` must be favored over direct `Rigidbody.velocity` writes for stability; zero-alloc `RaycastNonAlloc` / `SphereCastNonAlloc` required (`engine-code.md`).
- **Frame Budget (`project.yaml`, `engine-code.md`):** Physics + vehicle simulation must stay deterministic and zero-allocation inside `FixedUpdate` at **120 Hz** (`dt = 0.008333 s`, i.e., `Time.fixedDeltaTime = 1f / 120f` or `60 Hz` render-aligned `2x` internal sub-steps per `motorcycle-physics-gdd.md`).
- **Data-Driven Config (`gameplay-code.md`):** Zero hardcoded bike parameters; all mass, wheelbase, rake/trail, suspension stiffness/damping, engine torque curves, gear ratios, and aid thresholds must live in `ScriptableObject` assets.
- **Accessibility + Authenticity (`game-concept.md` Anti-Pillar 2):** Must deliver real countersteering/lean dynamics while preventing frustrating parking-speed tip-overs and allowing progressive analog gamepad or smoothed keyboard steering.

### Requirements
1. **Steering Geometry & Countersteering:** Model rake angle, trail offset, speed-dependent steering-head angle vs. lean equilibrium, and countersteering roll initiation (momentary steer-out torque/impulse to initiate lean-in, settling into steady-state turn angle).
2. **Lean Stability & Camber Thrust:** Support stable `45–50°` lean angles (`REF-01`), self-righting gyroscopic/trail stability at speed, and graceful low-speed upright stabilization (`< 12 km/h`) without unnatural "on-rails" feel.
3. **Suspension, Fork Dive, Wheelies & Stoppies:** Independent front telescopic fork (inclined along rake angle) and rear swingarm shock travel producing authentic longitudinal pitch weight transfer ($\Delta F_z = m a_x h / L$), front fork compression under braking (`REF-02`), power wheelies when front normal load drops to `0`, and rear-wheel lift (stoppies) under peak front braking.
4. **Curbs, Bumps & Ramps:** Rounded motorcycle tire crown profile that climbs stepped FIA kerbs (`REF-05`), highway expansion joints, and mountain road cambers smoothly without edge-snagging or vertical launch spikes.
5. **Wet Road Grip & Electronic Aids (`ABS`/`TCS`/`EBS`):** Coupled longitudinal/lateral friction ellipse scaled dynamically by `IWeatherStateProvider.TyreGripMultiplier` (`0.65×–0.78×` wet, `1.0×` dry) and surface tags, feeding real-time slip-ratio controllers (`ABS`, `TCS`, `EBS`) that output intervention telemetry to HUD and audio.

## Decision

Adopt a **Custom Spherecast/Multi-Ray Suspension + Custom Tire Friction (Combined-Slip Friction Ellipse) & Lean Solver** driving a single PhysX 5.1 `Rigidbody` per motorcycle.

### 1. Chassis & Collision Topology
- **Single `Rigidbody` Core:** Chassis mass, inertia tensor, and center-of-mass (`centerOfMass` offset dynamically via rider hang-off weight shift) reside on one `Rigidbody` with `CollisionDetectionMode.ContinuousDynamic` (`physics.md`).
- **Primitive/Compound Colliders Only (`physics.md`):** Bodywork, engine belly, and max-lean crash/knee-slider limiters use primitive Capsules/Boxes (never raw MeshColliders on dynamic rigidbodies) to keep PhysX 5.1 contacts cheap and predictable.

### 2. Rounded Tire Contact & Rake-Aligned Suspension
- **Spherecast + Secondary Lateral Fan (`NonAlloc`):** Replace single-line `WheelCollider` raycasts with pre-allocated `Physics.SphereCastNonAlloc` (radius = tire section width / crown radius) plus optional 3-ray lateral contact fan at lean (`-lean, 0, +lean`). Why: a swept sphere naturally models a **toroidal motorcycle tire profile**, rolling smoothly onto angled FIA kerbs (`REF-05`) and ramps instead of snagging on vertical edges.
- **Rake-Aligned Front Fork:** Front suspension compression acts along the steered fork axis (rake angle $\lambda$, e.g., `24°` Supersport vs `27°` Adventure), reproducing genuine wheelbase shortening and trail change under heavy braking dive (`REF-02`).
- **Progressive Spring-Damper + Bump Stop:** $F_n = \max(0, k(x) \cdot x - c(\dot{x}) \cdot \dot{x})$ with asymmetric rebound/compression damping and progressive bump-stop curve near full travel.

### 3. Lean Dynamics, Countersteering & Steering Geometry
- **Decoupled Target Lean & Countersteer Transient:**
  - Player horizontal stick/key input commands a speed-scaled target lean angle $\theta_{\text{target}}$ (capped per bike archetype, e.g., `50°` Supersport, `46°` Street, `40°` Adventure).
  - Rather than forcing `transform.rotation` directly (which fights PhysX collisions), a closed-loop **roll-torque PD controller** applies countersteer-assisted roll torque and computes visual steering-head angle $\delta$ from bike geometry (rake, trail, speed, and lean equilibrium: $\delta_{\text{eq}} \approx \text{atan}(L \cdot g \tan\theta / v^2)$ plus transient countersteer deflection $\Delta\delta$ during roll acceleration).
  - An optional **"Direct Countersteer" pro toggle** (`game-concept.md` Open Question #4) can bypass target-lean mapping and feed stick X directly to steer torque without changing the underlying solver.
- **Low-Speed & Airborne Stabilization:** Below `10–12 km/h`, roll damping smoothly centers the bike upright (with Rider IK foot-down animation trigger); while airborne (`!IsGrounded`), lean/pitch torque authority scales down to subtle rider body-english control so ramps feel grounded and recoverable.

### 4. Combined-Slip Tire Friction & Electronic Rider Aids
- **Friction Ellipse + Camber Thrust:**
  - At each wheel contact patch, compute longitudinal slip ratio $\kappa$ (from wheel spin velocity $\omega R$ vs ground speed $v_x$) and lateral slip angle $\alpha$ ($\text{atan2}(v_y, |v_x|)$).
  - Evaluate normalized Pacejka-lite / lookup-table slip curves $f_x(\kappa)$ and $f_y(\alpha)$, add **camber thrust** proportional to $\sin(\theta) \cdot F_z \cdot \mu_{\text{camber}}$, and clamp combined horizontal force vector within the **friction ellipse** scaled by $\mu_{\text{surface}} \times \text{WeatherManager.TyreGripMultiplier}$ (`0.65×–0.78×` in rain).
- **Electronic Aids (`ABS` / `TCS` / `EBS`):**
  - **`ABS`:** Monitors front/rear wheel deceleration & $\kappa_{\text{brake}}$; modulates brake torque via high-frequency pulse clamping before lockup (`AbsActive = true`).
  - **`TCS`:** Monitors rear drive slip $\kappa_{\text{drive}}$ and lean-angle slip threshold (cornering TCS); cuts engine torque proportionally (`TcsActive = true`).
  - **`EBS` (Engine Brake Control):** Monitors negative rear slip during aggressive downshifts and bleeds excess engine-braking torque (`EbsActive = true`).
- **Wheelies & Stoppies:** Emerge **physically** from longitudinal force moments ($F_x \cdot h_{\text{CoM}}$) lifting the front/rear suspension probe off the ground (`FrontForkTravel01 == 0` / `RearShockTravel01 == 0`) rather than canned animation rotations, bounded only by soft rear-loopout pitch protection when wheelie assist is enabled.

### 5. Modular `ScriptableObject` Configuration (`gameplay-code.md`)
Each motorcycle archetype (`Street Sportbike`, `Supersport Track`, `Adventure Touring`) references composable `ScriptableObject` assets:
- `BikeChassisConfigSO` (mass, inertia multipliers, CoM height, wheelbase, rake/trail, max lean angle, aero drag/frontal area, tuck drag reduction)
- `SuspensionConfigSO` (front/rear spring rates, compression/rebound curves, travel length, fork rake, bump-stop curve)
- `TyreCompoundConfigSO` (tire crown radius, dry/wet peak grip, longitudinal/lateral slip curves baked to `NativeArray` / float LUTs at load, camber thrust factor)
- `EnginePowertrainConfigSO` (RPM-to-torque `AnimationCurve` baked to LUT, idle/redline RPM, 6 gear ratios + final drive, engine braking curve, shift duration)
- `StabilityAssistConfigSO` (`ABS` slip threshold, `TCS` lean-aware slip curve, `EBS` slip limit, wheelie control clamp)

### Architecture Diagram

```text
  InputService ──▶ [Lean / Throttle / Brake / Shift Commands]
                          │
                          ▼
  ┌─────────── MotorcyclePhysicsController (FixedUpdate, Zero-Alloc) ───────────┐
  │ 1. SphereCastNonAlloc (Front Fork along Rake + Rear Swingarm)               │
  │    └── Reads RoadSurfaceTag + IWeatherStateProvider.TyreGripMultiplier      │
  │ 2. SuspensionSolver ──▶ Normal Forces Fz_front, Fz_rear + Fork/Shock Travel │
  │ 3. Drivetrain + Gearbox ──▶ Wheel Torque + EBS modulation                   │
  │ 4. TireFrictionModel (Friction Ellipse + Camber Thrust) ──▶ Fx, Fy forces   │
  │    └── Closed-loop ABS & TCS slip clamping                                  │
  │ 5. LeanCountersteerSolver ──▶ Roll/Yaw/SteerHead integration + RigidBody    │
  └───────────────────────┬───────────────────────────────┬─────────────────────┘
                          │                               │
                          ▼                               ▼
             BikeTelemetrySnapshot (struct)      Physics Events (IEventBus)
        (UI HUD, Camera, Rider IK, Bike Pivots)   (GearChanged, AidTriggered)
```

### Key Interfaces

```csharp
namespace MotoVerse.Physics {
    public interface IMotorcycleInputReceiver {
        void SetControlInputs(float steerLeanInput, float throttle01, float frontBrake01, float rearBrake01, bool tuckHeld);
        void RequestShiftUp();
        void RequestShiftDown();
    }

    public interface ISuspensionProbe {
        bool SampleContact(UnityEngine.Ray axisRay, float wheelRadius, float maxTravel, int layerMask, out SuspensionHit hit);
    }

    public readonly struct SuspensionHit {
        public readonly bool IsGrounded;
        public readonly float Compression01;
        public readonly UnityEngine.Vector3 ContactPoint;
        public readonly UnityEngine.Vector3 ContactNormal;
        public readonly float SurfaceFrictionScale;
    }
}
```

### Implementation Guidelines
- **Must** pre-allocate `RaycastHit[]` scratch buffers (e.g., length `8`) per bike and use `Physics.SphereCastNonAlloc` / `Physics.RaycastNonAlloc` (`physics.md`, `engine-code.md`); **must never** call `Physics.RaycastAll` or allocate `AnimationCurve` copies in `FixedUpdate` (bake `AnimationCurve`s to fixed-size `float[]` LUTs in `OnEnable`/config load).
- **Must** apply forces via `Rigidbody.AddForceAtPosition` / `AddTorque` (`physics.md`) and **must never** directly overwrite `Rigidbody.linearVelocity` / `velocity` during normal riding (`deprecated-apis.md` / `physics.md`).
- **Must** separate physics chassis transforms from visual `BikeMechanicalVisuals` (front fork slider, steering triple clamp, wheel spin, brake caliper, chassis lean interpolation) so `FixedUpdate` runs cleanly at `120 Hz` without visual stutter.
- **Must** validate `Physics.defaultSolverIterations` (default `8` in Unity 6 per `physics.md`) and `120 Hz` sub-stepping (`dt_sub = 0.008333 s` via `Time.fixedDeltaTime = 1f / 120f` or `60 Hz` `2x` sub-step) in `EditMode` and `PlayMode` NUnit tests (`test-standards.md`).
- **Must never** hardcode bike mass, grip, torque, or aid constants in C# (`gameplay-code.md`); all values must come from `ScriptableObject` configs.

## Alternatives Considered

### Alternative 1: Unity Built-In `WheelCollider`
- **Description:** Attach two PhysX `WheelCollider` components (front and rear) to a chassis `Rigidbody` with an external upright-stabilizer script applying corrective roll torques.
- **Pros:**
  - Out-of-the-box PhysX `WheelFrictionCurve`, suspension spring/damper Inspector UI, and basic wheel pose (`GetWorldPose`).
  - Fastest to get a primitive vehicle rolling in `< 2 days`.
- **Cons:**
  - **Thin-Raycast Contact:** `WheelCollider` uses a single infinitely thin vertical raycast; at `45–50°` motorcycle lean, the tire contact patch shifts laterally off the centerline and thin rays snag violently on stepped FIA kerbs (`REF-05`) or mesh seams.
  - **Two-Wheel Unstable Coupling:** PhysX `WheelCollider` has no native *camber thrust* from lean angle and assumes a wide 4-wheel track; external roll-stabilizer torques fight PhysX's lateral slip solver, frequently causing low-speed oscillation or high-speed (`> 200 km/h`) wobble/flipping.
  - **Opaque Sub-Stepping:** Harder to inject custom `ABS`/`TCS`/`EBS` pulse logic cleanly or decouple front-fork rake geometry from vertical-only wheel travel.
- **Estimated Effort:** Fast initial setup (~3–4 days), high late-stage hacking/fighting solver edge cases (~3+ weeks of diminishing returns).
- **Rejection Reason:** Fundamentally mismatched to single-track leaned motorcycle dynamics (`REF-01`, `REF-05`); compromises Pillar 1 (*Tactile Two-Wheel Commitment*) and creates chronic kerb/high-speed stability bugs (`game-concept.md` Risk #2).

### Alternative 2: Hybrid `WheelCollider` (Rear) + Custom Raycast/Spherecast (Front) or Arcade Kinematic Bike
- **Description:** Either mix `WheelCollider` with custom front probes, or fake bike physics using a sphere/capsule `Rigidbody` with cosmetic visual lean.
- **Pros:**
  - Kinematic/sphere-roller arcade bike is trivially stable and impossible to flip.
- **Cons:**
  - Hybrid approach inherits `WheelCollider` friction-curve opacity while duplicating suspension code.
  - Sphere-roller arcade physics feels "glued to the ground" and fakes fork dive, wheelies, wet-tyre slip, and countersteer inertia—explicitly rejected by `game-concept.md` Pillar 1 and Target Player Profile (*"What would turn them away: Weightless glued-to-the-ground arcade bike physics"*).
- **Estimated Effort:** Lower for arcade sphere (~1 week), unacceptable for simulation quality.
- **Rejection Reason:** Violates Pillar 1 and the core hook of authentic two-wheel physics + `ABS`/`TCS`/`EBS` interaction.

## Consequences

### Positive
- Full mathematical transparency and deterministic control over **countersteering, camber thrust, fork dive, wheelies/stoppies, kerb climb, and wet-asphalt slip**.
- Seamless data-driven differentiation across **Street Sportbike**, **Supersport Track**, and **Adventure Touring** via modular `ScriptableObject`s.
- Native **zero-allocation `FixedUpdate`** architecture compatible with high physics tick rates (`100–120 Hz`) and NUnit `EditMode` unit testing of pure math models (tire slip, gearbox, `ABS/TCS/EBS`).

### Negative
- **Higher Upfront Engineering & Tuning Cost:** Requires ~2–3 weeks in Phase 2 to implement, instrument, and tune suspension, tire curves, low-speed balance, and countersteer feel from scratch (vs. dropping in `WheelCollider`).
- **Custom Collision Edge Cases:** Steep wall scrapes, head-on impacts, and low-speed incline hill-holds must be explicitly handled in our solver and tested thoroughly.

### Neutral
- Visual wheel rotation, steering triple-clamp angle, and fork compression must be driven explicitly by `BikeMechanicalVisuals` from `BikeTelemetrySnapshot` rather than `WheelCollider.GetWorldPose()`.

## Risks

- **Tuning Cliff (Twitchy vs. Sluggish Countersteering on Gamepad):** Pure simulation countersteer can feel unresponsive or oscillatory on short analog sticks. *Mitigation:* Build a Phase 2 throwaway/spike test track (`prototypes/`) with live Inspector/JSON telemetry graphs and playtest both *Target-Lean + Countersteer Transient* and *Direct Steer Torque* modes early.
- **High-Speed Spherecast Tunneling or Seam Snagging:** At `280 km/h` (`~78 m/s`), a `120 Hz` (`0.008333 s`) tick moves `~0.65 m` per step. *Mitigation:* Use `CollisionDetectionMode.ContinuousDynamic` on chassis `Rigidbody`, keep road/kerb colliders smooth (ramp/bevel colliders on FIA kerbs rather than raw 90-degree step meshes), and lock `120 Hz` (`dt = 0.008333 s`) physics sub-stepping.
- **Wall-Crash Pinballing or Physics NaNs:** High-energy crashes could inject extreme angular velocity. *Mitigation:* Clamp max suspension impulses and angular velocity, trigger clean crash/recovery state (`< 1.5s` lane-edge respawn per `game-concept.md`) above impact G-threshold.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `game-concept.md` (Pillar 1) & `REF-01` | Countersteering lean inertia (`45–50°`), authentic two-wheel dynamics | Custom `LeanCountersteerSolver` + camber thrust + `TireFrictionModel` friction ellipse. |
| `game-concept.md` (Unique Hook) & `REF-02` | Exposed front-fork compression, floating brake load transfer, wheelies/stoppies | Rake-aligned front `SphereCastNonAlloc` fork + longitudinal pitch dynamics. |
| `game-concept.md` (Pillar 3) & `REF-06` | `0.65×–0.78×` wet-surface tyre grip scaling & `ABS`/`TCS`/`EBS` intervention | `WeatherManager.TyreGripMultiplier` scales friction ellipse directly; closed-loop `ABS/TCS/EBS` controllers modulate wheel torque. |
| `game-concept.md` (Three Bike Archetypes) | Distinct handling for Street (`REF-02/03`), Supersport (`REF-01/05`), Adventure (`REF-04`) | Composable `ScriptableObject` configs (`Chassis`, `Suspension`, `Tire`, `Engine`, `Aids`). |

## Performance Implications
- **CPU:** ~`0.15–0.30 ms` per frame for player motorcycle (`2–4` non-allocating `SphereCastNonAlloc`/`RaycastNonAlloc` queries + pure math solver at `120 Hz` sub-stepping). AI traffic/racer vehicles do **not** run full player suspension solvers (see `ADR-003`).
- **Memory:** Zero per-frame GC allocations (`engine-code.md`); baked LUT arrays and pre-allocated `RaycastHit[]` buffers allocated once at startup.
- **Load Time:** Negligible (`ScriptableObject` assets < 100 KB).

## Migration Plan
Greenfield project: implement pure C# math units (`SuspensionMath`, `TireFrictionMath`, `GearboxModel`, `ElectronicAids`) first with `EditMode` NUnit tests (`Assets/Tests/EditMode/`), then validate the `Rigidbody` integration in the Phase 2 greybox circuit/highway prototype before locking `MotorcycleConfigSO` schemas for all 3 bikes.

**Rollback plan:** If the Phase 2 spike fails to stabilize high-speed cornering or kerb traversal within 2 weeks, inspect `Hybrid Spherecast Suspension + Simplified Lean Rig` (retaining custom `SphereCastNonAlloc` and `TireFrictionModel` while simplifying steer-head transient coupling) before ever considering `WheelCollider`.

## Validation Criteria
1. `EditMode` NUnit tests verify: (a) wet grip multiplier `0.70×` reduces peak lateral/longitudinal force proportionally, (b) `ABS` prevents sustained wheel lock (`kappa > -0.20`) under full braking, (c) `TCS` clamps rear drive slip above configured lean threshold, and (d) zero GC allocations across 1,000 simulated solver steps.
2. `PlayMode` prototype test on Sunset Circuit greybox sustains stable `45–50°` leaned turns at `160–240 km/h`, traverses `6 cm` stepped FIA kerbs without vertical launch spikes, executes controlled power wheelies & braking fork dive, and records zero solver NaNs over a 10-minute automated soak.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-003-world-streaming-and-traffic-architecture.md](file:///E:/MOTO-VERSE/docs/architecture/adr-003-world-streaming-and-traffic-architecture.md)
- [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md)
- [REFERENCE_IMAGE_ANALYSIS.md](file:///E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md)
