using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature starts to Cast a Spell in a zone of the spell: its skills add what the spell deals and gives that creature before its own spell takes effect.
    public sealed class SpellZoneCastStartRequirement : LifeSimRequirement
    {
        public SpellZoneCastStartRequirement()
            : this(null)
        {
        }

        public SpellZoneCastStartRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneCastStartRequirementName, Params)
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
            SpellZoneCastStartRequirement NewRequirement = new SpellZoneCastStartRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
