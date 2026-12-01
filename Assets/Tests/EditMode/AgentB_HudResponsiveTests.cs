using MotoVerse.UI;
using NUnit.Framework;
using UnityEngine.Profiling;

namespace MotoVerse.Tests.EditMode
{
    public class AgentB_HudResponsiveTests
    {
        [Test]
        public void ComputeProfile_Desktop_Returns16x9()
        {
            HudResponsiveProfile profile = HudResponsiveLayoutMath.ComputeProfile(1920, 1080);

            Assert.AreEqual(HudResponsiveProfile.Desktop16x9, profile);
            Assert.AreEqual("layout-desktop", HudResponsiveLayoutMath.GetUssClass(profile));
            Assert.IsFalse(HudResponsiveLayoutMath.NeedsCompactHud(profile));
        }

        [Test]
        public void ComputeProfile_Mobile_ReturnsLandscape()
        {
            HudResponsiveProfile profile = HudResponsiveLayoutMath.ComputeProfile(960, 540);

            Assert.AreEqual(HudResponsiveProfile.MobileLandscape, profile);
            Assert.AreEqual("layout-mobile-landscape", HudResponsiveLayoutMath.GetUssClass(profile));
            Assert.IsTrue(HudResponsiveLayoutMath.NeedsCompactHud(profile));
        }

        [Test]
        public void ComputeProfile_Portrait_ReturnsPortrait()
        {
            HudResponsiveProfile profile = HudResponsiveLayoutMath.ComputeProfile(1080, 1920);

            Assert.AreEqual(HudResponsiveProfile.MobilePortrait, profile);
            Assert.AreEqual("layout-mobile-portrait", HudResponsiveLayoutMath.GetUssClass(profile));
            Assert.IsTrue(HudResponsiveLayoutMath.NeedsCompactHud(profile));
        }

        [Test]
        public void ComputeProfile_Ultrawide_Returns21x9()
        {
            HudResponsiveProfile profile = HudResponsiveLayoutMath.ComputeProfile(2560, 1080);

            Assert.AreEqual(HudResponsiveProfile.Ultrawide21x9, profile);
            Assert.AreEqual("layout-ultrawide", HudResponsiveLayoutMath.GetUssClass(profile));
            Assert.IsFalse(HudResponsiveLayoutMath.NeedsCompactHud(profile));
        }

        [Test]
        public void GetSafeAreaTopFraction_ComputesClampedFraction()
        {
            float portraitFrac = HudResponsiveLayoutMath.GetSafeAreaTopFraction(HudResponsiveProfile.MobilePortrait, 96f, 1920f);
            float zeroFrac = HudResponsiveLayoutMath.GetSafeAreaTopFraction(HudResponsiveProfile.Desktop16x9, 0f, 1080f);
            float invalidFrac = HudResponsiveLayoutMath.GetSafeAreaTopFraction(HudResponsiveProfile.MobileLandscape, 40f, 0f);

            Assert.AreEqual(0.05f, portraitFrac, 0.0001f);
            Assert.AreEqual(0f, zeroFrac, 0.0001f);
            Assert.AreEqual(0f, invalidFrac, 0.0001f);
        }

        [Test]
        public void HudTelemetryMath_1000Frames_ZeroGC()
        {
            // Warm up static constructors & JIT
            int lastSpd = -1;
            int lastGear = -1;
            int lastRpm = -1;
            string[] absCache = new string[3];
            HudTelemetryMath.PopulateAssistPillCache(absCache, "ABS");
            HudTelemetryMath.TryUpdateSpeedInt(100f, 0.4f, ref lastSpd, out _);
            HudTelemetryMath.TryUpdateGearInt(3, ref lastGear, out _);
            HudTelemetryMath.TryUpdateRpmStep(6500f, ref lastRpm, out _);
            HudResponsiveLayoutMath.ComputeProfile(1920, 1080);
            HudResponsiveLayoutMath.GetUssClass(HudResponsiveProfile.Desktop16x9);
            HudResponsiveLayoutMath.NeedsCompactHud(HudResponsiveProfile.MobileLandscape);
            HudResponsiveLayoutMath.GetSafeAreaTopFraction(HudResponsiveProfile.MobilePortrait, 88f, 1920f);

            long before = Profiler.GetMonoUsedSizeLong();
            float rpmNorm = 0.5f;

            for (int i = 0; i < 1000; i++)
            {
                HudResponsiveProfile profile = HudResponsiveLayoutMath.ComputeProfile(1920, 1080);
                string ussClass = HudResponsiveLayoutMath.GetUssClass(profile);
                bool compact = HudResponsiveLayoutMath.NeedsCompactHud(profile);
                float safeTop = HudResponsiveLayoutMath.GetSafeAreaTopFraction(profile, 0f, 1080f);

                rpmNorm = HudTelemetryMath.SmoothTachNormalized(rpmNorm, 0.72f, 1f / 60f, 0.04f);
                HudTelemetryMath.EvaluateRpmZone(rpmNorm, 0.75f, 0.88f);
                HudTelemetryMath.EvaluateWarningFlashOn(i * (1f / 60f), 2.0f, false);
                HudTelemetryMath.TryUpdateSpeedInt(118.0f + (i & 1) * 2f, 0.4f, ref lastSpd, out _);
                HudTelemetryMath.TryUpdateGearInt(4, ref lastGear, out _);
                HudTelemetryMath.TryUpdateRpmStep(6500f, ref lastRpm, out _);

                if (compact || safeTop < 0f || ussClass == null)
                {
                    Assert.Fail("Unexpected responsive math result.");
                }
            }

            long after = Profiler.GetMonoUsedSizeLong();
            Assert.AreEqual(0, after - before, "Expected zero Mono allocations across 1,000 HUD math frames.");
        }
    }
}
