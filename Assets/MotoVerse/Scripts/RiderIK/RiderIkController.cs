using MotoVerse.Contracts;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace MotoVerse.RiderIK
{
    /// <summary>
    /// Presentation-layer Rider IK controller implementing <c>design/gdd/rider-ik-animation-gdd.md</c>
    /// and <c>ADR-008</c>. Drives an articulated greybox rider proxy via analytical 2-bone solving
    /// and exposes optional <c>Unity.Animation.Rigging</c> hooks for production Humanoid rigs.
    /// Zero per-frame heap allocations in <c>LateUpdate</c>.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class RiderIkController : MonoBehaviour
    {
        [Header("Configuration & Contracts")]
        [SerializeField] private RiderPostureConfigSO config;
        [SerializeField] private MonoBehaviour physicsStateBehaviour;
        [SerializeField] private MonoBehaviour inputServiceBehaviour;

        [Header("Rider Proxy Hierarchy")]
        [SerializeField] private Transform riderRoot;
        [SerializeField] private Transform pelvis;
        [SerializeField] private Transform torso;
        [SerializeField] private Transform head;
        [SerializeField] private Transform headVisorMount;
        [SerializeField] private Transform lookAheadApexPivot;

        [Header("Bike IK Anchors")]
        [SerializeField] private Transform handGripTargetL;
        [SerializeField] private Transform handGripTargetR;
        [SerializeField] private Transform footPegTargetL;
        [SerializeField] private Transform footPegTargetR;

        [Header("Articulated Proxy Limbs (Zero-Asset 2-Bone Solver)")]
        [SerializeField] private Transform upperArmL;
        [SerializeField] private Transform forearmL;
        [SerializeField] private Transform elbowHintL;
        [SerializeField] private Transform upperArmR;
        [SerializeField] private Transform forearmR;
        [SerializeField] private Transform elbowHintR;
        [SerializeField] private Transform thighL;
        [SerializeField] private Transform shinL;
        [SerializeField] private Transform kneeHintL;
        [SerializeField] private Transform thighR;
        [SerializeField] private Transform shinR;
        [SerializeField] private Transform kneeHintR;

        [Header("Optional Humanoid Animation Rigging Hooks")]
        [SerializeField] private Animator animator;
        [SerializeField] private RigBuilder rigBuilder;

        private IMotorcyclePhysicsState _physicsState;
        private IInputService _inputService;

        private float _smoothedHipOffsetM;
        private float _smoothedTuck01;
        private Quaternion _smoothedHeadLocalRot = Quaternion.identity;
        private bool _isCrashReleased;

        private Vector3 _footPegLBaseLocal;
        private Vector3 _footPegRBaseLocal;
        private Vector3 _elbowHintLBaseLocal;
        private Vector3 _elbowHintRBaseLocal;
        private Vector3 _kneeHintLBaseLocal;
        private Vector3 _kneeHintRBaseLocal;
        private bool _basesCached;

        public HangOffResult CurrentHangOff { get; private set; }
        public AeroTuckResult CurrentAeroTuck { get; private set; }
        public HeadApexLookResult CurrentHeadLook { get; private set; }
        public FootDabResult CurrentFootDab { get; private set; }
        public bool IsCrashReleased => _isCrashReleased;

        private void Awake()
        {
            if (physicsStateBehaviour is IMotorcyclePhysicsState phys) _physicsState = phys;
            if (inputServiceBehaviour is IInputService inp) _inputService = inp;
            CacheBaseLocalPositions();
        }

        public void Configure(
            RiderPostureConfigSO postureConfig,
            IMotorcyclePhysicsState physicsState,
            IInputService inputService,
            Transform root,
            Transform pelvisTf,
            Transform torsoTf,
            Transform headTf,
            Transform visorTf,
            Transform apexPivot,
            Transform handL,
            Transform handR,
            Transform footL,
            Transform footR,
            Transform uArmL, Transform fArmL, Transform eHintL,
            Transform uArmR, Transform fArmR, Transform eHintR,
            Transform thL, Transform shL, Transform kHintL,
            Transform thR, Transform shR, Transform kHintR)
        {
            config = postureConfig;
            _physicsState = physicsState;
            _inputService = inputService;
            riderRoot = root;
            pelvis = pelvisTf;
            torso = torsoTf;
            head = headTf;
            headVisorMount = visorTf;
            lookAheadApexPivot = apexPivot;
            handGripTargetL = handL;
            handGripTargetR = handR;
            footPegTargetL = footL;
            footPegTargetR = footR;
            upperArmL = uArmL; forearmL = fArmL; elbowHintL = eHintL;
            upperArmR = uArmR; forearmR = fArmR; elbowHintR = eHintR;
            thighL = thL; shinL = shL; kneeHintL = kHintL;
            thighR = thR; shinR = shR; kneeHintR = kHintR;
            CacheBaseLocalPositions();
        }

        public void SetPostureConfig(RiderPostureConfigSO postureConfig) => config = postureConfig;

        private void CacheBaseLocalPositions()
        {
            if (footPegTargetL != null) _footPegLBaseLocal = footPegTargetL.localPosition;
            if (footPegTargetR != null) _footPegRBaseLocal = footPegTargetR.localPosition;
            if (elbowHintL != null) _elbowHintLBaseLocal = elbowHintL.localPosition;
            if (elbowHintR != null) _elbowHintRBaseLocal = elbowHintR.localPosition;
            if (kneeHintL != null) _kneeHintLBaseLocal = kneeHintL.localPosition;
            if (kneeHintR != null) _kneeHintRBaseLocal = kneeHintR.localPosition;
            _basesCached = true;
        }

        private void LateUpdate()
        {
            if (config == null || _physicsState == null)
            {
                return;
            }

            if (!_basesCached)
            {
                CacheBaseLocalPositions();
            }

            float dt = Time.deltaTime;
            BikeTelemetrySnapshot snap = _physicsState.Current;
            BikeControlFrame ctrl = _inputService != null ? _inputService.CurrentFrame : BikeControlFrame.Zero;

            if (snap.IsCrashed)
            {
                if (!_isCrashReleased)
                {
                    _isCrashReleased = true;
                    if (rigBuilder != null) rigBuilder.enabled = false;
                    if (animator != null) animator.enabled = false;
                }
                return;
            }

            if (_isCrashReleased)
            {
                _isCrashReleased = false;
                _smoothedHipOffsetM = 0f;
                _smoothedTuck01 = 0f;
                if (animator != null) animator.enabled = true;
                if (rigBuilder != null) rigBuilder.enabled = true;
            }

            CurrentAeroTuck = RiderIkMath.ComputeAeroTuck(
                snap.SpeedMs, snap.LeanAngleDeg, snap.TuckFactor, ctrl.Tuck, _smoothedTuck01,
                config.autoTuckStartSpeedMs, config.autoTuckFullSpeedMs, config.autoTuckMaxLeanDeg,
                config.baseTorsoPitchDeg, config.tuckTorsoPitchDeg, config.elbowTuckInwardM,
                (float3)config.pelvisTuckLocalOffset, config.tuckSmoothTimeSec, dt);
            _smoothedTuck01 = CurrentAeroTuck.TuckFactor01;

            CurrentHangOff = RiderIkMath.ComputeHangOff(
                snap.LeanAngleDeg, _smoothedTuck01, _smoothedHipOffsetM,
                config.hangStartDeg, config.hangFullDeg, config.maxHipOffsetM,
                config.maxCounterRollDeg, config.maxKneeFlareM, config.maxKneeDropM,
                config.hangTuckAttenuation, config.hangSmoothTimeSec, dt);
            _smoothedHipOffsetM = CurrentHangOff.LateralHipOffsetM;

            CurrentHeadLook = RiderIkMath.ComputeHeadApexLookAhead(
                snap.SpeedMs, snap.YawRateRadS, snap.LeanAngleDeg, CurrentHangOff.TorsoCounterRollDeg,
                config.lookTimeBaseSec, config.lookTimeMaxSec, config.lookSpeedGain, config.apexYawGain,
                config.minLookDistanceM, config.lookEyeHeightM, config.maxNeckYawDeg,
                config.maxNeckPitchDeg, config.maxNeckRollDeg, _smoothedTuck01);

            CurrentFootDab = RiderIkMath.ComputeFootDabBlend(
                snap.SpeedMs, snap.LeanAngleDeg, ctrl.Steer, config.dabFullSpeedMs, config.dabStartSpeedMs);

            // Apply pelvis, torso, and head posture
            if (pelvis != null)
            {
                pelvis.localPosition = config.pelvisSeatLocalPos
                    + (Vector3)CurrentAeroTuck.PelvisTuckOffsetLocal
                    + new Vector3(CurrentHangOff.LateralHipOffsetM, -0.04f * CurrentHangOff.LeanBlend01, 0f);
                pelvis.localRotation = Quaternion.Euler(0f, 0f, CurrentHangOff.TorsoCounterRollDeg * 0.35f);
            }

            if (torso != null)
            {
                torso.localRotation = Quaternion.Euler(CurrentAeroTuck.TorsoPitchDeg, 0f, CurrentHangOff.TorsoCounterRollDeg * 0.65f);
            }

            if (lookAheadApexPivot != null)
            {
                lookAheadApexPivot.localPosition = (Vector3)CurrentHeadLook.ApexPivotLocalPos;
            }

            if (head != null)
            {
                Quaternion targetHeadRot = Quaternion.Euler(CurrentHeadLook.HeadPitchDeg, CurrentHeadLook.HeadYawDeg, CurrentHeadLook.HeadRollDeg);
                _smoothedHeadLocalRot = Quaternion.Slerp(_smoothedHeadLocalRot, targetHeadRot, RiderIkMath.ExpAlpha(dt, config.headSmoothTimeSec));
                head.localRotation = _smoothedHeadLocalRot;
            }

            // Update elbow and knee hint offsets
            if (elbowHintL != null)
                elbowHintL.localPosition = _elbowHintLBaseLocal + new Vector3(CurrentAeroTuck.ElbowInwardM, 0f, 0f);
            if (elbowHintR != null)
                elbowHintR.localPosition = _elbowHintRBaseLocal + new Vector3(-CurrentAeroTuck.ElbowInwardM, 0f, 0f);

            float flareL = CurrentHangOff.KneeSideSign < 0f ? -CurrentHangOff.InsideKneeFlareM : 0.02f * CurrentHangOff.LeanBlend01;
            float dropL = CurrentHangOff.KneeSideSign < 0f ? -CurrentHangOff.InsideKneeDropM : 0f;
            float flareR = CurrentHangOff.KneeSideSign > 0f ? CurrentHangOff.InsideKneeFlareM : -0.02f * CurrentHangOff.LeanBlend01;
            float dropR = CurrentHangOff.KneeSideSign > 0f ? -CurrentHangOff.InsideKneeDropM : 0f;

            if (kneeHintL != null)
                kneeHintL.localPosition = _kneeHintLBaseLocal + new Vector3(flareL, dropL, 0f);
            if (kneeHintR != null)
                kneeHintR.localPosition = _kneeHintRBaseLocal + new Vector3(flareR, dropR, 0f);

            // Low-speed foot dab target blend
            if (footPegTargetL != null)
            {
                Vector3 dabOffset = CurrentFootDab.UseLeftFoot
                    ? new Vector3(-config.dabOutwardOffsetM, -config.dabGroundDropM, 0.05f) * CurrentFootDab.DabWeight01
                    : Vector3.zero;
                footPegTargetL.localPosition = _footPegLBaseLocal + dabOffset;
            }
            if (footPegTargetR != null)
            {
                Vector3 dabOffset = !CurrentFootDab.UseLeftFoot
                    ? new Vector3(config.dabOutwardOffsetM, -config.dabGroundDropM, 0.05f) * CurrentFootDab.DabWeight01
                    : Vector3.zero;
                footPegTargetR.localPosition = _footPegRBaseLocal + dabOffset;
            }

            // Analytical 2-bone solve for greybox articulated limbs when Humanoid RigBuilder is not attached
            if (rigBuilder == null)
            {
                SolveTwoBoneProxy(upperArmL, forearmL, handGripTargetL, elbowHintL, 0.28f, 0.26f);
                SolveTwoBoneProxy(upperArmR, forearmR, handGripTargetR, elbowHintR, 0.28f, 0.26f);
                SolveTwoBoneProxy(thighL, shinL, footPegTargetL, kneeHintL, 0.42f, 0.40f);
                SolveTwoBoneProxy(thighR, shinR, footPegTargetR, kneeHintR, 0.42f, 0.40f);
            }
        }

        private static void SolveTwoBoneProxy(Transform upper, Transform lower, Transform target, Transform poleHint, float lenA, float lenB)
        {
            if (upper == null || lower == null || target == null) return;

            Vector3 rootPos = upper.position;
            Vector3 targetPos = target.position;
            Vector3 toTarget = targetPos - rootPos;
            float dist = Mathf.Clamp(toTarget.magnitude, 0.05f, (lenA + lenB) * 0.995f);
            Vector3 dir = toTarget.normalized;

            Vector3 hintPos = poleHint != null ? poleHint.position : rootPos + Vector3.up;
            Vector3 bendNormal = Vector3.Cross(dir, hintPos - rootPos);
            if (bendNormal.sqrMagnitude < 1e-5f) bendNormal = Vector3.right;
            bendNormal.Normalize();
            Vector3 bendDir = Vector3.Cross(bendNormal, dir).normalized;

            float cosA = Mathf.Clamp((lenA * lenA + dist * dist - lenB * lenB) / (2f * lenA * dist), -1f, 1f);
            float sinA = Mathf.Sqrt(Mathf.Max(0f, 1f - cosA * cosA));
            Vector3 midPos = rootPos + dir * (cosA * lenA) + bendDir * (sinA * lenA);

            // Limb child capsules extend downward along local -Y
            upper.rotation = Quaternion.FromToRotation(Vector3.down, (midPos - rootPos).normalized);
            lower.position = midPos;
            lower.rotation = Quaternion.FromToRotation(Vector3.down, (targetPos - midPos).normalized);
        }
    }
}
