namespace MotoVerse.Contracts
{
    /// <summary>
    /// Immutable normalized riding control frame produced by <see cref="IInputService"/>
    /// and consumed by motorcycle physics, camera, and rider systems.
    /// Implements <c>design/gdd/input-assists-gdd.md</c>.
    /// </summary>
    public readonly struct BikeControlFrame
    {
        public readonly float Steer;
        public readonly float Throttle;
        public readonly float FrontBrake;
        public readonly float RearBrake;
        public readonly float Clutch;
        public readonly bool ShiftUp;
        public readonly bool ShiftDown;
        public readonly bool Tuck;
        public readonly bool CameraToggle;
        public readonly bool LookBack;
        public readonly bool RespawnReset;

        public BikeControlFrame(
            float steer,
            float throttle,
            float frontBrake,
            float rearBrake,
            float clutch,
            bool shiftUp,
            bool shiftDown,
            bool tuck,
            bool cameraToggle,
            bool lookBack = false,
            bool respawnReset = false)
        {
            Steer = steer;
            Throttle = throttle;
            FrontBrake = frontBrake;
            RearBrake = rearBrake;
            Clutch = clutch;
            ShiftUp = shiftUp;
            ShiftDown = shiftDown;
            Tuck = tuck;
            CameraToggle = cameraToggle;
            LookBack = lookBack;
            RespawnReset = respawnReset;
        }

        public static BikeControlFrame Zero => default;
    }
}
