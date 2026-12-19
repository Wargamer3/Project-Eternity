using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The texts of a menu's message file as the game keeps it (allmenu.mes, read by GetTextLineDataTop): the count of entries, then each entry's
    /// message number and the word where its text starts after the table, then the texts as 16-bit codes. A code below 0xF000 is a glyph of the
    /// message font, 0xFF00 starts a new line, 0xFF02 is a space and 0xFF01 ends the text; of the codes that put values in the text, the item's
    /// name (0xFAF9) and a number (0xFBFA) keep their places (ActionCommandWindow.NamePlace and NumberPlace), the others are left out.
    /// </summary>
    public class MenuMessageBank
    {
        private const int GlyphLimit = 0xF000;
        private const int NewLineCode = 0xFF00;
        private const int EndCode = 0xFF01;
        private const int SpaceCode = 0xFF02;
        private const int NameCode = 0xFAF9;
        private const int NumberCode = 0xFBFA;

        private readonly Dictionary<int, string> DicTextByNumber;

        /// <summary>
        /// The texts of the message file at MessagePath, their glyphs read with Font. A missing file is added to ListLoadError.
        /// </summary>
        public MenuMessageBank(string MessagePath, MessageFont Font, List<string> ListLoadError)
        {
            DicTextByNumber = new Dictionary<int, string>();
            if (!File.Exists(MessagePath))
            {
                ListLoadError.Add("Missing " + MessagePath);
                return;
            }

            ReadMessages(File.ReadAllBytes(MessagePath), Font);
        }

        private void ReadMessages(byte[] ArrayData, MessageFont Font)
        {
            int WordCount = ArrayData.Length / 2;
            if (WordCount < 1)
            {
                return;
            }

            int EntryCount = GetWord(ArrayData, 0);
            for (int E = 0; E < EntryCount && 3 + E * 2 < WordCount; ++E)
            {
                int MessageNumber = GetWord(ArrayData, 2 + E * 2);
                int TextStart = 1 + EntryCount + GetWord(ArrayData, 3 + E * 2);
                if (!DicTextByNumber.ContainsKey(MessageNumber))
                {
                    DicTextByNumber.Add(MessageNumber, ReadText(ArrayData, TextStart, WordCount, Font));
                }
            }
        }

        private static string ReadText(byte[] ArrayData, int TextStart, int WordCount, MessageFont Font)
        {
            StringBuilder Text = new StringBuilder();
            for (int W = TextStart; W < WordCount; ++W)
            {
                int Code = GetWord(ArrayData, W);
                if (Code == EndCode)
                {
                    break;
                }

                if (Code < GlyphLimit)
                {
                    Text.Append(Font.GetGlyphText(Code));
                }
                else if (Code == NewLineCode)
                {
                    Text.Append('\n');
                }
                else if (Code == SpaceCode)
                {
                    Text.Append(' ');
                }
                else if (Code == NameCode)
                {
                    Text.Append(ActionCommandWindow.NamePlace);
                }
                else if (Code == NumberCode)
                {
                    Text.Append(ActionCommandWindow.NumberPlace);
                }
            }

            return Text.ToString();
        }

        private static int GetWord(byte[] ArrayData, int WordIndex)
        {
            return BitConverter.ToUInt16(ArrayData, WordIndex * 2);
        }

        /// <summary>
        /// The text of a message number, its lines split by '\n', or the empty text when the file has no such message.
        /// </summary>
        public string GetText(int MessageNumber)
        {
            string Text;
            if (DicTextByNumber.TryGetValue(MessageNumber, out Text))
            {
                return Text;
            }

            return string.Empty;
        }
    }
}
