# ADR-003: World Streaming & Traffic AI — Addressables Additive Chunks + Unity Splines + Burst/Jobs Spatial-LOD

## Status

Accepted

> **Ownership Rule:** Moved from `Proposed` to `Accepted` on 2026-11-12 following Phase 1 reconciliation (`NativeArray` `Allocator.Persistent` batch raycast alignment and Unity 6.2+ Addressables exception handling), `unity-specialist` Unity 6.3 LTS compatibility review, and explicit user authorization.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director & Unity Specialist (CCGS Subagents) — reviewed, reconciled, and accepted per user Phase 1 review directive.

## Summary

*MOTO VERSE* seamlessly connects a Metropolitan City, Mountain Highways, and a Sunset Racing Circuit while adhering to a strict `6,144 MB` VRAM cap, `10,240 MB` RAM cap, and a `<= 2.0 ms/frame` AI CPU budget. This ADR adopts **Addressables additive scene chunk streaming** with a hysteresis ring and persistent distant-horizon backdrop, **Unity Splines (`com.unity.splines`)** baked at edit/load time into contiguous `NativeArray` lookup tables, and a **Burst/Jobs (`IJobParallelFor`) spatial-LOD Traffic AI** driving pooled GameObjects/instanced proxies—avoiding both monolithic single-scene memory bloat and full DOTS/Entities Graphics conversion overhead.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | Core |
| **Layer** | Foundation |
| **Knowledge Risk** | HIGH |
| **References Consulted** | `my-game/docs/engine-reference/unity/VERSION.md`, `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/docs/engine-reference/unity/plugins/addressables.md`, `my-game/docs/engine-reference/unity/plugins/dots-entities.md`, `my-game/docs/engine-reference/unity/breaking-changes.md`, `my-game/docs/engine-reference/unity/deprecated-apis.md`, `my-game/docs/engine-reference/unity/PLUGINS.md`, `my-game/.agents/plugins/ccgs/rules/ai-code.md`, `my-game/.agents/plugins/ccgs/rules/engine-code.md`, `E:/MOTO-VERSE/project.yaml`, `E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md`, `E:/MOTO-VERSE/design/gdd/game-concept.md` |
| **Post-Cutoff APIs Used** | `Addressables.LoadSceneAsync` / `UnloadSceneAsync` with Unity 6.2+ exception-on-failure behavior (`breaking-changes.md`), `Unity.Burst.BurstCompile`, `Unity.Jobs.IJobParallelFor`, `NativeArray`, `com.unity.splines` (`PLUGINS.md`) |
| **Verification Required** | 1. 30-minute soak test traversing City -> Mountain -> Circuit verifying zero leaked `AsyncOperationHandle`s in Addressables Event Viewer and peak VRAM `<= 6,144 MB` / RAM `<= 10,240 MB`.<br>2. Unity Profiler verification that Burst `TrafficIdmJob` + `RaycastCommand` + Transform sync remains `<= 2.0 ms/frame` at peak Metropolitan City intersection density (`REF-03`).<br>3. Confirm exact `com.unity.splines` C# API surface once Unity 6.3 LTS is installed (`PLUGINS.md`). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | `ADR-001` (URP VRAM/GPU Resident Drawer & draw-call limits for streamed chunks) |
| **Enables** | `Metropolitan City`, `Mountain Highways`, and `Sunset Circuit` World Epics; `Traffic AI` Epic; `Race & Expedition Modes` Epics |
| **Blocks** | `Phase 4 Environment Chunk Partitioning`, `Phase 5 Traffic AI Implementation` |
| **Ordering Note** | Foundation-layer streaming & pooling contracts must be established before building full multi-biome world scenes; `Layer` is `Foundation` (Addressables scene/chunk management), governing Core (`RoadNetwork`) and Feature (`TrafficAI`) data layouts. |

## Context

### Problem Statement
Pillar 2 (*Seamless Biome-to-Apex Continuity*) requires the player to ride uninterruptedly from wide Metropolitan City avenues (`REF-03`, `REF-06`) through cliffside Mountain Highways, rock tunnels, and arch bridges (`REF-04`) to the Sunset Racing Circuit (`REF-05`)—with distant snow-capped mountain peaks visible across biomes (`REF-03`, `REF-04`) and active multi-lane/intersection traffic (`REF-03`, `REF-06`). Loading all three detailed biomes simultaneously will breach the `6,144 MB` VRAM / `10,240 MB` RAM caps on our target 16 GB RAM / 8 GB VRAM laptop, while running naive MonoBehaviour traffic scripts with per-car `Physics.Raycast` calls will blow the CCGS `2.0 ms/frame` AI budget.

### Current State
No scenes or Addressables groups exist yet (`Stage: Concept`). [PHASE_0_UNITY_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_UNITY_AUDIT.md) flags `com.unity.addressables`, `com.unity.splines`, `com.unity.burst`, and `com.unity.mathematics` as required Phase 2 packages.

### Constraints
- **Memory & VRAM (`project.yaml`, `PHASE_0_HARDWARE_AUDIT.md`):** Hard caps of **`6,144 MB` VRAM** (`8,188 MiB` physical) and **`10,240 MB` RAM** (`15.64 GiB` physical).
- **AI Frame Budget (`project.yaml`, `ai-code.md`):** Maximum **`2.0 ms` per frame** for all AI updates combined; zero heap allocations in hot loops (`engine-code.md`); all AI weights/speeds/spacings must be data-driven (`ai-code.md`, `gameplay-code.md`).
- **Unity 6.3 Engine Rules (`addressables.md`, `breaking-changes.md`, `deprecated-apis.md`):**
  - Never use `Resources.Load()` or synchronous asset loading.
  - Unity 6.2+ Addressables throws exceptions on load failures instead of returning `null`—all async scene/asset loads require `try/catch` and deterministic handle release (`UnloadSceneAsync` / `Release`).
  - Burst jobs cannot access managed objects (`SplineContainer`, `Transform`, classes)—all job data must be blittable structs in `NativeArray`s.

### Requirements
1. **Hitch-Free Additive Chunk Streaming:** Stream Region A (City), Region C (Mountain), and Region G (Circuit) additively along road corridors and grid cells without frame freezes at `200+ km/h` (`~55–75 m/s`), while preserving persistent distant landmarks (snow peaks, skyline silhouettes).
2. **Road Network Graph & Metadata:** Author multi-lane avenues, two-lane mountain curves, highway merge ramps, junctions with traffic signals, and closed circuit racing splines cleanly in Editor (`com.unity.splines`).
3. **Dense Yet Budget-Safe Traffic AI (`<= 2.0 ms`):** Simulate 150–200 background/nearby traffic agents (cars, SUVs, vans) with Intelligent Driver Model (IDM) car-following, intersection light compliance, lane changes, and player proximity avoidance, cleanly cleared/swapped for 7 AI circuit racers during sanctioned races (`REF-05`).
4. **Debuggability (`ai-code.md`):** Visualization gizmos/hooks for spline lanes, IDM headway cones, LOD tiers, and state transitions.

## Decision

Adopt a three-part architecture combining **Addressables Additive Scene Chunks**, **Baked Unity Splines LUTs**, and **Burst/Jobs (`IJobParallelFor`) Spatial-LOD Traffic AI with Object Pooling**:

### 1. World Streaming: Persistent Horizon + Addressables Additive Chunk Ring
- **Scene Topology:**
  - `00_PersistentWorld` (Always Loaded): Global `WeatherManager`, directional sun/moon lighting, skybox, distant low-poly **Macro Horizon Backdrop** (snow-capped mountain range + distant city skyline proxy visible from `REF-03` & `REF-04`), Player Motorcycle, and Core Managers.
  - `Chunk_[Region]_[GridX]_[GridZ]` (Addressable Additive Scenes, ~`400m × 400m` in City grid / corridor-aligned cells along Mountain & Circuit connectors) grouped into Addressables Groups (`World_City`, `World_Mountain`, `World_Circuit`, `World_SharedProps`).
  - `HLOD_[Region]_[Cluster]` (Lightweight exterior/road-ribbon proxy meshes kept resident for adjacent unseen chunks so `250 km/h` highway sightlines never show missing geometry).
- **Velocity-Biased Hysteresis Ring:**
  - `WorldStreamingCoordinator` projects a look-ahead anchor `150 m` ahead along the player's velocity vector.
  - **Load Radius:** `R_load = 850 m` (triggers `Addressables.LoadSceneAsync(key, LoadSceneMode.Additive)`).
  - **Unload Radius:** `R_unload = 1,150 m` (`300 m` hysteresis band prevents load/unload thrashing when turning near chunk borders).
  - **Activation Pacing:** Throttle to max **1** async chunk activation per frame; wrap every handle in `try/catch` (Unity 6.2+ requirement) and store in `Dictionary<string, AsyncOperationHandle<SceneInstance>>` for guaranteed `UnloadSceneAsync` cleanup.
  - **Fast-Travel / Garage Transitions:** Explicitly await `PreloadRegionAsync` behind a brief transition fade before activating distant destination chunks.

### 2. Road Network: `com.unity.splines` -> Baked Burst-Safe Lookup Tables
- Designers author road splines, lane widths, speed limits, kerb/surface zones, and junction stop lines in Editor using **`com.unity.splines`**.
- An Editor/build-time baker (`RoadSplineBaker`) samples each spline into fixed-step arc-length nodes (`NativeArray<SplineSampleNode>` / binary asset blob) containing:
  - `float3 Position`, `float3 Tangent`, `float Curvature`, `float SpeedLimitMs`, `int NextLaneIndex`, `int LeftAdjacentLaneId`, `int RightAdjacentLaneId`, `int SignalGroupId`.
- When a chunk loads, `RoadNetworkRegistry` registers that chunk's baked lane slice into the active `NativeList` / `NativeArray` lookup tables; no runtime Burst code ever touches managed `SplineContainer` objects.

### 3. Traffic AI: Burst `IJobParallelFor` + Spatial-LOD Tiers + Object Pooling (No Full Entities/ECS)
- **Why Jobs + Burst + Pooled GameObjects (instead of full `com.unity.entities` ECS):**
  - Per `dots-entities.md`, full DOTS/Entities should **not** be used when gameplay relies heavily on standard `UnityEngine` APIs or has modest entity counts. *MOTO VERSE* simulates ~150–200 active traffic vehicles—not 10,000 RTS units—and near-player vehicles need PhysX colliders, URP Clearcoat/emissive brake-light materials, spinning wheels, and `AudioSource` Doppler.
  - Using **`[BurstCompile] IJobParallelFor`** over SOA `NativeArray<TrafficAgentState>` delivers the same 20–100× Burst SIMD speedup (`current-best-practices.md`) in **< 0.5 ms** without Hybrid Baking/Entities Graphics pipeline complexity or `ISystem`/`EntityCommandBuffer` boilerplate.
- **Three Spatial-LOD Tiers (`<= 2.0 ms` Total Budget):**
  - **LOD 0 (`0–120 m`, max `24` vehicles):** Full pooled vehicle `GameObject` (`PrefabPool<TrafficVehicleView>`) with kinematic/dynamic `Rigidbody` collision envelope, wheel spin, brake/indicator lights, batched `RaycastCommand.ScheduleBatch` forward obstacle check (detecting the player bike & dynamic blockages), and IDM acceleration/lane-change logic.
  - **LOD 1 (`120–350 m`, max `64` vehicles):** Lightweight pooled visual chassis (colliders & audio disabled, updated via `TransformAccessArray` or `Graphics.RenderMeshInstanced` per `rendering.md`), simulated purely by the Burst IDM + Spline LUT job.
  - **LOD 2 (`350–700 m`, max `112` vehicles):** Pure data simulation in `NativeArray` (`RoadPosition`, `Speed`, `LaneId`) with zero GameObject overhead; at night (`REF-06`), optionally feeds a single `Graphics.RenderMeshInstanced` headlight/taillight emissive billboard batch so distant highway traffic glows organically.
- **Spawn/Despawn Recycling & Race Isolation:**
  - Vehicles exiting `700 m` behind/outside the active ring are recycled seamlessly onto incoming lanes `350–650 m` ahead of the player (outside camera frustum).
  - Entering `CircuitRaceMode` (`REF-05`) cleanly returns civilian traffic to the pool and switches `TrafficDirector` to **Race AI mode** (7–15 opponent bikes/cars running the same Burst spline-LUT infrastructure with overtaking & rubber-banding curves loaded from `ScriptableObject`/JSON).

### Architecture Diagram

```text
  [Player Velocity Anchor] ──▶ WorldStreamingCoordinator (850m Load / 1150m Unload)
                                     │ (Async Addressables + try/catch)
                                     ▼
                       Chunk Additive Scenes + HLOD Proxies
                                     │ (Registers Baked Spline LUT Slice)
                                     ▼
                       RoadNetworkRegistry (NativeArray<SplineSampleNode>)
                                     │
                                     ▼
  ┌─────────────────── TrafficDirector (<= 2.0 ms/frame Budget) ───────────────────┐
  │ 1. JunctionSignalSystem (Main Thread, ~0.02 ms)                                │
  │ 2. RaycastCommand.ScheduleBatch (LOD 0 only, <= 24 rays, Worker Threads)       │
  │ 3. [BurstCompile] TrafficIdmJob : IJobParallelFor (200 agents, Worker Threads) │
  │    └── Reads Baked Spline LUT + RaycastHit results + TrafficProfileSO data     │
  │ 4. Spatial LOD Assignment + Pooled Prefab / RenderMeshInstanced Sync           │
  └────────────────────────────────────────────────────────────────────────────────┘
```

### Key Interfaces

```csharp
namespace MotoVerse.World {
    public interface IWorldStreamingService {
        bool IsChunkLoaded(string chunkKey);
        int ActiveChunkCount { get; }
        void SetFocusTransform(UnityEngine.Transform focus);
        System.Threading.Tasks.Task PreloadRegionAsync(string regionTag, System.Threading.CancellationToken ct);
    }
}

namespace MotoVerse.Traffic {
    public enum TrafficSimulationMode { Disabled, OpenWorldCivilian, CircuitRaceGrid }

    public interface ITrafficDirector {
        TrafficSimulationMode Mode { get; }
        void SetMode(TrafficSimulationMode mode, TrafficProfileSO profile);
        void ClearAllVehicles(); // Returns all pooled LOD 0/1 views immediately
    }
}
```

### Implementation Guidelines
- **Must** wrap all `Addressables.LoadSceneAsync` / `LoadAssetAsync` calls in `try/catch` blocks (`breaking-changes.md` Unity 6.2+ exception behavior) and track every `AsyncOperationHandle` so `UnloadSceneAsync` / `Release` is guaranteed on unload/shutdown (`addressables.md`).
- **Must never** use `Resources.Load()` or `GameObject.Instantiate` / `Destroy` per traffic spawn (`deprecated-apis.md`, `engine-code.md`); all traffic vehicles must use pre-warmed pools (`PrefabPool`).
- **Must** keep `TrafficIdmJob` strictly unmanaged (`[BurstCompile]`, `Unity.Mathematics`, `NativeArray` with `Allocator.Persistent` disposed on shutdown — zero managed references per `dots-entities.md`).
- **Must** load all AI parameters (IDM desired time headway, min gap, max accel/decel, lane-change aggression, LOD distances, junction timers) from `TrafficProfileSO` / `snake_case` JSON (`ai-code.md`, `data-files.md`).
- **Must** implement `#if UNITY_EDITOR || DEVELOPMENT_BUILD` gizmo/debug overlays drawing active spline lanes, vehicle LOD tiers, and IDM braking targets (`ai-code.md`, `current-best-practices.md`).

## Alternatives Considered

### Alternative 1: Full DOTS / Entities ECS (`com.unity.entities` + Entities Graphics)
- **Description:** Convert all world geometry, traffic vehicles, and road graphs into ECS SubScenes, `IComponentData`, `ISystem`, and `Entities.Graphics` renderers (`dots-entities.md`).
- **Pros:**
  - Scales effortlessly to `5,000+` simultaneous entities.
  - SubScene streaming integrates natively with `Entities` memory chunks.
- **Cons:**
  - **High Pipeline & Interop Friction:** Mixing MonoBehaviour player motorcycle physics (`ADR-002`), `AnimationRigging` rider IK, `Cinemachine 3`, `Shader Graph` wet-road passes, and `Entities.Graphics` hybrid baking introduces substantial tooling complexity, duplicate shader/material maintenance, and post-cutoff `Entities 1.3` migration risk (`VERSION.md` HIGH risk).
  - **Overkill for Entity Count:** Open-world traffic needs ~150–200 simultaneous active vehicles (`REF-03`), which `IJobParallelFor` + Burst handles in `< 0.5 ms` without full ECS conversion.
- **Estimated Effort:** +4–6 weeks of ECS/Hybrid SubScene pipeline setup and debugging.
- **Rejection Reason:** `dots-entities.md` explicitly advises against full DOTS when entity counts are moderate and heavy `UnityEngine` API interop is required.

### Alternative 2: Monolithic Single-Scene World + Standard MonoBehaviour / `NavMeshAgent` Traffic
- **Description:** Keep City, Mountain, and Circuit in one Unity scene and drive cars via `MonoBehaviour.Update()` with Unity `NavMeshAgent` or per-car `Physics.Raycast` calls.
- **Pros:**
  - Simplest initial authoring in Editor; zero Addressables scene partitioning.
- **Cons:**
  - **Breaks Memory Caps:** Loading all 3 biomes simultaneously exceeds `6,144 MB` VRAM / `10,240 MB` RAM on 16 GB RAM / 8 GB VRAM hardware.
  - **Breaks 2 ms AI Budget:** 150+ `MonoBehaviour` `Update()` calls with `NavMeshAgent` pathing and individual raycasts quickly exceed `2.0 ms` on main thread and generate GC/PhysX overhead.
- **Estimated Effort:** Low upfront, severe late-project unshippable memory/frame-rate crisis.
- **Rejection Reason:** Violates `project.yaml` VRAM/RAM/AI budgets and `ai-code.md`.

## Consequences

### Positive
- Keeps VRAM within **`6,144 MB`** and RAM within **`10,240 MB`** while preserving uninterrupted riding across all 3 biomes.
- Keeps Traffic AI strictly under **`2.0 ms/frame`** (expected `~0.4–0.9 ms` including job scheduling, batched raycasts, and LOD 0/1 transform sync) by leveraging i7-12700H worker threads via Burst.
- Clean separation between authoring (`com.unity.splines` in Editor) and runtime execution (zero-alloc `NativeArray` LUTs).

### Negative
- **Chunk Boundary Authoring Discipline:** Level designers must respect chunk seam rules (shared road anchor transforms, lightmap/reflection-probe seam blending, and `HLOD` proxy generation) so biome transitions have no visible pop-in.
- **Unity 6.3 `com.unity.splines` API Verification Pending:** Exact baker helper calls must be verified once Unity 6.3 LTS is installed (`PLUGINS.md`).

### Neutral
- Requires an Editor validation tool (`MotoVerse.Editor`) to check chunk asset sizes, Addressables labels, and baked spline connectivity before builds.

## Risks

- **Async Chunk Activation Frame Hitch (`> 16.6 ms`):** Instantiating dense Metropolitan City prefabs on scene activation can spike a single frame. *Mitigation:* Enable Unity's `Application.backgroundLoadingPriority = ThreadPriority.BelowNormal` / `asyncUploadTimeSlice`, bake static meshes cleanly for GPU Resident Drawer, limit to 1 chunk activation per frame, and keep traffic prefabs in a persistent pre-warmed pool rather than inside chunk scenes.
- **Addressables Handle Leaks Causing OOM Over Long Sessions:** Unreleased handles prevent VRAM/RAM reclamation (`addressables.md`). *Mitigation:* Centralize all chunk loads inside `WorldStreamingCoordinator` and audit with Addressables Event Viewer during automated 30-minute soak tests (`soak-test`).
- **Traffic Deadlocks at Complex City Intersections (`REF-03`):** Spline lane graphs can gridlock if opposing left-turns block boxes. *Mitigation:* Keep intersection light phases explicitly modeled in `SignalGroupId` and enforce anti-gridlock box-clear checks in `TrafficIdmJob`.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `game-concept.md` (Pillar 2) & `REF-03/04/05` | Seamless road-connected City, Mountain, and Circuit within `6 GB VRAM / 10 GB RAM` | Addressables additive chunk ring (`850m/1150m` hysteresis) + persistent macro horizon + HLODs. |
| `project.yaml` & `ai-code.md` | Traffic AI `<= 2.0 ms/frame` CPU budget, data-driven & debuggable | Burst `IJobParallelFor` IDM over baked spline LUTs + 3-tier Spatial-LOD + `TrafficProfileSO` + debug gizmos. |
| `game-concept.md` (`REF-05`) | Zero-traffic sanctioned Circuit races with AI opponents | `ITrafficDirector.SetMode(CircuitRaceGrid)` pools civilian traffic and reuses spline LUT runner for race grid. |

## Performance Implications
- **CPU:** Traffic simulation (`200` agents) runs predominantly on i7-12700H worker threads (`~0.2–0.4 ms` Burst job + `~0.3–0.5 ms` main-thread LOD 0/1 sync & `RaycastCommand` setup = **`< 1.0 ms` total**, comfortably inside the `2.0 ms` ceiling). Streaming distance checks run staggered every `10` frames (`< 0.05 ms`).
- **Memory:** Peak active world resident footprint bounded to `~4–6` loaded `400m` chunks + persistent horizon + `88` pooled visual vehicles, staying within `6,144 MB` VRAM and `10,240 MB` RAM.
- **Load Time:** Initial boot loads only `00_PersistentWorld` + starting chunk (`< 3–5s` on SSD).

## Migration Plan
Greenfield project: build `WorldStreamingCoordinator` and `RoadSplineBaker` during Phase 2/4 greyboxing on a 3-chunk test corridor (`City -> Tunnel -> Circuit`), verify `Addressables` Event Viewer clean release, then scale to full biome chunks and Phase 5 Traffic AI.

**Rollback plan:** If chunk boundaries cause persistent pop-in along high-speed mountain vistas (`REF-04`), shift from `400m` uniform grid squares to coarser **3-Zone Macro Additive Scenes** (`Region_City`, `Region_Mountain`, `Region_Circuit` + `Connector` buffer scenes) loaded two-at-a-time via Addressables, trading slightly higher RAM (still within `10 GB` if texture mipmap streaming is active) for simpler seam management.

## Validation Criteria
1. Unity Profiler `AI` marker group (TrafficDirector + Burst jobs + RaycastCommand + sync) averages **<= 1.5 ms** and never exceeds **2.0 ms** over a 5-minute Metropolitan City rush-hour soak.
2. Addressables Event Viewer shows **zero** orphaned/unreleased `AsyncOperationHandle`s after traversing City -> Mountain -> Circuit -> City 5 times.
3. Memory Profiler stays **<= 6,144 MB** VRAM and **<= 10,240 MB** RAM throughout the full traversal soak test.
4. Zero `Resources.Load` calls or runtime `Instantiate`/`Destroy` calls in `MotoVerse.World` and `MotoVerse.Traffic`.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-001-rendering-pipeline-urp.md](file:///E:/MOTO-VERSE/docs/architecture/adr-001-rendering-pipeline-urp.md)
- [adr-002-motorcycle-physics-simulation.md](file:///E:/MOTO-VERSE/docs/architecture/adr-002-motorcycle-physics-simulation.md)
- [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md)
- [PHASE_0_HARDWARE_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md)
