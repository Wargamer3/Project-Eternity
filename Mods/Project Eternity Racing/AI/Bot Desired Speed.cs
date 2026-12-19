using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Speed the thrust controller aims for. Full straightaway speed while the ship will still be on its segment or the next one
    /// after VelocityLookAheadTime. Otherwise it grows with the distance from the destination to the current segment's end,
    /// scaled by how straight the path is over the distance covered in VelocityLookAheadTime.
    /// </summary>
    public class BotDesiredSpeed
    {
        private readonly BotPath Path;
        private readonly AIShipConstants AIShip;
        private readonly BotConstants Bot;
        /// <summary>
        /// Native value set by script and not found. This uses the ship's speed range at full skill.
        /// </summary>
        private readonly float SkillBasedSpeedModifier;

        public BotDesiredSpeed(BotPath Path, AIShipConstants AIShip, BotConstants Bot)
        {
            this.Path = Path;
            this.AIShip = AIShip;
            this.Bot = Bot;

            SkillBasedSpeedModifier = AIShip.SpeedDesiredRange;
        }

        /// <summary>
        /// The native check uses the velocity alone as the future location; this one adds the ship's location.
        /// </summary>
        public float GetDesiredSpeed(Vector3 Location, Vector3 Velocity, float Speed, Vector3 Nose, Vector3 Destination, bool IsOnTrack)
        {
            if (IsOnTrack)
            {
                Vector3 FutureLocation = Location + Velocity * Bot.VelocityLookAheadTime;
                TrackSegment NextSegment = Path.ListPathSegment[Path.CurrentSegmentIndex + 1];

                if (NextSegment.IsInside(FutureLocation, 0f) || Path.CurrentSegment.IsInside(FutureLocation, 0f))
                {
                    return Bot.SpeedStraightAway;
                }
            }

            float PathCosine = GetPathCosine(Nose, Speed * Bot.VelocityLookAheadTime);
            float DistanceToSegmentEnd = GetHorizontalDistance(Destination, Path.CurrentSegment.EndLocation);
            float DistanceFactor = MathF.Max(0f, MathF.Log10((DistanceToSegmentEnd + 1f) * 0.01f));

            return AIShip.SpeedDesiredMinimum + PathCosine * SkillBasedSpeedModifier * 0.75f * DistanceFactor;
        }

        /// <summary>
        /// Cosine of the path's turn over the given distance from the nose, at least 0.
        /// Turns toward the same side keep the sharpest; a turn toward the other side adds its angle.
        /// </summary>
        public float GetPathCosine(Vector3 Nose, float LookAheadDistance)
        {
            int SegmentIndex = Path.CurrentSegmentIndex + 1;
            float CoveredDistance = GetHorizontalDistance(Nose, Path.CurrentSegment.EndLocation);
            bool IsLeftTurn;
            float PathCosine = GetTurnCosine(Path.CurrentSegment, Path.ListPathSegment[SegmentIndex], out IsLeftTurn);

            while (CoveredDistance < LookAheadDistance && PathCosine > 0f && SegmentIndex + 1 < Path.ListPathSegment.Count)
            {
                TrackSegment TurnStartSegment = Path.ListPathSegment[SegmentIndex];
                ++SegmentIndex;

                CoveredDistance += new Vector2(TurnStartSegment.Span.X, TurnStartSegment.Span.Y).Length();

                bool IsNextLeftTurn;
                float NextCosine = GetTurnCosine(TurnStartSegment, Path.ListPathSegment[SegmentIndex], out IsNextLeftTurn);

                if (IsNextLeftTurn == IsLeftTurn)
                {
                    PathCosine = MathF.Min(PathCosine, NextCosine);
                }
                else
                {
                    IsLeftTurn = IsNextLeftTurn;
                    PathCosine = MathF.Cos(MathF.Acos(PathCosine) + MathF.Acos(NextCosine));
                }
            }

            return MathF.Max(PathCosine, 0f);
        }

        private static float GetTurnCosine(TrackSegment FromSegment, TrackSegment ToSegment, out bool IsLeftTurn)
        {
            IsLeftTurn = Vector3.Dot(FromSegment.Perpendicular, ToSegment.Direction) > 0f;

            return Math.Clamp(Vector3.Dot(FromSegment.Direction, ToSegment.Direction), -1f, 1f);
        }

        private static float GetHorizontalDistance(Vector3 From, Vector3 To)
        {
            return new Vector2(To.X - From.X, To.Y - From.Y).Length();
        }
    }
}
