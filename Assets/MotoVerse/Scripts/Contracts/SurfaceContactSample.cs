using Unity.Mathematics;

namespace MotoVerse.Contracts
{
    /// <summary>
    /// Road surface material classification (<c>design/gdd/road-world-streaming-gdd.md</c>).
    /// </summary>
    public enum SurfaceTypeId : byte
    {
        Asphalt = 0,
        WetPuddle = 1,
        CircuitKerb = 2,
        ConcreteTunnel = 3,
        GravelShoulder = 4
    }

    /// <summary>
    /// Sampled surface properties at a tyre contact patch.
    /// </summary>
    public readonly struct SurfaceContactSample
    {
        public readonly SurfaceTypeId SurfaceId;
        public readonly float MuRoadType;
        public readonly float BumpHeight;
        public readonly float3 BankingNormal;
        public readonly float LocalWetness;
        public readonly bool IsPitLaneSpeedLimited;

        public SurfaceContactSample(
            SurfaceTypeId surfaceId,
            float muRoadType,
            float bumpHeight,
            float3 bankingNormal,
            float localWetness,
            bool isPitLaneSpeedLimited = false)
        {
            SurfaceId = surfaceId;
            MuRoadType = muRoadType;
            BumpHeight = bumpHeight;
            BankingNormal = bankingNormal;
            LocalWetness = localWetness;
            IsPitLaneSpeedLimited = isPitLaneSpeedLimited;
        }

        public static SurfaceContactSample DryAsphalt =>
            new SurfaceContactSample(SurfaceTypeId.Asphalt, 1.0f, 0.0f, new float3(0f, 1f, 0f), 0.0f);
    }

    /// <summary>
    /// Decouples Weather/World surface conditions from <c>MotoVerse.Physics</c> (<c>ADR-002</c>, <c>systems-index.md</c>).
    /// </summary>
    public interface ISurfaceConditionProvider
    {
        float RoadWetness01 { get; }
        float3 GetWindAtPosition(float3 worldPos);
        void SetConditions(float roadWetness01, float3 windVector);
    }
}
