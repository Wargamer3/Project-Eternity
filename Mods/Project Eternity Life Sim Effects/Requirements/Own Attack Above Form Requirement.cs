using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The attack modifier of the spell user's own unarmed attacks is higher than that of the battle form the spell gives it, which then uses it. Read at the Spell Cast or the
    // Shapes Spell moment, once the form is given.
    public sealed class OwnAttackAboveFormRequirement : LifeSimRequirement
    {
        public OwnAttackAboveFormRequirement()
            : this(null)
        {
        }

        public OwnAttackAboveFormRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Own Attack Above Form", Params)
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
            ActiveSpell FormSpell = Params.SpellCastContext.LastingSpell;
            return FormSpell.Form != null && FormSpell.SpellUser.BattleForm.GetOwnAttackModifier(FormSpell.Form) > FormSpell.Form.AttackModifier;
        }

        public override BaseSkillRequirement Copy()
        {
            OwnAttackAboveFormRequirement NewRequirement = new OwnAttackAboveFormRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
