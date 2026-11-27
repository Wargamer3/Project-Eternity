using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player collects 130% of their tolls.
    public sealed class EnchantHighPriceIncreaseEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant High Price Increase";

        public EnchantHighPriceIncreaseEffect()
            : base(Name, false)
        {
        }

        public EnchantHighPriceIncreaseEffect(SorcererStreetBattleParams Params)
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
            SetCollectedTollEffect NewCollectedTollEffect = new SetCollectedTollEffect(Params, 1.3f);
            NewCollectedTollEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewCollectedTollEffect.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewCollectedTollEffect }, IconHolder.Icons.sprPlayerHighPriceIncrease);
            return "High Price Increase";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantHighPriceIncreaseEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
