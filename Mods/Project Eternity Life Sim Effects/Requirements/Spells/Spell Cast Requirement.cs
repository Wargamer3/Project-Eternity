using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a spell is cast: its skills add what it deals, gives and restores, and the range it has.
    public sealed class SpellCastRequirement : LifeSimRequirement
    {
        public SpellCastRequirement()
            : this(null)
        {
        }

        public SpellCastRequirement(LifeSimCharacterParams Params)
            : base(SpellCastRequirementName, Params)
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
            SpellCastRequirement NewRequirement = new SpellCastRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
