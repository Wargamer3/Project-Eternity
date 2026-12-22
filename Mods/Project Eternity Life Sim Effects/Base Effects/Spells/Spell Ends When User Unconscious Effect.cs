using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends once its user falls unconscious, as fire it ate and holds in. Added at the Spell Cast moment.
    public sealed class SpellEndsWhenUserUnconsciousEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends When User Unconscious";

        public SpellEndsWhenUserUnconsciousEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWhenUserUnconsciousEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.EndsWhenUserUnconscious = true;

            return "Ends when unconscious";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsWhenUserUnconsciousEffect NewEffect = new SpellEndsWhenUserUnconsciousEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
