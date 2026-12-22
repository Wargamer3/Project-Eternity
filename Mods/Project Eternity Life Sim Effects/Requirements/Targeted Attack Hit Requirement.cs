using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an attack hits, once the reactions to a hit that would land are over and before its damage roll: every creature of the fight is asked, as one that
    // delays the hit's consequence.
    public sealed class TargetedAttackHitRequirement : LifeSimRequirement
    {
        public TargetedAttackHitRequirement()
            : this(null)
        {
        }

        public TargetedAttackHitRequirement(LifeSimCharacterParams Params)
            : base(TargetedAttackHitRequirementName, Params)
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
            TargetedAttackHitRequirement NewRequirement = new TargetedAttackHitRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
