# ADR-008: Rider IK & Mechanical Bike Rigging (Animation Rigging 1.3+ & Decoupled Pivots)

## Status

Proposed

> **Ownership Rule:** Only the user, or `technical-director` on the user's explicit confirmation, may move this ADR to `Accepted`. Pending user final confirmation via `/architecture-decision accept ADR-008`.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director / Unity Specialist (CCGS Subagent) — drafted for user review and final confirmation.

## Summary

*MOTO VERSE* requires authentic, zero-clipping rider hang-off (`45–50°` cornering knee-drop, aerodynamic tuck, low-speed foot-down) and physically separated motorcycle sub-assemblies (telescoping forks, spinning brake rotors vs. stationary calipers, scrolling drive chain) across three distinct bike archetypes. This ADR adopts **`com.unity.animation.rigging` (`1.3+`)** (`RigBuilder`, `TwoBoneIKConstraint`, `MultiAimConstraint`) layered over a **Mecanim `Animator`**, paired with a decoupled **`BikeMechanicalVisuals`** hierarchy and **UV-scrolling drive chain shader** driven read-only from `BikeTelemetrySnapshot`.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | Animation |
| **Layer** | Feature |
| **Knowledge Risk** | LOW *(Animation Rigging 1.3+ / Mecanim marked Production-Ready in `PLUGINS.md` & `modules/animation.md`; `VERSION.md` not re-read in session due to permission timeout)* |
| **References Consulted** | `my-game/docs/engine-reference/unity/modules/animation.md`, `my-game/docs/engine-reference/unity/PLUGINS.md`, `my-game/docs/engine-reference/unity/deprecated-apis.md`, `my-game/.agents/plugins/ccgs/rules/engine-code.md`, `E:/MOTO-VERSE/design/art/art-bible.md`, `E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md`, `E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md`, `E:/MOTO-VERSE/docs/architecture/architecture.md` |
| **Post-Cutoff APIs Used** | None (`Animator`, `RigBuilder`, `TwoBoneIKConstraint`, `MultiAimConstraint` per `modules/animation.md` and `PLUGINS.md`) |
| **Verification Required** | Phase 3 PlayMode rig test verifying: (1) zero hand/foot detachment from grips/pegs across full `±50°` lean and `±28°` steering lock, (2) stationary front/rear brake calipers while rotors spin at `280+ km/h`, (3) smooth `Chain_Mesh_Scroll` UV offset without material instantiation, and (4) `AnimatorCullingMode.CullUpdateTransforms` active on AI/distant riders. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | `ADR-002` (Motorcycle Physics `BikeTelemetrySnapshot` & fork/wheel/steer telemetry) |
| **Enables** | `Rider IK & Animation` Epic, `Hero Bike #1/#2/#3` Rigging & Asset Specs, `3D Garage` Rider Preview |
| **Blocks** | Phase 3 Hero Motorcycle & Humanoid Rider Asset Integration |
| **Ordering Note** | Feature/Presentation visual consumer of `Core` physics telemetry; never mutates `Rigidbody` or `MotorcyclePhysicsController` state. |

## Context

### Problem Statement
In `REF-01`, `REF-02`, `REF-04`, and `REF-05`, motorcycle immersion depends on two tightly coupled visual systems: (1) the humanoid rider dynamically shifting body weight inside corners (`45–50°` Supersport hang-off vs. upright Adventure posture) while keeping hands locked to moving clip-ons/handlebars and feet planted on pegs, and (2) close-up mechanical honesty where inverted forks compress along the steering rake axis, perforated brake rotors spin with the wheels, radial brake calipers remain bolted stationary to the lower fork/swingarm, and the drive chain scrolls smoothly without expensive bone chains.

### Current State
No rigged motorcycle or humanoid FBX assets exist yet (`Stage: Concept`). `art-bible.md` defines LOD0 budgets (`65k–95k` tris Hero Bike, `22k–35k` tris Player Rider, `6–7` material slots max, `FourBones` skin weights) and `motorcycle-physics-gdd.md` defines the mechanical hierarchy.

### Constraints
- **Zero-Alloc Hot Path (`engine-code.md`):** `LateUpdate` visual/IK updates must allocate zero heap memory and must never call `GetComponent` or `Material` (use `MaterialPropertyBlock`).
- **Unity 6.3 LTS Deprecations (`deprecated-apis.md`, `modules/animation.md`):** Legacy `UnityEngine.Animation` (`Animation.Play()`) is banned; use Mecanim `Animator` + `com.unity.animation.rigging` (`1.3+`).
- **Performance Budgets (`art-bible.md`, `project.yaml`):** Max `<= 2,000` draw calls; `Animator.CullingMode = CullUpdateTransforms` for off-screen riders; no cloth physics simulation on jackets/backpacks.

### Requirements
1. Support three distinct posture profiles (`SportTuck`, `StreetNeutral`, `AdventureUpright`) via `ScriptableObject` (`RiderPostureProfileSO`).
2. Keep rider hands glued to handlebar grips (including brake/clutch lever finger curl) and feet on pegs across full steering lock and fork compression, with smooth foot-down dab below `6 km/h`.
3. Aim rider helmet/head `1.5–2.5 s` ahead toward corner apexes (`MultiAimConstraint`).
4. Drive `Steering_Pivot -> FrontFork_Upper -> FrontFork_Lower -> FrontWheel_Spin + FrontBrake_Rotor` with stationary `FrontBrake_Caliper` and UV-scrolling `Chain_Mesh_Scroll` strictly from `BikeTelemetrySnapshot`.

## Decision

Adopt **`com.unity.animation.rigging` (`1.3+`)** layered atop a **Mecanim `Animator`** for humanoid rider kinematics, paired with a strict **Mechanical Bike Transform Hierarchy** and **Shader UV-Scroll Drive Chain** updated in `LateUpdate`.

### 1. Humanoid Rider Rig (`RiderLeanIkController`)
- **Base `Animator` (Mecanim):** Drives locomotion states (`Standstill_FootDown`, `Riding_Idle`, `Shift_FootTap`, `Crashed_RagdollTransition`) using `AnimatorCullingMode.CullUpdateTransforms` and 4-bone skin weights (`QualitySettings.skinWeights = FourBones`).
- **Procedural `RigBuilder` Stack (`UnityEngine.Animations.Rigging`):**
  - **Pelvis & Spine Hang-Off:** Driven by `RiderPostureProfileSO` curves mapping `BikeTelemetrySnapshot.LeanAngleDeg` and `SpeedKmh` to lateral pelvis offset, spine counter-lean/roll, and tuck pitch (`tuckFactor`).
  - **Hands & Feet (`TwoBoneIKConstraint`):** Four `TwoBoneIKConstraint` nodes target `GripTarget_L`, `GripTarget_R`, `PegTarget_L`, and `PegTarget_R` parented directly under the bike's `Steering_Pivot` / `Chassis_Frame`. Below `6 km/h`, `PegTarget` blends smoothly to a ground-raycasted (`RaycastNonAlloc`) foot-down target on the inside turn side.
  - **Apex Look (`MultiAimConstraint`):** Rotates the rider's head/helmet bone toward an apex look-ahead target positioned `1.5–2.5 s` ahead along the bike's velocity/turn curvature.
  - **Crash Handling:** On `IsCrashed`, `RigBuilder.enabled = false` and `Animator.enabled = false`, activating pre-configured ragdoll `Rigidbody`/`CharacterJoint` limbs (never `AddComponent` at runtime).

### 2. Mechanical Bike Pivot Hierarchy & Chain UV Scroll (`BikeMechanicalVisuals`)
- **Strict Transform Hierarchy (`REF-02`):**
  ```text
  Bike_Root (Physics Rigidbody)
  └── Chassis_Visual (Interpolated roll/pitch)
      ├── Steering_Pivot (Rotates around steering-head rake axis by SteerAngleDeg)
      │   ├── TripleClamp + Handlebars + GripTarget_L/R + Levers
      │   └── FrontFork_Upper (Fixed to TripleClamp)
      │       └── FrontFork_Lower (Translates along local fork axis by FrontForkTravel01)
      │           ├── FrontBrake_Caliper (STATIONARY relative to FrontFork_Lower)
      │           └── FrontWheel_Spin (Spins around local X axle)
      │               └── FrontBrake_Rotor (Child of FrontWheel_Spin — spins with wheel)
      └── Swingarm_Pivot (Pivots by RearShockTravel01)
          ├── RearBrake_Caliper (STATIONARY relative to Swingarm_Pivot)
          ├── Chain_Mesh_Scroll (Static mesh; UV V-offset scrolled via MaterialPropertyBlock)
          └── RearWheel_Spin (Spins around local X axle)
              └── RearBrake_Rotor (Child of RearWheel_Spin — spins with wheel)
  ```
- **Chain Scroll:** `Chain_Mesh_Scroll` uses a tileable chain link texture with a `_ChainScrollOffset` shader property updated via a cached `MaterialPropertyBlock` proportional to `RearWheel_Spin` angular delta—eliminating chain bone skinning and draw-call duplication.

### Architecture Diagram

```text
  BikeTelemetrySnapshot (Core.Physics, Read-Only)
          │
          ├──▶ BikeMechanicalVisuals (LateUpdate)
          │      ├── Steering_Pivot (SteerAngleDeg)
          │      ├── FrontFork_Lower / Swingarm_Pivot (Travel01)
          │      ├── FrontWheel_Spin + Rotor / RearWheel_Spin + Rotor
          │      └── Chain_Mesh_Scroll (MaterialPropertyBlock UV offset)
          │
          └──▶ RiderLeanIkController (LateUpdate)
                 ├── RiderPostureProfileSO (Street / Supersport / Adventure)
                 ├── Pelvis / Torso Hang-Off & Tuck Targets
                 ├── TwoBoneIKConstraint x4 (Grips & Pegs)
                 └── MultiAimConstraint (Helmet Apex Look)
```

### Key Interfaces

```csharp
namespace MotoVerse.RiderIK {
    public interface IRiderRigDriver {
        void SetPostureProfile(RiderPostureProfileSO profile);
        void TriggerCrashRagdoll(UnityEngine.Vector3 impactVelocity);
        void ResetToMountedPose();
    }
}
```

### Implementation Guidelines
- **Must** cache all `TwoBoneIKConstraint`, `MultiAimConstraint`, `RigBuilder`, `Animator`, and `MaterialPropertyBlock` references in `Awake()` (`engine-code.md`, `lens-engine.md`).
- **Must never** use legacy `UnityEngine.Animation` (`Animation.Play()`) or allocate `Material` instances (`renderer.material`) at runtime (`deprecated-apis.md`).
- **Must** keep `FrontBrake_Caliper` and `RearBrake_Caliper` outside `FrontWheel_Spin` / `RearWheel_Spin` so calipers stay stationary while rotors spin (`REF-02`, `art-bible.md`).
- **Must** configure `Animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms` and max `4` bone weights per vertex (`art-bible.md`).

## Alternatives Considered

### Alternative 1: Pure Keyframed Mecanim Blend Trees (No Runtime IK)
- **Description:** Author full-body lean, steering, and fork-compression animations in Blender/Maya and blend via 2D Mecanim blend trees.
- **Pros:** Zero `AnimationRigging` package dependency.
- **Cons:** Hands slip off handlebars whenever steering lock, fork dive, or rider hang-off varies independently; requires 3x duplicate clip sets per bike geometry.
- **Estimated Effort:** High art authoring cost (+3 weeks per bike archetype).
- **Rejection Reason:** Breaks `REF-01`/`REF-02` mechanical precision and fails when swapping bikes/handlebars in the 3D Garage.

### Alternative 2: Bone-Skinned Animated Drive Chain
- **Description:** Rig 40+ individual chain link bones driven by spline or animation clips.
- **Pros:** Physical link articulation at extreme macro zoom.
- **Cons:** Wastes 40+ skinned bones per bike and adds skinning/culling overhead for negligible visual gain at riding speed.
- **Estimated Effort:** Medium rigging cost, permanent CPU/skinning tax.
- **Rejection Reason:** `Chain_Mesh_Scroll` UV offset via `MaterialPropertyBlock` achieves identical motion at near-zero cost.

## Consequences

### Positive
- One humanoid rider rig adapts cleanly across Street, Supersport, and Adventure handlebar/peg geometries via `TwoBoneIKConstraint` targets.
- Crisp mechanical separation (`REF-02`) without material bloat (`6–7` slots max).

### Negative
- Requires strict FBX pivot discipline from 3D artists (`Steering_Pivot`, `FrontFork_Lower`, stationary calipers).

### Neutral
- Visuals run in `LateUpdate` after physics interpolation; physics never waits on animation.

## Risks
- **IK Hyper-Extension / Elbow Popping at Full Lock:** At `±28°` low-speed steer, inside arm can hyper-extend. *Mitigation:* Tune `TwoBoneIKConstraint` hint targets (`ElbowHint_L/R`) and clamp shoulder/torso twist in `RiderPostureProfileSO`.
- **Ragdoll Physics Explosion on Crash:** Enabling ragdoll colliders overlapping bike colliders causes launch spikes. *Mitigation:* Assign rider ragdoll to a dedicated `RiderRagdoll` physics layer ignoring `PlayerBike` layer during the first `0.15 s` of detachment.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `game-concept.md` (`REF-01`, `REF-04`) | Multi-axis rider hang-off IK (`45–50°` knee-drop vs upright touring) | `RiderLeanIkController` + `RiderPostureProfileSO` + `TwoBoneIKConstraint` & `MultiAimConstraint`. |
| `motorcycle-physics-gdd.md` (`REF-02`) | `SteeringPivot -> TripleClamp -> FrontForkUpper/Lower -> Wheel + Rotor` vs stationary `Caliper` | Exact `BikeMechanicalVisuals` transform hierarchy driven by `BikeTelemetrySnapshot`. |
| `art-bible.md` (Section 8.2) | `CullUpdateTransforms`, `FourBones`, `6–7` material slots, zero cloth sim | Enforced in rig setup + `Chain_Mesh_Scroll` UV offset. |

## Performance Implications
- **CPU:** `< 0.25 ms` per frame for player `RigBuilder` (4 `TwoBoneIKConstraint` + 1 `MultiAimConstraint`) + transform updates; AI riders use simplified `Animator` LODs.
- **Memory:** Zero per-frame GC allocations (`MaterialPropertyBlock` cached once).
- **Load Time:** Negligible.
- **Network:** N/A (offline single-player v1).

## Migration Plan
Greenfield project: validate rig hierarchy on a Phase 2/3 proxy bike + humanoid rig before final `REF-02` art export.

**Rollback plan:** Fall back to simplified spine-roll + fixed grip blend tree if `AnimationRigging` exhibits solver jitter on a specific platform build (zero impact on `Core.Physics`).

## Validation Criteria
1. `PlayMode` test sweeps lean (`-50°` to `+50°`), steer (`-28°` to `+28°`), and fork travel (`0..1`) verifying zero NaN transforms and `TwoBoneIKConstraint` target distance `< 0.01 m`.
2. Visual inspection in Chase (`3 m`) and Handlebar (`0.5 m`) cameras confirms stationary calipers, spinning rotors, and smooth chain UV scroll.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-002-motorcycle-physics-simulation.md](file:///E:/MOTO-VERSE/docs/architecture/adr-002-motorcycle-physics-simulation.md)
- [art-bible.md](file:///E:/MOTO-VERSE/design/art/art-bible.md)
- [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md)
