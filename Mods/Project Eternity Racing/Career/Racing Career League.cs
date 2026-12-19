using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A league of the career, an entry of the original's 07_DifficultySelect_Cup and its 06_CupSelect scene: its heading, its menu label, the bots'
    /// difficulty, its picture in the menus folder, its series in their menu's order, and the rank in a series it needs before it opens (0x82ce4120 in
    /// default.xex). A league without a required series is always open. Its split screen series are the list of its 06_CupSelect_*_Multi scene,
    /// which leaves out the qualifiers.
    /// </summary>
    public class RacingCareerLeague
    {
        public readonly string Key;
        public readonly string Title;
        public readonly string Name;
        public readonly BotDifficultyConstants.Difficulties Difficulty;
        public readonly string PictureName;
        public readonly string RequiredSeriesKey;
        public readonly int RequiredRank;
        public readonly List<string> ListSeriesKey;
        public readonly List<string> ListSplitScreenSeriesKey;

        public RacingCareerLeague(string Key, Dictionary<string, string> DicLeagueValueByField)
        {
            this.Key = Key;
            Title = DicLeagueValueByField["Title"];
            Name = DicLeagueValueByField["Name"];
            Difficulty = Enum.Parse<BotDifficultyConstants.Difficulties>(DicLeagueValueByField["Difficulty"]);
            PictureName = DicLeagueValueByField["Picture"];
            RequiredSeriesKey = string.Empty;
            RequiredRank = 0;
            if (DicLeagueValueByField.ContainsKey("RequiredSeries"))
            {
                RequiredSeriesKey = DicLeagueValueByField["RequiredSeries"];
                RequiredRank = int.Parse(DicLeagueValueByField["RequiredRank"]);
            }

            ListSeriesKey = new List<string>();
            for (int S = 0; DicLeagueValueByField.ContainsKey("Series" + S); ++S)
            {
                ListSeriesKey.Add(DicLeagueValueByField["Series" + S]);
            }

            ListSplitScreenSeriesKey = new List<string>();
            for (int S = 0; DicLeagueValueByField.ContainsKey("SplitScreenSeries" + S); ++S)
            {
                ListSplitScreenSeriesKey.Add(DicLeagueValueByField["SplitScreenSeries" + S]);
            }
        }
    }
}
