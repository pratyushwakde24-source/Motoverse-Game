using System;
using UnityEngine;

namespace MotoVerse.UI
{
    public enum RpmZone : byte
    {
        Normal = 0,
        ShiftWarning = 1,
        Redline = 2
    }

    /// <summary>
    /// Pure, zero-allocation UI Toolkit telemetry smoothing, safety flash clamping,
    /// and pre-allocated string lookup math (<c>design/gdd/ui-toolkit-hud-menus-gdd.md</c>).
    /// </summary>
    public static class HudTelemetryMath
    {
        private const int MaxSpeedLookup = 399;
        private const int RpmBucketStep = 50;
        private const int MaxRpmBuckets = 360; // 0 .. 18,000 RPM

        private static readonly string[] SpeedStrings = new string[MaxSpeedLookup + 1];
        private static readonly string[] GearStrings = { "N", "1", "2", "3", "4", "5", "6" };
        private static readonly string[] RpmStepStrings = new string[MaxRpmBuckets + 1];
        private static readonly string[] AbsPillStrings = { "○ ABS", "● ABS", "▲ ABS" };
        private static readonly string[] TcsPillStrings = { "○ TCS", "● TCS", "▲ TCS" };
        private static readonly string[] EbsPillStrings = { "○ EBS", "● EBS", "▲ EBS" };

        static HudTelemetryMath()
        {
            for (int i = 0; i <= MaxSpeedLookup; i++)
            {
                SpeedStrings[i] = i.ToString();
            }

            for (int i = 0; i <= MaxRpmBuckets; i++)
            {
                RpmStepStrings[i] = (i * RpmBucketStep).ToString();
            }
        }

        public static float SmoothTachNormalized(float currentNorm, float targetNorm, float dt, float tauSec)
        {
            float clampedDt = Mathf.Max(0f, dt);
            float tau = Mathf.Max(tauSec, 0.005f);
            float alpha = 1f - Mathf.Exp(-clampedDt / tau);
            float target = Mathf.Clamp01(targetNorm);
            return Mathf.Clamp01(currentNorm + (target - currentNorm) * alpha);
        }

        public static float ComputeArcSweepAngleDeg(float rpmDispNorm, float startDeg, float spanDeg)
        {
            return startDeg + Mathf.Clamp01(rpmDispNorm) * spanDeg;
        }

        public static RpmZone EvaluateRpmZone(float rpmDispNorm, float shiftWarnThreshold, float redlineThreshold)
        {
            if (rpmDispNorm >= redlineThreshold) return RpmZone.Redline;
            if (rpmDispNorm >= shiftWarnThreshold) return RpmZone.ShiftWarning;
            return RpmZone.Normal;
        }

        public static bool EvaluateWarningFlashOn(float unscaledTimeSec, float requestedHz, bool steadyGlowEnabled)
        {
            if (steadyGlowEnabled) return true;
            float hz = Mathf.Clamp(requestedHz, 0.1f, 2.5f);
            float period = 1f / hz;
            float phase = (Mathf.Max(0f, unscaledTimeSec) % period) / period;
            return phase < 0.5f;
        }

        public static bool TryUpdateSpeedInt(
            float speedKmh,
            float hysteresisKmh,
            ref int lastSpeedInt,
            out string formatted)
        {
            float clampedSpeed = Mathf.Max(0f, speedKmh);
            int next;
            if (lastSpeedInt >= 0 && Mathf.Abs(clampedSpeed - lastSpeedInt) < 0.5f + Mathf.Max(0f, hysteresisKmh))
            {
                next = lastSpeedInt;
            }
            else
            {
                next = Mathf.Clamp(Mathf.RoundToInt(clampedSpeed), 0, MaxSpeedLookup);
            }

            if (next == lastSpeedInt)
            {
                formatted = null;
                return false;
            }

            lastSpeedInt = next;
            formatted = SpeedStrings[next];
            return true;
        }

        public static bool TryUpdateGearInt(int gearIndex, ref int lastGearIndex, out string formatted)
        {
            int clamped = Mathf.Clamp(gearIndex, 0, GearStrings.Length - 1);
            if (clamped == lastGearIndex)
            {
                formatted = null;
                return false;
            }

            lastGearIndex = clamped;
            formatted = GearStrings[clamped];
            return true;
        }

        public static bool TryUpdateRpmStep(float engineRpm, ref int lastRpmBucket, out string formatted)
        {
            int bucket = Mathf.Clamp(Mathf.RoundToInt(Mathf.Max(0f, engineRpm) / RpmBucketStep), 0, MaxRpmBuckets);
            if (bucket == lastRpmBucket)
            {
                formatted = null;
                return false;
            }

            lastRpmBucket = bucket;
            formatted = RpmStepStrings[bucket];
            return true;
        }

        public static void PopulateAssistPillCache(string[] target, string baseText)
        {
            if (target == null || target.Length < 3) return;

            if (string.Equals(baseText, "ABS", StringComparison.Ordinal))
            {
                target[0] = AbsPillStrings[0];
                target[1] = AbsPillStrings[1];
                target[2] = AbsPillStrings[2];
                return;
            }

            if (string.Equals(baseText, "TCS", StringComparison.Ordinal))
            {
                target[0] = TcsPillStrings[0];
                target[1] = TcsPillStrings[1];
                target[2] = TcsPillStrings[2];
                return;
            }

            if (string.Equals(baseText, "EBS", StringComparison.Ordinal))
            {
                target[0] = EbsPillStrings[0];
                target[1] = EbsPillStrings[1];
                target[2] = EbsPillStrings[2];
                return;
            }

            target[0] = $"○ {baseText}";
            target[1] = $"● {baseText}";
            target[2] = $"▲ {baseText}";
        }
    }
}
