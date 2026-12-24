using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment something the character did showed it to the last foe it was hidden from, as a Strike or a step out of its cover. The opponent is the character itself.
    public sealed class LeavesHidingRequirement : LifeSimRequirement
    {
        public LeavesHidingRequirement()
            : this(null)
        {
        }

        public LeavesHidingRequirement(LifeSimCharacterParams Params)
            : base(LeavesHidingRequirementName, Params)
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
            LeavesHidingRequirement NewRequirement = new LeavesHidingRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
