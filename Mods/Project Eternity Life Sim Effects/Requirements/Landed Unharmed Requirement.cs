using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character landed from a long fall that did it no damage, as one that rolls on. Only the character that fell is asked.
    // The landing is the trigger's (ReactionTrigger.Landing).
    public sealed class LandedUnharmedRequirement : LifeSimRequirement
    {
        public LandedUnharmedRequirement()
            : this(null)
        {
        }

        public LandedUnharmedRequirement(LifeSimCharacterParams Params)
            : base(LandedUnharmedRequirementName, Params)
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
            return new LandedUnharmedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
