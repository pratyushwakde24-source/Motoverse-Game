using UnityEngine;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Electronic rider aids (ABS, TCS, EBS, Stability Assist) thresholds and damping (<c>design/gdd/motorcycle-physics-gdd.md</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "StabilityAssistConfigSO", menuName = "MotoVerse/Physics/Stability Assist Config")]
    public sealed class StabilityAssistConfigSO : ScriptableObject
    {
        [Header("Roll & Gyro Stabilization")]
        [Min(0f)] public float rollDamp = 110.0f;
        [Min(0f)] public float speedDampScale = 0.025f;
        [Min(0f)] public float uprightReturn = 240.0f;
        [Min(0f)] public float gyroGain = 160.0f;
        [Min(5f)] public float gyroRefSpeedMs = 25.0f;

        [Header("Rear Slide Yaw Damping")]
        [Range(0.08f, 0.40f)] public float rearSlideThreshRad = 0.21f;
        [Min(0f)] public float yawDampGain = 950.0f;

        [Header("Electronic Aids (ABS / TCS / EBS)")]
        [Range(-0.35f, -0.05f)] public float absSlipThreshold = -0.14f;
        [Range(0.05f, 0.30f)] public float tcsSlipThreshold = 0.12f;
        [Range(-0.35f, -0.05f)] public float ebsSlipThreshold = -0.15f;
        [Range(8f, 35f)] public float antiWheelieDeg = 18.0f;
        [Min(100f)] public float antiStoppieRearLoadMinN = 180.0f;
    }
}
