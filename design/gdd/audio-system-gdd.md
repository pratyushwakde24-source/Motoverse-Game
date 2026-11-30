# Audio System

> **Status**: Designed
> **Author**: Game Designer & Audio Director Agent
> **Last Updated**: 2026-11-12
> **Last Verified**: 2026-11-12
> **Implements Pillar**: Authentic Visceral Motorcycle Feel & Dynamic Atmospheric Immersion

---

## Summary

The Audio System synthesizes and spatializes MOTO VERSE's complete sonic landscape in Unity 6.3 LTS—combining multi-band RPM and throttle-load engine/exhaust synthesis across three distinct motorcycle archetypes, quickshifter/downshift transients, combined-slip tyre scrub and rain hiss, airspeed- and tuck-modulated wind rush, suspension bottoming thuds, electronic aid (`ABS`/`TCS`/`EBS`) intervention cues, and biome-reactive `AudioMixer` acoustic zones (city reflections, granite tunnel reverb, circuit kerbs, and rainy night ambience) with zero per-frame heap allocations.

> **Quick reference** — Layer: `Presentation` · Priority: `MVP` · Key deps: `Motorcycle Physics`, `Road & World Streaming`, `Weather & Day/Night`

---

## Overview

The Audio System translates raw vehicle telemetry (`BikeTelemetrySnapshot`), road surface tags (`SurfaceContactSample`), and environmental state (`roadWetness`, tunnel/biome zones) into immediate, readable sensory feedback. Because two-wheeled riding depends on reading traction limits before a lowside occurs, audio is both an immersion engine and a primary gameplay instrument: engine harmonics communicate gear-band power, tyre scrub pitch telegraphs the friction circle limit `0.3–0.6 s` before a slide, `ABS`/`TCS`/`EBS` clicks confirm electronic aid intervention, and tunnel/rain acoustics anchor the player physically inside Region A (Metropolitan City), Region C (Mountain Highways), and Region G (Sunset Circuit). All synthesis curves, mixer ducking targets, and voice-pool budgets are data-driven via `ScriptableObject` profiles and enforce zero-allocation per-frame updates.

---

## Player Fantasy

When riding in MOTO VERSE, audio delivers the **visceral mechanical dialogue between rider, machine, and road** (MDA Aesthetics: **Sensation**, **Challenge**, **Fantasy**):

- **Machine Soul & RPM Euphoria:** Hearing a Supersport Track inline-4 shriek cleanly to `14,500 RPM` (`REF-01`, `REF-05`) with razor-sharp quickshifter exhaust pops, contrasting unmistakably with the deep twin-cylinder pulse of an Adventure Tourer (`REF-04`) or the induction snarl of a Street Sportbike (`REF-02`, `REF-03`).
- **Tactile Grip Readability:** Hearing dry rubber scrub rise in pitch at `48°` lean (`REF-01`), then smoothly give way to urgent wet-asphalt hiss (`REF-06`) and rapid `ABS` solenoid chatter under trail-braking—letting the player *hear* the edge of traction without staring at telemetry bars.
- **Acoustic World Continuity:** Experiencing city façade slap-back (`REF-03`) give way to howling alpine wind, booming granite tunnel reverb (`REF-04`), and rhythmic FIA kerb rumble (`REF-05`) as biomes flow seamlessly together.

---

## Detailed Design

### Core Rules

1. **Zero Per-Frame Heap Allocations (`engine-code.md` Compliance):**
   - All audio voices (engine bands, wind, tyres, one-shots, 3D traffic Doppler) are pre-allocated at scene/bike spawn in fixed-size arrays (`MaxOneShotVoices = 12`, `MaxTrafficDopplerVoices = 16`, `MaxEngineBands = 6`).
   - Per-frame audio updates (`Update` / `LateUpdate`) perform **zero** `new` allocations, **zero** LINQ queries, **zero** `GetComponent` calls, **zero** string concatenation, and **zero** dynamic `List<T>` growth. `BikeTelemetrySnapshot` is passed by `in` readonly struct reference, and `AudioMixer` exposed parameter names are cached or driven via pre-referenced `AudioMixerSnapshot.TransitionTo()`.
2. **Layered RPM + Throttle-Load Engine & Exhaust Synthesis:**
   - Each bike archetype uses `N_bands = 5` to `6` seamlessly looped RPM anchor recordings (`Idle`, `Low`, `MidLow`, `MidHigh`, `High`, `Redline`) duplicated across two parallel layers: **On-Load** (wide-open throttle combustion roar) and **Off-Load** (closed-throttle overrun/deceleration).
   - Adjacent RPM bands crossfade using raised-cosine (equal-power) overlap windows while pitch-shifting each sample relative to its anchor RPM (`p_i = RPM / RPM_anchor_i`).
   - Engine (mechanical/intake, front-biased 3D offset) and Exhaust (rear-biased 3D offset) buses blend dynamically by bike archetype (`EngineShare` vs. `ExhaustShare`) and camera perspective (`Chase` vs. `Helmet` vs. `Tank`).
   - When `revCutActive == true` at `RPM_max`, a rhythmic `20 Hz` ignition-cut gate chops engine/exhaust gain and triggers subtle exhaust crackle.
3. **Gearshift Transients (Quickshifter Upshift & Downshift Blip):**
   - **Upshift (`shiftEvent == Upshift`):** On Sport/Supersport bikes (`shiftDuration = 0.08–0.14 s`), engine gain dips `-6 dB` for `60 ms` (torque cut), then snaps back with `1–3` randomized exhaust unburnt-fuel pop/bang one-shots scaled by pre-shift `RPM_norm` and `throttleLoad`.
   - **Downshift (`shiftEvent == Downshift`):** Triggers an automatic rev-match throttle-blip envelope (`+1,200–2,200 RPM` synthetic pitch/gain flare over `110 ms`) plus overrun burble one-shots on closed throttle; Adventure Touring uses a softer, longer clutch-modulated shift transient (`0.18 s`).
4. **Combined-Slip Tyre Scrub & Wet Tyre Hiss:**
   - Reads `kappa` (`slipRatioRear`, `slipRatioFront`) and `alpha` (`slipAngleRear`, `slipAngleFront`) plus `F_z` normal load and `wetness` (`0.0–1.0`).
   - Dry asphalt (`wetness < 0.25`) drives a pitch-modulated rubber scrub/squeal loop (`0.85x–1.35x` pitch); as `wetness` rises, audio crossfades into a bandpass-filtered wet tyre hiss (`1.2–6.0 kHz`), plus hydroplaning splash bursts when `SurfaceId == WetPuddle` and `v_long > v_hydro` (`22.0 m/s`).
   - When `F_z == 0` (airborne/wheelie/stoppie), tyre scrub/hiss gain gates immediately to `0.0` (`25 ms` fade); touchdown triggers a brief tyre chirp one-shot proportional to vertical impact velocity.
5. **Wind Rush Scaled by Airspeed & `tuckFactor`:**
   - Continuous aerodynamic wind loop activates smoothly above `v_wind_min = 8.0 m/s` (`28.8 km/h`), scaling gain and high-shelf brightness non-linearly with airspeed.
   - Rider `tuckFactor in [0, 1]` lowers the wind low-pass cutoff by up to `-35%` and reduces overall wind buffeting by `-4.5 dB` as the rider tucks behind the windscreen (`REF-01`, `REF-05`).
   - Adventure Touring with twin aluminum panniers (`REF-04`) adds a subtle secondary `650–900 Hz` luggage air-whistle layer above `90 km/h`.
6. **Suspension Compression, Bottoming Thuds & FIA Kerb Rumble:**
   - Continuous hydraulic fork/shock whoosh scales with `abs(suspVelFront)` and `abs(suspVelRear)`.
   - When `F_stop > 0` (progressive bump-stop contact) or hard landing occurs, a low-frequency thud (`45–110 Hz`) fires with a `120 ms` per-wheel retrigger cooldown to prevent rapid-fire audio clipping.
   - When `SurfaceId == CircuitKerb` (`REF-05`), a periodic pulse train synthesizes FIA kerb tooth impacts at frequency `f_kerb = v_long / d_kerb_tooth` (`d_kerb_tooth = 0.35 m`).
7. **Electronic Rider Aid Cues (`ABS` / `TCS` / `EBS`):**
   - `absActive == true`: Fires a `16 Hz` pulsed hydraulic ABS solenoid chatter (`MechanicsAssists` bus).
   - `tcsActive == true`: Fires a `24 Hz` ignition-cut exhaust flutter and subtle traction-cut click.
   - `ebsActive == true`: Applies a subtle slipper-clutch whirr (`-3 dB` overrun smoothing) during aggressive downshifts.
8. **Camera Perspective & Biome Acoustic Zones (`AudioMixer` Snapshots):**
   - **Helmet Cam:** Applies a virtual helmet-shell low-pass filter (`LPF 3.8 kHz`) to external world/wind/exhaust while preserving muted mechanical chassis thuds and clear HUD/assist clicks.
   - **Mountain Tunnel (`REF-04`):** Spline-distance blend `w_tunnel in [0, 1]` transitions `AudioMixer` to `TunnelReverb` (`RT60 = 2.8 s`, `+3.5 dB` exhaust reflection boost, `4.5 kHz` rock-wall damping).
   - **Traffic Doppler:** Up to `16` nearest AI vehicles within `120 m` receive pooled 3D `AudioSource` voices with Unity `dopplerLevel = 1.0` and speed/RPM-scaled engine/tyre beds.

### Sonic Palette: Bike Archetypes & Biomes / Weather

| Context | Reference | Dominant Frequency & Timbre | Key Sonic Signature |
|---------|-----------|-----------------------------|---------------------|
| **Street Sportbike** *(Hero #1)* | `REF-02`, `REF-03` | `110 Hz – 7.5 kHz`; punchy mid-range intake snarl + crisp canister bark | `1,300–12,000 RPM` inline-4 street tune; balanced `45%` intake / `55%` exhaust; snappy upshift pop |
| **Supersport Track** *(Hero #2)* | `REF-01`, `REF-05` | `160 Hz – 14.0 kHz`; screaming harmonic overtones + airbox induction howl | `1,450–14,500 RPM` race tune; `30%` intake / `70%` stubby titanium exhaust; sharp bang-pop shifts & `20 Hz` limiter bounce |
| **Adventure Touring** *(Hero #3)* | `REF-04` | `75 Hz – 4.2 kHz`; deep twin-cylinder thump + mechanical valve/chain texture | `1,150–9,500 RPM` twin pulse; `55%` mechanical/intake / `45%` baffled exhaust; soft clutch blip + pannier wind whistle `> 90 km/h` |
| **Region A: Metropolitan City** | `REF-03` | Early-reflection slap-back (`18–45 ms` façade delay); mid-band urban hum | Traffic AI 3D Doppler whooshes, distant city ambience, crisp curb/manhole suspension thumps |
| **Region C: Mountain & Tunnel** | `REF-04` | Open alpine breeze (`300 Hz – 2.5 kHz`) -> Tunnel booming reverb (`RT60 2.8 s`) | Spatial waterfall roar near bridges; dramatic granite-arch exhaust bloom on tunnel entry (`w_tunnel -> 1`) |
| **Region G: Sunset Circuit** | `REF-01`, `REF-05` | Open-air grandstand murmur (`400 Hz – 3 kHz`); periodic `20–140 Hz` kerb rumble | FIA kerb tooth pulse train, broadcast helicopter spatial flyover, multi-class AI race car Doppler |
| **Rainy Night Weather** | `REF-06` | `1.2 – 6.0 kHz` wet tyre hiss; `2.5 – 8.0 kHz` raindrop patter | Visor/fairing rain patter (boosted in Helmet Cam), puddle splash bursts `> 22 m/s`, wet-asphalt reflection hiss |

### States and Transitions

| Audio State | Entry Condition | Exit Condition | Mixer / Voice Behavior |
|-------------|----------------|----------------|------------------------|
| **Garage3DBay** | Player enters 3D Pit Garage (`01`/`02`) | Player exits to Pit Lane / World | Mutes wind/tyre/traffic; applies `Garage3DBay` snapshot (tight concrete early reflections `RT60 = 0.7 s`); allows rev-preview blips. |
| **OpenRoadDry** | Riding outdoors with `wetness < 0.25` and `w_tunnel < 0.1` | `wetness >= 0.25`, `w_tunnel >= 0.1`, `isCrashed`, or `Paused` | Nominal `DryOpenRoad` snapshot (`-16 LUFS` target); full dry tyre scrub + speed-scaled wind rush. |
| **TunnelAcoustic** | `w_tunnel >= 0.1` (inside Region C granite tunnel) | `w_tunnel < 0.1` (exits tunnel portal) | Blends `TunnelReverb` snapshot proportionally to `w_tunnel`; boosts exhaust return `+3.5 dB`; attenuates outdoor wind `-6 dB`. |
| **RainyNight** | `wetness >= 0.25` outdoors (`REF-06`) | `wetness < 0.25` or enters tunnel | Activates `RainyNight` snapshot; crossfades dry scrub to wet tyre hiss; enables rain patter & puddle splash pool. |
| **CrashImpact** | `BikeTelemetrySnapshot.isCrashed == true` | Respawn completes (`1.8 s`) | Fires impact/scrape one-shot; transitions to `CrashImpact` snapshot (`-12 dB` wind/traffic duck, `LPF 900 Hz` for `1.2 s`). |
| **PauseDucked** | Game paused or modal menu open | Game resumed | Transitions to `PauseDucked` snapshot (`-14 dB` SFX/Engine, `LPF 1.2 kHz`, pauses 3D one-shot timers; UI bus remains `0 dB`). |

### Interactions with Other Systems

| Connected System | Direction | Interface & Data Contract | Responsibility |
|------------------|-----------|---------------------------|----------------|
| **Motorcycle Physics** | Audio ← Physics | `in BikeTelemetrySnapshot` (`rpm`, `rpmMax`, `throttleLoad`, `gear`, `shiftEvent`, `revCutActive`, `speedMs`, `tuckFactor`, `slipRatioRear`, `slipAngleFront`, `slipAngleRear`, `fZFront`, `fZRear`, `suspVelFront`, `suspVelRear`, `fStopFront`, `fStopRear`, `absActive`, `tcsActive`, `ebsActive`, `surfaceId`, `isCrashed`) | Physics publishes telemetry each tick; Audio reads by `in` reference with zero allocation. |
| **Road & World Streaming** | Audio ← World | `AudioBiomeZone` triggers (`TunnelZone`, `CityCanyonZone`, `CircuitGrandstandZone`) + `SurfaceId` | Streaming loads/unloads spline reverb zones and surface tags within VRAM budget. |
| **Weather & Day/Night** | Audio ← Weather | `ISurfaceConditionProvider.RoadWetness` (`0.0–1.0`), `windSpeedMs`, `rainIntensity` | Drives wet tyre hiss crossfade, puddle splash gating, and rain patter gain. |
| **Camera System** | Audio ← Camera | `CameraPerspective` (`Chase`, `Helmet`, `Tank`, `Orbit`) + `AudioListener` transform | Applies Helmet visor LPF (`3.8 kHz`) and adjusts engine/exhaust/wind balance per rig. |
| **Traffic AI** | Audio ← Traffic | Nearest `<= 16` active `TrafficVehiclePose` (`position`, `velocity`, `speedMs`) | Populates pooled 3D Doppler engine/tyre voices around player listener. |
| **3D Garage & Upgrades** | Audio ← Garage | `BikeArchetypeId` + installed `ExhaustPartId` (`Stock`, `TitaniumStubby`, `TouringBaffled`) | Swaps `AudioBikeProfileSO` and exhaust EQ/gain profile on bike spawn or part preview. |
| **UI Toolkit HUD/Menus** | Audio ← UI | UI click/hover/confirm events + Settings volume/mix sliders | Triggers `UI` bus one-shots and writes `Master/Engine/SFX/Ambience/UI` mixer gains. |

---

## Formulas

> **Unit Convention:** All internal audio math operates in normalized `[0.0, 1.0]` scalars, SI speeds (`m/s`), frequencies (`Hz`), and decibels (`dB` / `LUFS`), converting `dB -> linear` via `pow(10, dB / 20)`.

### 1. Multi-Band RPM & Throttle-Load Engine Synthesis

```
RPM_norm     = clamp((RPM - RPM_idle) / max(RPM_max - RPM_idle, 1.0), 0.0, 1.0)
load_target  = clamp(u_throttle, 0.0, 1.0)
tau_load     = (load_target >= load_smooth) ? tau_load_up : tau_load_down
load_smooth  = load_smooth + (load_target - load_smooth) * (1.0 - exp(-dt / tau_load))

// Raised-cosine equal-power weight for band i in {0..N_bands-1} with center C_i and half-width W_i
d_i          = clamp(abs(RPM_norm - C_i) / max(W_i, 0.01), 0.0, 1.0)
w_band_i     = 0.5 * (1.0 + cos(pi * d_i))
pitch_i      = clamp(RPM / max(RPM_anchor_i, 100.0), 0.50, 2.20)

// Equal-power On-Load / Off-Load crossfade + Rev-limiter stutter gate
g_on         = sin(load_smooth * 0.5 * pi)
g_off        = cos(load_smooth * 0.5 * pi)
g_revcut     = revCutActive ? (0.35 + 0.65 * step(0.5, frac(t_global * f_revcut))) : 1.0

G_band_on_i  = G_master_eng * w_band_i * g_on * g_revcut
G_band_off_i = G_master_eng * w_band_i * g_off * g_revcut
```

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `RPM`, `RPM_idle`, `RPM_max` | float | `1,150 – 14,500 rpm` | `BikeTelemetrySnapshot` / `AudioBikeProfileSO` | Instantaneous engine speed, idle floor, and archetype redline |
| `u_throttle` | float | `0.0 – 1.0` | `BikeTelemetrySnapshot` | Raw throttle demand driving combustion load |
| `tau_load_up`, `tau_load_down` | float | `0.035 s`, `0.090 s` | `AudioBikeProfileSO` | Asymmetric load smoothing (fast attack, natural overrun decay) |
| `C_i`, `W_i`, `RPM_anchor_i` | float | `[0–1]`, `0.18–0.30`, `1,300–13,500` | `AudioBikeProfileSO` | Band center, half-width overlap, and recorded sample base RPM |
| `f_revcut` | float | `18.0 – 24.0 Hz` | `AudioBikeProfileSO` | Ignition-cut stutter frequency at redline limiter |
| `G_master_eng` | float | `0.50 – 1.00` | `AudioMixConfigSO` | Archetype master engine/exhaust bus scale |

**Output Range:** `G_band_on_i`, `G_band_off_i` in `[0.0, 1.0]` with constant-power sum `sqrt(g_on^2 + g_off^2) == 1.0`; `pitch_i` in `[0.50, 2.20]`.
**Example (Supersport Track at `10,500 RPM`, `80%` throttle, `RPM_idle = 1,450`, `RPM_max = 14,500`, Band 4 `C_4 = 0.70`, `W_4 = 0.25`, `RPM_anchor_4 = 10,600`):**
- `RPM_norm = (10500 - 1450) / (14500 - 1450) = 9050 / 13050 = 0.6935`.
- `d_4 = abs(0.6935 - 0.70) / 0.25 = 0.026`; `w_band_4 = 0.5 * (1 + cos(pi * 0.026)) = 0.9983`.
- `pitch_4 = 10500 / 10600 = 0.9906` (virtually artifact-free pitch).
- At steady `load_smooth = 0.80`: `g_on = sin(0.80 * 1.5708) = 0.9511`, `g_off = cos(0.80 * 1.5708) = 0.3090`.
- `G_band_on_4 = 1.0 * 0.9983 * 0.9511 * 1.0 = 0.9495`; `G_band_off_4 = 1.0 * 0.9983 * 0.3090 = 0.3085`.

---

### 2. Tyre Scrub, Skid Pitch & Wet Tyre Hiss

```
s_long       = abs(kappa) / max(kappa_ref, 0.05)
s_lat        = abs(alpha) / max(alpha_ref, 0.05)
S_slip       = clamp(sqrt(s_long^2 + s_lat^2), 0.0, 1.5)

w_speed      = smoothstep(v_tyre_min, v_tyre_full, abs(v_long))
w_load       = clamp(F_z / max(F_z_nom, 100.0), 0.0, 1.5)
g_contact    = (F_z > 0.0) ? w_speed * clamp(w_load, 0.25, 1.0) : 0.0

G_scrub_dry  = g_contact * smoothstep(S_thresh, 1.0, S_slip) * (1.0 - smoothstep(0.15, 0.65, wetness))
p_scrub_dry  = clamp(0.85 + 0.38 * S_slip + 0.004 * abs(v_long), 0.85, 1.35)

G_hiss_wet   = g_contact * smoothstep(0.15, 0.85, wetness) * clamp(0.35 + 0.65 * S_slip, 0.0, 1.0)
p_hiss_wet   = clamp(0.90 + 0.008 * abs(v_long), 0.90, 1.40)
```

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `kappa`, `alpha` | float | `[-1.0, 1.0]`, `[-1.5, 1.5] rad` | `BikeTelemetrySnapshot` | Longitudinal slip ratio & lateral slip angle per wheel |
| `kappa_ref`, `alpha_ref` | float | `0.12`, `0.18 rad` | `AudioSurfaceProfileSO` | Peak dry slip reference for normalized scrub intensity |
| `S_thresh` | float | `0.25 – 0.45` | `AudioSurfaceProfileSO` | Slip onset threshold before audible rubber squeal |
| `wetness` | float | `0.0 – 1.0` | `ISurfaceConditionProvider` | Global road wetness (`0` dry -> `1` heavy rain `REF-06`) |
| `F_z`, `F_z_nom` | float | `0 – 4,500 N`, `1,350 N` | `BikeTelemetrySnapshot` | Instantaneous wheel normal load & reference static load |
| `v_long`, `v_tyre_min`, `v_tyre_full` | float | `0–95`, `2.0`, `12.0 m/s` | `BikeTelemetrySnapshot` / `AudioSurfaceProfileSO` | Longitudinal speed and scrub fade-in window |

**Output Range:** `G_scrub_dry`, `G_hiss_wet` in `[0.0, 1.0]`; `p_scrub_dry` in `[0.85, 1.35]`; `p_hiss_wet` in `[0.90, 1.40]`.
**Example (REF-06 Rainy Night cornering at `25.0 m/s`, `wetness = 0.90`, `kappa = 0.08`, `alpha = 0.14 rad`, `F_z = 1,400 N`, `S_thresh = 0.30`):**
- `s_long = 0.08 / 0.12 = 0.667`; `s_lat = 0.14 / 0.18 = 0.778`; `S_slip = sqrt(0.444 + 0.605) = 1.024`.
- `w_speed = 1.0`, `w_load = 1.400 / 1.350 = 1.037` -> `g_contact = 1.0`.
- `1 - smoothstep(0.15, 0.65, 0.90) = 0.0` -> `G_scrub_dry = 0.0` (dry squeal silenced).
- `G_hiss_wet = 1.0 * 1.0 * clamp(0.35 + 0.65 * 1.024, 0, 1) = 1.0`; `p_hiss_wet = 0.90 + 0.008 * 25.0 = 1.10`.

---

### 3. Wind Rush Scaled by Airspeed & `tuckFactor`

```
v_air        = max(0.0, abs(v_long) + v_headwind)
v_wind_norm  = clamp((v_air - v_wind_min) / max(v_wind_max - v_wind_min, 1.0), 0.0, 1.0)
G_wind       = pow(v_wind_norm, gamma_wind) * (1.0 - k_tuck_gain * tuckFactor)
f_lpf_wind   = f_wind_base * (1.0 + k_wind_bright * v_wind_norm) * (1.0 - k_tuck_lpf * tuckFactor)
```

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `v_long`, `v_headwind` | float | `0 – 95 m/s`, `±15 m/s` | `BikeTelemetrySnapshot` / `Weather` | Bike forward speed and opposing wind component |
| `v_wind_min`, `v_wind_max` | float | `8.0 m/s`, `75.0 m/s` | `AudioMixConfigSO` | Wind onset (`28.8 km/h`) and full-saturation speed (`270 km/h`) |
| `gamma_wind` | float | `1.4 – 1.8` | `AudioMixConfigSO` | Non-linear aerodynamic power exponent (`1.6` default) |
| `tuckFactor` | float | `0.0 – 1.0` | `BikeTelemetrySnapshot` | Rider aerodynamic tuck (`0` upright, `1` full tank tuck) |
| `k_tuck_gain`, `k_tuck_lpf` | float | `0.40` (`-4.5 dB`), `0.35` | `AudioBikeProfileSO` | Wind gain & low-pass cutoff reduction behind windscreen |
| `f_wind_base`, `k_wind_bright` | float | `2,200 Hz`, `2.5` | `AudioMixConfigSO` | Base wind LPF cutoff and high-speed brightness multiplier |

**Output Range:** `G_wind` in `[0.0, 1.0]`; `f_lpf_wind` in `[1,430 Hz, 7,700 Hz]` (clamped by Helmet Cam LPF `3,800 Hz` when active).
**Example (Supersport at `55.0 m/s` = `198 km/h`, `v_headwind = 0`, `tuckFactor = 1.0`, `gamma_wind = 1.6`):**
- `v_wind_norm = (55.0 - 8.0) / (75.0 - 8.0) = 47.0 / 67.0 = 0.7015`.
- `G_wind = (0.7015^1.6) * (1.0 - 0.40 * 1.0) = 0.5665 * 0.60 = 0.3399` (tucked aerodynamics clearly quiet wind buffeting).
- `f_lpf_wind = 2200 * (1 + 2.5 * 0.7015) * (1 - 0.35 * 1.0) = 2200 * 2.7538 * 0.65 = 3,938 Hz`.

---

### 4. Suspension Bottoming, Kerb Rumble & Tunnel Reverb Blend

```
// Bottoming / Landing Thud Trigger (with cooldown t_cool >= 0.12 s)
I_bottom     = clamp((F_stop / max(F_stop_ref, 100.0)) + max(0.0, suspVel - v_susp_thresh) / v_susp_max, 0.0, 1.0)

// FIA Kerb Tooth Impact Frequency (active when SurfaceId == CircuitKerb and F_z > 0)
f_kerb       = (SurfaceId == CircuitKerb && F_z > 0.0) ? clamp(abs(v_long) / d_kerb_tooth, 15.0, 150.0) : 0.0

// Tunnel Acoustic Reverb Blend (REF-04)
w_tunnel     = smoothstep(0.0, d_tunnel_fade, d_inside_tunnel)
G_reverb_dB  = lerp(G_reverb_open_dB, G_reverb_tunnel_dB, w_tunnel)
```

**Variables:**
| Variable | Type | Range | Source | Description |
|----------|------|-------|--------|-------------|
| `F_stop`, `F_stop_ref` | float | `0 – 4,000 N`, `1,200 N` | `BikeTelemetrySnapshot` / `AudioBikeProfileSO` | Bump-stop force and full-volume thud reference |
| `suspVel`, `v_susp_thresh`, `v_susp_max` | float | `0–8`, `1.8`, `5.0 m/s` | `BikeTelemetrySnapshot` / `AudioBikeProfileSO` | Strut compression speed and impact thud thresholds |
| `d_kerb_tooth` | float | `0.35 m` | `AudioSurfaceProfileSO` | Physical spacing of FIA circuit kerb ridges (`REF-05`) |
| `d_inside_tunnel`, `d_tunnel_fade` | float | `0–50 m`, `12.0 m` | `AudioBiomeZone` | Signed distance inside tunnel portal and crossfade distance |
| `G_reverb_open_dB`, `G_reverb_tunnel_dB` | float | `-28.0 dB`, `-4.5 dB` | `AudioBiomeZoneSO` | Reverb send level outdoors vs. granite tunnel (`REF-04`) |

**Output Range:** `I_bottom` in `[0.0, 1.0]`; `f_kerb` in `{0} U [15, 150] Hz`; `G_reverb_dB` in `[-28.0, -4.5] dB`.
**Example (Entering REF-04 Granite Tunnel `6.0 m` past portal, `d_tunnel_fade = 12.0 m`):**
- `w_tunnel = smoothstep(0.0, 12.0, 6.0) = 0.50`.
- `G_reverb_dB = lerp(-28.0, -4.5, 0.50) = -16.25 dB` (smoothly blooms into full `-4.5 dB` cathedral-like granite echo by `12 m`).

---

## Edge Cases

- **If `RPM` drops to `0` or `NaN` (e.g., respawn / engine stall)**: clamp `RPM >= RPM_idle` (`1,150–1,450 rpm`) and validate `!float.IsNaN(RPM)` before pitch division; prevents `0 Hz` frozen buffer or Unity `AudioSource.pitch` exceptions.
- **If `dt > 0.05 s` during a frame hitch or level streaming spike**: clamp `dt = min(Time.unscaledDeltaTime, 0.05f)` in `load_smooth` exponential smoothing so engine load and mixer transitions never overshoot or snap.
- **If `F_z_front == 0` and `F_z_rear == 0` simultaneously (`Airborne`)**: gate both tyre scrub/hiss voices to `0.0` over `25 ms` while keeping engine RPM pitch active; on landing (`F_z > 0`), trigger one-shot touchdown chirp only if airborne duration `> 0.12 s` to avoid false triggers on micro-bumps.
- **If the rider grinds a Circuit FIA kerb (`SurfaceId == CircuitKerb`) at `> 200 km/h` or hits rapid cobblestones**: enforce a per-wheel `120 ms` cooldown on `SuspensionBottoming` one-shots and cap `f_kerb` at `150 Hz` so voice pools never exhaust or distort.
- **If `> 16` AI Traffic vehicles are within `120 m` in dense City intersections (`REF-03`)**: sort/select strictly the `16` nearest vehicles by squared distance (`sqrMagnitude`, zero square-root or LINQ allocation) and smoothly fade out voices beyond rank `16` over `150 ms`.
- **If `absActive` and `tcsActive` trigger simultaneously on wet asphalt (`REF-06`)**: prioritize `absActive` solenoid chatter (`16 Hz`) on the `MechanicsAssists` bus and duck `tcsActive` click by `-4 dB` so both cues remain legible without clipping.
- **If the game window loses OS focus or is paused**: transition immediately to `PauseDucked` (`-14 dB` SFX/Engine, `AudioListener.pause` optional via setting) and suspend one-shot cooldown timers.

---

## Dependencies

| System | Direction | Nature of Dependency |
|--------|-----------|---------------------|
| **Motorcycle Physics** | Audio depends on Physics *(Hard)* | Consumes `in BikeTelemetrySnapshot` (`rpm`, `throttleLoad`, `gear`, `shiftEvent`, `kappa`, `alpha`, `F_z`, `suspVel`, `F_stop`, `absActive`/`tcsActive`/`ebsActive`, `surfaceId`, `isCrashed`). |
| **Road & World Streaming** | Audio depends on World *(Hard)* | Receives `AudioBiomeZone` trigger volumes (`TunnelZone`, `CityCanyonZone`, `CircuitGrandstandZone`) and surface tags. |
| **Weather & Day/Night** | Audio depends on Weather *(Soft / Optional)* | Reads `ISurfaceConditionProvider.RoadWetness` and `rainIntensity`; defaults to `0.0` (dry) in MVP if Weather is inactive. |
| **Camera System** | Audio depends on Camera *(Hard)* | Supplies `AudioListener` transform and `CameraPerspective` (`Chase`, `Helmet`, `Tank`, `Orbit`) for LPF and spatial mix. |
| **Traffic AI** | Audio depends on Traffic *(Soft / Optional)* | Supplies active `TrafficVehiclePose` array for pooled 3D Doppler voices; silent if Traffic is disabled (e.g., Circuit Time Trial). |
| **3D Garage & Upgrades** | Audio depends on Garage *(Soft / Optional)* | Supplies `BikeArchetypeId` and `ExhaustPartId` to swap `AudioBikeProfileSO` on spawn or garage rev-preview. |
| **UI Toolkit HUD/Menus** | UI depends on Audio *(Soft)* | Reads/writes `AudioMixConfigSO` user volume sliders and triggers `UI` bus button/notification sounds. |

---

## Tuning Knobs

All tuning knobs live in `ScriptableObject` assets under `Assets/Data/Audio/` (`AudioBikeProfileSO`, `AudioSurfaceProfileSO`, `AudioMixConfigSO`, `AudioBiomeZoneSO`). Zero hardcoded acoustic constants in C#.

| Parameter | SO Asset & Field | Current Value (Supersport) | Safe Range | Effect of Increase | Effect of Decrease | Rationale |
|-----------|------------------|----------------------------|------------|-------------------|-------------------|-----------|
| `tau_load_up` / `tau_load_down` | `AudioBikeProfileSO.loadSmoothing` | `0.035 / 0.090 s` | `0.02–0.08 / 0.05–0.18 s` | Sluggish throttle bark | Instantaneous, twitchy rasp | Matches physical intake manifold & exhaust pressure lag. |
| `EngineShare` / `ExhaustShare` | `AudioBikeProfileSO.busBalance` | `0.30 / 0.70` | `0.20–0.60 / 0.40–0.80` | More mechanical whine | Deeper tailpipe roar | Separates Supersport (`30/70`) from Street (`45/55`) and ADV (`55/45`). |
| `S_thresh` | `AudioSurfaceProfileSO.scrubThreshold` | `0.32` | `0.20 – 0.50` | Late squeal warning | Constant tyre chirp | Gives `0.3–0.6 s` audio warning before Pacejka peak breaks. |
| `gamma_wind` | `AudioMixConfigSO.windPowerCurve` | `1.60` | `1.20 – 2.00` | Quiet low speed, roaring top end | Loud wind at city speeds | Preserves engine clarity at `60 km/h` while selling `220+ km/h` speed. |
| `k_tuck_gain` | `AudioBikeProfileSO.tuckWindAtten` | `0.40` (`-4.5 dB`) | `0.20 – 0.55` | Dramatic hush in tuck | Minimal tuck difference | Rewards aerodynamic tank tuck (`REF-01`, `REF-05`) with sensory calm. |
| `G_reverb_tunnel_dB` | `AudioBiomeZoneSO.tunnelSendDb` | `-4.5 dB` | `-9.0 – -2.0 dB` | Overwhelming muddy echo | Subtle cave effect | Delivers signature `REF-04` granite tunnel acoustic bloom. |

---

## Visual/Audio Requirements

### Asset Naming Convention

Every audio clip under `Assets/Audio/` MUST follow `[category]_[context]_[name]_[variant].wav/.ogg`:
- **Engine / Exhaust (`eng_`, `exh_`):** `eng_supersport_on_high_01.wav`, `eng_adv_off_low_01.wav`, `exh_street_pop_upshift_02.ogg`, `exh_supersport_revcut_loop_01.wav`
- **Tyres & Surface (`tyre_`, `surf_`):** `tyre_dry_scrub_loop_01.wav`, `tyre_wet_hiss_loop_01.wav`, `surf_kerb_fia_pulse_01.ogg`, `surf_puddle_splash_03.ogg`
- **Wind & Mechanics (`wind_`, `mech_`):** `wind_aero_rush_loop_01.wav`, `wind_pannier_whistle_loop_01.wav`, `mech_abs_solenoid_pulse_01.ogg`, `mech_susp_bottom_thud_02.ogg`
- **Environment & UI (`env_`, `ui_`):** `env_tunnel_granite_ir_01.wav`, `env_rain_visor_loop_01.ogg`, `env_city_traffic_bed_01.ogg`, `ui_hud_lap_split_01.ogg`

### `AudioMixer` Bus Hierarchy, Snapshot Ducking & LUFS Loudness Targets

- **Master Loudness Target:** **`-16.0 LUFS` Integrated** (`±1.0 LU`), **`-10.0 LUFS` Short-Term Max**, **`-1.0 dBTP` True Peak Ceiling** (via Master Limiter).

| Mixer Bus | Nominal Level (dBFS / LUFS) | Ducking Behavior | Notes |
|-----------|-----------------------------|------------------|-------|
| `Master` | `-16.0 LUFS` target, `-1.0 dBTP` cap | — | Final limiter; user master volume trim |
| `SFX/PlayerEngine` | `-20.0 LUFS` | `-2.0 dB` in `CrashImpact`; `-14.0 dB` in `PauseDucked` | Front-biased intake/mechanical |
| `SFX/PlayerExhaust` | `-18.5 LUFS` | `+3.5 dB` in `TunnelReverb`; `-14.0 dB` in `PauseDucked` | Rear-biased 3D source + reverb send |
| `SFX/TyresSurface` | `-22.0 LUFS` | Never ducked by engine (sidechain priority on `S_slip > 0.7`) | Preserves traction-loss warning legibility |
| `SFX/WindAero` | `-24.0 LUFS` | `-6.0 dB` in `TunnelReverb`; `-12.0 dB` in `CrashImpact` | Dynamic LPF via `tuckFactor` & Helmet Cam |
| `SFX/MechanicsAssists` | `-21.0 LUFS` | Bypassed by Helmet Cam LPF | Crisp `ABS`/`TCS`/`EBS` clicks & bottoming thuds |
| `SFX/TrafficWorld` | `-26.0 LUFS` | `-12.0 dB` in `CrashImpact`; muted in `Garage3DBay` | Pooled `<= 16` 3D Doppler voices |
| `SFX/WeatherAmbience` | `-25.0 LUFS` | `-8.0 dB` in `TunnelReverb` | Rain patter, city canyon bed, grandstand murmur |
| `ReverbReturn` | `-24.0 LUFS` (`DryOpenRoad` `-28 dB` send) | `-4.5 dB` send in `TunnelReverb` (`RT60 = 2.8 s`) | Shared convolution/zone return |
| `UI` | `-20.0 LUFS` | Never ducked in `PauseDucked` | Menu clicks, lap split chimes |

---

## Game Feel

- **Shift Impact Sync:** Quickshifter torque-cut (`60 ms` `-6 dB` dip) and exhaust pop fire on the exact frame `shiftEvent` arrives, locking tightly to the `80 ms` camera FOV punch and chassis pitch nod (`motorcycle-physics-gdd.md`).
- **Speed & Tuck Contrast:** Dropping into full aerodynamic tuck (`tuckFactor = 1.0`) above `180 km/h` immediately mellows harsh wind roar (`-4.5 dB`, `-35%` LPF) so the high-RPM engine scream steps forward—creating an addictive "hyper-focus" cockpit sensation.
- **Traction Failure Telegraph:** Tyre scrub pitch climb and `TCS`/`ABS` clicks precede lowside/lockup by `0.3–0.6 s`, making recoveries feel earned rather than random.

---

## UI Requirements

| Information / Control | Display Location | Update Frequency | Condition |
|-----------------------|-----------------|------------------|-----------|
| Volume Sliders (`Master`, `Engine/Exhaust`, `Tyres/Aero`, `Environment`, `UI`) | Settings -> Audio Menu | On slider change | Persisted via `Save Persistence` |
| Dynamic Range Preset (`Home Speakers`, `Headphones`, `Night Mode`) | Settings -> Audio Menu | On selection | Adjusts Master compressor ratio & `-16 LUFS` / `-14 LUFS` ceiling |
| Helmet Audio Attenuation Toggle | Settings -> Audio Menu | On toggle | Enables/disables `3.8 kHz` LPF in Helmet Cam |

---

## Cross-References

| This Document References | Target GDD | Specific Element Referenced | Nature |
|--------------------------|-----------|----------------------------|--------|
| `BikeTelemetrySnapshot` (`rpm`, `kappa`, `alpha`, `F_stop`, `tuckFactor`, `absActive`, `tcsActive`, `ebsActive`) | [motorcycle-physics-gdd.md](file:///E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md) | Powertrain, Tyre Friction, Suspension & Assist outputs | Data dependency |
| `AudioBiomeZone` & `SurfaceId` | `design/gdd/road-world-streaming.md` *(planned)* | `CircuitKerb`, `WetPuddle`, Region C Tunnel triggers | Data dependency |
| `roadWetness` & `rainIntensity` | `design/gdd/weather-day-night.md` *(planned)* | `ISurfaceConditionProvider` | Data dependency |
| `CameraPerspective` | `design/gdd/camera-system.md` *(planned)* | `Chase` vs. `Helmet` cam attenuation | Data dependency |
| `AudioSettings` serialization | `design/gdd/save-persistence.md` *(planned)* | Volume & dynamic range preferences | Persistence handoff |

---

## Acceptance Criteria

- [ ] **GIVEN** the Supersport Track bike is at `10,500 RPM` and `80%` throttle, **WHEN** the Audio System updates, **THEN** Band 4 (`C_4 = 0.70`, `RPM_anchor_4 = 10,600`) outputs `w_band_4 >= 0.99`, `pitch_4 = 0.99 ± 0.02`, and equal-power `g_on / g_off` gains (`0.95 / 0.31`) with zero audible loop seam.
- [ ] **GIVEN** the rider triggers an upshift at `> 8,000 RPM` on Street or Supersport, **WHEN** `shiftEvent == Upshift` is received, **THEN** engine gain dips `-6 dB` for `60 ms` and fires an exhaust pop one-shot within `<= 16.6 ms` (`1` frame at 60 FPS).
- [ ] **GIVEN** `wetness = 0.90` on a rainy night street (`REF-06`) at `25 m/s`, **WHEN** rear tyre slip reaches `S_slip >= 1.0`, **THEN** dry rubber squeal gain is `0.0` and wet tyre hiss gain is `>= 0.95` at pitch `1.10 ± 0.05`.
- [ ] **GIVEN** the player rides at `55 m/s` (`198 km/h`), **WHEN** `tuckFactor` transitions from `0.0` to `1.0`, **THEN** wind rush gain drops by `40%` (`-4.5 dB`) and wind LPF cutoff drops by `35%` smoothly without zipper noise.
- [ ] **GIVEN** the player enters the Region C Mountain Tunnel (`REF-04`), **WHEN** `d_inside_tunnel` reaches `12.0 m`, **THEN** `w_tunnel == 1.0`, `AudioMixer` transitions to `TunnelReverb` (`RT60 = 2.8 s`), and exhaust reverb send rises from `-28.0 dB` to `-4.5 dB`.
- [ ] **GIVEN** `F_stop > 0` or `absActive == true`, **WHEN** bottoming occurs repeatedly on FIA kerbs (`REF-05`), **THEN** bottoming thuds respect the `>= 120 ms` cooldown and `absActive` fires `16 Hz` solenoid clicks without voice starvation.
- [ ] **GIVEN** `16` Traffic AI vehicles, active rain, and full engine synthesis running at `60 FPS`, **WHEN** profiled in Unity Profiler Deep Profile for `600` frames, **THEN** `AudioSystem` allocates **`0 bytes` of managed GC heap per frame** and completes in `<= 0.45 ms` CPU time.
- [ ] **GIVEN** a full-intensity race scenario (Supersport at `14,500 RPM`, rain, traffic, kerb rumble), **WHEN** measured with a loudness meter at `Master`, **THEN** integrated loudness sits at `-16.0 LUFS ± 1.0 LU` and true peak never exceeds `-1.0 dBTP`.

---

## Open Questions

| Question | Owner | Deadline | Resolution |
|----------|-------|----------|------------|
| Should MOTO VERSE include a licensed/original adaptive music bus or remain pure diegetic engine/world sound? | Audio Director / Creative Director | Before Vertical Slice | Pending Music scope decision |
| Will `AudioReverbZone` convolution IRs be used for `REF-04` tunnels or parametric Unity `AudioMixer` reverb to save CPU/RAM? | Audio Director / Engine Programmer | Before ADR-Audio | Pending CPU/memory benchmark |
| Should `3D Garage` rev-preview allow full redline limiter bouncing with exhaust flame VFX sync? | Game Designer / Audio Director | Before Alpha | Pending 3D Garage GDD |
