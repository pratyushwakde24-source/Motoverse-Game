# MOTO-VERSE — iOS Platform & TestFlight Planning

**Owner:** Agent E — Cross-Platform Architecture Lead  
**Engine:** Unity 6.3 LTS (`URP 17.3`, Metal)  
**Build Export Entrypoint:** `PlatformBuildPipeline.PrepareIosXcodeProject()`

---

## 1. Metal Rendering & Compression Target

| Setting | Target Value | Rationale |
|---|---|---|
| **Graphics API** | Metal only (`GraphicsDeviceType.Metal`) | Native Apple GPU pipeline; eliminates OpenGL ES overhead |
| **Scripting Backend** | `ScriptingImplementation.IL2CPP` (ARM64) | Required for App Store & 64-bit iOS |
| **Texture Compression** | ASTC (`ASTC_6x6` albedo/UI, `ASTC_4x4` normal maps) | Optimal quality-to-VRAM ratio on Apple A-series / M-series GPUs |
| **URP Mode** | Forward+ (matching `ADR-001`) | Supports dynamic headlights/taillights in night/rain scenes without deferred bandwidth penalty |
| **Managed Stripping** | `ManagedStrippingLevel.Medium` + `stripEngineCode = true` | Keeps IPA size well under cellular download limits |

---

## 2. Dynamic Island, Notch & Safe-Area Integration

Coordinates directly with Agent B's `HudResponsiveLayoutMath`:
- **Landscape Safe-Area Insets (`Screen.safeArea`):**
  - On iPhone 14 Pro / 15 / 16 series, the Dynamic Island occupies the leading landscape edge (left or right depending on orientation).
  - `MobileTouchInputProvider` and `MotoHudPresenter` must respect `Screen.safeArea.xMin` and `Screen.width - Screen.safeArea.xMax` when mapping the Left 20% and Right 20% edge touch zones so thumb pads never sit under the Dynamic Island or home-indicator bar.
- **Top Safe-Area Fraction:**
  - `HudResponsiveLayoutMath.GetSafeAreaTopFraction(profile, safeAreaTop, screenH)` provides the normalized top inset for `MobilePortrait` and notch clearance.
- **Home Indicator:**
  - `PlayerSettings.iOS.hideHomeButton` remains `false` (deferring to auto-hide after inactivity via `deferSystemGesturesMode = SystemGestureDeferMode.BottomEdge`) so accidental swipes out of the brake/shift zone do not background the app mid-corner.

---

## 3. ProMotion 60 / 120 Hz Frame Pacing

- Disable VSync override (`QualitySettings.vSyncCount = 0`) on iOS so `Application.targetFrameRate` governs `CADisplayLink` cadence.
- **Quality Tier Mapping (via `QualityTierController`):**
  - `MobileLow`: `Application.targetFrameRate = 30` (sustained battery/thermal profile for older A13/A14 devices).
  - `MobileHigh`: `Application.targetFrameRate = 60` (baseline A15+ smooth riding).
  - **ProMotion Capable Devices (A15 Pro / A16 Pro / A17 Pro / M-series iPads):** Opt-in `120` Hz mode (`Application.targetFrameRate = 120`) when thermal state is `Nominal`, automatically stepping down to `60` Hz upon thermal throttling (`ThermalState.Fair` / `Serious`).
- **Physics Decoupling:** `FixedUpdate` remains locked at `0.01s` (`100 Hz` per `ADR-002`) independent of `60/120 Hz` render pacing.

---

## 4. CoreHaptics Mapping (ABS / TCS / Kerb Rumble)

iOS `CHHapticEngine` (via native Swift/Obj-C plugin bridge or Unity iOS Haptics wrapper) maps motorcycle telemetry events to tactile feedback:

| Telemetry Event | Source Signal | Haptic Pattern | Intensity / Sharpness |
|---|---|---|---|
| **ABS Pulse** | `absActive == true` | Rapid 18 Hz transient pulse train | Intensity `0.65`, Sharpness `0.85` |
| **TCS Intervention** | `tcsActive == true` | Short stuttered transient bursts (12 Hz) | Intensity `0.45`, Sharpness `0.60` |
| **EBS Chatter** | `ebsActive == true` | Low-frequency continuous rumble | Intensity `0.30`, Sharpness `0.25` |
| **Kerb / Rumble Strip** | `SurfaceContactSample` kerb tag + speed | Speed-scaled continuous vibration + transient ticks | Intensity `clamp(speed / 50, 0.2, 0.8)`, Sharpness `0.70` |
| **Gear Shift** | `ShiftUp` / `ShiftDown` | Single crisp mechanical click | Intensity `0.50`, Sharpness `0.90` |

> [!NOTE]
> Haptic triggers must be edge-detected or rate-limited (`>= 40 ms` cooldown) to avoid saturating `CHHapticEngine` command queues.

---

## 5. Xcode & TestFlight Pipeline Plan

Because Windows hosts cannot compile or codesign `.ipa` binaries, the iOS pipeline is split into two deterministic stages:

1. **Stage 1 — Windows / Linux Unity Export (Current Workspace):**
   - `PlatformBuildPipeline.PrepareIosXcodeProject()` exports a clean Xcode project to `E:\MOTO-VERSE\Builds\iOS\XcodeProject\` without mutating `ProjectSettings`.
2. **Stage 2 — macOS Runner (Xcode 16+ & Fastlane):**
   - Pulls exported Xcode project artifact or runs Unity macOS batchmode.
   - Injects `IPHONEOS_DEPLOYMENT_TARGET = 16.0`, `CoreHaptics.framework`, and App Store Connect provisioning profile (`match appstore`).
   - Executes `xcodebuild archive` -> `xcodebuild -exportArchive` -> `xcrun altool` / `fastlane pilot` upload to TestFlight internal QA group.
