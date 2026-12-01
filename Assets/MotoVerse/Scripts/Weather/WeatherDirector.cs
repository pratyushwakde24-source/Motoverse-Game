using MotoVerse.Contracts;
using Unity.Mathematics;
using UnityEngine;

namespace MotoVerse.Weather
{
    /// <summary>
    /// Runtime weather director implementing <see cref="ISurfaceConditionProvider"/> and driving
    /// URP shader globals (_MotoWetness01, _MotoPuddleIntensity, _WorldWetness) with zero per-frame GC.
    /// </summary>
    public sealed class WeatherDirector : MonoBehaviour, ISurfaceConditionProvider
    {
        public static readonly int MotoWetness01ShaderId = Shader.PropertyToID("_MotoWetness01");
        public static readonly int MotoPuddleIntensityShaderId = Shader.PropertyToID("_MotoPuddleIntensity");
        public static readonly int WorldWetnessShaderId = Shader.PropertyToID("_WorldWetness");

        [Header("Configuration")]
        [SerializeField] private WeatherProfileSO activeProfile;

        [Header("Runtime Overrides")]
        [SerializeField] private WeatherConditionId condition = WeatherConditionId.Clear;
        [Range(0f, 24f)] [SerializeField] private float timeOfDayHours = 14.0f;
        [Range(0f, 1f)] [SerializeField] private float rainIntensity01 = 0f;
        [Range(0f, 1f)] [SerializeField] private float roadWetness01 = 0f;

        private float _elapsedTimeSeconds;
        private float3 _windBaseMs = new float3(3.0f, 0.0f, 1.0f);
        private float _gustAmplitudeMs = 2.5f;
        private float _gustFrequencyHz = 0.18f;
        private float _wettingRate = 0.08f;
        private float _dryingRate = 0.02f;
        private float _minWetGrip = 0.68f;
        private float _puddleOnset = 0.35f;
        private float _maxSunIntensity = 2.0f;
        private float _baseFogDensity = 0.002f;
        private float _rainFogBoost = 0.025f;

        private WeatherTelemetryState _currentState;

        public WeatherTelemetryState CurrentState => _currentState;
        public float RoadWetness01 => _currentState.RoadWetness01;

        private void Awake()
        {
            ApplyProfile(activeProfile);
            PushShaderGlobals();
        }

        private void Update()
        {
            StepSimulation(Time.deltaTime, timeOfDayHours);
        }

        /// <summary>
        /// Applies a WeatherProfileSO without allocating memory.
        /// </summary>
        public void ApplyProfile(WeatherProfileSO profile)
        {
            if (profile == null)
            {
                _currentState = WeatherStateMath.EvaluateState(
                    condition,
                    timeOfDayHours,
                    rainIntensity01,
                    roadWetness01,
                    _minWetGrip,
                    _puddleOnset,
                    _windBaseMs,
                    _gustAmplitudeMs,
                    _gustFrequencyHz,
                    _elapsedTimeSeconds,
                    _maxSunIntensity,
                    _baseFogDensity,
                    _rainFogBoost);
                return;
            }

            activeProfile = profile;
            condition = profile.DefaultCondition;
            timeOfDayHours = profile.DefaultTimeOfDayHours;
            rainIntensity01 = profile.TargetRainIntensity01;
            roadWetness01 = profile.InitialWetness01;
            _wettingRate = profile.WettingRatePerSec;
            _dryingRate = profile.DryingRatePerSec;
            _minWetGrip = profile.MinWetTireGripMultiplier;
            _puddleOnset = profile.PuddleOnsetWetness;
            _windBaseMs = profile.BaseWindVectorMs;
            _gustAmplitudeMs = profile.WindGustAmplitudeMs;
            _gustFrequencyHz = profile.WindGustFrequencyHz;
            _maxSunIntensity = profile.MaxSunIntensity;
            _baseFogDensity = profile.BaseFogDensity;
            _rainFogBoost = profile.RainFogBoost;

            _currentState = WeatherStateMath.EvaluateState(
                condition,
                timeOfDayHours,
                rainIntensity01,
                roadWetness01,
                _minWetGrip,
                _puddleOnset,
                _windBaseMs,
                _gustAmplitudeMs,
                _gustFrequencyHz,
                _elapsedTimeSeconds,
                _maxSunIntensity,
                _baseFogDensity,
                _rainFogBoost);
        }

        /// <summary>
        /// Advances weather simulation deterministically (callable from EditMode tests or Update).
        /// </summary>
        public void StepSimulation(float dt, float currentTimeOfDayHours)
        {
            _elapsedTimeSeconds += math.max(0.0f, dt);
            timeOfDayHours = currentTimeOfDayHours;

            roadWetness01 = WeatherStateMath.ComputeRoadWetness01(
                roadWetness01,
                rainIntensity01,
                _wettingRate,
                _dryingRate,
                dt);

            _currentState = WeatherStateMath.EvaluateState(
                condition,
                timeOfDayHours,
                rainIntensity01,
                roadWetness01,
                _minWetGrip,
                _puddleOnset,
                _windBaseMs,
                _gustAmplitudeMs,
                _gustFrequencyHz,
                _elapsedTimeSeconds,
                _maxSunIntensity,
                _baseFogDensity,
                _rainFogBoost);

            PushShaderGlobals();
        }

        public float3 GetWindAtPosition(float3 worldPos)
        {
            return WeatherStateMath.ComputeWindGustVector(
                _windBaseMs,
                _gustAmplitudeMs,
                _gustFrequencyHz,
                _elapsedTimeSeconds,
                worldPos);
        }

        public void SetConditions(float newRoadWetness01, float3 windVector)
        {
            roadWetness01 = math.saturate(newRoadWetness01);
            _windBaseMs = windVector;

            _currentState = WeatherStateMath.EvaluateState(
                condition,
                timeOfDayHours,
                rainIntensity01,
                roadWetness01,
                _minWetGrip,
                _puddleOnset,
                _windBaseMs,
                _gustAmplitudeMs,
                _gustFrequencyHz,
                _elapsedTimeSeconds,
                _maxSunIntensity,
                _baseFogDensity,
                _rainFogBoost);

            PushShaderGlobals();
        }

        public void SetRainIntensity(float newRainIntensity01, WeatherConditionId newCondition)
        {
            rainIntensity01 = math.saturate(newRainIntensity01);
            condition = newCondition;
        }

        private void PushShaderGlobals()
        {
            Shader.SetGlobalFloat(MotoWetness01ShaderId, _currentState.RoadWetness01);
            Shader.SetGlobalFloat(MotoPuddleIntensityShaderId, _currentState.PuddleDensity01);
            Shader.SetGlobalFloat(WorldWetnessShaderId, _currentState.RoadWetness01);
        }
    }
}
