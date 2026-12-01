using MotoVerse.Contracts;
using MotoVerse.Input;
using MotoVerse.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Profiling;

namespace MotoVerse.Tests.EditMode
{
    public class AgentE_CrossPlatformTests
    {
        [Test]
        public void ComputeTiltSteer_InsideDeadzone_ReturnsZero()
        {
            float steer = MobileTouchInputMath.ComputeTiltSteer(
                rawTilt: 0.04f,
                neutralOffset: 0.0f,
                deadzone: 0.06f,
                maxTiltNormalized: 0.55f,
                exponent: 1.25f);

            Assert.AreEqual(0.0f, steer, 0.0001f);
        }

        [Test]
        public void ComputeTiltSteer_ClampsAtMaxTiltAndPreservesSign()
        {
            float rightMax = MobileTouchInputMath.ComputeTiltSteer(
                rawTilt: 0.90f,
                neutralOffset: 0.0f,
                deadzone: 0.06f,
                maxTiltNormalized: 0.55f,
                exponent: 1.25f);

            float leftMax = MobileTouchInputMath.ComputeTiltSteer(
                rawTilt: -0.90f,
                neutralOffset: 0.0f,
                deadzone: 0.06f,
                maxTiltNormalized: 0.55f,
                exponent: 1.25f);

            Assert.AreEqual(1.0f, rightMax, 0.0001f);
            Assert.AreEqual(-1.0f, leftMax, 0.0001f);
        }

        [Test]
        public void SmoothTiltSteer_ConvergesTowardTarget()
        {
            float current = 0.0f;
            for (int i = 0; i < 60; i++)
            {
                current = MobileTouchInputMath.SmoothTiltSteer(current, 0.8f, 0.06f, 1f / 60f);
            }

            Assert.AreEqual(0.8f, current, 0.005f);
        }

        [Test]
        public void ComputeThumbSteer_MapsAnchorDeltaAndClamps()
        {
            float halfRight = MobileTouchInputMath.ComputeThumbSteer(
                currentNormalizedX: 0.14f,
                anchorNormalizedX: 0.10f,
                maxTravelNormalizedX: 0.08f,
                deadzone: 0.0f,
                exponent: 1.0f);

            float fullLeft = MobileTouchInputMath.ComputeThumbSteer(
                currentNormalizedX: 0.00f,
                anchorNormalizedX: 0.10f,
                maxTravelNormalizedX: 0.08f,
                deadzone: 0.05f,
                exponent: 1.2f);

            Assert.AreEqual(0.5f, halfRight, 0.001f);
            Assert.AreEqual(-1.0f, fullLeft, 0.001f);
        }

        [Test]
        public void ComputeTouchAxis01_MapsVerticalZone()
        {
            float zero = MobileTouchInputMath.ComputeTouchAxis01(0.40f, 0.40f, 0.82f);
            float mid = MobileTouchInputMath.ComputeTouchAxis01(0.61f, 0.40f, 0.82f);
            float full = MobileTouchInputMath.ComputeTouchAxis01(0.90f, 0.40f, 0.82f);

            Assert.AreEqual(0.0f, zero, 0.0001f);
            Assert.AreEqual(0.5f, mid, 0.001f);
            Assert.AreEqual(1.0f, full, 0.0001f);
        }

        [Test]
        public void EdgeZones_LeaveCenter60PercentClearForHud()
        {
            Assert.IsTrue(MobileTouchInputMath.IsInLeftEdgeZone(0.0f));
            Assert.IsTrue(MobileTouchInputMath.IsInLeftEdgeZone(0.20f));
            Assert.IsFalse(MobileTouchInputMath.IsInLeftEdgeZone(0.21f));

            Assert.IsFalse(MobileTouchInputMath.IsInRightEdgeZone(0.50f));
            Assert.IsFalse(MobileTouchInputMath.IsInRightEdgeZone(0.79f));
            Assert.IsTrue(MobileTouchInputMath.IsInRightEdgeZone(0.80f));
            Assert.IsTrue(MobileTouchInputMath.IsInRightEdgeZone(1.0f));
        }

        [Test]
        public void BuildControlFrame_AppliesUnifiedBrakingWhenEnabled()
        {
            AssistPreset beginner = AssistPreset.Beginner;
            BikeControlFrame frame = MobileTouchInputMath.BuildControlFrame(
                steer: 0.5f,
                throttle01: 0.0f,
                frontBrake01: 0.8f,
                rearBrake01: 0.0f,
                speedAttenuation: 0.8f,
                assistPreset: beginner,
                unifiedRearBrakeRatio: 0.45f);

            Assert.AreEqual(0.4f, frame.Steer, 0.0001f);
            Assert.AreEqual(0.8f, frame.FrontBrake, 0.0001f);
            Assert.AreEqual(0.36f, frame.RearBrake, 0.0001f);
        }

        [Test]
        public void MobileTouchInputMath_1000Samples_ZeroGC()
        {
            AssistPreset preset = AssistPreset.Standard;

            // Warm up JIT
            float warmTilt = MobileTouchInputMath.ComputeTiltSteer(0.25f, 0.0f, 0.06f, 0.55f, 1.25f);
            warmTilt = MobileTouchInputMath.SmoothTiltSteer(0.0f, warmTilt, 0.06f, 1f / 60f);
            float warmThumb = MobileTouchInputMath.ComputeThumbSteer(0.14f, 0.10f, 0.08f, 0.05f, 1.2f);
            float warmAxis = MobileTouchInputMath.ComputeTouchAxis01(0.60f, 0.40f, 0.82f);
            bool warmLeft = MobileTouchInputMath.IsInLeftEdgeZone(0.1f);
            bool warmRight = MobileTouchInputMath.IsInRightEdgeZone(0.9f);
            BikeControlFrame warmFrame = MobileTouchInputMath.BuildControlFrame(
                warmTilt + warmThumb * 0f, warmAxis, 0f, 0f, 0.9f, in preset, 0.45f);
            if (!warmLeft || !warmRight || warmFrame.Throttle < 0f)
            {
                Assert.Fail("Warmup sanity check failed.");
            }

            long before = Profiler.GetMonoUsedSizeLong();
            float smoothed = 0.0f;

            for (int i = 0; i < 1000; i++)
            {
                float normX = MobileTouchInputMath.NormalizeScreenCoord(100f + (i & 31), 1920f);
                float normY = MobileTouchInputMath.NormalizeScreenCoord(600f, 1080f);
                bool left = MobileTouchInputMath.IsInLeftEdgeZone(normX);
                bool right = MobileTouchInputMath.IsInRightEdgeZone(normX);

                float targetTilt = MobileTouchInputMath.ComputeTiltSteer(0.22f, 0.0f, 0.06f, 0.55f, 1.25f);
                smoothed = MobileTouchInputMath.SmoothTiltSteer(smoothed, targetTilt, 0.06f, 1f / 60f);
                float thumb = MobileTouchInputMath.ComputeThumbSteer(normX, 0.05f, 0.08f, 0.05f, 1.2f);
                float throttle = MobileTouchInputMath.ComputeTouchAxis01(normY, 0.40f, 0.82f);

                BikeControlFrame frame = MobileTouchInputMath.BuildControlFrame(
                    left ? thumb : smoothed,
                    right ? throttle : 0.5f,
                    0.0f,
                    0.0f,
                    0.85f,
                    in preset,
                    0.45f);

                if (frame.Throttle < 0f)
                {
                    Assert.Fail("Unexpected negative throttle.");
                }
            }

            long after = Profiler.GetMonoUsedSizeLong();
            Assert.AreEqual(0, after - before, "Expected zero Mono heap allocations across 1,000 MobileTouchInputMath samples.");
        }

        [Test]
        public void CreateDefault_AllTiers_MeetDrawCallAndScaleBudgets()
        {
            QualityTier[] tiers =
            {
                QualityTier.MobileLow,
                QualityTier.MobileHigh,
                QualityTier.DesktopMedium,
                QualityTier.DesktopUltra
            };

            for (int i = 0; i < tiers.Length; i++)
            {
                QualityTierPreset preset = QualityTierPreset.CreateDefault(tiers[i]);
                Assert.AreEqual(tiers[i], preset.tier);
                Assert.GreaterOrEqual(preset.renderScale, 0.75f);
                Assert.LessOrEqual(preset.renderScale, 1.00f);
                Assert.IsTrue(
                    preset.msaaSampleCount == 1 || preset.msaaSampleCount == 2 || preset.msaaSampleCount == 4,
                    $"Invalid MSAA count {preset.msaaSampleCount} on {tiers[i]}");
                Assert.GreaterOrEqual(preset.shadowCascadeCount, 1);
                Assert.LessOrEqual(preset.shadowCascadeCount, 4);
                Assert.Greater(preset.shadowDistance, 0f);
                Assert.Greater(preset.lodBias, 0f);

                if (tiers[i] == QualityTier.MobileLow || tiers[i] == QualityTier.MobileHigh)
                {
                    Assert.LessOrEqual(preset.maxDrawCalls, 350, $"Mobile draw call budget exceeded on {tiers[i]}");
                }
                else
                {
                    Assert.LessOrEqual(preset.maxDrawCalls, 2000, $"Desktop draw call budget exceeded on {tiers[i]}");
                }
            }
        }

        [Test]
        public void QualityTierPreset_Clamped_EnforcesValidBoundsAndMsaa()
        {
            var raw = new QualityTierPreset
            {
                tier = QualityTier.MobileLow,
                renderScale = 0.40f,
                msaaSampleCount = 3,
                shadowDistance = 5f,
                shadowCascadeCount = 8,
                lodBias = 0.1f,
                targetFrameRate = 10,
                maxDrawCalls = 10,
                vramBudgetMb = 64
            };

            QualityTierPreset clamped = raw.Clamped();
            Assert.AreEqual(0.75f, clamped.renderScale, 0.0001f);
            Assert.AreEqual(2, clamped.msaaSampleCount);
            Assert.AreEqual(20f, clamped.shadowDistance, 0.0001f);
            Assert.AreEqual(4, clamped.shadowCascadeCount);
            Assert.AreEqual(0.40f, clamped.lodBias, 0.0001f);
            Assert.AreEqual(30, clamped.targetFrameRate);
            Assert.AreEqual(100, clamped.maxDrawCalls);
            Assert.AreEqual(256, clamped.vramBudgetMb);
        }

        [Test]
        public void QualityTierConfigSO_GetPreset_ReturnsExpectedTierPresets()
        {
            QualityTierConfigSO config = ScriptableObject.CreateInstance<QualityTierConfigSO>();
            try
            {
                QualityTierPreset mobileLow = config.GetPreset(QualityTier.MobileLow);
                QualityTierPreset desktopUltra = config.GetPreset(QualityTier.DesktopUltra);

                Assert.AreEqual(QualityTier.MobileLow, mobileLow.tier);
                Assert.AreEqual(0.75f, mobileLow.renderScale, 0.0001f);
                Assert.AreEqual(QualityTier.DesktopUltra, desktopUltra.tier);
                Assert.AreEqual(4, desktopUltra.msaaSampleCount);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void QualityTierController_StepDownAndThermalThrottle_ResolvesLowerTier()
        {
            Assert.AreEqual(QualityTier.DesktopMedium, QualityTierController.StepDown(QualityTier.DesktopUltra));
            Assert.AreEqual(QualityTier.MobileHigh, QualityTierController.StepDown(QualityTier.DesktopMedium));
            Assert.AreEqual(QualityTier.MobileLow, QualityTierController.StepDown(QualityTier.MobileHigh));
            Assert.AreEqual(QualityTier.MobileLow, QualityTierController.StepDown(QualityTier.MobileLow));

            Assert.AreEqual(QualityTier.MobileLow, QualityTierController.ResolveThrottledTier(QualityTier.MobileHigh));
        }
    }
}
