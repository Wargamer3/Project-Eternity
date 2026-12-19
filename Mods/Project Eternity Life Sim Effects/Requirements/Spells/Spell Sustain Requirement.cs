using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment its user Sustains a spell: its skills add what the spell deals, gives and restores again to each creature it affects.
    public sealed class SpellSustainRequirement : LifeSimRequirement
    {
        public SpellSustainRequirement()
            : this(null)
        {
        }

        public SpellSustainRequirement(LifeSimCharacterParams Params)
            : base(SpellSustainRequirementName, Params)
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
            SpellSustainRequirement NewRequirement = new SpellSustainRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
