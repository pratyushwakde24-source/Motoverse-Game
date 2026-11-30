using Unity.Mathematics;

namespace MotoVerse.Input
{
    /// <summary>
    /// Pure, allocation-free input shaping formulas implementing <c>design/gdd/input-assists-gdd.md</c>.
    /// </summary>
    public static class InputShapingMath
    {
        public static float ComputeSpeedAttenuation(
            float speedMs,
            float attenStartSpeedMs,
            float attenEndSpeedMs,
            float minScale,
            out float speedT)
        {
            float span = math.max(attenEndSpeedMs - attenStartSpeedMs, 0.01f);
            speedT = math.saturate((speedMs - attenStartSpeedMs) / span);
            float smooth = speedT * speedT * (3.0f - 2.0f * speedT);
            return math.lerp(1.0f, minScale, smooth);
        }

        public static float ShapeAnalogSteer(
            float rawSteer,
            float deadzone,
            float exponent,
            float speedAttenuation)
        {
            float dz = math.clamp(deadzone, 0.0f, 0.50f);
            float absRaw = math.abs(rawSteer);
            if (absRaw <= dz)
            {
                return 0.0f;
            }

            float remapped = math.sign(rawSteer) * ((absRaw - dz) / (1.0f - dz));
            float curved = math.sign(remapped) * math.pow(math.abs(remapped), math.max(exponent, 1.0f));
            return math.clamp(curved * speedAttenuation, -1.0f, 1.0f);
        }

        public static float StepKeyboardSteer(
            float current,
            float targetDigital,
            float speedAttenuation,
            float speedT,
            float attackRate,
            float releaseRate,
            float highSpeedScale,
            float dt)
        {
            float clampedDt = math.min(dt, 0.05f);
            bool releasing = math.abs(targetDigital) < 0.01f ||
                             (math.abs(current) > 0.01f && math.sign(targetDigital) != math.sign(current));
            float rate = releasing
                ? releaseRate
                : attackRate * math.lerp(1.0f, highSpeedScale, speedT);

            float target = targetDigital * speedAttenuation;
            return MoveTowards(current, target, rate * clampedDt);
        }

        public static float StepDigitalAxis01(
            float current,
            float targetDigital01,
            float attackRate,
            float releaseRate,
            float dt)
        {
            float clampedDt = math.min(dt, 0.05f);
            float rate = targetDigital01 > current ? attackRate : releaseRate;
            return math.saturate(MoveTowards(current, math.saturate(targetDigital01), rate * clampedDt));
        }

        public static float ShapeTrigger01(float raw01, float deadzone, float exponent)
        {
            float dz = math.clamp(deadzone, 0.0f, 0.50f);
            if (raw01 <= dz)
            {
                return 0.0f;
            }

            float remapped = (raw01 - dz) / (1.0f - dz);
            return math.saturate(math.pow(remapped, math.max(exponent, 1.0f)));
        }

        private static float MoveTowards(float current, float target, float maxDelta)
        {
            float diff = target - current;
            if (math.abs(diff) <= maxDelta)
            {
                return target;
            }
            return current + math.sign(diff) * maxDelta;
        }
    }
}
