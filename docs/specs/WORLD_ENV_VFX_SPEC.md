# World Environmental VFX Specification

> **Module:** Presentation / VFX (`com.unity.visualeffectgraph` 17.0+, URP)
> **References:** `ADR-009`, `MotoVerse.Contracts.BikeTelemetrySnapshot`, `MotoVerse.Contracts.ISurfaceConditionProvider`
> **Rule:** Per `ADR-009`, all weather and vehicle environmental particles use GPU-simulated **Visual Effect Graph**; legacy CPU `ParticleSystem` is prohibited in gameplay loops.

---

## 1. Effect Inventory & Driving Parameters

### 1.1 Rear-Tyre Water Spray (`VFX_Bike_RearTyreSpray`)
- **Trigger / Gate:** `IsGrounded == true && RoadWetness01 > 0.10f && SpeedMs > 4.0f`
- **Spawn Rate Formula:**
  ```
  spray_intensity = smoothstep(4.0, 38.0, SpeedMs) * smoothstep(0.10, 0.90, RoadWetness01) * (1.0 + 0.5 * clamp(abs(SlipRatioRear), 0.0, 1.0))
  spawn_rate      = clamp(spray_intensity, 0.0, 1.0) * max_spawn_rate
  ```
  - **Variables:** `SpeedMs` (`0–95 m/s`), `RoadWetness01` (`0–1`), `SlipRatioRear` (`-1–1`), `max_spawn_rate` (`120/s` Mobile, `320/s` PC).
  - **Output Range:** `[0, max_spawn_rate]` particles/sec.
  - **Worked Example:** `SpeedMs = 30.0`, `RoadWetness01 = 0.85`, `SlipRatioRear = 0.20`, `max_spawn_rate = 320`: `spray_intensity ≈ 0.85 * 0.98 * 1.10 = 0.916` -> `293 particles/s`.
- **Visual Behavior:** Rooster-tail mist cone behind rear contact patch, inherited velocity `(0, 1.8, -0.35 * SpeedMs)` + `WindVectorMs`, soft alpha-faded lit smoke/droplet quads (`<= 2x` overdraw).

### 1.2 Exhaust Heat Shimmer & Decel Pop (`VFX_Bike_ExhaustHeatAndPop`)
- **Heat Shimmer:**
  - Continuous low-opacity refractive/distortion quad strip (`4–8` particles/s) at muffler tip when `EngineRpm > 0.35 * RpmRedline` and `SpeedMs < 25.0 m/s` (dissolves at high airspeed).
- **Decel Pop / Backfire Flash:**
  - One-shot burst (`6–12` spark/flame particles, `0.08 s` lifetime) triggered on rapid throttle closure (`ThrottleLoad < 0.05` with `RpmNormalized > 0.65`) or quickshifter upshift.

### 1.3 Rain Streaks (`VFX_Env_RainStreaks`)
- **Attachment:** Camera-relative bounding box (`18 m × 12 m × 22 m` ahead of `MainCamera`), GPU-simulated.
- **Velocity:** `(WindVectorMs.x, -16.0 - 4.0 * RainIntensity01, WindVectorMs.z)` stretched along relative camera velocity (`SpeedMs` streak elongation).
- **Spawn Rate:** `RainIntensity01 * max_rain_spawn` (`0` when `RainIntensity01 <= 0.02f` — zero GPU cost in clear weather).

### 1.4 Puddle Splash Triggers (`VFX_Env_PuddleSplash`)
- **Trigger / Gate:** `SurfaceId == SurfaceTypeId.WetPuddle && IsGrounded && SpeedMs > 22.0f` (`ADR-009` / Audio GDD hydroplaning threshold).
- **Cooldown:** `100 ms` minimum retrigger interval per wheel to prevent burst saturation.
- **Burst Count:** `lerp(18, 48, smoothstep(22.0, 55.0, SpeedMs))` lateral water-sheet droplets.

---

## 2. Platform Particle & Budget Matrix (PC vs Mobile)

| Effect | PC (RTX 4060 / High-Ultra) Cap | Mobile (Mid-Tier / Low-Medium) Cap | Max Overdraw | CPU Cost | GPU Budget |
|--------|-------------------------------|-------------------------------------|--------------|----------|------------|
| `VFX_Env_RainStreaks` | `2,500` active particles (`ADR-009`) | `600` active particles | `<= 2x` | `< 0.02 ms` | `<= 0.45 ms` |
| `VFX_Bike_RearTyreSpray` | `320` active particles | `90` active particles | `<= 2x` | `< 0.01 ms` | `<= 0.20 ms` |
| `VFX_Bike_ExhaustHeatAndPop` | `32` active particles | `12` active particles (pop only; shimmer off) | `<= 2x` | `< 0.01 ms` | `<= 0.05 ms` |
| `VFX_Env_PuddleSplash` | `96` active particles | `32` active particles | `<= 2x` | `< 0.01 ms` | `<= 0.10 ms` |
| **Total Env VFX Budget** | **`<= 2,948` GPU particles** | **`<= 734` GPU particles** | **`<= 2x–3x`** | **`<= 0.05 ms`** | **`<= 0.80 ms`** |

---

## 3. Quality Scaling & Culling Rules

1. **Zero-Cost Idle Gate:** When `RainIntensity01 <= 0.02f` and `RoadWetness01 <= 0.05f`, `VFX_Env_RainStreaks` and `VFX_Bike_RearTyreSpray` disable their `VisualEffect` components (`enabled = false`) for `0.0 ms` GPU cost.
2. **Tunnel Occlusion:** Inside `TunnelZone` (`w_tunnel > 0.5`), `VFX_Env_RainStreaks` spawn rate scales by `(1.0 - w_tunnel)` so rain never clips through granite tunnel roofs.
3. **Zero-GC Property Updates:** All `VisualEffect.SetFloat` / `SetVector3` calls use pre-cached `Shader.PropertyToID` integer handles.
