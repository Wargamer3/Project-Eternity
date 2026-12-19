using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character has at least this rank in one of the proficiencies, such as trained in Arcana, Nature, Occultism or Religion.
    public sealed class ProficiencyRankUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Proficiency Rank";

        private string _ProficiencyPaths = "";
        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Trained;

        public ProficiencyRankUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            foreach (string ProficiencyPath in _ProficiencyPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (Params.Owner.DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink CurrentLink) && CurrentLink.ProficiencyRank >= _MinimumRank)
                {
                    return true;
                }
            }

            return false;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write(_ProficiencyPaths);
            BW.Write((byte)_MinimumRank);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new ProficiencyRankUnlockRequirementEvaluator { _ProficiencyPaths = _ProficiencyPaths, _MinimumRank = _MinimumRank };
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new ProficiencyRankUnlockRequirementEvaluator { _ProficiencyPaths = BR.ReadString(), _MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte() };
        }

        #region Properties

        [Category("Requirement")]
        [Description("Paths of the proficiencies relative to Life Sim/Proficiencies, without the file extension, separated by |. One of them at the minimum rank meets the requirement.")]
        [DefaultValue("")]
        public string ProficiencyPaths
        {
            get
            {
                return _ProficiencyPaths;
            }

            set
            {
                _ProficiencyPaths = value;
            }
        }

        [Category("Requirement")]
        [Description("Lowest rank that meets the requirement.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Trained)]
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
