using UnityEngine;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Pacejka Magic Formula tyre compound, load sensitivity, camber thrust, and wet-grip scaling (<c>design/gdd/motorcycle-physics-gdd.md</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "TyreCompoundConfigSO", menuName = "MotoVerse/Physics/Tyre Compound Config")]
    public sealed class TyreCompoundConfigSO : ScriptableObject
    {
        [Header("Friction & Wetness")]
        [Range(0.70f, 1.45f)] public float dryFrictionMu = 1.05f;
        [Range(0.50f, 0.90f)] public float wetRetention = 0.74f;
        [Range(0.0f, 0.50f)] public float hydroplaneSeverity = 0.25f;
        [Min(10f)] public float hydroplaneOnsetSpeedMs = 22.0f;

        [Header("Load Sensitivity & Camber Thrust")]
        [Min(500f)] public float nominalLoadN = 1350.0f;
        [Range(0.0f, 0.25f)] public float loadSensitivity = 0.08f;
        [Range(0.2f, 1.2f)] public float camberThrust = 0.75f;

        [Header("Pacejka Magic Formula (Longitudinal)")]
        [Range(5f, 22f)] public float bx = 12.5f;
        [Range(1.1f, 2.2f)] public float cx = 1.65f;
        [Range(0.1f, 1.0f)] public float ex = 0.65f;

        [Header("Pacejka Magic Formula (Lateral)")]
        [Range(5f, 22f)] public float by = 11.5f;
        [Range(1.1f, 2.2f)] public float cy = 1.55f;
        [Range(0.1f, 1.0f)] public float ey = 0.55f;
    }
}
