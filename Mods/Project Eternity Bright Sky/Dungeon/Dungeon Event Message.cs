using System.Text;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A message of a dungeon's event script, decoded into pages of lines. Letters are negative codes into the font's letter grid (gametext.cpp);
    /// -0xFE is a space, -0x100 a new line, -0xFD a new page. The highlight colour marks its line; an icon (such as -0x2F7, the square button)
    /// is written as its font character (GaijiFont.GetIconLetter); the other control codes (colours, waits) are left out. -749 (-0x2ED)
    /// writes the value _MES_MAKE gave, an item's number plus 100, as the item's name (ValueText); -0x506 to -0x501 write the names of
    /// Toan to Osmond (ArrayCharacterName).
    /// </summary>
    public class DungeonEventMessage
    {
        private const int CodeNewLine = -0x100;
        private const int CodeSpace = -0xFE;
        private const int CodePage = -0xFD;
        private const int CodeHighlight = -0x301;
        private const int CodeDefaultColor = -0x400;
        private const int ColorCodeCount = 15;
        private const int CodeItemValue = -0x2ED;

        /// <summary>
        /// MakeMesWinTbl: 256 codes that move what follows to the right by their distance from the first, and 256 that set the width of the
        /// spaces up to the end of the line in the same way.
        /// </summary>
        private const int FirstShiftCode = -0x700;
        private const int FirstSpaceWidthCode = -0x800;
        private const int ShiftCodeCount = 0x100;
        private const int NoSpaceWidth = -1;
        private const int FirstCharacterNameCode = -0x506;
        private const int CharacterNameCodeCount = 6;
        private const int FirstGridCode = -0x2DF;
        private const string GridLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz'=\"!?#&+-*/%()@|<>{}[]:,.$0123456789";

        public readonly List<List<DungeonEventLine>> ListPage;

        public DungeonEventMessage(short[] ArrayCode)
            : this(ArrayCode, string.Empty, new string[0])
        {
        }

        public DungeonEventMessage(short[] ArrayCode, string ValueText, string[] ArrayCharacterName)
        {
            ListPage = new List<List<DungeonEventLine>>();
            List<DungeonEventLine> ActivePage = new List<DungeonEventLine>();
            StringBuilder ActiveLine = new StringBuilder();
            StringBuilder MarkedLine = new StringBuilder();
            string LineColor = string.Empty;
            int SpaceWidth = NoSpaceWidth;
            bool IsHighlighted = false;

            foreach (short Code in ArrayCode)
            {
                if (Code == CodeNewLine || Code == CodePage)
                {
                    ActivePage.Add(new DungeonEventLine(ActiveLine.ToString(), MarkedLine.ToString(), IsHighlighted));
                    ActiveLine.Clear();
                    MarkedLine = new StringBuilder(LineColor);
                    SpaceWidth = NoSpaceWidth;
                    IsHighlighted = false;

                    if (Code == CodePage)
                    {
                        ListPage.Add(ActivePage);
                        ActivePage = new List<DungeonEventLine>();
                    }
                }
                else if (Code == CodeSpace)
                {
                    ActiveLine.Append(' ');
                    if (SpaceWidth == NoSpaceWidth)
                    {
                        MarkedLine.Append(' ');
                    }
                    else
                    {
                        MarkedLine.Append(GaijiFont.GetShiftLetter(SpaceWidth));
                    }
                }
                else if (Code >= FirstShiftCode && Code < FirstShiftCode + ShiftCodeCount)
                {
                    MarkedLine.Append(GaijiFont.GetShiftLetter(Code - FirstShiftCode));
                }
                else if (Code >= FirstSpaceWidthCode && Code < FirstSpaceWidthCode + ShiftCodeCount)
                {
                    SpaceWidth = Code - FirstSpaceWidthCode;
                }
                else if (Code >= CodeDefaultColor && Code < CodeDefaultColor + ColorCodeCount)
                {
                    LineColor = GetColorText(Code);
                    MarkedLine.Append(LineColor);
                }
                else if (Code == CodeItemValue)
                {
                    ActiveLine.Append(ValueText);
                    MarkedLine.Append(ValueText);
                }
                else if (Code >= FirstCharacterNameCode && Code < FirstCharacterNameCode + CharacterNameCodeCount)
                {
                    if (Code - FirstCharacterNameCode < ArrayCharacterName.Length)
                    {
                        ActiveLine.Append(ArrayCharacterName[Code - FirstCharacterNameCode]);
                        MarkedLine.Append(ArrayCharacterName[Code - FirstCharacterNameCode]);
                    }
                }
                else if (Code == CodeHighlight)
                {
                    IsHighlighted = true;
                }
                else if (Code >= FirstGridCode && Code < FirstGridCode + GridLetters.Length)
                {
                    ActiveLine.Append(GridLetters[Code - FirstGridCode]);
                    MarkedLine.Append(GridLetters[Code - FirstGridCode]);
                }
                else if (GaijiFont.IsIconCode(Code))
                {
                    ActiveLine.Append(GaijiFont.GetIconLetter(Code));
                    MarkedLine.Append(GaijiFont.GetIconLetter(Code));
                }
            }

            ActivePage.Add(new DungeonEventLine(ActiveLine.ToString(), MarkedLine.ToString(), IsHighlighted));
            ListPage.Add(ActivePage);
        }

        /// <summary>
        /// A message's pages as texts, their colour codes (-0x400 the window's own, then one more than their entry of FontColorTbl) written as
        /// GaijiFont's marks. A colour goes on until the next, over the lines and the pages.
        /// </summary>
        public static List<string> GetColoredPages(short[] ArrayCode)
        {
            List<string> ListText = new List<string>();
            StringBuilder ActiveText = new StringBuilder();
            string ColorText = string.Empty;
            foreach (short Code in ArrayCode)
            {
                if (Code == CodePage)
                {
                    ListText.Add(ActiveText.ToString());
                    ActiveText = new StringBuilder(ColorText);
                }
                else if (Code == CodeNewLine)
                {
                    ActiveText.Append('\n');
                }
                else if (Code == CodeSpace)
                {
                    ActiveText.Append(' ');
                }
                else if (Code >= CodeDefaultColor && Code < CodeDefaultColor + ColorCodeCount)
                {
                    ColorText = GetColorText(Code);
                    ActiveText.Append(ColorText);
                }
                else if (Code >= FirstGridCode && Code < FirstGridCode + GridLetters.Length)
                {
                    ActiveText.Append(GridLetters[Code - FirstGridCode]);
                }
                else if (GaijiFont.IsIconCode(Code))
                {
                    ActiveText.Append(GaijiFont.GetIconLetter(Code));
                }
            }

            ListText.Add(ActiveText.ToString());
            return ListText;
        }

        private static string GetColorText(int Code)
        {
            if (Code == CodeDefaultColor)
            {
                return GaijiFont.GetColorMark(GaijiFont.DefaultColor);
            }

            return GaijiFont.GetColorMark(Code - CodeDefaultColor + 1);
        }

        /// <summary>
        /// The code of a letter of the message font's grid; a space for any other letter.
        /// </summary>
        public static short GetLetterCode(char Letter)
        {
            int Place = GridLetters.IndexOf(Letter);
            if (Place < 0)
            {
                return CodeSpace;
            }

            return (short)(FirstGridCode + Place);
        }

        /// <summary>
        /// The letters of a page, which the window types one by one.
        /// </summary>
        public int GetLetterCount(int Page)
        {
            int LetterCount = 0;
            foreach (DungeonEventLine ActiveLine in ListPage[Page])
            {
                LetterCount += ActiveLine.Text.Length;
            }

            return LetterCount;
        }
    }
}
