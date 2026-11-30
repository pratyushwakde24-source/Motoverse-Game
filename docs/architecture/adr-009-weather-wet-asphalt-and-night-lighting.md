# ADR-009: Dynamic Weather, Wet-Asphalt Shader & Rainy Night Lighting (URP RenderGraph)

## Status

Proposed

> **Ownership Rule:** Only the user, or `technical-director` on the user's explicit confirmation, may move this ADR to `Accepted`. Pending user final confirmation via `/architecture-decision accept ADR-009`.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director / Unity Specialist (CCGS Subagent) — drafted for user review and final confirmation.

## Summary

*MOTO VERSE* requires seamless transitions between Midday Clear (`REF-03`), Golden Hour Sunset (`REF-01`, `REF-05`), and Rainy Night (`REF-06`) where road wetness simultaneously scales tyre grip (`0.65×–0.78×`) and transforms asphalt specular/puddle reflections within `16.6 ms` on an 8 GB RTX 4060 Laptop. This ADR establishes **`WeatherManager`** driving a global **`_WorldWetness`** shader uniform, **`SG_Env_WetAsphalt`** Shader Graph, a conditional **`0.5×` RenderGraph Planar/SSR reflection pass**, **GPU VFX Graph** rain, and a **single shadow-casting headlight + non-shadowed `Forward+` streetlamps** lighting budget.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`, URP) |
| **Domain** | Rendering |
| **Layer** | Core *(Weather state & `IWeatherStateProvider` live in `Core.Weather`; `WetRoadReflectionFeature` & VFX drivers live in `Presentation.Rendering`)* |
| **Knowledge Risk** | HIGH *(URP RenderGraph `RecordRenderGraph` & VFX Graph 17.0 post-cutoff APIs; `VERSION.md` not re-read in session due to permission timeout)* |
| **References Consulted** | `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/docs/engine-reference/unity/breaking-changes.md`, `my-game/docs/engine-reference/unity/deprecated-apis.md`, `my-game/docs/engine-reference/unity/PLUGINS.md`, `my-game/.agents/plugins/ccgs/rules/shader-code.md`, `E:/MOTO-VERSE/docs/architecture/adr-001-rendering-pipeline-urp.md`, `E:/MOTO-VERSE/docs/art/art-bible.md`, `E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md`, `E:/MOTO-VERSE/project.yaml` |
| **Post-Cutoff APIs Used** | `ScriptableRenderPass.RecordRenderGraph(RenderGraph, ContextContainer)`, `com.unity.visualeffectgraph` (`17.0+`), `com.unity.shadergraph` (`17.0+`), URP `Forward+` additional lights |
| **Verification Required** | Phase 2/4 Rainy Night intersection benchmark (`REF-06`) on RTX 4060 Laptop measuring `0.5×` planar reflection pass cost, `2,500`-particle VFX Graph rain cost, and total GPU frame time `<= 12.0 ms` (`<= 16.6 ms` total frame). |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | `ADR-001` (URP RenderGraph + Quality Tiers) |
| **Enables** | `Weather & Day/Night` Epic, `Rainy Night City` (`REF-06`), `Mountain Tunnel Exposure` (`REF-04`) |
| **Blocks** | Final `SG_Env_WetAsphalt` Shader Graph & Night Intersection Lighting Setup |
| **Ordering Note** | Depends on `ADR-001` URP ratification; shares `IWeatherStateProvider` / `ISurfaceConditionProvider` contract with `ADR-002` (`Core.Physics`). |

## Context

### Problem Statement
Rainy Night (`REF-06`) and Sunset (`REF-05`) are signature visual and mechanical pillars of *MOTO VERSE* (`game-concept.md` Pillar 3). However, naive full-resolution planar reflections double scene draw calls (`> 2,500`), real-time shadows on 20+ city streetlamps blow URP's shadow atlas and `16.6 ms` budget, and legacy `ParticleSystem` rain wastes CPU cycles. Moreover, road wetness must drive both the shader appearance and `MotorcyclePhysics` tyre grip (`0.65×–0.78×`) from a single source of truth without swapping materials.

### Current State
`ADR-001` provisionally selects URP RenderGraph and flags `ADR-009` as pending. `art-bible.md` specifies `_WorldWetness` (`0.0–1.0`), `SG_Env_WetAsphalt`, `<= 2,500` VFX Graph rain particles, and the single-shadow-casting headlight rule.

### Constraints
- **Frame & Draw-Call Budget (`project.yaml`):** `1920x1080 @ 60 FPS` (`16.6 ms` total, `<= 2,000` draw calls, `<= 6,144 MB` VRAM).
- **Unity 6.3 URP API (`breaking-changes.md`, `deprecated-apis.md`):** Custom passes **must** use `RecordRenderGraph(RenderGraph, ContextContainer)`; legacy `ParticleSystem` and `CommandBuffer.DrawMesh` are banned.
- **Shader Standards (`shader-code.md`):** Prefix `SG_`, no texture reads in loops, use `lerp`/`smoothstep` instead of dynamic branching, strict keyword hygiene.

### Requirements
1. Single `WeatherManager` controlling `TimeOfDayPreset` (`MiddayClear`, `GoldenSunset`, `RainyNight`), `RoadWetness01`, and `TyreGripMultiplier`.
2. Global `_WorldWetness` (`0.0–1.0`) uniform updating `SG_Env_WetAsphalt` continuously from dry (`Smoothness ~0.25–0.35`) to damp (`0.65`) to puddle mirror (`0.95`).
3. Crisp wet-asphalt reflections (`REF-06`) on `High`/`Ultra` within budget, scaling cleanly to probe/specular fallback on `Low`/`Medium`.
4. Real-time directional headlight cone + illuminated streetlamp/taillight pools (`REF-06`) without shadow-atlas blowup.

## Decision

Adopt a unified **Weather-to-Shader-to-Physics Pipeline** combining `WeatherManager` (`_WorldWetness`), `SG_Env_WetAsphalt`, a gated **`0.5×` RenderGraph Planar/SSR Reflection Pass**, **GPU VFX Graph Rain**, and **Single-Shadow Headlight + Non-Shadowed `Forward+` Streetlamps**.

### 1. `WeatherManager` & Global `_WorldWetness` Uniform
- `WeatherManager` (`MotoVerse.Weather`) owns `WeatherPresetSO` assets (`MiddayClear`, `GoldenSunset`, `RainyNight`) and interpolates `RoadWetness01` (`0..1`), `TyreGripMultiplier` (`1.0` -> `0.65..0.78`), directional sun rotation/color/intensity, and URP Post-Processing Volume weights.
- `ShaderGlobalBridge` updates `Shader.SetGlobalFloat(WorldWetnessShaderId, roadWetness01)` using a cached `Shader.PropertyToID("_WorldWetness")`—**zero** string lookups or material allocations per frame.

### 2. `SG_Env_WetAsphalt` Shader Graph
- Single shared Shader Graph for modular roads and circuit asphalt (`art-bible.md` Section 8.2).
- Uses a world-space / UV0 puddle noise & wheel-rut mask combined with `_WorldWetness` via `smoothstep` and `lerp` (zero dynamic branches, zero loops per `shader-code.md`) to:
  - Darken dry albedo slightly (`porosity` absorption),
  - Modulate `Smoothness` from `0.30` (dry aggregate) -> `0.65` (damp) -> `0.95` (pooled puddles),
  - Flatten micro-normal ripples in deep puddles and blend in the RenderGraph reflection RT (on `High`/`Ultra`) or URP Reflection Probes (on `Low`/`Medium`).

### 3. Conditional `0.5×` RenderGraph Planar / SSR Reflection Pass (`WetRoadReflectionFeature`)
- Implemented as a URP `ScriptableRendererFeature` overriding `RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)` (`breaking-changes.md`).
- **Execution Gate:** Skipped completely (`0.0 ms` cost) whenever `RoadWetness01 <= 0.05f` or `GraphicsQualityTier < High`.
- **Budget Controls (`art-bible.md` Section 8.3):** Renders at **`0.5×` viewport resolution**, culls to a dedicated `ReflectionLayer` (skybox, building facades, streetlights, vehicle silhouettes — excluding small sidewalk clutter/foliage), and updates at `30 Hz` (`High`) or `60 Hz` (`Ultra`).

### 4. Rain VFX Graph & Rainy Night Lighting (`REF-06`)
- **Rain VFX:** GPU-simulated `Visual Effect Graph` (`com.unity.visualeffectgraph` `17.0+`) parented to camera bounds, capped at `<= 2,500` active streak/ripple particles (`art-bible.md`) with `<= 3×` transparent overdraw.
- **Lighting Budget:**
  - **1 Shadow-Casting SpotLight:** Player motorcycle headlight only (real-time shadows + additive depth-faded volumetric light-cone mesh).
  - **Non-Shadowed `Forward+` Additional Lights:** Streetlamps (`5000K`), storefront windows (`2800K`), and AI traffic headlights/taillights use clustered non-shadowed URP `Forward+` lights + emissive materials + baked/probe bounce.
- **Tunnel Transitions (`REF-04`):** Local URP `Volume` boxes at granite tunnel portals smoothly blend exposure and warm `3000K` interior ambient tint.

### Architecture Diagram

```text
  WeatherPresetSO ──▶ WeatherManager (Core.Weather)
                           ├──▶ IWeatherStateProvider.TyreGripMultiplier (──▶ Core.Physics)
                           ├──▶ Shader.SetGlobalFloat("_WorldWetness")   (──▶ SG_Env_WetAsphalt)
                           └──▶ WeatherStateChangedEvent (IEventBus)
                                     ├──▶ WetRoadReflectionFeature [RecordRenderGraph, 0.5x, Wetness > 0.05]
                                     ├──▶ VFX Graph Rain (<= 2,500 GPU particles)
                                     └──▶ Headlight (1 Shadow SpotLight) + Forward+ Streetlamps
```

### Key Interfaces

```csharp
namespace MotoVerse.Weather {
    public static class WeatherShaderIds {
        public static readonly int WorldWetness = UnityEngine.Shader.PropertyToID("_WorldWetness");
    }
}
```

### Implementation Guidelines
- **Must** override `RecordRenderGraph(RenderGraph, ContextContainer)` for `WetRoadReflectionFeature`; **must never** use `Execute(ScriptableRenderContext, ref RenderingData)` or `CommandBuffer.DrawMesh` (`breaking-changes.md`, `deprecated-apis.md`).
- **Must** use `Visual Effect Graph` for rain/spray; **must never** use legacy `ParticleSystem` (`deprecated-apis.md`).
- **Must** enforce **1** real-time shadow-casting headlight `SpotLight` on the player bike and keep all streetlamps/AI lights non-shadowed (`art-bible.md`).
- **Must** gate the `0.5×` planar reflection pass on `RoadWetness01 > 0.05f` and `GraphicsQualityTier >= High`.

## Alternatives Considered

### Alternative 1: Full-Resolution Planar Reflection + Real-Time Shadowed Streetlamps
- **Description:** Render full `1080p` planar reflections of all scene geometry and enable shadows on city streetlamps.
- **Pros:** Marginally sharper puddle reflections and contact shadows under every pole.
- **Cons:** Doubles draw calls (`> 2,500`) and blows URP shadow atlas + `16.6 ms` GPU frame budget on an 8 GB RTX 4060 Laptop.
- **Estimated Effort:** Low authoring, severe optimization failure.
- **Rejection Reason:** Violates `project.yaml` `<= 2,000` draw-call and `16.6 ms` frame-time caps.

### Alternative 2: Baked Reflection Probes Only (No Planar/SSR Pass)
- **Description:** Rely solely on static reflection probes + specular highlights for wet roads.
- **Pros:** Zero extra geometry pass cost.
- **Cons:** Static probes cannot reflect moving AI traffic taillights (`REF-06`) or dynamic storefront/headlight pools, flattening the rainy night signature look.
- **Estimated Effort:** Low.
- **Rejection Reason:** Fails `REF-06` visual benchmark on `High`/`Ultra` (retained only as `Low`/`Medium` fallback).

## Consequences

### Positive
- Zero reflection pass overhead during dry Midday/Sunset driving (`RoadWetness01 <= 0.05f`).
- Single `_WorldWetness` uniform drives seamless, allocation-free weather transitions across all roads.

### Negative
- Requires maintaining a clean `ReflectionLayer` mask on city buildings and streetlamps.

### Neutral
- Standardizes the global shader property name to `_WorldWetness` across `art-bible.md`, `ADR-001`, and `ADR-009`.

## Risks
- **RenderGraph Planar Pass Driver/API Friction in Unity 6.3:** Custom camera/planar rendering inside `RecordRenderGraph` can hit transient RT aliasing edge cases. *Mitigation:* Prototype `WetRoadReflectionFeature` in an isolated Phase 2 Rainy Night test scene and keep `SSR / Probe` fallback ready via `QualityTier`.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `game-concept.md` (Pillar 3, `REF-06`) | Dynamic weather coupling both tyre grip (`0.65×–0.78×`) and wet puddle reflections | `WeatherManager` drives `TyreGripMultiplier` + `_WorldWetness` + gated `0.5×` RenderGraph reflection pass. |
| `art-bible.md` (Section 6.2 & 8.3) | `_WorldWetness` uniform, `SG_Env_WetAsphalt`, `<= 2,500` VFX rain particles, `1` shadow headlight | Enforced directly in `WeatherManager`, VFX Graph, and lighting rules. |

## Performance Implications
- **CPU:** `< 0.1 ms` for `WeatherManager` + `Shader.SetGlobalFloat`; VFX Graph rain runs on GPU.
- **Memory (VRAM):** `0.5×` (`960x540`) transient RenderGraph color/depth RTs (~4–6 MB); `<= 2,500` GPU particles.
- **Load Time:** Negligible.
- **Network:** N/A.

## Migration Plan
Build `WeatherManager` + `SG_Env_WetAsphalt` first with Probe fallback, then enable `WetRoadReflectionFeature` (`RecordRenderGraph`) in Phase 2/4 Rainy Night benchmark.

**Rollback plan:** Disable `WetRoadReflectionFeature` on `High` and rely on URP Screen-Space Reflections / Reflection Probes + normal-perturbed puddle speculars if planar pass exceeds `2.5 ms` GPU time.

## Validation Criteria
1. Unity Profiler confirms `WetRoadReflectionFeature` takes **`0.0 ms`** when `RoadWetness01 <= 0.05f` and **`<= 2.5 ms` GPU** at `RoadWetness01 = 1.0f` (`High`, `1920x1080`).
2. Total Rainy Night intersection frame time remains **`<= 16.6 ms`** (`<= 2,000` draw calls) on RTX 4060 Laptop.

## Related
- [adr-001-rendering-pipeline-urp.md](file:///E:/MOTO-VERSE/docs/architecture/adr-001-rendering-pipeline-urp.md)
- [adr-002-motorcycle-physics-simulation.md](file:///E:/MOTO-VERSE/docs/architecture/adr-002-motorcycle-physics-simulation.md)
- [art-bible.md](file:///E:/MOTO-VERSE/design/art/art-bible.md)
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
