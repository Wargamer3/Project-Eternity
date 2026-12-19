using System;
using System.Numerics;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A vampire bot's hunt, from the native hunter and vampire bots. While it is a vampire, the bot keeps a prey it still sees,
    /// or takes the valid ship nearest along the lap that it sees, then one that is on the track. It aims for where the prey will be
    /// after the track time, and the bot's predictions are scored by how close they end to that point instead of by the track.
    /// The track time is the time at which the base predictions of the vampire and its prey first meet, or the default time.
    /// When it sees no prey, the nearest one on the track may be behind it along the lap; the bot then stops and turns back toward it.
    /// Positions are in simulation units.
    /// </summary>
    public class BotHunter
    {
        private readonly Vehicule Ship;
        private readonly RaceProgress OwnProgress;
        private readonly AIConstants AI;
        private readonly float HalfBoundingBoxWidth;
        private readonly float LapDistance;
        private readonly float SecondsPerPredictionStep;
        /// <summary>
        /// Prediction steps per second, from the step count over the lookahead time as natively: the inverse of the step's seconds,
        /// rounded to a float, would truncate a full second to the step before the last (0x82D54B4C in default.xex).
        /// </summary>
        private readonly float PredictionStepsPerSecond;
        private BotTargetInfo PreyInfo = null;
        private float TrackTime;
        public bool HasPrey { get; private set; }
        /// <summary>
        /// Where the prey will be after the track time.
        /// </summary>
        public Vector3 TargetDestination { get; private set; }
        /// <summary>
        /// Set when the bot sees no prey and the nearest one on the track is behind it along the lap.
        /// </summary>
        public bool IsPreyBehind { get; private set; }
        /// <summary>
        /// Where that prey was when it was found behind.
        /// </summary>
        public Vector3 RearPreyLocation { get; private set; }

        /// <summary>
        /// The race progress of the ship hunted, while the bot has a prey.
        /// </summary>
        public RaceProgress PreyProgress
        {
            get
            {
                return PreyInfo.TargetProgress;
            }
        }

        public BotHunter(Vehicule Ship, RaceProgress OwnProgress, AIConstants AI, float HalfBoundingBoxWidth, float LapDistance)
        {
            this.Ship = Ship;
            this.OwnProgress = OwnProgress;
            this.AI = AI;
            this.HalfBoundingBoxWidth = HalfBoundingBoxWidth;
            this.LapDistance = LapDistance;

            SecondsPerPredictionStep = AI.PredictionLookaheadTime / AI.PredictionSteps;
            PredictionStepsPerSecond = AI.PredictionSteps / AI.PredictionLookaheadTime;
            TrackTime = AI.HunterDefaultTrackTime;
            HasPrey = false;
            IsPreyBehind = false;
        }

        public void Update(List<BotTargetInfo> ListTargetInfo, BotLineOfSight LineOfSight)
        {
            IsPreyBehind = false;
            if (!Ship.IsVampire)
            {
                PreyInfo = null;
                HasPrey = false;
                return;
            }

            if (!HasPrey || !IsValidPrey(PreyInfo.TargetProgress.Ship) || !LineOfSight.IsTargetVisible(PreyInfo))
            {
                TrackTime = AI.HunterDefaultTrackTime;
                BotTargetInfo NearestPreyOnTrack = GetNearestPrey(ListTargetInfo, true);
                PreyInfo = GetVisiblePrey(GetNearestPrey(ListTargetInfo, false), NearestPreyOnTrack, LineOfSight);
                if (PreyInfo == null && NearestPreyOnTrack != null)
                {
                    UpdateRearPrey(NearestPreyOnTrack.TargetProgress);
                }
            }

            HasPrey = PreyInfo != null;
            if (!HasPrey)
            {
                return;
            }

            TargetDestination = PreyInfo.TargetProgress.Ship.BasePrediction.GetLocation((int)(TrackTime * PredictionStepsPerSecond));

            float InterceptTime;
            TrackTime = AI.HunterDefaultTrackTime;
            if (GetInterceptTime(PreyInfo.TargetProgress.Ship, out InterceptTime))
            {
                TrackTime = InterceptTime;
            }
        }

        /// <summary>
        /// Whether the prey moves away from the bot along the direction. Needs a prey.
        /// </summary>
        public bool IsPreyMovingAway(Vector3 Direction)
        {
            Vector3 RelativeVelocity = PreyInfo.TargetProgress.Ship.Simulation.PhysicsState.LinearVelocity - Ship.Simulation.PhysicsState.LinearVelocity;

            return Vector3.Dot(Direction, RelativeVelocity) > 0f;
        }

        /// <summary>
        /// Twice the best score when the prediction ends on the target destination, else the inverse of its squared distance to it.
        /// </summary>
        public float GetChaseScore(Vector3 PredictedLocation)
        {
            float DistanceSquared = PlanarGeometry.GetDistanceSquared(PredictedLocation, TargetDestination);
            if (DistanceSquared < 1e-8f)
            {
                return 2f;
            }

            return 1f / DistanceSquared;
        }

        /// <summary>
        /// The prey must not be a vampire nor already turning into one.
        /// </summary>
        private static bool IsValidPrey(Vehicule PreyShip)
        {
            return !PreyShip.IsVampire && !PreyShip.Drain.IsHooked;
        }

        /// <summary>
        /// The valid prey nearest along the track, among those on the track if asked. Distances are taken within the lap, whatever the laps completed.
        /// </summary>
        private BotTargetInfo GetNearestPrey(List<BotTargetInfo> ListTargetInfo, bool IsOnTrackOnly)
        {
            BotTargetInfo NearestPrey = null;
            float NearestDistance = float.MaxValue;

            foreach (BotTargetInfo ActiveTargetInfo in ListTargetInfo)
            {
                RaceProgress TargetProgress = ActiveTargetInfo.TargetProgress;
                if (!IsValidPrey(TargetProgress.Ship))
                {
                    continue;
                }

                if (IsOnTrackOnly && !TargetProgress.ProgressSegment.IsInside(TargetProgress.Ship.Simulation.PhysicsState.Position, 0f))
                {
                    continue;
                }

                float TrackDistance = MathF.Abs(OwnProgress.LapDistanceLeft - TargetProgress.LapDistanceLeft);
                if (TrackDistance < NearestDistance)
                {
                    NearestDistance = TrackDistance;
                    NearestPrey = ActiveTargetInfo;
                }
            }

            return NearestPrey;
        }

        /// <summary>
        /// The nearest prey if the bot sees it, else the nearest one on the track if the bot sees that one.
        /// </summary>
        private static BotTargetInfo GetVisiblePrey(BotTargetInfo NearestPrey, BotTargetInfo NearestPreyOnTrack, BotLineOfSight LineOfSight)
        {
            if (NearestPrey == null)
            {
                return null;
            }

            if (LineOfSight.IsTargetVisible(NearestPrey))
            {
                return NearestPrey;
            }

            if (NearestPreyOnTrack != null && NearestPreyOnTrack != NearestPrey && LineOfSight.IsTargetVisible(NearestPreyOnTrack))
            {
                return NearestPreyOnTrack;
            }

            return null;
        }

        /// <summary>
        /// The prey is behind when it has covered less of the lap than the bot, by less than half a lap,
        /// or more of it by over half a lap, which puts it behind across the finish line.
        /// </summary>
        private void UpdateRearPrey(RaceProgress PreyProgress)
        {
            float HalfLapDistance = LapDistance * 0.5f;
            float PreyLead = OwnProgress.LapDistanceLeft - PreyProgress.LapDistanceLeft;

            IsPreyBehind = (PreyLead < 0f && PreyLead > -HalfLapDistance) || PreyLead > HalfLapDistance;
            if (IsPreyBehind)
            {
                RearPreyLocation = PreyProgress.Ship.Simulation.PhysicsState.Position;
            }
        }

        /// <summary>
        /// The start of the first prediction step in which the vampire's base prediction passes within half its bounding box width and the margin of its prey's.
        /// A prey too far away is not checked.
        /// </summary>
        private bool GetInterceptTime(Vehicule PreyShip, out float InterceptTime)
        {
            float InterceptDistance = HalfBoundingBoxWidth + AI.HunterInterceptMargin;
            float PreyDistanceSquared = Vector3.DistanceSquared(Ship.Simulation.PhysicsState.Position, PreyShip.Simulation.PhysicsState.Position);
            if (PreyDistanceSquared > AI.HunterInterceptMaxDistance * AI.HunterInterceptMaxDistance)
            {
                InterceptTime = 0f;
                return false;
            }

            ShipBasePrediction OwnPrediction = Ship.BasePrediction;
            ShipBasePrediction PreyPrediction = PreyShip.BasePrediction;
            for (int S = 0; S < AI.PredictionSteps; ++S)
            {
                float DistanceSquared = PlanarGeometry.GetSegmentDistanceSquared(OwnPrediction.GetLocation(S), OwnPrediction.GetLocation(S + 1),
                    PreyPrediction.GetLocation(S), PreyPrediction.GetLocation(S + 1));

                if (DistanceSquared < InterceptDistance * InterceptDistance)
                {
                    InterceptTime = S * SecondsPerPredictionStep;
                    return true;
                }
            }

            InterceptTime = 0f;
            return false;
        }
    }
}
