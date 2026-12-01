using System;
using MotoVerse.Audio;
using MotoVerse.Contracts;
using MotoVerse.Traffic;
using MotoVerse.Weather;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MotoVerse.Tests.EditMode
{
    public sealed class AgentF_WorldSystemsTests
    {
        [Test]
        public void WeatherStateMath_WetnessGripAndPuddles_BehaveDeterministically()
        {
            float wet = WeatherStateMath.ComputeRoadWetness01(0.20f, 1.0f, 0.10f, 0.02f, 0.10f);
            Assert.AreEqual(0.21f, wet, 1e-4f);

            float dry = WeatherStateMath.ComputeRoadWetness01(0.20f, 0.0f, 0.10f, 0.05f, 0.10f);
            Assert.AreEqual(0.195f, dry, 1e-4f);

            float dryGrip = WeatherStateMath.ComputeTireGripMultiplier(0.0f, 0.68f);
            float wetGrip = WeatherStateMath.ComputeTireGripMultiplier(1.0f, 0.68f);
            Assert.AreEqual(1.0f, dryGrip, 1e-4f);
            Assert.AreEqual(0.68f, wetGrip, 1e-4f);

            Assert.AreEqual(0.0f, WeatherStateMath.ComputePuddleDensity01(0.30f, 0.35f), 1e-4f);
            Assert.AreEqual(1.0f, WeatherStateMath.ComputePuddleDensity01(1.0f, 0.35f), 1e-4f);
        }

        [Test]
        public void WeatherStateMath_SunAndFog_RespondToTimeOfDayAndRain()
        {
            WeatherStateMath.ComputeSunAndFog(12.0f, 0.0f, 2.0f, 0.002f, 0.025f,
                out float noonElev, out float noonSun, out float dryFog);
            Assert.AreEqual(75.0f, noonElev, 1e-3f);
            Assert.AreEqual(2.0f, noonSun, 1e-3f);
            Assert.AreEqual(0.002f, dryFog, 1e-5f);

            WeatherStateMath.ComputeSunAndFog(0.0f, 1.0f, 2.0f, 0.002f, 0.025f,
                out float nightElev, out float nightSun, out float rainFog);
            Assert.Less(nightElev, 0.0f);
            Assert.AreEqual(0.0f, nightSun, 1e-4f);
            Assert.AreEqual(0.027f, rainFog, 1e-5f);
        }

        [Test]
        public void WeatherDirector_ImplementsISurfaceConditionProvider_AndSetsShaderGlobals()
        {
            var go = new GameObject("WeatherDirector_Test");
            try
            {
                var director = go.AddComponent<WeatherDirector>();
                ISurfaceConditionProvider provider = director;

                provider.SetConditions(0.85f, new float3(5.0f, 0.0f, -2.0f));
                Assert.AreEqual(0.85f, provider.RoadWetness01, 1e-4f);
                Assert.AreEqual(0.85f, Shader.GetGlobalFloat(WeatherDirector.MotoWetness01ShaderId), 1e-4f);
                Assert.Greater(Shader.GetGlobalFloat(WeatherDirector.MotoPuddleIntensityShaderId), 0.5f);

                float3 wind = provider.GetWindAtPosition(new float3(10f, 0f, 20f));
                Assert.IsTrue(math.all(math.isfinite(wind)));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void TrafficSpatialGridMath_HashingIdmLaneChangeAndLod_AreValid()
        {
            int2 c1 = TrafficSpatialGridMath.ComputeCellCoords(new float3(12f, 0f, -5f), 25f);
            int2 c2 = TrafficSpatialGridMath.ComputeCellCoords(new float3(30f, 0f, -5f), 25f);
            Assert.AreNotEqual(c1, c2);
            Assert.AreNotEqual(TrafficSpatialGridMath.ComputeCellHash(c1), TrafficSpatialGridMath.ComputeCellHash(c2));

            float freeAccel = TrafficSpatialGridMath.ComputeIdmAcceleration(
                10f, 20f, 200f, 0f, 2.5f, 1.5f, 2.2f, 3.5f);
            Assert.Greater(freeAccel, 0.5f);

            float brakeAccel = TrafficSpatialGridMath.ComputeIdmAcceleration(
                25f, 20f, 6.0f, 10.0f, 2.5f, 1.5f, 2.2f, 3.5f);
            Assert.Less(brakeAccel, -2.0f);

            Assert.IsTrue(TrafficSpatialGridMath.HasSafeLaneChangeClearance(20f, 15f, 20f, 19f, 21f, 6f, 6f, 1.2f));
            Assert.IsFalse(TrafficSpatialGridMath.HasSafeLaneChangeClearance(3f, 15f, 20f, 19f, 21f, 6f, 6f, 1.2f));

            Assert.AreEqual(TrafficLodTier.Kinematic3D, TrafficSpatialGridMath.EvaluateLodTier(150f * 150f));
            Assert.AreEqual(TrafficLodTier.Simplified, TrafficSpatialGridMath.EvaluateLodTier(200f * 200f));
            Assert.AreEqual(TrafficLodTier.Culled, TrafficSpatialGridMath.EvaluateLodTier(351f * 351f));
        }

        [Test]
        public void MotorcycleAudioMath_EngineCrossfadeWindScrubAndSpray_MatchSpec()
        {
            float rpmNorm = MotorcycleAudioMath.ComputeRpmNormalized(9000f, 1300f, 14500f);
            Assert.AreEqual(0.5833f, rpmNorm, 1e-3f);

            float weight = MotorcycleAudioMath.ComputeBandWeight(0.60f, 0.60f, 0.25f);
            Assert.AreEqual(1.0f, weight, 1e-4f);

            float pitch = MotorcycleAudioMath.ComputeBandPitch(9000f, 9000f);
            Assert.AreEqual(1.0f, pitch, 1e-4f);

            MotorcycleAudioMath.ComputeLoadCrossfade(0.65f, out float onLoad, out float offLoad);
            Assert.AreEqual(1.0f, onLoad * onLoad + offLoad * offLoad, 1e-4f);

            float windUpright = MotorcycleAudioMath.ComputeWindNoiseGain(55f, 0.0f);
            float windTucked = MotorcycleAudioMath.ComputeWindNoiseGain(55f, 1.0f);
            Assert.Greater(windUpright, windTucked);
            Assert.AreEqual(0.0f, MotorcycleAudioMath.ComputeWindNoiseGain(5.0f, 0.0f), 1e-4f);

            float dryScrub = MotorcycleAudioMath.ComputeTyreScrubGain(0.10f, 0.14f, 0.0f, 25f);
            float wetScrub = MotorcycleAudioMath.ComputeTyreScrubGain(0.10f, 0.14f, 0.90f, 25f);
            Assert.Greater(dryScrub, 0.90f);
            Assert.AreEqual(0.0f, wetScrub, 1e-4f);

            float wetSpray = MotorcycleAudioMath.ComputeWetSprayGain(0.90f, 30f);
            Assert.Greater(wetSpray, 0.85f);
        }

        [Test]
        public void WorldSystems_1000Frames_AllocateZeroBytesOnManagedHeap()
        {
            var weatherGo = new GameObject("Weather_GC_Test");
            var trafficGo = new GameObject("Traffic_GC_Test");
            var audioGo = new GameObject("Audio_GC_Test");

            try
            {
                var weather = weatherGo.AddComponent<WeatherDirector>();
                weather.SetRainIntensity(0.6f, WeatherConditionId.LightRain);

                var traffic = trafficGo.AddComponent<TrafficSimulationController>();
                traffic.InitializePool();
                for (int i = 0; i < 32; i++)
                {
                    traffic.SetAgentState(i, new TrafficAgentState
                    {
                        AgentId = i,
                        SplineIndex = 0,
                        LaneIndex = i % 2,
                        SplineDistanceM = i * 18f,
                        SpeedMs = 15f,
                        TargetSpeedMs = 20f,
                        VehicleLengthM = 4.5f,
                        WorldPosition = new float3(i * 10f, 0f, (i % 2) * 3.5f),
                        WorldRotation = quaternion.identity,
                        VehicleClass = TrafficVehicleClass.Sedan,
                        IsActive = 1
                    });
                }

                var audio = audioGo.AddComponent<MotorcycleAudioController>();
                audio.InitializeVoices();

                var snapshot = new BikeTelemetrySnapshot(
                    speedMs: 42f,
                    speedKmh: 151.2f,
                    engineRpm: 9800f,
                    rpmNormalized: 0.65f,
                    rpmRedline: 14500f,
                    gearIndex: 4,
                    leanAngleDeg: 28f,
                    targetLeanDeg: 28f,
                    pitchDeg: 0f,
                    yawRateRadS: 0.25f,
                    steerForkAngleDeg: 1.5f,
                    frontCompression01: 0.35f,
                    rearCompression01: 0.40f,
                    suspensionVelFront: 0.1f,
                    suspensionVelRear: 0.1f,
                    frontNormalForceN: 1200f,
                    rearNormalForceN: 1400f,
                    slipRatioRear: 0.07f,
                    slipAngleFrontRad: 0.05f,
                    slipAngleRearRad: 0.10f,
                    throttleLoad: 0.80f,
                    tuckFactor: 0.70f,
                    surfaceId: SurfaceTypeId.Asphalt,
                    absActive: false,
                    tcsActive: false,
                    ebsActive: false,
                    isWheelie: false,
                    isStoppie: false,
                    isGrounded: true,
                    isCrashed: false);

                float3 playerPos = new float3(50f, 0f, 0f);

                // Warm up JIT/caches
                for (int w = 0; w < 10; w++)
                {
                    weather.StepSimulation(0.016f, 14.0f);
                    weather.GetWindAtPosition(playerPos);
                    traffic.StepSimulation(0.016f, playerPos);
                    audio.EvaluateFrame(in snapshot, weather.RoadWetness01, 0.016f);
                }

                long beforeBytes = GC.GetAllocatedBytesForCurrentThread();
                for (int frame = 0; frame < 1000; frame++)
                {
                    weather.StepSimulation(0.016f, 14.0f);
                    weather.GetWindAtPosition(playerPos);
                    traffic.StepSimulation(0.016f, playerPos);
                    audio.EvaluateFrame(in snapshot, weather.RoadWetness01, 0.016f);
                }
                long afterBytes = GC.GetAllocatedBytesForCurrentThread();

                Assert.AreEqual(0L, afterBytes - beforeBytes,
                    $"Expected 0 B managed heap allocation across 1,000 frames, got {afterBytes - beforeBytes} B.");
            }
            finally
            {
                Object.DestroyImmediate(weatherGo);
                Object.DestroyImmediate(trafficGo);
                Object.DestroyImmediate(audioGo);
            }
        }
    }
}
