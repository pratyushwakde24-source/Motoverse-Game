using MotoVerse.Contracts;
using Unity.Mathematics;
using UnityEngine;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Core 120 Hz single-track motorcycle physics solver implementing <c>ADR-002</c>
    /// and <c>design/gdd/motorcycle-physics-gdd.md</c>.
    /// Zero managed heap allocations in <c>FixedUpdate</c>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class MotorcyclePhysicsController : MonoBehaviour, IMotorcyclePhysicsState, IMotorcycleInputReceiver
    {
        private const int HitBufferSize = 8;

        [Header("ScriptableObject Configs")]
        [SerializeField] private BikeChassisConfigSO chassisConfig;
        [SerializeField] private EnginePowertrainConfigSO engineConfig;
        [SerializeField] private SuspensionConfigSO suspensionConfig;
        [SerializeField] private TyreCompoundConfigSO tyreConfig;
        [SerializeField] private StabilityAssistConfigSO assistConfig;

        [Header("Input & Surface")]
        [SerializeField] private MonoBehaviour inputServiceBehaviour;
        [SerializeField] private LayerMask roadLayerMask = ~0;

        [Header("Wheel Probe Anchors (Local Space)")]
        [SerializeField] private Transform frontAxleAnchor;
        [SerializeField] private Transform rearAxleAnchor;

        [Header("Optional Mechanical Visual Pivots")]
        [SerializeField] private Transform steeringTripleClampPivot;
        [SerializeField] private Transform frontForkLowerPivot;
        [SerializeField] private Transform frontWheelVisual;
        [SerializeField] private Transform rearWheelVisual;
        [SerializeField] private float staticFrontCompressionM = 0.050f;
        [SerializeField] private float staticRearCompressionM = 0.029f;

        private Rigidbody _rb;
        private IInputService _inputService;
        private ISurfaceConditionProvider _surfaceProvider;
        private ElectronicAidsModulator _aidsModulator;

        private RaycastHit[] _frontHits;
        private RaycastHit[] _rearHits;

        private BikeControlFrame _controlFrame;
        private AssistPreset _assistPreset = AssistPreset.Standard;
        private BikeTelemetrySnapshot _telemetry;

        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector3 _lastSafePosition;
        private Quaternion _lastSafeRotation;

        private float _engineRpm;
        private bool _revCutActive;
        private int _gearIndex = 1;
        private float _shiftTimer;
        private float _frontWheelOmega;
        private float _rearWheelOmega;
        private float _frontCompPrev;
        private float _rearCompPrev;
        private float _forkSteerAngleRad;
        private float _frontSpinDeg;
        private float _rearSpinDeg;
        private float _tuckFactor;
        private float _crashTimer;
        private bool _isCrashed;
        private bool _isGrounded;
        private bool _prevShiftUp;
        private bool _prevShiftDown;
        private Vector3 _frontLowerBaseLocalPos;
        private bool _hasFrontLowerBasePos;
        private Vector3 _rearWheelBaseLocalPos;
        private bool _hasRearWheelBasePos;

        public BikeTelemetrySnapshot Current => _telemetry;
        public bool IsGrounded => _isGrounded;
        public float3 WorldPosition => transform.position;
        public quaternion WorldRotation => transform.rotation;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody>();
            _frontHits = new RaycastHit[HitBufferSize];
            _rearHits = new RaycastHit[HitBufferSize];
            _surfaceProvider = new DefaultSurfaceConditionProvider();
            _aidsModulator = new ElectronicAidsModulator(assistConfig);

            if (inputServiceBehaviour is IInputService svc)
            {
                _inputService = svc;
            }

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            _lastSafePosition = _spawnPosition;
            _lastSafeRotation = _spawnRotation;

            if (frontForkLowerPivot != null)
            {
                _frontLowerBaseLocalPos = frontForkLowerPivot.localPosition;
                _hasFrontLowerBasePos = true;
            }
            if (rearWheelVisual != null)
            {
                _rearWheelBaseLocalPos = rearWheelVisual.localPosition;
                _hasRearWheelBasePos = true;
            }

            ConfigureRigidbody();
            if (engineConfig != null)
            {
                _engineRpm = engineConfig.idleRpm;
            }
        }

        public void SetInputService(IInputService inputService) => _inputService = inputService;
        public void SetSurfaceConditionProvider(ISurfaceConditionProvider provider) => _surfaceProvider = provider;

        public void SetControlFrame(in BikeControlFrame frame) => _controlFrame = frame;
        public void SetAssistPreset(in AssistPreset preset) => _assistPreset = preset;

        private void ConfigureRigidbody()
        {
            if (chassisConfig == null || _rb == null) return;

            _rb.mass = chassisConfig.massKg;
            _rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.inertiaTensor = new Vector3(
                chassisConfig.pitchInertiaKgM2,
                chassisConfig.yawInertiaKgM2,
                chassisConfig.rollInertiaKgM2);
            _rb.inertiaTensorRotation = Quaternion.identity;
            _rb.centerOfMass = new Vector3(0f, chassisConfig.comHeightM, 0f);
            _rb.maxAngularVelocity = 12f;
        }

        private void FixedUpdate()
        {
            if (chassisConfig == null || engineConfig == null || suspensionConfig == null || tyreConfig == null || assistConfig == null)
            {
                return;
            }

            float dt = Time.fixedDeltaTime;
            if (_inputService != null)
            {
                _controlFrame = _inputService.CurrentFrame;
                _assistPreset = _inputService.ActiveAssistPreset;
            }

            if (_controlFrame.RespawnReset)
            {
                RespawnUpright();
                return;
            }

            if (_isCrashed)
            {
                _crashTimer -= dt;
                if (_crashTimer <= 0f)
                {
                    RespawnUpright();
                }
                PublishTelemetry(0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, false, false, false, false, false);
                return;
            }

            // Dynamic tuck CoM adjustment
            float targetTuck = _controlFrame.Tuck ? 1.0f : 0.0f;
            _tuckFactor = Mathf.MoveTowards(_tuckFactor, targetTuck, dt * 4.5f);
            float comY = chassisConfig.comHeightM * (1.0f - chassisConfig.tuckComDropFraction * _tuckFactor);
            _rb.centerOfMass = new Vector3(0f, comY, 0f);

            // Handle sequential gear shifts (rising edge)
            HandleGearShifts(dt);

            // 1. Sample Front & Rear SphereCast Probes
            Vector3 fwd = transform.forward;
            Vector3 right = transform.right;
            Vector3 up = transform.up;

            Vector3 frontTop = frontAxleAnchor != null
                ? frontAxleAnchor.position
                : transform.TransformPoint(new Vector3(0f, suspensionConfig.frontFreeLengthM, chassisConfig.wheelbaseM * 0.5f));
            Vector3 rearTop = rearAxleAnchor != null
                ? rearAxleAnchor.position
                : transform.TransformPoint(new Vector3(0f, suspensionConfig.rearFreeLengthM, -chassisConfig.wheelbaseM * 0.5f));

            float rakeRad = chassisConfig.frontRakeDeg * Mathf.Deg2Rad;
            Vector3 frontDir = (-up * Mathf.Cos(rakeRad) - fwd * Mathf.Sin(rakeRad)).normalized;
            float rearStrutRad = chassisConfig.rearStrutAngleDeg * Mathf.Deg2Rad;
            Vector3 rearDir = (-up * Mathf.Cos(rearStrutRad) + fwd * Mathf.Sin(rearStrutRad)).normalized;

            bool frontHitOk = SampleWheelProbe(
                frontTop, frontDir, chassisConfig.tyreCrownRadiusM,
                suspensionConfig.frontFreeLengthM, _frontHits, out RaycastHit frontHit);
            bool rearHitOk = SampleWheelProbe(
                rearTop, rearDir, chassisConfig.tyreCrownRadiusM,
                suspensionConfig.rearFreeLengthM, _rearHits, out RaycastHit rearHit);

            _isGrounded = frontHitOk || rearHitOk;

            // 2. Suspension Normal Forces
            float fzFront = SuspensionMath.ComputeNormalForce(
                frontHitOk, frontHit.distance, suspensionConfig.frontFreeLengthM, suspensionConfig.frontTravelM,
                _frontCompPrev, suspensionConfig.frontPreloadN, suspensionConfig.frontSpringRateNPerM,
                suspensionConfig.frontBumpDamping, suspensionConfig.frontReboundDamping,
                suspensionConfig.bumpStopStiffness, rakeRad, suspensionConfig.maxSuspensionForceN, dt,
                out float frontCompM, out float frontComp01, out float frontSuspVel);
            _frontCompPrev = frontCompM;

            float fzRear = SuspensionMath.ComputeNormalForce(
                rearHitOk, rearHit.distance, suspensionConfig.rearFreeLengthM, suspensionConfig.rearTravelM,
                _rearCompPrev, suspensionConfig.rearPreloadN, suspensionConfig.rearSpringRateNPerM,
                suspensionConfig.rearBumpDamping, suspensionConfig.rearReboundDamping,
                suspensionConfig.bumpStopStiffness, rearStrutRad, suspensionConfig.maxSuspensionForceN, dt,
                out float rearCompM, out float rearComp01, out float rearSuspVel);
            _rearCompPrev = rearCompM;

            // 3. Chassis Orientation & Velocity Decomposition
            Vector3 vel = _rb.linearVelocity;
            float forwardSpeed = Vector3.Dot(vel, fwd);
            if (_inputService != null)
            {
                _inputService.UpdateSpeedContext(Mathf.Max(0f, forwardSpeed));
            }

            Vector3 flatFwd = Vector3.ProjectOnPlane(fwd, Vector3.up).normalized;
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd).normalized;

            // In Unity's left-handed frame (+X right, +Y up, +Z forward), +Z angular velocity rolls TOP toward -X (left).
            // Therefore positive right-lean rate (d(leanRad)/dt) is -dot(angularVelocity, fwd),
            // and positive right-leaning torque must be applied along -fwd.
            float leanRad = Mathf.Asin(Mathf.Clamp(Vector3.Dot(up, flatRight), -0.999f, 0.999f));
            float pitchRad = Mathf.Asin(Mathf.Clamp(-fwd.y, -0.999f, 0.999f));
            float rollRateRadS = -Vector3.Dot(_rb.angularVelocity, fwd);
            float yawRateRadS = _rb.angularVelocity.y;

            // Check crash thresholds
            float leanDeg = leanRad * Mathf.Rad2Deg;
            float pitchDeg = pitchRad * Mathf.Rad2Deg;
            if (Mathf.Abs(leanDeg) > chassisConfig.crashLeanDeg ||
                pitchDeg > chassisConfig.crashWheelieDeg ||
                pitchDeg < -chassisConfig.crashEndoDeg)
            {
                _isCrashed = true;
                _crashTimer = chassisConfig.respawnTimerSec;
                PublishTelemetry(forwardSpeed, leanDeg, 0f, pitchDeg, yawRateRadS, frontComp01, rearComp01,
                    frontSuspVel, rearSuspVel, fzFront, fzRear, 0f, 0f, 0f, false, false, false, false, false);
                return;
            }

            if (_isGrounded && Mathf.Abs(leanDeg) < 25f && forwardSpeed > 2f)
            {
                _lastSafePosition = transform.position;
                _lastSafeRotation = Quaternion.LookRotation(flatFwd, Vector3.up);
            }

            // 4. Countersteering & Target Lean Control
            float wetness = _surfaceProvider != null ? _surfaceProvider.RoadWetness01 : 0f;
            CountersteerMath.ComputeSteeringAndLeanControl(
                _controlFrame.Steer, forwardSpeed, leanRad, rollRateRadS, wetness,
                _assistPreset.StabilityLevel, chassisConfig.csBlendSpeedLowMs, chassisConfig.csBlendSpeedHighMs,
                chassisConfig.fullLeanSpeedMs, chassisConfig.maxLeanDeg * Mathf.Deg2Rad,
                chassisConfig.wetLeanReduction, 1.0f,
                chassisConfig.maxSteerLockLowDeg * Mathf.Deg2Rad,
                chassisConfig.maxSteerLockHighDeg * Mathf.Deg2Rad,
                chassisConfig.countersteerP, chassisConfig.countersteerD,
                chassisConfig.steadyStateSteerGain, chassisConfig.countersteerRollTorqueGain,
                out float targetLeanRad, out _forkSteerAngleRad, out float csRollTorqueNm);

            // 5. Powertrain & Gearbox
            float gearRatio = (_gearIndex >= 0 && _gearIndex < engineConfig.gearRatios.Length)
                ? engineConfig.gearRatios[_gearIndex]
                : 0f;
            float clutchEngagement = _shiftTimer > 0f ? 0f : (1.0f - _controlFrame.Clutch);
            float rpmNorm = Mathf.Clamp01(_engineRpm / Mathf.Max(engineConfig.redlineRpm, 1f));
            float normTorque = engineConfig.EvaluateTorqueNormalized(rpmNorm);

            GearboxMath.StepPowertrain(
                _engineRpm, ref _revCutActive,
                _rearWheelOmega * chassisConfig.rearTyreRadiusM,
                chassisConfig.rearTyreRadiusM, gearRatio, engineConfig.finalDriveRatio,
                clutchEngagement, _controlFrame.Throttle,
                engineConfig.idleRpm, engineConfig.launchRpm, engineConfig.redlineRpm,
                engineConfig.revLimiterHysteresisRpm, engineConfig.rpmLagSec,
                engineConfig.peakTorqueNm, normTorque, engineConfig.maxEngineBrakeNm,
                engineConfig.drivetrainEfficiency, dt,
                out _engineRpm, out float driveTorqueNm, out float engBrakeTorqueNm);

            float netDriveTorqueNm = driveTorqueNm - engBrakeTorqueNm;
            float frontBrakeTorqueNm = _controlFrame.FrontBrake * engineConfig.maxFrontBrakeTorqueNm;
            float rearBrakeTorqueNm = _controlFrame.RearBrake * engineConfig.maxRearBrakeTorqueNm;

            // 6. Wheel Velocities & Pre-Aid Slip Estimate
            Vector3 frontVel = _rb.GetPointVelocity(frontHitOk ? frontHit.point : frontTop);
            Vector3 rearVel = _rb.GetPointVelocity(rearHitOk ? rearHit.point : rearTop);

            Vector3 frontWheelFwd = Quaternion.AngleAxis(_forkSteerAngleRad * Mathf.Rad2Deg, up) * fwd;
            Vector3 frontWheelRight = Vector3.Cross(up, frontWheelFwd).normalized;

            float vLongFront = Vector3.Dot(frontVel, frontWheelFwd);
            float vLatFront = Vector3.Dot(frontVel, frontWheelRight);
            float vLongRear = Vector3.Dot(rearVel, fwd);
            float vLatRear = Vector3.Dot(rearVel, right);

            float frontSlipEst = (_frontWheelOmega * chassisConfig.frontTyreRadiusM - vLongFront) / Mathf.Max(Mathf.Abs(vLongFront), 0.5f);
            float rearSlipEst = (_rearWheelOmega * chassisConfig.rearTyreRadiusM - vLongRear) / Mathf.Max(Mathf.Abs(vLongRear), 0.5f);

            // 7. Electronic Aids (ABS / TCS / EBS)
            _aidsModulator.Modulate(
                in _assistPreset, frontSlipEst, rearSlipEst, leanRad, pitchRad, fzFront, fzRear,
                ref netDriveTorqueNm, ref frontBrakeTorqueNm, ref rearBrakeTorqueNm,
                out bool absActive, out bool tcsActive, out bool ebsActive);

            // 8. Pacejka Tyre Forces
            TireFrictionMath.ComputeCombinedForces(
                fzFront, vLongFront, vLatFront, _frontWheelOmega, chassisConfig.frontTyreRadiusM,
                leanRad, tyreConfig.dryFrictionMu, 1.0f, wetness, tyreConfig.wetRetention,
                tyreConfig.hydroplaneSeverity, tyreConfig.hydroplaneOnsetSpeedMs,
                tyreConfig.nominalLoadN, tyreConfig.loadSensitivity, tyreConfig.camberThrust,
                tyreConfig.bx, tyreConfig.cx, tyreConfig.ex,
                tyreConfig.by, tyreConfig.cy, tyreConfig.ey,
                out float fxFront, out float fyFront, out _, out float alphaFront);

            TireFrictionMath.ComputeCombinedForces(
                fzRear, vLongRear, vLatRear, _rearWheelOmega, chassisConfig.rearTyreRadiusM,
                leanRad, tyreConfig.dryFrictionMu, 1.0f, wetness, tyreConfig.wetRetention,
                tyreConfig.hydroplaneSeverity, tyreConfig.hydroplaneOnsetSpeedMs,
                tyreConfig.nominalLoadN, tyreConfig.loadSensitivity, tyreConfig.camberThrust,
                tyreConfig.bx, tyreConfig.cx, tyreConfig.ex,
                tyreConfig.by, tyreConfig.cy, tyreConfig.ey,
                out float fxRear, out float fyRear, out float kappaRear, out float alphaRear);

            // Integrate wheel spin angular velocity (inertia ~ 1.1 kg*m^2 front, 1.4 kg*m^2 rear)
            float frontBrakeDir = _frontWheelOmega >= 0f ? -1f : 1f;
            float rearBrakeDir = _rearWheelOmega >= 0f ? -1f : 1f;
            float frontNetWheelTorque = (Mathf.Abs(_frontWheelOmega) > 0.05f || frontBrakeTorqueNm < 1f)
                ? frontBrakeTorqueNm * frontBrakeDir - fxFront * chassisConfig.frontTyreRadiusM
                : 0f;
            float rearNetWheelTorque = netDriveTorqueNm + rearBrakeTorqueNm * rearBrakeDir - fxRear * chassisConfig.rearTyreRadiusM;

            _frontWheelOmega = Mathf.Max(0f, _frontWheelOmega + (frontNetWheelTorque / 1.1f) * dt);
            _rearWheelOmega = Mathf.Max(0f, _rearWheelOmega + (rearNetWheelTorque / 1.4f) * dt);

            if (Mathf.Abs(vLongFront) < 0.3f && _controlFrame.FrontBrake > 0.1f) _frontWheelOmega = 0f;
            if (Mathf.Abs(vLongRear) < 0.3f && _controlFrame.RearBrake > 0.1f && _controlFrame.Throttle < 0.05f) _rearWheelOmega = 0f;

            // 9. Apply Forces to Rigidbody
            if (frontHitOk)
            {
                Vector3 fFrontWorld = frontHit.normal * fzFront + frontWheelFwd * fxFront + frontWheelRight * fyFront;
                _rb.AddForceAtPosition(fFrontWorld, frontHit.point, ForceMode.Force);
            }

            if (rearHitOk)
            {
                Vector3 fRearWorld = rearHit.normal * fzRear + fwd * fxRear + right * fyRear;
                _rb.AddForceAtPosition(fRearWorld, rearHit.point, ForceMode.Force);
            }

            // Aerodynamic drag
            float cdA = Mathf.Lerp(chassisConfig.aeroCdAUpright, chassisConfig.aeroCdATucked, _tuckFactor);
            float speedMag = vel.magnitude;
            if (speedMag > 0.5f)
            {
                Vector3 aeroDrag = -0.5f * chassisConfig.aeroAirDensity * cdA * speedMag * vel;
                _rb.AddForce(aeroDrag, ForceMode.Force);
            }

            // 10. Roll Stabilization, Countersteer Torque & Pitch Damping
            float speedMagClamped = Mathf.Max(0f, forwardSpeed);
            float rollDampTorque = -(assistConfig.rollDamp + assistConfig.speedDampScale * speedMagClamped) * rollRateRadS;
            float uprightTorque = 0f;

            if (speedMagClamped < chassisConfig.standstillSpeedMs && _controlFrame.Throttle < 0.05f)
            {
                // Virtual kickstand hold at standstill
                uprightTorque = -assistConfig.uprightReturn * 2.5f * leanRad;
            }
            else if (_isGrounded)
            {
                // Closed-loop roll tracking toward targetLeanRad + countersteer impulse
                float leanErr = targetLeanRad - leanRad;
                uprightTorque = assistConfig.uprightReturn * leanErr + csRollTorqueNm;
            }

            // Negative fwd applies positive right-lean (+X) torque in Unity's left-handed coordinate frame
            _rb.AddTorque(-fwd * (uprightTorque + rollDampTorque), ForceMode.Force);

            // Pitch damping (+right torque pitches nose down, so -pitchRate damps nose-up)
            float pitchRate = -Vector3.Dot(_rb.angularVelocity, right);
            _rb.AddTorque(-right * (-chassisConfig.pitchDampingNmSPerRad * pitchRate), ForceMode.Force);

            // Yaw slide damping
            if (_assistPreset.StabilityLevel > 0.01f && Mathf.Abs(alphaRear) > assistConfig.rearSlideThreshRad)
            {
                float yawDamp = -assistConfig.yawDampGain * _assistPreset.StabilityLevel * yawRateRadS;
                _rb.AddTorque(Vector3.up * yawDamp, ForceMode.Force);
            }

            // Update visual spin & fork/steering transforms
            _frontSpinDeg = (_frontSpinDeg + _frontWheelOmega * Mathf.Rad2Deg * dt) % 360f;
            _rearSpinDeg = (_rearSpinDeg + _rearWheelOmega * Mathf.Rad2Deg * dt) % 360f;
            UpdateMechanicalVisuals(frontCompM, rearCompM);

            bool isWheelie = !frontHitOk && rearHitOk && pitchDeg > 2.5f;
            bool isStoppie = frontHitOk && !rearHitOk && pitchDeg < -2.5f;

            PublishTelemetry(
                forwardSpeed, leanDeg, targetLeanRad * Mathf.Rad2Deg, pitchDeg, yawRateRadS,
                frontComp01, rearComp01, frontSuspVel, rearSuspVel, fzFront, fzRear,
                kappaRear, alphaFront, alphaRear, absActive, tcsActive, ebsActive, isWheelie, isStoppie);
        }

        private bool SampleWheelProbe(Vector3 origin, Vector3 dir, float radius, float maxDistance, RaycastHit[] hitBuffer, out RaycastHit bestHit)
        {
            int count = UnityEngine.Physics.SphereCastNonAlloc(origin, radius, dir, hitBuffer, maxDistance, roadLayerMask, QueryTriggerInteraction.Ignore);
            bestHit = default;
            if (count <= 0) return false;

            float minDist = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = hitBuffer[i];
                if (h.collider != null && h.collider.attachedRigidbody != _rb && h.distance < minDist)
                {
                    minDist = h.distance;
                    bestHit = h;
                    found = true;
                }
            }
            return found;
        }

        private void HandleGearShifts(float dt)
        {
            if (_shiftTimer > 0f)
            {
                _shiftTimer = Mathf.Max(0f, _shiftTimer - dt);
            }

            bool upEdge = _controlFrame.ShiftUp && !_prevShiftUp;
            bool downEdge = _controlFrame.ShiftDown && !_prevShiftDown;
            _prevShiftUp = _controlFrame.ShiftUp;
            _prevShiftDown = _controlFrame.ShiftDown;

            if (_assistPreset.AutoShift && _shiftTimer <= 0f)
            {
                if (_gearIndex < engineConfig.gearRatios.Length - 1 && _engineRpm >= 0.94f * engineConfig.redlineRpm)
                {
                    upEdge = true;
                }
                else if (_gearIndex > 1 && _engineRpm <= 0.38f * engineConfig.redlineRpm && _controlFrame.Throttle < 0.3f)
                {
                    downEdge = true;
                }
            }

            if (upEdge && _gearIndex < engineConfig.gearRatios.Length - 1)
            {
                _gearIndex++;
                _shiftTimer = engineConfig.quickshifterCutMs * 0.001f;
            }
            else if (downEdge && _gearIndex > 0)
            {
                _gearIndex--;
                _shiftTimer = engineConfig.quickshifterCutMs * 0.001f;
            }
        }

        private void UpdateMechanicalVisuals(float frontCompM, float rearCompM)
        {
            if (steeringTripleClampPivot != null)
            {
                steeringTripleClampPivot.localRotation = Quaternion.Euler(0f, _forkSteerAngleRad * Mathf.Rad2Deg, 0f);
            }
            if (frontForkLowerPivot != null && _hasFrontLowerBasePos)
            {
                float deltaF = frontCompM - staticFrontCompressionM;
                frontForkLowerPivot.localPosition = _frontLowerBaseLocalPos + new Vector3(0f, deltaF, 0f);
            }
            if (rearWheelVisual != null && _hasRearWheelBasePos)
            {
                float deltaR = rearCompM - staticRearCompressionM;
                rearWheelVisual.localPosition = _rearWheelBaseLocalPos + new Vector3(0f, deltaR, 0f);
            }
            if (frontWheelVisual != null)
            {
                frontWheelVisual.localRotation = Quaternion.Euler(_frontSpinDeg, 0f, 0f);
            }
            if (rearWheelVisual != null)
            {
                rearWheelVisual.localRotation = Quaternion.Euler(_rearSpinDeg, 0f, 0f);
            }
        }

        private void RespawnUpright()
        {
            _isCrashed = false;
            _crashTimer = 0f;
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            transform.SetPositionAndRotation(_lastSafePosition + Vector3.up * 0.25f, _lastSafeRotation);
            _frontWheelOmega = 0f;
            _rearWheelOmega = 0f;
            _engineRpm = engineConfig != null ? engineConfig.idleRpm : 1300f;
        }

        private void PublishTelemetry(
            float speedMs, float leanDeg, float targetLeanDeg, float pitchDeg, float yawRateRadS,
            float frontComp01, float rearComp01, float frontSuspVel, float rearSuspVel,
            float fzFront, float fzRear, float kappaRear, float alphaFront, float alphaRear,
            bool absActive, bool tcsActive, bool ebsActive, bool isWheelie, bool isStoppie)
        {
            float redline = engineConfig != null ? engineConfig.redlineRpm : 12000f;
            _telemetry = new BikeTelemetrySnapshot(
                speedMs,
                speedMs * 3.6f,
                _engineRpm,
                Mathf.Clamp01(_engineRpm / Mathf.Max(redline, 1f)),
                redline,
                _gearIndex,
                leanDeg,
                targetLeanDeg,
                pitchDeg,
                yawRateRadS,
                _forkSteerAngleRad * Mathf.Rad2Deg,
                frontComp01,
                rearComp01,
                frontSuspVel,
                rearSuspVel,
                fzFront,
                fzRear,
                kappaRear,
                alphaFront,
                alphaRear,
                _controlFrame.Throttle,
                _tuckFactor,
                SurfaceTypeId.Asphalt,
                absActive,
                tcsActive,
                ebsActive,
                isWheelie,
                isStoppie,
                _isGrounded,
                _isCrashed);
        }
    }
}
