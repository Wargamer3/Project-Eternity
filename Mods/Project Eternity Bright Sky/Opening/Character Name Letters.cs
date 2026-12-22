using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The letters of a character's name as the name board holds them (CSaveData's names): a code per letter from 0xA2, its cell on the
    /// alphabet picture, 0 past the name's end. A name goes to the messages as plain text (NameRegistCodeJtoE).
    /// </summary>
    public static class CharacterNameLetters
    {
        public const int NameLength = 10;
        public const int NoLetter = 0;
        public const int FirstCode = 0xA2;
        public const int BlankCode = 0xE6;

        /// <summary>
        /// The alphabet picture's cells in reading order.
        /// </summary>
        public const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz'=\"!?#&+-*/%~()@ |<>{}\u300C\u300D\u300E\u300F[]0123456789\u00B7.\u3002:,.$";

        /// <summary>
        /// The text of a name's codes up to its first empty one, without the blanks at its end.
        /// </summary>
        public static string GetText(int[] ArrayCode)
        {
            StringBuilder Text = new StringBuilder();
            for (int C = 0; C < ArrayCode.Length && C < NameLength && ArrayCode[C] != NoLetter; ++C)
            {
                int Cell = ArrayCode[C] - FirstCode;
                if (Cell >= 0 && Cell < Letters.Length)
                {
                    Text.Append(Letters[Cell]);
                }
            }

            return Text.ToString().TrimEnd();
        }

        /// <summary>
        /// A name's text written as codes from the array's start, the rest emptied; its number of letters. A letter the picture lacks is blank.
        /// </summary>
        public static int SetText(int[] ArrayCode, string Text)
        {
            int Length = 0;
            while (Length < Text.Length && Length < NameLength)
            {
                int Cell = Letters.IndexOf(Text[Length]);
                ArrayCode[Length] = BlankCode;
                if (Cell >= 0)
                {
                    ArrayCode[Length] = Cell + FirstCode;
                }

                ++Length;
            }

            for (int C = Length; C < ArrayCode.Length; ++C)
            {
                ArrayCode[C] = NoLetter;
            }

            return Length;
        }
    }
}
