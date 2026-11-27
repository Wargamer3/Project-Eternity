using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ReduceSymbolPricesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Reduce Symbol Prices";

        private const byte MatchOpponentElementFlag = 0x80;

        private int _Percent;
        private bool _MatchOpponentElement;

        public ReduceSymbolPricesEffect()
            : base(Name, false)
        {
        }

        public ReduceSymbolPricesEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            byte Settings = BR.ReadByte();
            Percent = Settings & ~MatchOpponentElementFlag;
            MatchOpponentElement = (Settings & MatchOpponentElementFlag) != 0;
        }

        protected override void Save(BinaryWriter BW)
        {
            int Settings = Percent;
            if (MatchOpponentElement)
            {
                Settings |= MatchOpponentElementFlag;
            }
            BW.Write(Convert.ToByte(Settings));
        }

        public override bool CanActivate()
        {
            return Percent >= 0 && Percent <= 100;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            if (!MatchOpponentElement)
            {
                Params.Map.SymbolEconomy.ReducePrices(Percent);
                return "Reduce symbol prices";
            }

            BattleCreatureInfo Opponent = LocalContext.OpponentCreature;
            CreatureCard.ElementalAffinity[] ArrayOpponentElement = Opponent.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).ArrayElementAffinity;

            List<CreatureCard.ElementalAffinity> ListMarketElement = new List<CreatureCard.ElementalAffinity>();
            foreach (CreatureCard.ElementalAffinity MarketElement in SymbolMarket.Elements)
            {
                if (Array.IndexOf(ArrayOpponentElement, MarketElement) >= 0)
                {
                    ListMarketElement.Add(MarketElement);
                }
            }
            if (ListMarketElement.Count == 0)
            {
                return string.Empty;
            }

            CreatureCard.ElementalAffinity Element = ListMarketElement[RandomHelper.Next(ListMarketElement.Count)];
            Params.Map.SymbolEconomy.ReducePrices(Percent, Element);
            return $"{Element} symbol prices fell by {Percent}%.";
        }

        protected override BaseEffect DoCopy()
        {
            return new ReduceSymbolPricesEffect(Params) { Percent = Percent, MatchOpponentElement = MatchOpponentElement };
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ReduceSymbolPricesEffect Source = (ReduceSymbolPricesEffect)Copy;
            Percent = Source.Percent;
            MatchOpponentElement = Source.MatchOpponentElement;
        }

        #region Properties

        [Category("Effects")]
        [Description("The percentage by which symbol prices decrease.")]
        [DefaultValue(0)]
        public int Percent
        {
            get
            {
                return _Percent;
            }
            set
            {
                _Percent = value;
            }
        }

        [Category("Effects")]
        [Description("Choose one of the opponent's elements at random and reduce its price in every area.")]
        [DefaultValue(false)]
        public bool MatchOpponentElement
        {
            get
            {
                return _MatchOpponentElement;
            }
            set
            {
                _MatchOpponentElement = value;
            }
        }

        #endregion
    }
}
