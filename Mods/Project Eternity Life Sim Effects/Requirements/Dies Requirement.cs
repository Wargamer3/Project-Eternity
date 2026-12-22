using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature died: every other creature of the fight is asked, the dead creature its opponent and the triggering creature.
    public sealed class DiesRequirement : LifeSimRequirement
    {
        public DiesRequirement()
            : this(null)
        {
        }

        public DiesRequirement(LifeSimCharacterParams Params)
            : base(DiesRequirementName, Params)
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
            DiesRequirement NewRequirement = new DiesRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
