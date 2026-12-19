using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the attack the character used a reaction against has missed. For the skills that follow the effect of that reaction.
    public sealed class AfterTargetedAttackMissedRequirement : LifeSimRequirement
    {
        public AfterTargetedAttackMissedRequirement()
            : this(null)
        {
        }

        public AfterTargetedAttackMissedRequirement(LifeSimCharacterParams Params)
            : base(AfterTargetedAttackMissedRequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            AfterTargetedAttackMissedRequirement NewRequirement = new AfterTargetedAttackMissedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
