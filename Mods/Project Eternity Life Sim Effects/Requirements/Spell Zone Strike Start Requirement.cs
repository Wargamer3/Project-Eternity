using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature starts a Strike in a zone of the spell: its skills add what the spell deals and gives that creature before the Strike is rolled.
    public sealed class SpellZoneStrikeStartRequirement : LifeSimRequirement
    {
        public SpellZoneStrikeStartRequirement()
            : this(null)
        {
        }

        public SpellZoneStrikeStartRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneStrikeStartRequirementName, Params)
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
            SpellZoneStrikeStartRequirement NewRequirement = new SpellZoneStrikeStartRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
