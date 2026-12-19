using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The career, read from the content's career file: the points of each place of an event (FICupModeInfo.m_iCupPointSystemArray), what a new
    /// profile has open (the original's new profile, 0x82cc92d0 in default.xex), the leagues in their menu's order with their series, the
    /// invitational series that opens the career with its story screens, the story screens, the podium's scenery, and the rewards' message lines by unlock category
    /// with their heading, the original's UnlockMessages strings and m_sPrizePrefixText.
    /// The Leagues and Stories headers name each league's and story's section, numbered from 0 until a number is missing; a league names its
    /// series' sections, and a series its events'.
    /// </summary>
    public class RacingCareerCatalog
    {
        private const string CareerIniPath = "Content/Racing/Racing Career.ini";
        private const string SceneryFolder = "Content/Racing/Scenery/";
        private const string SceneryExtension = ".glb";

        public readonly List<int> ListPlacePoints;
        public readonly List<RacingCareerUnlock> ListStartingUnlock;
        public readonly List<RacingCareerLeague> ListLeague;
        public readonly Dictionary<string, RacingCareerSeries> DicSeriesByKey;
        public readonly Dictionary<string, RacingCareerStory> DicStoryByKey;
        public readonly string InvitationalSeriesKey;
        public readonly BotDifficultyConstants.Difficulties InvitationalDifficulty;
        public readonly string IntroStoryKey;
        public readonly string InvitationalStoryKey;
        /// <summary>
        /// The scenery of the podium the series end on, the original's Podium map.
        /// </summary>
        public readonly string PodiumSceneryFilePath;
        public readonly string UnlockMessagePrefix;
        /// <summary>
        /// A class has no line: its success story tells it, as the original's message (0x82d09150 in default.xex) has none for it.
        /// </summary>
        public readonly Dictionary<string, string> DicUnlockMessageByCategory;

        public RacingCareerCatalog()
        {
            ListPlacePoints = new List<int>();
            ListStartingUnlock = new List<RacingCareerUnlock>();
            ListLeague = new List<RacingCareerLeague>();
            DicSeriesByKey = new Dictionary<string, RacingCareerSeries>();
            DicStoryByKey = new Dictionary<string, RacingCareerStory>();
            DicUnlockMessageByCategory = new Dictionary<string, string>();

            IniFile CareerIni = IniFile.ReadFromFile(CareerIniPath);
            Dictionary<string, string> DicPointsByField = CareerIni.ReadHeader("Points");
            for (int P = 0; DicPointsByField.ContainsKey("Place" + P); ++P)
            {
                ListPlacePoints.Add(int.Parse(DicPointsByField["Place" + P]));
            }

            Dictionary<string, string> DicUnlockValueByField = CareerIni.ReadHeader("Starting Unlocks");
            for (int U = 0; DicUnlockValueByField.ContainsKey("Category" + U); ++U)
            {
                ListStartingUnlock.Add(new RacingCareerUnlock(DicUnlockValueByField["Category" + U], int.Parse(DicUnlockValueByField["Index" + U])));
            }

            PodiumSceneryFilePath = SceneryFolder + CareerIni.ReadHeader("Podium")["Scenery"] + SceneryExtension;

            Dictionary<string, string> DicUnlockMessageByField = CareerIni.ReadHeader("Unlock Messages");
            UnlockMessagePrefix = DicUnlockMessageByField["Prefix"];
            foreach (KeyValuePair<string, string> ActiveMessage in DicUnlockMessageByField)
            {
                if (ActiveMessage.Key != "Prefix")
                {
                    DicUnlockMessageByCategory.Add(ActiveMessage.Key, ActiveMessage.Value);
                }
            }

            Dictionary<string, string> DicLeagueKeyByField = CareerIni.ReadHeader("Leagues");
            for (int L = 0; DicLeagueKeyByField.ContainsKey("League" + L); ++L)
            {
                RacingCareerLeague NewLeague = new RacingCareerLeague(DicLeagueKeyByField["League" + L], CareerIni.ReadHeader(DicLeagueKeyByField["League" + L]));
                ListLeague.Add(NewLeague);
                foreach (string SeriesKey in NewLeague.ListSeriesKey)
                {
                    DicSeriesByKey.Add(SeriesKey, new RacingCareerSeries(SeriesKey, CareerIni));
                }
            }

            Dictionary<string, string> DicInvitationalValueByField = CareerIni.ReadHeader("Invitational");
            InvitationalSeriesKey = DicInvitationalValueByField["Series"];
            InvitationalDifficulty = Enum.Parse<BotDifficultyConstants.Difficulties>(DicInvitationalValueByField["Difficulty"]);
            IntroStoryKey = DicInvitationalValueByField["IntroStory"];
            InvitationalStoryKey = DicInvitationalValueByField["InvitationalStory"];
            DicSeriesByKey.Add(InvitationalSeriesKey, new RacingCareerSeries(InvitationalSeriesKey, CareerIni));

            Dictionary<string, string> DicStoryKeyByField = CareerIni.ReadHeader("Stories");
            for (int S = 0; DicStoryKeyByField.ContainsKey("Story" + S); ++S)
            {
                string StoryKey = DicStoryKeyByField["Story" + S];
                DicStoryByKey.Add(StoryKey, new RacingCareerStory(StoryKey, CareerIni.ReadHeader(StoryKey)));
            }
        }

        /// <summary>
        /// The points the place earns in an event, from 0 for the winner, or 0 past the last place the points name.
        /// </summary>
        public int GetPlacePoints(int PlaceIndex)
        {
            if (PlaceIndex < ListPlacePoints.Count)
            {
                return ListPlacePoints[PlaceIndex];
            }

            return 0;
        }
    }
}
