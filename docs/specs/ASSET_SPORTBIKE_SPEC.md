# Asset Specification: Hero Bike #1 — Street Sportbike (`bike_sport_01`)

> **Status:** Production Spec (Milestone A Exit Gate)
> **Owner:** 3D Asset Production Lead (`art-director`)
> **Engine / Pipeline:** Unity 6.3 LTS (`6000.3.x`), URP `17.3.0` (`RenderGraph` + `GPU Resident Drawer`)
> **Primary Visual References:** `REF-02` (Front Assembly & Fork Mechanical Detail), `REF-03` (Metropolitan City Street Sport Rear/Exhaust/Lights)
> **Governing Docs:** [art-bible.md](file:///design/art/art-bible.md), [ASSET_PRODUCTION_STRATEGY.md](file:///design/art/ASSET_PRODUCTION_STRATEGY.md), [REFERENCE_IMAGE_ANALYSIS.md](file:///docs/art/REFERENCE_IMAGE_ANALYSIS.md)
> **Code Contracts:** [MotorcyclePhysicsController.cs](file:///Assets/MotoVerse/Scripts/Physics/MotorcyclePhysicsController.cs), [BikeChassisConfigSO.asset](file:///Assets/MotoVerse/ScriptableObjects/Physics/BikeChassisConfigSO.asset), [SuspensionConfigSO.asset](file:///Assets/MotoVerse/ScriptableObjects/Physics/SuspensionConfigSO.asset), [RiderPostureConfigSO.asset](file:///Assets/MotoVerse/ScriptableObjects/RiderPostureConfigSO.asset)

---

## 1. Asset Overview & Identity

- **Asset ID / Prefix:** `bike_sport_01`
- **Archetype:** Street / Sport (`RiderArchetype.StreetNeutral`)
- **Unity Target Folder:** `Assets/Art/Bikes/Sport01/`
- **Source Master Location (Outside Unity):** `RawArt/Bikes/bike_sport_01.blend` (Blender 4.x LTS)
- **Visual Silhouette:** Compact, forward-pitched wedge mass; sculpted layered radiator shrouds; exposed trellis/perimeter frame accents; sharp front cowl with dual-bar LED DRL housing; inverted gold anodized fork stanchions; twin floating perforated front brake discs with radial calipers; single right-side swept titanium exhaust canister; crisp split rear LED taillight and `"MOTO VERSE"` license plate.

---

## 2. Geometry & LOD Budgets

Per `art-bible.md` Section 8.2, Hero Bike #1 obeys a hard **95,000 triangle ceiling** at LOD0 and a 4-tier `LODGroup`.

### 2.1 LOD Triangle Targets & `LODGroup` Screen-Relative Thresholds

| LOD Tier | Triangle Budget | Target Share of LOD0 | `LODGroup` Screen-Relative Height | Cross-Fade & Culling Rules |
| :--- | :---: | :---: | :---: | :--- |
| **LOD0 (Hero / Garage / Chase)** | **`65,000 – 95,000` tris** *(Hard Cap: `<= 95,000`)* | `100%` | `1.00 -> 0.45` (`>= 45%` screen height) | Full mechanical separation: floating rotor holes, fork caps, levers, dash bezel, tread profile, mirror stalks. |
| **LOD1 (Mid-Range / Rivals)** | **`<= 45,000` tris** | `~50%` | `0.45 -> 0.20` (`20% – 45%`) | Simplify fastener bevels, radiator fin depth, inner fairing ribs, tyre sidewall chamfers; keep all moving pivots intact. |
| **LOD2 (Traffic / Distant)** | **`<= 20,000` tris** | `~22%` | `0.20 -> 0.08` (`8% – 20%`) | Merge small static brackets/levers into chassis; simplify spoked wheel geometry; retain spinning wheels, rotors, and emissive lights. |
| **LOD3 (Far Silhouette)** | **`<= 8,000` tris** | `~9%` | `0.08 -> 0.015` (`1.5% – 8%`) | Simplified monolithic wheel discs + silhouette fairing + brake/headlight emissives. |
| **Culled** | `0` tris | `0%` | `< 0.015` (`< 1.5%`) | Culled by `LODGroup` (`LODFadeMode.CrossFade`, `animateCrossFading = true`). |

### 2.2 LOD0 Sub-Assembly Triangle Allocation (Target ~88,000 tris)

| Sub-Assembly | Target Tris (LOD0) | Notes |
| :--- | :---: | :--- |
| `Chassis_Main` (Frame, Engine Block, Radiator, Airbox, Subframe) | `18,000` | Bake deep radiator fins & engine case bolts into Normal + AO (`MaskMap.G`); model silhouette crankcases & frame spars. |
| Bodywork (`FuelTank`, `FrontFairing`, `SideFairings`, `TailSection`, `Windscreen`) | `16,000` | Smooth `Clearcoat` curvature loops (`2–3` bevel edges on creases) to prevent reflection faceting in 3D Garage (`REF-02`). |
| Front Steering & Suspension (`Steering_Pivot`, `TripleClamp`, `Bars`, `Levers`, `FrontFork_Upper`, `FrontFork_Lower`, `FrontFender`) | `13,000` | Separate `Lever_Clutch_L` and `Lever_Brake_R` pivot geometry for First-Person / Handlebar camera (`0.3–0.8 m`). |
| Front Wheel & Brakes (`FrontWheel_Spin`, `FrontBrake_Rotor_L/R`, `FrontBrake_Caliper_L/R`) | `16,500` | Dual `320 mm` floating discs + radial 4-piston calipers (`REF-02`). Keep caliper bodies stationary on `FrontFork_Lower`. |
| Rear Swingarm, Wheel, Brakes & Chain (`Swingarm_Pivot`, `RearWheel_Spin`, `RearBrake_Rotor`, `RearBrake_Caliper`, `RearSprocket`, `Chain_Mesh_Scroll`) | `16,500` | `Chain_Mesh_Scroll` is a single continuous tensioned strip (`~600` tris) using UV-scrolling rather than rigid chain-link geometry. |
| Lighting, Exhaust & Cockpit (`Headlight_Assembly`, `Taillight`, `TurnSignals`, `DashCluster_Screen`, `Exhaust_Assembly`, `FootPegs`) | `8,000` | Separate emissive sub-meshes/UV islands; crisp 3D TFT dash bezel. |
| **Total LOD0** | **`88,000` tris** | **7,000 tris safety margin** under `95,000` hard cap. |

---

## 3. Physical Dimensions & Physics Calibration

All dimensions are authored in **Meters (`1 Unity unit = 1.0 m`)** with **`+Z` Forward, `+Y` Up, `+X` Right**, calibrated directly to `BikeChassisConfigSO.asset`, `SuspensionConfigSO.asset`, and `RiderPostureConfigSO.asset` so `HeroBike_Root` rests cleanly on `Y = 0.00 m` at static sag.

| Parameter | Spec Value | Physics / Config Source | Mechanical Placement Notes |
| :--- | :---: | :--- | :--- |
| **Wheelbase** | **`1.440 m`** | `BikeChassisConfigSO.wheelbaseM = 1.44` | Front axle at `Z = +0.720 m`, Rear axle at `Z = -0.720 m` (static ride height). |
| **Front Steering Rake Angle** | **`24.0°`** | `BikeChassisConfigSO.frontRakeDeg = 24` | `Steering_Pivot` rotated **`-24.0°` around Local X** so Local `+Y` aligns up the fork axis and `-Y` points down-forward along fork travel. |
| **Front Tyre Outer Radius / Width** | **`0.300 m` R (`0.600 m` Ø)** | `BikeChassisConfigSO.frontTyreRadiusM = 0.30` | `120/70ZR17` sport profile (`~0.120 m` width, `0.432 m` / 17" rim outer lip). Static axle `Y = 0.300 m`. |
| **Rear Tyre Outer Radius / Width** | **`0.310 m` R (`0.620 m` Ø)** | `BikeChassisConfigSO.rearTyreRadiusM = 0.31` | `180/55ZR17` sport profile (`~0.185 m` width, `0.432 m` / 17" rim outer lip). Static axle `Y = 0.310 m`. |
| **Tyre Crown Probe Radius** | **`0.110 m`** | `BikeChassisConfigSO.tyreCrownRadiusM = 0.11` | Matches rounded sport tyre cross-section for smooth `50°` lean contact patch roll. |
| **Front Suspension Travel & Static Sag** | **`0.120 m` travel (`0.050 m` static sag)** | `SuspensionConfigSO.frontTravelM = 0.12`, `MotorcyclePhysicsController.staticFrontCompressionM = 0.050` | `FrontFork_Lower` translates strictly along **Local Y** (`+0.070 m` bump to `-0.050 m` droop relative to static ride height). |
| **Rear Suspension Travel & Static Sag** | **`0.120 m` travel (`0.029 m` static sag)** | `SuspensionConfigSO.rearTravelM = 0.12`, `MotorcyclePhysicsController.staticRearCompressionM = 0.029`, `rearStrutAngleDeg = 0` | `Swingarm_Pivot` placed at `(0, 0.360, -0.220)`; rear axle arcs/translates cleanly around static ride height `Y = 0.310 m`. |
| **Seat / Pelvis Anchor Height** | **`0.815 m` pad (`0.840 m` pelvis)** | `RiderPostureConfigSO.pelvisSeatLocalPos = (0, 0.84, -0.14)` | Rider saddle pad top sits at `Y = 0.815–0.835 m`; `Pelvis_Seat` sits at `(0, 0.840, -0.140)`. |
| **Center of Mass Reference** | **`Y = 0.580 m`, `Z = +0.030 m`** | `BikeChassisConfigSO.comHeightM = 0.58`, `rearAxleToComM = 0.75` | `0.75 m` forward of rear axle (`-0.72 + 0.75 = +0.03 m`). |
| **Ground Clearance (Belly Pan)** | **`0.145 m`** | Lean clearance check | Belly pan & lower fairing side edges must clear `50°` chassis roll without intersecting road plane `Y = 0`. |
| **Handlebar Grip Span** | **`±0.310 m` X (`0.620 m` wide)** | `GreyboxSetupBuilder.cs` (`±0.31, 0.03, -0.04` in `TripleClamp`) | Ergonomic neutral sport clip-on/bar rise (`~0.88–0.91 m` world Y). |
| **Footpeg Position** | **`(±0.240, 0.390, -0.240)`** | `GreyboxSetupBuilder.cs` (`Footpeg_L/R`) | Mid-set sport rearset height ensuring boot clearance at `45°–50°` lean. |

---

## 4. Exact FBX Node Hierarchy & Pivot Rules

### 4.1 Canonical FBX & Prefab Hierarchy

Every `.fbx` export for Hero Bike #1 **MUST** contain the exact node names and parent-child topology below. Scale on every transform must be `(1, 1, 1)` and root rotation `(0, 0, 0)`.

```text
HeroBike_Root                               [Origin at ground midpoint (0, 0, 0); +Z Forward, +Y Up]
├── Chassis_Main                            [Frame, tank, main/side/tail fairings, engine block, radiator, windscreen]
│   ├── DashCluster_Screen                  [3D TFT LCD screen mesh — UV0 mapped for diegetic telemetry]
│   ├── Taillight_Brake_Emissive            [Split rear LED brake blade — MaterialPropertyBlock controlled]
│   ├── TurnSignal_Rear_L                   [Rear left LED indicator]
│   ├── TurnSignal_Rear_R                   [Rear right LED indicator]
│   ├── Exhaust_Assembly                    [Header + mid-pipe + right-side swept titanium canister]
│   ├── Pelvis_Seat                         [Empty anchor at (0, 0.840, -0.140) — Rider IK pelvis base]
│   ├── FootPeg_L                           [Left footpeg geometry + IK target at (-0.240, 0.390, -0.240)]
│   ├── FootPeg_R                           [Right footpeg geometry + IK target at (+0.240, 0.390, -0.240)]
│   ├── LookAhead_Apex_Pivot                [Empty anchor at (0, 1.320, +12.0) — Rider head aim target]
│   └── Swingarm_Pivot                      [Pivot at frame swingarm bolt (0, 0.360, -0.220); Local X rotation]
│       ├── RearShock_Link                  [Monoshock spring/body visual]
│       ├── RearBrake_Caliper               [STATIONARY on Swingarm_Pivot — NEVER spins with wheel]
│       ├── Chain_Mesh_Scroll               [Tensioned drive chain strip — UV0.x scrolled by wheel omega]
│       └── RearWheel_Hub                   [Pivot at exact rear axle center (0, 0.310, -0.720)]
│           └── RearWheel_Spin              [Rear tyre + 17" rim + spokes; spins around Local X]
│               ├── RearBrake_Rotor         [Perforated rear disc — spins with RearWheel_Spin]
│               └── RearSprocket            [Rear sprocket teeth — spins with RearWheel_Spin]
└── Steering_Pivot                          [Pivot at steering head center (0, 0.885, +0.460); tilted -24° around X]
    ├── TripleClamp_Upper                   [Top yoke, steering stem nut, riser clamps]
    ├── Handlebars_Assembly                 [Bars, switch cubes, master cylinder, bar-end weights]
    │   ├── HandGrip_L                      [Left grip + Rider IK target at (-0.310, 0.030, -0.040)]
    │   ├── HandGrip_R                      [Right throttle grip + Rider IK target at (+0.310, 0.030, -0.040)]
    │   ├── Lever_Clutch_L                  [Pivot at left perch pin; rotates 0°–18° on clutch pull]
    │   └── Lever_Brake_R                   [Pivot at right perch pin; rotates 0°–18° on front brake]
    ├── Headlight_Assembly                  [Polycarbonate lens + dual-bar DRL + SpotLight anchor]
    │   ├── Headlight_DRL_Emissive          [Always-on daytime running light]
    │   ├── Headlight_Main_Emissive         [High/low projector beam emitter]
    │   ├── TurnSignal_Front_L              [Stalk-mounted front left LED indicator]
    │   └── TurnSignal_Front_R              [Stalk-mounted front right LED indicator]
    └── FrontFork_Upper                     [Anodized gold outer fork tubes fixed to Steering_Pivot]
        └── FrontFork_Lower                 [Inner chrome sliders + fork bottoms; SLIDES strictly along Local Y]
            ├── FrontFender                 [Front mudguard + bolts — translates with FrontFork_Lower]
            ├── FrontBrake_Caliper_L        [Left radial caliper — STATIONARY on FrontFork_Lower]
            ├── FrontBrake_Caliper_R        [Right radial caliper — STATIONARY on FrontFork_Lower]
            └── FrontWheel_Hub              [Pivot at exact front axle center along fork axis (Z=+0.720, Y=0.300)]
                └── FrontWheel_Spin         [Front tyre + 17" rim + spokes; spins around Local X]
                    ├── FrontBrake_Rotor_L  [Left floating perforated disc — spins with FrontWheel_Spin]
                    └── FrontBrake_Rotor_R  [Right floating perforated disc — spins with FrontWheel_Spin]
```

> **Note on Dual vs. Single Front Rotor / Caliper Naming:** If validating or authoring a single-disc variant, `FrontBrake_Rotor` and `FrontBrake_Caliper` are valid aliases for `FrontBrake_Rotor_L/R` and `FrontBrake_Caliper_L/R`, provided the **rotor is always a child of `FrontWheel_Spin`** and the **caliper is always a child of `FrontFork_Lower`**.

### 4.2 Controller & Rig Binding Map

| Node in `HeroBike_Root` | Bound Runtime Script & Field | Motion Axis & Range |
| :--- | :--- | :--- |
| `Steering_Pivot` | `MotorcyclePhysicsController.steeringTripleClampPivot` | Local `Y` rotation (`±28°` low speed, `±8°` high-speed countersteer) |
| `FrontFork_Lower` | `MotorcyclePhysicsController.frontForkLowerPivot` | Local `Y` translation (`-0.050 m` droop to `+0.070 m` bump around static sag) |
| `FrontWheel_Spin` | `MotorcyclePhysicsController.frontWheelVisual` | Local `X` continuous spin (`_frontSpinDeg`) |
| `RearWheel_Hub` / `RearWheel_Spin` | `MotorcyclePhysicsController.rearWheelVisual` *(Note: split hub translation / spin in Lead TD integration)* | Local `Y` sag/bump delta + Local `X` continuous spin (`_rearSpinDeg`) |
| `HandGrip_L` / `HandGrip_R` | `RiderIkController.handGripTargetL` / `handGripTargetR` | Locked in `Steering_Pivot` space |
| `FootPeg_L` / `FootPeg_R` | `RiderIkController.footPegTargetL` / `footPegTargetR` | Fixed on `Chassis_Main` (blends to ground raycast during `< 10 km/h` foot dab) |
| `Pelvis_Seat` | `RiderPostureConfigSO.pelvisSeatLocalPos` (`(0, 0.84, -0.14)`) | Base saddle origin for `Rider_Pelvis` hang-off & tuck offsets |
| `LookAhead_Apex_Pivot` | `RiderIkController.lookAheadApexPivot` | Moves dynamically `6–140 m` ahead along corner curvature |

---

## 5. UV0 / UV1 Rules & Material Slot Cap

### 5.1 UV Channel Standards

- **Maximum UV Channels:** **2** (`UV0`, `UV1`). No `UV2`/`UV3` channels permitted.
- **`UV0` (Primary PBR & Decal Atlas):**
  - Strictly non-overlapping in `[0.0, 1.0]` for all painted bodywork (`Clearcoat Paint`) and `Lights Emissive Glass` so custom Garage liveries and decals apply cleanly without mirroring artifacts.
  - Overlapping/mirrored `UV0` is permitted *only* on symmetric underside mechanical parts (`EngineBlock`, `InnerFender`, `Fasteners`) and **tileable surfaces** (`Chain_Mesh_Scroll`, `Tyre Rubber`).
  - **`Chain_Mesh_Scroll` Rule:** Unwrap as a clean rectangular strip aligned strictly along the **`U` axis** (`0.0 -> N.0` repeats) so a positive `_ChainScrollOffset.x` driven by rear wheel RPM animates chain links smoothly forward/backward along the swingarm run.
  - **UV Island Padding:** Minimum `8 px` padding at `2048x2048` (`16 px` at `4096x4096`) to eliminate mip-bleed seams at LOD1–LOD3.
  - **Texel Density:** `~1,024 px/m` on tank, front cowl, side fairings, tail; `~512 px/m` on frame, engine, swingarm, wheels.
- **`UV1` (Secondary Livery / Wear Overlay):**
  - Non-overlapping whole-bike bodywork unwrap (`0..1` range) reserved for Garage secondary stripe/number-plate decals or rain/dirt wear masking.
  - `ModelImporter.generateSecondaryUV` (`Generate Lightmap UVs`) **MUST be `OFF`** (hero bikes are dynamic objects).

### 5.2 Material Slots (`<= 7` Hard Cap)

Hero Bike #1 uses **at most 7 material slots** matching [MATERIAL_AND_TEXTURE_STRATEGY.md](file:///docs/specs/MATERIAL_AND_TEXTURE_STRATEGY.md):
1. `mat_bike_paint_clearcoat` — Tank, front fairing, side fairings, front fender, tail cowl
2. `mat_bike_carbon_matte` — Airbox shrouds, belly pan, inner mudguard, seat base, mirrors
3. `mat_bike_metal_brushed` — Exhaust canister/pipes, frame accents, swingarm, footpegs, triple clamps
4. `mat_bike_metal_anodized` — Inverted fork upper stanchions (`#D4A23A` Anodized Gold), radial brake calipers, levers
5. `mat_bike_brake_rotor_steel` — Front & rear perforated brake discs, rear sprocket
6. `mat_bike_tyre_rubber` — Front & rear tyres, handlebar grips, rider seat pad
7. `mat_bike_lights_emissive_glass` — Headlight lens/DRL, taillight blade, front/rear turn indicators, TFT dash glass

---

## 6. Zero OEM Trademarks & Branding Compliance

Per `ASSET_PRODUCTION_STRATEGY.md` Section 2.1, commercial release (`project.yaml: goal: sell`) requires **100% original IP clearance**:
- **Prohibited:** Any real-world OEM badges, trade-dress wordmarks, or supplier logos (`BMW`, `S1000R`, `Suzuki`, `GSX-R`, `Yamaha`, `R6`, `Honda`, `Ducati`, `Kawasaki`, `Brembo`, `Ohlins`, `Akrapovic`, `Pirelli`, `Michelin`, `Dunlop`, `Bosch`).
- **Required MOTO VERSE Replacements:**
  - Tank / Fairing Wordmark: **`MOTO VERSE`** or **`MV-RS 1000`**
  - Rear License Plate: **`MOTO VERSE`** / **`MV-07 IND`** (crisp crisp plate texture with `0.02 m` physical plate frame)
  - Caliper Embossing / Stencil: **`MV-SPEC`** (or clean blank machined caliper)
  - Tyre Sidewall Embossing (Normal Map): **`MV-SPORT ZR17`**
  - DRL Signature: Original symmetric dual-bar angular LED motif (remove any OEM `"R"` or asymmetric brand signature).

---

## 7. Pre-Submission Validation Checklist

- [ ] `design/art/ASSET_LICENSE_LEDGER.json` entry exists with `approval_status == "APPROVED"`.
- [ ] `LOD0 <= 95,000` tris; `LOD1 <= 45,000`; `LOD2 <= 20,000`; `LOD3 <= 8,000`.
- [ ] All transforms have `Scale = (1, 1, 1)`; `HeroBike_Root` at `(0,0,0)` ground contact midpoint, `+Z` forward, `+Y` up.
- [ ] Wheelbase `1.440 m`, rake `24.0°`, front tyre `0.300 m` radius, rear tyre `0.310 m` radius.
- [ ] All mandatory hierarchy nodes exist; `FrontBrake_Rotor*` is under `FrontWheel_Spin` and `FrontBrake_Caliper*` is under `FrontFork_Lower`.
- [ ] `<= 7` material slots assigned; `MaskMap` packed `R=Metallic, G=AO, B=Detail/Coat, A=Smoothness`.
- [ ] Zero OEM trademarks visible in geometry or textures.
- [ ] Passes `MotoVerse > Validation > Validate Asset Specs` (`MotoAssetImportValidator`).
