using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature the spell affects ends its turn: its skills add what the spell deals and gives that creature, such as damage unless it moved.
    public sealed class SpellTargetTurnEndRequirement : LifeSimRequirement
    {
        public SpellTargetTurnEndRequirement()
            : this(null)
        {
        }

        public SpellTargetTurnEndRequirement(LifeSimCharacterParams Params)
            : base(SpellTargetTurnEndRequirementName, Params)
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
            SpellTargetTurnEndRequirement NewRequirement = new SpellTargetTurnEndRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
