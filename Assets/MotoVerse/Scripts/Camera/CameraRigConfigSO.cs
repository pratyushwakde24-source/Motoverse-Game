using UnityEngine;

namespace MotoVerse.Camera
{
    /// <summary>
    /// Externalized Cinemachine 3.x chase camera parameters (<c>design/gdd/camera-system-gdd.md</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "CameraRigConfigSO", menuName = "MotoVerse/Camera/Camera Rig Config")]
    public sealed class CameraRigConfigSO : ScriptableObject
    {
        [Header("Follow Framing")]
        [Min(1.5f)] public float baseDistanceM = 3.40f;
        [Min(0.5f)] public float baseHeightM = 1.45f;
        [Range(0f, 1.5f)] public float speedPullbackM = 0.50f;
        [Min(0f)] public float lookAheadHeightM = 1.05f;
        [Min(0f)] public float lookAheadForwardM = 2.40f;

        [Header("Corner Apex Look-Ahead")]
        [Range(0f, 0.35f)] public float apexLookLeanGain = 0.18f;
        [Range(0f, 0.25f)] public float apexLookYawRateGain = 0.08f;
        [Range(0f, 18f)] public float maxApexLookYawDeg = 12.0f;
        [Range(0.04f, 0.35f)] public float apexLookSmoothingSec = 0.14f;

        [Header("Speed-Linked FOV")]
        [Range(50f, 80f)] public float baseFovDeg = 60.0f;
        [Range(0f, 22f)] public float maxSpeedFovDeltaDeg = 14.0f;
        [Range(0f, 5f)] public float tuckFovDeltaDeg = 2.0f;
        [Min(1f)] public float fovMinSpeedMs = 5.0f;
        [Min(10f)] public float fovMaxSpeedMs = 75.0f;
        [Range(0.05f, 0.40f)] public float fovSmoothingSec = 0.18f;

        [Header("Horizon-Roll Clamping (Anti-Motion-Sickness)")]
        [Range(0f, 0.5f)] public float rollFollowScale = 0.26f;
        [Range(0f, 15f)] public float maxHorizonRollDeg = 12.0f;
        [Range(0.04f, 0.30f)] public float rollSmoothingSec = 0.11f;
        [Range(0.02f, 0.25f)] public float yawSmoothingSec = 0.08f;
    }
}
