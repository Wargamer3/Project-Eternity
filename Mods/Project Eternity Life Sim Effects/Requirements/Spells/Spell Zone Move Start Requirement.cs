using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a creature begins a move action in a zone of the spell, or enters it during one: its skills add what the spell deals and gives that creature before it moves on.
    public sealed class SpellZoneMoveStartRequirement : LifeSimRequirement
    {
        public SpellZoneMoveStartRequirement()
            : this(null)
        {
        }

        public SpellZoneMoveStartRequirement(LifeSimCharacterParams Params)
            : base(SpellZoneMoveStartRequirementName, Params)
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
            SpellZoneMoveStartRequirement NewRequirement = new SpellZoneMoveStartRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
