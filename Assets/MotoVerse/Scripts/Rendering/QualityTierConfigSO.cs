using System;
using UnityEngine;

namespace MotoVerse.Rendering
{
    public enum QualityTier
    {
        MobileLow = 0,
        MobileHigh = 1,
        DesktopMedium = 2,
        DesktopUltra = 3
    }

    /// <summary>
    /// Concrete URP & performance budget preset for a single <see cref="QualityTier"/>.
    /// </summary>
    [Serializable]
    public struct QualityTierPreset
    {
        public QualityTier tier;

        [Range(0.75f, 1.00f)] public float renderScale;
        public int msaaSampleCount;
        [Range(20f, 300f)] public float shadowDistance;
        [Range(1, 4)] public int shadowCascadeCount;
        [Range(0.40f, 2.50f)] public float lodBias;
        [Range(30, 240)] public int targetFrameRate;
        [Min(100)] public int maxDrawCalls;
        [Min(256)] public int vramBudgetMb;

        public QualityTierPreset Clamped()
        {
            QualityTierPreset copy = this;
            copy.renderScale = Mathf.Clamp(copy.renderScale, 0.75f, 1.00f);
            copy.msaaSampleCount = NormalizeMsaa(copy.msaaSampleCount);
            copy.shadowDistance = Mathf.Clamp(copy.shadowDistance, 20f, 300f);
            copy.shadowCascadeCount = Mathf.Clamp(copy.shadowCascadeCount, 1, 4);
            copy.lodBias = Mathf.Clamp(copy.lodBias, 0.40f, 2.50f);
            copy.targetFrameRate = Mathf.Clamp(copy.targetFrameRate, 30, 240);
            copy.maxDrawCalls = Mathf.Max(copy.maxDrawCalls, 100);
            copy.vramBudgetMb = Mathf.Max(copy.vramBudgetMb, 256);
            return copy;
        }

        public static int NormalizeMsaa(int sampleCount)
        {
            if (sampleCount >= 4) return 4;
            if (sampleCount >= 2) return 2;
            return 1;
        }

        public static QualityTierPreset CreateDefault(QualityTier tier)
        {
            return tier switch
            {
                QualityTier.MobileLow => new QualityTierPreset
                {
                    tier = QualityTier.MobileLow,
                    renderScale = 0.75f,
                    msaaSampleCount = 1,
                    shadowDistance = 40f,
                    shadowCascadeCount = 1,
                    lodBias = 0.65f,
                    targetFrameRate = 30,
                    maxDrawCalls = 250,
                    vramBudgetMb = 512
                },
                QualityTier.MobileHigh => new QualityTierPreset
                {
                    tier = QualityTier.MobileHigh,
                    renderScale = 0.85f,
                    msaaSampleCount = 2,
                    shadowDistance = 70f,
                    shadowCascadeCount = 2,
                    lodBias = 0.90f,
                    targetFrameRate = 60,
                    maxDrawCalls = 350,
                    vramBudgetMb = 1024
                },
                QualityTier.DesktopMedium => new QualityTierPreset
                {
                    tier = QualityTier.DesktopMedium,
                    renderScale = 1.00f,
                    msaaSampleCount = 2,
                    shadowDistance = 120f,
                    shadowCascadeCount = 3,
                    lodBias = 1.00f,
                    targetFrameRate = 60,
                    maxDrawCalls = 1200,
                    vramBudgetMb = 2048
                },
                QualityTier.DesktopUltra => new QualityTierPreset
                {
                    tier = QualityTier.DesktopUltra,
                    renderScale = 1.00f,
                    msaaSampleCount = 4,
                    shadowDistance = 200f,
                    shadowCascadeCount = 4,
                    lodBias = 1.50f,
                    targetFrameRate = 120,
                    maxDrawCalls = 2000,
                    vramBudgetMb = 4096
                },
                _ => CreateDefault(QualityTier.DesktopMedium)
            };
        }
    }

    /// <summary>
    /// ScriptableObject defining the 4 scalable URP quality tiers (<c>MobileLow</c>,
    /// <c>MobileHigh</c>, <c>DesktopMedium</c>, <c>DesktopUltra</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "QualityTierConfigSO", menuName = "MotoVerse/Rendering/Quality Tier Config")]
    public sealed class QualityTierConfigSO : ScriptableObject
    {
        [SerializeField] private QualityTierPreset mobileLow = QualityTierPreset.CreateDefault(QualityTier.MobileLow);
        [SerializeField] private QualityTierPreset mobileHigh = QualityTierPreset.CreateDefault(QualityTier.MobileHigh);
        [SerializeField] private QualityTierPreset desktopMedium = QualityTierPreset.CreateDefault(QualityTier.DesktopMedium);
        [SerializeField] private QualityTierPreset desktopUltra = QualityTierPreset.CreateDefault(QualityTier.DesktopUltra);

        public QualityTierPreset GetPreset(QualityTier tier)
        {
            return tier switch
            {
                QualityTier.MobileLow => mobileLow.Clamped(),
                QualityTier.MobileHigh => mobileHigh.Clamped(),
                QualityTier.DesktopMedium => desktopMedium.Clamped(),
                QualityTier.DesktopUltra => desktopUltra.Clamped(),
                _ => desktopMedium.Clamped()
            };
        }

        public void SetPreset(QualityTier tier, QualityTierPreset preset)
        {
            preset.tier = tier;
            QualityTierPreset clamped = preset.Clamped();
            switch (tier)
            {
                case QualityTier.MobileLow:
                    mobileLow = clamped;
                    break;
                case QualityTier.MobileHigh:
                    mobileHigh = clamped;
                    break;
                case QualityTier.DesktopMedium:
                    desktopMedium = clamped;
                    break;
                case QualityTier.DesktopUltra:
                    desktopUltra = clamped;
                    break;
            }
        }

        private void OnValidate()
        {
            mobileLow.tier = QualityTier.MobileLow;
            mobileLow = mobileLow.Clamped();

            mobileHigh.tier = QualityTier.MobileHigh;
            mobileHigh = mobileHigh.Clamped();

            desktopMedium.tier = QualityTier.DesktopMedium;
            desktopMedium = desktopMedium.Clamped();

            desktopUltra.tier = QualityTier.DesktopUltra;
            desktopUltra = desktopUltra.Clamped();
        }
    }
}
