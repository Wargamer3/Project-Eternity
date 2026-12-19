namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Bot tuning shared by every ship type, in simulation units.
    /// </summary>
    public class AIConstants
    {
        /// <summary>
        /// Least distance the destination moves ahead each frame.
        /// </summary>
        public readonly float LookaheadDistance = 1000f;
        /// <summary>
        /// A segment counts for the ship only within this height of its center line.
        /// </summary>
        public readonly float OutOfTrackZThreshold = 5000f;
        /// <summary>
        /// A bot further than OutOfTrackThreshold from its segment is off course. Between CloseToTrackThreshold and OutOfTrackThreshold,
        /// it is off course when the cosine between its flat velocity and the flat direction back to the segment is GoingAwayFromTrack or less.
        /// </summary>
        public readonly float OutOfTrackThreshold = 7500f;
        public readonly float CloseToTrackThreshold = 2000f;
        public readonly float GoingAwayFromTrack = -0.707f;
        /// <summary>
        /// Steps of each predicted trajectory.
        /// </summary>
        public readonly int PredictionSteps = 15;
        /// <summary>
        /// Step whose facing is scored, unless the trajectory leaves the track first.
        /// </summary>
        public readonly int TurnEvaluationPredictionStep = 7;
        /// <summary>
        /// Seconds covered by a predicted trajectory.
        /// </summary>
        public readonly float PredictionLookaheadTime = 1f;
        public readonly float VelocityAlongTrackCoefficient = 1f;
        public readonly float VelocityAcrossTrackCoefficient = 2f;
        public readonly float DistanceAlongTrackCoefficient = 1f;
        public readonly float DistanceAcrossTrackCoefficient = 2f;
        public readonly float FacingCoefficient = 2f;
        public readonly float OnTrackCoefficient = 100f;
        /// <summary>
        /// Score multiplier when the trajectory ends near the edge, down to AtEdgeCoefficient at the edge.
        /// </summary>
        public readonly float NearEdgeCoefficient = 0.8f;
        public readonly float AtEdgeCoefficient = 0.6f;
        /// <summary>
        /// Ending on the inside of a turn turns the distance from the center line into a bonus of this weight.
        /// </summary>
        public readonly float InsideTrackBonusCoefficient = 0.2f;
        public readonly float InsideTurnVelocityToInsideCoefficient = 0.25f;
        public readonly float InsideTurnVelocityToOutsideCoefficient = 0.5f;
        public readonly float OutsideTurnVelocityToInsideCoefficient = 0.5f;
        /// <summary>
        /// Least cosine between a segment's side and the next segment's direction for the pair to count as a turn.
        /// </summary>
        public readonly float StraightAwayCosineDefinition = 0.17f;
        /// <summary>
        /// Distance past a segment's sides and ends at which a predicted location still counts as on it.
        /// </summary>
        public readonly float PredictionTrackMargin = 100f;
        /// <summary>
        /// Step between the tested turn and thrust amounts.
        /// </summary>
        public readonly float PredictionInputStep = 0.25f;
        /// <summary>
        /// Score a lower thrust must gain to replace a higher one.
        /// </summary>
        public readonly float LowerThrustScoreMargin = 0.1f;
        /// <summary>
        /// Below this squared speed in km/h, the bot wants to brake boost.
        /// </summary>
        public readonly float LowVelocitySquared = 10000f;
        /// <summary>
        /// Seconds of full thrust predicted before starting a brake boost charge.
        /// </summary>
        public readonly float BrakeBoostMinTime = 0.1f;
        /// <summary>
        /// Beginner bots take this many Standard lap times per lap.
        /// </summary>
        public readonly float TutorialSlowdown = 1.2f;
        /// <summary>
        /// Thrust multiplier of a bot once it has finished the race. Its drag multiplier goes back to 1.
        /// </summary>
        public readonly float PostRaceThrustMultiplier = 0.75f;
        /// <summary>
        /// A bot's delay before using a weapon mode again is multiplied by its game's multiplier.
        /// </summary>
        public readonly float RaceGameDelayMultiplier = 1f;
        public readonly float VampireGameDelayMultiplier = 1f;
        public readonly float KnockoutGameDelayMultiplier = 1.2f;
        public readonly float MagnetGameDelayMultiplier = 0.7f;
        public readonly float VelocityGameDelayMultiplier = 0.5f;
        /// <summary>
        /// Turns a weapon hit's force, in simulation units, into seconds of a bot's hit delay, before the difficulty's collision delay factor.
        /// The delay is multiplied by VelocityHitDelayMultiplier in a velocity race.
        /// </summary>
        public readonly float AIForceToTimeScale = 0.00002f;
        public readonly float VelocityHitDelayMultiplier = 0.5f;
        /// <summary>
        /// The bots desired at the first NumAIWithNormalDurability places keep their damage scale. Each place further back adds ImpactForceIncreasePerRank to it.
        /// </summary>
        public readonly int NumAIWithNormalDurability = 3;
        public readonly float ImpactForceIncreasePerRank = 0.1f;
        /// <summary>
        /// A weapon mode must score above this to be used.
        /// </summary>
        public readonly float MinimumTargetingValue = 0f;
        /// <summary>
        /// Beginner and Standard bots on their last lap do not boost when the human player nearest them in the race should finish
        /// within HumanNearEndOfRaceSeconds and they within that plus BotNearHumanSeconds. Both times double for the time lapse.
        /// </summary>
        public readonly float HumanNearEndOfRaceSeconds = 10f;
        public readonly float BotNearHumanSeconds = 5f;
        /// <summary>
        /// Bots drop their mines on a segment narrower than this.
        /// </summary>
        public readonly float NarrowSegmentWidth = 1200f;
        /// <summary>
        /// Seconds without brake boosting after a vampire bot fully retracts its cable.
        /// </summary>
        public readonly float CableDontBoostTime = 2f;
        /// <summary>
        /// Seconds a vampire bot leaves its cable out before fully retracting it.
        /// </summary>
        public readonly float TimeToLeaveVampireCableOut = 3f;
        /// <summary>
        /// Range of the cables and the barrier. Another ship this close to the ship a cable bot last fired at gets its back spear.
        /// </summary>
        public readonly float CableTargetRange = 5000f;
        public readonly float SmokeScreenTargetRange = 10000f;
        public readonly float MineTargetRange = 5000f;
        /// <summary>
        /// Range of the modes that act on the ship itself, such as ramming, and of any mode without a range of its own.
        /// </summary>
        public readonly float ContactTargetRange = 1f;
        /// <summary>
        /// A bot's firing delay is multiplied by the maximum increase minus the range times its combativeness.
        /// </summary>
        public readonly float MaxSkillBasedDelayIncrease = 1.4f;
        public readonly float SkillBasedDelayIncreaseRange = 0.4f;
        /// <summary>
        /// Below Expert, the bots only target ships at this rank or better, except with a vampire cable.
        /// </summary>
        public readonly int LowDifficultyHighestTargetedRank = 3;
        /// <summary>
        /// Seconds before a bot checks again whether it sees a target, when it saw it and when it did not. Vampires use the times of the converted
        /// vampire bots. Natively, the bots of a vampire race all use the vampire times and the first vampire swaps the racing times.
        /// </summary>
        public readonly float LineOfSightSeenUpdateTime = 0.2f;
        public readonly float LineOfSightUnseenUpdateTime = 1f;
        public readonly float VampireLineOfSightSeenUpdateTime = 0.4f;
        public readonly float VampireLineOfSightUnseenUpdateTime = 0.5f;
        /// <summary>
        /// Seconds ahead at which a hunting vampire aims for its prey until it finds where their paths meet.
        /// </summary>
        public readonly float HunterDefaultTrackTime = 1f;
        /// <summary>
        /// Added to half the vampire's bounding box width to tell whether its predicted path meets its prey's.
        /// </summary>
        public readonly float HunterInterceptMargin = 500f;
        /// <summary>
        /// A vampire bot aims for its standard lap speed, or for the desired speed of the bot it hunts when that is faster, times this.
        /// </summary>
        public readonly float VampireSimulationSpeedMultiplier = 1.2f;
        /// <summary>
        /// Drag multiplier of the race's vampire from the start, which keeps it as it does its thrust.
        /// </summary>
        public readonly float VampireBotDragMultiplier = 0.9f;
        /// <summary>
        /// A vampire only looks for where its path meets its prey's when the prey is within this distance.
        /// </summary>
        public readonly float HunterInterceptMaxDistance = 10000f;
        /// <summary>
        /// The bot sizes itself from its ship's collision cylinder, not from its hull: its bounding box is the cylinder's, scaled.
        /// </summary>
        public readonly float VehicleBoundingBoxScale = 1.1f;
        /// <summary>
        /// A bot that touched something less than StuckTime seconds ago and has not moved for StuckTime seconds is stuck.
        /// It stops being stuck after moving for UnstuckTime seconds, and asks for a reset after StuckTooLong seconds stuck.
        /// </summary>
        public readonly float StuckTime = 2f;
        public readonly float UnstuckTime = 0.5f;
        public readonly float StuckTooLong = 1f;
        /// <summary>
        /// A bot clears its turn and thrust controllers when it touches something, and again once it has touched nothing for RecoveryTime seconds.
        /// </summary>
        public readonly float RecoveryTime = 1f;
        /// <summary>
        /// Squared distance a bot must cover in one native tick to count as moving.
        /// </summary>
        public readonly float StuckSQDistance = 2500f;
        /// <summary>
        /// Native ticks per second the stuck distance is covered in. The console game ticks once per frame, smoothed between 22 and 62 frames per second
        /// by FatalInertiaEngine.ini; 30 per second is assumed.
        /// </summary>
        public readonly float StuckTicksPerSecond = 30f;
        /// <summary>
        /// Every CheckProgressTimer seconds, a bot whose race distance left dropped by MakingProgressDistance or less made no progress.
        /// </summary>
        public readonly float CheckProgressTimer = 4f;
        public readonly float MakingProgressDistance = 1000f;
        /// <summary>
        /// Resets a bot takes on the same jump before it gives the jump up for another way, when there is one.
        /// </summary>
        public readonly int GiveUpOnJumps = 4;

        public float GetGameDelayMultiplier(RacingMap.RaceModes RaceMode)
        {
            switch (RaceMode)
            {
                case RacingMap.RaceModes.Vampire:
                    return VampireGameDelayMultiplier;

                case RacingMap.RaceModes.Knockout:
                    return KnockoutGameDelayMultiplier;

                case RacingMap.RaceModes.Magnet:
                    return MagnetGameDelayMultiplier;

                case RacingMap.RaceModes.Velocity:
                    return VelocityGameDelayMultiplier;

                default:
                    return RaceGameDelayMultiplier;
            }
        }
    }
}
