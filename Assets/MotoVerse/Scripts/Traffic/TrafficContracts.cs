using System.Runtime.InteropServices;
using Unity.Mathematics;

namespace MotoVerse.Traffic
{
    /// <summary>
    /// Traffic vehicle classification for sizing, speed, and LOD visuals.
    /// </summary>
    public enum TrafficVehicleClass : byte
    {
        Sedan = 0,
        Hatchback = 1,
        Suv = 2,
        Van = 3,
        Truck = 4,
        SportsCar = 5
    }

    /// <summary>
    /// Distance-based LOD tier for traffic agents.
    /// </summary>
    public enum TrafficLodTier : byte
    {
        Kinematic3D = 0,
        Simplified = 1,
        Culled = 2
    }

    /// <summary>
    /// Blittable traffic agent state struct for zero-GC pooled simulation.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct TrafficAgentState
    {
        public int AgentId;
        public int SplineIndex;
        public int LaneIndex;
        public float SplineDistanceM;
        public float SpeedMs;
        public float TargetSpeedMs;
        public float AccelerationMs2;
        public float VehicleLengthM;
        public float3 WorldPosition;
        public quaternion WorldRotation;
        public TrafficVehicleClass VehicleClass;
        public TrafficLodTier LodTier;
        public byte IsBraking;
        public byte IsActive;
    }
}
