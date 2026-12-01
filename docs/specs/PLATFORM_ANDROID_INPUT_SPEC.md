# MOTO-VERSE — Android Touch & IMU Input Specification

**Owner:** Agent E — Cross-Platform Architecture Lead  
**Engine:** Unity 6.3 LTS (`Unity.InputSystem` EnhancedTouch & Sensors)  
**Source Files:**
- [`Assets/MotoVerse/Scripts/Input/MobileTouchInputMath.cs`](../../Assets/MotoVerse/Scripts/Input/MobileTouchInputMath.cs)
- [`Assets/MotoVerse/Scripts/Input/MobileTouchInputProvider.cs`](../../Assets/MotoVerse/Scripts/Input/MobileTouchInputProvider.cs)

---

## 1. HUD Clearance & Screen Zone Architecture (`MobileLandscape`)

Per Agent B's [`HUD_RESPONSIVE_SPEC.md`](HUD_RESPONSIVE_SPEC.md), in `.layout-mobile-landscape`:
- `hud-root` applies `padding: 12px 20%;`
- `telemetry-cluster` is `220px` wide, centered at the bottom (`left: 50%; translate: -50% 0; bottom: 12px`).
- All non-interactive HUD elements use `picking-mode="Ignore"`.

Accordingly, `MobileTouchInputProvider` partitions the screen into **outer 20% edge touch zones** so thumb controls never overlap the bottom-center HUD:

```
+--------------------+----------------------------------------+--------------------+
|   LEFT 20% ZONE    |           CENTER 60% CLEAR             |   RIGHT 20% ZONE   |
|  [0.00 .. 0.20]    |            [0.20 .. 0.80]              |   [0.80 .. 1.00]   |
|                    |                                        |                    |
|  Thumb-Steer Pad   |          Unobstructed Viewport         |  Upper: Throttle   |
|  (or Tilt Active)  |                                        |  Lower: Front/Rear |
|                    |        +----------------------+        |  Brake + Shift Up  |
|  Lower: Shift Down |        |  telemetry-cluster   |        |                    |
+--------------------+--------+----------------------+--------+--------------------+
```

### Normalized Screen-Space Zone Rules
- **Left Edge Zone:** `normalizedX <= 0.20f`
  - **Virtual Thumb-Steer:** Horizontal drag delta relative to touch-down anchor (`steerRangeNormalized = 0.08f` of screen width -> `[-1, 1]`), shaped with deadzone and exponent.
  - **Bottom-Left Sub-zone (`normalizedY <= 0.25f`):** Optional `ShiftDown` tap trigger.
- **Right Edge Zone:** `normalizedX >= 0.80f`
  - **Throttle Sub-zone (`normalizedY >= 0.40f`):** Vertical drag/position mapped to `[0, 1]` throttle.
  - **Brake Sub-zone (`normalizedY < 0.40f`):** Split into `FrontBrake` (`normalizedX >= 0.90f`) and `RearBrake` (`0.80f <= normalizedX < 0.90f`), or unified braking when `AssistPreset.UnifiedBraking` is active.
  - **Top-Right Sub-zone (`normalizedY >= 0.82f`):** `ShiftUp` tap trigger.

---

## 2. IMU / Gyroscope Tilt Steering Pipeline

When tilt steering is enabled (`useTiltSteering = true`), `MobileTouchInputProvider` reads `Accelerometer.current` (or `GravitySensor.current` when available) and routes the lateral tilt axis through `MobileTouchInputMath`:

1. **Calibration Offset:** `calibratedTilt = rawTilt - neutralTiltOffset` (defaults to `0f` landscape flat; user can recenter via `RecalibrateTilt()`).
2. **Deadzone & Clamping:**
   - Tilt angle / normalized gravity component inside `[-tiltDeadzone, +tiltDeadzone]` (default `0.06f`) outputs `0f`.
   - Values outside deadzone are remapped to `[-1, 1]` at `±maxTiltNormalized` (default `0.55f`, ~33° roll) and clamped to `[-1, 1]`.
3. **Exponential Low-Pass Smoothing:**
   - Frame-rate independent smoothing `alpha = 1 - exp(-dt / max(smoothingTime, 0.001f))` prevents IMU jitter from destabilizing `CountersteerMath` in `MotoVerse.Physics`.
4. **Speed Attenuation:**
   - Reuses `InputShapingMath.ComputeSpeedAttenuation(...)` so high-speed steering authority scales cleanly with motorcycle velocity.
5. **Thumb-Steer Override:**
   - If the player actively touches the Left 20% Thumb-Steer zone while tilt is enabled, thumb-steer takes priority for that frame so players can always make emergency corrections.

---

## 3. Zero-GC Contract (`IInputService`)

`MobileTouchInputProvider : MonoBehaviour, IInputService` guarantees **0 B of managed heap allocations per frame** during `Sample(float deltaTime)`:
- Uses `UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches` indexed via a plain `for (int i = 0; i < touches.Count; i++)` loop (no `foreach` enumerator boxing, no LINQ, no closures).
- Stores touch-down anchor coordinates in primitive `float` / `int` fields (tracking primary left-zone `fingerId` and right-zone `fingerId` without `Dictionary` or `List` allocations).
- `MobileTouchInputMath` consists exclusively of `public static` pure math methods returning value types (`float`, `bool`, `BikeControlFrame`).

---

## 4. Android Build & Input System Integration

- `EnhancedTouchSupport.Enable()` is called in `OnEnable()` and `EnhancedTouchSupport.Disable()` in `OnDisable()`.
- Sensors (`Accelerometer.current`, `GravitySensor.current`) are enabled via `InputSystem.EnableDevice(...)` only when `useTiltSteering` is active and non-null, avoiding battery drain when disabled.
- `PlatformBuildPipeline.BuildAndroidPrototype()` targets `AndroidArchitecture.ARM64`, `ScriptingImplementation.IL2CPP`, and `GraphicsDeviceType.Vulkan` (with OpenGLES3 fallback configured in player settings).
