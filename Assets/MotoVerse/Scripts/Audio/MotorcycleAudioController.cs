using MotoVerse.Contracts;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Audio;

namespace MotoVerse.Audio
{
    /// <summary>
    /// Zero-GC runtime motorcycle audio controller.
    /// Reads <see cref="IMotorcyclePhysicsState"/> and optional <see cref="ISurfaceConditionProvider"/>,
    /// driving pre-allocated 4-band engine AudioSources, wind/tyre/spray loops, and AudioMixer snapshots.
    /// </summary>
    public sealed class MotorcycleAudioController : MonoBehaviour
    {
        private const int BandCount = MotorcycleAudioConfigSO.BandCount;

        [Header("Configuration")]
        [SerializeField] private MotorcycleAudioConfigSO config;

        [Header("Runtime Sources (Interface Implementors)")]
        [SerializeField] private MonoBehaviour physicsStateBehaviour;
        [SerializeField] private MonoBehaviour surfaceConditionBehaviour;

        private IMotorcyclePhysicsState _physicsState;
        private ISurfaceConditionProvider _surfaceProvider;

        private AudioSource[] _onLoadSources;
        private AudioSource[] _offLoadSources;
        private AudioSource _windSource;
        private AudioSource _dryScrubSource;
        private AudioSource _wetSpraySource;

        private float _smoothedLoad;
        private bool _inTunnel;
        private bool _isRainySnapshot;
        private bool _isInitialized;

        public float LastWindGain { get; private set; }
        public float LastDryScrubGain { get; private set; }
        public float LastWetSprayGain { get; private set; }

        private void Awake()
        {
            _physicsState = physicsStateBehaviour as IMotorcyclePhysicsState;
            _surfaceProvider = surfaceConditionBehaviour as ISurfaceConditionProvider;
            InitializeVoices();
        }

        private void Update()
        {
            if (_physicsState == null)
            {
                return;
            }

            BikeTelemetrySnapshot telemetry = _physicsState.Current;
            float wetness01 = _surfaceProvider != null ? _surfaceProvider.RoadWetness01 : 0.0f;
            EvaluateFrame(in telemetry, wetness01, Time.deltaTime);
        }

        /// <summary>
        /// Injects runtime dependencies programmatically (zero allocation).
        /// </summary>
        public void Initialize(IMotorcyclePhysicsState physicsState, ISurfaceConditionProvider surfaceProvider = null)
        {
            _physicsState = physicsState;
            _surfaceProvider = surfaceProvider;
            if (!_isInitialized)
            {
                InitializeVoices();
            }
        }

        /// <summary>
        /// Pre-allocates all AudioSource voices at startup (never in Update).
        /// </summary>
        public void InitializeVoices()
        {
            if (_isInitialized)
            {
                return;
            }

            _onLoadSources = new AudioSource[BandCount];
            _offLoadSources = new AudioSource[BandCount];

            AudioMixerGroup engGroup = config != null ? config.EngineMixerGroup : null;
            AudioMixerGroup tyreWindGroup = config != null ? config.TyreWindMixerGroup : null;

            for (int i = 0; i < BandCount; i++)
            {
                AudioClip onClip = config != null && config.OnLoadClips != null && i < config.OnLoadClips.Length
                    ? config.OnLoadClips[i]
                    : null;
                AudioClip offClip = config != null && config.OffLoadClips != null && i < config.OffLoadClips.Length
                    ? config.OffLoadClips[i]
                    : null;

                _onLoadSources[i] = CreateLoopSource(onClip, engGroup);
                _offLoadSources[i] = CreateLoopSource(offClip, engGroup);
            }

            _windSource = CreateLoopSource(config != null ? config.WindLoopClip : null, tyreWindGroup);
            _dryScrubSource = CreateLoopSource(config != null ? config.DryScrubLoopClip : null, tyreWindGroup);
            _wetSpraySource = CreateLoopSource(config != null ? config.WetSprayLoopClip : null, tyreWindGroup);

            _isInitialized = true;
        }

        /// <summary>
        /// Updates all audio synthesis layers and mixer snapshots with zero per-frame allocations.
        /// </summary>
        public void EvaluateFrame(in BikeTelemetrySnapshot snapshot, float roadWetness01, float dt)
        {
            if (!_isInitialized)
            {
                InitializeVoices();
            }

            float idleRpm = config != null ? config.IdleRpm : 1300f;
            float tauUp = config != null ? config.LoadSmoothTauUpS : 0.035f;
            float tauDown = config != null ? config.LoadSmoothTauDownS : 0.090f;

            _smoothedLoad = MotorcycleAudioMath.SmoothThrottleLoad(_smoothedLoad, snapshot.ThrottleLoad, tauUp, tauDown, dt);
            MotorcycleAudioMath.ComputeLoadCrossfade(_smoothedLoad, out float onGain, out float offGain);

            float rpmNorm = MotorcycleAudioMath.ComputeRpmNormalized(snapshot.EngineRpm, idleRpm, snapshot.RpmRedline);

            for (int i = 0; i < BandCount; i++)
            {
                float center = config != null && config.BandCenters01 != null && i < config.BandCenters01.Length
                    ? config.BandCenters01[i]
                    : (i + 0.5f) / BandCount;
                float halfWidth = config != null && config.BandHalfWidths01 != null && i < config.BandHalfWidths01.Length
                    ? config.BandHalfWidths01[i]
                    : 0.25f;
                float anchorRpm = config != null && config.BandAnchorRpms != null && i < config.BandAnchorRpms.Length
                    ? config.BandAnchorRpms[i]
                    : 1800f + i * 3500f;

                float weight = MotorcycleAudioMath.ComputeBandWeight(rpmNorm, center, halfWidth);
                float pitch = MotorcycleAudioMath.ComputeBandPitch(snapshot.EngineRpm, anchorRpm);

                AudioSource onSrc = _onLoadSources[i];
                if (onSrc != null)
                {
                    onSrc.volume = weight * onGain;
                    onSrc.pitch = pitch;
                }

                AudioSource offSrc = _offLoadSources[i];
                if (offSrc != null)
                {
                    offSrc.volume = weight * offGain;
                    offSrc.pitch = pitch;
                }
            }

            float windGain = config != null
                ? MotorcycleAudioMath.ComputeWindNoiseGain(
                    snapshot.SpeedMs,
                    snapshot.TuckFactor,
                    config.WindMinSpeedMs,
                    config.WindMaxSpeedMs,
                    config.WindGamma,
                    config.TuckWindAttenuation)
                : MotorcycleAudioMath.ComputeWindNoiseGain(snapshot.SpeedMs, snapshot.TuckFactor);

            float groundedScale = snapshot.IsGrounded ? 1.0f : 0.0f;

            float dryScrubGain = groundedScale * (config != null
                ? MotorcycleAudioMath.ComputeTyreScrubGain(
                    snapshot.SlipRatioRear,
                    snapshot.SlipAngleRearRad,
                    roadWetness01,
                    snapshot.SpeedMs,
                    config.SlipRatioRef,
                    config.SlipAngleRefRad,
                    config.ScrubThreshold)
                : MotorcycleAudioMath.ComputeTyreScrubGain(
                    snapshot.SlipRatioRear,
                    snapshot.SlipAngleRearRad,
                    roadWetness01,
                    snapshot.SpeedMs));

            float wetSprayGain = groundedScale * (config != null
                ? MotorcycleAudioMath.ComputeWetSprayGain(
                    roadWetness01,
                    snapshot.SpeedMs,
                    config.WetSprayMinSpeedMs,
                    config.WetSprayFullSpeedMs)
                : MotorcycleAudioMath.ComputeWetSprayGain(roadWetness01, snapshot.SpeedMs));

            LastWindGain = windGain;
            LastDryScrubGain = dryScrubGain;
            LastWetSprayGain = wetSprayGain;

            if (_windSource != null)
            {
                _windSource.volume = windGain;
            }

            if (_dryScrubSource != null)
            {
                _dryScrubSource.volume = dryScrubGain;
                _dryScrubSource.pitch = math.clamp(0.85f + 0.004f * math.abs(snapshot.SpeedMs), 0.85f, 1.35f);
            }

            if (_wetSpraySource != null)
            {
                _wetSpraySource.volume = wetSprayGain;
                _wetSpraySource.pitch = math.clamp(0.90f + 0.008f * math.abs(snapshot.SpeedMs), 0.90f, 1.40f);
            }

            UpdateWeatherSnapshot(roadWetness01);
        }

        /// <summary>
        /// Switches between tunnel reverb and outdoor/rainy mixer snapshots without allocations.
        /// </summary>
        public void SetTunnelZone(bool inTunnel)
        {
            if (_inTunnel == inTunnel)
            {
                return;
            }

            _inTunnel = inTunnel;
            if (config == null)
            {
                return;
            }

            float transition = config.SnapshotTransitionSeconds;
            if (_inTunnel && config.TunnelSnapshot != null)
            {
                config.TunnelSnapshot.TransitionTo(transition);
            }
            else if (_isRainySnapshot && config.RainySnapshot != null)
            {
                config.RainySnapshot.TransitionTo(transition);
            }
            else if (config.OutdoorSnapshot != null)
            {
                config.OutdoorSnapshot.TransitionTo(transition);
            }
        }

        private void UpdateWeatherSnapshot(float roadWetness01)
        {
            bool shouldBeRainy = roadWetness01 >= 0.25f;
            if (shouldBeRainy == _isRainySnapshot)
            {
                return;
            }

            _isRainySnapshot = shouldBeRainy;
            if (_inTunnel || config == null)
            {
                return;
            }

            float transition = config.SnapshotTransitionSeconds;
            if (_isRainySnapshot && config.RainySnapshot != null)
            {
                config.RainySnapshot.TransitionTo(transition);
            }
            else if (config.OutdoorSnapshot != null)
            {
                config.OutdoorSnapshot.TransitionTo(transition);
            }
        }

        private AudioSource CreateLoopSource(AudioClip clip, AudioMixerGroup group)
        {
            AudioSource src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.loop = true;
            src.spatialBlend = 0.0f;
            src.volume = 0.0f;
            src.clip = clip;
            src.outputAudioMixerGroup = group;
            if (clip != null)
            {
                src.Play();
            }

            return src;
        }
    }
}
