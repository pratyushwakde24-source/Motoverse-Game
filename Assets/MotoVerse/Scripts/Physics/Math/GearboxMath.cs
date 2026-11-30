using Unity.Mathematics;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Pure powertrain RPM, rev-limiter, and 6-speed gearbox torque solver
    /// (<c>design/gdd/motorcycle-physics-gdd.md</c> §1).
    /// </summary>
    public static class GearboxMath
    {
        public static void StepPowertrain(
            float currentRpm,
            ref bool revCutActive,
            float rearWheelLinearSpeedMs,
            float rearTyreRadiusM,
            float gearRatio,
            float finalDriveRatio,
            float clutchEngagement01,
            float throttle01,
            float idleRpm,
            float launchRpm,
            float redlineRpm,
            float revHysteresisRpm,
            float rpmLagSec,
            float peakTorqueNm,
            float normalizedTorqueAtRpm,
            float maxEngineBrakeNm,
            float drivetrainEfficiency,
            float dt,
            out float nextRpm,
            out float wheelDriveTorqueNm,
            out float engineBrakeWheelTorqueNm)
        {
            float omegaW = rearWheelLinearSpeedMs / math.max(rearTyreRadiusM, 0.05f);
            float rpmWheel = (omegaW * 60.0f / (2.0f * math.PI)) * gearRatio * finalDriveRatio;
            float rpmFree = idleRpm + throttle01 * (launchRpm - idleRpm);

            float effectiveClutch = gearRatio <= 0.0f ? 0.0f : math.saturate(clutchEngagement01);
            float rpmEngaged = math.clamp(math.max(rpmWheel, rpmFree), idleRpm, redlineRpm);
            float rpmTarget = math.lerp(rpmFree, rpmEngaged, effectiveClutch);
            float alpha = 1.0f - math.exp(-dt / math.max(rpmLagSec, 0.005f));
            nextRpm = math.clamp(currentRpm + (rpmTarget - currentRpm) * alpha, idleRpm, redlineRpm);

            if (nextRpm >= redlineRpm - 1.0f)
            {
                revCutActive = true;
            }
            else if (nextRpm <= redlineRpm - revHysteresisRpm)
            {
                revCutActive = false;
            }

            float driveEng = revCutActive ? 0.0f : throttle01 * peakTorqueNm * normalizedTorqueAtRpm;
            float rpmSpan = math.max(redlineRpm - idleRpm, 1.0f);
            float brakeEng = throttle01 < 0.02f
                ? (1.0f - throttle01) * maxEngineBrakeNm * math.saturate((nextRpm - idleRpm) / rpmSpan)
                : 0.0f;

            float ratioMul = gearRatio * finalDriveRatio * drivetrainEfficiency * effectiveClutch;
            wheelDriveTorqueNm = driveEng * ratioMul;
            engineBrakeWheelTorqueNm = brakeEng * ratioMul;
        }
    }
}
