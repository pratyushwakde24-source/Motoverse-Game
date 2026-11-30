# Road & World Streaming

> **Status**: Designed
> **Author**: Game Designer & Level Designer Agents
> **Last Updated**: 2026-11-12
> **Last Verified**: 2026-11-12
> **Implements Pillar**: Seamless Biome-to-Apex Continuity (`game-concept.md` Pillar 2)

---

## Summary

The Road & World Streaming system provides the continuous, road-linked open world of *MOTO VERSE*—seamlessly connecting **Region A (Metropolitan City)**, **Region C (Mountain Highways)**, and **Region G (Sunset Racing Circuit)** in Unity 6.3 LTS (URP) within strict **`6,144 MB` VRAM** and **`10,240 MB` RAM** caps. It combines **Addressables additive scene chunk streaming** with a velocity-biased hysteresis ring (`850 m` load / `1,150 m` unload), a persistent `00_PersistentWorld` macro horizon, **HLOD** distance proxies, **floating-origin rebasing**, **baked `com.unity.splines` Burst-safe LUTs (`NativeArray<SplineSampleNode>`)**, **`SurfaceContactSample`** friction/surface queries, and **crash-respawn spline projection**.

> **Quick reference** — Layer: `Foundation` · Priority: `MVP` · Key deps: `None` *(Foundation layer; provides `IRoadNetworkQuery`, `ISurfaceConditionProvider`, and `IWorldStreamingService` to Physics, Traffic AI, Weather, Audio, and Missions)*

---

## Overview

*MOTO VERSE* rejects isolated menu-launched tracks in favor of one physically contiguous world where a rider can leave a downtown glass boulevard (`REF-03`), climb through granite rock tunnels and across concrete arch bridges (`REF-04`), and enter the pit lane of an international motorsport circuit (`REF-05`) without loading screens. Loading all three detailed biomes simultaneously would exceed the target 8 GB VRAM / 16 GB RAM PC hardware ceiling (`project.yaml`). To sustain a locked `1080p @ 60 FPS` (`16.6 ms` frame budget) even at `280 km/h` (`77.78 m/s`), the world is partitioned into `400 m × 400 m` Addressable additive scene chunks (and corridor-aligned highway cells) streamed asynchronously around a velocity-biased look-ahead anchor, backed by persistent macro-horizon landmarks and lightweight HLOD proxies. Every road, FIA kerb, tunnel, and shoulder is authored with `com.unity.splines` and baked into contiguous `NativeArray<SplineSampleNode>` lookup tables so Motorcycle Physics, Traffic AI, Audio, and Crash Recovery query road geometry and surface conditions with zero heap allocations.

---

## Player Fantasy

When traversing the world of *MOTO VERSE*, the player should feel **unbroken geographical freedom and high-speed horizon anticipation** (MDA Aesthetics: **Discovery**, **Sensation**, **Submission**, **Challenge**):

- **Horizon Continuity (Discovery & Sensation):** Seeing distant snow-capped alpine peaks framed between downtown glass skyscrapers (`REF-03`), then actually riding out onto the highway, plunging through a warm amber-lit rock tunnel (`REF-04`), and emerging above a turquoise gorge river with zero loading fades.
- **Speed-First Spatial Readability (Challenge & Flow):** Reading sweeping corner arcs, yellow chevron signs, FIA red-and-white kerbs (`REF-05`), and wet-asphalt reflection pools (`REF-06`) 3–5 seconds ahead at `200+ km/h` without pop-in, frame hitches, or floating precision jitter.
- **Effortless Recovery (Submission & Competence):** When a misjudged hairpin or wet puddle (`REF-06`) ends in a crash, snapping cleanly back onto the nearest safe road lane edge within `< 1.8 s` so momentum and flow resume immediately.

---

## Biome Corridor Layout Diagrams & Spatial Design

> **Spatial Standard (`level-designer.md`):** Macro layout is handcrafted for sightlines, pacing, and driving flow (`game-concept.md`). No procedural terrain/city generation.

### Macro World Topology & Biome Connectors

```text
  ┌───────────────────────────────────────────────────────────────────────────────────┐
  │                       00_PersistentWorld (Macro Horizon Backdrop)                 │
  │   Distant Snow-Capped Alpine Range (North/West) · Distant Skyline Silhouettes     │
  └───────────────────────────────────────────────────────────────────────────────────┘

   [NORTH-WEST: REGION C — MOUNTAIN HIGHWAYS] (REF-04)
   Elev: +120m to +640m · 2-Lane Cliffside Pass · Granite Tunnels · Arch Bridge
        │
        ├──(Connector C-A: 1.8 km Coastal/Foothill Expressway, 3-Lane Divided)
        ▼
   [SOUTH-WEST: REGION A — METROPOLITAN CITY] (REF-03, REF-06)
   Elev: +0m to +35m · 4–6 Lane Boulevards · Skybridge · Retail Grid · Neon Night Rain
        │
        ├──(Connector A-G: 1.4 km Waterfront Ring Road & Pit Tunnel Approach)
        ▼
   [SOUTH-EAST: REGION G — SUNSET RACING CIRCUIT] (REF-01, REF-05)
   Elev: +5m to +48m · 4.6 km Closed FIA Loop · Pit Lane (01/02) · Start Gantry
        │
        └──(Connector G-C: 2.2 km Canyon Switchback Access Road back to Mountain)
```

### Region A: Metropolitan City Corridor (`REF-03`, `REF-06`)

- **Grid & Chunk Partition:** `4 × 4` core urban grid of `400 m × 400 m` chunks (`Chunk_City_00_00` through `Chunk_City_03_03`, `1.6 km × 1.6 km` dense downtown) plus `2` highway approach cells.
- **Sightlines & Leading Elements:** North-south main boulevard (`32 m` wide, 6 lanes) aligns directly toward the distant snow-capped peaks in `00_PersistentWorld` (`REF-03`), spanned mid-corridor by the **Elevated Glass Pedestrian Skybridge** (`Chunk_City_01_02`) and flanked by `"RIDE EXPLORE RACE"` streetlight banners and the `"MOTO VERSE"` animated billboard.
- **Pacing & Chokepoints:** Long `400–600 m` straightaways (`200+ km/h` sprints) alternate with `90°` signalized intersections (`REF-06` wet-night hazard zones) and sweeping elevated highway on-ramps leading to Connector C-A and Connector A-G.
- **Optional Paths:** Parallel narrow service alleys and waterfront promenade shortcuts for `City Ride` checkpoint routing and exploration.

```text
       (To Connector C-A: Mountain Foothills ▲)
                      │  │
   ┌──────────────────┼──┼──────────────────┐
   │  Retail Grid     │  │   Downtown Core  │  N
   │  4-Lane Ave ─────┼──┼─── 4-Lane Ave    │  ▲
   │                  │  │   [MOTO VERSE    │  │
   │  [Glass          │  │    Billboard]    │
   │   Skybridge] ════╪══╪════ (Landmark)   │
   │                  │  │                  │
   │  Crosswalk /     │  │   Wet-Night      │
   │  Signal Node ────┼──┼── Intersection   │
   │  (REF-03)        │  │   (REF-06)       │
   └──────────────────┼──┼──────────────────┘
                      │  │
       (To Connector A-G: Waterfront Ring ▼)
```

### Region C: Mountain Highways, Tunnels & Arch Bridge (`REF-04`)

- **Corridor Cell Partition:** Corridor-aligned `400 m × 400 m` cells following the alpine pass (`Chunk_Mtn_00` through `Chunk_Mtn_11`, `~4.8 km` primary loop + `1.2 km` ridge spur).
- **Sightlines & Leading Elements:** Sweeping clothoid two-lane asphalt (`9.5 m` total width + `1.5 m` `GravelShoulder` pull-offs), double-yellow centerlines, galvanized W-beam guardrails with yellow reflector tabs, and yellow chevron curve boards (`25–35 m` spacing on blind bends).
- **Signature Landmarks & Transitions:**
  1. **Granite Rock-Cut Arched Tunnel (`Chunk_Mtn_04`, `320 m` length):** Overhead green `▼` lane-open arrows, warm `3000K` sodium interior lighting, `ConcreteTunnel` surface ID, rain occlusion (`wetness = 0.0` inside), and tunnel acoustic reverb trigger.
  2. **Multi-Tier Waterfall & Gorge (`Chunk_Mtn_06`):** Mist spray VFX + crosswind gust volume (`ISurfaceConditionProvider.WindVector`).
  3. **Concrete Arch Bridge (`Chunk_Mtn_07`, `240 m` span):** Spans turquoise mountain river with open cliff vista toward the Alpine Ridge Village and radio tower (`Chunk_Mtn_09`).
- **Pacing:** Sawtooth intensity—fast flowing sweepers (`130–160 km/h`) → tight `45°` blind hairpins (`55–75 km/h`) → tunnel compression/release → scenic bridge straightaway.

```text
  [Connector C-A] ──▶ Sweeping Foothill S-Bends (140 km/h)
                            │
                            ▼
                 ╔═════════════════════╗
                 ║  GRANITE ROCK       ║  320m · ConcreteTunnel
                 ║  ARCHED TUNNEL      ║  3000K Amber Lights + Green ▼
                 ╚═════════════════════╝
                            │
                            ▼ (Sudden Alpine Gorge Exposure)
             [Waterfall Spray & Crosswind Zone]
                            │
                            ▼
          ═══════╦═════════════════════╦═══════  240m Concrete Arch Bridge
                 ║  Turquoise River    ║         over Gorge
          ═══════╩═════════════════════╩═══════
                            │
                            ▼
           Tight Cliffside Hairpins (Chevron Signs) ──▶ [Alpine Ridge Village] ──▶ [Connector G-C]
```

### Region G: Sunset Racing Circuit & Connectors (`REF-01`, `REF-05`)

- **Corridor Cell Partition:** `3 × 3` circuit cluster (`Chunk_Circ_00_00` through `Chunk_Circ_02_02`, `1.2 km × 1.2 km` footprint housing a `4.6 km` FIA-grade circuit).
- **Sightlines & Leading Elements:** `750 m` Pit Straight framed by the 2-story Pit Lane complex (`01`/`02` open garage bays, VIP glass terrace, Race Control Tower), covered grandstands, and the 5-light Start/Finish Gantry (`REF-05`). Corners marked by `CircuitKerb` red-and-white stepped apexes, rubber braking streaks, and stacked tyre barriers.
- **Free-Roam Integration:** A gated/open **Pit-Exit Access Ramp** connects Region G directly to Connector A-G (City) and Connector G-C (Mountain). Entering an active `CircuitRaceMode` closes the access gate with FIA barriers and switches `ITrafficDirector` to `CircuitRaceGrid` (`ADR-003`).

```text
                 ┌─────────── Turn 1 (Hard Braking, FIA Kerbs) ──────────┐
                 │                                                       │
     [Pit Entry] ▼                                                       ▲ [Turn 4 Sweeper]
   ┌─────────────┴───────────────────────────────────────────────────────┴─────────────┐
   │  [Pit Bays 01/02 & 3D Garage]   ═══ PIT LANE ═══                                  │
   │ ═══════════════════════ START/FINISH GANTRY (750m Straight) ═════════════════════ │
   │                         [Covered Grandstands]                                     │
   └─────────────┬─────────────────────────────────────────────────────────────────────┘
                 │ (Pit-Exit Access Ramp)
                 ▼
       [Connector A-G] ◀──(1.4 km Ring Road)──▶ [Region A: City]
```

---

## Detailed Design

### Core Rules

1. **Three-Tier Scene & Streaming Topology (`ADR-003`):**
   - **`00_PersistentWorld` (Always Loaded):** Houses global `WeatherManager`, directional sun/moon lighting, skybox, the **Macro Horizon Backdrop** (distant snow-capped mountain range + distant city skyline proxy visible across biomes), Player Motorcycle, `WorldStreamingCoordinator`, `RoadNetworkRegistry`, and pre-warmed `TrafficDirector` object pools.
   - **`Chunk_[Region]_[GridX]_[GridZ]` (Addressables Additive Scenes):** `400 m × 400 m` grid cells in Region A/G and corridor-aligned `400 m × 400 m` cells in Region C, organized into Addressables Groups: `World_City`, `World_Mountain`, `World_Circuit`, and `World_SharedProps` (shared trim sheets, streetlights, barriers, road textures).
   - **`HLOD_[Region]_[Cluster]` (Always-Resident Lightweight Proxies):** Merged low-poly exterior building masses, cliff silhouettes, and continuous road-ribbon proxies (`< 1,500` tris per cluster) kept resident for unloaded chunks beyond `R_load` so `250+ km/h` highway sightlines never expose void holes. When a detail `Chunk_*` activates, its matching `HLOD_*` proxy toggles inactive cleanly; when the chunk unloads, the HLOD proxy re-enables.

2. **Velocity-Biased Hysteresis Ring & Unity 6.2+ Handle Lifecycle:**
   - Every `10` frames (`~0.167 s` at `60 FPS`, `< 0.05 ms` CPU), `WorldStreamingCoordinator` computes a velocity-biased look-ahead anchor `P_anchor` up to `150 m` ahead of the player.
   - Any chunk whose XZ AABB distance to `P_anchor` is `<= R_load` (`850 m`) is queued for `Addressables.LoadSceneAsync(key, LoadSceneMode.Additive, activateOnLoad: false)`.
   - Any loaded chunk whose XZ AABB distance to `P_anchor` exceeds `R_unload` (`1,150 m`) is queued for `Addressables.UnloadSceneAsync(handle)`. The `300 m` hysteresis band (`1,150 - 850 = 300 m`) prevents load/unload thrashing when cornering or reversing near a cell border.
   - **Activation Pacing:** Maximum **`1` async chunk activation per frame** (sorted closest-to-player first) to prevent main-thread `> 16.6 ms` instantiation hitches. `Application.backgroundLoadingPriority` is set to `ThreadPriority.BelowNormal` during active riding.
   - **Unity 6.2+ Exception-Safe Handle Lifecycle:** Because Unity 6.2+ Addressables throws exceptions on load failure instead of returning `null`, every `LoadSceneAsync` / `LoadAssetAsync` call is wrapped in `try/catch` and every active `AsyncOperationHandle<SceneInstance>` is tracked in `Dictionary<string, AsyncOperationHandle<SceneInstance>>` for deterministic `UnloadSceneAsync` and `Addressables.Release` cleanup. Zero `Resources.Load()` calls are permitted.

3. **Floating-Origin Rebasing (`>= 2,000 m` Threshold):**
   - To prevent single-precision `float32` vertex, shadow-cascade, and tyre-raycast jitter at distances far from `(0, 0, 0)`, `FloatingOriginManager` monitors the player's XZ radial distance `r_origin`.
   - Whenever `r_origin > R_rebase` (`2,000 m`) while the player is not inside a blocking modal transition, `FloatingOriginManager` executes a **chunk-grid-quantized shift** (`S_grid = 400.0 m`) on the root transforms of all loaded additive chunk scenes, persistent world props, active pooled traffic vehicles, and the player motorcycle—without moving relative spacing.
   - Immediately after shifting transforms:
     1. `Physics.SyncTransforms()` is invoked once to synchronize PhysX broadphase bounds.
     2. `RoadNetworkRegistry` updates its `double3` world-origin offset (`WorldOriginOffset`) so Burst spline queries convert between Unity local space and true world space seamlessly.
     3. Active Cinemachine camera damping/history and VFX Graph particle systems receive the delta shift (`OnOriginRebased(Vector3 delta)`) so trails, rain streaks, and chase cameras do not smear for a single frame.

4. **Baked `com.unity.splines` Burst-Safe Road Network (`RoadSplineBaker` & `RoadNetworkRegistry`):**
   - Designers author all roads, multi-lane avenues, highway merges, circuit racing lines, pit lanes, and off-road shoulders in Editor using `com.unity.splines` (`SplineContainer`) plus lane/surface metadata components (`RoadSplineMetadata`).
   - At Editor/build time, `RoadSplineBaker` samples each spline at fixed arc-length intervals (`ds_lut = 2.0 m`) into a serializable binary blob / `ScriptableObject` (`BakedRoadChunkData`) containing blittable `SplineSampleNode` structs:
     - `float3 Position` (chunk-local), `float3 Tangent`, `float3 Normal` (road banking/camber normal), `float Width`, `float SpeedLimitMs`, `SurfaceTypeId SurfaceId`, `int NextLaneIndex`, `int LeftAdjacentLaneId`, `int RightAdjacentLaneId`, `int SignalGroupId`, `byte Flags` (e.g., `IsTunnel`, `IsPitLane`, `IsOneWay`, `IsRespawnSafe`).
   - When a chunk activates, `RoadNetworkRegistry` copies that chunk's `SplineSampleNode` slice into persistent `NativeList<SplineSampleNode>` / spatial hash buckets (`Allocator.Persistent`, disposed cleanly on shutdown). Runtime Burst jobs (`TrafficIdmJob`) and `IRoadNetworkQuery` never touch managed `SplineContainer` objects.

5. **Surface Material & Condition Contract (`SurfaceContactSample` & `ISurfaceConditionProvider`):**
   - Every drivable collider carries a lightweight `SurfaceMaterialTag` component (or physics material ID lookup) mapped to the 5 canonical `SurfaceTypeId` values consumed by `Motorcycle Physics` (`motorcycle-physics-gdd.md`) and `Audio System`:

| `SurfaceTypeId` | Biome Context | Base Dry Friction (`mu_road`) | Micro-Bump Amplitude (`bumpHeight`) | Wetness Behavior (`_WorldWetness`) | Audio / VFX Tag |
| :--- | :--- | :---: | :---: | :--- | :--- |
| **`Asphalt`** | City avenues, Mountain highways, Circuit track (`REF-03/04/05`) | `1.00` | `0.002 m` | Scales smoothly with global `roadWetness` (`0.65×–0.78×` via tyre compound) | Standard tyre hum / dry scrub |
| **`WetPuddle`** | City wheel-ruts & intersection depressions (`REF-06`) | `0.95` *(dry)* / `0.58` *(deep)* | `0.004 m` | High specular (`Smoothness 0.95`); triggers speed-dependent hydroplaning above `v_hydro` | Water splash wake + hydro-hiss |
| **`CircuitKerb`** | Red-and-white stepped FIA apex kerbs (`REF-01`, `REF-05`) | `0.92` | `0.018 m` *(rumble ribs)* | Slightly slicker when wet (`0.85×` base); induces rhythmic suspension chatter | High-frequency kerb rumble thrum |
| **`ConcreteTunnel`** | Region C granite tunnel roadway (`REF-04`) | `0.96` | `0.003 m` | **Rain-occluded** (`localWetness = min(0.15, globalWetness * 0.2)`) | Concrete tyre slap + tunnel reverb |
| **`GravelShoulder`** | Mountain pass pull-offs & circuit run-off (`REF-04`) | `0.68` | `0.025 m` *(loose stones)* | Muddy compliance (`0.60×`); Adventure Touring tyres lose less grip than Slicks | Gravel crunch + dust/pebble spray |

   - **`ISurfaceConditionProvider` (Cycle-Breaking Contract):** Registered on `Road & World Streaming` at Foundation layer. In MVP, returns `RoadWetness = 0.0f` and `WindVector = float3.zero`. When `Weather & Day/Night` is active, it writes global `RoadWetness` (`0.0–1.0`) and localized gorge `WindVector` into the provider; `RoadNetworkRegistry` modulates `localWetness` inside `IsTunnel` volumes and `WetPuddle` trigger zones before returning `SurfaceContactSample` to Physics and Audio.

6. **Crash-Respawn Spline Projection (`IRoadNetworkQuery`):**
   - When `Motorcycle Physics` enters `Crashed` (`motorcycle-physics-gdd.md`) or falls out-of-bounds (`y < y_kill_floor`), `IRoadNetworkQuery.ProjectToNearestSafeNode(float3 worldPos)` queries the spatial hash of `SplineSampleNode` entries flagged `IsRespawnSafe == true`.
   - It interpolates the closest point along the spline segment, offsets laterally to the **rightmost safe riding lane edge** (`+0.5 * laneWidth`, clear of oncoming traffic centerlines and guardrails), aligns heading to `Tangent`, checks a `2.5 m` sphere clearance against active LOD 0 traffic vehicles (stepping backward `10 m` along the spline if occupied), and returns the safe `RespawnPose` within the `< 1.8 s` recovery window.

### States and Transitions

| Chunk / Coordinator State | Entry Condition | Exit Condition | Behavior |
| :--- | :--- | :--- | :--- |
| **Unloaded (HLOD Active)** | `D_chunk > R_unload` (`1,150 m`) or initial boot outside range | `D_chunk <= R_load` (`850 m`) | Scene unloaded; `AsyncOperationHandle` released; lightweight `HLOD_*` proxy mesh visible. |
| **Loading (Async)** | `D_chunk <= R_load` and not in dictionary | `LoadSceneAsync` completes (success or exception) | Background async I/O (`activateOnLoad: false`); wrapped in `try/catch`; handle stored in tracking dictionary. |
| **QueuedForActivation** | `LoadSceneAsync` succeeded; waiting for 1/frame activation slot | Selected as closest-to-player queued chunk on current frame | Paced at max `1` `SceneInstance.ActivateAsync()` per frame to prevent `> 16.6 ms` frame spikes. |
| **Active (Detail Loaded)** | `ActivateAsync()` complete | `D_chunk > R_unload` (`1,150 m`) | Full chunk geometry, colliders, and `BakedRoadChunkData` spline slice registered; matching `HLOD_*` proxy disabled. |
| **Unloading** | `D_chunk > R_unload` | `UnloadSceneAsync` completes | Unregisters chunk's spline slice from `RoadNetworkRegistry`, re-enables `HLOD_*` proxy, awaits `UnloadSceneAsync`, removes handle. |
| **FastTravelPreload** | `PreloadRegionAsync(regionTag)` invoked | Target chunk + immediate neighbors (`<= R_load`) active | Pauses gameplay behind transition fade, flushes distant chunks, awaits target region load, rebases origin to `(0,0,0)` at destination. |

### Interactions with Other Systems

| Connected System | Direction | Interface & Data Contract | Responsibility |
| :--- | :--- | :--- | :--- |
| **Motorcycle Physics** | World → Physics | `SurfaceContactSample` (`surfaceId`, `muRoadType`, `bumpHeight`, `bankingNormal`, `isPitLaneSpeedLimited`) + `RespawnPose` | Provides road colliders, surface friction/bump data, and crash-respawn spline projection. |
| **Weather & Day/Night** | Weather → World *(via `ISurfaceConditionProvider`)* | `SetGlobalWetness(float 0..1)`, `SetGorgeWind(float3)` | World masks wetness inside tunnels (`ConcreteTunnel`) and amplifies it in `WetPuddle` zones. |
| **Traffic AI** | World → Traffic | `NativeArray<SplineSampleNode>` slices via `RoadNetworkRegistry` | Supplies lane positions, tangents, speed limits, adjacent lane IDs, and signal group IDs for Burst IDM jobs. |
| **Mission & Race Modes** | World ↔ Missions | `IRoadNetworkQuery`, `IWorldStreamingService.PreloadRegionAsync`, Pit-Gate toggle | Supplies circuit/expedition spline progress, fast-travel preloading, and closes Region G access gates during races. |
| **Audio System** | World → Audio | `SurfaceTypeId`, `IsInTunnel`, `TunnelDepth01` | Drives tyre surface SFX (`Asphalt`, `WetPuddle`, `CircuitKerb`, `GravelShoulder`) and tunnel acoustic reverb snapshots. |
| **UI Toolkit HUD/Menus** | World → UI | `IRoadNetworkQuery` (road spline polyline for minimap, speed limit, region name) | Renders top-left/bottom-left minimap road ribbons and region transition toasts. |

```csharp
namespace MotoVerse.World {
    public enum SurfaceTypeId : byte {
        Asphalt = 0,
        WetPuddle = 1,
        CircuitKerb = 2,
        ConcreteTunnel = 3,
        GravelShoulder = 4
    }

    public struct SurfaceContactSample {
        public SurfaceTypeId SurfaceId;
        public float MuRoadType;
        public float BumpHeight;
        public Unity.Mathematics.float3 BankingNormal;
        public float LocalWetness;
        public bool IsPitLaneSpeedLimited;
    }

    public interface ISurfaceConditionProvider {
        float GlobalRoadWetness { get; }
        Unity.Mathematics.float3 GetWindAtPosition(Unity.Mathematics.float3 worldPos);
        void SetGlobalConditions(float roadWetness, Unity.Mathematics.float3 gorgeWind);
    }

    public interface IRoadNetworkQuery {
        bool TrySampleSurface(Unity.Mathematics.float3 position, SurfaceTypeId colliderSurface, out SurfaceContactSample sample);
        bool TryProjectToNearestSafeNode(Unity.Mathematics.float3 position, out Unity.Mathematics.float3 safePos, out Unity.Mathematics.float3 safeForward);
        bool IsPointInTunnel(Unity.Mathematics.float3 position, out float tunnelDepth01);
    }
}
```

---

## Formulas

> **Unit Convention:** All streaming, spline, and origin formulas operate in strict SI units (`m`, `s`, `m/s`, `MB`).

### 1. Velocity-Biased Look-Ahead Anchor & Hysteresis Ring

```text
v_mag          = length(v_player)
d_ahead        = clamp(v_mag * t_ahead, 0.0, d_ahead_max)
v_dir          = (v_mag > 0.5) ? (v_player / v_mag) : forward_player
P_anchor       = P_player + v_dir * d_ahead

D_chunk        = dist_XZ_AABB(P_anchor, ChunkBoundsMin, ChunkBoundsMax)

LoadTrigger    = (D_chunk <= R_load)
UnloadTrigger  = (D_chunk >  R_unload)
Delta_R        = R_unload - R_load

t_stream_avail = (R_load + d_ahead) / max(v_mag, 0.01)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `v_player` | float3 | `0.0 – 85.0 m/s` | Physics state | Player motorcycle world velocity vector |
| `t_ahead` | float | `1.5 – 3.5 s` | `StreamingConfigSO` | Look-ahead time horizon (default `2.5 s`) |
| `d_ahead_max` | float | `100.0 – 200.0 m` | `StreamingConfigSO` | Maximum forward anchor offset (default `150.0 m`) |
| `R_load` | float | `750.0 – 950.0 m` | `StreamingConfigSO` | Additive chunk load radius (default `850.0 m`) |
| `R_unload` | float | `1,050.0 – 1,300.0 m` | `StreamingConfigSO` | Additive chunk unload radius (default `1,150.0 m`) |
| `Delta_R` | float | `>= 250.0 m` | Derived | Hysteresis buffer preventing border thrashing (`300.0 m`) |

- **Worked Example (`280 km/h` Top-Speed Highway Traversal):**
  - Given `v_mag = 280 / 3.6 = 77.78 m/s`, `t_ahead = 2.5 s`, `d_ahead_max = 150.0 m`, `R_load = 850.0 m`, `R_unload = 1,150.0 m`:
  - `d_ahead = clamp(77.78 * 2.5, 0.0, 150.0) = clamp(194.45, 0.0, 150.0) = 150.0 m`.
  - `Delta_R = 1,150.0 - 850.0 = 300.0 m`.
  - Forward streaming horizon ahead of the player: `R_load + d_ahead = 850.0 + 150.0 = 1,000.0 m`.
  - Available async load + activation window before entering the chunk: `t_stream_avail = 1,000.0 / 77.78 = 12.86 s`.

### 2. Floating-Origin Quantized Rebase

```text
r_origin       = sqrt(P_player.x^2 + P_player.z^2)
ShouldRebase   = (r_origin > R_rebase)

shift_x        = -round(P_player.x / S_grid) * S_grid
shift_z        = -round(P_player.z / S_grid) * S_grid
Delta_shift    = float3(shift_x, 0.0, shift_z)

P_unity_new    = P_unity_old + Delta_shift
O_world_new    = O_world_old - double3(Delta_shift)
```

| Variable | Type | Range | Source | Description |
| :--- | :--- | :--- | :--- | :--- |
| `R_rebase` | float | `1,500.0 – 3,000.0 m` | `StreamingConfigSO` | Radial trigger distance from Unity origin (default `2,000.0 m`) |
| `S_grid` | float | `400.0 m` | `StreamingConfigSO` | Chunk grid snap size preserving shader world-UV continuity |
| `O_world` | double3 | Unbounded | `FloatingOriginManager` | Cumulative double-precision world offset (`P_true = O_world + P_unity`) |

- **Worked Example (Approaching Mountain Tunnel at `P_player = (2,140.0, 185.0, -1,620.0) m`):**
  - `r_origin = sqrt(2140^2 + (-1620)^2) = sqrt(4,579,600 + 2,624,400) = 2,684.0 m > 2,000.0 m` → Rebase triggers.
  - `shift_x = -round(2140 / 400) * 400 = -5 * 400 = -2,000.0 m`.
  - `shift_z = -round(-1620 / 400) * 400 = -(-4) * 400 = +1,600.0 m`.
  - `Delta_shift = (-2,000.0, 0.0, +1,600.0) m` → `P_unity_new = (140.0, 185.0, -20.0) m` (`r_origin_new = 141.4 m`).
  - Float32 precision error at `141.4 m` is `~0.000015 m` (`0.015 mm`), well below `0.5 mm` suspension tolerance.

### 3. Resident Memory & VRAM Budget Model

```text
M_VRAM_total   = M_VRAM_persist + M_VRAM_shared + (N_chunks * M_VRAM_chunk_avg) + M_VRAM_HLOD
M_RAM_total    = M_RAM_persist  + M_RAM_pools   + (N_chunks * M_RAM_chunk_avg)
```

| Variable | Target Cap | Expected Value | Description |
| :--- | :---: | :---: | :--- |
| `M_VRAM_persist` | `<= 1,600 MB` | `~1,250 MB` | Render targets, URP shadow atlas, half-res planar reflection, hero bike/rider, skybox |
| `M_VRAM_shared` | `<= 1,500 MB` | `~1,150 MB` | Ref-counted `World_SharedProps` (2K road/building trim sheets via Mipmap Streaming `3,072 MB` pool) |
| `N_chunks` | `<= 24` | `14 – 20` | Active `400 m × 400 m` chunks inside `R_unload = 1,150 m` |
| `M_VRAM_chunk_avg` | `<= 120 MB` | `~95 MB` | Unique lightmaps, terrain height/splat, and chunk-local meshes per cell |
| `M_VRAM_HLOD` | `<= 250 MB` | `~180 MB` | Always-resident macro horizon + HLOD cluster meshes |
| `M_VRAM_total` | **`<= 6,144 MB`** | **`~4,480 MB`** | Peak City intersection (`20` chunks: `1,250 + 1,150 + 1,900 + 180 = 4,480 MB`, `1,664 MB` headroom) |
| `M_RAM_total` | **`<= 10,240 MB`** | **`~6,850 MB`** | Engine + persistent (`2,400 MB`) + traffic/audio pools (`850 MB`) + `20` chunks (`20 * 180 MB = 3,600 MB`) |

### 4. Spline LUT Projection & Safe Crash-Respawn Offset

```text
t_seg          = clamp(dot(P_crash - P_i, T_i) / max(length(P_next - P_i), 0.01), 0.0, 1.0)
P_proj         = lerp(P_i, P_next, t_seg)
n_right        = normalize(cross(N_road, T_i))
P_respawn      = P_proj + n_right * (0.5 * W_lane - d_margin) + N_road * h_drop
```

- **Worked Example (Crash on Region C 2-Lane Mountain Pass, `W_lane = 3.75 m`, `d_margin = 0.60 m`, `h_drop = 0.08 m`):**
  - Lateral offset from centerline to safe right-lane edge: `0.5 * 3.75 - 0.60 = +1.275 m` to the right of centerline, leaving `> 1.2 m` buffer from both oncoming traffic and the galvanized W-beam guardrail.

---

## Edge Cases

| Edge Case | Condition | Exact System Behavior | Rationale |
| :--- | :--- | :--- | :--- |
| **Fast Travel / Garage Exit** | Player teleports `> 1,500 m` (e.g., City `REF-03` → Circuit Pit Bay `REF-05`) | `PreloadRegionAsync` displays a brief fade (`<= 0.5 s` UI curtain), unloads all out-of-range chunks, rebases floating origin to `(0,0,0)` at destination, loads and activates the destination chunk + immediate `1`-ring neighbors before fading in and releasing bike physics. | Prevents falling through unstreamed road colliders or watching chunks pop in around a stationary bike. |
| **`280 km/h` (`77.78 m/s`) Sustained Traversal** | Player rides Supersport at top speed across chunk borders | `d_ahead` clamps to `150.0 m`, providing `1,000.0 m` (`12.86 s`) forward load lead-time; activation cap (`1/frame`) spreads 5 newly queued chunks over `5` frames (`83 ms`), while HLODs bridge any distant silhouette until detail activates. | Eliminates frame-time spikes (`> 16.6 ms`) and void pop-in at maximum velocity. |
| **Missing / Failed Addressable Chunk Fallback** | `Addressables.LoadSceneAsync` throws an exception (corrupt bundle or missing key) | `try/catch` logs an error with chunk key, marks chunk as `Failed` (preventing infinite retry spam every 10 frames), keeps the `HLOD_*` proxy mesh + a fallback invisible road-spline safety collider ribbon active, and notifies QA telemetry. | Prevents hard crashes or falling into the void if a non-critical chunk fails to stream. |
| **Floating-Origin Rebase Mid-Air / Mid-Wheelie / Mid-Corner** | `r_origin > 2,000 m` while `Motorcycle Physics` is in `HighSpeedLean`, `Wheelie`, or `Airborne` | `Delta_shift` is applied atomically to all transforms + `Physics.SyncTransforms()` before the next `FixedUpdate` sub-step; `Rigidbody.velocity` and `angularVelocity` are preserved untouched; Cinemachine and VFX receive `OnOriginRebased(Delta_shift)`. | Guarantees zero physics impulse, lean snap, or camera whip on the rebase frame. |
| **Tunnel Wetness & Acoustic Transition (`REF-04`)** | Player rides from heavy rain (`GlobalRoadWetness = 1.0`) into `ConcreteTunnel` | `IRoadNetworkQuery.IsPointInTunnel` ramps `tunnelDepth01` over `12 m` portal transition zone, clamping `LocalWetness` down to `<= 0.15` inside the tunnel and triggering tunnel reverb + auto-exposure curve. | Matches `REF-04` dry/amber tunnel interior without abrupt binary grip or audio pops. |
| **Off-Road / Barrier-Clip Crash Recovery** | Bike tumbles off a Region C cliff or clips outside road bounds (`y < y_kill_floor`) | `ProjectToNearestSafeNode` ignores `IsTunnel`-roof/bridge-underneath false positives by filtering vertical delta (`abs(dy) < 25 m` preferred) and projects onto the nearest `IsRespawnSafe` spline node with sphere-cast traffic clearance. | Prevents respawning underneath an arch bridge or inside oncoming traffic. |

---

## Dependencies

| System | Direction | Nature of Dependency |
| :--- | :--- | :--- |
| **Motorcycle Physics** | Physics depends on World | Queries `SurfaceContactSample` (`SurfaceTypeId`, `muRoadType`, `bumpHeight`, `bankingNormal`, `LocalWetness`) and `IRoadNetworkQuery.TryProjectToNearestSafeNode` on crash. |
| **Weather & Day/Night** | Weather depends on World *(writes to `ISurfaceConditionProvider`)* | Updates global `RoadWetness` (`0.0–1.0`) and gorge `WindVector`; World masks wetness inside `ConcreteTunnel` zones. |
| **Traffic AI** | Traffic depends on World | Reads `RoadNetworkRegistry` `NativeArray<SplineSampleNode>` slices for Burst IDM lane-following, speed limits, and signal groups. |
| **Audio System** | Audio depends on World | Reads `SurfaceTypeId` for tyre/gravel/puddle SFX and `IsPointInTunnel` (`tunnelDepth01`) for acoustic reverb mixing. |
| **Mission & Race Modes** | Missions depend on World | Uses `IWorldStreamingService.PreloadRegionAsync` for event starts, `IRoadNetworkQuery` for route distance/checkpoints, and toggles Region G pit-access gates. |
| **UI Toolkit HUD/Menus** | UI depends on World | Reads baked spline polylines and active region tags for minimap rendering and region banner notifications. |

---

## Tuning Knobs

All streaming and road-query parameters are externalized to `Assets/Data/World/StreamingConfigSO.asset` and `Assets/Data/World/SurfaceFrictionTableSO.asset` (zero hardcoded constants in C#).

### Feel Knobs (Streaming Smoothness & Recovery Feel)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `t_ahead` | `StreamingConfigSO.lookAheadSeconds` | `2.5 s` | `1.5 – 3.5 s` | Earlier forward chunk loading; slightly earlier rear unload | Shorter forward buffer at high speed | Balances `1,000 m` forward horizon at `280 km/h` without starving rear view. |
| `tunnelBlendDist` | `StreamingConfigSO.tunnelPortalBlendM` | `12.0 m` | `6.0 – 20.0 m` | Smoother wetness/audio fade at tunnel portals | Snappier transition into `3000K` tunnel interior | Prevents jarring grip/reverb pop at `140 km/h` (`~0.3 s` blend). |
| `d_margin` | `StreamingConfigSO.respawnLaneMarginM` | `0.60 m` | `0.30 – 1.00 m` | Places respawned bike closer to lane center | Places bike closer to outer shoulder/kerb | Keeps respawned rider clear of oncoming traffic and guardrails. |

### Curve Knobs (Surface Friction & Texture Budgets)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `mu_puddle_deep` | `SurfaceFrictionTableSO.wetPuddleMu` | `0.58` | `0.48 – 0.70` | More forgiving rainy-night puddles | Punishing hydroplane snaps in `REF-06` intersections | Creates readable risk/reward line choice around visible puddle masks. |
| `mu_gravel` | `SurfaceFrictionTableSO.gravelShoulderMu` | `0.68` | `0.55 – 0.78` | Safer mountain shoulder pull-offs | Immediate rear slide when running wide in `REF-04` | Rewards Adventure Touring tyres while penalizing Supersport slicks off-line. |
| `ds_lut` | `StreamingConfigSO.splineBakeStepM` | `2.0 m` | `1.0 – 4.0 m` | Higher curve precision; larger LUT RAM | Lower LUT memory; faceted tight hairpins | `2.0 m` gives `< 0.02 m` chord error on tight `20 m` mountain hairpins. |

### Gate Knobs (Memory, Pacing & Precision Thresholds)

| Parameter | SO Asset & Field | Current Value | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
| :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| `R_load` / `R_unload` | `StreamingConfigSO.loadRadiusM / unloadRadiusM` | `850 / 1,150 m` | `750–950 / 1,050–1,300 m` | Greater detail draw distance; higher VRAM/RAM | Lower VRAM/RAM; HLOD transitions closer to camera | Holds `<= 20` active chunks (`~4,480 MB` VRAM) with `300 m` hysteresis. |
| `maxActivationsPerFrame` | `StreamingConfigSO.maxActivationsPerFrame` | `1` | `1 – 2` | Faster burst loading after fast travel | Eliminates multi-chunk activation spikes | Protects `16.6 ms` (`60 FPS`) frame budget during high-speed travel. |
| `R_rebase` | `StreamingConfigSO.floatingOriginThresholdM` | `2,000 m` | `1,500 – 3,000 m` | Fewer origin shifts; slightly higher float32 error | More frequent shifts; tighter float32 precision | Keeps float32 precision `< 0.25 mm` while rebasing only once every `~30–60 s`. |

---

## Visual/Audio Requirements

| Event | Visual Feedback | Audio Feedback | Priority |
| :--- | :--- | :--- | :--- |
| **Chunk / HLOD Swap** | Zero visible pop-in; matching road-ribbon silhouette and fog/lighting continuity | None (must be completely silent/seamless) | High |
| **Tunnel Portal Entry (`REF-04`)** | Auto-exposure adaptation from bright alpine sun to `3000K` warm sodium lights | Instantaneous but smooth (`0.3 s`) reverb zone engagement + tyre slap shift | High |
| **Surface Transition** | Tyre spray wake on `WetPuddle`; dust/pebble particles on `GravelShoulder` | Distinct tyre timbre per `SurfaceTypeId` (`Asphalt`, `WetPuddle`, `CircuitKerb`, `ConcreteTunnel`, `GravelShoulder`) | High |

---

## Game Feel

### Feel Reference

> Should capture the **effortless, uninterrupted continental road-flow of *Forza Horizon 5* and *Test Drive Unlimited***—where crossing from downtown avenues to alpine tunnels and sanctioned pit lanes feels like one continuous physical journey with zero loading interruptions. **Anti-reference:** NOT stuttery pop-in streaming with sudden LOD snaps or "invisible wall / menu-warped" isolated arenas.

- **Streaming Transparency:** Frame-time delta during chunk load/activation must remain `<= +2.0 ms` above baseline (`<= 16.6 ms` total) so countersteering and lean rhythm are never disrupted.
- **Respawn Flow:** Crash-to-road recovery completes in `<= 1.8 s` with the bike aligned cleanly to the road tangent at `0 km/h` (or rolling `40 km/h` in timed events if configured).

---

## UI Requirements

| Information | Display Location | Update Frequency | Condition |
| :--- | :--- | :--- | :--- |
| Road Spline Minimap Ribbon | Top-left (`REF-03/05`) or bottom-left (`REF-04`) circular minimap | `30 Hz` (camera/player-centered) | Always visible unless Clean HUD toggled |
| Region Name Banner *(optional toast)* | Top-center below compass | Event-driven on biome boundary cross | Fades out after `3.0 s` |
| Fast-Travel Loading Curtain | Full-screen dark slate fade + subtle spinner | Event-driven during `PreloadRegionAsync` | Shown only on fast-travel / garage exit |

---

## Cross-References

| This Document References | Target GDD / ADR | Specific Element Referenced | Nature |
| :--- | :--- | :--- | :--- |
| `SurfaceContactSample` & `IRoadNetworkQuery` | `design/gdd/motorcycle-physics-gdd.md` | Surface friction/bump inputs & crash respawn | Data contract |
| `ISurfaceConditionProvider` | `design/gdd/weather-day-night-gdd.md` *(planned)* | `GlobalRoadWetness` & gorge crosswind | Cycle-breaking interface |
| `SplineSampleNode` LUTs | `design/gdd/traffic-ai-gdd.md` *(planned)* | Burst IDM lane & signal graph | Data dependency |
| `ADR-003` streaming & LUT architecture | `docs/architecture/adr-003-world-streaming-and-traffic-architecture.md` | `850/1150 m` ring, Addressables `try/catch`, `NativeArray` LUTs | Architecture alignment |

---

## Acceptance Criteria

- [ ] **Memory & VRAM Budget Compliance:** Automated 30-minute soak test traversing `Region A (City) -> Connector C-A -> Region C (Mountain) -> Connector G-C -> Region G (Circuit) -> Connector A-G -> Region A` 5 times stays strictly **`<= 6,144 MB` VRAM** and **`<= 10,240 MB` RAM** (`project.yaml`) in Unity Memory Profiler.
- [ ] **Zero Addressables Handle Leaks:** Addressables Event Viewer reports **`0` orphaned/unreleased `AsyncOperationHandle`s** after completing the 5-loop multi-biome soak test and returning to main menu.
- [ ] **High-Speed Frame-Time Stability (`280 km/h`):** Riding at `280 km/h` (`77.78 m/s`) across chunk boundaries sustains `60 FPS` (`<= 16.6 ms` frame time, `<= 2,000` draw calls) with **max `1` chunk activation per frame** and zero missing road collider drops.
- [ ] **Floating-Origin Precision:** Riding `> 5,000 m` from world origin triggers `FloatingOriginManager` rebasing (`R_rebase = 2,000 m`, snapped `400 m`) with **zero** physics velocity spike, **zero** camera/VFX smear frame, and tyre contact raycast jitter `< 0.5 mm`.
- [ ] **Surface & Tunnel Decoupling:** Automated PlayMode test verifies `IRoadNetworkQuery.TrySampleSurface` returns all 5 `SurfaceTypeId` values (`Asphalt`, `WetPuddle`, `CircuitKerb`, `ConcreteTunnel`, `GravelShoulder`) and masks `LocalWetness <= 0.15` inside `ConcreteTunnel` when `GlobalRoadWetness == 1.0`.
- [ ] **Crash-Respawn Safety:** Triggering `Crashed` off-road or inside a Region C hairpin projects the bike onto a valid `IsRespawnSafe` spline node within `< 1.8 s`, clear of oncoming traffic and barriers, in `100%` of 20 test crash locations.
- [ ] **Missing Chunk Resilience:** Unit/PlayMode test simulating a failed `Addressables.LoadSceneAsync` exception verifies `try/catch` catches the error without crashing, retains the HLOD proxy, and prevents per-frame retry spam.

---

## Open Questions

1. **Exact `com.unity.splines` Baker API Surface:** Confirm exact `SplineUtility` / `NativeSpline` struct calls in Unity 6.3 LTS once `com.unity.splines` is installed (`ADR-003` verification item #3).
2. **Tunnel Reverb Blend Curve:** Coordinate with Audio System GDD (`System #6`) on whether `tunnelDepth01` uses a linear `12 m` ramp or an S-curve for `AudioMixer` snapshot weights.
