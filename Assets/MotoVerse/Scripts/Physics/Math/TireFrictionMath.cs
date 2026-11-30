using Unity.Mathematics;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Pure Pacejka Magic Formula combined-slip tyre model with camber thrust,
    /// load sensitivity, wetness/hydroplaning scaling, and friction ellipse clamping
    /// (<c>design/gdd/motorcycle-physics-gdd.md</c> §3, <c>ADR-002</c>).
    /// </summary>
    public static class TireFrictionMath
    {
        public static float ComputeEffectiveMu(
            float muCompound,
            float muRoadType,
            float wetness01,
            float wetRetention,
            float hydroplaneSeverity,
            float hydroplaneOnsetSpeedMs,
            float longitudinalSpeedMs)
        {
            float w = math.saturate(wetness01);
            float muSurface = muCompound * muRoadType * (1.0f - (1.0f - wetRetention) * w);
            float hydroWet = math.max(0.0f, w - 0.75f);
            float hydroSpeed = math.saturate((math.abs(longitudinalSpeedMs) - hydroplaneOnsetSpeedMs) / 15.0f);
            float muHydro = 1.0f - hydroplaneSeverity * hydroWet * hydroSpeed;
            return math.max(0.05f, muSurface * muHydro);
        }

        public static float EvaluatePacejka(float slip, float b, float c, float e)
        {
            float bx = b * slip;
            float inner = bx - e * (bx - math.atan(bx));
            return math.sin(c * math.atan(inner));
        }

        public static void ComputeCombinedForces(
            float normalForceN,
            float longitudinalSpeedMs,
            float lateralSpeedMs,
            float wheelAngularVelRadS,
            float wheelRadiusM,
            float leanAngleRad,
            float muCompound,
            float muRoadType,
            float wetness01,
            float wetRetention,
            float hydroplaneSeverity,
            float hydroplaneOnsetSpeedMs,
            float nominalLoadN,
            float loadSensitivity,
            float camberThrustGain,
            float bx, float cx, float ex,
            float by, float cy, float ey,
            out float fxN,
            out float fyN,
            out float slipRatio,
            out float slipAngleRad)
        {
            if (normalForceN <= 0.0f)
            {
                fxN = 0.0f;
                fyN = 0.0f;
                slipRatio = 0.0f;
                slipAngleRad = 0.0f;
                return;
            }

            float muEff = ComputeEffectiveMu(
                muCompound, muRoadType, wetness01, wetRetention,
                hydroplaneSeverity, hydroplaneOnsetSpeedMs, longitudinalSpeedMs);

            float vxSafe = math.max(math.abs(longitudinalSpeedMs), 0.5f);
            slipRatio = math.clamp((wheelAngularVelRadS * wheelRadiusM - longitudinalSpeedMs) / vxSafe, -1.0f, 1.0f);
            slipAngleRad = math.atan2(-lateralSpeedMs, vxSafe);

            float loadRatio = math.max(normalForceN, 1.0f) / math.max(nominalLoadN, 1.0f);
            float fPeak = muEff * normalForceN * math.pow(loadRatio, -loadSensitivity);

            float fxRaw = fPeak * EvaluatePacejka(slipRatio, bx, cx, ex);
            float fCamber = camberThrustGain * normalForceN * muEff * math.sin(leanAngleRad);
            float fyRaw = fPeak * EvaluatePacejka(slipAngleRad, by, cy, ey) + fCamber;

            float peakSafe = math.max(fPeak, 1.0f);
            float utilization = math.sqrt((fxRaw / peakSafe) * (fxRaw / peakSafe) + (fyRaw / peakSafe) * (fyRaw / peakSafe));

            if (utilization > 1.0f)
            {
                float inv = 1.0f / utilization;
                fxN = fxRaw * inv;
                fyN = fyRaw * inv;
            }
            else
            {
                fxN = fxRaw;
                fyN = fyRaw;
            }
        }
    }
}
