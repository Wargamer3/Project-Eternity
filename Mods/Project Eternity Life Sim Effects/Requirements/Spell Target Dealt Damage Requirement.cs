using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A moment of a lasting spell: a creature it affects dealt damage, as a curse that blinds it to the creature it damages. The creature is the opponent, the
    // damaged creature the threatened creature.
    public sealed class SpellTargetDealtDamageRequirement : LifeSimRequirement
    {
        public SpellTargetDealtDamageRequirement()
            : this(null)
        {
        }

        public SpellTargetDealtDamageRequirement(LifeSimCharacterParams Params)
            : base(SpellTargetDealtDamageRequirementName, Params)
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
            SpellTargetDealtDamageRequirement NewRequirement = new SpellTargetDealtDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
