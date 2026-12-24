using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A dungeon of the game: the maps, the music and the story script of its floors, and its map with the ways from a floor to the next.
    /// </summary>
    public class GridDungeon
    {
        public const int FirstDungeon = 1;
        public const int ButterflyWood = 2;
        public const int StarlightCanyon = 3;
        public const int OceanCave = 4;
        public const int MountGundor = 5;
        public const int MoonFlowerPalace = 6;
        public const int ZelmiteMine = 7;
        public const int NoFloor = -1;
        public const int NoProgram = -1;
        public const string MapFileStart = "dmap";

        /// <summary>
        /// The floors that are seen whole: their templates have no FAR_CLIP.
        /// </summary>
        private const float OpenDrawDistance = 100000f;
        private const int LastFloorOfAll = 99;

        /// <summary>
        /// The canyon's floors, those of the cave under the sky and its beach.
        /// </summary>
        private const int CanyonFlags = GridFloorGenerator.FlagPresetFloor | GridFloorGenerator.FlagDummyMountain;
        private const int ShoreFlags = GridFloorGenerator.FlagFixedStart | GridFloorGenerator.FlagNoHealing;
        private const int BeachFlags = ShoreFlags | GridFloorGenerator.FlagNoWayIn;

        /// <summary>
        /// The number of its folder (d01), from 1; the scripts' _DNG_GET_STAGE_ID and the tables' names count from 0.
        /// </summary>
        public readonly int Number;
        public readonly string Title;

        /// <summary>
        /// Its floors by the library map they show, and how often one of those that may be in the rain is.
        /// </summary>
        public readonly GridFloorGroup[] ArrayFloorGroup;
        public readonly int RainPeriod;

        public readonly int Music;

        /// <summary>
        /// The floor before the last battle has a music of its own.
        /// </summary>
        public readonly int CalmFloorNumber;
        public readonly int CalmFloorMusic;

        /// <summary>
        /// The floor whose way on leaves the dungeon by a map of the town, NoFloor when its story leaves it by itself.
        /// </summary>
        public readonly int ExitFloorNumber;

        /// <summary>
        /// The map outside it, where the party goes when it leaves by the way in.
        /// </summary>
        public readonly int EntranceMapNumber;

        /// <summary>
        /// The program of its story script a made floor starts with, NoProgram when the floor starts without one, and whether its gates, its locked
        /// doors and its way in are the ones of that script too.
        /// </summary>
        public readonly int EntryProgram;

        /// <summary>
        /// Its floors and the ways between them, once ReadMap read them.
        /// </summary>
        public GridDungeonMap Map;

        public static readonly GridDungeon[] ArrayDungeon =
        {
            new GridDungeon(1, "Underground Channel", new GridFloorGroup[]
                {
                    new GridFloorGroup(1, LastFloorOfAll, "map/d/d01/f01", "d01f01", "d01f01", string.Empty, 1300f, "SR_110", 0),
                }, 0, 15, 6, 37, 8, PalmBrinksRoom.EntranceMap, NoProgram),
            new GridDungeon(2, "Rainbow Butterfly Wood", new GridFloorGroup[]
                {
                    new GridFloorGroup(9, 11, "map/d/d02/f01", "d02f01", "d02f01s", string.Empty, 2000f, "SR_120", GridFloorGenerator.FlagDummyTree),
                    new GridFloorGroup(1, LastFloorOfAll, "map/d/d02/f01", "d02f01", "d02f01", "d02f01r", 2000f, "SR_120", GridFloorGenerator.FlagDummyTree),
                }, 8, 16, 14, 37, NoFloor, TownRoom.SindainMap, 1010),
            new GridDungeon(StarlightCanyon, "Starlight Canyon", new GridFloorGroup[]
                {
                    new GridFloorGroup(1, 8, "map/d/d03/f01", "d03f01", "d03f01", "d03f01r", 3000f, "SR_130", CanyonFlags),
                    new GridFloorGroup(12, 14, "map/d/d03/f02", "d03f02", "d03f02s", string.Empty, OpenDrawDistance, "SR_130", CanyonFlags),
                    new GridFloorGroup(9, 18, "map/d/d03/f02", "d03f02", "d03f02", "d03f02r", OpenDrawDistance, "SR_130", CanyonFlags),
                    new GridFloorGroup(19, LastFloorOfAll, "map/d/d03/f03", "d03f03", "d03f03", "d03f03r", OpenDrawDistance, "SR_138", CanyonFlags),
                }, 8, 17, 22, 37, NoFloor, TownRoom.BalanceMap, 1010),
            new GridDungeon(OceanCave, "Ocean's Roar Cave", new GridFloorGroup[]
                {
                    new GridFloorGroup(1, 1, "map/d/d04/f00", "d04f00", "d04f00", string.Empty, 1500f, "SR_140", BeachFlags),
                    new GridFloorGroup(2, 5, "map/d/d04/f02", "d04f02", "d04f02", "d04f02r", 1500f, "SR_140", ShoreFlags),
                    new GridFloorGroup(11, 13, "map/d/d04/f01", "d01f01", "d04f01s", string.Empty, 1500f, "SR_140", 0),
                    new GridFloorGroup(6, 16, "map/d/d04/f01", "d01f01", "d04f01", string.Empty, 1500f, "SR_140", 0),
                    new GridFloorGroup(17, LastFloorOfAll, "map/d/d04/f02", "d04f02", "d04f02", "d04f02r", 1500f, "SR_140", ShoreFlags),
                }, 8, 18, 19, 37, NoFloor, TownRoom.VeniccioMap, 1010),
            new GridDungeon(MountGundor, "Mount Gundor", new GridFloorGroup[]
                {
                    new GridFloorGroup(5, 7, "map/d/d05/f01", "d05f01", "d05f01s", string.Empty, 2300f, "SR_150", 0),
                    new GridFloorGroup(1, 16, "map/d/d05/f01", "d05f01", "d05f01", "d05f01r", 2300f, "SR_150", 0),
                    new GridFloorGroup(17, LastFloorOfAll, "map/d/d05/f02", "d05f01", "d05f02", string.Empty, 1800f, "SR_151", 0),
                }, 8, 19, 21, 37, NoFloor, TownRoom.HeimRadaMap, 1010),
            new GridDungeon(MoonFlowerPalace, "Moon Flower Palace", new GridFloorGroup[]
                {
                    new GridFloorGroup(5, 10, "map/d/d06/f02", "d06f02", "d06f02", string.Empty, 2100f, "SR_170", 0),
                    new GridFloorGroup(1, 20, "map/d/d06/f01", "d06f01", "d06f01", string.Empty, 2100f, "SR_170", 0),
                    new GridFloorGroup(21, LastFloorOfAll, "map/d/d06/f03", "d06f03", "d06f03", string.Empty, 2100f, "SR_170", 0),
                }, 0, 21, 26, 37, NoFloor, TownRoom.FoyerMap, 1010),
            new GridDungeon(ZelmiteMine, "Zelmite Mine", new GridFloorGroup[]
                {
                    new GridFloorGroup(1, LastFloorOfAll, "map/d/d07/f01", "d07f01", "d07f01", string.Empty, 2000f, "SR_180", 0),
                }, 0, 22, 37, 37, NoFloor, PalmBrinksRoom.ParkMap, 1010),
        };

        public GridDungeon(int Number, string Title, GridFloorGroup[] ArrayFloorGroup, int RainPeriod, int Music, int CalmFloorNumber, int CalmFloorMusic,
            int ExitFloorNumber, int EntranceMapNumber, int EntryProgram)
        {
            this.Number = Number;
            this.Title = Title;
            this.ArrayFloorGroup = ArrayFloorGroup;
            this.RainPeriod = RainPeriod;
            this.Music = Music;
            this.CalmFloorNumber = CalmFloorNumber;
            this.CalmFloorMusic = CalmFloorMusic;
            this.ExitFloorNumber = ExitFloorNumber;
            this.EntranceMapNumber = EntranceMapNumber;
            this.EntryProgram = EntryProgram;
            Map = null;
        }

        /// <summary>
        /// The dungeon of a number, or null for one the mod does not have.
        /// </summary>
        public static GridDungeon GetDungeon(int Number)
        {
            foreach (GridDungeon ActiveDungeon in ArrayDungeon)
            {
                if (ActiveDungeon.Number == Number)
                {
                    return ActiveDungeon;
                }
            }

            return null;
        }

        public void ReadMap(List<string> ListLoadError)
        {
            Map = new GridDungeonMap(Number, BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + MapFileStart + (Number - FirstDungeon)
                + BrightSky2Content.RoomScriptExtension, ListLoadError);
        }

        /// <summary>
        /// The name _LOAD_SCRIPT gives its story script, such as d01, and its file.
        /// </summary>
        public string StoryScriptName
        {
            get
            {
                return "d" + Number.ToString("00");
            }
        }

        public string StoryScriptPath
        {
            get
            {
                return "map/d/" + StoryScriptName + "/" + StoryScriptName + BrightSky2Content.StoryScriptEnd;
            }
        }

        /// <summary>
        /// The script of the dungeon's holes in the title's extras, such as d01_sfida, and its file.
        /// </summary>
        public string TourScriptName
        {
            get
            {
                return StoryScriptName + BrightSky2Content.SphedaTourScriptEnd;
            }
        }

        public string TourScriptPath
        {
            get
            {
                return "map/d/" + StoryScriptName + "/" + TourScriptName + BrightSky2Content.StoryScriptEnd;
            }
        }

        /// <summary>
        /// The dungeon of a story script's name, or null when it is not a dungeon's.
        /// </summary>
        public static GridDungeon GetScriptDungeon(string ScriptName)
        {
            foreach (GridDungeon ActiveDungeon in ArrayDungeon)
            {
                if (ActiveDungeon.StoryScriptName == ScriptName)
                {
                    return ActiveDungeon;
                }
            }

            return null;
        }

        /// <summary>
        /// The library map a floor takes its rooms from: the first group that has the floor.
        /// </summary>
        public GridFloorGroup GetFloorGroup(int FloorNumber)
        {
            foreach (GridFloorGroup ActiveGroup in ArrayFloorGroup)
            {
                if (FloorNumber >= ActiveGroup.FirstFloor && FloorNumber <= ActiveGroup.LastFloor)
                {
                    return ActiveGroup;
                }
            }

            return ArrayFloorGroup[ArrayFloorGroup.Length - 1];
        }

        /// <summary>
        /// Whether a map's name (_LOAD_DUNGEON_MAP_FILE) is one of its made floors'.
        /// </summary>
        public bool HasFloorMap(string MapName)
        {
            foreach (GridFloorGroup ActiveGroup in ArrayFloorGroup)
            {
                if (ActiveGroup.MapName == MapName || ActiveGroup.RainMapName == MapName)
                {
                    return true;
                }
            }

            return false;
        }

        public int GetFloorMusic(int FloorNumber)
        {
            if (FloorNumber == CalmFloorNumber)
            {
                return CalmFloorMusic;
            }

            return Music;
        }
    }
}
