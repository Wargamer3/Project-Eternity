using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature is about to attempt a saving throw, before it is rolled: every creature of the fight is asked, the creature saving first and the source
    // of the effect last, as one that steadies an ally against a spell. The reactions used reach the creature saving (LifeSimSaveContext).
    public sealed class BeforeSaveRequirement : LifeSimRequirement
    {
        public BeforeSaveRequirement()
            : this(null)
        {
        }

        public BeforeSaveRequirement(LifeSimCharacterParams Params)
            : base(BeforeSaveRequirementName, Params)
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
            BeforeSaveRequirement NewRequirement = new BeforeSaveRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
