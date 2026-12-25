using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the six attributes are called in a world, such as Agility for Dexterity. Only what the player reads changes: files and rules keep the printed names.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class AttributeNames
    {
        private static readonly string[] ArrayPrintedName = new string[] { "Strength", "Dexterity", "Constitution", "Intelligence", "Wisdom", "Charisma" };

        private string _Strength = "Strength";
        private string _Dexterity = "Dexterity";
        private string _Constitution = "Constitution";
        private string _Intelligence = "Intelligence";
        private string _Wisdom = "Wisdom";
        private string _Charisma = "Charisma";
        private string _STR = "STR";
        private string _DEX = "DEX";
        private string _CON = "CON";
        private string _INT = "INT";
        private string _WIS = "WIS";
        private string _CHA = "CHA";

        public void Read(BinaryReader BR)
        {
            _Strength = BR.ReadString();
            _Dexterity = BR.ReadString();
            _Constitution = BR.ReadString();
            _Intelligence = BR.ReadString();
            _Wisdom = BR.ReadString();
            _Charisma = BR.ReadString();
            _STR = BR.ReadString();
            _DEX = BR.ReadString();
            _CON = BR.ReadString();
            _INT = BR.ReadString();
            _WIS = BR.ReadString();
            _CHA = BR.ReadString();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Strength);
            BW.Write(_Dexterity);
            BW.Write(_Constitution);
            BW.Write(_Intelligence);
            BW.Write(_Wisdom);
            BW.Write(_Charisma);
            BW.Write(_STR);
            BW.Write(_DEX);
            BW.Write(_CON);
            BW.Write(_INT);
            BW.Write(_WIS);
            BW.Write(_CHA);
        }

        public string GetName(PlayerCharacter.CharacterStats Attribute)
        {
            switch (Attribute)
            {
                case PlayerCharacter.CharacterStats.STR:
                    return _Strength;

                case PlayerCharacter.CharacterStats.DEX:
                    return _Dexterity;

                case PlayerCharacter.CharacterStats.CON:
                    return _Constitution;

                case PlayerCharacter.CharacterStats.INT:
                    return _Intelligence;

                case PlayerCharacter.CharacterStats.WIS:
                    return _Wisdom;

                case PlayerCharacter.CharacterStats.CHA:
                    return _Charisma;

                default:
                    return Attribute.ToString();
            }
        }

        public string GetAbbreviation(PlayerCharacter.CharacterStats Attribute)
        {
            switch (Attribute)
            {
                case PlayerCharacter.CharacterStats.STR:
                    return _STR;

                case PlayerCharacter.CharacterStats.DEX:
                    return _DEX;

                case PlayerCharacter.CharacterStats.CON:
                    return _CON;

                case PlayerCharacter.CharacterStats.INT:
                    return _INT;

                case PlayerCharacter.CharacterStats.WIS:
                    return _WIS;

                case PlayerCharacter.CharacterStats.CHA:
                    return _CHA;

                default:
                    return Attribute.ToString();
            }
        }

        // The text with the printed names of the attributes replaced by those of the world.
        public string GetShownText(string Text)
        {
            foreach (PlayerCharacter.CharacterStats Attribute in Enum.GetValues<PlayerCharacter.CharacterStats>())
            {
                if (Attribute != PlayerCharacter.CharacterStats.Free)
                {
                    Text = ReplaceWord(Text, ArrayPrintedName[Convert.ToInt32(Attribute)], GetName(Attribute));
                    Text = ReplaceWord(Text, Attribute.ToString(), GetAbbreviation(Attribute));
                }
            }

            return Text;
        }

        private static string ReplaceWord(string Text, string PrintedWord, string ShownWord)
        {
            if (PrintedWord == ShownWord)
            {
                return Text;
            }

            int Position = Text.IndexOf(PrintedWord, StringComparison.Ordinal);
            while (Position >= 0)
            {
                int End = Position + PrintedWord.Length;
                bool StartsWord = Position == 0 || !char.IsLetter(Text[Position - 1]);
                bool EndsWord = End == Text.Length || !char.IsLetter(Text[End]);
                if (StartsWord && EndsWord)
                {
                    Text = Text.Remove(Position, PrintedWord.Length).Insert(Position, ShownWord);
                    End = Position + ShownWord.Length;
                }

                Position = Text.IndexOf(PrintedWord, End, StringComparison.Ordinal);
            }

            return Text;
        }

        // The names that differ from the printed ones, for the editor.
        public override string ToString()
        {
            string RenamedText = string.Empty;
            foreach (PlayerCharacter.CharacterStats Attribute in Enum.GetValues<PlayerCharacter.CharacterStats>())
            {
                if (Attribute == PlayerCharacter.CharacterStats.Free || GetName(Attribute) == ArrayPrintedName[Convert.ToInt32(Attribute)])
                {
                    continue;
                }

                if (RenamedText.Length > 0)
                {
                    RenamedText += ", ";
                }

                RenamedText += ArrayPrintedName[Convert.ToInt32(Attribute)] + ": " + GetName(Attribute);
            }

            if (RenamedText.Length == 0)
            {
                return "Printed names";
            }

            return RenamedText;
        }

        #region Properties

        [Category("Names")]
        [Description("What Strength is called.")]
        [DefaultValue("Strength")]
        public string Strength
        {
            get
            {
                return _Strength;
            }

            set
            {
                _Strength = value;
            }
        }

        [Category("Names")]
        [Description("What Dexterity is called.")]
        [DefaultValue("Dexterity")]
        public string Dexterity
        {
            get
            {
                return _Dexterity;
            }

            set
            {
                _Dexterity = value;
            }
        }

        [Category("Names")]
        [Description("What Constitution is called.")]
        [DefaultValue("Constitution")]
        public string Constitution
        {
            get
            {
                return _Constitution;
            }

            set
            {
                _Constitution = value;
            }
        }

        [Category("Names")]
        [Description("What Intelligence is called.")]
        [DefaultValue("Intelligence")]
        public string Intelligence
        {
            get
            {
                return _Intelligence;
            }

            set
            {
                _Intelligence = value;
            }
        }

        [Category("Names")]
        [Description("What Wisdom is called.")]
        [DefaultValue("Wisdom")]
        public string Wisdom
        {
            get
            {
                return _Wisdom;
            }

            set
            {
                _Wisdom = value;
            }
        }

        [Category("Names")]
        [Description("What Charisma is called.")]
        [DefaultValue("Charisma")]
        public string Charisma
        {
            get
            {
                return _Charisma;
            }

            set
            {
                _Charisma = value;
            }
        }

        [Category("Abbreviations")]
        [Description("The short name of Strength.")]
        [DefaultValue("STR")]
        public string STR
        {
            get
            {
                return _STR;
            }

            set
            {
                _STR = value;
            }
        }

        [Category("Abbreviations")]
        [Description("The short name of Dexterity.")]
        [DefaultValue("DEX")]
        public string DEX
        {
            get
            {
                return _DEX;
            }

            set
            {
                _DEX = value;
            }
        }

        [Category("Abbreviations")]
        [Description("The short name of Constitution.")]
        [DefaultValue("CON")]
        public string CON
        {
            get
            {
                return _CON;
            }

            set
            {
                _CON = value;
            }
        }

        [Category("Abbreviations")]
        [Description("The short name of Intelligence.")]
        [DefaultValue("INT")]
        public string INT
        {
            get
            {
                return _INT;
            }

            set
            {
                _INT = value;
            }
        }

        [Category("Abbreviations")]
        [Description("The short name of Wisdom.")]
        [DefaultValue("WIS")]
        public string WIS
        {
            get
            {
                return _WIS;
            }

            set
            {
                _WIS = value;
            }
        }

        [Category("Abbreviations")]
        [Description("The short name of Charisma.")]
        [DefaultValue("CHA")]
        public string CHA
        {
            get
            {
                return _CHA;
            }

            set
            {
                _CHA = value;
            }
        }

        #endregion
    }
}
