using System;
using MotoVerse.Contracts;
using MotoVerse.Input;
using MotoVerse.Physics;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine;

namespace MotoVerse.Tests.EditMode
{
    public class MotorcyclePhysicsMathTests
    {
        [Test]
        public void TireFriction_WetGripMultiplier_ReducesEffectiveMuProportionally()
        {
            // Arrange
            float dryMu = TireFrictionMath.ComputeEffectiveMu(1.05f, 1.0f, 0.0f, 0.74f, 0.25f, 22.0f, 15.0f);
            float wetMu = TireFrictionMath.ComputeEffectiveMu(1.05f, 1.0f, 1.0f, 0.74f, 0.25f, 22.0f, 15.0f);

            // Assert
            Assert.AreEqual(1.05f, dryMu, 0.001f);
            Assert.AreEqual(1.05f * 0.74f, wetMu, 0.001f);
        }

        [Test]
        public void TireFriction_FrictionEllipse_ClampsCombinedForceToPeak()
        {
            // Arrange
            float normalForce = 1400.0f;

            // Act
            TireFrictionMath.ComputeCombinedForces(
                normalForce, 25.0f, -8.0f, 105.0f, 0.31f, math.radians(25.0f),
                1.05f, 1.0f, 0.90f, 0.74f, 0.25f, 22.0f,
                1350.0f, 0.08f, 0.75f,
                12.5f, 1.65f, 0.65f,
                11.5f, 1.55f, 0.55f,
                out float fx, out float fy, out _, out _);

            float muEff = TireFrictionMath.ComputeEffectiveMu(1.05f, 1.0f, 0.90f, 0.74f, 0.25f, 22.0f, 25.0f);
            float fPeak = muEff * normalForce * math.pow(normalForce / 1350.0f, -0.08f);
            float combined = math.sqrt(fx * fx + fy * fy);

            // Assert
            Assert.LessOrEqual(combined, fPeak + 0.05f);
        }

        [Test]
        public void ElectronicAids_Abs_ReducesBrakeTorqueUnderLockupSlip()
        {
            // Arrange
            var assistSo = ScriptableObject.CreateInstance<StabilityAssistConfigSO>();
            var modulator = new ElectronicAidsModulator(assistSo);
            float drive = 0f;
            float frontBrake = 1500f;
            float rearBrake = 500f;

            // Act
            modulator.Modulate(
                AssistPreset.Standard, -0.25f, -0.22f, 0f, 0f, 1400f, 1000f,
                ref drive, ref frontBrake, ref rearBrake,
                out bool absActive, out _, out _);

            UnityEngine.Object.DestroyImmediate(assistSo);

            // Assert
            Assert.IsTrue(absActive);
            Assert.Less(frontBrake, 1500f);
            Assert.Less(rearBrake, 500f);
        }

        [Test]
        public void ElectronicAids_Tcs_ClampsDriveTorqueAboveLeanThreshold()
        {
            // Arrange
            var assistSo = ScriptableObject.CreateInstance<StabilityAssistConfigSO>();
            var modulator = new ElectronicAidsModulator(assistSo);
            float drive = 800f;
            float frontBrake = 0f;
            float rearBrake = 0f;

            // Act
            modulator.Modulate(
                AssistPreset.Standard, 0f, 0.22f, math.radians(35f), 0f, 800f, 1600f,
                ref drive, ref frontBrake, ref rearBrake,
                out _, out bool tcsActive, out _);

            UnityEngine.Object.DestroyImmediate(assistSo);

            // Assert
            Assert.IsTrue(tcsActive);
            Assert.Less(drive, 800f);
        }

        [Test]
        public void Gearbox_Neutral_ProducesZeroWheelTorque()
        {
            // Arrange
            bool revCut = false;

            // Act
            GearboxMath.StepPowertrain(
                1300f, ref revCut, 0f, 0.31f, 0f, 2.88f, 1.0f, 1.0f,
                1300f, 4500f, 12000f, 350f, 0.06f, 114f, 0.8f, 14f, 0.90f, 1f / 120f,
                out float nextRpm, out float driveTorque, out float brakeTorque);

            // Assert
            Assert.Greater(nextRpm, 1300f);
            Assert.AreEqual(0f, driveTorque, 0.0001f);
            Assert.AreEqual(0f, brakeTorque, 0.0001f);
        }

        [Test]
        public void Countersteer_HighSpeedRightInput_ProducesInitialLeftCountersteer()
        {
            // Arrange & Act
            CountersteerMath.ComputeSteeringAndLeanControl(
                1.0f, 35.0f, 0.0f, 0.0f, 0.0f, 0.65f,
                3.0f, 10.0f, 12.0f, math.radians(50.0f), 0.22f, 1.0f,
                math.radians(28.0f), math.radians(8.0f), 0.18f, 0.04f, 0.12f, 42.0f,
                out float targetLeanRad, out float forkSteerRad, out float rollTorqueNm);

            // Assert
            Assert.Greater(targetLeanRad, 0.5f);
            Assert.Less(forkSteerRad, 0.0f);
            Assert.Greater(rollTorqueNm, 0.0f);
        }

        [Test]
        public void InputShaping_AnalogDeadzone_ReturnsZeroInsideDeadzone()
        {
            // Arrange
            float atten = InputShapingMath.ComputeSpeedAttenuation(45f, 15f, 75f, 0.72f, out _);

            // Act
            float inside = InputShapingMath.ShapeAnalogSteer(0.05f, 0.08f, 1.35f, atten);
            float outside = InputShapingMath.ShapeAnalogSteer(0.54f, 0.08f, 1.35f, atten);

            // Assert
            Assert.AreEqual(0f, inside, 0.0001f);
            Assert.Greater(outside, 0.30f);
        }

        [Test]
        public void PhysicsMath_ThousandSteps_ZeroGcAllocations()
        {
            // Arrange
            bool revCut = false;
            float rpm = 4000f;
            // Warm up JIT
            GearboxMath.StepPowertrain(
                rpm, ref revCut, 30f, 0.31f, 1.55f, 2.88f, 1.0f, 0.6f,
                1300f, 4500f, 12000f, 350f, 0.06f, 114f, 0.72f, 14f, 0.90f, 1f / 120f,
                out rpm, out _, out _);

            long before = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();

            // Act
            for (int i = 0; i < 1000; i++)
            {
                GearboxMath.StepPowertrain(
                    rpm, ref revCut, 30f, 0.31f, 1.55f, 2.88f, 1.0f, 0.6f,
                    1300f, 4500f, 12000f, 350f, 0.06f, 114f, 0.72f, 14f, 0.90f, 1f / 120f,
                    out rpm, out _, out _);

                TireFrictionMath.ComputeCombinedForces(
                    1350f, 30f, 1.5f, 98f, 0.31f, 0.35f,
                    1.05f, 1.0f, 0f, 0.74f, 0.25f, 22f,
                    1350f, 0.08f, 0.75f,
                    12.5f, 1.65f, 0.65f, 11.5f, 1.55f, 0.55f,
                    out _, out _, out _, out _);

                SuspensionMath.ComputeNormalForce(
                    true, 0.28f, 0.34f, 0.12f, 0.05f, 350f, 18000f, 1600f, 2200f, 3.5e6f, 0.42f, 18000f, 1f / 120f,
                    out _, out _, out _);
            }

            long after = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();

            // Assert
            Assert.AreEqual(0, after - before, "Expected zero managed allocations across 1,000 physics math steps.");
        }
    }
}
