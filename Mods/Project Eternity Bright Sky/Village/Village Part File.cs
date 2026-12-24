using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The parts the party can place in a village (its .gpi, an EDIT_PARTS block for each), read and written. A line whose values did not change stays as
    /// it is, and so does what the editor does not show.
    /// </summary>
    public class VillagePartFile
    {
        private const string PartTag = "EDIT_PARTS";
        private const string PartEndTag = "EDIT_PARTS_END";
        private const string MaterialTag = "PARTS_MATERIAL";
        private const string AttributeTag = "PARTS_ATR";
        private const string CommentTag = "PARTS_COMMENT";
        private const string CultureTag = "CPOINT";
        private const string WeightTag = "WEIGHT";
        private const string GeostoneTag = "GEO_STONE";
        private const string MaximumTag = "MAX_NUM";
        private const string PaintTag = "PAINT_USED";
        private const string PolygonTag = "POLYN";

        private readonly DarkCloud2TableText Table;
        public readonly List<VillagePart> ListPart;

        public VillagePartFile(string FilePath, List<string> ListLoadError)
        {
            Table = new DarkCloud2TableText(FilePath, ListLoadError);
            ListPart = new List<VillagePart>();
            List<GridMapStatement> ListPartStatement = new List<GridMapStatement>();
            string PartName = string.Empty;
            for (int L = 0; L < Table.LineCount; ++L)
            {
                GridMapStatement ActiveStatement = Table.GetStatement(L);
                if (ActiveStatement == null)
                {
                    continue;
                }

                if (ActiveStatement.Tag == PartTag)
                {
                    PartName = ActiveStatement.GetText(0);
                    ListPartStatement.Clear();
                }
                else if (ActiveStatement.Tag == PartEndTag)
                {
                    ListPart.Add(new VillagePart(PartName, ListPartStatement));
                }
                else
                {
                    ListPartStatement.Add(ActiveStatement);
                }
            }
        }

        public VillagePart GetPart(int PartNumber)
        {
            foreach (VillagePart ActivePart in ListPart)
            {
                if (ActivePart.Number == PartNumber)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        public void Save()
        {
            int Line = 0;
            foreach (VillagePart ActivePart in ListPart)
            {
                Line = Table.FindLine(Line, PartTag);
                if (Table.GetStatement(Line).GetText(0) != ActivePart.Name)
                {
                    Table.SetLine(Line, PartTag, new List<string> { DarkCloud2TableText.Quote(ActivePart.Name) });
                }

                WriteMaterials(Line, ActivePart);
                WriteComment(Table.FindLine(Line, CommentTag), ActivePart);
                WriteNumbers(Table.FindLine(Line, CultureTag), CultureTag, new List<int> { (int)ActivePart.CultureKind, ActivePart.CulturePoint });
                WriteNumbers(Table.FindLine(Line, WeightTag), WeightTag, new List<int> { ActivePart.Weight });
                WriteGeostone(Line, ActivePart);
                WriteNumbers(Table.FindLine(Line, MaximumTag), MaximumTag, new List<int> { ActivePart.MaximumCount });
                WriteNumbers(Table.FindLine(Line, PaintTag), PaintTag, new List<int> { ActivePart.PaintUsed });
                WriteNumbers(Table.FindLine(Line, PolygonTag), PolygonTag, new List<int> { ActivePart.PolygonCount });
                Line = Table.FindLine(Line, PartEndTag) + 1;
            }

            Table.Save();
        }

        /// <summary>
        /// Numbers after those given stay.
        /// </summary>
        private void WriteNumbers(int Line, string Tag, List<int> ListNumber)
        {
            GridMapStatement OldStatement = Table.GetStatement(Line);
            List<string> ListArgument = new List<string>(OldStatement.ListArgument);
            bool IsChanged = false;
            for (int N = 0; N < ListNumber.Count; ++N)
            {
                IsChanged = IsChanged || OldStatement.GetInteger(N) != ListNumber[N];
                ListArgument[N] = ListNumber[N].ToString();
            }

            if (IsChanged)
            {
                Table.SetLine(Line, Tag, ListArgument);
            }
        }

        /// <summary>
        /// The materials follow the attributes. Those that did not change keep their lines.
        /// </summary>
        private void WriteMaterials(int PartLine, VillagePart WrittenPart)
        {
            int Line = Table.FindLine(PartLine, AttributeTag) + 1;
            foreach (VillageMaterial ActiveMaterial in WrittenPart.ListMaterial)
            {
                List<int> ListNumber = new List<int> { ActiveMaterial.ItemNumber, ActiveMaterial.Count };
                if (IsMaterial(Line))
                {
                    WriteNumbers(Line, MaterialTag, ListNumber);
                }
                else
                {
                    Table.InsertLine(Line, 1, MaterialTag, new List<string> { ActiveMaterial.ItemNumber.ToString(), ActiveMaterial.Count.ToString() });
                }

                ++Line;
            }

            while (IsMaterial(Line))
            {
                Table.RemoveLine(Line);
            }
        }

        private bool IsMaterial(int Line)
        {
            GridMapStatement CheckedStatement = Table.GetStatement(Line);
            return CheckedStatement != null && CheckedStatement.Tag == MaterialTag;
        }

        /// <summary>
        /// The text starts with the part's name between quotation marks of its own, and marks a line's end with a backslash and an n.
        /// </summary>
        private void WriteComment(int Line, VillagePart WrittenPart)
        {
            string OldText = Table.GetStatement(Line).GetText(0);
            string Title = "\\\"" + WrittenPart.Name.Replace('"', '\'') + "\\\"\\n";
            string Text = "\"" + Title + WrittenPart.Comment.Replace('"', '\'').Replace("\n", "\\n") + "\"";
            string NewText = GridMapStatement.Split(CommentTag + " " + Text + ";")[0].GetText(0);
            if (NewText != OldText)
            {
                Table.SetLine(Line, CommentTag, new List<string> { Text });
            }
        }

        /// <summary>
        /// The parts nobody teaches have no line for it.
        /// </summary>
        private void WriteGeostone(int PartLine, VillagePart WrittenPart)
        {
            int Line = Table.FindLine(PartLine, GeostoneTag);
            if (Line >= 0 && Line < Table.FindLine(PartLine, PartEndTag))
            {
                WriteNumbers(Line, GeostoneTag, new List<int> { WrittenPart.Geostone });
            }
            else if (WrittenPart.Geostone != 0)
            {
                Table.InsertLine(Table.FindLine(PartLine, WeightTag) + 1, 1, GeostoneTag, new List<string> { WrittenPart.Geostone.ToString() });
            }
        }
    }
}
