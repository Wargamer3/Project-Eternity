using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an attack would hit, once its target kept its roll and before its damage: every creature of the fight is asked, as one that repels a metal weapon
    // away from an ally. A reaction can still raise the target's Armor Class against it.
    public sealed class TargetedAttackWouldHitRequirement : LifeSimRequirement
    {
        public TargetedAttackWouldHitRequirement()
            : this(null)
        {
        }

        public TargetedAttackWouldHitRequirement(LifeSimCharacterParams Params)
            : base(TargetedAttackWouldHitRequirementName, Params)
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
            TargetedAttackWouldHitRequirement NewRequirement = new TargetedAttackWouldHitRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
