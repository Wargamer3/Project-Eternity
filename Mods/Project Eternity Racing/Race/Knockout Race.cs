using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The knockout race, from the native knockout game info. It lasts seven laps. When the ship ranked just ahead of the last ones to go
    /// completes a lap, every ship still racing behind it is knocked out: with as many ships as places, the last place goes after the first lap,
    /// the last two after the second, and so on, so that when the leader completes the final lap only it is left.
    /// A ship knocked out this way explodes as if its damage had run out, and its last attacker is credited as for any explosion.
    /// The ships the next knockout would take are warned, and a warned bot loses its combativeness until the warning ends.
    /// Once every player has finished or is out, the next knockout takes every ship but the leader.
    /// When the race ends, the bots still racing are finished as in any race, then every ship but the leader is knocked out where it stands.
    /// </summary>
    public class KnockoutRace
    {
        public const int NumberOfLaps = 7;

        private readonly RaceStandings Standings;
        private readonly RaceEnd End;
        /// <summary>
        /// The laps of each ship already checked for a knockout.
        /// </summary>
        private readonly Dictionary<RaceProgress, int> DicCheckedLapCountByProgress;
        /// <summary>
        /// The ships the knockout at the end of the current lap would take.
        /// </summary>
        public readonly List<RaceProgress> ListWarnedProgress;
        /// <summary>
        /// The ships knocked out during the last update, for the message about it.
        /// </summary>
        public readonly List<RaceProgress> ListLastKnockedOutProgress;
        /// <summary>
        /// Set once a single ship is left racing; the warnings then stop.
        /// </summary>
        public bool IsDownToOneShip { get; private set; }

        public KnockoutRace(RaceStandings Standings, RaceEnd End)
        {
            this.Standings = Standings;
            this.End = End;

            DicCheckedLapCountByProgress = new Dictionary<RaceProgress, int>();
            ListWarnedProgress = new List<RaceProgress>();
            ListLastKnockedOutProgress = new List<RaceProgress>();
            IsDownToOneShip = false;
        }

        /// <summary>
        /// Call after the laps' update, so that the lap just completed is counted and the ranks are this frame's.
        /// </summary>
        public void Update()
        {
            ListLastKnockedOutProgress.Clear();

            foreach (RaceProgress LappingProgress in Standings.ListRaceProgress)
            {
                int CheckedLapCount;
                DicCheckedLapCountByProgress.TryGetValue(LappingProgress, out CheckedLapCount);
                if (LappingProgress.ListLapTime.Count > CheckedLapCount)
                {
                    DicCheckedLapCountByProgress[LappingProgress] = LappingProgress.ListLapTime.Count;
                    KnockOutAfterLap(LappingProgress);
                }
            }

            UpdateWarnings();
            WarnBots();
        }

        /// <summary>
        /// The leader completing the final lap always knocks out, even when there are more ships than places left to take.
        /// </summary>
        private void KnockOutAfterLap(RaceProgress LappingProgress)
        {
            int LapCount = LappingProgress.ListLapTime.Count;
            int SafeShipCount = Standings.ListRankedProgress.Count - LapCount;
            bool IsLeaderFinishing = LapCount == NumberOfLaps && LappingProgress.Rank == 1;
            if (!IsLeaderFinishing && LappingProgress.Rank < SafeShipCount)
            {
                return;
            }

            for (int R = GetRemainingShipCount() - 1; R >= SafeShipCount && R > 0; --R)
            {
                KnockOut(Standings.ListRankedProgress[R]);
            }

            IsDownToOneShip = GetRemainingShipCount() == 1;
            if (End.HaveAllPlayersFinished)
            {
                KnockOutAllButLeader();
            }
        }

        private void KnockOutAllButLeader()
        {
            for (int R = GetRemainingShipCount() - 1; R > 0; --R)
            {
                KnockOut(Standings.ListRankedProgress[R]);
            }
        }

        private void KnockOut(RaceProgress KnockedOutProgress)
        {
            if (KnockedOutProgress.IsKnockedOut)
            {
                return;
            }

            KnockedOutProgress.IsKnockedOut = true;
            KnockedOutProgress.Ship.Simulation.Damage.KnockOut();
            End.FinishKnockedOutShip(KnockedOutProgress);
            ListLastKnockedOutProgress.Add(KnockedOutProgress);
        }

        /// <summary>
        /// The last ship still racing is warned, and so is every ship past the places the knockout at the end of its current lap would spare.
        /// The leader never is, and none is once the last ship still racing has exploded.
        /// </summary>
        private void UpdateWarnings()
        {
            ListWarnedProgress.Clear();
            if (IsDownToOneShip)
            {
                return;
            }

            int RemainingShipCount = GetRemainingShipCount();
            if (RemainingShipCount == 0)
            {
                return;
            }

            RaceProgress LastRemainingProgress = Standings.ListRankedProgress[RemainingShipCount - 1];
            int SafeShipCount = Standings.ListRankedProgress.Count - (LastRemainingProgress.ListLapTime.Count + 1);

            for (int R = 1; R < RemainingShipCount; ++R)
            {
                if (R >= SafeShipCount || R == RemainingShipCount - 1)
                {
                    ListWarnedProgress.Add(Standings.ListRankedProgress[R]);
                }
            }
        }

        /// <summary>
        /// Call once every player has finished or is out, after the bots still racing were finished.
        /// The ships ranked behind the leader are out, without exploding.
        /// </summary>
        public void EndRace()
        {
            End.EndRace();
            Standings.Update();

            for (int R = GetRemainingShipCount() - 1; R > 0; --R)
            {
                Standings.ListRankedProgress[R].IsKnockedOut = true;
            }

            ListWarnedProgress.Clear();
            WarnBots();
        }

        private void WarnBots()
        {
            foreach (RaceProgress ActiveRaceProgress in Standings.ListRaceProgress)
            {
                if (ActiveRaceProgress.Personality != null)
                {
                    ActiveRaceProgress.Personality.SetKnockoutWarning(ListWarnedProgress.Contains(ActiveRaceProgress));
                }
            }
        }

        /// <summary>
        /// Knocked out ships rank behind the others, so the ships still racing come first.
        /// </summary>
        private int GetRemainingShipCount()
        {
            int RemainingShipCount = 0;
            foreach (RaceProgress RankedProgress in Standings.ListRankedProgress)
            {
                if (!RankedProgress.IsKnockedOut)
                {
                    ++RemainingShipCount;
                }
            }

            return RemainingShipCount;
        }
    }
}
