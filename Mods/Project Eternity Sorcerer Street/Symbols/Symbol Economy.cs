using System;
using System.IO;
using System.Collections.Generic;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SymbolMarket
    {
        public const int MaximumHolding = 999;

        private readonly SorcererStreetMap Map;
        private readonly Dictionary<ElementalAffinity, int> DicSymbolPrice;
        private readonly Dictionary<ElementalAffinity, int> DicAnnouncedSymbolPrice;
        private readonly Dictionary<ElementalAffinity, int> DicLandValue;

        public static readonly IReadOnlyList<ElementalAffinity> Elements = Array.AsReadOnly(new[] {
            ElementalAffinity.Fire, ElementalAffinity.Water, ElementalAffinity.Earth, ElementalAffinity.Air
        });

        public SymbolMarket(SorcererStreetMap Map, Dictionary<ElementalAffinity, int> DicInitialLandValue)
        {
            this.Map = Map;
            DicSymbolPrice = new Dictionary<ElementalAffinity, int>();
            DicAnnouncedSymbolPrice = new Dictionary<ElementalAffinity, int>();
            DicLandValue = new Dictionary<ElementalAffinity, int>();
            foreach (ElementalAffinity Element in Elements)
            {
                int Value = DicInitialLandValue[Element];
                DicSymbolPrice.Add(Element, Math.Max(10, Value / 40));
                DicAnnouncedSymbolPrice.Add(Element, DicSymbolPrice[Element]);
                DicLandValue.Add(Element, Value);
            }
        }

        public void Save(BinaryWriter BW)
        {
            foreach (ElementalAffinity Element in Elements)
            {
                BW.Write(DicSymbolPrice[Element]);
                BW.Write(DicAnnouncedSymbolPrice[Element]);
                BW.Write(DicLandValue[Element]);
            }
        }

        public void Load(BinaryReader BR)
        {
            foreach (ElementalAffinity Element in Elements)
            {
                DicSymbolPrice[Element] = BR.ReadInt32();
                DicAnnouncedSymbolPrice[Element] = BR.ReadInt32();
                DicLandValue[Element] = BR.ReadInt32();
            }
        }

        public int GetPrice(ElementalAffinity Element)
        {
            int PriceIncrease = 0;
            foreach (Player EnchantedPlayer in Map.ListPlayer)
            {
                PriceIncrease += EnchantedPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SymbolPriceIncrease;
            }

            return DicSymbolPrice[Element] + DicSymbolPrice[Element] * PriceIncrease / 100;
        }

        public int GetAnnouncedPrice(ElementalAffinity Element)
        {
            return DicAnnouncedSymbolPrice[Element];
        }

        public void SetAnnouncedPrice(ElementalAffinity Element, int Price)
        {
            DicAnnouncedSymbolPrice[Element] = Price;
        }

        public void SetPrice(ElementalAffinity Element, int Price)
        {
            DicSymbolPrice[Element] = Math.Max(1, Math.Min(99, Price));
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

        public void ChangePrice(ElementalAffinity Element, int Percent)
        {
            int Price = DicSymbolPrice[Element];
            SetPrice(Element, Price + Price * Percent / 100);
        }

        public void UpdateLandValue(ElementalAffinity Element, int NewValue)
        {
            DicSymbolPrice[Element] = Math.Max(1, Math.Min(99, DicSymbolPrice[Element] + (NewValue - DicLandValue[Element]) / 100));
            DicLandValue[Element] = NewValue;
        }
    }

    public sealed class SymbolEconomy
    {
        private const int TheftPricePercent = 150;

        private readonly SorcererStreetMap Map;
        private readonly Dictionary<Area, SymbolMarket> DicSymbolMarketByArea;

        public SymbolEconomy(SorcererStreetMap Map)
        {
            this.Map = Map;
            DicSymbolMarketByArea = new Dictionary<Area, SymbolMarket>();
        }

        public SymbolMarket GetMarket(Area ActiveArea)
        {
            SymbolMarket Market;
            if (!DicSymbolMarketByArea.TryGetValue(ActiveArea, out Market))
            {
                Dictionary<ElementalAffinity, int> DicInitialLandValue = new Dictionary<ElementalAffinity, int>();
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    DicInitialLandValue.Add(Element, 0);
                }
                foreach (TerrainSorcererStreet Terrain in ActiveArea.ListTerrainInArea)
                {
                    ElementalAffinity Element = GetSymbolElement(Terrain);
                    if (Element != ElementalAffinity.Neutral)
                    {
                        DicInitialLandValue[Element] += Terrain.BaseValue;
                    }
                }
                Market = new SymbolMarket(Map, DicInitialLandValue);
                DicSymbolMarketByArea.Add(ActiveArea, Market);
            }
            return Market;
        }

        public void Initialize()
        {
            DicSymbolMarketByArea.Clear();
            foreach (Area ActiveArea in Map.ListArea)
            {
                GetMarket(ActiveArea);
            }
        }

        public void Save(BinaryWriter BW)
        {
            foreach (Area MarketArea in Map.ListArea)
            {
                GetMarket(MarketArea).Save(BW);
            }
        }

        public void Load(BinaryReader BR)
        {
            foreach (Area MarketArea in Map.ListArea)
            {
                GetMarket(MarketArea).Load(BR);
            }
        }

        public void Update()
        {
            foreach (Area ActiveArea in Map.ListArea)
            {
                SymbolMarket Market = GetMarket(ActiveArea);
                Dictionary<ElementalAffinity, int> DicLandValue = new Dictionary<ElementalAffinity, int>();
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    DicLandValue.Add(Element, 0);
                }
                foreach (TerrainSorcererStreet Terrain in ActiveArea.ListTerrainInArea)
                {
                    ElementalAffinity Element = GetSymbolElement(Terrain);
                    if (Element != ElementalAffinity.Neutral)
                    {
                        DicLandValue[Element] += Terrain.CalculateValue(Map.GetTerrainChainLevel(Terrain));
                    }
                }
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    Market.UpdateLandValue(Element, DicLandValue[Element]);
                }
            }
        }

        public int GetHoldingValue(Player ActivePlayer)
        {
            int TotalSymbolHoldingValue = 0;
            foreach (Area ActiveArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    TotalSymbolHoldingValue = checked(TotalSymbolHoldingValue + GetMarket(ActiveArea).GetPrice(Element) * ActivePlayer.GetOwnedSymbols(ActiveArea, Element));
                }
            }
            return TotalSymbolHoldingValue;
        }

        public int GetHoldingCount(Player SymbolOwner)
        {
            int TotalSymbolCount = 0;
            foreach (Area ActiveArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    TotalSymbolCount += SymbolOwner.GetOwnedSymbols(ActiveArea, Element);
                }
            }
            return TotalSymbolCount;
        }

        public int GetLargestHolding(Player SymbolOwner, out Area LargestArea, out ElementalAffinity LargestElement)
        {
            int LargestHolding = 0;
            LargestArea = null;
            LargestElement = ElementalAffinity.Neutral;
            foreach (Area SymbolArea in Map.ListArea)
            {
                foreach (ElementalAffinity Element in SymbolMarket.Elements)
                {
                    int SymbolCount = SymbolOwner.GetOwnedSymbols(SymbolArea, Element);
                    if (SymbolCount > LargestHolding)
                    {
                        LargestHolding = SymbolCount;
                        LargestArea = SymbolArea;
                        LargestElement = Element;
                    }
                }
            }

            return LargestHolding;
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

            foreach (Player OtherSymbolOwner in Map.ListPlayer)
            {
                if (OtherSymbolOwner != Owner && OtherSymbolOwner.TeamIndex >= 0 && OtherSymbolOwner.GetOwnedSymbols(Area, Element) >= Holding)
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

        /// <summary>
        /// The victim receives the price of the symbols, and the thief pays more than that.
        /// </summary>
        public int GetTheftPrice(Area ActiveArea, ElementalAffinity Element)
        {
            return GetMarket(ActiveArea).GetPrice(Element) * TheftPricePercent / 100;
        }

        public bool Steal(Player Thief, Player Victim, Area ActiveArea, ElementalAffinity Element, int Count)
        {
            int TheftCost = GetTheftPrice(ActiveArea, Element) * Count;
            if (Count <= 0 || Count > Victim.GetOwnedSymbols(ActiveArea, Element) || TheftCost > Thief.Gold)
            {
                return false;
            }

            Victim.ChangeOwnedSymbols(ActiveArea, Element, -Count);
            Victim.Gold += GetMarket(ActiveArea).GetPrice(Element) * Count;
            Thief.ChangeOwnedSymbols(ActiveArea, Element, Count);
            Thief.Gold -= TheftCost;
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
