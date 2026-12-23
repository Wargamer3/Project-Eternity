using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The messages the menus show: allmenu.mes, and system_1.mes for the names the game keeps apart (the weapons' abilities). A message comes as its
    /// lines, with the name and the number the game writes in it.
    /// </summary>
    public class MenuMessages
    {
        public const int NoMessage = 0;

        /// <summary>
        /// The dungeon menu's help window shows four lines (CommonMenuMes2).
        /// </summary>
        public const int HelpRows = 4;

        /// <summary>
        /// The widest line of the game's descriptions, 25 letters. They keep the game's own line breaks: only a longer line breaks again.
        /// </summary>
        public const int HelpWidth = 25 * 11;

        /// <summary>
        /// ClsMes's name 0 (0xFBFE), and its numbers 0 and 1 (0xFBFA, 0xFBF9).
        /// </summary>
        private const short NameValueCode = -0x402;
        private const short LevelValueCode = -0x406;
        private const short SecondValueCode = -0x407;

        /// <summary>
        /// The small weapon picture before the news of a change, which would cover their first letter.
        /// </summary>
        private const short WeaponPictureCode = -0x2EE;

        /// <summary>
        /// The name of the ability of bit 1 is the system message 70.
        /// </summary>
        private const int FirstAbilityMessage = 69;

        /// <summary>
        /// Without them the questions and warnings are empty windows.
        /// </summary>
        public byte[] ArrayMenuMessage;
        public byte[] ArraySystemMessage;

        public MenuMessages(byte[] ArrayMenuMessage, byte[] ArraySystemMessage)
        {
            this.ArrayMenuMessage = ArrayMenuMessage;
            this.ArraySystemMessage = ArraySystemMessage;
        }

        public List<string> GetLines(int Message)
        {
            return ReadLines(ArrayMenuMessage, Message, string.Empty, string.Empty, string.Empty);
        }

        public List<string> GetLines(int Message, string Name, string Value)
        {
            return ReadLines(ArrayMenuMessage, Message, Name, Value, string.Empty);
        }

        public List<string> GetLines(int Message, string Name, string Value, string SecondValue)
        {
            return ReadLines(ArrayMenuMessage, Message, Name, Value, SecondValue);
        }

        /// <summary>
        /// The name of an ability by its bit in Weapon.WeaponAbilities (1 to 13).
        /// </summary>
        public string GetAbilityName(int Bit)
        {
            List<string> ListLine = ReadLines(ArraySystemMessage, FirstAbilityMessage + Bit, string.Empty, string.Empty, string.Empty);
            if (ListLine.Count == 0)
            {
                return string.Empty;
            }

            return ListLine[0].Trim();
        }

        /// <summary>
        /// The help of a weapon or an attachment, as the game writes it: its name between quotes, with its level or value after a plus, then its
        /// description.
        /// </summary>
        public static List<string> GetDescriptionLines(BrightSkyInterface Interface, string Name, int Value, string Description)
        {
            string Title = "\"" + GetValueName(Name, Value) + "\"";
            List<string> ListLine = new List<string>();
            ListLine.Add(Title);
            foreach (string DescriptionLine in Interface.GetDescriptionLines(Description, HelpWidth, GaijiFont.MenuStyle))
            {
                if (ListLine.Count < HelpRows)
                {
                    ListLine.Add(DescriptionLine);
                }
            }

            return ListLine;
        }

        public static string GetValueName(string Name, int Value)
        {
            if (Value > 0)
            {
                return Name + "+" + Value;
            }

            return Name;
        }

        private static List<string> ReadLines(byte[] ArrayMessage, int Message, string Name, string Value, string SecondValue)
        {
            List<string> ListLine = new List<string>();
            if (ArrayMessage == null)
            {
                return ListLine;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayMessage, 0, Message);
            if (ArrayCode == null)
            {
                return ListLine;
            }

            List<short> ListCode = new List<short>();
            foreach (short ActiveCode in ArrayCode)
            {
                switch (ActiveCode)
                {
                    case NameValueCode:
                        AddLetters(ListCode, Name);
                        break;

                    case LevelValueCode:
                        AddLetters(ListCode, Value);
                        break;

                    case SecondValueCode:
                        AddLetters(ListCode, SecondValue);
                        break;

                    case WeaponPictureCode:
                        break;

                    default:
                        ListCode.Add(ActiveCode);
                        break;
                }
            }

            DungeonEventMessage ReadMessage = new DungeonEventMessage(ListCode.ToArray());
            if (ReadMessage.ListPage.Count == 0)
            {
                return ListLine;
            }

            foreach (DungeonEventLine ActiveLine in ReadMessage.ListPage[0])
            {
                ListLine.Add(ActiveLine.MarkedText);
            }

            return ListLine;
        }

        private static void AddLetters(List<short> ListCode, string Text)
        {
            foreach (char Letter in Text)
            {
                ListCode.Add(DungeonEventMessage.GetLetterCode(Letter));
            }
        }
    }
}
