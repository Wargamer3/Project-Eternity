using System;
using System.Collections.Generic;
using System.Linq;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SymbolMarket
    {
        private readonly Dictionary<ElementalAffinity, int> Prices;
        private readonly Dictionary<ElementalAffinity, int> LandValues;

        public static readonly IReadOnlyList<ElementalAffinity> Elements;

        internal SymbolMarket(Dictionary<ElementalAffinity, int> InitialLandValues)
        {
            Prices = new Dictionary<ElementalAffinity, int>();
            LandValues = new Dictionary<ElementalAffinity, int>();
            foreach (ElementalAffinity Element in Elements)
            {
                int Value = InitialLandValues[Element];
                Prices.Add(Element, Math.Max(10, Value / 40));
                LandValues.Add(Element, Value);
            }
        }

        static SymbolMarket()
        {
            Elements = Array.AsReadOnly(new[] {
                ElementalAffinity.Fire, ElementalAffinity.Water, ElementalAffinity.Earth, ElementalAffinity.Air
            });
        }


        public int GetPrice(ElementalAffinity Element)
        {
            if (!Prices.ContainsKey(Element))
            {
                throw new ArgumentOutOfRangeException(nameof(Element), "Only the four elemental symbols have native markets.");
            }

            return Prices[Element];
        }

        public void SetPrice(ElementalAffinity Element, int Price)
        {
            GetPrice(Element);
            Prices[Element] = Math.Max(1, Math.Min(99, Price));
        }

        public static bool IsMarketElement(ElementalAffinity Element)
        {
            foreach (ElementalAffinity MarketElement in Elements)
            {
                if (MarketElement == Element)
                {
                    return true;
                }
            }
            return false;
        }

        internal void ReducePrice(ElementalAffinity Element, int Percent)
        {
            int Price = GetPrice(Element);
            SetPrice(Element, Price - Price * Percent / 100);
        }

        internal void UpdateLandValue(ElementalAffinity Element, int NewValue)
        {
            // 821e5bb0: signed division truncates toward zero; each update replaces the cache.
            Prices[Element] = Math.Max(1, Math.Min(99, Prices[Element] + (NewValue - LandValues[Element]) / 100));
            LandValues[Element] = NewValue;
        }
    }

    public sealed class SymbolEconomy
    {
        private readonly SorcererStreetMap Map;
        private readonly Dictionary<Area, SymbolMarket> Markets;

        public SymbolEconomy(SorcererStreetMap Map)
        {
            this.Map = Map;
            Markets = new Dictionary<Area, SymbolMarket>();
        }

        public SymbolMarket GetMarket(Area ActiveArea)
        {
            if (ActiveArea == null || !Map.ListArea.Contains(ActiveArea))
            {
                throw new ArgumentException("The symbol area must belong to this map.", nameof(ActiveArea));
            }
            SymbolMarket Market;
            if (!Markets.TryGetValue(ActiveArea, out Market))
            {
                Dictionary<ElementalAffinity, int> InitialValues = new Dictionary<ElementalAffinity, int>();
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    InitialValues.Add(Element, 0);
                }
                foreach (TerrainSorcererStreet Terrain in ActiveArea.ListTerrainInArea)
                {
                    ElementalAffinity Element = GetSymbolElement(Terrain);
                    if (Element != ElementalAffinity.Neutral)
                    {
                        InitialValues[Element] += Terrain.BaseValue;
                    }
                }
                Market = new SymbolMarket(InitialValues);
                Markets.Add(ActiveArea, Market);
            }
            return Market;
        }

        public void Initialize()
        {
            Markets.Clear();
            foreach (Area ActiveArea in Map.ListArea)
            {
                GetMarket(ActiveArea);
            }
        }

        public void ReducePrices(int Percent)
        {
            ReducePrices(Percent, null);
        }

        public void ReducePrices(int Percent, ElementalAffinity? TargetElement)
        {
            if (Percent < 0 || Percent > 100)
            {
                throw new ArgumentOutOfRangeException(nameof(Percent));
            }
            Map.UpdateTotalMagic();
            foreach (Area ActiveArea in Map.ListArea)
            {
                SymbolMarket Market = GetMarket(ActiveArea);
                if (TargetElement.HasValue)
                {
                    Market.ReducePrice(TargetElement.Value, Percent);
                }
                else
                {
                    foreach (ElementalAffinity Element in SymbolMarket.Elements)
                    {
                        Market.ReducePrice(Element, Percent);
                    }
                }
            }
            Map.UpdateTotalMagic();
        }

        public void Update()
        {
            foreach (Area ActiveArea in Map.ListArea)
            {
                SymbolMarket Market = GetMarket(ActiveArea);
                Dictionary<ElementalAffinity, int> Values = new Dictionary<ElementalAffinity, int>();
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    Values.Add(Element, 0);
                }
                foreach (TerrainSorcererStreet Terrain in ActiveArea.ListTerrainInArea)
                {
                    ElementalAffinity Element = GetSymbolElement(Terrain);
                    if (Element != ElementalAffinity.Neutral)
                    {
                        Values[Element] += Terrain.CalculateValue(Map.GetTerrainChainLevel(Terrain));
                    }
                }
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    Market.UpdateLandValue(Element, Values[Element]);
                }
            }
        }

        public int GetHoldingValue(Player ActivePlayer)
        {
            int Value = 0;
            foreach (Area ActiveArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    Value = checked(Value + GetMarket(ActiveArea).GetPrice(Element) * ActivePlayer.GetOwnedSymbols(ActiveArea, Element));
                }
            }
            return Value;
        }

        public int GetLapBonus(Player ActivePlayer)
        {
            int Bonus = 0;
            foreach (Area ActiveArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    int Count = ActivePlayer.GetOwnedSymbols(ActiveArea, Element);
                    Bonus = checked(Bonus + Convert.ToInt32(GetLapBonus(ActivePlayer, ActiveArea, Element, Count)));
                }
            }
            return Bonus;
        }

        public long GetLapBonus(Player Owner, Area Area, ElementalAffinity Element, int Holding)
        {
            if (Holding <= 0)
            {
                return 0;
            }

            foreach (Player Other in Map.ListPlayer)
            {
                if (Other != Owner && Other.TeamIndex >= 0 && Other.GetOwnedSymbols(Area, Element) >= Holding)
                {
                    return 0;
                }
            }

            return Convert.ToInt64(GetMarket(Area).GetPrice(Element)) * Holding / 10;
        }

        public bool Buy(Player ActivePlayer, Area ActiveArea, ElementalAffinity Element, int Count)
        {
            if (Count <= 0 || !Map.ListPlayer.Contains(ActivePlayer) || ActivePlayer.TeamIndex < 0)
            {
                return false;
            }
            Map.UpdateTotalMagic();
            long Cost = (long)GetMarket(ActiveArea).GetPrice(Element) * Count;
            if (Cost > ActivePlayer.Gold || Count > int.MaxValue - ActivePlayer.GetOwnedSymbols(ActiveArea, Element) || Count > int.MaxValue - ActivePlayer.DicOwnedSymbols[Element])
            {
                return false;
            }
            ActivePlayer.ChangeOwnedSymbols(ActiveArea, Element, Count);
            ActivePlayer.Gold -= (int)Cost;
            Map.UpdateTotalMagic();
            return true;
        }

        public bool Sell(Player ActivePlayer, Area ActiveArea, ElementalAffinity Element, int Count)
        {
            if (Count <= 0 || !Map.ListPlayer.Contains(ActivePlayer) || ActivePlayer.TeamIndex < 0 || Count > ActivePlayer.GetOwnedSymbols(ActiveArea, Element))
            {
                return false;
            }
            Map.UpdateTotalMagic();
            long Proceeds = (long)GetMarket(ActiveArea).GetPrice(Element) * Count;
            if (Proceeds + ActivePlayer.Gold > int.MaxValue)
            {
                return false;
            }
            ActivePlayer.ChangeOwnedSymbols(ActiveArea, Element, -Count);
            ActivePlayer.Gold += (int)Proceeds;
            Map.UpdateTotalMagic();
            return true;
        }

        public ElementalAffinity GetSymbolElement(TerrainSorcererStreet Terrain)
        {
            if (Terrain == null || Terrain.TerrainTypeIndex >= Map.TerrainHolder.ListTerrainType.Count)
            {
                return ElementalAffinity.Neutral;
            }

            string TerrainType = Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex];
            switch (TerrainType)
            {
                case TerrainSorcererStreet.FireElement:
                    return ElementalAffinity.Fire;

                case TerrainSorcererStreet.WaterElement:
                    return ElementalAffinity.Water;

                case TerrainSorcererStreet.EarthElement:
                    return ElementalAffinity.Earth;

                case TerrainSorcererStreet.AirElement:
                    return ElementalAffinity.Air;

                default:
                    return ElementalAffinity.Neutral;
            }
        }
    }
}
