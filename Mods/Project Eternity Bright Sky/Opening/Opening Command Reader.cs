using System.Text;
using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Reads the commands of opening.scr and of the opening's cfgs (CScript::Step, OPAnalyz): a word, then its values, a comma or blanks between
    /// them, across lines. A comment runs from // to the end of its line; the Shift-JIS blank (0x81 0x40) counts as one. ON is 1, OFF is 0.
    /// </summary>
    public static class OpeningCommandReader
    {
        private const string OnValue = "ON";
        private const string OffValue = "OFF";
        private const char WideBlankFirst = (char)0x81;
        private const char WideBlankSecond = (char)0x40;
        private const char Quote = '"';

        public static List<OpeningCommand> Read(byte[] ArrayFile)
        {
            List<OpeningCommand> ListCommand = new List<OpeningCommand>();
            string FileText = LatinText.Encoding.GetString(ArrayFile);
            string CommandName = string.Empty;
            string CommandText = string.Empty;
            List<float> ListValue = new List<float>();
            int Position = 0;

            while (Position < FileText.Length)
            {
                char Letter = FileText[Position];
                if (Letter == '/' && Position + 1 < FileText.Length && FileText[Position + 1] == '/')
                {
                    Position = SkipLine(FileText, Position);
                }
                else if (Letter == WideBlankFirst && Position + 1 < FileText.Length && FileText[Position + 1] == WideBlankSecond)
                {
                    Position += 2;
                }
                else if (Letter == Quote)
                {
                    int End = FileText.IndexOf(Quote, Position + 1);
                    if (End < 0)
                    {
                        break;
                    }

                    CommandText = FileText.Substring(Position + 1, End - Position - 1);
                    Position = End + 1;
                }
                else if (IsWordLetter(Letter) && !char.IsDigit(Letter))
                {
                    int Start = Position;
                    while (Position < FileText.Length && IsWordLetter(FileText[Position]))
                    {
                        ++Position;
                    }

                    string Word = FileText.Substring(Start, Position - Start);
                    if (Word == OnValue)
                    {
                        ListValue.Add(1f);
                    }
                    else if (Word == OffValue)
                    {
                        ListValue.Add(0f);
                    }
                    else
                    {
                        AddCommand(ListCommand, CommandName, CommandText, ListValue);
                        CommandName = Word;
                        CommandText = string.Empty;
                    }
                }
                else if (Letter == '-' || Letter == '.' || char.IsDigit(Letter))
                {
                    int Start = Position;
                    ++Position;
                    while (Position < FileText.Length && (FileText[Position] == '.' || char.IsDigit(FileText[Position])))
                    {
                        ++Position;
                    }

                    float Value;
                    float.TryParse(FileText.Substring(Start, Position - Start), NumberStyles.Float, CultureInfo.InvariantCulture, out Value);
                    ListValue.Add(Value);
                }
                else
                {
                    ++Position;
                }
            }

            AddCommand(ListCommand, CommandName, CommandText, ListValue);
            return ListCommand;
        }

        private static void AddCommand(List<OpeningCommand> ListCommand, string CommandName, string CommandText, List<float> ListValue)
        {
            if (CommandName.Length > 0)
            {
                ListCommand.Add(new OpeningCommand(CommandName, CommandText, ListValue.ToArray()));
            }

            ListValue.Clear();
        }

        private static int SkipLine(string FileText, int Position)
        {
            while (Position < FileText.Length && FileText[Position] != '\n' && FileText[Position] != '\r')
            {
                ++Position;
            }

            return Position;
        }

        private static bool IsWordLetter(char Letter)
        {
            return Letter == '_' || (Letter >= 'A' && Letter <= 'Z') || (Letter >= 'a' && Letter <= 'z') || char.IsDigit(Letter);
        }
    }
}
