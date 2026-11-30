# ADR-010: Motorcycle Audio Synthesis, Surface/Rain SFX & Tunnel Reverb AudioMixer

## Status

Proposed

> **Ownership Rule:** Only the user, or `technical-director` on the user's explicit confirmation, may move this ADR to `Accepted`. Pending user final confirmation via `/architecture-decision accept ADR-010`.

## Date

2026-11-12

## Last Verified

2026-11-12

## Decision Makers

Technical Director / Unity Specialist (CCGS Subagent) — drafted for user review and final confirmation.

## Summary

*MOTO VERSE* requires visceral, continuous engine/exhaust RPM audio, surface- and rain-dependent tyre/wind SFX, Mountain tunnel acoustic reverb (`REF-04`), and traffic Doppler without per-frame GC allocations or audio voice starvation. This ADR adopts **multi-band crossfaded RPM/load engine synthesis** driven by `BikeTelemetrySnapshot`, **Unity `AudioMixer` bus routing with `AudioMixerSnapshot` tunnel transitions**, and a **pre-allocated `AudioSource` voice pool** enforcing the single-`AudioListener` rule.

## Engine Compatibility

| Field | Value |
|-------|-------|
| **Engine** | Unity 6.3 LTS (`6000.3.x`) |
| **Domain** | Audio |
| **Layer** | Presentation *(AudioMixerService in `Core.Audio`; `MotorcycleAudioSynthesizer` & `TunnelReverbController` in `Presentation.CameraAndAudio` per `architecture.md`)* |
| **Knowledge Risk** | LOW *(Uses standard `AudioSource`, `AudioMixer`, `AudioMixerSnapshot`, `AudioListener` per `modules/audio.md`)* |
| **References Consulted** | `my-game/docs/engine-reference/unity/modules/audio.md`, `my-game/docs/engine-reference/unity/current-best-practices.md`, `my-game/.agents/plugins/ccgs/rules/engine-code.md`, `E:/MOTO-VERSE/docs/architecture/architecture.md`, `E:/MOTO-VERSE/design/gdd/game-concept.md`, `E:/MOTO-VERSE/design/gdd/motorcycle-physics-gdd.md`, `E:/MOTO-VERSE/docs/art/REFERENCE_IMAGE_ANALYSIS.md` |
| **Post-Cutoff APIs Used** | None (`AudioSource`, `AudioMixer`, `AudioMixerSnapshot`, `AudioRolloffMode.Logarithmic` per `modules/audio.md`) |
| **Verification Required** | Phase 3/8 PlayMode soak verifying: (1) smooth RPM crossfading with zero audible loop clicks across `1,200–15,500 RPM`, (2) `TunnelReverbController` snapshot transition on `REF-04` tunnel entry/exit, (3) single active `AudioListener`, and (4) zero GC allocations in `Update`/`LateUpdate`. |

## ADR Dependencies

| Field | Value |
|-------|-------|
| **Depends On** | `ADR-002` (`BikeTelemetrySnapshot`), `ADR-009` (`IWeatherStateProvider.RoadWetness01`) |
| **Enables** | `Audio System` Epic, `Mountain Tunnel Acoustics` (`REF-04`), `3D Garage` Engine Rev Preview |
| **Blocks** | Phase 3 Core Engine/Wind/Tyre Audio & Phase 8 Audio Polish |
| **Ordering Note** | Presentation consumer of `Core.Physics`, `Core.RoadNetwork`, and `Core.Weather`; never mutates simulation state. |

## Context

### Problem Statement
Two-wheel immersion relies heavily on acoustic feedback: players judge shift points by engine pitch/load, hear front/rear tyre scrub before a lowside, feel airspeed through wind rush when tucked vs. upright, and experience dramatic acoustic contrast when blasting into a granite Mountain tunnel (`REF-04`) or riding through rain (`REF-06`). Naive approaches (`AudioSource.PlayClipAtPoint` per shift/impact, unpooled traffic `AudioSource`s, or single-clip pitch-stretching from 1,200 to 15,000 RPM) cause GC spikes, voice stealing, and artificial "kazoo" pitch artifacts.

### Current State
No audio code or `AudioMixer` assets exist yet (`Stage: Concept`). `architecture.md` places `AudioMixerService` in `Core` and `MotorcycleAudioSynthesizer` + `TunnelReverbController` in `Presentation.CameraAndAudio`.

### Constraints
- **Zero-Alloc Hot Path (`engine-code.md`):** Zero `new`, `PlayClipAtPoint` (which allocates/destroys temporary `GameObject`s), or string-formatting mixer lookups in `Update()`.
- **Unity Audio Rules (`modules/audio.md`):**
  - Strictly **one** active `AudioListener` (on the active Main Camera).
  - Convert linear volume `[0..1]` to decibels via `Mathf.Log10(Mathf.Max(v, 0.0001f)) * 20f`.
  - Match AudioClip import settings to usage (`Decompress On Load` + `ADPCM` for short SFX, `Compressed In Memory` for loops, `Streaming` + `Vorbis` for music).

### Requirements
1. Authentic multi-band RPM + throttle-load engine/exhaust synthesis per bike archetype (`Street`, `Supersport`, `Adventure`) plus gearshift/rev-cut transients.
2. Continuous tyre scrub/skid, wet-road spray hiss (`RoadWetness01`), wind rush (`SpeedKmh` + tuck), and suspension bottoming SFX.
3. Smooth `AudioMixerSnapshot` transitions for Mountain tunnels (`REF-04`), Rain, and Pause/Garage ducking.
4. Pooled 3D `AudioSource`s (`spatialBlend = 1.0f`, `Logarithmic` rolloff, Doppler enabled) for nearby LOD 0 traffic vehicles.

## Decision

Adopt a **Multi-Band Crossfaded Engine Synthesizer**, **Unity `AudioMixer` Snapshot Architecture**, and **Zero-Alloc Pooled `AudioSource` Management**.

### 1. Layered Engine & Exhaust Synthesis (`MotorcycleAudioSynthesizer`)
- **Multi-Band RPM + Load Loops:** Each bike archetype references an `EngineAudioProfileSO` containing 4–5 pitch-anchored RPM bands (Idle, Low, Mid, High, Redline) for both **On-Throttle (Load)** and **Off-Throttle (Overrun/Engine-Brake)** layers.
- Pre-allocated child `AudioSource`s crossfade smoothly in `Update()` based on `BikeTelemetrySnapshot.EngineRpm` and `ThrottleLoad`, keeping pitch shift within a natural `0.75×–1.35×` window per band.
- **Transients:** `GearChangedEvent` and rev-limiter cut trigger `PlayOneShot` on a dedicated exhaust transient `AudioSource` (quickshifter pop / clutch blip / downshift crackle) with `±5%` pitch randomization (`modules/audio.md`).

### 2. Surface, Tyre, Wind & Rain SFX
- **Tyre Scrub & Wet Spray:** Dedicated looping `AudioSource`s modulated by `RearSlipRatio`, `SurfaceId` (`Asphalt`, `CircuitKerb`, `GravelShoulder`), and `IWeatherStateProvider.RoadWetness01` (blending dry tyre howl into high-frequency wet water spray).
- **Wind Rush:** Modulated by `SpeedKmh` and `tuckFactor` (quieter/higher-pitched when tucked behind windscreen, fuller rush when upright).

### 3. `AudioMixer` Hierarchy & Tunnel Snapshots (`AudioMixerService` + `TunnelReverbController`)
- **Mixer Bus Tree:** `Master` -> `SFX` (`Engine`, `TyresAndWind`, `Traffic`, `Impacts`), `Ambience` (`WeatherRain`, `Biome`), `UI`, `Music`.
- **Exposed Parameters:** Cached integer/string parameter handles set via `Mathf.Log10(Mathf.Clamp(linear, 0.0001f, 1f)) * 20f`.
- **Snapshots (`modules/audio.md`):**
  - `Outdoor_Default` (clean dry mix)
  - `Tunnel_Reverb` (engages `SFX Reverb` + subtle low-pass/early reflections on `Engine`/`Traffic` when entering `REF-04` granite tunnel trigger volumes; transitions over `0.25 s`)
  - `Menu_Garage_Ducked` (attenuates `Ambience`/`Music` cleanly during menus/garage)

### 4. Zero-Alloc Voice Pooling & Single `AudioListener`
- **Pooled One-Shots & Traffic Doppler:** `MotoVerse.Foundation.Pooling` pre-allocates a fixed pool (e.g., `24` 3D `AudioSource`s with `spatialBlend = 1.0f`, `AudioRolloffMode.Logarithmic`, `dopplerLevel = 1.0f`) for LOD 0 traffic pass-bys and collision impacts—banning `AudioSource.PlayClipAtPoint()` in gameplay loops.
- **Single `AudioListener`:** Enforced on the Main Camera (driven by `CinemachineBrain`), never duplicated on bike/rider prefabs.

### Architecture Diagram

```text
  BikeTelemetrySnapshot + IWeatherStateProvider + TunnelTrigger
          │
          ├──▶ MotorcycleAudioSynthesizer (Pre-allocated AudioSources)
          │      ├── Engine On/Off-Throttle RPM Band Crossfader
          │      ├── GearShift / RevCut OneShot Source
          │      ├── Tyre Scrub + Wet Spray + Kerb Rumble Sources
          │      └── Wind Rush Source (Speed + Tuck)
          │
          └──▶ AudioMixerService (Core.Audio)
                 ├── Master ─┬─ SFX (Engine, TyresAndWind, Traffic, Impacts)
                 │           ├─ Ambience (Rain, Biome)
                 │           └─ UI / Music
                 └── Snapshots: Outdoor_Default ◀──(0.25s)──▶ Tunnel_Reverb
```

### Key Interfaces

```csharp
namespace MotoVerse.Audio {
    public enum AcousticZoneType { Outdoor = 0, Tunnel = 1, Garage = 2, Paused = 3 }

    public interface IAudioMixerService {
        void SetBusVolumeLinear(string exposedParam, float linear01);
        void TransitionAcousticZone(AcousticZoneType zone, float transitionSeconds = 0.25f);
    }
}
```

### Implementation Guidelines
- **Must** pre-allocate all player bike `AudioSource`s at spawn and use pooled 3D `AudioSource`s for traffic/impacts; **must never** call `AudioSource.PlayClipAtPoint()` in `Update`/`FixedUpdate` (`engine-code.md`).
- **Must** keep exactly **one** active `AudioListener` on the Main Camera (`modules/audio.md`).
- **Must** configure `.wav` (48 kHz, 24-bit source per `art-bible.md`) import settings per `modules/audio.md`: `Decompress On Load` (`ADPCM`) for short one-shots, `Compressed In Memory` for loops, `Streaming` (`Vorbis`) for music.
- **Must** convert UI linear volume sliders `[0..1]` to dB via `Mathf.Log10(Mathf.Max(v, 0.0001f)) * 20f`.

## Alternatives Considered

### Alternative 1: Third-Party Audio Middleware (FMOD / Wwise)
- **Description:** Integrate FMOD Studio or Wwise for granular engine synthesis and DSP routing.
- **Pros:** Built-in granular RPM curves and live-tuning profiler.
- **Cons:** Adds external SDK licensing, extra native plugin build complexity, and diverges from Unity 6.3 built-in `AudioMixer` reference docs (`modules/audio.md`).
- **Estimated Effort:** +2–3 weeks integration + licensing review.
- **Rejection Reason:** Unity's native `AudioMixer` + multi-band `AudioSource` crossfading satisfies all v1 audio requirements without third-party middleware overhead.

### Alternative 2: Single Pitch-Shifted Engine Loop
- **Description:** Pitch-shift one engine clip across the full `1,200–15,500 RPM` range.
- **Pros:** Minimal setup.
- **Cons:** Severe harmonic distortion ("kazoo" artifact) above `1.5×` pitch; lacks off-throttle engine-braking character.
- **Estimated Effort:** Low, unacceptable audio quality.
- **Rejection Reason:** Breaks Pillar 1 (*Authentic Visceral Motorcycle Feel*) and `game-concept.md` audio requirements.

## Consequences

### Positive
- Zero third-party licensing dependencies; 100% native Unity 6.3 `AudioSource` / `AudioMixer`.
- Zero per-frame GC allocations; deterministic voice count capped by pool size.

### Negative
- Requires 4–5 clean, phase-aligned RPM loop stems (on-load and off-load) per bike archetype from Sound Design.

### Neutral
- Tunnel reverb zones require lightweight trigger volumes at `REF-04` tunnel entrances/exits.

## Risks
- **Phase Cancellation Between Adjacent RPM Bands:** Crossfading two imperfectly aligned engine loops causes hollow flanging. *Mitigation:* Enforce constant-power (`sqrt`) crossfade curves and narrow `15%` RPM overlap windows authored in `EngineAudioProfileSO`.

## GDD Requirements Addressed

| GDD System | Requirement | How This ADR Addresses It |
|------------|-------------|--------------------------|
| `game-concept.md` (Audio Needs) | RPM/load engine synthesis, gear pops, tyre scrub, wind, rain, tunnel reverb, traffic Doppler | Multi-band crossfader + `AudioMixer` tunnel snapshots + pooled 3D Doppler `AudioSource`s. |
| `art-bible.md` (Section 8.1) | 48 kHz 24-bit `.wav` masters | Enforced in audio import guidelines alongside `modules/audio.md` compression rules. |

## Performance Implications
- **CPU:** `< 0.5 ms` for player synthesizer + pooled LOD 0 traffic Doppler voices.
- **Memory:** ~`25–40 MB` for `Compressed In Memory` engine/tyre/wind loops; music streamed from disk.
- **Load Time:** Preload active bike's `EngineAudioProfileSO` clips via Addressables on bike selection (`LoadAudioData()`).
- **Network:** N/A.

## Migration Plan
Phase 3: implement `MotorcycleAudioSynthesizer` with 1 proxy Street Sportbike stem set; Phase 8: add Supersport/Adventure stems, rain/wet-tyre layers, and `REF-04` tunnel `AudioMixerSnapshot`s.

**Rollback plan:** Reduce RPM band count from 5 to 3 if memory or voice count needs tightening.

## Validation Criteria
1. Unity Profiler Audio view shows zero voice starvation and `< 0.5 ms` audio script CPU during peak Metropolitan City traffic.
2. `PlayMode` test confirms `AudioListener` count == `1` across Boot, Garage, and Open-World scenes.
3. Zero GC allocations in `MotorcycleAudioSynthesizer.Update()` over 1,000 frames.

## Related
- [architecture.md](file:///E:/MOTO-VERSE/docs/architecture/architecture.md)
- [adr-002-motorcycle-physics-simulation.md](file:///E:/MOTO-VERSE/docs/architecture/adr-002-motorcycle-physics-simulation.md)
- [adr-009-weather-wet-asphalt-and-night-lighting.md](file:///E:/MOTO-VERSE/docs/architecture/adr-009-weather-wet-asphalt-and-night-lighting.md)
- [game-concept.md](file:///E:/MOTO-VERSE/design/gdd/game-concept.md)
