# MOTO VERSE — CCGS Skill & Native Agent Usage Plan

**Framework Source (Read-Only Reference):** `C:\Users\PRASHANSHA\Downloads\game studio\my-game\.agents\plugins\ccgs\` (CCGS v1.3.0)
**Project Root:** `E:\MOTO-VERSE\`
**Audit Date:** 2026-11-12
**Status:** Verified against disk inventory (`78` skills, `49` agents, `14` glob rules + `rules/AGENTS.md`, `131` supporting files, `docs/engine-reference/unity/`).

---

## 1. Framework Discovery & Integration Rules

1. **Zero Duplication / Zero Mutation:**
   - The CCGS plugin lives inside `C:\Users\PRASHANSHA\Downloads\game studio\my-game\.agents\plugins\ccgs\`.
   - `my-game\` and `CCGS-Endless-Runner` (not present on disk in `game studio\`; `D:\3D Endless Runner` is an empty folder) will **not** be modified, renamed, or copied wholesale into `MOTO-VERSE\`.
2. **Antigravity Native Agent Invocation & Registration Findings:**
   - Verified via Antigravity `GetAllPlugins` (`LanguageServerService`) and `agy.exe plugin validate`: the `ccgs` v1.3.0 plugin in `my-game\.agents\plugins\ccgs\` is structurally valid (`49` agents, `78` skills, `15` rule entries reported by `plugin validate`: `14` `.agents/plugins/ccgs/rules/*.md` + `rules/AGENTS.md`), while `GetAllPlugins` **does not traverse NTFS junctions** (tested and cleaned up) and only loads workspace-local or global plugins into `<subagents>` at **session start / reload**.
   - Per `my-game/AGENTS.md` and `my-game/ANTIGRAVITY_PHASE6_VALIDATION.md`, CCGS native agents are invoked by their **exact unprefixed names** (never `ccgs:<role>`). Two supported Antigravity mechanisms preserve `my-game\` unmodified and avoid duplicating CCGS inside `E:\MOTO-VERSE\`:
     1. **In-session native bridge (`define_subagent`):** Registers unprefixed CCGS specialist subagents directly from `my-game\.agents\plugins\ccgs\agents\<role>.md` and invokes them via `invoke_subagent` (verified active for 6 Phase 1 specialists).
     2. **Cross-session global install (`agy plugin install`, requires user approval):** Running `agy.exe plugin install "C:\Users\PRASHANSHA\Downloads\game studio\my-game\.agents\plugins\ccgs"` installs `ccgs` cleanly into `%USERPROFILE%\.gemini\config\plugins\ccgs` without touching `my-game\` or copying the framework into `E:\MOTO-VERSE\`, registering all 49 agents natively across new/reloaded sessions.
3. **Engine Reference Grounding:**
   - All Unity C# and subsystem work consults `my-game\docs\engine-reference\unity\` (`VERSION.md`, `current-best-practices.md`, `deprecated-apis.md`, `breaking-changes.md`, `PLUGINS.md`, `modules/*.md`, `plugins/*.md`).
4. **Rigor & Automation Profile (Verified Active):**
   - `E:\MOTO-VERSE\project.yaml` is configured with **`modes.rigor: full`** and **`modes.automation: guided`**, verified via `ccgs-config.mjs resolve_config` and `ccgs-runtime.mjs project-state` (`rigor: full`, `automation: guided`, `team.size: studio`, `engine: Unity 6.3 LTS`, `stage: Concept`).

---

## 2. Skill-to-Task & Agent Mapping Matrix

Every skill and agent listed below was verified on disk under `C:\Users\PRASHANSHA\Downloads\game studio\my-game\.agents\plugins\ccgs\`.

| Development Area | Existing CCGS Skills (Actual Names) | Native CCGS Agents (Unprefixed) | Phase(s) | How It Will Be Applied in MOTO VERSE |
| :--- | :--- | :--- | :--- | :--- |
| **Studio Onboarding & Config** | `start`, `project-settings`, `project-stage-detect`, `next-step`, `onboard` | `producer`, `technical-director` | Phase 0–9 | Initialize `project.yaml` (`rigor: full`, `engine.name: unity`), track stage transitions (`Concept` -> `Systems Design` -> `Architecture` -> `Pre-Production` -> `Production`), enforce stage gates. |
| **Unity Engine Setup** | `setup-engine`, `adopt` | `unity-specialist`, `technical-director`, `devops-engineer` | Phase 0, 2 | Pin Unity `6.3 LTS` (`6000.3.x`), record installed editor version gap in `VERSION.md`, configure URP/RenderGraph, Input System, Addressables, Cinemachine 3.x, Unity Test Framework, and Git setup. |
| **Game Concept & Systems Design** | `brainstorm`, `map-systems`, `design-system`, `quick-design`, `review-all-gdds`, `consistency-check`, `design-review`, `balance-check`, `propagate-design-change` | `creative-director`, `game-designer`, `systems-designer`, `economy-designer` | Phase 1, 6, 7 | Author `game-concept.md`, decompose into `systems-index.md` (Motorcycle Physics, Rider IK, World Streaming, Traffic AI, Missions/Racing, Garage/Economy, Weather/Lighting, Camera, Audio, UI), write 8-section GDDs, check cross-system consistency and progression economy. |
| **Game Architecture & ADRs** | `create-architecture`, `architecture-decision`, `architecture-review`, `create-control-manifest` | `technical-director`, `lead-programmer`, `unity-specialist`, `engine-programmer` | Phase 1, 2–8 | Author master `architecture.md`, create ADRs for **URP vs HDRP**, **Raycast Suspension vs WheelCollider**, **Monobehaviour vs DOTS/Jobs for Traffic**, **UI Toolkit vs UGUI**, **Addressables World Streaming**, generate `control-manifest` and TR traceability matrix. |
| **Art Direction & 3D Asset Pipeline** | `art-bible`, `asset-spec`, `asset-audit`, `content-audit` | `art-director`, `technical-artist`, `unity-shader-specialist`, `world-builder` | Phase 0–4, 7, 8 | Author 9-section `art-bible.md` grounded in the 6 reference images (PBR realism, lighting/mood per biome & weather, silhouette, poly/texture budgets), define per-asset specs (Motorcycles, Rider, Roads, Buildings, Props), audit asset naming, LODs, and VRAM budgets. |
| **Motorcycle Physics & Vehicle Dynamics** | `prototype`, `design-system`, `dev-story`, `code-review` | `gameplay-programmer`, `engine-programmer`, `unity-specialist`, `systems-designer`, `prototyper` | Phase 2, 3 | Spike/prototype core lean, countersteering, raycast/WheelCollider suspension, gearbox/RPM/torque curve, wet-road grip modifier, wheelie/stoppie, airborne stabilization, and ScriptableObject tuning profiles. |
| **Character Rigging, Rider IK & Lights/Shaders** | `asset-spec`, `dev-story`, `team-polish`, `code-review` | `technical-artist`, `unity-shader-specialist`, `gameplay-programmer`, `art-director` | Phase 3, 8 | Implement humanoid rider rig, Animator state machine, Animation Rigging two-bone/multi-aim IK (hands on bars, feet on pegs, cornering hang-off), Shader Graph wet asphalt/clearcoat paint/headlight & brake-light emissives. |
| **World Building & Environment Design** | `team-level`, `design-system`, `asset-spec`, `asset-audit` | `level-designer`, `world-builder`, `art-director`, `technical-artist`, `unity-addressables-specialist` | Phase 4, 5 | Construct modular/spline 3D roads, intersections, tunnels, bridges, mountain terrain, city skyline, and racing circuit; configure Addressables additive scene/chunk streaming and occlusion culling. |
| **Traffic & Vehicle AI** | `design-system`, `architecture-decision`, `dev-story`, `perf-profile` | `ai-programmer`, `unity-dots-specialist`, `engine-programmer`, `performance-analyst` | Phase 5 | Implement lane-spline graph navigation, junction traffic light rules, IDM/braking spacing, raycast obstacle avoidance, object-pooled spawn/despawn, Burst/Jobs distance-LOD simulation within the CCGS `2 ms` AI frame budget (`ai-code.md`). |
| **Camera System & Cinematics** | `design-system`, `ux-design`, `dev-story` | `gameplay-programmer`, `unity-specialist`, `technical-artist`, `ux-designer` | Phase 2, 8 | Configure Cinemachine 3.x (`CinemachineCamera`) chase, close, first-person helmet, handlebar, and orbital garage/cinematic cameras with speed-based FOV, lean tilt, collision avoidance, and impulse shake. |
| **Gameplay Modes, Missions & Garage** | `create-epics`, `create-stories`, `story-readiness`, `dev-story`, `story-done`, `vertical-slice` | `game-designer`, `gameplay-programmer`, `economy-designer`, `systems-designer`, `producer` | Phase 1, 2, 6, 7 | Break epics into verifiable stories; build reusable mission/checkpoint/timer/stunt framework, 3D interactive garage, material/part customization, upgrade economy, and JSON save system (`data-files.md`). |
| **UI / UX & Accessibility** | `ux-design`, `ux-review`, `team-ui`, `localize` | `ux-designer`, `ui-programmer`, `unity-ui-specialist`, `accessibility-specialist`, `localization-lead` | Phase 1, 6–8 | Design Main Menu, Mode Select, 3D Garage UI, Settings, Pause, Race/Ride HUD (speedometer, RPM, gear, ABS/TCS, minimap, compass, objective tracker) via UI Toolkit (`UXML`/`USS`) + MVVM bindings (`ui-code.md`: UI never owns game state). |
| **Audio System** | `team-audio`, `design-system`, `dev-story` | `audio-director`, `sound-designer`, `unity-specialist`, `gameplay-programmer` | Phase 3, 8 | Author sonic palette & SFX spec; implement procedural/layered RPM+throttle+gear-shift engine audio, exhaust pop, tyre scrub, wind noise, rain/environment ambience, traffic Doppler, and Unity Audio Mixer snapshots. |
| **Testing, QA & Verification** | `test-setup`, `test-helpers`, `qa-plan`, `team-qa`, `smoke-check`, `regression-suite`, `soak-test`, `playtest-report`, `bug-report`, `bug-triage`, `test-evidence-review`, `test-flakiness` | `qa-lead`, `qa-tester`, `devops-engineer`, `unity-specialist` | Phase 2–9 | Configure Unity Test Framework (`EditMode` & `PlayMode` under `Assets/Tests/`), write physics/gearbox/save unit tests and scene integration tests, execute CLI `-runTests -batchmode`, run soak tests for memory leaks, log bugs and verify evidence. |
| **Performance, Profiling & Optimization** | `perf-profile`, `team-polish`, `tech-debt`, `scope-check`, `cut` | `performance-analyst`, `engine-programmer`, `technical-artist`, `unity-dots-specialist`, `unity-shader-specialist` | Phase 2, 8, 9 | Enforce `engine-code.md` (zero GC allocs in `Update`/`FixedUpdate`), GPU Resident Drawer, LOD groups, GPU instancing, occlusion culling, Unity Profiler CPU/GPU/Memory audits against 60 FPS target on RTX 4060 / 16 GB RAM. |
| **Production Governance & Release** | `sprint-plan`, `sprint-status`, `estimate`, `gate-check`, `milestone-review`, `retrospective`, `security-audit`, `release-checklist`, `launch-checklist`, `team-release`, `write-changelog`, `patch-notes`, `hotfix`, `day-one-patch` | `producer`, `release-manager`, `security-engineer`, `devops-engineer`, `technical-director`, `community-manager` | Phase 1–9 | Sprint tracking, milestone go/no-go reviews, save-file validation (`security-audit`), standalone Windows IL2CPP/Mono build verification, and release readiness. |

---

## 3. Applicable CCGS Rules (14 Plugin Rules)

All code, assets, scenes, and docs in `MOTO-VERSE` will adhere to the 14 rules located at `my-game\.agents\plugins\ccgs\rules\`:

1. `AGENTS.md` — Config resolution (`ccgs-config.mjs`), collaboration/automation protocol, unprefixed subagent orchestration.
2. `ai-code.md` — AI update budget capped at **2 ms per frame maximum** (critical for traffic AI).
3. `data-files.md` — Strict valid JSON schema validation for config/save/vehicle data files.
4. `design-docs.md` — Standard 8-section GDD structure (`Overview`, `Player Fantasy`, `Detailed Rules`, `Formulas`, `Edge Cases`, `Dependencies`, `Tuning Knobs`, `Acceptance Criteria`).
5. `engine-code.md` — **Zero heap allocations in hot paths** (`Update`, `FixedUpdate`, physics, rendering); pool and reuse buffers.
6. `gameplay-code.md` — **No hardcoded gameplay constants**; externalize tuning to ScriptableObjects / JSON data files.
7. `network-code.md` — Reserved if multiplayer is ever scoped later (single-player offline first).
8. `prototype-code.md` — Throwaway spikes isolated under `prototypes/` and clearly labelled temporary.
9. `scene-files.md` — Never corrupt `.unity`, `.prefab`, or `.asset` YAML/GUIDs; edit through Unity Editor whenever reachable.
10. `shader-code.md` — SRP/URP Shader Graph & HLSL standards, mobile/PC scalability, keyword discipline.
11. `test-standards.md` — Descriptive scenario-based Unity Test Framework naming under `Assets/Tests/`.
12. `ui-code.md` — UI never owns or directly mutates game state (MVVM / event-command pattern).
13. `agent-memory.md` — Durable role notes per specialist when using CCGS runtime.
14. `narrative.md` & `skill-authoring.md` — Lore consistency (world/region signage) and truthful check reporting (never claim a check ran if it did not).

---

## 4. Phase-by-Phase Execution Workflow

1. **Phase 0 (Completed):** Completed Hardware, Disk, Unity, CCGS, and Reference Image audits (`REF-01`–`REF-06`), migrated `MOTO-VERSE` cleanly to `E:\MOTO-VERSE` with SHA-256 parity verification, initialized `project.yaml` (`rigor: full`, `automation: guided`) and `production\stage.txt` (`Concept`), and resolved native CCGS subagent invocation via `define_subagent`.
2. **Phase 1 (Reconciled & MVP Design Complete):** Completed all **7/7 MVP GDDs** (`Input & Assists`, `Road & World Streaming`, `Motorcycle Physics`, `Camera System`, `Rider IK & Animation`, `Audio System`, `UI Toolkit HUD/Menus`), reconciled `architecture.md`, `UNITY_6_TECHNICAL_BLUEPRINT.md`, and `ROADMAP.md` (`120 Hz` physics tick, 16-runtime + 1-Editor + 2-Test `.asmdef` DAG, unified contracts), reviewed and **Accepted** `ADR-001`–`ADR-003`, and authored `ADR-004`–`ADR-010` (`Proposed`). Installed `ccgs` `v1.3.0` globally (`78` skills, `49` agents, `15` rules, `2` hooks) via `agy.exe plugin install` (cross-session reload required for full `<subagents>` UI discovery). Pending formal `/review-all-gdds`, `/architecture-review` sign-off on `ADR-004`–`010`, and Unity 6.3 LTS Editor UAC installation.
3. **Phase 2 (Gated on Unity 6.3 LTS Installation):** Blocked until **Unity Hub + Unity 6.3 LTS (`6000.3.x`) + `windows-il2cpp`** are approved and installed under `E:\Unity\`. Once verified, generate the URP 3D Unity project on `E:\MOTO-VERSE`, configure Test Framework, ProBuilder greybox track, sub-stepped motorcycle physics, `InputSystem`, and Cinemachine 3.x chase camera.
4. **Phases 3–9:** Progressively execute Milestone A (Hero Bike #1 + Rider IK + Audio) -> Environments & World Streaming -> Traffic AI (`<= 2.0 ms`) -> Missions, Economy & Save Persistence (Vertical Slice) -> 3D Garage & Bikes #2–#3 (Alpha) -> Dynamic Weather/Rainy Night, Full UI & Polish (Beta) -> Profiling, Soak QA & Win64 Release Candidate.

---

## 5. Verified CCGS Execution Log (Phase 0 & Phase 1)

| Phase | Actual CCGS Skills Consulted & Applied | Actual Native Agent Invoked (Unprefixed) | Conversation ID / Verification | Produced Artifacts in `E:\MOTO-VERSE` |
| :--- | :--- | :--- | :--- | :--- |
| **Phase 0** | `start`, `setup-engine` (incl. `7.5-scaffold.md`), `project-settings` (`ccgs-config.mjs`, `ccgs-runtime.mjs`) | Coordinator + User-approved storage/pipeline checks | Verified via `ccgs-config.mjs resolve_config`, `ccgs-runtime.mjs project-state`, SHA-256 migration parity (`23_FILES_IDENTICAL`) | [project.yaml](file:///E:/MOTO-VERSE/project.yaml), [stage.txt](file:///E:/MOTO-VERSE/production/stage.txt), [PHASE_0_HARDWARE_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md), [PHASE_0_UNITY_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_UNITY_AUDIT.md), [REFERENCE_IMAGE_ANALYSIS.md](file:///E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md), [CCGS_SKILL_USAGE_PLAN.md](file:///E:/MOTO-VERSE/docs/CCGS_SKILL_USAGE_PLAN.md) |
| **Phase 1 (Concept)** | `brainstorm`, `start` | `creative-director` (`creative-director.md`) | `d4620fdb-75fc-47cc-a3ab-818ccaf6a09c` (Completed & Read) | [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md) |
| **Phase 1 (Art)** | `art-bible`, `asset-spec`, `asset-audit` | `art-director` (`art-director.md`) | `45c03444-ceb4-4ad4-aa8b-114f23563909` (Completed & Read) | [art-bible.md](file:///E:/MOTO-VERSE/design/art/art-bible.md), [ASSET_PRODUCTION_STRATEGY.md](file:///E:/MOTO-VERSE/design/art/ASSET_PRODUCTION_STRATEGY.md) |
| **Phase 1 (Design — 7/7 MVP)** | `map-systems`, `design-system`, `review-all-gdds`, `consistency-check` | `game-designer` (`game-designer.md`) × 4 parallel specialists | `37468e7c...`, `42877179...` (Input & UI), `b0b35096...` (World), `47b6ffd8...` (Camera & IK), `b41ed392...` (Audio) — all 7/7 MVP GDDs verified via `gdd-structure-check` | [systems-index.md](file:///E:/MOTO-VERSE/design/gdd/systems-index.md), [input-assists-gdd.md](file:///E:/MOTO-VERSE/design/gdd/input-assists-gdd.md), [road-world-streaming-gdd.md](file:///E:/MOTO-VERSE/design/gdd/road-world-streaming-gdd.md), [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md), [camera-system-gdd.md](file:///E:/MOTO-VERSE/design/gdd/camera-system-gdd.md), [rider-ik-animation-gdd.md](file:///E:/MOTO-VERSE/design/gdd/rider-ik-animation-gdd.md), [audio-system-gdd.md](file:///E:/MOTO-VERSE/design/gdd/audio-system-gdd.md), [ui-toolkit-hud-menus-gdd.md](file:///E:/MOTO-VERSE/design/gdd/ui-toolkit-hud-menus-gdd.md) |
| **Phase 1 (Architecture & ADRs)** | `create-architecture`, `architecture-decision`, `architecture-review` | `technical-director` (`technical-director.md`) | `509cd68e-064e-47b3-8888-66abd2d5752a` (`ADR-001`–`003` Accepted after review; `ADR-004`–`007` Proposed; `adr-status` verified `10` ADRs) | [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md), `adr-001`–`adr-007` |
| **Phase 1 (Unity Blueprint & Review)** | `setup-engine`, `create-architecture`, `architecture-review` (`lens-engine.md`) | `unity-specialist` (`unity-specialist.md`) | `8cc2b120-21ba-4d2c-bcdb-2467f1ff7bc0` (`ADR-008`–`010` Proposed; Unity 6.3 LTS compatibility review of `ADR-001`–`003`; zero fake Unity files) | [UNITY_6_TECHNICAL_BLUEPRINT.md](file:///E:/MOTO-VERSE/docs/architecture/UNITY_6_TECHNICAL_BLUEPRINT.md), `adr-008`–`adr-010` |
| **Phase 1 (Production)** | `create-epics`, `sprint-plan`, `gate-check` | `producer` (`producer.md`) | `fe9a1be4-a313-40f7-9c18-a99aeaae2ccb` (Reconciled roadmap paths, MVP deliverables & Unity/UAC gate status) | [ROADMAP.md](file:///E:/MOTO-VERSE/production/ROADMAP.md) |


