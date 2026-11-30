using System;
using UnityEngine;

namespace MotoVerse.UI
{
    public enum HudScalePreset
    {
        Scale100 = 0,
        Scale115 = 1,
        Scale130 = 2
    }

    public enum HudColorblindMode
    {
        None = 0,
        Deuteranopia = 1,
        Protanopia = 2,
        Tritanopia = 3
    }

    [Serializable]
    public struct HudLabelSet
    {
        public string speedUnit;
        public string rpmUnit;
        public string absLabel;
        public string tcsLabel;
        public string ebsLabel;
        public string shiftUpGlyph;
        public string debugButtonLabel;
        public string debugTitle;
        public string leanKey;
        public string targetLeanKey;
        public string slipKey;
        public string suspKey;
        public string normalForceKey;
        public string groundedOnLabel;
        public string groundedOffLabel;
        public string wheelieOnLabel;
        public string wheelieOffLabel;

        public static HudLabelSet Default => new HudLabelSet
        {
            speedUnit = "KM/H",
            rpmUnit = "RPM",
            absLabel = "ABS",
            tcsLabel = "TCS",
            ebsLabel = "EBS",
            shiftUpGlyph = "▲",
            debugButtonLabel = "TELEMETRY [F3]",
            debugTitle = "PHYSICS TELEMETRY",
            leanKey = "LEAN",
            targetLeanKey = "TARGET",
            slipKey = "REAR SLIP",
            suspKey = "SUSP F/R",
            normalForceKey = "LOAD F/R",
            groundedOnLabel = "● GROUNDED",
            groundedOffLabel = "○ AIRBORNE",
            wheelieOnLabel = "▲ WHEELIE",
            wheelieOffLabel = "— LEVEL"
        };
    }

    /// <summary>
    /// Externalized UI Toolkit HUD configuration (<c>design/gdd/ui-toolkit-hud-menus-gdd.md</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "HudConfigSO", menuName = "MotoVerse/UI/HUD Config")]
    public sealed class HudConfigSO : ScriptableObject
    {
        [Header("Tachometer & Smoothing")]
        [Range(0.025f, 0.080f)] public float tachSmoothingSec = 0.040f;
        public float arcStartDeg = -120f;
        public float arcSpanDeg = 240f;
        [Range(0.70f, 0.82f)] public float rpmShiftWarnThreshold = 0.75f;
        [Range(0.84f, 0.94f)] public float rpmRedlineThreshold = 0.88f;
        [Min(0.1f)] public float speedHysteresisKmh = 0.4f;

        [Header("Photosensitivity & Motion Safety")]
        [Range(0.5f, 2.5f)] public float warningFlashHz = 2.0f;
        public bool steadyGlowEnabled;
        public bool reduceMotion;

        [Header("Debug Panel & Accessibility")]
        public bool showDebugOnStart;
        [Range(5f, 30f)] public float debugRefreshHz = 15.0f;
        public HudScalePreset defaultScale = HudScalePreset.Scale100;
        public HudColorblindMode defaultColorblindMode = HudColorblindMode.None;

        [Header("Gauge Colors")]
        public Color trackArcColor = new Color(0.11f, 0.14f, 0.18f, 0.90f);
        public Color normalArcColor = new Color(0.957f, 0.969f, 0.980f, 1.0f);
        public Color shiftWarnArcColor = new Color(0.961f, 0.651f, 0.137f, 1.0f);
        public Color redlineArcColor = new Color(1.0f, 0.180f, 0.231f, 1.0f);

        [Header("Labels")]
        public HudLabelSet labels = HudLabelSet.Default;

        private void OnValidate()
        {
            warningFlashHz = Mathf.Clamp(warningFlashHz, 0.5f, 2.5f);
        }
    }
}
