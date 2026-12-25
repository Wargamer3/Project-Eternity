using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character made a check: an attack roll, a Perception check or a skill check, whose skill, action and degree the other requirements read (Check Skill,
    // Check Action, Check Degree). The opponent is the creature the check was against, or the character itself.
    public sealed class MadeCheckRequirement : LifeSimRequirement
    {
        public MadeCheckRequirement()
            : this(null)
        {
        }

        public MadeCheckRequirement(LifeSimCharacterParams Params)
            : base(MadeCheckRequirementName, Params)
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
            MadeCheckRequirement NewRequirement = new MadeCheckRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
