using System;
using MotoVerse.RiderIK;
using MotoVerse.UI;
using NUnit.Framework;
using Unity.Mathematics;
using UnityEngine.Profiling;

namespace MotoVerse.Tests.EditMode
{
    public class RiderIkAndHudMathTests
    {
        [Test]
        public void RiderIkMath_HangOff_ShiftsInsideAndCounterRollsTorso()
        {
            // Arrange & Act: 45 deg right lean
            HangOffResult res = RiderIkMath.ComputeHangOff(
                45.0f, 0.0f, 0.0f,
                12.0f, 45.0f, 0.15f, 12.0f, 0.24f, 0.10f, 0.35f, 0.13f, 0.5f);

            // Assert
            Assert.AreEqual(1.0f, res.LeanBlend01, 0.001f);
            Assert.Greater(res.LateralHipOffsetM, 0.10f);
            Assert.AreEqual(12.0f, res.TorsoCounterRollDeg, 0.01f);
            Assert.AreEqual(0.24f, res.InsideKneeFlareM, 0.001f);
            Assert.AreEqual(1.0f, res.KneeSideSign, 0.001f);
        }

        [Test]
        public void RiderIkMath_AeroTuck_EngagesAtHighSpeedOnStraightOnly()
        {
            // Arrange & Act
            AeroTuckResult straightHigh = RiderIkMath.ComputeAeroTuck(
                50.0f, 2.0f, 0f, false, 0f,
                25.0f, 50.0f, 12.0f, 18.0f, 38.0f, 0.09f, new float3(0f, -0.05f, -0.08f), 0.05f, 0.5f);
            AeroTuckResult cornerHigh = RiderIkMath.ComputeAeroTuck(
                50.0f, 30.0f, 0f, false, 0f,
                25.0f, 50.0f, 12.0f, 18.0f, 38.0f, 0.09f, new float3(0f, -0.05f, -0.08f), 0.05f, 0.5f);

            // Assert
            Assert.Greater(straightHigh.TuckFactor01, 0.90f);
            Assert.Greater(straightHigh.TorsoPitchDeg, 35.0f);
            Assert.Less(cornerHigh.TuckFactor01, 0.01f);
        }

        [Test]
        public void RiderIkMath_HeadApexLook_ClampsErgonomicLimits()
        {
            // Arrange & Act
            HeadApexLookResult look = RiderIkMath.ComputeHeadApexLookAhead(
                40.0f, 4.0f, 45.0f, 12.0f,
                1.5f, 2.5f, 0.02f, 0.85f, 6.0f, 1.32f, 55.0f, 25.0f, 15.0f, 1.0f);

            // Assert
            Assert.LessOrEqual(math.abs(look.HeadYawDeg), 55.0f + 0.001f);
            Assert.LessOrEqual(math.abs(look.HeadPitchDeg), 25.0f + 0.001f);
            Assert.LessOrEqual(math.abs(look.HeadRollDeg), 15.0f + 0.001f);
        }

        [Test]
        public void RiderIkMath_FootDab_ExtendsAtStandstillAndRetractsAbove10Kmh()
        {
            // Act
            FootDabResult standstill = RiderIkMath.ComputeFootDabBlend(0.0f, 0.0f, 0.0f, 1.67f, 2.78f);
            FootDabResult riding = RiderIkMath.ComputeFootDabBlend(5.0f, 0.0f, 0.0f, 1.67f, 2.78f);

            // Assert
            Assert.AreEqual(1.0f, standstill.DabWeight01, 0.001f);
            Assert.IsTrue(standstill.UseLeftFoot);
            Assert.AreEqual(0.0f, riding.DabWeight01, 0.001f);
        }

        [Test]
        public void HudTelemetryMath_SpeedHysteresis_PreventsBoundaryFlicker()
        {
            // Arrange
            int lastSpeed = 120;

            // Act: oscillate near 119.3 km/h (within 0.5 + 0.4 = 0.9 km/h band of 120 -> stays 120)
            bool changedSmall = HudTelemetryMath.TryUpdateSpeedInt(119.3f, 0.4f, ref lastSpeed, out _);
            bool changedReal = HudTelemetryMath.TryUpdateSpeedInt(118.4f, 0.4f, ref lastSpeed, out string nextText);

            // Assert
            Assert.IsFalse(changedSmall);
            Assert.IsTrue(changedReal);
            Assert.AreEqual("118", nextText);
        }

        [Test]
        public void HudTelemetryMath_WarningFlash_ClampsToMax25Hz()
        {
            // Requesting 10 Hz must be clamped to 2.5 Hz (period = 0.40 s, ON for [0..0.20), OFF for [0.20..0.40))
            Assert.IsTrue(HudTelemetryMath.EvaluateWarningFlashOn(0.10f, 10.0f, false));
            Assert.IsFalse(HudTelemetryMath.EvaluateWarningFlashOn(0.30f, 10.0f, false));
            Assert.IsTrue(HudTelemetryMath.EvaluateWarningFlashOn(0.30f, 10.0f, true));
        }

        [Test]
        public void HudAndRiderIkMath_ThousandFrames_ZeroGcAllocations()
        {
            // Warm up static constructors & JIT
            int lastSpd = -1, lastGear = -1, lastRpm = -1;
            HudTelemetryMath.TryUpdateSpeedInt(100f, 0.4f, ref lastSpd, out _);
            HudTelemetryMath.TryUpdateGearInt(3, ref lastGear, out _);
            HudTelemetryMath.TryUpdateRpmStep(6500f, ref lastRpm, out _);
            RiderIkMath.ComputeHangOff(25f, 0f, 0f, 12f, 45f, 0.15f, 12f, 0.24f, 0.10f, 0.35f, 0.13f, 1f / 60f);

            long before = Profiler.GetMonoUsedSizeLong();
            float hip = 0f, tuck = 0f, rpmNorm = 0.5f;

            for (int i = 0; i < 1000; i++)
            {
                var h = RiderIkMath.ComputeHangOff(25f, 0.2f, hip, 12f, 45f, 0.15f, 12f, 0.24f, 0.10f, 0.35f, 0.13f, 1f / 60f);
                hip = h.LateralHipOffsetM;
                var t = RiderIkMath.ComputeAeroTuck(35f, 10f, 0f, false, tuck, 25f, 50f, 12f, 18f, 38f, 0.09f, float3.zero, 0.16f, 1f / 60f);
                tuck = t.TuckFactor01;
                RiderIkMath.ComputeHeadApexLookAhead(35f, 0.4f, 25f, h.TorsoCounterRollDeg, 1.5f, 2.5f, 0.02f, 0.85f, 6f, 1.32f, 55f, 25f, 15f, tuck);

                rpmNorm = HudTelemetryMath.SmoothTachNormalized(rpmNorm, 0.72f, 1f / 60f, 0.04f);
                HudTelemetryMath.EvaluateRpmZone(rpmNorm, 0.75f, 0.88f);
                HudTelemetryMath.TryUpdateSpeedInt(118.0f, 0.4f, ref lastSpd, out _);
                HudTelemetryMath.TryUpdateGearInt(4, ref lastGear, out _);
                HudTelemetryMath.TryUpdateRpmStep(6500f, ref lastRpm, out _);
            }

            long after = Profiler.GetMonoUsedSizeLong();
            Assert.AreEqual(0, after - before, "Expected zero Mono allocations across 1,000 RiderIK + HUD math frames.");
        }
    }
}
