using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player cannot use creature cards.
    public sealed class EnchantShrineSilenceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Shrine Silence";

        public EnchantShrineSilenceEffect()
            : base(Name, false)
        {
        }

        public EnchantShrineSilenceEffect(SorcererStreetBattleParams Params)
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
            CreatureCardUseLimitEffect NewCreatureLimitEffect = new CreatureCardUseLimitEffect(Params);
            NewCreatureLimitEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewCreatureLimitEffect.Lifetime[0].LifetimeTypeValue = 3;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewCreatureLimitEffect }, IconHolder.Icons.sprPlayerSilence);
            return "Silence";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantShrineSilenceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
