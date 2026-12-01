# World Audio System Specification

> **Module:** `MotoVerse.Audio` (`Assets/MotoVerse/Scripts/Audio/`)
> **References:** `design/gdd/audio-system-gdd.md`, `ADR-010`, `MotoVerse.Contracts.IMotorcyclePhysicsState`, `MotoVerse.Contracts.ISurfaceConditionProvider`
> **Target:** Unity 6.3 LTS (`AudioSource` + `AudioMixer`), 0 B/frame GC allocation

---

## 1. Overview & Configuration (`MotorcycleAudioConfigSO.cs`)

The Audio System synthesizes 4-band RPM/throttle-load engine harmonics, airspeed/tuck-modulated wind rush, combined-slip tyre scrub, wet road spray, and `AudioMixer` / reverb zone snapshot transitions from `BikeTelemetrySnapshot` and `ISurfaceConditionProvider`.

---

## 2. Mathematical Model (`MotorcycleAudioMath.cs`)

### 2.1 4-Band Engine Harmonic Weights & Pitch

**Named Expression:**
```
rpm_norm   = clamp((rpm - rpm_idle) / max(rpm_redline - rpm_idle, 1.0), 0.0, 1.0)
d_i        = clamp(abs(rpm_norm - C_i) / max(W_i, 0.01), 0.0, 1.0)
w_band_i   = 0.5 * (1.0 + cos(pi * d_i))
pitch_i    = clamp(rpm / max(rpm_anchor_i, 100.0), 0.50, 2.20)
g_on       = sin(clamp(throttle, 0.0, 1.0) * 0.5 * pi)
g_off      = cos(clamp(throttle, 0.0, 1.0) * 0.5 * pi)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `rpm` | float | `0 – 16,000` | Instantaneous `BikeTelemetrySnapshot.EngineRpm` |
| `rpm_idle` | float | `1,000 – 2,000` | Archetype idle RPM floor |
| `rpm_redline` | float | `6,000 – 16,000` | `BikeTelemetrySnapshot.RpmRedline` |
| `C_i`, `W_i` | float | `[0, 1]`, `[0.15, 0.40]` | Band `i in {0..3}` center and overlap half-width |
| `rpm_anchor_i` | float | `1,200 – 14,000` | Recorded sample anchor RPM for band `i` |
| `throttle` | float | `0.0 – 1.0` | `BikeTelemetrySnapshot.ThrottleLoad` |
| `w_band_i` | float | `0.0 – 1.0` | Raised-cosine blend weight for band `i` |
| `pitch_i` | float | `0.50 – 2.20` | Pitch multiplier for band `i` |
| `g_on`, `g_off` | float | `0.0 – 1.0` | Equal-power On-Load / Off-Load gains |

**Output Range:** `w_band_i` in `[0.0, 1.0]`, `pitch_i` in `[0.50, 2.20]`, `g_on^2 + g_off^2 == 1.0`.

**Worked Example:** `rpm = 9000`, `rpm_idle = 1300`, `rpm_redline = 14500`, `C_2 = 0.60`, `W_2 = 0.25`, `rpm_anchor_2 = 9000`, `throttle = 0.75`:
- `rpm_norm = (9000 - 1300) / 13200 = 0.5833`
- `d_2 = |0.5833 - 0.60| / 0.25 = 0.0667` -> `w_band_2 = 0.5 * (1 + cos(pi * 0.0667)) = 0.989`
- `pitch_2 = 9000 / 9000 = 1.00`
- `g_on = sin(0.75 * pi/2) = 0.9239`, `g_off = cos(0.75 * pi/2) = 0.3827`.

---

### 2.2 Wind Noise Gain

**Named Expression:**
```
v_norm = clamp((abs(speed_ms) - v_min) / max(v_max - v_min, 1.0), 0.0, 1.0)
g_wind = pow(v_norm, gamma_wind) * (1.0 - k_tuck * clamp(tuck_factor, 0.0, 1.0))
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `speed_ms` | float | `0.0 – 95.0 m/s` | `BikeTelemetrySnapshot.SpeedMs` |
| `v_min`, `v_max` | float | `8.0 m/s`, `75.0 m/s` | Wind onset and saturation speeds |
| `gamma_wind` | float | `1.2 – 2.0` | Aerodynamic power exponent (`1.6` default) |
| `tuck_factor` | float | `0.0 – 1.0` | `BikeTelemetrySnapshot.TuckFactor` |
| `k_tuck` | float | `0.20 – 0.55` | Tuck wind attenuation (`0.40` default) |
| `g_wind` | float | `0.0 – 1.0` | Normalized wind layer gain |

**Output Range:** Bounded `[0.0, 1.0]`. `0.0` when `abs(speed_ms) <= v_min`.

**Worked Example:** `speed_ms = 55.0`, `v_min = 8.0`, `v_max = 75.0`, `gamma_wind = 1.6`, `tuck_factor = 1.0`, `k_tuck = 0.40`:
- `v_norm = 47.0 / 67.0 = 0.7015` -> `g_wind = (0.7015^1.6) * (1.0 - 0.40) = 0.5665 * 0.60 = 0.3399`.

---

### 2.3 Dry Tyre Scrub & Wet Spray Gains

**Named Expression:**
```
s_slip    = sqrt((abs(slip_ratio) / max(kappa_ref, 0.05))^2 + (abs(slip_angle) / max(alpha_ref, 0.05))^2)
w_speed   = smoothstep(2.0, 12.0, abs(speed_ms))
g_scrub   = w_speed * smoothstep(s_thresh, 1.0, clamp(s_slip, 0.0, 1.5)) * (1.0 - smoothstep(0.15, 0.65, wetness))
g_spray   = smoothstep(v_spray_min, v_spray_full, abs(speed_ms)) * smoothstep(0.10, 0.85, wetness)
```

**Variable Table:**

| Symbol | Type | Range | Description |
|--------|------|-------|-------------|
| `slip_ratio` | float | `[-1.0, 1.0]` | `BikeTelemetrySnapshot.SlipRatioRear` |
| `slip_angle` | float | `[-1.5, 1.5] rad` | `BikeTelemetrySnapshot.SlipAngleRearRad` |
| `kappa_ref`, `alpha_ref` | float | `0.12`, `0.18 rad` | Reference peak slip values |
| `s_thresh` | float | `0.20 – 0.50` | Scrub onset threshold (`0.30` default) |
| `wetness` | float | `0.0 – 1.0` | `ISurfaceConditionProvider.RoadWetness01` |
| `speed_ms` | float | `0.0 – 95.0 m/s` | Longitudinal bike speed |
| `v_spray_min`, `v_spray_full` | float | `3.0 m/s`, `35.0 m/s` | Wet spray onset and full-volume speed |
| `g_scrub`, `g_spray` | float | `0.0 – 1.0` | Dry tyre scrub and wet spray gains |

**Output Range:** Both `g_scrub` and `g_spray` bounded `[0.0, 1.0]`.

**Worked Example:** `slip_ratio = 0.09`, `slip_angle = 0.12`, `wetness = 0.0`, `speed_ms = 25.0`:
- `s_slip = sqrt((0.75)^2 + (0.667)^2) = 1.003` -> `g_scrub = 1.0 * 1.0 * 1.0 = 1.0`, `g_spray = 0.0`.

---

## 3. Controller & Zero-GC Architecture (`MotorcycleAudioController.cs`)

- Pre-allocates 4 On-Load + 4 Off-Load engine `AudioSource`s, 1 Wind `AudioSource`, 1 Dry Scrub `AudioSource`, and 1 Wet Spray `AudioSource` in `Awake()` / `Initialize()`.
- Reads `IMotorcyclePhysicsState` and optional `ISurfaceConditionProvider` (defaults to `0.0f` wetness if absent).
- Drives `AudioMixerSnapshot` transitions (`Outdoor`, `Tunnel`, `Rainy`) without per-frame allocations.
