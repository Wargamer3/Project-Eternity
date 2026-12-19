using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ConvertSymbolsToGoldEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Convert Symbols To Gold";
        private const int SymbolsPerEffectiveness = 10;

        public sealed class SymbolHolding
        {
            public readonly Area Area;
            public readonly CreatureCard.ElementalAffinity Element;
            public readonly int Count;

            public SymbolHolding(Area Area, CreatureCard.ElementalAffinity Element, int Count)
            {
                this.Area = Area;
                this.Element = Element;
                this.Count = Count;
            }
        }

        public ConvertSymbolsToGoldEffect()
            : base(Name, false)
        {
        }

        public ConvertSymbolsToGoldEffect(SorcererStreetBattleParams Params)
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

        public List<SymbolHolding> GetOwnedSymbolHoldings(Player SymbolOwner)
        {
            List<SymbolHolding> ListSymbolHolding = new List<SymbolHolding>();
            foreach (Area MarketArea in Params.Map.ListArea)
            {
                foreach (CreatureCard.ElementalAffinity Element in SymbolMarket.Elements)
                {
                    int Count = SymbolOwner.GetOwnedSymbols(MarketArea, Element);
                    if (Count > 0)
                    {
                        ListSymbolHolding.Add(new SymbolHolding(MarketArea, Element, Count));
                    }
                }
            }
            return ListSymbolHolding;
        }


        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            int MinimumSymbols = Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness * SymbolsPerEffectiveness;
            if (SpellContext.Target.TeamIndex != SpellContext.SpellUser.TeamIndex && Params.Map.SymbolEconomy.GetHoldingCount(SpellContext.Target) <= MinimumSymbols)
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            List<SymbolHolding> ListSymbolHolding = GetOwnedSymbolHoldings(SpellContext.Target);
            if (ListSymbolHolding.Count == 0)
            {
                return true;
            }

            long TotalValue = 0;
            foreach (SymbolHolding ActiveHolding in ListSymbolHolding)
            {
                int Price = Params.Map.SymbolEconomy.GetMarket(ActiveHolding.Area).GetPrice(ActiveHolding.Element);
                long Liquidity = 0;
                if (SpellContext.Target.Gold < 200)
                {
                    Liquidity = Math.Min(200 - SpellContext.Target.Gold, Convert.ToInt64(ActiveHolding.Count) * Price);
                }
                TotalValue += Liquidity - ActiveHolding.Count * 2L;
            }

            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, TotalValue / ListSymbolHolding.Count);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SymbolOwner = LocalContext.SpellContext.Target;
            List<SymbolHolding> ListSymbolHolding = GetOwnedSymbolHoldings(SymbolOwner);
            if (ListSymbolHolding.Count == 0)
            {
                return null;
            }

            SymbolHolding SoldHolding = ListSymbolHolding[RandomHelper.Next(ListSymbolHolding.Count)];
            if (!Params.Map.SymbolEconomy.Sell(SymbolOwner, SoldHolding.Area, SoldHolding.Element, SoldHolding.Count))
            {
                return null;
            }

            return "Converted " + SoldHolding.Count + " " + SoldHolding.Element + " symbols to magic";
        }

        protected override BaseEffect DoCopy()
        {
            return new ConvertSymbolsToGoldEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
