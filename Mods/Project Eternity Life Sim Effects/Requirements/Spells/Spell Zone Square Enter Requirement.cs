using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature moves into a 5-foot square of a zone of the spell that counts its squares: its skills add what the spell deals and gives that creature, once for
    // each square.
    public sealed class SpellZoneSquareEnterRequirement : LifeSimRequirement
    {
        public SpellZoneSquareEnterRequirement()
            : this(null)
        {
        }

        public SpellZoneSquareEnterRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneSquareEnterRequirementName, Params)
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
            SpellZoneSquareEnterRequirement NewRequirement = new SpellZoneSquareEnterRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
