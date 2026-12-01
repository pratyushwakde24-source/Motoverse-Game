# World Weather Architecture Specification

> **Module:** `MotoVerse.Weather` (`Assets/MotoVerse/Scripts/Weather/`)
> **References:** `ADR-009`, `MotoVerse.Contracts.ISurfaceConditionProvider`
> **Target:** Unity 6.3 LTS (URP RenderGraph), 0 B/frame GC allocation

---

## 1. Overview & Contracts

The Weather System provides a single deterministic source of truth for road surface wetness, dynamic tyre grip scaling, puddle density, directional wind gusts, sun elevation/intensity, and atmospheric fog density.

### Data Contracts (`WeatherSystemContracts.cs`)

- **`WeatherConditionId` (`byte` enum):**
  - `Clear = 0`
  - `Overcast = 1`
  - `LightRain = 2`
  - `HeavyRain = 3`
  - `NightRain = 4`
- **`WeatherTelemetryState` (`readonly struct`, blittable):**
  - `Condition` (`WeatherConditionId`)
  - `TimeOfDayHours` (`float`, `[0, 24)`)
  - `RainIntensity01` (`float`, `[0, 1]`)
  - `RoadWetness01` (`float`, `[0, 1]`)
  - `TireGripMultiplier` (`float`, `[0.65, 1.0]`)
  - `PuddleDensity01` (`float`, `[0, 1]`)
  - `WindVectorMs` (`float3`, m/s)
  - `SunElevationDeg` (`float`, `[-90, 90]`)
  - `SunIntensity` (`float`, `[0, maxSunIntensity]`)
  - `FogDensity` (`float`, `[0, 1]`)

---

## 2. Mathematical Model (`WeatherStateMath.cs`)

### 2.1 Road Wetness Integration

**Named Expression:**
```
wetness_next = clamp(wetness_curr + (rate_wet * rain_intensity - rate_dry * (1 - rain_intensity)) * dt, 0.0, 1.0)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `wetness_curr` | float | `0.0 – 1.0` | Current normalized road wetness |
| `rain_intensity` | float | `0.0 – 1.0` | Instantaneous precipitation intensity |
| `rate_wet` | float | `0.001 – 0.50 s^-1` | Wetting accumulation rate under full rain |
| `rate_dry` | float | `0.001 – 0.25 s^-1` | Evaporation drying rate in dry air |
| `dt` | float | `0.0 – 0.10 s` | Clamped simulation timestep |
| `wetness_next` | float | `0.0 – 1.0` | Updated normalized road wetness |

**Output Range:** Clamped to `[0.0, 1.0]`. Minimum `0.0` occurs when `wetness_curr == 0` and `rain_intensity == 0`. Maximum `1.0` occurs under sustained `rain_intensity == 1.0`.

**Worked Example:** `wetness_curr = 0.20`, `rain_intensity = 0.80`, `rate_wet = 0.08`, `rate_dry = 0.02`, `dt = 0.50`:
- `delta = (0.08 * 0.80 - 0.02 * 0.20) * 0.50 = (0.064 - 0.004) * 0.50 = 0.030`
- `wetness_next = clamp(0.20 + 0.030, 0, 1) = 0.230`.

---

### 2.2 Dynamic Tire Grip Multiplier

**Named Expression:**
```
mu_grip = lerp(1.0, mu_wet_min, smoothstep(0.05, 0.90, wetness))
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `wetness` | float | `0.0 – 1.0` | Current `RoadWetness01` |
| `mu_wet_min` | float | `0.65 – 0.78` | Minimum grip multiplier on saturated asphalt (`ADR-009`) |
| `mu_grip` | float | `mu_wet_min – 1.0` | Tire friction multiplier consumed by physics |

**Output Range:** Bounded `[mu_wet_min, 1.0]`. Maximum `1.0` when `wetness <= 0.05`. Minimum `mu_wet_min` (default `0.68`) when `wetness >= 0.90`.

**Worked Example:** `wetness = 0.475`, `mu_wet_min = 0.68`:
- `t = smoothstep(0.05, 0.90, 0.475) = 0.50`
- `mu_grip = lerp(1.0, 0.68, 0.50) = 0.84`.

---

### 2.3 Puddle Density

**Named Expression:**
```
puddle_density = smoothstep(puddle_thresh, 1.0, wetness)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `wetness` | float | `0.0 – 1.0` | Current `RoadWetness01` |
| `puddle_thresh` | float | `0.20 – 0.60` | Wetness threshold before standing water pools form |
| `puddle_density` | float | `0.0 – 1.0` | Normalized puddle coverage for `_MotoPuddleIntensity` |

**Output Range:** Bounded `[0.0, 1.0]`. `0.0` for `wetness <= puddle_thresh`; `1.0` at `wetness == 1.0`.

**Worked Example:** `wetness = 0.675`, `puddle_thresh = 0.35`:
- `u = (0.675 - 0.35) / (1.0 - 0.35) = 0.50`
- `puddle_density = 0.50^2 * (3 - 2 * 0.50) = 0.50`.

---

### 2.4 Directional Wind Gusts

**Named Expression:**
```
gust_wave = sin(2 * pi * f_gust * t + 0.07 * world_x + 0.05 * world_z) * 0.65
          + cos(2 * pi * f_gust * 1.73 * t - 0.04 * world_z) * 0.35
wind_vec  = wind_base + wind_dir * (A_gust * gust_wave)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `wind_base` | float3 | `[-30, 30] m/s` | Prevailing directional wind vector |
| `wind_dir` | float3 | unit vector | Normalized horizontal direction of `wind_base` (or `(1,0,0)` if zero) |
| `A_gust` | float | `0.0 – 15.0 m/s` | Peak gust amplitude |
| `f_gust` | float | `0.05 – 0.50 Hz` | Primary gust oscillation frequency |
| `t` | float | `[0, inf) s` | Simulation time |
| `world_x, world_z` | float | unbounded | World-space query coordinates |
| `wind_vec` | float3 | unbounded | Instantaneous wind vector at `worldPos` |

**Output Range:** Bounded around `wind_base` within `±A_gust` along `wind_dir` because `|gust_wave| <= 0.65 + 0.35 = 1.0`.

**Worked Example:** `wind_base = (6, 0, 0)`, `A_gust = 4.0`, `gust_wave = 0.50`:
- `wind_vec = (6, 0, 0) + (1, 0, 0) * (4.0 * 0.50) = (8.0, 0.0, 0.0) m/s`.

---

### 2.5 Sun Elevation, Sun Intensity & Fog Density

**Named Expression:**
```
solar_phase   = ((time_hours - 6.0) / 24.0) * 2.0 * pi
sun_elev_deg  = clamp(sin(solar_phase) * 75.0, -90.0, 90.0)
daylight_01   = smoothstep(-5.0, 20.0, sun_elev_deg)
sun_intensity = max_sun * daylight_01 * (1.0 - 0.72 * rain_intensity)
fog_density   = clamp(fog_base + fog_rain_boost * rain_intensity, 0.0, 1.0)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `time_hours` | float | `0.0 – 24.0 h` | Time of day in hours |
| `sun_elev_deg` | float | `-75.0 – 75.0 deg` | Solar elevation angle above horizon |
| `max_sun` | float | `0.0 – 5.0` | Clear-sky peak directional light intensity |
| `rain_intensity` | float | `0.0 – 1.0` | Precipitation intensity |
| `fog_base` | float | `0.0 – 0.1` | Clear-sky atmospheric fog density |
| `fog_rain_boost` | float | `0.0 – 0.2` | Additional fog density at full rain |
| `sun_intensity` | float | `0.0 – max_sun` | Effective directional sun intensity |
| `fog_density` | float | `0.0 – 1.0` | Effective exponential fog density |

**Output Range:** `sun_elev_deg` in `[-75, 75]`, `sun_intensity` in `[0, max_sun]`, `fog_density` in `[0, 1]`.

**Worked Example:** `time_hours = 12.0` (noon), `rain_intensity = 0.0`, `max_sun = 2.0`, `fog_base = 0.002`, `fog_rain_boost = 0.025`:
- `solar_phase = ((12 - 6)/24) * 2*pi = pi/2` -> `sun_elev_deg = 75.0°` -> `daylight_01 = 1.0`.
- `sun_intensity = 2.0 * 1.0 * 1.0 = 2.0`; `fog_density = 0.002`.

---

## 3. URP Shader Globals & Zero-GC Guarantee (`WeatherDirector.cs`)

- Implements `MotoVerse.Contracts.ISurfaceConditionProvider`.
- Pre-caches `Shader.PropertyToID("_MotoWetness01")`, `Shader.PropertyToID("_MotoPuddleIntensity")`, and `Shader.PropertyToID("_WorldWetness")` (ADR-009) in `static readonly int` fields.
- Updates shader globals in `StepSimulation` / `Update` with **0 B** managed heap allocations.
