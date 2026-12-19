using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A series of the career, the original's FICupProfile: its name, its events in their order, its prizes, and the rank in another series it
    /// needs before it opens, as 06_CupSelect enables its entries (0x82ce4120 in default.xex). A series without a required series is always open.
    /// In the split screen series' lists, 06_CupSelect_*_Multi, a series asks for the same rank unless its section gives another with
    /// SplitScreenRequiredSeries and SplitScreenRequiredRank: those lists leave out the qualifiers, and their World Championship Series asks for
    /// the first place of the series before it (0x82ce4d30 in default.xex).
    /// A rank at or under the success rank shows the success story after the standings, a worse one the fail story; either may be empty.
    /// The series' section names its events' sections, Event0 to the last number; a single race cup has one event.
    /// </summary>
    public class RacingCareerSeries
    {
        public readonly string Key;
        public readonly string Name;
        public readonly string RequiredSeriesKey;
        public readonly int RequiredRank;
        public readonly string SplitScreenRequiredSeriesKey;
        public readonly int SplitScreenRequiredRank;
        public readonly List<RacingCareerEvent> ListEvent;
        public readonly List<RacingCareerPrize> ListPrize;
        public readonly int SuccessRank;
        public readonly string SuccessStoryKey;
        public readonly string FailStoryKey;

        public RacingCareerSeries(string Key, IniFile CareerIni)
        {
            this.Key = Key;
            Dictionary<string, string> DicSeriesValueByField = CareerIni.ReadHeader(Key);
            Name = DicSeriesValueByField["Name"];
            RequiredSeriesKey = string.Empty;
            RequiredRank = 0;
            if (DicSeriesValueByField.ContainsKey("RequiredSeries"))
            {
                RequiredSeriesKey = DicSeriesValueByField["RequiredSeries"];
                RequiredRank = int.Parse(DicSeriesValueByField["RequiredRank"]);
            }

            SplitScreenRequiredSeriesKey = RequiredSeriesKey;
            SplitScreenRequiredRank = RequiredRank;
            if (DicSeriesValueByField.ContainsKey("SplitScreenRequiredSeries"))
            {
                SplitScreenRequiredSeriesKey = DicSeriesValueByField["SplitScreenRequiredSeries"];
                SplitScreenRequiredRank = int.Parse(DicSeriesValueByField["SplitScreenRequiredRank"]);
            }

            ListEvent = new List<RacingCareerEvent>();
            for (int E = 0; DicSeriesValueByField.ContainsKey("Event" + E); ++E)
            {
                string EventKey = DicSeriesValueByField["Event" + E];
                ListEvent.Add(new RacingCareerEvent(EventKey, CareerIni.ReadHeader(EventKey)));
            }

            ListPrize = new List<RacingCareerPrize>();
            ReadPrize(DicSeriesValueByField, "FirstPrize", RacingCareerPrize.Awards.FirstPlace);
            ReadPrize(DicSeriesValueByField, "SecondPrize", RacingCareerPrize.Awards.SecondPlace);
            ReadPrize(DicSeriesValueByField, "ThirdPrize", RacingCareerPrize.Awards.ThirdPlace);
            ReadPrize(DicSeriesValueByField, "CombatPrize", RacingCareerPrize.Awards.CombatChampion);
            ReadPrize(DicSeriesValueByField, "FortyPointPrize", RacingCareerPrize.Awards.FortyPoints);

            SuccessRank = int.Parse(DicSeriesValueByField["SuccessRank"]);
            SuccessStoryKey = string.Empty;
            if (DicSeriesValueByField.ContainsKey("SuccessStory"))
            {
                SuccessStoryKey = DicSeriesValueByField["SuccessStory"];
            }

            FailStoryKey = string.Empty;
            if (DicSeriesValueByField.ContainsKey("FailStory"))
            {
                FailStoryKey = DicSeriesValueByField["FailStory"];
            }
        }

        private void ReadPrize(Dictionary<string, string> DicSeriesValueByField, string PrizeField, RacingCareerPrize.Awards Award)
        {
            if (!DicSeriesValueByField.ContainsKey(PrizeField + "Category"))
            {
                return;
            }

            string Category = DicSeriesValueByField[PrizeField + "Category"];
            int Index = int.Parse(DicSeriesValueByField[PrizeField + "Index"]);
            ListPrize.Add(new RacingCareerPrize(Award, new RacingCareerUnlock(Category, Index)));
        }
    }
}
