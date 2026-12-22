using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The inside of a house of the village: each kind of house has four, by who lives there, and all share one script.
    /// </summary>
    public class VillageHouseRoom
        : TownRoom
    {
        /// <summary>
        /// The resident among the characters of the script, and the names of where they stand and of where the camera looks at them from.
        /// </summary>
        public const int ResidentCharacter = 24;
        public const string ResidentPointName = "npc_pos";

        /// <summary>
        /// The first of the four maps of the wooden, straw, brick and iron houses, and the only one of the church (map1.cfg).
        /// </summary>
        public const int FirstWoodenHouseMap = 67;
        public const int FirstStrawHouseMap = 116;
        public const int FirstBrickHouseMap = 132;
        public const int FirstIronHouseMap = 136;
        public const int ChurchMap = 162;
        private const int HouseTypeCount = 4;
        private static readonly int[] ArrayFirstMap = { FirstWoodenHouseMap, FirstStrawHouseMap, FirstBrickHouseMap, FirstIronHouseMap };

        private const string ScriptFolder = "map/g/g00";
        private const string ScriptName = "g00";
        private const int HouseMusic = 54;
        private const int NoonHour = 12;
        private static readonly int[] ArrayResidentTalker = { ResidentCharacter };

        public VillageHouseRoom(int MapNumber, string Folder, string Name)
            : base(MapNumber, Folder, Name, new string[] { ScriptName }, string.Empty, HouseMusic, string.Empty, string.Empty, NoonHour, NoEvent, string.Empty)
        {
        }

        public static bool IsHouse(int MapNumber)
        {
            foreach (int FirstMap in ArrayFirstMap)
            {
                if (MapNumber >= FirstMap && MapNumber < FirstMap + HouseTypeCount)
                {
                    return true;
                }
            }

            return MapNumber == ChurchMap;
        }

        public override int[] GetTalkers()
        {
            return ArrayResidentTalker;
        }

        public override string GetRoomScriptPath(string ScriptName)
        {
            return ScriptFolder + "/" + ScriptName + BrightSky2Content.StoryScriptEnd;
        }
    }
}
