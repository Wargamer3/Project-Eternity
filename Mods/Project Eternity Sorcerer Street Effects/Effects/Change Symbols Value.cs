using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Operators;
using System.Collections.Generic;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;
using System.Globalization;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeSymbolsValueEffect : SorcererStreetEffect
    {
        public enum Targets { Terrain, All, Fire, Water, Earth, Air, Neutral, OpponentElement }

        public static string Name = "Sorcerer Street Change Symbols Value";

        private Targets _Target;
        private SignOperators _SignOperator;
        private string _SymbolsValue;


        public ChangeSymbolsValueEffect()
            : base(Name, false)
        {
            _Target = Targets.Terrain;
            _SignOperator = SignOperators.PlusEqual;
            _SymbolsValue = string.Empty;
        }

        public ChangeSymbolsValueEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Target = Targets.Terrain;
            _SignOperator = SignOperators.PlusEqual;
            _SymbolsValue = string.Empty;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _SignOperator = (SignOperators)BR.ReadByte();
            _SymbolsValue = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_SignOperator);
            BW.Write(_SymbolsValue);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AISpellPreview.SpellContext;
            long EstimatedGoldValue = 0;
            if (_Target == Targets.Terrain || _Target == Targets.OpponentElement || !decimal.TryParse(_SymbolsValue, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal Multiplier))
            {
                return false;
            }

            SorcererStreetMap Map = Params.Map;
            ValueModifier PriceChange = new ValueModifier(_SignOperator, Multiplier);
            ElementalAffinity TargetElement = GetTargetElement();

            foreach (Area MarketArea in Map.ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    if (_Target != Targets.All && TargetElement != Element)
                    {
                        continue;
                    }
                    int Price = Market.GetPrice(Element);
                    int PriceDelta = Math.Max(1, PriceChange.ApplyModifier(Price)) - Price;
                    foreach (Player Owner in Map.ListPlayer)
                    {
                        long HoldingValue = Convert.ToInt64(PriceDelta) * Owner.GetOwnedSymbols(MarketArea, Element);
                        if (Owner.TeamIndex == SpellContext.SpellUser.TeamIndex)
                        {
                            EstimatedGoldValue += HoldingValue;
                        }
                        else
                        {
                            EstimatedGoldValue -= HoldingValue;
                        }
                    }
                }
            }

            Params.AISpellPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            Map.UpdateTotalMagic();

            decimal SymbolPriceOperand = decimal.Parse(Params.ActiveParser.Evaluate(_SymbolsValue), CultureInfo.InvariantCulture);
            IEnumerable<Area> ListArea = Map.ListArea;
            IEnumerable<ElementalAffinity> ListElement = SymbolMarket.Elements;
            if (_Target == Targets.Terrain)
            {
                TerrainSorcererStreet Terrain = LocalContext.ActiveTerrain;
                Area Area = Map.GetTerrainArea(Terrain);
                if (Area == null)
                {
                    return null;
                }

                ElementalAffinity Element = Map.SymbolEconomy.GetSymbolElement(Terrain);
                if (Element == ElementalAffinity.Neutral)
                {
                    return null;
                }

                ListArea = new[] { Area };
                ListElement = new[] { Element };
            }
            else if (_Target == Targets.OpponentElement)
            {
                HashSet<ElementalAffinity> SetOpponentElement = new HashSet<ElementalAffinity>();
                CardAbilities OpponentAbilities = LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
                foreach (ElementalAffinity OpponentElement in OpponentAbilities.ArrayElementAffinity)
                {
                    if (SymbolMarket.IsMarketElement(OpponentElement))
                    {
                        SetOpponentElement.Add(OpponentElement);
                    }
                }
                ListElement = SetOpponentElement;
            }
            else if (_Target != Targets.All)
            {
                ElementalAffinity Element = GetTargetElement();
                if (Element == ElementalAffinity.Neutral)
                {
                    return null;
                }
                ListElement = new[] { Element };
            }
            foreach (Area ActiveArea in ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(ActiveArea);
                foreach (ElementalAffinity Element in ListElement)
                {
                    Market.SetPrice(Element, new ValueModifier(_SignOperator, SymbolPriceOperand).ApplyModifier(Market.GetPrice(Element)));
                }
            }

            Map.UpdateTotalMagic();
            return "Change Symbol Prices";
        }

        private ElementalAffinity GetTargetElement()
        {
            switch (_Target)
            {
                case Targets.Fire:
                    return ElementalAffinity.Fire;

                case Targets.Water:
                    return ElementalAffinity.Water;

                case Targets.Earth:
                    return ElementalAffinity.Earth;

                case Targets.Air:
                    return ElementalAffinity.Air;

                default:
                    return ElementalAffinity.Neutral;
            }
        }

        protected override BaseEffect DoCopy()
        {
            ChangeSymbolsValueEffect NewEffect = new ChangeSymbolsValueEffect(Params);

            NewEffect._Target = _Target;
            NewEffect._SignOperator = _SignOperator;
            NewEffect._SymbolsValue = _SymbolsValue;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeSymbolsValueEffect NewEffect = (ChangeSymbolsValueEffect)Copy;

            _Target = NewEffect._Target;
            _SignOperator = NewEffect._SignOperator;
            _SymbolsValue = NewEffect._SymbolsValue;
        }

        #region Properties

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public Targets Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public SignOperators SignOperator
        {
            get
            {
                return _SignOperator;
            }
            set
            {
                _SignOperator = value;
            }
        }

        [CategoryAttribute("Effects"),
        DescriptionAttribute(""),
        DefaultValueAttribute("")]
        public string Value
        {
            get
            {
                return _SymbolsValue;
            }
            set
            {
                _SymbolsValue = value;
            }
        }

        #endregion
    }
}
