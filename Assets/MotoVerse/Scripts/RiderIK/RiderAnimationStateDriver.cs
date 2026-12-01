using MotoVerse.Contracts;
using Unity.Mathematics;
using UnityEngine;

namespace MotoVerse.RiderIK
{
    public readonly struct RiderAnimatorParams
    {
        public readonly float SpeedNorm;
        public readonly float LeanNorm;
        public readonly float Tuck01;
        public readonly float FootDab01;
        public readonly float FootDabSide;
        public readonly bool IsGrounded;
        public readonly bool IsWheelie;
        public readonly bool IsStoppie;
        public readonly bool IsCrashed;
        public readonly float ThrottleLoad;
        public readonly float BrakeLoad;

        public RiderAnimatorParams(
            float speedNorm,
            float leanNorm,
            float tuck01,
            float footDab01,
            float footDabSide,
            bool isGrounded,
            bool isWheelie,
            bool isStoppie,
            bool isCrashed,
            float throttleLoad,
            float brakeLoad)
        {
            SpeedNorm = speedNorm;
            LeanNorm = leanNorm;
            Tuck01 = tuck01;
            FootDab01 = footDab01;
            FootDabSide = footDabSide;
            IsGrounded = isGrounded;
            IsWheelie = isWheelie;
            IsStoppie = isStoppie;
            IsCrashed = isCrashed;
            ThrottleLoad = throttleLoad;
            BrakeLoad = brakeLoad;
        }
    }

    /// <summary>
    /// Pure, zero-allocation math helper computing normalized Animator parameters
    /// from <see cref="BikeTelemetrySnapshot"/> and <see cref="BikeControlFrame"/>.
    /// </summary>
    public static class RiderAnimationMath
    {
        private const float FullLeanDeg = 45.0f;
        private const float DabFullSpeedMs = 1.67f;
        private const float DabStartSpeedMs = 2.78f;

        public static RiderAnimatorParams ComputeParams(
            BikeTelemetrySnapshot telemetry,
            BikeControlFrame control,
            float maxSpeedMs)
        {
            float safeMaxSpeed = math.max(maxSpeedMs, 0.1f);
            float speedNorm = math.saturate(telemetry.SpeedMs / safeMaxSpeed);
            float leanNorm = math.clamp(telemetry.LeanAngleDeg / FullLeanDeg, -1.0f, 1.0f);

            if (telemetry.IsCrashed)
            {
                return new RiderAnimatorParams(
                    speedNorm: speedNorm,
                    leanNorm: leanNorm,
                    tuck01: 0.0f,
                    footDab01: 0.0f,
                    footDabSide: -1.0f,
                    isGrounded: telemetry.IsGrounded,
                    isWheelie: false,
                    isStoppie: false,
                    isCrashed: true,
                    throttleLoad: 0.0f,
                    brakeLoad: 0.0f);
            }

            float tuck01 = math.saturate(math.max(telemetry.TuckFactor, control.Tuck ? 1.0f : 0.0f));
            FootDabResult dab = RiderIkMath.ComputeFootDabBlend(
                telemetry.SpeedMs,
                telemetry.LeanAngleDeg,
                control.Steer,
                DabFullSpeedMs,
                DabStartSpeedMs);

            float footDab01 = telemetry.IsGrounded ? dab.DabWeight01 : 0.0f;
            float footDabSide = dab.UseLeftFoot ? -1.0f : 1.0f;
            float throttleLoad = math.saturate(math.max(telemetry.ThrottleLoad, control.Throttle));
            float brakeLoad = math.saturate(control.FrontBrake);

            return new RiderAnimatorParams(
                speedNorm: speedNorm,
                leanNorm: leanNorm,
                tuck01: tuck01,
                footDab01: footDab01,
                footDabSide: footDabSide,
                isGrounded: telemetry.IsGrounded,
                isWheelie: telemetry.IsWheelie,
                isStoppie: telemetry.IsStoppie,
                isCrashed: false,
                throttleLoad: throttleLoad,
                brakeLoad: brakeLoad);
        }
    }

    /// <summary>
    /// Drives Humanoid <see cref="Animator"/> parameters from <see cref="IMotorcyclePhysicsState"/>
    /// and <see cref="IInputService"/> using pre-hashed parameter IDs. Zero GC in <c>LateUpdate</c>.
    /// </summary>
    [DefaultExecutionOrder(-18)]
    public sealed class RiderAnimationStateDriver : MonoBehaviour
    {
        [Header("Dependencies")]
        [SerializeField] private Animator animator;
        [SerializeField] private MonoBehaviour physicsStateBehaviour;
        [SerializeField] private MonoBehaviour inputServiceBehaviour;

        [Header("Normalization")]
        [SerializeField, Min(1f)] private float maxSpeedMs = 83.33f;

        private IMotorcyclePhysicsState _physicsState;
        private IInputService _inputService;

        private int _speedNormId;
        private int _leanNormId;
        private int _tuck01Id;
        private int _footDab01Id;
        private int _footDabSideId;
        private int _isGroundedId;
        private int _isWheelieId;
        private int _isStoppieId;
        private int _isCrashedId;
        private int _throttleLoadId;
        private int _brakeLoadId;
        private bool _hashesInitialized;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponent<Animator>();
            }
            if (physicsStateBehaviour is IMotorcyclePhysicsState phys)
            {
                _physicsState = phys;
            }
            if (inputServiceBehaviour is IInputService inp)
            {
                _inputService = inp;
            }

            CacheParameterHashes();
        }

        public void Configure(
            Animator targetAnimator,
            IMotorcyclePhysicsState physicsState,
            IInputService inputService,
            float maxSpeedMetersPerSec = 83.33f)
        {
            animator = targetAnimator;
            _physicsState = physicsState;
            _inputService = inputService;
            maxSpeedMs = Mathf.Max(maxSpeedMetersPerSec, 1f);
            CacheParameterHashes();
        }

        private void CacheParameterHashes()
        {
            if (_hashesInitialized) return;

            _speedNormId = Animator.StringToHash("SpeedNorm");
            _leanNormId = Animator.StringToHash("LeanNorm");
            _tuck01Id = Animator.StringToHash("Tuck01");
            _footDab01Id = Animator.StringToHash("FootDab01");
            _footDabSideId = Animator.StringToHash("FootDabSide");
            _isGroundedId = Animator.StringToHash("IsGrounded");
            _isWheelieId = Animator.StringToHash("IsWheelie");
            _isStoppieId = Animator.StringToHash("IsStoppie");
            _isCrashedId = Animator.StringToHash("IsCrashed");
            _throttleLoadId = Animator.StringToHash("ThrottleLoad");
            _brakeLoadId = Animator.StringToHash("BrakeLoad");
            _hashesInitialized = true;
        }

        private void LateUpdate()
        {
            if (animator == null || _physicsState == null || !animator.enabled)
            {
                return;
            }

            if (!_hashesInitialized)
            {
                CacheParameterHashes();
            }

            BikeTelemetrySnapshot snap = _physicsState.Current;
            BikeControlFrame ctrl = _inputService != null ? _inputService.CurrentFrame : BikeControlFrame.Zero;
            RiderAnimatorParams p = RiderAnimationMath.ComputeParams(snap, ctrl, maxSpeedMs);

            animator.SetFloat(_speedNormId, p.SpeedNorm);
            animator.SetFloat(_leanNormId, p.LeanNorm);
            animator.SetFloat(_tuck01Id, p.Tuck01);
            animator.SetFloat(_footDab01Id, p.FootDab01);
            animator.SetFloat(_footDabSideId, p.FootDabSide);
            animator.SetBool(_isGroundedId, p.IsGrounded);
            animator.SetBool(_isWheelieId, p.IsWheelie);
            animator.SetBool(_isStoppieId, p.IsStoppie);
            animator.SetBool(_isCrashedId, p.IsCrashed);
            animator.SetFloat(_throttleLoadId, p.ThrottleLoad);
            animator.SetFloat(_brakeLoadId, p.BrakeLoad);
        }
    }
}
