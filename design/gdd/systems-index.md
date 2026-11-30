# Systems Index: MOTO VERSE

> **Status**: Draft
> **Created**: 2026-11-12
> **Last Updated**: 2026-11-12
> **Source Concept**: [REFERENCE_IMAGE_ANALYSIS.md](file:///E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md) & [project.yaml](file:///E:/MOTO-VERSE/project.yaml)

---

## Overview

MOTO VERSE is an open-world motorcycle driving simulator built in Unity 6.3 LTS (URP) targeting 60 FPS at 1080p on PC. Its core gameplay spans a 30-second micro-loop (countersteering into corners, modulating throttle/brakes through apexes, threading traffic, and managing tyre grip in shifting conditions), a 5–15 minute meso-loop (urban checkpoint rides across Region A Metropolitan City, long-distance mountain expeditions through Region C alpine tunnels and cliffs, and multi-lap races at Region G Sunset Circuit), and a session-level macro-loop (earning currency and reputation to acquire, visually customize, and mechanically tune multiple motorcycle archetypes in the 3D Garage). All systems are designed to uphold four pillars: **Authentic Visceral Motorcycle Feel**, **Seamless Open-World Diversity**, **Meaningful Machine Identity & Customization**, and **Dynamic Atmospheric Immersion**.

### System Rationale & Relationship Analysis

1. **Input & Assists (ABS/TCS/EBS)** *(Core · Foundation · MVP)* — Captures player analog/digital riding inputs (steer, throttle, front/rear brake, clutch, shift, rider tuck, camera switch) and exposes active rider-aid presets (`ABS`, `TCS`, `EBS`, `Stability Assist`). Placing input normalization and assist configuration at the Foundation layer lets every gameplay and UI system bind cleanly to a unified `BikeControlFrame` contract while preserving a zero-cycle interface for closed-loop slip/pitch modulation.
2. **Road & World Streaming** *(Core · Foundation · MVP)* — Streams spline-based modular road chunks, terrain tiles, tunnels, FIA kerbs, and floating-origin world coordinates across City, Mountain, and Circuit biomes within the 6,144 MB VRAM / 10,240 MB RAM budgets. Every spatial system (Motorcycle Physics, Traffic AI, Weather, Mission checkpoints, Audio surface SFX) reads surface type IDs, road splines, and elevation data from this foundation.
3. **Motorcycle Physics** *(Gameplay · Core · MVP)* — The mechanical heart of the 30-second loop. Simulates engine torque/RPM/gearbox, speed-dependent countersteering and target lean angle, combined-slip Pacejka tyre grip with wetness scaling, front/rear suspension spring-dampers, wheelie/stoppie pitch dynamics, and tunable stability assist inside a deterministic `FixedUpdate` pipeline using ScriptableObject bike specs. Consumes `BikeControlFrame` and road surface data; broadcasts `BikeTelemetrySnapshot` to Camera, Rider IK, Audio, HUD, and Mission tracking.
4. **Camera System** *(Core · Presentation · MVP)* — Translates motorcycle speed, lean angle, pitch (wheelie/stoppie), and suspension compression into responsive chase, helmet-visor, tank, and cinematic orbit cameras with speed-linked FOV and horizon-roll blending. Reads `BikeTelemetrySnapshot` and input camera-toggle commands so high-speed leans feel dramatic without inducing motion sickness.
5. **Rider IK & Animation** *(Gameplay · Presentation · MVP)* — Drives procedural Animation Rigging IK targets on the humanoid rider (handlebar grips, brake/clutch fingers, footpegs, aerodynamic tank tuck, inside knee-drop hang-off at high lean, head apex-look, and upright touring posture). Separates chassis roll from rider body hang-off angle so visual weight transfer matches physical cornering forces.
6. **Audio System** *(Audio · Presentation · MVP)* — Synthesizes continuous RPM- and load-driven engine/exhaust audio, gearshift transients, tyre scrub/skid pitch from slip ratios, wind rush scaled by airspeed and tuck state, suspension thuds, and rain/tunnel acoustic reverb zones. Consumes `BikeTelemetrySnapshot`, surface IDs, and weather intensity.
7. **UI Toolkit HUD/Menus** *(UI · Presentation · MVP)* — Renders the diegetic/vector HUD seen in the visual benchmarks (bottom-right circular RPM/speedometer with `km/h`, Gear, `ABS/TCS/EBS` indicators, fuel gauge; top/bottom-left minimap; top compass ribbon; mission/lap/position cards) and main/pause/garage menus in Unity UI Toolkit without GC spikes during gameplay.
8. **Save Persistence** *(Persistence · Foundation · Vertical Slice)* — Serializes player profile, owned motorcycles, installed 3D Garage parts/liveries, currency/reputation balances, mission/circuit records, and input/assist/graphics settings via versioned JSON/binary slots with atomic write protection. Kept dependency-free at the Foundation layer via plain data-transfer contracts.
9. **Weather & Day/Night** *(Gameplay · Core · Vertical Slice)* — Drives time-of-day sun elevation (golden hour, midday, sunset, night), volumetric/fog lighting profiles, rain VFX Graph precipitation, and the global `roadWetness` (`0.0–1.0`) parameter shared between the URP Wet-Asphalt PBR Shader and Motorcycle Physics' `ISurfaceConditionProvider` tyre grip multiplier.
10. **Traffic AI** *(Gameplay · Feature · Vertical Slice)* — Populates City boulevards and Mountain highways with lane-following cars, SUVs, and circuit race opponents within the `2.0 ms` AI frame budget (`project.yaml`). Uses Road & World Streaming spline lanes and queries `BikeTelemetrySnapshot` for proximity braking, overtaking, and near-miss detection.
11. **Mission & Race Modes** *(Gameplay · Feature · Vertical Slice)* — Orchestrates Checkpoint Rides (Region A City), Point-to-Point Expeditions (Region C Mountain), and Multi-Lap Circuit Races (Region G Pit Lane & Start Gantry) with countdown lights, lap/split timing, position tracking, traffic density rules, and weather presets. Emits completion results to Economy & Progression and HUD.
12. **Economy & Progression** *(Economy · Feature · Alpha)* — Balances currency faucets (race podiums, checkpoint time bonuses, expedition completions, clean near-miss/style payouts) against sinks (bike purchases, performance parts, tyres, visual cosmetics, repair/entry fees) and tracks player reputation tiers unlocking higher-class bikes and events.
13. **3D Garage & Upgrades** *(Progression · Feature · Alpha)* — Provides an interactive 3D pit/garage bay where players swap motorcycle archetypes (Street/Sport, Supersport Track, Adventure Touring), install performance parts (`EngineConfigSO`, `SuspensionConfigSO`, `TyreCompoundConfigSO` modifiers), and customize clearcoat paint slots, exhausts, plates, and panniers while previewing real-time stat deltas.

---

## Systems Enumeration

| # | System Name | Category | Priority | Status | Design Doc | Depends On |
|---|-------------|----------|----------|--------|------------|------------|
| 1 | Input & Assists (ABS/TCS/EBS) | Core | MVP | Designed | [input-assists-gdd.md](file:///E:/MOTO-VERSE/design/gdd/input-assists-gdd.md) | — |
| 2 | Road & World Streaming | Core | MVP | Designed | [road-world-streaming-gdd.md](file:///E:/MOTO-VERSE/design/gdd/road-world-streaming-gdd.md) | — |
| 3 | Motorcycle Physics | Gameplay | MVP | Designed | [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) | Input & Assists (ABS/TCS/EBS), Road & World Streaming |
| 4 | Camera System | Core | MVP | Designed | [camera-system-gdd.md](file:///E:/MOTO-VERSE/design/gdd/camera-system-gdd.md) | Motorcycle Physics, Input & Assists (ABS/TCS/EBS) |
| 5 | Rider IK & Animation | Gameplay | MVP | Designed | [rider-ik-animation-gdd.md](file:///E:/MOTO-VERSE/design/gdd/rider-ik-animation-gdd.md) | Motorcycle Physics, Input & Assists (ABS/TCS/EBS) |
| 6 | Audio System | Audio | MVP | Designed | [audio-system-gdd.md](file:///E:/MOTO-VERSE/design/gdd/audio-system-gdd.md) | Motorcycle Physics, Road & World Streaming, Weather & Day/Night |
| 7 | UI Toolkit HUD/Menus | UI | MVP | Designed | [ui-toolkit-hud-menus-gdd.md](file:///E:/MOTO-VERSE/design/gdd/ui-toolkit-hud-menus-gdd.md) | Motorcycle Physics, Input & Assists (ABS/TCS/EBS), Mission & Race Modes, Economy & Progression, 3D Garage & Upgrades, Weather & Day/Night, Save Persistence |
| 8 | Save Persistence | Persistence | Vertical Slice | Not Started | — | — |
| 9 | Weather & Day/Night | Gameplay | Vertical Slice | Not Started | — | Road & World Streaming |
| 10 | Traffic AI | Gameplay | Vertical Slice | Not Started | — | Road & World Streaming, Motorcycle Physics |
| 11 | Mission & Race Modes | Gameplay | Vertical Slice | Not Started | — | Motorcycle Physics, Road & World Streaming, Traffic AI, Weather & Day/Night |
| 12 | Economy & Progression | Economy | Alpha | Not Started | — | Mission & Race Modes, Save Persistence |
| 13 | 3D Garage & Upgrades | Progression | Alpha | Not Started | — | Motorcycle Physics, Economy & Progression, Save Persistence |

---

## Categories

| Category | Description | Typical Systems |
|----------|-------------|-----------------|
| **Core** | Foundation and vehicle-control infrastructure other systems depend on | Input & Assists (ABS/TCS/EBS), Road & World Streaming, Camera System |
| **Gameplay** | Moment-to-moment simulation, world dynamics, AI, and race rules | Motorcycle Physics, Rider IK & Animation, Weather & Day/Night, Traffic AI, Mission & Race Modes |
| **Progression** | Machine acquisition, mechanical upgrades, and visual customization | 3D Garage & Upgrades |
| **Economy** | Currency faucets, sinks, and player reputation/unlock pacing | Economy & Progression |
| **Persistence** | Profile, garage inventory, records, and settings serialization | Save Persistence |
| **UI** | UI Toolkit HUD overlays, minimaps, gauges, and menu flows | UI Toolkit HUD/Menus |
| **Audio** | Dynamic powertrain synthesis, tyre/wind SFX, and acoustic zones | Audio System |

*(Note: `Narrative` and `Meta` categories are omitted for the initial Concept-to-Alpha scope; tutorial/accessibility hooks live under UI Toolkit HUD/Menus and Input & Assists.)*

---

## Priority Tiers

| Tier | Definition | Target Milestone | Design Urgency |
|------|------------|------------------|----------------|
| **MVP** | Required for the core riding loop to function. Without these, you cannot test "does riding a motorcycle feel exhilarating and readable?" | First playable prototype (test track + single bike) | Design FIRST |
| **Vertical Slice** | Required for a complete, atmospheric slice of City, Mountain, and Circuit gameplay with traffic, weather, and saved state. | Vertical slice / playable demo | Design SECOND |
| **Alpha** | Full progression and customization meta-loop across all bike archetypes and upgrade tiers. | Alpha milestone | Design THIRD |
| **Full Vision** | Content expansion, additional regions/bikes, photo mode, and leaderboard/analytics polish. | Beta / Release | Design as needed |

---

## Dependency Map

### Foundation Layer (no dependencies)

1. **Input & Assists (ABS/TCS/EBS)** — Captures raw hardware inputs, applies steering sensitivity curves, and manages rider-assist configuration without hard dependencies on physics internals.
2. **Road & World Streaming** — Provides road splines, biome chunk streaming, floating-origin offsets, and surface friction/material IDs required by physics, traffic, and audio.
3. **Save Persistence** — Defines serialization schemas and atomic disk I/O for settings, profiles, and garage state; consumes plain DTOs rather than gameplay assemblies.

### Core Layer (depends on foundation)

1. **Motorcycle Physics** — depends on: Input & Assists (ABS/TCS/EBS), Road & World Streaming *(plus optional runtime `ISurfaceConditionProvider` from Weather & Day/Night)*.
2. **Weather & Day/Night** — depends on: Road & World Streaming *(biome lighting/fog volumes and road wetness shader synchronization)*.

### Feature Layer (depends on core)

1. **Traffic AI** — depends on: Road & World Streaming, Motorcycle Physics *(reads spline lanes and player telemetry for avoidance/overtaking)*.
2. **Mission & Race Modes** — depends on: Motorcycle Physics, Road & World Streaming, Traffic AI, Weather & Day/Night.
3. **Economy & Progression** — depends on: Mission & Race Modes, Save Persistence.
4. **3D Garage & Upgrades** — depends on: Motorcycle Physics, Economy & Progression, Save Persistence.

### Presentation Layer (depends on features)

1. **Camera System** — depends on: Motorcycle Physics, Input & Assists (ABS/TCS/EBS).
2. **Rider IK & Animation** — depends on: Motorcycle Physics, Input & Assists (ABS/TCS/EBS).
3. **Audio System** — depends on: Motorcycle Physics, Road & World Streaming, Weather & Day/Night.
4. **UI Toolkit HUD/Menus** — depends on: Motorcycle Physics, Input & Assists (ABS/TCS/EBS), Mission & Race Modes, Economy & Progression, 3D Garage & Upgrades, Weather & Day/Night, Save Persistence *(bound via read-only ViewModels/events)*.

### Polish Layer (depends on everything)

*(No separate Polish-only systems in the 13-system MVP-to-Alpha baseline; photo mode, telemetry replay, and accessibility presets extend Camera System, Save Persistence, and UI Toolkit HUD/Menus post-Alpha.)*

---

## Recommended Design Order

| Order | System | Priority | Layer | Agent(s) | Est. Effort |
|-------|--------|----------|-------|----------|-------------|
| 1 | Input & Assists (ABS/TCS/EBS) | MVP | Foundation | game-designer, ux-designer | M |
| 2 | Road & World Streaming | MVP | Foundation | game-designer, level-designer | L |
| 3 | Motorcycle Physics | MVP | Core | game-designer, systems-designer | L |
| 4 | Camera System | MVP | Presentation | game-designer, ux-designer | M |
| 5 | Rider IK & Animation | MVP | Presentation | game-designer, art-director | M |
| 6 | Audio System | MVP | Presentation | game-designer, audio-director | M |
| 7 | UI Toolkit HUD/Menus | MVP | Presentation | game-designer, ux-designer | L |
| 8 | Save Persistence | Vertical Slice | Foundation | game-designer, systems-designer | S |
| 9 | Weather & Day/Night | Vertical Slice | Core | game-designer, art-director | M |
| 10 | Traffic AI | Vertical Slice | Feature | game-designer, systems-designer | M |
| 11 | Mission & Race Modes | Vertical Slice | Feature | game-designer, level-designer | M |
| 12 | Economy & Progression | Alpha | Feature | economy-designer, systems-designer | M |
| 13 | 3D Garage & Upgrades | Alpha | Feature | game-designer, economy-designer | L |

---

## Circular Dependencies

- **Motorcycle Physics <-> Input & Assists (ABS/TCS/EBS)**:
  - *Cycle*: `Motorcycle Physics` requires player throttle, brake, and steer commands from `Input & Assists`, while `ABS/TCS/EBS` modulation requires wheel slip ratio, wheel speed, and pitch angle computed inside `Motorcycle Physics`.
  - *Resolution*: Break the cycle with an **interface inversion (`IAssistModulator` + `BikeTelemetrySnapshot`)**. `Input & Assists` lives at Foundation and outputs raw/curved `BikeControlFrame` plus assist settings (`absLevel`, `tcsLevel`, `ebsLevel`, `stabilityLevel`). `Motorcycle Physics` executes an internal closed-loop `IAssistModulator` step using the active assist parameters and current-tick wheel slip/pitch, publishing post-clamp intervention flags (`absActive`, `tcsActive`, `ebsActive`) back out in `BikeTelemetrySnapshot` for HUD/audio/haptics.
- **Motorcycle Physics <-> Weather & Day/Night**:
  - *Cycle*: `Motorcycle Physics` adjusts tyre grip based on `roadWetness`, while `Weather & Day/Night` is a Vertical Slice system that updates later in the hierarchy.
  - *Resolution*: Break the cycle via **`ISurfaceConditionProvider`** registered on `Road & World Streaming` (or a service registry). In MVP, the default provider returns `wetness = 0.0` (dry). When `Weather & Day/Night` is active, it writes live `roadWetness` (`0.0–1.0`) to the provider, keeping `Motorcycle Physics` decoupled from lighting/VFX assemblies.
- **Motorcycle Physics <-> 3D Garage & Upgrades**:
  - *Cycle*: `3D Garage & Upgrades` previews bike stats (`0–100 km/h`, top speed, peak torque, weight, max lean) derived from physics configs, while `Motorcycle Physics` loads the player's upgraded bike spec.
  - *Resolution*: Both systems share immutable **ScriptableObject data schemas** (`BikeChassisConfigSO`, `EnginePowertrainConfigSO`, `SuspensionConfigSO`, `TyreCompoundConfigSO`) plus a pure static `BikeSpecAggregator` calculator. `3D Garage` writes a `BikeLoadoutData` struct; `Motorcycle Physics` instantiates a runtime `ResolvedBikeSpec` at spawn.

---

## High-Risk Systems

| System | Risk Type | Risk Description | Mitigation |
|--------|-----------|-----------------|------------|
| Motorcycle Physics | Technical / Design | Two-wheeled single-track physics easily oscillates (speed wobble), feels sluggish on countersteer turn-in, or snaps unpredictably at the friction circle limit. | Prototype early with deterministic sub-stepping (`120 Hz+` physics tick or 2x sub-steps), explicit countersteer-to-lean PID, camber thrust, and ScriptableObject-externalized Stability Assist curves. |
| Road & World Streaming | Technical / Scope | Seamless transitions between dense Metropolitan City, steep Mountain tunnels/cliffs, and high-speed Circuit at 60 FPS within 6 GB VRAM and 2,000 draw calls (`project.yaml`). | Enforce strict HLOD/LOD groups, spline road chunk streaming, floating-origin rebasing, and early biome memory profiling. |
| Traffic AI | Technical | Multi-lane urban and winding mountain traffic + multi-class circuit racers must stay under the `2.0 ms` AI frame budget while reacting convincingly to fast-filtering motorcycles. | Use spline-indexed spatial grids (no heavy navmesh raycasts per frame), LOD update frequencies by distance, and lightweight kinematic lane-change state machines. |
| Weather & Day/Night | Technical / Art | Wet-asphalt planar/SSR reflections, volumetric headlights, and rain VFX at night (REF-06) can blow the `16.6 ms` URP frame budget on mid-range PCs. | Profile SSR/reflection probe blending at 1080p early; tie wetness smoothness and headlight cone cost to URP quality tiers. |
| Rider IK & Animation | Design / Technical | Rigid or clipping rider limbs during 50° hang-off leans (REF-01) or transitions from upright touring (REF-04) to full tuck (REF-05) break visual immersion. | Author separate Bike Archetype posture profiles (`SportTuck`, `StreetNeutral`, `AdventureUpright`) driving Animation Rigging two-bone IK and torso hang-off offsets. |

---

## Progress Tracker

| Metric | Count |
|--------|-------|
| Total systems identified | 13 |
| Design docs started | 7 |
| Design docs reviewed | 0 |
| Design docs approved | 0 |
| MVP systems designed | 7/7 |
| Vertical Slice systems designed | 0/4 |

---

## Next Steps

- [ ] Review and approve this systems decomposition and dependency order
- [ ] Run `/design-review design/gdd/motorcycle-physics-gdd.md` in a fresh session to validate the Motorcycle Physics GDD
- [ ] Design remaining MVP-tier systems in order: `Input & Assists (ABS/TCS/EBS)` → `Road & World Streaming` → `Camera System` → `Rider IK & Animation` → `Audio System` → `UI Toolkit HUD/Menus`
- [ ] Prototype Motorcycle Physics + Camera + Rider IK on a test circuit to validate 60 FPS feel before Vertical Slice expansion
- [ ] Run `/gate-check technical-setup` once all MVP GDDs are authored and reviewed
