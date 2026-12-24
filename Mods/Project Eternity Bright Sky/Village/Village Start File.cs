using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The parts a new game finds in a village (the INIT_EPARTS lines of its .cfg), read and written. The rest of the file stays as it is.
    /// </summary>
    public class VillageStartFile
    {
        private const string PartTag = "INIT_EPARTS";
        private const string CountTag = "INIT_EPARTS_START";
        private const string EndTag = "INIT_EPARTS_END";

        private readonly DarkCloud2TableText Table;
        public readonly List<VillageStartPart> ListPart;

        public VillageStartFile(string FilePath, List<string> ListLoadError)
        {
            Table = new DarkCloud2TableText(FilePath, ListLoadError);
            ListPart = new List<VillageStartPart>();
            int Line = Table.FindLine(0, PartTag);
            while (Line >= 0)
            {
                ListPart.Add(new VillageStartPart(Table.GetStatement(Line)));
                Line = Table.FindLine(Line + 1, PartTag);
            }
        }

        public void Save()
        {
            int CountLine = Table.FindLine(0, CountTag);
            if (CountLine < 0)
            {
                if (ListPart.Count == 0)
                {
                    return;
                }

                CountLine = Table.LineCount - 1;
                Table.InsertLine(CountLine, 0, EndTag, new List<string>());
                Table.InsertLine(CountLine, 0, CountTag, new List<string> { "0" });
            }

            int PreviousLine = CountLine;
            foreach (VillageStartPart ActivePart in ListPart)
            {
                int Line = Table.FindLine(PreviousLine + 1, PartTag);
                if (Line < 0)
                {
                    Line = PreviousLine + 1;
                    Table.InsertLine(Line, 1, PartTag, GetArguments(ActivePart));
                }
                else if (!IsSame(new VillageStartPart(Table.GetStatement(Line)), ActivePart))
                {
                    Table.SetLine(Line, PartTag, GetArguments(ActivePart));
                }

                PreviousLine = Line;
            }

            int LeftLine = Table.FindLine(PreviousLine + 1, PartTag);
            while (LeftLine >= 0)
            {
                Table.RemoveLine(LeftLine);
                LeftLine = Table.FindLine(LeftLine, PartTag);
            }

            if (Table.GetStatement(CountLine).GetInteger(0) != ListPart.Count)
            {
                Table.SetLine(CountLine, CountTag, new List<string> { ListPart.Count.ToString() });
            }

            Table.Save();
        }

        private static bool IsSame(VillageStartPart OldPart, VillageStartPart NewPart)
        {
            return OldPart.PartNumber == NewPart.PartNumber && OldPart.Position == NewPart.Position && OldPart.Turn == NewPart.Turn;
        }

        private static List<string> GetArguments(VillageStartPart WrittenPart)
        {
            return new List<string>
            {
                WrittenPart.PartNumber.ToString(), WrittenPart.X.ToString(CultureInfo.InvariantCulture), WrittenPart.Y.ToString(CultureInfo.InvariantCulture),
                WrittenPart.Z.ToString(CultureInfo.InvariantCulture), WrittenPart.Turn.ToString()
            };
        }
    }
}
