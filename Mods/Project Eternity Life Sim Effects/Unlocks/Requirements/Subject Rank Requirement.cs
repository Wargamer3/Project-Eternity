using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A prerequisite of a feat with subjects: it is offered for the skills the character has the rank in.
    public sealed class SubjectRankUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Subject Rank";

        private Proficiency.ProficiencyRanks _MinimumRank = Proficiency.ProficiencyRanks.Expert;

        public SubjectRankUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return true;
        }

        public override bool AllowsSubject(string Subject)
        {
            ProficiencyLink Training;
            return Params.Owner.DicProficiencyLevelByName.TryGetValue(Subject, out Training) && Training.ProficiencyRank >= _MinimumRank;
        }

        protected override void DoWrite(BinaryWriter BW)
        {
            BW.Write((byte)_MinimumRank);
        }

        public override UnlockRequirementEvaluator Copy()
        {
            SubjectRankUnlockRequirementEvaluator NewRequirement = new SubjectRankUnlockRequirementEvaluator();
            NewRequirement._MinimumRank = _MinimumRank;
            return NewRequirement;
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            SubjectRankUnlockRequirementEvaluator NewRequirement = new SubjectRankUnlockRequirementEvaluator();
            NewRequirement._MinimumRank = (Proficiency.ProficiencyRanks)BR.ReadByte();
            return NewRequirement;
        }

        #region Properties

        [Category("Requirement")]
        [Description("The lowest rank of the character in the subject.")]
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
