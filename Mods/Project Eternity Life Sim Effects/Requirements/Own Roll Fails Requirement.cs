using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character fails an attack roll, a Perception check or a skill check it can roll again. The check is the trigger's (ReactionTrigger.Check).
    public sealed class OwnRollFailsRequirement : LifeSimRequirement
    {
        public OwnRollFailsRequirement()
            : this(null)
        {
        }

        public OwnRollFailsRequirement(LifeSimCharacterParams Params)
            : base(OwnRollFailsRequirementName, Params)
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
            OwnRollFailsRequirement NewRequirement = new OwnRollFailsRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
