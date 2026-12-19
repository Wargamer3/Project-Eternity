using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the character a source of spells: the tradition and the attribute its spells use, and how it readies its slot spells.
    // Its rank comes from the Spell Attack and Spell DC proficiencies. With several traditions or attributes, the character chooses one of each.
    public class UnlockableSpellcasting : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Spellcasting";

        private string _SourceName = "";
        private string _Traditions = "";
        private string _Attributes = "";
        private bool _CastsSlotSpells;
        private SpellcastingSource.Preparations _Preparation = SpellcastingSource.Preparations.Spontaneous;
        private string _ExcludedTraitPaths = "";

        public UnlockableSpellcasting()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            string Tradition = GetSelectedOption(SpellOwner, _SourceName + " Tradition", _Traditions);
            string AttributeName = GetSelectedOption(SpellOwner, _SourceName + " Attribute", _Attributes);
            if (Tradition.Length == 0 || AttributeName.Length == 0)
            {
                return;
            }

            List<string> ListExcludedTraitPath = new List<string>(_ExcludedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            SpellcastingSource Source = new SpellcastingSource(Tradition, Enum.Parse<PlayerCharacter.CharacterStats>(AttributeName), _Preparation, ListExcludedTraitPath);
            SpellOwner.Combat.SetSpellcastingSource(_SourceName, Source, _CastsSlotSpells);
        }

        // The only option, or the character's selection among several. Empty while the character has not chosen.
        private static string GetSelectedOption(PlayerCharacter SpellOwner, string ChoiceName, string Options)
        {
            string[] ArrayOption = Options.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            if (ArrayOption.Length == 1)
            {
                return ArrayOption[0];
            }

            if (SpellOwner.IsLevelUpChoiceApplied(ChoiceName))
            {
                return SpellOwner.GetLevelUpSelection(ChoiceName);
            }

            LevelUpChoice OptionChoice = new LevelUpChoice(ChoiceName);
            foreach (string Option in ArrayOption)
            {
                OptionChoice.ListOption.Add(new LevelUpChoiceOption(Option, Option));
            }

            SpellOwner.OfferLevelUpChoice(OptionChoice);
            string Selection = SpellOwner.GetLevelUpSelection(ChoiceName);
            if (!OptionChoice.Allows(Selection))
            {
                return "";
            }

            SpellOwner.RecordAppliedLevelUpChoice(ChoiceName);
            return Selection;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_SourceName);
            BW.Write(_Traditions);
            BW.Write(_Attributes);
            BW.Write(_CastsSlotSpells);
            BW.Write((byte)_Preparation);
            BW.Write(_ExcludedTraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSpellcasting { _SourceName = _SourceName, _Traditions = _Traditions, _Attributes = _Attributes, _CastsSlotSpells = _CastsSlotSpells, _Preparation = _Preparation,
                _ExcludedTraitPaths = _ExcludedTraitPaths };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableSpellcasting LoadedItem = new UnlockableSpellcasting();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._Traditions = BR.ReadString();
            LoadedItem._Attributes = BR.ReadString();
            LoadedItem._CastsSlotSpells = BR.ReadBoolean();
            LoadedItem._Preparation = (SpellcastingSource.Preparations)BR.ReadByte();
            LoadedItem._ExcludedTraitPaths = BR.ReadString();
            return LoadedItem;
        }

        #region Properties

        [Category("Spellcasting")]
        [Description("Name of the source, such as Sorcerer Spellcasting. Spells cast from this source name it. Its tradition and attribute choices are named after it and saved with the character.")]
        [DefaultValue("")]
        public string SourceName
        {
            get
            {
                return _SourceName;
            }

            set
            {
                _SourceName = value;
            }
        }

        [Category("Spellcasting")]
        [Description("Tradition of the spells, or the traditions the character chooses from, separated by commas.")]
        [DefaultValue("")]
        public string Traditions
        {
            get
            {
                return _Traditions;
            }

            set
            {
                _Traditions = value;
            }
        }

        [Category("Spellcasting")]
        [Description("Attribute the spell attack modifier and spell DC of this source use, such as WIS, or the attributes the character chooses from, separated by commas.")]
        [DefaultValue("")]
        public string Attributes
        {
            get
            {
                return _Attributes;
            }

            set
            {
                _Attributes = value;
            }
        }

        [Category("Spellcasting")]
        [Description("Whether the character casts its slot spells and cantrips from this source. The class and its subclass are read first, so a feat's source casts them only for a character without one.")]
        [DefaultValue(false)]
        public bool CastsSlotSpells
        {
            get
            {
                return _CastsSlotSpells;
            }

            set
            {
                _CastsSlotSpells = value;
            }
        }

        [Category("Spellcasting")]
        [Description("How the slot spells of the source are readied: Spontaneous casts them from a repertoire, FromTraditionList prepares them each day from the spell list of the tradition, "
            + "FromKnownSpells prepares them each day from the spells the character knows from this source, such as a spellbook.")]
        [DefaultValue(SpellcastingSource.Preparations.Spontaneous)]
        public SpellcastingSource.Preparations Preparation
        {
            get
            {
                return _Preparation;
            }

            set
            {
                _Preparation = value;
            }
        }

        [Category("Spellcasting")]
        [Description("Traits a spell of the tradition list must not have to be prepared, such as the Uncommon and Rare traits, separated by |.")]
        [DefaultValue("")]
        public string ExcludedTraitPaths
        {
            get
            {
                return _ExcludedTraitPaths;
            }

            set
            {
                _ExcludedTraitPaths = value;
            }
        }

        #endregion
    }
}
