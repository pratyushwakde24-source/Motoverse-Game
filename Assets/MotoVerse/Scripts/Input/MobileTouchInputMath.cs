using MotoVerse.Contracts;
using Unity.Mathematics;

namespace MotoVerse.Input
{
    /// <summary>
    /// Pure, zero-GC mobile touch and IMU/gyro tilt input math in <c>MotoVerse.Input</c>.
    /// Aligns with Agent B's <c>MobileLandscape</c> 20% left/right edge touch zones so the
    /// bottom-center telemetry cluster remains unobstructed.
    /// </summary>
    public static class MobileTouchInputMath
    {
        public const float LeftEdgeZoneMaxX = 0.20f;
        public const float RightEdgeZoneMinX = 0.80f;
        public const float RightThrottleMinY = 0.40f;
        public const float RightShiftUpMinY = 0.82f;
        public const float LeftShiftDownMaxY = 0.25f;

        public static float NormalizeScreenCoord(float pixelCoord, float screenExtent)
        {
            if (screenExtent <= 0.0f)
            {
                return 0.0f;
            }

            return math.saturate(pixelCoord / screenExtent);
        }

        public static bool IsInLeftEdgeZone(float normalizedX)
        {
            return normalizedX >= 0.0f && normalizedX <= LeftEdgeZoneMaxX;
        }

        public static bool IsInRightEdgeZone(float normalizedX)
        {
            return normalizedX >= RightEdgeZoneMinX && normalizedX <= 1.0f;
        }

        /// <summary>
        /// Maps a raw lateral IMU/gravity tilt reading to normalized steering <c>[-1, 1]</c>
        /// with calibration offset, deadzone, clamping, and response exponent.
        /// </summary>
        public static float ComputeTiltSteer(
            float rawTilt,
            float neutralOffset,
            float deadzone,
            float maxTiltNormalized,
            float exponent)
        {
            float dz = math.clamp(deadzone, 0.0f, 0.45f);
            float maxTilt = math.max(maxTiltNormalized, dz + 0.05f);
            float calibrated = rawTilt - neutralOffset;
            float absVal = math.abs(calibrated);

            if (absVal <= dz)
            {
                return 0.0f;
            }

            float normalized = math.saturate((absVal - dz) / (maxTilt - dz));
            float curved = math.pow(normalized, math.max(exponent, 1.0f));
            return math.clamp(math.sign(calibrated) * curved, -1.0f, 1.0f);
        }

        /// <summary>
        /// Frame-rate independent exponential low-pass filter for IMU tilt steering.
        /// </summary>
        public static float SmoothTiltSteer(
            float currentSmoothed,
            float targetTiltSteer,
            float smoothingTimeSec,
            float deltaTime)
        {
            float clampedDt = math.clamp(deltaTime, 0.0f, 0.05f);
            if (smoothingTimeSec <= 0.0001f)
            {
                return math.clamp(targetTiltSteer, -1.0f, 1.0f);
            }

            float alpha = 1.0f - math.exp(-clampedDt / smoothingTimeSec);
            return math.clamp(math.lerp(currentSmoothed, targetTiltSteer, alpha), -1.0f, 1.0f);
        }

        /// <summary>
        /// Maps virtual thumb-steer horizontal drag delta (in normalized screen X) to <c>[-1, 1]</c>.
        /// </summary>
        public static float ComputeThumbSteer(
            float currentNormalizedX,
            float anchorNormalizedX,
            float maxTravelNormalizedX,
            float deadzone,
            float exponent)
        {
            float travel = math.max(maxTravelNormalizedX, 0.01f);
            float raw = math.clamp((currentNormalizedX - anchorNormalizedX) / travel, -1.0f, 1.0f);
            return InputShapingMath.ShapeAnalogSteer(raw, deadzone, exponent, 1.0f);
        }

        /// <summary>
        /// Maps a normalized vertical touch position within <c>[minY, maxY]</c> to <c>[0, 1]</c>.
        /// </summary>
        public static float ComputeTouchAxis01(float normalizedY, float minY, float maxY)
        {
            float span = math.max(maxY - minY, 0.01f);
            return math.saturate((normalizedY - minY) / span);
        }

        /// <summary>
        /// Combines shaped steer, throttle, and brake axes with <see cref="AssistPreset"/> rules
        /// into an immutable <see cref="BikeControlFrame"/> without heap allocations.
        /// </summary>
        public static BikeControlFrame BuildControlFrame(
            float steer,
            float throttle01,
            float frontBrake01,
            float rearBrake01,
            float speedAttenuation,
            in AssistPreset assistPreset,
            float unifiedRearBrakeRatio,
            bool shiftUp = false,
            bool shiftDown = false,
            bool tuck = false,
            bool cameraToggle = false,
            bool lookBack = false,
            bool respawnReset = false)
        {
            float shapedSteer = math.clamp(steer * math.saturate(speedAttenuation), -1.0f, 1.0f);
            float shapedThrottle = math.saturate(throttle01);
            float shapedFrontBrake = math.saturate(frontBrake01);
            float shapedRearBrake = math.saturate(rearBrake01);

            if (assistPreset.UnifiedBraking && shapedFrontBrake > 0.0f)
            {
                shapedRearBrake = math.max(shapedRearBrake, shapedFrontBrake * math.saturate(unifiedRearBrakeRatio));
            }

            return new BikeControlFrame(
                steer: shapedSteer,
                throttle: shapedThrottle,
                frontBrake: shapedFrontBrake,
                rearBrake: shapedRearBrake,
                clutch: 0.0f,
                shiftUp: shiftUp,
                shiftDown: shiftDown,
                tuck: tuck,
                cameraToggle: cameraToggle,
                lookBack: lookBack,
                respawnReset: respawnReset);
        }
    }
}
