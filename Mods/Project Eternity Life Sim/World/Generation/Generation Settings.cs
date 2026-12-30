using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the World tab lets an admin change before a map is generated: how many villages and how large, which village regions
    // exist and how far each reaches, how often each work building is chosen, the lot frontage along streets, and how far villages
    // keep from each other and from water. The defaults generate the same world as before these settings existed.
    public sealed class GenerationSettings
    {
        // TownSize knows tiers 0 to 11, from two homes to ten homes and four work buildings.
        public const int TierCount = 12;
        public const int MaximumWorkWeight = 3;
        const int SmallestRegionScale = 50;
        const int LargestRegionScale = 200;

        public int TownCount = 12;
        public int SmallestTier;
        public int LargestTier = TierCount - 1;
        // The Tavern region always exists. The other two can be left out, so their buildings and assets never appear.
        public bool HasAbandonedRegion = true;
        public bool HasDemonicRegion = true;
        // How far each region reaches compared to the others, in percent, indexed by VillageTheme.
        public readonly List<int> ListRegionScales;
        // How often each work building is chosen, from 0 (never) to 3. Heavier buildings fill a village's first work lots.
        public readonly Dictionary<string, int> DicWeightByWork;
        // The width of a house lot along the street, and how far lots sit back from the street's middle.
        public float LotWidth = 272f;
        public float Setback = 128f;
        // The least distance between two villages, in chunks, and the extra room a village keeps from water.
        public int TownGapChunks = 5;
        public float WaterClearance;

        public GenerationSettings()
        {
            ListRegionScales = new List<int>();
            ListRegionScales.Add(100);
            ListRegionScales.Add(100);
            ListRegionScales.Add(100);
            DicWeightByWork = new Dictionary<string, int>();
            foreach (VillageTheme Theme in Enum.GetValues<VillageTheme>())
            {
                foreach (string Work in GetThemeWorks(Theme, true))
                {
                    DicWeightByWork[Work] = 1;
                }
            }
        }

        public GenerationSettings Copy()
        {
            GenerationSettings Copy = new GenerationSettings();
            Copy.TownCount = TownCount;
            Copy.SmallestTier = SmallestTier;
            Copy.LargestTier = LargestTier;
            Copy.HasAbandonedRegion = HasAbandonedRegion;
            Copy.HasDemonicRegion = HasDemonicRegion;
            for (int R = 0; R < ListRegionScales.Count; R++)
            {
                Copy.ListRegionScales[R] = ListRegionScales[R];
            }
            foreach (KeyValuePair<string, int> WeightEntry in DicWeightByWork)
            {
                Copy.DicWeightByWork[WeightEntry.Key] = WeightEntry.Value;
            }
            Copy.LotWidth = LotWidth;
            Copy.Setback = Setback;
            Copy.TownGapChunks = TownGapChunks;
            Copy.WaterClearance = WaterClearance;
            return Copy;
        }

        // The work buildings a theme can build, in their authored order. Streets have room for the Demonic potter.
        public static List<string> GetThemeWorks(VillageTheme Theme, bool Street)
        {
            List<string> ListWorks = new List<string>();
            switch (Theme)
            {
                case VillageTheme.Demonic:
                    ListWorks.Add(VillageHouses.SmithyWork);
                    ListWorks.Add(VillageHouses.SawmillWork);
                    ListWorks.Add(VillageHouses.BellTowerWork);
                    if (Street)
                    {
                        ListWorks.Add(VillageHouses.PotterWork);
                    }
                    break;

                case VillageTheme.Tavern:
                    ListWorks.Add(VillageHouses.BakeryWork);
                    ListWorks.Add(VillageHouses.InnWork);
                    ListWorks.Add(VillageHouses.ApothecaryWork);
                    break;

                default:
                    ListWorks.Add(VillageHouses.MillWork);
                    ListWorks.Add(VillageHouses.StableWork);
                    ListWorks.Add(VillageHouses.MarketWork);
                    break;
            }
            return ListWorks;
        }

        // The village's work buildings in the order its work lots take them: heaviest first, then the authored order turned by Shift
        // within each weight. Buildings weighted 0 are left out.
        public string[] GetWorkTypes(VillageTheme Theme, bool Street, int Shift)
        {
            List<string> ListAuthored = GetThemeWorks(Theme, Street);
            List<string> ListOrdered = new List<string>();
            List<string> ListLevel = new List<string>();
            for (int Weight = MaximumWorkWeight; Weight >= 1; Weight--)
            {
                ListLevel.Clear();
                foreach (string Work in ListAuthored)
                {
                    if (DicWeightByWork[Work] == Weight)
                    {
                        ListLevel.Add(Work);
                    }
                }
                for (int W = 0; W < ListLevel.Count; W++)
                {
                    ListOrdered.Add(ListLevel[(W + Shift) % ListLevel.Count]);
                }
            }
            return ListOrdered.ToArray();
        }

        // The size tier of the village at this place in the size order, spread from the smallest to the largest tier.
        public int GetTier(int Order)
        {
            return SmallestTier + Order * (LargestTier - SmallestTier + 1) / TownCount;
        }

        public bool HasRegion(VillageTheme Theme)
        {
            switch (Theme)
            {
                case VillageTheme.Abandoned:
                    return HasAbandonedRegion;

                case VillageTheme.Demonic:
                    return HasDemonicRegion;

                default:
                    return true;
            }
        }

        public float GetRegionScale(VillageTheme Theme)
        {
            return ListRegionScales[Convert.ToInt32(Theme)] / 100f;
        }

        public void ChangeTownCount(int Step)
        {
            TownCount = Math.Clamp(TownCount + Step, 1, 24);
        }

        // The smallest tier never passes the largest.
        public void ChangeSmallestTier(int Step)
        {
            SmallestTier = Math.Clamp(SmallestTier + Step, 0, LargestTier);
        }

        public void ChangeLargestTier(int Step)
        {
            LargestTier = Math.Clamp(LargestTier + Step, SmallestTier, TierCount - 1);
        }

        public void ToggleRegion(VillageTheme Theme)
        {
            if (Theme == VillageTheme.Abandoned)
            {
                HasAbandonedRegion = !HasAbandonedRegion;
            }
            else if (Theme == VillageTheme.Demonic)
            {
                HasDemonicRegion = !HasDemonicRegion;
            }
        }

        public void ChangeRegionScale(VillageTheme Theme, int Step)
        {
            int Index = Convert.ToInt32(Theme);
            ListRegionScales[Index] = Math.Clamp(ListRegionScales[Index] + Step * 10, SmallestRegionScale, LargestRegionScale);
        }

        // Changes one building's weight. Each theme keeps at least one building it can build.
        public void ChangeWorkWeight(VillageTheme Theme, string Work, int Step)
        {
            int Weight = Math.Clamp(DicWeightByWork[Work] + Step, 0, MaximumWorkWeight);
            if (Weight == 0)
            {
                int OtherBuildings = 0;
                foreach (string ThemeWork in GetThemeWorks(Theme, false))
                {
                    if (ThemeWork != Work && DicWeightByWork[ThemeWork] > 0)
                    {
                        OtherBuildings++;
                    }
                }
                if (OtherBuildings == 0)
                {
                    return;
                }
            }
            DicWeightByWork[Work] = Weight;
        }

        public void ChangeLotWidth(int Step)
        {
            LotWidth = Math.Clamp(LotWidth + Step * 16f, 240f, 400f);
        }

        public void ChangeSetback(int Step)
        {
            Setback = Math.Clamp(Setback + Step * 8f, 112f, 192f);
        }

        public void ChangeTownGap(int Step)
        {
            TownGapChunks = Math.Clamp(TownGapChunks + Step, 2, 12);
        }

        public void ChangeWaterClearance(int Step)
        {
            WaterClearance = Math.Clamp(WaterClearance + Step * 32f, 0f, 512f);
        }

        public string GetTownCountLabel()
        {
            return TownCount + " villages";
        }

        public static string GetTierLabel(int Tier)
        {
            int Houses;
            int Works;
            WorldGenerator.TownSize(Tier, out Houses, out Works);
            return Houses + " homes, " + Works + " work";
        }

        public string GetRegionLabel(VillageTheme Theme)
        {
            if (!HasRegion(Theme))
            {
                return Theme + " off";
            }
            return Theme + " " + ListRegionScales[Convert.ToInt32(Theme)] + "%";
        }

        public string GetWorkLabel(string Work)
        {
            int Weight = DicWeightByWork[Work];
            if (Weight == 0)
            {
                return Work + " never";
            }
            return Work + " x" + Weight;
        }

        public string GetLotWidthLabel()
        {
            return "Lot " + (LotWidth / PracticeMath.UnitsPerMeter).ToString("0.#") + " m";
        }

        public string GetSetbackLabel()
        {
            return "Setback " + (Setback / PracticeMath.UnitsPerMeter).ToString("0.#") + " m";
        }

        public string GetTownGapLabel()
        {
            return "Gap " + TownGapChunks + " chunks";
        }

        public string GetWaterClearanceLabel()
        {
            return "Water +" + (WaterClearance / PracticeMath.UnitsPerMeter).ToString("0.#") + " m";
        }
    }
}
