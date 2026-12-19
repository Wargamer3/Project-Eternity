using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A series of the training, the original's FICupProfile Training1 to Training3 with its menu, 01_Flight_Training_Select to
    /// 03_Event_Training_Select: its title, its entry in the training menu with the entry's picture, the bots' difficulty of its events
    /// (the menu's eDifficulty), and its events in their order, each with its entry and picture in the series' menu after Play All's.
    /// The pictures are named in the menus' pictures folder.
    /// </summary>
    public class RacingTrainingSeries
    {
        public readonly string Key;
        public readonly string Title;
        public readonly string Label;
        public readonly string PicturePath;
        public readonly BotDifficultyConstants.Difficulties Difficulty;
        public readonly string PlayAllLabel;
        public readonly string PlayAllPicturePath;
        public readonly List<RacingCareerEvent> ListEvent;
        public readonly List<string> ListEventLabel;
        public readonly List<string> ListEventPicturePath;

        public RacingTrainingSeries(string Key, IniFile TrainingIni)
        {
            this.Key = Key;
            Dictionary<string, string> DicSeriesValueByField = TrainingIni.ReadHeader(Key);
            Title = DicSeriesValueByField["Title"];
            Label = DicSeriesValueByField["Label"];
            PicturePath = DicSeriesValueByField["Picture"];
            Difficulty = Enum.Parse<BotDifficultyConstants.Difficulties>(DicSeriesValueByField["Difficulty"]);
            PlayAllLabel = DicSeriesValueByField["PlayAllLabel"];
            PlayAllPicturePath = DicSeriesValueByField["PlayAllPicture"];

            ListEvent = new List<RacingCareerEvent>();
            ListEventLabel = new List<string>();
            ListEventPicturePath = new List<string>();
            for (int E = 0; DicSeriesValueByField.ContainsKey("Event" + E); ++E)
            {
                string EventKey = DicSeriesValueByField["Event" + E];
                ListEvent.Add(new RacingCareerEvent(EventKey, TrainingIni.ReadHeader(EventKey)));
                ListEventLabel.Add(DicSeriesValueByField["Event" + E + "Label"]);
                ListEventPicturePath.Add(DicSeriesValueByField["Event" + E + "Picture"]);
            }
        }
    }
}
