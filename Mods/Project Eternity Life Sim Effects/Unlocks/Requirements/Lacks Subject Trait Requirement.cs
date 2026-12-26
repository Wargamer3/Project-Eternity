using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A prerequisite of a feat whose subjects are traits: it is offered for those the character doesn't have, as the ancestries other than its own.
    public sealed class LacksSubjectTraitUnlockRequirementEvaluator : UnlockRequirementEvaluator
    {
        public const string UnlockTypeName = "Lacks Subject Trait";

        public LacksSubjectTraitUnlockRequirementEvaluator()
            : base(UnlockTypeName)
        {
        }

        public override bool CanBeUnlocked()
        {
            return true;
        }

        public override bool AllowsSubject(string Subject)
        {
            return !Params.Owner.HasCreatureTrait(Subject);
        }

        protected override void DoWrite(BinaryWriter BW)
        {
        }

        public override UnlockRequirementEvaluator Copy()
        {
            return new LacksSubjectTraitUnlockRequirementEvaluator();
        }

        public override UnlockRequirementEvaluator LoadCopy(BinaryReader BR)
        {
            return new LacksSubjectTraitUnlockRequirementEvaluator();
        }
    }
}
