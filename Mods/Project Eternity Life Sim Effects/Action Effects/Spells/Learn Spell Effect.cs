using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Learn a Spell: the character spends hours with magical writing it carries, such as a scroll, to learn its spell for a source with spell slots of the tradition.
    // It needs the price of the materials and attempts a check of the skill of the tradition, harder for uncommon and rare spells. A prepared source then knows the spell,
    // and a spontaneous source can choose it when it learns spells.
    public sealed class LearnSpellEffect : ActionEffect
    {
        public const string EffectName = "Learn a Spell";

        private string _Tradition = "Arcane";
        private string _SkillProficiency = "Arcana";
        private string _WritingTraitPath = "";
        private int _HoursPerRank = 1;
        private int[] _ArrayPriceByRank;
        private int[] _ArrayDifficultyByRank;
        private string _UncommonTraitPath = "";
        private int _UncommonDifficultyIncrease = 2;
        private string _RareTraitPath = "";
        private int _RareDifficultyIncrease = 5;

        public LearnSpellEffect()
            : base(EffectName)
        {
            _ArrayPriceByRank = new int[] { 2, 2, 6, 16, 36, 70, 140, 300, 650, 1500, 7000 };
            _ArrayDifficultyByRank = new int[] { 15, 15, 18, 20, 23, 26, 28, 31, 34, 36, 41 };
        }

        public override bool CanActivate(CharacterCapability Capability)
        {
            return Params.Owner.TimedActivity.CanBegin() && GetSpellStudies().Count > 0;
        }

        public override void ActivateFromMenu(CharacterCapability Capability)
        {
            PlayerCharacter Student = Params.Owner;
            List<ActionPanel> ListChoicePanel = new List<ActionPanel>();
            foreach (SpellStudy OfferedStudy in GetSpellStudies())
            {
                ListChoicePanel.Add(new ActionPanelSpellStudy(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Student, OfferedStudy));
            }

            Params.User.ActionHolder.AddToPanelListAndSelect(new ActionPanelExplorationChoice(Params.User, Params.RootMapContainer, Params.User.ActionHolder, Capability.Name, ListChoicePanel));
        }

        // Each spell of the writings the character carries that a source with spell slots of the tradition can learn, the first writing of each spell.
        // The character must be trained in the skill and have the price of the materials, and must not have failed to learn the spell at its level.
        public List<SpellStudy> GetSpellStudies()
        {
            PlayerCharacter Student = Params.Owner;
            List<SpellStudy> ListStudy = new List<SpellStudy>();
            ProficiencyLink Training;
            if (!Student.DicProficiencyLevelByName.TryGetValue(_SkillProficiency, out Training) || Training.ProficiencyRank == Proficiency.ProficiencyRanks.None)
            {
                return ListStudy;
            }

            foreach (string SourceName in Student.Combat.GetSpellcastingSourceNames())
            {
                SpellcastingSource StudySource = Student.Combat.GetSpellcastingSource(SourceName);
                if (!string.Equals(StudySource.Tradition, _Tradition, StringComparison.OrdinalIgnoreCase) || !Student.Combat.HasSpellSlots(SourceName))
                {
                    continue;
                }

                foreach (Item SourceWriting in Student.Inventory.GetItemsHoldingSpellWithTrait(_WritingTraitPath))
                {
                    Spell WrittenSpell = SourceWriting.GetStoredSpell();
                    if (WrittenSpell.SpellType == Spell.SpellTypes.Focus || !WrittenSpell.IsInTradition(StudySource.Tradition) || IsOffered(ListStudy, WrittenSpell, SourceName)
                        || IsAvailableFromSource(Student, WrittenSpell, SourceName, StudySource) || Student.StudiedSpells.HasFailedAtLevel(WrittenSpell.RelativePath, SourceName, Student.Level))
                    {
                        continue;
                    }

                    int SpellRank = GetSpellRank(WrittenSpell);
                    int Price = _ArrayPriceByRank[Math.Min(SpellRank, _ArrayPriceByRank.Length - 1)];
                    if (Student.Inventory.GetCarriedCoins() < Price)
                    {
                        continue;
                    }

                    ListStudy.Add(new SpellStudy(WrittenSpell, SourceName, SourceWriting, _SkillProficiency, GetDifficulty(WrittenSpell), Price, Math.Max(1, SpellRank) * _HoursPerRank));
                }
            }

            return ListStudy;
        }

        private static bool IsOffered(List<SpellStudy> ListStudy, Spell WrittenSpell, string SourceName)
        {
            foreach (SpellStudy OfferedStudy in ListStudy)
            {
                if (OfferedStudy.StudiedSpell.RelativePath == WrittenSpell.RelativePath && OfferedStudy.SourceName == SourceName)
                {
                    return true;
                }
            }

            return false;
        }

        // The source already has the spell: it knows it, the character learned it for the source, or the source prepares it from its spell list.
        private static bool IsAvailableFromSource(PlayerCharacter Student, Spell WrittenSpell, string SourceName, SpellcastingSource StudySource)
        {
            foreach (KnownSpell SourceSpell in Student.Spells.GetSpellsFromSource(SourceName))
            {
                if (string.Equals(SourceSpell.LearnedSpell.RelativePath, WrittenSpell.RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            if (Student.StudiedSpells.HasStudied(WrittenSpell.RelativePath, SourceName))
            {
                return true;
            }

            if (StudySource.Preparation != SpellcastingSource.Preparations.FromTraditionList)
            {
                return false;
            }

            if (Student.Combat.IsInSpellList(SourceName, WrittenSpell.RelativePath))
            {
                return true;
            }

            foreach (string ExcludedTraitPath in StudySource.ListExcludedTraitPath)
            {
                if (WrittenSpell.HasTrait(ExcludedTraitPath))
                {
                    return false;
                }
            }

            return true;
        }

        // A cantrip uses the row of 1st-rank spells for its price and difficulty.
        private static int GetSpellRank(Spell WrittenSpell)
        {
            if (WrittenSpell.SpellType == Spell.SpellTypes.Cantrip)
            {
                return 0;
            }

            return WrittenSpell.Rank;
        }

        private int GetDifficulty(Spell WrittenSpell)
        {
            int Difficulty = _ArrayDifficultyByRank[Math.Min(GetSpellRank(WrittenSpell), _ArrayDifficultyByRank.Length - 1)];
            if (_UncommonTraitPath.Length > 0 && WrittenSpell.HasTrait(_UncommonTraitPath))
            {
                Difficulty += _UncommonDifficultyIncrease;
            }

            if (_RareTraitPath.Length > 0 && WrittenSpell.HasTrait(_RareTraitPath))
            {
                Difficulty += _RareDifficultyIncrease;
            }

            return Difficulty;
        }

        public override void ActivateAutomatedAction()
        {
        }

        public override void OnEquip()
        {
        }

        public override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_Tradition);
            BW.Write(_SkillProficiency);
            BW.Write(_WritingTraitPath);
            BW.Write(_HoursPerRank);
            BW.Write(_ArrayPriceByRank.Length);
            foreach (int RankPrice in _ArrayPriceByRank)
            {
                BW.Write(RankPrice);
            }

            BW.Write(_ArrayDifficultyByRank.Length);
            foreach (int RankDifficulty in _ArrayDifficultyByRank)
            {
                BW.Write(RankDifficulty);
            }

            BW.Write(_UncommonTraitPath);
            BW.Write(_UncommonDifficultyIncrease);
            BW.Write(_RareTraitPath);
            BW.Write(_RareDifficultyIncrease);
        }

        public override ActionEffect LoadCopy(BinaryReader BR)
        {
            LearnSpellEffect LoadedEffect = new LearnSpellEffect();
            LoadedEffect._Tradition = BR.ReadString();
            LoadedEffect._SkillProficiency = BR.ReadString();
            LoadedEffect._WritingTraitPath = BR.ReadString();
            LoadedEffect._HoursPerRank = BR.ReadInt32();
            LoadedEffect._ArrayPriceByRank = new int[BR.ReadInt32()];
            for (int R = 0; R < LoadedEffect._ArrayPriceByRank.Length; R++)
            {
                LoadedEffect._ArrayPriceByRank[R] = BR.ReadInt32();
            }

            LoadedEffect._ArrayDifficultyByRank = new int[BR.ReadInt32()];
            for (int R = 0; R < LoadedEffect._ArrayDifficultyByRank.Length; R++)
            {
                LoadedEffect._ArrayDifficultyByRank[R] = BR.ReadInt32();
            }

            LoadedEffect._UncommonTraitPath = BR.ReadString();
            LoadedEffect._UncommonDifficultyIncrease = BR.ReadInt32();
            LoadedEffect._RareTraitPath = BR.ReadString();
            LoadedEffect._RareDifficultyIncrease = BR.ReadInt32();
            return LoadedEffect;
        }

        #region Properties

        [Category("Learn a Spell")]
        [Description("Tradition of the spells learned with this skill, such as Arcane. The character learns them for a source with spell slots of this tradition.")]
        [DefaultValue("Arcane")]
        public string Tradition
        {
            get
            {
                return _Tradition;
            }

            set
            {
                _Tradition = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Proficiency of the skill check, such as Arcana. The character must be trained in it.")]
        [DefaultValue("Arcana")]
        public string SkillProficiency
        {
            get
            {
                return _SkillProficiency;
            }

            set
            {
                _SkillProficiency = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Trait of the carried items that hold a spell the character can learn from, such as the Scroll trait.")]
        [DefaultValue("")]
        public string WritingTraitPath
        {
            get
            {
                return _WritingTraitPath;
            }

            set
            {
                _WritingTraitPath = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Hours the character spends per rank of the spell. A cantrip takes as long as a 1st-rank spell.")]
        [DefaultValue(1)]
        public int HoursPerRank
        {
            get
            {
                return _HoursPerRank;
            }

            set
            {
                _HoursPerRank = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Price in coins of the materials, by spell rank: the first value for cantrips, then 1st rank and up. A higher rank uses the last value.")]
        public int[] PriceByRank
        {
            get
            {
                return _ArrayPriceByRank;
            }

            set
            {
                _ArrayPriceByRank = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Difficulty of the skill check, by spell rank: the first value for cantrips, then 1st rank and up. A higher rank uses the last value.")]
        public int[] DifficultyByRank
        {
            get
            {
                return _ArrayDifficultyByRank;
            }

            set
            {
                _ArrayDifficultyByRank = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Trait of uncommon spells, whose difficulty increases.")]
        [DefaultValue("")]
        public string UncommonTraitPath
        {
            get
            {
                return _UncommonTraitPath;
            }

            set
            {
                _UncommonTraitPath = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Increase of the difficulty for an uncommon spell.")]
        [DefaultValue(2)]
        public int UncommonDifficultyIncrease
        {
            get
            {
                return _UncommonDifficultyIncrease;
            }

            set
            {
                _UncommonDifficultyIncrease = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Trait of rare spells, whose difficulty increases.")]
        [DefaultValue("")]
        public string RareTraitPath
        {
            get
            {
                return _RareTraitPath;
            }

            set
            {
                _RareTraitPath = value;
            }
        }

        [Category("Learn a Spell")]
        [Description("Increase of the difficulty for a rare spell.")]
        [DefaultValue(5)]
        public int RareDifficultyIncrease
        {
            get
            {
                return _RareDifficultyIncrease;
            }

            set
            {
                _RareDifficultyIncrease = value;
            }
        }

        #endregion
    }
}
