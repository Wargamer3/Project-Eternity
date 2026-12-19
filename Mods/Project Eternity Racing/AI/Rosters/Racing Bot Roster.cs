using System.Collections.Generic;
using System.Globalization;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The bots a race takes, the original's FIAIProfileList: its pilots in order, and the engines they take as the difficulty blends toward the next one.
    /// A race takes its pilots from the first (0x82C8A248 in default.xex), and a qualifier the pilot whose craft is the player's vehicle, or the first one.
    /// </summary>
    public class RacingBotRoster
    {
        public readonly string Name;
        public readonly List<RacingBotRosterPilot> ListPilot;
        public readonly List<RacingBotRosterEngine> ListEngine;

        public RacingBotRoster(string Name, IniFile RosterIni)
        {
            this.Name = Name;
            ListPilot = new List<RacingBotRosterPilot>();
            ListEngine = new List<RacingBotRosterEngine>();

            Dictionary<string, string> DicRosterValueByField = RosterIni.ReadHeader(Name);
            for (int P = 0; DicRosterValueByField.ContainsKey("Pilot" + P); ++P)
            {
                ListPilot.Add(new RacingBotRosterPilot(RosterIni.ReadHeader(DicRosterValueByField["Pilot" + P])));
            }

            for (int E = 0; DicRosterValueByField.ContainsKey("EngineLevel" + E); ++E)
            {
                int EngineLevel = int.Parse(DicRosterValueByField["EngineLevel" + E], CultureInfo.InvariantCulture);
                float RequiredBlending = float.Parse(DicRosterValueByField["EngineBlending" + E], CultureInfo.InvariantCulture);
                ListEngine.Add(new RacingBotRosterEngine(EngineLevel, RequiredBlending));
            }
        }

        /// <summary>
        /// The engine whose required blending is the highest under the race's blending, or the first engine when none is under it.
        /// </summary>
        public int GetEngineLevel(float DifficultyBlending)
        {
            RacingBotRosterEngine ChosenEngine = ListEngine[0];
            foreach (RacingBotRosterEngine ActiveEngine in ListEngine)
            {
                if (ActiveEngine.RequiredBlending < DifficultyBlending && ActiveEngine.RequiredBlending > ChosenEngine.RequiredBlending)
                {
                    ChosenEngine = ActiveEngine;
                }
            }

            return ChosenEngine.Level;
        }
    }
}
