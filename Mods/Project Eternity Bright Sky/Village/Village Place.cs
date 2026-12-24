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
        public readonly VillageAnalysis Analysis;

        /// <summary>
        /// Who can live in the villages, the same in all of them.
        /// </summary>
        public readonly List<VillageResident> ListResident;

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

        public VillagePlace(int Number, int FutureNumber, int EditFlag, int MaximumPolygonCount, float LimitHeight, VillageConditionFile Conditions)
        {
            this.Number = Number;
            this.FutureNumber = FutureNumber;
            this.EditFlag = EditFlag;
            this.MaximumPolygonCount = MaximumPolygonCount;
            this.LimitHeight = LimitHeight;
            Analysis = new VillageAnalysis(Conditions.GetFuture(Number));
            ListResident = Conditions.ListResident;
            Map = null;
            RiverView = null;
            Building = null;
            HouseMenu = null;
            Residents = null;
        }

        /// <summary>
        /// The villages of the game the party can build, Sindain first.
        /// </summary>
        public static List<VillagePlace> CreateVillages(List<string> ListLoadError)
        {
            VillageConditionFile Conditions = new VillageConditionFile(BrightSky2Content.DataPath + BrightSky2Content.VillageConditionPath, ListLoadError);
            List<VillagePlace> ListVillage = new List<VillagePlace>();
            ListVillage.Add(new VillagePlace(SindainNumber, TownRoom.MallMap, 250, 4000, 700f, Conditions));
            ListVillage.Add(new VillagePlace(BalanceValleyNumber, TownRoom.TempleMap, 306, 6000, 900f, Conditions));
            ListVillage.Add(new VillagePlace(VeniccioNumber, TownRoom.LabMap, 402, 6000, NoLimitHeight, Conditions));
            ListVillage.Add(new VillagePlace(HeimRadaNumber, TownRoom.WorkshopMap, 504, 6000, 700f, Conditions));
            ListVillage.Add(new VillagePlace(MoonPalaceNumber, TownRoom.NoMap, 700, 4000, 700f, Conditions));
            return ListVillage;
        }

        public void CreateMap(List<string> ListLoadError)
        {
            VillageBalance Balance = null;
            if (Number == BalanceValleyNumber)
            {
                Balance = new VillageBalance();
            }

            VillagePartFile Parts = new VillagePartFile(BrightSky2Content.DataPath + BrightSky2Content.ArrayVillagePartPath[Number], ListLoadError);
            Map = new VillageMap(Parts.ListPart, GridFloor.ReadText(BrightSky2Content.DataPath + BrightSky2Content.ArrayVillageLayoutPath[Number]), Balance);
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
