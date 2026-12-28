using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell that grants the action affects the character that uses it, and not only its caster, as a companion whose roar comes from a spell of its master.
    public sealed class CharacterAffectedByGrantingSpellRequirement : LifeSimRequirement
    {
        public CharacterAffectedByGrantingSpellRequirement()
            : this(null)
        {
        }

        public CharacterAffectedByGrantingSpellRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Affected By Granting Spell", Params)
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
            ActiveSpell GrantingSpell = Params.SpellCastContext.GrantingSpell;
            return GrantingSpell != null && GrantingSpell.ListAffected.Contains(Params.BattleContext.Self);
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterAffectedByGrantingSpellRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
