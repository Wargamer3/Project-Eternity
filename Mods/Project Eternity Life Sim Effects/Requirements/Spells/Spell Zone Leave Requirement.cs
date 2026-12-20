using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature leaves a zone of the spell, such as an ally stepping out of the emanation that makes it invisible.
    public sealed class SpellZoneLeaveRequirement : LifeSimRequirement
    {
        public SpellZoneLeaveRequirement()
            : this(null)
        {
        }

        public SpellZoneLeaveRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneLeaveRequirementName, Params)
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
            return new SpellZoneLeaveRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
