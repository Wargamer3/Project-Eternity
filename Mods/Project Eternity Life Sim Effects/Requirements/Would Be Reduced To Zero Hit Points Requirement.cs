using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a hurt would bring a creature from above 0 Hit Points to 0, before it is taken: only that creature is asked, as one that keeps 1 Hit Point. The hurt
    // is the trigger's (ReactionTrigger.Hurt), the creature both the character and its opponent.
    public sealed class WouldBeReducedToZeroHitPointsRequirement : LifeSimRequirement
    {
        public WouldBeReducedToZeroHitPointsRequirement()
            : this(null)
        {
        }

        public WouldBeReducedToZeroHitPointsRequirement(LifeSimCharacterParams Params)
            : base(WouldBeReducedToZeroHitPointsRequirementName, Params)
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
            WouldBeReducedToZeroHitPointsRequirement NewRequirement = new WouldBeReducedToZeroHitPointsRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
