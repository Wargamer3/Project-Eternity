using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ChangeSymbolsValueEffect : SorcererStreetEffect
    {
        public enum Targets { Terrain, All, Fire, Water, Earth, Air, Neutral, OpponentElement }
        public enum AreaSelections { Every, Random, Selected }

        public static string Name = "Sorcerer Street Change Symbols Value";
        private const int MinimumSymbolPrice = 10;
        private const int StrictEffectiveness = 7;

        private Targets _Target;
        private AreaSelections _AreaSelection;
        private int _Percent;

        public ChangeSymbolsValueEffect()
            : base(Name, false)
        {
            _Target = Targets.Terrain;
            _AreaSelection = AreaSelections.Every;
        }

        public ChangeSymbolsValueEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
            _Target = Targets.Terrain;
            _AreaSelection = AreaSelections.Every;
        }

        protected override void Load(BinaryReader BR)
        {
            _Target = (Targets)BR.ReadByte();
            _AreaSelection = (AreaSelections)BR.ReadByte();
            _Percent = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write((byte)_Target);
            BW.Write((byte)_AreaSelection);
            BW.Write(_Percent);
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

            if (_Target == Targets.Terrain || _Target == Targets.OpponentElement)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            SorcererStreetMap Map = Params.Map;
            ElementalAffinity TargetElement = GetTargetElement();
            long EstimatedGoldValue = 0;
            foreach (Area MarketArea in Map.ListArea)
            {
                if (_AreaSelection == AreaSelections.Selected && MarketArea != SpellContext.TargetArea)
                {
                    continue;
                }

                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    if (_Target != Targets.All && TargetElement != Element)
                    {
                        continue;
                    }

                    int Price = Market.GetPrice(Element);
                    int PriceDelta = Math.Max(1, Math.Min(99, Price + Price * _Percent / 100)) - Price;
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

            if (_AreaSelection == AreaSelections.Random && Map.ListArea.Count > 0)
            {
                EstimatedGoldValue /= Map.ListArea.Count;
            }

            if (_Percent < 0 && IsLoweringRejectedAI(Map, SpellContext))
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedGoldValue);
            return true;
        }

        private bool IsLoweringRejectedAI(SorcererStreetMap Map, SpellActivationContext SpellContext)
        {
            int HighestPrice = 0;
            foreach (Area MarketArea in Map.ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(MarketArea);
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    HighestPrice = Math.Max(HighestPrice, Market.GetPrice(Element));
                }
            }

            if (HighestPrice < MinimumSymbolPrice)
            {
                return true;
            }

            int OwnTeamSymbols = 0;
            int EnemySymbols = 0;
            foreach (Player SymbolOwner in Map.ListPlayer)
            {
                int SymbolCount = Map.SymbolEconomy.GetHoldingCount(SymbolOwner);
                if (SymbolOwner.TeamIndex == SpellContext.SpellUser.TeamIndex)
                {
                    OwnTeamSymbols += SymbolCount;
                }
                else
                {
                    EnemySymbols += SymbolCount;
                }
            }

            if (OwnTeamSymbols > EnemySymbols)
            {
                return true;
            }

            return OwnTeamSymbols > 0 && Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness >= StrictEffectiveness;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            SorcererStreetMap Map = Params.Map;
            if (Map == null)
            {
                //A simulated battle has no symbol market.
                return null;
            }

            Map.UpdateTotalMagic();
            List<Area> ListArea = new List<Area>();
            List<ElementalAffinity> ListElement = new List<ElementalAffinity>();
            if (_AreaSelection == AreaSelections.Random)
            {
                ListArea.Add(Map.ListArea[RandomHelper.Next(Map.ListArea.Count)]);
            }
            else if (_AreaSelection == AreaSelections.Selected)
            {
                ListArea.Add(LocalContext.SpellContext.TargetArea);
            }
            else
            {
                ListArea.AddRange(Map.ListArea);
            }

            if (_Target == Targets.Terrain)
            {
                TerrainSorcererStreet Terrain = LocalContext.ActiveTerrain;
                ElementalAffinity TerrainElement = Map.SymbolEconomy.GetSymbolElement(Terrain);
                if (TerrainElement == ElementalAffinity.Neutral)
                {
                    return null;
                }

                ListArea.Clear();
                ListArea.Add(Map.GetTerrainArea(Terrain));
                ListElement.Add(TerrainElement);
            }
            else if (_Target == Targets.OpponentElement)
            {
                CardAbilities OpponentAbilities = LocalContext.OpponentCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
                foreach (ElementalAffinity OpponentElement in OpponentAbilities.ArrayElementAffinity)
                {
                    if (SymbolMarket.IsMarketElement(OpponentElement) && !ListElement.Contains(OpponentElement))
                    {
                        ListElement.Add(OpponentElement);
                    }
                }
            }
            else if (_Target == Targets.All)
            {
                ListElement.AddRange(SymbolMarket.Elements);
            }
            else
            {
                ElementalAffinity TargetElement = GetTargetElement();
                if (TargetElement == ElementalAffinity.Neutral)
                {
                    return null;
                }

                ListElement.Add(TargetElement);
            }

            foreach (Area ActiveArea in ListArea)
            {
                SymbolMarket Market = Map.SymbolEconomy.GetMarket(ActiveArea);
                foreach (ElementalAffinity Element in ListElement)
                {
                    Market.ChangePrice(Element, _Percent);
                }
            }

            Map.UpdateTotalMagic();
            return "Symbol prices changed by " + _Percent + "%";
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
            NewEffect._AreaSelection = _AreaSelection;
            NewEffect._Percent = _Percent;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            ChangeSymbolsValueEffect NewEffect = (ChangeSymbolsValueEffect)Copy;

            _Target = NewEffect._Target;
            _AreaSelection = NewEffect._AreaSelection;
            _Percent = NewEffect._Percent;
        }

        #region Properties

        [Category("Effects")]
        [Description("Which symbols change price: the land's area and element, every element, one element, or every element of the battle opponent.")]
        [DefaultValue(Targets.Terrain)]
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

        [Category("Effects")]
        [Description("Every changes the price in all areas. Random changes it in one area picked at random. Selected changes it in the area chosen for the spell. Ignored when Target is Terrain.")]
        [DefaultValue(AreaSelections.Every)]
        public AreaSelections AreaSelection
        {
            get
            {
                return _AreaSelection;
            }
            set
            {
                _AreaSelection = value;
            }
        }

        [Category("Effects")]
        [Description("Percentage added to each price, negative to lower it. Each price changes by price * Percent / 100, rounded toward zero, then stays between 1 and 99.")]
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

        #endregion
    }
}
