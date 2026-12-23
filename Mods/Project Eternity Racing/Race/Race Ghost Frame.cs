using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One frame of a ghost, the original's GhostFrame: the race time it was taken at, and where the ship was and how it was turned, in world units,
    /// and whether the ship was out of sight, exploded.
    /// </summary>
    public class RaceGhostFrame
    {
        public readonly float Time;
        public readonly Vector3 Position;
        public readonly Quaternion Orientation;
        public readonly bool IsHidden;
        /// <summary>
        /// What a replay shows of the ship besides its pose, null in a ghost, which only flies the pose.
        /// </summary>
        public readonly RaceShipState State;

        public RaceGhostFrame(float Time, Vector3 Position, Quaternion Orientation, bool IsHidden, RaceShipState State)
        {
            this.Time = Time;
            this.Position = Position;
            this.Orientation = Orientation;
            this.IsHidden = IsHidden;
            this.State = State;
        }
    }
}
