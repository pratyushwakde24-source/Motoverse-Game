using MotoVerse.Contracts;
using Unity.Cinemachine;
using UnityEngine;

namespace MotoVerse.Camera
{
    /// <summary>
    /// Cinemachine 3.x chase camera rig implementing <c>design/gdd/camera-system-gdd.md</c>.
    /// Decouples camera roll from raw chassis roll (clamped &lt;= 15 deg) and drives speed-linked FOV/pullback.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    public sealed class ChaseCameraRig : MonoBehaviour
    {
        [SerializeField] private CameraRigConfigSO config;
        [SerializeField] private MonoBehaviour physicsStateBehaviour;
        [SerializeField] private CinemachineCamera chaseCamera;
        [SerializeField] private CinemachineFollow followComponent;
        [SerializeField] private CinemachineRotationComposer aimComponent;
        [SerializeField] private Transform followTargetProxy;

        private IMotorcyclePhysicsState _physicsState;
        private float _currentFov;
        private float _currentRollDeg;
        private float _currentYawDeg;
        private float _currentApexYawDeg;
        private bool _initialized;
        private float _lastDt;
        private int _lateUpdateCount;
        private float _lastLeanRead;
        private float _lastRollScale;

        public float DebugRollDeg => _currentRollDeg;
        public float DebugFovDeg => _currentFov;
        public float DebugLastDt => _lastDt;
        public int DebugLateUpdateCount => _lateUpdateCount;
        public float DebugLastLean => _lastLeanRead;
        public float DebugRollScale => _lastRollScale;
        public int DebugPhysicsId => (_physicsState as MonoBehaviour)?.GetInstanceID() ?? -1;

        private void Awake()
        {
            if (physicsStateBehaviour is IMotorcyclePhysicsState state)
            {
                _physicsState = state;
            }

            if (chaseCamera != null)
            {
                if (followComponent == null) followComponent = chaseCamera.GetComponent<CinemachineFollow>();
                if (aimComponent == null) aimComponent = chaseCamera.GetComponent<CinemachineRotationComposer>();
            }
        }

        private void Start()
        {
            if (config != null)
            {
                _currentFov = config.baseFovDeg;
            }
            SnapToBike();
        }

        public void Configure(
            CameraRigConfigSO rigConfig,
            IMotorcyclePhysicsState physicsState,
            CinemachineCamera cam,
            CinemachineFollow follow,
            Transform proxy)
        {
            config = rigConfig;
            _physicsState = physicsState;
            chaseCamera = cam;
            followComponent = follow;
            followTargetProxy = proxy;
        }

        private void SnapToBike()
        {
            if (_physicsState == null || followTargetProxy == null) return;

            Vector3 pos = _physicsState.WorldPosition;
            Quaternion rot = _physicsState.WorldRotation;
            Vector3 flatFwd = Vector3.ProjectOnPlane(rot * Vector3.forward, Vector3.up);
            if (flatFwd.sqrMagnitude < 0.001f) flatFwd = Vector3.forward;

            _currentYawDeg = Quaternion.LookRotation(flatFwd, Vector3.up).eulerAngles.y;
            _currentRollDeg = 0f;
            followTargetProxy.SetPositionAndRotation(pos, Quaternion.Euler(0f, _currentYawDeg, 0f));
            _initialized = true;
        }

        private void LateUpdate()
        {
            if (config == null || _physicsState == null || chaseCamera == null || followTargetProxy == null)
            {
                return;
            }

            if (!_initialized)
            {
                SnapToBike();
            }

            float dt = Time.deltaTime;
            _lastDt = dt;
            _lateUpdateCount++;
            BikeTelemetrySnapshot snap = _physicsState.Current;

            // Smooth yaw tracking + corner apex look-ahead
            Quaternion bikeRot = _physicsState.WorldRotation;
            Vector3 flatFwd = Vector3.ProjectOnPlane(bikeRot * Vector3.forward, Vector3.up);
            if (flatFwd.sqrMagnitude > 0.001f)
            {
                float targetYaw = Quaternion.LookRotation(flatFwd.normalized, Vector3.up).eulerAngles.y;
                float yawAlpha = 1f - Mathf.Exp(-dt / Mathf.Max(config.yawSmoothingSec, 0.01f));
                _currentYawDeg = Mathf.LerpAngle(_currentYawDeg, targetYaw, yawAlpha);
            }

            float rawApexYaw = config.apexLookLeanGain * snap.LeanAngleDeg
                             + config.apexLookYawRateGain * (snap.YawRateRadS * Mathf.Rad2Deg);
            float clampedApexYaw = Mathf.Clamp(rawApexYaw, -config.maxApexLookYawDeg, config.maxApexLookYawDeg);
            float apexAlpha = 1f - Mathf.Exp(-dt / Mathf.Max(config.apexLookSmoothingSec, 0.01f));
            _currentApexYawDeg = Mathf.Lerp(_currentApexYawDeg, clampedApexYaw, apexAlpha);

            followTargetProxy.SetPositionAndRotation(
                _physicsState.WorldPosition,
                Quaternion.Euler(0f, _currentYawDeg + _currentApexYawDeg, 0f));

            // Clamped anti-nausea horizon roll via Cinemachine Lens.Dutch
            _lastLeanRead = snap.LeanAngleDeg;
            _lastRollScale = config.rollFollowScale;
            float rawRoll = config.rollFollowScale * snap.LeanAngleDeg;
            float clampedRoll = Mathf.Clamp(rawRoll, -config.maxHorizonRollDeg, config.maxHorizonRollDeg);
            float rollAlpha = 1f - Mathf.Exp(-dt / Mathf.Max(config.rollSmoothingSec, 0.01f));
            _currentRollDeg = Mathf.Lerp(_currentRollDeg, clampedRoll, rollAlpha);

            // Speed-linked FOV and follow pullback
            float speedSpan = Mathf.Max(config.fovMaxSpeedMs - config.fovMinSpeedMs, 0.1f);
            float u = Mathf.Clamp01((snap.SpeedMs - config.fovMinSpeedMs) / speedSpan);
            float s = u * u * (3f - 2f * u);

            float targetFov = config.baseFovDeg + config.maxSpeedFovDeltaDeg * s + config.tuckFovDeltaDeg * snap.TuckFactor;
            float fovAlpha = 1f - Mathf.Exp(-dt / Mathf.Max(config.fovSmoothingSec, 0.01f));
            _currentFov = Mathf.Lerp(_currentFov, targetFov, fovAlpha);

            LensSettings lens = chaseCamera.Lens;
            lens.FieldOfView = _currentFov;
            lens.Dutch = -_currentRollDeg;
            chaseCamera.Lens = lens;

            if (followComponent != null)
            {
                float dist = config.baseDistanceM + config.speedPullbackM * s;
                followComponent.FollowOffset = new Vector3(0f, config.baseHeightM, -dist);
            }

            if (aimComponent != null)
            {
                aimComponent.TargetOffset = new Vector3(0f, config.lookAheadHeightM, config.lookAheadForwardM);
            }
        }
    }
}
