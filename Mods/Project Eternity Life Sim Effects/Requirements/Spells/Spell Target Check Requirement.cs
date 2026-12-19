using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the game checks whether a spell can affect a creature, run for its target and each creature in its area. The creature is the opponent.
    public sealed class SpellTargetCheckRequirement : LifeSimRequirement
    {
        public SpellTargetCheckRequirement()
            : this(null)
        {
        }

        public SpellTargetCheckRequirement(LifeSimCharacterParams Params)
            : base(SpellTargetCheckRequirementName, Params)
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
            SpellTargetCheckRequirement NewRequirement = new SpellTargetCheckRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
