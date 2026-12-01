using Unity.Mathematics;

namespace MotoVerse.Weather
{
    /// <summary>
    /// Pure deterministic weather mathematics (0 B GC).
    /// Computes road wetness, dynamic tire grip, puddle density, wind gusts, sun elevation/intensity, and fog density.
    /// </summary>
    public static class WeatherStateMath
    {
        private const float TwoPi = math.PI * 2.0f;

        /// <summary>
        /// Integrates normalized road wetness over dt given current rain intensity, wetting rate, and drying rate.
        /// </summary>
        public static float ComputeRoadWetness01(
            float currentWetness01,
            float rainIntensity01,
            float wettingRatePerSec,
            float dryingRatePerSec,
            float dt)
        {
            float clampedDt = math.clamp(dt, 0.0f, 0.10f);
            float rain = math.saturate(rainIntensity01);
            float wetRate = math.max(0.0f, wettingRatePerSec);
            float dryRate = math.max(0.0f, dryingRatePerSec);

            float delta = (wetRate * rain - dryRate * (1.0f - rain)) * clampedDt;
            return math.saturate(currentWetness01 + delta);
        }

        /// <summary>
        /// Computes dynamic tire grip multiplier from road wetness (ADR-009: 0.65x-0.78x on saturated asphalt).
        /// </summary>
        public static float ComputeTireGripMultiplier(float roadWetness01, float minWetGripMultiplier = 0.68f)
        {
            float wetMin = math.clamp(minWetGripMultiplier, 0.50f, 1.0f);
            float t = math.smoothstep(0.05f, 0.90f, math.saturate(roadWetness01));
            return math.lerp(1.0f, wetMin, t);
        }

        /// <summary>
        /// Computes standing puddle density from road wetness.
        /// </summary>
        public static float ComputePuddleDensity01(float roadWetness01, float puddleOnsetWetness = 0.35f)
        {
            float onset = math.clamp(puddleOnsetWetness, 0.05f, 0.95f);
            return math.smoothstep(onset, 1.0f, math.saturate(roadWetness01));
        }

        /// <summary>
        /// Computes deterministic spatial + temporal wind gust vector at a world position.
        /// </summary>
        public static float3 ComputeWindGustVector(
            float3 baseWindMs,
            float gustAmplitudeMs,
            float gustFrequencyHz,
            float timeSeconds,
            float3 worldPos)
        {
            float lenSq = math.lengthsq(baseWindMs);
            float3 windDir = lenSq > 1e-6f ? baseWindMs * math.rsqrt(lenSq) : new float3(1.0f, 0.0f, 0.0f);

            float freq = math.max(0.0f, gustFrequencyHz);
            float amp = math.max(0.0f, gustAmplitudeMs);
            float phaseA = TwoPi * freq * timeSeconds + 0.07f * worldPos.x + 0.05f * worldPos.z;
            float phaseB = TwoPi * freq * 1.73f * timeSeconds - 0.04f * worldPos.z;

            float gustWave = math.sin(phaseA) * 0.65f + math.cos(phaseB) * 0.35f;
            return baseWindMs + windDir * (amp * gustWave);
        }

        /// <summary>
        /// Computes sun elevation (deg), sun intensity, and atmospheric fog density from time of day and rain intensity.
        /// </summary>
        public static void ComputeSunAndFog(
            float timeOfDayHours,
            float rainIntensity01,
            float maxSunIntensity,
            float baseFogDensity,
            float rainFogBoost,
            out float sunElevationDeg,
            out float sunIntensity,
            out float fogDensity)
        {
            float wrappedHours = math.fmod(math.max(0.0f, timeOfDayHours), 24.0f);
            float solarPhase = ((wrappedHours - 6.0f) / 24.0f) * TwoPi;
            sunElevationDeg = math.clamp(math.sin(solarPhase) * 75.0f, -90.0f, 90.0f);

            float rain = math.saturate(rainIntensity01);
            float daylight01 = math.smoothstep(-5.0f, 20.0f, sunElevationDeg);
            sunIntensity = math.max(0.0f, maxSunIntensity) * daylight01 * (1.0f - 0.72f * rain);
            fogDensity = math.saturate(math.max(0.0f, baseFogDensity) + math.max(0.0f, rainFogBoost) * rain);
        }

        /// <summary>
        /// Evaluates a complete WeatherTelemetryState snapshot with zero allocations.
        /// </summary>
        public static WeatherTelemetryState EvaluateState(
            WeatherConditionId condition,
            float timeOfDayHours,
            float rainIntensity01,
            float roadWetness01,
            float minWetGripMultiplier,
            float puddleOnsetWetness,
            float3 baseWindMs,
            float gustAmplitudeMs,
            float gustFrequencyHz,
            float timeSeconds,
            float maxSunIntensity,
            float baseFogDensity,
            float rainFogBoost)
        {
            float wetness = math.saturate(roadWetness01);
            float rain = math.saturate(rainIntensity01);
            float grip = ComputeTireGripMultiplier(wetness, minWetGripMultiplier);
            float puddles = ComputePuddleDensity01(wetness, puddleOnsetWetness);
            float3 wind = ComputeWindGustVector(baseWindMs, gustAmplitudeMs, gustFrequencyHz, timeSeconds, float3.zero);

            ComputeSunAndFog(
                timeOfDayHours,
                rain,
                maxSunIntensity,
                baseFogDensity,
                rainFogBoost,
                out float sunElev,
                out float sunInt,
                out float fog);

            return new WeatherTelemetryState(
                condition,
                math.fmod(math.max(0.0f, timeOfDayHours), 24.0f),
                rain,
                wetness,
                grip,
                puddles,
                wind,
                sunElev,
                sunInt,
                fog);
        }
    }
}
