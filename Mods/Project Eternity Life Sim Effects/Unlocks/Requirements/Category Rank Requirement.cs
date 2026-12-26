using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A prerequisite met by the rank in any one of the proficiencies of a category, as any Lore.
    public sealed class CategoryRankUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Category Rank";

        private Proficiency.ProficiencyCategories _ProficiencyCategory = Proficiency.ProficiencyCategories.Lore;
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Expert;

        public CategoryRankUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (KeyValuePair<string, ProficiencyLink> KnownProficiency in Params.Owner.DicProficiencyLevelByName)
            {
                if (KnownProficiency.Value.LinkedProficiency.Category == _ProficiencyCategory && KnownProficiency.Value.ProficiencyRank >= _MinimumRank)
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_ProficiencyCategory);
            BW.Write((byte)_MinimumRank);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            CategoryRankUnlockRequirementEvaluator NewRequirement = new CategoryRankUnlockRequirementEvaluator();
            NewRequirement._ProficiencyCategory = _ProficiencyCategory;
            NewRequirement._MinimumRank = _MinimumRank;
            return NewRequirement;
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            CategoryRankUnlockRequirementEvaluator NewRequirement = new CategoryRankUnlockRequirementEvaluator();
            NewRequirement._ProficiencyCategory = (Proficiency.ProficiencyCategories)BR.ReadByte();
            NewRequirement._MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            return NewRequirement;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The category of the proficiencies, as Lore.")]
        [DefaultValue(Proficiency.ProficiencyCategories.Lore)]
        public Proficiency.ProficiencyCategories ProficiencyCategory
        {
            get
            {
                return _ProficiencyCategory;
            }

            set
            {
                _ProficiencyCategory = value;
            }
        }

        [Category("Requirement")]
        [Description("The lowest rank one of them must have.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Expert)]
        public Proficiency.ProficiencyRanks MinimumRank
        {
            get
            {
                return _MinimumRank;
            }

            set
            {
                _MinimumRank = value;
            }
        }

        #endregion
    }
}
