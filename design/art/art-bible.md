# Art Bible: MOTO VERSE

> **Status**: Draft (Ready for AD-ART-BIBLE Review)
> **Owned By**: art-director
> **Last Updated**: 2026-11-12
> **Art Director Sign-Off (AD-ART-BIBLE)**: [Not yet reviewed]

---

## 1. Visual Identity Statement

**One-Line Visual Rule:**
> *Grounded motorsport realism at 150 km/h: crisp, high-contrast hero motorcycles and riders cut cleanly through sunlit glass avenues, alpine stone, and rain-slicked asphalt without visual noise.*

### Supporting Visual Principles

1. **Tactile Mechanical Authenticity** *(Serves Pillar: Visceral Motorcycle Physics & Lean Dynamics)*
   - Every motorcycle reads as an engineered machine with physically separated moving assemblies (clearcoat bodywork, inverted gold/black forks, spinning perforated steel rotors, stationary radial calipers, vulcanized rubber tyres, and articulated rider IK).
   - **Design Test:** *When choosing between simplifying a bike part into a baked texture or keeping separate mechanical geometry, keep separate geometry for any element visible within 4 m of the chase or garage camera that rotates, compresses, or catches specular highlights (forks, rotors, calipers, levers, wheels).*

2. **Speed-First Environmental Readability** *(Serves Pillar: High-Speed Open-World & Circuit Flow)*
   - At highway and track speeds, road edges, lane markings, kerbs, tunnel portals, and traffic silhouettes must read 3–5 seconds ahead of the rider without cluttering the focal corridor.
   - **Design Test:** *When environment detail competes with upcoming road curvature, apex kerbs, or AI traffic brake lights, reduce prop frequency and surface contrast on the surrounding architecture rather than brightening the UI.*

3. **Atmosphere as Physical Telemetry** *(Serves Pillar: Living Weather, Day-Night & Multi-Biome Exploration)*
   - Lighting temperature, asphalt roughness/puddle speculars, and volumetric mist communicate surface grip, biome transitions, and speed directly through the 3D world.
   - **Design Test:** *When a weather or time-of-day shift is ambiguous, choose the lighting and surface roughness state that makes road grip (dry aggregate vs. mirror-wet puddle) immediately legible ahead of the front tyre.*

---

## 2. Mood & Atmosphere

Each primary game state is visually distinct in Kelvin temperature, contrast ratio, atmospheric haze, and specular response so the player reads the state at a glance.

| Game State | Primary Reference(s) | Emotional Target | Lighting Character (Time, Temp, Contrast) | Atmospheric Descriptors (3–5) | Energy Level | Primary Mood-Carrying Element |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **City Free-Ride (Midday)** | REF-03 | Confident urban freedom & kinetic momentum | Noon sun (~5800K neutral-cool key, 45–55° elevation); balanced medium-high contrast; cool sky fill (`#6BA8D9`); crisp shadow edges | Sunlit, crisp, expansive, kinetic, polished | **Measured-High** (cruising to weaving) | Glass skybridge & tower reflections framing distant snow-capped peaks |
| **Mountain Expedition (Day / Tunnel)** | REF-04 | Awe, exposure, and technical focus on cliffside bends | Crisp alpine daylight (~5200K key) with bright sky bounce; rapid exposure contrast into 3000K amber-lit stone tunnels with green overhead lane arrows | Alpine, rugged, misty, dramatic, exposed | **Focused & Contemplative** | Layered granite gorge mist, cascading waterfall spray, and warm-to-cool tunnel portal transitions |
| **Racing Circuit (Sunset / Golden Hour)** | REF-01, REF-05 | Competitive adrenaline & motorsport intensity | Low golden-hour sun (~3200K–3600K key at 10–15° elevation); deep violet-blue sky fill (`#3B2D54`); high directional contrast with long bike shadows | Blazing, electric, competitive, warm-gold, dramatic | **Frenetic** (apex-to-apex sprint) | Long amber specular streaks down track asphalt + red/white FIA kerbs & gantry lights |
| **Rainy Night City** | REF-06 | Moody nocturnal precision & heightened hazard tension | Cool dark sky (~6500K ambient fill, near-black sky zenith); high-contrast pools of 2800K warm storefront light & 5000K cool streetlamps | Slick, moody, luminous, reflective, tense | **Alert & Controlled** | Variable-smoothness wet asphalt shader reflecting streetlights, taillights, and the bike's volumetric headlight cone |
| **3D Garage / Customization Bay** | REF-02, REF-05 (Pit Bay) | Pride of ownership & surgical craftsmanship | Controlled studio overhead softboxes (~5000K neutral key) + subtle warm 3400K rim accents on anodized/clearcoat edges; medium-high studio contrast | Clean, surgical, metallic, tactile, showroom | **Calm & Deliberate** | Rotating hero bike under crisp linear area-light reflections revealing clearcoat depth and carbon weave |
| **Menus / Mode Select / Pause** | REF-03, REF-05 | Anticipation & instant clarity | Blurred/desaturated live 3D garage or biome backdrop (exposure `-0.8 EV`) behind crisp dark-slate UI cards | Sleek, technical, uncluttered, modern | **Poised** | Deep translucent UI panels anchored over softly defocused clearcoat metal |

---

## 3. Shape Language

Every geometric choice reinforces speed, mechanical credibility, and instant thumbnail readability.

### 3.1 Motorcycle & Rider Silhouette Philosophy
All hero archetypes must remain identifiable at **thumbnail scale (~64 px height)** and from the rear three-quarter chase camera:
- **Hero Bike #1 — Street / Sport (`REF-02`, `REF-03`):** Compact, forward-pitched wedge mass; exposed frame/radiator shrouds; sharp layered front cowl with dual-bar LED DRL; upright-sporty rider torso (`15–25°` forward lean).
- **Hero Bike #2 — Track Supersport (`REF-01`, `REF-05`):** Low-slung, continuous aerodynamic fairing shell; aggressive clip-on crouch; high-tail race cowl with number plate; stubby or high-mount canister exhaust; tucked or `45–50°` knee-down hang-off rider silhouette.
- **Hero Bike #3 — Adventure Touring (`REF-04`):** Tall upright stance, high beak/windscreen, broad handlebars with handguards, long-travel suspension gap above front mudguard, wire-spoked wheels, and boxy brushed-aluminum twin rear panniers.
- **Rider Archetype Cue:** Player wears high-contrast articulated riding gear (full-face glossy helmet + armored shoulder/elbow/knee silhouette) that breaks cleanly from the flatter box silhouettes of AI traffic cars.

### 3.2 Environment Geometry
- **Region A (Metropolitan City — `REF-03`, `REF-06`):** Dominant rectilinear grids (curtain-wall mid-rises, elevated glass skybridge, crisp orthogonal lane stripes and crosswalks). Rectilinear geometry acts as a predictable perspective grid that exaggerates forward velocity.
- **Region C (Mountain Highways — `REF-04`):** Dominant jagged angular rock faces and sweeping clothoid road arcs bounded by continuous galvanized W-beam guardrails and masonry tunnel arches. Communicates natural scale and winding corner sightlines.
- **Region G (Racing Circuit — `REF-05`):** Sweeping, smooth continuous ribbons flanked by low-profile stepped FIA kerbs, stacked cylindrical tyre barriers, and cantilevered pit/grandstand trusses. Draws the eye cleanly along the racing line.

### 3.3 UI Shape Grammar
- **Distinct Screen-Space HUD Language:** Precision motorsport instrument geometry—circular/arcing tachometer sweeps (`REF-03`, `REF-05`), crisp `45°` chamfered corner cards, hairline `1–2 px` dividers, and pill-shaped rider-assist badges (`ABS`, `TCS`, `EBS`).
- **Rule:** HUD elements use sharp, disciplined geometric framing so they never look organic or painterly, echoing real digital TFT motorcycle dashes while remaining sharper and faster to read than world geometry.

### 3.4 Hero vs. Supporting Shapes
- **Hero Shapes (Draw the Eye):** Player bike clearcoat tank/tail, rider helmet/shoulders, glowing red brake lights, active checkpoints/gantries, and oncoming headlights.
- **Supporting Shapes (Recede):** Mid-rise building facades, background alpine trees/cliffs, parked street furniture, and distant city skyline towers—grouped into lower-frequency silhouette masses with controlled midtone contrast.

---

## 4. Color System

### 4.1 Primary Palette (6 Core World & Brand Colors)

| Swatch Name | Hex | Role & Meaning in MOTO VERSE | Primary Ref Grounding |
| :--- | :--- | :--- | :--- |
| **Apex Crimson** | `#D61F2C` | Hero brand energy, primary clearcoat bodywork, active brake/taillight authority, and motorsport racing kerbs | REF-02, REF-03, REF-05 |
| **Carbon Asphalt** | `#1B1E23` | Road surfaces, vulcanized rubber tyres, matte polymer fairings, and chassis anchors — grounds high-chroma hero highlights | REF-01, REF-02, REF-06 |
| **Titanium Silver** | `#C8CFD8` | Precision engineering: machined brake rotors, twin exhaust canisters, aluminum panniers, and galvanized guardrails | REF-01, REF-02, REF-04 |
| **Anodized Gold** | `#D4A23A` | High-performance hardware (inverted fork stanchions), sunset road sheen, and chevron curve/caution warnings | REF-01, REF-02, REF-04, REF-05 |
| **Glacier Cyan** | `#3DA9DC` | Open sky & alpine water continuity, cool urban night illumination, active traction/assist status, and navigation pathing | REF-03, REF-04, REF-06 |
| **Signal Emerald** | `#1FC765` | Clear passage & progression: tunnel lane-open overhead arrows, start-gantry GO state, and checkpoint validation | REF-04, REF-05 |

### 4.2 Semantic Color Vocabulary

| Color | Meaning in MOTO VERSE | Rationale |
| :--- | :--- | :--- |
| **Crimson / Red** (`#D61F2C`, `#FF2E3B`) | Braking, engine RPM redline, race countdown STOP lights, oncoming/braking traffic, off-track penalty | Universal automotive brake-light & motorsport warning convention (`REF-03`, `REF-05`, `REF-06`). |
| **Amber / Gold** (`#F5A623`, `#D4A23A`) | Sharp-curve chevron warning signs, ABS/TCS active intervention blink, caution flags, low fuel warning | Matches real-world highway curve signage (`REF-04`) and dash warning indicators. |
| **Emerald Green** (`#1FC765`) | Open tunnel lanes, race start GO lights, checkpoint cleared, time-gain delta (`-0.340s`) | Matches tunnel lane control arrows (`REF-04`) and FIA start gantry signals (`REF-05`). |
| **Cyan / Ice Blue** (`#3DA9DC`) | Active navigation route line, drift/lean telemetry neutral-high state, enabled electronic aids (`ABS`/`TCS`) | Separates cleanly from warm asphalt/sunset tones and red brake cues. |
| **Crisp White** (`#F4F7FA`) | Primary speed/gear numerals, lane dividers, crosswalks, neutral mission text | Maximum luminance contrast over dark HUD backing and carbon asphalt. |

### 4.3 Per-Biome Color Temperature Rules
- **Region A (City Midday — `REF-03`):** Neutral-cool daylight (`5800K`), clean concrete greys (`#8C949E`), cool glass sky reflections (`#7EB3D9`), punctuated by red street banners and white lane stripes.
- **Region C (Mountain Highway — `REF-04`):** Cool alpine granite (`#5B636B`) and deep pine greens (`#243E2C`) against bright turquoise river accents (`#2B95A8`) and warm `3000K` sodium tunnel interiors (`#E89A3C`).
- **Region G (Racing Circuit Sunset — `REF-05`):** Warm amber/gold low-angle highlights (`#F4A259`) balanced by deep twilight violet shadows (`#3F2B56`) and crisp `#D61F2C` / `#F4F7FA` painted kerbs.
- **Night & Rain (`REF-06`):** Low-saturation cool blue-slate shadows (`#141B29`) broken by high-saturation practical lights (red taillights `#FF2A36`, warm shop windows `#FFB85C`, cool LED streetlamps `#B8DFFF`).

### 4.4 UI / HUD Palette & Divergence
The HUD intentionally diverges from world midtones using high-contrast dark telemetry surfaces so numbers remain legible over bright midday concrete (`REF-03`), blazing sunset glare (`REF-05`), and bright night reflections (`REF-06`):
- **HUD Backing:** Deep Telemetry Slate `#0D1117` at `78%` opacity with `1 px` `#2B3544` border.
- **Primary Telemetry Text:** `#F4F7FA` (100% crisp white) for `km/h`, Gear indicator, and Lap Timer.
- **Secondary Labels:** `#9BA6B5` for `ABS`, `TCS`, `EBS` inactive labels and distance units.
- **Tachometer Sweep:** `#F4F7FA` (0–75% RPM) -> `#F5A623` (75–88% shift warning) -> `#FF2E3B` (88–100% redline).

### 4.5 Colorblind Safety & Mandatory Backup Cues
No gameplay, navigation, or hazard cue may rely on color alone (protanopia, deuteranopia, and tritanopia compliance):

| Vulnerable Color Pair | Affected Contexts | Mandatory Non-Color Backup Cue |
| :--- | :--- | :--- |
| **Red / Green** | Race start gantry lights (`REF-05`), tunnel overhead lane arrows (`REF-04`), checkpoint pass/miss, split-time delta (`+` vs `-`), `ABS`/`TCS` active vs fault | **Start Gantry:** Vertical/row fill sequence + distinct **"GO"** / countdown numbers + distinct audio tone pitch. **Tunnel Arrows:** Green = downward-pointing chevron arrow `▼`; Red = `✕` cross glyph. **Time Delta:** Explicit `+` / `-` sign + upward/downward triangle icon. **Checkpoints:** Solid ring vs broken/crossed gate icon. |
| **Red / Brown** | Engine redline (`REF-05`), brake lights in dusty mountain bends (`REF-04`), off-road boundary markers | **Redline:** Pulsing segmented arc + vibrating shift-up icon (`▲`). **Braking Traffic:** Dual horizontal taillight glow + high-mount center 3rd brake bar + distance warning chevron. **Track Limits:** Physical stepped kerb geometry + white boundary line. |
| **Blue / Purple** | Minimap route line vs sunset/night sky shadows (`REF-05`, `REF-06`), rival vs player minimap icons | **Player Marker:** Larger directional arrowhead (`▲`) with white outline. **Rival/Traffic:** Smaller solid circles/squares. **Route Line:** Dashed-motion chevron ribbon with crisp dark halo outline (`#0D1117`). |
| **Green / Yellow** | Curve warning signs (`REF-04`), traction control intervention vs safe status, endurance/fuel warnings | **Curve Signs:** Distinct directional chevron arrows (`>>>`) + diamond frame. **Fuel/Warning:** Dedicated fuel-pump icon + pulsing border (`<= 2.5 Hz`) + text label (`LOW FUEL`). **TCS/ABS:** Pill badge flashes with solid inverted background when actively intervening. |

---

## 5. Character Design Direction

*(In MOTO VERSE, the "character" unit is the **Rider + Motorcycle** silhouette pair, plus non-player vehicles and sidewalk pedestrians.)*

### 5.1 Player Archetypes (Rider + Gear Pairing)
1. **Street / Sport Rider (`REF-03`):** Armored textile/leather sport jacket (charcoal/crimson panels), riding jeans/pants with knee armor, short gauntlet gloves, matte/gloss full-face street helmet. Posture: relaxed athletic forward lean (`~20°`), elbows slightly bent, feet mid-set.
2. **Track Supersport Racer (`REF-01`, `REF-05`):** One-piece perforated racing leather suit with aerodynamic speed hump, hard shoulder/elbow/knee sliders, tall racing boots, racing helmet with dark visor. Posture: deep chest-on-tank tuck at high speed; dynamic inside-knee-out hang-off up to `45–50°` bike lean (`AnimationRigging` multi-aim + two-bone IK).
3. **Adventure Touring Rider (`REF-04`):** Dual-sport peak-visor helmet, multi-panel armored touring jacket with high-vis trim accents, utility backpack, heavy-duty touring boots. Posture: upright, wide-arm command stance.

### 5.2 Distinguishing Entities at Speed
- **Player vs. AI Rivals:** Player bike carries crisp clearcoat specular separation and rider hang-off kinematics; AI track rivals (`REF-05`) use distinct high-contrast racing liveries (yellow, blue, orange) with floating/diegetic overhead position/distance tags only when toggled.
- **AI Traffic Cars (`REF-03`, `REF-06`):** Lower specular clearcoat (`Smoothness ~0.65` vs player `0.88`), muted consumer colors (silver SUV, blue hatch, dark sedan), simplified boxy silhouettes, and unmistakable dual red taillight bars at night.
- **Sidewalk Pedestrians (`REF-03`):** Strictly confined behind sidewalk curbs/bollards; muted everyday clothing palette (`30–50%` saturation) with simple walk loops so they never pull focal attention from the road.

### 5.3 Expression, Pose & Animation Philosophy
- **Grounded Biomechanics:** Visor stays down while riding (helmet head-aim tracks corner apex via `MultiAimConstraint` looking `1.5–2.5 s` ahead along turn curvature). Hands stay locked to handlebar grips (`TwoBoneIKConstraint`), feet stay planted on footpegs except during low-speed stationary foot-down dab (`< 6 km/h`).
- **Secondary Motion:** Subtle throttle twist, brake-lever finger pull (`REF-02`), and subtle wind buffeting on jacket/backpack above `120 km/h` (vertex/bone oscillation, no expensive cloth simulation).

### 5.4 LOD & Camera-Distance Detail Philosophy
- **First-Person / Handlebar Cam (`0.3–0.8 m`):** Full LOD0 cockpit—triple clamp bolts, stitched leather glove fingers, braided brake line, working digital dash cluster, anodized fork caps.
- **Chase Cam (`2.5–4.5 m`):** Full LOD0/LOD1 bike & rider—clearcoat tank reflections, spinning perforated rotors, stationary calipers, rear shock compression, taillight/indicator emissives.
- **Distant Rivals / Traffic (`> 40 m`):** LOD2/LOD3 strips bolts, levers, chain links, and rider finger geometry; preserves wheel rotation, brake light emissives, and crisp body silhouette.
- **Environment Contrast Rule:** Hero bike/rider must always retain `>= 25%` luminance or specular separation against road asphalt (`#1B1E23`) via rim lighting, clearcoat fresnel highlights, and crisp tail/plate contrast.

---

## 6. Environment Design Language

### 6.1 Architectural & Engineering Style by Biome
- **Region A — Modern Metropolitan City (`REF-03`, `REF-06`):** Contemporary Pacific-Rim/international financial district. Modular 4–6 lane asphalt boulevards, ground-floor retail glazing with lit interior parallax/emissive cards at night, upper curtain-wall office grids, glass-enclosed pedestrian skybridges spanning avenues, cast/modern streetlights with vertical `"RIDE EXPLORE RACE"` banners, and distant high-rise towers.
- **Region C — Mountain Highways (`REF-04`):** Rugged alpine civil engineering. Two-lane mountain pass cut into layered granite cliffs; galvanized W-beam steel guardrails with yellow reflector tabs; concrete Jersey barriers; stone-masonry arched rock tunnels with warm sodium lighting; distant concrete arch bridge spanning a turquoise gorge river; scattered timber-and-stone alpine village huts + ridge radio tower.
- **Region G — Motorsport Racing Circuit (`REF-05`):** FIA-grade international motorsport complex. Two-story pit lane building (`01`/`02` open garage bays with red tool cabinets, glass VIP terrace, race control tower), cantilevered covered grandstands, lattice start/finish light gantry, red-and-white painted apex kerbs, and stacked tyre barriers.

### 6.2 Texture Philosophy
- **Strict PBR Metallic/Smoothness Workflow (URP):** Stylized/flat hand-painted textures are **prohibited**. Realism across midday sun (`REF-03`), golden hour (`REF-05`), and rainy night (`REF-06`) depends on physically accurate **Albedo**, **Normal**, and **Mask Map (`Metallic / AO / Detail / Smoothness`)** behavior.
- **Wet Road & Surface Continuity:** Road asphalt shaders must support a global `_WorldWetness` (`0.0–1.0`) uniform driven by `WeatherManager`—interpolating dry aggregate (`Smoothness ~0.25–0.35`) to damp sheen (`0.65`) and pooled puddle zones (`0.95` mirror speculars) without swapping scene materials.

### 6.3 Prop Density Rules
- **High-Speed Corridors (Highways, Circuit Straight/Apexes):** **Sparse, rhythmic framing.** Place streetlights, curve chevrons, and tyre walls at predictable intervals (`25–40 m`). Never place small visual clutter within `2 m` of the road edge or inside corner apex sightlines.
- **Urban Sidewalks (`REF-03`, `REF-06`):** **Medium-Dense Layered Framing** behind the yellow/black curb—bollards, benches, planters, deciduous street trees, storefront awnings, and crosswalk markings.
- **3D Garage & Pit Bays (`REF-05`):** **Dense Storytelling Micro-Detail**—tool chests, tyre racks, paddock stands, overhead work lights, and diagnostic carts framing the static hero bike.

### 6.4 Environmental Storytelling Without Text
- Dark rubber braking & acceleration streaks leading into circuit hairpins (`REF-01`, `REF-05`).
- Scuff marks on concrete Jersey barriers and weathered patina on mountain guardrails (`REF-04`).
- Puddle accumulation specifically in wheel-rut depressions and gutter seams (`REF-06`).
- Distant snow-capped mountain peaks visible from the downtown boulevard (`REF-03`), establishing a single contiguous open world before the player ever leaves the city.

---

## 7. UI/HUD Visual Direction

### 7.1 Art View (Visual Design & Hierarchy)
- **HUD Architecture:** Hybrid **Screen-Space UI Toolkit (`UXML`/`USS`)** for chase/far cameras + **Diegetic 3D Cockpit Dash** on the bike's triple-clamp TFT screen for first-person/handlebar views (`REF-02`, `REF-03`, `REF-04`, `REF-05`).
- **Typography:**
  - **Primary Display & Numerals:** Geometric condensed motorsport sans-serif (e.g., *Rajdhani* / *Barlow Condensed* / *Chakra Petch* — open SIL OFL license) using **tabular monospace numerals** (`font-variant-numeric: tabular-nums`) so `158 km/h` and `00:12.846` never jitter horizontally.
  - **Weight & Size Hierarchy (at `1920x1080`):**
    - Speed Value (`118`, `158`): `48–56 px` Bold
    - Gear Indicator (`4`): `32–36 px` ExtraBold
    - Mission / Lap / Position Header (`LAP 1/3`, `POS 4/8`): `20–24 px` SemiBold
    - Assist Badges (`ABS`, `TCS`, `EBS`) & Minimap Distance (`2.4 km`): `16–18 px` Medium (**hard floor: 16 px**; no critical text below `16 px` at 1080p).
- **Iconography Style:** Crisp `2 px` geometric stroke icons with solid-fill active states for vehicle telemetry (`ABS`, `TCS`, `EBS`, Fuel, Headlight, Turn Signals) and high-contrast solid glyphs for minimap/compass markers.
- **Animation Feel:** Motorsport digital snap—`80–120 ms` cubic-out transitions for gear shifts and mission toast entries; smooth needle/arc interpolation driven by physics RPM; zero elastic/cartoony bounce.
- **Screen Real Estate Allocation (per `REF-03`, `REF-04`, `REF-05`):**
  - **Bottom-Right:** Circular/Arc Tachometer + Speedometer + Gear + `ABS/TCS/EBS` + Fuel bar (Primary Focal Anchor).
  - **Top-Left (or Bottom-Left in Mountain Mode):** Circular Minimap (`200x200 px`) + `LAP` / `POS` / `Distance`.
  - **Top-Center (Exploration) / Top-Right (Circuit/Mission):** Compass Ribbon (`W NW N NE E`) or Lap Timer / Mission Card.
  - **Bottom-Left:** Contextual Control Hints (auto-fades after 6 s of clean riding).

### 7.2 UX View (Usability, Readability & Accessibility Check)
- **Interaction Fit:**
  - *High-Speed Riding / Racing:* Zero clickable HUD chrome; glance-only peripheral layout keeping the center `60%` of the viewport (`1920x1080`) completely unobstructed so apexes and braking cars stay clear.
  - *3D Garage / Pause / Settings:* Supports both **mouse pointer** and **full keyboard / gamepad D-pad navigation** with unmistakable focus rings (`3 px` `#3DA9DC` + `#F4F7FA` outer halo).
- **Readability Check:** At `150+ km/h`, the player has `< 200 ms` to check speed, gear, and braking cues. Translucent dark backing (`#0D1117` @ `78%`) behind every HUD widget guarantees `>= 7:1` contrast even against bright midday sky (`REF-03`) or sunset glare (`REF-05`).
- **Accessibility Floor:**
  - Hard minimum `16 px` font size at 1080p (scaled proportionally on higher resolutions; optional `115% / 130%` HUD Scale setting).
  - Zero color-only communication (all colorblind backup cues from Section 4.5 enforced in UXML templates).
  - Warning flashes (`LOW FUEL`, `ABS` pulse) capped at `<= 2.5 Hz` with option to switch to steady glow (photosensitivity safety).
- **Feedback Clarity:** Shift redline, `ABS`/`TCS` intervention, checkpoint split (`-0.214s`), and gear changes produce synchronized visual + audio confirmation without blocking the riding line.

### 7.3 Art vs. UX Trade-Offs & Decisions

| Conflict Area | Art View Preference | UX View Requirement | Recorded Trade-Off & Decision |
| :--- | :--- | :--- | :--- |
| **Diegetic-Only vs. Screen-Space HUD** | Pure diegetic bike dashboard only (zero floating screen widgets) for maximum cinematic immersion (`REF-01`, `REF-02`). | In 3rd-person chase camera (`REF-03`, `REF-04`, `REF-05`), a tiny 3D dash on the handlebars is unreadable at 150 km/h. | **Decision:** Use **Screen-Space UI Toolkit HUD** in Chase/Far cameras (toggleable "Photo/Clean HUD" hotkey), and rely on the **3D Diegetic Bike Dash** when in First-Person Helmet/Handlebar camera. |
| **Transparent Glassmorphism vs. High-Contrast Backing** | Ultra-light transparent text floating directly over the road for minimal visual footprint. | Sunset road glare (`REF-05`) and night reflections (`REF-06`) destroy contrast of unbacked white text. | **Decision:** Use `#0D1117` @ `78%` dark slate radial/chamfered backing plates behind corner clusters, keeping the center `60%` viewport completely free of HUD panels. |

---

## 8. Asset Standards

### 8.1 Art View (Authoring, Naming, Formats & Export Philosophy)
- **Master & Export Formats:**
  - 3D Source Masters: `.blend` (Blender 4.x) or `.max` (3ds Max 2018) stored outside Unity `Assets/` in `RawArt/`.
  - Unity Import Mesh Format: **`.fbx` (Binary FBX 2020)** — embedded textures **disabled** (textures imported separately).
  - Textures: **`.png`** (8-bit/16-bit lossless for Albedo, Normal, Mask Maps) or **`.tga`**, and **`.exr`** (32-bit float for custom skyboxes/HDRIs).
  - Audio (coordinated reference): `.wav` 48 kHz 24-bit uncompressed masters.
- **Naming Convention** *(aligned with CCGS `[category]_[name]_[variant]_[size].[ext]` + MOTO VERSE mechanical clarity)*:
  - Meshes: `bike_sport_01_lod0.fbx`, `rider_track_suit_01.fbx`, `env_city_skybridge_01.fbx`, `road_hwy_2lane_straight_10m.fbx`, `veh_traffic_suv_01.fbx`.
  - Textures: `tex_bike_sport01_body_albedo_2k.png`, `tex_bike_sport01_body_normal_2k.png`, `tex_bike_sport01_body_mask_2k.png`, `tex_road_asphalt_wet_normal_2k.png`.
  - Materials: `mat_bike_sport01_clearcoat.mat`, `mat_road_asphalt_wet.mat`.
  - UI Sprites/Icons: `ui_hud_icon_abs_active_64.png`, `ui_hud_tach_ring_512.png`.
- **PBR Channel Packing (URP Lit / Clearcoat Shader Graph):**
  - `Albedo` (`sRGB`): RGB = Base Color (keep darks >= `#141414` and whites <= `#EBEBEB` for PBR energy conservation), A = Alpha/Opacity (only if transparent).
  - `Normal` (`Linear`, Texture Type = Normal Map): Tangent-space OpenGL (`+Y` up; convert DirectX `-Y` normals before import).
  - `MaskMap` (`Linear`, `sRGB = OFF`): **`R` = Metallic**, **`G` = Ambient Occlusion**, **`B` = Detail / Clearcoat Mask**, **`A` = Smoothness**.
- **Scale & Transform Philosophy:** `1 Unity unit = 1 meter`. All pivots applied (`Scale = 1,1,1`, `Rotation = 0,0,0`), `+Z` forward, `+Y` up. Wheels/rotors centered at exact rotational axle center.
- **LOD Tier Expectations:** Every gameplay mesh > 500 triangles ships with **LOD0 -> LOD1 (50%) -> LOD2 (25%) -> LOD3 (10% or Culled)** via Unity `LODGroup`.

### 8.2 Technical View (Unity 6.3 LTS URP Hard Budgets & Hardware Constraints)
Grounded directly in `E:\MOTO-VERSE\project.yaml` and `E:\MOTO-VERSE\docs\PHASE_0_HARDWARE_AUDIT.md`:
- **Pinned Engine & Pipeline:** **Unity 6.3 LTS (`6000.3.x`)**, **URP (Universal Render Pipeline)** using **RenderGraph** (`RecordRenderGraph` API — never legacy `CommandBuffer.Execute`) and **GPU Resident Drawer + SRP Batcher** enabled.
- **Target Hardware Baseline:** ASUS TUF F15 (`i7-12700H`, `15.64 GiB` RAM, **RTX 4060 Laptop GPU, `8,188 MiB` (~8 GB) VRAM**).
- **Hard Project Frame & Memory Budgets (`project.yaml`):**
  - **Target Resolution & FPS:** `1920x1080 @ 60 FPS` (**`16.6 ms`** total frame time budget).
  - **Draw Calls:** **`max_draw_calls: 2000`** per frame (aim `< 1,400` in standard city cruise to reserve headroom for rainy night lights/shadows).
  - **VRAM Budget:** **`vram_budget_mb: 6144`** (`6.0 GB` hard cap for textures + meshes + render targets + shaders, preserving ~2 GB inside 8,188 MiB for Windows DWM, Unity Editor/overhead, and driver buffers).
  - **System RAM Budget:** **`ram_budget_mb: 10240`** (`10.0 GB` hard cap via **Addressables** async chunk streaming; never `Resources.Load`).
  - **AI Simulation Budget:** **`ai_budget_ms: 2.0`** (Burst/Jobs traffic updates).

#### Per-Category Hard Asset Budgets

| Asset Category | LOD0 Triangles | LOD1 / LOD2 / LOD3 | Material Slots (Max) | Texture Tier & Compression | Special Unity 6.3 URP Rules |
| :--- | :---: | :---: | :---: | :--- | :--- |
| **Hero Motorcycle** (Player) | `65,000 – 95,000` tris | LOD1 `45k` / LOD2 `20k` / LOD3 `8k` | **6–7 slots** (`Clearcoat`, `MattePlastic`, `BrushedMetal`, `AnodizedMetal`, `Rubber`, `BrakeRotor`, `LightsGlass`) | **2K** (`2048x2048`) default; **4K** (`4096x4096`) allowed *only* for Hero Paint/Decal Atlas in Garage; **BC7** (Albedo/Mask), **BC5** (Normal) | Separate rigid sub-meshes for fork lower, steering, wheel/rotor spin, stationary caliper (`GPU Resident Drawer` friendly static flags off for animated parts). |
| **Player Rider** (Humanoid + IK) | `22,000 – 35,000` tris | LOD1 `18k` / LOD2 `9k` / LOD3 `4k` | **3–4 slots** (`SuitLeather`, `HelmetGloss`, `GlovesBoots`, `VisorGlass`) | **2K** (`2048x2048`) suit/helmet, **1K** gloves/visor; **BC7 / BC5** | `Animator.CullingMode = CullUpdateTransforms`; max 4-bone skin weights per vertex (`QualitySettings.skinWeights = FourBones`). |
| **AI Traffic Vehicle** | `12,000 – 20,000` tris | LOD1 `8k` / LOD2 `3.5k` / LOD3 `1k` | **2–3 slots** (`BodyPaint` w/ GPU Instancing per-instance color, `TrimTyres`, `LightsEmissive`) | **1K** (`1024x1024`) body/trim atlas; **BC7 / BC5** | Pooled via `ObjectPool`; GPU Instanced body shader with `_BaseColor` property block; no real-time SpotLights on distant AI cars (> 40 m). |
| **AI Track Rival Bike + Rider** | `35,000 – 45,000` tris | LOD1 `20k` / LOD2 `9k` / LOD3 `4k` | **4 slots** | **1K–2K** (`1024`–`2048`) packed atlas | Simplified suspension hierarchy vs Hero bike; shared rider rig skeleton. |
| **Road & Track Modules** (10–25 m spline/modular) | `1,500 – 4,500` tris | LOD1 `1k` / LOD2 `400` / Cull > 600 m | **2 slots** (`WetAsphalt_SG`, `KerbCurb_Marking`) | **2K** (`2048x2048`) tileable asphalt + puddle mask (`BC7/BC5`) | Single shared `WetAsphalt` Shader Graph instance driven by global `_WorldWetness`; mipmap streaming enabled; anisotropic filtering `8x`. |
| **City Buildings / Landmarks** | `4,000 – 15,000` tris | LOD1 `50%` / LOD2 `20%` / LOD3 `5%` box | **2–4 slots** (Trim Sheet + Interior Parallax/Emissive Window Atlas) | **1K–2K** shared architectural trim sheets (**never unique 4K per building**) | Static Occluder/Occludee + **Baked Occlusion Culling**; shared trim sheets keep SRP Batcher batches low. |
| **Terrain / Trees / Props** | Trees `2k–5k`, Props `200–1.5k` | Aggressive LOD2/Billboard imposter > 120 m | **1–2 slots** | **512–1K** (`BC7/BC1` cut-out) | Instanced foliage/barriers via `Graphics.RenderMeshInstanced` or Terrain Detail/Tree GPU instancing. |
| **Sidewalk Pedestrians** | `5,000 – 8,000` tris | LOD1 `3k` / LOD2 `1k` / Cull > 60 m | **1–2 slots** | **512–1K** packed atlas | Vertex/baked VAT or simple Mecanim idle/walk; culled completely off-screen. |
| **VFX (Rain, Spray, Exhaust, Sparks)** | Mesh quads/ribbons only | Distance fade > 50 m | **1 additive/alpha slot per system** | **256–512** flipbooks/sprites (`BC7`) | **VFX Graph** (GPU simulation); max `<= 2,500` active rain streak particles around camera box; strict overdraw discipline (`<= 3x` overlapping transparent layers). |

#### Global Texture & Importer Rules
- **Mipmap Streaming:** **MANDATORY ON** (`QualitySettings.streamingMipmapsActive = true`, `streamingMipmapsMemoryBudget = 3072` MB texture pool inside the `6,144 MB` total VRAM cap).
- **Compression:** Use **BC7** for high-quality Albedo/Mask maps (never uncompressed RGBA32 on world assets), **BC5** for Normal maps, and **BC4** for single-channel roughness/puddle masks.
- **Shader Discipline (`shader-code.md`):** Max 2 UV channels on world assets (`UV0` tiling, `UV1` lightmap/damage); strict `#pragma multi_compile` keyword hygiene (no unused shader variants bloating RAM/build times).

### 8.3 Art vs. Technical Budget Conflicts & Recorded Trade-Offs

| Conflict | Ideal Art Standard | Constrained Technical Standard (RTX 4060 8 GB VRAM) | Trade-Off & Chosen Production Rule |
| :--- | :--- | :--- | :--- |
| **1. Hero & World Texture Resolution vs. 6,144 MB VRAM Cap** | 4K (`4096x4096`) textures across hero bikes, city facades, and asphalt for close-up photo realism (`REF-02`, `REF-06`). | Unchecked 4K PBR sets (Albedo + Normal + Mask = ~64 MB compressed per set) would exhaust the `3,072 MB` texture streaming pool across an open city + traffic + mountain biome. | **Chosen Rule:** Cap world buildings, traffic, and props at **1K–2K shared trim sheets**; cap hero bike at **2K gameplay**, reserving **4K exclusively** for the player's **Hero Paint/Livery Atlas in the 3D Garage** (down-mipped via Mipmap Streaming when at speed). |
| **2. Wet Asphalt Planar Reflections (`REF-06`) vs. `16.6 ms` Frame Time & `2000` Draw Calls** | Full-resolution real-time Planar Reflection camera rendering the entire rainy city + traffic + particles in wet puddles. | A full-res planar reflection doubles scene draw calls (`> 2,500` draws) and shadow cost, risking `< 60 FPS` on an RTX 4060 Laptop during rain + night lights. | **Chosen Rule:** Implement a **half-resolution (`0.5x`) RenderGraph Planar Reflection pass** (layer-culled to sky, streetlights, buildings, and vehicle silhouettes—excluding small props/foliage) blended with **Screen-Space Reflections (SSR) / Reflection Probes** and normal-perturbed puddle masks. |
| **3. Volumetric Headlight & Night Lighting (`REF-06`) vs. URP Additional Lights Cost** | Dozens of real-time shadow-casting Point/SpotLights for every streetlamp and AI car headlight. | Shadow-casting additional lights rapidly blow the `16.6 ms` GPU budget and URP shadow atlas resolution. | **Chosen Rule:** Only the **player's headlight (`1` SpotLight)** casts real-time shadows at night; streetlamps (`REF-06`) and AI traffic headlights/taillights use **non-shadowed additional lights (Deferred+ / Forward+)** paired with **additive emissive light-cone meshes** and baked/probe bounce. |
| **4. Hero Bike Mechanical Sub-Parts vs. Draw Call Budget** | Separate material + mesh object for every bolt, clamp, cable, and panel (`25+` material slots). | `25+` material slots per bike multiplies draw calls across player + 7 track rivals. | **Chosen Rule:** Enforce **6–7 material slots max per hero bike**; bake static bolts/fasteners into trim normal/mask maps while keeping *physically moving/rotating* parts (forks, wheels, rotors, calipers, levers, steering) as separate transform nodes sharing those 6–7 materials. |

---

## 9. Reference Direction

External references are additive—each contributes one specific visual or technical technique and carries an explicit "what to avoid" rule so MOTO VERSE maintains its own identity.

1. **Ride 5 / Milestone Motorsport Series**
   - **What to Take:** Rider cornering kinematics (counter-steering bar input, progressive knee-out hang-off angle decoupled from chassis lean) and physically separated motorcycle sub-assemblies (brake rotor vs. caliper, chain tension, fork compression).
   - **What to Avoid:** Sterile, closed-track-only presentation without open-world civilian traffic, mountain tunnels, or rainy city intersection atmosphere.

2. **Driveclub (Rain & Dynamic Weather Lighting)**
   - **What to Take:** Variable road-wetness material response—specifically how asphalt micro-aggregate transitions from matte dry to glossy damp to mirror-smooth pooled puddles (`REF-06`), plus diagonal rain streaks catching headlight beams.
   - **What to Avoid:** Overly heavy chromatic aberration and dark desaturated midday color grading; MOTO VERSE's midday city (`REF-03`) and mountain gorge (`REF-04`) stay crisp, bright, and high-visibility.

3. **Forza Horizon 5 (Multi-Biome Horizon Continuity & Golden Hour)**
   - **What to Take:** Distant landmark anchoring (distant snow peaks visible from urban boulevards as in `REF-03`), clean road-to-terrain blending, and low-angle golden-hour specular sheen streaking along asphalt (`REF-01`, `REF-05`).
   - **What to Avoid:** Arcadey festival confetti, neon pink/cyan UI overload, and hyper-saturated toy-car proportions; MOTO VERSE retains grounded motorsport discipline.

4. **Gran Turismo 7 (Garage Showroom & Instrument Telemetry)**
   - **What to Take:** Clearcoat multi-layer metallic car/bike paint shaders (`REF-02`), surgical 3D Garage lighting contrast, and ultra-clean tabular-numeral digital tachometer/telemetry typography (`REF-03`, `REF-05`).
   - **What to Avoid:** Slow, menu-heavy modal navigation walls; MOTO VERSE's garage transitions quickly back onto the open road or track.

5. **Internal Concept Benchmarks (`REF-01` – `REF-06`)**
   - **What to Take:** Exact biome-by-biome lighting recipes, HUD placement anchors, and motorcycle archetype silhouettes documented in `E:\MOTO-VERSE\docs\art\REFERENCE_IMAGE_ANALYSIS.md`.
   - **What to Avoid:** Treating concept screenshots as 2D backdrops, baked billboards, or flat skyboxes; every road, skybridge, waterfall, tunnel, pit bay, and reflection must be genuine 3D geometry and real-time/baked PBR lighting in Unity 6.3 LTS URP.
