using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace MotoVerse.Traffic
{
    /// <summary>
    /// Zero-GC pooled traffic simulation controller driving spline-lane agents with
    /// spatial-hash neighbor lookup, IDM car-following, and distance-based LOD tiers (&lt;= 2.0 ms budget).
    /// </summary>
    public sealed class TrafficSimulationController : MonoBehaviour
    {
        [Header("Configuration")]
        [SerializeField] private TrafficSpawnConfigSO config;
        [SerializeField] private SplineContainer[] laneSplines;
        [SerializeField] private Transform playerReference;

        private TrafficAgentState[] _agents;
        private int[] _bucketHeads;
        private int[] _agentNext;
        private float[] _cachedSplineLengths;

        private int _maxAgents = 64;
        private int _bucketCount = 128;
        private float _cellSizeM = 25f;
        private float _kinematicDistM = 150f;
        private float _simplifiedDistM = 350f;
        private float _minGapM = 2.5f;
        private float _timeHeadwayS = 1.5f;
        private float _maxAccelMs2 = 2.2f;
        private float _comfortableDecelMs2 = 3.5f;
        private bool _isInitialized;

        public int ActiveAgentCount { get; private set; }
        public int KinematicCount { get; private set; }
        public int SimplifiedCount { get; private set; }
        public int CulledCount { get; private set; }

        private void Awake()
        {
            InitializePool();
        }

        private void Update()
        {
            float3 playerPos = playerReference != null ? (float3)playerReference.position : float3.zero;
            StepSimulation(Time.deltaTime, playerPos);
        }

        /// <summary>
        /// Pre-allocates fixed agent pool and spatial hash arrays. Call once at startup.
        /// </summary>
        public void InitializePool()
        {
            if (config != null)
            {
                _maxAgents = math.max(1, config.MaxActiveAgents);
                _bucketCount = math.max(16, config.SpatialBucketCount);
                _cellSizeM = math.max(1f, config.SpatialCellSizeM);
                _kinematicDistM = config.KinematicLodDistanceM;
                _simplifiedDistM = config.SimplifiedLodDistanceM;
                _minGapM = config.IdmMinGapM;
                _timeHeadwayS = config.IdmTimeHeadwayS;
                _maxAccelMs2 = config.IdmMaxAccelMs2;
                _comfortableDecelMs2 = config.IdmComfortableDecelMs2;
            }

            _agents = new TrafficAgentState[_maxAgents];
            _bucketHeads = new int[_bucketCount];
            _agentNext = new int[_maxAgents];

            int splineCount = laneSplines != null ? laneSplines.Length : 0;
            _cachedSplineLengths = new float[splineCount];
            for (int i = 0; i < splineCount; i++)
            {
                _cachedSplineLengths[i] = laneSplines[i] != null ? math.max(1f, laneSplines[i].CalculateLength()) : 100f;
            }

            _isInitialized = true;
        }

        /// <summary>
        /// Registers or updates an agent slot in the pre-allocated pool (0 B GC).
        /// </summary>
        public void SetAgentState(int index, in TrafficAgentState state)
        {
            if (!_isInitialized)
            {
                InitializePool();
            }

            if ((uint)index < (uint)_agents.Length)
            {
                _agents[index] = state;
            }
        }

        public TrafficAgentState GetAgentState(int index)
        {
            return _agents[index];
        }

        /// <summary>
        /// Advances all active agents with zero per-frame managed heap allocations.
        /// </summary>
        public void StepSimulation(float dt, float3 playerWorldPos)
        {
            if (!_isInitialized)
            {
                InitializePool();
            }

            float clampedDt = math.clamp(dt, 0.0f, 0.05f);
            RebuildSpatialHash();

            int active = 0;
            int kin = 0;
            int simp = 0;
            int culled = 0;

            for (int i = 0; i < _agents.Length; i++)
            {
                ref TrafficAgentState agent = ref _agents[i];
                if (agent.IsActive == 0)
                {
                    continue;
                }

                active++;

                float sqrDist = math.lengthsq(agent.WorldPosition - playerWorldPos);
                agent.LodTier = TrafficSpatialGridMath.EvaluateLodTier(sqrDist, _kinematicDistM, _simplifiedDistM);

                switch (agent.LodTier)
                {
                    case TrafficLodTier.Kinematic3D:
                        kin++;
                        break;
                    case TrafficLodTier.Simplified:
                        simp++;
                        break;
                    default:
                        culled++;
                        break;
                }

                FindNearestLeadAgent(i, in agent, out float leadGapM, out float leadSpeedMs);

                float deltaV = agent.SpeedMs - leadSpeedMs;
                float accel = TrafficSpatialGridMath.ComputeIdmAcceleration(
                    agent.SpeedMs,
                    agent.TargetSpeedMs,
                    leadGapM,
                    deltaV,
                    _minGapM,
                    _timeHeadwayS,
                    _maxAccelMs2,
                    _comfortableDecelMs2);

                agent.AccelerationMs2 = accel;
                agent.IsBraking = accel < -0.5f ? (byte)1 : (byte)0;
                agent.SpeedMs = math.max(0.0f, agent.SpeedMs + accel * clampedDt);
                agent.SplineDistanceM += agent.SpeedMs * clampedDt;

                UpdateAgentTransformOnSpline(ref agent);
            }

            ActiveAgentCount = active;
            KinematicCount = kin;
            SimplifiedCount = simp;
            CulledCount = culled;
        }

        private void RebuildSpatialHash()
        {
            for (int b = 0; b < _bucketHeads.Length; b++)
            {
                _bucketHeads[b] = -1;
            }

            for (int i = 0; i < _agents.Length; i++)
            {
                if (_agents[i].IsActive == 0)
                {
                    _agentNext[i] = -1;
                    continue;
                }

                int hash = TrafficSpatialGridMath.ComputeCellHash(_agents[i].WorldPosition, _cellSizeM);
                int bucket = TrafficSpatialGridMath.HashToBucketIndex(hash, _bucketCount);
                _agentNext[i] = _bucketHeads[bucket];
                _bucketHeads[bucket] = i;
            }
        }

        private void FindNearestLeadAgent(int selfIndex, in TrafficAgentState self, out float bestGapM, out float bestLeadSpeedMs)
        {
            bestGapM = 500.0f;
            bestLeadSpeedMs = self.TargetSpeedMs;

            int2 selfCell = TrafficSpatialGridMath.ComputeCellCoords(self.WorldPosition, _cellSizeM);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    int hash = TrafficSpatialGridMath.ComputeCellHash(new int2(selfCell.x + dx, selfCell.y + dz));
                    int bucket = TrafficSpatialGridMath.HashToBucketIndex(hash, _bucketCount);
                    int candidateIdx = _bucketHeads[bucket];

                    while (candidateIdx >= 0)
                    {
                        if (candidateIdx != selfIndex)
                        {
                            ref readonly TrafficAgentState other = ref _agents[candidateIdx];
                            if (other.IsActive != 0 &&
                                other.SplineIndex == self.SplineIndex &&
                                other.LaneIndex == self.LaneIndex)
                            {
                                float gap = other.SplineDistanceM - self.SplineDistanceM - other.VehicleLengthM;
                                if (gap > 0.0f && gap < bestGapM)
                                {
                                    bestGapM = gap;
                                    bestLeadSpeedMs = other.SpeedMs;
                                }
                            }
                        }

                        candidateIdx = _agentNext[candidateIdx];
                    }
                }
            }
        }

        private void UpdateAgentTransformOnSpline(ref TrafficAgentState agent)
        {
            if (laneSplines != null &&
                (uint)agent.SplineIndex < (uint)laneSplines.Length &&
                laneSplines[agent.SplineIndex] != null)
            {
                float length = _cachedSplineLengths[agent.SplineIndex];
                if (agent.SplineDistanceM >= length)
                {
                    agent.SplineDistanceM -= length;
                }

                float t = math.saturate(agent.SplineDistanceM / length);
                laneSplines[agent.SplineIndex].Evaluate(t, out float3 pos, out float3 tangent, out float3 up);
                agent.WorldPosition = pos;
                if (math.lengthsq(tangent) > 1e-6f)
                {
                    agent.WorldRotation = quaternion.LookRotationSafe(math.normalize(tangent), math.normalize(up));
                }
            }
            else
            {
                float3 forward = math.mul(agent.WorldRotation, new float3(0f, 0f, 1f));
                agent.WorldPosition += forward * (agent.SpeedMs * 0.0f);
            }
        }
    }
}
