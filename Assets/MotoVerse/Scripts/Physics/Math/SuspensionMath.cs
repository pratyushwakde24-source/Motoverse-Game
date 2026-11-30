using Unity.Mathematics;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Pure SI-unit suspension spring-damper and hydraulic bump-stop solver
    /// (<c>design/gdd/motorcycle-physics-gdd.md</c> §4).
    /// </summary>
    public static class SuspensionMath
    {
        public static float ComputeNormalForce(
            bool isGrounded,
            float hitDistance,
            float freeLength,
            float maxTravel,
            float prevCompression,
            float preloadN,
            float springRateNPerM,
            float bumpDamping,
            float reboundDamping,
            float bumpStopStiffness,
            float strutAngleRad,
            float maxForceN,
            float dt,
            out float compressionM,
            out float compression01,
            out float compressionVelMs)
        {
            if (!isGrounded || hitDistance >= freeLength)
            {
                compressionM = 0.0f;
                compression01 = 0.0f;
                compressionVelMs = (0.0f - prevCompression) / math.max(dt, 1e-5f);
                return 0.0f;
            }

            compressionM = math.clamp(freeLength - hitDistance, 0.0f, maxTravel);
            compression01 = maxTravel > 1e-5f ? math.saturate(compressionM / maxTravel) : 0.0f;
            compressionVelMs = (compressionM - prevCompression) / math.max(dt, 1e-5f);

            float cEff = compressionVelMs >= 0.0f ? bumpDamping : reboundDamping;
            float stopExcess = math.max(0.0f, compressionM - 0.85f * maxTravel);
            float fStop = bumpStopStiffness * stopExcess * stopExcess;

            float fStrut = math.max(0.0f, preloadN + springRateNPerM * compressionM + cEff * compressionVelMs + fStop);
            float fNormal = fStrut * math.cos(strutAngleRad);
            return math.min(fNormal, maxForceN);
        }
    }
}
