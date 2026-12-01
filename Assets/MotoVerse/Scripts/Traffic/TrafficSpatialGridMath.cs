using Unity.Mathematics;

namespace MotoVerse.Traffic
{
    /// <summary>
    /// Pure deterministic spatial hash, IDM car-following, lane-change clearance, and LOD math (0 B GC).
    /// </summary>
    public static class TrafficSpatialGridMath
    {
        /// <summary>
        /// Computes 2D XZ grid cell coordinates for a world position.
        /// </summary>
        public static int2 ComputeCellCoords(float3 worldPos, float cellSizeM)
        {
            float invCell = 1.0f / math.max(cellSizeM, 1.0f);
            return new int2(
                (int)math.floor(worldPos.x * invCell),
                (int)math.floor(worldPos.z * invCell));
        }

        /// <summary>
        /// Computes deterministic spatial hash from integer grid cell coordinates.
        /// </summary>
        public static int ComputeCellHash(int2 cellCoords)
        {
            unchecked
            {
                return (cellCoords.x * 73856093) ^ (cellCoords.y * 19349663);
            }
        }

        /// <summary>
        /// Computes deterministic spatial hash directly from world position and cell size.
        /// </summary>
        public static int ComputeCellHash(float3 worldPos, float cellSizeM)
        {
            return ComputeCellHash(ComputeCellCoords(worldPos, cellSizeM));
        }

        /// <summary>
        /// Maps a spatial hash to a fixed-size hash table bucket index.
        /// </summary>
        public static int HashToBucketIndex(int cellHash, int bucketCount)
        {
            int count = math.max(bucketCount, 1);
            return (cellHash & 0x7FFFFFFF) % count;
        }

        /// <summary>
        /// Computes Intelligent Driver Model (IDM) desired dynamic following gap s*.
        /// </summary>
        public static float ComputeIdmDesiredGap(
            float speedMs,
            float deltaSpeedMs,
            float minGapM,
            float timeHeadwayS,
            float maxAccelMs2,
            float comfortableDecelMs2)
        {
            float v = math.max(0.0f, speedMs);
            float s0 = math.max(0.5f, minGapM);
            float t = math.max(0.1f, timeHeadwayS);
            float abSqrt = math.sqrt(math.max(maxAccelMs2 * comfortableDecelMs2, 0.0001f));
            float dynamicTerm = v * t + (v * deltaSpeedMs) / (2.0f * abSqrt);
            return s0 + math.max(0.0f, dynamicTerm);
        }

        /// <summary>
        /// Computes IDM longitudinal acceleration (m/s^2), safely clamped for zero-gap edge cases.
        /// </summary>
        public static float ComputeIdmAcceleration(
            float speedMs,
            float desiredSpeedMs,
            float gapM,
            float deltaSpeedMs,
            float minGapM,
            float timeHeadwayS,
            float maxAccelMs2,
            float comfortableDecelMs2)
        {
            float v = math.max(0.0f, speedMs);
            float v0 = math.max(desiredSpeedMs, 0.5f);
            float aMax = math.max(maxAccelMs2, 0.1f);
            float bComf = math.max(comfortableDecelMs2, 0.1f);

            float sStar = ComputeIdmDesiredGap(v, deltaSpeedMs, minGapM, timeHeadwayS, aMax, bComf);
            float sEff = math.max(gapM, 0.05f);

            float freeFlowRatio = v / v0;
            float freeFlowTerm = freeFlowRatio * freeFlowRatio * freeFlowRatio * freeFlowRatio;
            float interactionRatio = sStar / sEff;
            float interactionTerm = interactionRatio * interactionRatio;

            float accel = aMax * (1.0f - freeFlowTerm - interactionTerm);
            return math.clamp(accel, -2.5f * bComf, aMax);
        }

        /// <summary>
        /// Evaluates whether a lane change has safe lead and lag clearances.
        /// </summary>
        public static bool HasSafeLaneChangeClearance(
            float leadGapM,
            float lagGapM,
            float egoSpeedMs,
            float leadSpeedMs,
            float lagSpeedMs,
            float minLeadGapM,
            float minLagGapM,
            float safetyTimeHeadwayS)
        {
            float tSafe = math.max(0.0f, safetyTimeHeadwayS);
            float reqLead = math.max(0.0f, minLeadGapM) + math.max(0.0f, (egoSpeedMs - leadSpeedMs) * tSafe);
            float reqLag = math.max(0.0f, minLagGapM) + math.max(0.0f, (lagSpeedMs - egoSpeedMs) * tSafe);
            return leadGapM >= reqLead && lagGapM >= reqLag;
        }

        /// <summary>
        /// Evaluates distance-based LOD tier from squared distance to player.
        /// Kinematic3D &lt;= 150m, Simplified &lt;= 350m, Culled &gt; 350m.
        /// </summary>
        public static TrafficLodTier EvaluateLodTier(
            float sqrDistanceToPlayer,
            float kinematicMaxDistM = 150.0f,
            float simplifiedMaxDistM = 350.0f)
        {
            float kinSq = kinematicMaxDistM * kinematicMaxDistM;
            if (sqrDistanceToPlayer <= kinSq)
            {
                return TrafficLodTier.Kinematic3D;
            }

            float simpSq = simplifiedMaxDistM * simplifiedMaxDistM;
            return sqrDistanceToPlayer <= simpSq ? TrafficLodTier.Simplified : TrafficLodTier.Culled;
        }
    }
}
