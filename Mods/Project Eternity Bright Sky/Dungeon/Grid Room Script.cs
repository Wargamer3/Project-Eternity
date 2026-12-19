using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A Dark Cloud 2 room script (dungeon/cfg_file/*.cfg), read as CAutoMapGen::SetupRoomInfo does: the grid cell size and the room layouts,
    /// indexed by their order in the file. An RD row without exactly two numbers per cell is dropped, as _RD drops it.
    /// </summary>
    public class GridRoomScript
    {
        /// <summary>
        /// InitDungeonMain sets 320 when a dungeon starts; a script without GRID_SIZE keeps it.
        /// </summary>
        public const float DefaultCellSize = 320f;

        public float CellWidth;
        public float CellDepth;
        public readonly List<GridRoomLayout> ListLayout;

        public GridRoomScript()
        {
            CellWidth = DefaultCellSize;
            CellDepth = DefaultCellSize;
            ListLayout = new List<GridRoomLayout>();
        }

        public static GridRoomScript Parse(string Text)
        {
            GridRoomScript Script = new GridRoomScript();
            GridRoomLayout ActiveLayout = null;
            foreach (string RawStatement in Text.Split(';'))
            {
                string Statement = RemoveComments(RawStatement).Trim();
                if (Statement.Length == 0)
                {
                    continue;
                }

                int SpaceIndex = Statement.IndexOfAny(new char[] { ' ', '\t', '\r', '\n' });
                string Tag = Statement;
                string ArgumentText = string.Empty;
                if (SpaceIndex >= 0)
                {
                    Tag = Statement.Substring(0, SpaceIndex);
                    ArgumentText = Statement.Substring(SpaceIndex + 1);
                }

                List<float> ListArgument = ReadNumbers(ArgumentText);
                if (Tag == "GRID_SIZE" && ListArgument.Count >= 2)
                {
                    Script.CellWidth = ListArgument[0];
                    Script.CellDepth = ListArgument[1];
                }
                else if (Tag == "ROOM_SIZE" && ListArgument.Count >= 2)
                {
                    ActiveLayout = new GridRoomLayout((int)ListArgument[0], (int)ListArgument[1]);
                    Script.ListLayout.Add(ActiveLayout);
                }
                else if (Tag == "ROOM_RATE" && ActiveLayout != null && ListArgument.Count >= 1)
                {
                    ActiveLayout.Rate = (int)ListArgument[0];
                }
                else if (Tag == "ROOM_FIXED" && ActiveLayout != null && ListArgument.Count >= 1)
                {
                    ActiveLayout.Fixed = (int)ListArgument[0];
                }
                else if (Tag == "RD" && ActiveLayout != null && ListArgument.Count == ActiveLayout.Width * 2 && ActiveLayout.RowCount < ActiveLayout.Height)
                {
                    for (int C = 0; C < ActiveLayout.Width; ++C)
                    {
                        int CellIndex = ActiveLayout.RowCount * ActiveLayout.Width + C;
                        ActiveLayout.ArrayPart[CellIndex] = (int)ListArgument[C * 2];
                        ActiveLayout.ArrayAttribute[CellIndex] = (int)ListArgument[C * 2 + 1];
                    }

                    ++ActiveLayout.RowCount;
                }
                else if (Tag == "ROOM_END")
                {
                    ActiveLayout = null;
                }
            }

            return Script;
        }

        private static string RemoveComments(string Statement)
        {
            StringBuilder Result = new StringBuilder();
            string[] ArrayLine = Statement.Split('\n');
            foreach (string ActiveLine in ArrayLine)
            {
                int CommentIndex = ActiveLine.IndexOf("//");
                if (CommentIndex >= 0)
                {
                    Result.Append(ActiveLine.Substring(0, CommentIndex));
                }
                else
                {
                    Result.Append(ActiveLine);
                }

                Result.Append('\n');
            }

            return Result.ToString();
        }

        private static List<float> ReadNumbers(string ArgumentText)
        {
            List<float> ListNumber = new List<float>();
            foreach (string RawToken in ArgumentText.Split(','))
            {
                string Token = RawToken.Trim();
                if (Token.Length == 0)
                {
                    continue;
                }

                float Value;
                if (float.TryParse(Token, NumberStyles.Float, CultureInfo.InvariantCulture, out Value))
                {
                    ListNumber.Add(Value);
                }
                else
                {
                    ListNumber.Add(0f);
                }
            }

            return ListNumber;
        }
    }
}
