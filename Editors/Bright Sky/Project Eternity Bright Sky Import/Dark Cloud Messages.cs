using System;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// A message file of the game (.mes): a count, a table of (message id, offset) pairs, then the messages as 16-bit letter codes.
    /// Letters are negative codes into the font's letter grid. Control codes (colours, values, waits) are left out of the decoded text, but
    /// for the characters' names, written as CharacterNameTag.
    /// </summary>
    public class DarkCloudMessages
    {
        public const char NoLetter = '\0';

        private const int CodeNewLine = -0x100;
        private const int CodeEnd = -0xFF;
        private const int CodeSpace = -0xFE;
        private const int FirstGridCode = -0x2DF;
        private const string GridLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz'=\"!?#&+-*/%()@|<>{}[]:,.$0123456789";
        private const string ExtraLetters = "œ¡¿ÄÇÈÉÖÜßàáâäçèéêëìíîïñòóôöùúûüÚÁŒÓ";
        private const int FirstExtraCode = -0x287;
        private const string LateExtraLetters = "ÀÂÏÍÌÎÙÛËÊÒÔÑ";
        private const int FirstLateExtraCode = -0x260;


        /// <summary>
        /// ClsMes writes the name of character 0 to 5 for these codes.
        /// </summary>
        private const int FirstCharacterNameCode = -0x506;

        private readonly Dictionary<int, string> DicMessage;

        public DarkCloudMessages(byte[] ArrayData)
        {
            DicMessage = new Dictionary<int, string>();

            if (ArrayData.Length < 4)
            {
                return;
            }

            int MessageCount = BitConverter.ToInt16(ArrayData, 0);

            for (int M = 0; M < MessageCount; ++M)
            {
                int EntryOffset = 4 + M * 4;
                if (EntryOffset + 4 > ArrayData.Length)
                {
                    break;
                }

                int MessageID = BitConverter.ToInt16(ArrayData, EntryOffset);
                int TextOffset = (1 + MessageCount + BitConverter.ToUInt16(ArrayData, EntryOffset + 2)) * 2;

                DicMessage[MessageID] = DecodeText(ArrayData, TextOffset);
            }
        }

        /// <summary>
        /// The text of the message, with line breaks as '\n', or an empty string when the file has no such message.
        /// </summary>
        public string GetMessage(int MessageID)
        {
            string Message;
            if (DicMessage.TryGetValue(MessageID, out Message))
            {
                return Message;
            }

            return string.Empty;
        }

        private static string DecodeText(byte[] ArrayData, int TextOffset)
        {
            StringBuilder Text = new StringBuilder();

            //A message the file does not end stops at the end of the file.
            for (int Offset = TextOffset; Offset + 2 <= ArrayData.Length; Offset += 2)
            {
                int Code = BitConverter.ToInt16(ArrayData, Offset);

                if (Code == CodeEnd)
                {
                    break;
                }

                if (Code == CodeSpace)
                {
                    Text.Append(' ');
                }
                else if (Code == CodeNewLine)
                {
                    Text.Append('\n');
                }
                else if (Code >= FirstCharacterNameCode && Code < FirstCharacterNameCode + DarkCloudCharacters.CharacterCount)
                {
                    Text.Append(CharacterNameTag.GetTag(DarkCloudCharacters.GetName(Code - FirstCharacterNameCode)));
                }
                else if (GetLetter(Code) != NoLetter)
                {
                    Text.Append(GetLetter(Code));
                }
            }

            return Text.ToString();
        }

        /// <summary>
        /// The letter a font code writes, or NoLetter for a code that is not a letter (an icon or a control code).
        /// </summary>
        public static char GetLetter(int Code)
        {
            if (Code >= FirstGridCode && Code < FirstGridCode + GridLetters.Length)
            {
                return GridLetters[Code - FirstGridCode];
            }

            if (Code >= FirstExtraCode && Code < FirstExtraCode + ExtraLetters.Length)
            {
                return ExtraLetters[Code - FirstExtraCode];
            }

            if (Code >= FirstLateExtraCode && Code < FirstLateExtraCode + LateExtraLetters.Length)
            {
                return LateExtraLetters[Code - FirstLateExtraCode];
            }

            return NoLetter;
        }
    }
}
