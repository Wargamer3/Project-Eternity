using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The bot rosters of Racing Bot Rosters.ini, and the roster each difficulty races with. A career event that names a roster races with it instead,
    /// as the original's CustomAIProfileList.
    /// </summary>
    public class RacingBotRosters
    {
        private const string RostersIniPath = "Content/Racing/Racing Bot Rosters.ini";

        public readonly Dictionary<string, RacingBotRoster> DicRosterByName;
        public readonly Dictionary<BotDifficultyConstants.Difficulties, RacingBotRoster> DicRosterByDifficulty;

        public RacingBotRosters()
        {
            DicRosterByName = new Dictionary<string, RacingBotRoster>();
            DicRosterByDifficulty = new Dictionary<BotDifficultyConstants.Difficulties, RacingBotRoster>();

            IniFile RostersIni = IniFile.ReadFromFile(RostersIniPath);
            Dictionary<string, string> DicRosterNameByField = RostersIni.ReadHeader("Rosters");
            for (int R = 0; DicRosterNameByField.ContainsKey("Roster" + R); ++R)
            {
                string RosterName = DicRosterNameByField["Roster" + R];
                DicRosterByName.Add(RosterName, new RacingBotRoster(RosterName, RostersIni));
            }

            foreach (KeyValuePair<string, string> DifficultyRoster in RostersIni.ReadHeader("Difficulties"))
            {
                DicRosterByDifficulty.Add(Enum.Parse<BotDifficultyConstants.Difficulties>(DifficultyRoster.Key), DicRosterByName[DifficultyRoster.Value]);
            }
        }
    }
}
