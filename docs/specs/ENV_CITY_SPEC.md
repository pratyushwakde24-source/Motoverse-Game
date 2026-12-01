# ENV_CITY_SPEC — Region A: Urban Metro Grid

> **Status:** Production Spec (Agent D — Environment Production Lead)
> **Unity Target:** Unity 6.3 LTS (`6000.3.x`), URP 17.3
> **GDD / ADR Alignment:** `design/gdd/road-world-streaming-gdd.md` (`REF-03`, `REF-06`), `docs/architecture/adr-003-world-streaming-and-traffic-architecture.md`
> **Code Reference:** `Assets/MotoVerse/Scripts/World/BiomeGreyboxSpec.cs` (`BiomeGreyboxSpec.CityMainBoulevard`)

---

## 1. Level Name, Theme & Play Time

- **Level Name:** Region A — Metropolitan City (*Urban Metro Grid*)
- **Theme:** High-density glass-and-concrete downtown core with neon night-rain reflections (`REF-06`), distant snow-capped alpine horizon framing (`REF-03`), elevated pedestrian skybridges, and multi-lane arterial boulevards.
- **Estimated Play Time:** `8–12 minutes` free-roam loop; `3–5 minutes` per point-to-point urban sprint or wet-night checkpoint run.

---

## 2. Road Cross-Section & Intersection Standards

### 2.1 Arterial Boulevards & Cross-Streets
| Road Class | Total Width | Lane Count | Lane Width | Kerb Height | Kerb Chamfer | Surface ID |
| :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **Primary Arterial Boulevard** | `13.5 m` | 4 lanes (2+2) | `3.375 m` | `0.12 m` | `45° / 0.04 m` bevel | `SurfaceTypeId.Asphalt` |
| **Secondary Cross-Street / Connector** | `7.0 m` | 2 lanes (1+1) | `3.50 m` | `0.12 m` | `45° / 0.04 m` bevel | `SurfaceTypeId.Asphalt` |
| **Wet-Night Intersection Depression** | `13.5 m` / `7.0 m` | 2–4 lanes | `3.375–3.50 m` | `0.12 m` | Flush (`0.00 m` step) | `SurfaceTypeId.WetPuddle` |

### 2.2 `Physics.SphereCastNonAlloc` Wheel Probe Compatibility (`r = 0.31 m`)
- **Zero Coplanar / Vertical Step Discontinuities:** Road deck top sits at `y = 0.00 m`; ground apron sits at `y = -0.02 m` (matching `GreyboxSetupBuilder.cs` anti-Z-fighting convention).
- **Kerb Geometry:** Sidewalk kerbs rise `0.12 m` above the road deck (`y = +0.12 m`) with a `0.04 m` 45° bevelled lip and sit **outside** the drivable `13.5 m` / `7.0 m` lane colliders so the `0.31 m` wheel sphere-cast probe never snags on lateral seams.
- **90° Grid & 45° Swept Intersections:**
  - Standard `90°` grid intersections use `R_curb >= 12.0 m` fillet radii (`R_centerline >= 18.75 m`) so sweeping right/left turns maintain continuous tangential collider contact for the `0.31 m` wheel probe.
  - `45°` swept diagonal intersections (e.g., Downtown Diagonal Connector and Waterfront Ring merge) use `R_centerline >= 24.0 m` multi-segment chords (`<= 5°` per chord) with overlapping `0.05 m` collider skirts to prevent sphere-cast seam drops.

---

## 3. Addressables Chunk Streaming Layout (`250 m × 250 m`)

- **Grid Partition:** `250 m × 250 m` Addressables additive scene chunks (`Chunk_City_[GridX]_[GridZ]`), forming an `8 × 8` metropolitan footprint (`2.0 km × 2.0 km`) plus 2 expressway transition cells.
- **Load / Unload Radius:**
  - **Load Radius:** `4-chunk load radius` (`4 × 250 m = 1,000 m` forward/radial look-ahead ring around `P_anchor`).
  - **Unload Hysteresis:** `5-chunk unload radius` (`1,250 m`), providing a `250 m` hysteresis band to prevent thrashing at chunk borders.
  - **Activation Pacing:** Max `1` async chunk activation per frame (`WorldStreamingCoordinator`), backed by `HLOD_City_[Cluster]` exterior silhouette proxies (`< 1,500` tris/cluster) beyond the active ring.

```text
               [To Region C: Connector C-A ▲]
                            │  │
    ┌───────────┬───────────┼──┼───────────┬───────────┐
    │ (0,3)     │ (1,3)     │  │ (2,3)     │ (3,3)     │  250m × 250m
    │ Retail N  │ Midtown   │  │ Skybridge │ Tower     │  Chunks
    ├───────────┼───────────┼──┼───────────┼───────────┤
    │ (0,2)     │ (1,2)     │  │ (2,2)     │ (3,2)     │
    │ 4-Lane ───┼───────────┼──┼───────────┼── 4-Lane  │  13.5m Arterial
    │           │           │  │ [Billboard]           │
    ├───────────┼───────────┼──┼───────────┼───────────┤
    │ (0,1)     │ (1,1)     │  │ (2,1)     │ (3,1)     │
    │ 2-Lane    │ 45° Swept │  │ WetPuddle │ Financial │  7.0m Cross-St
    │ Grid      │ Junction  │  │ Zone      │ District  │
    ├───────────┼───────────┼──┼───────────┼───────────┤
    │ (0,0)     │ (1,0)     │  │ (2,0)     │ (3,0)     │
    │ Waterfront│ Marina    │  │ South Gate│ Ring Rd   │
    └───────────┴───────────┴──┴───────────┴───────────┘
                            │  │
               [To Region G: Connector A-G ▼]
```

---

## 4. Rendering & Draw-Call Budgets (URP 17.3)

| Platform Tier | Max Draw Calls (Active 4-Chunk Ring) | Max Dynamic Shadow Casters | Batching Strategy |
| :--- | :---: | :---: | :--- |
| **PC (1080p @ 60 FPS)** | `<= 1,500` | `1` Directional Sun/Moon + `4` Local Spot/Point | URP SRP Batcher + GPU Resident Drawer + Static Mesh Combine per `250 m` chunk |
| **Mobile (High/Mid)** | `<= 350` | `1` Directional (Hard/Soft) + `0` Real-time Local Lights | Aggressive HLOD merging, shared trim-sheet atlases, baked/emissive-only streetlamps |

---

## 5. Wet-Reflection Puddle Trigger Zones & Street Lamp Placement

### 5.1 Wet-Reflection Puddle Trigger Zones (`SurfaceTypeId.WetPuddle`)
- **Placement:** Recessed `0.00 m` flush trigger boxes (`BoxCollider.isTrigger = true`, height `0.40 m`) placed at major `90°` intersection braking zones and low-crown boulevard wheel ruts (`12 m × 6 m` typical footprint).
- **Physics & Shader Contract:** Overrides `SurfaceContactSample.SurfaceId` to `SurfaceTypeId.WetPuddle`, dropping effective wet friction (`mu_road = 0.58` deep) and driving `Smoothness = 0.95` planar/SSR reflection masks + tyre splash wake VFX.

### 5.2 Street Lamp Placement (`25 m` Interval)
- **Spacing:** Every **`25 m`** along both sides of `13.5 m` arterial boulevards (staggered/paired) and alternating `25 m` along `7.0 m` 2-lane streets.
- **Budget Control:** Lamp poles use a single shared GPU-instanced prefab (`LOD0` `0–60 m`, `LOD1` `60–200 m`, culled `> 200 m`). Real-time URP point/spot lights are enabled only on the nearest `4` lamps to the player; all others use emissive bulb cards + pre-baked/screen-space reflection proxies.

---

## 6. Level Design Flow, Encounters, Pacing & Audio

- **Critical Path:** Enter via Connector C-A (North) → `13.5 m` Central Boulevard sprint under the Glass Skybridge → `45°` Swept Junction → Wet-Night Financial Intersection → Waterfront Ring Road → Connector A-G (South).
- **Optional Paths:** Parallel `7.0 m` 2-lane retail alleys, Marina Promenade shortcut, and elevated highway bypass ramps.
- **Encounters:**
  - *Traffic Density:* `120–160` Burst IDM civilian vehicles (`LOD 0` `<= 24`, `LOD 1` `<= 64`, `LOD 2` `<= 112`) obeying `SignalGroupId` intersection phases.
  - *Hazard Beats:* `WetPuddle` braking zones at major intersections (`Medium–High` risk at `> 120 km/h`).
- **Pacing Chart:** High-speed `400–600 m` boulevard sprints (Intensity `7/10`) → Signalized `90°` / `45°` technical intersections (Intensity `8/10`) → Waterfront Ring recovery sweep (Intensity `4/10`).
- **Narrative Beats:** `"MOTO VERSE"` animated skyline billboard; `"RIDE EXPLORE RACE"` banners; snow-capped alpine peaks framed at the North end of the main boulevard.
- **Music / Audio Cues:** Urban synth-pulse stem fades in at city gate; tyre hydro-hiss + splash wake triggers on `WetPuddle` entry; intersection traffic horn/ambience beds modulate with speed.
