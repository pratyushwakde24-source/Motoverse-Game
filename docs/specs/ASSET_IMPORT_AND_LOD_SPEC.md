# Asset Import, `LODGroup` & License Compliance Specification

> **Status:** Production Spec (Automated Validation & CI Gate Standard)
> **Owner:** 3D Asset Production Lead (`art-director`, coordinated with `technical-artist`)
> **Engine / Pipeline:** Unity 6.3 LTS (`6000.3.x`), URP `17.3.0` (`RenderGraph` + `GPU Resident Drawer`)
> **Validator Implementation:** [MotoAssetImportValidator.cs](file:///Assets/MotoVerse/Scripts/Editor/MotoAssetImportValidator.cs)
> **Governing Docs:** [art-bible.md](file:///design/art/art-bible.md), [ASSET_PRODUCTION_STRATEGY.md](file:///design/art/ASSET_PRODUCTION_STRATEGY.md), [ASSET_SPORTBIKE_SPEC.md](file:///docs/specs/ASSET_SPORTBIKE_SPEC.md), [ASSET_RIDER_SPEC.md](file:///docs/specs/ASSET_RIDER_SPEC.md), [MATERIAL_AND_TEXTURE_STRATEGY.md](file:///docs/specs/MATERIAL_AND_TEXTURE_STRATEGY.md)

---

## 1. Folder Layout & Asset Naming Conventions

All production art entering the Unity project lives under `Assets/Art/` (keeping `RawArt/` `.blend`/`.max` masters and `Quarantine/` downloads strictly outside `Assets/`).

| Asset Category | Target Unity Directory | Naming Pattern (`[category]_[name]_[variant]_[size].[ext]`) |
| :--- | :--- | :--- |
| **Hero Motorcycles** | `Assets/Art/Bikes/<BikeId>/` | `bike_sport_01.fbx` *(with `_LOD0.._LOD3` children)*, `bike_supersport_02.fbx`, `bike_adv_03.fbx` |
| **Rider Characters** | `Assets/Art/Characters/<RiderId>/` | `rider_sport_01.fbx`, `rider_track_suit_01.fbx`, `rider_adv_01.fbx` |
| **AI Traffic Vehicles** | `Assets/Art/Traffic/` | `veh_traffic_suv_01.fbx`, `veh_traffic_hatch_01.fbx`, `veh_traffic_coupe_01.fbx` |
| **Road & Track Modules** | `Assets/Art/Roads/` | `road_city_4lane_straight_20m.fbx`, `road_hwy_2lane_curve_10m.fbx` |
| **Environment / Landmarks** | `Assets/Art/Environment/<Region>/` | `env_city_skybridge_01.fbx`, `env_track_pitlane_01.fbx`, `env_mtn_tunnel_arch_01.fbx` |
| **PBR Textures** | `Assets/Art/<Category>/Textures/` | `tex_bike_sport01_body_albedo_2k.png`, `tex_bike_sport01_body_normal_2k.png`, `tex_bike_sport01_body_mask_2k.png` |
| **Materials** | `Assets/Art/<Category>/Materials/` *(or `Assets/MotoVerse/Materials/`)* | `mat_bike_paint_clearcoat.mat`, `mat_bike_carbon_matte.mat` |

---

## 2. FBX Export & Unity `ModelImporter` Rules

### 2.1 DCC Export Rules (Blender 4.x LTS / 3ds Max 2018)

- **Scale & Units:** `1.0 unit = 1.0 meter`. Freeze/Apply all object transforms (`Scale = (1, 1, 1)`, `Rotation = (0, 0, 0)` on root).
- **Orientation:** `+Z` Forward, `+Y` Up, `+X` Right.
- **Format:** Binary `.fbx` (FBX 2018/2020), **`Embed Media = OFF`** (never embed textures inside `.fbx`).
- **Armatures (Rider):** `Add Leaf Bones = OFF`, `Only Deform Bones = ON`, `Apply Transform = ON`.
- **Static Meshes (Max 2018):** `Utilities > Reset XForm` before export, `Smoothing Groups = ON`, `Tangents and Binormals = ON`.

### 2.2 Unity `ModelImporter` Settings Matrix

| `ModelImporter` Property | Hero Bikes & Rivals | Player Rider (Humanoid) | AI Traffic Vehicles | Static Env / Roads / Buildings | Rationale |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **`globalScale`** | `1.0f` | `1.0f` | `1.0f` | `1.0f` | 1:1 physical meter match with `BikeChassisConfigSO` (`wheelbaseM = 1.44`). |
| **`useFileUnits`** (`Convert Units`) | `true` | `true` | `true` | `true` | Ensures meters in `.fbx` map 1:1 to Unity units. |
| **`importBlendShapes`** | `false` | `false` *(unless facial rig)* | `false` | `false` | Strips unused blendshape vertex delta buffers from VRAM/RAM. |
| **`importCameras` / `importLights`** | `false` | `false` | `false` | `false` | Prevents stray DCC viewport cameras/lights polluting prefabs. |
| **`meshOptimizationFlags`** (`Optimize Mesh`) | `Everything` | `Everything` | `Everything` | `Everything` | Reorders vertices/triangles for GPU post-transform vertex cache locality. |
| **`meshCompression`** | `Off` or `Low` | `Off` or `Low` | `Medium` | `Medium` | Avoids vertex normal quantization bands on curved clearcoat tanks/helmets. |
| **`isReadable`** (`Read/Write Enabled`) | **`false`** | **`false`** | **`false`** | **`false`** *(true only on MeshCollider hulls)* | Disabling cuts mesh RAM + VRAM duplication by 50%. |
| **`generateSecondaryUV`** (`Generate Lightmap UVs`) | **`false`** | **`false`** | **`false`** | **`true`** | Only static world geometry uses baked lightmaps (`UV1`). |
| **`animationType`** | `None` | **`Humanoid`** | `None` | `None` | Bike pivots are physics/transform-driven; Rider uses Unity Humanoid Avatar. |
| **`skinWeights`** | `Standard` | **`Standard` (`4` bones max)** | `Standard` | N/A | Enforces `QualitySettings.skinWeights = FourBones` (`art-bible.md` §8.2). |
| **`materialImportMode`** | `None` | `None` | `None` | `None` | Prevents auto-creating duplicate embedded materials; bind canonical `.mat` assets in prefab. |

---

## 3. `LODGroup` Rules, Fade Mode & Category Thresholds

Every mesh exceeding **500 triangles** MUST be placed inside a `LODGroup` with **LOD0–LOD3** (using `_LOD0`, `_LOD1`, `_LOD2`, `_LOD3` node suffixes so Unity auto-generates `LODGroup` on FBX import, or authored explicitly on the prefab).

### 3.1 `LODGroup` Global Rules

- **Fade Mode:** **`LODFadeMode.CrossFade`**, **`animateCrossFading = true`** (dithered cross-fade supported natively by URP `17.3.0` forward/deferred lit shaders, preventing silhouette pops at `150+ km/h`).
- **Material Slot Consistency:** Lower LODs (`LOD1`–`LOD3`) must **never exceed** LOD0 material count and should progressively merge sub-slots where possible (e.g., `LOD3` uses `<= 3` slots on Hero Bike).
- **Monotonic Decreasing Budgets:** Every LOD tier must have strictly fewer triangles than the preceding tier (`LOD0 > LOD1 > LOD2 > LOD3`).

### 3.2 Category Triangle & Screen-Relative Height Thresholds

| Asset Category | Max Material Slots | LOD0 Max Tris / Height | LOD1 Max Tris / Height | LOD2 Max Tris / Height | LOD3 Max Tris / Height | Cull Height |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: |
| **`HeroBike`** (Player) | **`7`** | `<= 95,000` (`>= 0.45`) | `<= 45,000` (`>= 0.20`) | `<= 20,000` (`>= 0.08`) | `<= 8,000` (`>= 0.015`) | `< 0.015` |
| **`Rider`** (Player) | **`4`** | `<= 35,000` (`>= 0.45`) | `<= 18,000` (`>= 0.20`) | `<= 9,000` (`>= 0.08`) | `<= 4,000` (`>= 0.015`) | `< 0.015` |
| **`RivalBike`** (AI Track + Rider) | **`4`** | `<= 45,000` (`>= 0.38`) | `<= 20,000` (`>= 0.16`) | `<= 9,000` (`>= 0.06`) | `<= 4,000` (`>= 0.012`) | `< 0.012` |
| **`TrafficVehicle`** (AI Cars) | **`3`** | `<= 20,000` (`>= 0.35`) | `<= 8,000` (`>= 0.15`) | `<= 3,500` (`>= 0.05`) | `<= 1,000` (`>= 0.012`) | `< 0.012` |
| **`RoadModule`** (10–25 m) | **`2`** | `<= 4,500` (`>= 0.25`) | `<= 1,000` (`>= 0.08`) | `<= 400` (`>= 0.015`) | *(optional / cull)* | `< 0.015` (`> 600 m`) |
| **`Building`** (Modular City/Track) | **`4`** | `<= 15,000` (`>= 0.35`) | `<= 7,500` (`>= 0.14`) | `<= 3,000` (`>= 0.04`) | `<= 750` (`>= 0.008`) | `< 0.008` |
| **`Prop` / `Foliage`** | **`2`** | `<= 5,000` (`>= 0.30`) | `<= 2,000` (`>= 0.10`) | `<= 600` (`>= 0.02`) | *(optional / billboard)* | `< 0.020` (`> 120 m`) |

---

## 4. `AssetPostprocessor` & Automated Validation Gates

### 4.1 Two-Stage Validation Pipeline

1. **Interactive & CI Editor Validator ([MotoAssetImportValidator.cs](file:///Assets/MotoVerse/Scripts/Editor/MotoAssetImportValidator.cs)):**
   - Invoked via Unity Editor menu **`MotoVerse > Validation > Validate Asset Specs`** or via pure static C# methods in EditMode NUnit tests / batchmode CI.
   - **Read-Only Guarantee:** Never mutates open scenes, `ProjectSettings/`, or asset `.meta` files; emits structured `ValidationIssue` records (`Severity.Error` vs. `Severity.Warning`) covering:
     - `ModelImporter` settings (`globalScale == 1`, `useFileUnits == true`, `importBlendShapes == false`, `isReadable == false`, `meshOptimizationFlags == Everything`, `generateSecondaryUV` per static/dynamic rule, `Humanoid` rig on riders).
     - `TextureImporter` settings (`mipmapEnabled == true`, `streamingMipmaps == true` on world/vehicle textures, `sRGBTexture == false` on `NormalMap` and `MaskMap`, `BC7`/`BC5` PC limits and `<= 1024` ASTC mobile overrides).
     - `LODGroup` verification (`LOD0–LOD3` presence, `LODFadeMode.CrossFade`, triangle counts within category ceilings, material slot counts `<=` cap).
     - Hero Bike pivot hierarchy verification (`HeroBike_Root`, `Steering_Pivot`, `FrontFork_Upper`, `FrontFork_Lower`, `FrontWheel_Hub`, `FrontWheel_Spin`, `FrontBrake_Rotor*` inside spin, `FrontBrake_Caliper*` stationary on `FrontFork_Lower`, `Swingarm_Pivot`, `RearWheel_Hub`, `RearWheel_Spin`, `Chain_Mesh_Scroll`, `HandGrip_L/R`, `FootPeg_L/R`, `Pelvis_Seat`).

2. **Optional `AssetPostprocessor` Policy (Technical Artist Coordination):**
   - If an `AssetPostprocessor` is added later under `Assets/MotoVerse/Scripts/Editor/`, it should **default-configure** newly imported assets in `Assets/Art/` (`importBlendShapes = false`, `importCameras = false`, `importLights = false`, `isReadable = false`, `streamingMipmaps = true`) on **first import only** (`assetImporter.importSettingsMissing`), logging warnings rather than blocking WIP iteration, while `MotoAssetImportValidator` acts as the hard Milestone Exit Gate.

---

## 5. `ASSET_LICENSE_LEDGER.json` Commercial Compliance

Per `ASSET_PRODUCTION_STRATEGY.md` Section 2, **zero unverified external or OEM assets** may enter `Assets/Art/`.

### 5.1 Required Ledger File & Schema

- **Canonical File Path:** `design/art/ASSET_LICENSE_LEDGER.json`
- **Mandatory Top-Level Fields:** `"schema_version": "1.0.0"`, `"project": "MOTO VERSE"`, `"entries": [ ... ]`.
- **Mandatory Per-Entry Fields (`17` required keys):**
  - `asset_id` (`^AST-[0-9]{4}$`, e.g., `AST-0001`)
  - `asset_name`, `asset_category` (`HeroBike | Rider | TrafficVehicle | Environment | RoadKit | TexturePBR | HDRI | Audio | FontUI`)
  - `source_platform`, `source_url`, `author_or_vendor`
  - `license_type` (**Allowed only:** `Custom-InHouse`, `CC0-1.0`, `CC-BY-4.0`, `Unity-Asset-Store-Standard`, `Fab-Standard`, `SIL-OFL-1.1`)
  - `commercial_use_allowed` (`true` mandatory), `modification_allowed` (`true` mandatory)
  - `attribution_required` (`bool`), `attribution_text` (`string` — must mirror into `NOTICE.txt` & Credits if `true`)
  - `trademark_ip_clearance` (explicit confirmation that all OEM trademarks/plates are stripped or original)
  - `receipt_or_proof_ref` (local invoice PDF or `RawArt/` `.blend` path)
  - `unity_target_path` (path under `Assets/Art/...`)
  - `verified_by`, `verified_date` (`YYYY-MM-DD`), `approval_status` (**`APPROVED`** required before import; `QUARANTINED` or `REJECTED` blocks import)

### 5.2 Hard Rejection Triggers

Any asset failing these checks is rejected back to `Quarantine/` immediately:
1. Missing `ASSET_LICENSE_LEDGER.json` entry or `approval_status != "APPROVED"`.
2. `CC-BY-NC`, `CC-BY-ND`, `CC-BY-SA`, `GPL`, `Editorial Use Only`, or vague `"Royalty-Free"` without commercial EULA.
3. Unstripped real-world OEM badges, trade-dress wordmarks, or real license plates.
4. `commercial_use_allowed == false` or `modification_allowed == false` (blocks LOD generation & shader packing).
