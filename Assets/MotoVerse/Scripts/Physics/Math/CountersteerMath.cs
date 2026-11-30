using Unity.Mathematics;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Pure dual-regime steering and countersteering lean solver
    /// (<c>design/gdd/motorcycle-physics-gdd.md</c> §2).
    /// </summary>
    public static class CountersteerMath
    {
        public static void ComputeSteeringAndLeanControl(
            float steerInput,
            float forwardSpeedMs,
            float currentLeanRad,
            float currentRollRateRadS,
            float wetness01,
            float assistLevel01,
            float csBlendLowMs,
            float csBlendHighMs,
            float fullLeanSpeedMs,
            float maxLeanBikeRad,
            float wetLeanReduction,
            float steerExponent,
            float maxSteerLockLowRad,
            float maxSteerLockHighRad,
            float kPCs,
            float kDCs,
            float kSs,
            float kCsRollTorque,
            out float targetLeanRad,
            out float forkSteerAngleRad,
            out float countersteerRollTorqueNm)
        {
            float vSafe = math.max(forwardSpeedMs, 0.0f);
            float blendSpan = math.max(csBlendHighMs - csBlendLowMs, 0.01f);
            float tBlend = math.saturate((vSafe - csBlendLowMs) / blendSpan);
            float wCs = tBlend * tBlend * (3.0f - 2.0f * tBlend);

            float wetScale = 1.0f - wetLeanReduction * math.saturate(wetness01) * math.saturate(assistLevel01);
            float speedLeanScale = math.clamp(vSafe / math.max(fullLeanSpeedMs, 1.0f), 0.16f, 1.0f);
            float maxLeanEff = maxLeanBikeRad * wetScale * speedLeanScale;

            float absSteer = math.abs(steerInput);
            targetLeanRad = math.sign(steerInput) * math.pow(absSteer, math.max(steerExponent, 1.0f)) * maxLeanEff;

            float deltaDirect = steerInput * maxSteerLockLowRad * (1.0f - wCs);
            float errorLean = targetLeanRad - currentLeanRad;
            float deltaCs = wCs * math.clamp(
                -kPCs * errorLean + kDCs * currentRollRateRadS + kSs * currentLeanRad,
                -maxSteerLockHighRad,
                maxSteerLockHighRad);

            forkSteerAngleRad = deltaDirect + deltaCs;
            countersteerRollTorqueNm = kCsRollTorque * vSafe * (-deltaCs);
        }
    }
}
