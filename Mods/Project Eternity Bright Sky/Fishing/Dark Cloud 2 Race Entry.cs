using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the party chose for the fish races: the fish, its class, the tank it was made ready in, and how far it got: the heat it swims in and the
    /// places of the last one (gyorace.cpp's fish_game_data and menuaqua.cpp's GyoRace values).
    /// </summary>
    public class DarkCloud2RaceEntry
    {
        public const int HeatFinal = 2;

        /// <summary>
        /// The flag of a fish among the first three of a final: it swims no more in this Finny Frenzy.
        /// </summary>
        public const int PlacedFlag = 1;

        /// <summary>
        /// The places a fish of the player gets a prize for in the final.
        /// </summary>
        private const int PrizePlaces = 3;

        /// <summary>
        /// The fish of the title's Free Race (OmakeFlag), null in the Finny Frenzy.
        /// </summary>
        public DarkCloud2RaceRoster Roster;
        public PartyBagSlot FishSlot;
        public int Tactics;
        public int RaceClass;
        public int Heat;

        /// <summary>
        /// The player's place in the last race, from 0.
        /// </summary>
        public int Ranking;
        public readonly List<DarkCloud2RaceResult> ListResult;

        public DarkCloud2RaceEntry()
        {
            Roster = null;
            FishSlot = null;
            Tactics = 0;
            RaceClass = 0;
            Heat = 0;
            Ranking = 0;
            ListResult = new List<DarkCloud2RaceResult>();
        }

        /// <summary>
        /// SetGyoRaceRanking: after the final, a fish among the first three is done with this Finny Frenzy, and the winner leaves its class behind.
        /// </summary>
        public void SetRanking(int NewRanking, StoryEventPlayer StoryEvents)
        {
            Ranking = NewRanking;
            if (Heat != HeatFinal || FishSlot == null || NewRanking >= PrizePlaces)
            {
                return;
            }

            FishSlot.Fish.RacePlacementFlags |= PlacedFlag;
            if (NewRanking == 0)
            {
                FishSlot.Fish.Flags |= DarkCloud2Fish.FlagFirstClassWon << RaceClass;
                DarkCloud2FishPrizes.AddRaceWin(StoryEvents, RaceClass);
            }
        }
    }
}
