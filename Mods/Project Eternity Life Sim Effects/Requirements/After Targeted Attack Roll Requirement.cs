using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an attack has been rolled, hit or miss, before its damage is applied: every creature of the fight is asked, as one that reloads an ally's weapon
    // once it shot.
    public sealed class AfterTargetedAttackRollRequirement : LifeSimRequirement
    {
        public AfterTargetedAttackRollRequirement()
            : this(null)
        {
        }

        public AfterTargetedAttackRollRequirement(LifeSimCharacterParams Params)
            : base(AfterTargetedAttackRollRequirementName, Params)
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
            AfterTargetedAttackRollRequirement NewRequirement = new AfterTargetedAttackRollRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
