# MOTO VERSE — Production Milestone Roadmap & Risk Register

> **Document Owner:** `producer` (coordinated with `technical-director`, `art-director`, `lead-programmer`)
> **Project:** MOTO VERSE (`E:\MOTO-VERSE\`)
> **Stage:** `Concept` (Phase 0 Complete / Phase 1 Active) — see [stage.txt](file:///E:/MOTO-VERSE/production/stage.txt)
> **Engine Target:** Unity 6.3 LTS (`6000.3.x`, URP) — see [project.yaml](file:///E:/MOTO-VERSE/project.yaml)
> **Target Spec:** Windows PC · `1920x1080` @ `60 FPS` (`<= 16.6 ms` frame, `<= 2.0 ms` AI, `<= 2,000` draw calls, `<= 6,144 MB` VRAM, `<= 10,240 MB` RAM)
> **CCGS Profile:** `rigor: full` · `automation: guided` — see [CCGS_SKILL_USAGE_PLAN.md](file:///E:/MOTO-VERSE/docs/CCGS_SKILL_USAGE_PLAN.md)
> **Last Updated:** 2026-11-12

---

## 1. Roadmap Overview & Critical Path

MOTO VERSE is structured into **10 sequential phases (Phase 0 through Phase 9)** governed by hard verification gates. Two non-negotiable structural locks protect the schedule, storage budget, and commercial quality:

1. **Phase 1 -> Phase 2 Engine Installation Gate:** Unity Hub and Unity 6.3 LTS (`6000.3.x`) must be installed onto **`E:\Unity\`** (never `C:\`, which has only `10.29 GB` free) and visually confirmed **before** any Unity project is generated. Per CCGS `setup-engine/references/7.5-scaffold.md`, Unity projects are never hand-fabricated.
2. **Phase 3 Hero-First Vertical Anchor (`Milestone A`):** Hero Bike #1 (`Street Sportbike`, `REF-02`/`REF-03`) + Rider Rig/IK (`REF-01`) + 7-slot PBR Clearcoat Shader must pass PlayMode feel, mechanical pivot, and `> 100 FPS` greybox validation **before** open-world biome assembly (Phase 4) or Bikes #2–#3 (Phase 7).

```
Phase 0 (Audits) ──▶ Phase 1 (Design & Arch) ══[HARD GATE: Unity 6.3 LTS on E:\Unity\]══▶ Phase 2 (Unity Prototype)
                                                                                                   │
Phase 5 (Traffic AI) ◀── Phase 4 (Roads & Biomes) ◀── Phase 3 (Hero Bike #1 + Rider IK + Audio) ◀──┘
         │
         ▼
Phase 6 (Modes, Economy, Save — Vertical Slice) ──▶ Phase 7 (3D Garage + Bikes #2 & #3 — Alpha)
                                                               │
                                                               ▼
Phase 9 (Profiling, Soak QA & Win64 Release) ◀── Phase 8 (Weather, Night Rain, Full HUD & Polish)
```

---

## 2. Phase 0 – Phase 9 Milestone & Implementation Roadmap

---

### Phase 0: Hardware, Tooling, CCGS & Reference Audit *(Complete / Sign-Off)*

- **Milestone Type:** Studio Onboarding & Feasibility Gate
- **Entry Criteria:**
  - Target project directory initialized at `E:\MOTO-VERSE\` with Git repository active.
  - Reference concept images (`REF-01` through `REF-06`) supplied for visual target inspection.
  - Read-only CCGS plugin inventory available at `C:\Users\PRASHANSHA\Downloads\game studio\my-game\.agents\plugins\ccgs\`.
- **Deliverables:**
  - [project.yaml](file:///E:/MOTO-VERSE/project.yaml) initialized (`Unity 6.3 LTS`, `URP`, `1920x1080 @ 60 FPS`, `rigor: full`, `automation: guided`).
  - [PHASE_0_HARDWARE_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md) documenting compute (`i7-12700H`, `16 GB RAM`, `RTX 4060 Laptop 8 GB VRAM`) and disk constraints (`C:` has `10.29 GB` free; `E:` designated for Unity & project storage).
  - [PHASE_0_UNITY_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_UNITY_AUDIT.md) confirming Git (`2.54.0`) + Node.js + `3ds Max 2018` ready, and flagging missing Unity Hub, Unity 6.3 LTS, Blender 4.x, and `.NET 8 SDK` / IDE.
  - [CCGS_SKILL_USAGE_PLAN.md](file:///E:/MOTO-VERSE/docs/CCGS_SKILL_USAGE_PLAN.md) mapping verified CCGS skills, unprefixed native agents, and all 14 plugin rules.
  - [REFERENCE_IMAGE_ANALYSIS.md](file:///E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md) breaking down `REF-01`–`REF-06` into 3D asset, shader, lighting, and HUD requirements.
- **Exit Verification Gate:**
  - All Phase 0 audit docs written and consistent with `project.yaml`.
  - Storage mitigation plan (`E:\Unity\` + `E:\MOTO-VERSE\`) documented before any engine install.
  - Zero unauthorized modifications to `my-game\`.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `start`, `project-settings`, `project-stage-detect`, `onboard`, `setup-engine` (audit/pinning)
  - **Agents:** `producer`, `technical-director`, `unity-specialist`, `art-director`

---

### Phase 1: Concept, Systems Design, Art Direction & Architecture *(Active)*

- **Milestone Type:** Concept -> Systems Design -> Architecture Gate (Pre-Engine)
- **Entry Criteria:**
  - Phase 0 audits signed off (`stage.txt` = `Concept`).
  - All 6 visual benchmarks (`REF-01`–`REF-06`) mapped to regions, bikes, weather, and HUD.
- **Deliverables:**
  - **Concept & Art Direction:**
    - [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md) approved (4 pillars, MDA profile, Regions A/C/G, 3 bike archetypes).
    - [art-bible.md](file:///E:/MOTO-VERSE/design/art/art-bible.md) (9-section PBR, lighting, silhouette, texel/poly/VRAM budget spec).
    - [ASSET_PRODUCTION_STRATEGY.md](file:///E:/MOTO-VERSE/design/art/ASSET_PRODUCTION_STRATEGY.md) + initialized `E:\MOTO-VERSE\design\art\ASSET_LICENSE_LEDGER.json` & Quarantine folder `E:\MOTO-VERSE-RAW\Quarantine\`.
  - **Systems Decomposition & GDDs (`design-docs.md` 8-section standard):**
    - [systems-index.md](file:///E:/MOTO-VERSE/design/gdd/systems-index.md) (13 systems across Foundation, Core, Feature, Presentation layers).
    - MVP GDDs (all 7 in scope for Phase 1 completion): `Input & Assists (ABS/TCS/EBS)`, `Road & World Streaming`, [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md), `Camera System`, `Rider IK & Animation`, `Audio System`, `UI Toolkit HUD/Menus`.
    - Vertical Slice & Alpha GDDs authored: `Save Persistence`, `Weather & Day/Night`, `Traffic AI`, `Mission & Race Modes`, `Economy & Progression`, `3D Garage & Upgrades`.
  - **Technical Architecture & ADRs:**
    - Master [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md) (`E:\MOTO-VERSE\docs\architecture\architecture.md` — assembly definitions `Assembly-CSharp` / modular `.asmdef` boundaries, zero circular deps via `BikeControlFrame`, `BikeTelemetrySnapshot`, `IAssistModulator`, `ISurfaceConditionProvider`).
    - `UNITY_6_TECHNICAL_BLUEPRINT.md` (Unity 6.3 LTS URP RenderGraph, InputSystem, Cinemachine 3.x, Addressables, and performance budget implementation guide).
    - Mandatory ADRs (`ADR-001` through `ADR-010` in scope for Phase 1 completion):
      - `ADR-001`: URP (`RenderGraph` + `GPU Resident Drawer`) vs HDRP
      - `ADR-002`: Custom Sub-Stepped Single-Track Raycast Physics (`120 Hz+`) vs Unity `WheelCollider`
      - `ADR-003`: Spline Spatial-Grid + Burst/Jobs Distance-LOD Traffic AI vs NavMesh/MonoBehaviour
      - `ADR-004`: UI Toolkit (`UXML`/`USS` + MVVM) vs UGUI
      - `ADR-005`: Addressables Additive Chunk Streaming + Floating Origin Rebasing
      - `ADR-006`–`ADR-010`: Additional subsystem ADRs (Save/JSON atomic persistence, Rider IK/Rigging decoupling, Weather/Surface condition provider, Audio synthesis/mixer architecture, and Test/CI headless verification).
    - `control-manifest` & Technical Requirement (TR) traceability matrix.
    - Initial Phase 2–3 Epic/Story backlog (`create-epics`, `create-stories`).
- **Exit Verification Gate:**
  - `/review-all-gdds` & `/consistency-check` report zero unresolved cross-system contradictions (`BikeControlFrame` and `BikeTelemetrySnapshot` schemas match across Physics, Input, IK, Camera, Audio, HUD).
  - `/architecture-review` passes `ADR-001` through `ADR-010` against `project.yaml` budgets (`16.6 ms`, `2.0 ms` AI, `6,144 MB` VRAM).
  - `/gate-check technical-setup` passes; `stage.txt` advances `Concept -> Pre-Production`.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `brainstorm`, `art-bible`, `asset-spec`, `map-systems`, `design-system`, `design-review`, `review-all-gdds`, `consistency-check`, `create-architecture`, `architecture-decision`, `architecture-review`, `create-control-manifest`, `create-epics`, `create-stories`, `gate-check`
  - **Agents:** `creative-director`, `game-designer`, `systems-designer`, `economy-designer`, `art-director`, `technical-artist`, `technical-director`, `lead-programmer`, `unity-specialist`, `ux-designer`, `producer`

---

### HARD BLOCKING GATE: Phase 1 -> Phase 2 (Unity 6.3 LTS Installation & Tooling Gate)

> [!CAUTION]
> **MANDATORY STOP GATE — DO NOT BYPASS**
> Per `PHASE_0_UNITY_AUDIT.md` and CCGS `setup-engine/references/7.5-scaffold.md`, a Unity project **must never** be hand-written or faked without the Unity Editor. **Phase 2 cannot start** until every item below is installed on **`E:\`** and **visually confirmed by the user**.

| Gate Check ID | Requirement | Target Path / Version | Why Mandatory | Verification Proof Required |
| :--- | :--- | :--- | :--- | :--- |
| **ENG-GATE-01** | Install **Unity Hub** | `E:\Unity\Hub\` (Hub install + Hub project/cache path configured off `C:`) | Manages Unity Editor installs, licenses, and clean URP template creation. | Screenshot of Unity Hub `Installs` & `Preferences -> Installs` pointing to `E:\Unity\`. |
| **ENG-GATE-02** | Install **Unity 6.3 LTS** | `E:\Unity\Editors\6000.3.28f1\` (`6000.3.28f1`, pinned per `project.yaml`) | Exact pinned engine version in `project.yaml`. | **VERIFIED:** `E:\Unity\Editors\6000.3.28f1\Editor\Unity.exe` (`ProductVersion: 6000.3.28f1_8f082d2fe476`). |
| **ENG-GATE-03** | Install **Required Unity Modules** | `Windows Build Support (IL2CPP)` + `Windows Build Support (Mono)` | Required for standalone Win64 test/release builds (`Phase 9`). | **VERIFIED:** `WindowsStandaloneSupport` + `win64_player_development_il2cpp` + `win64_player_nondevelopment_il2cpp` + Mono variations present on `E:\`. |
| **ENG-GATE-04** | Verify **`C:` Drive Headroom** | Move Unity Hub Download Cache / Temp / Package Cache (`UPM_CACHE_PATH`) to `E:\Unity\Cache\` | `C:` is critically low (`6.97 GB` free as of 2026-11-12; originally `10.29 GB`); default Hub/UPM/Shader caches on `C:` will crash builds or Windows. | `UPM_CACHE_PATH=E:\Unity\Cache\upm` & `E:\Unity\` AppData/Temp dirs active; `C:` free space currently `6.97 GB` (below `8 GB` target — monitor closely). |
| **ENG-GATE-05** | Install **IDE + .NET 8 SDK** *(Recommended Gate)* | `Visual Studio 2022 Community` (Game Dev with Unity workload) or `VS Code + C# Dev Kit` + `.NET 8 SDK` on `E:\Tools\` | Enables C# IntelliSense, Roslyn analyzers, and headless test/script compilation. | `dotnet --list-sdks` shows `.NET 8.x` and IDE opens `.sln` cleanly. |
| **ENG-GATE-06** | Install **Blender 4.x LTS** *(Recommended before Phase 3)* | `E:\Tools\Blender\` (e.g., `4.2 LTS` / `4.5 LTS`) | Primary free DCC tool for Hero Bike #1, Rider Rig, and high-to-low baking (`ASSET_PRODUCTION_STRATEGY.md`). | `blender --version` succeeds from `E:\Tools\Blender\`. |

> [!NOTE]
> **Observed Progress on `ENG-GATE-01`–`ENG-GATE-04` (2026-11-12):**
> - **CCGS Global Plugin:** `ccgs` v1.3.0 (`78` skills, `49` agents, `15` rules, `2` hooks) installed globally to `C:\Users\PRASHANSHA\.gemini\config\plugins\ccgs` and active in session.
> - **Unity 6.3 LTS (`6000.3.28f1`):** Installed and verified at `E:\Unity\Editors\6000.3.28f1\Editor\Unity.exe` with `WindowsStandaloneSupport` (IL2CPP + Mono) and `UPM_CACHE_PATH=E:\Unity\Cache\upm`.
> - **Remaining Watch Item:** `C:` free space is `6.97 GB` (`E:` has `372.23 GB` free); keep all Unity project data and caches on `E:`.

---

### Phase 2: Unity Project Scaffold & First Playable Motorcycle Prototype (Greybox)

- **Milestone Type:** Technical Foundation & Core Feel Prototype (`MVP Core`)
- **Entry Criteria:**
  - **ENG-GATE-01 through ENG-GATE-04 visually confirmed** (Unity 6.3 LTS installed on `E:\Unity\`).
  - Phase 1 MVP GDDs (`Motorcycle Physics`, `Input & Assists`, `Camera`) and `ADR-001`–`ADR-004` approved.
- **Deliverables:**
  - **Unity Project Generation:** Clean URP 3D project created via Unity Hub / CLI at `E:\MOTO-VERSE\UnityProject\` (keeping `Library/`, `Temp/`, `Logs/` on `E:\` and excluded in `.gitignore`).
  - **Package Manifest (`Packages/manifest.json`):** `universal` (URP + RenderGraph), `inputsystem` (`1.11+`), `cinemachine` (`3.0+`), `splines`, `animation.rigging`, `addressables`, `shadergraph`, `visualeffectgraph`, `timeline`, `test-framework`, `probuilder`, `burst`, `mathematics`.
  - **Automated Test Harness (`test-setup`):** `Assets/Tests/EditMode/` & `Assets/Tests/PlayMode/` `.asmdef` structure with scenario-named tests (`test-standards.md`).
  - **Greybox Test Track:** ProBuilder oval + S-curves + elevation ramp + braking strip + surface-type trigger zones.
  - **Core Physics & Controls (`prototype` -> `dev-story`):**
    - `Input & Assists` producing `BikeControlFrame` via new `InputSystem` (`PlayerInput` / `InputActionAsset`).
    - Sub-stepped (`120 Hz+`) `MotorcyclePhysicsController` implementing countersteering lean, Pacejka-style combined tyre slip, suspension spring-dampers, 6-speed gearbox/RPM/torque curve, wheelie/stoppie pitch, and `IAssistModulator` (`ABS`, `TCS`, `EBS`, `Stability Assist`) externalized in `ScriptableObject` configs (`gameplay-code.md`).
    - Greybox proxy bike with functional steering/fork/wheel pivots and `CinemachineCamera` (3.x) chase camera + speed-linked FOV.
    - Minimal debug telemetry overlay (speed `km/h`, RPM, gear, lean angle, slip ratio, `ABS/TCS/EBS` flags).
- **Exit Verification Gate:**
  - CLI `Unity.exe -batchmode -runTests` passes 100% of EditMode unit tests (gearbox ratios, Pacejka slip bounds, `BikeSpecAggregator` math) and PlayMode smoke tests (bike accelerates, countersteers to lean, brakes with ABS active without NaN/explosion).
  - Zero GC allocations per frame in `FixedUpdate`/`Update` verified in Unity Profiler (`engine-code.md`).
  - Playable feel review (`playtest-report`) signed off by `game-designer` & user: countersteering turn-in feels crisp without speed wobble up to `250+ km/h`.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `setup-engine`, `test-setup`, `test-helpers`, `prototype`, `story-readiness`, `dev-story`, `code-review`, `smoke-check`, `perf-profile`, `playtest-report`, `story-done`
  - **Agents:** `unity-specialist`, `gameplay-programmer`, `engine-programmer`, `prototyper`, `systems-designer`, `devops-engineer`, `qa-lead`, `performance-analyst`

---

### Phase 3: Hero Bike #1, Rider IK, Clearcoat Shaders & Powertrain Audio *(Milestone A Anchor)*

- **Milestone Type:** Vertical Visual & Mechanical Quality Anchor (`Hard Production Rule`)
- **Entry Criteria:**
  - Phase 2 greybox physics & Cinemachine 3.x camera verified at `>= 100 FPS`.
  - `ENG-GATE-06` (Blender 4.x LTS) ready; `ASSET_LICENSE_LEDGER.json` active.
- **Deliverables:**
  - **Hero Bike #1 (`Street Sportbike`, `REF-02`/`REF-03`):**
    - Custom/sanitized 3D model (`<= 95,000` tris LOD0, `LOD0–LOD3`) with exact mechanical hierarchy (`HeroBike_Root -> Steering_Pivot -> FrontFork_Upper -> FrontFork_Lower -> FrontWheel_Hub -> FrontWheel_Spin + FrontBrake_Rotor` while `FrontBrake_Caliper` remains stationary on `FrontFork_Lower`; `Swingarm_Pivot -> RearWheel_Hub` + UV-scrolling `Chain_Mesh_Scroll`).
    - `<= 7` PBR material slots (`Clearcoat Paint`, `Matte Carbon`, `Brushed Metal`, `Anodized Metal`, `Brake Rotor Steel`, `Tyre Rubber`, `Lights Emissive Glass`) with packed URP `MaskMap` textures and `MaterialPropertyBlock` light control.
    - Entry logged as `APPROVED` in `ASSET_LICENSE_LEDGER.json` with zero OEM trademarks (`MOTO VERSE` branding only).
  - **Rider Rig & Animation Rigging IK (`REF-01`/`REF-03`):**
    - Humanoid rider (`<= 35,000` tris LOD0) with armored street/sport suit + helmet.
    - `RiderLeanController` + Two-Bone/Multi-Aim IK keeping hands locked on grips, fingers on brake/clutch levers, feet on pegs, aerodynamic tuck at speed, inside knee-drop hang-off (`45°–50°` lean), apex head look, and low-speed foot-down grounding.
  - **Powertrain & Environmental Audio (`team-audio`):**
    - Layered RPM + throttle-load engine/exhaust synthesis, gearshift transients, tyre scrub/skid pitch from slip ratio, wind rush scaled by speed/tuck, suspension thud SFX, and Audio Mixer snapshots.
- **Exit Verification Gate (`Milestone A` Hard Lock):**
  - Automated prefab/hierarchy validation passes (`Scale (1,1,1)`, `+Z` forward, calipers do not spin with rotors, fork slides along rake axis, `<= 7` material slots, `LOD0–LOD3` present).
  - Rider IK PlayMode test confirms zero hand/foot detachment across `-32°` to `+32°` steer lock and `0°` to `50°` lean.
  - Runs **`> 100 FPS`** (`< 10 ms` frame time) at `1920x1080` on the greybox track on RTX 4060 Laptop.
  - `/asset-audit` and `/milestone-review` approve `Milestone A` — **only now may Phase 4 & Phase 7 art production begin**.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `asset-spec`, `asset-audit`, `dev-story`, `team-audio`, `code-review`, `qa-plan`, `smoke-check`, `milestone-review`
  - **Agents:** `art-director`, `technical-artist`, `unity-shader-specialist`, `gameplay-programmer`, `audio-director`, `sound-designer`, `qa-lead`

---

### Phase 4: Core Road Kit, World Streaming & 3D Environments *(Milestones B, C-World, D-World, E-World)*

- **Milestone Type:** Modular World Construction & Addressables Streaming (`MVP Foundation -> Open World`)
- **Entry Criteria:**
  - `Milestone A` (Phase 3) signed off.
  - `ADR-005` (Addressables + Floating Origin) finalized.
- **Deliverables:**
  - **Core Road Kit (`Milestone B`):**
    - Spline-based 2-lane & 4-lane asphalt kits, intersections, FIA red-and-white kerbs, W-beam guardrails, Jersey barriers, and URP Wet Asphalt Shader Graph driven by global `_WorldWetness` (`0.0–1.0`).
  - **Region A — Metropolitan City (`REF-03`, `REF-06`):**
    - Wide 4–6 lane urban boulevards, modular glass-and-concrete storefronts (`3ds Max 2018` / `Blender`), elevated glass pedestrian skybridges, `"RIDE EXPLORE RACE"` streetlight banners, animated `"MOTO VERSE"` billboards, high-rise downtown skyline, crosswalks, street trees/planters, and distant mountain silhouettes.
  - **Region C — Mountain Highways (`REF-04`):**
    - Steep alpine granite valley terrain, winding cliffside 2-lane road with chevron signs, stone-masonry arched rock tunnel with green lane arrows and warm amber lighting + exposure transition, multi-tier waterfall VFX, concrete arch bridge over turquoise river, alpine ridge village, and snow-capped peaks.
  - **Region G — Sunset Racing Circuit (`REF-01`, `REF-05`):**
    - Closed-loop circuit spline, two-story `PIT LANE` complex (`01`/`02` garages with red tool cabinets, race control tower, VIP glass terrace), covered grandstands, 5-light start/finish gantry, stacked tyre barriers, and low-flying broadcast helicopter loop.
  - **Addressables Streaming & Floating Origin:**
    - Additive chunk loading/unloading connecting City <-> Mountain <-> Circuit seamlessly without stutter; occlusion culling baked per chunk; `LODGroup` + `Mipmap Streaming` enforced on all world assets (`<= 2K` textures).
- **Exit Verification Gate:**
  - Seamless continuous ride from Region A -> Region C -> Region G with zero missing collisions, zero Z-fighting, and zero streaming hitch `> 16.6 ms`.
  - Static world draw calls `< 1,400` dry / `<= 2,000` loaded peak; VRAM `<= 6,144 MB`; System RAM `<= 10,240 MB` on RTX 4060 Laptop (`1080p`).
  - All environment assets `APPROVED` in `ASSET_LICENSE_LEDGER.json` (`asset-audit`).
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `team-level`, `asset-spec`, `asset-audit`, `content-audit`, `dev-story`, `perf-profile`, `smoke-check`
  - **Agents:** `world-builder`, `level-designer`, `art-director`, `technical-artist`, `unity-addressables-specialist`, `unity-shader-specialist`, `performance-analyst`

---

### Phase 5: Traffic AI Fleet & Circuit Opponents

- **Milestone Type:** Feature Simulation & AI Frame-Budget Gate (`Vertical Slice`)
- **Entry Criteria:**
  - Phase 4 road splines and intersection metadata operational across Regions A, C, and G.
  - `ADR-003` (Traffic AI Architecture) approved.
- **Deliverables:**
  - **Traffic & Rival Vehicle Prefabs (`ASSET_LICENSE_LEDGER` cleared):**
    - Civilian fleet (`REF-03`/`REF-06`): silver SUV, blue hatchback, yellow sports coupe with spinning wheels, headlights, brake lights, and turn indicators (`MaterialPropertyBlock`).
    - Circuit rivals (`REF-05`): multi-class race cars/bikes following racing-line splines with overtaking offsets.
  - **Traffic AI Core (`ai-code.md` compliant):**
    - Spline-indexed spatial grid (zero per-frame NavMesh/heavy raycast spikes).
    - Intelligent Driver Model (IDM) longitudinal spacing, intersection traffic-light state compliance, lane-change checks, and reactive braking/yield to fast-filtering motorcycles.
    - Object-pooled vehicle spawning/despawning around player bubble + Burst/Jobs distance-LOD update tiers (`Close` full wheel/light anim -> `Mid` kinematic -> `Far` dormant/despawned).
    - Near-miss & slipstream telemetry hooks emitting events to Mission/Economy systems.
- **Exit Verification Gate:**
  - Unity Profiler confirms Traffic AI total CPU time **`<= 2.0 ms` per frame** (`project.yaml` `ai_budget_ms` & `ai-code.md`) at full City boulevard traffic density + 7 Circuit rivals.
  - Zero heap allocations per frame in AI update loops (`engine-code.md`).
  - PlayMode tests validate zero ghost collisions, proper red-light stopping, and clean despawn/pool recycling over a 10 km loop.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `design-system`, `dev-story`, `code-review`, `perf-profile`, `qa-plan`, `smoke-check`
  - **Agents:** `ai-programmer`, `unity-dots-specialist`, `engine-programmer`, `gameplay-programmer`, `performance-analyst`, `qa-lead`

---

### Phase 6: Game Modes, Missions, Economy & Save Persistence *(Vertical Slice Gate)*

- **Milestone Type:** Vertical Slice Complete (`Gameplay Loop + Persistence`)
- **Entry Criteria:**
  - Phases 3, 4, and 5 integrated (Hero Bike #1 + Regions A/C/G + Traffic AI).
  - Vertical Slice GDDs (`Save Persistence`, `Mission & Race Modes`, `Economy & Progression`) reviewed.
- **Deliverables:**
  - **Mission & Race Modes (`REF-03`, `REF-04`, `REF-05`):**
    - `City Ride`: urban checkpoint sprint through Region A traffic (`Distance 2.4 km`, dynamic checkpoint triggers).
    - `Mountain Expedition`: long-haul point-to-point traverse across Region C tunnels & bridges (`4.2 km+`).
    - `Sunset Circuit Race`: multi-lap (`LAP 1/3`, `POS 4/8`) event with 5-light start gantry countdown, split/sector precision timer (`00:12.846`), and `< 1.5s` safe crash recovery respawn.
  - **Economy & Progression (`balance-check`):**
    - Currency faucets (podiums, checkpoint time bonuses, expedition completions, clean near-miss style bonuses) and sinks (bike acquisitions, upgrades, liveries); reputation tiers unlocking events & bike classes.
  - **Save Persistence (`data-files.md`):**
    - Versioned JSON save slots (`profile`, `garage_inventory`, `bike_loadouts`, `records`, `settings`) with atomic temp-file swap + schema validation + corruption fallback.
- **Exit Verification Gate (`Vertical Slice` Milestone Review):**
  - Complete end-to-end playable loop: Launch -> Ride `City Ride` / `Mountain Expedition` / `Sunset Circuit` -> Earn Credits -> Save -> Restart Game -> Verify state restored identically.
  - JSON save schema passes `data-files.md` & `security-audit` (no unvalidated path traversal or crash on malformed save).
  - `/balance-check` confirms progression curve has no soft-locks or runaway inflation.
  - `/vertical-slice` & `/milestone-review` sign-off; `stage.txt` advances to `Production`.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `story-readiness`, `dev-story`, `balance-check`, `vertical-slice`, `security-audit`, `regression-suite`, `playtest-report`, `milestone-review`
  - **Agents:** `gameplay-programmer`, `game-designer`, `systems-designer`, `economy-designer`, `qa-lead`, `qa-tester`, `security-engineer`, `producer`

---

### Phase 7: Interactive 3D Pit Garage, Upgrades & Bikes #2–#3 *(Alpha Milestone)*

- **Milestone Type:** Alpha Feature-Complete Milestone
- **Entry Criteria:**
  - Phase 6 Vertical Slice approved.
  - Hero Bike #1 mechanical prefab & Rider IK pipeline proven in Phase 3.
- **Deliverables:**
  - **Hero Bike #2 — Supersport Track (`REF-01`, `REF-05`):**
    - Full aerodynamic race fairings (`#60` original livery), clip-ons, stubby titanium exhaust, racing slicks, `SportTuck` Rider IK posture profile (`45°–50°` hang-off), and track physics `ScriptableObject` preset.
  - **Hero Bike #3 — Adventure Touring (`REF-04`):**
    - High ground clearance, crash bars, wire-spoked wheels, dual-sport tyres, upright wide bars, `MV-07 IND` plate, toggleable twin brushed-aluminum side panniers, `AdventureUpright` Rider IK posture + armored touring suit variant, and long-travel suspension preset.
  - **Interactive 3D Pit Garage (`REF-02`, `REF-05`):**
    - Diegetic `PIT LANE 01/02` bay environment with red tool cabinets, warm overhead lighting, and smooth orbital inspection camera zooming to rotor/fork/caliper close-up fidelity (`REF-02`).
    - Customization & Upgrade Pipeline: multi-slot clearcoat paint & metallic flake selector, exhaust/pannier part swaps, mechanical upgrades (`EnginePowertrainConfigSO`, `SuspensionConfigSO`, `TyreCompoundConfigSO`), live `BikeSpecAggregator` stat delta preview (`0–100 km/h`, top speed, torque, weight, max lean), and `ABS/TCS/EBS` preset persistence.
- **Exit Verification Gate (`Alpha` Milestone Review):**
  - All 3 bike archetypes pass Milestone A's automated mechanical hierarchy, `<= 7` material slot, `LOD0–LOD3`, and `ASSET_LICENSE_LEDGER` `APPROVED` checks.
  - Purchasing, painting, upgrading, and swapping between Bikes #1, #2, and #3 in the 3D Garage immediately alters live handling/visuals in free-roam and persists across restarts.
  - Feature-complete Alpha lock enforced (`/scope-check`); no new systems added post-Alpha.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `asset-spec`, `asset-audit`, `dev-story`, `ux-design`, `ux-review`, `code-review`, `scope-check`, `regression-suite`, `milestone-review`
  - **Agents:** `art-director`, `technical-artist`, `gameplay-programmer`, `economy-designer`, `ux-designer`, `ui-programmer`, `qa-lead`, `producer`

---

### Phase 8: Dynamic Weather, Night Rain, Full UI Toolkit HUD & Sensory Polish *(Beta Milestone)*

- **Milestone Type:** Visual, Atmospheric & UX Polish Gate (`Beta`)
- **Entry Criteria:**
  - Phase 7 Alpha feature-complete build verified.
  - All 3 regions and 3 bikes operational.
- **Deliverables:**
  - **Dynamic Weather & Time-of-Day (`WeatherManager`):**
    - Seamless presets & transitions: **Midday Clear** (`REF-03`), **Golden Hour / Sunset** (`REF-01`, `REF-05`: `10–15°` sun, warm specular road streaks, deep violet/orange sky), and **Rainy Night** (`REF-06`: cast-iron streetlamp pools, dark sky, volumetric headlight SpotLight + cone, VFX Graph diagonal rain + puddle splashes).
    - Global `_WorldWetness` (`0.0–1.0`) driving URP puddle roughness/SSR reflections (`0.6` damp -> `0.95` mirror) synchronized via `ISurfaceConditionProvider` to scale tyre peak grip (`0.65x–0.78x`).
  - **Full UI Toolkit (`UXML`/`USS`) HUD & Menus (`ui-code.md` MVVM):**
    - Diegetic/vector HUD matching `REF-03`/`REF-04`/`REF-05`: bottom-right circular RPM/speedometer (`km/h`, Gear, `ABS/TCS/EBS` active pips, fuel gauge), circular/terrain/track minimap, top compass ribbon (`W NW N NE E`), mission/lap/split cards, and bottom-left onboarding hints.
    - Full Main Menu, Mode/Weather Select, Settings (Graphics, Controls/Rebinding, Audio, Accessibility: colorblind-safe HUD/traffic cues, subtitles, assist presets), and Pause overlay.
  - **Camera & Audio Polish (`team-polish`):**
    - Full camera suite (Chase, Close, Helmet Visor, Handlebar, Garage Orbit) with horizon-roll damping & impulse shake.
    - Tunnel acoustic reverb zones (`REF-04`), rain/puddle tyre hiss, traffic Doppler pass-bys, and mix mastering.
- **Exit Verification Gate (`Beta` Milestone Review):**
  - **Rainy Night City Stress Test (`REF-06`):** `1920x1080` maintains **`>= 60 FPS` (`<= 16.6 ms`)** and `<= 2,000` draw calls on RTX 4060 Laptop with headlights, streetlamps, rain VFX, and wet-asphalt reflections enabled.
  - `/ux-review` confirms zero state-ownership violations (`ui-code.md`), full controller + keyboard navigation, and colorblind-safe indicators.
  - `/bug-triage` confirms zero P0/P1 visual, audio, or UI blockers.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `team-ui`, `ux-design`, `ux-review`, `localize`, `team-polish`, `perf-profile`, `bug-triage`, `milestone-review`
  - **Agents:** `unity-shader-specialist`, `technical-artist`, `ui-programmer`, `unity-ui-specialist`, `ux-designer`, `accessibility-specialist`, `localization-lead`, `audio-director`, `performance-analyst`

---

### Phase 9: Profiling, Soak QA, Security Audit & Windows Release Candidate

- **Milestone Type:** Release Readiness & Commercial Packaging (`Release Candidate / Gold`)
- **Entry Criteria:**
  - Phase 8 Beta signed off; content & string freeze active.
  - `Windows Build Support (IL2CPP)` confirmed installed.
- **Deliverables:**
  - **Performance & Memory Sign-Off (`perf-profile`):**
    - Complete Unity Profiler capture pack across all 3 biomes & 3 weather states verifying: `>= 60 FPS` (`<= 16.6 ms`), AI `<= 2.0 ms`, Draw Calls `<= 2,000`, VRAM `<= 6,144 MB`, RAM `<= 10,240 MB`, zero GC spikes in gameplay loops.
  - **Automated & Soak QA (`team-qa`):**
    - 100% passing EditMode + PlayMode `regression-suite` via Unity CLI `-runTests`.
    - Continuous 60+ minute `soak-test` across City <-> Mountain <-> Circuit Addressables streaming + Garage transitions confirming zero memory/handle leaks and zero crash/hang defects.
  - **Compliance, Licensing & Security (`security-audit`, `asset-audit`):**
    - Final audit of `E:\MOTO-VERSE\design\art\ASSET_LICENSE_LEDGER.json` (100% `APPROVED`, zero `QUARANTINED`/`REJECTED` items in `Assets/`, `NOTICE.txt`/Credits generated for any `CC-BY-4.0` or `SIL-OFL-1.1` fonts/assets).
    - Save-file, config JSON, and build-artifact security audit.
  - **Release Build & Documentation:**
    - Clean standalone Windows 64-bit IL2CPP build packaged on `E:\MOTO-VERSE\Builds\` and smoke-tested outside the Unity Editor.
    - `CHANGELOG.md` (`write-changelog`) and final `release-checklist` / `launch-checklist` sign-off.
- **Exit Verification Gate (`Release` Go/No-Go):**
  - Zero P0/P1 open bugs; `test-evidence-review` passes with real observed logs/artifacts (`skill-authoring.md` truthful reporting).
  - Standalone Win64 IL2CPP executable launches cleanly on target spec hardware and completes all 3 game modes at `1920x1080 @ 60 FPS`.
  - `producer` & `release-manager` issue final `GO` sign-off.
- **CCGS Skills & Agents Assigned:**
  - **Skills:** `perf-profile`, `regression-suite`, `soak-test`, `test-evidence-review`, `test-flakiness`, `bug-triage`, `security-audit`, `asset-audit`, `release-checklist`, `launch-checklist`, `team-release`, `write-changelog`, `gate-check`, `retrospective`
  - **Agents:** `performance-analyst`, `qa-lead`, `qa-tester`, `devops-engineer`, `security-engineer`, `release-manager`, `technical-director`, `producer`

---

## 3. Detailed Risk Register

*(Structured per CCGS `risk-register-entry.md` template. Risk Score = Probability × Impact.)*

### Risk Summary Matrix

| Risk ID | Title | Category | Probability | Impact | Risk Score | Owner | Status |
| :--- | :--- | :--- | :---: | :---: | :---: | :--- | :--- |
| **RISK-0001** | `C:` Drive Storage Exhaustion (`10.29 GB` Free) | Resource / Technical | Very High | Critical | **Critical** | `devops-engineer` / User | Mitigating |
| **RISK-0002** | Motorcycle Physics Feel & Speed-Wobble Instability | Technical / Design | High | Critical | **Critical** | `gameplay-programmer` / `systems-designer` | Open |
| **RISK-0003** | URP Rainy-Night & Open-World Frame Budget Breach | Technical | High | Major | **High** | `technical-director` / `performance-analyst` | Open |
| **RISK-0004** | Traffic AI Exceeding `2.0 ms` Frame Budget | Technical | Medium | Major | **High** | `ai-programmer` / `unity-dots-specialist` | Open |
| **RISK-0005** | 3D Asset Licensing, OEM IP & Missing Blender Pipeline | External / Resource | High | Critical | **Critical** | `art-director` / `technical-artist` | Mitigating |
| **RISK-0006** | Open-World Multi-Biome & Multi-Bike Scope Creep | Schedule / Design | High | Major | **High** | `producer` / `game-designer` | Mitigating |

---

### Risk: `C:` Drive Storage Exhaustion (`10.29 GB` Free)

#### Identification
- **ID**: `RISK-0001`
- **Identified By**: `producer` / `unity-specialist` (Phase 0 Hardware & Unity Audit)
- **Date Identified**: 2026-11-12
- **Category**: Resource

#### Assessment
- **Probability**: Very High
- **Impact**: Critical
- **Risk Score**: **Critical**

#### Description
System drive `C:` currently has only **`10.29 GB` free**. Installing Unity Hub, Unity 6.3 LTS (`~10–15 GB` with Win64 IL2CPP + Docs), Unity Package Manager cache (`%LocalAppData%\Unity`), shader compilation caches, Rider/VS 2022, or Blender onto `C:`—or generating a Unity `Library/` folder on `C:`—will exhaust disk space, corrupt project imports, and destabilize Windows.

#### Trigger Conditions
- `C:` free space drops below `5 GB` during Unity Hub / IDE / Blender installation or shader/AssetDatabase imports.
- Unity Hub downloads editor installers or creates `New Project` under `C:\Users\<user>\`.

#### Impact Analysis
- **Schedule Impact**: 2–5 days lost uninstalling/relocating toolchains and rebuilding corrupted Unity `Library/` caches.
- **Quality Impact**: Failed IL2CPP builds, truncated shader caches, editor crashes.
- **Scope Impact**: Blocks Phase 2 start entirely until resolved.
- **Cost Impact**: Manual disk cleanup or drive re-partitioning overhead.

#### Affected Systems/Features
- Unity 6.3 LTS Editor & Build Pipeline, Addressables build cache, Blender/3ds Max texture scratch files.

#### Mitigation Strategy
- **Prevention (reduce probability):**
  - Enforce **ENG-GATE-01 through ENG-GATE-04**: install Unity Hub, Unity 6.3 LTS (`6000.3.x`), `E:\MOTO-VERSE\UnityProject\`, Blender (`E:\Tools\Blender\`), and Raw Art (`E:\MOTO-VERSE-RAW\`) strictly on `E:\`. *(Owner: User + `devops-engineer`, Deadline: Before Phase 2)*
  - Configure Unity Hub Preferences (`Installs` & `Downloads/Project Location`) and Windows user environment variables (`UPM_CACHE_PATH`, `UNITY_CACHE_SERVER_DIR` if used) to point to `E:\Unity\Cache\`. *(Owner: `devops-engineer`, Deadline: Phase 1–2 Gate)*
- **Contingency (reduce impact if it occurs):**
  - Immediately pause Unity imports, purge `%LocalAppData%\Unity\cache` and `%TEMP%`, and create an NTFS directory junction (`mklink /J`) redirecting Unity AppData caches to `E:\Unity\AppDataCache\`. *(Owner: `devops-engineer`)*

#### Current Status
- **Status**: Mitigating
- **Last Reviewed**: 2026-11-12
- **Trend**: Decreasing
- **Notes**: Documented as hard Phase 1 -> Phase 2 gate (`ENG-GATE-01`–`ENG-GATE-04`). AppData junctions and `UPM_CACHE_PATH` are already redirected to `E:\Unity\`, `Unity.CLI` (`v1.0.0-beta.17`) `install-path` is set to `E:\Unity\Editors`, and `6000.3.28f1` + `windows-il2cpp` (`~4.46 GB`) + `UnityHubSetup-3.22.6-x64.exe` are downloaded and checksum-verified on `E:\Unity\`; awaiting interactive user UAC elevation to complete installation.

---

### Risk: Motorcycle Physics Feel & Speed-Wobble Instability

#### Identification
- **ID**: `RISK-0002`
- **Identified By**: `systems-designer` / `gameplay-programmer` (`systems-index.md`)
- **Date Identified**: 2026-11-12
- **Category**: Technical

#### Assessment
- **Probability**: High
- **Impact**: Critical
- **Risk Score**: **Critical**

#### Description
Single-track two-wheel vehicle physics in Unity frequently suffers from high-speed steering oscillation ("speed wobble"), sluggish countersteering turn-in, rigid "on-rails" lean feel, or sudden snap-lowsides at the tyre friction-circle limit (especially when `roadWetness` drops grip to `0.65x–0.78x` in `REF-06`). Using default `WheelCollider` without sub-stepping or decoupled lean control degrades rider fantasy (`Pillar 1`).

#### Trigger Conditions
- Playtesters report vague turn-in, uncontrollable wobble above `180 km/h`, or unrecoverable spinouts when transitioning from dry to wet asphalt.
- Physics solver diverges or produces NaN forces over kerbs (`REF-05`) or suspension bottom-out.

#### Impact Analysis
- **Schedule Impact**: 2–4 weeks of rework if discovered after Phase 4/6 instead of Phase 2.
- **Quality Impact**: Failure of core 30-second loop ("does riding feel exhilarating and readable?").
- **Scope Impact**: Forces simplification to arcade car-like steering, violating core product differentiator.
- **Cost Impact**: Re-authoring all 3 bike `ScriptableObject` profiles and Rider IK lean drivers.

#### Affected Systems/Features
- Motorcycle Physics, Input & Assists (`ABS/TCS/EBS`), Rider IK & Animation, Camera System, Wet Weather grip scaling.

#### Mitigation Strategy
- **Prevention (reduce probability):**
  - Lock `ADR-002` to custom sub-stepped (`120 Hz+`) raycast/spherecast single-track solver with explicit countersteer-to-target-lean PID, camber thrust, and `ScriptableObject` tuning curves (`motorcycle-physics-gdd.md`). *(Owner: `gameplay-programmer`, Deadline: Phase 1–2)*
  - Prototype and validate physics feel on the Phase 2 greybox track **before** any Hero Art or open-world buildout; enforce PlayMode automated stability tests up to `280 km/h` and kerb impacts. *(Owner: `systems-designer` + `qa-lead`, Deadline: Phase 2 Exit)*
  - Calibrate `ABS`, `TCS`, `EBS`, and `Stability Assist` intervention curves transparently inside `IAssistModulator` so newcomers stay stable while Pro riders can dial aids off. *(Owner: `systems-designer`, Deadline: Phase 2–3)*
- **Contingency (reduce impact if it occurs):**
  - Clamp lateral slip-rate derivative and dynamically blend speed-sensitive steering damper + countersteer assist curve per speed band (`0–60`, `60–160`, `160+ km/h`) without altering external `BikeTelemetrySnapshot` contracts. *(Owner: `gameplay-programmer`)*

#### Current Status
- **Status**: Open
- **Last Reviewed**: 2026-11-12
- **Trend**: Stable
- **Notes**: `motorcycle-physics-gdd.md` already authored in Phase 1; awaiting Phase 2 Unity prototype validation.

---

### Risk: URP Rainy-Night & Open-World Frame Budget Breach

#### Identification
- **ID**: `RISK-0003`
- **Identified By**: `technical-director` / `performance-analyst` (`systems-index.md`, `PHASE_0_UNITY_AUDIT.md`)
- **Date Identified**: 2026-11-12
- **Category**: Technical

#### Assessment
- **Probability**: High
- **Impact**: Major
- **Risk Score**: **High**

#### Description
Combining dense glass-facade City architecture (`REF-03`), real-time wet-asphalt reflections, multiple cast-iron streetlamp pools, dynamic SpotLight headlight cones, volumetric fog, and VFX Graph rain (`REF-06`) alongside open-world streaming across City/Mountain/Circuit risks exceeding the `16.6 ms` (`60 FPS`), `2,000` draw call, `6,144 MB` VRAM, or `10,240 MB` RAM budgets on the RTX 4060 Laptop (`8 GB` VRAM). Additionally, missing `.NET 8 SDK` / IDE integration can slow C# profiling/tooling setup.

#### Trigger Conditions
- Frame time exceeds `16.6 ms` in `REF-06` Rainy Night City or `REF-05` Sunset Circuit scenes at `1920x1080`.
- Draw calls exceed `2,000` or GPU Resident Drawer / SRP Batcher breaks due to unbatched materials or `renderer.material` cloning.
- Streaming City -> Mountain causes GC or Addressables hitch `> 16.6 ms`.

#### Impact Analysis
- **Schedule Impact**: 1–3 weeks of late-cycle shader, LOD, and lighting re-baking.
- **Quality Impact**: Sub-60 FPS stutter during high-speed cornering ruins lean timing; disabling reflections flattens `REF-06` visual identity.
- **Scope Impact**: Potential downgrade of rain/reflection fidelity or traffic density.
- **Cost Impact**: Heavy optimization sprints in Phases 8–9.

#### Affected Systems/Features
- URP RenderGraph pipeline, Wet-Asphalt Shader (`REF-06`), Addressables World Streaming, Hero/Traffic Material Slots, HUD/Post-Processing.

#### Mitigation Strategy
- **Prevention (reduce probability):**
  - Enforce `ASSET_PRODUCTION_STRATEGY.md` budgets from day 1: `<= 7` material slots per Hero Bike, `MaterialPropertyBlock` for all lights/emissives (zero material cloning), `LOD0–LOD3` on every mesh, `<= 2K` world textures with `Mipmap Streaming`, and `Read/Write` OFF. *(Owner: `technical-artist`, Deadline: Phase 3–4)*
  - Use URP RenderGraph + GPU Resident Drawer + SRP Batcher (`ADR-001`); replace expensive full-scene planar reflections on wet roads with reflection probe blending + screen-space/planar hybrid capped to street-level quality tiers. *(Owner: `unity-shader-specialist`, Deadline: Phase 4 & 8)*
  - Install `.NET 8 SDK` + VS 2022/VS Code during the Phase 1–2 Gate and run `perf-profile` at the exit of **every** phase from Phase 2 onward. *(Owner: `performance-analyst`, Deadline: Continuous)*
- **Contingency (reduce impact if it occurs):**
  - Gate shadow-casting streetlamps by distance (bake distant/static city pools into lightmaps/emissive cookies), lower SSR ray count via URP Quality Tier toggle, and tighten HLOD culling distances per biome. *(Owner: `unity-shader-specialist` + `performance-analyst`)*

#### Current Status
- **Status**: Open
- **Last Reviewed**: 2026-11-12
- **Trend**: Stable
- **Notes**: Hardware baseline (`RTX 4060 Laptop`, `16 GB RAM`) has strong headroom if draw-call and VRAM discipline is enforced early.

---

### Risk: Traffic AI Exceeding `2.0 ms` Frame Budget

#### Identification
- **ID**: `RISK-0004`
- **Identified By**: `ai-programmer` (`systems-index.md`, `CCGS_SKILL_USAGE_PLAN.md`)
- **Date Identified**: 2026-11-12
- **Category**: Technical

#### Assessment
- **Probability**: Medium
- **Impact**: Major
- **Risk Score**: **High**

#### Description
Simulating dense urban multi-lane boulevard traffic (`REF-03`), winding cliffside mountain vehicles (`REF-04`), and 7 high-speed circuit rivals (`REF-05`) using per-vehicle MonoBehaviour `Update` loops, `NavMeshAgent` pathfinding, or per-frame physics `Raycast` clusters can breach the strict CCGS `2.0 ms` AI frame budget (`ai-code.md`, `project.yaml`) and introduce GC allocations (`engine-code.md`).

#### Trigger Conditions
- Unity Profiler `AI / Traffic` marker exceeds `1.5 ms` warning threshold or `2.0 ms` hard cap in City rush-hour preset.
- Frame-time spikes occur when spawning/despawning traffic waves at high bike speeds (`> 200 km/h`).

#### Impact Analysis
- **Schedule Impact**: 1–2 weeks to refactor MonoBehaviour traffic into Burst/Jobs or spatial grids.
- **Quality Impact**: Traffic rubber-banding, erratic braking in front of player, or forced reduction to empty-feeling streets.
- **Scope Impact**: Lower AI vehicle count on City boulevards and Circuit grid.
- **Cost Impact**: Engineering rework in Phase 5/9.

#### Affected Systems/Features
- Traffic AI, Road & World Streaming splines, Mission & Race Modes (Circuit opponents), Near-Miss/Economy events.

#### Mitigation Strategy
- **Prevention (reduce probability):**
  - Commit in `ADR-003` to a **spline-indexed spatial grid** (vehicles query occupancy on lane-spline segments in $O(1)$ without NavMesh or heavy raycasts) combined with **Burst + Jobs** (`com.unity.burst`, `com.unity.mathematics`) and **object pooling** (`engine-code.md`: zero runtime `Instantiate`/`Destroy`). *(Owner: `ai-programmer` + `unity-dots-specialist`, Deadline: Phase 1 ADR / Phase 5)*
  - Implement 3-tier distance-LOD update cadence (`< 80 m` full 60 Hz, `80–250 m` 15–20 Hz kinematic, `> 250 m` recycled to pool). *(Owner: `ai-programmer`, Deadline: Phase 5)*
- **Contingency (reduce impact if it occurs):**
  - Dynamically scale max active pooled vehicles and stagger mid-tier AI ticks across 2–4 frames (time-sliced ring buffer) to guarantee `<= 2.0 ms` hard ceiling. *(Owner: `ai-programmer`)*

#### Current Status
- **Status**: Open
- **Last Reviewed**: 2026-11-12
- **Trend**: Stable
- **Notes**: `com.unity.burst`, `com.unity.mathematics`, and `com.unity.splines` explicitly earmarked in `PHASE_0_UNITY_AUDIT.md`.

---

### Risk: 3D Asset Licensing, OEM IP Contamination & Missing Blender Pipeline

#### Identification
- **ID**: `RISK-0005`
- **Identified By**: `art-director` (`PHASE_0_UNITY_AUDIT.md`, `ASSET_PRODUCTION_STRATEGY.md`)
- **Date Identified**: 2026-11-12
- **Category**: External

#### Assessment
- **Probability**: High
- **Impact**: Critical
- **Risk Score**: **Critical**

#### Description
Because MOTO VERSE is a commercial product (`project.yaml: goal: sell`), importing unvetted "free" 3D motorcycle/car/prop models from online marketplaces risks `CC-BY-NC`, `CC-BY-ND`, `CC-BY-SA`, or "Editorial Use Only" license violations as well as real-world OEM trademarks/trade dress (`BMW`, `Suzuki`, `Yamaha`, real storefronts from `REF-01`–`REF-06`). Additionally, **Blender is currently not installed**, while `3ds Max 2018` is better suited to architectural/road kits than modern high-to-low motorcycle baking and glTF/FBX humanoid rigs; flawed third-party bike rigs also break fork/caliper/wheel pivot rules.

#### Trigger Conditions
- Any asset placed in `Assets/` without an `APPROVED` entry in `ASSET_LICENSE_LEDGER.json`.
- Real OEM badges, model names, or un-cleared license plates visible in builds or screenshots.
- Blender 4.x LTS not installed before Phase 3 Hero Bike #1 modeling/rigging begins.

#### Impact Analysis
- **Schedule Impact**: 2–6 weeks if contaminated assets must be stripped and remodeled late in production.
- **Quality Impact**: Mismatched texel density, broken brake calipers spinning with wheels, legal DMCA/storefront takedown risk at Steam/Epic launch.
- **Scope Impact**: Blocked commercial release (`goal: sell` invalidated).
- **Cost Impact**: Legal exposure or emergency contract art replacement.

#### Affected Systems/Features
- All 3 Hero Motorcycles, Rider Rig, Traffic Vehicles, City/Mountain/Circuit Environments, Fonts & Audio packs.

#### Mitigation Strategy
- **Prevention (reduce probability):**
  - Enforce the **Quarantine-to-Production Gate** (`E:\MOTO-VERSE-RAW\Quarantine\` -> Audit/Sanitize OEM badges -> `ASSET_LICENSE_LEDGER.json` `APPROVED` -> `Assets/Art/`) defined in `ASSET_PRODUCTION_STRATEGY.md`. *(Owner: `art-director`, Deadline: Phase 1–9)*
  - Install **Blender 4.x LTS** on `E:\Tools\Blender\` (`ENG-GATE-06`) for custom in-house Hero Bikes (`Custom-InHouse`) + Rider Rigging + Cycles high-to-low baking, while leveraging installed **3ds Max 2018** for modular City buildings, skybridges, pit lane, and road kits. *(Owner: `technical-artist` + User, Deadline: Before Phase 3)*
  - Run automated prefab pivot & `/asset-audit` checks before any asset merges into main branch. *(Owner: `technical-artist`, Deadline: Phase 3–9)*
- **Contingency (reduce impact if it occurs):**
  - Immediately quarantine/revert offending asset from Git history (`Assets/Art/`), replace with greybox/in-house Blender mesh, and update `ASSET_LICENSE_LEDGER.json` status to `REJECTED`. *(Owner: `art-director`)*

#### Current Status
- **Status**: Mitigating
- **Last Reviewed**: 2026-11-12
- **Trend**: Decreasing (strategy & JSON schema already drafted)
- **Notes**: `ASSET_PRODUCTION_STRATEGY.md` establishes strict `Custom-InHouse`, `CC0-1.0`, `CC-BY-4.0`, `Unity-Asset-Store-Standard`, `Fab-Standard`, and `SIL-OFL-1.1` allowlist.

---

### Risk: Open-World Multi-Biome & Multi-Bike Scope Creep

#### Identification
- **ID**: `RISK-0006`
- **Identified By**: `producer` (`game-concept.md`, `ASSET_PRODUCTION_STRATEGY.md`)
- **Date Identified**: 2026-11-12
- **Category**: Schedule

#### Assessment
- **Probability**: High
- **Impact**: Major
- **Risk Score**: **High**

#### Description
MOTO VERSE targets three distinct interconnected biomes (`Metropolitan City`, `Mountain Highways`, `Sunset Racing Circuit`), three bespoke motorcycle archetypes (`Street Sportbike`, `Supersport Track`, `Adventure Touring`), dynamic `Midday`/`Sunset`/`Rainy Night` weather, AI traffic, missions, economy, and a 3D Pit Garage—estimated at 12–18 months for a small team. Expanding biome geometry, extra bikes, or post-v1 features (e.g., online multiplayer, photo-mode suites, extra regions) before proving the core bike + greybox loop risks stalling in permanent pre-production.

#### Trigger Conditions
- World building or Hero Bikes #2/#3 start before `Milestone A` (Hero Bike #1 + Rider IK) passes PlayMode exit gate.
- Feature requests (multiplayer, extra regions beyond A/C/G, extra vehicle classes) added without cutting equivalent scope.
- Milestone exit dates slip by `> 20%` without `/scope-check`.

#### Impact Analysis
- **Schedule Impact**: 3–6+ month delay or unfinished "wide-as-an-ocean, shallow-as-a-puddle" game.
- **Quality Impact**: Unpolished physics, half-finished city districts, inconsistent art quality across regions.
- **Scope Impact**: Forces late emergency cuts across regions or garage depth.
- **Cost Impact**: Burnout / unsustainable production duration.

#### Affected Systems/Features
- Phase 3–8 deliverables, Regions A/C/G size, Hero Bike #2 & #3 schedules, Game Modes & 3D Garage.

#### Mitigation Strategy
- **Prevention (reduce probability):**
  - Enforce the **Hard Production Rule** (`ASSET_PRODUCTION_STRATEGY.md` Section 5.1): zero open-world or Bike #2/#3 production until `Milestone A` passes PlayMode & Visual Gate on the greybox track. *(Owner: `producer`, Deadline: Phase 3 Exit)*
  - Strictly lock v1 to single-player offline (`game-concept.md`) and the 3 benchmarked biomes/bikes (`REF-01`–`REF-06`), executing `/scope-check` at every milestone review (`Phase 3`, `6`, `7`, `8`). *(Owner: `producer` + `game-designer`, Deadline: Continuous)*
  - Reuse shared foundations across regions: 1 Rider Rig/IK controller across all 3 bikes (swapping posture profiles + suit skins), 1 Pit Garage prefab linked to `REF-05` `01/02` bays, and 1 spline road/mission framework across all 3 modes. *(Owner: `technical-director`, Deadline: Phase 4–7)*
- **Contingency (reduce impact if it occurs):**
  - Invoke CCGS `/cut` skill at Phase 6 (Vertical Slice) or Phase 7 (Alpha) to scope Region C/A footprints to focused 2–5 km signature corridors or defer Hero Bike #3 (`Adventure Touring`) to a free post-launch DLC update while preserving Street Sportbike + Supersport Track + all 3 biomes for v1.0 launch. *(Owner: `producer`)*

#### Current Status
- **Status**: Mitigating
- **Last Reviewed**: 2026-11-12
- **Trend**: Stable
- **Notes**: `Milestone A` vertical anchor and single-player v1 scope boundary are already codified in `game-concept.md` and `ASSET_PRODUCTION_STRATEGY.md`.

---

## 4. Governance & Next Immediate Actions

1. **Complete Phase 1 Design & Architecture:** Finalize and review all 7 MVP GDDs, master [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md), `UNITY_6_TECHNICAL_BLUEPRINT.md`, and `ADR-001`–`ADR-010`, then run `/review-all-gdds`, `/consistency-check`, `/architecture-review`, and `/gate-check technical-setup`.
2. **Execute User Engine Gate (`Phase 1 -> Phase 2`):** Complete the interactive Windows UAC run to finish installing the downloaded **Unity Hub (`3.22.6`) + Unity 6.3 LTS (`6000.3.28f1`) + Win64 IL2CPP** packages onto **`E:\Unity\`** (plus Blender 4.x LTS & IDE/.NET 8 SDK onto `E:\Tools\`) and visually confirm before generating the Unity project.
3. **Update Stage Tracker:** Advance [stage.txt](file:///E:/MOTO-VERSE/production/stage.txt) and [project.yaml](file:///E:/MOTO-VERSE/project.yaml) at each gate sign-off (`Concept` -> `Pre-Production` -> `Production`).
