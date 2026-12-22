using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature's attack roll, Perception check or skill check has its degree: every other creature of the fight is asked, as one that mocks a critical
    // failure. The check is the trigger's (ReactionTrigger.Check), the creature that rolled it the opponent and the triggering creature.
    public sealed class CheckResultRequirement : LifeSimRequirement
    {
        public CheckResultRequirement()
            : this(null)
        {
        }

        public CheckResultRequirement(LifeSimCharacterParams Params)
            : base(CheckResultRequirementName, Params)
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
            CheckResultRequirement NewRequirement = new CheckResultRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
