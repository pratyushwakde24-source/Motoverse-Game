using System;
using Unity.Mathematics;
using UnityEngine;

namespace MotoVerse.World
{
    /// <summary>
    /// Named checkpoint node along the City Boulevard route.
    /// </summary>
    [Serializable]
    public struct CityRouteCheckpoint
    {
        public string Name;
        public Vector3 Position;
        public float TriggerRadiusM;
    }

    /// <summary>
    /// Lightweight zero-GC route checkpoint tracker for the City Boulevard circuit
    /// (StartGate -> SouthWetIntersection -> DowntownCross -> SkybridgeGate -> NorthBoulevardTurn).
    /// </summary>
    public sealed class CityRouteCheckpointSystem : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField] private CityRouteCheckpoint[] checkpoints =
        {
            new CityRouteCheckpoint { Name = "StartGate", Position = new Vector3(0.0f, 0.0f, -480.0f), TriggerRadiusM = 18.0f },
            new CityRouteCheckpoint { Name = "SouthWetIntersection", Position = new Vector3(0.0f, 0.0f, -100.0f), TriggerRadiusM = 18.0f },
            new CityRouteCheckpoint { Name = "DowntownCross", Position = new Vector3(0.0f, 0.0f, 0.0f), TriggerRadiusM = 18.0f },
            new CityRouteCheckpoint { Name = "SkybridgeGate", Position = new Vector3(0.0f, 0.0f, 275.0f), TriggerRadiusM = 18.0f },
            new CityRouteCheckpoint { Name = "NorthBoulevardTurn", Position = new Vector3(0.0f, 0.0f, 740.0f), TriggerRadiusM = 18.0f }
        };

        public int CurrentCheckpointIndex { get; private set; }
        public float DistanceToNextM { get; private set; }
        public int CompletedLaps { get; private set; }

        public int CheckpointCount => checkpoints != null ? checkpoints.Length : 0;

        public string CurrentCheckpointName =>
            checkpoints != null && (uint)CurrentCheckpointIndex < (uint)checkpoints.Length
                ? checkpoints[CurrentCheckpointIndex].Name
                : string.Empty;

        public Vector3 CurrentCheckpointPosition =>
            checkpoints != null && (uint)CurrentCheckpointIndex < (uint)checkpoints.Length
                ? checkpoints[CurrentCheckpointIndex].Position
                : Vector3.zero;

        private void Awake()
        {
            ResetRoute();
        }

        private void Update()
        {
            if (playerTransform != null)
            {
                EvaluatePlayerPosition(playerTransform.position);
            }
        }

        /// <summary>
        /// Binds the player transform at runtime or from scene builders.
        /// </summary>
        public void Configure(Transform player)
        {
            playerTransform = player;
            if (playerTransform != null)
            {
                EvaluatePlayerPosition(playerTransform.position);
            }
        }

        /// <summary>
        /// Resets checkpoint progression and lap count to initial state.
        /// </summary>
        public void ResetRoute()
        {
            CurrentCheckpointIndex = 0;
            CompletedLaps = 0;
            DistanceToNextM = 0.0f;

            if (playerTransform != null)
            {
                EvaluatePlayerPosition(playerTransform.position);
            }
        }

        /// <summary>
        /// Evaluates player position against the active checkpoint with zero managed heap allocations.
        /// </summary>
        public void EvaluatePlayerPosition(Vector3 playerWorldPos)
        {
            if (checkpoints == null || checkpoints.Length == 0)
            {
                DistanceToNextM = 0.0f;
                return;
            }

            CityRouteCheckpoint target = checkpoints[CurrentCheckpointIndex];
            float dx = target.Position.x - playerWorldPos.x;
            float dz = target.Position.z - playerWorldPos.z;
            float dist = math.sqrt(dx * dx + dz * dz);
            DistanceToNextM = dist;

            float radius = math.max(1.0f, target.TriggerRadiusM);
            if (dist <= radius)
            {
                int nextIndex = CurrentCheckpointIndex + 1;
                if (nextIndex >= checkpoints.Length)
                {
                    nextIndex = 0;
                    CompletedLaps++;
                }

                CurrentCheckpointIndex = nextIndex;
                CityRouteCheckpoint nextTarget = checkpoints[CurrentCheckpointIndex];
                float ndx = nextTarget.Position.x - playerWorldPos.x;
                float ndz = nextTarget.Position.z - playerWorldPos.z;
                DistanceToNextM = math.sqrt(ndx * ndx + ndz * ndz);
            }
        }

        /// <summary>
        /// Returns the checkpoint definition at index for validation/HUD queries.
        /// </summary>
        public CityRouteCheckpoint GetCheckpoint(int index)
        {
            return checkpoints[index];
        }
    }
}
