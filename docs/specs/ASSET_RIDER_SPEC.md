# Asset Specification: Player Rider Character (`rider_sport_01`)

> **Status:** Production Spec (Milestone A Exit Gate)
> **Owner:** 3D Asset Production Lead (`art-director`)
> **Engine / Pipeline:** Unity 6.3 LTS (`6000.3.x`), URP `17.3.0`, `com.unity.animation.rigging` `1.4.1`
> **Primary Visual References:** `REF-01` (50° Track Knee-Drop Hang-Off), `REF-02` (Gloved Hand on Brake Lever), `REF-03` (Street Sport Posture), `REF-05` (Full Aero Tuck)
> **Governing Docs:** [art-bible.md](file:///design/art/art-bible.md), [rider-ik-animation-gdd.md](file:///design/gdd/rider-ik-animation-gdd.md), [ASSET_PRODUCTION_STRATEGY.md](file:///design/art/ASSET_PRODUCTION_STRATEGY.md)
> **Code Contracts:** [RiderIkController.cs](file:///Assets/MotoVerse/Scripts/RiderIK/RiderIkController.cs), [RiderIkMath.cs](file:///Assets/MotoVerse/Scripts/RiderIK/RiderIkMath.cs), [RiderPostureConfigSO.asset](file:///Assets/MotoVerse/ScriptableObjects/RiderPostureConfigSO.asset)

---

## 1. Asset Overview & Archetype Compatibility

- **Asset ID / Prefix:** `rider_sport_01` (Street/Sport armored gear base; shares canonical Humanoid skeleton with `rider_track_suit_01` and `rider_adv_01`)
- **Unity Target Folder:** `Assets/Art/Characters/Rider01/`
- **Source Master Location (Outside Unity):** `RawArt/Characters/rider_sport_01.blend`
- **Target Anthropometry:** Athletic adult rider (`1.78 m` standing height barefoot; `1.81 m` in riding boots; `0.54 m` upper+lower arm reach `[0.28 m + 0.26 m]` and `0.82 m` thigh+shin reach `[0.42 m + 0.40 m]` matching `RiderIkController.SolveTwoBoneProxy` proportions).
- **Single-Skeleton Rule:** One shared Unity Humanoid Avatar skeleton supports all three bike archetypes (`SportTuck`, `StreetNeutral`, `AdventureUpright`) driven at runtime by `Animator` + `RigBuilder`.

---

## 2. Geometry & LOD Budgets

Per `art-bible.md` Section 8.2, the Player Rider obeys a hard **35,000 triangle ceiling** at LOD0 and a 4-tier `LODGroup`.

| LOD Tier | Triangle Budget | Target Share of LOD0 | `LODGroup` Screen-Relative Height | Detail & Culling Rules |
| :--- | :---: | :---: | :---: | :--- |
| **LOD0 (Garage / Chase / Cockpits)** | **`22,000 – 35,000` tris** *(Hard Cap: `<= 35,000`)* | `100%` | `1.00 -> 0.45` (`>= 45%`) | Articulated 5-finger gloved hands (for `Lever_Brake_R` / `Lever_Clutch_L` pull), sculpted shoulder/elbow/knee sliders, helmet vents, visor hinge, boot buckles. |
| **LOD1 (Mid-Range / Rivals)** | **`<= 18,000` tris** | `~52%` | `0.45 -> 0.20` (`20% – 45%`) | Merge individual finger phalanges beyond index/middle into mitten-split palm; simplify collar/zipper trim and boot sole lugs. |
| **LOD2 (Distant Rivals)** | **`<= 9,000` tris** | `~26%` | `0.20 -> 0.08` (`8% – 20%`) | Mitten hands, simplified cylindrical limb silhouettes, keep helmet visor + jacket color blocking crisp. |
| **LOD3 (Far Silhouette)** | **`<= 4,000` tris** | `~12%` | `0.08 -> 0.015` (`1.5% – 8%`) | Low-poly rider silhouette shell bound to core spine/limb bones (`RigBuilder` disabled > 30 m on AI rivals). |
| **Culled** | `0` tris | `0%` | `< 0.015` (`< 1.5%`) | Culled by `LODGroup` (`LODFadeMode.CrossFade`). |

### 2.1 First-Person / Helmet Visor Camera Separation

- The helmet mesh (`Mesh_Helmet_Shell`) and visor (`Mesh_Helmet_Visor`) **MUST** be separated into a distinct child `SkinnedMeshRenderer` (or dedicated sub-object under `Head`) rather than merged into the jacket `SkinnedMeshRenderer`.
- **Reason:** When the player switches to `Helmet Visor` first-person camera anchored at `HeadVisorMount`, the camera hides `Mesh_Helmet_Shell` (via culling mask / `ShadowCastingMode.ShadowsOnly`) to prevent near-plane interior clipping while keeping the rider's shoulders, arms, gloves, and bike cockpit (`REF-02`) 100% visible!

---

## 3. Unity Humanoid Avatar Bone Hierarchy & Bind Pose

### 3.1 Mandatory Bone Hierarchy

Export with **Blender `Add Leaf Bones = OFF`**, root at `(0, 0, 0)`, scale `(1, 1, 1)`, `+Z` forward, `+Y` up.

```text
Rider_Root                                  [Root empty at (0, 0, 0) — Animator + RigBuilder host]
├── Mesh_Rider_Body                         [SkinnedMeshRenderer: Suit, Gloves, Boots — 4 bones max/vertex]
├── Mesh_Helmet_Shell                       [SkinnedMeshRenderer/Mesh bound to Head — culled in HelmetVisor cam]
├── Mesh_Helmet_Visor                       [Visor glass — child of Head or skinned to Head]
└── Hips                                    [Humanoid Pelvis — root bone, Y ~ 0.94 m in standing bind pose]
    ├── Spine                               [Lumbar spine]
    │   └── Chest                           [Lower/mid thoracic]
    │       └── UpperChest                  [Upper thoracic / collar — critical for 54° aero tuck]
    │           ├── Neck                    [Mid-cervical pivot]
    │           │   └── Head                [Skull/helmet pivot]
    │           │       └── HeadVisorMount  [MANDATORY empty transform at eye/visor bridge: (0, +0.06, +0.14) local to Head]
    │           ├── LeftShoulder            [Clavicle L]
    │           │   └── LeftUpperArm        [Humeral head L]
    │           │       └── LeftLowerArm    [Elbow hinge L — slight 7° pre-bend in bind pose]
    │           │           └── LeftHand    [Wrist L + LeftIndex/Middle/Ring/Little/Thumb Proximal/Intermediate/Distal]
    │           └── RightShoulder           [Clavicle R]
    │               └── RightUpperArm       [Humeral head R]
    │                   └── RightLowerArm   [Elbow hinge R — slight 7° pre-bend in bind pose]
    │                       └── RightHand   [Wrist R + RightIndex/Middle/Ring/Little/Thumb Proximal/Intermediate/Distal]
    ├── LeftUpperLeg                        [Hip socket L]
    │   └── LeftLowerLeg                    [Knee hinge L — slight 5° pre-bend in bind pose]
    │       └── LeftFoot                    [Ankle L]
    │           └── LeftToes                [Ball of foot L — gearshift tap & footpeg contact]
    └── RightUpperLeg                       [Hip socket R]
        └── RightLowerLeg                   [Knee hinge R — slight 5° pre-bend in bind pose]
            └── RightFoot                   [Ankle R]
                └── RightToes               [Ball of foot R — rear brake pedal & footpeg contact]
```

### 3.2 `HeadVisorMount` Specification

- **Exact Node Name:** `HeadVisorMount` (child of `Head` bone; legacy greybox `Rider_Head_VisorMount` in `GreyboxSetupBuilder.cs` maps to `RiderIkController.headVisorMount`).
- **Local Offset from `Head`:** `(0.000, +0.060, +0.140)` meters (centered horizontally between eyes, just behind the inner curvature of the polycarbonate visor).
- **Orientation:** Local `+Z` points straight out the visor forward gaze vector, `+Y` up.

### 3.3 A-Pose / T-Pose Bind Rules

- **Required Bind Pose:** **Athletic Relaxed A-Pose** (preferred over rigid 90° T-pose for armored shoulder/collar deformation, while fully compatible with Unity Humanoid Avatar auto-mapping):
  1. **Arms:** Abducted **`35°–40°` downward** from horizontal (`~50°–55°` from torso sides), palms facing inward/slightly forward, thumbs pointing `+Z` forward.
  2. **Pre-Bent IK Hints (CRITICAL):** Elbows pre-bent **`7°–10°` forward/inward** and knees pre-bent **`5°–8°` forward** in the bind pose. *Never bind limbs at 0° mathematical straightness*, which causes `TwoBoneIKConstraint` pole-vector flipping during chicane transitions.
  3. **Feet & Legs:** Feet flat on `Y = 0.00 m`, hip-width apart (`X = ±0.105 m`), toes pointing strictly `+Z` forward.
  4. **Joint Roll Alignment:** Local `+X` on `UpperArm`/`LowerArm` and `UpperLeg`/`LowerLeg` aligned consistently so Hinge/IK bend axes never twist (`+X` pitch flexion on knees/elbows).
  5. **Unity Humanoid Avatar Mapping:** Every bone above must map cleanly (100% green) in Unity's `Avatar` configuration with `Translation DoF = OFF` (except `Hips` driven via `RiderIkController` root/pelvis rig target).
  6. **Skin Weight Limit:** **`QualitySettings.skinWeights = FourBones`** (`<= 4` bone weights per vertex, normalized to `1.0`).

---

## 4. Joint Weight-Painting Tolerances (50° Hang-Off & Full Aero Tuck)

The rider experiences extreme simultaneous joint flexion in `RiderIkMath`:
- **Deep Knee-Drop Hang-Off (`REF-01`, `45°–50°` bike lean):** `maxHipOffsetM = 0.15–0.22 m`, `maxCounterRollDeg = 12°–18°`, `maxKneeFlareM = 0.24–0.38 m`, `maxKneeDropM = 0.10 m`.
- **Full Aero Tuck (`REF-05`, `> 180 km/h`):** `tuckTorsoPitchDeg = 38°–54°`, `elbowTuckInwardM = 0.09 m`, `pelvisTuckLocalOffset = (0, -0.05, -0.08)`, `maxNeckPitchDeg = 25°`.

### 4.1 Critical Deformation & Weight-Painting Rules

| Joint / Region | Extreme Deformation Target | Edge Loop & Weight-Painting Tolerance | Rejection Failure Mode |
| :--- | :--- | :--- | :--- |
| **Hip / Groin / Glutes (`Hips` ↔ `UpperLeg`)** | `110°` hip flexion + `45°` lateral knee-out abduction (`50°` hang-off) | Minimum **4 concentric fan edge loops** around the hip socket. Smooth blend over `4–5 cm` band (`60% Hips / 40% UpperLeg` at crease); zero un-normalized vertices. | Crushed crotch volume, leather suit tearing, or hip mesh intersecting fuel tank (`±0.17 m` width). |
| **Knee & Hard Knee Slider (`UpperLeg` ↔ `LowerLeg`)** | `125°` knee bend (rearset pegs + knee drop) | **3 diamond/radial loops** at knee center (`patella`). **Rigid Armor Rule:** Hard plastic `knee_slider` puck must be weighted **`>= 95%` to `LowerLeg`** (`5%` feather at backing pad only) so the puck glides cleanly without stretching like clay. | Rubber-stretching knee pucks or collapsed back-of-knee crease. |
| **Lumbar & Thoracic Spine (`Hips` -> `Spine` -> `Chest` -> `UpperChest`)** | `54°` total forward aero tuck pitch + `18°` counter-roll | Distribute forward pitch evenly (`~18°` per segment across `Spine`, `Chest`, `UpperChest`). Keep `2–3` transverse edge loops per spine bone; rigid-weight the aerodynamic back speed hump **`>= 85%` to `UpperChest`**. | Accordion fold on stomach leather or speed hump detaching from shoulders. |
| **Shoulders & Clavicles (`UpperChest` -> `Shoulder` -> `UpperArm`)** | Wide ADV reach (`8°` pitch) vs narrow tucked clip-ons (`elbowTuckInwardM = 0.09 m`) | Split `30% Shoulder (Clavicle) / 70% UpperArm` across deltoid cap; keep hard shoulder armor plates **`>= 90%` weighted to `UpperArm`** outer deltoid so armor floats over the joint crease cleanly. | Armpit pinching or shoulder pads collapsing into chest during aero tuck. |
| **Neck & Helmet Clearance (`UpperChest` -> `Neck` -> `Head`)** | `54°` torso tuck + `-25°` neck pitch up (looking through windscreen) + `±55°` apex yaw | Weight helmet shell **`100%` rigid to `Head`** (zero neck deformation on rigid helmet shell!). Model fabric neck gaiter/collar under `Neck` (`50% UpperChest / 50% Neck`). | Helmet chin bar clipping fuel tank cap or helmet shell warping during head turns. |
| **Gloves & Fingers (`Hand` -> `Index/Middle`)** | `0°` to `-28°` throttle wrist twist + `0°–18°` lever pull (`REF-02`) | Model fingers in a natural half-curled `~25°` neutral grip pose so `0°–18°` brake/clutch pull requires minimal skin deformation; `2` edge loops per knuckle joint. | Flat-palm finger collapse or glove cuff separating from jacket sleeve (`2 cm` overlap cuff required). |
| **Ankles & Riding Boots (`LowerLeg` -> `Foot` -> `Toes`)** | `140 ms` gearshift toe-tap + `6–10 km/h` flat-foot ground dab | Weight rigid boot shin guard to `LowerLeg`; ankle flex zone confined to leather accordion gusset (`3` loops); boot sole weighted `100%` to `Foot`/`Toes`. | Boot heel collapsing or ankle piercing peg during dab. |

---

## 5. Material Slots & Armor Authoring (`<= 4` Slots)

Per `art-bible.md` Section 8.2, the Player Rider is capped at **3–4 material slots**:

| Slot # | Canonical Material Name | Assigned Geometry | Key PBR & Visual Notes (`REF-01`, `REF-02`, `REF-03`) |
| :---: | :--- | :--- | :--- |
| **1** | `mat_rider_suit_leather` | Perforated leather/textile jacket, pants, neck gaiter, aerodynamic speed hump | `2048x2048` (`BC7/BC5`). Perforated micro-pore normal + stitched panel seams; `Metallic = 0.0`, `Smoothness = 0.32–0.45` (subtle sheen on worn leather, matte on textile stretch panels). Customizable primary/accent zones via tint mask (`MaskMap.B`). |
| **2** | `mat_rider_helmet_gloss` | Full-face helmet outer shell, chin vents, rear aero spoiler | `2048x2048` (`BC7/BC5`). URP Clearcoat shader (`Coat Smoothness = 0.90`); crisp geometric MOTO VERSE racing stripes; zero OEM helmet logos (`Shoei`, `Arai`, `AGV`, `Bell` prohibited). |
| **3** | `mat_rider_gloves_boots_armor` | Armored leather gloves, carbon knuckle guards, hard shoulder/elbow/knee sliders, touring/racing boots | `1024x1024` (`BC7/BC5`). Combines carbon-weave armor (`Smoothness 0.55`), brushed alloy boot buckles (`Metallic 0.85`), and scuff-textured slider polymer (`Smoothness 0.35`). |
| **4** | `mat_rider_visor_glass` | Full-face helmet visor shield | `1024x1024` (`BC7`). Dark-smoke tinted polycarbonate (`#0D1218`, `Smoothness = 0.94`, Fresnel specular reflection); supports subtle raindrop streaks when `_WorldWetness > 0.5`. |

---

## 6. Crash Ragdoll Setup (Runtime Integration Reference)

Per `rider-ik-animation-gdd.md` Section 3.8 & `GreyboxSetupBuilder.cs`:
- During normal riding, **zero active physics colliders** may exist on the rider mesh (prevents self-collision impulses against the bike's `Rigidbody`).
- On the **Ragdoll Prefab Variant**, configure **12 capsule/box colliders + `Rigidbody` + `CharacterJoint`** (`Hips`, `Chest`, `Head`, `UpperArm/LowerArm L/R`, `UpperLeg/LowerLeg L/R`, `Foot L/R`) with `isKinematic = true` and colliders disabled (`enabled = false`) until `BikeTelemetrySnapshot.IsCrashed == true`.

---

## 7. Pre-Submission Validation Checklist

- [ ] `design/art/ASSET_LICENSE_LEDGER.json` entry exists with `approval_status == "APPROVED"`.
- [ ] `LOD0 <= 35,000` tris; `LOD1 <= 18,000`; `LOD2 <= 9,000`; `LOD3 <= 4,000`.
- [ ] Unity Humanoid Avatar maps 100% green (`UpperChest` and finger bones included).
- [ ] `HeadVisorMount` exists under `Head` at `(0, +0.06, +0.14)` and `Mesh_Helmet_Shell` is separated for 1st-person culling.
- [ ] Bind pose includes `5°–10°` elbow/knee pre-bend; max 4 bone influences per vertex (`FourBones`).
- [ ] Stress-tested in Unity Preview/PlayMode at **`50°` knee-drop hang-off**, **full `54°` aero tuck**, **`±32°` full steering lock**, and **`< 6 km/h` foot dab** with zero mesh tearing or tank clipping.
- [ ] `<= 4` material slots assigned; zero OEM apparel/helmet trademarks.
- [ ] Passes `MotoVerse > Validation > Validate Asset Specs` (`MotoAssetImportValidator`).
