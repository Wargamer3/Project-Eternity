using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature would die, its death held: every other creature of the fight is asked, as one that prevents it. The death is the trigger's
    // (ReactionTrigger.Death), the dying creature the opponent and the triggering creature.
    public sealed class WouldDieRequirement : LifeSimRequirement
    {
        public WouldDieRequirement()
            : this(null)
        {
        }

        public WouldDieRequirement(LifeSimCharacterParams Params)
            : base(WouldDieRequirementName, Params)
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
            WouldDieRequirement NewRequirement = new WouldDieRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
