using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature takes a hostile action against others, before it does anything: only those creatures answer, those whose answer needs no reaction, the acting creature
    // their opponent, as a sanctuary that turns an attacker away.
    public sealed class TargetedByHostileActionRequirement : LifeSimRequirement
    {
        public TargetedByHostileActionRequirement()
            : this(null)
        {
        }

        public TargetedByHostileActionRequirement(LifeSimCharacterParams Params)
            : base(TargetedByHostileActionRequirementName, Params)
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
            TargetedByHostileActionRequirement NewRequirement = new TargetedByHostileActionRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
