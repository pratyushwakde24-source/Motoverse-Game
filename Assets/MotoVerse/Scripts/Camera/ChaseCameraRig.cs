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
        private float _lastLeanDeg;
        private int _lateUpdateCount;
        private bool _initialized;

        public float DebugRollDeg => _currentRollDeg;
        public float DebugFovDeg => _currentFov;
        public int DebugLateUpdateCount => _lateUpdateCount;
        public float DebugLastLean => _lastLeanDeg;
        public float DebugRollScale => config != null ? config.rollFollowScale : 0f;
        public int DebugPhysicsId => _physicsState is Object obj ? obj.GetInstanceID() : 0;

        private void Awake()
        {
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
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
            if (chaseCamera != null && aimComponent == null)
            {
                aimComponent = chaseCamera.GetComponent<CinemachineRotationComposer>();
            }
            if (config != null && _currentFov <= 0f)
            {
                _currentFov = config.baseFovDeg;
            }
            _initialized = false;
        }

        private void ResolveReferences()
        {
            if (_physicsState == null && physicsStateBehaviour is IMotorcyclePhysicsState wiredState)
            {
                _physicsState = wiredState;
            }

            if (_physicsState == null)
            {
                _physicsState = GetComponentInParent<IMotorcyclePhysicsState>();
            }

            if (_physicsState == null)
            {
                MonoBehaviour[] behaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
                for (int i = 0; i < behaviours.Length; i++)
                {
                    if (behaviours[i] is IMotorcyclePhysicsState foundState)
                    {
                        _physicsState = foundState;
                        physicsStateBehaviour = behaviours[i];
                        break;
                    }
                }
            }

            if (chaseCamera == null)
            {
                chaseCamera = GetComponent<CinemachineCamera>();
                if (chaseCamera == null)
                {
                    chaseCamera = FindFirstObjectByType<CinemachineCamera>();
                }
            }

            if (chaseCamera != null)
            {
                if (followComponent == null) followComponent = chaseCamera.GetComponent<CinemachineFollow>();
                if (aimComponent == null) aimComponent = chaseCamera.GetComponent<CinemachineRotationComposer>();
                if (followTargetProxy == null) followTargetProxy = chaseCamera.Target.TrackingTarget;
            }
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
                if (_currentFov <= 0f)
                {
                    _currentFov = config.baseFovDeg;
                }
            }

            _lateUpdateCount++;
            float dt = Mathf.Max(Time.deltaTime, 0f);
            BikeTelemetrySnapshot snap = _physicsState.Current;
            _lastLeanDeg = snap.LeanAngleDeg;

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
