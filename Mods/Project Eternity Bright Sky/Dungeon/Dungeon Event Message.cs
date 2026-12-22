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
        private const int CodeItemValue = -0x2ED;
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
            bool IsHighlighted = false;

            foreach (short Code in ArrayCode)
            {
                if (Code == CodeNewLine || Code == CodePage)
                {
                    ActivePage.Add(new DungeonEventLine(ActiveLine.ToString(), IsHighlighted));
                    ActiveLine.Clear();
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
                }
                else if (Code == CodeItemValue)
                {
                    ActiveLine.Append(ValueText);
                }
                else if (Code >= FirstCharacterNameCode && Code < FirstCharacterNameCode + CharacterNameCodeCount)
                {
                    if (Code - FirstCharacterNameCode < ArrayCharacterName.Length)
                    {
                        ActiveLine.Append(ArrayCharacterName[Code - FirstCharacterNameCode]);
                    }
                }
                else if (Code == CodeHighlight)
                {
                    IsHighlighted = true;
                }
                else if (Code >= FirstGridCode && Code < FirstGridCode + GridLetters.Length)
                {
                    ActiveLine.Append(GridLetters[Code - FirstGridCode]);
                }
                else if (GaijiFont.IsIconCode(Code))
                {
                    ActiveLine.Append(GaijiFont.GetIconLetter(Code));
                }
            }

            ActivePage.Add(new DungeonEventLine(ActiveLine.ToString(), IsHighlighted));
            ListPage.Add(ActivePage);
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
