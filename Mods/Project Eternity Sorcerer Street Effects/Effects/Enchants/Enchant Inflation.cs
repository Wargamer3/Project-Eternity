using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//The player's creature and item cards cost 130% of their price.
    public sealed class EnchantInflationEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Inflation";

        public EnchantInflationEffect()
            : base(Name, false)
        {
        }

        public EnchantInflationEffect(SorcererStreetBattleParams Params)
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
            SetCreatureCostEffect NewCreatureCostEffect = new SetCreatureCostEffect(Params, 1.3f);
            NewCreatureCostEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewCreatureCostEffect.Lifetime[0].LifetimeTypeValue = 3;

            SetItemCostEffect NewItemCostEffect = new SetItemCostEffect(Params, 1.3f);
            NewItemCostEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewItemCostEffect.Lifetime[0].LifetimeTypeValue = 3;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new List<BaseEffect>() { NewCreatureCostEffect, NewItemCostEffect }, IconHolder.Icons.sprPlayerWaste);
            return "Inflation";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantInflationEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
