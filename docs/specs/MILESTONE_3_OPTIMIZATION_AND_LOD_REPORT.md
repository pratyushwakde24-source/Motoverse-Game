# MOTO-VERSE — Milestone 3 Optimization & LOD Report

> **Owner:** Agent E — Import & Optimization Lead  
> **Engine / Pipeline:** Unity 6.3 LTS (`6000.3.x`), URP `17.3` (`RenderGraph` + `SRP Batcher`)  
> **Auditor:** [`Assets/MotoVerse/Scripts/Editor/MotoAssetOptimizationAuditor.cs`](../../Assets/MotoVerse/Scripts/Editor/MotoAssetOptimizationAuditor.cs) (`MotoVerse/Validation/Run Milestone 3 Optimization Audit`)  
> **Governing Specs:** [`ASSET_IMPORT_AND_LOD_SPEC.md`](ASSET_IMPORT_AND_LOD_SPEC.md), [`MOBILE_QUALITY_AND_PERF_SPEC.md`](MOBILE_QUALITY_AND_PERF_SPEC.md)

---

## 1. Scale, Axis & FBX Production Import Settings

All DCC exports (Blender 4.x LTS / 3ds Max 2018) and Unity `ModelImporter` configurations follow deterministic physical-unit standards so `BikeChassisConfigSO` (`wheelbaseM = 1.44`) and Rider IK targets align 1:1 without runtime scale compensation:

- **Scale & Units:** `1.0 Unity unit = 1.0 meter` (`globalScale = 1.0f`, `useFileUnits = true`). Root transforms frozen at `Scale = (1, 1, 1)`, `Rotation = (0, 0, 0)`.
- **Coordinate Axis:** `+Z` Forward, `+Y` Up, `+X` Right.
- **Mesh Optimization & Memory:**
  - `meshOptimizationFlags = MeshOptimizationFlags.Everything` (vertex cache & overdraw optimization).
  - `isReadable = false` on all visual meshes (eliminates 2× CPU/GPU mesh buffer duplication).
  - `importBlendShapes = false`, `importCameras = false`, `importLights = false`.
  - `generateSecondaryUV = false` for dynamic vehicles/riders; `true` only for static world/road/building geometry.
- **Rider Humanoid Rig:**
  - `animationType = ModelImporterAnimationType.Human` (`Rider_Sport01_Avatar.asset` verified via `avatar.isValid && avatar.isHuman`).
  - `skinWeights = ModelImporterSkinWeights.Standard` (4 bones max per vertex, matching `QualitySettings.skinWeights = FourBones`).

---

## 2. Mesh Compression Policy

| Asset Category | `ModelImporterMeshCompression` | Rationale |
| :--- | :---: | :--- |
| **Hero Bikes (`HeroBike_Sport01`) & Rivals** | `Off` or `Low` | Prevents vertex normal quantization bands on curved clearcoat fairings, fuel tanks, and visors. |
| **Player Rider (`Rider_Sport01`)** | `Off` or `Low` | Preserves smooth silhouette and normal shading across articulated shoulders/knees. |
| **AI Traffic Vehicles** | `Medium` | Reduces build size and mesh memory footprint while retaining clean automotive silhouettes at medium distance. |
| **Static Environment / Roads / Props** | `Medium` | Maximizes memory savings across modular track and city kits. |

---

## 3. Material Extraction & `MaterialPropertyBlock` Rules

- **No Embedded Materials:** `ModelImporter.materialImportMode = ModelImporterMaterialImportMode.None`. Canonical URP `.mat` assets are authored under `Assets/MotoVerse/Materials/` (or `Assets/Art/<Category>/Materials/`) and assigned on the prefab.
- **SRP Batcher First:** Shared materials use `Universal Render Pipeline/Lit` (or `Simple Lit` on `MobileLow` fallback) with consistent shader variants so the SRP Batcher batches draw calls across LODs.
- **`MaterialPropertyBlock` (MPB) Rules:**
  - Use `MaterialPropertyBlock` **only** for per-instance dynamic overrides that would otherwise trigger `renderer.material` runtime instantiation (e.g., rival bike livery tint, brake-disc thermal glow, wet-surface roughness modulation, or chain UV scroll).
  - **Never** mutate `renderer.material` in `Update()` or `FixedUpdate()`; cache `Shader.PropertyToID(...)` once in `Awake()` and reuse a single `MaterialPropertyBlock` instance per renderer to guarantee zero per-frame GC allocations.
  - Note: Renderers using `MaterialPropertyBlock` break SRP Batcher fast-path for that draw call in URP, so keep MPBs isolated to hero/dynamic parts rather than static environment modules.

---

## 4. `LODGroup` Strategy (LOD0–LOD3)

Every mesh exceeding **500 triangles** requires a `LODGroup` configured with:
- **Fade Mode:** `LODFadeMode.CrossFade` with `animateCrossFading = true` (dithered cross-fade in URP 17.3 prevents visible silhouette popping at `150+ km/h`).
- **Monotonic Decreasing Budgets:** `LOD0 > LOD1 > LOD2 > LOD3` triangle counts, and lower LODs never exceed LOD0 material slot counts.

### Category & Mobile-Friendly Mesh Budgets

| Category | Max Mat Slots | LOD0 Max Tris (Height) | LOD1 Max Tris (Height) | LOD2 Max Tris (Height) | LOD3 Max Tris (Height) | Cull Height |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **`HeroBike`** | `7` | `<= 95,000` (`>= 0.45`) | `<= 45,000` (`>= 0.20`) | `<= 20,000` (`>= 0.08`) | `<= 8,000` (`>= 0.015`) | `< 0.015` |
| **`Rider`** | `4` | `<= 35,000` (`>= 0.45`) | `<= 18,000` (`>= 0.20`) | `<= 9,000` (`>= 0.08`) | `<= 4,000` (`>= 0.015`) | `< 0.015` |
| **`RivalBike`** | `4` | `<= 45,000` (`>= 0.38`) | `<= 20,000` (`>= 0.16`) | `<= 9,000` (`>= 0.06`) | `<= 4,000` (`>= 0.012`) | `< 0.012` |
| **`TrafficVehicle`** | `3` | `<= 20,000` (`>= 0.35`) | `<= 8,000` (`>= 0.15`) | `<= 3,500` (`>= 0.05`) | `<= 1,000` (`>= 0.012`) | `< 0.012` |
| **`RoadModule`** | `2` | `<= 4,500` (`>= 0.25`) | `<= 1,000` (`>= 0.08`) | `<= 400` (`>= 0.015`) | *(cull)* | `< 0.015` |
| **`Building`** | `4` | `<= 15,000` (`>= 0.35`) | `<= 7,500` (`>= 0.14`) | `<= 3,000` (`>= 0.04`) | `<= 750` (`>= 0.008`) | `< 0.008` |
| **`Prop` / `Foliage`** | `2` | `<= 5,000` (`>= 0.30`) | `<= 2,000` (`>= 0.10`) | `<= 600` (`>= 0.02`) | *(cull)* | `< 0.020` |

On mobile tiers (`MobileLow` `lodBias = 0.65`, `MobileHigh` `lodBias = 0.90`), URP automatically shifts the hero bike and rival/traffic meshes into `LOD1`/`LOD2` earlier, keeping mobile frame draw calls within `<= 250` (`MobileLow`) and `<= 350` (`MobileHigh`).

---

## 5. Collider Recommendations

- **Zero Physics Colliders on Visual Prefabs:** Visual art prefabs (`HeroBike_Sport01.prefab`, `Rider_Sport01.prefab`) should contain **zero** `MeshCollider` or `Rigidbody` physics colliders on visual child meshes.
- **Dedicated Physics Root:** Vehicle physics (`BikeChassisConfigSO`) operates on a single root `BoxCollider` (plus wheel raycast/sphere-cast suspension) on the gameplay vehicle root prefab.
- **Traffic & Static World:** AI traffic vehicles use a single `BoxCollider` per vehicle; static road/track segments use simplified `BoxCollider` primitives or dedicated low-poly convex hulls rather than rendering meshes.

---

## 6. Texture Resolution & Compression Budgets

All textures under `Assets/MotoVerse/Art/Textures/*.png` (and `Assets/Art/`) are audited against:
- **Color Space (`sRGBTexture`):**
  - Albedo / BaseColor: `sRGBTexture = true`
  - NormalMap: `TextureImporterType.NormalMap`, `sRGBTexture = false` (Linear)
  - MaskMap / Metallic-Smoothness / AO: `sRGBTexture = false` (Linear)
- **Mipmaps & Streaming:** `mipmapEnabled = true`, `streamingMipmaps = true` on all world, vehicle, and rider textures (UI sprites excluded).
- **Platform Overrides:**
  - **Standalone (Windows/PC):** Max `2048` (`4096` allowed only for garage hero paint/livery), `BC7` (Albedo/MaskMap), `BC5` (NormalMap).
  - **Android & iPhone (iOS):** Max `1024` (`256` for VFX flipbooks), `ASTC_5x5` / `ASTC_6x6` / `ASTC_8x8` compression. Uncompressed textures are prohibited outside UI sprites.

---

## 7. Scalable Platform Configurations (`QualityTierConfigSO.asset`)

`MotoAssetOptimizationAuditor.RunFullAudit()` ensures `Assets/MotoVerse/ScriptableObjects/QualityTierConfigSO.asset` exists and is synchronized with all 4 scalable tiers consumed by `QualityTierController`:

| Target Profile | `QualityTier` Enum | Render Scale | MSAA | Shadow Distance | Cascades | LOD Bias | Target FPS | Max Draw Calls | VRAM Cap |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Windows High / Ultra** | `DesktopUltra` *(or `DesktopMedium`)* | `1.00` (`1.00`) | `4x` (`2x`) | `200 m` (`120 m`) | `4` (`3`) | `1.50` (`1.00`) | `120` (`60`) | `<= 2,000` (`<= 1,200`) | `<= 4,096 MB` (`<= 2,048 MB`) |
| **Android Medium** | `MobileHigh` | `0.85` | `2x` | `70 m` | `2` | `0.90` | `60` | `<= 350` | `<= 1,024 MB` |
| **Android Low** | `MobileLow` | `0.75` | `1x` (Off) | `40 m` | `1` | `0.65` | `30` | `<= 250` | `<= 512 MB` |
| **iOS Scalable** | `MobileHigh` → `MobileLow` *(Thermal Step-Down)* | `0.85` → `0.75` | `2x` → `1x` | `70 m` → `40 m` | `2` → `1` | `0.90` → `0.65` | `60` → `30` | `<= 350` → `<= 250` | `<= 1,024 MB` → `<= 512 MB` |

> **Hardware Validation Disclaimer:**  
> All mobile configurations (**Android Medium**, **Android Low**, and **iOS Scalable**) are **target-planned** architectural budgets enforced by `QualityTierConfigSO` and `QualityTierController` (including thermal step-down hooks). **Mobile device compatibility is NOT claimed as verified until profiled and tested on actual target Android and iOS hardware.**

---

## 8. Milestone 3 Automated Audit Gate

Run **`MotoVerse > Validation > Run Milestone 3 Optimization Audit`** (`MotoAssetOptimizationAuditor.RunFullAudit()`) to:
1. Create or synchronize `Assets/MotoVerse/ScriptableObjects/QualityTierConfigSO.asset`.
2. Inspect `HeroBike_Sport01.prefab` and `Rider_Sport01.prefab` (LOD0–LOD2+ triangle counts, `LODGroup`, material slot counts, missing script/mesh/material references, and collider counts).
3. Verify `Rider_Sport01_Avatar.asset` (`avatar.isValid && avatar.isHuman`).
4. Audit all `Assets/MotoVerse/Art/Textures/*.png` (`sRGB`, mipmaps, mipmap streaming, and `Standalone` vs `Android`/`iPhone` platform overrides).
5. Emit the structured summary to `E:\Unity\Temp\m3_optimization_audit.txt` and log results to the Unity Console.
