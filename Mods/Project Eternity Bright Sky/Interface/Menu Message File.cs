using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A message file (.mes) as the game keeps it, read by GetTextLineDataTop: the count of entries and the low half of the file's size, then each
    /// entry's message number and the word where its text starts after the table, then the texts as 16-bit codes. A code below 0xF000 is a glyph of the
    /// message font, 0xFF00 starts a new line, 0xFF02 is a space and 0xFF01 ends the text; the others put values or pictures in it.
    /// </summary>
    public class MenuMessageFile
    {
        public const int GlyphLimit = 0xF000;
        public const int NewLineCode = 0xFF00;
        public const int EndCode = 0xFF01;
        public const int SpaceCode = 0xFF02;
        public const int NameCode = 0xFAF9;
        public const int SecondNameCode = 0xFAF8;
        public const int NumberCode = 0xFBFA;
        public const int SecondNumberCode = 0xFBF9;

        private const int HeaderWordCount = 2;
        private const char CodeStart = '{';
        private const char CodeEnd = '}';

        /// <summary>
        /// How an edited text writes the codes that put a name or a number in it; any other code is written by its number, such as {FD2E}.
        /// </summary>
        private static readonly int[] ArrayNamedCode = { NameCode, SecondNameCode, NumberCode, SecondNumberCode };
        private static readonly string[] ArrayCodeName = { "name", "name 2", "number", "number 2" };

        /// <summary>
        /// The codes between the table and the first text.
        /// </summary>
        private readonly List<int> ListLeadingCode;

        public readonly List<int> ListNumber;

        /// <summary>
        /// The codes of each entry's text, up to the next one's: its end code and what follows are there too.
        /// </summary>
        public readonly List<List<int>> ListText;

        public MenuMessageFile(byte[] ArrayData)
        {
            ListLeadingCode = new List<int>();
            ListNumber = new List<int>();
            ListText = new List<List<int>>();
            int WordCount = ArrayData.Length / 2;
            if (WordCount < 1)
            {
                return;
            }

            int EntryCount = GetWord(ArrayData, 0);
            List<int> ListStart = new List<int>();
            for (int E = 0; E < EntryCount && 3 + E * 2 < WordCount; ++E)
            {
                ListNumber.Add(GetWord(ArrayData, 2 + E * 2));
                ListStart.Add(1 + EntryCount + GetWord(ArrayData, 3 + E * 2));
            }

            List<int> ListSortedStart = new List<int>(ListStart);
            ListSortedStart.Add(WordCount);
            ListSortedStart.Sort();
            for (int W = HeaderWordCount + EntryCount * 2; W < ListSortedStart[0]; ++W)
            {
                ListLeadingCode.Add(GetWord(ArrayData, W));
            }

            foreach (int TextStart in ListStart)
            {
                int NextIndex = ListSortedStart.BinarySearch(TextStart);
                while (NextIndex < ListSortedStart.Count - 1 && ListSortedStart[NextIndex] == TextStart)
                {
                    ++NextIndex;
                }

                List<int> ListCode = new List<int>();
                for (int W = TextStart; W < ListSortedStart[NextIndex] && W < WordCount; ++W)
                {
                    ListCode.Add(GetWord(ArrayData, W));
                }

                ListText.Add(ListCode);
            }
        }

        private static int GetWord(byte[] ArrayData, int WordIndex)
        {
            return BitConverter.ToUInt16(ArrayData, WordIndex * 2);
        }

        public bool HasMessage(int MessageNumber)
        {
            return ListNumber.Contains(MessageNumber);
        }

        /// <summary>
        /// The text of a message as it is edited, or the empty text when the file has no such message.
        /// </summary>
        public string GetText(int MessageNumber, MessageGlyphTable Glyphs)
        {
            int EntryIndex = ListNumber.IndexOf(MessageNumber);
            if (EntryIndex < 0)
            {
                return string.Empty;
            }

            StringBuilder Text = new StringBuilder();
            foreach (int ActiveCode in ListText[EntryIndex])
            {
                if (ActiveCode == EndCode)
                {
                    break;
                }

                if (ActiveCode < GlyphLimit)
                {
                    Text.Append(Glyphs.GetGlyphText(ActiveCode));
                }
                else if (ActiveCode == NewLineCode)
                {
                    Text.Append('\n');
                }
                else if (ActiveCode == SpaceCode)
                {
                    Text.Append(' ');
                }
                else
                {
                    Text.Append(CodeStart + GetCodeName(ActiveCode) + CodeEnd);
                }
            }

            return Text.ToString();
        }

        /// <summary>
        /// Writes the text of a message the file has. A letter the font lacks is left out; what follows the text's end is kept.
        /// </summary>
        public void SetText(int MessageNumber, string Text, MessageGlyphTable Glyphs)
        {
            int EntryIndex = ListNumber.IndexOf(MessageNumber);
            if (EntryIndex < 0)
            {
                return;
            }

            List<int> ListCode = ListText[EntryIndex];
            int EndIndex = ListCode.IndexOf(EndCode);
            ListCode.RemoveRange(0, EndIndex);
            ListCode.InsertRange(0, GetCodes(Text, Glyphs));
        }

        private static List<int> GetCodes(string Text, MessageGlyphTable Glyphs)
        {
            List<int> ListCode = new List<int>();
            for (int C = 0; C < Text.Length; ++C)
            {
                if (Text[C] == '\n')
                {
                    ListCode.Add(NewLineCode);
                    continue;
                }

                if (Text[C] == ' ')
                {
                    ListCode.Add(SpaceCode);
                    continue;
                }

                if (Text[C] == CodeStart)
                {
                    int NameEnd = Text.IndexOf(CodeEnd, C);
                    int NamedCode = 0;
                    if (NameEnd > C)
                    {
                        NamedCode = GetNamedCode(Text.Substring(C + 1, NameEnd - C - 1));
                    }

                    if (NamedCode >= GlyphLimit && NamedCode != EndCode)
                    {
                        ListCode.Add(NamedCode);
                        C = NameEnd;
                        continue;
                    }
                }

                int Glyph = Glyphs.GetGlyph(Text[C]);
                if (Glyph != MessageGlyphTable.NoGlyph)
                {
                    ListCode.Add(Glyph);
                }
            }

            return ListCode;
        }

        private static string GetCodeName(int Code)
        {
            int NameIndex = Array.IndexOf(ArrayNamedCode, Code);
            if (NameIndex >= 0)
            {
                return ArrayCodeName[NameIndex];
            }

            return Code.ToString("X4");
        }

        /// <summary>
        /// 0 for a name that is none of the codes'.
        /// </summary>
        private static int GetNamedCode(string CodeName)
        {
            int NameIndex = Array.IndexOf(ArrayCodeName, CodeName);
            if (NameIndex >= 0)
            {
                return ArrayNamedCode[NameIndex];
            }

            int Code;
            if (CodeName.Length == 4 && int.TryParse(CodeName, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out Code))
            {
                return Code;
            }

            return 0;
        }

        public void Save(string FilePath)
        {
            List<int> ListWord = new List<int>();
            int TextStart = HeaderWordCount + ListNumber.Count * 2 + ListLeadingCode.Count;
            int FileWordCount = TextStart;
            foreach (List<int> ActiveText in ListText)
            {
                FileWordCount += ActiveText.Count;
            }

            ListWord.Add(ListNumber.Count);
            ListWord.Add(FileWordCount * 2);
            for (int E = 0; E < ListNumber.Count; ++E)
            {
                ListWord.Add(ListNumber[E]);
                ListWord.Add(TextStart - 1 - ListNumber.Count);
                TextStart += ListText[E].Count;
            }

            ListWord.AddRange(ListLeadingCode);
            foreach (List<int> ActiveText in ListText)
            {
                ListWord.AddRange(ActiveText);
            }

            byte[] ArrayData = new byte[ListWord.Count * 2];
            for (int W = 0; W < ListWord.Count; ++W)
            {
                ArrayData[W * 2] = (byte)ListWord[W];
                ArrayData[W * 2 + 1] = (byte)(ListWord[W] >> 8);
            }

            File.WriteAllBytes(FilePath, ArrayData);
        }
    }
}
