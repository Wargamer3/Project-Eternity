using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A moment of a lasting spell: a Strike of a creature it affects damaged a creature, which is the opponent, as one a wisp of fire then flies at.
    public sealed class SpellTargetStrikeDamageRequirement : LifeSimRequirement
    {
        public SpellTargetStrikeDamageRequirement()
            : this(null)
        {
        }

        public SpellTargetStrikeDamageRequirement(LifeSimCharacterParams Params)
            : base(SpellTargetStrikeDamageRequirementName, Params)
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
            SpellTargetStrikeDamageRequirement NewRequirement = new SpellTargetStrikeDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
