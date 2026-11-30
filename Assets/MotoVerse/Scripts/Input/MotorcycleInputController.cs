using MotoVerse.Contracts;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace MotoVerse.Input
{
    /// <summary>
    /// Foundation input service reading <c>Unity.InputSystem</c> <c>Riding</c> actions,
    /// applying analog/keyboard shaping, and producing immutable <see cref="BikeControlFrame"/>s
    /// with zero per-frame heap allocations (<c>design/gdd/input-assists-gdd.md</c>).
    /// </summary>
    public sealed class MotorcycleInputController : MonoBehaviour, IInputService
    {
        public enum AssistPresetMode
        {
            Beginner,
            Standard,
            Track,
            ProSim
        }

        [Header("Configuration")]
        [SerializeField] private InputSettingsSO settings;
        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private AssistPresetMode presetMode = AssistPresetMode.Standard;

        private InputAction _steerAction;
        private InputAction _throttleAction;
        private InputAction _frontBrakeAction;
        private InputAction _rearBrakeAction;
        private InputAction _clutchAction;
        private InputAction _shiftUpAction;
        private InputAction _shiftDownAction;
        private InputAction _tuckAction;
        private InputAction _cameraSwitchAction;
        private InputAction _lookBackAction;
        private InputAction _respawnAction;
        private InputAction _toggleDebugHudAction;

        private float _currentSpeedMs;
        private float _kbSteer;
        private float _kbThrottle;
        private float _kbFrontBrake;
        private float _kbRearBrake;
        private float _shiftUpBufferTimer;
        private float _shiftDownBufferTimer;
        private float _respawnHoldTimer;
        private bool _cameraTogglePending;
        private bool _debugHudTogglePending;
        private bool _usingGamepad;

        public BikeControlFrame CurrentFrame { get; private set; }
        public AssistPreset ActiveAssistPreset { get; private set; }

        private void Awake()
        {
            ActiveAssistPreset = ResolvePreset(presetMode);
            CacheActions();
        }

        private void OnEnable()
        {
            EnableRidingMap(true);
        }

        private void OnDisable()
        {
            EnableRidingMap(false);
            CurrentFrame = BikeControlFrame.Zero;
        }

        public void UpdateSpeedContext(float speedMs)
        {
            _currentSpeedMs = speedMs;
        }

        public void SetPresetMode(AssistPresetMode mode)
        {
            presetMode = mode;
            ActiveAssistPreset = ResolvePreset(mode);
        }

        /// <summary>
        /// Samples hardware inputs in render <c>Update</c> (with rising-edge buffering for shifts)
        /// so <c>FixedUpdate</c> consumes a clean, deterministic <see cref="BikeControlFrame"/>.
        /// </summary>
        public void Sample(float deltaTime)
        {
            if (settings == null || inputActions == null)
            {
                CurrentFrame = BikeControlFrame.Zero;
                return;
            }

            float atten = InputShapingMath.ComputeSpeedAttenuation(
                _currentSpeedMs,
                settings.attenStartSpeedMs,
                settings.attenEndSpeedMs,
                settings.highSpeedSteerScale,
                out float speedT);

            float rawSteer = ReadFloat(_steerAction);
            float rawThrottle = ReadFloat(_throttleAction);
            float rawFrontBrake = ReadFloat(_frontBrakeAction);
            float rawRearBrake = ReadFloat(_rearBrakeAction);
            float rawClutch = ReadFloat(_clutchAction);

            DetectActiveDevice();

            float steer;
            float throttle;
            float frontBrake;
            float rearBrake;

            if (_usingGamepad)
            {
                steer = InputShapingMath.ShapeAnalogSteer(rawSteer, settings.steerDeadzone, settings.steerExponent, atten);
                throttle = InputShapingMath.ShapeTrigger01(rawThrottle, settings.triggerDeadzone, settings.throttleTriggerExponent);
                frontBrake = InputShapingMath.ShapeTrigger01(rawFrontBrake, settings.triggerDeadzone, settings.brakeTriggerExponent);
                rearBrake = InputShapingMath.ShapeTrigger01(rawRearBrake, settings.triggerDeadzone, settings.brakeTriggerExponent);
                _kbSteer = steer;
                _kbThrottle = throttle;
                _kbFrontBrake = frontBrake;
                _kbRearBrake = rearBrake;
            }
            else
            {
                _kbSteer = InputShapingMath.StepKeyboardSteer(
                    _kbSteer, rawSteer, atten, speedT,
                    settings.keyboardSteerAttack, settings.keyboardSteerRelease,
                    settings.keyboardHighSpeedScale, deltaTime);
                _kbThrottle = InputShapingMath.StepDigitalAxis01(
                    _kbThrottle, rawThrottle, settings.keyboardTbAttack, settings.keyboardTbRelease, deltaTime);
                _kbFrontBrake = InputShapingMath.StepDigitalAxis01(
                    _kbFrontBrake, rawFrontBrake, settings.keyboardTbAttack, settings.keyboardTbRelease, deltaTime);
                _kbRearBrake = InputShapingMath.StepDigitalAxis01(
                    _kbRearBrake, rawRearBrake, settings.keyboardTbAttack, settings.keyboardTbRelease, deltaTime);

                steer = _kbSteer;
                throttle = _kbThrottle;
                frontBrake = _kbFrontBrake;
                rearBrake = _kbRearBrake;
            }

            if (ActiveAssistPreset.UnifiedBraking)
            {
                rearBrake = Mathf.Max(rearBrake, settings.unifiedRearBrakeRatio * frontBrake);
            }

            float bufferSec = settings.shiftInputBufferMs * 0.001f;
            if (_shiftUpAction != null && _shiftUpAction.WasPressedThisFrame())
            {
                _shiftUpBufferTimer = bufferSec;
            }
            else if (_shiftUpBufferTimer > 0f)
            {
                _shiftUpBufferTimer = Mathf.Max(0f, _shiftUpBufferTimer - deltaTime);
            }

            if (_shiftDownAction != null && _shiftDownAction.WasPressedThisFrame())
            {
                _shiftDownBufferTimer = bufferSec;
            }
            else if (_shiftDownBufferTimer > 0f)
            {
                _shiftDownBufferTimer = Mathf.Max(0f, _shiftDownBufferTimer - deltaTime);
            }

            if (_cameraSwitchAction != null && _cameraSwitchAction.WasPressedThisFrame())
            {
                _cameraTogglePending = true;
            }

            if (_toggleDebugHudAction != null && _toggleDebugHudAction.WasPressedThisFrame())
            {
                _debugHudTogglePending = true;
            }

            bool respawnTriggered = false;
            if (_respawnAction != null && _respawnAction.IsPressed())
            {
                _respawnHoldTimer += deltaTime;
                if (_respawnHoldTimer >= settings.resetHoldDuration)
                {
                    respawnTriggered = true;
                    _respawnHoldTimer = 0f;
                }
            }
            else
            {
                _respawnHoldTimer = 0f;
            }

            bool tuck = _tuckAction != null && _tuckAction.IsPressed();
            bool lookBack = _lookBackAction != null && _lookBackAction.IsPressed();

            CurrentFrame = new BikeControlFrame(
                steer,
                throttle,
                frontBrake,
                rearBrake,
                Mathf.Clamp01(rawClutch),
                _shiftUpBufferTimer > 0f,
                _shiftDownBufferTimer > 0f,
                tuck,
                _cameraTogglePending,
                lookBack,
                respawnTriggered);
        }

        public void ConsumeShiftUp() => _shiftUpBufferTimer = 0f;
        public void ConsumeShiftDown() => _shiftDownBufferTimer = 0f;
        public void ConsumeCameraToggle() => _cameraTogglePending = false;
        public bool ConsumeDebugHudToggle()
        {
            if (!_debugHudTogglePending) return false;
            _debugHudTogglePending = false;
            return true;
        }

        private void Update()
        {
            Sample(Time.deltaTime);
        }

        private void CacheActions()
        {
            if (inputActions == null) return;
            var riding = inputActions.FindActionMap("Riding", false);
            if (riding == null) return;

            _steerAction = riding.FindAction("Steer", false);
            _throttleAction = riding.FindAction("Throttle", false);
            _frontBrakeAction = riding.FindAction("FrontBrake", false);
            _rearBrakeAction = riding.FindAction("RearBrake", false);
            _clutchAction = riding.FindAction("Clutch", false);
            _shiftUpAction = riding.FindAction("ShiftUp", false);
            _shiftDownAction = riding.FindAction("ShiftDown", false);
            _tuckAction = riding.FindAction("RiderTuck", false);
            _cameraSwitchAction = riding.FindAction("CameraSwitch", false);
            _lookBackAction = riding.FindAction("LookBack", false);
            _respawnAction = riding.FindAction("RespawnReset", false);
            _toggleDebugHudAction = riding.FindAction("ToggleDebugHud", false);
        }

        private void EnableRidingMap(bool enable)
        {
            if (inputActions == null) return;
            var riding = inputActions.FindActionMap("Riding", false);
            if (riding == null) return;
            if (enable) riding.Enable();
            else riding.Disable();
        }

        private void DetectActiveDevice()
        {
            InputControl active = _steerAction?.activeControl ?? _throttleAction?.activeControl;
            if (active != null)
            {
                _usingGamepad = active.device is Gamepad;
            }
        }

        private static float ReadFloat(InputAction action) => action != null ? action.ReadValue<float>() : 0f;

        private static AssistPreset ResolvePreset(AssistPresetMode mode) => mode switch
        {
            AssistPresetMode.Beginner => AssistPreset.Beginner,
            AssistPresetMode.Track => AssistPreset.Track,
            AssistPresetMode.ProSim => AssistPreset.ProSim,
            _ => AssistPreset.Standard
        };
    }
}
