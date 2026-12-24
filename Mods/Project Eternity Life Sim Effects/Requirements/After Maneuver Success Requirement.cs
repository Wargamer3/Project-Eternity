using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an Athletics maneuver of the character, as a Shove or a Trip, succeeded against its opponent.
    public sealed class AfterManeuverSuccessRequirement : LifeSimRequirement
    {
        public AfterManeuverSuccessRequirement()
            : this(null)
        {
        }

        public AfterManeuverSuccessRequirement(LifeSimCharacterParams Params)
            : base(AfterManeuverSuccessRequirementName, Params)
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
            AfterManeuverSuccessRequirement NewRequirement = new AfterManeuverSuccessRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
