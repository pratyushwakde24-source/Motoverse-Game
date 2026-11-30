using UnityEngine;

namespace MotoVerse.Input
{
    /// <summary>
    /// Externalized input shaping and assist smoothing parameters (<c>design/gdd/input-assists-gdd.md</c>).
    /// Zero magic numbers in C# input code.
    /// </summary>
    [CreateAssetMenu(fileName = "InputSettingsSO", menuName = "MotoVerse/Input/Input Settings")]
    public sealed class InputSettingsSO : ScriptableObject
    {
        [Header("Analog Steering")]
        [Range(0.02f, 0.20f)] public float steerDeadzone = 0.08f;
        [Range(1.00f, 2.20f)] public float steerExponent = 1.35f;
        [Min(1f)] public float attenStartSpeedMs = 15.0f;
        [Min(5f)] public float attenEndSpeedMs = 75.0f;
        [Range(0.55f, 0.90f)] public float highSpeedSteerScale = 0.72f;

        [Header("Keyboard Progressive Smoothing")]
        [Range(2.0f, 5.5f)] public float keyboardSteerAttack = 3.4f;
        [Range(4.0f, 9.0f)] public float keyboardSteerRelease = 6.0f;
        [Range(0.45f, 0.85f)] public float keyboardHighSpeedScale = 0.60f;
        [Range(3.5f, 8.0f)] public float keyboardTbAttack = 5.0f;
        [Range(6.0f, 12.0f)] public float keyboardTbRelease = 9.0f;

        [Header("Analog Triggers & Unified Braking")]
        [Range(0.0f, 0.15f)] public float triggerDeadzone = 0.04f;
        [Range(1.00f, 1.80f)] public float throttleTriggerExponent = 1.00f;
        [Range(1.00f, 1.80f)] public float brakeTriggerExponent = 1.15f;
        [Range(0.0f, 0.80f)] public float unifiedRearBrakeRatio = 0.45f;

        [Header("Buffering & Timers")]
        [Range(50, 200)] public int shiftInputBufferMs = 100;
        [Range(0.3f, 2.0f)] public float resetHoldDuration = 0.80f;
    }
}
