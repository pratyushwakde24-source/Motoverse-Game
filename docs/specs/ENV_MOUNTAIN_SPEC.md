# ENV_MOUNTAIN_SPEC — Region C: Alpine Switchback Pass

> **Status:** Production Spec (Agent D — Environment Production Lead)
> **Unity Target:** Unity 6.3 LTS (`6000.3.x`), URP 17.3
> **GDD / ADR Alignment:** `design/gdd/road-world-streaming-gdd.md` (`REF-04`), `docs/architecture/adr-003-world-streaming-and-traffic-architecture.md`
> **Code Reference:** `Assets/MotoVerse/Scripts/World/BiomeGreyboxSpec.cs` (`BiomeGreyboxSpec.MountainPass`)

---

## 1. Level Name, Theme & Play Time

- **Level Name:** Region C — Alpine Switchback Pass (*Mountain Highways*)
- **Theme:** Dramatic coastal-to-alpine ascent featuring sheer granite cliff cuts, warm sodium-lit rock tunnels, a turquoise gorge arch bridge, waterfall mist crosswind zones, and dense conifer ridgelines.
- **Estimated Play Time:** `10–14 minutes` full ascent/descent run; `6–8 minutes` point-to-point time trial.

---

## 2. Elevation Profile & Road Geometry

### 2.1 Elevation Profile (`0 m` Sea Level → `1,850 m` Summit)
- **Total Corridor:** `19.5 km` horizontal run (`~18.0 km` main alpine pass climbing `+50 m` → `+1,850 m` preceded by a `1.2 km` sea-level coastal approach from `0 m` → `+50 m`).
- **Maximum Grade:** Strictly **`<= 10.0%`** across every segment (peak designed segment grade `9.79%`, validated by `BiomeGreyboxSpec.ValidateGradients(MountainPass, 10f)`).
- **Pacing Profile:** Steady `9.0%–9.8%` switchback climbs punctuated by flatter `4%–6%` tunnel/bridge plateaus for high-speed overtaking.

```text
  Elev (m)
  1,850 ┤                                              ╭── [Summit Ridge / Connector G-C]
  1,400 ┤                                      ╭───────╯
    950 ┤                          ╭──[Bridge]─╯
    500 ┤              ╭─[Tunnel]──╯
     50 ┤   ╭──────────╯
      0 ┼───┴──────────┴───────────┴───────────┴──────────▶ Dist (km)
        0  1.2         6           11          15        19.5
```

### 2.2 Cross-Section & Switchback Standards
- **Road Width:** `7.0 m` (2-lane undivided alpine highway, `3.5 m` per lane).
- **Asphalt Edge / Kerb:** `0.12 m` asphalt edge drop-off onto `1.5 m` `SurfaceTypeId.GravelShoulder` pull-offs and galvanized W-beam guardrails with yellow reflector tabs.
- **Minimum Inner Switchback Radius:** **`R_inner >= 25.0 m`** (centerline `R >= 28.5 m`).
  - *Physics Rationale:* At `<= 50°` maximum motorcycle lean angle (`tan(50°) ≈ 1.192`), `v_max = sqrt(R * g * tan(50°)) = sqrt(25 * 9.81 * 1.192) ≈ 17.1 m/s` (`61.6 km/h`), ensuring clean hairpins without peg-scrape lockups or `0.31 m` wheel probe clipping.

---

## 3. Tunnel Acoustic Reverb Zones & Environmental Hazards

### 3.1 Granite Rock-Cut Tunnels (`SurfaceTypeId.ConcreteTunnel`)
- **Minimum Tunnel Length:** **`60 m`** (primary signature tunnel `320 m`; secondary avalanche shed tunnels `60–120 m`).
- **Trigger & Audio Spec:** Each tunnel houses an interior `BoxCollider` reverb/occlusion volume (`TunnelDepth01` ramp over `10 m` at portals):
  - Overrides `SurfaceTypeId` to `ConcreteTunnel` (`mu_road = 0.96`).
  - Occludes global rain (`localWetness = min(0.15, globalWetness * 0.2)`).
  - Triggers low-pass + long-decay concrete acoustic reverb snapshot on engine/exhaust/tyre audio buses.
  - Interior lighting: `3000K` warm amber sodium fixtures every `20 m` + overhead green `▼` lane-open gantries.

### 3.2 Waterfall Mist & Gorge Crosswind
- **Arch Bridge (`240 m` span):** Spans the turquoise gorge river; transitions from enclosed tunnel darkness to wide open alpine vista.
- **Crosswind Volume:** Localized `ISurfaceConditionProvider.WindVector` gust zone (`8–12 m/s` lateral) across the waterfall spray and bridge deck.

---

## 4. Environment Asset & GPU Instancing Budgets

| Asset Category | Poly / Instance Budget | Draw-Call / Batching Method | Culling / LOD |
| :--- | :--- | :--- | :--- |
| **Granite Cliffs & Rock Faces** | `<= 250k` tris active per 3-chunk window; `4` modular cliff kits | URP SRP Batcher + HLOD merged silhouette proxies (`< 1,500` tris/cluster) | `LOD0` `0–150 m`, `LOD1` `150–450 m`, `HLOD` `> 450 m` |
| **Conifer Trees (GPU-Instanced)** | Max `2,400` active instances in visible frustum (`<= 450` tris `LOD0`, `8` tris cross-card `LOD2`) | `Graphics.RenderMeshInstanced` / URP GPU Instancing (zero individual GameObjects) | `LOD0` `0–60 m`, `LOD1` `60–180 m`, `LOD2` billboard `180–600 m` |
| **Guardrails & Chevron Signs** | `24–36` tris/segment; yellow chevrons every `25–35 m` on blind hairpins | GPU-instanced spline-placed props | Culled `> 300 m` |

---

## 5. Level Design Flow, Encounters, Pacing & Audio

- **Critical Path:** Coastal Sea-Level Approach (`0 m`) → Foothill S-Bends → `320 m` Granite Tunnel → Waterfall Crosswind & `240 m` Arch Bridge → High-Altitude Switchbacks (`R >= 25 m`) → `1,850 m` Summit Pass → Connector G-C.
- **Optional Paths:** `GravelShoulder` scenic overlook pull-offs at `+650 m` and `+1,350 m` elevation; ridge spur loop (`1.2 km`).
- **Encounters:** Sparse oncoming 2-lane alpine traffic (`20–35` Burst IDM vehicles, passing zones on straights); blind hairpin sightline challenges; crosswind bridge stability test.
- **Pacing Chart:** Fast foothills (`6/10`) → Tunnel compression (`7/10`) → Bridge vista release (`5/10`) → Technical switchback climb (`9/10`) → Summit vista (`4/10`).
- **Narrative Beats:** Transition from urban smog/concrete to crisp alpine air; abandoned stone watchtower at `+1,100 m`; Alpine Ridge Village & radio tower at summit.
- **Music / Audio Cues:** Wind rush intensifies above `+1,000 m`; dramatic exhaust echo inside `>= 60 m` tunnels (`ConcreteTunnel` reverb); waterfall roar spatialized at gorge bridge.
