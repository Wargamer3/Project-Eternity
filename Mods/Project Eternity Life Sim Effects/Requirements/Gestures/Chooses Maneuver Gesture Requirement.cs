using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a character is about to make a maneuver, as a Trip, and its gesture is chosen: the usual choices run first (Effect Chains/Gestures), then the traits and feats of
    // the character.
    public sealed class ChoosesManeuverGestureRequirement : LifeSimRequirement
    {
        public ChoosesManeuverGestureRequirement()
            : this(null)
        {
        }

        public ChoosesManeuverGestureRequirement(LifeSimCharacterParams Params)
            : base(ChoosesManeuverGestureRequirementName, Params)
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
            ChoosesManeuverGestureRequirement NewRequirement = new ChoosesManeuverGestureRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
