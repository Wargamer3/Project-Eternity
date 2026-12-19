using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature enters a zone of the spell, once per round: its skills add what the spell deals and gives that creature.
    public sealed class SpellZoneEnterRequirement : LifeSimRequirement
    {
        public SpellZoneEnterRequirement()
            : this(null)
        {
        }

        public SpellZoneEnterRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneEnterRequirementName, Params)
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
            SpellZoneEnterRequirement NewRequirement = new SpellZoneEnterRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
