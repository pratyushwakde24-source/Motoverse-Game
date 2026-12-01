using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MotoVerse.Rendering
{
    /// <summary>
    /// Applies <see cref="QualityTierConfigSO"/> presets to the active
    /// <see cref="UniversalRenderPipelineAsset"/>, <see cref="QualitySettings"/>, and
    /// <see cref="Application.targetFrameRate"/> at runtime, with thermal-throttling step-down hooks.
    /// </summary>
    public sealed class QualityTierController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private QualityTierConfigSO config;
        [SerializeField] private QualityTier defaultDesktopTier = QualityTier.DesktopUltra;
        [SerializeField] private QualityTier defaultMobileTier = QualityTier.MobileHigh;

        private QualityTier _baselineTier;
        private bool _initialized;
        private int _prevTargetFrameRate;
        private int _prevVSyncCount;
        private float _prevLodBias;
        private bool _hasSavedGlobals;

        public QualityTier ActiveTier { get; private set; }
        public QualityTier BaselineTier => _baselineTier;
        public bool IsThermalThrottled { get; private set; }

        public event Action<QualityTier, bool> OnTierApplied;

        private void Awake()
        {
            _prevTargetFrameRate = Application.targetFrameRate;
            _prevVSyncCount = QualitySettings.vSyncCount;
            _prevLodBias = QualitySettings.lodBias;
            _hasSavedGlobals = true;

            QualityTier initial = Application.isMobilePlatform ? defaultMobileTier : defaultDesktopTier;
            _baselineTier = initial;
            ApplyTier(initial);
        }

        private void OnDestroy()
        {
            if (_hasSavedGlobals)
            {
                Application.targetFrameRate = _prevTargetFrameRate;
                QualitySettings.vSyncCount = _prevVSyncCount;
                QualitySettings.lodBias = _prevLodBias;
            }
        }

        public void ApplyTier(QualityTier tier)
        {
            _baselineTier = tier;
            QualityTier effectiveTier = IsThermalThrottled ? ResolveThrottledTier(tier) : tier;
            ApplyEffectiveTier(effectiveTier);
        }

        public void SetThermalThrottleActive(bool active)
        {
            if (IsThermalThrottled == active && _initialized)
            {
                return;
            }

            IsThermalThrottled = active;
            QualityTier effectiveTier = active ? ResolveThrottledTier(_baselineTier) : _baselineTier;
            ApplyEffectiveTier(effectiveTier);
        }

        public void StepDownTier()
        {
            QualityTier stepped = StepDown(_initialized ? ActiveTier : _baselineTier);
            ApplyTier(stepped);
        }

        public static QualityTier StepDown(QualityTier tier)
        {
            return tier switch
            {
                QualityTier.DesktopUltra => QualityTier.DesktopMedium,
                QualityTier.DesktopMedium => QualityTier.MobileHigh,
                QualityTier.MobileHigh => QualityTier.MobileLow,
                QualityTier.MobileLow => QualityTier.MobileLow,
                _ => QualityTier.MobileLow
            };
        }

        public static QualityTier ResolveThrottledTier(QualityTier baseline)
        {
            return baseline switch
            {
                QualityTier.DesktopUltra => QualityTier.DesktopMedium,
                QualityTier.DesktopMedium => QualityTier.MobileHigh,
                QualityTier.MobileHigh => QualityTier.MobileLow,
                QualityTier.MobileLow => QualityTier.MobileLow,
                _ => QualityTier.MobileLow
            };
        }

        public static void ApplyPresetToRuntime(
            in QualityTierPreset preset,
            UniversalRenderPipelineAsset urpAsset,
            bool forceVSyncOff = true)
        {
            QualityTierPreset clamped = preset.Clamped();

            if (urpAsset != null)
            {
                urpAsset.renderScale = clamped.renderScale;
                urpAsset.msaaSampleCount = clamped.msaaSampleCount;
                urpAsset.shadowDistance = clamped.shadowDistance;
                urpAsset.shadowCascadeCount = clamped.shadowCascadeCount;
            }

            QualitySettings.lodBias = clamped.lodBias;
            if (forceVSyncOff)
            {
                QualitySettings.vSyncCount = 0;
            }
            Application.targetFrameRate = clamped.targetFrameRate;
        }

        private void ApplyEffectiveTier(QualityTier effectiveTier)
        {
            if (_initialized && ActiveTier == effectiveTier)
            {
                return;
            }

            _initialized = true;
            ActiveTier = effectiveTier;

            QualityTierPreset preset = config != null
                ? config.GetPreset(effectiveTier)
                : QualityTierPreset.CreateDefault(effectiveTier);

            UniversalRenderPipelineAsset urpAsset =
                (QualitySettings.renderPipeline ?? GraphicsSettings.currentRenderPipeline) as UniversalRenderPipelineAsset;

            ApplyPresetToRuntime(in preset, urpAsset, forceVSyncOff: true);
            OnTierApplied?.Invoke(ActiveTier, IsThermalThrottled);
        }
    }
}
