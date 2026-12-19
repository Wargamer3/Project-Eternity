using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature the spell affects starts its turn: its skills add what the spell deals and gives that creature, such as a save it attempts each turn.
    public sealed class SpellTargetTurnStartRequirement : LifeSimRequirement
    {
        public SpellTargetTurnStartRequirement()
            : this(null)
        {
        }

        public SpellTargetTurnStartRequirement(LifeSimCharacterParams Params)
            : base(SpellTargetTurnStartRequirementName, Params)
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
            SpellTargetTurnStartRequirement NewRequirement = new SpellTargetTurnStartRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
