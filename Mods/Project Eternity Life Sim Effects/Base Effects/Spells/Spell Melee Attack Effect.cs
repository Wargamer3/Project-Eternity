using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell's attack is a melee attack whatever its range, as that of a shadow that strikes the creature it follows: cover from the spell user doesn't count.
    public sealed class SpellMeleeAttackEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Melee Attack";

        public SpellMeleeAttackEffect()
            : base(Name, false)
        {
        }

        public SpellMeleeAttackEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.AttacksInMelee = true;

            return "Melee spell attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellMeleeAttackEffect NewEffect = new SpellMeleeAttackEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
