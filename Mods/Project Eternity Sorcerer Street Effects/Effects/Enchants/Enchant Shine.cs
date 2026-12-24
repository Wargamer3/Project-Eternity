using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //For 2 rounds, the price of every symbol rises by 50%.
    public sealed class EnchantShineEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Shine";

        public EnchantShineEffect()
            : base(Name, false)
        {
        }

        public EnchantShineEffect(SorcererStreetBattleParams Params)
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

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            SymbolEconomy Economy = Params.Map.SymbolEconomy;
            long HoldingValue = 0;
            foreach (Player SymbolOwner in Params.Map.ListPlayer)
            {
                if (SymbolOwner.TeamIndex == SpellContext.SpellUser.TeamIndex)
                {
                    HoldingValue += Economy.GetHoldingValue(SymbolOwner);
                }
                else
                {
                    HoldingValue -= Economy.GetHoldingValue(SymbolOwner);
                }
            }

            //The prices fall back after 2 rounds, so only half of the increase counts.
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(HoldingValue / 4);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SymbolPriceIncreaseEffect PriceIncrease = new SymbolPriceIncreaseEffect(Params, 50);
            PriceIncrease.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            PriceIncrease.Lifetime[0].LifetimeTypeValue = 2;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, PriceIncrease, IconHolder.Icons.sprPlayerHighPriceIncrease);
            return "Shine";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantShineEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
