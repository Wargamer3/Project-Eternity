namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The values the ship's engine sounds follow, as the original's simulation computes them at the end of each tick, after the forces and before
    /// they are applied. All go from 0 to 1 except Strafe, from -1 to 1.
    /// Hover grows as the ship nears the ground and is full without a ground plane, tumbling, EMPed or stalled. DirectThrust is the angle between
    /// the ship's tail and the camera, 0 with the camera right behind it. Thrust is the thrust force against the full thrust at rest, and 0 while
    /// a brake boost charge is held, whose share of the maximum charge is BrakeBoost. Speed is the speed against twice the top speed, and Strafe
    /// the roll the rules use scaled by the speed against the top speed.
    /// </summary>
    public class ShipSoundLevels
    {
        public float Hover = 0f;
        public float DirectThrust = 0f;
        public float Thrust = 0f;
        public float BrakeBoost = 0f;
        public float Speed = 0f;
        public float Strafe = 0f;
    }
}
