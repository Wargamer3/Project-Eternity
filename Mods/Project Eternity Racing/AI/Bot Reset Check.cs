using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Tells when a bot needs a reset: when it is stuck, off course or made no progress, and it can be reset. A vampire chasing its prey is not reset for that.
    /// A bot is stuck when it has touched something less than StuckTime seconds ago and not moved for StuckTime seconds, without tumbling.
    /// While stuck, it rolls fully: toward its upper wing when upside down, otherwise toward the side its destination is on.
    /// It stops being stuck after moving for UnstuckTime seconds; still stuck after StuckTooLong seconds, it asks for a reset even if it cannot be reset,
    /// which only clears its stuck state then. A bot is off course when it is far above or below its segment's line, far from its segment and from
    /// the junction to the next one, or moderately far and flying away from the segment.
    /// The progress check waits while the bot tumbles, a cable spear is hooked into it or it chases prey.
    /// The native check counts a bot as moving when it covers the stuck distance in one tick; here that is a speed, at the assumed native tick rate.
    /// A bot missing its next checkpoint is reset when it can be. A bot that needs a reset over a jump counts its failures on that jump;
    /// after GiveUpOnJumps of them it takes another way instead when the segment before the jump leads elsewhere.
    /// </summary>
    public class BotResetCheck
    {
        private readonly Vehicule Ship;
        private readonly RaceProgress OwnProgress;
        private readonly RaceResets Resets;
        private readonly BotHunter Hunter;
        private readonly BotPath Path;
        private readonly AIConstants AI;
        public bool IsStuck { get; private set; }
        /// <summary>
        /// The roll the bot holds while stuck, -1 or 1.
        /// </summary>
        public float StuckRoll { get; private set; }
        private Vector3 LastLocation;
        private bool IsOffCourse;
        private float StuckTimer;
        private float UnstuckTimer;
        private bool HasMadeProgress;
        private float ProgressTimer;
        private float LastRaceDistanceLeft;
        /// <summary>
        /// The jump the bot last needed a reset on and how many times in a row.
        /// </summary>
        private TrackSegment FailedJumpSegment;
        private int FailedJumpCount;

        public BotResetCheck(Vehicule Ship, RaceProgress OwnProgress, RaceResets Resets, BotHunter Hunter, BotPath Path, AIConstants AI)
        {
            this.Ship = Ship;
            this.OwnProgress = OwnProgress;
            this.Resets = Resets;
            this.Hunter = Hunter;
            this.Path = Path;
            this.AI = AI;

            FailedJumpSegment = null;
            FailedJumpCount = 0;
            Restart();
        }

        /// <summary>
        /// Clears the stuck state and starts the progress check over, as after a reset.
        /// </summary>
        public void Restart()
        {
            LastLocation = Ship.Simulation.PhysicsState.Position;
            IsStuck = false;
            StuckRoll = 0f;
            IsOffCourse = false;
            StuckTimer = 0f;
            UnstuckTimer = 0f;
            HasMadeProgress = true;
            ProgressTimer = 0f;
            LastRaceDistanceLeft = OwnProgress.RaceDistanceLeft;
        }

        public void Update(float DeltaTime, Vector3 Nose, Vector3 DestinationLocation)
        {
            IsOffCourse = IsOffCourseAI();
            UpdateStuck(DeltaTime, Nose, DestinationLocation);
            UpdateProgress(DeltaTime);
        }

        public bool ShouldResetAI()
        {
            if (OwnProgress.IsMissingCheckpoint && Resets.CanReset(Ship))
            {
                return true;
            }

            if (IsStuck && StuckTimer > AI.StuckTooLong)
            {
                return ShouldResetOverJumpAI();
            }

            if (!IsStuck && !IsOffCourse && HasMadeProgress)
            {
                return false;
            }

            if (Ship.IsVampire && Hunter.HasPrey)
            {
                return false;
            }

            return Resets.CanReset(Ship) && ShouldResetOverJumpAI();
        }

        /// <summary>
        /// Off a jump, the reset goes ahead. On one, it counts as a failure on that jump, until the bot gives the jump up and switches its path.
        /// </summary>
        private bool ShouldResetOverJumpAI()
        {
            TrackSegment CurrentSegment = Path.CurrentSegment;
            if (!CurrentSegment.IsJump)
            {
                return true;
            }

            if (FailedJumpCount < AI.GiveUpOnJumps)
            {
                if (FailedJumpSegment == CurrentSegment)
                {
                    ++FailedJumpCount;
                }
                else
                {
                    FailedJumpSegment = CurrentSegment;
                    FailedJumpCount = 1;
                }

                return true;
            }

            if (Path.SwitchFromJump())
            {
                FailedJumpCount = 0;
                return false;
            }

            return true;
        }

        private bool IsOffCourseAI()
        {
            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;
            Vector3 Location = PhysicsState.Position;
            TrackSegment CurrentSegment = Path.CurrentSegment;
            Vector3 ToSegmentLine = CurrentSegment.GetLocation(Math.Clamp(CurrentSegment.GetProgress(Location), 0f, 1f)) - Location;

            if (ToSegmentLine.Z > AI.OutOfTrackZThreshold || ToSegmentLine.Z < -2f * AI.OutOfTrackZThreshold)
            {
                return true;
            }

            if (CurrentSegment.IsInside(Location, AI.CloseToTrackThreshold))
            {
                return false;
            }

            int NextSegmentIndex = Path.CurrentSegmentIndex + 1;
            if (NextSegmentIndex < Path.ListPathSegment.Count && CurrentSegment.DicJunctionByNextSegment[Path.ListPathSegment[NextSegmentIndex]].IsBetweenSegments(Location))
            {
                return false;
            }

            if (!CurrentSegment.IsInside(Location, AI.OutOfTrackThreshold))
            {
                return true;
            }

            Vector3 FlatVelocityDirection = ShipSimulation.GetSafeNormal(new Vector3(PhysicsState.LinearVelocity.X, PhysicsState.LinearVelocity.Y, 0f));
            Vector3 FlatDirectionToSegment = ShipSimulation.GetSafeNormal(new Vector3(ToSegmentLine.X, ToSegmentLine.Y, 0f));

            return Vector3.Dot(FlatVelocityDirection, FlatDirectionToSegment) <= AI.GoingAwayFromTrack;
        }

        private void UpdateStuck(float DeltaTime, Vector3 Nose, Vector3 DestinationLocation)
        {
            ShipSimulation Simulation = Ship.Simulation;
            Vector3 Location = Simulation.PhysicsState.Position;
            float MovingDistance = MathF.Sqrt(AI.StuckSQDistance) * AI.StuckTicksPerSecond * DeltaTime;
            bool HasMoved = Vector3.DistanceSquared(Location, LastLocation) > MovingDistance * MovingDistance;

            LastLocation = Location;
            StuckTimer += DeltaTime;
            UnstuckTimer += DeltaTime;

            if (!IsStuck)
            {
                if (Simulation.IsTumbling() || Simulation.TimeSinceContact > AI.StuckTime || HasMoved)
                {
                    StuckTimer = 0f;
                    return;
                }

                if (StuckTimer < AI.StuckTime)
                {
                    return;
                }

                IsStuck = true;
                StuckTimer = 0f;
                UnstuckTimer = 0f;
                StuckRoll = GetStuckRoll(Nose, DestinationLocation);
            }

            if (!HasMoved)
            {
                UnstuckTimer = 0f;
            }
            else if (UnstuckTimer > AI.UnstuckTime)
            {
                IsStuck = false;
                StuckTimer = 0f;
                StuckRoll = 0f;
            }
        }

        private float GetStuckRoll(Vector3 Nose, Vector3 DestinationLocation)
        {
            ShipPhysicsState PhysicsState = Ship.Simulation.PhysicsState;
            float WingSide = PhysicsState.LocalY.Z;

            if (PhysicsState.LocalZ.Z >= 0f)
            {
                Vector3 ToDestination = DestinationLocation - Nose;
                WingSide = Vector3.Dot(PhysicsState.LocalY, ShipSimulation.GetSafeNormal(new Vector3(ToDestination.X, ToDestination.Y, 0f)));
            }

            if (WingSide > 0f)
            {
                return 1f;
            }

            return -1f;
        }

        private void UpdateProgress(float DeltaTime)
        {
            if (Ship.Simulation.IsTumbling() || Resets.IsHookedByCable(Ship) || Hunter.HasPrey)
            {
                ProgressTimer = 0f;
                LastRaceDistanceLeft = OwnProgress.RaceDistanceLeft;
                HasMadeProgress = true;
                return;
            }

            ProgressTimer += DeltaTime;
            if (ProgressTimer >= AI.CheckProgressTimer)
            {
                HasMadeProgress = LastRaceDistanceLeft - OwnProgress.RaceDistanceLeft > AI.MakingProgressDistance;
                LastRaceDistanceLeft = OwnProgress.RaceDistanceLeft;
                ProgressTimer = 0f;
            }
        }
    }
}
