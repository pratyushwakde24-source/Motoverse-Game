using MotoVerse.Contracts;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace MotoVerse.Input
{
    /// <summary>
    /// Mobile touch and IMU/gyro tilt implementation of <see cref="IInputService"/>.
    /// Reads <c>EnhancedTouch</c> and <c>Accelerometer</c> / <c>GravitySensor</c> with
    /// zero per-frame managed heap allocations, staying clear of Agent B's bottom-center HUD
    /// in <c>MobileLandscape</c> by using only the outer 20% left/right screen edges.
    /// </summary>
    public sealed class MobileTouchInputProvider : MonoBehaviour, IInputService
    {
        [Header("Configuration")]
        [SerializeField] private InputSettingsSO settings;
        [SerializeField] private MotorcycleInputController.AssistPresetMode presetMode =
            MotorcycleInputController.AssistPresetMode.Standard;

        [Header("Tilt Steering (IMU / Gravity)")]
        [SerializeField] private bool useTiltSteering = true;
        [SerializeField, Range(0.01f, 0.25f)] private float tiltDeadzone = 0.06f;
        [SerializeField, Range(0.20f, 0.90f)] private float maxTiltNormalized = 0.55f;
        [SerializeField, Range(1.00f, 2.20f)] private float tiltExponent = 1.25f;
        [SerializeField, Range(0.01f, 0.25f)] private float tiltSmoothingSec = 0.06f;

        [Header("Virtual Thumb-Steer")]
        [SerializeField, Range(0.03f, 0.18f)] private float thumbMaxTravelNormalizedX = 0.08f;
        [SerializeField, Range(0.01f, 0.20f)] private float thumbDeadzone = 0.05f;
        [SerializeField, Range(1.00f, 2.20f)] private float thumbExponent = 1.20f;

        private float _currentSpeedMs;
        private float _neutralTiltOffset;
        private float _smoothedTiltSteer;

        private int _leftFingerId = -1;
        private float _leftAnchorNormX;

        private int _rightFingerId = -1;

        public BikeControlFrame CurrentFrame { get; private set; }
        public AssistPreset ActiveAssistPreset { get; private set; }

        private void Awake()
        {
            ActiveAssistPreset = ResolvePreset(presetMode);
        }

        private void OnEnable()
        {
            EnhancedTouchSupport.Enable();
            SetTiltSensorsEnabled(useTiltSteering);
        }

        private void OnDisable()
        {
            SetTiltSensorsEnabled(false);
            EnhancedTouchSupport.Disable();
            _leftFingerId = -1;
            _rightFingerId = -1;
            _smoothedTiltSteer = 0.0f;
            CurrentFrame = BikeControlFrame.Zero;
        }

        public void UpdateSpeedContext(float speedMs)
        {
            _currentSpeedMs = speedMs;
        }

        public void SetPresetMode(MotorcycleInputController.AssistPresetMode mode)
        {
            presetMode = mode;
            ActiveAssistPreset = ResolvePreset(mode);
        }

        public void SetTiltSteeringEnabled(bool enabled)
        {
            useTiltSteering = enabled;
            if (isActiveAndEnabled)
            {
                SetTiltSensorsEnabled(enabled);
            }
        }

        public void RecalibrateTilt()
        {
            _neutralTiltOffset = ReadRawLateralTilt();
        }

        public void Sample(float deltaTime)
        {
            int screenW = Screen.width;
            int screenH = Screen.height;

            float thumbSteer = 0.0f;
            bool hasThumbSteer = false;
            float throttle = 0.0f;
            float frontBrake = 0.0f;
            float rearBrake = 0.0f;
            bool shiftUp = false;
            bool shiftDown = false;

            var touches = Touch.activeTouches;
            int touchCount = touches.Count;

            for (int i = 0; i < touchCount; i++)
            {
                Touch touch = touches[i];
                TouchPhase phase = touch.phase;
                Vector2 pos = touch.screenPosition;
                float normX = MobileTouchInputMath.NormalizeScreenCoord(pos.x, screenW);
                float normY = MobileTouchInputMath.NormalizeScreenCoord(pos.y, screenH);
                int touchId = touch.touchId;

                if (phase == TouchPhase.Began)
                {
                    if (_leftFingerId == -1 && MobileTouchInputMath.IsInLeftEdgeZone(normX))
                    {
                        if (normY <= MobileTouchInputMath.LeftShiftDownMaxY)
                        {
                            shiftDown = true;
                        }
                        else
                        {
                            _leftFingerId = touchId;
                            _leftAnchorNormX = normX;
                        }
                    }
                    else if (_rightFingerId == -1 && MobileTouchInputMath.IsInRightEdgeZone(normX))
                    {
                        if (normY >= MobileTouchInputMath.RightShiftUpMinY)
                        {
                            shiftUp = true;
                        }
                        else
                        {
                            _rightFingerId = touchId;
                        }
                    }
                }

                bool isEnded = phase == TouchPhase.Ended || phase == TouchPhase.Canceled;

                if (touchId == _leftFingerId)
                {
                    if (isEnded)
                    {
                        _leftFingerId = -1;
                    }
                    else
                    {
                        hasThumbSteer = true;
                        thumbSteer = MobileTouchInputMath.ComputeThumbSteer(
                            normX,
                            _leftAnchorNormX,
                            thumbMaxTravelNormalizedX,
                            thumbDeadzone,
                            thumbExponent);
                    }
                }
                else if (touchId == _rightFingerId)
                {
                    if (isEnded)
                    {
                        _rightFingerId = -1;
                    }
                    else if (normY >= MobileTouchInputMath.RightThrottleMinY)
                    {
                        throttle = MobileTouchInputMath.ComputeTouchAxis01(
                            normY,
                            MobileTouchInputMath.RightThrottleMinY,
                            MobileTouchInputMath.RightShiftUpMinY);
                    }
                    else
                    {
                        float brakeStrength = 1.0f - MobileTouchInputMath.ComputeTouchAxis01(
                            normY,
                            0.0f,
                            MobileTouchInputMath.RightThrottleMinY);

                        if (normX >= 0.90f)
                        {
                            frontBrake = math.max(frontBrake, brakeStrength);
                        }
                        else
                        {
                            rearBrake = math.max(rearBrake, brakeStrength);
                        }
                    }
                }
            }

            float rawSteer;
            if (hasThumbSteer)
            {
                rawSteer = thumbSteer;
            }
            else if (useTiltSteering)
            {
                float targetTilt = MobileTouchInputMath.ComputeTiltSteer(
                    ReadRawLateralTilt(),
                    _neutralTiltOffset,
                    tiltDeadzone,
                    maxTiltNormalized,
                    tiltExponent);

                _smoothedTiltSteer = MobileTouchInputMath.SmoothTiltSteer(
                    _smoothedTiltSteer,
                    targetTilt,
                    tiltSmoothingSec,
                    deltaTime);

                rawSteer = _smoothedTiltSteer;
            }
            else
            {
                rawSteer = 0.0f;
            }

            float speedAtten = settings != null
                ? InputShapingMath.ComputeSpeedAttenuation(
                    _currentSpeedMs,
                    settings.attenStartSpeedMs,
                    settings.attenEndSpeedMs,
                    settings.highSpeedSteerScale,
                    out _)
                : 1.0f;

            float unifiedRatio = settings != null ? settings.unifiedRearBrakeRatio : 0.45f;

            CurrentFrame = MobileTouchInputMath.BuildControlFrame(
                steer: rawSteer,
                throttle01: throttle,
                frontBrake01: frontBrake,
                rearBrake01: rearBrake,
                speedAttenuation: speedAtten,
                assistPreset: ActiveAssistPreset,
                unifiedRearBrakeRatio: unifiedRatio,
                shiftUp: shiftUp,
                shiftDown: shiftDown);
        }

        private static float ReadRawLateralTilt()
        {
            GravitySensor gravity = GravitySensor.current;
            if (gravity != null && gravity.enabled)
            {
                return gravity.gravity.ReadValue().x;
            }

            Accelerometer accel = Accelerometer.current;
            if (accel != null && accel.enabled)
            {
                return accel.acceleration.ReadValue().x;
            }

            return 0.0f;
        }

        private static void SetTiltSensorsEnabled(bool enabled)
        {
            GravitySensor gravity = GravitySensor.current;
            if (gravity != null)
            {
                if (enabled) InputSystem.EnableDevice(gravity);
                else InputSystem.DisableDevice(gravity);
            }

            Accelerometer accel = Accelerometer.current;
            if (accel != null)
            {
                if (enabled) InputSystem.EnableDevice(accel);
                else InputSystem.DisableDevice(accel);
            }
        }

        private static AssistPreset ResolvePreset(MotorcycleInputController.AssistPresetMode mode)
        {
            return mode switch
            {
                MotorcycleInputController.AssistPresetMode.Beginner => AssistPreset.Beginner,
                MotorcycleInputController.AssistPresetMode.Standard => AssistPreset.Standard,
                MotorcycleInputController.AssistPresetMode.Track => AssistPreset.Track,
                MotorcycleInputController.AssistPresetMode.ProSim => AssistPreset.ProSim,
                _ => AssistPreset.Standard
            };
        }
    }
}
