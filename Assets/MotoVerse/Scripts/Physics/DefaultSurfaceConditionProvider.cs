using MotoVerse.Contracts;
using Unity.Mathematics;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Default dry-asphalt <see cref="ISurfaceConditionProvider"/> for Phase 3 greybox testing
    /// until <c>MotoVerse.Weather</c> is integrated in Vertical Slice.
    /// </summary>
    public sealed class DefaultSurfaceConditionProvider : ISurfaceConditionProvider
    {
        private float _roadWetness01;
        private float3 _windVector;

        public float RoadWetness01 => _roadWetness01;

        public float3 GetWindAtPosition(float3 worldPos) => _windVector;

        public void SetConditions(float roadWetness01, float3 windVector)
        {
            _roadWetness01 = math.saturate(roadWetness01);
            _windVector = windVector;
        }
    }
}
