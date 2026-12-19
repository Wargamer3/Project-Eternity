using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A checkpoint gate in simulation units, from the native FICheckpoint: a rectangle across Across and Up, of half sizes HalfWidth and HalfHeight.
    /// A ship passes it when its move over the frame meets the gate's plane
    /// within half the gate's width of its center; the height and the side it comes from do not matter. As in the original, the meeting point
    /// may also lie up to one frame's move ahead of the ship.
    /// The distances place the gate on the racing line: from the gate to the finish line, as the ships' own distance to the line,
    /// and from the gate to the first checkpoint, where the lap ends.
    /// </summary>
    public class TrackCheckpoint
    {
        /// <summary>
        /// A ship within this distance of the gate's center, in simulation units, is checked for missing it even on the track.
        /// </summary>
        private const float MissedCheckDistance = 10000f;

        public readonly int CheckpointNumber;
        public readonly Vector3 Center;
        /// <summary>
        /// The way the ships cross the gate, normalized.
        /// </summary>
        public readonly Vector3 Direction;
        public readonly Vector3 Across;
        public readonly Vector3 Up;
        public readonly float HalfWidth;
        public readonly float HalfHeight;
        public readonly float DistanceToFinish;
        public readonly float DistanceToLapEnd;

        /// <summary>
        /// Whether the first checkpoint, which completes a lap.
        /// </summary>
        public bool IsLapCompletion
        {
            get
            {
                return CheckpointNumber == 0;
            }
        }

        public TrackCheckpoint(int CheckpointNumber, Vector3 Center, Vector3 Direction, Vector3 Across, Vector3 Up, float HalfWidth, float HalfHeight, float DistanceToFinish,
            float DistanceToLapEnd)
        {
            this.CheckpointNumber = CheckpointNumber;
            this.Center = Center;
            this.Direction = Direction;
            this.Across = Across;
            this.Up = Up;
            this.HalfWidth = HalfWidth;
            this.HalfHeight = HalfHeight;
            this.DistanceToFinish = DistanceToFinish;
            this.DistanceToLapEnd = DistanceToLapEnd;
        }

        /// <summary>
        /// Whether the move passes the gate. ShareBeforeGate is the share of the frame spent before the gate, above 1 when the gate is still ahead.
        /// </summary>
        public bool IsCrossedBy(Vector3 PreviousLocation, Vector3 CurrentLocation, out float ShareBeforeGate)
        {
            Vector3 Move = PreviousLocation - CurrentLocation;
            float MoveAlongDirection = Vector3.Dot(Direction, Move);
            ShareBeforeGate = 0f;

            if (MoveAlongDirection == 0f)
            {
                return false;
            }

            float ShareBackToGate = Vector3.Dot(Direction, Center - CurrentLocation) / MoveAlongDirection;
            Vector3 GatePoint = CurrentLocation + Move * ShareBackToGate;
            ShareBeforeGate = 1f - ShareBackToGate;

            return Vector3.DistanceSquared(GatePoint, Center) < HalfWidth * HalfWidth && MathF.Abs(ShareBackToGate) <= 1f;
        }

        public bool IsNear(Vector3 Location)
        {
            return Vector3.DistanceSquared(Location, Center) < MissedCheckDistance * MissedCheckDistance;
        }

        /// <summary>
        /// Whether a ship there flies away from the gate's center on the far side of its plane, as after flying past the gate.
        /// The original's gate direction faces the coming ships; here it is the way they cross, so the side test is reversed.
        /// </summary>
        public bool IsMissedBy(Vector3 Location, Vector3 Velocity)
        {
            Vector3 FromCenter = Location - Center;

            return Vector3.Dot(Velocity, FromCenter) > 1e-8f && Vector3.Dot(Direction, FromCenter) > -1e-8f;
        }
    }
}
