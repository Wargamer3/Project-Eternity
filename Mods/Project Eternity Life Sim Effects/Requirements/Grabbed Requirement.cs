using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment another creature grabs or restrains the character with a Grapple: only the character is asked, the creature its opponent.
    public sealed class GrabbedRequirement : LifeSimRequirement
    {
        public GrabbedRequirement()
            : this(null)
        {
        }

        public GrabbedRequirement(LifeSimCharacterParams Params)
            : base(GrabbedRequirementName, Params)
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
            GrabbedRequirement NewRequirement = new GrabbedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
