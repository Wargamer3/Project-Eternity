using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment another creature is about to move the character, as with a Shove: it alone is asked. The movement is the trigger's (ReactionTrigger.ForcedMovement).
    public sealed class WouldBeMovedRequirement : LifeSimRequirement
    {
        public WouldBeMovedRequirement()
            : this(null)
        {
        }

        public WouldBeMovedRequirement(LifeSimCharacterParams Params)
            : base(WouldBeMovedRequirementName, Params)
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
            WouldBeMovedRequirement NewRequirement = new WouldBeMovedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
