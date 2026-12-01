# MOTO-VERSE — Mobile Quality & Performance Specification

**Owner:** Agent E — Cross-Platform Architecture Lead  
**Engine:** Unity 6.3 LTS (`URP 17.3`)  
**Source Files:**
- [`Assets/MotoVerse/Scripts/Rendering/QualityTierConfigSO.cs`](../../Assets/MotoVerse/Scripts/Rendering/QualityTierConfigSO.cs)
- [`Assets/MotoVerse/Scripts/Rendering/QualityTierController.cs`](../../Assets/MotoVerse/Scripts/Rendering/QualityTierController.cs)

---

## 1. Scalable URP Quality Tiers

MOTO-VERSE defines 4 deterministic quality tiers managed by `QualityTierConfigSO` and applied at runtime by `QualityTierController`:

| Tier | Render Scale | MSAA | Shadow Distance | Shadow Cascades | LOD Bias | Target FPS | Max Draw Calls | VRAM Cap |
|---|---|---|---|---|---|---|---|---|
| `MobileLow` | `0.75` | `1x` (Off) | `40 m` | `1` | `0.65` | `30` | `<= 250` | `<= 512 MB` |
| `MobileHigh` | `0.85` | `2x` | `70 m` | `2` | `0.90` | `60` | `<= 350` | `<= 1,024 MB` |
| `DesktopMedium` | `1.00` | `2x` | `120 m` | `3` | `1.00` | `60` | `<= 1,200` | `<= 2,048 MB` |
| `DesktopUltra` | `1.00` | `4x` | `200 m` | `4` | `1.50` | `120` | `<= 2,000` | `<= 4,096 MB` |

### Hard Cross-Platform Budgets
- **Mobile (`MobileLow` / `MobileHigh`):**
  - `maxDrawCalls <= 350` per frame (enforced via SRP Batcher + GPU Instancing + LOD0–LOD2 aggressive culling).
  - `renderScale` clamped within `[0.75, 1.00]` to preserve readable UI and asphalt horizon cues while bounding fragment shading cost.
- **Desktop (`DesktopMedium` / `DesktopUltra`):**
  - `maxDrawCalls <= 2,000` per frame.
  - Full native `1.00` render scale with 3–4 shadow cascades for long sightlines on `Mountain_Greybox` and `RacingCircuit_Greybox`.

---

## 2. Runtime Application (`QualityTierController`)

`QualityTierController.ApplyTier(QualityTier tier)` mutates only runtime render-pipeline and quality state (never dirtying asset files on disk):
1. Resolves `UniversalRenderPipelineAsset` from `QualitySettings.renderPipeline ?? GraphicsSettings.currentRenderPipeline`.
2. Applies:
   - `urpAsset.renderScale`
   - `urpAsset.msaaSampleCount` (`1`, `2`, or `4`)
   - `urpAsset.shadowDistance`
   - `urpAsset.shadowCascadeCount` (`1..4`)
3. Applies `QualitySettings.lodBias` and `Application.targetFrameRate` (with `QualitySettings.vSyncCount = 0` on mobile/frame-paced targets).
4. Emits `OnTierApplied` event only when the active tier or thermal state changes (zero per-frame allocations).

---

## 3. Thermal Throttling & Dynamic Step-Down Hooks

Mobile devices experience sustained thermal pressure during 10+ minute riding sessions:
- `QualityTierController.SetThermalThrottleActive(bool active)`:
  - When `active == true`:
    - If current tier is `MobileHigh`, steps down to `MobileLow` (dropping render scale `0.85 -> 0.75`, MSAA `2x -> 1x`, target FPS `60 -> 30`).
    - If already `MobileLow`, applies an emergency `renderScale` floor (`0.75f`) and caps `Application.targetFrameRate = 30`.
  - When `active == false`:
    - Restores the user-selected baseline tier (`_baselineTier`).
- Native platform hooks (Android `PowerManager.OnThermalStatusChangedListener` / iOS `NSProcessInfo.thermalStateDidChangeNotification`) call `SetThermalThrottleActive(true)` on `Serious`/`Critical` states.

---

## 4. VRAM & Asset Budget Alignment

Coordinates with Agent C's [`ASSET_IMPORT_AND_LOD_SPEC.md`](ASSET_IMPORT_AND_LOD_SPEC.md):
- Mipmap streaming (`QualitySettings.streamingMipmapsActive = true`) is recommended on `MobileLow` / `MobileHigh` with `streamingMipmapsMemoryBudget` aligned to `vramBudgetMb * 0.5f`.
- Hero sportbike + rider stay within LOD0–LOD2 triangle budgets so mobile draw call counts remain `<= 350` even in multi-bike traffic scenes.
