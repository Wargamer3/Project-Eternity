using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an ally in the fight, the opponent, fails a Perception check or a skill check that it doesn't roll again itself. The check is the trigger's
    // (ReactionTrigger.Check).
    public sealed class AllyRollFailsRequirement : LifeSimRequirement
    {
        public AllyRollFailsRequirement()
            : this(null)
        {
        }

        public AllyRollFailsRequirement(LifeSimCharacterParams Params)
            : base(AllyRollFailsRequirementName, Params)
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
            AllyRollFailsRequirement NewRequirement = new AllyRollFailsRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
