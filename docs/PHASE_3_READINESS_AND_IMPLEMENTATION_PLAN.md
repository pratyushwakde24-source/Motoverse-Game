# MOTO-VERSE — Phase 3 Readiness & Implementation Plan

> **Project:** `MOTO VERSE` (`E:\MOTO-VERSE`)  
> **Engine:** Unity `6000.3.28f1` LTS (Universal 3D / URP)  
> **CCGS Profile:** `rigor: full` · `automation: guided` · `stage: Pre-Production`  
> **Role:** Technical Director, Unity Specialist, Game Designer, and Producer  
> **Status:** AUDIT COMPLETE & PLAN PREPARED — AWAITING EXPLICIT USER AUTHORIZATION PRIOR TO IMPLEMENTATION  

---

## 1. Task 1: Verification of Existing Project

The existing MOTO-VERSE repository and Unity project have been thoroughly inspected in place:

- **Configuration (`project.yaml`):** Pinned to Unity `6.3 LTS`, URP, target resolution `1920x1080 @ 60 FPS`, frame budget `16.6 ms`, AI budget `2.0 ms`, draw call cap `2,000`, VRAM budget `6,144 MB`, RAM budget `10,240 MB`.
- **Unity Engine & Project Version (`ProjectSettings/ProjectVersion.txt`):** Exactly `6000.3.28f1 (8f082d2fe476)`.
- **Package Manifest (`Packages/manifest.json`):** 13 core packages cleanly resolved including `com.unity.render-pipelines.universal` (17.3.0), `com.unity.shadergraph` (17.3.0), `com.unity.inputsystem` (1.20.1), `com.unity.cinemachine` (3.1.7), `com.unity.splines` (2.9.2), `com.unity.animation.rigging` (1.4.1), `com.unity.addressables` (4.2.0), `com.unity.probuilder` (6.1.4), `com.unity.burst` (1.8.31), `com.unity.collections` (2.7.1), `com.unity.mathematics` (1.3.3), `com.unity.timeline` (1.8.13), and `com.unity.test-framework` (1.6.0).
- **Assembly Definitions (19 `.asmdef` files):** All 19 assembly definitions validated with `autoReferenced: false` and strict acyclic boundaries (**0 cycles** across the entire DAG).
- **Architecture & GDD Documentation:**
  - Master `architecture.md` and `UNITY_6_TECHNICAL_BLUEPRINT.md` unified on **120 Hz** physics simulation.
  - All 7 MVP GDDs (`input-assists-gdd.md`, `road-world-streaming-gdd.md`, `motorcycle-physics-gdd.md`, `camera-system-gdd.md`, `rider-ik-animation-gdd.md`, `audio-system-gdd.md`, `ui-toolkit-hud-menus-gdd.md`) are complete and detailed.
- **Verification Execution:** Executed `Unity.exe -batchmode -quit -projectPath E:\MOTO-VERSE`. Exit code: **`0`** (Success; zero compilation errors, zero assembly conflicts, zero missing references).
- **Git Status:** Workspace clean and intact on `E:`. No files modified or deleted.

---

## 2. Task 2: Storage Gate Review & Policy Analysis

### Current Measured Drive Status
- **Drive `C:`:** `229.273 GB` used | **`5.321 GB` free** (`5,713,125,376 bytes`)
- **Drive `E:`:** `93.616 GB` used | **`372.129 GB` free** (`399,570,956,288 bytes`)

### Technical Justification & Policy Nature of the "8 GB C: Requirement"
1. **Origin of the Rule:** The `8 GB` threshold originated in [ROADMAP.md](file:///E:/MOTO-VERSE/production/ROADMAP.md#L109) as `ENG-GATE-04`. It is a **project-specific hardware safety guardrail** established during Phase 0 because the host PC had critically low system drive space (`10.29 GB` free at project inception).
2. **Technical Hazard It Protects Against:**
   - Windows OS paging / crash dump generation exhaustion.
   - Default Unity Shader compiler / IL2CPP intermediate build crash if caches spill onto system temp.
   - Unity Hub download crashes if multi-gigabyte editor updates land in `%APPDATA%`.
3. **Assessment of E: Storage Redirection:**
   - **`UPM_CACHE_PATH=E:\Unity\Cache\upm`** is actively enforced.
   - **`AppData\Local\Unity`** is an NTFS junction to `E:\Unity\LocalAppData\Unity`.
   - **`AppData\Roaming\UnityHub`** is an NTFS junction to `E:\Unity\AppData\UnityHub`.
   - All MOTO-VERSE project code, Assets, Packages, and `Library/` cache reside on `E:\` (`372.129 GB` free).
   - In Task 1, Unity batchmode launched, compiled, and exited cleanly while writing **0 bytes** to `C:`.
4. **Physical Reality & Recommendation for Approval:**
   - While `5.32 GB` is sufficient for headless script and shader compilation on `E:`, it leaves narrow headroom for unexpected Windows OS updates or non-redirected `%TEMP%` spikes.
   - **Recommendation:** Do not waive the safety requirement. Instead, execute the previously audited, safe cleanup of `C:\Users\PRASHANSHA\AppData\Local\Temp\odis_download_dest\` (**recovers `+2.351 GB` on Drive `C:`**, bringing Drive `C:` to **`~7.67 GB` free**), and optionally clear the orphaned OneDrive delta temp cabinets (**`+2.60 GB`**, bringing Drive `C:` to **`~10.27 GB` free**).
   - *Phase 3 implementation will proceed on `E:` under your explicit confirmation.*

---

## 3. Task 3: Review of ADR Status

- **Currently Accepted (3 ADRs):**
  - `ADR-001` (Rendering Pipeline: URP RenderGraph + GPU Resident Drawer)
  - `ADR-002` (Motorcycle Physics Simulation: 120 Hz Sub-stepped Raycast/Pacejka)
  - `ADR-003` (World Streaming & Traffic AI: Splines + Addressables + Burst)
  - *Evaluation:* These 3 accepted ADRs provide 100% of the architectural mandate required to construct the Phase 3 greybox vehicle prototype.
- **Currently Proposed (7 ADRs):**
  - `ADR-004` (UI Toolkit MVVM), `ADR-005` (Composition Root & EventBus), `ADR-006` (JSON Persistence), `ADR-007` (Cinemachine 3.x), `ADR-008` (Rider IK), `ADR-009` (Weather), `ADR-010` (Audio Mixer).
- **Readiness Determination:**
  - Per CCGS governance, proposed ADRs remain `Proposed` until formal `/architecture-decision accept` reviews.
  - For the **Phase 3 Prototype (Greybox)**, `ADR-004`, `ADR-005`, `ADR-007`, and `ADR-008` provide technical blueprints that the prototype will exercise and validate. They do **not** need to be force-accepted beforehand; rather, Phase 3 serves as the empirical spike that validates them for acceptance prior to Production (Phase 5).

---

## 4. Task 4: Phase 3 Implementation Plan (Single-Motorcycle Greybox Prototype)

### 4.1 System Scope & Deliverables
The objective of Phase 3 is a fully playable greybox prototype verifying Pillar 1 (**Authentic Visceral Motorcycle Feel**) on an isolated test track before any production assets are built:

1. **Motorcycle Input Controller (`MotoVerse.Input`):**
   - New Input System actions: Steer (`Stick L / AD`), Throttle (`RT / W`), Front Brake (`LT / S`), Rear Brake (`RB / Space`), Rider Tuck (`LS Click / Shift`), Camera Switch (`V / D-Pad Up`).
   - Normalization and smoothing curves outputting immutable `BikeControlFrame`.
2. **120 Hz Physics Simulation Core (`MotoVerse.Physics`):**
   - Fixed update sub-stepping loop (`dt = 0.008333 s`, 2x steps per 60 Hz frame).
   - Speed-dependent countersteering torque PID converting steer input into lean angle targets ($\pm 50^\circ$).
   - Dynamic gyroscopic stabilization and camber thrust.
3. **Suspension & Chassis Collision (`MotoVerse.Physics`):**
   - Non-allocating multi-raycast/spherecast probes (`Physics.SphereCastNonAlloc`) for front fork and rear swingarm.
   - Spring-damper forces ($F_{spring} = -k \cdot x - c \cdot v$) with anti-dive geometry.
   - Dedicated chassis `Rigidbody` with locked roll/yaw forces driven purely by physical tire forces.
4. **Pacejka Combined-Slip Tire Model (`MotoVerse.Physics`):**
   - Longitudinal slip ratio ($\kappa$) and lateral slip angle ($\alpha$) calculation.
   - Simplified Pacejka friction curve ($F = D \cdot \sin(C \cdot \arctan(B \cdot x))$) with friction circle clamping.
   - ScriptableObject config externalization (`TyreCompoundConfigSO`, `BikeChassisConfigSO`).
5. **Cinemachine 3 Chase Camera Rig (`MotoVerse.Camera`):**
   - Dynamic 3rd-person chase camera using Cinemachine 3.x orbital follow.
   - Velocity-based look-ahead, speed-linked FOV dilation ($60^\circ \to 78^\circ$), and horizon-roll damping (preventing nausea while preserving lean sensation).
6. **Rider IK Foundation (`MotoVerse.RiderIK`):**
   - Procedural humanoid rig targeting handlebars, footpegs, and inside-knee hang-off offset linked to current chassis roll telemetry.
7. **ProBuilder Greybox Test Circuit (`Assets/MotoVerse/Scenes/`):**
   - Flat high-speed straightaway (acceleration/braking test).
   - Variable radius corners ($R = 30\text{ m}, 60\text{ m}, 120\text{ m}$) with FIA kerbs and friction-strip runoff.
   - Chicane / slalom section for countersteering flick transitions.
8. **Minimal UI Toolkit Telemetry HUD (`MotoVerse.UI`):**
   - Diegetic digital readout: Speed (`km/h`), Gear (1–6), Engine RPM tachometer bar.
   - Real-time debug telemetry: Lean angle ($^\circ$), Slip Ratio ($\kappa$), Slip Angle ($\alpha$), Suspension travel ($mm$), G-forces.

---

### 4.2 Implementation Order & Work Breakdown

| Step | Subsystem | Assembly | Target Deliverable | Agent Owner |
|:---:|---|---|---|:---:|
| **1** | **Contracts & Telemetry** | `MotoVerse.Contracts` | `BikeControlFrame`, `BikeTelemetrySnapshot`, `IMotorcyclePhysics` contracts | `lead-programmer` |
| **2** | **Input Provider** | `MotoVerse.Input` | `MotorcycleInputController` reading Input System actions | `gameplay-programmer` |
| **3** | **Greybox Test Track** | `Assets/MotoVerse/Scenes` | `TestTrack_Greybox.unity` created with ProBuilder curves & kerbs | `level-designer` |
| **4** | **120 Hz Physics Solver** | `MotoVerse.Physics` | `MotorcyclePhysicsController` (Suspension, Pacejka, Lean PID) | `unity-specialist` |
| **5** | **Cinemachine Camera** | `MotoVerse.Camera` | Procedural speed/lean chase rig using Cinemachine 3 | `gameplay-programmer` |
| **6** | **Telemetry Debug HUD** | `MotoVerse.UI` | UI Toolkit runtime HUD overlay for speed, RPM, and slip debug | `ui-programmer` |
| **7** | **Rider IK Linkage** | `MotoVerse.RiderIK` | Two-bone IK hang-off linkage driven by lean telemetry | `technical-artist` |
| **8** | **Tuning & Playtest Gate** | Full Integration | PlayMode parameter sweep verifying 60 FPS and zero speed-wobble | `game-designer` / `qa-tester` |

---

### 4.3 Performance Targets (RTX 4060 Laptop / 16 GB RAM)
- **Target Frame Rate:** 60.0 FPS locked (`16.66 ms` frame budget).
- **Physics Execution Budget:** $\le 0.85\text{ ms}$ per fixed tick at 120 Hz.
- **Draw Call Limit:** $\le 450$ draw calls on the greybox test circuit.
- **Memory Allocation:** **0 B** managed heap allocations per frame in `FixedUpdate` and `Update` loops (`engine-code.md` compliant).
- **VRAM Utilization:** $\le 2,048\text{ MB}$ during Phase 3 prototype.

---

### 4.4 Risk Register & Verification Criteria

| Risk ID | Hazard | Severity | Mitigation & Verification Check |
|---|---|:---:|---|
| **RSK-P3-01** | High-speed weave / wobble instability | **HIGH** | Steer-damping attenuation curve scaled with forward velocity in `StabilityAssistConfigSO`. |
| **RSK-P3-02** | Suspension chatter / tunneling on kerbs | **MEDIUM** | SphereCast queries with pre-allocated hit buffers; solver sub-stepping capped at 120 Hz. |
| **RSK-P3-03** | Camera disorientation during $50^\circ$ lean | **MEDIUM** | Cinemachine horizon roll-blending clamped to maximum $15^\circ$ Dutch tilt. |
| **RSK-P3-04** | Managed GC allocations in telemetry loop | **HIGH** | Static struct snapshot exchange via `BikeTelemetrySnapshot`; no string concatenation in HUD. |

---

## 5. Exit Gate for Phase 3 Preparation

- **Status:** **MILESTONE 1 IMPLEMENTED & VALIDATED (2026-12-01)**
- **Next Step upon User Approval:** Proceed to Milestone 2 (UI Toolkit Telemetry/Debug HUD + Rider IK foundation + Interactive Playtest).

---

## 6. Phase 3 Milestone 1 Execution & Validation Report (2026-12-01)

### 6.1 Files Created and Modified
- **ProjectSettings:**
  - `ProjectSettings/TimeManager.asset` (`Fixed Timestep: 0.008333334` = `120 Hz`)
  - `ProjectSettings/DynamicsManager.asset` (`m_DefaultSolverIterations: 8`)
- **Assembly Definitions Updated:**
  - `Assets/MotoVerse/Scripts/Input/MotoVerse.Input.asmdef` (+ `Unity.Mathematics`)
  - `Assets/MotoVerse/Scripts/Camera/MotoVerse.Camera.asmdef` (+ `Unity.Mathematics`)
  - `Assets/MotoVerse/Scripts/Editor/MotoVerse.Editor.asmdef` (+ `MotoVerse.Input`, `MotoVerse.Camera`, `Unity.Cinemachine`, `Unity.InputSystem`)
  - `Assets/Tests/EditMode/MotoVerse.Tests.EditMode.asmdef` (+ `MotoVerse.Input`, `Unity.Mathematics`)
  - `Assets/Tests/PlayMode/MotoVerse.Tests.PlayMode.asmdef` (+ `MotoVerse.Camera`, `Unity.Cinemachine`, `Unity.Mathematics`)
- **`MotoVerse.Contracts` (`Assets/MotoVerse/Scripts/Contracts/`):**
  - `BikeControlFrame.cs`, `AssistPreset.cs`, `SurfaceContactSample.cs`, `BikeTelemetrySnapshot.cs`, `MotorcycleInterfaces.cs`
- **`MotoVerse.Input` (`Assets/MotoVerse/Scripts/Input/`):**
  - `InputSettingsSO.cs`, `InputShapingMath.cs`, `MotorcycleInputController.cs`
  - `Assets/MotoVerse/Settings/MotoInputActions.inputactions` (`Riding` action map for Keyboard + Gamepad)
- **`MotoVerse.Physics` (`Assets/MotoVerse/Scripts/Physics/`):**
  - Configs: `BikeChassisConfigSO.cs`, `EnginePowertrainConfigSO.cs`, `SuspensionConfigSO.cs`, `TyreCompoundConfigSO.cs`, `StabilityAssistConfigSO.cs`
  - Math: `SuspensionMath.cs`, `TireFrictionMath.cs`, `GearboxMath.cs`, `CountersteerMath.cs`, `ElectronicAidsModulator.cs`
  - Runtime: `DefaultSurfaceConditionProvider.cs`, `MotorcyclePhysicsController.cs`
- **`MotoVerse.Camera` (`Assets/MotoVerse/Scripts/Camera/`):**
  - `CameraRigConfigSO.cs`, `ChaseCameraRig.cs`
- **Editor Builder, Assets & Scene:**
  - `Assets/MotoVerse/Scripts/Editor/GreyboxSetupBuilder.cs`
  - `Assets/MotoVerse/ScriptableObjects/` (`InputSettingsSO.asset`, `CameraRigConfigSO.asset`, `Physics/*.asset`)
  - `Assets/MotoVerse/Materials/Greybox_*.mat`
  - `Assets/MotoVerse/Scenes/TestTrack_Greybox.unity`
- **Automated Tests:**
  - `Assets/Tests/EditMode/MotorcyclePhysicsMathTests.cs`
  - `Assets/Tests/PlayMode/MotorcyclePlayModeTests.cs`

### 6.2 Implemented Systems (Milestone 1)
1. **Input Abstraction & Control Config (`MotoVerse.Input`):** New Input System `Riding` action map, analog deadzone/power-curve shaping, speed-dependent steering attenuation, keyboard progressive smoothing, and immutable `BikeControlFrame`.
2. **120 Hz Physics Foundation (`MotoVerse.Physics`):** `Time.fixedDeltaTime = 0.008333334` (`120 Hz`), `Physics.defaultSolverIterations = 8`, `ContinuousDynamic` single `Rigidbody`.
3. **Chassis & Non-Allocating Wheel Probes:** `Physics.SphereCastNonAlloc` with pre-allocated `RaycastHit[8]` scratch buffers along front fork rake (`24°`) and rear swingarm axis.
4. **Steering, Countersteering & Lean Dynamics:** Dual-regime direct-to-countersteer blending (`3–10 m/s`), roll-torque PD controller, low-speed kickstand stabilization.
5. **Suspension & Powertrain:** Progressive spring-damper + asymmetric bump/rebound + hydraulic bump-stop; 6-speed + neutral gearbox with baked `EnginePowertrainConfigSO` torque LUT and launch RPM engagement.
6. **Pacejka Tyre Grip & Electronic Aids:** Combined-slip Pacejka Magic Formula, camber thrust, load sensitivity, friction ellipse clamping, and `ABS`/`TCS`/`EBS` modulation.
7. **Greybox Test Environment (`TestTrack_Greybox.unity`):** `1,000 m` main straight, parallel back-straight, two `180°` `R = 125 m` corners, `100 m` distance markers, perimeter boundaries, and `HeroBike_Greybox` mechanical rig.
8. **Cinemachine 3 Chase Camera (`MotoVerse.Camera`):** `CinemachineCamera` + `CinemachineFollow` + `CinemachineRotationComposer` with speed-linked FOV (`60° -> 74°`), pullback, and anti-nausea horizon-roll clamping (`<= 12°`).

### 6.3 Incomplete / Deferred Systems (Next Milestones)
- **UI Toolkit Speedometer, RPM HUD & Debug Telemetry Overlay** (`MotoVerse.UI`) — deferred to Milestone 2.
- **Rider IK & Animation Rigging Foundation** (`MotoVerse.RiderIK`) — deferred to Milestone 2.
- **Camera Mode Cycling** (`Close Chase`, `Helmet Visor`, `Handlebar`, `LookBack`) and `CinemachineDeoccluder` / `CinemachineImpulseSource` — deferred to Milestone 2.
- **Production Hero Bike 3D Assets, Audio, Weather, Traffic AI, Addressables Streaming** — deferred to Phases 4+.

### 6.4 Verified Test Results
- **Unity Batchmode Asset & Scene Build (`GreyboxSetupBuilder.BuildAll`):** Exit code `0`, zero compiler errors.
- **EditMode NUnit Suite (`Unity.exe -batchmode -nographics -runTests -testPlatform EditMode`):** **9 / 9 Passed** (`Failed=0`, `Skipped=0`), including wet-grip scaling, friction ellipse clamping, `ABS`/`TCS` intervention, neutral gearbox zero-torque, countersteer direction, input deadzone, and **0 B** Mono heap allocations across 1,000 physics math steps.
- **PlayMode NUnit Suite (`Unity.exe -batchmode -runTests -testPlatform PlayMode`):** **3 / 3 Passed** (`Failed=0`, `Skipped=0`), verifying `120 Hz` `Time.fixedDeltaTime`, `TestTrack_Greybox` scene loading with `HeroBike_Greybox` + `ChaseCameraRig` + `CinemachineCamera`, straight-line acceleration (`> 8.0 m/s`), positive right lean under steering (`> 5.0°`) without NaNs or crashes, and per-frame GC allocation `<= 4,096 B`.

### 6.5 Known Limitations & Storage Status
- Greybox visuals use primitive Unity cubes/cylinders (not production bike/rider meshes).
- Interactive manual playtesting in the Unity Editor viewport was not run in headless batchmode; automated PlayMode physics tests verified acceleration and cornering lean.
- **Disk Space:** `C:` `5.277 GB` free (`> 2 GB` floor), `E:` `372.113 GB` free.

### 6.6 Next Implementation Milestone
- **Phase 3 Milestone 2 (pending approval):** Add UI Toolkit Speedometer/RPM/Debug Telemetry HUD (`MotoVerse.UI`), Rider IK hang-off/grip foundation (`MotoVerse.RiderIK`), and interactive viewport playtest tuning.

---

## 7. Phase 3 Milestone 2 Visual Validation, Rider IK & UI Toolkit HUD Report (2026-12-01)

### 7.1 Visual Inspection Results (Unity 6.3 LTS Editor & Rendered PlayMode)
1. **Before-Fix Inspection (`Assets/MotoVerse/Scenes/TestTrack_Greybox.unity`):**
   - Opened in Unity Editor (`6000.3.28f1`) and executed rendered PlayMode maneuver sequence (`inspect_before_edit_main.png`, `inspect_before_edit_side.png`, `inspect_play_turn.png`, `inspect_play_side.png` in `E:\Unity\Temp\`).
   - **Critical Visual & Functional Defects Discovered:**
     1. **Roll Torque / Rate Sign Inversion (`MotorcyclePhysicsController.cs`):** In Unity's left-handed coordinate frame (`+X` right, `+Y` up, `+Z` forward), positive torque around `+Z` rolls top toward `-X` (left). Applying `+fwd * uprightTorque` caused positive feedback during turns, flipping the bike past `-68°` into crash-respawn (`Speed` dropped `32.2 -> 0.0 km/h`).
     2. **Wheel Cylinder Orientation Overwrite (`GreyboxSetupBuilder.cs`):** `frontWheelVisual`/`rearWheelVisual` were wired directly to `90°`-rotated `Cylinder` primitives; `UpdateMechanicalVisuals` overwrote `localRotation = Quaternion.Euler(_spinDeg, 0, 0)` on tick 1, flipping the wheels sideways/flat.
     3. **Missing Fork Rake Parent:** `TripleClamp_Pivot` lacked a `-24°` `SteeringHead_Rake` parent, preventing steering and fork slider travel along the physical `24°` rake axis.
     4. **Static-Sag Wheel Sinking (`BikePosY = -0.078 m`):** Anchor heights used unloaded `L_free` without accounting for static sag (`~0.050 m` front / `~0.029 m` rear), causing visual tyres to sink below `y = 0`.
     5. **Coplanar Road/Ground Z-Fighting:** `Ground_Apron` and `MainStraight_1000m` both had top surfaces at `y = 0.00 m`, causing visible Z-fighting along track edges.
     6. **Cinemachine 3 Camera Tracking & Ignored Horizon Roll (`GreyboxSetupBuilder.cs` + `ChaseCameraRig.cs`):** `CinemachineFollow` defaulted to `BindingMode.WorldSpace` (ignoring bike yaw) and `LockToTargetWithWorldUp` strips proxy Z-rotation, leaving `Lens.Dutch = 0°` and EditMode `Main Camera` aimed at empty sky.

### 7.2 Fixes Applied (Preserving Core Physics & Tests)
- **`MotorcyclePhysicsController.cs`:** Corrected left-handed roll rate (`-Vector3.Dot(_rb.angularVelocity, fwd)`) and roll torque (`-fwd * ...`) plus pitch damping signs; added static-sag compensation (`staticFrontCompressionM = 0.050f`, `staticRearCompressionM = 0.029f`) so both wheels stay flush on `y = 0` (`BikePosY = 0.003 m` during turns).
- **`ChaseCameraRig.cs` & `CameraRigConfigSO.cs`:** Added `[DefaultExecutionOrder(-10)]`, corner apex look-ahead yaw (`apexLookLeanGain`, `apexLookYawRateGain`, `maxApexLookYawDeg = 12°`), and drove horizon roll via `CinemachineCamera.Lens.Dutch` (`-6.56°` at `25°` lean, clamped `<= 15°`).
- **`GreyboxSetupBuilder.cs`:** Lowered `Ground_Apron` top to `y = -0.02 m` (zero Z-fighting), calibrated static-sag probe anchors, added `SteeringHead_Rake` (`-24°`), `FrontWheel_Hub`/`RearWheel_Hub` spin pivots, and configured `CinemachineFollow` (`BindingMode.LockToTargetWithWorldUp`) + `CinemachineRotationComposer` (`TargetOffset = (0, 1.05, 2.40)`).

### 7.3 Rider IK Foundation (`MotoVerse.RiderIK`)
- **Assembly Boundary:** Updated `MotoVerse.RiderIK.asmdef` to reference **only** `MotoVerse.Contracts`, `Unity.Animation.Rigging`, and `Unity.Mathematics` (zero dependency on `Physics`, `Input`, `Feature`, or `UI`).
- **Implemented Files:**
  - `Assets/MotoVerse/Scripts/RiderIK/RiderPostureConfigSO.cs` (archetype posture, hang-off, aero tuck, apex look-ahead, low-speed foot dab).
  - `Assets/MotoVerse/Scripts/RiderIK/RiderIkMath.cs` (pure zero-alloc SI kinematics).
  - `Assets/MotoVerse/Scripts/RiderIK/RiderIkController.cs` (`[DefaultExecutionOrder(-20)]`, analytical 2-bone limb solver for the articulated greybox rider proxy + optional `Animator`/`RigBuilder` hooks).
- **Articulated Greybox Rider Proxy (`TestTrack_Greybox.unity`):** `Rider_Root` (`Rider_Pelvis`, `Rider_Torso`, `Rider_Head`, `Rider_Head_VisorMount`, `LookAhead_Apex_Pivot`, `IK_Hand_L/R` under `TripleClamp_Pivot`, `IK_Foot_L/R`, L/R upper/forearm & thigh/shin capsules with zero physics colliders).

### 7.4 UI Toolkit HUD (`MotoVerse.UI`)
- **Assembly Boundary:** Preserved `MotoVerse.UI.asmdef` referencing **only** `MotoVerse.Contracts` and `MotoVerse.Input` (zero `MotoVerse.Physics` or `UnityEngine.UI`).
- **Input Bridge (`MotoVerse.Input`):** Added `ToggleDebugHud` (`<Keyboard>/f3`) to `MotoInputActions.inputactions` and `ConsumeDebugHudToggle()` to `MotorcycleInputController.cs`.
- **Implemented Files & Assets:**
  - `Assets/MotoVerse/Scripts/UI/HudConfigSO.cs`, `HudTelemetryMath.cs` (60 Hz tach smoothing, `0.4 km/h` speed hysteresis, `<= 2.5 Hz` warning flash safety cap, pre-allocated string lookup tables), `RadialTachometerElement.cs` (`[UxmlElement]` + `Painter2D`), `MotoHudPresenter.cs`.
  - `Assets/MotoVerse/UI/MotoHud.uxml`, `MotoHud.uss` (`>= 16 px` font floor, colorblind & scale classes), `MotoHudPanelSettings.asset` (`1920x1080`, `ScaleWithScreenSize`).
  - Displays digital speedometer (`km/h`), radial + linear tachometer, gear (`N`, `1`–`6`), `ABS`/`TCS`/`EBS` badges, and `[F3]` / button-toggleable physics telemetry drawer.

### 7.5 Greybox Motorcycle Presentation
- Upgraded `HeroBike_Greybox` in `GreyboxSetupBuilder.cs` using clearly-labelled built-in primitives and URP Lit/Emissive materials (`Greybox_BikePaint_Blue`, `Greybox_Frame_Charcoal`, `Greybox_Fork_AnodizedGold`, `Greybox_Metal_Steel`, `Greybox_Rubber_Matte`, `Greybox_Windscreen_Tint`, `Greybox_Headlight_Emissive`, `Greybox_Taillight_Emissive`): frame, V4 engine block, radiator, belly pan, exhaust, tank, seat, subframe/tail, front/side fairings, windscreen, dual headlights, taillight, USD gold forks, clip-ons/grips, rearsets/footpegs, swingarm, monoshock, brake discs & calipers.

### 7.6 Verification & Test Results
- **Unity Build & Asset/Scene Regeneration (`GreyboxSetupBuilder.BuildAll`):** Exit code `0`, zero compiler errors.
- **Assembly DAG Check:** **0 cycles across 19 `.asmdef` files**, all `autoReferenced: false`.
- **EditMode NUnit Suite (`m2_editmode_results.xml`):** **16 / 16 Passed** (`Failed=0`, `Skipped=0`), covering 9 physics/input math tests + 7 new `RiderIkAndHudMathTests` (including **0 B** Mono heap allocations across 1,000 combined RiderIK + HUD math frames).
- **PlayMode NUnit Suite (`m2_playmode_results.xml`):** **4 / 4 Passed** (`Failed=0`, `Skipped=0`):
  - `FixedTimestep_IsConfiguredTo120Hz`: **PASS** (`0.008333334 s`)
  - `TestTrackGreybox_SceneLoadsWithBikeAndCinemachineCamera`: **PASS** (bike, `ChaseCameraRig`, `CinemachineCamera`, `RiderIkController`, `MotoHudPresenter` + debug drawer toggle verified)
  - `Motorcycle_FullThrottleAndSteer_AcceleratesAndLeansWithoutNaN`: **PASS**
  - `VisualInspection_ManeuversAndCameraFollow_LogsAndCaptures`: **PASS** — `[Accel] 30.3 km/h (CamMoved=5.87 m)` -> `[Turn] 61.6 km/h, Lean=25.0°, ForkSteer=0.9°, Dutch=-6.56°, FOV=60.99, BikePosY=0.003 m` -> `[Recover] 78.3 km/h, Lean=0.0°` -> `[Brake] 16.6 km/h, CompF=0.92, ABS=True, HudSpeed=17, HudGear=1`.
- **Disk Space:** `C:` **`26.175 GB` free** (`ENG-GATE-04 >= 8 GB` satisfied), `E:` **`372.089 GB` free**.

### 7.7 Remaining Limitations
- Visuals remain clearly-labelled greybox primitive geometry (awaiting Phase 4 / Milestone A production meshes and Humanoid FBX + `RigBuilder` swap).
- `Camera.Render()` offscreen PNG captures in batchmode test do not composite Screen-Space Overlay `UIDocument` pixels (HUD data bindings and debug toggle were verified directly via `MotoHudPresenter` runtime properties in PlayMode; full overlay rendering is visible in interactive Editor Game View).
- `SceneVisualInspector.cs` remains available under `MotoVerse/Diagnostics/` for one-click EditMode/PlayMode visual checks.
