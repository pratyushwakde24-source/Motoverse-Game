using Unity.Mathematics;

namespace MotoVerse.Contracts
{
    /// <summary>
    /// Read-only motorcycle physics state contract consumed by Camera, Rider IK, Audio, and HUD.
    /// </summary>
    public interface IMotorcyclePhysicsState
    {
        BikeTelemetrySnapshot Current { get; }
        bool IsGrounded { get; }
        float3 WorldPosition { get; }
        quaternion WorldRotation { get; }
    }

    /// <summary>
    /// Input receiver interface implemented by the motorcycle physics controller (<c>ADR-002</c>).
    /// </summary>
    public interface IMotorcycleInputReceiver
    {
        void SetControlFrame(in BikeControlFrame frame);
        void SetAssistPreset(in AssistPreset preset);
    }

    /// <summary>
    /// Input service contract implemented by <c>MotoVerse.Input</c> (<c>input-assists-gdd.md</c>).
    /// </summary>
    public interface IInputService
    {
        BikeControlFrame CurrentFrame { get; }
        AssistPreset ActiveAssistPreset { get; }
        void UpdateSpeedContext(float speedMs);
        void Sample(float deltaTime);
    }

    /// <summary>
    /// Closed-loop electronic aid modulation contract (<c>ABS</c>, <c>TCS</c>, <c>EBS</c>).
    /// </summary>
    public interface IAssistModulator
    {
        void Modulate(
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
            out bool ebsActive);
    }
}
