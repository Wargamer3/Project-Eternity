using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player cannot invade.
    public sealed class EnchantFearEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Fear";

        public EnchantFearEffect()
            : base(Name, false)
        {
        }

        public EnchantFearEffect(SorcererStreetBattleParams Params)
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
            InvasionLimitEffect NewInvasionLimitEffect = new InvasionLimitEffect(Params);
            NewInvasionLimitEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewInvasionLimitEffect.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewInvasionLimitEffect }, IconHolder.Icons.sprPlayerFear);
            return "Fear";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantFearEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
