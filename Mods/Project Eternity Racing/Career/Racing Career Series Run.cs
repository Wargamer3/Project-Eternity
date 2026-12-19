using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A series the players of this screen are racing, the original's cup mode (FICupModeInfo, FICupModeDataStore): its events in order, the player
    /// or the two players of a split screen series with the crafts they chose for all of them, and the pilots' series results.
    /// An event's place gives the career file's points for it; the pilots are then ranked by FIPlayerReplicationInfo.HasMorePointsThan with the
    /// selection sort of SORTPLAYERSBYCUPRANK. A ship of a vampire race that is the vampire is no pilot of the series.
    /// An event's difficulty is the league's moved by the event's offset.
    /// After the last event, the first player's final rank, series points, combat points and whether that player has the most combat points are kept
    /// in the profile, and the prizes earned open what they give. The second player of a split screen has no profile here, so nothing is kept for it. The first, second and third prizes are earned at that rank or better, the combat
    /// prize as the combat champion and the forty points prize with 40 series points; the original reads these prizes in native code that was not
    /// found, so the ranks that earn them are inferred from the series that give only a third prize and ask for a third place to go on.
    /// </summary>
    public class RacingCareerSeriesRun
    {
        private const int FortyPoints = 40;

        public readonly RacingCareerCatalog Catalog;
        public readonly RacingCareerProgress Progress;
        public readonly RacingCareerSeries Series;
        public readonly BotDifficultyConstants.Difficulties Difficulty;
        /// <summary>
        /// The pilots by series rank, the leader first.
        /// </summary>
        public readonly List<RacingCareerSeriesPilot> ListPilot;
        /// <summary>
        /// What the finished series opened that was closed, in the order of the series' prizes.
        /// </summary>
        public readonly List<RacingCareerUnlock> ListNewUnlock;
        /// <summary>
        /// The player racing alone, or the first and second players of a split screen.
        /// </summary>
        public readonly List<RacingCareerSeriesPlayer> ListLocalPlayer;
        public int EventIndex;
        public bool HasStarted;
        public bool IsSeriesOver;

        public RacingCareerSeriesRun(RacingCareerCatalog Catalog, RacingCareerProgress Progress, RacingCareerSeries Series, BotDifficultyConstants.Difficulties Difficulty,
            List<RacingCareerSeriesPlayer> ListLocalPlayer)
        {
            this.Catalog = Catalog;
            this.Progress = Progress;
            this.Series = Series;
            this.Difficulty = Difficulty;
            this.ListLocalPlayer = ListLocalPlayer;
            ListPilot = new List<RacingCareerSeriesPilot>();
            ListNewUnlock = new List<RacingCareerUnlock>();
            EventIndex = 0;
            HasStarted = false;
            IsSeriesOver = false;
        }

        public bool IsSplitScreen()
        {
            return ListLocalPlayer.Count > 1;
        }

        /// <summary>
        /// The players of the current event, with the crafts they chose for the series.
        /// </summary>
        public List<RaceLocalPlayer> GetRaceLocalPlayers()
        {
            List<RaceLocalPlayer> ListRaceLocalPlayer = new List<RaceLocalPlayer>();
            foreach (RacingCareerSeriesPlayer SeriesPlayer in ListLocalPlayer)
            {
                ListRaceLocalPlayer.Add(new RaceLocalPlayer(SeriesPlayer.Craft, SeriesPlayer.PilotName, SeriesPlayer.Input));
            }

            return ListRaceLocalPlayer;
        }

        public RacingCareerEvent GetCurrentEvent()
        {
            return Series.ListEvent[EventIndex];
        }

        /// <summary>
        /// The series has a single event, the original's SingleRaceCup: the race standings go back to the series menu without series standings or podium.
        /// </summary>
        public bool IsSingleRaceSeries()
        {
            return Series.ListEvent.Count == 1;
        }

        public BotDifficultyConstants.Difficulties GetEventDifficulty()
        {
            return GetCurrentEvent().GetDifficulty(Difficulty);
        }

        public float GetEventDifficultyBlending()
        {
            return GetCurrentEvent().GetDifficultyBlending(Difficulty);
        }

        public void StartNextEvent()
        {
            ++EventIndex;
        }

        /// <summary>
        /// Adds the places and combat points of the finished event, then ranks the pilots. The last event finishes the series.
        /// The vampire bot is no pilot of the series; a ship the vampire converted keeps its place.
        /// </summary>
        public void AddEventResult(RaceStandings Standings)
        {
            int PlaceIndex = 0;
            foreach (RaceProgress RankedProgress in Standings.ListRankedProgress)
            {
                if (RankedProgress.Ship.IsVampireBot)
                {
                    continue;
                }

                RacingCareerSeriesPilot RankedPilot = GetPilot(RankedProgress.PilotName, RankedProgress.IsBot, RankedProgress.PilotCraft);
                if (!RankedProgress.IsBot)
                {
                    RacingCareerSeriesPlayer RankedPlayer = GetLocalPlayer(RankedProgress.PilotName);
                    RankedPlayer.Pilot = RankedPilot;
                    RankedPlayer.ListEventPlace.Add(PlaceIndex + 1);
                }

                RankedPilot.AddEventResult(Catalog.GetPlacePoints(PlaceIndex), RankedProgress.CombatPoints);
                ++PlaceIndex;
            }

            SortPilotsBySeriesRank();
            if (EventIndex == Series.ListEvent.Count - 1)
            {
                FinishSeries();
            }
        }

        private RacingCareerSeriesPlayer GetLocalPlayer(string PilotName)
        {
            foreach (RacingCareerSeriesPlayer SeriesPlayer in ListLocalPlayer)
            {
                if (SeriesPlayer.PilotName == PilotName)
                {
                    return SeriesPlayer;
                }
            }

            return null;
        }

        /// <summary>
        /// The index of a player's pilot among the players of this screen, 0 for the first: call it for a pilot that is no bot.
        /// </summary>
        public int GetLocalPlayerIndex(RacingCareerSeriesPilot LocalPilot)
        {
            for (int P = 0; P < ListLocalPlayer.Count; ++P)
            {
                if (ListLocalPlayer[P].Pilot == LocalPilot)
                {
                    return P;
                }
            }

            return 0;
        }

        private RacingCareerSeriesPilot GetPilot(string PilotName, bool IsBot, RacingCraft PilotCraft)
        {
            foreach (RacingCareerSeriesPilot ActivePilot in ListPilot)
            {
                if (ActivePilot.Name == PilotName)
                {
                    ActivePilot.PilotCraft = PilotCraft;
                    return ActivePilot;
                }
            }

            RacingCareerSeriesPilot NewPilot = new RacingCareerSeriesPilot(PilotName, IsBot, PilotCraft);
            ListPilot.Add(NewPilot);
            return NewPilot;
        }

        private void SortPilotsBySeriesRank()
        {
            for (int P = 0; P < ListPilot.Count - 1; ++P)
            {
                int LeaderIndex = P;
                for (int O = P + 1; O < ListPilot.Count; ++O)
                {
                    if (ListPilot[O].HasMorePointsThan(ListPilot[LeaderIndex]))
                    {
                        LeaderIndex = O;
                    }
                }

                RacingCareerSeriesPilot LeadingPilot = ListPilot[LeaderIndex];
                ListPilot[LeaderIndex] = ListPilot[P];
                ListPilot[P] = LeadingPilot;
            }
        }

        /// <summary>
        /// The player's series rank, from 1.
        /// </summary>
        public int GetPlayerRank(RacingCareerSeriesPlayer SeriesPlayer)
        {
            return ListPilot.IndexOf(SeriesPlayer.Pilot) + 1;
        }

        /// <summary>
        /// The pilot has the most series combat points, or as many as the most, as FISeqAct_IsHighestCPRank tells it.
        /// </summary>
        public bool HasMostCombatPoints(RacingCareerSeriesPilot ComparedPilot)
        {
            foreach (RacingCareerSeriesPilot OtherPilot in ListPilot)
            {
                if (OtherPilot.SeriesCombatPoints > ComparedPilot.SeriesCombatPoints)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// The first player reached the series' story rank (StorySuccessRank), which shows its success story instead of its fail story.
        /// </summary>
        public bool HasReachedSuccessRank()
        {
            return GetPlayerRank(ListLocalPlayer[0]) <= Series.SuccessRank;
        }

        private void FinishSeries()
        {
            IsSeriesOver = true;
            RacingCareerSeriesPilot PlayerPilot = ListLocalPlayer[0].Pilot;
            int PlayerRank = GetPlayerRank(ListLocalPlayer[0]);
            bool IsCombatChampion = HasMostCombatPoints(PlayerPilot);
            Progress.AddSeriesResult(Series.Key, PlayerRank, PlayerPilot.SeriesPoints, PlayerPilot.SeriesCombatPoints, IsCombatChampion);

            foreach (RacingCareerPrize SeriesPrize in Series.ListPrize)
            {
                if (HasEarnedPrize(SeriesPrize, PlayerRank, IsCombatChampion, PlayerPilot.SeriesPoints) && Progress.AddUnlock(SeriesPrize.Unlock))
                {
                    ListNewUnlock.Add(SeriesPrize.Unlock);
                }
            }

            Progress.SaveProgress();
        }

        private static bool HasEarnedPrize(RacingCareerPrize SeriesPrize, int PlayerRank, bool IsCombatChampion, int SeriesPoints)
        {
            switch (SeriesPrize.Award)
            {
                case RacingCareerPrize.Awards.FirstPlace:
                    return PlayerRank <= 1;

                case RacingCareerPrize.Awards.SecondPlace:
                    return PlayerRank <= 2;

                case RacingCareerPrize.Awards.ThirdPlace:
                    return PlayerRank <= 3;

                case RacingCareerPrize.Awards.CombatChampion:
                    return IsCombatChampion;

                default:
                    return SeriesPoints >= FortyPoints;
            }
        }
    }
}
