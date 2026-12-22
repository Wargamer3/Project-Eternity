using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell attack deals half its damage on a failure, but none on a critical failure, as lightning that lashes out at what it misses.
    public sealed class SpellFailedAttackHalfDamageEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Failed Attack Half Damage";

        public SpellFailedAttackHalfDamageEffect()
            : base(Name, false)
        {
        }

        public SpellFailedAttackHalfDamageEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.HalvesDamageOnFailedAttack = true;

            return "Half damage on a failed attack";
        }

        protected override BaseEffect DoCopy()
        {
            SpellFailedAttackHalfDamageEffect NewEffect = new SpellFailedAttackHalfDamageEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
