# Vehicle & Rider Visual Integration Specification (Hero Bike #1)

> **Status:** Integration Spec (Agent A — Vehicle & Rider Lead)
> **Engine / Pipeline:** Unity 6.3 LTS (`6000.3.x`), URP `17.3.0`, Cinemachine `3.1.7`, Animation Rigging `1.4.1`
> **Upstream Asset Spec:** [ASSET_SPORTBIKE_SPEC.md](file:///docs/specs/ASSET_SPORTBIKE_SPEC.md)
> **Runtime Scripts:**
> - [MotorcyclePhysicsController.cs](file:///Assets/MotoVerse/Scripts/Physics/MotorcyclePhysicsController.cs)
> - [ChaseCameraRig.cs](file:///Assets/MotoVerse/Scripts/Camera/ChaseCameraRig.cs)
> - [RiderIkController.cs](file:///Assets/MotoVerse/Scripts/RiderIK/RiderIkController.cs)
> - [RiderHumanoidRigAdapter.cs](file:///Assets/MotoVerse/Scripts/RiderIK/RiderHumanoidRigAdapter.cs)
> - [RiderAnimationStateDriver.cs](file:///Assets/MotoVerse/Scripts/RiderIK/RiderAnimationStateDriver.cs)

---

## 1. Exact Mechanical Pivot Hierarchy (Hero Bike #1 — `bike_sport_01`)

All transforms in `HeroBike_Root` must use `Scale = (1, 1, 1)`, `+Z` Forward, `+Y` Up, `+X` Right, and rest cleanly on `Y = 0.00 m` at static sag. Node names match [ASSET_SPORTBIKE_SPEC.md](file:///docs/specs/ASSET_SPORTBIKE_SPEC.md) Section 4.1:

```text
HeroBike_Root                               (0, 0, 0)
├── Chassis_Main
│   ├── DashCluster_Screen
│   ├── Taillight_Brake_Emissive
│   ├── TurnSignal_Rear_L
│   ├── TurnSignal_Rear_R
│   ├── Exhaust_Assembly
│   ├── Pelvis_Seat                         (0, 0.840, -0.140)
│   ├── FootPeg_L                           (-0.240, 0.390, -0.240)
│   ├── FootPeg_R                           (+0.240, 0.390, -0.240)
│   ├── LookAhead_Apex_Pivot                (0, 1.320, +12.000)
│   └── Swingarm_Pivot                      (0, 0.360, -0.220)  [Local X swingarm arc]
│       ├── RearShock_Link
│       ├── RearBrake_Caliper               [Stationary on Swingarm_Pivot]
│       ├── Chain_Mesh_Scroll               [UV0.x scroll]
│       └── RearWheel_Hub                   (0, 0.310, -0.720)  [Suspension Y translation]
│           └── RearWheel_Spin              (0, 0, 0)           [Local X spin only]
│               ├── RearBrake_Rotor
│               └── RearSprocket
└── Steering_Pivot                          (0, 0.885, +0.460)  [Local X = -24.0 deg rake]
    ├── TripleClamp_Upper
    ├── Handlebars_Assembly
    │   ├── HandGrip_L                      (-0.310, 0.030, -0.040)
    │   ├── HandGrip_R                      (+0.310, 0.030, -0.040)
    │   ├── Lever_Clutch_L
    │   └── Lever_Brake_R
    ├── Headlight_Assembly
    │   ├── Headlight_DRL_Emissive
    │   ├── Headlight_Main_Emissive
    │   ├── TurnSignal_Front_L
    │   └── TurnSignal_Front_R
    └── FrontFork_Upper
        └── FrontFork_Lower                 [Slides strictly along Local Y]
            ├── FrontFender
            ├── FrontBrake_Caliper_L        [Stationary on FrontFork_Lower]
            ├── FrontBrake_Caliper_R        [Stationary on FrontFork_Lower]
            └── FrontWheel_Hub              [Axle center Z=+0.720, Y=0.300]
                └── FrontWheel_Spin         (0, 0, 0)           [Local X spin only]
                    ├── FrontBrake_Rotor_L
                    └── FrontBrake_Rotor_R
```

---

## 2. `MotorcyclePhysicsController` Pivot Binding & `RearWheel_Hub` / `RearWheel_Spin` Split

`MotorcyclePhysicsController` exposes four serialized visual pivot fields (`steeringTripleClampPivot`, `frontForkLowerPivot`, `frontWheelVisual`, `rearWheelVisual`) and drives them in `UpdateMechanicalVisuals(float frontCompM, float rearCompM)`.

| Physics Controller Field | Target FBX Node | Driven Transform Channel | Notes |
| :--- | :--- | :--- | :--- |
| `steeringTripleClampPivot` | `Steering_Pivot` | `localRotation` (Local `Y`) | Note: `Steering_Pivot` has `-24°` X rake baked into its parent or rest orientation; `localRotation = Quaternion.Euler(0, steerDeg, 0)` overwrites X if X is on the same node. Ensure `-24°` rake is on a parent wrapper or `Steering_Pivot`'s parent, OR preserve base rake Euler in integration. |
| `frontForkLowerPivot` | `FrontFork_Lower` | `localPosition.y` (`deltaF`) | Translates along Local `Y` (`frontCompM - staticFrontCompressionM`, `0.050 m` static sag). `FrontFender` and `FrontBrake_Caliper_L/R` ride with it. |
| `frontWheelVisual` | `FrontWheel_Spin` | `localRotation.x` (`_frontSpinDeg`) | Child of `FrontWheel_Hub` under `FrontFork_Lower`, so suspension travel is inherited automatically without touching `localPosition`. |
| `rearWheelVisual` | **Split Required** (see below) | `localPosition.y` (`deltaR`) + `localRotation.x` (`_rearSpinDeg`) | **Critical Integration Action:** See Section 2.1. |

### 2.1 Splitting `RearWheel_Hub` (Suspension Travel) from `RearWheel_Spin` (Wheel Rotation)

In the current `MotorcyclePhysicsController.UpdateMechanicalVisuals`:
- `rearWheelVisual.localPosition = _rearWheelBaseLocalPos + new Vector3(0f, deltaR, 0f);`
- `rearWheelVisual.localRotation = Quaternion.Euler(_rearSpinDeg, 0f, 0f);`

Because `localPosition` is evaluated in the parent's space (`RearWheel_Hub` or `Swingarm_Pivot`), if `rearWheelVisual` is bound to `RearWheel_Spin` directly, `RearWheel_Spin` translates cleanly in `RearWheel_Hub` space **only** if `RearWheel_Hub` is stationary, whereas `RearBrake_Caliper` and `Chain_Mesh_Scroll` on `Swingarm_Pivot` would not track suspension travel. Conversely, if `rearWheelVisual` is bound to `RearWheel_Hub`, then `RearBrake_Rotor` and `RearSprocket` spin properly, **but** `RearWheel_Hub` should remain non-rotating for axle-mounted visuals.

**Lead TD Integration Recommendation:**
1. Add `[SerializeField] private Transform rearWheelHubPivot;` (or `swingarmPivot`) to `MotorcyclePhysicsController` during Lead TD integration so `RearWheel_Hub` receives `localPosition.y = deltaR` and `RearWheel_Spin` receives `localRotation = Euler(_rearSpinDeg, 0, 0)`.
2. Alternatively, if keeping the 4-field signature unchanged, bind `rearWheelVisual` to `RearWheel_Spin` (whose parent `RearWheel_Hub` sits at `(0, 0.310, -0.720)` under `Swingarm_Pivot`) and ensure `RearWheel_Spin` has zero child calipers.

---

## 3. Rider IK Anchor Transform Requirements & Humanoid Rig Wiring

### 3.1 Bike-Side IK Anchors

| Anchor Node | Parent in `HeroBike_Root` | Local Position (m) | Consumed By |
| :--- | :--- | :--- | :--- |
| `HandGrip_L` | `Handlebars_Assembly` (under `Steering_Pivot`) | `(-0.310, 0.030, -0.040)` | `RiderIkController.handGripTargetL` + `TwoBoneIKConstraint` (`leftArmConstraint.data.target`) |
| `HandGrip_R` | `Handlebars_Assembly` (under `Steering_Pivot`) | `(+0.310, 0.030, -0.040)` | `RiderIkController.handGripTargetR` + `TwoBoneIKConstraint` (`rightArmConstraint.data.target`) |
| `FootPeg_L` | `Chassis_Main` | `(-0.240, 0.390, -0.240)` | `RiderIkController.footPegTargetL` + `TwoBoneIKConstraint` (`leftLegConstraint.data.target`) |
| `FootPeg_R` | `Chassis_Main` | `(+0.240, 0.390, -0.240)` | `RiderIkController.footPegTargetR` + `TwoBoneIKConstraint` (`rightLegConstraint.data.target`) |
| `Pelvis_Seat` | `Chassis_Main` | `(0.000, 0.840, -0.140)` | `RiderPostureConfigSO.pelvisSeatLocalPos` — base saddle origin for `RiderIkController.pelvis` |
| `LookAhead_Apex_Pivot` | `Chassis_Main` | `(0.000, 1.320, +12.000)` (dynamic) | `RiderIkController.lookAheadApexPivot` + `MultiAimConstraint` (`headAimConstraint.data.sourceObjects`) |

### 3.2 Rider-Side Transforms & Components

- **`HeadVisorMount`**: Child of the Humanoid `Head` bone (offset `(0, 0.06, 0.12)` facing `+Z`), used as the First-Person / Helmet Visor camera anchor.
- **`RiderIkController`** (`[DefaultExecutionOrder(-20)]`): Computes `CurrentHangOff`, `CurrentAeroTuck`, `CurrentHeadLook`, `CurrentFootDab`, and `IsCrashReleased`. When `rigBuilder != null`, skips the greybox analytical 2-bone solver and delegates limb solving to Unity Animation Rigging.
- **`RiderAnimationStateDriver`** (`[DefaultExecutionOrder(-18)]`): Reads `IMotorcyclePhysicsState.Current` + `IInputService.CurrentFrame` in `LateUpdate` and updates `Animator` parameters (`SpeedNorm`, `LeanNorm`, `Tuck01`, `FootDab01`, `FootDabSide`, `IsGrounded`, `IsWheelie`, `IsStoppie`, `IsCrashed`, `ThrottleLoad`, `BrakeLoad`) using pre-hashed IDs with zero GC allocations.
- **`RiderHumanoidRigAdapter`** (`[DefaultExecutionOrder(-15)]`): Reads `RiderIkController` outputs after `-20` and drives `Rig`, `leftArmConstraint`, `rightArmConstraint`, `leftLegConstraint`, `rightLegConstraint` (`weight = 1 - TuckFactor01 * 0.3`), and `headAimConstraint` (lerped to `1 - TuckFactor01 * 0.5`), zeroing all weights on `IsCrashReleased`.

---

## 4. Physics & `Lens.Dutch` Review Findings

### 4.1 `ChaseCameraRig` `Lens.Dutch` / `RigLean` Diagnosis & Fix
- **Observed Symptom:** PlayMode test `VisualInspection_ManeuversAndCameraFollow_LogsAndCaptures` reported `Dutch=0.000deg` and `RigLean=0.00` during a 25° lean turn.
- **Root Cause Analysis:**
  1. `ChaseCameraRig.Awake()` only checked `if (physicsStateBehaviour is IMotorcyclePhysicsState state)` with no fallback discovery if `physicsStateBehaviour` was unassigned or unbound at runtime, causing `LateUpdate()` to early-return silently (`if (config == null || _physicsState == null || chaseCamera == null || followTargetProxy == null) return;`).
  2. `Configure(...)` did not initialize `_currentFov` or reset `_initialized = false`, leaving runtime-configured rigs uninitialized until the next frame or with stale FOV/yaw state.
  3. `ChaseCameraRig` lacked diagnostic inspection properties (`DebugRollDeg`, `DebugFovDeg`, `DebugLateUpdateCount`, `DebugLastLean`, `DebugRollScale`, `DebugPhysicsId`) to verify `LateUpdate` execution and `IMotorcyclePhysicsState` binding in PlayMode tests.
- **Fix Applied (`ChaseCameraRig.cs`):**
  - Added `ResolveReferences()` called in both `Awake()` and `Start()` with parent/scene fallbacks (`GetComponentInParent<IMotorcyclePhysicsState>()`, `FindObjectsByType<MonoBehaviour>` scan for `IMotorcyclePhysicsState`, `FindFirstObjectByType<CinemachineCamera>()`, and `chaseCamera.Target.TrackingTarget` fallback for `followTargetProxy`).
  - Updated `Configure(...)` to initialize `_currentFov` and reset `_initialized = false`.
  - Exposed `DebugRollDeg`, `DebugFovDeg`, `DebugLateUpdateCount`, `DebugLastLean`, `DebugRollScale`, and `DebugPhysicsId` while preserving all existing behavior and zero per-frame GC allocations in `LateUpdate`.

### 4.2 `BikePosY = -0.035 m` Review Finding
- In `VisualInspection_ManeuversAndCameraFollow_LogsAndCaptures`, `BikePosY = -0.035 m` during a 25° lean turn is within the PlayMode assertion threshold (`turnBikeY > -0.045f` in `MotorcyclePlayModeTests.cs`).
- This `-0.035 m` chassis origin offset arises from normal static suspension sag (`0.050 m` front / `0.029 m` rear) combined with cornering load transfer and the `0.110 m` rounded tyre crown probe geometry at 25° lean. No physics solver modification is required; hero bike bodywork belly-pan ground clearance (`0.145 m` per `ASSET_SPORTBIKE_SPEC.md` Section 3) accommodates this sag without road intersection.
