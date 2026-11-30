using MotoVerse.Contracts;
using Unity.Mathematics;

namespace MotoVerse.Physics
{
    /// <summary>
    /// Closed-loop electronic rider aids (<c>ABS</c>, <c>TCS</c>, <c>EBS</c>) implementing <see cref="IAssistModulator"/>.
    /// </summary>
    public sealed class ElectronicAidsModulator : IAssistModulator
    {
        private readonly StabilityAssistConfigSO _config;

        public ElectronicAidsModulator(StabilityAssistConfigSO config)
        {
            _config = config;
        }

        public void Modulate(
            in AssistPreset preset,
            float frontSlipRatio,
            float rearSlipRatio,
            float leanAngleRad,
            float pitchAngleRad,
            float frontNormalForceN,
            float rearNormalForceN,
            ref float driveTorqueNm,
            ref float frontBrakeTorqueNm,
            ref float rearBrakeTorqueNm,
            out bool absActive,
            out bool tcsActive,
            out bool ebsActive)
        {
            absActive = false;
            tcsActive = false;
            ebsActive = false;

            if (_config == null)
            {
                return;
            }

            // 1. ABS & Anti-Stoppie
            if (preset.AbsLevel > 0.01f)
            {
                if (frontBrakeTorqueNm > 0f && frontSlipRatio < _config.absSlipThreshold)
                {
                    float scale = math.lerp(1.0f, 0.25f, preset.AbsLevel);
                    frontBrakeTorqueNm *= scale;
                    absActive = true;
                }

                if (rearBrakeTorqueNm > 0f && rearSlipRatio < _config.absSlipThreshold)
                {
                    float scale = math.lerp(1.0f, 0.25f, preset.AbsLevel);
                    rearBrakeTorqueNm *= scale;
                    absActive = true;
                }

                if (frontBrakeTorqueNm > 0f && rearNormalForceN < _config.antiStoppieRearLoadMinN)
                {
                    float loadRatio = math.saturate(rearNormalForceN / math.max(_config.antiStoppieRearLoadMinN, 1f));
                    frontBrakeTorqueNm *= math.lerp(1.0f, math.max(0.35f, loadRatio), preset.AbsLevel);
                    absActive = true;
                }
            }

            // 2. TCS & Anti-Wheelie
            if (preset.TcsLevel > 0.01f && driveTorqueNm > 0f)
            {
                float leanScale = math.lerp(1.0f, 0.55f, math.saturate(math.abs(leanAngleRad) / 0.87f));
                float tcsThresh = _config.tcsSlipThreshold * leanScale;

                if (rearSlipRatio > tcsThresh)
                {
                    float excess = math.saturate((rearSlipRatio - tcsThresh) / 0.20f);
                    float cut = math.lerp(1.0f, 1.0f - 0.85f * excess, preset.TcsLevel);
                    driveTorqueNm *= cut;
                    tcsActive = true;
                }

                float pitchDeg = math.degrees(pitchAngleRad);
                if (pitchDeg > _config.antiWheelieDeg && frontNormalForceN <= 10.0f)
                {
                    driveTorqueNm *= math.lerp(1.0f, 0.20f, preset.TcsLevel);
                    tcsActive = true;
                }
            }

            // 3. EBS (Engine Brake Control)
            if (preset.EbsLevel > 0.01f && driveTorqueNm < 0f)
            {
                if (rearSlipRatio < _config.ebsSlipThreshold)
                {
                    driveTorqueNm *= math.lerp(1.0f, 0.25f, preset.EbsLevel);
                    ebsActive = true;
                }
            }
        }
    }
}
