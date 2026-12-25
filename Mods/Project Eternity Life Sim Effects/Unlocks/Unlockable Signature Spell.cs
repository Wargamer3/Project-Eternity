using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A choice of one spell the repertoire of a source holds at a rank, which becomes a signature spell: the character heightens it freely,
    // casting it with any slot from its own rank instead of only the slots of the ranks it knows it at.
    public class UnlockableSignatureSpell : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Signature Spell";

        private string _ChoiceName = "";
        private string _SourceName = "";
        private int _Rank = 1;

        public UnlockableSignatureSpell()
            : base(UnlockableTypeName)
        {
        }

        public override void Unlock()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            LevelUpChoice SpellChoice = new LevelUpChoice(_ChoiceName);
            string Selection = SpellOwner.GetLevelUpSelection(_ChoiceName);
            bool IsSelectionOffered = false;
            foreach (KnownSpell SourceSpell in SpellOwner.Spells.GetSpellsFromSource(_SourceName))
            {
                if (!SourceSpell.IsKnownAtRank(_Rank))
                {
                    continue;
                }

                SpellChoice.ListOption.Add(new LevelUpChoiceOption(SourceSpell.LearnedSpell.RelativePath, SourceSpell.LearnedSpell.Name));
                if (SourceSpell.LearnedSpell.RelativePath == Selection)
                {
                    IsSelectionOffered = true;
                }
            }

            if (SpellChoice.ListOption.Count == 0)
            {
                SpellChoice.Instruction = "Add a spell of " + LifeSimCharacterParams.Rules.GetSpellRankText(_Rank) + " to the repertoire of " + _SourceName + " first.";
            }

            SpellOwner.OfferLevelUpChoice(SpellChoice);
            if (IsSelectionOffered)
            {
                SpellOwner.Spells.MakeSignature(Selection, _SourceName);
            }
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_SourceName);
            BW.Write(_Rank);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableSignatureSpell NewItem = new UnlockableSignatureSpell();
            NewItem._ChoiceName = _ChoiceName;
            NewItem._SourceName = _SourceName;
            NewItem._Rank = _Rank;
            return NewItem;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableSignatureSpell LoadedItem = new UnlockableSignatureSpell();
            LoadedItem._ChoiceName = BR.ReadString();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._Rank = BR.ReadInt32();
            return LoadedItem;
        }

        #region Properties

        [Category("Signature Spell")]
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

        [Category("Signature Spell")]
        [Description("Source whose repertoire holds the spell, as a Spellcasting unlockable names it, such as Sorcerer Spellcasting.")]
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

        [Category("Signature Spell")]
        [Description("Rank the offered spells are known at in the repertoire, from 1 to 10.")]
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

        #endregion
    }
}
