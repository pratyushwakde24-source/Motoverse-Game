using UnityEngine;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Front telescopic fork &amp; rear monoshock spring-damper parameters (<c>design/gdd/motorcycle-physics-gdd.md</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "SuspensionConfigSO", menuName = "MotoVerse/Physics/Suspension Config")]
    public sealed class SuspensionConfigSO : ScriptableObject
    {
        [Header("Front Fork")]
        [Min(0.15f)] public float frontFreeLengthM = 0.34f;
        [Range(0.06f, 0.26f)] public float frontTravelM = 0.12f;
        [Min(0f)] public float frontPreloadN = 350.0f;
        [Min(2000f)] public float frontSpringRateNPerM = 18000.0f;
        [Min(100f)] public float frontBumpDamping = 1600.0f;
        [Min(100f)] public float frontReboundDamping = 2200.0f;

        [Header("Rear Swingarm")]
        [Min(0.15f)] public float rearFreeLengthM = 0.32f;
        [Range(0.06f, 0.26f)] public float rearTravelM = 0.12f;
        [Min(0f)] public float rearPreloadN = 500.0f;
        [Min(2000f)] public float rearSpringRateNPerM = 34000.0f;
        [Min(100f)] public float rearBumpDamping = 2200.0f;
        [Min(100f)] public float rearReboundDamping = 3000.0f;

        [Header("Bump Stop & Impact")]
        [Min(1e5f)] public float bumpStopStiffness = 3500000.0f;
        [Min(2.0f)] public float crashCompressionVelMs = 6.5f;
        [Min(5000f)] public float maxSuspensionForceN = 18000.0f;
    }
}
