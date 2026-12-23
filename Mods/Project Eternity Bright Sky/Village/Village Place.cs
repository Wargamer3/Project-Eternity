using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A village the party builds: its map, what it did for the future, and what the party builds it with. Its map and its tools come with its first visit.
    /// </summary>
    public class VillagePlace
    {
        /// <summary>
        /// The villages by the numbers of their maps, which geo1.cfg names them by too.
        /// </summary>
        public const int SindainNumber = 0;
        public const int BalanceValleyNumber = 1;
        public const int VeniccioNumber = 2;
        public const int HeimRadaNumber = 3;
        public const int MoonPalaceNumber = 4;

        /// <summary>
        /// The camera of Veniccio goes as high as its own distance lets it.
        /// </summary>
        private const float NoLimitHeight = float.MaxValue;

        /// <summary>
        /// The scripts add this to a request's number, times the village's number plus 1.
        /// </summary>
        private const int ScriptRequestBase = 100;

        public readonly int Number;

        /// <summary>
        /// The map that shows the village a hundred years later, TownRoom.NoMap for the palace, which is seen in its own time.
        /// </summary>
        public readonly int FutureNumber;

        /// <summary>
        /// The flag of the story that lets the party build.
        /// </summary>
        public readonly int EditFlag;

        /// <summary>
        /// GetMaxPolyn: all that the village can hold.
        /// </summary>
        public readonly int MaximumPolygonCount;

        /// <summary>
        /// GetGeoMapLimitHeight: the highest the camera goes while the party builds.
        /// </summary>
        public readonly float LimitHeight;
        private readonly string PartPath;
        private readonly string LayoutPath;
        public readonly VillageAnalysis Analysis;

        /// <summary>
        /// Null before the first visit; RiverView stays null in a village without a river.
        /// </summary>
        public VillageMap Map;
        public VillageRiverView RiverView;
        public VillageBuilding Building;

        /// <summary>
        /// The menu at the door of the village's houses, and who lives in them.
        /// </summary>
        public VillageHouseMenu HouseMenu;
        public VillageResidents Residents;

        public VillagePlace(int Number, int FutureNumber, int EditFlag, int MaximumPolygonCount, float LimitHeight, string PartPath, string LayoutPath, VillageAnalysis Analysis)
        {
            this.Number = Number;
            this.FutureNumber = FutureNumber;
            this.EditFlag = EditFlag;
            this.MaximumPolygonCount = MaximumPolygonCount;
            this.LimitHeight = LimitHeight;
            this.PartPath = PartPath;
            this.LayoutPath = LayoutPath;
            this.Analysis = Analysis;
            Map = null;
            RiverView = null;
            Building = null;
            HouseMenu = null;
            Residents = null;
        }

        /// <summary>
        /// The villages of the game the party can build, Sindain first.
        /// </summary>
        public static List<VillagePlace> CreateVillages()
        {
            string ConditionText = GridFloor.ReadShownText(BrightSky2Content.DataPath + BrightSky2Content.VillageConditionPath);
            List<VillagePlace> ListVillage = new List<VillagePlace>();
            ListVillage.Add(new VillagePlace(SindainNumber, TownRoom.MallMap, 250, 4000, 700f, BrightSky2Content.SindainPartPath, BrightSky2Content.SindainLayoutPath,
                new SindainAnalysis(ConditionText)));
            ListVillage.Add(new VillagePlace(BalanceValleyNumber, TownRoom.TempleMap, 306, 6000, 900f, BrightSky2Content.BalanceValleyPartPath,
                BrightSky2Content.BalanceValleyLayoutPath, new BalanceValleyAnalysis(ConditionText)));
            ListVillage.Add(new VillagePlace(VeniccioNumber, TownRoom.LabMap, 402, 6000, NoLimitHeight, BrightSky2Content.VeniccioPartPath,
                BrightSky2Content.VeniccioLayoutPath, new VeniccioAnalysis(ConditionText)));
            ListVillage.Add(new VillagePlace(HeimRadaNumber, TownRoom.WorkshopMap, 504, 6000, 700f, BrightSky2Content.HeimRadaPartPath,
                BrightSky2Content.HeimRadaLayoutPath, new HeimRadaAnalysis(ConditionText)));
            ListVillage.Add(new VillagePlace(MoonPalaceNumber, TownRoom.NoMap, 700, 4000, 700f, BrightSky2Content.MoonPalacePartPath,
                BrightSky2Content.MoonPalaceLayoutPath, new MoonFlowerAnalysis(ConditionText)));
            return ListVillage;
        }

        public void CreateMap()
        {
            VillageBalance Balance = null;
            if (Number == BalanceValleyNumber)
            {
                Balance = new VillageBalance();
            }

            Map = new VillageMap(GridFloor.ReadShownText(BrightSky2Content.DataPath + PartPath), GridFloor.ReadText(BrightSky2Content.DataPath + LayoutPath), Balance);
        }

        /// <summary>
        /// The village a script's request is about.
        /// </summary>
        public static int GetRequestVillage(int ScriptRequest)
        {
            return ScriptRequest / ScriptRequestBase - 1;
        }

        public static int GetRequestNumber(int ScriptRequest)
        {
            return ScriptRequest % ScriptRequestBase;
        }
    }
}
