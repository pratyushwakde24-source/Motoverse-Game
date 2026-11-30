using UnityEngine;

namespace MotoVerse.RiderIK
{
    public enum RiderArchetype
    {
        SportTuck = 0,
        StreetNeutral = 1,
        AdventureUpright = 2
    }

    /// <summary>
    /// Externalized rider posture, hang-off, aero tuck, apex look-ahead, and foot-dab tuning
    /// (<c>design/gdd/rider-ik-animation-gdd.md</c>, <c>ADR-008</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "RiderPostureConfigSO", menuName = "MotoVerse/RiderIK/Rider Posture Config")]
    public sealed class RiderPostureConfigSO : ScriptableObject
    {
        [Header("Archetype")]
        public RiderArchetype archetype = RiderArchetype.StreetNeutral;

        [Header("Base Posture")]
        public Vector3 pelvisSeatLocalPos = new Vector3(0f, 0.84f, -0.14f);
        [Range(0f, 55f)] public float baseTorsoPitchDeg = 18.0f;
        [Range(10f, 65f)] public float tuckTorsoPitchDeg = 38.0f;
        public Vector3 pelvisTuckLocalOffset = new Vector3(0f, -0.05f, -0.08f);

        [Header("Hang-Off & Knee Drop")]
        [Range(5f, 25f)] public float hangStartDeg = 12.0f;
        [Range(25f, 55f)] public float hangFullDeg = 45.0f;
        [Range(0.04f, 0.25f)] public float maxHipOffsetM = 0.15f;
        [Range(0f, 22f)] public float maxCounterRollDeg = 12.0f;
        [Range(0.05f, 0.42f)] public float maxKneeFlareM = 0.24f;
        [Range(0f, 0.20f)] public float maxKneeDropM = 0.10f;
        [Range(0f, 0.8f)] public float hangTuckAttenuation = 0.35f;
        [Range(0.05f, 0.30f)] public float hangSmoothTimeSec = 0.13f;

        [Header("Aero Tuck")]
        [Range(15f, 40f)] public float autoTuckStartSpeedMs = 25.0f;
        [Range(35f, 75f)] public float autoTuckFullSpeedMs = 50.0f;
        [Range(5f, 25f)] public float autoTuckMaxLeanDeg = 12.0f;
        [Range(0.05f, 0.40f)] public float tuckSmoothTimeSec = 0.16f;
        [Range(0f, 0.20f)] public float elbowTuckInwardM = 0.09f;

        [Header("Apex Look-Ahead")]
        [Range(0.8f, 2.5f)] public float lookTimeBaseSec = 1.50f;
        [Range(1.5f, 3.5f)] public float lookTimeMaxSec = 2.50f;
        [Range(0f, 0.08f)] public float lookSpeedGain = 0.02f;
        [Range(0.2f, 1.5f)] public float apexYawGain = 0.85f;
        [Range(2f, 15f)] public float minLookDistanceM = 6.0f;
        [Range(0.8f, 1.8f)] public float lookEyeHeightM = 1.32f;
        [Range(20f, 75f)] public float maxNeckYawDeg = 55.0f;
        [Range(10f, 40f)] public float maxNeckPitchDeg = 25.0f;
        [Range(0f, 25f)] public float maxNeckRollDeg = 15.0f;
        [Range(0.04f, 0.25f)] public float headSmoothTimeSec = 0.10f;

        [Header("Low-Speed Foot Dab")]
        [Range(0.8f, 2.2f)] public float dabFullSpeedMs = 1.67f;
        [Range(2.0f, 4.0f)] public float dabStartSpeedMs = 2.78f;
        [Range(0.05f, 0.35f)] public float dabGroundDropM = 0.18f;
        [Range(0.05f, 0.35f)] public float dabOutwardOffsetM = 0.14f;
    }
}
