# ADR-007: Camera Rig & Speed/Lean Framing — Cinemachine 3.x

## Status

Proposed

> **Ownership Rule:** Only the user, or `technical-director` on the user's explicit confirmation, may move this ADR to `Accepted`. Pending user final confirmation via `/architecture-decision accept ADR-007`.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director (CCGS Subagent) — drafted for user review and final confirmation.

## Summary

*MOTO VERSE* must communicate `200+ km/h` speed, `50°` cornering leans, braking fork dive, and close-up 3D Garage craftsmanship without inducing motion sickness. This ADR adopts **Cinemachine 3.x (`com.unity.cinemachine`, `CinemachineCamera`)** inside `MotoVerse.Camera`, implementing Chase, Close Follow, Helmet Visor, Handlebar, and 3D Garage Orbital rigs driven by `BikeTelemetrySnapshot` with speed-linked FOV, clamped horizon-roll blending, and `CinemachineImpulseSource` feedback.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | Core |
| **Layer** | Presentation |
| **Knowledge Risk** | HIGH |
| **References Consulted** | `my-game/docs/engine-reference/unity/VERSION.md`, `my-game/docs/engine-reference/unity/plugins/cinemachine.md`, `my-game/docs/engine-reference/unity/current-best-practices.md`, `E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md`, `E:/MOTO-VERSE/design/gdd/systems-index.md`, `E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md`, `E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md` |
| **Post-Cutoff APIs Used** | `Unity.Cinemachine.CinemachineCamera`, `CinemachineBrain`, `CinemachineImpulseSource`, `CinemachineImpulseListener`, `Follow`, `LookAt`, `Priority` (`plugins/cinemachine.md` — Cinemachine 3.0+ rewrite) |
| **Verification Required** | Phase 2 PlayMode playtest validating Chase/Helmet horizon-roll comfort at `50°` lean (`REF-01`), zero camera jitter against `120 Hz` physics interpolation, and smooth `Priority` blends between riding and 3D Garage orbital cameras. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | `ADR-002` (`BikeTelemetrySnapshot` lean, speed, pitch, crash state), `ADR-005` (`IEventBus` for impact/gearshift impulse triggers) |
| **Enables** | `Camera System` GDD, `Camera` Epic, `3D Garage` orbital inspection |
| **Blocks** | `Phase 2 Chase & Helmet Camera Implementation` |
| **Ordering Note** | Presentation-layer decision; consumes `MotoVerse.Physics` read-only telemetry and `MotoVerse.Input` camera-toggle/look commands. |

## Context

### Problem Statement
At `45–50°` motorcycle lean angles (`REF-01`), locking a third-person or helmet camera 1:1 to bike roll disorients players (human riders stabilize their head toward the horizon), whereas keeping the camera 100% level erases the sensation of carving. Furthermore, Cinemachine 3.x (`plugins/cinemachine.md`) introduced breaking API renames from Cinemachine 2.x (`CinemachineVirtualCamera` → `CinemachineCamera`, `m_Follow` → `Follow`).

### Current State
No camera scripts exist yet (`Stage: Concept`). `UNITY_6_TECHNICAL_BLUEPRINT.md` explicitly bans Cinemachine 2.x APIs.

### Constraints
- **Cinemachine 3.x API (`plugins/cinemachine.md`):** Must use `using Unity.Cinemachine;`, `CinemachineCamera`, `Follow`, `LookAt`, `Priority`, and `CinemachineImpulseSource` / `CinemachineImpulseListener`.
- **120 Hz Physics Sync (`motorcycle-physics-gdd.md`):** Chassis `Rigidbody` interpolates to `60 Hz` render frames; camera rig targets must update in `LateUpdate` / `CinemachineBrain` `LateUpdate` mode to avoid micro-stutter.
- **Accessibility (`ui-code.md`):** Horizon-roll intensity and camera shake must be tunable/scalable for motion-sensitivity comfort.

### Requirements
1. **Five Camera Modes:**
   - `ChaseFar` (`REF-03`, `REF-04` open-world sightlines)
   - `ChaseClose` (`REF-01`, `REF-05` low-angle track framing)
   - `HelmetFirstPerson` (visor-framed cockpit with subtle apex look-ahead)
   - `HandlebarTank` (front-end fork dive & rotor/speed sensation)
   - `GarageOrbital` (`REF-02`, `REF-05` close-up orbital inspection in 3D Pit Garage)
2. **Speed-Linked FOV & Clamped Horizon Roll:** Smoothly widen FOV with `SpeedKmh` (e.g., `60° -> 78°`) and blend camera Dutch roll as a clamped fraction of `LeanAngleDeg` (e.g., `25–35%` in Chase, `45–55%` in Helmet, configurable).
3. **Impact & Surface Impulses:** `CinemachineImpulseSource` triggered on gearshifts, suspension bottoming, FIA kerb rumble (`REF-05`), and crashes.

## Decision

Adopt **Cinemachine 3.x (`Unity.Cinemachine.CinemachineCamera` + `CinemachineBrain`)** orchestrated by `CameraDirector` in `MotoVerse.Camera`:

- **Virtual Camera Priority Switching:** Maintain persistent, pre-configured `CinemachineCamera` rigs (`ChaseFar`, `ChaseClose`, `HelmetFirstPerson`, `HandlebarTank`, `GarageOrbital`) and switch modes strictly via `Priority` (`Active = 20`, `Inactive = 10`) using a `CinemachineBlenderSettings` asset (`plugins/cinemachine.md`)—zero runtime camera instantiation/destruction.
- **Decoupled Follow Target Proxy (`BikeCameraTarget`):** Update a lightweight proxy `Transform` in `LateUpdate` reading `BikeTelemetrySnapshot` (`SpeedMs`, `LeanAngleDeg`, `PitchDeg`, `IsCrashed`):
  - **Chase Rigs:** Track bike position + velocity-aligned yaw with damped lag; apply **clamped partial horizon roll** (`roll = clamp(LeanAngleDeg * chaseRollFactor, -18°, +18°)`) and speed-mapped `Lens.FieldOfView`.
  - **Helmet Rig:** Mount inside rider helmet anchor with `LookAt` biased slightly into the turn apex (`TargetLeanDeg`) and clamped horizon stabilization (`<= 25°` roll).
  - **Crash Detach:** On `BikeCrashedEvent`, freeze/orbit-follow the tumbling bike from a safe ground offset while firing `CinemachineImpulseSource.GenerateImpulse()`.
- **Impulses:** `CameraImpulseBridge` subscribes to `GearChangedEvent`, `SuspensionBottomedEvent`, and `BikeCrashedEvent` on `IEventBus` and drives `CinemachineImpulseSource` scaled by user accessibility motion settings.

### Architecture Diagram

```text
  BikeTelemetrySnapshot (LateUpdate) + Input (CameraToggle / Look)
        │
        ▼
  BikeCameraTarget (Velocity Yaw + Clamped Horizon Roll + Speed FOV)
        │
        ▼
  CameraDirector (Priority Switching: ChaseFar | ChaseClose | Helmet | Handlebar | GarageOrbital)
        │                                       ▲
        ▼                                       │ (IEventBus: Shift / Bottoming / Crash)
  CinemachineBrain (Main Camera) ◀──── CinemachineImpulseSource / Listener
```

### Key Interfaces

```csharp
namespace MotoVerse.Contracts {
    public enum BikeCameraMode { ChaseFar = 0, ChaseClose = 1, HelmetFirstPerson = 2, HandlebarTank = 3, GarageOrbital = 4 }

    public interface ICameraDirector {
        BikeCameraMode ActiveMode { get; }
        void SetMode(BikeCameraMode mode);
        void CycleRidingMode();
        void SetComfortSettings(float horizonRollScale01, float shakeScale01);
    }
}
```

### Implementation Guidelines
- **Must** use `Unity.Cinemachine.CinemachineCamera` (`Follow`, `LookAt`, `Priority`); **must never** reference Cinemachine 2.x `CinemachineVirtualCamera`, `m_Follow`, or `m_LookAt` (`plugins/cinemachine.md`).
- **Must** enable `RigidbodyInterpolation.Interpolate` on the bike `Rigidbody` and run `CinemachineBrain` in `LateUpdate` so `120 Hz` physics steps interpolate smoothly to `60 Hz` render frames.
- **Must** externalize FOV curves, damping constants, and roll-clamp angles to `CameraProfileSO` (`gameplay-code.md`).

## Alternatives Considered

### Alternative 1: Custom Hand-Rolled `Camera.transform` Follow Script
- **Description:** Write manual spring-arm raycast collision, shake math, and blend state machines from scratch.
- **Pros:** Zero package dependency.
- **Cons:** Reinvents Cinemachine's solved camera collision, custom blend curves, impulse attenuation, and Timeline cutscene tracks (`animation.md`, `cinemachine.md`).
- **Estimated Effort:** +2–3 weeks to match Cinemachine 3.x blend/impulse/collision quality.
- **Rejection Reason:** Unnecessary reinvention of Unity's production-ready camera framework.

### Alternative 2: Rigidly Parented Bike Camera (Zero Horizon Stabilization)
- **Description:** Parent camera directly to bike chassis `Transform`.
- **Pros:** 5 minutes to set up.
- **Cons:** Violates `systems-index.md` (#4) comfort requirement; `50°` screen roll + `120 Hz` suspension jitter causes severe motion sickness and hides upcoming corner horizons.
- **Estimated Effort:** Trivial, unplayable feel.
- **Rejection Reason:** Fails basic comfort, readability, and speed-sense requirements.

## Consequences

### Positive
- Smooth, jitter-free framing across `120 Hz` physics and `60 FPS` rendering.
- Clean `Priority`-based switching between 4 riding views, crash cam, 3D Garage orbital cam, and Timeline race intros.
- Built-in motion-comfort scaling (`horizonRollScale01`, `shakeScale01`).

### Negative
- Team must use Cinemachine 3.x APIs exclusively (pre-2024 tutorials using `CinemachineVirtualCamera` do not apply).

### Neutral
- Requires tuning `CameraProfileSO` alongside `MotorcyclePhysicsController` during Phase 2 playtests.

## Risks

- **Camera Wall-Clipping in Narrow Mountain Tunnels (`REF-04`):** Chase camera arm can clip tunnel masonry. *Mitigation:* Attach `CinemachineDeoccluder` (Cinemachine 3.x collider extension) configured against the `Environment` layer mask, excluding dynamic traffic/player layers.
- **Physics-to-Camera Micro-Stutter:** Mismatched `Update` vs `FixedUpdate` sampling. *Mitigation:* Use `RigidbodyInterpolation.Interpolate` and update `BikeCameraTarget` in `LateUpdate` before `CinemachineBrain` evaluates.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `systems-index.md` (#4) & `REF-01/03/04` | Chase, helmet, tank, and orbital garage cameras with speed FOV and horizon-roll blending | `CameraDirector` + `CinemachineCamera` rigs + `BikeCameraTarget` clamped roll. |
| `motorcycle-physics-gdd.md` (Impact Moments) | Gearshift FOV punch, kerb/bottoming impulse, crash detach | `CinemachineImpulseSource` triggered via `IEventBus` + `BikeTelemetrySnapshot.IsCrashed`. |

## Performance Implications
- **CPU:** `< 0.15 ms/frame` (only active `CinemachineCamera` evaluates full solver; inactive rigs remain disabled/low-priority per `cinemachine.md`).
- **Memory:** Negligible; zero per-frame allocations.
- **Load Time:** Negligible.

## Migration Plan
Greenfield project: create `CameraProfileSO`, `BikeCameraTarget`, and `ChaseFar` / `HelmetFirstPerson` `CinemachineCamera` rigs in Phase 2 alongside the motorcycle physics prototype.

**Rollback plan:** Individual camera rig behaviors (e.g., Helmet apex-look) can be adjusted inside `BikeCameraTarget` without changing `ICameraDirector` or Cinemachine 3.x setup.

## Validation Criteria
1. Zero camera jitter observed in `PlayMode` at `250 km/h` (`60 FPS` render, `120 Hz` physics).
2. `50°` lean carving (`REF-01`) clamps Chase camera roll to `<= 18°` and blends smoothly back to `0°` on straightaways.
3. Zero references to deprecated `CinemachineVirtualCamera` or `m_Follow` in codebase.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-002-motorcycle-physics-simulation.md](file:///E:/MOTO-VERSE/docs/architecture/adr-002-motorcycle-physics-simulation.md)
- [adr-005-composition-root-event-bus-boot.md](file:///E:/MOTO-VERSE/docs/architecture/adr-005-composition-root-event-bus-boot.md)
