namespace MotoVerse.Contracts
{
    /// <summary>
    /// Immutable per-tick telemetry snapshot published by <c>MotoVerse.Physics</c>
    /// for Camera, Rider IK, Audio, and HUD consumers (<c>design/gdd/motorcycle-physics-gdd.md</c>).
    /// </summary>
    public readonly struct BikeTelemetrySnapshot
    {
        public readonly float SpeedMs;
        public readonly float SpeedKmh;
        public readonly float EngineRpm;
        public readonly float RpmNormalized;
        public readonly float RpmRedline;
        public readonly int GearIndex;
        public readonly float LeanAngleDeg;
        public readonly float TargetLeanDeg;
        public readonly float PitchDeg;
        public readonly float YawRateRadS;
        public readonly float SteerForkAngleDeg;
        public readonly float FrontCompression01;
        public readonly float RearCompression01;
        public readonly float SuspensionVelFront;
        public readonly float SuspensionVelRear;
        public readonly float FrontNormalForceN;
        public readonly float RearNormalForceN;
        public readonly float SlipRatioRear;
        public readonly float SlipAngleFrontRad;
        public readonly float SlipAngleRearRad;
        public readonly float ThrottleLoad;
        public readonly float TuckFactor;
        public readonly SurfaceTypeId SurfaceId;
        public readonly bool AbsActive;
        public readonly bool TcsActive;
        public readonly bool EbsActive;
        public readonly bool IsWheelie;
        public readonly bool IsStoppie;
        public readonly bool IsGrounded;
        public readonly bool IsCrashed;

        public BikeTelemetrySnapshot(
            float speedMs,
            float speedKmh,
            float engineRpm,
            float rpmNormalized,
            float rpmRedline,
            int gearIndex,
            float leanAngleDeg,
            float targetLeanDeg,
            float pitchDeg,
            float yawRateRadS,
            float steerForkAngleDeg,
            float frontCompression01,
            float rearCompression01,
            float suspensionVelFront,
            float suspensionVelRear,
            float frontNormalForceN,
            float rearNormalForceN,
            float slipRatioRear,
            float slipAngleFrontRad,
            float slipAngleRearRad,
            float throttleLoad,
            float tuckFactor,
            SurfaceTypeId surfaceId,
            bool absActive,
            bool tcsActive,
            bool ebsActive,
            bool isWheelie,
            bool isStoppie,
            bool isGrounded,
            bool isCrashed)
        {
            SpeedMs = speedMs;
            SpeedKmh = speedKmh;
            EngineRpm = engineRpm;
            RpmNormalized = rpmNormalized;
            RpmRedline = rpmRedline;
            GearIndex = gearIndex;
            LeanAngleDeg = leanAngleDeg;
            TargetLeanDeg = targetLeanDeg;
            PitchDeg = pitchDeg;
            YawRateRadS = yawRateRadS;
            SteerForkAngleDeg = steerForkAngleDeg;
            FrontCompression01 = frontCompression01;
            RearCompression01 = rearCompression01;
            SuspensionVelFront = suspensionVelFront;
            SuspensionVelRear = suspensionVelRear;
            FrontNormalForceN = frontNormalForceN;
            RearNormalForceN = rearNormalForceN;
            SlipRatioRear = slipRatioRear;
            SlipAngleFrontRad = slipAngleFrontRad;
            SlipAngleRearRad = slipAngleRearRad;
            ThrottleLoad = throttleLoad;
            TuckFactor = tuckFactor;
            SurfaceId = surfaceId;
            AbsActive = absActive;
            TcsActive = tcsActive;
            EbsActive = ebsActive;
            IsWheelie = isWheelie;
            IsStoppie = isStoppie;
            IsGrounded = isGrounded;
            IsCrashed = isCrashed;
        }
    }
}
