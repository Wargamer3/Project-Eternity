using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The loading screen's tips, the original's ProTips: each array of tips under its name. A tip's FIButtons markup names a button by its command
    /// in the player's control set. 15_Loading's RandomLabel adds the array of the race's game type, then the quick race's array,
    /// or in a career the array of the series' league: ExhibProCup for the exhibition and professional leagues, EliteCup for the elite league.
    /// It shows one tip of them all, picked at random.
    /// </summary>
    public class RacingLoadingTips
    {
        private const string TipsIniPath = "Content/Racing/Racing Loading Tips.ini";

        private readonly IniFile TipsIni;

        public RacingLoadingTips()
        {
            TipsIni = IniFile.ReadFromFile(TipsIniPath);
        }

        /// <summary>
        /// A tip for the race, or an empty text when its arrays have none. The race mode's name is its game type's, whose array a qualifier,
        /// a knock out and a time trial do not have.
        /// </summary>
        public string PickTip(RacingMap Race, Random TipRandom)
        {
            List<string> ListTip = new List<string>();
            AddTips(ListTip, Race.RaceMode.ToString());
            if (!Race.HasSeriesRun)
            {
                AddTips(ListTip, "quickrace");
            }
            else if (Race.SeriesRun.Difficulty == BotDifficultyConstants.Difficulties.Master)
            {
                AddTips(ListTip, "EliteCup");
            }
            else if (Race.SeriesRun.Difficulty == BotDifficultyConstants.Difficulties.Standard || Race.SeriesRun.Difficulty == BotDifficultyConstants.Difficulties.Expert)
            {
                AddTips(ListTip, "ExhibProCup");
            }

            if (ListTip.Count == 0)
            {
                return string.Empty;
            }

            return ListTip[TipRandom.Next(ListTip.Count)];
        }

        private void AddTips(List<string> ListTip, string ArrayName)
        {
            Dictionary<string, string> DicTipByField = TipsIni.ReadHeader(ArrayName);
            for (int T = 0; DicTipByField.ContainsKey("Tip" + T); ++T)
            {
                ListTip.Add(DicTipByField["Tip" + T]);
            }
        }
    }
}
