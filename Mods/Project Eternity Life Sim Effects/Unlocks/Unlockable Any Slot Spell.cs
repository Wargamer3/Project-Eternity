using System;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A spell a prepared caster knows so well that it needs no preparation: the character chooses it among those it knows from the source, and casts it from any slot high enough.
    public sealed class UnlockableAnySlotSpell : UnlcokableItemType
    {
        private string _ChoiceName = "";
        private string _SourceName = "";
        private bool _OnlyAgainstDefenses = true;
        private int _MaximumActions = 2;

        public UnlockableAnySlotSpell()
            : base("Any Slot Spell")
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            LevelUpChoice SpellChoice = new LevelUpChoice(_ChoiceName);
            string Selection = SpellOwner.GetLevelUpSelection(_ChoiceName);
            foreach (KnownSpell SourceSpell in SpellOwner.Spells.GetSpells())
            {
                // A spell known without a source is one of the slot spells of its owner.
                bool IsFromSource = SourceSpell.SourceName.Length == 0 || string.Equals(SourceSpell.SourceName, _SourceName, StringComparison.OrdinalIgnoreCase);
                if (!IsFromSource || !IsOffered(SourceSpell.LearnedSpell))
                {
                    continue;
                }

                SpellChoice.ListOption.Add(new LevelUpChoiceOption(SourceSpell.LearnedSpell.RelativePath, SourceSpell.LearnedSpell.Name));
                if (SourceSpell.LearnedSpell.RelativePath == Selection)
                {
                    SourceSpell.IsSignature = true;
                }
            }

            if (SpellChoice.ListOption.Count == 0)
            {
                SpellChoice.Instruction = "Add a spell of this kind to those known from " + _SourceName + " first.";
            }

            SpellOwner.OfferLevelUpChoice(SpellChoice);
        }

        private bool IsOffered(Spell KnownSpell)
        {
            if (KnownSpell.SpellType != Spell.SpellTypes.Spell || KnownSpell.CastingTime != Spell.CastingTimes.Actions || KnownSpell.MinActions > _MaximumActions)
            {
                return false;
            }

            return !_OnlyAgainstDefenses || KnownSpell.Defense != Spell.Defenses.None;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_SourceName);
            BW.Write(_OnlyAgainstDefenses);
            BW.Write(_MaximumActions);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableAnySlotSpell NewItem = new UnlockableAnySlotSpell();
            NewItem._ChoiceName = _ChoiceName;
            NewItem._SourceName = _SourceName;
            NewItem._OnlyAgainstDefenses = _OnlyAgainstDefenses;
            NewItem._MaximumActions = _MaximumActions;
            return NewItem;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableAnySlotSpell LoadedItem = new UnlockableAnySlotSpell();
            LoadedItem._ChoiceName = BR.ReadString();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._OnlyAgainstDefenses = BR.ReadBoolean();
            LoadedItem._MaximumActions = BR.ReadInt32();
            return LoadedItem;
        }

        #region Properties

        [Category("Any Slot Spell")]
        [Description("Name that displays the choice and saves its selection with the character. It must be unique on the character.")]
        [DefaultValue("")]
        public string ChoiceName
        {
            get
            {
                return _ChoiceName;
            }

            set
            {
                _ChoiceName = value;
            }
        }

        [Category("Any Slot Spell")]
        [Description("Source the spell is known from, as a Spellcasting unlockable names it, such as Wizard Spellcasting for its spellbook.")]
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

        [Category("Any Slot Spell")]
        [Description("Offers only the spells with a spell attack or a save.")]
        [DefaultValue(true)]
        public bool OnlyAgainstDefenses
        {
            get
            {
                return _OnlyAgainstDefenses;
            }

            set
            {
                _OnlyAgainstDefenses = value;
            }
        }

        [Category("Any Slot Spell")]
        [Description("The most actions the offered spells take at least.")]
        [DefaultValue(2)]
        public int MaximumActions
        {
            get
            {
                return _MaximumActions;
            }

            set
            {
                _MaximumActions = value;
            }
        }

        #endregion
    }
}
