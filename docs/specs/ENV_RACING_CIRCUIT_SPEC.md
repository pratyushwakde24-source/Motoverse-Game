# ENV_RACING_CIRCUIT_SPEC — Region G: Moto-Verse International Circuit

> **Status:** Production Spec (Agent D — Environment Production Lead)
> **Unity Target:** Unity 6.3 LTS (`6000.3.x`), URP 17.3
> **GDD / ADR Alignment:** `design/gdd/road-world-streaming-gdd.md` (`REF-01`, `REF-05`), `docs/architecture/adr-003-world-streaming-and-traffic-architecture.md`
> **Code Reference:** `Assets/MotoVerse/Scripts/World/BiomeGreyboxSpec.cs` (`BiomeGreyboxSpec.CircuitTurns`, `BiomeGreyboxSpec.CircuitSegments`)

---

## 1. Level Name, Theme & Play Time

- **Level Name:** Region G — Moto-Verse International Circuit (*Sunset Racing Circuit*)
- **Theme:** FIA-grade international motorsport complex bathed in golden-hour sunset lighting (`REF-01`, `REF-05`), featuring a `900 m` Pit Straight, 2-story Pit Garage complex (`01`/`02`), covered grandstands, and high-grip red-and-white stepped apex kerbs.
- **Estimated Play Time:** `1:45–2:05` per lap (`~4.23 km`); `6–10 minutes` per 3–5 lap sanctioned race.

---

## 2. Circuit Layout & 12 Named Turns (`~4.2 km` Closed Loop)

- **Lap Length:** `4,229.4 m` (`~4.23 km` closed loop, `0.00 m` closure gap).
- **Track Width:** `14.0 m` main racing surface (`16.0 m` along the `900 m` Pit Straight).
- **Pit Straight:** `900.0 m` (`(0,0,0)` → `(0,0,900)`), flanked by Pit Wall, Start/Finish 5-light Gantry, and Covered Grandstands.

```text
             [T1 Hairpin R=35m]
            ╭──────────────────╮
  900m      │                  ▼ [T2 R=65m] ──▶ [T3-T4 Chicane] ──▶ [T5 R=120m]
  Pit       │                                                             │
  Straight  │                                                             ▼
  [Gantry]  │                                                      [Back Straight]
  [Pit Ln]  │                                                             │
            ▲                                                             ▼
      [T12 R=90m] ◀── [T11 Hairpin R=38m] ◀── [T10 R=80m] ◀── [T8-T9 R=55m] ◀── [T6-T7 R=140m]
```

### 2.1 Named Turn Schedule
| Turn | Name / Type | Inner/Apex Radius | Surface & Kerb Spec | Braking Markers |
| :--- | :--- | :---: | :--- | :--- |
| **T1** | *Gantry Hairpin* (Hard Right) | `35 m` | `CircuitKerb` inside/exit + `8 m` `GravelShoulder` runoff | `200 m / 100 m / 50 m` |
| **T2** | *Garage Sweeper* (Right) | `65 m` | `CircuitKerb` apex + `8 m` `GravelShoulder` | `100 m / 50 m` |
| **T3–T4** | *Metro Chicane* (Left-Right) | `42 m` | Raised `CircuitKerb` rumble strips + tyre barriers | `150 m / 100 m / 50 m` |
| **T5** | *Sunset Curve* (Fast Right) | `120 m` | `CircuitKerb` exit + `8 m` `GravelShoulder` | `100 m / 50 m` |
| **T6–T7** | *Horizon Double-Apex* (Sweeper) | `140 m` | `CircuitKerb` outer exit + `8 m` `GravelShoulder` | `100 m` |
| **T8–T9** | *Canyon Esses* (Left-Right) | `55 m` | `CircuitKerb` alternating apexes | `150 m / 100 m / 50 m` |
| **T10** | *Stadium Bend* (Right) | `80 m` | `CircuitKerb` + `8 m` `GravelShoulder` | `100 m / 50 m` |
| **T11** | *Paddock Hairpin* (Tight Left) | `38 m` | `CircuitKerb` + `8 m` `GravelShoulder` runoff | `200 m / 100 m / 50 m` |
| **T12** | *Pit Entry Corner* (Fast Right) | `90 m` | `CircuitKerb` exit onto `900 m` Pit Straight | `100 m / 50 m` |

---

## 3. Trackside Furniture, Timing & Pit Lane

### 3.1 Braking Markers (`200 m / 100 m / 50 m`)
- High-contrast white-on-black/yellow distance boards (`1.2 m × 0.8 m`) mounted on the outside braking side at **`200 m`**, **`100 m`**, and **`50 m`** prior to every heavy braking zone (T1, T3-T4, T8-T9, T11) and `100 m / 50 m` on medium corners.

### 3.2 FIA Rumble Kerbs & Gravel Runoff
- **FIA Rumble Kerbs (`SurfaceTypeId.CircuitKerb`):** `1.2 m` wide alternating red-and-white stepped blocks (`0.04 m` max rib height, `bumpHeight = 0.018 m`, `mu_road = 0.92`) placed on all 12 apexes and corner exits.
- **Gravel Runoff Traps (`SurfaceTypeId.GravelShoulder`):** Minimum **`8.0 m`** deep gravel trap beds (`mu_road = 0.68`, `bumpHeight = 0.025 m`) outside high-speed braking zones (T1, T2, T5, T6-T7, T10, T11) backed by stacked tyre barriers.

### 3.3 Start/Finish Timing Gate & Pit Lane
- **Start/Finish Timing Gate:** Trigger plane (`BoxCollider.isTrigger = true`) spanning the `16.0 m` Pit Straight at `z = 0.0 m` beneath the 5-light Start Gantry (`REF-05`), recording lap splits and sector times (Sector 1: T1–T4, Sector 2: T5–T9, Sector 3: T10–T12).
- **Pit Lane:** Parallel `8.0 m` wide lane (`z = -120 m` to `z = +420 m`, offset `-14.0 m` West of Pit Straight) with `IsPitLaneSpeedLimited = true` (`60 km/h` / `16.67 m/s` limiter trigger), 2-story Pit Bays (`01`/`02`), and a gated **Pit-Exit Access Ramp** connecting to Connector A-G / G-C in Free-Roam mode.

---

## 4. Level Design Flow, Encounters, Pacing & Audio

- **Critical Path:** `900 m` Pit Straight (`280+ km/h` top speed) → T1 Hard Braking (`R=35m`) → T2–T5 technical/fast flow → Back Straight → T6–T7 high-speed sweeper (`R=140m`) → T8–T11 technical infield → T12 exit onto Pit Straight.
- **Optional Paths:** Pit Lane bypass (`IsPitLaneSpeedLimited`); Free-Roam Pit-Exit Access Ramp to City/Mountain connectors.
- **Encounters:** `CircuitRaceGrid` mode (`7–15` Burst-driven AI race opponents); civilian traffic cleared (`ITrafficDirector.ClearAllVehicles()`).
- **Pacing Chart:** Flat-out straight (`7/10`) → T1 heavy braking (`9/10`) → T2–T5 rhythm (`8/10`) → Back straight (`6/10`) → T6–T7 high-G sweeper (`8/10`) → T8–T11 technical cluster (`9/10`) → T12 launch (`7/10`).
- **Narrative Beats:** Entering the sunlit circuit from the mountain/city connectors; 5-light race start sequence under the gantry; chequered flag finish.
- **Music / Audio Cues:** Crowd roar swells along Pit Straight grandstands; high-frequency `CircuitKerb` rumble thrum on apexes; `GravelShoulder` pebble spray on runoffs; race countdown beeps at Start/Finish gantry.
