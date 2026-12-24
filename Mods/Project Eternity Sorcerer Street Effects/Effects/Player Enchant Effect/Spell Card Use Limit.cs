using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player cannot use spells.
    public sealed class SpellCardUseLimitEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Spell Card Use Limit";

        public SpellCardUseLimitEffect()
            : base(Name, false)
        {
        }

        public SpellCardUseLimitEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            Params.GlobalPlayerContext.ActivePlayer.GetCurrentAbilities(LocalContext.EffectActivationPhase).SpellLimit = true;
            return "Spell Card Use Limit";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellCardUseLimitEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
