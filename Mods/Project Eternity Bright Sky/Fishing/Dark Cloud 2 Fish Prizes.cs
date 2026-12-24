using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The prizes of the fishing contest (uofp.cfg) and of the fish races (gyop.cfg): each group has the items and their number for the first three
    /// places. The contest's group is how many the party won, a race's its class and how many times the party won it.
    /// </summary>
    public class DarkCloud2FishPrizes
    {
        public const string RacePrizePath = "gyop.cfg";
        public const string ContestPrizePath = "uofp.cfg";

        /// <summary>
        /// The story's counters of the contests won and of the wins in each class of the races, and its flag of a contest list seen to its end.
        /// </summary>
        private const int ContestCounter = 0x15;
        private const int FirstClassCounter = 0x16;
        private const int ContestCycleFlag = 0x3F;

        public const int ClassCount = 4;
        public const int PlaceCount = 3;
        private const int GroupsPerClass = 3;
        private const int ClassWinLimit = 2;
        private const int LastContest = 9;
        private const int LastCycledContest = 8;
        private const string PrizeTag = "PRIZE";

        private readonly List<GridMapStatement> ListRacePrize;
        private readonly List<GridMapStatement> ListContestPrize;

        /// <summary>
        /// The prizes shown now, by class (the contest's is the first), as they were when the party came in.
        /// </summary>
        private readonly GridMapStatement[] ArrayShownPrize;

        public DarkCloud2FishPrizes(List<string> ListLoadError)
        {
            ListRacePrize = ReadPrizes(RacePrizePath, ListLoadError);
            ListContestPrize = ReadPrizes(ContestPrizePath, ListLoadError);
            ArrayShownPrize = new GridMapStatement[ClassCount];
        }

        private static List<GridMapStatement> ReadPrizes(string PrizePath, List<string> ListLoadError)
        {
            List<GridMapStatement> ListPrize = new List<GridMapStatement>();
            string FilePath = BrightSky2Content.DataPath + PrizePath;
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return ListPrize;
            }

            foreach (GridMapStatement ActiveStatement in GridMapStatement.Split(File.ReadAllText(FilePath)))
            {
                if (ActiveStatement.Tag == PrizeTag)
                {
                    ListPrize.Add(ActiveStatement);
                }
            }

            return ListPrize;
        }

        private static GridMapStatement GetGroup(List<GridMapStatement> ListPrize, int Group)
        {
            if (Group >= ListPrize.Count)
            {
                return null;
            }

            return ListPrize[Group];
        }

        /// <summary>
        /// LoadFishPrize(1).
        /// </summary>
        public void ShowContestPrizes(StoryEventPlayer StoryEvents)
        {
            ArrayShownPrize[0] = GetGroup(ListContestPrize, StoryEvents.GetCounter(ContestCounter));
        }

        /// <summary>
        /// LoadFishPrize(0).
        /// </summary>
        public void ShowRacePrizes(StoryEventPlayer StoryEvents)
        {
            for (int C = 0; C < ClassCount; ++C)
            {
                ArrayShownPrize[C] = GetGroup(ListRacePrize, C * GroupsPerClass + StoryEvents.GetCounter(FirstClassCounter + C));
            }
        }

        /// <summary>
        /// GetFishPrize: the item of a place from 0, and how many of it.
        /// </summary>
        public int GetPrizeItem(int RaceClass, int Place, out int Count)
        {
            Count = 0;
            GridMapStatement Prize = ArrayShownPrize[Math.Min(Math.Max(RaceClass, 0), ClassCount - 1)];
            if (Prize == null)
            {
                return 0;
            }

            int FirstArgument = 1 + Math.Min(Math.Max(Place, 0), PlaceCount - 1) * 2;
            Count = Prize.GetInteger(FirstArgument + 1);
            return Prize.GetInteger(FirstArgument);
        }

        /// <summary>
        /// TuriTourCount: the next contest gives the next prizes, the first ones only once.
        /// </summary>
        public static void AddContestWin(StoryEventPlayer StoryEvents)
        {
            int Last = LastContest;
            if (StoryEvents.GetFlag(ContestCycleFlag) != 0)
            {
                Last = LastCycledContest;
            }

            int WinCount = StoryEvents.GetCounter(ContestCounter) + 1;
            if (WinCount > Last)
            {
                WinCount = 1;
                StoryEvents.SetFlag(ContestCycleFlag, 1);
            }

            StoryEvents.SetCounter(ContestCounter, WinCount);
        }

        public static void AddRaceWin(StoryEventPlayer StoryEvents, int RaceClass)
        {
            int Counter = FirstClassCounter + RaceClass;
            StoryEvents.SetCounter(Counter, Math.Min(StoryEvents.GetCounter(Counter) + 1, ClassWinLimit));
        }
    }
}
