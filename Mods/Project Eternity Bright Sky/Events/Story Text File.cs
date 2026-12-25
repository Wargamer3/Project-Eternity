using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A text file of the story (_LOAD_MES, GetBuffMesIdPtr), read and written: each line starts with a "@number" row and goes on to the next one, the rows
    /// that start with // left out; the last mark, all nines, only closes the file, in some with more digits than an int holds.
    /// </summary>
    public class StoryTextFile
    {
        private const string CommentMark = "//";
        private const char NumberMark = '@';
        private const char RowEnd = '\n';
        private const char LineEnd = '\r';

        /// <summary>
        /// PreMesMake: the files of the villagers' talks write a line break as a backslash and an n.
        /// </summary>
        private const string LineBreakCode = "\\n";

        private readonly string FilePath;
        private readonly Encoding ShiftJis;
        private readonly List<string> ListRow;

        /// <summary>
        /// The lines in their order. A number can be there twice: the game takes the first.
        /// </summary>
        public readonly List<StoryTextLine> ListLine;

        public StoryTextFile(string FilePath)
        {
            this.FilePath = FilePath;
            ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932);
            ListRow = new List<string>(ShiftJis.GetString(File.ReadAllBytes(FilePath)).Split(RowEnd));
            ListLine = new List<StoryTextLine>();
            ReadLines();
        }

        private void ReadLines()
        {
            ListLine.Clear();
            long Number = -1;
            int FirstRow = 0;
            for (int R = 0; R < ListRow.Count; ++R)
            {
                long NextNumber;
                if (ListRow[R].Length > 0 && ListRow[R][0] == NumberMark && long.TryParse(ListRow[R].Substring(1), out NextNumber))
                {
                    AddLine(Number, FirstRow, R);
                    Number = NextNumber;
                    FirstRow = R + 1;
                }
            }

            AddLine(Number, FirstRow, ListRow.Count);
        }

        private void AddLine(long Number, int FirstRow, int EndRow)
        {
            if (Number < 0)
            {
                return;
            }

            StringBuilder Text = new StringBuilder();
            for (int R = FirstRow; R < EndRow; ++R)
            {
                if (ListRow[R].StartsWith(CommentMark))
                {
                    continue;
                }

                if (Text.Length > 0)
                {
                    Text.Append(RowEnd);
                }

                Text.Append(GetRow(R));
            }

            ListLine.Add(new StoryTextLine(Number, FirstRow, EndRow, Text.ToString().TrimEnd(RowEnd).Replace(LineBreakCode, "\n")));
        }

        private string GetRow(int RowIndex)
        {
            return ListRow[RowIndex].Replace(LineEnd.ToString(), string.Empty);
        }

        /// <summary>
        /// Writes a line again over the rows it had, its breaks as the file writes them. The comments of the file stay; a letter the file cannot hold becomes the
        /// nearest it has.
        /// </summary>
        public void SetText(int LineIndex, string Text)
        {
            Text = ShiftJis.GetString(ShiftJis.GetBytes(Text));
            StoryTextLine OldLine = ListLine[LineIndex];
            int TextRow = -1;
            bool HasBreakCode = false;
            for (int R = OldLine.EndRow - 1; R >= OldLine.FirstRow; --R)
            {
                // Empty rows after the text are only room before the next line.
                if (ListRow[R].StartsWith(CommentMark) || (TextRow < 0 && GetRow(R).Length == 0))
                {
                    continue;
                }

                HasBreakCode = HasBreakCode || ListRow[R].Contains(LineBreakCode);
                TextRow = R;
                ListRow.RemoveAt(R);
            }

            if (TextRow < 0)
            {
                TextRow = OldLine.FirstRow;
            }

            if (HasBreakCode)
            {
                ListRow.Insert(TextRow, GetWrittenRow(Text.Replace("\n", LineBreakCode)));
            }
            else if (Text.Length > 0)
            {
                string[] ArrayRow = Text.Split(RowEnd);
                for (int R = ArrayRow.Length - 1; R >= 0; --R)
                {
                    ListRow.Insert(TextRow, GetWrittenRow(ArrayRow[R]));
                }
            }

            ReadLines();
        }

        /// <summary>
        /// A row cannot start as a comment or as a number do.
        /// </summary>
        private static string GetWrittenRow(string Row)
        {
            while (Row.StartsWith(CommentMark) || Row.StartsWith(NumberMark))
            {
                Row = Row.Substring(1);
            }

            return Row + LineEnd;
        }

        public void Save()
        {
            File.WriteAllBytes(FilePath, ShiftJis.GetBytes(string.Join(RowEnd, ListRow)));
        }
    }
}
