using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment another creature touches the character, with a touch spell or a maneuver made with its body, as a Grapple: only the character is asked, the creature its opponent.
    // An attack that hits isn't one (After Strike Received).
    public sealed class TouchedRequirement : LifeSimRequirement
    {
        public TouchedRequirement()
            : this(null)
        {
        }

        public TouchedRequirement(LifeSimCharacterParams Params)
            : base(TouchedRequirementName, Params)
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
            TouchedRequirement NewRequirement = new TouchedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
