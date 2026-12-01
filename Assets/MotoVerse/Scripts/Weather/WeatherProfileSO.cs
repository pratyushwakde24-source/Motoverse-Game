using Unity.Mathematics;
using UnityEngine;

namespace MotoVerse.Weather
{
    /// <summary>
    /// Data-driven weather tuning parameters for MOTO-VERSE.
    /// </summary>
    [CreateAssetMenu(fileName = "WeatherProfile", menuName = "MotoVerse/Weather/Weather Profile")]
    public sealed class WeatherProfileSO : ScriptableObject
    {
        [Header("Condition & Precipitation")]
        [SerializeField] private WeatherConditionId defaultCondition = WeatherConditionId.Clear;
        [Range(0f, 1f)] [SerializeField] private float targetRainIntensity01 = 0f;
        [Range(0f, 1f)] [SerializeField] private float initialWetness01 = 0f;
        [Min(0f)] [SerializeField] private float wettingRatePerSec = 0.08f;
        [Min(0f)] [SerializeField] private float dryingRatePerSec = 0.02f;

        [Header("Surface Grip & Puddles")]
        [Range(0.55f, 1f)] [SerializeField] private float minWetTireGripMultiplier = 0.68f;
        [Range(0.05f, 0.95f)] [SerializeField] private float puddleOnsetWetness = 0.35f;

        [Header("Wind")]
        [SerializeField] private float3 baseWindVectorMs = new float3(3.0f, 0.0f, 1.0f);
        [Min(0f)] [SerializeField] private float windGustAmplitudeMs = 2.5f;
        [Min(0f)] [SerializeField] private float windGustFrequencyHz = 0.18f;

        [Header("Lighting & Atmosphere")]
        [Range(0f, 24f)] [SerializeField] private float defaultTimeOfDayHours = 14.0f;
        [Min(0f)] [SerializeField] private float maxSunIntensity = 2.0f;
        [Range(0f, 0.1f)] [SerializeField] private float baseFogDensity = 0.002f;
        [Range(0f, 0.2f)] [SerializeField] private float rainFogBoost = 0.025f;

        public WeatherConditionId DefaultCondition => defaultCondition;
        public float TargetRainIntensity01 => targetRainIntensity01;
        public float InitialWetness01 => initialWetness01;
        public float WettingRatePerSec => wettingRatePerSec;
        public float DryingRatePerSec => dryingRatePerSec;
        public float MinWetTireGripMultiplier => minWetTireGripMultiplier;
        public float PuddleOnsetWetness => puddleOnsetWetness;
        public float3 BaseWindVectorMs => baseWindVectorMs;
        public float WindGustAmplitudeMs => windGustAmplitudeMs;
        public float WindGustFrequencyHz => windGustFrequencyHz;
        public float DefaultTimeOfDayHours => defaultTimeOfDayHours;
        public float MaxSunIntensity => maxSunIntensity;
        public float BaseFogDensity => baseFogDensity;
        public float RainFogBoost => rainFogBoost;
    }
}
