using UnityEngine;

namespace MotoVerse.UI
{
    public enum HudResponsiveProfile
    {
        Desktop16x9,
        Ultrawide21x9,
        MobileLandscape,
        MobilePortrait
    }

    /// <summary>
    /// Pure, zero-allocation responsive layout classification and safe-area math for UI Toolkit HUD.
    /// </summary>
    public static class HudResponsiveLayoutMath
    {
        private const float UltrawideAspectThreshold = 2.05f;
        private const int MobileLandscapeMaxWidth = 1279;
        private const int MobileLandscapeMaxHeight = 699;

        private const string ClassDesktop = "layout-desktop";
        private const string ClassUltrawide = "layout-ultrawide";
        private const string ClassMobileLandscape = "layout-mobile-landscape";
        private const string ClassMobilePortrait = "layout-mobile-portrait";

        public static HudResponsiveProfile ComputeProfile(int screenW, int screenH)
        {
            if (screenW <= 0 || screenH <= 0)
            {
                return HudResponsiveProfile.Desktop16x9;
            }

            if (screenH > screenW)
            {
                return HudResponsiveProfile.MobilePortrait;
            }

            float aspect = (float)screenW / screenH;
            if (aspect >= UltrawideAspectThreshold)
            {
                return HudResponsiveProfile.Ultrawide21x9;
            }

            if (screenW <= MobileLandscapeMaxWidth || screenH <= MobileLandscapeMaxHeight)
            {
                return HudResponsiveProfile.MobileLandscape;
            }

            return HudResponsiveProfile.Desktop16x9;
        }

        public static string GetUssClass(HudResponsiveProfile profile)
        {
            return profile switch
            {
                HudResponsiveProfile.Ultrawide21x9 => ClassUltrawide,
                HudResponsiveProfile.MobileLandscape => ClassMobileLandscape,
                HudResponsiveProfile.MobilePortrait => ClassMobilePortrait,
                _ => ClassDesktop
            };
        }

        public static bool NeedsCompactHud(HudResponsiveProfile profile)
        {
            return profile == HudResponsiveProfile.MobileLandscape ||
                   profile == HudResponsiveProfile.MobilePortrait;
        }

        public static float GetSafeAreaTopFraction(HudResponsiveProfile profile, float safeAreaTop, float screenH)
        {
            if (screenH <= 0f || safeAreaTop <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(safeAreaTop / screenH);
        }
    }
}
