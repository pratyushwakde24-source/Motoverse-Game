using UnityEngine;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Chassis mass, inertia, steering geometry, and aerodynamics (<c>design/gdd/motorcycle-physics-gdd.md</c>, <c>ADR-002</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "BikeChassisConfigSO", menuName = "MotoVerse/Physics/Bike Chassis Config")]
    public sealed class BikeChassisConfigSO : ScriptableObject
    {
        [Header("Mass & Inertia")]
        [Min(50f)] public float massKg = 270.0f;
        [Min(0.5f)] public float wheelbaseM = 1.44f;
        [Min(0.1f)] public float rearAxleToComM = 0.75f;
        [Min(0.1f)] public float comHeightM = 0.58f;
        [Range(0f, 0.3f)] public float tuckComDropFraction = 0.12f;
        [Min(5f)] public float rollInertiaKgM2 = 28.0f;
        [Min(10f)] public float pitchInertiaKgM2 = 55.0f;
        [Min(10f)] public float yawInertiaKgM2 = 62.0f;
        [Min(0f)] public float pitchDampingNmSPerRad = 180.0f;

        [Header("Wheel & Fork Geometry")]
        [Range(0.25f, 0.36f)] public float frontTyreRadiusM = 0.30f;
        [Range(0.25f, 0.36f)] public float rearTyreRadiusM = 0.31f;
        [Range(0.08f, 0.16f)] public float tyreCrownRadiusM = 0.11f;
        [Range(15f, 35f)] public float frontRakeDeg = 24.0f;
        [Range(-5f, 15f)] public float rearStrutAngleDeg = 0.0f;

        [Header("Lean, Countersteer & Crash Bounds")]
        [Range(30f, 55f)] public float maxLeanDeg = 45.0f;
        [Range(55f, 80f)] public float crashLeanDeg = 68.0f;
        [Range(50f, 85f)] public float crashWheelieDeg = 72.0f;
        [Range(40f, 75f)] public float crashEndoDeg = 60.0f;
        [Min(0.5f)] public float standstillSpeedMs = 0.8f;
        [Min(1f)] public float csBlendSpeedLowMs = 3.0f;
        [Min(3f)] public float csBlendSpeedHighMs = 10.0f;
        [Min(5f)] public float fullLeanSpeedMs = 12.0f;
        [Range(15f, 40f)] public float maxSteerLockLowDeg = 28.0f;
        [Range(4f, 15f)] public float maxSteerLockHighDeg = 8.0f;
        [Min(0.01f)] public float countersteerP = 0.18f;
        [Min(0.0f)] public float countersteerD = 0.04f;
        [Min(0.0f)] public float steadyStateSteerGain = 0.12f;
        [Min(1f)] public float countersteerRollTorqueGain = 42.0f;
        [Range(0f, 0.5f)] public float wetLeanReduction = 0.22f;
        [Min(0.2f)] public float respawnTimerSec = 1.8f;

        [Header("Aerodynamics & Wall Scrape")]
        public float aeroAirDensity = 1.225f;
        [Min(0.1f)] public float aeroCdAUpright = 0.42f;
        [Min(0.1f)] public float aeroCdATucked = 0.31f;
        [Range(0f, 1f)] public float wallFrictionMu = 0.45f;
    }
}
