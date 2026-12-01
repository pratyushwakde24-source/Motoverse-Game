using UnityEngine;

namespace MotoVerse.Traffic
{
    /// <summary>
    /// Data-driven configuration for pooled traffic simulation, spatial hashing, IDM car-following, and LOD budgets.
    /// </summary>
    [CreateAssetMenu(fileName = "TrafficSpawnConfig", menuName = "MotoVerse/Traffic/Traffic Spawn Config")]
    public sealed class TrafficSpawnConfigSO : ScriptableObject
    {
        [Header("Pool & Spatial Grid")]
        [Range(1, 256)] [SerializeField] private int maxActiveAgents = 64;
        [Range(5f, 100f)] [SerializeField] private float spatialCellSizeM = 25f;
        [Range(16, 512)] [SerializeField] private int spatialBucketCount = 128;

        [Header("LOD Distances (m)")]
        [Min(10f)] [SerializeField] private float kinematicLodDistanceM = 150f;
        [Min(20f)] [SerializeField] private float simplifiedLodDistanceM = 350f;

        [Header("IDM Car-Following")]
        [Min(1f)] [SerializeField] private float defaultTargetSpeedMs = 16.67f;
        [Min(0.5f)] [SerializeField] private float idmMinGapM = 2.5f;
        [Min(0.2f)] [SerializeField] private float idmTimeHeadwayS = 1.5f;
        [Min(0.2f)] [SerializeField] private float idmMaxAccelMs2 = 2.2f;
        [Min(0.5f)] [SerializeField] private float idmComfortableDecelMs2 = 3.5f;

        [Header("Performance Budget")]
        [Range(0.2f, 4.0f)] [SerializeField] private float frameBudgetMs = 2.0f;

        public int MaxActiveAgents => maxActiveAgents;
        public float SpatialCellSizeM => spatialCellSizeM;
        public int SpatialBucketCount => spatialBucketCount;
        public float KinematicLodDistanceM => kinematicLodDistanceM;
        public float SimplifiedLodDistanceM => simplifiedLodDistanceM;
        public float DefaultTargetSpeedMs => defaultTargetSpeedMs;
        public float IdmMinGapM => idmMinGapM;
        public float IdmTimeHeadwayS => idmTimeHeadwayS;
        public float IdmMaxAccelMs2 => idmMaxAccelMs2;
        public float IdmComfortableDecelMs2 => idmComfortableDecelMs2;
        public float FrameBudgetMs => frameBudgetMs;
    }
}
