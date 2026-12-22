using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a hurt brought a creature to 0 Hit Points: every other creature of the fight is asked, the creature its opponent and the triggering creature.
    public sealed class ReducedToZeroHitPointsRequirement : LifeSimRequirement
    {
        public ReducedToZeroHitPointsRequirement()
            : this(null)
        {
        }

        public ReducedToZeroHitPointsRequirement(LifeSimCharacterParams Params)
            : base(ReducedToZeroHitPointsRequirementName, Params)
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
            ReducedToZeroHitPointsRequirement NewRequirement = new ReducedToZeroHitPointsRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
