using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The racing bot's own score for a weapon mode, added to its target scores, from the native racing bot.
    /// Far behind the players with none close, the bot keeps its targeted weapons. It boosts with an air blast or a boost rocket
    /// when the track ahead of its nose is clear and lies along its facing, and a boosted prediction stays on the track.
    /// It slows time unless it should hold back, drops its mines just past a weapon depot or a checkpoint, toward the end of the segment before a jump
    /// or on a narrow segment,
    /// and uses the EMP and the barrier to free itself from magnets.
    /// -1 holds the mode back, 0 leaves it to its targets and 1 asks for it.
    /// </summary>
    public class BotModeScore
    {
        /// <summary>
        /// A player more than this far in the race from the bot is far from it.
        /// </summary>
        private const float FarFromPlayerDistance = 10000f;
        private const float CloseToPlayerDistance = 15000f;
        /// <summary>
        /// With more than this share of the required space clear, the facing must lie along the segment the line leaves.
        /// Otherwise it must lie along that segment or the destination's, whichever is further.
        /// </summary>
        private const float ClearSpaceMargin = 1.25f;
        /// <summary>
        /// Least cosine between the facing and the segment's direction.
        /// </summary>
        private const float AirBlastAlignmentCosine = 0.934f;
        private const float RocketAlignmentCosine = 0.866f;
        /// <summary>
        /// The boosted prediction covers this share of the prediction time, with this share of the bot's turn and roll.
        /// The boost rocket's prediction also halves the thrust.
        /// </summary>
        private const float BoostPredictionTimeShare = 0.75f;
        private const float BoostInputShare = 0.5f;
        /// <summary>
        /// A mine is worth dropping within this distance past a weapon depot or a checkpoint.
        /// </summary>
        private const float MineDropDistance = 3000f;
        /// <summary>
        /// Race share counted for a ship that has barely started, to predict its time left.
        /// </summary>
        private const float LeastRaceShare = 0.0001f;
        private const float StartRaceShare = 0.1f;

        private readonly Vehicule Ship;
        private readonly RaceProgress OwnProgress;
        private readonly RaceStandings Standings;
        private readonly RaceWeapons Weapons;
        private readonly BotPath Path;
        private readonly BotPredictor Predictor;
        private readonly AIConstants AI;
        private readonly BotConstants Bot;
        private readonly BotDifficultyConstants BotDifficulty;
        private readonly PredictionResult BoostResult;
        private Vector3 Nose;
        private float CurrentTurn;
        private float CurrentThrust;
        private float CurrentRoll;
        private bool IsTooHighToBoost;
        private float FacingGroundCosine;

        public BotModeScore(Vehicule Ship, RaceProgress OwnProgress, RaceStandings Standings, RaceWeapons Weapons, BotPath Path, BotPredictor Predictor, AIConstants AI,
            BotConstants Bot, BotDifficultyConstants BotDifficulty)
        {
            this.Ship = Ship;
            this.OwnProgress = OwnProgress;
            this.Standings = Standings;
            this.Weapons = Weapons;
            this.Path = Path;
            this.Predictor = Predictor;
            this.AI = AI;
            this.Bot = Bot;
            this.BotDifficulty = BotDifficulty;

            BoostResult = new PredictionResult();
        }

        /// <summary>
        /// Call each frame with the inputs the bot applies. IsTooHighToBoost is set while the bot is high above the track.
        /// FacingGroundCosine is the cosine between the ground's normal and the facing, below 0 when the nose points into the ground.
        /// </summary>
        public void SetBotState(Vector3 Nose, float Turn, float Thrust, float Roll, bool IsTooHighToBoost, float FacingGroundCosine)
        {
            this.Nose = Nose;
            CurrentTurn = Turn;
            CurrentThrust = Thrust;
            CurrentRoll = Roll;
            this.IsTooHighToBoost = IsTooHighToBoost;
            this.FacingGroundCosine = FacingGroundCosine;
        }

        public float GetBaseScore(BotWeaponModeConstants ModeSettings)
        {
            BotWeaponModeConstants.FiringModes FiringMode = ModeSettings.FiringMode;
            bool IsVampireMode = FiringMode == BotWeaponModeConstants.FiringModes.Vampire || FiringMode == BotWeaponModeConstants.FiringModes.VampireCable;

            if (ModeSettings.TargetingType != BotWeaponModeConstants.TargetingTypes.Untargeted && !IsVampireMode && !IsCloseToPlayers() && IsFarBehindPlayers())
            {
                return -1f;
            }

            switch (FiringMode)
            {
                case BotWeaponModeConstants.FiringModes.AirBlast:
                    return GetAirBlastBoostScore();

                case BotWeaponModeConstants.FiringModes.RocketBoost:
                    return GetRocketBoostScore();

                case BotWeaponModeConstants.FiringModes.TimeLapse:
                    return GetTimeLapseScore();

                case BotWeaponModeConstants.FiringModes.MagnetMine:
                case BotWeaponModeConstants.FiringModes.ClusterMine:
                    return GetMineScore();

                case BotWeaponModeConstants.FiringModes.EMP:
                case BotWeaponModeConstants.FiringModes.Barrier:
                    if (Ship.Simulation.ListAttachedMagnet.Count > 0)
                    {
                        return 1f;
                    }

                    return 0f;
            }

            return 0f;
        }

        private float GetAirBlastBoostScore()
        {
            if (ShouldHoldBoost())
            {
                return -1f;
            }

            if (!HasBoostSpace(Bot.AirBlastRequiredSpace, AirBlastAlignmentCosine))
            {
                return 0f;
            }

            BoostResult.Turn = CurrentTurn * BoostInputShare;
            BoostResult.Roll = CurrentRoll * BoostInputShare;
            BoostResult.Thrust = CurrentThrust;
            Predictor.PredictAirBlastBoost(BoostResult, AI.PredictionLookaheadTime * BoostPredictionTimeShare);

            return GetBoostPredictionScore();
        }

        private float GetRocketBoostScore()
        {
            if (ShouldHoldBoost())
            {
                return -1f;
            }

            if (!HasBoostSpace(Bot.RocketRequiredSpace, RocketAlignmentCosine))
            {
                return 0f;
            }

            BoostResult.Turn = CurrentTurn * BoostInputShare;
            BoostResult.Roll = CurrentRoll * BoostInputShare;
            BoostResult.Thrust = CurrentThrust * BoostInputShare;
            Predictor.PredictRocketBoost(BoostResult, AI.PredictionLookaheadTime * BoostPredictionTimeShare);

            return GetBoostPredictionScore();
        }

        private float GetBoostPredictionScore()
        {
            if (BoostResult.IsOnTrack)
            {
                return 1f;
            }

            return 0f;
        }

        /// <summary>
        /// Outside a velocity race, a bot far ahead of the players does not boost. Nor does one too high above the track,
        /// one whose nose points into the ground, one already boosting, or one that should let a human finish first.
        /// </summary>
        private bool ShouldHoldBoost()
        {
            if (Standings.RaceMode != RacingMap.RaceModes.Velocity && IsFarAheadOfPlayers())
            {
                return true;
            }

            return IsTooHighToBoost || FacingGroundCosine < 0f || IsBoosting() || ShouldLetHumanFinish(1f);
        }

        /// <summary>
        /// Whether more than the required space is clear ahead of the nose and the facing lies along the segment it must follow.
        /// </summary>
        private bool HasBoostSpace(float RequiredSpace, float AlignmentCosine)
        {
            Vector3 Facing = Ship.Simulation.PhysicsState.LocalX;
            int ExitSegmentIndex;
            float ClearDistance = Path.GetClearDistance(Nose, Facing, out ExitSegmentIndex);
            if (ClearDistance <= RequiredSpace)
            {
                return false;
            }

            int AlignedSegmentIndex = ExitSegmentIndex;
            if (ClearDistance <= RequiredSpace * ClearSpaceMargin)
            {
                AlignedSegmentIndex = Math.Max(ExitSegmentIndex, Path.DestinationSegmentIndex);
            }

            return Vector3.Dot(Path.ListPathSegment[AlignedSegmentIndex].Direction, Facing) >= AlignmentCosine;
        }

        /// <summary>
        /// The time lapse is held back as a boost is, except that the nose and the space ahead do not matter, the times to let a human finish double,
        /// and it is also held once every player has finished.
        /// </summary>
        private float GetTimeLapseScore()
        {
            if (Standings.RaceMode != RacingMap.RaceModes.Velocity && IsFarAheadOfPlayers())
            {
                return -1f;
            }

            if (IsTooHighToBoost || IsBoosting() || HaveAllPlayersFinished() || ShouldLetHumanFinish(2f))
            {
                return -1f;
            }

            return 1f;
        }

        /// <summary>
        /// Just past a weapon depot or a checkpoint, nearer is better. Before a jump, the further along its segment, the better.
        /// Elsewhere, a mine is dropped on a narrow segment.
        /// The native bot measures from the path node its reach spec starts at; the track has no such nodes, so the depots and the checkpoint gates stand in.
        /// </summary>
        private float GetMineScore()
        {
            Vector3 Location = Ship.Simulation.PhysicsState.Position;
            TrackSegment CurrentSegment = Path.CurrentSegment;
            float NearestPassedDistanceSquared = float.MaxValue;

            foreach (WeaponDepot ActiveWeaponDepot in Weapons.ListWeaponDepot)
            {
                NearestPassedDistanceSquared = MathF.Min(NearestPassedDistanceSquared, GetPassedDistanceSquared(Location, ActiveWeaponDepot.Location, CurrentSegment));
            }

            foreach (TrackCheckpoint ActiveCheckpoint in Standings.Track.ListCheckpoint)
            {
                NearestPassedDistanceSquared = MathF.Min(NearestPassedDistanceSquared, GetPassedDistanceSquared(Location, ActiveCheckpoint.Center, CurrentSegment));
            }

            float MineDropDistanceSquared = MineDropDistance * MineDropDistance;
            if (NearestPassedDistanceSquared < MineDropDistanceSquared)
            {
                return 1f - NearestPassedDistanceSquared / MineDropDistanceSquared;
            }

            float Progress = Math.Clamp(CurrentSegment.GetProgress(Location), 0f, 1f);
            if (Path.IsJumpNext())
            {
                return Progress;
            }

            if (CurrentSegment.GetHalfWidth(Progress, true) + CurrentSegment.GetHalfWidth(Progress, false) < AI.NarrowSegmentWidth)
            {
                return 1f;
            }

            return 0f;
        }

        /// <summary>
        /// Squared distance to a point the ship has passed along its segment, or float.MaxValue for a point still ahead.
        /// </summary>
        private static float GetPassedDistanceSquared(Vector3 Location, Vector3 PassedLocation, TrackSegment CurrentSegment)
        {
            if (Vector3.Dot(PassedLocation - Location, CurrentSegment.Direction) > 0f)
            {
                return float.MaxValue;
            }

            return Vector3.DistanceSquared(Location, PassedLocation);
        }

        private bool IsBoosting()
        {
            foreach (BoostRocket ActiveBoostRocket in Weapons.Rockets.ListBoostRocket)
            {
                if (ActiveBoostRocket.RocketOwner == Ship)
                {
                    return true;
                }
            }

            foreach (AirBlast ActiveAirBlast in Weapons.AirBlasts.ListAirBlast)
            {
                if (ActiveAirBlast.BlastOwner == Ship)
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsCloseToPlayers()
        {
            Vector3 Location = Ship.Simulation.PhysicsState.Position;

            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                if (Vector3.DistanceSquared(Location, PlayerProgress.Ship.Simulation.PhysicsState.Position) < CloseToPlayerDistance * CloseToPlayerDistance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Ranked behind the last player and far from it in the race.
        /// </summary>
        public bool IsFarBehindPlayers()
        {
            RaceProgress LastPlayerProgress = null;

            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                if (LastPlayerProgress == null || PlayerProgress.Rank > LastPlayerProgress.Rank)
                {
                    LastPlayerProgress = PlayerProgress;
                }
            }

            if (LastPlayerProgress == null || OwnProgress.Rank <= LastPlayerProgress.Rank)
            {
                return false;
            }

            return MathF.Abs(OwnProgress.RaceDistanceLeft - LastPlayerProgress.RaceDistanceLeft) > FarFromPlayerDistance;
        }

        /// <summary>
        /// Ranked ahead of the first player and far from it in the race.
        /// </summary>
        private bool IsFarAheadOfPlayers()
        {
            RaceProgress FirstPlayerProgress = null;

            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                if (FirstPlayerProgress == null || PlayerProgress.Rank < FirstPlayerProgress.Rank)
                {
                    FirstPlayerProgress = PlayerProgress;
                }
            }

            if (FirstPlayerProgress == null || OwnProgress.Rank >= FirstPlayerProgress.Rank)
            {
                return false;
            }

            return MathF.Abs(OwnProgress.RaceDistanceLeft - FirstPlayerProgress.RaceDistanceLeft) > FarFromPlayerDistance;
        }

        private bool HaveAllPlayersFinished()
        {
            if (Standings.ListPlayerProgress.Count == 0)
            {
                return false;
            }

            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                if (!PlayerProgress.IsFinished)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// A Beginner or Standard bot on its last lap lets the human nearest it in the race finish first when both are near the end.
        /// The times are multiplied by TimeFactor.
        /// </summary>
        private bool ShouldLetHumanFinish(float TimeFactor)
        {
            if (BotDifficulty.Difficulty != BotDifficultyConstants.Difficulties.Beginner && BotDifficulty.Difficulty != BotDifficultyConstants.Difficulties.Standard)
            {
                return false;
            }

            if (OwnProgress.LapsCompleted != Standings.NumberOfLaps - 1 || Standings.ListPlayerProgress.Count == 0)
            {
                return false;
            }

            RaceProgress NearestPlayerProgress = Standings.ListPlayerProgress[0];
            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                float RaceGap = MathF.Abs(OwnProgress.RaceDistanceLeft - PlayerProgress.RaceDistanceLeft);
                if (RaceGap < MathF.Abs(OwnProgress.RaceDistanceLeft - NearestPlayerProgress.RaceDistanceLeft))
                {
                    NearestPlayerProgress = PlayerProgress;
                }
            }

            bool IsHumanNearEnd = GetPredictedTimeLeft(NearestPlayerProgress) < AI.HumanNearEndOfRaceSeconds * TimeFactor;
            bool IsBotNearEnd = GetPredictedTimeLeft(OwnProgress) < (AI.HumanNearEndOfRaceSeconds + AI.BotNearHumanSeconds) * TimeFactor;

            return IsHumanNearEnd && IsBotNearEnd;
        }

        /// <summary>
        /// The race time so far, stretched over the share of the race left at the same pace.
        /// </summary>
        private float GetPredictedTimeLeft(RaceProgress RacingProgress)
        {
            float RaceDistance = Standings.Track.LapDistance * Standings.NumberOfLaps;
            float RaceShare = (RaceDistance - RacingProgress.RaceDistanceLeft) / RaceDistance;
            if (RaceShare < LeastRaceShare)
            {
                RaceShare = StartRaceShare;
            }

            return RacingProgress.TotalRaceTime / RaceShare - RacingProgress.TotalRaceTime;
        }
    }
}
