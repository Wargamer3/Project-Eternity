using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Which of the village houses stands on a lot, and which yard goes behind it.
    public static class VillageHouses
    {
        public const string ApothecaryWork = "Apothecary";
        public const string BakeryWork = "Bakery";
        public const string InnWork = "Inn";
        public const string SmithyWork = "Blacksmith";
        public const string SawmillWork = "Sawmill";
        public const string BellTowerWork = "Bell Tower";
        public const string PotterWork = "Potter's Shop";
        public const string VillageHallWork = "Village Hall";
        public const string MillWork = "Mill";
        public const string StableWork = "Stable";
        public const string MarketWork = "Covered Market";
        // The styles of the models: half-timbered, dark under slates, and mossy with boarded windows.
        public const string TimberStyle = "Timber";
        public const string SlateStyle = "Slate";
        public const string WornStyle = "Worn";
        // The turn of the smallest home, which fits where the others do not.
        public const int SmallestHome = 1;
        // The homes of a style, which take turns along a street.
        public const int HomeKindCount = 3;
        // A village needs this many homes to have a village hall.
        public const int HallMinimumHomes = 8;

        public static readonly List<string> ListWork = new List<string>()
        {
            ApothecaryWork, BakeryWork, InnWork, SmithyWork, SawmillWork, BellTowerWork, PotterWork, VillageHallWork, MillWork, StableWork, MarketWork,
        };

        private const string YardRoot = VillageHouseLayout.ModelRoot + "/Yards/";
        // Half of every yard model, and the way left behind the house to walk around it.
        private const float YardHalfWidth = 3.05f;
        private const float YardHalfDepth = 2.25f;
        private const float YardPassage = 1f;

        // The building for this work, or a home when Work is null. Homes change with each turn.
        public static VillageHouseLayout CreateBuilding(VillageTheme Theme, string Work, int Turn)
        {
            switch (Work)
            {
                case null:
                    return CreateHome(GetStyle(Theme), Turn);

                case ApothecaryWork:
                    return new TimberApothecaryLayout();

                case BakeryWork:
                    return new TimberBakeryLayout();

                case InnWork:
                    return new TimberInnLayout();

                case SmithyWork:
                    return new SlateSmithyLayout();

                case SawmillWork:
                    return new SlateSawmillLayout();

                case BellTowerWork:
                    return new SlateBellTowerLayout();

                case PotterWork:
                    return new SlatePotterLayout();

                case VillageHallWork:
                    return new SlateVillageHallLayout();

                case MillWork:
                    return new WornMillLayout();

                case StableWork:
                    return new WornStableLayout();

                default:
                    return new WornCoveredMarketLayout();
            }
        }

        // The yard behind this building. The two kinds of a style take turns behind the homes. Null for a work without a yard.
        public static VillageGarden CreateYard(VillageTheme Theme, string Work, int Turn, VillageHouseLayout House)
        {
            string YardName;
            if (Work == StableWork)
            {
                YardName = WornStyle + " Paddock";
            }
            else if (Work != null)
            {
                return null;
            }
            else if (Turn % 2 == 0)
            {
                YardName = GetStyle(Theme) + " Kitchen Garden";
            }
            else
            {
                YardName = GetStyle(Theme) + " Drying Yard";
            }

            Vector2 Center = new Vector2(0f, House.PadCenter.Y + House.PadHalf.Y + YardPassage + YardHalfDepth);
            return new VillageGarden(YardRoot + YardName + ".glb", Center, Center, new Vector2(YardHalfWidth, YardHalfDepth));
        }

        private static string GetStyle(VillageTheme Theme)
        {
            switch (Theme)
            {
                case VillageTheme.Demonic:
                    return SlateStyle;

                case VillageTheme.Abandoned:
                    return WornStyle;

                default:
                    return TimberStyle;
            }
        }

        private static VillageHouseLayout CreateHome(string Style, int Turn)
        {
            switch (Turn % HomeKindCount)
            {
                case 0:
                    return new GableHouseLayout(Style);

                case SmallestHome:
                    return new SmallHouseLayout(Style);

                default:
                    return new LongHouseLayout(Style);
            }
        }
    }
}
