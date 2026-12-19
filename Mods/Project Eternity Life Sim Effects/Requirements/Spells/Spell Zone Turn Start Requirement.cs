using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature starts its turn in a zone of the spell: its skills add what the spell deals and gives that creature.
    public sealed class SpellZoneTurnStartRequirement : LifeSimRequirement
    {
        public SpellZoneTurnStartRequirement()
            : this(null)
        {
        }

        public SpellZoneTurnStartRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneTurnStartRequirementName, Params)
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
            SpellZoneTurnStartRequirement NewRequirement = new SpellZoneTurnStartRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
