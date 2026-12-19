using System;
using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A race of a series, the original's FIEventProfile: its race mode, its map, relative to the maps folder and without its extension, its laps,
    /// the change it makes to the bots' difficulty (Difficulty, 0 when the profile does not set it) and the bot roster it races with in place of
    /// its difficulty's (CustomAIProfileList, empty when the profile does not set it). A training event names the tutorial it plays
    /// (TutorialProfile, empty in the career).
    /// The event's difficulty is its series' moved by the event's offset, as FIGameInfo.InitGame does it: a positive offset blends toward the next
    /// difficulty, a negative one starts from the difficulty under the series' and blends by one plus the offset.
    /// </summary>
    public class RacingCareerEvent
    {
        public readonly string Key;
        public readonly RacingMap.RaceModes RaceMode;
        public readonly string MapPath;
        public readonly int LapCount;
        public readonly float DifficultyOffset;
        public readonly string BotRosterName;
        public readonly string TutorialKey;

        public RacingCareerEvent(string Key, Dictionary<string, string> DicEventValueByField)
        {
            this.Key = Key;
            RaceMode = Enum.Parse<RacingMap.RaceModes>(DicEventValueByField["RaceMode"]);
            MapPath = DicEventValueByField["Map"];
            LapCount = int.Parse(DicEventValueByField["Laps"]);
            DifficultyOffset = 0f;
            if (DicEventValueByField.ContainsKey("DifficultyOffset"))
            {
                DifficultyOffset = float.Parse(DicEventValueByField["DifficultyOffset"], CultureInfo.InvariantCulture);
            }

            BotRosterName = "";
            if (DicEventValueByField.ContainsKey("BotRoster"))
            {
                BotRosterName = DicEventValueByField["BotRoster"];
            }

            TutorialKey = "";
            if (DicEventValueByField.ContainsKey("Tutorial"))
            {
                TutorialKey = DicEventValueByField["Tutorial"];
            }
        }

        public bool HasBotRoster()
        {
            return BotRosterName != "";
        }

        public BotDifficultyConstants.Difficulties GetDifficulty(BotDifficultyConstants.Difficulties SeriesDifficulty)
        {
            if (DifficultyOffset >= 0f || SeriesDifficulty == BotDifficultyConstants.Difficulties.Beginner)
            {
                return SeriesDifficulty;
            }

            return SeriesDifficulty - 1;
        }

        public float GetDifficultyBlending(BotDifficultyConstants.Difficulties SeriesDifficulty)
        {
            if (DifficultyOffset >= 0f || SeriesDifficulty == BotDifficultyConstants.Difficulties.Beginner)
            {
                return DifficultyOffset;
            }

            return DifficultyOffset + 1f;
        }
    }
}
