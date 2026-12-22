using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects seem to have fallen dead: while it lasts, their enemies don't look for them where they last placed them. Added at the Spell Cast
    // moment.
    public sealed class SpellFeignsDeathEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Feigns Death";

        public SpellFeignsDeathEffect()
            : base(Name, false)
        {
        }

        public SpellFeignsDeathEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.FeignsDeath = true;

            return "Feigns death";
        }

        protected override BaseEffect DoCopy()
        {
            SpellFeignsDeathEffect NewEffect = new SpellFeignsDeathEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
