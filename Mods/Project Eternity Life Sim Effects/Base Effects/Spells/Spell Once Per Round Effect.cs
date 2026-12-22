using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell is cast at most once each round, as the action a longer spell gives its user while it lasts. Added at the Spell Cast moment.
    public sealed class SpellOncePerRoundEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Once Per Round";

        public SpellOncePerRoundEffect()
            : base(Name, false)
        {
        }

        public SpellOncePerRoundEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.CastsOncePerRound = true;

            return "Once per round";
        }

        protected override BaseEffect DoCopy()
        {
            SpellOncePerRoundEffect NewEffect = new SpellOncePerRoundEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
