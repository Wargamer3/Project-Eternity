using System;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SellMostOwnedSymbolsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Sell Most Owned Symbols";

        private int _MaximumSymbols = 20;
        private int _GoldPerSymbol = 10;

        public SellMostOwnedSymbolsEffect()
            : this(null)
        {
        }

        public SellMostOwnedSymbolsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MaximumSymbols = BR.ReadInt32();
            _GoldPerSymbol = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MaximumSymbols);
            BW.Write(_GoldPerSymbol);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext == null)
            {
                return false;
            }

            SymbolEconomy SymbolEconomy = Params.Map.SymbolEconomy;
            int SymbolCount = SymbolEconomy.GetLargestHolding(Preview.SpellContext.Target, out Area MarketArea, out CreatureCard.ElementalAffinity Element);
            if (SymbolCount == 0)
            {
                Preview.TargetExcludedByAI = true;
                return true;
            }

            long TargetGoldEstimate = Math.Min(SymbolCount, _MaximumSymbols) * Convert.ToInt64(_GoldPerSymbol - SymbolEconomy.GetMarket(MarketArea).GetPrice(Element));
            Preview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(Preview.SpellContext, TargetGoldEstimate));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            Player SymbolOwner = LocalContext.SpellContext.Target;
            int SymbolCount = Map.SymbolEconomy.GetLargestHolding(SymbolOwner, out Area MarketArea, out CreatureCard.ElementalAffinity Element);
            if (SymbolCount == 0)
            {
                return null;
            }

            int SoldSymbolCount = Math.Min(SymbolCount, _MaximumSymbols);
            SymbolOwner.ChangeOwnedSymbols(MarketArea, Element, -SoldSymbolCount);
            SymbolOwner.Gold += SoldSymbolCount * _GoldPerSymbol;
            Map.UpdateTotalMagic();
            return "Sold " + SoldSymbolCount + " " + Element + " symbols";
        }

        protected override BaseEffect DoCopy()
        {
            SellMostOwnedSymbolsEffect NewEffect = new SellMostOwnedSymbolsEffect(Params);
            NewEffect.DoCopyMembers(this);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SellMostOwnedSymbolsEffect SourceEffect = (SellMostOwnedSymbolsEffect)Copy;
            _MaximumSymbols = SourceEffect._MaximumSymbols;
            _GoldPerSymbol = SourceEffect._GoldPerSymbol;
        }

        #region Properties

        [Category("Effects")]
        [Description("Maximum number of symbols the player sells.")]
        [DefaultValue(20)]
        public int MaximumSymbols
        {
            get
            {
                return _MaximumSymbols;
            }
            set
            {
                _MaximumSymbols = value;
            }
        }

        [Category("Effects")]
        [Description("Gold the player receives for each sold symbol, whatever the market price.")]
        [DefaultValue(10)]
        public int GoldPerSymbol
        {
            get
            {
                return _GoldPerSymbol;
            }
            set
            {
                _GoldPerSymbol = value;
            }
        }

        #endregion
    }
}
