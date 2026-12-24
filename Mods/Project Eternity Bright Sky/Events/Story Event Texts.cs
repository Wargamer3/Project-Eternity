using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The lines of a story event (_LOAD_MES, GetBuffMesIdPtr): each starts with a "@number" line and goes on to the next one, the lines that start
    /// with // left out; the last mark, all nines, only closes the file, in some with more digits than an int holds. Some scenes name a file the game
    /// does not have, and say their lines from their script.
    /// </summary>
    public class StoryEventTexts
    {
        private const string CommentMark = "//";
        private const char NumberMark = '@';

        /// <summary>
        /// PreMesMake: the files of the villagers' talks write a line break as a backslash and an n.
        /// </summary>
        private const string LineBreakCode = "\\n";

        private readonly Dictionary<long, string> DicTextByNumber;

        public StoryEventTexts(string TextPath)
        {
            DicTextByNumber = new Dictionary<long, string>();
            if (!File.Exists(TextPath))
            {
                return;
            }

            Read(CodePagesEncodingProvider.Instance.GetEncoding(932).GetString(File.ReadAllBytes(TextPath)));
        }

        private void Read(string FileText)
        {
            long Number = -1;
            StringBuilder Text = new StringBuilder();
            string[] ArrayLine = FileText.Replace("\r", string.Empty).Split('\n');
            for (int L = 0; L < ArrayLine.Length; ++L)
            {
                if (ArrayLine[L].StartsWith(CommentMark))
                {
                    continue;
                }

                long NextNumber;
                if (ArrayLine[L].Length > 0 && ArrayLine[L][0] == NumberMark && long.TryParse(ArrayLine[L].Substring(1), out NextNumber))
                {
                    AddText(Number, Text);
                    Number = NextNumber;
                    continue;
                }

                if (Text.Length > 0)
                {
                    Text.Append('\n');
                }

                Text.Append(ArrayLine[L]);
            }

            AddText(Number, Text);
        }

        private void AddText(long Number, StringBuilder Text)
        {
            if (Number >= 0 && !DicTextByNumber.ContainsKey(Number))
            {
                DicTextByNumber.Add(Number, Text.ToString().TrimEnd('\n').Replace(LineBreakCode, "\n"));
            }

            Text.Clear();
        }

        /// <summary>
        /// The text of a number, or the empty text when the event has none.
        /// </summary>
        public string GetText(int Number)
        {
            string Text;
            if (DicTextByNumber.TryGetValue(Number, out Text))
            {
                return Text;
            }

            return string.Empty;
        }
    }
}
