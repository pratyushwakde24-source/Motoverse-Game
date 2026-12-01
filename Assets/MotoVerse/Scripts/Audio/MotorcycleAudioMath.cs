using Unity.Mathematics;

namespace MotoVerse.Audio
{
    /// <summary>
    /// Pure deterministic motorcycle audio synthesis math (0 B GC).
    /// Computes 4-band engine harmonic weights &amp; pitch, wind noise gain, tyre scrub gain, and wet spray gain.
    /// </summary>
    public static class MotorcycleAudioMath
    {
        private const float HalfPi = math.PI * 0.5f;

        /// <summary>
        /// Normalizes instantaneous RPM into [0, 1] between idleRpm and redlineRpm.
        /// </summary>
        public static float ComputeRpmNormalized(float engineRpm, float idleRpm, float redlineRpm)
        {
            float safeRpm = math.isfinite(engineRpm) ? engineRpm : idleRpm;
            float span = math.max(redlineRpm - idleRpm, 1.0f);
            return math.saturate((safeRpm - idleRpm) / span);
        }

        /// <summary>
        /// Computes raised-cosine blend weight for a single RPM harmonic band.
        /// </summary>
        public static float ComputeBandWeight(float rpmNormalized, float bandCenter01, float bandHalfWidth01)
        {
            float halfWidth = math.max(bandHalfWidth01, 0.01f);
            float d = math.saturate(math.abs(math.saturate(rpmNormalized) - bandCenter01) / halfWidth);
            return 0.5f * (1.0f + math.cos(math.PI * d));
        }

        /// <summary>
        /// Computes pitch multiplier for an RPM band relative to its recorded anchor RPM.
        /// </summary>
        public static float ComputeBandPitch(
            float engineRpm,
            float bandAnchorRpm,
            float minPitch = 0.50f,
            float maxPitch = 2.20f)
        {
            float safeRpm = math.isfinite(engineRpm) ? math.max(engineRpm, 0.0f) : 0.0f;
            float safeAnchor = math.max(bandAnchorRpm, 100.0f);
            return math.clamp(safeRpm / safeAnchor, minPitch, maxPitch);
        }

        /// <summary>
        /// Computes equal-power On-Load and Off-Load crossfade gains (g_on^2 + g_off^2 == 1).
        /// </summary>
        public static void ComputeLoadCrossfade(float throttleLoad01, out float onLoadGain, out float offLoadGain)
        {
            float load = math.saturate(throttleLoad01);
            float angle = load * HalfPi;
            onLoadGain = math.sin(angle);
            offLoadGain = math.cos(angle);
        }

        /// <summary>
        /// Computes smoothed throttle load using asymmetric attack/decay time constants.
        /// </summary>
        public static float SmoothThrottleLoad(
            float currentLoad,
            float targetLoad,
            float tauUpS,
            float tauDownS,
            float dt)
        {
            float target = math.saturate(targetLoad);
            float clampedDt = math.clamp(dt, 0.0f, 0.05f);
            float tau = target >= currentLoad ? math.max(tauUpS, 0.001f) : math.max(tauDownS, 0.001f);
            float alpha = 1.0f - math.exp(-clampedDt / tau);
            return currentLoad + (target - currentLoad) * alpha;
        }

        /// <summary>
        /// Computes aerodynamic wind noise gain from bike speed and rider tuck factor.
        /// </summary>
        public static float ComputeWindNoiseGain(
            float speedMs,
            float tuckFactor01,
            float windMinSpeedMs = 8.0f,
            float windMaxSpeedMs = 75.0f,
            float gamma = 1.6f,
            float tuckAttenuation = 0.40f)
        {
            float span = math.max(windMaxSpeedMs - windMinSpeedMs, 1.0f);
            float vNorm = math.saturate((math.abs(speedMs) - windMinSpeedMs) / span);
            float baseGain = math.pow(vNorm, math.max(gamma, 0.1f));
            float tuckScale = 1.0f - math.saturate(tuckAttenuation) * math.saturate(tuckFactor01);
            return math.saturate(baseGain * tuckScale);
        }

        /// <summary>
        /// Computes dry tyre scrub gain from rear slip ratio, rear slip angle, speed, and road wetness.
        /// </summary>
        public static float ComputeTyreScrubGain(
            float slipRatioRear,
            float slipAngleRearRad,
            float roadWetness01,
            float speedMs,
            float slipRatioRef = 0.12f,
            float slipAngleRefRad = 0.18f,
            float scrubThreshold = 0.30f)
        {
            float sLong = math.abs(slipRatioRear) / math.max(slipRatioRef, 0.05f);
            float sLat = math.abs(slipAngleRearRad) / math.max(slipAngleRefRad, 0.05f);
            float combinedSlip = math.clamp(math.sqrt(sLong * sLong + sLat * sLat), 0.0f, 1.5f);

            float speedWeight = math.smoothstep(2.0f, 12.0f, math.abs(speedMs));
            float slipWeight = math.smoothstep(math.clamp(scrubThreshold, 0.05f, 0.95f), 1.0f, combinedSlip);
            float dryWeight = 1.0f - math.smoothstep(0.15f, 0.65f, math.saturate(roadWetness01));

            return math.saturate(speedWeight * slipWeight * dryWeight);
        }

        /// <summary>
        /// Computes wet road spray hiss gain from road wetness and longitudinal speed.
        /// </summary>
        public static float ComputeWetSprayGain(
            float roadWetness01,
            float speedMs,
            float minSpeedMs = 3.0f,
            float fullSpeedMs = 35.0f)
        {
            float speedWeight = math.smoothstep(minSpeedMs, math.max(fullSpeedMs, minSpeedMs + 0.5f), math.abs(speedMs));
            float wetWeight = math.smoothstep(0.10f, 0.85f, math.saturate(roadWetness01));
            return math.saturate(speedWeight * wetWeight);
        }

        /// <summary>
        /// Converts linear [0..1] amplitude to decibels for AudioMixer exposed parameters.
        /// </summary>
        public static float LinearToDecibels(float linear01)
        {
            return math.log10(math.max(linear01, 0.0001f)) * 20.0f;
        }
    }
}
