using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one spell of a rank among those of the traditions of some sources of the character, cast without slots a number of times a day, as from a scroll it writes
    // for the day. With a Daily Choice, the spell changes each day.
    public class UnlockableInnateSpellChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Innate Spell Choice";

        private string _ChoiceName = "";
        private string _SourceName = "";
        private int _Rank = 1;
        private bool _IncludesLowerRanks = false;
        private int _UsesPerDay = 1;
        private string _ExcludedTraitPaths = "";
        private Spell ChosenSpell;

        public UnlockableInnateSpellChoice()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            if (SpellOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            LevelUpChoice SpellChoice = new LevelUpChoice(_ChoiceName);
            string Selection = SpellOwner.GetLevelUpSelection(_ChoiceName);
            Spell SelectedSpell = LifeSimCharacterParams.SpellCatalog.GetSpell(Selection);
            string SelectedSourceName = string.Empty;
            if (SelectedSpell != null)
            {
                SelectedSourceName = GetOfferedSourceName(SpellOwner, SelectedSpell);
            }

            if (SpellOwner.ListsLevelUpOptions(_ChoiceName))
            {
                foreach (Spell OfferedSpell in LifeSimCharacterParams.SpellCatalog.GetSpells())
                {
                    // One the character casts otherwise already would lose that use.
                    bool IsFree = OfferedSpell.RelativePath == Selection || !SpellOwner.Spells.Knows(OfferedSpell.RelativePath);
                    if (IsFree && GetOfferedSourceName(SpellOwner, OfferedSpell).Length > 0)
                    {
                        SpellChoice.ListOption.Add(new LevelUpChoiceOption(OfferedSpell.RelativePath, OfferedSpell.Name));
                    }
                }
            }
            else if (SelectedSourceName.Length > 0)
            {
                SpellChoice.ListOption.Add(new LevelUpChoiceOption(SelectedSpell.RelativePath, SelectedSpell.Name));
            }

            SpellOwner.OfferLevelUpChoice(SpellChoice);
            if (SelectedSourceName.Length == 0)
            {
                return;
            }

            if (ChosenSpell == null || ChosenSpell.RelativePath != Selection)
            {
                ChosenSpell = new Spell(Selection);
            }

            SpellOwner.Spells.LearnInnate(ChosenSpell, SelectedSourceName, _Rank, _UsesPerDay);
            SpellOwner.RecordAppliedLevelUpChoice(_ChoiceName);
        }

        // The source the spell would be cast from. Empty for a spell that isn't offered.
        private string GetOfferedSourceName(PlayerCharacter SpellOwner, Spell OfferedSpell)
        {
            if (OfferedSpell.SpellType != Spell.SpellTypes.Spell || OfferedSpell.Rank > _Rank || (OfferedSpell.Rank < _Rank && !_IncludesLowerRanks))
            {
                return string.Empty;
            }

            foreach (string ExcludedTraitPath in _ExcludedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (OfferedSpell.HasTrait(ExcludedTraitPath))
                {
                    return string.Empty;
                }
            }

            foreach (string OwnedSourceName in SpellOwner.Combat.GetSpellcastingSourceNames())
            {
                if (OwnedSourceName.StartsWith(_SourceName) && SpellOwner.Combat.IsOnSourceSpellList(OwnedSourceName, OfferedSpell))
                {
                    return OwnedSourceName;
                }
            }

            return string.Empty;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_SourceName);
            BW.Write(_Rank);
            BW.Write(_IncludesLowerRanks);
            BW.Write(_UsesPerDay);
            BW.Write(_ExcludedTraitPaths);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableInnateSpellChoice NewItem = new UnlockableInnateSpellChoice();
            NewItem._ChoiceName = _ChoiceName;
            NewItem._SourceName = _SourceName;
            NewItem._Rank = _Rank;
            NewItem._IncludesLowerRanks = _IncludesLowerRanks;
            NewItem._UsesPerDay = _UsesPerDay;
            NewItem._ExcludedTraitPaths = _ExcludedTraitPaths;
            return NewItem;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableInnateSpellChoice LoadedItem = new UnlockableInnateSpellChoice();
            LoadedItem._ChoiceName = BR.ReadString();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._Rank = BR.ReadInt32();
            LoadedItem._IncludesLowerRanks = BR.ReadBoolean();
            LoadedItem._UsesPerDay = BR.ReadInt32();
            LoadedItem._ExcludedTraitPaths = BR.ReadString();
            return LoadedItem;
        }

        #region Properties

        [Category("Innate Spell Choice")]
        [Description("Name that displays this choice and saves its selection with the character. It must be unique on the character.")]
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

        [Category("Innate Spell Choice")]
        [Description("Start of the names of the sources it can be cast from, such as Scrolls for Scrolls (Arcane) and Scrolls (Occult). The first one whose tradition has the spell counts.")]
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

        [Category("Innate Spell Choice")]
        [Description("The rank of the offered spells, and the rank the chosen one is cast at.")]
        [DefaultValue(1)]
        public int Rank
        {
            get
            {
                return _Rank;
            }

            set
            {
                _Rank = value;
            }
        }

        [Category("Innate Spell Choice")]
        [Description("The spells of the lower ranks are offered too, cast at the rank.")]
        [DefaultValue(false)]
        public bool IncludesLowerRanks
        {
            get
            {
                return _IncludesLowerRanks;
            }

            set
            {
                _IncludesLowerRanks = value;
            }
        }

        [Category("Innate Spell Choice")]
        [Description("How many times a day the spell can be cast, again after the daily preparations. 0 for a spell cast at will.")]
        [DefaultValue(1)]
        public int UsesPerDay
        {
            get
            {
                return _UsesPerDay;
            }

            set
            {
                _UsesPerDay = value;
            }
        }

        [Category("Innate Spell Choice")]
        [Description("Traits the offered spells must not have, such as the Uncommon and Rare traits, separated by |.")]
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
