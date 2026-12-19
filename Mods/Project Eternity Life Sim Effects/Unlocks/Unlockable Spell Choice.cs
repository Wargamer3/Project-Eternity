using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one spell among a short list written on the feat or trait itself, such as the devotion spell of a champion.
    // A spell the character already knows is not offered.
    public class UnlockableSpellChoice : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Spell Choice";

        private string _ChoiceName = "";
        private string _SpellPaths = "";
        private string _SourceName = "";
        private readonly List<Spell> ListOfferedSpell;

        public UnlockableSpellChoice()
            : base(UnlockableTypeName)
        {
            ListOfferedSpell = new List<Spell>();
        }

        public override void Unlock()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            if (SpellOwner.IsLevelUpChoiceApplied(_ChoiceName))
            {
                return;
            }

            if (ListOfferedSpell.Count == 0)
            {
                foreach (string SpellPath in _SpellPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                {
                    ListOfferedSpell.Add(new Spell(SpellPath));
                }
            }

            LevelUpChoice SpellChoice = new LevelUpChoice(_ChoiceName);
            string Selection = SpellOwner.GetLevelUpSelection(_ChoiceName);
            Spell SelectedSpell = null;
            foreach (Spell OfferedSpell in ListOfferedSpell)
            {
                if (SpellOwner.Spells.Knows(OfferedSpell.RelativePath))
                {
                    continue;
                }

                SpellChoice.ListOption.Add(new LevelUpChoiceOption(OfferedSpell.RelativePath, OfferedSpell.Name));
                if (OfferedSpell.RelativePath == Selection)
                {
                    SelectedSpell = OfferedSpell;
                }
            }

            SpellOwner.OfferLevelUpChoice(SpellChoice);
            if (SelectedSpell != null)
            {
                SpellOwner.Spells.Learn(SelectedSpell, _SourceName, 0);
                SpellOwner.RecordAppliedLevelUpChoice(_ChoiceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_SpellPaths);
            BW.Write(_SourceName);
        }

        public override UnlcokableItemType Copy()
        {
            return new UnlockableSpellChoice { _ChoiceName = _ChoiceName, _SpellPaths = _SpellPaths, _SourceName = _SourceName };
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            return new UnlockableSpellChoice { _ChoiceName = BR.ReadString(), _SpellPaths = BR.ReadString(), _SourceName = BR.ReadString() };
        }

        #region Properties

        [Category("Spell Choice")]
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

        [Category("Spell Choice")]
        [Description("Paths of the offered spells relative to Life Sim/Spells, without the file extension, separated by |.")]
        [DefaultValue("")]
        public string SpellPaths
        {
            get
            {
                return _SpellPaths;
            }

            set
            {
                _SpellPaths = value;
                ListOfferedSpell.Clear();
            }
        }

        [Category("Spell Choice")]
        [Description("The source the character casts the spell from, as a Spellcasting unlockable names it, such as Qi Spells. Empty for the source it casts its slot spells from.")]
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

        #endregion
    }
}
