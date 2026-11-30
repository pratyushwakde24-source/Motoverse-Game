# MOTO VERSE — Master Architecture

## Document Status
- **Version:** 1.1 (Reconciled with `systems-index.md`, `motorcycle-physics-gdd.md`, and `UNITY_6_TECHNICAL_BLUEPRINT.md`)
- **Last Updated:** 2026-11-12
- **Engine:** Unity 6.3 LTS (`6000.3.x`) *(Installed at pin time: NOT DETERMINED — Unity Hub and Unity 6.3 LTS Editor are not yet installed per [PHASE_0_UNITY_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_UNITY_AUDIT.md))*
- **Target Platform & Budgets:** Windows PC (`1920x1080 @ 60 FPS`, `16.6 ms` frame budget, `<= 2.0 ms` AI budget, `<= 2,000` draw calls, `<= 6,144 MB` VRAM cap, `<= 10,240 MB` RAM cap per [project.yaml](file:///E:/MOTO-VERSE/project.yaml))
- **Physics Tick Rate:** `120 Hz` (`dt = 0.008333 s`, i.e., `60 Hz` render-aligned `2x` internal sub-steps or `Time.fixedDeltaTime = 1f / 120f` per [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md))
- **GDDs Covered:**
  - [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md)
  - [systems-index.md](file:///E:/MOTO-VERSE/design/gdd/systems-index.md) (13 systems mapped across MVP, Vertical Slice, and Alpha; **7/7 MVP GDDs Designed**)
  - [input-assists-gdd.md](file:///E:/MOTO-VERSE/design/gdd/input-assists-gdd.md) (Status: Designed)
  - [road-world-streaming-gdd.md](file:///E:/MOTO-VERSE/design/gdd/road-world-streaming-gdd.md) (Status: Designed)
  - [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) (Status: Designed)
  - [camera-system-gdd.md](file:///E:/MOTO-VERSE/design/gdd/camera-system-gdd.md) (Status: Designed)
  - [rider-ik-animation-gdd.md](file:///E:/MOTO-VERSE/design/gdd/rider-ik-animation-gdd.md) (Status: Designed)
  - [audio-system-gdd.md](file:///E:/MOTO-VERSE/design/gdd/audio-system-gdd.md) (Status: Designed)
  - [ui-toolkit-hud-menus-gdd.md](file:///E:/MOTO-VERSE/design/gdd/ui-toolkit-hud-menus-gdd.md) (Status: Designed)
  - *(Remaining 6 Vertical Slice / Alpha system GDDs in `systems-index.md` are `Not Started`; their provisional `TR-*` IDs below trace to `systems-index.md`, `game-concept.md`, `REFERENCE_IMAGE_ANALYSIS.md`, and `project.yaml` until `/design-system` and `/architecture-review` promote them into `tr-registry.yaml`.)*
- **ADRs Referenced:**
  - [adr-001-rendering-pipeline-urp.md](file:///E:/MOTO-VERSE/docs/architecture/adr-001-rendering-pipeline-urp.md) (`Status: Accepted`)
  - [adr-002-motorcycle-physics-simulation.md](file:///E:/MOTO-VERSE/docs/architecture/adr-002-motorcycle-physics-simulation.md) (`Status: Accepted`)
  - [adr-003-world-streaming-and-traffic-architecture.md](file:///E:/MOTO-VERSE/docs/architecture/adr-003-world-streaming-and-traffic-architecture.md) (`Status: Accepted`)
  - [adr-004-ui-toolkit-mvvm-architecture.md](file:///E:/MOTO-VERSE/docs/architecture/adr-004-ui-toolkit-mvvm-architecture.md) (`Status: Proposed`)
  - [adr-005-composition-root-event-bus-boot.md](file:///E:/MOTO-VERSE/docs/architecture/adr-005-composition-root-event-bus-boot.md) (`Status: Proposed`)
  - [adr-006-json-persistence-and-save-schema.md](file:///E:/MOTO-VERSE/docs/architecture/adr-006-json-persistence-and-save-schema.md) (`Status: Proposed`)
  - [adr-007-camera-rig-cinemachine-3.md](file:///E:/MOTO-VERSE/docs/architecture/adr-007-camera-rig-cinemachine-3.md) (`Status: Proposed`)
  - [adr-008-rider-ik-and-mechanical-rig.md](file:///E:/MOTO-VERSE/docs/architecture/adr-008-rider-ik-and-mechanical-rig.md) (`Status: Proposed`)
  - [adr-009-weather-wet-asphalt-and-night-lighting.md](file:///E:/MOTO-VERSE/docs/architecture/adr-009-weather-wet-asphalt-and-night-lighting.md) (`Status: Proposed`)
  - [adr-010-motorcycle-audio-and-reverb-mixer.md](file:///E:/MOTO-VERSE/docs/architecture/adr-010-motorcycle-audio-and-reverb-mixer.md) (`Status: Proposed`)
- **Sign-Off Status:**
  - `TD-ARCHITECTURE`: Accepted for `ADR-001`–`ADR-003` (`ADR-004`–`ADR-010` at `Proposed` awaiting formal `/architecture-review`)
  - `LP-FEASIBILITY`: Pending Phase 2 Unity 6.3 LTS Editor benchmarks

---

## Engine Knowledge Gap Summary

Grounded in `C:\Users\PRASHANSHA\Downloads\game studio\my-game\docs\engine-reference\unity\VERSION.md` (LLM Knowledge Cutoff: **May 2025**; Pinned Engine: **Unity 6.3 LTS / 6000.3.x**, Dec 2025, latest `6000.3.26f1`), `breaking-changes.md`, `deprecated-apis.md`, `current-best-practices.md`, `PLUGINS.md`, and `modules/*.md` / `plugins/*.md`. See [UNITY_6_TECHNICAL_BLUEPRINT.md](file:///E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md) for the full UPM package matrix and banned-API checklist.

| Domain | Risk Level | Key Post-2022 LTS / Post-Cutoff Changes | Architectural Implication for MOTO VERSE |
| :--- | :---: | :--- | :--- |
| **Rendering (URP / RenderGraph)** | **HIGH** | `ScriptableRenderPass.RecordRenderGraph(RenderGraph, ContextContainer)` replaces deprecated `Execute(ScriptableRenderContext, ref RenderingData)` (`rendering.md`, `breaking-changes.md`). **GPU Resident Drawer** and **URP Deferred+** (Unity 6.1+) added. Built-in Render Pipeline deprecated. | All custom passes (wet-road reflections, headlight cones) must target URP `RenderGraph`; enable GPU Resident Drawer + SRP Batcher (`ADR-001`). |
| **Input** | **HIGH** | Legacy `UnityEngine.Input` class deprecated (`input.md`, `deprecated-apis.md`). `com.unity.inputsystem` (`1.11+`) is default. | Wrap `com.unity.inputsystem` generated C# Input Actions in `MotoVerse.Input` for `BikeControlFrame` normalization + KB/M & Gamepad rebinding. |
| **Jobs / Burst / DOTS** | **HIGH** | Entities 1.0–1.3+ rewrote legacy `ComponentSystem`/`GameObjectEntity` into unmanaged `ISystem` + `IJobEntity` (`dots-entities.md`, `breaking-changes.md`). `Burst` + `IJobParallelFor` + `NativeArray` recommended for parallel hot loops (`current-best-practices.md`). | Traffic AI (`MotoVerse.Traffic`) uses Burst-compiled `IJobParallelFor` over `NativeArray` structs rather than full Entities/ECS conversion (`ADR-003`). |
| **UI (UI Toolkit)** | **HIGH** | UI Toolkit (`UIDocument`, UXML, USS) is production-ready for runtime UI; UGUI (`Canvas`/`Text`) is deprecated for new projects (`ui.md`, `deprecated-apis.md`). | All HUDs (tach, minimap, compass), menus, and 3D Garage overlays live in `MotoVerse.UI` using UI Toolkit + MVVM (`ADR-004`, `ui-code.md`). |
| **Camera (Cinemachine)** | **HIGH** | Cinemachine 3.0+ (`com.unity.cinemachine`) replaces `CinemachineVirtualCamera`, `m_Follow`, `m_LookAt` with `CinemachineCamera`, `Follow`, `LookAt` (`cinemachine.md`). | All chase, helmet, handlebar, and orbital garage rigs live in `MotoVerse.Camera` using `Unity.Cinemachine.CinemachineCamera` (`ADR-007`). |
| **Physics (PhysX 5.1)** | **MEDIUM** | Unity 6 uses PhysX 5.1; `Physics.defaultSolverIterations` increased from `6` to `8`; improved `CollisionDetectionMode.ContinuousDynamic`; use `Physics.RaycastNonAlloc` / `SphereCastNonAlloc` instead of `RaycastAll` (`physics.md`, `breaking-changes.md`). | `MotoVerse.Physics` executes at `120 Hz` (`dt = 0.008333 s`) with non-allocating queries and `Rigidbody.AddForce`/`AddTorque` (`ADR-002`). |
| **Addressables** | **MEDIUM** | Unity 6.2+ throws exceptions on Addressables load failure instead of returning `null` (`breaking-changes.md`). `Resources.Load()` is deprecated (`addressables.md`, `deprecated-apis.md`). | `MotoVerse.World` wraps all `Addressables` async calls in `try/catch` and tracks handles deterministically (`ADR-003`). |
| **Splines (`com.unity.splines`)** | **MEDIUM** | Production-ready in Unity 6 (`PLUGINS.md`); detailed API file not cached locally in `plugins/`. | Verify exact `SplineContainer` / `SplineUtility` signatures after Unity 6.3 LTS installation; bake splines into Burst-safe LUTs (`ADR-003`). |
| **Animation & Audio** | **LOW** | Mecanim `Animator`, `com.unity.animation.rigging` (`TwoBoneIKConstraint`, `MultiAimConstraint`), `com.unity.timeline`, `AudioSource`, `AudioMixer` (`animation.md`, `audio.md`). | `MotoVerse.RiderIK` handles hang-off/grips/pegs IK (`ADR-008`); `MotoVerse.Audio` drives RPM/load/reverb (`ADR-010`). |

---

## Provisional Technical Requirements Baseline

*(Extracted from [systems-index.md](file:///E:/MOTO-VERSE/design/gdd/systems-index.md), [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md), [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md), [REFERENCE_IMAGE_ANALYSIS.md](file:///E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md), and [project.yaml](file:///E:/MOTO-VERSE/project.yaml). All IDs are `(provisional)` until `tr-registry.yaml` is populated by `/architecture-review`.)*

| Req ID | Source | System | Requirement | Domain | ADR Coverage |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `TR-render-001` (provisional) | `project.yaml`, `PHASE_0_HARDWARE_AUDIT.md` | Rendering | Sustain `1920x1080 @ 60 FPS` (`<= 16.6 ms` frame, `<= 2,000` draw calls) on RTX 4060 Laptop within `6,144 MB` VRAM cap. | Rendering | `ADR-001` |
| `TR-render-002` (provisional) | `game-concept.md`, `REF-02`, `REF-06` | Rendering | Support automotive clearcoat paint shaders and real-time wet-asphalt puddle reflections at night with multiple street/headlights. | Rendering | `ADR-001`, `ADR-009` |
| `TR-render-003` (provisional) | `PHASE_0_HARDWARE_AUDIT.md` | Rendering | Provide scalable `Low` / `Medium` / `High` / `Ultra` quality tiers and mipmap streaming. | Rendering | `ADR-001` |
| `TR-phys-001` (provisional) | `motorcycle-physics-gdd.md`, `REF-01` | Motorcycle Physics | Deterministic `120 Hz` (`dt = 0.008333 s`) countersteering lean inertia (`±50°`), camber thrust, and zero speed-wobble. | Physics | `ADR-002` |
| `TR-phys-002` (provisional) | `motorcycle-physics-gdd.md`, `REF-02`, `REF-05` | Motorcycle Physics | Rake-aligned front fork & rear shock suspension, wheelie/stoppie pitch dynamics, and smooth FIA kerb/ramp traversal. | Physics | `ADR-002` |
| `TR-phys-003` (provisional) | `motorcycle-physics-gdd.md`, `REF-06` | Motorcycle Physics | Combined-slip Pacejka friction ellipse scaled by `ISurfaceConditionProvider` (`0.65×–0.78×` wet) and closed-loop `IAssistModulator` (`ABS`/`TCS`/`EBS`). | Physics | `ADR-002` |
| `TR-phys-004` (provisional) | `motorcycle-physics-gdd.md`, `gameplay-code.md` | Motorcycle Physics | Externalize all vehicle specs to 5 `ScriptableObject` schemas under `Assets/Data/Physics/`; zero GC allocs in `FixedUpdate` (`<= 0.35 ms/tick`). | Physics | `ADR-002` |
| `TR-world-001` (provisional) | `systems-index.md`, `project.yaml` | Road & World Streaming | Seamless road-connected City, Mountain, and Circuit chunks streamed additively within `6,144 MB` VRAM / `10,240 MB` RAM caps. | Core | `ADR-003` |
| `TR-ai-001` (provisional) | `systems-index.md`, `project.yaml`, `ai-code.md` | Traffic AI | Simulate lane, junction, and avoidance traffic across open-world roads strictly within `<= 2.0 ms/frame` CPU AI budget. | Navigation / AI | `ADR-003` |
| `TR-ai-002` (provisional) | `systems-index.md`, `REF-05` | Mission & Race Modes | Support traffic-free Circuit races with multi-class AI rivals and telemetry splits. | Navigation / AI | `ADR-003` |
| `TR-ui-001` (provisional) | `systems-index.md`, `ui-code.md`, `REF-03/04/05` | UI Toolkit HUD/Menus | UI Toolkit MVVM HUD (tachometer, gear, `ABS/TCS/EBS` pips, minimap, compass, splits), zero state ownership, zero per-frame string GC, `16px` min font floor. | UI | `ADR-004` |
| `TR-boot-001` (provisional) | `systems-index.md`, `engine-code.md`, `gameplay-code.md` | Composition & Events | Acyclic `.asmdef` wiring via `MotoVerse.Bootstrap`, zero-alloc struct `IEventBus`, deterministic `00_Boot` startup. | Core | `ADR-005` |
| `TR-save-001` (provisional) | `systems-index.md`, `data-files.md` | Save Persistence | Offline UTF-8 `snake_case` JSON save with atomic temp-swap write, corruption fallback, and schema versioning. | Core / Save | `ADR-006` |
| `TR-cam-001` (provisional) | `systems-index.md`, `REF-01/03` | Camera System | Cinemachine 3.x Chase, Helmet, Handlebar, and 3D Garage orbital cameras with speed FOV, horizon-roll clamping, and impulse shake. | Core / Presentation | `ADR-007` |
| `TR-rig-001` (provisional) | `systems-index.md`, `REF-01/02/04` | Rider IK & Animation | Decoupled steering/fork/wheel/caliper mechanical pivots and `AnimationRigging` multi-axis rider hang-off IK. | Animation | `ADR-008` *(pending)* |
| `TR-weather-001` (provisional) | `systems-index.md`, `REF-03/05/06` | Weather & Day/Night | Global `WeatherManager` driving Midday, Sunset, Rainy Night, VFX rain, and `ISurfaceConditionProvider.RoadWetness01`. | Core / Rendering | `ADR-009` *(pending)* |
| `TR-audio-001` (provisional) | `systems-index.md`, `audio.md` | Audio System | RPM/load-driven engine/exhaust synthesis, slip-linked tyre scrub/wet hiss, wind rush, and tunnel reverb mixer snapshots. | Audio | `ADR-010` *(pending)* |

---

## System Layer Map

Dependencies strictly flow **downward only** (`Composition Root -> Presentation -> Feature -> Core -> Foundation -> Contracts -> Platform`). All 13 systems from [systems-index.md](file:///E:/MOTO-VERSE/design/gdd/systems-index.md) map cleanly into the canonical `.asmdef` assemblies below, with `MotoVerse.Contracts` breaking all circular dependencies (`Physics <-> Input`, `Physics <-> Weather`, `Physics <-> Garage`).

```
┌───────────────────────────────────────────────────────────────────────────────────┐
│  COMPOSITION ROOT (Assets/MotoVerse/Scripts/Bootstrap/)                           │
│  • MotoVerse.Bootstrap (Wires concrete services into Contracts, 00_Boot sequence) │
├───────────────────────────────────────────────────────────────────────────────────┤
│  PRESENTATION LAYER (Assets/MotoVerse/Scripts/{Rendering,Camera,RiderIK,Audio,UI}/)│
│  • MotoVerse.Rendering (URP RenderGraph passes, GPU Resident Drawer, Tiers)       │
│  • MotoVerse.Camera    (Cinemachine 3.x Chase/Helmet/Handlebar/Garage Orbital)    │
│  • MotoVerse.RiderIK   (Animator + Animation Rigging IK hang-off, grips, pegs)    │
│  • MotoVerse.Audio     (RPM/load engine synth, tyre/wind/rain/tunnel AudioMixer)  │
│  • MotoVerse.UI        (UI Toolkit UXML/USS + MVVM ViewModels, zero state owned)  │
├───────────────────────────────────────────────────────────────────────────────────┤
│  FEATURE LAYER (Assets/MotoVerse/Scripts/{Traffic,Missions,Economy,Garage}/)      │
│  • MotoVerse.Traffic   (Burst/Jobs IDM + Spatial-LOD Traffic, <= 2.0 ms budget)   │
│  • MotoVerse.Missions  (City Checkpoints, Mountain Expeditions, Circuit Races)    │
│  • MotoVerse.Economy   (Currency faucets/sinks, reputation tiers, unlocks)        │
│  • MotoVerse.Garage    (3D Pit Bay swaps, BikeSpecAggregator, parts/liveries)     │
├───────────────────────────────────────────────────────────────────────────────────┤
│  CORE LAYER (Assets/MotoVerse/Scripts/{Physics,Weather}/)                         │
│  • MotoVerse.Physics   (120 Hz Raycast/Spherecast Suspension, Pacejka, Aids)      │
│  • MotoVerse.Weather   (Time-of-day, Rain VFX, roadWetness -> SurfaceProvider)    │
├───────────────────────────────────────────────────────────────────────────────────┤
│  FOUNDATION LAYER (Assets/MotoVerse/Scripts/{Input,Persistence,World}/)           │
│  • MotoVerse.Input       (Input System v1.11+ wrapper, rebinding, control maps)   │
│  • MotoVerse.Persistence (Atomic UTF-8 snake_case JSON Save/Load, DTO mappers)    │
│  • MotoVerse.World       (Addressables chunks, Splines LUTs, SurfaceProvider)     │
├───────────────────────────────────────────────────────────────────────────────────┤
│  LEAF CONTRACTS (Assets/MotoVerse/Scripts/Contracts/)                             │
│  • MotoVerse.Contracts (Immutable DTOs, IEventBus, IAssistModulator,              │
│                         ISurfaceConditionProvider, Pool & Service Interfaces)     │
├───────────────────────────────────────────────────────────────────────────────────┤
│  PLATFORM LAYER (Unity 6.3 LTS & OS — Not Project Code)                           │
│  Unity 6000.3.28f1 | PhysX 5.1 | URP 17.x (RenderGraph, GPU Resident Drawer) |    │
│  Burst / Jobs / Mathematics | Addressables | Splines | Input System | UI Toolkit  │
└───────────────────────────────────────────────────────────────────────────────────┘
```

---

## Module Ownership & `.asmdef` Boundaries

All first-party scripts reside under `Assets/MotoVerse/Scripts/` and tests under `Assets/Tests/`, partitioned into **16 runtime `.asmdef` assemblies + 1 Editor `.asmdef` + 2 Test `.asmdef`s** with `autoReferenced: false` (matching [UNITY_6_TECHNICAL_BLUEPRINT.md](file:///E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md) §4).

```text
Assets/
├── Data/                               # ScriptableObject assets (no scripts)
│   ├── Physics/                        # EnginePowertrainConfigSO, BikeChassisConfigSO, SuspensionConfigSO, TyreCompoundConfigSO, StabilityAssistConfigSO
│   ├── Bikes/                          # BikeArchetypeCatalog, GaragePartSO, LiveryPresetSO
│   ├── Weather/                        # WeatherPresetSO (Midday, Sunset, RainyNight)
│   ├── Missions/                       # EventConfigSO (CityRide, MountainExpedition, SunsetCircuit)
│   └── Economy/                        # ProgressionTiersSO, PayoutTableSO
├── MotoVerse/
│   ├── Scripts/
│   │   ├── Contracts/                  # MotoVerse.Contracts.asmdef (Leaf DTOs, Interfaces, IEventBus, Pool Contracts)
│   │   ├── Input/                      # MotoVerse.Input.asmdef (Input System wrapper, BikeControlFrame, AssistPreset)
│   │   ├── Persistence/                # MotoVerse.Persistence.asmdef (Atomic JSON Save/Load, snake_case DTOs)
│   │   ├── World/                      # MotoVerse.World.asmdef (Addressables streaming, Splines LUTs, SurfaceProvider)
│   │   ├── Rendering/                  # MotoVerse.Rendering.asmdef (URP RenderGraph custom passes, Quality Tiers)
│   │   ├── Physics/                    # MotoVerse.Physics.asmdef (120 Hz bike solver, Pacejka tyres, IAssistModulator)
│   │   ├── Weather/                    # MotoVerse.Weather.asmdef (Time-of-day, Rain VFX triggers, roadWetness)
│   │   ├── Traffic/                    # MotoVerse.Traffic.asmdef (Burst/Jobs IDM spline traffic, <= 2.0 ms budget)
│   │   ├── Missions/                   # MotoVerse.Missions.asmdef (Checkpoints, Expeditions, Circuit laps/splits)
│   │   ├── Economy/                    # MotoVerse.Economy.asmdef (Currency wallet, reputation tiers, unlocks)
│   │   ├── Garage/                     # MotoVerse.Garage.asmdef (3D Pit Bay swap, BikeSpecAggregator, parts/paint)
│   │   ├── Camera/                     # MotoVerse.Camera.asmdef (Cinemachine 3.x Chase/Helmet/Tank/Garage cams)
│   │   ├── RiderIK/                    # MotoVerse.RiderIK.asmdef (Animator, Animation Rigging IK hang-off/grips)
│   │   ├── Audio/                      # MotoVerse.Audio.asmdef (RPM/load engine synth, tyre/wind/rain/tunnel mixer)
│   │   ├── UI/                         # MotoVerse.UI.asmdef (UI Toolkit UIDocument presenters, MVVM ViewModels)
│   │   ├── Bootstrap/                  # MotoVerse.Bootstrap.asmdef (Composition Root: wires all services & 00_Boot)
│   │   └── Editor/                     # MotoVerse.Editor.asmdef (Splines baker, Addressables/Asset validators)
│   ├── Art/                            # Meshes, Textures, Materials, Shader Graph (SG_*), VFX Graph, Animations
│   ├── Audio/                          # AudioMixers, AudioClips
│   ├── Prefabs/                        # Addressable bike, rider, traffic, chunk prefabs
│   ├── Scenes/                         # 00_Boot.unity, MainMenu.unity, Garage_PitBay.unity, 00_PersistentWorld.unity, Chunk_*.unity
│   ├── Settings/                       # URP Assets (Low/Med/High/Ultra), InputActions, Physics/Quality presets
│   └── UI/                             # UXML documents, USS stylesheets, PanelSettings
└── Tests/
    ├── EditMode/                       # MotoVerse.Tests.EditMode.asmdef
    └── PlayMode/                       # MotoVerse.Tests.PlayMode.asmdef
```

### Ownership & Engine API Table

| Assembly (`.asmdef`) | Layer | Owns (Exclusive Data & State) | Exposes (Public Contracts) | Consumes | Engine APIs Used (Risk) |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `MotoVerse.Contracts` | Leaf | Immutable DTOs (`BikeControlFrame`, `BikeTelemetrySnapshot`, `SurfaceContactSample`, `AssistPreset`, `BikeWorldPose`), event structs | `IEventBus`, `ISurfaceConditionProvider`, `IAssistModulator`, `IWorldStreamingService`, `ISaveRepository`, `IPoolService`, `IInputService`, read-only ViewModel interfaces | Platform only | `Unity.Mathematics` (**LOW**) |
| `MotoVerse.Input` | Foundation | `MotoInputActions`, active action maps (`Riding`, `UI`, `GarageOrbit`), control scheme & rebind overrides | `IInputService`, `BikeControlFrame` producer | `MotoVerse.Contracts` | `Unity.InputSystem` (**HIGH**) |
| `MotoVerse.Persistence` | Foundation | Atomic temp-swap JSON I/O, schema migration, `snake_case` wire DTOs | `ISaveRepository` implementation | `MotoVerse.Contracts` | `System.Text.Json` / `JsonUtility` + `File` (**LOW**) |
| `MotoVerse.World` | Foundation | Active Addressables `SceneInstance` handles, chunk hysteresis ring, baked `NativeArray<SplineSampleNode>` LUTs, `ISurfaceConditionProvider` registry | `IWorldStreamingService`, `IRoadNetworkQuery`, `ISurfaceConditionProvider` | `MotoVerse.Contracts` | `Addressables` (**MEDIUM**), `Unity.Splines` (**MEDIUM**), `Unity.Mathematics` (**LOW**) |
| `MotoVerse.Rendering` | Presentation | URP Quality Tier assets (`Low..Ultra`), `WetRoadReflectionFeature` RenderGraph pass resources, mipmap streaming budget | `IRenderQualityService` | `MotoVerse.Contracts` | URP `ScriptableRendererFeature`, `RecordRenderGraph` (**HIGH**) |
| `MotoVerse.Physics` | Core | `120 Hz` chassis `Rigidbody` dynamics, suspension probes, Pacejka tyre slip, `IAssistModulator` (`ABS/TCS/EBS`), `BikeTelemetrySnapshot` | `IMotorcyclePhysicsState`, `BikeTelemetrySnapshot`, `AidTriggeredEvent`, `GearChangedEvent` | `MotoVerse.Contracts`, `MotoVerse.Input`, `MotoVerse.World` | `PhysX 5.1` `Rigidbody`, `SphereCastNonAlloc`, `RaycastNonAlloc` (**MEDIUM**), `Burst` (**HIGH**) |
| `MotoVerse.Weather` | Core | Active `TimeOfDayPreset`, `roadWetness` (`0..1`), rain intensity, global shader wetness bridge | `IWeatherStateProvider`, `WeatherStateChangedEvent` | `MotoVerse.Contracts`, `MotoVerse.World` | `Shader.SetGlobalFloat`, `VisualEffectGraph` (**HIGH**) |
| `MotoVerse.Traffic` | Feature | `NativeArray` traffic/racer agent states, spatial LOD tiers `0/1/2`, pooled vehicle instances | `ITrafficDirector` | `MotoVerse.Contracts`, `MotoVerse.World`, `MotoVerse.Physics` | `BurstCompile`, `IJobParallelFor`, `RaycastCommand.ScheduleBatch`, `Unity.Splines` (**HIGH**) |
| `MotoVerse.Missions` | Feature | Active mode state (City checkpoints, Mountain expedition, Circuit multi-lap & splits, ghost recorder) | `IGameModeService`, mode/lap events | `MotoVerse.Contracts`, `MotoVerse.World`, `MotoVerse.Physics`, `MotoVerse.Traffic`, `MotoVerse.Weather` | `Unity.Splines` (**MEDIUM**) |
| `MotoVerse.Economy` | Feature | Currency wallet, reputation tiers, unlock states | `IEconomyService` | `MotoVerse.Contracts`, `MotoVerse.Missions`, `MotoVerse.Persistence` | Pure C# (**LOW**) |
| `MotoVerse.Garage` | Feature | 3D Pit Bay slot selections, `BikeSpecAggregator`, part/livery visual swaps | `IGarageService`, `BikeLoadoutData` | `MotoVerse.Contracts`, `MotoVerse.Physics`, `MotoVerse.Economy`, `MotoVerse.Persistence` | `Addressables` (**MEDIUM**) |
| `MotoVerse.Camera` | Presentation | `CinemachineCamera` priorities (Chase, Helmet, Handlebar, Garage Orbital), speed FOV, horizon-roll clamping | `ICameraDirector` | `MotoVerse.Contracts`, `MotoVerse.Input`, `MotoVerse.Physics` | `Unity.Cinemachine.CinemachineCamera`, `CinemachineImpulseSource` (**HIGH**) |
| `MotoVerse.RiderIK` | Presentation | Mechanical fork/wheel/caliper sync, Rider `Animator` + `AnimationRigging` hang-off/grip/peg IK | None (observes telemetry) | `MotoVerse.Contracts`, `MotoVerse.Input`, `MotoVerse.Physics` | `Animator`, `Unity.Animation.Rigging` (**LOW**) |
| `MotoVerse.Audio` | Presentation | Layered RPM/load engine synth, tyre scrub/wet hiss, wind rush, tunnel `AudioMixerSnapshot`s | `IAudioService` | `MotoVerse.Contracts`, `MotoVerse.Physics`, `MotoVerse.World`, `MotoVerse.Weather` | `AudioSource`, `AudioMixer` (**LOW**) |
| `MotoVerse.UI` | Presentation | `UIDocument` visual trees, UXML/USS bindings, localized strings, ViewModels (display-only, zero game state) | None (dispatches commands via `IEventBus`) | `MotoVerse.Contracts`, `MotoVerse.Input` | `UnityEngine.UIElements.UIDocument` (**HIGH**) |
| `MotoVerse.Bootstrap` | Composition | `00_Boot` scene installer, concrete service wiring, lifecycle disposal | Entry point only | All runtime `MotoVerse.*` assemblies | `Addressables`, `Timeline` (**MEDIUM/LOW**) |

*(Note: `MotoVerse.UI` depends strictly on `MotoVerse.Contracts` and `MotoVerse.Input` at compile time—never on `MotoVerse.Physics`, `MotoVerse.Economy`, or `MotoVerse.Garage` directly—enforcing `ui-code.md`'s zero-state-ownership rule via the compiler. `MotoVerse.Bootstrap` injects the read-only ViewModel providers implementing `MotoVerse.Contracts` interfaces.)*

---

## Data Flow

### 1. Frame Update Path (`120 Hz` Physics + Zero-Alloc Hot Loop)

```text
[FixedUpdate / Physics Sub-Step (120 Hz, dt = 0.008333 s; 60 Hz 2x sub-step or Time.fixedDeltaTime = 1/120)]
  MotoVerse.Input (polls/reads cached MotoInputActions -> BikeControlFrame)
    ──▶ MotoVerse.Physics (SphereCastNonAlloc + Pacejka Friction Ellipse + Lean + IAssistModulator ABS/TCS/EBS)
    ──▶ Queries ISurfaceConditionProvider (roadWetness, surfaceId, muRoadType)
    ──▶ Writes BikeTelemetrySnapshot (struct) + applies Rigidbody.AddForceAtPosition / AddTorque

[Update (Variable Frame, 60 Hz target)]
  MotoVerse.World (checks velocity-biased chunk hysteresis ring ──▶ async Addressables try/catch)
  MotoVerse.Traffic
    ──▶ Schedules RaycastCommand.ScheduleBatch (LOD 0) + [BurstCompile] IJobParallelFor (IDM + Spline LUT)
    ──▶ Completes job before transform sync (strict <= 2.0 ms total AI budget)
    ──▶ Updates pooled LOD 0/1 Transforms & RenderMeshInstanced LOD 2 lights
  MotoVerse.Missions (checkpoint/lap split evaluation, ghost recording)
  MotoVerse.UI (HudViewModel reads BikeTelemetrySnapshot; formats strings ONLY on integer/threshold change -> zero GC)

[LateUpdate]
  MotoVerse.RiderIK (syncs fork compression, wheel spin, IK hang-off)
  MotoVerse.Camera (updates CinemachineCamera target, speed FOV, clamped horizon roll after physics interpolation)

[RenderGraph (URP)]
  GPU Resident Drawer culls/batches world + WetRoadReflectionPass (if wetness > 0.05) + Post-Processing + UIDocument
```

### 2. Event / Signal Flow (`IEventBus`)

| Event / Command | Producer | Consumers | Transport | Thread Safety |
| :--- | :--- | :--- | :--- | :--- |
| `BikeTelemetrySnapshot` (read-only struct) | `MotoVerse.Physics` | `Camera`, `RiderIK`, `Audio`, `UI`, `Traffic`, `Missions` | Read-only property on `IMotorcyclePhysicsState` | Main thread only (`FixedUpdate` write, `Update`/`LateUpdate` read) |
| `GearChangedEvent`, `AidTriggeredEvent` (`ABS`/`TCS`/`EBS`), `BikeCrashedEvent` | `MotoVerse.Physics` | `UI`, `Audio`, `Camera` (impulse), `RiderIK`, `Missions` | Zero-alloc `IEventBus` (`struct` payload) | Main thread only |
| `WeatherStateChangedEvent` | `MotoVerse.Weather` | `World` (`ISurfaceConditionProvider`), `Rendering`, `Audio`, `UI` | `IEventBus` + `Shader.SetGlobalFloat` | Main thread only |
| `ChunkLoadCompletedEvent` / `ChunkUnloadedEvent` | `MotoVerse.World` | `Traffic` (spline LUT slice), `Missions` | `IEventBus` (marshaled to main thread) | Main thread only |
| `MissionCompletedEvent`, `LapSplitEvent` | `MotoVerse.Missions` | `Economy`, `UI`, `Audio`, `Persistence` | `IEventBus` | Main thread only |
| `EquipGaragePartCommand`, `SetAssistPresetCommand`, `ApplyQualityTierCommand` | `MotoVerse.UI` | `Garage`, `Physics`, `Rendering`, `Persistence` | Command struct via `IEventBus` | Main thread only |

### 3. Persistence (Save / Load) Path
- **Owner:** `MotoVerse.Persistence` (`SaveService : ISaveRepository`).
- **Format:** UTF-8 JSON under `Application.persistentDataPath/saves/profile_v1.json`, using `snake_case` keys and private wire-format DTOs per `data-files.md` (`ADR-006`).
- **Write Safety:** Atomic write to `.tmp` -> `.bak` rotation -> replace, with schema version check and `.bak` corruption fallback.

### 4. Initialization Order (`00_Boot` Scene)
1. **Stage 1 (`Contracts` & `Foundation`):** `CompositionRoot` (`MotoVerse.Bootstrap`) constructs `EventBus`, `PoolService`, `SaveService` (loads profile + settings), `InputService` (applies rebind overrides), `RenderQualityService` (applies saved tier), and `WorldStreamingService`.
2. **Stage 2 (`Core`):** Constructs `WeatherManager` (wires `ISurfaceConditionProvider` into `World`), `MotorcyclePhysicsController` (loads `ResolvedBikeSpec` from `BikeArchetypeCatalog`), and spawns the player bike via Addressables.
3. **Stage 3 (`World Initial Load`):** Awaits `00_PersistentWorld` + starting region chunk(s) (or `Garage_PitBay`) behind loading screen.
4. **Stage 4 (`Feature` & `Presentation`):** Activates `TrafficDirector`, `GameModeDirector`, `EconomyService`, `GarageService`, `CameraDirector`, `RiderIKController`, `AudioController`, and binds `MotoVerse.UI` `UIDocument` ViewModels.

---

## API Boundaries

*(All shared contracts live in `MotoVerse.Contracts` so `Foundation`, `Core`, `Feature`, and `Presentation` communicate through immutable `struct`s and interfaces with zero circular dependencies.)*

```csharp
namespace MotoVerse.Contracts {
    public readonly struct BikeControlFrame {
        public readonly float Steer;        // -1.0 (left) .. +1.0 (right)
        public readonly float Throttle;     //  0.0 .. 1.0
        public readonly float FrontBrake;   //  0.0 .. 1.0
        public readonly float RearBrake;    //  0.0 .. 1.0
        public readonly float Clutch;       //  0.0 (pulled) .. 1.0 (engaged)
        public readonly bool ShiftUp;
        public readonly bool ShiftDown;
        public readonly bool Tuck;
        public readonly bool CameraToggle;
    }

    public readonly struct AssistPreset {
        public readonly bool AbsEnabled;
        public readonly float TcsLevel01;       // 0 = Off, 1 = Max intervention
        public readonly float EbsLevel01;       // Engine Brake Control
        public readonly float StabilityLevel01; // 0 = Pro Sim, 0.65 = Standard, 1.0 = Beginner
    }

    public readonly struct BikeTelemetrySnapshot {
        public readonly float SpeedMs;
        public readonly float SpeedKmh;
        public readonly float EngineRpm;
        public readonly float RpmNormalized;
        public readonly float RpmRedline;
        public readonly int GearIndex;          // 0 = N, 1..6
        public readonly float LeanAngleDeg;
        public readonly float TargetLeanDeg;
        public readonly float PitchDeg;
        public readonly float YawRateRadS;
        public readonly float SteerForkAngleDeg;
        public readonly float FrontCompression01;
        public readonly float RearCompression01;
        public readonly float SuspensionVelFront;
        public readonly float SuspensionVelRear;
        public readonly float SlipRatioRear;
        public readonly float SlipAngleFrontRad;
        public readonly float SlipAngleRearRad;
        public readonly float ThrottleLoad;
        public readonly float TuckFactor;
        public readonly byte SurfaceId;         // Asphalt, WetPuddle, CircuitKerb, ConcreteTunnel, GravelShoulder
        public readonly bool AbsActive;
        public readonly bool TcsActive;
        public readonly bool EbsActive;
        public readonly bool IsWheelie;
        public readonly bool IsGrounded;
        public readonly bool IsCrashed;
    }

    public interface ISurfaceConditionProvider {
        float RoadWetness01 { get; }            // 0.0 = dry, 1.0 = heavy rain puddles
        UnityEngine.Vector3 WindVector { get; }
        void SetConditions(float roadWetness01, UnityEngine.Vector3 windVector);
    }

    public interface IAssistModulator {
        AssistPreset CurrentPreset { get; }
        void SetPreset(in AssistPreset preset);
        void Modulate(
            float rawThrottle, float rawFrontBrake, float rawRearBrake,
            float frontSlipRatio, float rearSlipRatio, float pitchDeg, float leanDeg,
            out float outThrottle, out float outFrontBrake, out float outRearBrake,
            out bool absActive, out bool tcsActive, out bool ebsActive);
    }

    public interface IEventBus {
        void Subscribe<T>(System.Action<T> handler) where T : struct;
        void Unsubscribe<T>(System.Action<T> handler) where T : struct;
        void Publish<T>(in T evt) where T : struct; // Invariant: zero managed heap allocation
    }
}
```

### Boundary Invariants & Guarantees
- **Main-Thread Contract:** Unless explicitly marked thread-safe (Burst `IJobParallelFor` kernels operating strictly on owned `NativeArray` slices), all `MotoVerse.*` APIs are **main-thread-only**.
- **Zero-Allocation Guarantee:** `IEventBus.Publish<T>`, `IMotorcyclePhysicsState.Current`, `IAssistModulator.Modulate`, and `IRoadNetworkQuery` must perform **zero managed heap allocations** per call (`engine-code.md`).
- **UI State Isolation:** `MotoVerse.UI` holds **zero** writable references to gameplay entities or `SaveService` mutable state (`ui-code.md`).

---

## ADR Audit

| ADR | Engine Compat | Version | Layer | GDD Linkage | Conflicts | Status / Valid |
| :--- | :---: | :---: | :--- | :--- | :--- | :--- |
| [ADR-001: Rendering Pipeline (URP)](file:///E:/MOTO-VERSE/docs/architecture/adr-001-rendering-pipeline-urp.md) | ✅ | Unity 6.3 LTS | Presentation | ✅ (`game-concept.md`, `REF-02/05/06`) | None | `Accepted` — Reviewed & accepted (Phase 2 Rainy Night benchmark gated) |
| [ADR-002: Motorcycle Physics Simulation](file:///E:/MOTO-VERSE/docs/architecture/adr-002-motorcycle-physics-simulation.md) | ✅ | Unity 6.3 LTS | Core | ✅ (`motorcycle-physics-gdd.md`, `REF-01/02/05/06`) | None | `Accepted` — Reviewed & accepted (Phase 2 `120 Hz` spike gated) |
| [ADR-003: World Streaming & Traffic AI](file:///E:/MOTO-VERSE/docs/architecture/adr-003-world-streaming-and-traffic-architecture.md) | ✅ | Unity 6.3 LTS | Foundation | ✅ (`road-world-streaming-gdd.md`, `ai-code.md`, `project.yaml`) | None | `Accepted` — Reviewed & accepted (Phase 2 Splines & `2 ms` soak gated) |
| [ADR-004: UI Toolkit MVVM Architecture](file:///E:/MOTO-VERSE/docs/architecture/adr-004-ui-toolkit-mvvm-architecture.md) | ✅ | Unity 6.3 LTS | Presentation | ✅ (`ui-toolkit-hud-menus-gdd.md`, `ui-code.md`, `REF-03/04/05`) | None | `Proposed` — Valid pending `/architecture-review` |
| [ADR-005: Composition Root, Event Bus & Boot](file:///E:/MOTO-VERSE/docs/architecture/adr-005-composition-root-event-bus-boot.md) | ✅ | Unity 6.3 LTS | Foundation | ✅ (`systems-index.md`, `engine-code.md`, `gameplay-code.md`) | None | `Proposed` — Valid pending `/architecture-review` |
| [ADR-006: JSON Persistence & Save Schema](file:///E:/MOTO-VERSE/docs/architecture/adr-006-json-persistence-and-save-schema.md) | ✅ | Unity 6.3 LTS | Foundation | ✅ (`systems-index.md`, `data-files.md`) | None | `Proposed` — Valid pending `/architecture-review` |
| [ADR-007: Camera Rig (Cinemachine 3.x)](file:///E:/MOTO-VERSE/docs/architecture/adr-007-camera-rig-cinemachine-3.md) | ✅ | Unity 6.3 LTS | Presentation | ✅ (`camera-system-gdd.md`, `motorcycle-physics-gdd.md`, `REF-01/03`) | None | `Proposed` — Valid pending Phase 2 camera feel test |
| [ADR-008: Rider IK & Mechanical Rig](file:///E:/MOTO-VERSE/docs/architecture/adr-008-rider-ik-and-mechanical-rig.md) | ✅ | Unity 6.3 LTS | Presentation | ✅ (`rider-ik-animation-gdd.md`, `art-bible.md`) | None | `Proposed` — Valid pending `/architecture-review` |
| [ADR-009: Weather, Wet Asphalt & Night Lighting](file:///E:/MOTO-VERSE/docs/architecture/adr-009-weather-wet-asphalt-and-night-lighting.md) | ✅ | Unity 6.3 LTS | Core | ✅ (`art-bible.md`, `REF-06`) | None | `Proposed` — Valid pending `/architecture-review` |
| [ADR-010: Motorcycle Audio & Reverb Mixer](file:///E:/MOTO-VERSE/docs/architecture/adr-010-motorcycle-audio-and-reverb-mixer.md) | ✅ | Unity 6.3 LTS | Presentation | ✅ (`audio-system-gdd.md`, `REF-04`) | None | `Proposed` — Valid pending `/architecture-review` |

---

## Required ADRs

### Must Have Before Coding Starts (Foundation & Core)
1. **`ADR-001` — Rendering Pipeline Selection: URP vs. HDRP** *(Written — `Accepted`)* → covers `TR-render-001..003`.
2. **`ADR-002` — Motorcycle Physics Simulation: Custom Raycast/Spherecast Suspension & Lean Solver vs. WheelCollider** *(Written — `Accepted`)* → covers `TR-phys-001..004`.
3. **`ADR-003` — Open-World Streaming & Traffic AI: Addressables + Splines + Burst/Jobs** *(Written — `Accepted`)* → covers `TR-world-001`, `TR-ai-001..002`.
4. **`ADR-005` — Composition Root (`MotoVerse.Bootstrap`), Zero-Alloc `IEventBus` & Deterministic `00_Boot` Sequence** *(Written — `Proposed`)* → covers `TR-boot-001`.
5. **`ADR-006` — JSON Persistence, `snake_case` Wire DTOs & Atomic Save Strategy** *(Written — `Proposed`)* → covers `TR-save-001`.

### Should Have Before Relevant System Is Built (Feature & Presentation)
6. **`ADR-004` — Runtime UI Architecture: UI Toolkit UXML/USS + MVVM** *(Written — `Proposed`, needed before Phase 2 HUD)* → covers `TR-ui-001`.
7. **`ADR-007` — Camera Rig & Speed/Lean Framing (Cinemachine 3.x)** *(Written — `Proposed`, needed before Phase 2 camera polish)* → covers `TR-cam-001`.
8. **`ADR-008` — Rider Hang-Off IK & Mechanical Fork/Wheel Rigging (Animation Rigging)** *(Written — `Proposed`, needed before Phase 3)* → covers `TR-rig-001`.
9. **`ADR-009` — Dynamic Weather, Road Wetness Shader Graph & Rainy Night Lighting** *(Written — `Proposed`, needed before Phase 4/8)* → covers `TR-weather-001`, `TR-render-002`.
10. **`ADR-010` — Procedural/Layered Motorcycle Audio & Tunnel Reverb Mixer** *(Written — `Proposed`, needed before Phase 8)* → covers `TR-audio-001`.

---

## Architecture Principles

1. **Simulation Truth Lives in `Core` & `Foundation`, Never in `UI`:** Motorcycle physics, weather wetness, and race timers execute independently of visuals and UI Toolkit views (`gameplay-code.md`, `ui-code.md`).
2. **Zero Heap Allocations in Hot Paths:** `120 Hz` physics steps, Burst traffic jobs, `IEventBus.Publish`, UI HUD updates, and RenderGraph passes must pre-allocate buffers and avoid per-frame string/array GC (`engine-code.md`).
3. **Data-Driven Tuning Over Constants:** Every bike archetype, tire slip curve, `ABS/TCS/EBS` threshold, traffic rule, and weather preset is authored in `ScriptableObject`s or schema-validated `snake_case` JSON (`gameplay-code.md`, `data-files.md`, `ai-code.md`).
4. **Hardware-First VRAM & Frame Budgeting:** Every rendering, streaming, and AI design must respect the RTX 4060 Laptop envelope (`<= 6,144 MB` VRAM, `<= 16.6 ms` frame, `<= 2.0 ms` AI, `<= 2,000` draw calls) from Phase 2 onward.
5. **Strict Unity 6.3 LTS Modernization:** Never introduce deprecated Unity APIs (`Input`, `Resources.Load`, `CommandBuffer.Execute`, `CinemachineVirtualCamera`, UGUI `Canvas` for new runtime UI, `RaycastAll`, legacy `ComponentSystem`).

---

## Open Questions

1. **Unity 6.3 LTS Installation & Disk Location:** Resolve `PHASE_0_UNITY_AUDIT.md` blocker by installing Unity Hub + Unity 6.3 LTS (`6000.3.x`) on `E:\Unity\` (`C:` has only `10.29 GB` free).
2. **URP `Forward+` vs. `Deferred+` Selection:** Benchmark both URP paths in Phase 2 specifically on a Rainy Night multi-light intersection (`REF-06`) + clearcoat bike shader before locking `ADR-001`'s renderer asset mode.
3. **Remaining MVP System GDDs & `tr-registry.yaml`:** Author the remaining MVP GDDs from `systems-index.md` (`Input & Assists`, `Road & World Streaming`, `Camera`, `Rider IK`, `Audio`, `UI Toolkit HUD/Menus`), then run `/architecture-review` in a fresh session to promote provisional `TR-*` IDs into `docs/architecture/tr-registry.yaml`.
4. **Input Steering Feel Model:** Validate in Phase 2 physics spike whether default gamepad steering targets *desired lean angle* (with internal countersteer torque resolution) vs. *raw countersteer handlebar torque* (`game-concept.md` Open Question #4).
