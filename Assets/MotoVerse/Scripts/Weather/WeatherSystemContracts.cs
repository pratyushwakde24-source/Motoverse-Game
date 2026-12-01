using System;
using Unity.Mathematics;

namespace MotoVerse.Weather
{
    /// <summary>
    /// High-level weather presets supported by MOTO-VERSE.
    /// </summary>
    public enum WeatherConditionId : byte
    {
        Clear = 0,
        Overcast = 1,
        LightRain = 2,
        HeavyRain = 3,
        NightRain = 4
    }

    /// <summary>
    /// Immutable, blittable per-tick weather telemetry state (0 B GC).
    /// </summary>
    public readonly struct WeatherTelemetryState
    {
        public readonly WeatherConditionId Condition;
        public readonly float TimeOfDayHours;
        public readonly float RainIntensity01;
        public readonly float RoadWetness01;
        public readonly float TireGripMultiplier;
        public readonly float PuddleDensity01;
        public readonly float3 WindVectorMs;
        public readonly float SunElevationDeg;
        public readonly float SunIntensity;
        public readonly float FogDensity;

        public WeatherTelemetryState(
            WeatherConditionId condition,
            float timeOfDayHours,
            float rainIntensity01,
            float roadWetness01,
            float tireGripMultiplier,
            float puddleDensity01,
            float3 windVectorMs,
            float sunElevationDeg,
            float sunIntensity,
            float fogDensity)
        {
            Condition = condition;
            TimeOfDayHours = timeOfDayHours;
            RainIntensity01 = rainIntensity01;
            RoadWetness01 = roadWetness01;
            TireGripMultiplier = tireGripMultiplier;
            PuddleDensity01 = puddleDensity01;
            WindVectorMs = windVectorMs;
            SunElevationDeg = sunElevationDeg;
            SunIntensity = sunIntensity;
            FogDensity = fogDensity;
        }
    }
}
