# Material & Texture Strategy (`Unity 6.3 LTS` / `URP 17.3.0`)

> **Status:** Production Spec (Milestone A–E Governing Standard)
> **Owner:** 3D Asset Production Lead (`art-director`, coordinated with `technical-artist`)
> **Engine / Pipeline:** Unity 6.3 LTS (`6000.3.x`), URP `17.3.0` (`RenderGraph`, `GPU Resident Drawer`, `SRP Batcher`)
> **Target Hardware Baseline:** RTX 4060 Laptop (`8,188 MiB` VRAM, `6,144 MB` total VRAM cap, `3,072 MB` Mipmap Streaming texture pool, `<= 2,000` draw calls)
> **Governing Docs:** [art-bible.md](file:///design/art/art-bible.md), [ASSET_PRODUCTION_STRATEGY.md](file:///design/art/ASSET_PRODUCTION_STRATEGY.md), [REFERENCE_IMAGE_ANALYSIS.md](file:///docs/art/REFERENCE_IMAGE_ANALYSIS.md)

---

## 1. 7-Slot URP PBR Clearcoat Material Architecture (Hero Motorcycles)

To enforce `max_draw_calls <= 2,000` and preserve **SRP Batcher + GPU Resident Drawer** batching across the player motorcycle and up to 7 AI track rivals (`REF-05`), every Hero Motorcycle is strictly capped at **7 canonical material slots**. All materials use **URP `Lit` (Clearcoat enabled where specified)** or the project's shared URP Shader Graphs (`SG_Moto_Clearcoat`, `SG_Moto_LightsEmissive`, `SG_Moto_ChainScroll`).

| Slot # | Material Asset Name | Shader / Surface Type | Base Albedo / Value Calibration | Metallic (`MaskMap.R`) | Smoothness (`MaskMap.A`) | Clearcoat (`MaskMap.B` / Prop) | Purpose & Visual Notes (`REF-01`–`REF-06`) |
| :---: | :--- | :--- | :--- | :---: | :---: | :---: | :--- |
| **1** | **`mat_bike_paint_clearcoat`** (`Clearcoat Paint`) | `SG_Moto_Clearcoat` *(or URP Lit + Coat)*, Opaque | Customizable primary/secondary livery (default **Apex Crimson `#D61F2C`**, `Albedo <= #EBEBEB`) | `0.15 – 0.85` *(metallic flake paint)* or `0.0` *(solid gloss)* | Base Coat: `0.62 – 0.78`<br>Clearcoat: `0.88 – 0.92` | `CoatMask = 1.0` (`MaskMap.B` = Livery/Flake/Coat mask) | Tank, front cowl, side fairings, front fender, tail cowl. Crisp dual-lobe Fresnel reflections in 3D Garage (`REF-02`) & rainy night (`REF-06`). |
| **2** | **`mat_bike_carbon_matte`** (`Matte Carbon`) | URP `Lit`, Opaque + Detail Normal | Carbon Asphalt (`#1B1E23`–`#282D34`, always `>= #141414`) | `0.00` | `0.40 – 0.48` | `0.0` (`MaskMap.B` = Carbon weave / polymer grain mask) | Airbox shrouds, belly pan, inner mudguard, chain guard, mirror shells, switch housings. High-frequency tileable 2x2 twill carbon detail normal. |
| **3** | **`mat_bike_metal_brushed`** (`Brushed Metal`) | URP `Lit`, Opaque | Titanium Silver (`#B8C0CA`–`#C8CFD8`) / Gunmetal frame (`#3B4048`) | `0.88 – 0.92` | `0.65 – 0.75` | `0.0` (`MaskMap.B` = Exhaust heat-tint / patina mask) | Exhaust header & canister, swingarm, triple clamps, rearsets, footpegs, hardware bolts. Directional brushed normal map. |
| **4** | **`mat_bike_metal_anodized`** (`Anodized Metal`) | URP `Lit`, Opaque | **Anodized Gold (`#D4A23A`)** / Black (`#22252A`) / Crimson accents | `0.85 – 0.90` | `0.72 – 0.80` | `0.0` | Inverted fork outer stanchions (`REF-02`), radial brake caliper bodies, brake/clutch levers, fork caps, preload adjusters. |
| **5** | **`mat_bike_brake_rotor_steel`** (`Brake Rotor Steel`) | URP `Lit` *(Alpha Clip `0.5` if cutout holes)*, Opaque/Cutout | Machined Steel (`#AEB6C0`) | `0.92` | `0.70 – 0.76` | `0.0` | Front floating perforated discs (`320 mm`), rear disc, rear sprocket. Radial lathe-turned groove normal map catching wheel-rotation specular flicker. |
| **6** | **`mat_bike_tyre_rubber`** (`Tyre Rubber`) | URP `Lit`, Opaque | Vulcanized Charcoal (`#16181C`–`#1F2228`) | `0.00` | `0.25 – 0.38` *(dry)*<br>up to `0.68` *(wetness)* | `0.0` (`MaskMap.B` = Tread wear / wetness porosity) | Front & rear tyres, handlebar grips, rider seat pad. Directional sport tread groove normal + `MV-SPORT ZR17` sidewall embossing. |
| **7** | **`mat_bike_lights_emissive_glass`** (`Lights Emissive Glass`) | `SG_Moto_LightsEmissive`, Opaque/Transparent | Lens Tint (`#12161C` smoke) / Clear Glass (`#D8E2EC`) | `0.00 – 0.10` | `0.92 – 0.96` | `1.0` *(Clear polycarbonate)* | Headlight DRL bars, projector lenses, split rear taillight/brake blade, front/rear turn signals, TFT dash face. Driven per-zone via `MaterialPropertyBlock`. |

> **Shared Chain Material Rule:** `Chain_Mesh_Scroll` either shares Slot 3 (`mat_bike_metal_brushed` via UV-offset Shader Graph keyword/variant) or replaces an unused slot if `mat_bike_metal_brushed` is already configured with `ChainScroll` UV offset `(0, 0)` on static parts and dynamic offset via `MaterialPropertyBlock` on `Chain_Mesh_Scroll` — **keeping total slots `<= 7`**.

---

## 2. URP Texture & `MaskMap` Channel-Packing Rules

### 2.1 Mandatory PBR Texture Set (Max 3 Maps per Material)

Every PBR material uses at most **3 texture maps** (`Albedo`, `Normal`, `MaskMap`) plus optional `Emission` mask packed or shared:

1. **Albedo (`*_albedo_*.png`) — `sRGB = ON`**
   - **Energy Conservation Bounds (`art-bible.md` §8.1):** Never paint pure black (`< #141414` / `20 sRGB`) or pure snow white (`> #EBEBEB` / `235 sRGB`). Unlit albedo outside `[20..235]` breaks URP physical lighting across noon (`5800K`) and sunset (`3400K`).
   - Alpha channel unused (`RGB` only, `alphaIsTransparency = false`) on opaque materials so **BC7** allocates 100% bitrate to RGB precision. Use Alpha only on Cutout/Transparent foliage or glass.

2. **Normal Map (`*_normal_*.png`) — `sRGB = OFF`, `Texture Type = Normal Map`**
   - **OpenGL Tangent Space (`+Y` Green Channel Up):** Mandatory across Blender 4.x, 3ds Max 2018, and Substance/ArmorPaint exports. **DirectX (`-Y`) normal maps must have their Green channel inverted before Unity import.**
   - Store high-poly baked bolts, radiator fins, leather perforations, and carbon weave in the Normal map rather than raw geometry.

3. **URP `MaskMap` (`*_mask_*.png`) — `sRGB = OFF` (Linear Data)**

| Channel | Bit Depth | Meaning | Value Rules |
| :---: | :---: | :--- | :--- |
| **`R` (Red)** | 8-bit Linear | **Metallic** | `0` = Dielectric (`Rubber`, `Carbon`, `Leather`, `Asphalt`); `255` = Bare Metal (`BrushedMetal`, `Anodized`, `BrakeRotor`). Avoid intermediate gray except metallic paint flake (`38–215`) or oxidized metal. |
| **`G` (Green)** | 8-bit Linear | **Ambient Occlusion (AO)** | Baked contact crevices (`0` deep shadow, `255` unoccluded). Keep floor `>= 35` so shadows never crush to pure black at night (`REF-06`). |
| **`B` (Blue)** | 8-bit Linear | **Detail / Clearcoat / Porosity Mask** | **Hero Paint:** Clearcoat intensity (`255` glossy panel, `0` matte decal/stripe).<br>**Metals:** Heat-tint / wear mask.<br>**Asphalt/Roads:** Puddle/porosity accumulation mask (`0` = elevated rough aggregate, `255` = recessed puddle basin). |
| **`A` (Alpha)** | 8-bit Linear | **Smoothness** | `0` = Rough (`Roughness 1.0`); `255` = Mirror (`Roughness 0.0`). *Note: Unity URP uses **Smoothness** (`1.0 - Roughness`). Invert Substance/Blender Roughness maps into Alpha before export.* |

---

## 3. Texel Density Targets

Maintain uniform texel density within each asset class so no adjacent panels exhibit blurry vs. razor-sharp mismatches in Garage or Chase cameras:

| Asset Category | Target Texel Density | Primary Atlas / Texture Size (PC) | Rationale |
| :--- | :---: | :---: | :--- |
| **Hero Bike Bodywork (Tank, Cowl, Tail)** | **`~1,024 px / m`** | `2048x2048` gameplay (`4096x4096` Garage hero livery option) | Crisp pinstripe decals & clearcoat edge sharpness at `0.5–1.5 m` Garage orbit (`REF-02`). |
| **Hero Bike Chassis, Engine, Wheels** | **`~512 px / m`** | `2048x2048` packed mechanical atlas | Sharp bolts, rotor perforations, and fork stanchion detail within 8 GB VRAM cap. |
| **Player Rider (Helmet & Suit)** | **`768 – 1,024 px / m`** | `2048x2048` suit/helmet, `1024x1024` gloves/boots/visor | Helmet sits `0.4–2.5 m` from Chase cam; leather seams & visor reflections stay crisp. |
| **AI Track Rival Bikes + Riders** | **`384 – 512 px / m`** | `1024x1024` – `2048x2048` packed atlas | Supports 7 simultaneous rivals without exceeding texture pool. |
| **AI Traffic Vehicles** | **`256 – 384 px / m`** | `1024x1024` shared body/trim atlas | Readable taillights & clean paint clearcoat (`0.65` smoothness) at highway pass speeds. |
| **Road & Track Modules** | **`256 – 512 px / m`** | `2048x2048` tileable asphalt + puddle mask | `8x` anisotropic filtering prevents grazing-angle blur ahead of front tyre (`REF-06`). |
| **City Buildings & Alpine Props** | **`~256 px / m`** | `1024x1024` – `2048x2048` shared trim sheets | Never author unique 4K textures per building (`art-bible.md` §8.3). |

---

## 4. PC vs. Mobile Texture Resolution, Compression & Mipmap Strategy

All textures **MUST** enable `mipmapEnabled = true` and `streamingMipmaps = true` (`QualitySettings.streamingMipmapsActive = true`, `streamingMipmapsMemoryBudget = 3072 MB` on PC inside the `6,144 MB` VRAM cap). **Never ship uncompressed `RGBA32` textures on world, vehicle, or character assets.**

### 4.1 Platform Compression & Resolution Matrix

| Texture Role | PC (`Standalone`) Max Size | PC Compression Format | Mobile (`Android` / `iOS`) Max Size | Mobile Compression Format | `sRGB` | Mipmap Streaming | Aniso Level |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :---: |
| **Hero Bike Paint / Decal Atlas** | `2048` *(Garage 4K livery: `4096`)* | **BC7** (`DXT5`/`BC7` HQ) | **`1024`** | **ASTC 6x6** | ON | ON (`Priority = 2`) | `4` |
| **Hero Bike Mechanical / Rider Suit Albedo** | `2048` | **BC7** | **`1024`** | **ASTC 6x6** | ON | ON (`Priority = 1`) | `4` |
| **Hero / Rider / Road Normal Maps** | `2048` (`1024` gloves/props) | **BC5** (`RG` 2-channel) | **`1024`** (`512` props) | **ASTC 5x5** *(or `6x6` Linear)* | OFF | ON | `4` (`8` Road) |
| **Hero / Rider / Road `MaskMap`** | `2048` (`1024` secondary) | **BC7** | **`1024`** (`512` secondary) | **ASTC 6x6** | OFF | ON | `4` (`8` Road) |
| **Single-Channel Masks (Roughness / Puddle / Heat)** | `1024 – 2048` | **BC4** (`R` 1-channel) | **`512 – 1024`** | **ASTC 8x8** *(or `R8`/ETC2)* | OFF | ON | `4` |
| **AI Traffic & Building Trim Albedo/Mask** | `1024 – 2048` | **BC7** | **`512 – 1024`** | **ASTC 8x8** *(distant)* / **6x6** | ON/OFF | ON (`Priority = 0`) | `4` |
| **VFX Flipbooks (Rain / Spray / Sparks)** | `256 – 512` | **BC7** | **`256`** | **ASTC 6x6** | ON | OFF *(always resident)* | `1` |
| **UI Icons / HUD Sprites (`ui_*`)** | `64 – 512` | **BC7** / Uncompressed UI Atlas | `64 – 512` | **ASTC 4x4** | ON | **OFF** *(never stream UI)* | `1` |

> **VRAM Sanity Check (PC):** One full Hero Bike 2K texture set (`Albedo BC7` ~5.3 MB + `Normal BC5` ~5.3 MB + `MaskMap BC7` ~5.3 MB with mip chain) consumes **`~16 MB` VRAM** (`~64 MB` if 4K Garage Paint is active, down-mipped automatically to 2K/1K by Mipmap Streaming during gameplay). Keeping Hero Bikes at `2K` in gameplay leaves massive headroom inside the `3,072 MB` texture pool.

---

## 5. `MaterialPropertyBlock` Emission, Chain Scroll & Wetness Response

### 5.1 Zero Material Instancing Rule

Runtime scripts **MUST NEVER** access `renderer.material` (which duplicates `.mat` instances in memory, leaks GPU allocations, and breaks SRP Batcher / GPU Resident Drawer). All per-instance visual state updates **MUST** use `renderer.SetPropertyBlock(MaterialPropertyBlock)` paired with `static readonly int` `Shader.PropertyToID` keys.

### 5.2 Standardized Shader Property IDs

| Shader Property ID | Type | Driven By | Behavior & Value Range |
| :--- | :---: | :--- | :--- |
| **`_BaseColor`** | `Color` | Garage Customizer / AI Traffic Pool | Per-instance paint tint on `mat_bike_paint_clearcoat` & AI traffic cars (`GPU Instanced`). |
| **`_EmissionColor`** | `Color` (HDR) | Vehicle Lighting Controller | **Taillight/Brake (`Taillight_Brake_Emissive`):** Running tail `HDR(0.9, 0.05, 0.04)` -> Active braking `HDR(4.5, 0.18, 0.12)`.<br>**Headlight DRL:** Always-on `HDR(2.4, 2.6, 2.8)`.<br>**Turn Indicators:** Pulsed at `1.5 Hz` `HDR(3.2, 1.4, 0.1)` (with audio relay click). |
| **`_EmissionIntensity`** | `float` | Vehicle Lighting Controller | Scalar multiplier (`0.0 – 5.0`) for smooth LED fade-on/off without reallocating `Color`. |
| **`_ChainScrollOffset`** | `Vector4` (`xy`) | Bike Visuals / Drivetrain Controller | `x += rearWheelOmega * sprocketRatio * dt` applied via `MaterialPropertyBlock` to `Chain_Mesh_Scroll` so the static chain strip scrolls seamlessly at `150+ km/h`. |
| **`_WorldWetness`** *(Global)* | `float` (`0.0 – 1.0`) | `WeatherManager` via `Shader.SetGlobalFloat` | Global climate scalar driving wet-road puddle reflections (`Smoothness 0.25 -> 0.95` in `MaskMap.B` basins, `REF-06`) AND universal vehicle rain sheen. |
| **`_LocalWetness`** *(Per-Instance)* | `float` (`0.0 – 1.0`) | Weather / Tunnel Transition Controller | Per-bike override multiplying `_WorldWetness` (e.g., stays temporarily wet after exiting a rain zone into a dry rock tunnel `REF-04`). Boosts `Smoothness` toward `0.94` on paint/carbon/tyres and darkens porous dielectrics (`albedo *= lerp(1.0, 0.72, wetness * (1.0 - metallic))`). |

### 5.3 Wetness Response Rules on Hero Bike Materials

1. **Clearcoat Paint (`mat_bike_paint_clearcoat`):** Does **not** darken significantly when wet; instead, `_LocalWetness` tightens micro-surface smoothness (`+0.06` up to `0.96`) and adds subtle normal-perturbed droplet micro-ripples in `SG_Moto_Clearcoat`.
2. **Tyre Rubber (`mat_bike_tyre_rubber`) & Rider Leather (`mat_rider_suit_leather`):** Darkens diffuse albedo by up to **`-25%`** and raises smoothness from `0.28 -> 0.74`, visually echoing wet rubber grip drop (`0.65x–0.78x` Pacejka friction in `MotorcyclePhysicsController`).
3. **Brake Rotor Steel (`mat_bike_brake_rotor_steel`):** High metallic (`0.92`) resists darkening; wetness slightly boosts specular contrast without altering metallic value.
