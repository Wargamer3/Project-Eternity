using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the spell that grants the one being cast keeps a weapon aside, as a vanished weapon its user can draw back.
    public sealed class GrantingSpellKeepsWeaponRequirement : LifeSimRequirement
    {
        public GrantingSpellKeepsWeaponRequirement()
            : this(null)
        {
        }

        public GrantingSpellKeepsWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Granting Spell Keeps Weapon", Params)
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

            return GrantingSpell != null && GrantingSpell.StoredWeapon != null;
        }

        public override BaseSkillRequirement Copy()
        {
            GrantingSpellKeepsWeaponRequirement NewRequirement = new GrantingSpellKeepsWeaponRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
