using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a section of the spell's barrier is destroyed: its skills add what the spell deals and gives each creature in the space of the section or adjacent to it.
    public sealed class BarrierSectionDestroyedRequirement : LifeSimRequirement
    {
        public BarrierSectionDestroyedRequirement()
            : this(null)
        {
        }

        public BarrierSectionDestroyedRequirement(LifeSimCharacterParams Params)
            : base(BarrierSectionDestroyedRequirementName, Params)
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
            BarrierSectionDestroyedRequirement NewRequirement = new BarrierSectionDestroyedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
