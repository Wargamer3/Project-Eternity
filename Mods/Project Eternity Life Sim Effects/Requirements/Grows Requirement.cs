using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a polymorph effect made the character bigger. Only the character itself is asked.
    public sealed class GrowsRequirement : LifeSimRequirement
    {
        public GrowsRequirement()
            : this(null)
        {
        }

        public GrowsRequirement(LifeSimCharacterParams Params)
            : base(GrowsRequirementName, Params)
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
            GrowsRequirement NewRequirement = new GrowsRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
