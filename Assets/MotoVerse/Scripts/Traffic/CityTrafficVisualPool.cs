using System;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

namespace MotoVerse.Traffic
{
    /// <summary>
    /// Stop-line definition for intersection red-light enforcement.
    /// </summary>
    [Serializable]
    public struct TrafficStopLine
    {
        [Tooltip("0 = North/South corridor (checks Z coordinate), 1 = East/West corridor (checks X coordinate).")]
        public int SignalGroupId;
        public float StopLineCoord;
        [Tooltip("+1 for vehicles travelling in +Z/+X direction, -1 for -Z/-X direction.")]
        public float ApproachDirectionSign;
        [Tooltip("Lateral corridor half-width around crossAxisCenter to match this intersection.")]
        public float CrossAxisCenter;
        public float CrossAxisHalfWidthM;
    }

    /// <summary>
    /// Zero-GC pooled visual bridge connecting TrafficSimulationController agents to City_TrafficSedan
    /// GameObject instances, spline evaluation on Y = 0.00 m, red-light stop lines, and player braking.
    /// </summary>
    public sealed class CityTrafficVisualPool : MonoBehaviour
    {
        [Header("Core References")]
        [SerializeField] private TrafficSimulationController simulationController;
        [SerializeField] private SplineContainer[] laneSplines;
        [SerializeField] private GameObject vehiclePrefab;
        [SerializeField] private CityTrafficSignalController signalController;
        [SerializeField] private Transform playerTransform;

        [Header("Pool & Kinematics")]
        [Range(1, 64)] [SerializeField] private int poolSize = 24;
        [Min(5.0f)] [SerializeField] private float defaultTargetSpeedMs = 13.89f;
        [Min(2.0f)] [SerializeField] private float vehicleLengthM = 4.5f;
        [Min(2.0f)] [SerializeField] private float stopLineBrakingDistM = 18.0f;
        [Min(2.0f)] [SerializeField] private float playerBrakingDistM = 14.0f;
        [Min(1.0f)] [SerializeField] private float emergencyDecelMs2 = 8.5f;

        [Header("Intersection Stop Lines")]
        [SerializeField] private TrafficStopLine[] stopLines =
        {
            // South Wet Intersection (Z = -125..-75)
            new TrafficStopLine { SignalGroupId = 0, StopLineCoord = -128.0f, ApproachDirectionSign = 1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f },
            new TrafficStopLine { SignalGroupId = 0, StopLineCoord = -72.0f, ApproachDirectionSign = -1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f },
            // Downtown Cross (Z = 0, X = 0)
            new TrafficStopLine { SignalGroupId = 0, StopLineCoord = -10.0f, ApproachDirectionSign = 1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f },
            new TrafficStopLine { SignalGroupId = 0, StopLineCoord = 10.0f, ApproachDirectionSign = -1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f },
            new TrafficStopLine { SignalGroupId = 1, StopLineCoord = -12.0f, ApproachDirectionSign = 1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f },
            new TrafficStopLine { SignalGroupId = 1, StopLineCoord = 12.0f, ApproachDirectionSign = -1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f },
            // Skybridge Wet Intersection (Z = 250..300)
            new TrafficStopLine { SignalGroupId = 0, StopLineCoord = 247.0f, ApproachDirectionSign = 1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f },
            new TrafficStopLine { SignalGroupId = 0, StopLineCoord = 303.0f, ApproachDirectionSign = -1.0f, CrossAxisCenter = 0.0f, CrossAxisHalfWidthM = 10.0f }
        };

        private GameObject[] _pooledVehicles;
        private Transform[] _pooledTransforms;
        private bool[] _pooledActiveStates;
        private float[] _splineLengths;
        private float[] _agentNominalSpeeds;
        private bool _isInitialized;

        public int PoolSize => poolSize;
        public bool IsInitialized => _isInitialized;

        private void Start()
        {
            InitializeVisualPool();
        }

        private void LateUpdate()
        {
            StepVisualsAndTrafficRules(Time.deltaTime);
        }

        /// <summary>
        /// Configures dependencies from a runtime or editor scene builder.
        /// </summary>
        public void Configure(
            TrafficSimulationController sim,
            SplineContainer[] splines,
            GameObject prefab,
            CityTrafficSignalController signals,
            Transform player)
        {
            simulationController = sim;
            laneSplines = splines;
            vehiclePrefab = prefab;
            signalController = signals;
            playerTransform = player;
        }

        /// <summary>
        /// Overrides stop-line definitions before or after initialization.
        /// </summary>
        public void ConfigureStopLines(TrafficStopLine[] customStopLines)
        {
            stopLines = customStopLines;
        }

        /// <summary>
        /// Pre-allocates the visual pool and distributes agents across laneSplines via TrafficSimulationController.
        /// </summary>
        public void InitializeVisualPool()
        {
            if (_isInitialized)
            {
                return;
            }

            if (simulationController == null)
            {
                simulationController = GetComponent<TrafficSimulationController>();
            }

            if (simulationController != null)
            {
                simulationController.InitializePool();
            }

            int count = math.max(1, poolSize);
            _pooledVehicles = new GameObject[count];
            _pooledTransforms = new Transform[count];
            _pooledActiveStates = new bool[count];
            _agentNominalSpeeds = new float[count];

            int splineCount = laneSplines != null ? laneSplines.Length : 0;
            _splineLengths = new float[splineCount];
            for (int s = 0; s < splineCount; s++)
            {
                _splineLengths[s] = laneSplines[s] != null ? math.max(1.0f, laneSplines[s].CalculateLength()) : 100.0f;
            }

            for (int i = 0; i < count; i++)
            {
                if (vehiclePrefab != null)
                {
                    GameObject instance = Instantiate(vehiclePrefab, transform);
                    instance.name = $"City_TrafficSedan_{i:00}";
                    instance.SetActive(false);
                    _pooledVehicles[i] = instance;
                    _pooledTransforms[i] = instance.transform;
                }

                _pooledActiveStates[i] = false;
                _agentNominalSpeeds[i] = defaultTargetSpeedMs;

                if (simulationController != null)
                {
                    int splineIdx = splineCount > 0 ? i % splineCount : 0;
                    float splineLen = splineCount > 0 ? _splineLengths[splineIdx] : 100.0f;
                    int agentsPerSpline = splineCount > 0 ? math.max(1, (count + splineCount - 1) / splineCount) : count;
                    int slotOnSpline = splineCount > 0 ? i / splineCount : i;
                    float initialDist = (slotOnSpline / (float)agentsPerSpline) * splineLen;

                    float3 worldPos = new float3(i * 12.0f, 0.0f, 0.0f);
                    quaternion worldRot = quaternion.identity;
                    EvaluateSplineOnGround(splineIdx, initialDist, ref worldPos, ref worldRot);

                    var state = new TrafficAgentState
                    {
                        AgentId = i,
                        SplineIndex = splineIdx,
                        LaneIndex = splineIdx,
                        SplineDistanceM = initialDist,
                        SpeedMs = defaultTargetSpeedMs * 0.75f,
                        TargetSpeedMs = defaultTargetSpeedMs,
                        AccelerationMs2 = 0.0f,
                        VehicleLengthM = vehicleLengthM,
                        WorldPosition = worldPos,
                        WorldRotation = worldRot,
                        VehicleClass = TrafficVehicleClass.Sedan,
                        LodTier = TrafficLodTier.Culled,
                        IsBraking = 0,
                        IsActive = 1
                    };

                    simulationController.SetAgentState(i, in state);
                }
            }

            _isInitialized = true;
        }

        /// <summary>
        /// Evaluates spline transforms, signal stop-lines, player braking, and LOD visibility with 0 B GC.
        /// </summary>
        public void StepVisualsAndTrafficRules(float dt)
        {
            if (!_isInitialized)
            {
                InitializeVisualPool();
            }

            if (simulationController == null)
            {
                return;
            }

            float clampedDt = math.clamp(dt, 0.0f, 0.05f);
            bool hasPlayer = playerTransform != null;
            float3 playerPos = hasPlayer ? (float3)playerTransform.position : float3.zero;
            playerPos.y = 0.0f;

            for (int i = 0; i < _pooledVehicles.Length; i++)
            {
                TrafficAgentState state = simulationController.GetAgentState(i);
                if (state.IsActive == 0)
                {
                    SetPooledVehicleActive(i, false);
                    continue;
                }

                bool stateDirty = false;

                if (laneSplines != null &&
                    (uint)state.SplineIndex < (uint)laneSplines.Length &&
                    laneSplines[state.SplineIndex] != null)
                {
                    float len = _splineLengths[state.SplineIndex];
                    if (state.SplineDistanceM >= len)
                    {
                        state.SplineDistanceM -= len;
                    }
                    else if (state.SplineDistanceM < 0.0f)
                    {
                        state.SplineDistanceM += len;
                    }

                    float3 pos = state.WorldPosition;
                    quaternion rot = state.WorldRotation;
                    EvaluateSplineOnGround(state.SplineIndex, state.SplineDistanceM, ref pos, ref rot);
                    state.WorldPosition = pos;
                    state.WorldRotation = rot;
                    stateDirty = true;
                }
                else if (math.abs(state.WorldPosition.y) > 1e-4f)
                {
                    state.WorldPosition.y = 0.0f;
                    stateDirty = true;
                }

                float3 forwardXZ = math.mul(state.WorldRotation, new float3(0.0f, 0.0f, 1.0f));
                forwardXZ.y = 0.0f;
                float fwdLenSq = math.lengthsq(forwardXZ);
                forwardXZ = fwdLenSq > 1e-6f ? forwardXZ * math.rsqrt(fwdLenSq) : new float3(0.0f, 0.0f, 1.0f);

                bool shouldStop = ShouldStopAtRedLight(state.WorldPosition, forwardXZ);
                if (!shouldStop && hasPlayer)
                {
                    shouldStop = ShouldBrakeForPlayer(state.WorldPosition, forwardXZ, playerPos);
                }

                if (shouldStop)
                {
                    state.TargetSpeedMs = 0.0f;
                    state.SpeedMs = math.max(0.0f, state.SpeedMs - emergencyDecelMs2 * clampedDt);
                    state.IsBraking = 1;
                    stateDirty = true;
                }
                else if (state.TargetSpeedMs < 0.5f)
                {
                    state.TargetSpeedMs = _agentNominalSpeeds[i];
                    stateDirty = true;
                }

                if (stateDirty)
                {
                    simulationController.SetAgentState(i, in state);
                }

                bool showKinematic = state.LodTier == TrafficLodTier.Kinematic3D;
                SetPooledVehicleActive(i, showKinematic);

                if (showKinematic && _pooledTransforms[i] != null)
                {
                    _pooledTransforms[i].SetPositionAndRotation(state.WorldPosition, state.WorldRotation);
                }
            }
        }

        private void EvaluateSplineOnGround(int splineIdx, float distanceM, ref float3 outPos, ref quaternion outRot)
        {
            if (laneSplines == null || (uint)splineIdx >= (uint)laneSplines.Length || laneSplines[splineIdx] == null)
            {
                outPos.y = 0.0f;
                return;
            }

            float len = _splineLengths[splineIdx];
            float t = math.saturate(distanceM / math.max(1.0f, len));
            laneSplines[splineIdx].Evaluate(t, out float3 pos, out float3 tangent, out float3 _);

            pos.y = 0.0f;
            outPos = pos;

            tangent.y = 0.0f;
            if (math.lengthsq(tangent) > 1e-6f)
            {
                outRot = quaternion.LookRotationSafe(math.normalize(tangent), new float3(0.0f, 1.0f, 0.0f));
            }
        }

        private bool ShouldStopAtRedLight(float3 worldPos, float3 forwardXZ)
        {
            if (signalController == null || stopLines == null)
            {
                return false;
            }

            for (int i = 0; i < stopLines.Length; i++)
            {
                TrafficStopLine line = stopLines[i];
                if (!signalController.IsRedForGroup(line.SignalGroupId))
                {
                    continue;
                }

                if (line.SignalGroupId == 0)
                {
                    // North/South corridor moves along Z; check X corridor alignment
                    if (math.abs(worldPos.x - line.CrossAxisCenter) > line.CrossAxisHalfWidthM)
                    {
                        continue;
                    }

                    if (forwardXZ.z * line.ApproachDirectionSign <= 0.35f)
                    {
                        continue;
                    }

                    float distToLine = (line.StopLineCoord - worldPos.z) * line.ApproachDirectionSign;
                    if (distToLine >= -0.5f && distToLine <= stopLineBrakingDistM)
                    {
                        return true;
                    }
                }
                else if (line.SignalGroupId == 1)
                {
                    // East/West corridor moves along X; check Z corridor alignment
                    if (math.abs(worldPos.z - line.CrossAxisCenter) > line.CrossAxisHalfWidthM)
                    {
                        continue;
                    }

                    if (forwardXZ.x * line.ApproachDirectionSign <= 0.35f)
                    {
                        continue;
                    }

                    float distToLine = (line.StopLineCoord - worldPos.x) * line.ApproachDirectionSign;
                    if (distToLine >= -0.5f && distToLine <= stopLineBrakingDistM)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private bool ShouldBrakeForPlayer(float3 vehiclePos, float3 forwardXZ, float3 playerPos)
        {
            float3 toPlayer = playerPos - vehiclePos;
            toPlayer.y = 0.0f;
            float distSq = math.lengthsq(toPlayer);
            if (distSq > playerBrakingDistM * playerBrakingDistM || distSq < 1e-4f)
            {
                return false;
            }

            float forwardDist = math.dot(toPlayer, forwardXZ);
            if (forwardDist <= 0.0f)
            {
                return false;
            }

            float3 lateralVec = toPlayer - forwardXZ * forwardDist;
            return math.lengthsq(lateralVec) <= 6.25f; // <= 2.5 m lateral clearance
        }

        private void SetPooledVehicleActive(int index, bool active)
        {
            if (_pooledActiveStates[index] == active)
            {
                return;
            }

            _pooledActiveStates[index] = active;
            if (_pooledVehicles[index] != null)
            {
                _pooledVehicles[index].SetActive(active);
            }
        }
    }
}
