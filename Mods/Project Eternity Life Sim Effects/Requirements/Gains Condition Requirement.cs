using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature gains a condition it didn't have: every other creature is asked, as one that feeds on a creature's fear. The condition is the trigger's
    // (ReactionTrigger.GainedCondition), the creature the opponent and the triggering creature.
    public sealed class GainsConditionRequirement : LifeSimRequirement
    {
        public GainsConditionRequirement()
            : this(null)
        {
        }

        public GainsConditionRequirement(LifeSimCharacterParams Params)
            : base(GainsConditionRequirementName, Params)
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
            GainsConditionRequirement NewRequirement = new GainsConditionRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
