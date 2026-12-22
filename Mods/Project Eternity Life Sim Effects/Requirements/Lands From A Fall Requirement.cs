using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature lands from a fall that would hurt it, before the fall's damage: every creature is asked, the falling one first, as one that slows the fall.
    // The landing is the trigger's (ReactionTrigger.Landing), the falling creature the opponent and the triggering creature.
    public sealed class LandsFromFallRequirement : LifeSimRequirement
    {
        public LandsFromFallRequirement()
            : this(null)
        {
        }

        public LandsFromFallRequirement(LifeSimCharacterParams Params)
            : base(LandsFromFallRequirementName, Params)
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
            LandsFromFallRequirement NewRequirement = new LandsFromFallRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
