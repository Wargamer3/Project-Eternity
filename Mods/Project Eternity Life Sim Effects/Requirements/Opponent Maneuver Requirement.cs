using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature the character watches starts a maneuver that is neither a move action nor a manipulate action, as an Escape.
    public sealed class OpponentManeuverRequirement : LifeSimRequirement
    {
        public OpponentManeuverRequirement()
            : this(null)
        {
        }

        public OpponentManeuverRequirement(LifeSimCharacterParams Params)
            : base(OpponentManeuverRequirementName, Params)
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
            OpponentManeuverRequirement NewRequirement = new OpponentManeuverRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
