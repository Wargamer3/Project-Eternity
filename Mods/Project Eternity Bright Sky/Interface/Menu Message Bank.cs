using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The texts of a menu's message file (allmenu.mes, a MenuMessageFile) as the menus show them; of the codes that put values in the text, the item's
    /// name (0xFAF9, 0xFBFE), a second name (0xFBFD) and two numbers (0xFBFA, 0xFBF9) keep their places (ActionCommandWindow.NamePlace and the others there),
    /// the rest is left out. The floors' messages also keep the keys of the buttons they name; the menus write theirs themselves.
    /// </summary>
    public class MenuMessageBank
    {
        private const int EventNameCode = 0xFBFE;
        private const int SecondNameCode = 0xFBFD;
        private const int ThirdNameCode = 0xFAF7;
        private const int EventThirdNameCode = 0xFBFC;
        private const int ThirdNumberCode = 0xFBF8;
        private const int NoticeCode = 0xFD1A;

        private readonly Dictionary<int, string> DicTextByNumber;
        private readonly bool IsButtonNamed;

        /// <summary>
        /// The messages that start with the exclamation mark of the game's advice, which their texts leave out.
        /// </summary>
        private readonly List<int> ListNoticeNumber;

        /// <summary>
        /// The texts of the message file at MessagePath, their glyphs read with Font. A missing file is added to ListLoadError.
        /// </summary>
        public MenuMessageBank(string MessagePath, MessageFont Font, bool IsButtonNamed, List<string> ListLoadError)
        {
            this.IsButtonNamed = IsButtonNamed;
            DicTextByNumber = new Dictionary<int, string>();
            ListNoticeNumber = new List<int>();
            if (!File.Exists(MessagePath))
            {
                ListLoadError.Add("Missing " + MessagePath);
                return;
            }

            MenuMessageFile Messages = new MenuMessageFile(File.ReadAllBytes(MessagePath));
            for (int E = 0; E < Messages.ListNumber.Count; ++E)
            {
                int MessageNumber = Messages.ListNumber[E];
                List<int> ListCode = Messages.ListText[E];
                if (!DicTextByNumber.ContainsKey(MessageNumber))
                {
                    DicTextByNumber.Add(MessageNumber, ReadText(ListCode, Font));
                    if (ListCode.Count > 0 && ListCode[0] == NoticeCode)
                    {
                        ListNoticeNumber.Add(MessageNumber);
                    }
                }
            }
        }

        private string ReadText(List<int> ListCode, MessageFont Font)
        {
            StringBuilder Text = new StringBuilder();
            bool IsAfterButton = false;
            foreach (int Code in ListCode)
            {
                if (Code == MenuMessageFile.EndCode)
                {
                    break;
                }

                string ButtonKey = string.Empty;
                if (IsButtonNamed)
                {
                    ButtonKey = ButtonKeys.GetKey(Code);
                }

                if (ButtonKey != string.Empty)
                {
                    AddSpaceAfterWord(Text);
                    Text.Append(ButtonKey);
                    IsAfterButton = true;
                    continue;
                }

                if (Code < MenuMessageFile.GlyphLimit)
                {
                    string Glyph = Font.GetGlyphText(Code);
                    if (IsAfterButton && Glyph.Length > 0 && char.IsLetter(Glyph[0]))
                    {
                        AddSpaceAfterWord(Text);
                    }

                    Text.Append(Glyph);
                }
                else if (Code == MenuMessageFile.NewLineCode)
                {
                    Text.Append('\n');
                }
                else if (Code == MenuMessageFile.SpaceCode)
                {
                    Text.Append(' ');
                }
                else if (Code == MenuMessageFile.NameCode || Code == EventNameCode)
                {
                    Text.Append(ActionCommandWindow.NamePlace);
                }
                else if (Code == SecondNameCode || Code == MenuMessageFile.SecondNameCode)
                {
                    Text.Append(ActionCommandWindow.SecondNamePlace);
                }
                else if (Code == ThirdNameCode || Code == EventThirdNameCode)
                {
                    Text.Append(ActionCommandWindow.ThirdNamePlace);
                }
                else if (Code == MenuMessageFile.NumberCode)
                {
                    Text.Append(ActionCommandWindow.NumberPlace);
                }
                else if (Code == MenuMessageFile.SecondNumberCode)
                {
                    Text.Append(ActionCommandWindow.SecondNumberPlace);
                }
                else if (Code == ThirdNumberCode)
                {
                    Text.Append(ActionCommandWindow.ThirdNumberPlace);
                }

                IsAfterButton = false;
            }

            return Text.ToString();
        }

        /// <summary>
        /// The game's button pictures bring their own margins.
        /// </summary>
        private static void AddSpaceAfterWord(StringBuilder Text)
        {
            if (Text.Length > 0 && char.IsLetterOrDigit(Text[Text.Length - 1]))
            {
                Text.Append(' ');
            }
        }

        public bool IsNotice(int MessageNumber)
        {
            return ListNoticeNumber.Contains(MessageNumber);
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
