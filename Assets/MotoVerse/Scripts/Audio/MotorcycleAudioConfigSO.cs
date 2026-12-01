using UnityEngine;
using UnityEngine.Audio;

namespace MotoVerse.Audio
{
    /// <summary>
    /// Data-driven audio configuration for 4-band engine synthesis, wind, tyre scrub, wet spray, and AudioMixer snapshots.
    /// </summary>
    [CreateAssetMenu(fileName = "MotorcycleAudioConfig", menuName = "MotoVerse/Audio/Motorcycle Audio Config")]
    public sealed class MotorcycleAudioConfigSO : ScriptableObject
    {
        public const int BandCount = 4;

        [Header("4-Band Engine Harmonics")]
        [Min(500f)] [SerializeField] private float idleRpm = 1300f;
        [SerializeField] private float[] bandCenters01 = { 0.12f, 0.38f, 0.66f, 0.92f };
        [SerializeField] private float[] bandHalfWidths01 = { 0.25f, 0.25f, 0.25f, 0.25f };
        [SerializeField] private float[] bandAnchorRpms = { 1800f, 5200f, 9000f, 12800f };
        [SerializeField] private AudioClip[] onLoadClips = new AudioClip[BandCount];
        [SerializeField] private AudioClip[] offLoadClips = new AudioClip[BandCount];
        [Range(0.01f, 0.2f)] [SerializeField] private float loadSmoothTauUpS = 0.035f;
        [Range(0.02f, 0.3f)] [SerializeField] private float loadSmoothTauDownS = 0.090f;

        [Header("Aerodynamic Wind")]
        [SerializeField] private AudioClip windLoopClip;
        [Min(1f)] [SerializeField] private float windMinSpeedMs = 8.0f;
        [Min(10f)] [SerializeField] private float windMaxSpeedMs = 75.0f;
        [Range(1.0f, 2.5f)] [SerializeField] private float windGamma = 1.6f;
        [Range(0f, 0.8f)] [SerializeField] private float tuckWindAttenuation = 0.40f;

        [Header("Tyre Scrub & Wet Spray")]
        [SerializeField] private AudioClip dryScrubLoopClip;
        [SerializeField] private AudioClip wetSprayLoopClip;
        [Min(0.05f)] [SerializeField] private float slipRatioRef = 0.12f;
        [Min(0.05f)] [SerializeField] private float slipAngleRefRad = 0.18f;
        [Range(0.1f, 0.8f)] [SerializeField] private float scrubThreshold = 0.30f;
        [Min(0.5f)] [SerializeField] private float wetSprayMinSpeedMs = 3.0f;
        [Min(5f)] [SerializeField] private float wetSprayFullSpeedMs = 35.0f;

        [Header("Mixer & Acoustic Snapshots")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup engineMixerGroup;
        [SerializeField] private AudioMixerGroup tyreWindMixerGroup;
        [SerializeField] private AudioMixerSnapshot outdoorSnapshot;
        [SerializeField] private AudioMixerSnapshot tunnelSnapshot;
        [SerializeField] private AudioMixerSnapshot rainySnapshot;
        [Range(0.05f, 1.5f)] [SerializeField] private float snapshotTransitionSeconds = 0.25f;

        public float IdleRpm => idleRpm;
        public float[] BandCenters01 => bandCenters01;
        public float[] BandHalfWidths01 => bandHalfWidths01;
        public float[] BandAnchorRpms => bandAnchorRpms;
        public AudioClip[] OnLoadClips => onLoadClips;
        public AudioClip[] OffLoadClips => offLoadClips;
        public float LoadSmoothTauUpS => loadSmoothTauUpS;
        public float LoadSmoothTauDownS => loadSmoothTauDownS;

        public AudioClip WindLoopClip => windLoopClip;
        public float WindMinSpeedMs => windMinSpeedMs;
        public float WindMaxSpeedMs => windMaxSpeedMs;
        public float WindGamma => windGamma;
        public float TuckWindAttenuation => tuckWindAttenuation;

        public AudioClip DryScrubLoopClip => dryScrubLoopClip;
        public AudioClip WetSprayLoopClip => wetSprayLoopClip;
        public float SlipRatioRef => slipRatioRef;
        public float SlipAngleRefRad => slipAngleRefRad;
        public float ScrubThreshold => scrubThreshold;
        public float WetSprayMinSpeedMs => wetSprayMinSpeedMs;
        public float WetSprayFullSpeedMs => wetSprayFullSpeedMs;

        public AudioMixer Mixer => audioMixer;
        public AudioMixerGroup EngineMixerGroup => engineMixerGroup;
        public AudioMixerGroup TyreWindMixerGroup => tyreWindMixerGroup;
        public AudioMixerSnapshot OutdoorSnapshot => outdoorSnapshot;
        public AudioMixerSnapshot TunnelSnapshot => tunnelSnapshot;
        public AudioMixerSnapshot RainySnapshot => rainySnapshot;
        public float SnapshotTransitionSeconds => snapshotTransitionSeconds;
    }
}
