using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an attack targets the character, before its roll: the character can use a reaction against it.
    public sealed class BeforeTargetedByAttackRequirement : LifeSimRequirement
    {
        public BeforeTargetedByAttackRequirement()
            : this(null)
        {
        }

        public BeforeTargetedByAttackRequirement(LifeSimCharacterParams Params)
            : base(BeforeTargetedByAttackRequirementName, Params)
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
            BeforeTargetedByAttackRequirement NewRequirement = new BeforeTargetedByAttackRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
