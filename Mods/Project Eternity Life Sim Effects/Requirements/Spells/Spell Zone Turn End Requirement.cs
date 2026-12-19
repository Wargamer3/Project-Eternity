using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature ends its turn in a zone of the spell: its skills add what the spell deals and gives that creature.
    public sealed class SpellZoneTurnEndRequirement : LifeSimRequirement
    {
        public SpellZoneTurnEndRequirement()
            : this(null)
        {
        }

        public SpellZoneTurnEndRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneTurnEndRequirementName, Params)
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
            SpellZoneTurnEndRequirement NewRequirement = new SpellZoneTurnEndRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
