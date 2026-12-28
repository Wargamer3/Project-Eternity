using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check its user makes for the spell uses its spell attack modifier, as to help an ally with a vision of the fight. Goes after Life Sim Spell User Check.
    public sealed class SpellCheckUsesSpellAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Check Uses Spell Attack";

        public SpellCheckUsesSpellAttackEffect()
            : base(Name, false)
        {
        }

        public SpellCheckUsesSpellAttackEffect(LifeSimCharacterParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        protected override string DoExecuteEffect()
        {
            Params.SpellCastContext.Outcome.UserCheck.UsesSpellAttack = true;
            Params.SpellCastContext.Outcome.UserCheck.SpellAttackModifier = Params.SpellCastContext.LastingSpell.SpellUser.Combat.GetBestSpellAttackModifier();
            return "Spell attack modifier";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCheckUsesSpellAttackEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
