using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A map of Palm Brinks the first dungeon's scenes go to (_GOTO_EDIT, _MAP_JUMP, _GOTO_INTERIOR): Cedric's shop, the mayor's and Max's houses,
    /// the square and the channel's station and reservoir. Its number is its line in map1.cfg.
    /// </summary>
    public class TownRoom
        : FinishedRoom
    {
        public const int ShopMap = 27;
        public const int SquareMap = 12;
        public const int ReservoirMap = 15;

        /// <summary>
        /// _GOTO_EDIT(10, event): the town itself, whose programs only show it for a frame before they enter the shop.
        /// </summary>
        public const int TownMap = 10;

        /// <summary>
        /// The town's programs that enter the shop (530 after the fight against Linda, 531 after a defeat of the Ridepod) and the shop's own that follow.
        /// </summary>
        public const int TownShopEvent = 530;
        public const int ShopEvent = 500;
        public const int ShopDefeatEvent = 510;

        /// <summary>
        /// The square's program after the way on of the fourth floor, 540 in the town's script and this one in the square's.
        /// </summary>
        public const int TownWayOnEvent = 540;
        public const int SquareWayOnEvent = 11091;

        /// <summary>
        /// The reservoir's program at the end of the channel.
        /// </summary>
        public const int ReservoirEvent = 100;

        /// <summary>
        /// The shop when the party only walks in it: what stands there depends on the story.
        /// </summary>
        public const int ShopWalkEvent = 100;

        /// <summary>
        /// Cedric of the shop: his number among the event's characters, his pack, how near he answers and the flags of what he says. The party brings
        /// him the engine part, then he has the Ridepod ready.
        /// </summary>
        public const int CedricCharacter = 24;
        public const string CedricPackPath = "chara/p01_03a.chr";
        public const float CedricTalkDistance = 45f;
        public const string CedricPartScript = "i01h01b";
        public const int CedricPartEvent = 520;
        public const string CedricReadyScript = "i01h01c";
        public const int CedricReadyEvent = 500;
        public const int PartFoundFlag = 13;
        public const int RidepodReadyFlag = 20;

        /// <summary>
        /// The square by night where the opening ends.
        /// </summary>
        private const int OpeningMap = 20;

        /// <summary>
        /// The story before that night: the square and the circus tent's front, the street in the rain where a scene starts, and Cedric's workshop, whose
        /// scenes follow the fight of Raybrandt Castle.
        /// </summary>
        private const int CircusSquareMap = 17;
        private const int RainMap = 19;
        private const int RepairShopMap = 86;

        private const int NoonHour = 12;

        /// <summary>
        /// Cedric's shop is entered in the morning, the hour its first scene sets.
        /// </summary>
        private const int MorningHour = 7;
        private const int TownCellCount = 56;
        private const float TownDrawDistance = 100000f;
        private const string TrainFolder = "map/cmn/trn";
        private const string TrainName = "train";

        /// <summary>
        /// The event boxes that answer while the party walks: Cedric before the fight is tried again, and the train of the reservoir.
        /// </summary>
        private const int ShopRetryEvent = 520;
        private const int TrainEvent = 501;
        public const int NoEvent = -1;
        public const int NoMap = -1;

        /// <summary>
        /// Every event box of the room answers.
        /// </summary>
        private const int EveryEvent = -2;

        /// <summary>
        /// The Fish Monster Swamp, the sixth floor of the Rainbow Butterfly Wood.
        /// </summary>
        public const int SwampMap = 65;
        private const string SwampFolder = "map/s/s05";
        private const string SwampName = "s05";

        /// <summary>
        /// The way to the Rainbow Butterfly Wood: the train, the tunnel where Polcurse waits for it, and the station of Sindain.
        /// </summary>
        public const int TrainMap = 23;
        public const int CarriageMap = 18;
        public const int TunnelMap = 53;
        public const int SindainMap = 16;
        private const int SindainVillageEvent = 209;
        private const int SindainMapEvent = 210;

        /// <summary>
        /// Sindain, the village the party builds, the Firbits' house in it, and what a hundred years make of it: Jurak Mall, whose second map is the
        /// one of a dead tree, shown until the village brings Elder Jurak back (EditMapJump's "_2").
        /// </summary>
        public const int VillageMap = 0;
        public const int FirbitsHouseMap = 71;
        public const int MallMap = 25;
        public const string DeadMallName = "f01_2";
        private const string MallFolder = "map/f/f01";
        public const string MallName = "f01";
        private const string MallAmbience = "SR_225";
        private const int MallMusic = 151;
        private const string MallPlaceName = "Jurak Mall";

        /// <summary>
        /// Balance Valley: its station, the village with the way to the Starlight Canyon and Lin's house, what a hundred years make of it, the Starlight
        /// Temple with its bistro and its two shops, and the Moon Flower Palace of its last scene.
        /// </summary>
        public const int BalanceStationMap = 54;
        public const int BalanceMap = 1;
        public const int TempleMap = 26;
        private const int LinHouseMap = 100;
        public const int BistroMap = 101;
        public const int TempleItemsMap = 112;
        public const int TempleWeaponsMap = 140;
        private const int MoonPalaceMap = 77;
        private const int BalanceTrainEvent = 500;
        private const string BalanceAmbience = "SR_230";
        private const string TempleFolder = "map/f/f02";
        private const string TempleAmbience = "SR_235";
        private const int TempleMusic = 152;
        private const int BistroMusic = 54;
        private const string BalanceName = "Balance Valley";

        /// <summary>
        /// Veniccio: its station, the village with the way to the Ocean's Roar Cave and Pau's house, the ship that comes over it, the village at the end
        /// of the cave, and what a hundred years make of Veniccio, the Luna Lab with its laboratories.
        /// </summary>
        public const int VeniccioStationMap = 83;
        public const int VeniccioMap = 2;
        public const int LabMap = 82;
        public const int ShiguraMap = 90;
        public const int CentralLabMap = 110;
        public const int FirstLabMap = 113;
        public const int FourthLabMap = 114;
        public const int SecondLabMap = 141;
        public const int ThirdLabMap = 142;
        private const int PauHouseMap = 75;
        private const int VeniccioSceneMap = 9;
        private const int VeniccioGateEvent = 201;
        private const string LabFolder = "map/f/f03/i03";
        private const string LabAmbience = "SR_246";
        private const int LabMusic = 153;
        private const string VeniccioAmbience = "SR_240";
        private const string VeniccioName = "Veniccio";

        /// <summary>
        /// Heim Rada: its station, the ship over it, the village with the way to Mount Gundor, and what a hundred years make of it, the Gundorada Workshop
        /// with its three shops and its Operations Room, and Paznos, whose bridge the scripts call by a second name too.
        /// </summary>
        public const int HeimRadaStationMap = 87;
        public const int HeimRadaMap = 3;
        public const int HeimRadaSceneMap = 85;
        public const int WorkshopMap = 102;
        public const int WorkshopWeaponsMap = 143;
        public const int WorkshopPartsMap = 144;
        public const int WorkshopToolsMap = 156;
        public const int OperationsRoomMap = 107;
        public const int PaznosBridgeMap = 105;
        private const int PaznosDeckMap = 104;
        private const int PaznosBattleMap = 153;
        private const int HeimRadaVillageEvent = 550;
        public const string PaznosBridgeName = "s30";
        public const string PaznosBridgeOtherName = "f30";
        private const string WorkshopAmbience = "SR_255";
        private const int WorkshopMusic = 154;
        private const string HeimRadaAmbience = "SR_250";
        private const int HeimRadaMusic = 4;
        private const string HeimRadaName = "Heim Rada";
        public const int HeimRadaArrivalFlag = 500;

        /// <summary>
        /// What Ixion, the train of time, goes to: the stonehenge of Kazarov, the stop of the Moon Flower Palace in the present, in the past and once it is
        /// restored, the palace the party builds and its foyer, the first floor of the dungeon. Its own two cars are maps too.
        /// </summary>
        public const int StonehengeMap = 103;
        public const int PalaceYardMap = 187;
        public const int PalaceStopMap = 72;
        public const int PastPalaceStopMap = 76;
        public const int RestoredPalaceStopMap = 155;
        public const int PalaceMap = 4;
        public const int FoyerMap = 109;
        public const int IxionEngineMap = 108;
        public const int IxionGuestMap = 120;
        private const float CarCameraHeight = 120f;
        private const float EngineCameraHeight = 60f;
        public const string IxionFolder = "map/cmn/trn2";
        public const string IxionName = "s36";

        /// <summary>
        /// GetLoadMapInfo: the chapters in which Ixion stands where the train stood.
        /// </summary>
        private const int FirstIxionChapter = 6;
        private const int LastIxionChapter = 7;
        private const int PalaceMusic = 21;

        /// <summary>
        /// The finished rooms of the palace's floors.
        /// </summary>
        public const int GardenMap = 127;
        public const int ChamberDoorMap = 128;
        public const int AlexandraRoomMap = 129;

        /// <summary>
        /// Those of the stations who take the party away, Borneo.
        /// </summary>
        public const int BorneoAtSindain = 8;
        public const int BorneoAtBalance = 24;
        private static readonly int[] ArrayStationMap = { SindainMap, BalanceStationMap, VeniccioStationMap, HeimRadaStationMap };

        /// <summary>
        /// Who keeps the Chinese Stand of Balance Valley.
        /// </summary>
        public const int StandCharacter = 8;
        public const int BalanceArrivalFlag = 300;

        /// <summary>
        /// Maps only scenes go through: Palm Brinks' square of the canyon's end, Carpenterion's bridge, the village as the Firbits leave it, and Max's
        /// room as he was a child.
        /// </summary>
        private const int SquareSceneMap = 121;

        /// <summary>
        /// The tents of the square: the races' stand, their pool and the contest's stand.
        /// </summary>
        public const int RaceStandMap = 95;
        public const int RacePoolMap = 96;
        public const int ContestMap = 99;
        private const int TentMusic = 193;
        private const int CarpenterionMap = 74;
        private const int VillageSceneMap = 115;
        private const int ChildhoodMap = 122;
        private const string SindainAmbience = "SR_220";
        private const string VillageCommonFolder = "map/cmn/g00";
        private const string VillageCommonName = "g00";

        /// <summary>
        /// The dungeons' floors among the maps (map1.cfg).
        /// </summary>
        private const int ChannelFloorMap = 55;
        private const int WoodFloorMap = 57;
        private const int CanyonFloorMap = 58;
        private const int CaveFloorMap = 64;
        private const int VolcanoFloorMap = 79;
        private const int PalaceFloorMap = 97;
        private const int MineFloorMap = 160;

        /// <summary>
        /// The program of a map when the party only walks in it, which a way into it without a program starts.
        /// </summary>
        public const int WalkInEvent = 100;

        /// <summary>
        /// The kinds of maps of map1.cfg the scripts ask for.
        /// </summary>
        private const int VillageMapType = 1;
        private const int VillageHouseMapType = 2;
        private const int TownMapType = 3;
        private const int HouseMapType = 4;
        private const int FutureMapType = 5;
        private const int FutureInteriorMapType = 6;
        private const int ForestMapType = 7;
        private const int BossMapType = 8;

        /// <summary>
        /// The insides of the houses of the village.
        /// </summary>
        private const string StrawHouseFolder = "map/a/a01";
        private const string WoodenHouseFolder = "map/a/a02";
        private const string BrickHouseFolder = "map/a/a04";
        private const string IronHouseFolder = "map/a/a05";
        private const string ChurchFolder = "map/a/a20/i01";

        private const string PalmBrinksName = "Palm Brinks";

        /// <summary>
        /// The talk with the people of the swamp and of the locomotive: those who have something to say, and how near.
        /// </summary>
        public const int TalkEvent = 1000;
        public const float TalkDistance = 30f;
        private static readonly int[] ArraySwampTalker = { 8, 10, 11, 12 };
        private static readonly int[] ArrayTrainTalker = { 9, 10, 11 };
        private static readonly int[] ArraySindainTalker = { BorneoAtSindain };
        private static readonly int[] ArrayStandTalker = { StandCharacter };
        private static readonly int[] ArrayBalanceTalker = { BorneoAtBalance };
        private static readonly int[] ArrayPauTalker = { 8, 9, 10 };
        private static readonly int[] ArrayShiguraTalker = { 8, 9, 10, 11, 12, 13, 14, 15 };
        private static readonly int[] ArrayContestTalker = { 8, 10, 11, 12, 14, 15, 16 };
        private static readonly int[] ArrayRaceTalker = { 24, 25, 26, 27, 28, 29, 30 };
        private static readonly int[] ArrayNoTalker = { };

        /// <summary>
        /// Donny, at the way in of the channel until the first floor.
        /// </summary>
        private static readonly int[] ArrayEntranceTalker = { 8 };
        private static readonly int[] ArrayCircusTalker = { 8, 10, 11, 13, 14, 15, 16, 17, 18 };

        /// <summary>
        /// The rooms with event boxes in a .cfg beside their .map.
        /// </summary>
        private static readonly int[] ArrayEventFileMap = { ShopMap, ReservoirMap, SwampMap, SindainMap, VillageMap, BalanceStationMap, BalanceMap, LinHouseMap, MoonPalaceMap,
            CircusSquareMap, VeniccioMap, HeimRadaStationMap, HeimRadaMap, WorkshopMap, PaznosBridgeMap, PastPalaceStopMap, FoyerMap, PalaceMap,
            TownMap, PalmBrinksRoom.StationMap, RaceStandMap, RacePoolMap, 28, 30, 31, 32, 36, 37, 38, 44, 48, 49, 50, 51 };

        public readonly int MapNumber;

        /// <summary>
        /// What the game calls the place the room is in.
        /// </summary>
        public readonly string PlaceName;

        /// <summary>
        /// The room's only event box that answers, NoEvent for none: its other ones are its ways out into the town.
        /// </summary>
        private readonly int WalkEvent;

        public static readonly TownRoom[] ArrayRoom =
        {
            new TownRoom(SquareMap, "map/m/m03", "m03", new string[] { "m03" }, string.Empty, ActionMusic.NoMusic, "map/m/m01", "m01", NoonHour, NoEvent, PalmBrinksName),
            new TownRoom(ReservoirMap, "map/s/s01", "s01", new string[] { "s01" }, "SR_113", 193, TrainFolder, TrainName, NoonHour, TrainEvent,
                PalmBrinksName),
            new TownRoom(ShopMap, "map/i/i01/h01", "i01h01", new string[] { "i01h01", "i01h01b", "i01h01c" }, string.Empty, 46, string.Empty, string.Empty,
                MorningHour, ShopRetryEvent, PalmBrinksName),
            new TownRoom(34, "map/i/i02/h01", "i02h01", new string[] { "i02h01" }, "SR_009", 56, TrainFolder, TrainName, NoonHour, NoEvent,
                PalmBrinksName),
            new TownRoom(38, "map/i/i03/h01", "i03h01a", new string[] { "i03h01a" }, string.Empty, 46, string.Empty, string.Empty, NoonHour, NoEvent,
                PalmBrinksName),
            new TownRoom(41, "map/i/i04/h01", "i04h01", new string[] { "i04h01" }, string.Empty, ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour, NoEvent,
                PalmBrinksName),
            new TownRoom(SwampMap, SwampFolder, SwampName, new string[] { SwampName, "s05b" }, "SR_122", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Fish Monster Swamp"),
            new TownRoom(TrainMap, "map/s/s08", "s08", new string[] { "s08" }, "SR_300", 55, string.Empty, string.Empty, NoonHour, NoEvent,
                "Inside of Locomotive"),
            new TownRoom(CarriageMap, "map/s/s07", "s07", new string[] { "s07" }, "SR_300", 55, string.Empty, string.Empty, NoonHour, NoEvent,
                "Inside of Train"),
            new TownRoom(TunnelMap, "map/s/s03", "s03", new string[] { "s03" }, "SR_222", ActionMusic.NoMusic, TrainFolder, TrainName, NoonHour, NoEvent, "Forest Tunnel"),
            new TownRoom(SindainMap, "map/s/s02", "s02", new string[] { "s02", "s02b" }, SindainAmbience, 1, TrainFolder, TrainName, NoonHour, SindainVillageEvent,
                "Sindain Station"),
            new TownRoom(VillageMap, "map/g/g01", "g01", new string[] { "g01", "g01b", "g01c" }, SindainAmbience, 1, VillageCommonFolder, VillageCommonName, NoonHour, EveryEvent,
                "Sindain"),
            new TownRoom(FirbitsHouseMap, "map/g/g01/i07", "g01i07", new string[] { "g01i07" }, SindainAmbience, 57, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Firbits' House"),
            new TownRoom(MallMap, MallFolder, MallName, new string[] { MallName }, MallAmbience, MallMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                MallPlaceName),
            new TownRoom(MallMap, MallFolder, DeadMallName, new string[] { MallName }, MallAmbience, MallMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                MallPlaceName),
            new TownRoom(CarpenterionMap, "map/s/s26", "s26", new string[] { "s26" }, string.Empty, ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Carpenterion"),
            new TownRoom(VillageSceneMap, "map/s/s47", "s47", new string[] { "s47" }, SindainAmbience, 1, string.Empty, string.Empty, NoonHour, NoEvent, "Sindain"),
            new TownRoom(ChildhoodMap, "map/s/s46", "s46", new string[] { "s46" }, string.Empty, ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, PalmBrinksName),
            new TownRoom(SquareSceneMap, "map/s/s45", "s45", new string[] { "s45" }, "SR_000", 0, string.Empty, string.Empty, NoonHour, EveryEvent, PalmBrinksName),
            new TownRoom(RaceStandMap, "map/i/i03/h04", "i03h04", new string[] { "i03h04" }, "SR_010", TentMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                "Finny Frenzy Races"),
            new TownRoom(RacePoolMap, "map/i/i03/h05", "i03h05", new string[] { "i03h05" }, "SR_010", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour, NoEvent,
                "Finny Frenzy Races"),
            new TownRoom(ContestMap, "map/i/i03/h03", "i03h03", new string[] { "i03h03" }, "SR_011", TentMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                "Fishing Contest Grounds"),
            new TownRoom(BalanceStationMap, "map/s/s04", "s04", new string[] { "s04" }, "SR_231", 108, TrainFolder, TrainName, NoonHour, BalanceTrainEvent,
                "Balance Valley Station"),
            new TownRoom(BalanceMap, "map/g/g02", "g02", new string[] { "g02" }, BalanceAmbience, 2, VillageCommonFolder, VillageCommonName, NoonHour, EveryEvent,
                BalanceName),
            new TownRoom(LinHouseMap, "map/g/g02/i02", "g02i02", new string[] { "g02i02" }, string.Empty, 46, string.Empty, string.Empty, NoonHour, EveryEvent,
                "Lin's House"),
            new TownRoom(TempleMap, TempleFolder, "f02", new string[] { "f02" }, TempleAmbience, TempleMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                "Starlight Temple"),
            new TownRoom(BistroMap, "map/f/f02/i08", "f02i08", new string[] { "f02i08" }, TempleAmbience, BistroMusic, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Lao Chao's Bistro"),
            new TownRoom(TempleItemsMap, "map/f/f02/i06", "f02i06", new string[] { "f02i06" }, TempleAmbience, BistroMusic, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Star Items"),
            new TownRoom(TempleWeaponsMap, "map/f/f02/i07", "f02i07", new string[] { "f02i07" }, TempleAmbience, BistroMusic, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Starlight Weapon Shop"),
            new TownRoom(MoonPalaceMap, "map/s/s33", "s33", new string[] { "s33" }, "SR_271", 21, string.Empty, string.Empty, NoonHour, NoEvent, "Moon Flower Palace"),
            new TownRoom(43, "map/i/i04/h01", "i04h01b", new string[] { "i04h01b" }, string.Empty, ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour, NoEvent,
                PalmBrinksName),
            new TownRoom(VeniccioStationMap, "map/s/s09", "s09", new string[] { "s09" }, "SR_241", 3, TrainFolder, TrainName, NoonHour, VeniccioGateEvent,
                "Veniccio Station"),
            new TownRoom(VeniccioMap, "map/g/g03", "g03", new string[] { "g03" }, VeniccioAmbience, 3, VillageCommonFolder, VillageCommonName, NoonHour, EveryEvent,
                VeniccioName),
            new TownRoom(PauHouseMap, "map/s/s27", "s27", new string[] { "s27" }, "SR_242", 46, string.Empty, string.Empty, NoonHour, EveryEvent, "Pau's House"),
            new TownRoom(VeniccioSceneMap, "map/s/s40", "s40", new string[] { "s40" }, VeniccioAmbience, ActionMusic.NoMusic, "map/cmn/bs", "battleship01", NoonHour,
                NoEvent, VeniccioName),
            new TownRoom(ShiguraMap, "map/d/d04/b01", "d04b01", new string[] { "d04b01" }, "SR_245", ActionMusic.NoMusic, "map/cmn/bs", "battleship01", NoonHour,
                EveryEvent, "Shigura Village"),
            new TownRoom(LabMap, "map/f/f03", "f03", new string[] { "f03" }, "SR_245", LabMusic, string.Empty, string.Empty, NoonHour, EveryEvent, "Luna Lab"),
            new TownRoom(CentralLabMap, "map/f/f03/i04", "f03i04", new string[] { "f03i04" }, "SR_247", LabMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                "Central Lab"),
            new TownRoom(FirstLabMap, LabFolder, "f03i0301", new string[] { "f03i0301" }, LabAmbience, LabMusic, string.Empty, string.Empty, NoonHour, EveryEvent, "Lab 1"),
            new TownRoom(SecondLabMap, LabFolder, "f03i0302", new string[] { "f03i0302" }, LabAmbience, LabMusic, string.Empty, string.Empty, NoonHour, EveryEvent, "Lab 2"),
            new TownRoom(ThirdLabMap, LabFolder, "f03i0303", new string[] { "f03i0303" }, LabAmbience, LabMusic, string.Empty, string.Empty, NoonHour, EveryEvent, "Lab 3"),
            new TownRoom(FourthLabMap, LabFolder, "f03i0304", new string[] { "f03i0304" }, LabAmbience, LabMusic, string.Empty, string.Empty, NoonHour, EveryEvent, "Lab 4"),
            new TownRoom(HeimRadaStationMap, "map/s/s10", "s10", new string[] { "s10" }, HeimRadaAmbience, HeimRadaMusic, TrainFolder, TrainName, NoonHour,
                HeimRadaVillageEvent, "Heim Rada Stop"),
            new TownRoom(HeimRadaMap, "map/g/g04", "g04", new string[] { "g04" }, HeimRadaAmbience, HeimRadaMusic, VillageCommonFolder, VillageCommonName, NoonHour,
                EveryEvent, HeimRadaName),
            new TownRoom(HeimRadaSceneMap, "map/s/s41", "s41", new string[] { "s41" }, HeimRadaAmbience, ActionMusic.NoMusic, "map/cmn/bs", "battleship01", NoonHour,
                NoEvent, HeimRadaName),
            new TownRoom(WorkshopMap, "map/f/f04", "f04", new string[] { "f04" }, WorkshopAmbience, WorkshopMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                "Gundorada Workshop"),
            new TownRoom(WorkshopWeaponsMap, "map/f/f04/i03", "f04i03", new string[] { "f04i03" }, WorkshopAmbience, WorkshopMusic, string.Empty, string.Empty,
                NoonHour, EveryEvent, "G-WEAPONS"),
            new TownRoom(WorkshopPartsMap, "map/f/f04/i04", "f04i04", new string[] { "f04i04" }, WorkshopAmbience, WorkshopMusic, string.Empty, string.Empty,
                NoonHour, EveryEvent, "G-PARTS"),
            new TownRoom(WorkshopToolsMap, "map/f/f04/i05", "f04i05", new string[] { "f04i05" }, WorkshopAmbience, WorkshopMusic, string.Empty, string.Empty,
                NoonHour, EveryEvent, "G-TOOLS"),
            new TownRoom(OperationsRoomMap, "map/s/s39", "s39", new string[] { "s39" }, "SR_256", WorkshopMusic, string.Empty, string.Empty, NoonHour, EveryEvent,
                "Operations Room"),
            new TownRoom(PaznosBridgeMap, "map/s/s30", PaznosBridgeName, new string[] { PaznosBridgeName }, "SR_258", WorkshopMusic, string.Empty, string.Empty,
                NoonHour, EveryEvent, "Paznos (Bridge)"),
            new TownRoom(PaznosDeckMap, "map/s/s29", "s29", new string[] { "s29" }, "SR_257", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour, NoEvent,
                "Paznos (Observatory)"),
            new TownRoom(PaznosBattleMap, "map/s/s55", "s55", new string[] { "s55" }, string.Empty, ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Paznos"),
            new TownRoom(PalaceMap, "map/g/g05", "g05", new string[] { "g05" }, "SR_270", 6, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Moon Flower Palace"),
            new TownRoom(StonehengeMap, "map/s/s11", "s11", new string[] { "s11" }, "SR_160", 5, IxionFolder, IxionName, NoonHour,
                EveryEvent, "Kazarov Stonehenge"),
            new TownRoom(PalaceStopMap, "map/s/s12", "s12", new string[] { "s12" }, "SR_272", PalaceMusic, IxionFolder, IxionName, NoonHour,
                EveryEvent, "Moon Flower Palace Stop"),
            new TownRoom(PastPalaceStopMap, "map/s/s31", "s31", new string[] { "s31" }, "SR_271", PalaceMusic, IxionFolder, IxionName, NoonHour,
                EveryEvent, "Moon Flower Palace Stop"),
            new TownRoom(RestoredPalaceStopMap, "map/s/s34", "s34", new string[] { "s34" }, "SR_273", PalaceMusic, IxionFolder, IxionName, NoonHour,
                EveryEvent, "Moon Flower Palace Stop"),
            new TownRoom(188, "map/s/s71", "s71", new string[] { "s71" }, "SR_272", ActionMusic.NoMusic, IxionFolder, IxionName, NoonHour,
                NoEvent, "Moon Flower Palace Stop"),
            new TownRoom(78, "map/s/s35", "s35", new string[] { "s35" }, "SR_273", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Moon Flower Palace Surfacing"),
            new TownRoom(IxionEngineMap, "map/s/s37", "s37", new string[] { "s37" }, "SR_310", 55, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Ixion (Engine Room)"),
            new TownRoom(IxionGuestMap, "map/s/s38", "s38", new string[] { "s38" }, "SR_310", 55, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Ixion (Guest Room)"),
            new TownRoom(131, "map/s/s53", "s53", new string[] { "s53" }, "SR_248", ActionMusic.NoMusic, IxionFolder, IxionName, NoonHour,
                NoEvent, "Central Lab (Event)"),
            new TownRoom(158, "map/s/s58", "s58", new string[] { "s58" }, "SR_311", ActionMusic.NoMusic, IxionFolder, IxionName, NoonHour,
                NoEvent, "Subdimension"),
            new TownRoom(159, "map/s/s59", "s59", new string[] { "s59" }, "SR_245", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Luna Lab"),
            new TownRoom(FoyerMap, "map/d/d06/e01", "d06e01", new string[] { "d06e01" }, "SR_170", PalaceMusic, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Flower Palace Foyer"),
            new TownRoom(126, "map/s/s44", "s44", new string[] { "s44" }, string.Empty, ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Moon Flower Palace"),
            new TownRoom(150, "map/s/s32", "s32", new string[] { "s32" }, string.Empty, ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Moon Flower Palace vs Paznos"),
            new TownRoom(177, "map/s/s65", "s65", new string[] { "s65" }, "SR_270", 6, string.Empty, string.Empty, NoonHour,
                NoEvent, "Moon Flower Palace"),
            new TownRoom(179, "map/s/s66", "s66", new string[] { "s66" }, "SR_160", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Kazarov Stonehenge"),
            new TownRoom(180, "map/s/s67", "s67", new string[] { "s67" }, "SR_176", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Palace Terrace"),
            new TownRoom(186, "map/s/s68", "s68", new string[] { "s68" }, "SR_272", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Moon Flower Palace"),
            new TownRoom(PalaceYardMap, "map/s/s70", "s70", new string[] { "s70" }, "SR_272", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                NoEvent, "Moon Flower Palace"),
            PalmBrinksRoom.CreateTown(),
            new PalmBrinksRoom(28, "map/i/i01/h02", "i01h02", PalmBrinksRoom.HouseMusic, "Polly's Bakery"),
            new PalmBrinksRoom(30, "map/i/i01/h04", "i01h04", PalmBrinksRoom.HouseMusic, "Weapon Shop"),
            new PalmBrinksRoom(31, "map/i/i01/h05", "i01h05", PalmBrinksRoom.HouseMusic, "Morton's Sundries"),
            new PalmBrinksRoom(32, "map/i/i01/h06", "i01h06", PalmBrinksRoom.HouseMusic, "Police Station"),
            new PalmBrinksRoom(33, "map/i/i01/h07", "i01h07", PalmBrinksRoom.ChurchMusic, "Church"),
            new PalmBrinksRoom(36, "map/i/i02/h03", "i02h03", PalmBrinksRoom.HouseMusic, "Bar"),
            new PalmBrinksRoom(37, "map/i/i03/h01", "i03h01", PalmBrinksRoom.HouseMusic, "City Hall Lobby"),
            new PalmBrinksRoom(42, "map/i/i04/h01", "i04h01a", PalmBrinksRoom.HouseMusic, "Maximilian's House"),
            new PalmBrinksRoom(44, "map/i/i04/h01", "i04h01c", PalmBrinksRoom.HouseMusic, "Kitchen"),
            new PalmBrinksRoom(45, "map/i/i04/h01", "i04h01d", PalmBrinksRoom.HouseMusic, "Gerald's Room"),
            new PalmBrinksRoom(46, "map/i/i04/h01", "i04h01e", PalmBrinksRoom.HouseMusic, "Servant's Room"),
            new PalmBrinksRoom(47, "map/i/i04/h01", "i04h01f", PalmBrinksRoom.HouseMusic, "Hallway Room"),
            new PalmBrinksRoom(48, "map/i/i04/h02", "i04h02", PalmBrinksRoom.HouseMusic, "Claire's House"),
            new PalmBrinksRoom(49, "map/i/i04/h02", "i04h02a", PalmBrinksRoom.HouseMusic, "Claire's Room"),
            new PalmBrinksRoom(50, "map/i/i04/h02", "i04h02b", PalmBrinksRoom.HouseMusic, "Claire's Dad's Room"),
            new PalmBrinksRoom(51, "map/i/i05/h01", "i05h01", PalmBrinksRoom.HouseMusic, "Dell Clinic"),
            new PalmBrinksRoom(52, "map/i/i04/h03", "i04h03", PalmBrinksRoom.HouseMusic, "Parn's Studio"),
            new PalmBrinksRoom(89, "map/i/i04/h05", "i04h05", PalmBrinksRoom.HouseMusic, "Morton's House"),
            new TownRoom(PalmBrinksRoom.EntranceMap, "map/d/d01/e01", "d01e01", new string[] { "d01e01" }, "SR_110", 15, string.Empty, string.Empty, NoonHour,
                NoEvent, "Channel Entrance"),
            new TownRoom(OpeningMap, "map/m/m08", "m08", new string[] { "m08" }, "SR_005", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour, NoEvent,
                PalmBrinksName),
            new TownRoom(CircusSquareMap, "map/m/m06", "m06", new string[] { "m06", "m06b" }, "SR_002", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                EveryEvent, PalmBrinksName),
            new TownRoom(RainMap, "map/m/m07", "m07", new string[] { "m07" }, "SR_001", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour, NoEvent,
                PalmBrinksName),
            new TownRoom(RepairShopMap, "map/s/s42", "s42", new string[] { "s42" }, "SR_001", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour,
                EveryEvent, "Repair Shop"),
            new TownRoom(172, "map/s/s60", "s60", new string[] { "s60" }, "SR_050", ActionMusic.NoMusic, string.Empty, string.Empty, NoonHour, NoEvent,
                PalmBrinksName),
            new VillageHouseRoom(VillageHouseRoom.FirstStrawHouseMap, StrawHouseFolder, "a01ia"),
            new VillageHouseRoom(VillageHouseRoom.FirstStrawHouseMap + 1, StrawHouseFolder, "a01ib"),
            new VillageHouseRoom(VillageHouseRoom.FirstStrawHouseMap + 2, StrawHouseFolder, "a01ic"),
            new VillageHouseRoom(VillageHouseRoom.FirstStrawHouseMap + 3, StrawHouseFolder, "a01id"),
            new VillageHouseRoom(VillageHouseRoom.FirstWoodenHouseMap, WoodenHouseFolder, "a02ia"),
            new VillageHouseRoom(VillageHouseRoom.FirstWoodenHouseMap + 1, WoodenHouseFolder, "a02ib"),
            new VillageHouseRoom(VillageHouseRoom.FirstWoodenHouseMap + 2, WoodenHouseFolder, "a02ic"),
            new VillageHouseRoom(VillageHouseRoom.FirstWoodenHouseMap + 3, WoodenHouseFolder, "a02id"),
            new VillageHouseRoom(VillageHouseRoom.FirstBrickHouseMap, BrickHouseFolder, "a04ia"),
            new VillageHouseRoom(VillageHouseRoom.FirstBrickHouseMap + 1, BrickHouseFolder, "a04ib"),
            new VillageHouseRoom(VillageHouseRoom.FirstBrickHouseMap + 2, BrickHouseFolder, "a04ic"),
            new VillageHouseRoom(VillageHouseRoom.FirstBrickHouseMap + 3, BrickHouseFolder, "a04id"),
            new VillageHouseRoom(VillageHouseRoom.FirstIronHouseMap, IronHouseFolder, "a05ia"),
            new VillageHouseRoom(VillageHouseRoom.FirstIronHouseMap + 1, IronHouseFolder, "a05ib"),
            new VillageHouseRoom(VillageHouseRoom.FirstIronHouseMap + 2, IronHouseFolder, "a05ic"),
            new VillageHouseRoom(VillageHouseRoom.FirstIronHouseMap + 3, IronHouseFolder, "a05id"),
            new VillageHouseRoom(VillageHouseRoom.ChurchMap, ChurchFolder, "a20i01"),
        };

        public TownRoom(int MapNumber, string Folder, string Name, string[] ArrayScriptName, string AmbienceBank, int Music, string AddedMapFolder, string AddedMapName,
            int ShownHour, int WalkEvent, string PlaceName)
            : base(Folder, Name, ArrayScriptName, Array.IndexOf(ArrayEventFileMap, MapNumber) >= 0, AmbienceBank, Music, AddedMapFolder, AddedMapName, ShownHour, TownCellCount, TownDrawDistance)
        {
            this.MapNumber = MapNumber;
            this.WalkEvent = WalkEvent;
            this.PlaceName = PlaceName;
        }

        /// <summary>
        /// A town of several districts.
        /// </summary>
        protected TownRoom(int MapNumber, string Folder, string Name, string[] ArrayScriptName, string AmbienceBank, int Music, string[] ArrayDistrictFolder, int ShownHour,
            int CellCount, string PlaceName)
            : base(Folder, Name, ArrayScriptName, Array.IndexOf(ArrayEventFileMap, MapNumber) >= 0, AmbienceBank, Music, string.Empty, string.Empty, ArrayDistrictFolder,
                ShownHour, CellCount, TownDrawDistance)
        {
            this.MapNumber = MapNumber;
            this.PlaceName = PlaceName;
            WalkEvent = NoEvent;
        }

        /// <summary>
        /// The event boxes that answer while the party walks in the room.
        /// </summary>
        public bool HasOpenBox(GridMapEvent Box, StoryEventPlayer StoryEvents)
        {
            if (MapNumber == TownMap && Box.EventNumber == PalmBrinksRoom.SquareEvent && !StoryEvents.IsTourRunning())
            {
                return false;
            }

            if (IsStation() && Box.EventNumber == PalmBrinksRoom.TrainDoorEvent)
            {
                return PalmBrinksRoom.IsOpen(StoryEvents);
            }

            if (PalmBrinksRoom.IsOpen(StoryEvents) && PalmBrinksRoom.IsOpenBox(MapNumber, Box))
            {
                return true;
            }

            return WalkEvent == EveryEvent || WalkEvent == Box.EventNumber || (MapNumber == SindainMap && Box.EventNumber == SindainMapEvent);
        }

        /// <summary>
        /// The characters of the room's script its talk program answers for.
        /// </summary>
        public virtual int[] GetTalkers()
        {
            if (MapNumber == SwampMap)
            {
                return ArraySwampTalker;
            }

            if (MapNumber == TrainMap)
            {
                return ArrayTrainTalker;
            }

            if (MapNumber == PalmBrinksRoom.EntranceMap)
            {
                return ArrayEntranceTalker;
            }

            if (MapNumber == CircusSquareMap)
            {
                return ArrayCircusTalker;
            }

            if (MapNumber == SindainMap)
            {
                return ArraySindainTalker;
            }

            if (MapNumber == BalanceStationMap)
            {
                return ArrayBalanceTalker;
            }

            if (MapNumber == BalanceMap)
            {
                return ArrayStandTalker;
            }

            if (MapNumber == VeniccioStationMap || MapNumber == HeimRadaStationMap || MapNumber == PaznosBridgeMap)
            {
                return ArraySindainTalker;
            }

            if (MapNumber == PauHouseMap)
            {
                return ArrayPauTalker;
            }

            if (MapNumber == ShiguraMap)
            {
                return ArrayShiguraTalker;
            }

            if (MapNumber == ContestMap)
            {
                return ArrayContestTalker;
            }

            if (MapNumber == RaceStandMap)
            {
                return ArrayRaceTalker;
            }

            return ArrayNoTalker;
        }

        public bool HasPool()
        {
            return MapNumber == RaceStandMap || MapNumber == RacePoolMap;
        }

        /// <summary>
        /// The scenes of the square start in silence; it has the town's music only for those who walk in it.
        /// </summary>
        public bool IsQuiet(int Program)
        {
            return MapNumber == SquareSceneMap && Program != WalkInEvent;
        }

        /// <summary>
        /// The locomotive and the cars behind it, whose doors lead on by programs of their own.
        /// </summary>
        public bool IsInsideTrain()
        {
            return MapNumber == TrainMap || MapNumber == CarriageMap;
        }

        public bool HasPassengers()
        {
            return MapNumber == CarriageMap || MapNumber == IxionGuestMap;
        }

        /// <summary>
        /// The cars where people sit and the engine of Ixion are too narrow for the camera to turn in.
        /// </summary>
        public bool HasTrainCamera()
        {
            return MapNumber == CarriageMap || MapNumber == IxionGuestMap || MapNumber == IxionEngineMap;
        }

        public float GetTrainCameraHeight()
        {
            if (MapNumber == IxionEngineMap)
            {
                return EngineCameraHeight;
            }

            return CarCameraHeight;
        }

        public static bool IsIxionInPlaceOfTrain(FinishedRoom Room, int Chapter)
        {
            return Room.AddedMapName == TrainName && Chapter >= FirstIxionChapter && Chapter <= LastIxionChapter;
        }

        public bool IsStation()
        {
            return Array.IndexOf(ArrayStationMap, MapNumber) >= 0;
        }

        /// <summary>
        /// A map whose doors lead to maps of their own: those of the future with their shops, and Palm Brinks.
        /// </summary>
        public bool HasShopDoors()
        {
            return MapNumber == TempleMap || MapNumber == WorkshopMap || MapNumber == TownMap;
        }

        /// <summary>
        /// The map a shop of the future or a house of Palm Brinks leads back to, NoMap for any other map.
        /// </summary>
        public static int GetShopStreet(int MapNumber, StoryEventPlayer StoryEvents)
        {
            if (PalmBrinksRoom.IsHouse(MapNumber) && PalmBrinksRoom.IsOpen(StoryEvents))
            {
                return TownMap;
            }

            switch (MapNumber)
            {
                case BistroMap:
                case TempleItemsMap:
                case TempleWeaponsMap:
                    return TempleMap;

                case WorkshopWeaponsMap:
                case WorkshopPartsMap:
                case WorkshopToolsMap:
                    return WorkshopMap;

                default:
                    return NoMap;
            }
        }

        /// <summary>
        /// The map the way out of an interior leads to, a house's to the village it stands in; NoMap for a map that is no interior.
        /// </summary>
        public static int GetOuterMap(int MapNumber, int VillageNumber, StoryEventPlayer StoryEvents)
        {
            if (VillageHouseRoom.IsHouse(MapNumber))
            {
                return VillageNumber;
            }

            return GetShopStreet(MapNumber, StoryEvents);
        }

        /// <summary>
        /// Whether a map is in the future of its village.
        /// </summary>
        public static bool IsFutureMap(int MapNumber)
        {
            int MapType = GetMapType(MapNumber);
            return MapType == FutureMapType || MapType == FutureInteriorMapType;
        }

        /// <summary>
        /// _GET_MAP_TYPE: the kind of a map (map1.cfg).
        /// </summary>
        public static int GetMapType(int MapNumber)
        {
            if (VillageHouseRoom.IsHouse(MapNumber))
            {
                return VillageHouseMapType;
            }

            if (PalmBrinksRoom.IsHouse(MapNumber) && MapNumber != PalmBrinksRoom.StationMap)
            {
                return HouseMapType;
            }

            switch (MapNumber)
            {
                case SwampMap:
                case ChannelFloorMap:
                case WoodFloorMap:
                case CanyonFloorMap:
                case CaveFloorMap:
                case VolcanoFloorMap:
                case PalaceFloorMap:
                case MineFloorMap:
                case GardenMap:
                case AlexandraRoomMap:
                    return ForestMapType;

                case ChamberDoorMap:
                    return TownMapType;

                case ShiguraMap:
                    return BossMapType;

                case VillageMap:
                case BalanceMap:
                case VeniccioMap:
                case HeimRadaMap:
                case PalaceMap:
                case PaznosBattleMap:
                    return VillageMapType;

                case FirbitsHouseMap:
                case CarpenterionMap:
                case LinHouseMap:
                case PauHouseMap:
                    return HouseMapType;

                case MallMap:
                case TempleMap:
                case LabMap:
                case CentralLabMap:
                case WorkshopMap:
                case OperationsRoomMap:
                case PaznosBridgeMap:
                case PaznosDeckMap:
                    return FutureMapType;

                case BistroMap:
                case TempleItemsMap:
                case TempleWeaponsMap:
                case FirstLabMap:
                case SecondLabMap:
                case ThirdLabMap:
                case FourthLabMap:
                case WorkshopWeaponsMap:
                case WorkshopPartsMap:
                case WorkshopToolsMap:
                    return FutureInteriorMapType;

                default:
                    if (BossRoom.GetMapRoom(MapNumber) != null)
                    {
                        return BossMapType;
                    }

                    return TownMapType;
            }
        }

        /// <summary>
        /// The number of a dungeon's floors among the maps.
        /// </summary>
        public static int GetFloorMapNumber(int DungeonNumber)
        {
            if (DungeonNumber == GridDungeon.ButterflyWood)
            {
                return WoodFloorMap;
            }

            if (DungeonNumber == GridDungeon.StarlightCanyon)
            {
                return CanyonFloorMap;
            }

            if (DungeonNumber == GridDungeon.OceanCave)
            {
                return CaveFloorMap;
            }

            if (DungeonNumber == GridDungeon.MountGundor)
            {
                return VolcanoFloorMap;
            }

            if (DungeonNumber == GridDungeon.MoonFlowerPalace)
            {
                return PalaceFloorMap;
            }

            if (DungeonNumber == GridDungeon.ZelmiteMine)
            {
                return MineFloorMap;
            }

            return ChannelFloorMap;
        }

        /// <summary>
        /// The map a dungeon is entered from, the first one only once the party can come back to it.
        /// </summary>
        public static int GetDungeonMap(int DungeonNumber)
        {
            if (DungeonNumber == GridDungeon.StarlightCanyon)
            {
                return BalanceMap;
            }

            if (DungeonNumber == GridDungeon.OceanCave)
            {
                return VeniccioMap;
            }

            if (DungeonNumber == GridDungeon.MountGundor)
            {
                return HeimRadaMap;
            }

            if (DungeonNumber == GridDungeon.MoonFlowerPalace)
            {
                return FoyerMap;
            }

            if (DungeonNumber == GridDungeon.ZelmiteMine)
            {
                return TownMap;
            }

            if (DungeonNumber == GridDungeon.FirstDungeon)
            {
                return PalmBrinksRoom.EntranceMap;
            }

            return SindainMap;
        }

        /// <summary>
        /// The room a _GOTO_EDIT goes to. Before the train runs, the town's own programs only show it for a frame before they enter the shop.
        /// </summary>
        public static TownRoom GetEventRoom(int MapNumber, StoryEventPlayer StoryEvents)
        {
            if (PalmBrinksRoom.IsDistrict(MapNumber) && PalmBrinksRoom.IsOpen(StoryEvents))
            {
                return GetRoom(TownMap);
            }

            if (MapNumber == TownMap)
            {
                return GetRoom(ShopMap);
            }

            return GetRoom(MapNumber);
        }

        /// <summary>
        /// The program of the room a _GOTO_EDIT starts.
        /// </summary>
        public static int GetRoomEvent(int MapNumber, int EventNumber, StoryEventPlayer StoryEvents)
        {
            if (PalmBrinksRoom.IsOpen(StoryEvents))
            {
                return EventNumber;
            }

            if (MapNumber == TownMap && EventNumber == TownShopEvent)
            {
                return ShopEvent;
            }

            if (MapNumber == TownMap)
            {
                return ShopDefeatEvent;
            }

            if (MapNumber == SquareMap && EventNumber == TownWayOnEvent)
            {
                return SquareWayOnEvent;
            }

            return EventNumber;
        }

        /// <summary>
        /// The room of a map's number, or null for a map no scene of the dungeon goes to.
        /// </summary>
        public static TownRoom GetRoom(int MapNumber)
        {
            foreach (TownRoom ActiveRoom in ArrayRoom)
            {
                if (ActiveRoom.MapNumber == MapNumber)
                {
                    return ActiveRoom;
                }
            }

            return null;
        }

        public static TownRoom GetRoom(string MapName)
        {
            foreach (TownRoom ActiveRoom in ArrayRoom)
            {
                if (ActiveRoom.Name == MapName)
                {
                    return ActiveRoom;
                }
            }

            return null;
        }

        /// <summary>
        /// The script of a town map _LOAD_SCRIPT names, or an empty path.
        /// </summary>
        public static string GetScriptPath(string ScriptName)
        {
            foreach (TownRoom ActiveRoom in ArrayRoom)
            {
                if (Array.IndexOf(ActiveRoom.ArrayScriptName, ScriptName) >= 0)
                {
                    return ActiveRoom.GetRoomScriptPath(ScriptName);
                }
            }

            return string.Empty;
        }
    }
}
