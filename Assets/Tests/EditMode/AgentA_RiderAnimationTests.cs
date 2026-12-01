using MotoVerse.Contracts;
using MotoVerse.RiderIK;
using NUnit.Framework;
using UnityEngine.Profiling;

namespace MotoVerse.Tests.EditMode
{
    public class AgentA_RiderAnimationTests
    {
        private static BikeTelemetrySnapshot MakeSnapshot(
            float speedMs = 0f,
            float leanDeg = 0f,
            float throttleLoad = 0f,
            float tuckFactor = 0f,
            bool isWheelie = false,
            bool isStoppie = false,
            bool isGrounded = true,
            bool isCrashed = false)
        {
            return new BikeTelemetrySnapshot(
                speedMs: speedMs,
                speedKmh: speedMs * 3.6f,
                engineRpm: 1300f,
                rpmNormalized: 0.1f,
                rpmRedline: 12000f,
                gearIndex: 1,
                leanAngleDeg: leanDeg,
                targetLeanDeg: leanDeg,
                pitchDeg: 0f,
                yawRateRadS: 0f,
                steerForkAngleDeg: 0f,
                frontCompression01: 0.4f,
                rearCompression01: 0.25f,
                suspensionVelFront: 0f,
                suspensionVelRear: 0f,
                frontNormalForceN: 1000f,
                rearNormalForceN: 1000f,
                slipRatioRear: 0f,
                slipAngleFrontRad: 0f,
                slipAngleRearRad: 0f,
                throttleLoad: throttleLoad,
                tuckFactor: tuckFactor,
                surfaceId: SurfaceTypeId.Asphalt,
                absActive: false,
                tcsActive: false,
                ebsActive: false,
                isWheelie: isWheelie,
                isStoppie: isStoppie,
                isGrounded: isGrounded,
                isCrashed: isCrashed);
        }

        [Test]
        public void ComputeParams_ZeroSpeedAndLean_GroundedAndNearZero()
        {
            BikeTelemetrySnapshot snap = MakeSnapshot(speedMs: 0f, leanDeg: 0f, isGrounded: true);
            BikeControlFrame ctrl = BikeControlFrame.Zero;

            RiderAnimatorParams p = RiderAnimationMath.ComputeParams(snap, ctrl, 83.33f);

            Assert.IsTrue(p.IsGrounded);
            Assert.IsFalse(p.IsCrashed);
            Assert.IsFalse(p.IsWheelie);
            Assert.IsFalse(p.IsStoppie);
            Assert.AreEqual(0f, p.SpeedNorm, 0.001f);
            Assert.AreEqual(0f, p.LeanNorm, 0.001f);
            Assert.AreEqual(0f, p.Tuck01, 0.001f);
            Assert.AreEqual(0f, p.ThrottleLoad, 0.001f);
            Assert.AreEqual(0f, p.BrakeLoad, 0.001f);
        }

        [Test]
        public void ComputeParams_FullLean45DegAndTuck_NormalizesToOne()
        {
            BikeTelemetrySnapshot snap = MakeSnapshot(speedMs: 65f, leanDeg: 45f, tuckFactor: 1.0f, isGrounded: true);
            BikeControlFrame ctrl = new BikeControlFrame(0.5f, 0.9f, 0f, 0f, 0f, false, false, true, false);

            RiderAnimatorParams p = RiderAnimationMath.ComputeParams(snap, ctrl, 83.33f);

            Assert.AreEqual(1.0f, p.LeanNorm, 0.001f);
            Assert.AreEqual(1.0f, p.Tuck01, 0.001f);
            Assert.Greater(p.SpeedNorm, 0.7f);
            Assert.AreEqual(0.0f, p.FootDab01, 0.001f);
        }

        [Test]
        public void ComputeParams_CrashedState_ZeroesThrottleAndBrakeLoad()
        {
            BikeTelemetrySnapshot snap = MakeSnapshot(
                speedMs: 25f,
                leanDeg: 40f,
                throttleLoad: 0.9f,
                tuckFactor: 0.8f,
                isWheelie: true,
                isStoppie: true,
                isGrounded: false,
                isCrashed: true);
            BikeControlFrame ctrl = new BikeControlFrame(0.4f, 1.0f, 0.85f, 0.5f, 0f, false, false, true, false);

            RiderAnimatorParams p = RiderAnimationMath.ComputeParams(snap, ctrl, 83.33f);

            Assert.IsTrue(p.IsCrashed);
            Assert.AreEqual(0f, p.ThrottleLoad, 0.0001f);
            Assert.AreEqual(0f, p.BrakeLoad, 0.0001f);
            Assert.AreEqual(0f, p.Tuck01, 0.0001f);
            Assert.AreEqual(0f, p.FootDab01, 0.0001f);
            Assert.IsFalse(p.IsWheelie);
            Assert.IsFalse(p.IsStoppie);
        }

        [Test]
        public void ComputeParams_ThousandFrames_ZeroMonoHeapAllocations()
        {
            BikeTelemetrySnapshot snap = MakeSnapshot(speedMs: 42f, leanDeg: 28f, throttleLoad: 0.75f, tuckFactor: 0.3f);
            BikeControlFrame ctrl = new BikeControlFrame(0.35f, 0.75f, 0.1f, 0f, 0f, false, false, false, false);

            // Warm up static constructors & JIT
            RiderAnimationMath.ComputeParams(snap, ctrl, 83.33f);

            long before = Profiler.GetMonoUsedSizeLong();
            float accum = 0f;

            for (int i = 0; i < 1000; i++)
            {
                RiderAnimatorParams p = RiderAnimationMath.ComputeParams(snap, ctrl, 83.33f);
                accum += p.LeanNorm + p.SpeedNorm + p.ThrottleLoad;
            }

            long after = Profiler.GetMonoUsedSizeLong();
            Assert.Greater(accum, 0f);
            Assert.AreEqual(0, after - before, "Expected zero Mono heap allocations across 1,000 RiderAnimationMath frames.");
        }
    }
}
