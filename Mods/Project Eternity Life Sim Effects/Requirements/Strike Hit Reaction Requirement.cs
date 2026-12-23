using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a Strike of the character has hit, when its weapon offers it a reaction against the creature it struck.
    public sealed class StrikeHitReactionRequirement : LifeSimRequirement
    {
        public StrikeHitReactionRequirement()
            : this(null)
        {
        }

        public StrikeHitReactionRequirement(LifeSimCharacterParams Params)
            : base(StrikeHitReactionRequirementName, Params)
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
            StrikeHitReactionRequirement NewRequirement = new StrikeHitReactionRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
