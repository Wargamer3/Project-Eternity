using System;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A floor of a dungeon that is a finished room of the game instead of a made one, for a boss or a scene. Its own script runs its start program when the
    /// floor starts and program 1200 when the Ridepod is beaten.
    /// </summary>
    public class BossRoom
        : FinishedRoom
    {
        public const int DefeatProgram = 1200;

        /// <summary>
        /// DNG_EVENT_FLOOR_CLEAR: the program of the rooms whose fight ends with their last monster.
        /// </summary>
        public const int ClearProgram = 1500;
        public const int NoFlag = -1;
        private const int RoomCellCount = 16;
        private const int WideRoomCellCount = 40;

        /// <summary>
        /// The open rooms of the forest are seen whole: their pieces have no FAR_CLIP, or one past the end of the room.
        /// </summary>
        private const float OpenDrawDistance = 6000f;

        /// <summary>
        /// The top of the great flower, where the Rainbow Butterfly fights: the floor starts there again once its scene was seen, until the victory.
        /// </summary>
        private const string ButterflyFolder = "map/d/d02/b02";
        private const string ButterflyRoomName = "d02b02";
        private const int ButterflyIntroductionFlag = 257;
        private const int ButterflyVictoryFlag = 260;

        /// <summary>
        /// The deck of Gaspard's ship at the bottom of the canyon: from its cannon the first time, from the fight's place once it was won.
        /// </summary>
        private const string ShipFolder = "map/cmn/bs";
        private const string ShipWonRoomName = "d03b01";

        private const string ShipBattleRoomName = "d03b02";
        private const int ShipFloor = 23;
        private const int ShipVictoryFlag = 356;

        /// <summary>
        /// Shigura Village, at the end of the cave: a battle once its people are saved from their illness, and a map to walk in the rest of the time.
        /// </summary>
        private const string ShiguraVillageName = "d04b01";
        private const int ShiguraCureFlag = 438;
        private const int ShiguraVictoryFlag = 444;

        /// <summary>
        /// The rooms whose number among the game's maps the scripts ask for (map1.cfg).
        /// </summary>
        private static readonly int[] ArrayNumberedMap = { 62, 84, TownRoom.ShiguraMap, 147 };
        private static readonly string[] ArrayNumberedRoomName = { ShipBattleRoomName, "s19", ShiguraVillageName, "s15" };

        /// <summary>
        /// Barga's Valley, between Monica's lesson of Spheda and the shot that ends it: the player has no shot of his own, she takes it when asked.
        /// </summary>
        private const string SphedaRoomName = "s17";
        private const int SphedaLessonFlag = 314;
        private const int SphedaWonFlag = 317;

        /// <summary>
        /// The dungeon and the floor it stands for, the first of each being 1.
        /// </summary>
        public readonly int DungeonNumber;
        public readonly int FloorNumber;

        /// <summary>
        /// The program of its script the floor starts with.
        /// </summary>
        public readonly int StartProgram;

        /// <summary>
        /// Max fights alone in the first dungeon's rooms, before Monica travels with him.
        /// </summary>
        public readonly bool IsMaxAlone;

        /// <summary>
        /// The event flags the room's script keeps: its opening scene seen, the retreat that follows it and the boss beaten, NoFlag for the ones it
        /// does not have.
        /// </summary>
        public readonly int IntroductionFlag;
        public readonly int RetreatFlag;
        public readonly int VictoryFlag;

        /// <summary>
        /// The characters of a scene stay in the room after it, for its script to use them again and to take them away by itself.
        /// </summary>
        public readonly bool AreCharactersKept;

        public static readonly BossRoom[] ArrayRoom =
        {
            new BossRoom(1, 4, "map/s/s06", "s06", new string[] { "s06", "s06b", "s06c" }, true, "SR_112", 15, GridFloor.DrawDistance,
                500, true, 103, 104, 7),
            new BossRoom(1, 7, "map/d/d01/b01", "d01b01", new string[] { "d01b01" }, false, "SR_111", ActionMusic.NoMusic,
                GridFloor.DrawDistance, 500, true, 10, NoFlag, 111),
            new BossRoom(2, 12, "map/s/s13", "s13", new string[] { "s13" }, false, "SR_123", ActionMusic.NoMusic, OpenDrawDistance, 100, false, NoFlag, NoFlag,
                624),
            new BossRoom(2, 15, "map/d/d02/b01", "d02b01", new string[] { "d02b01" }, false, "SR_121", ActionMusic.NoMusic, OpenDrawDistance, 200, false, NoFlag,
                NoFlag, NoFlag),
            new BossRoom(2, 15, ButterflyFolder, ButterflyRoomName, new string[] { ButterflyRoomName }, false, "SR_121", ActionMusic.NoMusic, OpenDrawDistance, 200,
                false, NoFlag, NoFlag, ButterflyVictoryFlag),
            new BossRoom(3, 8, "map/s/s17", "s17", "SR_130", 193),
            new BossRoom(3, 15, "map/s/s14", "s14", "SR_136", ActionMusic.NoMusic),
            new BossRoom(3, 18, "map/s/s18", "s18", "SR_135", ActionMusic.NoMusic),
            new BossRoom(3, ShipFloor, "map/s/s56", "s56", "SR_131", ActionMusic.NoMusic),
            new BossRoom(3, ShipFloor, "map/d/d03/b01", ShipWonRoomName, "SR_132", ShipFolder, "battleship01"),
            new BossRoom(3, ShipFloor, "map/d/d03/b02", ShipBattleRoomName, "SR_133", ShipFolder, "battleship02"),
            new BossRoom(GridDungeon.OceanCave, 10, "map/s/s19", "s19", "SR_142", 167),
            new BossRoom(GridDungeon.OceanCave, 15, "map/s/s15", "s15", "SR_144", ActionMusic.NoMusic),
            new BossRoom(GridDungeon.OceanCave, 21, "map/d/d04/b01", ShiguraVillageName, "SR_245", ShipFolder, "battleship01")
        };

        public BossRoom(int DungeonNumber, int FloorNumber, string Folder, string Name, string[] ArrayScriptName, bool HasEventFile, string AmbienceBank, int Music,
            float DrawDistance, int StartProgram, bool IsMaxAlone, int IntroductionFlag, int RetreatFlag, int VictoryFlag)
            : base(Folder, Name, ArrayScriptName, HasEventFile, AmbienceBank, Music, string.Empty, string.Empty, GridFloor.DefaultHour, RoomCellCount, DrawDistance)
        {
            this.DungeonNumber = DungeonNumber;
            this.FloorNumber = FloorNumber;
            this.StartProgram = StartProgram;
            this.IsMaxAlone = IsMaxAlone;
            this.IntroductionFlag = IntroductionFlag;
            this.RetreatFlag = RetreatFlag;
            this.VictoryFlag = VictoryFlag;
            AreCharactersKept = false;
        }

        /// <summary>
        /// A room whose own script knows how far its story is, from the program every map starts with.
        /// </summary>
        private BossRoom(int DungeonNumber, int FloorNumber, string Folder, string Name, string AmbienceBank, int Music)
            : this(DungeonNumber, FloorNumber, Folder, Name, AmbienceBank, Music, string.Empty, string.Empty)
        {
        }

        /// <summary>
        /// Such a room with the parts of another map.
        /// </summary>
        private BossRoom(int DungeonNumber, int FloorNumber, string Folder, string Name, string AmbienceBank, string AddedMapFolder, string AddedMapName)
            : this(DungeonNumber, FloorNumber, Folder, Name, AmbienceBank, ActionMusic.NoMusic, AddedMapFolder, AddedMapName)
        {
        }

        private BossRoom(int DungeonNumber, int FloorNumber, string Folder, string Name, string AmbienceBank, int Music, string AddedMapFolder, string AddedMapName)
            : base(Folder, Name, new string[] { Name }, false, AmbienceBank, Music, AddedMapFolder, AddedMapName, GridFloor.DefaultHour, WideRoomCellCount,
                OpenDrawDistance)
        {
            this.DungeonNumber = DungeonNumber;
            this.FloorNumber = FloorNumber;
            StartProgram = TownRoom.WalkInEvent;
            IsMaxAlone = false;
            IntroductionFlag = NoFlag;
            RetreatFlag = NoFlag;
            VictoryFlag = NoFlag;
            AreCharactersKept = true;
        }

        /// <summary>
        /// The boss room of a floor, or null on a made floor.
        /// </summary>
        public static BossRoom GetRoom(int DungeonNumber, int FloorNumber)
        {
            foreach (BossRoom ActiveRoom in ArrayRoom)
            {
                if (ActiveRoom.DungeonNumber == DungeonNumber && ActiveRoom.FloorNumber == FloorNumber)
                {
                    return ActiveRoom;
                }
            }

            return null;
        }

        /// <summary>
        /// The room a floor's script loads by its name (_LOAD_DUNGEON_MAP_FILE), or null for the map of a made floor.
        /// </summary>
        public static BossRoom GetRoom(string RoomName)
        {
            foreach (BossRoom ActiveRoom in ArrayRoom)
            {
                if (ActiveRoom.Name == RoomName)
                {
                    return ActiveRoom;
                }
            }

            return null;
        }

        /// <summary>
        /// The room a script goes to by its map's number, or null for a town's map.
        /// </summary>
        public static BossRoom GetMapRoom(int MapNumber)
        {
            int RoomIndex = Array.IndexOf(ArrayNumberedMap, MapNumber);
            if (RoomIndex < 0)
            {
                return null;
            }

            return GetRoom(ArrayNumberedRoomName[RoomIndex]);
        }

        /// <summary>
        /// The room's number among the game's maps, or the one of its dungeon's floors.
        /// </summary>
        public int GetMapNumber()
        {
            int RoomIndex = Array.IndexOf(ArrayNumberedRoomName, Name);
            if (RoomIndex < 0)
            {
                return TownRoom.GetFloorMapNumber(DungeonNumber);
            }

            return ArrayNumberedMap[RoomIndex];
        }

        /// <summary>
        /// Shigura Village without its battle is a map of the town: the cave's script leaves the floor for it (_GOTO_EDIT).
        /// </summary>
        public bool IsWalkedRoom(StoryEventPlayer StoryEvents)
        {
            return Name == ShiguraVillageName && (StoryEvents.GetFlag(ShiguraCureFlag) == 0 || StoryEvents.GetFlag(ShiguraVictoryFlag) != 0);
        }

        /// <summary>
        /// The room the floor of the last battle starts in: the first one, or the top of the flower while the butterfly was met and not beaten, or the
        /// ship's deck after its battle.
        /// </summary>
        public BossRoom GetStartRoom(StoryEventPlayer StoryEvents)
        {
            BossRoom ButterflyRoom = GetRoom(ButterflyRoomName);
            if (DungeonNumber == ButterflyRoom.DungeonNumber && FloorNumber == ButterflyRoom.FloorNumber && StoryEvents.GetFlag(ButterflyIntroductionFlag) != 0
                && StoryEvents.GetFlag(ButterflyVictoryFlag) == 0)
            {
                return ButterflyRoom;
            }

            BossRoom ShipWonRoom = GetRoom(ShipWonRoomName);
            if (DungeonNumber == ShipWonRoom.DungeonNumber && FloorNumber == ShipWonRoom.FloorNumber && StoryEvents.GetFlag(ShipVictoryFlag) != 0)
            {
                return ShipWonRoom;
            }

            return this;
        }

        public bool IsSphedaWaiting(StoryEventPlayer StoryEvents)
        {
            return Name == SphedaRoomName && StoryEvents.GetFlag(SphedaLessonFlag) != 0 && StoryEvents.GetFlag(SphedaWonFlag) == 0;
        }

        /// <summary>
        /// The script of a boss room _LOAD_SCRIPT names, or an empty path.
        /// </summary>
        public static string GetScriptPath(string ScriptName)
        {
            foreach (BossRoom ActiveRoom in ArrayRoom)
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
