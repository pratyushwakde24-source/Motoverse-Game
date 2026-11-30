using UnityEngine;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Engine torque curve, 6-speed gearbox ratios, and quickshifter parameters (<c>design/gdd/motorcycle-physics-gdd.md</c>).
    /// Bakes <see cref="torqueCurve"/> to a fixed LUT on load for zero-allocation <c>FixedUpdate</c> lookups.
    /// </summary>
    [CreateAssetMenu(fileName = "EnginePowertrainConfigSO", menuName = "MotoVerse/Physics/Engine Powertrain Config")]
    public sealed class EnginePowertrainConfigSO : ScriptableObject
    {
        private const int LutSize = 65;

        [Header("RPM & Inertia")]
        [Min(800f)] public float idleRpm = 1300.0f;
        [Min(2000f)] public float launchRpm = 4500.0f;
        [Min(6000f)] public float redlineRpm = 12000.0f;
        [Min(100f)] public float revLimiterHysteresisRpm = 350.0f;
        [Range(0.02f, 0.20f)] public float rpmLagSec = 0.06f;

        [Header("Torque & Braking")]
        [Min(20f)] public float peakTorqueNm = 114.0f;
        [Min(2f)] public float maxEngineBrakeNm = 14.0f;
        [Range(0.75f, 0.98f)] public float drivetrainEfficiency = 0.90f;
        public AnimationCurve torqueCurve = new AnimationCurve(
            new Keyframe(0.00f, 0.30f),
            new Keyframe(0.11f, 0.42f),
            new Keyframe(0.376f, 0.72f),
            new Keyframe(0.65f, 0.95f),
            new Keyframe(0.80f, 1.00f),
            new Keyframe(0.95f, 0.92f),
            new Keyframe(1.00f, 0.80f));

        [Header("Gearbox (0 = Neutral, 1..6 = Forward)")]
        [Min(1.0f)] public float finalDriveRatio = 2.88f;
        public float[] gearRatios = { 0.00f, 2.65f, 2.05f, 1.74f, 1.55f, 1.38f, 1.24f };
        [Range(40, 250)] public int quickshifterCutMs = 100;
        [Range(10, 100)] public int quickshifterRampMs = 40;

        [Header("Brakes")]
        [Min(200f)] public float maxFrontBrakeTorqueNm = 1850.0f;
        [Min(100f)] public float maxRearBrakeTorqueNm = 680.0f;

        private float[] _torqueLut;

        private void OnEnable()
        {
            BakeTorqueLut();
        }

        private void OnValidate()
        {
            BakeTorqueLut();
        }

        public void BakeTorqueLut()
        {
            if (_torqueLut == null || _torqueLut.Length != LutSize)
            {
                _torqueLut = new float[LutSize];
            }

            for (int i = 0; i < LutSize; i++)
            {
                float t = i / (float)(LutSize - 1);
                _torqueLut[i] = torqueCurve != null ? Mathf.Clamp(torqueCurve.Evaluate(t), 0.1f, 1.2f) : 1.0f;
            }
        }

        /// <summary>
        /// Zero-allocation normalized torque lookup from <paramref name="rpmNormalized"/> in [0, 1].
        /// </summary>
        public float EvaluateTorqueNormalized(float rpmNormalized)
        {
            if (_torqueLut == null || _torqueLut.Length != LutSize)
            {
                BakeTorqueLut();
            }

            float clamped = Mathf.Clamp01(rpmNormalized) * (LutSize - 1);
            int idx0 = (int)clamped;
            int idx1 = Mathf.Min(idx0 + 1, LutSize - 1);
            float frac = clamped - idx0;
            return Mathf.Lerp(_torqueLut[idx0], _torqueLut[idx1], frac);
        }
    }
}
