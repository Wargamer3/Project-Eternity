using System.Collections.Generic;
using System.Globalization;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// What a training event plays, the original's FITutorialProfile: the craft the player flies, from the content's crafts, how many bots race
    /// (m_iNumAI), whether the map's weapon depots are placed (WeaponPadsEnabled), the distributions the player's and the bots' weapons are drawn
    /// from (PlayerWeaponDistribution and AIWeaponDistribution, the race mode's own when it names none), the loading scene shown before the race,
    /// and the tips its actions show during the race.
    /// </summary>
    public class RacingTutorial
    {
        public readonly string Key;
        public readonly string CraftPath;
        public readonly int BotCount;
        public readonly bool HasWeaponDepots;
        public readonly string PlayerDistributionHeader;
        public readonly string BotDistributionHeader;
        public readonly string LoadingSceneKey;
        public readonly List<RacingTutorialAction> ListAction;

        public RacingTutorial(string Key, IniFile TrainingIni)
        {
            this.Key = Key;
            Dictionary<string, string> DicTutorialValueByField = TrainingIni.ReadHeader(Key);
            CraftPath = DicTutorialValueByField["Craft"];
            BotCount = int.Parse(DicTutorialValueByField["BotCount"], CultureInfo.InvariantCulture);
            HasWeaponDepots = bool.Parse(DicTutorialValueByField["WeaponDepots"]);
            PlayerDistributionHeader = string.Empty;
            BotDistributionHeader = string.Empty;
            if (DicTutorialValueByField.ContainsKey("PlayerDistribution"))
            {
                PlayerDistributionHeader = DicTutorialValueByField["PlayerDistribution"];
                BotDistributionHeader = DicTutorialValueByField["BotDistribution"];
            }

            LoadingSceneKey = DicTutorialValueByField["LoadingScene"];

            ListAction = new List<RacingTutorialAction>();
            for (int A = 0; DicTutorialValueByField.ContainsKey("Action" + A); ++A)
            {
                ListAction.Add(new RacingTutorialAction(TrainingIni.ReadHeader(DicTutorialValueByField["Action" + A])));
            }
        }

        public bool HasCustomDistributions()
        {
            return PlayerDistributionHeader != string.Empty;
        }
    }
}
