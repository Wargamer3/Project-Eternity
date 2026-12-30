using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell that grants the action keeps a d20 its user can still use for its next check (Life Sim Spell Keeps Roll).
    public sealed class GrantingSpellKeepsRollRequirement : LifeSimRequirement
    {
        public GrantingSpellKeepsRollRequirement()
            : this(null)
        {
        }

        public GrantingSpellKeepsRollRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Granting Spell Keeps Roll", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            ActiveSpell GrantingSpell = Params.SpellCastContext.LastingSpell.SourceCastableSpell.GrantingSpell;
            return GrantingSpell != null && GrantingSpell.KeptRoll != null && GrantingSpell.KeptRoll.CanArm();
        }

        public override BaseSkillRequirement Copy()
        {
            return new GrantingSpellKeepsRollRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
