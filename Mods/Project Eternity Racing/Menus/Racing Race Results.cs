using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What the race's result scenes show and where they lead, kept as the race opens the first of them: the race, which keeps going under
    /// them and which they leave to the series or the retry pop-up, its standings, the progress of the players of this screen and whether the race
    /// beat the player's best race time and combat points. A race without a player has no player's progress and opens the race standings directly.
    /// </summary>
    public class RacingRaceResults
    {
        public readonly RacingMap Race;
        public readonly RaceStandings Standings;
        /// <summary>
        /// The player racing alone, or the first and second players of a split screen; empty without a player.
        /// </summary>
        public readonly List<RaceProgress> ListLocalPlayerProgress;
        public readonly bool HasPlayer;
        /// <summary>
        /// The first player's progress, only with HasPlayer.
        /// </summary>
        public readonly RaceProgress PlayerProgress;
        public readonly RacingMenuSounds Sounds;
        public readonly bool IsNewBestRaceTime;
        public readonly bool IsNewBestCombatPoints;

        public RacingRaceResults(RacingMap Race, RaceStandings Standings, List<RaceProgress> ListLocalPlayerProgress, RacingMenuSounds Sounds, bool IsNewBestRaceTime,
            bool IsNewBestCombatPoints)
        {
            this.Race = Race;
            this.Standings = Standings;
            this.ListLocalPlayerProgress = ListLocalPlayerProgress;
            this.Sounds = Sounds;
            this.IsNewBestRaceTime = IsNewBestRaceTime;
            this.IsNewBestCombatPoints = IsNewBestCombatPoints;
            HasPlayer = ListLocalPlayerProgress.Count > 0;
            PlayerProgress = null;
            if (HasPlayer)
            {
                PlayerProgress = ListLocalPlayerProgress[0];
            }
        }

        /// <summary>
        /// The index of a player's progress among the players of this screen, 0 for the first: call it for a ship that is no bot.
        /// </summary>
        public int GetLocalPlayerIndex(RaceProgress LocalPlayerProgress)
        {
            return ListLocalPlayerProgress.IndexOf(LocalPlayerProgress);
        }
    }
}
