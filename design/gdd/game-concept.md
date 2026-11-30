# Game Concept: MOTO VERSE

*Created: 2026-11-12*
*Status: Draft - Pending User Review*

---

## Elevator Pitch

> *MOTO VERSE* is a 3D open-world motorcycle driving simulator built in Unity 6.3 LTS (URP) where you master authentic lean physics and electronic rider aids across a seamlessly connected Metropolitan City, alpine Mountain Highways, and a Sunset Racing Circuit—building, tuning, and customizing distinct Street, Supersport, and Adventure machines inside an interactive 3D Pit Garage under dynamic day-night and rain-slicked weather.

---

## Core Identity

| Aspect | Detail |
| :--- | :--- |
| **Genre** | Open-World Motorcycle Driving Simulator (Sim-Cade Accessibility / Authentic Vehicle Dynamics) |
| **Platform** | PC (Windows 11, Steam / Epic — Primary target: 1920×1080 @ 60 FPS) |
| **Target Audience** | Core & mid-core driving/racing fans and real-world motorcycle enthusiasts (18–45) seeking authentic two-wheel handling without rigid track-only confinement |
| **Player Count** | Single-player (offline-first; local ghost/time-trial benchmarks; multiplayer deferred out of v1 scope) |
| **Session Length** | 15–30 min quick city/track sprints; 45–120 min open-world expeditions, circuit series & garage builds |
| **Monetization** | Premium single-purchase title (no microtransactions, fuel timers, or pay-walled bike tiers) |
| **Estimated Scope** | Large (12–18 months, small studio / solo-plus-contract pipeline) |
| **Comparable Titles** | *RIDE 5* (bike detail & track authenticity; sales not researched), *Forza Horizon 5* (seamless multi-biome open world + garage expression; sales not researched), *Test Drive Unlimited* / *The Crew Motorfest* (street-to-highway cruising fantasy; sales not researched) |

---

## Core Fantasy

You are an apex-chasing rider with an open garage and an interconnected horizon—the person who threads a streetfighter through sunlit metropolitan traffic at noon (`REF-03`), leans an adventure tourer with twin aluminum panniers through a misty granite mountain tunnel at afternoon (`REF-04`), and drops a knee on a full-tuck supersport down a golden-hour pit straight at sunset (`REF-01`, `REF-05`), only to ride back into neon-reflected midnight rain where every puddle demands throttle respect (`REF-06`).

Unlike four-wheel open-world racers that treat motorcycles as stiff, physics-cheated afterthoughts, *MOTO VERSE* delivers the unmistakable physical dialogue of two wheels: countersteering weight shift, fork dive under braking, rider hang-off kinematics, and the sensory rush of wind, engine RPM, and tyre grip right on the edge.

---

## Unique Hook

> **"It's like *Forza Horizon* meets *RIDE*, AND ALSO every biome, bike archetype, dynamic rain-wetness state, and diegetic 3D Pit Garage is engineered around true two-wheel lean physics and electronic rider aids (`ABS`/`TCS`/`EBS`) you can feel—and toggle—on open highways and sanctioned circuits alike."**

Why this passes the hook test:
- **Gameplay-coupled, not cosmetic:** Rain (`REF-06`) isn't a filter—it scales peak tyre grip (`0.65×–0.78×`), lights up real-time puddle reflections, and forces earlier braking or higher `TCS`/`ABS` intervention.
- **Three distinct riding disciplines in one connected world:** Switching from an upright Adventure Touring bike (`REF-04`) to a Street Sportbike (`REF-02`, `REF-03`) or a Supersport Track machine (`REF-01`, `REF-05`) fundamentally changes wheelbase stability, suspension travel, tuck aerodynamics, and route suitability.
- **Mechanical honesty:** Exposed front-fork compression, floating brake rotor visuals (`REF-02`), and multi-axis rider hang-off IK (`REF-01`) visually communicate physics state without needing cluttering telemetry graphs.

---

## World Regions, Bike Archetypes, Weather & 3D Garage Grounding

Every foundational space, vehicle class, and environmental state in *MOTO VERSE* is directly anchored in the 6 audited visual references (`E:\MOTO-VERSE\docs\art\REFERENCE_IMAGE_ANALYSIS.md`):

### 1. Three Connected World Regions
| Region | Reference Grounding | Spatial & Architectural Identity | Gameplay Role |
| :--- | :--- | :--- | :--- |
| **Region A: Metropolitan City** | `REF-03`, `REF-06` | Wide 4–6 lane urban boulevards, glass-and-concrete storefronts, elevated pedestrian skybridges, `"RIDE EXPLORE RACE"` streetlight banners, animated `"MOTO VERSE"` billboards, high-rise skyline, and distant snow-capped mountain peaks linking visually to Region C. | Dense traffic weaving, checkpoint sprints (`City Ride`), urban photo ops, and night-rain technical grip challenges (`REF-06`). |
| **Region C: Mountain Highways** | `REF-04` | Winding two-lane cliffside asphalt with double-yellow centerlines, galvanized W-beam guardrails, Jersey barriers, yellow chevron curve signs, granite rock-cut arched tunnels with green lane arrows and warm amber interior lighting, multi-tier waterfalls, concrete arch bridges over turquoise rivers, alpine ridge villages, and snow-capped peaks. | Long-haul `Mountain Expedition` routes, blind-apex elevation mastery, tunnel light-exposure & acoustic transitions, and dual-sport touring. |
| **Region G: Sunset Racing Circuit** | `REF-01`, `REF-05` | International motorsport circuit featuring a two-story pit lane complex (`PIT LANE`, numbered garages `01`/`02`, race control tower, VIP glass terrace), covered grandstands, 5-light start/finish gantry, FIA red-and-white kerbs, tyre barriers, and low-flying broadcast helicopters. | Multi-lap sanctioned racing (`POS 4/8`, `LAP 1/3`), hot-lap time attack, full-lean knee-down mastery, and zero-traffic high-speed testing. |

### 2. Three Playable Motorcycle Archetypes
| Archetype | Reference Grounding | Mechanical & Visual Silhouette | Handling & Physics Profile |
| :--- | :--- | :--- | :--- |
| **Street Sportbike / Streetfighter** *(Hero Bike #1)* | `REF-02`, `REF-03` | Sculpted crimson/black clearcoat fairings, exposed frame/airbox shrouds, inverted gold/black front forks, dual-bar DRL `"R"` headlight assembly, floating perforated steel rotor, twin angular red LED taillights, single right-side canister exhaust. | Agile urban turn-in, balanced upright-sport ergonomics, responsive mid-range torque for city filtering and highway sprints. |
| **Supersport Track** *(Hero Bike #2)* | `REF-01`, `REF-05` | Full aerodynamic race fairings (`60` tail number / `R6`-style silhouette), clip-on bars, high-mount or stubby titanium exhaust, semi-gloss racing slicks, aggressive rider full-tuck & 45–50° corner hang-off IK (`REF-01`). | Highest cornering lean ceiling, stiff track-tuned suspension, explosive top-end RPM band, razor-sharp braking stability, unforgiving in wet city puddles without `TCS`/`ABS`. |
| **Adventure Touring** *(Hero Bike #3)* | `REF-04` | High ground clearance, crash bars, wire-spoked wheels, dual-sport treaded tyres, upright wide handlebars, rear luggage rack with toggleable twin brushed-aluminum side panniers (`MV-07 IND` plate), armored touring rider gear. | Plush long-travel suspension over bumps/curbs, superior wet/rough-shoulder compliance, large fuel tank range for extended `Mountain Expedition` loops. |

### 3. Dynamic Weather & Time-of-Day System
- **Midday Clear (`REF-03`):** High-clarity sun, crisp architectural shadows, clean atmospheric haze toward mountain peaks; baseline `1.0×` dry asphalt grip.
- **Golden Hour / Sunset (`REF-01`, `REF-05`):** Low-angle `10–15°` directional sun casting elongated bike/rider shadows, warm amber specular streaks on track asphalt, deep violet/orange sky gradients, subtle bloom.
- **Rainy Night (`REF-06`):** Dark sky and cast-iron streetlamps, global `WeatherManager` wetness parameter driving URP puddle masks (`0.6` damp aggregate to `0.95` mirror puddles), planar/SSR reflections of shopfronts and taillights, real-time volumetric headlight cones, diagonal VFX rain streaks, and **`0.65×–0.78×` wet-surface tyre grip scaling**.

### 4. Interactive 3D Pit Garage (`REF-02`, `REF-05`)
- **Diegetic Space:** Styled directly after the numbered `01`/`02` pit bays in `REF-05` (red tool cabinets, clean concrete floor, warm overhead work lighting, open pit-lane threshold).
- **Orbital Inspection & Modular Customization:** Smooth camera orbit zooming down to `REF-02`-level mechanical detail (clearcoat paint slots, matte carbon/plastic trim, brushed metal, brake calipers, headlight DRLs, exhaust swaps, and Adventure Touring pannier toggles) alongside tunable riding aids (`ABS`, `TCS`, `EBS`) and suspension/gear-ratio presets.

---

## Player Experience Analysis (MDA Framework)

### Target Aesthetics (What the Player FEELS)
| Aesthetic | Priority | How We Deliver It |
| :--- | :---: | :--- |
| **Sensation** (sensory pleasure) | **1** | Visceral lean camera banking, speed-linked FOV compression, layered RPM/exhaust/wind/rain audio, wet asphalt reflections (`REF-06`), and `REF-02` close-up metallic/clearcoat PBR fidelity. |
| **Challenge** (obstacle course, mastery) | **2** | Countersteering weight transfer, trail-braking into mountain hairpins (`REF-04`), wet-night traction limits (`REF-06`), and shaving milliseconds on the Sunset Circuit (`REF-05`) with aids dialed down. |
| **Discovery** (exploration, secrets) | **3** | Seamless highway links between glass city avenues (`REF-03`), rock tunnels and waterfall bridges (`REF-04`), and pit-lane circuits (`REF-05`), rewarded with expedition routes and scenic viewpoints. |
| **Expression** (self-expression, creativity) | **4** | Multi-slot clearcoat liveries, exhaust/pannier/wheel parts, rider gear matching (`REF-01` leathers vs. `REF-04` touring jacket), and personalized `ABS`/`TCS`/`EBS` tuning in the 3D Garage. |
| **Fantasy** (make-believe, identity) | **5** | Living the complete rider lifestyle—urban commuter, alpine explorer, and track-day specialist—in one unified world. |
| **Submission** (relaxation, flow cruising) | **6** | HUD-minimal free-roam cruising along mountain rivers and rainy neon streets with zero forced countdown timers. |
| **Narrative** (drama, story arc) | **7** | Environmental storytelling via signage (`MOTO VERSE`, `RIDE EXPLORE RACE`, pit bays `01/02`) and reputation progression from street rider to circuit contender; no heavy cutscene melodrama. |
| **Fellowship** (social connection) | **N/A (v1)** | Single-player offline-first v1 (asynchronous leaderboard/ghost targets only if scoped post-MVP; live multiplayer explicitly deferred). |

### Key Dynamics (Emergent Player Behaviors)
- **Line & Lean Experimentation:** Players naturally read road camber, wet puddle patches (`REF-06`), and FIA kerbs (`REF-05`) to carry momentum without triggering traction-control cuts.
- **Aid-Weaning Progression:** New players start with `ABS`, `TCS`, and `EBS` active (visible on the HUD tach in `REF-03`/`REF-05`), then gradually dial aids back for faster lap exits and expressive wheelies/stoppies.
- **Biome-Matched Machine Switching:** Players organically choose the Adventure Touring bike for misty mountain expeditions (`REF-04`), the Street Sportbike for agile city traffic weaving (`REF-03`), and the Supersport for sunset circuit battles (`REF-05`).
- **Tactile Garage Iteration:** Players return to the 3D Garage not just to buy higher numbers, but to inspect visual trim details (`REF-02`), toggle panniers/exhausts, and test suspension feel immediately on the adjacent pit lane or highway.

### Core Mechanics (Systems We Build)
1. **Two-Wheel Physics & Electronic Aids:** Countersteering lean solver, front/rear suspension compression, torque/RPM gearbox curve, tyre slip model scaled by surface wetness, and toggleable `ABS` / `TCS` / `EBS` interventions.
2. **Multi-Axis Rider IK & Procedural Animation:** Decoupled bike roll vs. rider hang-off (`RiderLeanController`), handlebar/footpeg IK, braking tuck, and low-speed foot-down grounding (`REF-01`, `REF-04`).
3. **Seamless Biome Streaming & Traffic AI:** Addressables-driven open-world road network connecting City, Mountain, and Circuit, populated by spline/IDM lane traffic within a strict `2.0 ms` AI frame budget.
4. **Dynamic Weather, Lighting & Road Wetness:** `WeatherManager` driving time-of-day presets (Midday, Sunset, Night), VFX rain, directional headlight cones, and shader puddle roughness/reflectivity.
5. **Modular 3D Garage, Progression & Event Framework:** Reusable checkpoint, expedition, and multi-lap race manager (`REF-03`, `REF-04`, `REF-05`) feeding credits/reputation into 3D bike/rider customization and JSON persistence.

---

## Player Motivation Profile

### Primary Psychological Needs Served (SDT / PENS)
| Need | How This Game Satisfies It | Strength |
| :--- | :--- | :---: |
| **Autonomy** (freedom, meaningful choice) | Open choice of region, time/weather mood, bike archetype, electronic aid level (`ABS`/`TCS`/`EBS`), and free-roam vs. structured events. | **Core** |
| **Competence** (mastery, skill growth) | Immediate tactile feedback from clean apexes, smooth gear shifts, wet-road braking control, and measurable lap-time/sector improvements. | **Core** |
| **Relatedness** (connection, belonging) | Shared motorsport culture grounded in pit crews (`REF-05`), pedestrian/traffic life (`REF-03`), and competitive AI grids; light touch in offline single-player v1. | **Minimal** |

### Player Type Appeal (Bartle / Quantic Foundry Profile)
- [x] **Explorers** *(Primary-Co)* — Drawn to riding seamlessly from urban boulevards through granite rock tunnels and across mountain arch bridges (`REF-03` -> `REF-04`), discovering scenic overlooks and testing bikes in varied weather.
- [x] **Achievers** *(Primary-Co)* — Driven by circuit podiums (`POS 1/8`), clean sector gold medals, expedition completions (`4.2 km` mountain runs), and collecting/upgrading all three bike archetypes.
- [x] **Creators / Expressionists** *(Secondary)* — Engaged by `REF-02`-grade material customization (clearcoat paint, carbon trim, exhausts, panniers, rider suits) inside the 3D Pit Garage.
- [x] **Competitors** *(Secondary)* — Satisfied by AI multi-class track battles (`REF-05`) and chasing tight split timers (`00:12.846`).
- [ ] **Socializers** *(Not targeted in v1)* — Offline single-player architecture defers live multiplayer convoys/lobbies.

### Flow State Design
- **Onboarding curve:** First 2 minutes drop the player straight onto a flowing sunlit boulevard or circuit warm-up with `ABS`/`TCS`/`EBS` enabled and crisp control hints (`REF-03` bottom-left prompt), teaching throttle, lean, and braking through feel rather than text walls.
- **Difficulty scaling:** Scales smoothly along three axes the player controls: traffic density & AI pace, weather/visibility (`Midday` -> `Sunset` -> `Rainy Night`), and electronic aid strictness (`Full Aids` -> `Sport` -> `Pro/Off`).
- **Feedback clarity:** Diegetic cues (fork dive, exhaust note, tyre chirp, taillight flare, `ABS`/`TCS`/`EBS` HUD pip flicker) immediately explain *why* grip broke or held.
- **Recovery from failure:** Crash/off-track recovery respawns the rider cleanly onto the nearest safe lane edge within `< 1.5s` with optional quick-restart on timed events—punishing the lap clock, never wasting player minutes.

---

## Core Loop

### Moment-to-Moment (30 seconds)
Read the road surface and corner horizon -> feather brakes to load the front fork (`REF-02`) -> initiate countersteer lean and rider hang-off (`REF-01`) -> balance throttle through the apex while monitoring `TCS` slip and oncoming traffic/kerbs -> shift cleanly up the gearbox out of the corner.

### Short-Term (5-15 minutes)
Select or ride to an event node: a `City Ride` checkpoint sprint through urban traffic (`REF-03`), a `Mountain Expedition` tunnel-and-gorge traverse (`REF-04`), or a 3-lap `Sunset Circuit` race (`REF-05`). Earn credits, unlock/test weather conditions, and shave personal-best split times.

### Session-Level (30-120 minutes)
1. **Free-Roam & Discovery:** Cruise out from a pit/city hub across biome highways as time-of-day shifts toward sunset or night rain.
2. **Compete / Complete:** Tackle 2–3 structured events across different regions or test a challenging `Rainy Night` run (`REF-06`).
3. **Garage Tuning & Customization:** Pull into the 3D Pit Garage (`01`/`02`), spend earned credits on suspension/tyre/exhaust upgrades or clearcoat liveries (`REF-02`), and take a short test blast before ending the session.

### Long-Term Progression
Progress from an entry Street Sportbike rider (`REF-03`) to owning, tuning, and mastering all three distinct disciplines—Street Sportbike, Adventure Touring (`REF-04`), and Supersport Track (`REF-01`, `REF-05`)—unlocking championship circuit tiers, extreme night-rain endurance challenges, and full mechanical/aesthetic garage builds.

### Retention Hooks
- **Curiosity:** Discovering how each highway corridor connects the City skyline to the alpine tunnels and the Motorsport Circuit, plus seeing every corner transform under Sunset and Rainy Night lighting.
- **Investment:** Personalized 3D bikes with distinct liveries, hardware trims (panniers, exhausts, rotors), and tuned riding-aid profiles saved to player progression.
- **Mastery:** Lowering `ABS`/`TCS`/`EBS` thresholds to extract faster corner exits and break personal lap records (`00:12.846`-style precision splits).
- **Social (Light v1):** Personal ghost replays and benchmark AI grid rivals (offline).

---

## Game Pillars

### Pillar 1: Tactile Two-Wheel Commitment
Every ride is governed by genuine two-wheel physics—weight transfer, countersteering lean inertia, suspension travel, and surface-dependent tyre grip—modulated transparently by toggleable electronic rider aids (`ABS`, `TCS`, `EBS`) rather than hidden arcade rail-cheating.

*Design test*: **If we are debating between instant car-like yaw steering vs. countersteering lean inertia with visible rider hang-off and toggleable `ABS`/`TCS`/`EBS` traction intervention, this pillar chooses authentic lean & grip physics backed by transparent electronic aids.**
*Department impact*: Design tunes torque/slip curves and aid thresholds; Art builds decoupled fork/wheel/caliper pivots (`REF-02`) and Rider IK hang-off (`REF-01`); Audio ties tyre scrub and wind pitch to lean angle; UI renders live `ABS`/`TCS`/`EBS` status pips (`REF-03`, `REF-05`).

### Pillar 2: Seamless Biome-to-Apex Continuity
The Metropolitan City (`REF-03`), Mountain Highways (`REF-04`), and Sunset Racing Circuit (`REF-05`) form one physically connected, road-linked world where players experience uninterrupted geographical flow rather than isolated menu arenas.

*Design test*: **If we are debating between standalone menu-launched levels vs. Addressables-streamed continuous roads linking city avenues to alpine tunnels and pit lanes (with optional unlocked fast-travel), this pillar chooses physically connected road continuity.**
*Department impact*: World/Level Design builds spline-linked transition highways and consistent horizon landmarks (snow peaks visible from City); Tech builds additive Addressables chunk streaming within `6 GB VRAM / 10 GB RAM` limits; AI scales traffic behavior cleanly between urban intersections, mountain two-lanes, and cleared race circuits.

### Pillar 3: Atmospheric Weather & Light as Gameplay
Time-of-day and weather—Midday Sun (`REF-03`), Golden-Hour Sunset (`REF-01`, `REF-05`), and Rainy Night (`REF-06`)—are active mechanical and visual systems that reshape braking distances, tyre traction, headlight visibility, and surface reflections simultaneously.

*Design test*: **If we are debating whether rain should be a visual particle overlay vs. dynamically lowering asphalt grip (`0.65×–0.78×`), driving wet puddle specular shaders, and requiring real-time headlight projection, this pillar chooses mechanically coupled weather and lighting.**
*Department impact*: Tech/Shaders build global `WeatherManager` wetness inputs for URP road/puddle shaders; Art tunes real-time SpotLight cones, emissive DRL/taillights, and tunnel exposure transitions (`REF-04`); Physics scales lateral/longitudinal tyre friction curves; Audio layers rain patter, wet tyre hiss, and tunnel reverb.

### Pillar 4: Tactile Craftsmanship in the 3D Garage
Motorcycles are celebrated as physical, engineered machines inside an interactive 3D Pit Garage (`REF-02`, `REF-05`) where every paint finish, mechanical component, and luggage/exhaust mod is inspected up close and directly reflects on-road behavior.

*Design test*: **If we are debating between a 2D spreadsheet upgrade menu vs. an orbital 3D Pit Bay where swapping clearcoat paints, exhaust canisters, panniers, or suspension presets visibly updates the bike geometry and physics profile, this pillar chooses diegetic 3D mechanical craftsmanship.**
*Department impact*: Art authors multi-slot PBR materials (Clearcoat Paint, Matte Carbon, Brushed Steel, Rubber, Emissive Glass) and modular part anchors (`REF-02`, `REF-04`); UI/UX uses minimal floating UI Toolkit overlays around the live 3D bay (`REF-05` `01/02` garages); Physics binds swapped parts/presets to mass, drag, and suspension/torque ScriptableObjects.

### Anti-Pillars (What This Game Is NOT)
- **NOT an Arcade Combat / Destruction Racer:** No nitrous flames, weapon gadgets, traffic-ramming takedowns, or bounce-off-walls pinball physics—impact momentum has real consequence because it protects **Pillar 1**.
- **NOT a Hostile Zero-Accessibility Hardcore Sim:** No mandatory 20-minute telemetry setup or punitive low-speed parking tip-overs before a player can enjoy a city cruise; `ABS`/`TCS`/`EBS` aids bridge skill levels cleanly without faking the underlying physics.
- **NOT a Bloated Procedural "Empty Miles" Map:** No stretched procedural filler highways; a tight, high-craft network of handcrafted landmarks (skybridge, rock tunnel, waterfall arch bridge, pit gantry) protects **Pillar 2** and frame budgets (`<= 2,000` draw calls).
- **NOT a Live-Service Grind or Paywall Economy:** No energy timers, loot boxes, or microtransaction bike packs; every machine and upgrade is earned through riding and racing.

---

## Visual Identity Anchor

*(Seeds the Phase 1 `art-bible.md` per CCGS `brainstorm` Phase 7 standards)*

- **Direction Name:** **Crisp Grounded Motorsport Realism (High-Contrast PBR)**
- **One-Line Visual Rule:** *Real-world automotive material honesty—clearcoat paint, brushed steel, micro-grained asphalt, and physically plausible light—framed by clean, high-readability sightlines at 200+ km/h.*
- **Supporting Visual Principles & Design Tests:**
  1. **Material Separation Under All Lighting:** Every bike must read clearly through distinct roughness/metallic contrast (gloss clearcoat bodywork `~0.85` vs. satin carbon `~0.45` vs. matte vulcanized rubber vs. brushed rotor steel per `REF-02`). *Design test*: If a bike looks like uniform plastic under sunset or night rain, reject the material pass and rebalance roughness/clearcoat masks.
  2. **Environmental Readability Over Clutter:** High-speed corners use real-world visual anchors—yellow chevron boards, white/yellow lane lines (`REF-03`, `REF-04`), FIA kerbs (`REF-05`), and emissive streetlamp/taillight pools (`REF-06`)—rather than floating neon arcade barriers. *Design test*: If a player misses an upcoming turn at 160 km/h with HUD minimap hidden, strengthen real-world signage, kerbs, or light cues before adding HUD arrows.
  3. **True 3D Depth & Biome Continuity:** Zero flat sprite backdrops or billboarded fake buildings in gameplay spaces; distant snow peaks (`REF-03`, `REF-04`) and volumetric sky/haze establish scale across biomes. *Design test*: Any visible roadside or skyline structure within gameplay range must hold up from orbital garage/photo-mode angles in full 3D geometry.
- **Colour Philosophy:** Neutral asphalt charcoals and cool architectural concrete/glass (`REF-03`) act as a calm stage so hero bike liveries (crimson metallic, racing white/blue/red), safety accents (double-yellow lines, FIA red/white kerbs, amber tunnel lights), and high-contrast sky states (midday azure, sunset gold/violet `REF-05`, rain-night sodium/LED reflections `REF-06`) pop cleanly.

---

## Inspiration and References

| Reference | What We Take From It | What We Do Differently | Why It Matters |
| :--- | :--- | :--- | :--- |
| **RIDE 5** *(Sales/players: not researched)* | Authentic motorcycle lean geometry, rider tuck/hang-off animation, close-up mechanical fork/brake fidelity (`REF-01`, `REF-02`). | Connect that mechanical fidelity to a seamless open-world city and mountain highway rather than confining it to menu-selected closed tracks. | Proves players deeply value accurate two-wheel handling and bike-part detail when paired with responsive visual feedback. |
| **Forza Horizon 5** *(Sales/players: not researched)* | Effortless biome transitions, joyful free-roam discovery, accessible sim-cade aid scaling, and expressive vehicle customization. | Center the entire physics, camera, road width, and weather design around *motorcycles* instead of treating bikes as an afterthought or absent class. | Validates the session loop of free-roam exploration -> structured event -> garage tinkering -> back on the road. |
| **Driveclub / Gran Turismo 7 (Wet Night & Lighting)** *(Sales/players: not researched)* | Dramatic sunset backlighting and rain-slicked night asphalt reflections (`REF-05`, `REF-06`) that turn weather into tension. | Make rain wetness directly scale two-wheel tyre slip and `TCS`/`ABS` engagement in an open urban-to-mountain world within Unity URP budgets. | Demonstrates how lighting and road-surface shaders create unforgettable sensory peaks without needing photoreal ray-tracing overhead. |

**Non-game inspirations:**
- **Isle of Man TT / MotoGP onboard & low-angle track photography:** Informs camera banking, apex rider posture (`REF-01`), speed-sense wind audio, and close-quarters street-surface feel.
- **Alpine pass motorcycle touring films & automotive studio lookbooks:** Informs the transition from towering granite tunnels and arch bridges (`REF-04`) to clinical pit-bay lighting (`REF-02`, `REF-05`).
- **Night-time Tokyo/European street photography in rain:** Informs puddle reflection contrast, sodium/LED colour temperature contrast, and glowing taillight blades (`REF-06`).

---

## Target Player Profile

| Attribute | Detail |
| :--- | :--- |
| **Age range** | 18–45 |
| **Gaming experience** | Mid-core to Hardcore (comfortable with manual/semi-auto shifting and braking points, appreciates optional `ABS`/`TCS` safety nets) |
| **Time availability** | 20–45 minute weeknight sprints/cruises; 1–2 hour weekend exploration, tuning, and circuit sessions |
| **Platform preference** | PC (Gamepad primary with analog triggers/sticks for progressive throttle/brake/lean; keyboard playable with smart lean-rate smoothing) |
| **Current games they play** | *RIDE 5*, *Forza Horizon 5*, *Assetto Corsa*, *MotoGP* series, *Euro Truck Simulator 2* (for scenic highway immersion) |
| **What they're looking for** | A true motorcycle-first open-world simulator where bikes lean, dive, and react authentically across city streets, mountain passes, and real race circuits |
| **What would turn them away** | Weightless "glued-to-the-ground" arcade bike physics, floaty/stiff rider animations, empty copy-paste roads, aggressive microtransactions, or sub-60 FPS stutter at speed |

---

## Technical Considerations

| Consideration | Assessment |
| :--- | :--- |
| **Recommended Engine** | **Unity 6.3 LTS (`6000.3.x`) — URP (Universal Render Pipeline)** *(per `project.yaml` and `PHASE_0_HARDWARE_AUDIT.md`)*. Selected over HDRP to sustain locked 1080p @ 60 FPS (`16.6 ms` frame budget) within 8 GB VRAM on target RTX 4060 Laptop hardware using RenderGraph, GPU Resident Drawer, and custom wet-road Shader Graph passes. *(Formalized via Phase 1 ADR-001.)* |
| **Key Technical Challenges** | 1. Stable high-speed two-wheel lean/countersteer physics at `FixedUpdate` rates without jitter or WheelCollider instability.<br>2. Seamless Addressables streaming across City, Mountain, and Circuit within `6,144 MB` VRAM / `10,240 MB` RAM budgets and `<= 2,000` draw calls.<br>3. Traffic AI lane/junction simulation capped strictly at `<= 2.0 ms` CPU budget (Burst/Jobs + spatial pooling).<br>4. Real-time wet-road specular/puddle reflections (`REF-06`) in URP without exceeding frame budget. |
| **Art Style** | 3D PBR Realism (Clearcoat automotive shaders, micro-grained asphalt, realistic humanoid rider proportions & gear). |
| **Art Pipeline Complexity** | **High (Custom 3D + Curated Modular Kits)** — High-detail hero motorcycles with separated mechanical pivots (`REF-02`), humanoid rider IK rig, modular spline road/tunnel/skybridge kits, terrain cliffs, and pit complex (`REF-05`). Requires strict LODs, mipmap streaming, and a verified asset license ledger. |
| **Audio Needs** | **Adaptive / Procedural-Layered** — Continuous RPM + load-linked engine/exhaust synthesis, gear-shift pops, tyre scrub/slip, wind rush scaled to speed/tuck, rain/wet-spray ambience, tunnel acoustic reverb (`REF-04`), and traffic Doppler. |
| **Networking** | **None in v1** (Offline single-player; JSON local saves per `data-files.md`). Architecture keeps simulation decoupled so ghosts/leaderboards could be added cleanly post-v1 without rewrite. |
| **Content Volume** | 3 interconnected regions (Metropolitan City, Mountain Highways, Sunset Racing Circuit), 3 distinct hero motorcycle archetypes + modular Garage part/livery variants, 3 weather/time-of-day states, and ~12–18 repeatable events (City Rides, Mountain Expeditions, Circuit Races/Time Attacks). |
| **Procedural Systems** | **Spline-based road/guardrail placement & traffic spawning only** (`com.unity.splines`); zero procedural terrain/city generation—all macro layout is handcrafted for sightlines and driving flow. |

---

## Risks and Open Questions

### Design Risks
- **Physics Accessibility Cliff:** True countersteering can feel unresponsive or twitchy on a gamepad/keyboard if tuned purely for simulation; conversely, over-smoothing breaks Pillar 1. *Mitigation:* Prototype lean-rate curves and `ABS`/`TCS`/`EBS` aid presets first in Phase 2 and playtest with both casual and sim riders.
- **Open-World Direction & Pace Drops:** Without clear visual landmarks and smooth route pacing between regions, long highway stretches could feel aimless. *Mitigation:* Anchor every stretch with `REF-03`/`REF-04`/`REF-05` sightlines (skybridge, waterfall bridge, rock tunnel, pit gantry) and quick-launch event triggers.

### Technical Risks
- **URP Wet-Road Reflections Performance (`REF-06`):** Planar reflections or heavy SSR at night with multiple dynamic headlights/streetlights can blow the `16.6 ms` frame budget on an 8 GB RTX 4060 Laptop. *Mitigation:* Benchmark planar reflection resolution scaling, probe blending, and light-culling limits early via ADR and `perf-profile`.
- **Two-Wheel Physics Solver Stability:** Standard Unity `WheelCollider` is notorious for two-wheel wobble and curb-clipping bugs at high speed (`> 200 km/h`). *Mitigation:* Evaluate custom Raycast/Spherecast suspension vs. customized WheelCollider in Phase 1 ADR + Phase 2 physics spike before locking systems.
- **Traffic AI Frame Budget (`2.0 ms`):** Dense city intersection AI (`REF-03`) can easily exceed 2 ms if implemented with naive MonoBehaviour `Update()` raycasts. *Mitigation:* Burst/Jobs-based IDM lane simulation + object-pooled LOD traffic vehicles.
- **Local Development Storage & Engine Gap:** Per Phase 0 audits, `C:` drive has only `10.29 GB` free and Unity 6.3 LTS + Blender are not yet installed. *Mitigation:* Install Unity 6.3 LTS and store caches/builds on `E:\` (`386+ GB` free) before Phase 2.

### Market Risks
- **Crowded Motorcycle & Open-World Niche:** Established franchises (*RIDE*, *MotoGP*, *Forza Horizon*, *The Crew*) set high visual and handling expectations *(market size & competitor sales figures: not researched)*. *Mitigation:* Differentiate sharply on the combined motorcycle-first open-world + authentic lean/weather-grip + 3D Garage trifecta rather than competing on 200-bike licensed volume.
- **Art Production Bottleneck:** High-detail 3D motorcycles and three distinct realistic environments carry high asset-creation cost for a small team *(benchmark production costs: not researched)*. *Mitigation:* Ship 3 deeply crafted hero archetypes with modular visual/performance swaps rather than dozens of shallow skins, and reuse modular architectural/road kits cleanly.

### Scope Risks
- **Three Biomes + Full Traffic + Garage Simultaneously:** Building City, Mountain, Circuit, Traffic, Weather, and 3D Garage all at once risks never reaching a fun core. *Mitigation:* Strict staged gates—prove bike feel on a greybox loop first (MVP), then build one vertical-slice corridor (`City -> Mountain Tunnel` or `Circuit`) before scaling all three regions.

### Open Questions
1. **Physics Architecture (`Raycast Suspension` vs. `WheelCollider`):** Which solver gives superior stability across high-speed leans (`45–50°`), FIA kerbs, and wheelies? *(Answer via Phase 2 throwaway physics prototype + Phase 1 ADR.)*
2. **URP Render Path (`Deferred+` vs. `Forward+`):** Which URP renderer handles Rainy Night multi-light intersections (`REF-06`) + clearcoat bike shaders best within `16.6 ms`? *(Answer via Phase 1 ADR-001 & shader benchmark.)*
3. **Licensed/Inspired Original Bike Branding:** Should all 3 hero bikes use original *MOTO VERSE* fictionalized marques (`MV-07 IND` per `REF-04`) inspired by `REF-01`–`REF-05` silhouettes to avoid third-party licensing costs/risks? *(Confirm with user during Concept / Art Bible sign-off.)*
4. **Input & Steering Mapping:** Should countersteer feel be transparent to stick input (player points desired lean/line, physics resolves countersteer torque automatically) with an optional "Direct Lean" pro toggle? *(Test in Phase 2 PlayMode prototype.)*

---

## MVP Definition

**Core hypothesis**: *Players find riding a physically authentic motorcycle—leaning through corners, shifting gears, managing braking dive, and adapting to wet-road grip—intrinsically rewarding for 20+ minute sessions even before full open-world story or economy layers exist.*

**Required for MVP**:
1. **Playable Hero Bike #1 (Street Sportbike)** with tuned countersteering lean physics, suspension travel, gearbox/RPM curve, and toggleable `ABS`/`TCS`/`EBS` aids.
2. **Rider Lean IK & Dynamic Chase/Helmet Camera** communicating speed, braking dive, and cornering commitment.
3. **Compact Test Loop (Circuit + Highway Connector Greybox)** featuring dry vs. wet asphalt grip toggle (`1.0×` vs. `0.7×`) and basic lap/checkpoint timing.
4. **Minimal UI Toolkit Telemetry HUD** (speed `km/h`, RPM tach, gear indicator, `ABS`/`TCS`/`EBS` status).
5. **Core Engine/Wind/Tyre Audio** tied to RPM, throttle load, and lean/slip state.

**Explicitly NOT in MVP** (defer to Vertical Slice / Alpha):
- Full Metropolitan City skyline, pedestrian crowds, and dense junction traffic AI
- Full Mountain Expedition terrain, waterfall VFX, and rock tunnel lighting zones
- Interactive 3D Pit Garage customization & currency/unlock economy
- Multiple bike archetypes (Supersport Track & Adventure Touring come after Street Sportbike physics lock)
- Full Rainy Night shader reflection & streetlamp intersection showcase

### Scope Tiers (if budget/time shrinks)

| Tier | Content | Features | Timeline |
| :--- | :--- | :--- | :--- |
| **MVP** | 1 greybox circuit + highway test loop; 1 Street Sportbike (`REF-02`/`REF-03` proxy) | Core two-wheel physics, Rider IK, chase/helmet cam, dry/wet grip toggle, minimal HUD, RPM audio | 4–6 weeks |
| **Vertical Slice** | Sunset Racing Circuit (`REF-05`) + Mountain Tunnel highway stretch (`REF-04`); 2 bikes (Street + Supersport) | Polished URP lighting (Sunset + Rainy Night prototype), basic traffic lane AI, 1st-pass 3D Garage bay, `ABS`/`TCS`/`EBS` tuning, checkpoint & 3-lap race modes | 12–16 weeks |
| **Alpha** | All 3 connected regions (City, Mountain, Circuit) rough-complete; all 3 archetypes (Street, Supersport, Adventure Touring) | Full Addressables streaming, junction traffic AI, `WeatherManager` transitions, full 3D Garage parts/paints, save system, full UI Toolkit HUD & menus | 7–10 months |
| **Full Vision** | Complete handcrafted landmarks across all 3 regions, all 3 archetypes with full part/livery variants, 12–18 events | Polished Rainy Night wet reflections (`REF-06`), full audio mixer & tunnel acoustics, complete progression/economy, 60 FPS RTX 4060 optimization pass, QA & Steam-ready build | 12–18 months |

---

## Next Steps

- [ ] **User Review:** Confirm creative direction, 4 Game Pillars, Anti-Pillars, and fictionalized original *MOTO VERSE* marques (`MV-07 IND`) vs. licensing preferences
- [ ] **Art Bible (`/art-bible`):** Expand the Visual Identity Anchor into the full 9-section `art-bible.md` grounded in `REF-01`–`REF-06`
- [ ] **Systems Decomposition (`/map-systems`):** Map all core systems (`systems-index.md`)—Motorcycle Physics, Rider IK, Weather/Wetness, World Streaming, Traffic AI, Camera, Garage/Economy, Missions, Audio, UI
- [ ] **Architecture & ADRs (`/create-architecture` + `/architecture-decision`):** Ratify URP vs. HDRP (ADR-001), Motorcycle Suspension Solver, Traffic AI Burst/Jobs, UI Toolkit MVVM, and Addressables Streaming
- [ ] **System GDDs (`/design-system`):** Author full 8-section GDDs (`Overview`, `Player Fantasy`, `Detailed Rules`, `Formulas`, `Edge Cases`, `Dependencies`, `Tuning Knobs`, `Acceptance Criteria`) per `rigor: full`
- [ ] **Unity 6.3 LTS Setup & Physics Prototype (`/setup-engine` -> `/prototype`):** Install Unity 6.3 LTS onto `E:\Unity\` and validate the MVP core motorcycle lean/grip loop before full world production
