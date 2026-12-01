# MOTO-VERSE — Milestone 4.1: Production City Environment Report

> **Lead Technical & Environment Director:** Antigravity (CCGS 1.3.0 · `rigor: full` · `automation: guided`)
> **Project:** `E:\MOTO-VERSE` | **Engine:** Unity `6000.3.28f1` (6.3 LTS, URP `17.3.0`)
> **Date:** 2026-12-01

---

## 1. Completed Features & Assets Created

### 1.1 Procedural City PBR Textures (`tools/artgen/generate_city_textures.mjs`)
10 deterministic `512x512` PNGs generated under `Assets/MotoVerse/Art/Environments/City/Textures/` (`Mipmap=ON`, `StreamingMipmaps=ON`, PC `2048` `BC7`/`BC5`, Android/iOS `1024` `ASTC_6x6`/`ASTC_5x5`):
- Asphalt (`Albedo`, `Normal`, `MaskMap` with puddle porosity in `B`)
- Sidewalk concrete (`Albedo`, `Normal`)
- Skyscraper glass curtain-wall (`Albedo`, `MaskMap`, `Emission` lit office windows)
- Ground-floor storefront (`Albedo`, `Emission` neon signage & shopfronts)

### 1.2 City URP Materials & Modular Prefabs (`CityEnvironmentAssetBuilder.cs`)
- **16 Instanced URP Materials (`Assets/MotoVerse/Materials/City/`):** `Mat_City_Asphalt`, `Mat_City_WetAsphalt`, `Mat_City_Sidewalk`, `Mat_City_Kerb`, `Mat_City_LaneMarking`, `Mat_City_GlassTower`, `Mat_City_ConcreteTower`, `Mat_City_Storefront_Lit`, `Mat_City_Skybridge_Glass`, `Mat_City_Streetlamp_Metal`, `Mat_City_Streetlamp_Emissive`, `Mat_City_Foliage`, `Mat_City_TreeTrunk`, `Mat_City_Traffic_Red/Silver/Yellow`.
- **8 Modular Prefabs (`Assets/MotoVerse/Art/Environments/City/Prefabs/`):**
  - `City_Building_TowerA.prefab` (~55 m stepped glass skyscraper + storefront podium + `BoxCollider`)
  - `City_Building_TowerB.prefab` (~34 m chamfered mid-rise + concrete fins + `BoxCollider`)
  - `City_Building_RetailBlock.prefab` (~16 m 4-story commercial block + illuminated canopy + `BoxCollider`)
  - `City_Skybridge.prefab` (elevated pedestrian glass-and-steel skybridge spanning the 4-lane boulevard)
  - `City_StreetLamp.prefab` (cantilevered pole + emissive LED head)
  - `City_TrafficSignal.prefab` (mast-arm + `Lens_Red`, `Lens_Amber`, `Lens_Green` renderers)
  - `City_PalmTree.prefab` (segmented trunk + arched fronds)
  - `City_TrafficSedan.prefab` (sculpted 3D sedan + cabin glass + 4 wheels + emissive lights + `BoxCollider`)

### 1.3 Road, Traffic & Route Systems
- **`CityTrafficSignalController.cs` (`MotoVerse.Traffic`):** Zero-GC 4-phase signal cycling (`NorthSouthGreen`, `NorthSouthAmber`, `EastWestGreen`, `EastWestAmber`) with `MaterialPropertyBlock` lens emission.
- **`CityTrafficVisualPool.cs` (`MotoVerse.Traffic`):** 24-vehicle pooled `City_TrafficSedan` controller integrated with `TrafficSimulationController` (`SplineContainer[]`, spatial hash, IDM car-following, `Kinematic3D <= 150 m` / `Simplified <= 350 m` / `Culled > 350 m`), red-light stop lines, and player braking distance.
- **`CityRouteCheckpointSystem.cs` (`MotoVerse.World`):** Zero-GC boulevard route checkpoint & lap tracker.

### 1.4 Production City Scene (`Assets/MotoVerse/Scenes/City_Production.unity`)
- Built by [CityProductionSceneBuilder.cs](file:///E:/MOTO-VERSE/Assets/MotoVerse/Scripts/Editor/CityProductionSceneBuilder.cs) while preserving `City_Greybox.unity`, `TestTrack_Greybox.unity`, and `TestTrack_Greybox_Original.unity` untouched.
- Includes 4-lane Main Boulevard (`13.5 m`), `WetPuddle` intersections, Cross-Street (`7.0 m`), `45°` Swept Connector, Waterfront Road, elevated sidewalks (`+0.12 m`), lane markings, crosswalks, perimeter barriers, skyline & distant mountain horizon, `City_Skybridge`, `25 m` streetlamps, `35 m` palms, `City_TrafficSignal`s, 4 traffic `SplineContainer` lanes, `HeroBike_Sport01` + `Rider_Sport01`, `ChaseCameraRig`, `MotoHudPresenter`, `QualityTierController`, `WeatherDirector`, and Golden-Hour / Night-Rain lighting presets.

---

## 2. Verification & Test Results

- **EditMode NUnit Suite (`E:\Unity\Temp\m4_editmode.xml`):** **57 / 57 Passed** (`0` failed, `0` skipped, `EXIT=0`) — includes all 4 `Milestone4_CitySystemsTests` (signal cycling, mutual exclusion, 1,000-tick zero-GC traffic pool & route checkpoint).
- **PlayMode NUnit Suite:**
  - `Milestone4_CityPlayModeTests`: **2 / 2 Passed** (`CityProduction_SceneLoadsWithBikeRiderHudAndTraffic`, `CityProduction_MotorcycleRidesAndSteersOnBoulevardWithoutFallingThrough`).
  - `MotorcyclePlayModeTests` (isolated `E:\Unity\Temp\m4_playmode_iso.xml`): **4 / 4 Passed** (`EXIT=0`).
  - Combined 6-test PlayMode run (`E:\Unity\Temp\m4_playmode4.xml`): **5 / 6 Passed, 1 Failed** (`Motorcycle_FullThrottleAndSteer_AcceleratesAndLeansWithoutNaN` observed a single-frame `~82 KB` `GC Allocated In Frame` spike after unloading `City_Production` immediately prior).
- **Genuine Unity Screenshots (`docs/evidence/milestone-4/`):**
  1. [01_city_overview.png](file:///E:/MOTO-VERSE/docs/evidence/milestone-4/01_city_overview.png)
  2. [02_street_level_motorcycle.png](file:///E:/MOTO-VERSE/docs/evidence/milestone-4/02_street_level_motorcycle.png)
  3. [03_main_boulevard.png](file:///E:/MOTO-VERSE/docs/evidence/milestone-4/03_main_boulevard.png)
  4. [04_intersection_and_traffic.png](file:///E:/MOTO-VERSE/docs/evidence/milestone-4/04_intersection_and_traffic.png)
  5. [05_motorcycle_riding_city.png](file:///E:/MOTO-VERSE/docs/evidence/milestone-4/05_motorcycle_riding_city.png)
  6. [06_night_atmospheric_city.png](file:///E:/MOTO-VERSE/docs/evidence/milestone-4/06_night_atmospheric_city.png)

---

## 3. Incomplete Features & Known Limitations

- **Runtime Frame-Time / Mobile Device Profiling:** Desktop RTX 4060 / Android / iOS live frame-time profiler captures were not executed in headless batchmode; mobile quality tiers remain target-configured (`QualityTierConfigSO.asset`) pending on-device profiling.
- **Combined PlayMode GC Spike:** `Motorcycle_FullThrottleAndSteer_AcceleratesAndLeansWithoutNaN` passes `4/4` in isolation (`<= 4,096 B` GC), but exhibits a `~82 KB` GC spike when executed immediately after `City_Production` scene unload in the combined PlayMode runner.
- **Distant Skyline Silhouette:** Distant North alpine backdrop uses simple stepped volume meshes; full Mountain biome integration is scheduled for Milestone 4.2.
