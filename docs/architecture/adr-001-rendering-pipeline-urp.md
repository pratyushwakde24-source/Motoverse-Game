# ADR-001: Rendering Pipeline Selection — URP (RenderGraph + GPU Resident Drawer) vs. HDRP

## Status

Accepted

> **Ownership Rule:** Moved from `Proposed` to `Accepted` on 2026-11-12 following Phase 1 reconciliation (`_WorldWetness` alignment), `unity-specialist` Unity 6.3 LTS compatibility review, and explicit user authorization.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director & Unity Specialist (CCGS Subagents) — reviewed, reconciled, and accepted per user Phase 1 review directive.

## Summary

*MOTO VERSE* targets locked `1920x1080 @ 60 FPS` (`16.6 ms` frame budget, `<= 2,000` draw calls, `<= 6,144 MB` VRAM cap) across three connected open-world biomes and rainy night streets on an RTX 4060 Laptop GPU (`8,188 MiB` VRAM). This ADR recommends **Universal Render Pipeline (URP)** with Unity 6.3 **RenderGraph**, **GPU Resident Drawer**, **Shader Graph** clearcoat/wet-asphalt shaders, and four explicit Quality Tiers (`Low`, `Medium`, `High`, `Ultra`) over **HDRP**, while requiring an early Phase 2 Rainy Night multi-light benchmark to select between URP `Forward+` and `Deferred+`.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) *(Installed at pin time: NOT DETERMINED — not yet installed per `PHASE_0_UNITY_AUDIT.md`)* |
| **Domain** | Rendering |
| **Layer** | Foundation |
| **Knowledge Risk** | HIGH |
| **References Consulted** | `my-game/docs/engine-reference/unity/VERSION.md`, `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/docs/engine-reference/unity/modules/rendering.md`, `my-game/docs/engine-reference/unity/breaking-changes.md`, `my-game/docs/engine-reference/unity/deprecated-apis.md`, `my-game/.agents/plugins/ccgs/rules/shader-code.md`, `E:/MOTO-VERSE/project.yaml`, `E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md`, `E:/MOTO-VERSE/design/gdd/game-concept.md`, `E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md` |
| **Post-Cutoff APIs Used** | `ScriptableRenderPass.RecordRenderGraph(RenderGraph, ContextContainer)` (`rendering.md`), `UniversalCameraData` (`rendering.md`), `GPU Resident Drawer` (`VERSION.md`, `rendering.md`), `URP Deferred+` (`VERSION.md` — introduced in Unity 6.1) |
| **Verification Required** | 1. Benchmark Rainy Night multi-light intersection (`REF-06`) + planar/SSR wet-road reflection pass + Clearcoat bike shader at `1920x1080` on RTX 4060 Laptop to confirm `<= 16.6 ms` and `<= 6,144 MB` VRAM.<br>2. Compare URP `Forward+` vs `Deferred+` under 25+ dynamic street/headlights + Clearcoat materials once Unity 6.3 LTS is installed. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | None |
| **Enables** | `ADR-003` (World Streaming VRAM & Draw-Call Budgets), `ADR-009` (Weather & Wet-Road Shaders) |
| **Blocks** | Unity 6.3 Project Creation (`/setup-engine`), `Art Bible` shader/material specs, `Rainy Night Wet-Road` & `3D Garage` Epics |
| **Ordering Note** | Foundation-layer decision; must be confirmed (`Accepted`) before creating the Unity 6.3 LTS project template. |

## Context

### Problem Statement
*MOTO VERSE* requires automotive-grade visuals—clearcoat motorcycle paint and brushed rotor steel (`REF-02`), golden-hour track backlighting (`REF-01`, `REF-05`), granite rock tunnels with interior warm lighting (`REF-04`), and rain-slicked nighttime intersections with mirror-like puddle reflections and dynamic headlight cones (`REF-06`)—inside a seamless open world running at locked 60 FPS on laptop hardware. Selecting HDRP without hardware-grounded budgeting risks exhausting the 8 GB VRAM ceiling and dropping below 60 FPS under laptop thermal limits, whereas selecting URP requires intentional custom RenderGraph passes to hit the wet-night and clearcoat visual bar.

### Current State
No Unity project has been scaffolded yet (`Stage: Concept`, Unity 6.3 LTS pending installation). [project.yaml](file:///E:/MOTO-VERSE/project.yaml) provisionally sets `render_pipeline: URP`, and [PHASE_0_HARDWARE_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md) provisionally recommends URP pending formal ADR ratification.

### Constraints
- **GPU & VRAM (`PHASE_0_HARDWARE_AUDIT.md`):** NVIDIA GeForce RTX 4060 Laptop GPU with **8,188 MiB (~8 GB) dedicated VRAM**; Windows OS + DWM + editor/driver overhead consumes ~1.2–1.8 GB, leaving **`6,144 MB` (`6 GB`)** as the hard application VRAM cap in `project.yaml`.
- **CPU & RAM (`PHASE_0_HARDWARE_AUDIT.md`):** Intel Core i7-12700H (14 cores / 20 threads), **15.64 GiB (~16 GB)** system RAM (`10,240 MB` game budget).
- **Performance Budgets (`project.yaml`):** `1920x1080 @ 60 FPS` (`16.6 ms` total frame time; GPU render budget typically `<= 11–12 ms` after physics/AI/simulation), `<= 2,000` draw calls.
- **Engine Alignment (`current-best-practices.md`, `rendering.md`):** Unity 6.3 LTS treats URP (`RenderGraph` + `GPU Resident Drawer`) as the recommended default; HDRP uses a separate `CustomPass` API and carries higher baseline G-buffer/render-target overhead.

### Requirements
- Sustain `1920x1080 @ 60 FPS` across Metropolitan City (`REF-03`), Mountain Highways (`REF-04`), Sunset Circuit (`REF-05`), and Rainy Night (`REF-06`) on High/Ultra settings without mandatory aggressive upscaling blur.
- Render distinct PBR material separation: automotive Clearcoat paint (`Smoothness ~0.85`), satin carbon (`~0.45`), vulcanized matte tyre rubber, brushed rotor steel, and emissive DRL/taillight optics (`REF-02`).
- Support dynamic global road wetness (`0.0` dry to `1.0` heavy rain puddles) with crisp reflections of streetlamps, shopfronts, and vehicle taillights (`REF-06`).
- Provide clean `Low`, `Medium`, `High`, and `Ultra` graphics presets so both battery/lower-spec PCs and plugged-in RTX 4060 Ultra presets scale gracefully.

## Decision

Adopt **Universal Render Pipeline (URP 17.x in Unity 6.3 LTS)** using the **RenderGraph API**, **GPU Resident Drawer**, **SRP Batcher**, **Shader Graph**, and **four tiered `UniversalRenderPipelineAsset` profiles (`Low`, `Medium`, `High`, `Ultra`)**.

- **Renderer Architecture (`Forward+` default, `Deferred+` benchmark-gated):** Configure `UniversalRendererData` initially with **`Forward+`** (clustered light culling handles 20+ dynamic streetlamps, bike headlights, and traffic taillights in Rainy Night intersections without fat G-buffers, while preserving native MSAA and single-pass Clearcoat/anisotropic shader flexibility). During the Phase 2 Rainy Night benchmark, profile **`Deferred+`** (Unity 6.1+ per `VERSION.md`) side-by-side; switch the `High`/`Ultra` renderer data to `Deferred+` only if `Deferred+` proves faster with wet-road reflection + 30+ real-time lights while preserving Clearcoat fidelity.
- **Custom Wet-Road Reflections (`RenderGraph`):** Implement a custom `WetRoadReflectionFeature : ScriptableRendererFeature` overriding `RecordRenderGraph(RenderGraph, ContextContainer)` (`rendering.md`). At `High`/`Ultra`, render a half-resolution (`0.5×`) distance-culled planar reflection texture (or screen-space reflection + reflection probe fallback on `Low`/`Medium`) gated by `IWeatherStateProvider.RoadWetness01 > 0.05f` so dry midday driving pays **zero** reflection pass cost.
- **Draw-Call Reduction (`GPU Resident Drawer` + `SRP Batcher`):** Enable **GPU Resident Drawer** (`URP Asset > Rendering > GPU Resident Drawer`) and **SRP Batcher** (`rendering.md`) across all static city buildings, guardrails, streetlamps, trees, and modular road segments, keeping total draw calls well under `2,000` (target `800–1,400`).
- **Four Quality Tiers (`Low`, `Medium`, `High`, `Ultra`):**

| Setting | `Low` (Battery / Min-Spec) | `Medium` (60 FPS Safe) | `High` (RTX 4060 Target) | `Ultra` (Showcase) |
| :--- | :--- | :--- | :--- | :--- |
| **Render Scale** | `0.85` (FSR/upscale) | `1.0` | `1.0` | `1.0` (1.0–1.25 optional) |
| **Anti-Aliasing** | FXAA / No MSAA | 2x MSAA (or SMAA) | 4x MSAA (Forward+) / TAA | 4x MSAA / TAA |
| **Main Shadow Atlas / Cascades** | `1024`, 2 cascades | `2048`, 3 cascades | `2048`, 4 cascades | `4096`, 4 cascades |
| **Additional Lights** | Per-Vertex / Max 4 | Per-Pixel / Max 8 | `Forward+` / Clustered | `Forward+` / Clustered |
| **Wet-Road Reflections** | Reflection Probes only | Probes + Specular Mask | `0.5×` Planar / SSR (30–60 Hz) | `0.5×`–`0.75×` Planar (60 Hz) |
| **SSAO** | Off | Low (Half-res) | Medium (Full-res) | High |
| **Mipmap Streaming Budget** | `1,024 MB` | `1,536 MB` | `2,048 MB` | `2,560 MB` |
| **Post-Processing** | Color Grading + Basic Bloom | + Vignette / Subtle Bloom | + High-Quality Bloom + Chromatic/Motion Blur (toggle) | Full Volume Profile |

### Architecture Diagram

```text
  WeatherManager (MotoVerse.Weather) ──(Shader.SetGlobalFloat _WorldWetness)──┐
                                                                      ▼
  ┌────────────────────────── URP RenderGraph Frame ──────────────────────────┐
  │ 1. Shadow Caster Passes (Main Directional + Culled Spotlights)            │
  │ 2. WetRoadReflectionPass (RecordRenderGraph; Active ONLY if Wetness > 0.05)│
  │ 3. Depth / Normals / SSAO Pre-pass                                        │
  │ 4. Opaque Pass + GPU Resident Drawer + SRP Batcher                        │
  │    ├── SG_Vehicle_Clearcoat (Hero Bikes & Traffic)                        │
  │    ├── SG_Env_WetAsphalt    (Reads _WorldWetness + Planar/Probe RT)       │
  │    └── URP Lit / Foliage / Tunnel Materials                               │
  │ 5. Skybox & Volumetric-Style Headlight Cones (Additive/Depth-Faded Mesh)  │
  │ 6. Transparents (Glass Visors, Rain VFX Graph, Spray)                     │
  │ 7. Post-Processing Volume (ACES Tonemapping, Bloom, Tunnel Auto-Exposure) │
  │ 8. UI Toolkit UIDocument Overlay                                          │
  └───────────────────────────────────────────────────────────────────────────┘
```

### Key Interfaces

```csharp
namespace MotoVerse.Rendering {
    public enum GraphicsQualityTier { Low = 0, Medium = 1, High = 2, Ultra = 3 }

    public interface IRenderQualityService {
        GraphicsQualityTier ActiveTier { get; }
        void ApplyQualityTier(GraphicsQualityTier tier);
    }

    // URP 17.x / Unity 6 RenderGraph Renderer Feature contract
    public sealed class WetRoadReflectionFeature : UnityEngine.Rendering.Universal.ScriptableRendererFeature {
        public override void Create() { /* allocate pass without per-frame GC */ }
        public override void AddRenderPasses(
            UnityEngine.Rendering.Universal.ScriptableRenderer renderer,
            ref UnityEngine.Rendering.Universal.RenderingData renderingData) {
            // Enqueue WetRoadReflectionPass ONLY when global wetness > threshold and tier >= High
        }
    }
}
```

### Implementation Guidelines
- **Must** implement all custom URP passes using `RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)` (`rendering.md`, `breaking-changes.md`); **must never** implement legacy `Execute(ScriptableRenderContext, ref RenderingData)` or `CommandBuffer.DrawMesh` patterns (`deprecated-apis.md`).
- **Must** prefix all Shader Graph assets with `SG_` (e.g., `SG_Vehicle_Clearcoat`, `SG_Env_WetAsphalt`) and avoid dynamic branching or texture reads in loops inside fragment shaders (`shader-code.md`).
- **Must** enable **Texture Mipmap Streaming** (`QualitySettings.streamingMipmapsActive = true`) and cap world environment textures at `1K–2K` (reserving `2K–4K` strictly for hero motorcycles and close-up garage assets per `PHASE_0_HARDWARE_AUDIT.md`).
- **Must** strip unused shader variants via Unity 6.3 **Shader Build Settings** (`VERSION.md`) and monitor variant counts per `shader-code.md`.
- **Must never** use `Camera.SetReplacementShader()`, Legacy Built-in shaders, or Legacy Particle Systems (use `Visual Effect Graph` for rain/spray/exhaust per `deprecated-apis.md`).

## Alternatives Considered

### Alternative 1: HDRP (High Definition Render Pipeline)
- **Description:** Use Unity's High Definition Render Pipeline with physically based sky, volumetric fog/clouds, native Dual-Lobe Clearcoat, screen-space reflections (SSR), and contact shadows.
- **Pros:**
  - Highest out-of-the-box visual ceiling for golden-hour volumetrics (`REF-05`) and native SSR wet-street reflections (`REF-06`) without authoring custom RenderGraph reflection passes.
  - Built-in Automotive/Lit clearcoat and physical light units (lux/candela) accelerate look-dev.
- **Cons:**
  - **VRAM & Render-Target Pressure:** HDRP's multi-buffer G-buffer, volumetric lighting frustum buffers, shadow atlases, and SSR buffers consume substantially more baseline VRAM than URP, squeezing the `6,144 MB` cap once streamed City/Mountain textures and traffic rigs are resident on an 8 GB RTX 4060 Laptop.
  - **60 FPS Thermal Margin:** Achieving steady `16.6 ms` frames in dense Rainy Night intersections or open-world vistas on a thermally constrained laptop GPU requires dropping to Medium presets or relying heavily on DLSS/FSR upscaling.
  - **Scalability & API Divergence:** Harder to scale down cleanly to Low/battery tiers; HDRP uses a separate `CustomPass` API (`current-best-practices.md`) and lacks URP's lightweight cross-tier simplicity.
- **Estimated Effort:** Lower initial shader authoring for clearcoat/SSR (~1 week saved), higher mid/late optimization & VRAM firefighting effort (~3–5 weeks risk).
- **Rejection Reason:** Risks violating the `6,144 MB` VRAM cap and locked `1080p @ 60 FPS` target on RTX 4060 Laptop hardware during open-world streaming + Rainy Night scenes (`PHASE_0_HARDWARE_AUDIT.md`).

### Alternative 2: Built-in Render Pipeline
- **Description:** Legacy Unity forward/deferred pipeline.
- **Pros:** Broad legacy forum examples.
- **Cons:** Explicitly **deprecated** in Unity 6 (`rendering.md`, `current-best-practices.md`); lacks RenderGraph, GPU Resident Drawer, Shader Graph, and VFX Graph.
- **Estimated Effort:** N/A (dead-end stack).
- **Rejection Reason:** Deprecated by Unity 6 and incompatible with modern SRP/URP tooling.

## Consequences

### Positive
- High confidence of sustaining **locked `1080p @ 60 FPS`** on RTX 4060 Laptop High/Ultra presets with thermal headroom.
- **GPU Resident Drawer + SRP Batcher** keeps CPU render submission well under the `2,000` draw-call ceiling in dense Metropolitan City blocks (`REF-03`).
- Clean **`Low` -> `Ultra`** scalability via swappable URP Assets and zero-cost conditional RenderGraph passes (wet reflections skipped in dry weather).
- Full alignment with CCGS Unity 6.3 reference docs (`rendering.md`, `current-best-practices.md`).

### Negative
- Requires custom Shader Graph + RenderGraph engineering to match HDRP's visual punch on **wet-asphalt puddle reflections (`REF-06`)**, **clearcoat bike paint (`REF-02`)**, and **volumetric headlight/sunset atmosphere (`REF-05`)**.
- Tunnel exposure transitions (`REF-04`) and Rainy Night light mood require careful manual post-processing Volume tuning in URP rather than automatic physical lux exposure.

### Neutral
- Requires enforcing strict `shader-code.md` variant discipline regardless of pipeline choice.

## Risks

- **Wet-Night Reflection Cost Exceeds Frame Budget (`REF-06`):** Full-resolution planar reflections double scene geometry submission. *Mitigation:* Render planar reflections at `0.5×` resolution, cull small props via a dedicated `ReflectionLayer`, limit to `30–60 Hz` based on tier, and pair with baked reflection probes + roughness-modulated puddle masks.
- **`Forward+` vs. `Deferred+` Uncertainty in Unity 6.3:** `URP Deferred+` shipped in Unity 6.1 (post-LLM-cutoff `VERSION.md`), so exact clearcoat/shader-feature behavior must be verified locally. *Mitigation:* Run an explicit Phase 2 benchmark scene with 30 streetlights + wet puddles + clearcoat bike on RTX 4060 before locking `UniversalRendererData`.
- **Shader Variant Bloat & Stutter:** Open-world lighting + weather keywords can cause compilation hitches. *Mitigation:* Use `Shader Build Settings` stripping, `ShaderVariantCollection` pre-warming at boot, and `shader-code.md` keyword discipline.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `game-concept.md` (Technical Considerations) | Target `1080p @ 60 FPS` (`16.6 ms`) and `<= 2,000` draw calls on RTX 4060 Laptop (`8 GB` VRAM) | URP RenderGraph + GPU Resident Drawer + `6,144 MB` mipmap streaming budget keeps draw calls and VRAM under cap. |
| `game-concept.md` (Pillar 3) & `REF-06` | Rainy Night puddle reflections and dynamic headlight projection | Custom `WetRoadReflectionFeature` (`RecordRenderGraph`) + `SG_Env_WetAsphalt` driven by `_WorldWetness`. |
| `game-concept.md` (Pillar 4) & `REF-02` | Clearcoat paint, matte carbon, brushed metal separation in 3D Garage | `SG_Vehicle_Clearcoat` Shader Graph material slots with distinct smoothness/metallic maps. |

## Performance Implications
- **CPU:** GPU Resident Drawer + SRP Batcher minimizes render-thread draw-call submission (`<= 2,000` draw calls).
- **Memory (VRAM):** URP G-buffer/RenderGraph transient allocations stay compact (`RenderGraph` aliases transient RTs automatically), preserving headroom inside `6,144 MB` VRAM for streamed world textures and hero bikes.
- **Load Time:** `ShaderVariantCollection` warmup adds `< 1.5s` to initial boot while eliminating runtime shader hitching.

## Migration Plan
Greenfield project: upon acceptance of this ADR, install Unity 6.3 LTS via `/setup-engine` using the **Universal 3D (URP)** template, configure the 4 `UniversalRenderPipelineAsset` tiers, and verify `RenderGraph` Compatibility Mode is **disabled** (pure RenderGraph only, matching Unity 6.4+ forward compatibility noted in `VERSION.md`).

**Rollback plan:** If Phase 2 profiling shows URP cannot visually achieve `REF-06` wet-night or `REF-02` clearcoat targets within budget, evaluate URP `Deferred+` first; migrating to HDRP is only viable prior to Phase 3/4 art production because materials and custom RenderGraph passes do not transfer 1:1 to HDRP `CustomPass`.

## Validation Criteria
1. Unity Profiler GPU capture on RTX 4060 Laptop at `1920x1080` (`High` preset) measures **<= 12.0 ms GPU frame time** (`<= 16.6 ms` total frame time) in a Rainy Night test intersection with 20+ lights and active traffic.
2. Unity Memory Profiler confirms total GPU/VRAM allocation **<= 6,144 MB** during a City -> Mountain -> Circuit traversal.
3. Rendering Debugger confirms `GPU Resident Drawer` active and draw calls **<= 2,000** in Metropolitan City peak view (`REF-03`).
4. Zero deprecated `ScriptableRenderPass.Execute` or `CommandBuffer` legacy patterns in `MotoVerse.Rendering`.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-003-world-streaming-and-traffic-architecture.md](file:///E:/MOTO-VERSE/docs/architecture/adr-003-world-streaming-and-traffic-architecture.md)
- [PHASE_0_HARDWARE_AUDIT.md](file:///E:/MOTO-VERSE/docs/PHASE_0_HARDWARE_AUDIT.md)
- [REFERENCE_IMAGE_ANALYSIS.md](file:///E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md)
