# MOTO VERSE — 3D Asset Production & Acquisition Strategy

> **Status**: Draft (Pre-Production Gate Reference)
> **Owned By**: art-director (coordinated with technical-artist & producer)
> **Last Updated**: 2026-11-12
> **Target Engine**: Unity 6.3 LTS (`6000.3.x`) — URP (`RenderGraph` + `GPU Resident Drawer`)
> **Target Hardware**: RTX 4060 Laptop GPU (`8,188 MiB` VRAM, `6,144 MB` cap), `16 GB` RAM (`10,240 MB` cap), `1920x1080 @ 60 FPS`
> **Governing Visual Spec**: [art-bible.md](file:///E:/MOTO-VERSE/design/art/art-bible.md) & [REFERENCE_IMAGE_ANALYSIS.md](file:///E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md)

---

## 1. Strategic Purpose & Core Production Rules

MOTO VERSE is a commercial PC game (`project.yaml: goal: sell`). Every 3D mesh, texture, HDRI, shader texture, and character rig entering `Assets/Art/` must satisfy three non-negotiable gates:

1. **Zero Unverified IP or License Contamination:** Never assume "free download" equals commercial-safe. No asset enters Unity `Assets/` without an `APPROVED` entry in the **External Asset License Ledger**.
2. **Mechanical & Shader Authenticity:** Hero motorcycles are not static single-mesh props—they require a strict mechanical pivot hierarchy (`Steering -> Fork Upper -> Fork Lower -> Caliper / Spinning Wheel + Rotor`) and PBR Clearcoat/MaskMap authoring.
3. **Hero-First Scope Discipline:** **Hero Bike #1 + Rider Rig/IK** must be modeled, rigged, shaded, and validated in Unity PlayMode on a greybox test track **before** expanding to open-world city/mountain biomes or additional motorcycles.

---

## 2. Commercial-Safe Acquisition & License Ledger Schema

### 2.1 Commercial Safety Policy ("Free != Commercial")
Many public 3D hubs (Sketchfab, TurboSquid, CGTrader, ArtStation, Thingiverse, Mixamo/Quixel/etc.) host "free" downloads under licenses that **forbid commercial sale**, **forbid modification**, **require viral share-alike**, or **contain real-world manufacturer trademarks**.

| License / Condition | Status in MOTO VERSE | Action Required |
| :--- | :---: | :--- |
| **Custom In-House (`Blender` / `3ds Max`)** | **ALLOWED** | Store master `.blend`/`.max` in `RawArt/`; log as `Custom-InHouse`. |
| **CC0 1.0 Universal (Public Domain)** *(e.g., Poly Haven HDRIs/textures, AmbientCG PBR surfaces)* | **ALLOWED** | Verify exact source URL & date; log in ledger. |
| **CC-BY 4.0 (Attribution)** | **ALLOWED (Restricted)** | Must add exact `attribution_text` to in-game Credits & `NOTICE.txt`; avoid for hero bikes where clean IP ownership is preferred. |
| **Unity Asset Store (Standard / Extension License) / Fab Standard Commercial** | **ALLOWED** | Retain purchase/download invoice PDF/receipt ID; verify no embedded third-party editorial assets inside the pack. |
| **CC-BY-NC / CC-BY-ND / CC-BY-SA / GPL** | **PROHIBITED** | **Hard Reject.** (`NC` blocks commercial sales; `ND` blocks LOD/material edits; `SA`/GPL risks copyleft contamination.) |
| **Editorial Use Only / Personal Learning / Unspecified ("Royalty-Free" without EULA)** | **PROHIBITED** | **Hard Reject.** Never import into `Assets/`. |
| **Real OEM Trademarks & Trade Dress** *(BMW, Suzuki, Yamaha, Honda, Ducati, real storefront brands)* | **PROHIBITED** | **Sanitize Before Import.** Reference images (`REF-01`–`REF-06`) are silhouette/engineering inspirations only; strip all OEM badges, model names, and real plates, replacing them with original MOTO VERSE branding (`MOTO VERSE`, `MV-07 IND`, `#60`). |

### 2.2 Quarantine-to-Production Folder Gate
External downloads **must never** land directly inside `Assets/`:
1. **Stage 1 — Quarantine:** Download into `E:\MOTO-VERSE-RAW\Quarantine\<asset_id>\` (outside the Unity project).
2. **Stage 2 — Audit & Sanitize:** Verify license terms, strip OEM logos/trademarks, verify poly/texture budgets, convert textures to standard PBR MaskMaps.
3. **Stage 3 — Ledger Sign-Off:** Record entry in `E:\MOTO-VERSE\design\art\ASSET_LICENSE_LEDGER.json` (and human-readable summary table) with `approval_status: "APPROVED"`.
4. **Stage 4 — Unity Import:** Move validated `.fbx` + `.png` into `Assets/Art/...` with naming per `art-bible.md` Section 8.1.

### 2.3 External Asset License Ledger Schema

Per CCGS `data-files.md` (strict valid JSON schema), the ledger is maintained at `E:\MOTO-VERSE\design\art\ASSET_LICENSE_LEDGER.json` using the following canonical schema:

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "title": "MOTO VERSE External Asset License Ledger",
  "type": "object",
  "required": ["schema_version", "project", "entries"],
  "properties": {
    "schema_version": { "type": "string", "const": "1.0.0" },
    "project": { "type": "string", "const": "MOTO VERSE" },
    "entries": {
      "type": "array",
      "items": {
        "type": "object",
        "required": [
          "asset_id",
          "asset_name",
          "asset_category",
          "source_platform",
          "source_url",
          "author_or_vendor",
          "license_type",
          "commercial_use_allowed",
          "modification_allowed",
          "attribution_required",
          "attribution_text",
          "trademark_ip_clearance",
          "receipt_or_proof_ref",
          "unity_target_path",
          "verified_by",
          "verified_date",
          "approval_status"
        ],
        "properties": {
          "asset_id": { "type": "string", "pattern": "^AST-[0-9]{4}$" },
          "asset_name": { "type": "string" },
          "asset_category": {
            "type": "string",
            "enum": ["HeroBike", "Rider", "TrafficVehicle", "Environment", "RoadKit", "TexturePBR", "HDRI", "Audio", "FontUI"]
          },
          "source_platform": { "type": "string" },
          "source_url": { "type": "string" },
          "author_or_vendor": { "type": "string" },
          "license_type": {
            "type": "string",
            "enum": ["Custom-InHouse", "CC0-1.0", "CC-BY-4.0", "Unity-Asset-Store-Standard", "Fab-Standard", "SIL-OFL-1.1"]
          },
          "commercial_use_allowed": { "type": "boolean" },
          "modification_allowed": { "type": "boolean" },
          "attribution_required": { "type": "boolean" },
          "attribution_text": { "type": "string" },
          "trademark_ip_clearance": { "type": "string" },
          "receipt_or_proof_ref": { "type": "string" },
          "unity_target_path": { "type": "string" },
          "verified_by": { "type": "string" },
          "verified_date": { "type": "string", "format": "date" },
          "approval_status": {
            "type": "string",
            "enum": ["APPROVED", "QUARANTINED", "REJECTED"]
          }
        }
      }
    }
  }
}
```

#### Human-Readable Ledger View (Template)

| Asset ID | Asset Name | Category | Source / Author | License | Commercial? | Modifiable? | Attribution Required? | IP / Trademark Clearance | Proof Ref | Unity Path | Status |
| :--- | :--- | :--- | :--- | :--- | :---: | :---: | :---: | :--- | :--- | :--- | :--- |
| `AST-0001` | `bike_sport_01` (Example) | `HeroBike` | In-House (`Blender`) | `Custom-InHouse` | Yes | Yes | No | Original bodywork inspired by REF-02/03; MV branding only | `RawArt/Bikes/bike_sport_01.blend` | `Assets/Art/Bikes/Sport01/` | `APPROVED` |

---

## 3. Custom 3D Modeling Pipeline (Blender 4.x LTS + 3ds Max 2018)

Per `PHASE_0_UNITY_AUDIT.md`, **Autodesk 3ds Max 2018** is already installed on the workstation, while **Blender 4.x LTS** is recommended to be installed on `E:\Tools\Blender\` for modern motorcycle modeling, baking, and glTF/FBX workflows.

### 3.1 Tool Responsibility Split

| DCC Tool | Assigned Asset Categories | Rationale |
| :--- | :--- | :--- |
| **Blender 4.x LTS** *(Recommended Install)* | Hero Motorcycles (`bike_*`), Rider + Gear (`rider_*`), AI Traffic Vehicles (`veh_*`), Organic Cliffs/Rocks, UV Unwrapping & Cage High-to-Low Baking | Superior subdivision/hard-surface fairing modifiers, built-in Cycles/Shader baking, clean Humanoid FBX armature export (`Apply Transform` experimental/standard axis handling), and zero license cost. |
| **Autodesk 3ds Max 2018** *(Currently Installed)* | Modular City Buildings (`env_city_*`), Glass Skybridges, Pit Lane & Grandstands (`env_track_*`), Arched Rock Tunnels, Road/Kerb Spline Kits (`road_*`) | Fast spline extrusion, architectural chamfer/grid snapping, multi-sub-object trim sheet mapping, and proven architectural FBX export. |
| **Texture Authoring** *(Blender Bake / Substance / ArmorPaint / Krita / Photoshop)* | PBR Albedo, OpenGL Tangent Normal, Channel-Packed URP MaskMap | Generates exact `R:Metallic / G:AO / B:CoatOrDetail / A:Smoothness` maps within 1K–2K/4K tiers. |

### 3.2 Mandatory Scene & Export Standards (DCC -> Unity 6.3 LTS)
Every `.fbx` exported to Unity must pass these exact settings to prevent inverted wheels, 100x scale bugs, or broken fork axes:
1. **Units & Scale:** `Meters` (`1.0 unit = 1.0 meter`). Hero Sportbike wheelbase `~1.42–1.45 m`, seat height `~0.81–0.83 m`, front/rear tyre outer diameter `~0.60–0.63 m` (17-inch rim).
2. **Coordinate Orientation:** In Unity, **`+Z` = Forward**, **`+Y` = Up**, **`+X` = Right**.
   - *Blender FBX Export:* Forward = `-Z Forward` or `Z Forward` tested once via Unity import check so local `transform.forward` points out the front headlight with `Scale (1, 1, 1)` and `Rotation (0, 0, 0)` on the prefab root; **Enable `Apply Unit` + `Apply Transform` (meshes)** and **Disable `Add Leaf Bones`** on armatures.
   - *3ds Max 2018 FBX Export:* Reset XForm (`Utilities > Reset XForm`) on all static meshes before export; `Axis Conversion: Y-Up`, `Scale Factor: Meters`, `FBX 2018/2020 Binary`, `Smoothing Groups = ON`, `Tangents and Binormals = ON`, `Embed Media = OFF`.
3. **Texel Density & UVs:**
   - Hero Bike Bodywork: `~1,024 px / meter` (ensures crisp livery decals & clearcoat edges in 3D Garage `REF-02`).
   - Environment Modular Buildings / Roads: `~256–512 px / meter` using tileable trim sheets (`UV0` tiling, `UV1` non-overlapping lightmap UVs).
4. **High-to-Low Poly Baking:**
   - Bake bolts, weld seams, radiator fins, and carbon-weave micro-grooves from high-poly onto low-poly LOD0 `Normal` (`BC5`, OpenGL `+Y` Green channel) + `AO` (`MaskMap.G`) to keep Hero Bikes inside `65k–95k` tris and `6–7` material slots.
5. **Unity Model Importer Standards:**
   - `Mesh Compression`: `Off` or `Low` for hero bikes (prevents normal/clearcoat banding); `Medium` for environment props.
   - `Read/Write Enabled`: **OFF** for all visual meshes (halves RAM/VRAM duplication; keep **ON** *only* on simplified collision meshes if runtime MeshCollider baking is required).
   - `Generate Lightmap UVs`: **ON** for static environment meshes; **OFF** for dynamic bikes/riders/traffic.

---

## 4. Hero Bike Mechanical Hierarchy & Pivot Specification

Grounded directly in **`REF-02` (BMW S1000R front close-up)**, **`REF-01` (Suzuki track lean)**, and **`REF-03` (Street sport rear/exhaust/lights)**.

### 4.1 Required Unity Prefab Hierarchy

```text
HeroBike_Root                          [Root transform at ground contact patch midpoint; +Z Forward, +Y Up]
├── Physics_Colliders                  [Simplified primitive/convex colliders — never render meshes]
├── Chassis_Main                       [Frame, tank, main fairings, engine block, radiator, rear subframe]
│   ├── DashCluster_Screen             [3D TFT screen mesh — emissive + diegetic UI texture/Camera target]
│   ├── Taillight_Brake_Emissive       [Separate mesh/material index for brake intensity switching]
│   ├── TurnSignal_Rear_L              [Separate emissive material slot]
│   ├── TurnSignal_Rear_R              [Separate emissive material slot]
│   ├── Exhaust_Assembly               [Header + mid-pipe + canister; REF-01 twin / REF-03 single]
│   │   └── Exhaust_HeatGlow_Mask      [Optional vertex/emissive heat tint mask driven by RPM/temp]
│   ├── Rider_MountPoints              [Empty transform anchors for Animation Rigging IK]
│   │   ├── IK_Pelvis_Seat             [Rider hip anchor + hang-off lateral offset target]
│   │   ├── IK_Foot_L                  [Left footpeg grip target]
│   │   ├── IK_Foot_R                  [Right footpeg grip target]
│   │   └── LookAhead_Apex_Pivot       [Procedural target moved along turn curvature for helmet aim]
│   └── Swingarm_Pivot                 [Pivot at exact swingarm axle on frame; rotates around Local X]
│       ├── RearShock_Link             [Optional piston/spring compression pair]
│       ├── RearBrake_Caliper          [STATIONARY relative to Swingarm — NEVER spins with wheel]
│       ├── Chain_Mesh_Scroll          [Static tensioned chain mesh using UV-scroll offset synced to wheel RPM]
│       └── RearWheel_Hub              [Pivot at exact rear axle center]
│           ├── RearWheel_Spin         [Tyre + Rim + Spokes — spins around Local X]
│           ├── RearBrake_Rotor        [Perforated steel disc — spins with RearWheel_Spin]
│           └── RearSprocket           [Spins with RearWheel_Spin]
└── Steering_Pivot                     [Pivot at steering head tube center; tilted back by rake angle (e.g. +24° around X)]
    ├── TripleClamp_Upper              [Top yoke + steering nut + key cylinder]
    ├── Handlebars_Assembly            [Clip-ons / tubular bar + grips + switch cubes]
    │   ├── IK_Hand_L                  [Left grip IK target for Rider hand]
    │   ├── IK_Hand_R                  [Right grip IK target for Rider hand (rotates subtly for throttle)]
    │   ├── Lever_Clutch_L             [Pivot at lever perch pin; rotates around Local Y/Z on clutch pull]
    │   └── Lever_Brake_R              [Pivot at lever perch pin; rotates around Local Y/Z on front brake]
    ├── Headlight_Assembly             [Glass/polycarbonate housing + dual-bar DRL + SpotLight anchor]
    │   ├── Headlight_DRL_Emissive     [Always-on DRL emissive slot (REF-02)]
    │   ├── Headlight_Main_Emissive    [High/Low beam emitter mesh]
    │   ├── Headlight_SpotLight        [URP Real-Time SpotLight (casts shadows at night — REF-06)]
    │   ├── TurnSignal_Front_L         [Stalk-mounted LED indicator (REF-02)]
    │   └── TurnSignal_Front_R         [Stalk-mounted LED indicator (REF-02)]
    └── FrontFork_Upper                [Gold/black outer anodized stanchion tubes fixed to TripleClamp]
        └── FrontFork_Lower            [Inner chrome/black fork tubes + fork bottoms; SLIDES along Local Y (fork axis)]
            ├── FrontFender            [Mudguard + mounting bolts — moves with FrontFork_Lower]
            ├── FrontBrake_Caliper_L   [Radial caliper + braided line anchor — STATIONARY on FrontFork_Lower]
            ├── FrontBrake_Caliper_R   [Radial caliper (dual-disc) — STATIONARY on FrontFork_Lower]
            └── FrontWheel_Hub         [Pivot at exact front axle center]
                ├── FrontWheel_Spin    [Tyre + Rim + Spokes — spins around Local X]
                └── FrontBrake_Rotor_L_R [Perforated floating steel discs — spin with FrontWheel_Spin]
```

### 4.2 Strict Pivot & Mechanical Rules

| Assembly | Exact Pivot Location | Allowed Local Axis & Range | Critical Separation Rule |
| :--- | :--- | :--- | :--- |
| **`HeroBike_Root`** | Bottom midpoint between front and rear contact patches (`Y = 0` at static sag). | World `Position` + `Lean Roll (Z)` / `Pitch (X)` / `Yaw (Y)` driven by bike physics. | Ground plane at `Y = 0` ensures predictable lean-angle contact math. |
| **`Steering_Pivot`** | Center of steering head bearing; **local `+Y` aligned parallel to fork rake angle** (`23.5°–25.0°` for sport, `26°–27°` for ADV). | Rotates around **Local `Y`** (`-32°` to `+32°` lock-to-lock; `±2°–8°` countersteer at speed). | Everything attached to front end (bars, headlight, upper & lower forks, front wheel) inherits this rake axis cleanly. |
| **`FrontFork_Lower`** | Top of lower slider / axle alignment along `Steering_Pivot`'s fork axis. | Translates strictly along **Local `Y`** (`0.0 m` full droop to `+0.12 m` sport / `+0.20 m` ADV compression). | Must NOT squash/scale mesh—pure linear translation along fork axis (`REF-02`). |
| **`FrontWheel_Spin` & `FrontBrake_Rotor`** | Exact geometric center of the front axle (`(0, axleY, axleZ)`). | Rotates continuously around **Local `X`** (`omega = v / wheelRadius`). | **Rotors MUST be children of `FrontWheel_Hub`**, while **Calipers MUST be children of `FrontFork_Lower`**. Calipers translate with suspension bumps but **never spin**. |
| **`Swingarm_Pivot`** | Frame swingarm pivot bolt axis. | Rotates around **Local `X`** (`-6°` droop to `+10°` bump compression). | Rear suspension compression arcs the rear axle naturally around the swingarm pivot. |
| **`RearWheel_Spin`, `RearBrake_Rotor`, `RearSprocket`** | Exact geometric center of the rear axle. | Rotates continuously around **Local `X`**. | `RearBrake_Caliper` is parented to `Swingarm_Pivot` (stationary relative to wheel spin). |
| **`Chain_Mesh_Scroll`** | Aligned along top/bottom chain run on `Swingarm_Pivot`. | **UV-Offset Animation** on `Chain` material (`offset.x += wheelRPM * chainRatio * dt`). | Avoids 100+ rigged chain-link bones (saves skinning CPU & draw calls while looking identical at 3–4 m). |
| **`Brake/Clutch Levers`** | Pivot pin inside master cylinder perch. | Local rotation `0°` to `18°` inward pull linked to brake/clutch input axis (`REF-02`). | Visible in Handlebar/First-Person cam & 3D Garage inspection. |
| **Lights (`Headlight`, `Brake`, `Indicators`)** | Dedicated sub-meshes / material indices. | Shader `_EmissionColor` + intensity toggled via `MaterialPropertyBlock` (zero material cloning). | Avoids `renderer.material` instancing leaks (`engine-code.md`). |

### 4.3 Hero Bike Material Slot Cap (`<= 7` Slots)
To keep `max_draw_calls <= 2000` and preserve GPU Resident Drawer / SRP Batcher efficiency across the player and up to 7 AI track rivals:
1. `mat_bike_paint_clearcoat` — Customizable primary bodywork paint (URP Lit/Shader Graph with Clearcoat layer `Smoothness 0.88`, metallic flake optional).
2. `mat_bike_carbon_matte` — Satin charcoal plastics, airbox shrouds, inner mudguards (`Smoothness 0.40–0.48`).
3. `mat_bike_metal_brushed` — Exhaust canisters, triple clamps, swingarm, footpegs (`Metallic 0.90`, `Smoothness 0.65–0.75`).
4. `mat_bike_metal_anodized` — Inverted gold/black fork stanchions, caliper bodies, levers (`Metallic 0.85`, tinted albedo).
5. `mat_bike_brake_rotor_steel` — Machined perforated steel disc with radial brushed normal/anisotropic sheen (`Metallic 0.92`, `Smoothness 0.72`).
6. `mat_bike_tyre_rubber` — Matte vulcanized tyre tread & sidewall (`Metallic 0.0`, `Smoothness 0.25–0.38`, directional tread normal).
7. `mat_bike_lights_emissive_glass` — Headlight lens/DRL/taillight/turn-signal emissive atlas (driven via `MaterialPropertyBlock` emission intensity).

---

## 5. Strict Production Priority Rule (Hero Bike #1 + Rider First)

### 5.1 The Non-Negotiable Phase Gate
> **HARD PRODUCTION RULE:** No open-world city district, mountain highway biome, racing circuit complex, AI traffic fleet, or additional motorcycle (`Hero Bike #2`, `Hero Bike #3`) may enter full art production until **Milestone A (Hero Bike #1 + Rider)** passes PlayMode & Visual Gate sign-off on a greybox test track.

**Why This Rule Exists:**
- If pivot hierarchies, fork rake angles, tyre radius scaling, rider IK hand/foot targets, clearcoat shader lighting, or LOD/material slot budgets are flawed on Bike #1, multiplying those flaws across 3 bikes + 8 rivals + an open city multiplies rework cost by 5x–10x.
- Validating Hero Bike #1 + Rider early establishes the exact **VRAM baseline**, **frame time baseline (`< 16.6 ms`)**, and **feel benchmark** on the RTX 4060 Laptop before world geometry adds draw-call pressure.

### 5.2 Phased Production Roadmap

| Milestone | Scope Lock | Mandatory Exit Criteria (Before Advancing) |
| :--- | :--- | :--- |
| **Milestone A: Hero Bike #1 + Rider Vertical Anchor** *(HIGHEST PRIORITY)* | 1. **Hero Bike #1** (Street/Sport per `REF-02`, `REF-03`)<br>2. **Rider Rig + Armor Suit + Animation Rigging IK** (`REF-01`, `REF-03`)<br>3. **7-slot PBR Clearcoat Shader** + `LOD0–LOD3` | - LEDGER: `APPROVED` (`Custom-InHouse` or audited commercial).<br>- Hierarchy passes automated prefab check (fork translates on rake axis; wheels/rotors spin on axle X; calipers stay stationary; chain UV scrolls).<br>- Rider hands/feet stay locked on grips/pegs through full steering lock & `45°` lean.<br>- `<= 95k` tris LOD0 bike + `<= 35k` tris LOD0 rider.<br>- Runs > 100 FPS on greybox track at `1920x1080` on RTX 4060 Laptop. |
| **Milestone B: Core Road Kit & Physics Test Track** | Modular 2-lane & 4-lane asphalt kit + Wet Asphalt Shader Graph (`_WorldWetness`) + basic FIA kerb & guardrail kit | - Global `_WorldWetness` (`0.0 -> 1.0`) transitions dry asphalt to puddle reflections (`REF-06`).<br>- Seamless spline/modular snapping with zero Z-fighting. |
| **Milestone C: Region A (City Vertical Slice) + Traffic** | 1 km² Metropolitan City block (`REF-03`, `REF-06`), 3 AI traffic car archetypes, streetlights + banners, Night/Rain profile | - Total scene draw calls `< 1,400` dry / `<= 2,000` rainy night.<br>- `>= 60 FPS` (`<= 16.6 ms`) & VRAM `<= 6,144 MB` on RTX 4060 Laptop.<br>- Zero colorblind-only traffic/HUD defects. |
| **Milestone D: Hero Bike #2 (Supersport) + Region G (Racing Circuit)** | Supersport fairing bike (`REF-01`, `REF-05`) + Track Racer suit + Pit Lane (`01`/`02`) & Sunset Circuit | - Shares Rider rig & IK controller from Milestone A.<br>- Sunset `3400K` golden-hour profile validated at `60 FPS`. |
| **Milestone E: Hero Bike #3 (Adventure) + Region C (Mountain Highway)** | Adventure Touring bike (`REF-04` w/ spoked wheels & panniers) + Mountain Gorge, Rock Tunnel & Waterfall | - Addressables streaming keeps system RAM `<= 10,240 MB` across City -> Mountain -> Circuit seamless transitions. |

### 5.3 Asset Rejection Criteria (Pre-Import & `asset-audit` Gate)
Any asset submitted to `Assets/Art/` is **immediately rejected** back to `RawArt/` if it violates any of the following:
1. Missing or `QUARANTINED`/`REJECTED` entry in `ASSET_LICENSE_LEDGER.json`.
2. Visible real-world OEM logos, trademarks, or un-cleared license plates.
3. Non-applied transforms (`Scale != 1,1,1`) or incorrect `+Z` forward orientation.
4. Brake calipers parented inside spinning wheel hubs (calipers spin with wheel) or missing `FrontFork_Lower` suspension axis separation.
5. Exceeds category triangle, material slot (`> 7` on hero bike), or texture tier cap (`> 2K` on world assets), or lacks `LODGroup` (`LOD0–LOD3`).
6. Unpacked raw textures instead of URP `MaskMap` (`R:Metallic, G:AO, B:Detail/Coat, A:Smoothness`), or `Mipmap Streaming` disabled.
