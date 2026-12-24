using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends with the fight, even with time left, as a rage. Added at the Spell Cast moment.
    public sealed class SpellEndsWithFightEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends With Fight";

        public SpellEndsWithFightEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWithFightEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.EndsWithFight = true;
            return "Ends with the fight";
        }

        protected override BaseEffect DoCopy()
        {
            SpellEndsWithFightEffect NewEffect = new SpellEndsWithFightEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
