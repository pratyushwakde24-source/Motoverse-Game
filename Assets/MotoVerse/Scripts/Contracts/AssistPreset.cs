namespace MotoVerse.Contracts
{
    /// <summary>
    /// Immutable electronic rider-aid preset passed to <see cref="IAssistModulator"/>
    /// and motorcycle physics (<c>design/gdd/input-assists-gdd.md</c>).
    /// </summary>
    public readonly struct AssistPreset
    {
        public readonly float AbsLevel;
        public readonly float TcsLevel;
        public readonly float EbsLevel;
        public readonly float StabilityLevel;
        public readonly bool UnifiedBraking;
        public readonly bool AutoShift;

        public AssistPreset(
            float absLevel,
            float tcsLevel,
            float ebsLevel,
            float stabilityLevel,
            bool unifiedBraking,
            bool autoShift)
        {
            AbsLevel = absLevel;
            TcsLevel = tcsLevel;
            EbsLevel = ebsLevel;
            StabilityLevel = stabilityLevel;
            UnifiedBraking = unifiedBraking;
            AutoShift = autoShift;
        }

        public static AssistPreset Beginner => new AssistPreset(1.0f, 1.0f, 1.0f, 1.0f, true, true);
        public static AssistPreset Standard => new AssistPreset(1.0f, 0.5f, 0.5f, 0.65f, false, false);
        public static AssistPreset Track => new AssistPreset(0.5f, 0.25f, 0.25f, 0.25f, false, false);
        public static AssistPreset ProSim => new AssistPreset(0.0f, 0.0f, 0.0f, 0.0f, false, false);
    }
}
