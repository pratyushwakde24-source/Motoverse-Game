# MOTO VERSE — Unity 6.3 LTS Technical Blueprint

> **Status:** Draft (Architecture & Engine Specification)  
> **Target Engine:** Unity 6.3 LTS (`6000.3.x`, URP)  
> **Target Platform & Budgets:** PC (Windows, 1920×1080 @ 60 FPS, `16.6 ms` frame budget, `2.0 ms` AI budget, `<= 2,000` draw calls, `6,144 MB` VRAM, `10,240 MB` RAM) per [project.yaml](file:///E:/MOTO-VERSE/project.yaml)  
> **Grounding Sources:** [PHASE_0_UNITY_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_UNITY_AUDIT.md), [PHASE_0_HARDWARE_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md), [systems-index.md](file:///E:/MOTO-VERSE/design/gdd/systems-index.md), [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md), and Unity 6.3 LTS reference docs (`current-best-practices.md`, `deprecated-apis.md`, `breaking-changes.md`, `PLUGINS.md`, `modules/animation.md`, `modules/audio.md`, `modules/ui.md`, `modules/navigation.md`, `plugins/cinemachine.md`, `plugins/addressables.md`).  
> **Scope Guardrail:** This document defines the technical architecture blueprint **only**. No editor-generated Unity files (`ProjectSettings/`, `.unity`, `.prefab`, `.meta`, `Packages/manifest.json`) are hand-fabricated prior to Unity 6.3 LTS installation on `E:\Unity\`.

---

## 1. Reference Coverage & Knowledge-Gap Flags

The following knowledge-gap and source-coverage flags apply to this blueprint and must be resolved before or during Phase 2 project creation:

| Flag ID | Area | Status / Gap | Required Action |
| :--- | :--- | :--- | :--- |
| **GAP-01** | **Uninstalled Unity 6.3 LTS Editor** | Unity Hub and Unity 6.3 LTS (`6000.3.x`) are not yet installed (`PHASE_0_UNITY_AUDIT.md`). Exact minor UPM package patch versions (e.g., `1.11.x`, `3.1.x`, `17.x`) are resolved by Unity Hub / Package Manager on project creation. | Install Unity 6.3 LTS (`6000.3.xf1`) onto `E:\Unity\`, generate the base 3D (URP) project via Editor/Hub, and lock exact `Packages/manifest.json` + `packages-lock.json` revisions. |
| **GAP-02** | **Unread Agent Reference (`unity-specialist.md`)** | `my-game/.agents/plugins/ccgs/agents/unity-specialist.md` was not read in the initial blueprint pass due to a permission timeout (`VERSION.md` and `modules/input.md` have since been read and verified in `architecture.md`). | Review `unity-specialist.md` in an approved session before Phase 2 coding begins. |
| **GAP-03** | **Reference-Doc Post-2022 Knowledge Gaps** | `PLUGINS.md`, `animation.md`, `audio.md`, `ui.md`, and `cinemachine.md` flag Unity 6 improvements (Cinemachine 3.x rewrite, UI Toolkit runtime readiness, Animation Rigging 1.3, Audio Mixer updates, URP RenderGraph). | Validate custom URP RenderGraph wet-road reflection passes, Cinemachine 3.x orbital/follow components, and Physics `120 Hz` sub-stepping directly inside the Phase 2 Unity 6.3 LTS throwaway prototype. |
| **GAP-04** | **URP Path & Physics Solver ADRs** | `game-concept.md` leaves URP `Forward+` vs `Deferred+` and Raycast Suspension vs `WheelCollider` open for Phase 1 ADRs and Phase 2 benchmarking on the RTX 4060 Laptop GPU (`8 GB` VRAM). | Ratify ADR-001 (URP path) and ADR-002 (two-wheel suspension solver) before locking `Assets/MotoVerse/Physics` and `Assets/MotoVerse/Rendering` implementations. |

---

## 2. Unity 6.3 LTS (`6000.3.x`) UPM Package Manifest Plan

### 2.1 Engine & Build Target Baseline

- **Engine Pin:** Unity **6.3 LTS** (`6000.3.x`, supported until December 2027).
- **Installation Path:** `E:\Unity\Editors\6000.3.xf1\` (required because `C:` has only `10.29 GB` free; `E:` has `386.32 GB` free per `PHASE_0_HARDWARE_AUDIT.md`).
- **Required Unity Hub Modules:**
  - `Windows Build Support (IL2CPP)` (release builds) + Mono (rapid local iteration/test builds)
  - `Documentation`
  - Visual Studio 2022 / IDE C# Integration + `.NET 8 SDK` (resolved per `PHASE_0_UNITY_AUDIT.md`)
- **Scripting Backend & C# Language Level:** C# 9+ (`record` DTOs, `init` properties, pattern matching per `current-best-practices.md`), strict `.asmdef` isolation.
- **Render Pipeline:** Universal Render Pipeline (**URP**) with **RenderGraph** and **GPU Resident Drawer** (`PHASE_0_HARDWARE_AUDIT.md`, `game-concept.md`).

### 2.2 UPM Package Matrix

Packages below are verified against `PLUGINS.md`, `current-best-practices.md`, `modules/navigation.md`, `plugins/cinemachine.md`, `plugins/addressables.md`, and `PHASE_0_UNITY_AUDIT.md`.

| Package ID | Target Baseline | MOTO VERSE Role | Status / Notes |
| :--- | :--- | :--- | :--- |
| `com.unity.render-pipelines.universal` | Unity 6.3 URP (`17.x`) | Core rendering, RenderGraph custom wet-road/reflection passes, GPU Resident Drawer, quality tiers | **Mandatory (Core)** |
| `com.unity.shadergraph` | `17.0+` | Wet-asphalt PBR puddle mask shader, clearcoat metallic bike paint, emissive DRL/taillights | **Mandatory (Core)** |
| `com.unity.visualeffectgraph` | `17.0+` | GPU-accelerated rain streaks, tyre spray, exhaust heat/smoke, crash sparks (replaces legacy Particle System) | **Mandatory (Core)** |
| `com.unity.inputsystem` | `1.11+` | Rebindable `InputActions` (analog lean, throttle, front/rear brake, clutch, shifts, tuck, camera toggle) | **Mandatory (Foundation)** |
| `com.unity.cinemachine` | `3.0+` | `CinemachineCamera`, `CinemachineBrain`, `CinemachineImpulseSource/Listener`, orbital 3D Garage & chase/helmet cams | **Mandatory (Presentation)** |
| `com.unity.addressables` | `2.0+` | Open-world biome chunk streaming (City/Mountain/Circuit), async bike/garage asset loading, memory release | **Mandatory (Foundation)** |
| `com.unity.splines` | `2.6+` | Continuous spline road/tunnel/guardrail networks, traffic lanes, crash recovery projection, dolly tracks | **Mandatory (Foundation)** |
| `com.unity.animation.rigging` | `1.3+` | `RigBuilder`, `TwoBoneIKConstraint` (hands on grips, feet on pegs, knee hang-off), `MultiAimConstraint` (apex look) | **Mandatory (Presentation)** |
| `com.unity.timeline` | `1.8+` (built-in) | Race start gantry sequence (`REF-05`), pit-garage cinematics, signal emitters | **Mandatory (Presentation)** |
| `com.unity.burst` | `1.8+` | LLVM compilation for Traffic AI IDM lane jobs & spatial queries (`<= 2.0 ms` AI budget) | **Mandatory (Feature/Perf)** |
| `com.unity.mathematics` | `1.3+` | SIMD `float2`/`float3`/`quaternion` math for Burst Traffic AI & physics helpers | **Mandatory (Foundation/Perf)** |
| `com.unity.test-framework` | `1.4+` | EditMode & PlayMode NUnit suites + CLI `-runTests -batchmode` gate enforcement | **Mandatory (QA/CI)** |
| `com.unity.probuilder` | `6.0+` | Phase 2 greybox test track, tunnel clearances, and highway connector blockouts | **Dev/Level Blockout** |
| `com.unity.recorder` | `5.0+` | Gameplay capture, trailer/benchmark clip recording | **Optional (Dev Only)** |
| *UI Toolkit (`com.unity.ui` / `UnityEngine.UIElements`)* | Built-in (`2.0`) | Runtime HUD (speedo/RPM, ABS/TCS/EBS pips, minimap, compass) & Garage/Pause/Main menus via UXML/USS | **Built-in (Presentation)** |
| *Excluded: `com.unity.netcode.gameobjects`* | — | Offline single-player v1 (`game-concept.md`) | **Excluded (Deferred post-v1)** |
| *Excluded: `com.unity.entities`* | — | Burst + `IJobParallelFor` + `NativeArray` covers Traffic AI without full ECS Scene/SubScene overhead unless ADR dictates otherwise | **Deferred (Evaluate only if traffic >1,000 active agents)** |
| *Excluded: `com.unity.ugui` (for new runtime UI)* | — | Deprecated in favor of UI Toolkit (`deprecated-apis.md`); keep TMP/UGUI excluded from runtime UI assemblies | **Banned for New UI** |
| *Excluded: `com.unity.ai.navigation`* | — | Traffic AI uses spline-indexed spatial grids rather than NavMeshAgent raycasts (`systems-index.md`) | **Not Planned** |

### 2.3 Target `Packages/manifest.json` Blueprint (Generated via Unity Editor)

> **Important:** Do **not** manually create `Packages/manifest.json` before Unity 6.3 LTS generates the project. Use this list inside **Window > Package Manager** (or merge into the Unity-generated `manifest.json` once `6000.3.x` resolves exact compatible package versions):

```json
{
  "dependencies": {
    "com.unity.addressables": "2.x",
    "com.unity.animation.rigging": "1.3.x",
    "com.unity.burst": "1.8.x",
    "com.unity.cinemachine": "3.x",
    "com.unity.inputsystem": "1.11.x",
    "com.unity.mathematics": "1.3.x",
    "com.unity.probuilder": "6.0.x",
    "com.unity.render-pipelines.universal": "17.x",
    "com.unity.shadergraph": "17.0.x",
    "com.unity.splines": "2.6.x",
    "com.unity.test-framework": "1.4.x",
    "com.unity.timeline": "1.8.x",
    "com.unity.visualeffectgraph": "17.0.x"
  }
}
```

---

## 3. Unity 6.3 LTS Breaking-Change Guardrails

Every breaking change documented in `breaking-changes.md`, `current-best-practices.md`, `plugins/cinemachine.md`, and `plugins/addressables.md` has a mandatory architectural guardrail in MOTO VERSE:

1. **URP RenderGraph API (HIGH RISK — `breaking-changes.md`):**
   - **Rule:** All custom URP `ScriptableRenderPass` implementations (e.g., wet-asphalt reflection pass, helmet rain-visor distortion, tunnel exposure) **must** override `RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)` using `renderGraph.AddRasterRenderPass<PassData>(...)` and `builder.SetRenderFunc(...)`.
   - **Guardrail:** Never override the pre-Unity-6 `Execute(ScriptableRenderContext context, ref RenderingData data)` or use raw `CommandBuffer.Execute()` / `CommandBuffer.DrawMesh()` patterns. Keep Compatibility Mode disabled.

2. **Cinemachine 3.x Rewrite (HIGH KNOWLEDGE GAP — `plugins/cinemachine.md`):**
   - **Rule:** Use `using Unity.Cinemachine;` and the `CinemachineCamera` component. Assign `Follow`, `LookAt`, and `Priority` properties directly.
   - **Guardrail:** Never reference `CinemachineVirtualCamera`, `m_Follow`, `m_LookAt`, or Cinemachine 2.x component names. Use `CinemachineImpulseSource` / `CinemachineImpulseListener` for curb/crash/engine-rev camera shake and `Spline Dolly` (`com.unity.splines`) for intro/pit cutscenes.

3. **Addressables 2.x Exception Semantics & Leak Prevention (MEDIUM RISK — `breaking-changes.md`, `plugins/addressables.md`):**
   - **Rule:** In Unity 6.2+, failed `Addressables.LoadAssetAsync<T>` / `InstantiateAsync` calls **throw exceptions by default** instead of silently returning `null`.
   - **Guardrail:** Wrap all `Addressables` async calls in `try / catch` blocks (or validate `AsyncOperationHandle.Status == AsyncOperationStatus.Succeeded`) with graceful fallback logging, and pair **every** `LoadAssetAsync` / `InstantiateAsync` / `LoadSceneAsync` handle with deterministic `Addressables.Release(handle)` / `ReleaseInstance(go)` / `UnloadSceneAsync(handle)` inside `OnDestroy` or chunk-unload lifecycle hooks. Never store game assets in `Assets/Resources/`.

4. **Input System v1.11+ Action Maps (HIGH RISK — `breaking-changes.md`, `current-best-practices.md`):**
   - **Rule:** Enable "Input System Package (New)" exclusively in Player Settings. Generate a C# wrapper class (e.g., `MotoInputActions`) from the `.inputactions` asset, bind callbacks/polling in `MotoVerse.Input`, and enable/disable maps cleanly in `OnEnable` / `OnDisable`.
   - **Guardrail:** Never call `UnityEngine.Input.*`. Separate `Riding` action map (steer, throttle, front/rear brake, clutch, shift up/down, tuck, camera toggle) from `UI` / `GarageOrbit` action maps so pause/garage UI never leaks steering inputs to the bike.

5. **Physics Solver Iterations & Two-Wheel Stability (MEDIUM RISK — `breaking-changes.md`, `motorcycle-physics-gdd.md`):**
   - **Rule:** Unity 6.0+ increased `Physics.defaultSolverIterations` (`6` -> `8`). Motorcycle physics **must** execute deterministically at **`120 Hz` (`Time.fixedDeltaTime = 1f / 120f = 0.008333 s`, or `60 Hz` / `0.016667 s` with `2x` internal physics sub-steps `dt_sub = 0.008333 s`)** matching [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) (authoritative `120 Hz` value locked across `architecture.md` and `ADR-002`; earlier `100 Hz / 0.01s` provisional note retired). Use `Rigidbody.AddForce()` / `AddTorque()` / explicit inertia tensor rather than direct velocity overwrites, and `Physics.RaycastNonAlloc` / `SphereCastNonAlloc` with preallocated `RaycastHit[]` buffers.
   - **Guardrail:** Document and lock `Physics.defaultSolverIterations` and `Time.fixedDeltaTime` in Project Settings after Phase 2 validation; never rely on implicit Unity 2022 solver defaults.

6. **Burst + Jobs + `NativeContainer` Lifecycle (`current-best-practices.md`):**
   - **Rule:** Traffic AI (`<= 2.0 ms` frame budget) uses `[BurstCompile]` `IJobParallelFor` with `NativeArray<T>` (`Unity.Mathematics` types `float3`, `quaternion`) and explicit `Dispose()` / `using var` cleanup on `Allocator.TempJob` / `Allocator.Persistent`.
   - **Guardrail:** Zero managed arrays or `MonoBehaviour.Update()` per-vehicle raycasts in Traffic AI. Complete scheduled jobs before reading transforms/telemetry on the main thread.

7. **UI Toolkit Production Pipeline (`modules/ui.md`, `ui-code.md`):**
   - **Rule:** Author all runtime HUD, Main Menu, Pause, Settings, and 3D Garage overlays as `.uxml` + `.uss` assets rendered via `UIDocument` (`using UnityEngine.UIElements;`), querying cached `VisualElement` / `Label` / `Button` references in `OnEnable` and binding via read-only ViewModels/events (`BikeTelemetrySnapshot`).
   - **Guardrail:** UI scripts **never** mutate physics or economy state directly and **never** allocate strings per frame when `speedKmh` / `rpm` / `gear` have not changed (throttle/quantize HUD label updates or bind numeric properties cleanly).

8. **Unity Test Framework 1.4+ CLI & Location Guardrails (`current-best-practices.md`):**
   - **Rule:** All EditMode and PlayMode test assemblies **must** reside inside `Assets/Tests/EditMode` and `Assets/Tests/PlayMode`. Observed Unity `6000.3.23f1` CLI behavior (`-runTests -batchmode -projectPath <path> -testPlatform EditMode|PlayMode -testResults <file>`):
     - Tests placed outside `Assets/` are never compiled and silently report `testcasecount="0"`, `result="Passed"`, exit code `0` (**false pass**).
     - Missing `com.unity.test-framework` causes `-runTests` to hang indefinitely.
     - Always invoke the full path to the Unity Editor executable (not the separate `Unity` CLI wrapper on `PATH`), and omit `-quit` when using `-runTests` (exit `0` = all pass, `1` = compile error, `2` = test failure, `3` = failed run, `4` = unknown platform).

---

## 4. `Assets/` Folder Layout & `.asmdef` Assembly Dependency Graph

### 4.1 Folder Hierarchy

Aligned with `systems-index.md` (13 systems), `motorcycle-physics-gdd.md` (`Assets/Data/Physics/`), and strict separation of runtime code, editor code, Addressables content, and tests:

```text
Assets/
├── Data/                               # ScriptableObject assets (no scripts)
│   ├── Physics/                        # EnginePowertrainConfigSO, BikeChassisConfigSO, SuspensionConfigSO, TyreCompoundConfigSO, StabilityAssistConfigSO
│   ├── Bikes/                          # BikeArchetypeCatalog, GaragePartSO, LiveryPresetSO
│   ├── Weather/                        # WeatherPresetSO (Midday, Sunset, RainyNight)
│   ├── Missions/                       # EventConfigSO (CityRide, MountainExpedition, SunsetCircuit)
│   └── Economy/                        # ProgressionTiersSO, PayoutTableSO
├── MotoVerse/                          # First-party source & art root (isolated from ThirdParty)
│   ├── Scripts/
│   │   ├── Contracts/                  # MotoVerse.Contracts.asmdef (Leaf DTOs, Interfaces, IEventBus, Pool Contracts)
│   │   ├── Input/                      # MotoVerse.Input.asmdef (Input System wrapper, BikeControlFrame, AssistPreset)
│   │   ├── Persistence/                # MotoVerse.Persistence.asmdef (Atomic JSON Save/Load, snake_case DTOs)
│   │   ├── World/                      # MotoVerse.World.asmdef (Addressables streaming, Splines LUTs, SurfaceProvider)
│   │   ├── Rendering/                  # MotoVerse.Rendering.asmdef (URP RenderGraph custom passes: WetAsphalt, Quality Tiers)
│   │   ├── Physics/                    # MotoVerse.Physics.asmdef (120Hz bike solver, Pacejka tyres, IAssistModulator, SO schemas)
│   │   ├── Weather/                    # MotoVerse.Weather.asmdef (Time-of-day, Rain VFX triggers, roadWetness -> ISurfaceConditionProvider)
│   │   ├── Traffic/                    # MotoVerse.Traffic.asmdef (Burst/Jobs IDM spline traffic, object pooling, <=2.0ms budget)
│   │   ├── Missions/                   # MotoVerse.Missions.asmdef (Checkpoints, Expeditions, Circuit laps/splits, Race rules)
│   │   ├── Economy/                    # MotoVerse.Economy.asmdef (Currency wallet, reputation tiers, unlocks)
│   │   ├── Garage/                     # MotoVerse.Garage.asmdef (3D Pit Bay swap, BikeSpecAggregator, parts/paint application)
│   │   ├── Camera/                     # MotoVerse.Camera.asmdef (Cinemachine 3.x Chase/Helmet/Tank/Garage orbital cams, Impulses)
│   │   ├── RiderIK/                    # MotoVerse.RiderIK.asmdef (Animator state machine, Animation Rigging IK hang-off/grips/pegs)
│   │   ├── Audio/                      # MotoVerse.Audio.asmdef (RPM/load engine synthesis, tyre/wind/rain/tunnel AudioMixer)
│   │   ├── UI/                         # MotoVerse.UI.asmdef (UI Toolkit UIDocument presenters, UXML/USS bindings, ViewModels)
│   │   ├── Bootstrap/                  # MotoVerse.Bootstrap.asmdef (Composition Root: wires all concrete services & 00_Boot)
│   │   └── Editor/                     # MotoVerse.Editor.asmdef (Custom inspectors, Splines baker, Addressables validators, CI tools)
│   ├── Art/                            # Meshes, Textures, Materials, Shaders (Shader Graph), VFX Graph, Animations
│   ├── Audio/                          # AudioMixers, AudioClips (Engine, Wind, Tyres, Ambience)
│   ├── Prefabs/                        # Addressable bike, rider, traffic, road-chunk, and landmark prefabs
│   ├── Scenes/                         # Boot.unity, MainMenu.unity, Garage_PitBay.unity, World_Master.unity, Chunk_*.unity
│   ├── Settings/                       # URP Assets (Low/Med/High/Ultra), InputActions, Physics/Quality presets
│   └── UI/                             # UXML documents, USS stylesheets, PanelSettings, vector/SVG/HUD assets
├── Plugins/                            # Third-party binaries / verified third-party packages (never mixed into MotoVerse/Scripts)
└── Tests/                              # Mandatory location inside Assets/ for Unity Test Framework 1.4+
    ├── EditMode/                       # MotoVerse.Tests.EditMode.asmdef (pure math, Pacejka, gearbox, BikeSpecAggregator, JSON save)
    └── PlayMode/                       # MotoVerse.Tests.PlayMode.asmdef (120Hz bike stability, Addressables load/release, UI, Traffic budget)
```

> **Banned Folder:** `Assets/Resources/` must **never** be created or used. All dynamic prefabs, biome chunks, liveries, and audio banks load via `Addressables`.

### 4.2 Assembly Definition (`.asmdef`) Dependency Graph (DAG)

To eliminate circular dependencies identified in `systems-index.md` (`Physics <-> Input/Assists`, `Physics <-> Weather`, `Physics <-> Garage`), **`MotoVerse.Contracts`** (leaf assembly) holds the shared immutable data contracts (`BikeControlFrame`, `BikeTelemetrySnapshot`, `BikeLoadoutData`, `SurfaceContactSample`, `AssistPreset`), `IEventBus`, and inversion interfaces (`ISurfaceConditionProvider`, `IAssistModulator`, `IWorldStreamingService`, `ISaveRepository`, read-only ViewModel interfaces), while **`MotoVerse.Bootstrap`** acts as the top-level composition root.

```mermaid
flowchart TD
    Contracts["MotoVerse.Contracts (Leaf DTOs, Interfaces, IEventBus)"]

    Input["MotoVerse.Input"] --> Contracts
    Persistence["MotoVerse.Persistence"] --> Contracts
    World["MotoVerse.World"] --> Contracts
    Rendering["MotoVerse.Rendering"] --> Contracts

    Physics["MotoVerse.Physics"] --> Contracts
    Physics --> Input
    Physics --> World

    Weather["MotoVerse.Weather"] --> Contracts
    Weather --> World

    Traffic["MotoVerse.Traffic"] --> Contracts
    Traffic --> World
    Traffic --> Physics

    Missions["MotoVerse.Missions"] --> Contracts
    Missions --> World
    Missions --> Physics
    Missions --> Traffic
    Missions --> Weather

    Economy["MotoVerse.Economy"] --> Contracts
    Economy --> Missions
    Economy --> Persistence

    Garage["MotoVerse.Garage"] --> Contracts
    Garage --> Physics
    Garage --> Economy
    Garage --> Persistence

    Camera["MotoVerse.Camera"] --> Contracts
    Camera --> Input
    Camera --> Physics

    RiderIK["MotoVerse.RiderIK"] --> Contracts
    RiderIK --> Input
    RiderIK --> Physics

    Audio["MotoVerse.Audio"] --> Contracts
    Audio --> Physics
    Audio --> World
    Audio --> Weather

    UI["MotoVerse.UI"] --> Contracts
    UI --> Input

    Bootstrap["MotoVerse.Bootstrap (Composition Root)"] --> Contracts
    Bootstrap --> Input
    Bootstrap --> World
    Bootstrap --> Persistence
    Bootstrap --> Physics
    Bootstrap --> Weather
    Bootstrap --> Traffic
    Bootstrap --> Missions
    Bootstrap --> Economy
    Bootstrap --> Garage
    Bootstrap --> Camera
    Bootstrap --> RiderIK
    Bootstrap --> Audio
    Bootstrap --> UI
    Bootstrap --> Rendering

    EditorAsm["MotoVerse.Editor (Editor Only)"] --> Contracts
    EditorAsm --> Physics
    EditorAsm --> World
    EditorAsm --> Garage

    EditTests["MotoVerse.Tests.EditMode"] --> Contracts
    EditTests --> Physics
    EditTests --> Economy
    EditTests --> Persistence
    EditTests --> Garage

    PlayTests["MotoVerse.Tests.PlayMode"] --> Contracts
    PlayTests --> Input
    PlayTests --> World
    PlayTests --> Physics
    PlayTests --> Traffic
    PlayTests --> UI
    PlayTests --> Bootstrap
```

### 4.3 Reconciled Canonical 4-Layer + 15-Module `.asmdef` Specification Matrix

> **Architecture Reconciliation Note:** [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md) and this blueprint both partition all first-party runtime code under `Assets/MotoVerse/Scripts/` into **16 runtime `.asmdef` assemblies** (`15` domain modules + `MotoVerse.Bootstrap`), plus `MotoVerse.Editor` and `Assets/Tests/*` (`EditMode` + `PlayMode`) for incremental compilation and strict compile-time isolation. **Canonical rule:** `Assets/MotoVerse/Scripts/` is the physical folder path (isolating first-party code from `Assets/Plugins/`), and each module maps 1:1 to `architecture.md`'s 4 layers (`Foundation`, `Core`, `Feature`, `Presentation`) plus `Leaf Contracts` and `Composition Root`. `Presentation` assemblies (`Rendering`, `Camera`, `RiderIK`, `Audio`, `UI`) never reference `Feature` assemblies directly.

| `.asmdef` Name | `architecture.md` Layer (Consolidated Group) | `includePlatforms` | Internal `.asmdef` References | External / UPM References |
| :--- | :--- | :--- | :--- | :--- |
| `MotoVerse.Contracts` | Foundation (`MotoVerse.Foundation`) | All | *(None — leaf assembly: Contracts, DTOs, `IEventBus`, Interfaces)* | `Unity.Mathematics` |
| `MotoVerse.Input` | Foundation (`MotoVerse.Foundation`) | All | `MotoVerse.Contracts` | `Unity.InputSystem` |
| `MotoVerse.Persistence` | Foundation (`MotoVerse.Foundation`) | All | `MotoVerse.Contracts` | *(None — pure C# / UTF-8 JSON DTOs)* |
| `MotoVerse.World` | Foundation (`MotoVerse.Foundation`) | All | `MotoVerse.Contracts` | `Unity.Addressables`, `Unity.ResourceManager`, `Unity.Splines`, `Unity.Mathematics` |
| `MotoVerse.Rendering` | Presentation (`MotoVerse.Presentation.Rendering`) | All | `MotoVerse.Contracts` | `Unity.RenderPipelines.Universal.Runtime`, `Unity.RenderPipelines.Core.Runtime` |
| `MotoVerse.Physics` | Core (`MotoVerse.Core`) | All | `MotoVerse.Contracts`, `MotoVerse.Input`, `MotoVerse.World` | `Unity.Mathematics`, `Unity.Burst` |
| `MotoVerse.Weather` | Core (`MotoVerse.Core`) | All | `MotoVerse.Contracts`, `MotoVerse.World` | `Unity.VisualEffectGraph.Runtime`, `Unity.RenderPipelines.Universal.Runtime` |
| `MotoVerse.Traffic` | Feature (`MotoVerse.Feature.TrafficAI`) | All | `MotoVerse.Contracts`, `MotoVerse.World`, `MotoVerse.Physics` | `Unity.Burst`, `Unity.Mathematics`, `Unity.Splines`, `Unity.Collections` |
| `MotoVerse.Missions` | Feature (`MotoVerse.Feature.Gameplay`) | All | `MotoVerse.Contracts`, `MotoVerse.World`, `MotoVerse.Physics`, `MotoVerse.Traffic`, `MotoVerse.Weather` | `Unity.Splines` |
| `MotoVerse.Economy` | Feature (`MotoVerse.Feature.Gameplay`) | All | `MotoVerse.Contracts`, `MotoVerse.Missions`, `MotoVerse.Persistence` | *(None)* |
| `MotoVerse.Garage` | Feature (`MotoVerse.Feature.Gameplay`) | All | `MotoVerse.Contracts`, `MotoVerse.Physics`, `MotoVerse.Economy`, `MotoVerse.Persistence` | `Unity.Addressables`, `Unity.ResourceManager` |
| `MotoVerse.RiderIK` | Presentation (`MotoVerse.Presentation.RiderIK`) | All | `MotoVerse.Contracts`, `MotoVerse.Input`, `MotoVerse.Physics` | `Unity.Animation.Rigging` |
| `MotoVerse.Camera` | Presentation (`MotoVerse.Presentation.CameraAndAudio`) | All | `MotoVerse.Contracts`, `MotoVerse.Input`, `MotoVerse.Physics` | `Unity.Cinemachine`, `Unity.Splines` |
| `MotoVerse.Audio` | Presentation (`MotoVerse.Presentation.CameraAndAudio`) | All | `MotoVerse.Contracts`, `MotoVerse.Physics`, `MotoVerse.World`, `MotoVerse.Weather` | *(Built-in `UnityEngine.AudioModule`)* |
| `MotoVerse.UI` | Presentation (`MotoVerse.Presentation.UI`) | All | `MotoVerse.Contracts`, `MotoVerse.Input` *(bound via read-only Contracts/IEventBus wired by Bootstrap; enforces `ui-code.md`)* | *(Built-in `UnityEngine.UIElementsModule` — **no** `UnityEngine.UI`)* |
| `MotoVerse.Bootstrap` | Composition Root (`MotoVerse.Foundation.Boot`) | All | All 15 Runtime `MotoVerse.*` assemblies above | `Unity.Addressables`, `Unity.Timeline` |
| `MotoVerse.Editor` | Tooling (`MotoVerse.Editor`) | `["Editor"]` | `MotoVerse.Contracts`, `MotoVerse.Physics`, `MotoVerse.World`, `MotoVerse.Garage` | `Unity.Addressables.Editor`, `Unity.Splines.Editor` |
| `MotoVerse.Tests.EditMode` | QA (Edit) | `["Editor"]` | `MotoVerse.Contracts`, `MotoVerse.Physics`, `MotoVerse.Economy`, `MotoVerse.Persistence`, `MotoVerse.Garage` | `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` |
| `MotoVerse.Tests.PlayMode` | QA (Play) | All (Test Runner) | `MotoVerse.Contracts`, `MotoVerse.Input`, `MotoVerse.World`, `MotoVerse.Physics`, `MotoVerse.Traffic`, `MotoVerse.UI`, `MotoVerse.Bootstrap` | `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `nunit.framework.dll` |

**Key `.asmdef` Guardrails:**
- `autoReferenced: false` on all `MotoVerse.*` assemblies (prevents `Assembly-CSharp` from accidentally pulling test or editor code, and forces explicit dependency declarations).
- No gameplay/runtime `.asmdef` may reference `UnityEngine.UI` (UGUI) or `MotoVerse.Editor`.
- `MotoVerse.Physics` references `MotoVerse.Contracts` + `MotoVerse.Input` + `MotoVerse.World`, **never** `MotoVerse.Weather`, `MotoVerse.Garage`, `MotoVerse.UI`, `MotoVerse.Audio`, or `MotoVerse.Camera`.
- `MotoVerse.UI` references **only** `MotoVerse.Contracts` + `MotoVerse.Input`, preventing UI code from owning or mutating simulation state (`ui-code.md`).

---

## 5. Banned & Deprecated Unity APIs in MOTO VERSE

The following APIs are **strictly prohibited** across all `Assets/MotoVerse/` runtime scripts and assets. Violations fail code review and automated static grep/Roslyn checks.

| Banned / Deprecated API | Category | Why Banned in Unity 6.3 LTS / MOTO VERSE | Approved Replacement |
| :--- | :--- | :--- | :--- |
| **`UnityEngine.Input`** (`Input.GetKey*`, `GetAxis*`, `GetMouseButton*`, `mousePosition`) | Input | Legacy Input Manager deprecated in Unity 6 (`deprecated-apis.md`, `breaking-changes.md`); lacks rebinding, analog trigger shaping, and action-map isolation. | `UnityEngine.InputSystem` (`com.unity.inputsystem` v1.11+), generated C# `InputActions` class, `Keyboard.current` / `Gamepad.current` only in debug harnesses. |
| **`Resources.Load` / `Resources.LoadAll` / `Assets/Resources/`** | Assets | Synchronous frame-blocking I/O, bloats build startup memory, breaks open-world streaming (`deprecated-apis.md`, `plugins/addressables.md`). | `UnityEngine.AddressableAssets.Addressables` (`LoadAssetAsync<T>`, `InstantiateAsync`, `LoadSceneAsync`, `AssetReference`) with `try/catch` and explicit `Release` / `ReleaseInstance`. |
| **`CinemachineVirtualCamera`** (plus `m_Follow`, `m_LookAt`, Cinemachine 2.x API) | Camera | Removed/superseded in Cinemachine 3.x (`plugins/cinemachine.md`). | `Unity.Cinemachine.CinemachineCamera` with `Follow`, `LookAt`, and `Priority` properties. |
| **`GameObject.Find` / `GameObject.FindWithTag` / `FindObjectOfType`** | Scene Lookup | O(N) full-hierarchy traversal, fragile string coupling, causes frame hitches during streaming and breaks `.asmdef` encapsulation. | Explicit serialized references on prefabs/scene installers, `MotoVerse.Bootstrap` dependency injection, `ServiceRegistry` interfaces, or `Addressables` instantiation handles. |
| **Legacy Particle System (`ParticleSystem` / Shuriken)** | VFX | Deprecated for new projects (`deprecated-apis.md`, `PLUGINS.md`); CPU-bound vs GPU VFX Graph for dense rain, tyre spray, and sparks. | **Visual Effect Graph** (`com.unity.visualeffectgraph` `17.0+`) for rain, exhaust, tyre smoke, and sparks. |
| **Legacy `UnityEngine.Animation`** (`Animation.Play()`, `Animation` component) | Animation | Deprecated (`deprecated-apis.md`, `modules/animation.md`); incompatible with Mecanim blend trees and Animation Rigging IK. | `Animator` (Mecanim state machine + blend trees) + `com.unity.animation.rigging` (`RigBuilder`, `TwoBoneIKConstraint`, `MultiAimConstraint`) + `Timeline`. |
| **UGUI (`UnityEngine.UI.Canvas`, `Text`, `Image`) & Runtime IMGUI (`OnGUI`)** | UI | Deprecated/legacy for new projects (`deprecated-apis.md`, `modules/ui.md`); UI Toolkit retained-mode rendering avoids Canvas rebuild spikes. | **UI Toolkit** (`UIDocument`, `.uxml`, `.uss`, `UnityEngine.UIElements`) for all HUD & menus. |
| **Pre-RenderGraph URP Hooks** (`ScriptableRenderPass.Execute(ScriptableRenderContext, ref RenderingData)`, `CommandBuffer.DrawMesh`, `OnPreRender`, `OnPostRender`, `Camera.SetReplacementShader`) | Rendering | Broken/deprecated under Unity 6 URP RenderGraph (`breaking-changes.md`, `deprecated-apis.md`, `current-best-practices.md`). | `ScriptableRenderPass.RecordRenderGraph(RenderGraph, ContextContainer)` (`AddRasterRenderPass` / `SetRenderFunc`) and `RenderPipelineManager` callbacks. |
| **`Physics.RaycastAll()`** | Physics | Allocates a new managed `RaycastHit[]` array every call, violating `engine-code.md` zero-GC hot-path rule (`deprecated-apis.md`). | `Physics.RaycastNonAlloc()` / `Physics.SphereCastNonAlloc()` with preallocated fixed-size buffers. |
| **Direct `Rigidbody.velocity` writes for forces** | Physics | Causes unstable physics impulse spikes (`deprecated-apis.md`). | `Rigidbody.AddForce()`, `AddForceAtPosition()`, and `AddTorque()` inside `FixedUpdate`. |
| **`WWW` & `Application.LoadLevel()`** | Scripting / Scenes | Obsolete APIs (`deprecated-apis.md`). | `UnityWebRequest` (if web calls ever needed) and `Addressables.LoadSceneAsync()` / `SceneManager.LoadSceneAsync()`. |
| **Legacy DOTS (`ComponentSystem`, `JobComponentSystem`, `GameObjectEntity`, `ComponentDataFromEntity<T>`)** | Jobs / ECS | Removed in Entities 1.0+ (`breaking-changes.md`, `deprecated-apis.md`). | Burst-compiled `IJobParallelFor` + `NativeArray<T>` for Traffic AI (or `ISystem` / `IJobEntity` / `ComponentLookup<T>` if Entities 1.3+ is ever adopted). |

---

## 6. Verification & Enforcement Checklist (Pre-Phase 2 -> CI)

1. **No Fabricated Editor Files:** Verify no `ProjectSettings/`, `Library/`, `.unity`, `.prefab`, or `.meta` files are hand-authored prior to running Unity 6.3 LTS Hub/Editor creation on `E:\Unity\`.
2. **Acyclic `.asmdef` Check:** Verify Unity compiles all `MotoVerse.*` assemblies with zero circular-reference errors and zero `Assembly-CSharp.dll` runtime scripts.
3. **Static Banned-API Scan:** Add a pre-commit / CI check scanning `Assets/MotoVerse/Scripts/**/*.cs` for `UnityEngine.Input`, `Resources.Load`, `CinemachineVirtualCamera`, `GameObject.Find`, `UnityEngine.UI`, `ParticleSystem`, `RaycastAll`, and `RecordRenderGraph` compliance.
4. **Headless Test Gate:** Run both platforms via full Unity Editor path from `E:\MOTO-VERSE`:
   - EditMode: `"E:\Unity\Editors\6000.3.xf1\Editor\Unity.exe" -runTests -batchmode -projectPath "E:\MOTO-VERSE" -testPlatform EditMode -testResults "Logs\editmode-results.xml"`
   - PlayMode: `"E:\Unity\Editors\6000.3.xf1\Editor\Unity.exe" -runTests -batchmode -projectPath "E:\MOTO-VERSE" -testPlatform PlayMode -testResults "Logs\playmode-results.xml"`
   - Confirm exit code `0` **and** `testcasecount > 0` in the generated NUnit XML (guarding against the outside-`Assets/` false-pass bug observed on `6000.3.23f1`).
