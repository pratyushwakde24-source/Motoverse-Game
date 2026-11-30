# MOTO VERSE — Reference Image Analysis & 3D Reconstruction Plan

**Audit Date:** 2026-11-12
**Rule:** Reference images are design targets only — never use flat sprites, planes, or static backdrops in place of genuine 3D geometry, PBR materials, terrain, and lighting.

---

## 1. Accessible Reference Inventory

All 6 user-supplied concept/reference images were inspected directly from:
`C:\Users\PRASHANSHA\.gemini\antigravity\brain\bd6c3550-b428-4984-86d6-29103e74442e\.user_uploaded\`

| Ref ID | File Name | Subject | Category | Target Game Asset / Region |
| :--- | :--- | :--- | :--- | :--- |
| **REF-01** | `media_1794466112892_2fc8425f.jpg` | Suzuki Sportbike & Rider at Hard Lean (Golden Hour Track) | Motorcycle + Rider + Track | Track Lean Physics & Rider Hang-Off IK Benchmark |
| **REF-02** | `media_1794466124854_5965a005.jpg` | BMW S1000R Front Fairing, LED Headlight & Fork Close-Up | Hero Motorcycle Detail | Hero Streetfighter/Sportbike Front Assembly & PBR Shader Benchmark |
| **REF-03** | `media_1794466349851_6d9ef6f8.jpg` | "MOTO VERSE" Metropolitan City Boulevard Gameplay | City Biome + Sportbike + HUD | Region A (Modern Metropolitan City) + Default Sportbike + City HUD |
| **REF-04** | `media_1794466360705_9d7f1cfb.jpg` | "MV-07 IND" Mountain Tunnel & Gorge Highway Gameplay | Mountain Biome + ADV Bike + HUD | Region C (Mountain Highways) + Adventure/Touring Bike + Exploration HUD |
| **REF-05** | `media_1794466373563_edb00119.jpg` | "MOTO VERSE" Sunset Racing Circuit & Pit Lane Gameplay | Circuit Biome + Supersport + Race HUD | Region G (Racing Circuit) + Supersport Bike + Sunset Lighting + Race HUD |
| **REF-06** | `media_1794466387556_91f09cf0.jpg` | Rainy Nighttime City Street & Wet Reflections | Weather / Night + Sportbike | Night + Rain Weather System + Wet Asphalt Shader Benchmark |

---

## 2. Detailed Visual & 3D Reconstruction Analysis

### REF-01 — Track Sportbike & Rider Lean (`media_1794466112892_2fc8425f.jpg`)
- **Proportions & Silhouette:** Rear-three-quarter low-angle track shot showing aggressive ~45–50 degree motorcycle lean angle with rider hanging body weight inside the turn (inside knee extended, outside arm draped across tank, head looking through corner apex).
- **Colours & Materials:** White/silver/blue tail fairing, matte silver twin high-mount cylindrical exhaust canisters, anodized black swingarm/rear axle, textured semi-gloss racing slicks/tyres, red/black/white perforated leather racing suit with hard shoulder/elbow/knee sliders, gloss black full-face helmet.
- **Lighting & Atmosphere:** Low golden-hour sun (~10–15 degrees elevation) casting long, crisp rider/bike shadows across sun-warmed asphalt; subtle bloom/lens flare; stadium floodlight poles lining the circuit.
- **Required 3D Reconstruction:**
  - Multi-axis rider IK rig (`RiderLeanController` + `AnimationRigging` targets) separating bike roll angle from rider torso hang-off and knee-drop angle.
  - Real-time directional shadow cascade tuning for crisp bike-to-asphalt grounding at high speed.
  - Asphalt shader with tyre-rubber wear streaks, micro-grain normal map, and directional specular sheen.

### REF-02 — Front Assembly Mechanical Detail (`media_1794466124854_5965a005.jpg`)
- **Proportions & Surface Details:** Close-up mechanical study showing sculpted layered bodywork, exposed frame/airbox shrouds, inverted telescoping front forks with anodized gold/black stanchions, triple clamp hardware, front mudguard with mounting bolts, floating perforated steel brake disc with radial caliper, braided brake line, clear glass/polycarbonate headlight housing containing dual-bar DRL + "R" motif, stalk-mounted white LED turn indicator, and armored leather glove gripping brake lever.
- **Colours & Materials:** Crimson metallic clearcoat paint (`Smoothness ~0.85`, `Clearcoat`), satin charcoal polymer plastics (`Smoothness ~0.45`), brushed/machined steel brake rotor, matte vulcanized rubber tyre with directional tread grooves, glass emissive headlight lens.
- **Required 3D Reconstruction:**
  - Hierarchy with clean mechanical pivots: `SteeringPivot` -> `TripleClamp` -> `FrontForkUpper` -> `FrontForkLower` (slides along fork axis for suspension compression) -> `FrontWheelPivot` (spins on axle) + `BrakeCaliper` (stationary relative to fork lower, rotor spins with wheel).
  - Separate material slots for **Clearcoat Paint** (customizable in Garage), **Matte Carbon/Plastic**, **Brushed Metal**, **Rubber Tyre**, **Brake Disc Steel**, and **Headlight Glass + Emissive DRL**.

### REF-03 — Modern Metropolitan City Boulevard (`media_1794466349851_6d9ef6f8.jpg`)
- **Environment & Architecture:** Wide 4–6 lane urban avenue framed by modern glass-and-concrete mid-rise retail buildings (ground-floor storefronts, upper office/residential glazing), elevated glass-enclosed pedestrian skybridge spanning the road, high-rise downtown towers, and distant snow-capped mountain peaks establishing world continuity between City and Mountain biomes.
- **Road & Props:** Multi-lane asphalt with crisp white dashed lane dividers, yellow-and-black painted curbs, pedestrian crosswalks, decorative streetlights with red `"RIDE EXPLORE RACE"` vertical banners, large animated/lit `"MOTO VERSE"` building billboard, sidewalk bollards, benches, flower planters, leafy deciduous street trees, pedestrians on sidewalks.
- **Motorcycle & Traffic:** Red/black street-sport motorcycle with dual angular red LED brake/tail lights, single right-side metallic exhaust, rear brake disc, white `"MOTO VERSE"` plate; AI traffic cars (silver SUV, blue hatchback, yellow sports coupe).
- **Lighting & HUD Benchmark:** Bright midday sun with crisp sky/building reflections, clean atmospheric depth haze toward distant peaks. HUD: top-left circular minimap (`Distance 2.4 km`), top-right mission card (`City Ride — Reach the next checkpoint`), bottom-left control hints, bottom-right circular RPM/speedometer (`118 km/h`, Gear `4`, `ABS`, `TCS`).
- **Required 3D Reconstruction:** Spline-based modular city road kit with sidewalks/curbs, LOD-grouped glass facade modular buildings, skybridge prefab, streetlight+banner props, distant terrain mountain backdrop, and 3D traffic vehicle prefabs with wheel rotation and brake lights.

### REF-04 — Mountain Expedition Tunnel & Gorge (`media_1794466360705_9d7f1cfb.jpg`)
- **Environment & Terrain:** Steep alpine valley terrain with craggy granite cliff walls, cascading multi-tier waterfall with spray VFX, lush conifer/pine forest, small alpine village + radio tower on ridge, distant concrete arch bridge spanning a turquoise mountain river, snow-capped jagged peaks, and low valley mist/clouds.
- **Road & Engineering Structures:** Winding two-lane cliffside asphalt road with double-yellow center line and white edge lines, weathered galvanized steel W-beam guardrail with yellow reflectors, concrete Jersey barriers, yellow chevron curve warning signs, and a stone-masonry arched rock tunnel entrance featuring overhead green lane-open arrows and warm amber interior tunnel lighting.
- **Motorcycle & Rider:** White/blue/red Adventure/Touring motorcycle (high ground clearance, crash bars, wire-spoked wheels, dual-sport treaded tyres, rear luggage rack with twin brushed-aluminum side panniers, `"MV-07 IND"` plate); rider wearing dark/red armored touring jacket, backpack, and helmet in upright posture.
- **HUD Benchmark:** Top compass bar (`W NW N NE E`), top-left `"Mountain Expedition"` tracker (`4.2 km`), bottom-left terrain minimap, bottom-right speedo (`96 km/h`, Gear `4`, `ABS`, `TCS`) + fuel gauge.
- **Required 3D Reconstruction:** Unity Terrain with rocky cliff meshes/decals, waterfall particle/shader cascade, modular arched tunnel prefab with interior point/spot light baking + exposure transition zone, spline cliff guardrail placement, arch bridge landmark, and a second playable motorcycle archetype (Adventure Touring).

### REF-05 — Sunset Racing Circuit & Pit Lane (`media_1794466373563_edb00119.jpg`)
- **Environment & Architecture:** International motorsport pit straight at sunset: two-story pit building on left (`PIT LANE`, numbered garages `01`, `02` with visible red tool cabinets, mechanics, glass VIP terrace, race control tower, `"MOTO VERSE"` fascia), covered spectator grandstands on right, start/finish light gantry (`5` green/red signal lights), red-and-white painted FIA-style kerbs, stacked tyre barriers, and low-flying broadcast helicopter.
- **Motorcycle & Rider:** Red/white/black supersport (`R6`-style fairing, `60` tail number, stubby titanium exhaust, under-tail split LED brake lights) with tucked racer in full leather suit. Track shared with multi-class race cars (yellow, blue, orange supercars).
- **Lighting & HUD Benchmark:** Dramatic sunset backlighting (warm amber/gold specular reflections streaking down smooth track asphalt, deep violet/orange volumetric clouds). HUD: top-left track spline minimap + `LAP 1/3`, `POS 4/8`; top-right lap timer `00:12.846`; bottom-right tach (`158 km/h`, Gear `4`, `TCS ABS EBS`).
- **Required 3D Reconstruction:** Closed-loop circuit spline with FIA kerbs, pit garage modular prefabs (reusable or stylistically linked to the 3D Garage customization space), start/finish gantry with functional race countdown light array, and Sunset Lighting Preset (`LightingProfile` ScriptableObject).

### REF-06 — Rainy Nighttime City Street (`media_1794466387556_91f09cf0.jpg`)
- **Environment & Weather:** Rain-drenched urban intersection at night. Low-rise corner storefronts with lit interior windows and glowing signage, wrought-iron/cast-iron streetlamps casting pools of cool/warm light, distant lit skyscraper silhouettes in night mist, pedestrian crosswalk, AI SUV with glowing red taillights.
- **Materials & Lighting:** High-contrast dark night sky, **wet asphalt PBR shader** (puddle mask modulating smoothness up to `0.95` in puddles vs `0.6` on damp micro-aggregate, crisp planar/SSR reflections of streetlights, shop windows, and taillights), volumetric-feel headlight cone projecting onto road ahead of bike, glowing red twin-blade taillights and illuminated plate, diagonal raindrop particle streaks + puddle splash ripples.
- **Required 3D Reconstruction:** URP Wet-Road Shader Graph controlled globally by a `WeatherManager` wetness parameter (`0.0` dry -> `1.0` heavy rain), dynamic real-time SpotLight headlight + emissive taillight material switching, volumetric/additive light cone mesh or URP fog volume, VFX Graph rain streaks, and wet-surface tyre friction curve reduction (`0.65x–0.78x` peak lateral/longitudinal grip).

---

## 3. Reference-to-Asset Mapping Summary

| Game System / Asset | Primary References | Key Engineering & Art Requirements |
| :--- | :--- | :--- |
| **Hero Bike #1 (Street / Sport)** | REF-02, REF-03 | Clearcoat red/black bodywork, full fork/steering/wheel/rotor/caliper hierarchy, functional DRL headlight, brake lights, indicators, speedo-linked audio. |
| **Hero Bike #2 (Supersport Track)** | REF-01, REF-05 | Full race fairings, aggressive tuck geometry, twin or stubby exhaust, slick tyres, track physics preset. |
| **Hero Bike #3 (Adventure Touring)** | REF-04 | Wire-spoked wheels, dual-sport tyres, aluminum panniers (toggleable in Garage), upright bars, long-travel suspension preset. |
| **Rider Rig & IK** | REF-01, REF-03, REF-04, REF-05 | Humanoid rig with racing suit & adventure gear variants; Animation Rigging IK for handlebars, footpegs, tuck, and cornering hang-off. |
| **Region A: Metropolitan City** | REF-03, REF-06 | Modular avenues, glass storefronts, skybridge, streetlights, banners, traffic AI, day & rainy night lighting profiles. |
| **Region C: Mountain Highway** | REF-04 | Terrain cliffs, rock tunnel with green/amber lighting, steel guardrails, waterfall, arch bridge, distant snow peaks. |
| **Region G: Racing Circuit** | REF-05 | Closed track with kerbs, tyre walls, pit lane complex (`01`/`02` garages), grandstands, start gantry, sunset skybox/lighting. |
| **Weather & Time-of-Day** | REF-01, REF-03, REF-05, REF-06 | Daylight, Sunset, Night, Rain + global road wetness shader & physics tyre-grip scaling. |
| **HUD & Modes** | REF-03, REF-04, REF-05 | UI Toolkit circular tach/speedometer (`km/h`, Gear, `ABS/TCS/EBS`), minimap, compass ribbon, checkpoint/lap/mission card. |

