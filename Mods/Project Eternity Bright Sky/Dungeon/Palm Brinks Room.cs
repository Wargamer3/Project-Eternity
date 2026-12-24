using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Palm Brinks once the party can walk in it, from the second chapter on: the town, whose five districts are one map here, and the insides of its houses,
    /// its station and the entrance of the channel.
    /// </summary>
    public class PalmBrinksRoom
        : TownRoom
    {
        /// <summary>
        /// The districts among the maps (map1.cfg): the shops, the station, the square, the residences and the park.
        /// </summary>
        public const int ParkMap = 14;
        private static readonly string[] ArrayDistrictName = { "m01", "m02", "m03", "m04", "m05" };
        private static readonly string[] ArrayOtherDistrictFolder = { "map/m/m02", "map/m/m03", "map/m/m04", "map/m/m05" };
        private const int TownCells = 90;

        public const int EntranceMap = 22;
        public const int StationMap = 34;
        private const int BakeryMap = 28;
        private const int WeaponShopMap = 30;
        private static readonly int[] ArrayHouseMap = { ShopMap, BakeryMap, WeaponShopMap, 31, 32, 33, StationMap, 36, 37, 38, 41, 42, 43, 44, 45, 46, 47, 48, 49, 50,
            51, 52, 89 };

        /// <summary>
        /// The doors of the train at the platform (250).
        /// </summary>
        public const int TrainDoorEvent = 250;

        /// <summary>
        /// The way into the square's tent, while a contest or races are held in it (201).
        /// </summary>
        public const int SquareEvent = 201;

        /// <summary>
        /// Where the party stands when it comes out of the station (m01's program 100).
        /// </summary>
        public static readonly Vector3 StationDoorPosition = new Vector3(1645.1f, -41.3f, -1812.6f);
        public const float StationDoorFacing = -0.09f;

        /// <summary>
        /// The boxes before the counter of a shop, which its keeper answers for, Cedric's while he is away, and what the inventions need.
        /// </summary>
        private const int BakeryTalkEvent = 400;
        private const int WeaponShopTalkEvent = 550;
        private const int CedricTalkEvent = 520;
        private const int IdeaEvent = 152;

        /// <summary>
        /// The train took the party to Sindain for the first time (s02b): from then on it goes back to the town.
        /// </summary>
        public const int OpenFlag = 207;
        private const int SeventhChapterEndFlag = 799;
        private const int LastChapterFlag = 800;
        private const int NoonHour = 12;
        private const int TownMusic = 0;
        public const int HouseMusic = 46;
        public const int ChurchMusic = 47;

        private PalmBrinksRoom()
            : base(TownMap, "map/m/m01", "m01", new string[] { "m01" }, "SR_000", TownMusic, ArrayOtherDistrictFolder, NoonHour, TownCells, "Palm Brinks")
        {
        }

        public PalmBrinksRoom(int MapNumber, string Folder, string Name, int Music, string PlaceName)
            : base(MapNumber, Folder, Name, new string[] { Name }, string.Empty, Music, string.Empty, string.Empty, NoonHour, NoEvent, PlaceName)
        {
        }

        public static PalmBrinksRoom CreateTown()
        {
            return new PalmBrinksRoom();
        }

        /// <summary>
        /// The party walks in the town once the train runs. In the first chapter, the story only shows some of its places.
        /// </summary>
        public static bool IsOpen(StoryEventPlayer StoryEvents)
        {
            return StoryEvents.GetFlag(OpenFlag) != 0;
        }

        /// <summary>
        /// The seventh chapter is over and the scene that starts the last one is still to come (m01's program 100).
        /// </summary>
        public static bool IsChapterDue(StoryEventPlayer StoryEvents)
        {
            return StoryEvents.GetFlag(SeventhChapterEndFlag) != 0 && StoryEvents.GetFlag(LastChapterFlag) == 0;
        }

        public static bool IsHouse(int MapNumber)
        {
            return Array.IndexOf(ArrayHouseMap, MapNumber) >= 0;
        }

        public static bool IsDistrict(int MapNumber)
        {
            return MapNumber >= TownMap && MapNumber <= ParkMap;
        }

        public static string GetDistrictName(int MapNumber)
        {
            return ArrayDistrictName[MapNumber - TownMap];
        }

        public static bool IsDistrict(string MapName)
        {
            return Array.IndexOf(ArrayDistrictName, MapName) >= 0;
        }

        /// <summary>
        /// The event boxes that answer in the town and its houses. The doors and the books that give ideas for inventions
        /// work by themselves.
        /// </summary>
        public static bool IsOpenBox(int MapNumber, GridMapEvent Box)
        {
            if (Box.IsDoor || Box.IsBook)
            {
                return false;
            }

            if (MapNumber == ShopMap)
            {
                return Box.EventNumber != CedricTalkEvent && Box.EventNumber != IdeaEvent;
            }

            if (MapNumber == BakeryMap)
            {
                return Box.EventNumber != BakeryTalkEvent;
            }

            if (MapNumber == WeaponShopMap)
            {
                return Box.EventNumber != WeaponShopTalkEvent;
            }

            return MapNumber == TownMap || MapNumber == EntranceMap || IsHouse(MapNumber);
        }
    }
}
