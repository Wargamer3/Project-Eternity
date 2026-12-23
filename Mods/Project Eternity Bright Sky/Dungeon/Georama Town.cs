using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A town the player builds (a georama, editground's enum Town): its number, which is its dungeon's, its plots' part table (EditPartsData)
    /// and how many villager wishes make it whole (parts_max). Muska Racka is town 3, gedit/e04, whose nine wishes MuskaRequest reads.
    /// Its villagers' houses are EditCharaData's: villager N is the element 40 + N of its house's part. The Moon Factory is town 4, gedit/e05,
    /// a robot built piece by piece on a 6 by 8 grid, whose thirteen wishes YellowRequest reads (each piece plugged on the right one, its
    /// connector "setuzoku" lit), built with a close camera (MoveEditCursor's TOWN_YELLOW_DROPS case) and its own sound.
    /// </summary>
    public class GeoramaTown
    {
        public const int NoruneTown = 0;
        public const int MatatakiTown = 1;
        public const int QueensTown = 2;
        public const int MuskaRackaTown = 3;
        public const int YellowDropsTown = 4;
        public const int DarkHeavenCastleTown = 5;

        /// <summary>
        /// A town's villagers (VILLAGER_INFO villagers[16]).
        /// </summary>
        public const int VillagerCount = 16;

        /// <summary>
        /// The element that is villager N is element FirstVillagerElement + N (AlreadyPeopleTalk: chip_no - 40).
        /// </summary>
        public const int FirstVillagerElement = 40;

        /// <summary>
        /// EditLoop's FadeOutToEvent(0x83): the program that rewards the whole town, run as the player leaves building with every wish met.
        /// </summary>
        public const int CompleteProgram = 131;

        /// <summary>
        /// FadeOutToEvent(plot + 200): a story building's completion event, as the Moon Factory's head gives the Admission Ticket (200).
        /// </summary>
        public const int FirstStoryEventProgram = 200;

        /// <summary>
        /// The developer's layout every town folder holds (gdata0.edt, CEditGround::Load), which the start of the town uses here.
        /// </summary>
        public const string DeveloperLayoutName = "gdata0.edt";

        private const int NoruneRequestCount = 8;
        private const int MatatakiRequestCount = 10;
        private const int QueensRequestCount = 10;

        /// <summary>
        /// Game int flag 1 (Suzy's shop name, chosen by the town script's naming menu) and the message shift it puts on plot 1's name and help
        /// (GetAtraMsgNo / AtoraMsgNoGet's TOWN_QUEENS case: flag + 28 while above 0).
        /// </summary>
        public const int QueensShopNameFlag = 1;
        public const int QueensShopNamePlot = 1;
        public const int QueensShopNameMessageOffset = 28;
        private const int MuskaRackaRequestCount = 9;
        private const int MoonFactoryRequestCount = 13;

        /// <summary>
        /// MoveEditCursor at the Moon Factory: the camera 0.2 times as far and 0.6 times as high, the stick's steps 0.6 times as long,
        /// SndSePlay(333) for a part placed.
        /// </summary>
        private const float MoonFactoryCameraDistanceScale = 0.2f;
        private const float MoonFactoryCameraHeightScale = 0.6f;
        private const float MoonFactoryStickScale = 0.6f;
        private const int MoonFactoryPlaceSound = 333;
        private const string MoonFactoryConnectorObjectName = "setuzoku";
        public const int DefaultPlaceSound = 13;

        /// <summary>
        /// Chip numbers: objects 0 to 39, villagers 40 to 99.
        /// </summary>
        public const int ChipKindCount = 100;
        private const int MuskaSharedPictureChip = 12;
        private const int MuskaSharedPicture = 9;

        /// <summary>
        /// The step sounds of each town's grid ground (kGridFootSounds), by town number.
        /// </summary>
        private static readonly int[] ArrayGridFootSound = { 0, 1, 0, 14, 2 };

        /// <summary>
        /// EditElementData[5]: the picture and the message of each of the castle's chips.
        /// </summary>
        // GetNowMapTransAtraMap's towns for the maps from FirstStoryMap on (s00).
        private const int FirstStoryMap = 11;
        private static readonly int[] ArrayStoryMapTown = { 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 4, 3, 4, 5, 5, 5, 3, 1, 4, 4, 4, 4, 1, 3, 2, 3, 4, 5, 2, 5 };
        private static readonly int[] ArrayCastleChipPicture = { 1, 6, 0, 3, 4, 5, 2, 7, 8, 9, 10, 20, 12, 13, 14, 15, 16, 17, 18, 19, 21, 25, 24, 27, 22, 11, 26, 23, 28 };
        private static readonly int[] ArrayCastleChipMessage = { 1, 6, 0, 3, 4, 5, 2, 7, 8, 9, 10, 20, 12, 13, 14, 15, 16, 17, 18, 19, 21, 22, 23, 24, 25, 11, 26, 27, 28 };
        private const int TotemFirstPiece = 10;
        private const int TotemSecondPiece = 11;
        private const int TreePiece = 9;

        public readonly int TownNumber;
        public readonly GeoramaPartData[] ArrayPartData;
        public readonly int RequestCount;

        /// <summary>
        /// Each villager's house and element, by its number (EditCharaData[town]); NoHouse past the town's own.
        /// </summary>
        public readonly GeoramaVillagerHome[] ArrayVillagerHome;

        /// <summary>
        /// EditCharaData's character for a villager where it is not the cfg's PEOPLE2 one (Norune's villager 14, the cat c04cat); empty to keep it.
        /// </summary>
        public readonly string[] ArrayVillagerCharacter;

        /// <summary>
        /// The river ends the town keeps at its grids' edges (Matataki's six), none elsewhere.
        /// </summary>
        public readonly List<GeoramaRiverEnd> ListFixedRiverEnd;

        /// <summary>
        /// Each Atla chip's picture cell (obtip's for objects, obperson's for villagers, 7 to a row of 36 texels) and message (atrames.bin
        /// 1040 + 200 * town + it, 40 more for a villager), by chip number (EditElementData[town][40 + chip]).
        /// </summary>
        public readonly int[] ArrayChipPicture;
        public readonly int[] ArrayChipMessage;

        /// <summary>
        /// The building mode's camera, stick step and place sound for this town (1, 1, 1 and 13 but at the Moon Factory).
        /// </summary>
        public float EditCameraDistanceScale;
        public float EditCameraHeightScale;
        public float EditStickScale;
        public int PlaceSound;

        /// <summary>
        /// The object every part of the town shows only while its wish is met and it stands on the grid (YellowRequest's "setuzoku"); empty
        /// for none.
        /// </summary>
        public string ConnectorObjectName;

        /// <summary>
        /// Whether the parts are memories (Dark Heaven Castle's twelve): nothing is built with them, and Cross on a whole one plays it.
        /// </summary>
        public bool HasMemories;

        /// <summary>
        /// The step sounds of the town's grid ground.
        /// </summary>
        public int GridFootSound
        {
            get
            {
                if (TownNumber < 0 || TownNumber >= ArrayGridFootSound.Length)
                {
                    return 0;
                }

                return ArrayGridFootSound[TownNumber];
            }
        }

        public GeoramaTown(int TownNumber, GeoramaPartData[] ArrayPartData, int RequestCount)
            : this(TownNumber, ArrayPartData, RequestCount, new GeoramaVillagerHome[0])
        {
        }

        public GeoramaTown(int TownNumber, GeoramaPartData[] ArrayPartData, int RequestCount, GeoramaVillagerHome[] ArrayVillagerHome)
        {
            this.TownNumber = TownNumber;
            ArrayChipPicture = new int[ChipKindCount];
            ArrayChipMessage = new int[ChipKindCount];
            for (int C = 0; C < ChipKindCount; ++C)
            {
                ArrayChipPicture[C] = C % FirstVillagerElement;
                ArrayChipMessage[C] = C % FirstVillagerElement;
            }

            this.ArrayVillagerHome = new GeoramaVillagerHome[VillagerCount];
            for (int V = 0; V < VillagerCount; ++V)
            {
                this.ArrayVillagerHome[V] = new GeoramaVillagerHome(GeoramaVillagerHome.NoHouse, GeoramaVillagerHome.NoHouse, false);
                if (V < ArrayVillagerHome.Length && ArrayVillagerHome[V] != null)
                {
                    this.ArrayVillagerHome[V] = ArrayVillagerHome[V];
                }
            }

            ListFixedRiverEnd = new List<GeoramaRiverEnd>();
            ArrayVillagerCharacter = new string[VillagerCount];
            for (int V = 0; V < VillagerCount; ++V)
            {
                ArrayVillagerCharacter[V] = string.Empty;
            }

            this.RequestCount = RequestCount;
            EditCameraDistanceScale = 1f;
            EditCameraHeightScale = 1f;
            EditStickScale = 1f;
            PlaceSound = DefaultPlaceSound;
            ConnectorObjectName = string.Empty;
            HasMemories = false;
            this.ArrayPartData = new GeoramaPartData[GeoramaMapInfo.PlotCount];
            for (int P = 0; P < this.ArrayPartData.Length; ++P)
            {
                this.ArrayPartData[P] = GeoramaPartData.CreateEmpty();
                if (P < ArrayPartData.Length && ArrayPartData[P] != null)
                {
                    this.ArrayPartData[P] = ArrayPartData[P];
                }
            }
        }

        /// <summary>
        /// The number scripts give a town (_SGET_REQUEST(town + 1), _MAP_JUMP), counted from 1.
        /// </summary>
        public int ScriptNumber
        {
            get
            {
                return TownNumber + 1;
            }
        }

        /// <summary>
        /// EditPartsData's Norune block (editpartsdata.cpp): the houses of Toan, Macho, Laura, Paige, Claude, Hag and Alnet (0 to 6), the old
        /// man's cart (7), Dran's windmill (8, a story building), the three small windmills (9 to 11), the pond (12), the trees (13, ten,
        /// five a pickup), the roads (14, 25, ten a pickup), the rivers (15, 20, five a pickup) and the bridges (16, five at once). A hut's
        /// second names open its inner door inside (EdPartsObjectOnOff mode 1); Alnet's house shows them in its second interior.
        /// EditCharaData[0]: villager N lives in house and element as below, the windmill's keeper and the cat included; EditElementData[0]
        /// gives chip 54 picture 13 and message 13, chip 55 picture 0 and message 14.
        /// </summary>
        public static GeoramaTown CreateNorune()
        {
            string[] ArrayHutInside = new string[] { "door2 -door1" };
            string[] ArrayHutSecondInside = new string[] { string.Empty, "door2 -door1" };
            GeoramaPartData[] ArrayPartData = new GeoramaPartData[GeoramaMapInfo.PlotCount];
            ArrayPartData[0] = CreateHouse(0, 1, new GeoramaElement[] { CreateElement(18, "taru", -1), CreateElement(19, "entotu", 12),
                CreateInteriorElement(20, "koya", ArrayHutInside, 12), CreateVillager(52), CreateVillager(40), CreateVillager(54) });
            ArrayPartData[1] = CreateHouse(1, 1, new GeoramaElement[] { CreateElement(0, "saku", 2), CreateElement(1, "light", 2),
                CreateInteriorElement(4, "bessitu -e01h02_c", ArrayHutInside, 3), CreateElement(5, "vabel", 3), CreateVillager(43), CreateVillager(42) });
            ArrayPartData[2] = CreateHouse(2, 1, new GeoramaElement[] { CreateElement(0, "saku", -1), CreateElement(1, "light", -1),
                CreateInteriorElement(2, "koya", ArrayHutInside, 10), CreateElement(6, "chari", 9), CreateVillager(50), CreateVillager(49) });
            ArrayPartData[3] = CreateHouse(3, 1, new GeoramaElement[] { CreateElement(0, "saku", -1), CreateElement(1, "light", 6),
                CreateInteriorElement(2, "koya", ArrayHutInside, -1), CreateElement(7, "syarin", 5), CreateVillager(45), CreateVillager(46) });
            ArrayPartData[4] = CreateHouse(4, 1, new GeoramaElement[] { CreateElement(0, "saku", -1), CreateElement(1, "light", -1),
                CreateInteriorElement(2, "koya", ArrayHutInside, -1), CreateElement(8, "benchi", -1), CreateElement(9, "hako", 1), CreateVillager(41) });
            ArrayPartData[5] = CreateHouse(5, 1, new GeoramaElement[] { CreateElement(0, "saku", -1), CreateElement(1, "light", -1),
                CreateInteriorElement(2, "koya", ArrayHutInside, -1), CreateElement(8, "benchi", 4), CreateElement(10, "tubo", 4), CreateVillager(44) });
            ArrayPartData[6] = CreateHouse(6, 1, new GeoramaElement[] { CreateElement(1, "light", 8),
                CreateInteriorElement(2, "koya", ArrayHutSecondInside, 7), CreateElement(3, "step", -1), CreateVillager(48), CreateVillager(47),
                CreateVillager(55) });
            ArrayPartData[7] = CreateHouse(7, 1, new GeoramaElement[] { CreateElement(11, "goods", 11), CreateElement(12, "kanban", 11),
                CreateElement(1, "rampu", -1), CreateVillager(51) });
            ArrayPartData[8] = CreateHouse(8, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(13, "hane", -1),
                CreateElement(14, "taimatu", -1), CreateElement(15, "tuno", -1), CreateElement(12, "kanban", -1) });
            for (int W = 9; W <= 11; ++W)
            {
                ArrayPartData[W] = new GeoramaPartData(1, 0, 9, W, 0, new GeoramaElement[] { CreateElement(16, "hane", -1),
                    CreateElement(17, "hashigo", -1) });
            }

            ArrayPartData[12] = new GeoramaPartData(1, 0, 10, 12, 0, null);
            ArrayPartData[13] = new GeoramaPartData(10, 5, 12, 13, 0, null);
            ArrayPartData[14] = new GeoramaPartData(25, 10, 13, 14, 0, null);
            ArrayPartData[15] = new GeoramaPartData(20, 5, 14, 15, 0, null);
            ArrayPartData[16] = new GeoramaPartData(5, 0, 15, 16, 0, null);
            // EditCharaData[0]: p47a, p12a, p07a, p01a, p13a, p06a, p09a, p08a, p05a, p03a, p04a, p02a, p10a, p14a (no house), the cat, p47a.
            GeoramaVillagerHome[] ArrayHome = new GeoramaVillagerHome[] { new GeoramaVillagerHome(0, 4, false), new GeoramaVillagerHome(4, 5, true),
                new GeoramaVillagerHome(1, 5, true), new GeoramaVillagerHome(1, 4, true), new GeoramaVillagerHome(5, 5, true),
                new GeoramaVillagerHome(3, 4, true), new GeoramaVillagerHome(3, 5, true), new GeoramaVillagerHome(6, 4, true),
                new GeoramaVillagerHome(6, 3, true), new GeoramaVillagerHome(2, 5, true), new GeoramaVillagerHome(2, 4, true),
                new GeoramaVillagerHome(7, 3, false), new GeoramaVillagerHome(0, 3, true),
                new GeoramaVillagerHome(GeoramaVillagerHome.NoHouse, GeoramaVillagerHome.NoHouse, true), new GeoramaVillagerHome(0, 5, true),
                new GeoramaVillagerHome(6, 5, false) };
            GeoramaTown Norune = new GeoramaTown(NoruneTown, ArrayPartData, NoruneRequestCount, ArrayHome);
            Norune.ArrayVillagerCharacter[14] = "c04cat";
            Norune.ArrayChipPicture[54] = 13;
            Norune.ArrayChipMessage[54] = 13;
            Norune.ArrayChipPicture[55] = 0;
            Norune.ArrayChipMessage[55] = 14;
            return Norune;
        }

        /// <summary>
        /// EditPartsData's Matataki block (editpartsdata.cpp): Pao's, Cacao's, Bunbuku and Kululu's, Kye and Momo's (a story building), Mayor
        /// Baron's, Couscous's, Gob's and Ro and Annie's (a story building) houses (0 to 7), the three wells (8 to 10), the three water mills
        /// that stand on a straight river (11 to 13, ON_RIVER_PARTS), Mr. Mustache's shop (14), the trees (15, ten, five a pickup), the rivers
        /// (16, forty, five a pickup), the bridges (17, five at once) and the two plateaus that raise the ground one and two steps (18, 19).
        /// EditCharaData[1] keeps the cfg's models; EditElementData[1] shows each chip's own picture and message. Each of its three grids has
        /// two river ends of its own (GetPartsExtra, Clear): from the off-grid cell to the cell inside.
        /// </summary>
        public static GeoramaTown CreateMatataki()
        {
            string[] ArrayDoorInside = new string[] { "doa2 -doa1" };
            GeoramaPartData[] ArrayPartData = new GeoramaPartData[GeoramaMapInfo.PlotCount];
            ArrayPartData[0] = CreateHouse(0, 1, new GeoramaElement[] { CreateElement(0, "taimatu", -1), CreateElement(1, "kanban", -1),
                CreateElement(2, "kaidan", -1), CreateElement(4, "sentaku", 7), CreateVillager(47) });
            ArrayPartData[1] = CreateHouse(1, 1, new GeoramaElement[] { CreateElement(0, "taimatu", -1), CreateElement(1, "kanban", -1),
                CreateElement(2, "kaidan", -1), CreateElement(4, "sentaku", -1), CreateInteriorElement(5, "koya", ArrayDoorInside, 3), CreateVillager(43) });
            ArrayPartData[2] = CreateHouse(2, 1, new GeoramaElement[] { CreateElement(0, "taimatu", 2), CreateElement(1, "kanban", -1),
                CreateElement(2, "kaidan", -1), CreateInteriorElement(5, "koya", ArrayDoorInside, 1), CreateVillager(41), CreateVillager(42) });
            ArrayPartData[3] = CreateHouse(3, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(0, "taimatu", 8),
                CreateElement(1, "kanban", 9), CreateElement(2, "kaidan", -1), CreateInteriorElement(5, "koya -h04_c", ArrayDoorInside, -1),
                CreateVillager(48), CreateVillager(49) });
            ArrayPartData[4] = CreateHouse(4, 1, new GeoramaElement[] { CreateElement(0, "taimatu", -1), CreateElement(1, "kanban", -1),
                CreateInteriorElement(7, "yane", new string[] { "yane" }, 0), CreateElement(8, "eda", -1), CreateVillager(40) });
            ArrayPartData[5] = CreateHouse(5, 1, new GeoramaElement[] { CreateElement(0, "taimatu", -1), CreateElement(1, "kanban", -1),
                CreateElement(9, "kusa", 4), CreateVillager(44) });
            ArrayPartData[6] = CreateHouse(6, 1, new GeoramaElement[] { CreateElement(0, "taimatu", -1), CreateElement(1, "kanban", -1),
                CreateElement(10, "hone -h07_c", 5), CreateElement(11, "ki", 5), CreateVillager(45) });
            ArrayPartData[7] = CreateHouse(7, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(0, "taimatu", -1),
                CreateElement(1, "kanban", -1), CreateInteriorElement(12, "nikai", ArrayDoorInside, 11), CreateElement(13, "beranda", 10),
                CreateVillager(50), CreateVillager(51) });
            for (int W = 8; W <= 10; ++W)
            {
                ArrayPartData[W] = new GeoramaPartData(1, 0, 8, W, 0, new GeoramaElement[] { CreateElement(0, "taimatu", -1),
                    CreateElement(2, "kaidan", -1), CreateElement(7, "yane", -1), CreateElement(15, "taru", -1) });
            }

            for (int Mill = 11; Mill <= 13; ++Mill)
            {
                ArrayPartData[Mill] = new GeoramaPartData(1, 0, 9, Mill, 0, new GeoramaElement[] { CreateElement(0, "taimatu", -1),
                    CreateInteriorElement(14, "kuruma", new string[] { "haguruma -haguruma1" }, -1) });
            }

            ArrayPartData[14] = new GeoramaPartData(1, 0, 10, 14, 1, new GeoramaElement[] { CreateElement(0, "taimatu", -1),
                CreateElement(1, "kanban", 6), CreateElement(6, "kaidan", -1), CreateInteriorElement(3, "2f", new string[] { "iriguti -tobira" }, 6),
                CreateVillager(46) });
            ArrayPartData[15] = new GeoramaPartData(10, 5, 11, 15, 0, null);
            ArrayPartData[16] = new GeoramaPartData(40, 5, 12, 16, 0, null);
            ArrayPartData[17] = new GeoramaPartData(5, 0, 13, 17, 0, null);
            ArrayPartData[18] = new GeoramaPartData(1, 0, 14, 18, 0, null);
            ArrayPartData[19] = new GeoramaPartData(1, 0, 15, 19, 0, null);
            // EditCharaData[1]: p27a, p30a, p29a, p28a, p31a, p25a, p59a, p24a, p26a, p23a, p21a, p22a.
            GeoramaVillagerHome[] ArrayHome = new GeoramaVillagerHome[] { new GeoramaVillagerHome(4, 4, true), new GeoramaVillagerHome(2, 4, true),
                new GeoramaVillagerHome(2, 5, true), new GeoramaVillagerHome(1, 5, true), new GeoramaVillagerHome(5, 3, true),
                new GeoramaVillagerHome(6, 4, true), new GeoramaVillagerHome(14, 4, true), new GeoramaVillagerHome(0, 4, true),
                new GeoramaVillagerHome(3, 4, false), new GeoramaVillagerHome(3, 5, false), new GeoramaVillagerHome(7, 4, false),
                new GeoramaVillagerHome(7, 5, false) };
            GeoramaTown Matataki = new GeoramaTown(MatatakiTown, ArrayPartData, MatatakiRequestCount, ArrayHome);
            Matataki.ListFixedRiverEnd.Add(new GeoramaRiverEnd(0, new Point(5, -1), new Point(5, 0)));
            Matataki.ListFixedRiverEnd.Add(new GeoramaRiverEnd(0, new Point(2, 8), new Point(2, 7)));
            Matataki.ListFixedRiverEnd.Add(new GeoramaRiverEnd(1, new Point(3, 6), new Point(3, 5)));
            Matataki.ListFixedRiverEnd.Add(new GeoramaRiverEnd(1, new Point(12, 3), new Point(11, 3)));
            Matataki.ListFixedRiverEnd.Add(new GeoramaRiverEnd(2, new Point(4, -1), new Point(4, 0)));
            Matataki.ListFixedRiverEnd.Add(new GeoramaRiverEnd(2, new Point(3, 8), new Point(3, 7)));
            return Matataki;
        }

        /// <summary>
        /// EditPartsData's Queens block (editpartsdata.cpp): Ruty's fish store, Suzy's watery, Lana's fruit store, Jack's weapon shop, Joker's
        /// house, Yaya's Divining House, the Cathedral, Basker's store (with its upstairs, MAPJUMP 1), the King's house and the Sheriff's office
        /// (0 to 9), the fountain (10) and the tower (11), whose picture and name messages are each other's, the trees (12, ten, five a pickup)
        /// and the roads (13, thirty, five a pickup). EditCharaData[2] keeps the cfg's models; EditElementData[2] shows each chip's own picture
        /// and message.
        /// </summary>
        public static GeoramaTown CreateQueens()
        {
            string[] ArrayShadeInside = new string[] { "hiyoke" };
            GeoramaPartData[] ArrayPartData = new GeoramaPartData[GeoramaMapInfo.PlotCount];
            ArrayPartData[0] = CreateHouse(0, 1, new GeoramaElement[] { CreateElement(2, "car1", -1), CreateElement(2, "car2", -1),
                CreateElement(2, "car3", 1), CreateVillager(41) });
            ArrayPartData[1] = CreateHouse(1, 1, new GeoramaElement[] { CreateElement(1, "taru", 3), CreateElement(17, "tubo", 3),
                CreateElement(0, "car", -1), CreateElement(6, "ranpu", -1), CreateVillager(43) });
            ArrayPartData[2] = CreateHouse(2, 1, new GeoramaElement[] { CreateElement(21, "car1", -1), CreateElement(21, "car2", -1),
                CreateElement(21, "car3", 2), CreateVillager(42) });
            ArrayPartData[3] = CreateHouse(3, 1, new GeoramaElement[] { CreateElement(3, "entotu", 0),
                CreateInteriorElement(4, "hiyoke", ArrayShadeInside, 0), CreateElement(5, "kanban", -1), CreateElement(6, "taimatu", -1),
                CreateInteriorElement(19, "betu -e03h04_s -e03h04c", new string[] { "door2 -door1" }, -1), CreateVillager(40) });
            ArrayPartData[4] = CreateHouse(4, 1, new GeoramaElement[] { CreateElement(3, "entotu", -1),
                CreateInteriorElement(4, "hiyoke", ArrayShadeInside, -1), CreateElement(5, "kanban", -1), CreateElement(6, "taimatu", -1),
                CreateVillager(44) });
            ArrayPartData[5] = CreateHouse(5, 1, new GeoramaElement[] { CreateElement(7, "hebi", 9), CreateElement(5, "kanban", -1),
                CreateVillager(49) });
            ArrayPartData[6] = CreateHouse(6, 1, new GeoramaElement[] { CreateInteriorElement(9, "yane", new string[] { "yane2 -yane1" }, -1),
                CreateElement(10, "taimatu", -1), CreateElement(11, "mark", 12), CreateVillager(52) });
            ArrayPartData[7] = CreateHouse(7, 1, new GeoramaElement[] { CreateElement(3, "entotu", -1),
                CreateInteriorElement(4, "hiyoke", ArrayShadeInside, -1), CreateElement(5, "kanban", -1), CreateElement(12, "2f -e03h08_s", 5),
                CreateElement(6, "taimatu", -1), CreateVillager(45) });
            ArrayPartData[8] = CreateHouse(8, 1, new GeoramaElement[] { CreateInteriorElement(4, "hiyoke", ArrayShadeInside, 8),
                CreateElement(13, "kuruma", 6), CreateElement(6, "taimatu", 7), CreateVillager(48), CreateVillager(47), CreateVillager(46) });
            ArrayPartData[9] = CreateHouse(9, 1, new GeoramaElement[] { CreateInteriorElement(14, "rou1", new string[] { "rou1 -kabe1" }, -1),
                CreateInteriorElement(14, "rou2", new string[] { "rou2 -kabe2" }, 10), CreateElement(22, "kuruma", 11), CreateElement(5, "kanban", -1),
                CreateVillager(51), CreateVillager(50) });
            ArrayPartData[10] = new GeoramaPartData(1, 0, 10, 11, 0, new GeoramaElement[] { CreateElement(8, "mizu", -1),
                CreateElement(20, "hasira", -1), CreateElement(18, "hukidasi", -1) });
            ArrayPartData[11] = new GeoramaPartData(1, 0, 11, 10, 0, new GeoramaElement[] { CreateElement(15, "2f -2fkumi", -1),
                CreateRequiredElement(16, 0, "3f") });
            ArrayPartData[12] = new GeoramaPartData(10, 5, 12, 12, 0, null);
            ArrayPartData[13] = new GeoramaPartData(30, 5, 13, 13, 0, null);
            // EditCharaData[2]: p49a, p35a, p37a, p36a, p41a, p39a, p33a, p40a, p43a, p45a, p44a, p34a, p42a.
            GeoramaVillagerHome[] ArrayHome = new GeoramaVillagerHome[] { new GeoramaVillagerHome(3, 5, true), new GeoramaVillagerHome(0, 3, false),
                new GeoramaVillagerHome(2, 3, false), new GeoramaVillagerHome(1, 4, false), new GeoramaVillagerHome(4, 4, true),
                new GeoramaVillagerHome(7, 5, true), new GeoramaVillagerHome(8, 5, true), new GeoramaVillagerHome(8, 4, true),
                new GeoramaVillagerHome(8, 3, true), new GeoramaVillagerHome(5, 2, true), new GeoramaVillagerHome(9, 5, true),
                new GeoramaVillagerHome(9, 4, true), new GeoramaVillagerHome(6, 3, true) };
            return new GeoramaTown(QueensTown, ArrayPartData, QueensRequestCount, ArrayHome);
        }

        /// <summary>
        /// The town's river ends on a grid, in their order (each grid's chain runs from the first to the second).
        /// </summary>
        public List<GeoramaRiverEnd> GetRiverEnds(int AreaIndex)
        {
            List<GeoramaRiverEnd> ListEnd = new List<GeoramaRiverEnd>();
            foreach (GeoramaRiverEnd ActiveEnd in ListFixedRiverEnd)
            {
                if (ActiveEnd.AreaIndex == AreaIndex)
                {
                    ListEnd.Add(ActiveEnd);
                }
            }

            return ListEnd;
        }

        /// <summary>
        /// EditPartsData's Muska Racka block (editpartsdata.cpp): the eight houses, the three totem poles, the oasis, the trees (10, five a
        /// pickup) and the roads (25, five a pickup).
        /// </summary>
        public static GeoramaTown CreateMuskaRacka()
        {
            GeoramaPartData[] ArrayPartData = new GeoramaPartData[GeoramaMapInfo.PlotCount];
            ArrayPartData[0] = CreateHouse(0, 1, new GeoramaElement[] { CreateElement(0, "totemu", -1), CreateElement(1, "koyaA", -1),
                CreateElement(1, "koyaB", -1), CreateVillager(40) });
            ArrayPartData[1] = CreateHouse(1, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(0, "totemu", 1),
                CreateElement(1, "koya", -1), CreateElement(2, "wara", 1), CreateElement(3, "kaidan", -1), CreateVillager(41) });
            ArrayPartData[2] = CreateHouse(2, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(0, "totemu", 2),
                CreateElement(4, "yane", 2), CreateElement(5, "komono", -1), CreateElement(2, "wara", -1), CreateVillager(42) });
            ArrayPartData[3] = CreateHouse(3, 1, new GeoramaElement[] { CreateElement(0, "totemu", 3), CreateElement(1, "koya", 5),
                CreateElement(5, "komono", 4), CreateVillager(44), CreateVillager(45), CreateVillager(43) });
            ArrayPartData[4] = CreateHouse(4, 1, new GeoramaElement[] { CreateElement(0, "totemu", -1), CreateElement(1, "koya", 7),
                CreateElement(2, "wara", -1), CreateVillager(47) });
            ArrayPartData[5] = CreateHouse(5, 1, new GeoramaElement[] { CreateElement(0, "totemu", 6), CreateElement(3, "kaidan", -1),
                CreateElement(6, "yane2", -1), CreateElement(5, "komono", -1), CreateElement(4, "yane", 6), CreateVillager(46) });
            ArrayPartData[6] = CreateHouse(6, 1, new GeoramaElement[] { CreateElement(0, "totemu", -1), CreateElement(3, "kaidan", -1),
                CreateElement(7, "kanban", 8), CreateVillager(48) });
            ArrayPartData[7] = CreateHouse(7, 1, new GeoramaElement[] { CreateElement(0, "totemu", 9), CreateElement(8, "totte", 10),
                CreateElement(5, "komono", -1), CreateVillager(49), CreateVillager(50) });
            for (int T = 8; T <= 10; ++T)
            {
                ArrayPartData[T] = CreateHouse(T, 0, new GeoramaElement[] { CreateElement(TotemFirstPiece, "1", -1),
                    new GeoramaElement(TotemSecondPiece, 0, "2", GeoramaElement.NoVillager) });
            }

            ArrayPartData[11] = CreateHouse(11, 0, new GeoramaElement[] { CreateElement(TreePiece, "tree1", -1), CreateElement(TreePiece, "tree2", -1),
                CreateElement(TreePiece, "tree3", -1) });
            ArrayPartData[12] = new GeoramaPartData(10, 5, 13, 12, 0, null);
            ArrayPartData[13] = new GeoramaPartData(25, 5, 12, 13, 0, null);
            // EditCharaData[3]: Bonka, Jibubu, Zabo, Mikara, Nagita, Devia, Enga, Brooke, Gron, Toto and Gosuke.
            GeoramaVillagerHome[] ArrayHome = new GeoramaVillagerHome[] { new GeoramaVillagerHome(0, 3, true), new GeoramaVillagerHome(1, 4, false),
                new GeoramaVillagerHome(2, 4, false), new GeoramaVillagerHome(3, 5, true), new GeoramaVillagerHome(3, 3, true),
                new GeoramaVillagerHome(3, 4, true), new GeoramaVillagerHome(5, 5, true), new GeoramaVillagerHome(4, 3, true),
                new GeoramaVillagerHome(6, 3, false), new GeoramaVillagerHome(7, 3, true), new GeoramaVillagerHome(7, 4, true) };
            GeoramaTown Muska = new GeoramaTown(MuskaRackaTown, ArrayPartData, MuskaRackaRequestCount, ArrayHome);

            // EditElementData[3]: chips 12 and 13 show picture 9.
            Muska.ArrayChipPicture[MuskaSharedPictureChip] = MuskaSharedPicture;
            Muska.ArrayChipPicture[MuskaSharedPictureChip + 1] = MuskaSharedPicture;
            return Muska;
        }

        /// <summary>
        /// EditPartsData's Yellow Drops block (editpartsdata.cpp): the Moon Factory's robot, its head (0), arms (1, 2), shoulders (3 to 6),
        /// chest (7), waist (8), shoulder pots (9, 10), legs (11, 12) and the ladder (13). Each element of the second, third or fourth
        /// slot wants one set before it. EditCharaData[4]: villagers 0 and 1 in the shoulders' slot 3, 2 and 3 in the pots' slot 1; EditElementData
        /// shows each chip's own picture and message.
        /// </summary>
        public static GeoramaTown CreateMoonFactory()
        {
            GeoramaPartData[] ArrayPartData = new GeoramaPartData[GeoramaMapInfo.PlotCount];
            ArrayPartData[0] = CreateHouse(0, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(0, "kanmuri", -1),
                CreateElement(1, "me", -1) });
            for (int A = 1; A <= 2; ++A)
            {
                ArrayPartData[A] = CreateHouse(A, 0, new GeoramaElement[] { CreateElement(6, "zou", -1), CreateRequiredElement(5, 0, "mkiba"),
                    CreateElement(9, "te", -1), CreateElement(4, "naito", -1), CreateRequiredElement(7, 3, "nezire") });
            }

            for (int S = 3; S <= 4; ++S)
            {
                ArrayPartData[S] = CreateHouse(S, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(18, "btubo", -1),
                    CreateRequiredElement(2, 0, "wasi"), CreateRequiredElement(3, 1, "hane"), CreateVillager(40 + S - 3) });
            }

            ArrayPartData[5] = CreateHouse(5, 0, new GeoramaElement[] { CreateElement(17, "tubo", -1) });
            ArrayPartData[6] = CreateHouse(6, 0, new GeoramaElement[] { CreateElement(17, "tubo", -1) });
            ArrayPartData[7] = CreateHouse(7, 0, new GeoramaElement[] { CreateElement(16, "uroko", -1), CreateRequiredElement(19, 0, "yoroi"),
                CreateRequiredElement(15, 1, "oobu") });
            ArrayPartData[8] = CreateHouse(8, 0, new GeoramaElement[] { CreateElement(12, "sukaato", -1), CreateRequiredElement(8, 0, "hone"),
                CreateRequiredElement(11, 1, "btuno") });
            for (int T = 9; T <= 10; ++T)
            {
                ArrayPartData[T] = CreateHouse(T, GeoramaPartData.StoryBuildingKind, new GeoramaElement[] { CreateElement(17, "tubo", -1),
                    CreateVillager(42 + T - 9) });
            }

            for (int L = 11; L <= 12; ++L)
            {
                ArrayPartData[L] = CreateHouse(L, 0, new GeoramaElement[] { CreateElement(18, "btubo", -1), CreateRequiredElement(13, 0, "kame"),
                    CreateRequiredElement(14, 1, "toge"), CreateElement(10, "tume", -1) });
            }

            ArrayPartData[13] = CreateHouse(13, 0, new GeoramaElement[] { CreateElement(20, "hasigo1", -1), CreateElement(21, "nikai", -1),
                CreateRequiredElement(20, 1, "hasigo2") });
            // EditCharaData[4]: p64a, p62a, p63a and p61a.
            GeoramaVillagerHome[] ArrayHome = new GeoramaVillagerHome[] { new GeoramaVillagerHome(3, 3, false), new GeoramaVillagerHome(4, 3, false),
                new GeoramaVillagerHome(9, 1, false), new GeoramaVillagerHome(10, 1, false) };
            GeoramaTown MoonFactory = new GeoramaTown(YellowDropsTown, ArrayPartData, MoonFactoryRequestCount, ArrayHome);
            MoonFactory.EditCameraDistanceScale = MoonFactoryCameraDistanceScale;
            MoonFactory.EditCameraHeightScale = MoonFactoryCameraHeightScale;
            MoonFactory.EditStickScale = MoonFactoryStickScale;
            MoonFactory.PlaceSound = MoonFactoryPlaceSound;
            MoonFactory.ConnectorObjectName = MoonFactoryConnectorObjectName;
            return MoonFactory;
        }

        /// <summary>
        /// GetNowMapTransAtraMap: the town whose Atla board the town menu opens on map MapNumber (e01 is 0), Norune for those it does not list.
        /// </summary>
        public static int GetBoardTown(int MapNumber)
        {
            if (MapNumber >= 0 && MapNumber <= YellowDropsTown)
            {
                return MapNumber;
            }

            if (MapNumber >= FirstStoryMap && MapNumber < FirstStoryMap + ArrayStoryMapTown.Length)
            {
                return ArrayStoryMapTown[MapNumber - FirstStoryMap];
            }

            return NoruneTown;
        }

        /// <summary>
        /// EditPartsData's Dark Heaven Castle block: the twelve memories of the East King, found as Atla in the Gallery of Time. The castle has no
        /// ground, houses nor villagers.
        /// </summary>
        public static GeoramaTown CreateDarkHeavenCastle()
        {
            int[][] ArrayMemoryChip = new int[][] { new int[] { 2, 0, 6 }, new int[] { 3, 4, 5, 6, 1 }, new int[] { 2, 7, 1, 8 }, new int[] { 9, 10, 11, 0, 6 },
                new int[] { 11, 25, 9, 4, 1 }, new int[] { 12, 25, 13, 14 }, new int[] { 15, 16, 11, 4, 1 }, new int[] { 4, 17, 3, 1, 18, 19 },
                new int[] { 1, 20, 21 }, new int[] { 4, 22, 15 }, new int[] { 23, 24, 25 }, new int[] { 26, 27, 10, 28 } };
            GeoramaPartData[] ArrayPartData = new GeoramaPartData[GeoramaMapInfo.PlotCount];
            for (int P = 0; P < ArrayMemoryChip.Length; ++P)
            {
                GeoramaElement[] ArrayElement = new GeoramaElement[ArrayMemoryChip[P].Length];
                for (int E = 0; E < ArrayElement.Length; ++E)
                {
                    ArrayElement[E] = CreateElement(ArrayMemoryChip[P][E], string.Empty, GeoramaElement.NoVillager);
                }

                ArrayPartData[P] = CreateHouse(P, 0, ArrayElement);
            }

            GeoramaTown Castle = new GeoramaTown(DarkHeavenCastleTown, ArrayPartData, 0);
            Castle.HasMemories = true;
            for (int C = 0; C < ArrayCastleChipPicture.Length; ++C)
            {
                Castle.ArrayChipPicture[C] = ArrayCastleChipPicture[C];
                Castle.ArrayChipMessage[C] = ArrayCastleChipMessage[C];
            }

            return Castle;
        }

        /// <summary>
        /// The villager's house and element, or a home without a house.
        /// </summary>
        public GeoramaVillagerHome GetVillagerHome(int Villager)
        {
            if (Villager < 0 || Villager >= VillagerCount)
            {
                return new GeoramaVillagerHome(GeoramaVillagerHome.NoHouse, GeoramaVillagerHome.NoHouse, false);
            }

            return ArrayVillagerHome[Villager];
        }

        /// <summary>
        /// A part the town holds one of, whose picture and name are its plot's.
        /// </summary>
        private static GeoramaPartData CreateHouse(int Plot, int Kind, GeoramaElement[] ArrayElement)
        {
            return new GeoramaPartData(1, 0, Plot, Plot, Kind, ArrayElement);
        }

        private static GeoramaElement CreateElement(int Id, string ObjectNames, int VillagerNumber)
        {
            return new GeoramaElement(Id, GeoramaElement.NoElement, ObjectNames, VillagerNumber);
        }

        /// <summary>
        /// An element that wants the part's element in slot RequiredElement set first.
        /// </summary>
        private static GeoramaElement CreateRequiredElement(int Id, int RequiredElement, string ObjectNames)
        {
            return new GeoramaElement(Id, RequiredElement, ObjectNames, GeoramaElement.NoVillager);
        }

        /// <summary>
        /// An element whose objects also change inside the house's interiors (names[1] on).
        /// </summary>
        private static GeoramaElement CreateInteriorElement(int Id, string ObjectNames, string[] ArrayInteriorObjectNames, int VillagerNumber)
        {
            return new GeoramaElement(Id, GeoramaElement.NoElement, ObjectNames, VillagerNumber, ArrayInteriorObjectNames);
        }

        private static GeoramaElement CreateVillager(int Id)
        {
            return new GeoramaElement(Id, GeoramaElement.NoElement, string.Empty, GeoramaElement.NoVillager);
        }
    }
}
