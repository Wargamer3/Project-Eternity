using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the game's menu tables (comdat.cfg, shopusa1.cfg...), a statement to each line. Its lines are written back as they were, comments too, but for
    /// those that are changed.
    /// </summary>
    public class DarkCloud2TableText
    {
        private const string LineEnd = "\r\n";

        public readonly string FilePath;
        private readonly Encoding ShiftJis;
        private readonly List<string> ListLine;

        /// <summary>
        /// A missing file is added to ListLoadError and has no line.
        /// </summary>
        public DarkCloud2TableText(string FilePath, List<string> ListLoadError)
        {
            this.FilePath = FilePath;
            ShiftJis = CodePagesEncodingProvider.Instance.GetEncoding(932);
            ListLine = new List<string>();
            if (!File.Exists(FilePath))
            {
                ListLoadError.Add("Missing " + FilePath);
                return;
            }

            ListLine.AddRange(ShiftJis.GetString(File.ReadAllBytes(FilePath)).Split(LineEnd));
        }

        public int LineCount
        {
            get
            {
                return ListLine.Count;
            }
        }

        /// <summary>
        /// The statement of a line, or null for a comment or an empty line.
        /// </summary>
        public GridMapStatement GetStatement(int LineIndex)
        {
            List<GridMapStatement> ListStatement = GridMapStatement.Split(ListLine[LineIndex]);
            if (ListStatement.Count == 0)
            {
                return null;
            }

            return ListStatement[0];
        }

        /// <summary>
        /// Writes a statement again: a tag and its arguments, those that are texts between quotation marks already. What is before it on its line stays.
        /// </summary>
        public void SetLine(int LineIndex, string Tag, List<string> ListArgument)
        {
            string OldLine = ListLine[LineIndex];
            string Indent = OldLine.Substring(0, OldLine.Length - OldLine.TrimStart().Length);
            ListLine[LineIndex] = Indent + GetLine(Tag, ListArgument);
        }

        /// <summary>
        /// Adds a statement on a line of its own, after as many tabulations as its block has.
        /// </summary>
        public void InsertLine(int LineIndex, int TabCount, string Tag, List<string> ListArgument)
        {
            ListLine.Insert(LineIndex, new string('\t', TabCount) + GetLine(Tag, ListArgument));
        }

        /// <summary>
        /// The line of the next statement of that tag from a line on, or -1.
        /// </summary>
        public int FindLine(int FirstLine, string Tag)
        {
            for (int L = FirstLine; L < ListLine.Count; ++L)
            {
                GridMapStatement ActiveStatement = GetStatement(L);
                if (ActiveStatement != null && ActiveStatement.Tag == Tag)
                {
                    return L;
                }
            }

            return -1;
        }

        public void RemoveLine(int LineIndex)
        {
            ListLine.RemoveAt(LineIndex);
        }

        private static string GetLine(string Tag, List<string> ListArgument)
        {
            if (ListArgument.Count == 0)
            {
                return Tag + ";";
            }

            return Tag + " " + string.Join(",", ListArgument) + ";";
        }

        /// <summary>
        /// The game's text has no way to write a quotation mark in a text.
        /// </summary>
        public static string Quote(string Text)
        {
            return "\"" + Text.Replace('"', '\'') + "\"";
        }

        public byte[] GetBytes()
        {
            return ShiftJis.GetBytes(string.Join(LineEnd, ListLine));
        }

        public void Save()
        {
            File.WriteAllBytes(FilePath, GetBytes());
        }
    }
}
