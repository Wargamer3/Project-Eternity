using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Spells the character learns for a source at a rank, such as the two 1st-rank spells a 1st-level sorcerer adds to its repertoire, the two spells a wizard adds
    // to its spellbook each level, or cantrips at rank 0. Each spell is a choice among the spells of the source's tradition up to that rank, without the excluded traits,
    // that the character does not know from the source at that rank. A spontaneous source casts them from the ranks they are learned at; a prepared source prepares them.
    // A spell list limits the choices to its spells, such as the curriculum of a wizard's school. A spell the character learned for the source with Learn a Spell is
    // offered even with an excluded trait, such as an uncommon spell a sorcerer learned from a scroll.
    public class UnlockableLearnedSpells : UnlcokableItemType
    {
        public const string UnlockableTypeName = "Learned Spells";

        private string _ChoiceName = "";
        private string _SourceName = "";
        private int _Rank = 1;
        private int _Count = 1;
        private string _ExcludedTraitPaths = "";
        private string _SpellListName = "";
        // The selected spells, loaded for this character: the spells of the list are shared by every character.
        private readonly Dictionary<string, Spell> DicLearnedSpellByPath;

        public UnlockableLearnedSpells()
            : base(UnlockableTypeName)
        {
            DicLearnedSpellByPath = new Dictionary<string, Spell>(StringComparer.OrdinalIgnoreCase);
        }

        public override void Unlock()
        {
            PlayerCharacter SpellOwner = Params.Owner;
            List<string> ListChosenPath = new List<string>();
            for (int C = 1; C <= _Count; C++)
            {
                string ChoiceName = GetChoiceName(C);
                string Selection = SpellOwner.GetLevelUpSelection(ChoiceName);
                if (SpellOwner.IsLevelUpChoiceApplied(ChoiceName))
                {
                    ListChosenPath.Add(Selection);
                    continue;
                }

                LevelUpChoice SpellChoice = new LevelUpChoice(ChoiceName);
                if (!SpellOwner.Combat.HasSpellcastingSource(_SourceName))
                {
                    SpellChoice.Instruction = "Choose the tradition of " + _SourceName + " first.";
                    SpellOwner.OfferLevelUpChoice(SpellChoice);
                    continue;
                }

                string Tradition = SpellOwner.Combat.GetSpellcastingSource(_SourceName).Tradition;
                Spell SelectedSpell = LifeSimCharacterParams.SpellCatalog.GetSpell(Selection);
                if (SelectedSpell != null && (!IsOffered(SpellOwner, SelectedSpell, Tradition) || ListChosenPath.Contains(SelectedSpell.RelativePath)))
                {
                    SelectedSpell = null;
                }

                if (SpellOwner.ListsLevelUpOptions(ChoiceName))
                {
                    List<string> ListHeldPath = GetHeldSpellPaths(SpellOwner);
                    foreach (Spell OfferedSpell in LifeSimCharacterParams.SpellCatalog.GetSpells())
                    {
                        if (!IsOffered(SpellOwner, OfferedSpell, Tradition) || ListChosenPath.Contains(OfferedSpell.RelativePath))
                        {
                            continue;
                        }

                        if (OfferedSpell.RelativePath == Selection || !ListHeldPath.Contains(OfferedSpell.RelativePath))
                        {
                            SpellChoice.ListOption.Add(new LevelUpChoiceOption(OfferedSpell.RelativePath, GetOptionText(OfferedSpell)));
                        }
                    }
                }
                else if (SelectedSpell != null)
                {
                    SpellChoice.ListOption.Add(new LevelUpChoiceOption(SelectedSpell.RelativePath, GetOptionText(SelectedSpell)));
                }

                SpellOwner.OfferLevelUpChoice(SpellChoice);
                if (SelectedSpell != null)
                {
                    ListChosenPath.Add(SelectedSpell.RelativePath);
                    SpellOwner.Spells.Learn(GetLearnedSpell(SelectedSpell.RelativePath), _SourceName, _Rank);
                    SpellOwner.RecordAppliedLevelUpChoice(ChoiceName);
                }
            }
        }

        private string GetChoiceName(int ChoiceNumber)
        {
            if (_Count == 1)
            {
                return _ChoiceName;
            }

            return _ChoiceName + " (" + ChoiceNumber + ")";
        }

        // The spells the character already knows from the source at the rank: any cantrip of the source for rank 0, and any spell of a prepared source,
        // such as a spell already in a spellbook.
        private List<string> GetHeldSpellPaths(PlayerCharacter SpellOwner)
        {
            bool IsPreparedSource = SpellOwner.Combat.GetSpellcastingSource(_SourceName).Preparation != SpellcastingSource.Preparations.Spontaneous;
            List<string> ListHeldPath = new List<string>();
            foreach (KnownSpell SourceSpell in SpellOwner.Spells.GetSpellsFromSource(_SourceName))
            {
                if (_Rank == 0 || IsPreparedSource || SourceSpell.IsKnownAtRank(_Rank))
                {
                    ListHeldPath.Add(SourceSpell.LearnedSpell.RelativePath);
                }
            }

            return ListHeldPath;
        }

        private bool IsOffered(PlayerCharacter SpellOwner, Spell OfferedSpell, string Tradition)
        {
            if (!OfferedSpell.IsInTradition(Tradition))
            {
                return false;
            }

            if (_SpellListName.Length > 0 && !SpellOwner.Combat.IsInSpellList(_SpellListName, OfferedSpell.RelativePath))
            {
                return false;
            }

            if (_Rank == 0)
            {
                if (OfferedSpell.SpellType != Spell.SpellTypes.Cantrip)
                {
                    return false;
                }
            }
            else if (OfferedSpell.SpellType != Spell.SpellTypes.Spell || OfferedSpell.Rank > _Rank)
            {
                return false;
            }

            if (SpellOwner.StudiedSpells.HasStudied(OfferedSpell.RelativePath, _SourceName))
            {
                return true;
            }

            foreach (string ExcludedTraitPath in _ExcludedTraitPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (OfferedSpell.HasTrait(ExcludedTraitPath))
                {
                    return false;
                }
            }

            return true;
        }

        // A spell of a lower rank shows its own rank: it is added heightened.
        private string GetOptionText(Spell OfferedSpell)
        {
            if (_Rank == 0 || OfferedSpell.Rank == _Rank)
            {
                return OfferedSpell.Name;
            }

            return OfferedSpell.Name + " (" + LifeSimCharacterParams.Rules.GetSpellRankText(OfferedSpell.Rank) + ")";
        }

        private Spell GetLearnedSpell(string SpellPath)
        {
            Spell LearnedSpell;
            if (!DicLearnedSpellByPath.TryGetValue(SpellPath, out LearnedSpell))
            {
                LearnedSpell = new Spell(SpellPath);
                DicLearnedSpellByPath.Add(SpellPath, LearnedSpell);
            }

            return LearnedSpell;
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ChoiceName);
            BW.Write(_SourceName);
            BW.Write(_Rank);
            BW.Write(_Count);
            BW.Write(_ExcludedTraitPaths);
            BW.Write(_SpellListName);
        }

        public override UnlcokableItemType Copy()
        {
            UnlockableLearnedSpells NewItem = new UnlockableLearnedSpells();
            NewItem._ChoiceName = _ChoiceName;
            NewItem._SourceName = _SourceName;
            NewItem._Rank = _Rank;
            NewItem._Count = _Count;
            NewItem._ExcludedTraitPaths = _ExcludedTraitPaths;
            NewItem._SpellListName = _SpellListName;
            return NewItem;
        }

        public override UnlcokableItemType LoadCopy(BinaryReader BR)
        {
            UnlockableLearnedSpells LoadedItem = new UnlockableLearnedSpells();
            LoadedItem._ChoiceName = BR.ReadString();
            LoadedItem._SourceName = BR.ReadString();
            LoadedItem._Rank = BR.ReadInt32();
            LoadedItem._Count = BR.ReadInt32();
            LoadedItem._ExcludedTraitPaths = BR.ReadString();
            LoadedItem._SpellListName = BR.ReadString();
            return LoadedItem;
        }

        #region Properties

        [Category("Learned Spells")]
        [Description("Name that displays the choices and saves their selections with the character, followed by the number of the choice when there are several. It must be unique on the character.")]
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

        [Category("Learned Spells")]
        [Description("Source the spells are learned for, as a Spellcasting unlockable names it, such as Sorcerer Spellcasting for its repertoire or Wizard Spellcasting for its spellbook. Its tradition limits the offered spells.")]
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

        [Category("Learned Spells")]
        [Description("Highest rank of the offered spells, from 1 to 10, and the rank a repertoire knows them at: a spell of a lower rank added to a repertoire at this rank is cast heightened. 0 for cantrips.")]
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

        [Category("Learned Spells")]
        [Description("Number of spells the character adds, one choice each.")]
        [DefaultValue(1)]
        public int Count
        {
            get
            {
                return _Count;
            }

            set
            {
                _Count = value;
            }
        }

        [Category("Learned Spells")]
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

        [Category("Learned Spells")]
        [Description("Spell list the offered spells must be on, such as the Curriculum of a wizard's school. Empty to offer the spells of the tradition.")]
        [DefaultValue("")]
        public string SpellListName
        {
            get
            {
                return _SpellListName;
            }

            set
            {
                _SpellListName = value;
            }
        }

        #endregion
    }
}
