using Unity.Mathematics;

namespace MotoVerse.RiderIK
{
    public readonly struct HangOffResult
    {
        public readonly float LeanBlend01;
        public readonly float LateralHipOffsetM;
        public readonly float TorsoCounterRollDeg;
        public readonly float InsideKneeFlareM;
        public readonly float InsideKneeDropM;
        public readonly float KneeSideSign;

        public HangOffResult(
            float leanBlend01,
            float lateralHipOffsetM,
            float torsoCounterRollDeg,
            float insideKneeFlareM,
            float insideKneeDropM,
            float kneeSideSign)
        {
            LeanBlend01 = leanBlend01;
            LateralHipOffsetM = lateralHipOffsetM;
            TorsoCounterRollDeg = torsoCounterRollDeg;
            InsideKneeFlareM = insideKneeFlareM;
            InsideKneeDropM = insideKneeDropM;
            KneeSideSign = kneeSideSign;
        }
    }

    public readonly struct AeroTuckResult
    {
        public readonly float TuckFactor01;
        public readonly float TorsoPitchDeg;
        public readonly float ElbowInwardM;
        public readonly float3 PelvisTuckOffsetLocal;

        public AeroTuckResult(float tuckFactor01, float torsoPitchDeg, float elbowInwardM, float3 pelvisTuckOffsetLocal)
        {
            TuckFactor01 = tuckFactor01;
            TorsoPitchDeg = torsoPitchDeg;
            ElbowInwardM = elbowInwardM;
            PelvisTuckOffsetLocal = pelvisTuckOffsetLocal;
        }
    }

    public readonly struct HeadApexLookResult
    {
        public readonly float3 ApexPivotLocalPos;
        public readonly float HeadYawDeg;
        public readonly float HeadPitchDeg;
        public readonly float HeadRollDeg;

        public HeadApexLookResult(float3 apexPivotLocalPos, float headYawDeg, float headPitchDeg, float headRollDeg)
        {
            ApexPivotLocalPos = apexPivotLocalPos;
            HeadYawDeg = headYawDeg;
            HeadPitchDeg = headPitchDeg;
            HeadRollDeg = headRollDeg;
        }
    }

    public readonly struct FootDabResult
    {
        public readonly float DabWeight01;
        public readonly bool UseLeftFoot;

        public FootDabResult(float dabWeight01, bool useLeftFoot)
        {
            DabWeight01 = dabWeight01;
            UseLeftFoot = useLeftFoot;
        }
    }

    /// <summary>
    /// Pure, zero-allocation Rider IK posture &amp; kinematics solver
    /// (<c>design/gdd/rider-ik-animation-gdd.md</c>).
    /// </summary>
    public static class RiderIkMath
    {
        public static float ExpAlpha(float dt, float smoothTimeSec)
        {
            return 1.0f - math.exp(-math.max(dt, 0.0f) / math.max(smoothTimeSec, 0.005f));
        }

        public static HangOffResult ComputeHangOff(
            float leanAngleDeg,
            float tuckFactor01,
            float currentHipOffsetM,
            float hangStartDeg,
            float hangFullDeg,
            float maxHipOffsetM,
            float maxCounterRollDeg,
            float maxKneeFlareM,
            float maxKneeDropM,
            float hangTuckAttenuation,
            float hangSmoothTimeSec,
            float dt)
        {
            float span = math.max(hangFullDeg - hangStartDeg, 0.01f);
            float u = math.saturate((math.abs(leanAngleDeg) - hangStartDeg) / span);
            float s = u * u * (3.0f - 2.0f * u);
            float sgn = math.abs(leanAngleDeg) > 0.01f ? math.sign(leanAngleDeg) : 0.0f;

            float targetHip = sgn * maxHipOffsetM * s * (1.0f - math.saturate(hangTuckAttenuation) * math.saturate(tuckFactor01));
            float hip = math.lerp(currentHipOffsetM, targetHip, ExpAlpha(dt, hangSmoothTimeSec));
            float counterRollDeg = sgn * maxCounterRollDeg * s;

            return new HangOffResult(s, hip, counterRollDeg, maxKneeFlareM * s, maxKneeDropM * s, sgn);
        }

        public static AeroTuckResult ComputeAeroTuck(
            float speedMs,
            float leanAngleDeg,
            float physicsTuckFactor,
            bool manualTuckHeld,
            float currentTuck01,
            float autoTuckStartSpeedMs,
            float autoTuckFullSpeedMs,
            float autoTuckMaxLeanDeg,
            float baseTorsoPitchDeg,
            float tuckTorsoPitchDeg,
            float elbowTuckInwardM,
            float3 pelvisTuckLocalOffset,
            float tuckSmoothTimeSec,
            float dt)
        {
            float span = math.max(autoTuckFullSpeedMs - autoTuckStartSpeedMs, 0.01f);
            float uSpeed = math.saturate((speedMs - autoTuckStartSpeedMs) / span);
            float sSpeed = uSpeed * uSpeed * (3.0f - 2.0f * uSpeed);
            float leanGate = math.abs(leanAngleDeg) < autoTuckMaxLeanDeg ? 1.0f : 0.0f;

            float autoTuck = sSpeed * leanGate;
            float manualTuck = math.max(physicsTuckFactor, manualTuckHeld ? 1.0f : 0.0f);
            float targetTuck = math.saturate(math.max(manualTuck, autoTuck));
            float tuck = math.lerp(currentTuck01, targetTuck, ExpAlpha(dt, tuckSmoothTimeSec));

            float torsoPitch = math.lerp(baseTorsoPitchDeg, tuckTorsoPitchDeg, tuck);
            return new AeroTuckResult(tuck, torsoPitch, elbowTuckInwardM * tuck, pelvisTuckLocalOffset * tuck);
        }

        public static HeadApexLookResult ComputeHeadApexLookAhead(
            float speedMs,
            float yawRateRadS,
            float leanAngleDeg,
            float torsoCounterRollDeg,
            float lookTimeBaseSec,
            float lookTimeMaxSec,
            float lookSpeedGain,
            float apexYawGain,
            float minLookDistanceM,
            float lookEyeHeightM,
            float maxNeckYawDeg,
            float maxNeckPitchDeg,
            float maxNeckRollDeg,
            float tuckFactor01)
        {
            float tLook = math.clamp(lookTimeBaseSec + lookSpeedGain * math.max(speedMs, 0.0f), lookTimeBaseSec, lookTimeMaxSec);
            float dArc = math.max(math.max(speedMs, 4.0f) * tLook, minLookDistanceM);
            float maxYawRad = math.radians(maxNeckYawDeg);
            float psiApex = math.clamp(yawRateRadS * tLook * apexYawGain, -maxYawRad, maxYawRad);

            float3 pivotLocal = new float3(dArc * math.sin(psiApex), lookEyeHeightM, dArc * math.cos(psiApex));
            float headYawDeg = math.clamp(math.degrees(psiApex), -maxNeckYawDeg, maxNeckYawDeg);
            float headPitchDeg = math.clamp(-8.0f * math.saturate(tuckFactor01), -maxNeckPitchDeg, maxNeckPitchDeg);
            float residualRoll = leanAngleDeg - torsoCounterRollDeg;
            float headRollDeg = math.clamp(residualRoll * 0.55f, -maxNeckRollDeg, maxNeckRollDeg);

            return new HeadApexLookResult(pivotLocal, headYawDeg, headPitchDeg, headRollDeg);
        }

        public static FootDabResult ComputeFootDabBlend(
            float speedMs,
            float leanAngleDeg,
            float steerInput,
            float dabFullSpeedMs,
            float dabStartSpeedMs)
        {
            float span = math.max(dabStartSpeedMs - dabFullSpeedMs, 0.01f);
            float u = math.saturate((speedMs - dabFullSpeedMs) / span);
            float wDab = 1.0f - (u * u * (3.0f - 2.0f * u));
            bool useLeft = (math.abs(leanAngleDeg) < 2.0f && math.abs(steerInput) < 0.15f)
                ? true
                : (steerInput < 0.0f || leanAngleDeg < -2.0f);

            return new FootDabResult(wDab, useLeft);
        }
    }
}
