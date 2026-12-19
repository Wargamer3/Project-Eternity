using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What the players hear of the race itself. The countdown ticks on each number and sounds START with the race.
    /// A player hears each checkpoint they pass after the first gate, the lap line, and the lap line that starts their last lap, until a bot takes their ship
    /// over at the finish, and each weapon a depot gives them. In a knockout race, a warned player hears the warning loop start at each low of its pulse
    /// and stop at each high, and every player still racing hears the knockouts. A player hears their ship explode, and once they finish,
    /// the results play the sting and music of their place, or of their knockout.
    /// </summary>
    public class RaceEventSounds
    {
        /// <summary>
        /// The warning loop starts below this pulse and stops above the other, as the original's 0.3 and 0.9.
        /// </summary>
        private const float KnockoutWarningStartOpacity = 0.3f;
        private const float KnockoutWarningStopOpacity = 0.9f;

        private readonly RaceStandings Standings;
        private readonly KnockoutRace ActiveKnockoutRace;
        private readonly RaceSound KnockoutWarning;
        private readonly Dictionary<RaceProgress, int> DicCheckpointCrossingCountByProgress;
        private readonly Dictionary<RaceProgress, int> DicWeaponPickupCountByProgress;
        private readonly Dictionary<RaceProgress, bool> DicWasFinishedByProgress;
        private readonly Dictionary<RaceProgress, bool> DicHasExplodedByProgress;
        private int PlayedCountdownStepCount = 0;
        private bool IsKnockoutWarningStarted = false;
        private bool HasWatchedPlayerFinished = false;
        private bool HasPlayedResults = false;
        private float ResultsDelayLeft = 0f;

        /// <param name="ActiveKnockoutRace">The knockout race, or null in the other modes.</param>
        public RaceEventSounds(RaceStandings Standings, KnockoutRace ActiveKnockoutRace, RaceSounds Sounds)
        {
            this.Standings = Standings;
            this.ActiveKnockoutRace = ActiveKnockoutRace;

            KnockoutWarning = Sounds.CreateSound(Sounds.Settings.KnockoutWarningSound);
            DicCheckpointCrossingCountByProgress = new Dictionary<RaceProgress, int>();
            DicWeaponPickupCountByProgress = new Dictionary<RaceProgress, int>();
            DicWasFinishedByProgress = new Dictionary<RaceProgress, bool>();
            DicHasExplodedByProgress = new Dictionary<RaceProgress, bool>();
            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                DicCheckpointCrossingCountByProgress.Add(PlayerProgress, PlayerProgress.CheckpointCrossingCount);
                DicWeaponPickupCountByProgress.Add(PlayerProgress, PlayerProgress.WeaponPickupCount);
                DicWasFinishedByProgress.Add(PlayerProgress, PlayerProgress.IsFinished);
                DicHasExplodedByProgress.Add(PlayerProgress, PlayerProgress.HasExploded);
            }
        }

        /// <summary>
        /// Call after the race's update.
        /// </summary>
        public void Update(float DeltaTime, RaceProgress WatchedProgress, float KnockoutWarningOpacity, RaceSounds Sounds)
        {
            UpdateCountdown(Sounds);
            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                UpdatePlayer(PlayerProgress, Sounds);
            }

            if (ActiveKnockoutRace != null)
            {
                UpdateKnockouts(WatchedProgress, KnockoutWarningOpacity, Sounds);
            }

            UpdateResults(DeltaTime, WatchedProgress, Sounds);
        }

        private void UpdateCountdown(RaceSounds Sounds)
        {
            int StartedStepCount = StartCountdownHud.GetStartedStepCount(Standings.Countdown.CountdownTime);
            while (PlayedCountdownStepCount < StartedStepCount)
            {
                if (StartCountdownHud.IsStartStep(PlayedCountdownStepCount))
                {
                    Sounds.PlayToPlayer(Sounds.Settings.CountdownStartSound);
                }
                else
                {
                    Sounds.PlayToPlayer(Sounds.Settings.CountdownTickSound);
                }

                ++PlayedCountdownStepCount;
            }
        }

        private void UpdatePlayer(RaceProgress PlayerProgress, RaceSounds Sounds)
        {
            Vector3 ShipLocation = RaceSounds.ToXna(PlayerProgress.Ship.Simulation.PhysicsState.Position);
            int LastCrossingCount = DicCheckpointCrossingCountByProgress[PlayerProgress];
            if (PlayerProgress.CheckpointCrossingCount != LastCrossingCount)
            {
                DicCheckpointCrossingCountByProgress[PlayerProgress] = PlayerProgress.CheckpointCrossingCount;
                if (LastCrossingCount > 0 && !DicWasFinishedByProgress[PlayerProgress])
                {
                    Sounds.PlayFromShip(GetCheckpointSound(PlayerProgress, Sounds.Settings), PlayerProgress.Ship, ShipLocation);
                }
            }

            DicWasFinishedByProgress[PlayerProgress] = PlayerProgress.IsFinished;
            if (PlayerProgress.WeaponPickupCount != DicWeaponPickupCountByProgress[PlayerProgress])
            {
                DicWeaponPickupCountByProgress[PlayerProgress] = PlayerProgress.WeaponPickupCount;
                Sounds.PlayFromShip(Sounds.Settings.WeaponGateSound, PlayerProgress.Ship, ShipLocation);
            }

            if (PlayerProgress.HasExploded && !DicHasExplodedByProgress[PlayerProgress])
            {
                Sounds.PlayToPlayer(Sounds.Settings.ExplodedSound);
            }

            DicHasExplodedByProgress[PlayerProgress] = PlayerProgress.HasExploded;
        }

        private static string GetCheckpointSound(RaceProgress PlayerProgress, RaceSoundSettings Settings)
        {
            if (!PlayerProgress.LastPassedCheckpoint.IsLapCompletion)
            {
                return Settings.CheckpointSound;
            }

            if (PlayerProgress.IsOnLastLap() && Settings.LastLapSound.Length > 0)
            {
                return Settings.LastLapSound;
            }

            return Settings.LapSound;
        }

        private void UpdateKnockouts(RaceProgress WatchedProgress, float KnockoutWarningOpacity, RaceSounds Sounds)
        {
            if (ActiveKnockoutRace.ListLastKnockedOutProgress.Count > 0 && HasPlayerStillRacing())
            {
                if (IsPlayerShipKnockedOut())
                {
                    Sounds.PlayToPlayer(Sounds.Settings.KnockoutEliminatedPlayerSound);
                }
                else
                {
                    Sounds.PlayToPlayer(Sounds.Settings.KnockoutEliminatedOtherSound);
                }
            }

            if (!ActiveKnockoutRace.ListWarnedProgress.Contains(WatchedProgress) || WatchedProgress.IsBot)
            {
                KnockoutWarning.Stop();
                IsKnockoutWarningStarted = false;
                return;
            }

            if (KnockoutWarningOpacity < KnockoutWarningStartOpacity && !IsKnockoutWarningStarted)
            {
                KnockoutWarning.Play();
                IsKnockoutWarningStarted = true;
            }
            else if (KnockoutWarningOpacity > KnockoutWarningStopOpacity && IsKnockoutWarningStarted)
            {
                KnockoutWarning.Stop();
                IsKnockoutWarningStarted = false;
            }
        }

        private bool HasPlayerStillRacing()
        {
            foreach (RaceProgress PlayerProgress in Standings.ListPlayerProgress)
            {
                if (!PlayerProgress.IsFinished)
                {
                    return true;
                }
            }

            return false;
        }

        private bool IsPlayerShipKnockedOut()
        {
            foreach (RaceProgress KnockedOutProgress in ActiveKnockoutRace.ListLastKnockedOutProgress)
            {
                if (!KnockedOutProgress.IsBot)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The results' sounds play ResultsSoundDelay after the watched player finishes: those of their knockout, or of their place.
        /// </summary>
        private void UpdateResults(float DeltaTime, RaceProgress WatchedProgress, RaceSounds Sounds)
        {
            if (WatchedProgress.IsBot || HasPlayedResults)
            {
                return;
            }

            if (!HasWatchedPlayerFinished)
            {
                if (WatchedProgress.IsFinished)
                {
                    HasWatchedPlayerFinished = true;
                    ResultsDelayLeft = Sounds.Settings.ResultsSoundDelay;
                }

                return;
            }

            ResultsDelayLeft -= DeltaTime;
            if (ResultsDelayLeft > 0f)
            {
                return;
            }

            HasPlayedResults = true;
            RaceSoundSettings Settings = Sounds.Settings;
            if (WatchedProgress.IsKnockedOut)
            {
                Sounds.PlayToPlayer(Settings.EliminatedSound);
                Sounds.PlayToPlayer(Settings.EliminatedMusic);
                return;
            }

            switch (WatchedProgress.Rank)
            {
                case 1:
                    Sounds.PlayToPlayer(Settings.FirstPlaceSound);
                    Sounds.PlayToPlayer(Settings.FirstPlaceMusic);
                    return;

                case 2:
                    Sounds.PlayToPlayer(Settings.SecondPlaceSound);
                    Sounds.PlayToPlayer(Settings.SecondPlaceMusic);
                    return;

                case 3:
                    Sounds.PlayToPlayer(Settings.ThirdPlaceSound);
                    Sounds.PlayToPlayer(Settings.ThirdPlaceMusic);
                    return;

                default:
                    Sounds.PlayToPlayer(Settings.FinishSound);
                    Sounds.PlayToPlayer(Settings.FinishMusic);
                    return;
            }
        }
    }
}
