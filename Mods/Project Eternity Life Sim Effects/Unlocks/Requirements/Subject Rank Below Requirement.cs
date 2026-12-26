using System;
using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A prerequisite of a feat with subjects: it is offered for the proficiencies the character has a lower rank in, those of an ordered list one after the other, as light armor before medium armor.
    public sealed class SubjectRankBelowUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Subject Rank Below";

        private Proficiency.ProficiencyRanks _Rank = Proficiency.ProficiencyRanks.Trained;
        private string _OrderedPaths = "";

        public SubjectRankBelowUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return true;
        }

        public override bool AllowsSubject(string Subject)
        {
            foreach (string OrderedPath in _OrderedPaths.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
            {
                if (OrderedPath == Subject)
                {
                    break;
                }

                if (IsBelow(OrderedPath))
                {
                    return false;
                }
            }

            return IsBelow(Subject);
        }

        private bool IsBelow(string ProficiencyPath)
        {
            return !Params.Owner.DicProficiencyLevelByName.TryGetValue(ProficiencyPath, out ProficiencyLink CurrentLink) || CurrentLink.ProficiencyRank < _Rank;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_Rank);
            BW.Write(_OrderedPaths);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            SubjectRankBelowUnlockRequirementEvaluator NewRequirement = new SubjectRankBelowUnlockRequirementEvaluator();
            NewRequirement._Rank = _Rank;
            NewRequirement._OrderedPaths = _OrderedPaths;
            return NewRequirement;
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            SubjectRankBelowUnlockRequirementEvaluator NewRequirement = new SubjectRankBelowUnlockRequirementEvaluator();
            NewRequirement._Rank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            NewRequirement._OrderedPaths = BR.ReadString();
            return NewRequirement;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The subject is offered while the character's rank in it is lower than this one.")]
        [DefaultValue(Proficiency.ProficiencyRanks.Trained)]
        public Proficiency.ProficiencyRanks Rank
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

        [Category("Requirement")]
        [Description("Subjects that come first, in this order, separated by |: a subject is offered once the character has the rank in every one of them that comes before it. Empty for none.")]
        [DefaultValue("")]
        public string OrderedPaths
        {
            get
            {
                return _OrderedPaths;
            }

            set
            {
                _OrderedPaths = value;
            }
        }

        #endregion
    }
}
