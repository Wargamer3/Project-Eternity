using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the floors of one dungeon are built from: the map parts of each run of floors, the monsters each floor can hold and the keys that
    /// open their gates, then the fixed map of the boss's floor that follows them.
    /// </summary>
    public class DungeonFloorSetup
    {
        /// <summary>
        /// The game arranges 15 monsters on a floor (BtArrengeMonstor).
        /// </summary>
        public const int DefaultMonsterCount = 15;

        /// <summary>
        /// GAME_TASK_URA_SWAP: ArrangementPos lays out 8 monsters on a back floor (and 15 again on the floor it leaves for).
        /// </summary>
        public const int BackFloorMonsterCount = 8;

        /// <summary>
        /// The dungeons' numbers in the game (selectMapNo), which the entrance board and the floor titles go by.
        /// </summary>
        public const int DivineBeastCaveNumber = 0;
        public const int WiseOwlForestNumber = 1;
        public const int ShipwreckNumber = 2;
        public const int SunMoonTempleNumber = 3;

        /// <summary>
        /// The first dungeon's map as _MAP_JUMP takes it, counted from 1 (map 200 counted from 0).
        /// </summary>
        public const int FirstDungeonMapNumber = 201;

        /// <summary>
        /// GetRoomLinkInfo puts the key of a floor's room gate (program 250 of the dungeon's script) in its box: the Bone Key (216) plus the
        /// dungeon's number. LostGateKey takes the keys from 216 to 222 back as every floor starts.
        /// </summary>
        public const int FirstRoomKeyItem = 216;

        /// <summary>
        /// InitResLimmitZone: half the zones it draws keep the weapon, the other half make the party thirsty, out of 100.
        /// </summary>
        public const int RandomZoneThirstChance = 50;

        /// <summary>
        /// The Divine Beast Cave's zones: its floor start (program 100 of its event script) compares the floor, counted from 0, with 6 and 10.
        /// </summary>
        private const int DivineBeastCaveNoWeaponChangeFloor = 7;
        private const int DivineBeastCaveXiaoFloor = 11;

        /// <summary>
        /// The Divine Beast Cave's English title (MainDraw): its B at 0x122, one digit further left from floor 10 on, and the digits 0x14 left
        /// of where the number ends otherwise.
        /// </summary>
        private const int DivineBeastCaveTitleNameX = 0x122;
        private const int DivineBeastCaveTitleNameWidth = 0x2D;
        private const int DivineBeastCaveTitleDigitShift = -0x14;

        /// <summary>
        /// The Divine Beast Cave's floors: d01main_a, then d01main_b from floor 9 (cur_floor 8). Floors 4 and 8 are the fixed maps d01inter2 and
        /// d01inter in the game.
        /// </summary>
        private const int DivineBeastCaveSecondMapFloor = 9;
        private static readonly int[] ArrayDivineBeastCaveInterludeFloor = { 4, 8 };

        /// <summary>
        /// The Divine Beast Cave's floor 4 is the d01inter2 map, where three skeletons rise (event02), and its exit's door, which the gate
        /// key opens by sliding its two halves apart (F_36d44).
        /// </summary>
        private const int DivineBeastCaveSkeletonFloor = 4;

        /// <summary>
        /// The scenes program 100 of dun_script_d01 plays the first time a floor starts, by floor and game flag: the Fairy King's lessons on floors 1
        /// (program 199), 3 (F_277f4), 5 (F_2a024) and 7 (F_2c830), and Toan's meeting with the cat on floors 2 and 6 (F_39e98).
        /// </summary>
        private static readonly DungeonStartScene[] ArrayDivineBeastCaveStartScene =
        {
            new DungeonStartScene(1, 103, 199, DungeonStartScene.NoFunction, false),
            new DungeonStartScene(2, 100, DungeonStartScene.NoProgram, 0x39e98, true),
            new DungeonStartScene(3, 106, DungeonStartScene.NoProgram, 0x277f4, false),
            new DungeonStartScene(5, 104, DungeonStartScene.NoProgram, 0x2a024, false),
            new DungeonStartScene(6, 101, DungeonStartScene.NoProgram, 0x39e98, true),
            new DungeonStartScene(7, 105, DungeonStartScene.NoProgram, 0x2c830, false),
        };

        /// <summary>
        /// The walk in every floor of the Divine Beast Cave starts with (F_34d24, before the lessons): the player comes down the stairs hanging
        /// from the stair model's animation (dun/d01/stair_mos/in01.chr), then the door (in_door) closes behind and the player walks into the
        /// room. On floor 4 it also opens the gate again once the skeletons' fight is over (game flag 102). Dran's floor has it too.
        /// </summary>
        private const int DivineBeastCaveWalkInFunction = 0x34d24;
        private static readonly string[] ArrayDivineBeastCaveStairObjectName = { "in_2", "in_door" };

        /// <summary>
        /// Program 100 on Dran's floor: the door to the arena stands 56 down, closed, until the Horned Key (207) opened it (program 400, game
        /// flag 24); then the fight's place (program 500) is on while the story number 0 is below 100, which Dran's defeat sets.
        /// </summary>
        private const int DranKeyProgram = 400;
        private const int DranFightProgram = 500;
        private const int DranDoorFlag = 24;
        private const int DranDefeatStory = 100;
        private static readonly Vector3 DranClosedDoorOffset = new Vector3(0f, -56f, 0f);
        private static readonly string[] ArrayDranDoorObjectName = { "boss_door", "boss_door_a", "boss_door_v" };
        private const string DranLandingObjectName = "odoriba";

        /// <summary>
        /// BuildCharaSpecialParts sets the roll for Xiao's passage to 0 on the first dungeon's floors 1 to 8.
        /// </summary>
        private const int DivineBeastCaveFirstXiaoPassageFloor = 9;
        private static readonly string[] ArrayDivineBeastCaveExitObjectName = { "out_door_r", "out_door_l", "out_door_r_a", "out_door_l_a", "outdoor_on",
            "outdoor_off" };

        /// <summary>
        /// The Divine Beast Cave's floor 8 is the d01inter map, where Seda waits (event00_2, program 300) until Toan beats her (game flag 25),
        /// with two gaps only Xiao jumps (chr1_1_2 and chr1_2_2) and the gate key in a box (_SET_IBOX(-93, 0, -318, 195)).
        /// </summary>
        private const int DivineBeastCaveSedaFloor = 8;
        private const int DivineBeastCaveSedaProgram = 300;
        private const int DivineBeastCaveSedaFlag = 25;
        private const int DivineBeastCaveGateKeyItem = 195;

        /// <summary>
        /// Program 100 of floor 8 puts the Stray Cat (line 5 of the cave's Atla table, Atla 94) at (157, 0, 130) once Seda was met (game flag
        /// 25) and while the town lacks it; program 300 puts it there at the end of the meeting.
        /// </summary>
        private const int DivineBeastCaveStrayCatAtla = 5;
        private static readonly Vector3 DivineBeastCaveStrayCatPosition = new Vector3(157f, 0f, 130f);
        private static readonly Vector3 DivineBeastCaveSedaFloorKeyPosition = new Vector3(-93f, 0f, -318f);

        /// <summary>
        /// The Wise Owl Forest's zones: its floor start makes floor 4 a zone for Xiao and floor 12 one for Goro (cur_floor 3 and 11), after
        /// summoning them; before that, _SET_RES_LIMMIT_ZONE sets the zone InitResLimmitZone drew for the floor, three draws among floors 1 to 15.
        /// </summary>
        private const int WiseOwlForestXiaoFloor = 4;
        private const int WiseOwlForestGoroFloor = 12;
        private const int WiseOwlForestRandomZoneCount = 3;
        private const int WiseOwlForestRandomZoneFloors = 15;

        /// <summary>
        /// The Wise Owl Forest's floors: d02main_a, then d02main_b from floor 10 (cur_floor 9). Floor 9 is the fixed map d02inter in the game.
        /// </summary>
        private const int WiseOwlForestSecondMapFloor = 10;
        private static readonly int[] ArrayWiseOwlForestInterludeFloor = { 9 };

        /// <summary>
        /// Floor 9's map (program 100 sets d02inter when the floor index is 8). Its event script moves the door of Goro's switches (cdoor and its
        /// collision cdoor2_a, the lamps cdoor2_on and cdoor2_off) and the switch log (u03_top, u03_a); the floor start raises the exit door's
        /// collision (out_door_a) by 30, out of the way (program 100, after F_129a8 put it down).
        /// </summary>
        private const int WiseOwlForestSnakeFloor = 9;
        /// <summary>
        /// BuildCharaSpecialParts: a floor from 10 on, with three members and a roll over 10, takes Goro's door, whose stake programs 360 and
        /// 361 drive down and whose door they raise.
        /// </summary>
        private const int WiseOwlForestFirstGoroDoorFloor = 10;
        private static readonly string[] ArrayWiseOwlForestGoroDoorObjectName = { "cdoor", "cdoor2_a", "cdoor2_on", "cdoor2_off", "u03_top", "u03_a" };
        private static readonly string[] ArrayWiseOwlForestSnakeFloorObjectName = { "cdoor", "cdoor2_a", "cdoor2_on", "cdoor2_off", "u03_top", "u03_a", "out_door_a" };
        private const string WiseOwlForestExitDoorObjectName = "out_door_a";
        private static readonly Vector3 WiseOwlForestExitDoorRaise = new Vector3(0f, 30f, 0f);

        /// <summary>
        /// Program 100 on floor 9: the snake's nest (program 300) goes off once the Odd Tone Flute was played there (game flag 48), the Killer
        /// Snake's place (program 111) once it was beaten (game flag 111).
        /// </summary>
        private const int WiseOwlForestFluteFlag = 48;
        private const int WiseOwlForestNestProgram = 300;
        private const int WiseOwlForestSnakeFlag = 111;
        private const int WiseOwlForestSnakeProgram = 111;

        /// <summary>
        /// The Wise Owl Forest's English title (MainDraw): its name at 0xA0, 0xDA wide, and the digits 0x40 right of where the number ends,
        /// 0x20 below floor 10 (cur_floor under 9).
        /// </summary>
        private const int WiseOwlForestTitleNameX = 0xA0;
        private const int WiseOwlForestTitleNameWidth = 0xDA;
        private const int WiseOwlForestTitleDigitShift = 0x40;
        private const int WiseOwlForestTitleLowFloorDigitShift = 0x20;

        /// <summary>
        /// The Wise Owl Forest's arrival (program 100's F_129a8): the player stands at (2.8, 0.5, 100) from the stair part's in_2 frame, which is
        /// its origin, once the climb out of the stair is over.
        /// </summary>
        private static readonly Vector3 WiseOwlForestArrivalOffset = new Vector3(2.8f, 0.5f, 100f);

        /// <summary>
        /// The Divine Beast Cave's arrival: program 90 puts the player on the stair part's in_door frame, above its origin, then 40 units ahead
        /// of it (ext137), inside the room. The door itself stands behind a wall of the part's collision mesh.
        /// </summary>
        private static readonly Vector3 DivineBeastCaveArrivalOffset = new Vector3(0f, 0f, 40f);

        /// <summary>
        /// Where the forest's fight starts: after the cutscene of event 500, Toan stands at (0, 60, -300) (_ASQ_SET_POS).
        /// </summary>

        /// <summary>
        /// The monsters of each floor of the Divine Beast Cave, from the rows of BtEnemyLayout00 (monster numbers 52, 1, 3 and so on).
        /// Floor 8 lays out no monster. Floor 15, Dran's, is the boss floor.
        /// </summary>
        private static readonly string[][] ArrayDivineBeastCaveMonsterPath =
        {
            new string[] { "Cave Bat", "Skelton Soldier", "Dasher" },
            new string[] { "Cave Bat", "Skelton Soldier", "Dasher", "Yammich" },
            new string[] { "Cave Bat", "Skelton Soldier", "Dasher", "Statue", "StatueDog" },
            new string[] { "Skelton Soldier" },
            new string[] { "Cave Bat", "Dasher", "Statue", "StatueDog", "Yammich" },
            new string[] { "Cave Bat", "Skelton Soldier", "Statue", "Mimic" },
            new string[] { "Cave Bat", "Skelton Soldier", "Ghost", "Opar", "Master Jacket" },
            new string[] { },
            new string[] { "Cave Bat", "Ghost", "Statue", "StatueDog", "Mimic" },
            new string[] { "Cave Bat", "Dasher", "Ghost", "Master Jacket", "Rockanoff" },
            new string[] { "Cave Bat", "Dasher", "Opar", "Master Jacket", "Dragon" },
            new string[] { "Cave Bat", "Statue", "Master Jacket", "King Mimic", "Rockanoff" },
            new string[] { "Cave Bat", "Opar", "Master Jacket", "Rockanoff", "Dragon" },
            new string[] { "Cave Bat", "Ghost", "King Mimic", "Rockanoff", "Dragon" },
        };

        /// <summary>
        /// The monsters of each back floor of the Divine Beast Cave, from the rows of BtUraEnemyLayout00. The back floors of floors 4 and 8
        /// lay out no monster.
        /// </summary>
        private static readonly string[][] ArrayDivineBeastCaveBackFloorMonsterPath =
        {
            new string[] { "Skelton Soldier", "Ghost", "Yammich" },
            new string[] { "Skelton Soldier", "Ghost" },
            new string[] { "Skelton Soldier", "Ghost" },
            new string[] { },
            new string[] { "Mimic", "King Mimic" },
            new string[] { "Statue", "StatueDog" },
            new string[] { "Dasher", "Rockanoff" },
            new string[] { },
            new string[] { "Cave Bat" },
            new string[] { "Mimic", "King Mimic", "Rockanoff" },
            new string[] { "Ghost", "Mimic", "Master Jacket" },
            new string[] { "Cave Bat", "Dragon" },
            new string[] { "Mimic", "King Mimic" },
            new string[] { "Rockanoff" },
        };

        /// <summary>
        /// The tram at the way to the back floor (part 40), as program 200 takes hold of it: its doors, the cart and its wheels, the lamp lit
        /// and unlit. The cfg switches light_on off as the floor starts.
        /// </summary>
        private static readonly string[] ArrayDivineBeastCaveBackFloorEntranceObjectName = { "udoor_l", "udoor_r", "d01mob", "light_on", "light_off", "tire01", "tire02" };

        /// <summary>
        /// The monsters of each back floor of the Wise Owl Forest, from the rows of BtUraEnemyLayout01. The back floor of floor 9 lays out no
        /// monster.
        /// </summary>
        private static readonly string[][] ArrayWiseOwlForestBackFloorMonsterPath =
        {
            new string[] { "Cannibal Plant", "Hornet" },
            new string[] { "Earth Digger" },
            new string[] { "Fli Fli", "Witch Illza" },
            new string[] { "Mimic (71)", "King Mimic (70)" },
            new string[] { "Fli Fli", "Witch Illza", "Halloween" },
            new string[] { "Thursday", "Tuesday", "Monday", "Sunday" },
            new string[] { "Earth Digger", "KingPrickly" },
            new string[] { "Mimic (71)", "King Mimic (70)" },
            new string[] { },
            new string[] { "Werewolf" },
            new string[] { "Halloween" },
            new string[] { "Cannibal Plant", "Fli Fli" },
            new string[] { "Thursday", "Tuesday", "Monday", "Sunday", "Halloween" },
            new string[] { "Earth Digger" },
            new string[] { "Mimic (71)", "King Mimic (70)" },
            new string[] { "Saturday", "Friday", "Thursday", "Wednesday" },
        };

        /// <summary>
        /// The forest's raft at the way to the back floor, as program 200 takes hold of it: the raft (d02mob) and o11_ha.
        /// </summary>
        private static readonly string[] ArrayWiseOwlForestBackFloorEntranceObjectName = { "d02mob", "o11_ha" };

        /// <summary>
        /// The monsters of each floor of the Wise Owl Forest, from the rows of BtEnemyLayout01 (monster numbers 8, 16, 15 and so on; the
        /// forest's mimics are numbers 71 and 70). Floor 9 lays out no monster. Floor 17, Masterutan's, is the boss floor.
        /// </summary>
        private static readonly string[][] ArrayWiseOwlForestMonsterPath =
        {
            new string[] { "Cannibal Plant", "Saturday", "Friday", "Thursday", "Wednesday" },
            new string[] { "Cannibal Plant", "Tuesday", "Monday", "Fli Fli" },
            new string[] { "Cannibal Plant", "Thursday", "Sunday", "Hornet", "KingPrickly" },
            new string[] { "Thursday", "Sunday", "Fli Fli", "Hornet", "KingPrickly" },
            new string[] { "Cannibal Plant", "Friday", "Wednesday", "Mimic (71)", "HaleyHoley" },
            new string[] { "Saturday", "Thursday", "Fli Fli", "Hornet", "Witch Illza" },
            new string[] { "Wednesday", "Tuesday", "Monday", "Sunday", "Witch Illza" },
            new string[] { "Fli Fli", "Hornet", "Mimic (71)", "Witch Illza", "KingPrickly" },
            new string[] { },
            new string[] { "Cannibal Plant", "Hornet", "Mimic (71)", "Earth Digger", "HaleyHoley" },
            new string[] { "Fli Fli", "Witch Illza", "Earth Digger", "Halloween", "HaleyHoley" },
            new string[] { "Hornet", "Witch Illza", "Earth Digger", "King Mimic (70)" },
            new string[] { "Cannibal Plant", "Fli Fli", "Earth Digger" },
            new string[] { "Sunday", "Witch Illza", "Halloween", "Werewolf" },
            new string[] { "Thursday", "Hornet", "Halloween", "King Mimic (70)", "KingPrickly" },
            new string[] { "Witch Illza", "Earth Digger", "Halloween", "King Mimic (70)", "Werewolf" },
        };

        /// <summary>
        /// The Shipwreck's zones: its floor start makes floor 5 a zone for Xiao and floor 12 one for Ruby (cur_floor 4 and 11), after summoning
        /// them; InitResLimmitZone draws three more among floors 1 to 16.
        /// </summary>
        private const int ShipwreckXiaoFloor = 5;
        private const int ShipwreckRubyFloor = 12;
        private const int ShipwreckRandomZoneCount = 3;
        private const int ShipwreckRandomZoneFloors = 16;

        /// <summary>
        /// The Shipwreck's floors: d03main_a, d03main_b from floor 10 (cur_floor 9), d03main_c on floor 17 (cur_floor 16), the Ice Queen's
        /// d03boss on floor 18. Floor 9 is the fixed map d03inter.
        /// </summary>
        private const int ShipwreckSecondMapFloor = 10;
        private const int ShipwreckThirdMapFloor = 17;

        /// <summary>
        /// The stair up of floor 17 has no pulley: its door takes the Music Box Key (gatekey_3, program 400) and leads through the Ice Queen's
        /// scene, so no monster holds a Hook there (SetKey's floor index 16). Program 100 switches it off from story 300.
        /// </summary>
        private const int ShipwreckMusicBoxProgram = 400;
        private const int ShipwreckMusicBoxStory = 300;
        private const int ShipwreckPirateFloor = 9;
        private static readonly int[] ArrayShipwreckInterludeFloor = { 9 };

        /// <summary>
        /// The Shipwreck's English title (MainDraw): its name at 0xC8, 0x91 wide, and the digits 0x20 right of where the number ends from floor
        /// 10 on (cur_floor 9).
        /// </summary>
        private const int ShipwreckTitleNameX = 0xC8;
        private const int ShipwreckTitleNameWidth = 0x91;
        private const int ShipwreckTitleDigitShift = 0x20;

        /// <summary>
        /// BuildCharaSpecialParts in the Shipwreck: with three members and a roll under 40 a room door becomes Goro's; otherwise, with four
        /// members from floor 10 on (cur_floor 9), Ruby's.
        /// </summary>
        private const int ShipwreckGoroDoorMaximumRoll = 40;
        private const int ShipwreckFirstRubyDoorFloor = 10;

        /// <summary>
        /// Program 100's floor start, by the offset its CALLs name: F_126a0 puts the room gate's, Goro's and Ruby's doors back and lights the lamp
        /// of the element Ruby's door waits for, and F_1987c lifts the player on the stair-down crane (o01crane and its load o01nimotu) after
        /// putting the stair-up crane, its load and its hook (fook, hidden) back. The ride ends with the player at (0, 10, 100) from in_2.
        /// </summary>
        private const int ShipwreckDoorResetFunction = 0x126a0;
        private const int ShipwreckCraneRideFunction = 0x1987c;
        private static readonly string[] ArrayShipwreckStairObjectName = { "o01crane", "o01nimotu", "fook", "o02crane", "o02nimotu" };
        private static readonly Vector3 ShipwreckArrivalOffset = new Vector3(0f, 10f, 100f);

        /// <summary>
        /// Goro's door (programs 360 and 361: the stake u03_top and its collision u03_a driven down, the halves cdoor_r and cdoor_l and their
        /// collisions cdoor2_ar and cdoor2_al slid apart, its lamps cdoor2_on and cdoor2_off) and Ruby's (programs 365 and 366: the halves and
        /// cdoor3_ar and cdoor3_al, the lamps cdoor3_on and cdoor3_off, and an off and on lamp for each element).
        /// </summary>
        private static readonly string[] ArrayShipwreckCharacterPartObjectName = { "u03_top", "u03_a", "cdoor_r", "cdoor_l", "cdoor2_ar", "cdoor2_al",
            "cdoor2_on", "cdoor2_off", "cdoor3_ar", "cdoor3_al", "cdoor3_on", "cdoor3_off", "red_on", "red_off", "blue_on", "blue_off", "yellow_on",
            "yellow_off", "green_on", "green_off", "pink_on", "pink_off" };

        /// <summary>
        /// Floor 9's start (program 100 when the floor index is 8): the doors put back, the gate's Hook in a box (_SET_IBOX(-73, 0, -87, 201)),
        /// the crane ride, then the pirates' scene (program 198) until it was seen (game flag 121), which places Corcea, the Captain and the
        /// Pirate's Chariot (the floor's models 0 to 2); afterwards each still standing (flags 122 to 124, set by programs 197 to 195 as they
        /// fall) is placed again. Its Ruby door (programs 365 and 366) always waits for fire.
        /// </summary>
        private const int ShipwreckHookItem = 201;
        private static readonly Vector3 ShipwreckHookBoxPosition = new Vector3(-73f, 0f, -87f);
        private const int ShipwreckPirateSceneProgram = 198;
        private const int ShipwreckPirateSceneFlag = 121;
        private static readonly DungeonStartMonster[] ArrayShipwreckPirate =
        {
            new DungeonStartMonster(0, new Vector3(50f, 0f, -8f), 197, 122),
            new DungeonStartMonster(1, new Vector3(0f, 0f, -8f), 196, 123),
            new DungeonStartMonster(2, new Vector3(-50f, 0f, -8f), 195, 124),
        };

        /// <summary>
        /// The Ice Queen's floor: the scene of map 45 (gedit/s34, entry 303) loads her sound set 202 and music 152 and leaves the player at
        /// (0, 10, 150) facing back (-3.14); program 199 then hides the floor's title. Her defeat runs program 510.
        /// </summary>
        private static readonly Vector3 IceQueenStartPosition = new Vector3(0f, 10f, 150f);
        private const float IceQueenStartFacing = -3.14f;
        private const int IceQueenStartProgram = 199;

        /// <summary>
        /// Map 45 (gedit/s34, the church before the Ice Queen): program 400's Music Box Key runs its event 302 (the long scene), program 100
        /// its event 303 (the short one) on an arrival at floor 18 without flag 120, which both set; the boss floor's start clears it. Her
        /// defeat (program 510, story number 0 set to 300) jumps to its event 300, which leaves for map 46.
        /// </summary>
        private const int IceQueenSceneMap = 45;
        private const string IceQueenSceneFolder = "gedit/s34";
        private const int IceQueenArrivalEvent = 303;
        private const int IceQueenSceneFlag = 120;
        private const int IceQueenDefeatStory = 300;
        private static readonly string[] ArrayIceQueenSceneObjectName = { "door_l", "door_r" };

        /// <summary>
        /// Map 46 (gedit/s35, the Ice Queen's hall again, d03g01 to d03g03 with the boss floor's lights): its event 300 (Rando, Saia and the
        /// sphere, item 242) goes back to the church's event 301, which leaves for map 20 (gedit/s09), East Harbor, outside the dungeon.
        /// </summary>
        private const int IceQueenHallSceneMap = 46;
        private const string IceQueenHallSceneFolder = "gedit/s35";

        /// <summary>
        /// Map 20 (gedit/s09, Queens' East Harbor), where leaving the Shipwreck arrives (MapJump(0x13), program 128 with old map 203, on the
        /// dock): its event 304 sets the clock to 17.5 and pans the camera over the harbour at sunset, then the player walks on; its roads lead
        /// to Queens (programs 1 and 2) and Rando's shop (s1001), its Turtle (program 11) rides to the Shipwreck's entrance.
        /// </summary>
        private const int QueensHarborSceneMap = 20;
        private const string QueensHarborSceneFolder = "gedit/s09";

        /// <summary>
        /// Queens (map 3, gedit/e03), the Shipwreck's town, and the maps its story goes through: the Shipwreck's entrance (36, gedit/s25), the
        /// Turtle's ride (40, gedit/s29), the Moon Orb's vision (44, gedit/s33) and the King's house where Ruby comes out of the lamp (47,
        /// gedit/s36, its in/i03h09).
        /// </summary>
        private const int QueensTownMap = 3;
        private const string QueensTownFolder = "gedit/e03";
        private const int ShipwreckEntranceSceneMap = 36;
        private const int TurtleRideSceneMap = 40;
        private const int MoonOrbVisionSceneMap = 44;
        private const int KingHouseSceneMap = 47;

        /// <summary>
        /// The monsters of each floor of the Shipwreck, from the rows of BtEnemyLayout02 (monster numbers 24, 19 and so on; its mimics are
        /// numbers 73 and 72). Floor 18, the Ice Queen's, is the boss floor.
        /// </summary>
        private static readonly string[][] ArrayShipwreckMonsterPath =
        {
            new string[] { "Corcea", "Gunny" },
            new string[] { "Corcea", "Gunny", "Cursed Rose" },
            new string[] { "Corcea", "Gunny", "Cursed Rose" },
            new string[] { "Corcea", "Gunny", "Cursed Rose", "Mimic (73)" },
            new string[] { "Corcea", "Gunny", "Mimic (73)" },
            new string[] { "Corcea", "Cursed Rose", "Mimic (73)", "Gyon" },
            new string[] { "Gunny", "Cursed Rose", "Gyon", "Sam" },
            new string[] { "Mimic (73)", "Gyon", "Sam", "Captain" },
            new string[] { "Corcea", "Captain", "Pirate's Chariot" },
            new string[] { "Gunny", "Cursed Rose", "Captain", "Pirate's Chariot" },
            new string[] { "Corcea", "Gyon", "Pirate's Chariot", "King Mimic (72)" },
            new string[] { "Cursed Rose", "Mimic (73)", "Captain", "King Mimic (72)" },
            new string[] { "Mimic (73)", "Captain", "Pirate's Chariot", "Auntie Medu" },
            new string[] { "Sam", "King Mimic (72)", "Auntie Medu", "Mask of Prajna" },
            new string[] { "Gyon", "Captain", "Auntie Medu", "Mask of Prajna" },
            new string[] { "Cursed Rose", "Captain", "Pirate's Chariot", "Mask of Prajna" },
            new string[] { "Pirate's Chariot", "King Mimic (72)", "Auntie Medu", "Mask of Prajna" },
        };

        /// <summary>
        /// The monsters of each back floor of the Shipwreck, from the rows of BtUraEnemyLayout02. The back floor of floor 9 lays out no monster.
        /// </summary>
        private static readonly string[][] ArrayShipwreckBackFloorMonsterPath =
        {
            new string[] { "Gunny", "Gyon" },
            new string[] { "Corcea", "Captain" },
            new string[] { "Cursed Rose", "Captain" },
            new string[] { "Sam", "Mask of Prajna" },
            new string[] { "Pirate's Chariot", "Mask of Prajna" },
            new string[] { "Mimic (73)", "King Mimic (72)" },
            new string[] { "Cursed Rose", "Auntie Medu" },
            new string[] { "Gyon", "Auntie Medu" },
            new string[] { },
            new string[] { "Mimic (73)", "King Mimic (72)" },
            new string[] { "Sam", "Mask of Prajna" },
            new string[] { "Pirate's Chariot", "Mask of Prajna" },
            new string[] { "Corcea", "Cursed Rose" },
            new string[] { "Mask of Prajna" },
            new string[] { "Gyon", "Auntie Medu" },
            new string[] { "Mimic (73)", "King Mimic (72)" },
            new string[] { "Corcea", "Captain", "Pirate's Chariot" },
        };

        /// <summary>
        /// The Shipwreck's way to the back floor, as program 200 takes it: the anglerfish's part d03o11_1, whose frame is the scene's world coord.
        /// </summary>
        private static readonly string[] ArrayShipwreckBackFloorEntranceObjectName = { "d03o11_1" };

        /// <summary>
        /// The Sun and Moon Temple's zones: its floor start (program 100) makes floor 5 a zone for Goro and floor 13 one for Ungaga (cur_floor 4
        /// and 12), after summoning them (F_361c); InitResLimmitZone draws three more among floors 1 to 16.
        /// </summary>
        private const int SunMoonTempleGoroFloor = 5;
        private const int SunMoonTempleUngagaFloor = 13;
        private const int SunMoonTempleRandomZoneCount = 3;
        private const int SunMoonTempleRandomZoneFloors = 16;

        /// <summary>
        /// The Sun and Moon Temple's floors: d04main_a, d04main_b from floor 10 (cur_floor 9), the King's Curse's d04boss on floor 18. Floor 9 is
        /// the fixed map d04inter.
        /// </summary>
        private const int SunMoonTempleSecondMapFloor = 10;
        private const int SunMoonTempleTwinFloor = 9;
        private static readonly int[] ArraySunMoonTempleInterludeFloor = { 9 };

        /// <summary>
        /// The Sun and Moon Temple's English title (MainDraw): its name at 0xDC, 0x8E wide, 0x24 further left from floor 10 on, and the digits
        /// 0x10 right of where the number ends on every floor.
        /// </summary>
        private const int SunMoonTempleTitleNameX = 0xDC;
        private const int SunMoonTempleTitleNameWidth = 0x8E;
        private const int SunMoonTempleTitleDigitShift = 0x10;

        /// <summary>
        /// BuildCharaSpecialParts in the Sun and Moon Temple: with three members and a roll under 20 a room door becomes Goro's; with four and a
        /// roll under 40, Ruby's; with five, a roll of 40 or more and from floor 10 on (cur_floor 9), a corridor becomes Ungaga's part.
        /// </summary>
        private const int SunMoonTempleGoroDoorMaximumRoll = 20;
        private const int SunMoonTempleRubyDoorMaximumRoll = 40;
        private const int SunMoonTempleFirstUngagaFloor = 10;

        /// <summary>
        /// Program 100's floor start, by the offset its CALLs name: F_1d09c puts the room gate's, Goro's, Ruby's and Ungaga's parts back (Ruby's
        /// lamps by the element, Ungaga's stone u05_a down and his black mist shown), and F_26bfc lifts the player from below through the
        /// stair-down doors (in_door_r and in_door_l slid open and shut), leaving them at (0, 0, 100) from in_2. The gate's doors (out_door_r and
        /// out_door_l) slide open when the King's Slate is used (program 161, F_25760).
        /// </summary>
        private const int SunMoonTempleDoorResetFunction = 0x1d09c;
        private const int SunMoonTempleLiftFunction = 0x26bfc;
        private static readonly string[] ArraySunMoonTempleStairObjectName = { "in_door_r", "in_door_l", "out_door_r", "out_door_l" };
        private static readonly Vector3 SunMoonTempleArrivalOffset = new Vector3(0f, 0f, 100f);

        /// <summary>
        /// Goro's door (programs 360 and 361), Ruby's (programs 365 and 366) as in the Shipwreck, and Ungaga's part (program 370: the stone
        /// u05_a raised, its lamps cdoor4_on and cdoor4_off).
        /// </summary>
        private static readonly string[] ArraySunMoonTempleCharacterPartObjectName = { "u03_top", "u03_a", "cdoor_r", "cdoor_l", "cdoor2_ar", "cdoor2_al",
            "cdoor2_on", "cdoor2_off", "cdoor3_ar", "cdoor3_al", "cdoor3_on", "cdoor3_off", "red_on", "red_off", "blue_on", "blue_off", "yellow_on",
            "yellow_off", "green_on", "green_off", "pink_on", "pink_off", "u05_a", "cdoor4_on", "cdoor4_off" };

        /// <summary>
        /// Program 100's first visit of floors 4 and 7 (game flags 130 and 131, set as it jumps): the story scenes of map 43 (gedit/s32,
        /// Muska Racka), its events 301 and 302, which come back to the same floor (_SET_DUNGEON_FLOOR, _MAP_JUMP(204)).
        /// </summary>
        /// <summary>
        /// Norune (map 1, gedit/e01), the Divine Beast Cave's town, whose georama the player builds; its MAPJUMP "dungeon" (program 130) is
        /// the way into the cave, and leaving the cave comes back to it (program 128).
        /// </summary>
        private const int NoruneTownMap = 1;

        /// <summary>
        /// Matataki (map 2, gedit/e02), the Wise Owl Forest's town, which leaving the forest comes back to (program 128, old map 202), with the
        /// maps it leads to: Goro's house (12, gedit/s01), the Treant alive (14, gedit/s03) and dried up (34, gedit/s23).
        /// </summary>
        private const int MatatakiTownMap = 2;
        private const string MatatakiTownFolder = "gedit/e02";
        private const int GoroHouseSceneMap = 12;
        private const int TreantSceneMap = 14;
        private const int DriedTreantSceneMap = 34;

        /// <summary>
        /// Brownboo, the Moon People's village the way out behind Masterutan leads to (program 520), and the sky the Mayor's tale goes up to on its
        /// way to Dark Heaven Castle (s14).
        /// </summary>
        private const int BrownbooSceneMap = 15;
        private const string BrownbooSceneFolder = "gedit/s04";
        private const int MoonTaleSceneMap = 25;
        private const string MoonTaleSceneFolder = "gedit/s14";

        /// <summary>
        /// What follows the King's Curse: the moon ship's chamber and its duel (s24), the ship rising over the desert (s12), then, after
        /// Brownboo's event 307, its flight to Yellow Drops (s11).
        /// </summary>
        private const int MoonShipChamberSceneMap = 35;
        private const string MoonShipChamberSceneFolder = "gedit/s24";
        private const int MoonShipRiseSceneMap = 23;
        private const string MoonShipRiseSceneFolder = "gedit/s12";
        private const int MoonShipFlightSceneMap = 22;
        private const string MoonShipFlightSceneFolder = "gedit/s11";
        private const int WiseOwlForestMasterutanFlag = 34;
        private const int WiseOwlForestMasterutanProgram = 500;
        private const int WiseOwlForestWayOutProgram = 800;

        /// <summary>
        /// Program 400 on Masterutan's floor: the Moon Grass Seed grows into the Moon Grass (game flag 16, the figure me), then the potion brings
        /// it out (flag 17, the figure mika and its collision), and the program goes off.
        /// </summary>
        private const int WiseOwlForestGrassProgram = 400;
        private const int WiseOwlForestGrassFlag = 16;
        private const int WiseOwlForestGrownFlag = 17;

        /// <summary>
        /// The walk in every floor of the Wise Owl Forest starts with (F_129a8): the player walks out of the owl's passage on the motion of
        /// dun/d02/stair_mos (Toan's, Xiao's or Goro's own, or hanging from the camera path's model) and stands before it.
        /// </summary>
        private const int WiseOwlForestWalkInFunction = 0x129a8;
        private static readonly string[] ArrayWiseOwlForestStairObjectName = { "in_2", "in_door" };
        private const string NoruneTownFolder = "gedit/e01";

        private const int MuskaRackaSceneMap = 43;
        private const string MuskaRackaSceneFolder = "gedit/s32";

        /// <summary>
        /// Muska Racka's town (map 4, gedit/e04), whose georama the player builds, reached from the temple's square (s32, its program 1) and
        /// left for the square by the temple's path (program 2) or for the world map (program 1).
        /// </summary>
        private const int MuskaRackaTownMap = 4;
        private const string MuskaRackaTownFolder = "gedit/e04";
        private static readonly DungeonFloorScene[] ArraySunMoonTempleFloorScene =
        {
            new DungeonFloorScene(4, MuskaRackaSceneMap, 301, 130),
            new DungeonFloorScene(7, MuskaRackaSceneMap, 302, 131),
        };

        /// <summary>
        /// Floor 9's start (program 100 when the floor index is 8): the doors put back and the lift, the gate already open (out_door_r and
        /// out_door_l at 15 and -15, its key place, program 161, off and its exit, program 160, on), then the scene of Gol and Sil (program 198)
        /// until it was seen (game flag 132), which places Gol and Sil (the floor's models 0 and 1); afterwards each still standing (flags 133
        /// and 134, set by programs 197 and 196 as they fall) is placed again.
        /// </summary>
        private const int SunMoonTempleTwinSceneProgram = 198;
        private const int SunMoonTempleTwinSceneFlag = 132;
        private const int SunMoonTempleGateKeyProgram = 161;
        private const int SunMoonTempleExitProgram = 160;
        private const float SunMoonTempleOpenGateOffset = 15f;
        private static readonly DungeonStartMonster[] ArraySunMoonTempleTwin =
        {
            new DungeonStartMonster(0, new Vector3(58f, 4f, 73f), 197, 133),
            new DungeonStartMonster(1, new Vector3(-58f, 4f, 73f), 196, 134),
        };

        /// <summary>
        /// The King's Curse's floor: the lift brings the player in (F_26bfc) and the fight waits for the Moon Signet (program 400, game flag 26)
        /// and the Sun Signet (program 401, flag 27) set on their stands (key_moon__v and key_sun__v shown); both set, the intro (F_98bc) loads
        /// sound set 203 and music 153 and places the coffin and its spirit (_SET_MONSTOR_ID(0, 1) and (1, 0)), leaving the player at (0, 0, -100).
        /// A return with both set switches on program 403, which plays the intro again while the story number 0 is below 400. The coffin's fall
        /// runs program 510 (story number 0 set to 400, the exit doors open).
        /// </summary>
        private const int KingsCurseMoonFlag = 26;
        private const int KingsCurseSunFlag = 27;
        private const int KingsCurseReturnProgram = 403;
        private const int KingsCurseSpiritModel = 1;
        private static readonly string[] ArrayKingsCurseSignetObjectName = { "key_moon__v", "key_sun__v" };
        private static readonly string[] ArrayKingsCurseDoorObjectName = { "in_door_l", "in_door_r", "out_door_l", "out_door_r", "out_door_al", "out_door_ar",
            "out_door_l_a", "out_door_r_a", "boss_door_l", "boss_door_r", "boss_door_al", "boss_door_ar" };

        /// <summary>
        /// The monsters of each floor of the Sun and Moon Temple, from the rows of BtEnemyLayout03 (monster numbers 44, 50 and so on; its mimics
        /// are numbers 32 and 31). Floor 18, the King's Curse's, is the boss floor: the coffin (81) and its spirit (82).
        /// </summary>
        private static readonly string[][] ArraySunMoonTempleMonsterPath =
        {
            new string[] { "Mummy", "Phantom" },
            new string[] { "Mummy", "Phantom", "Bomber Head" },
            new string[] { "Mummy", "Phantom", "Bomber Head", "Mimic (32)" },
            new string[] { "Phantom", "Bomber Head", "Mimic (32)", "Golem" },
            new string[] { "Mummy", "Mimic (32)", "Golem" },
            new string[] { "Mummy", "Phantom", "Golem", "Mr. Blare" },
            new string[] { "Bomber Head", "Mimic (32)", "Golem", "Crabby Hermit" },
            new string[] { "Bomber Head", "Mr. Blare" },
            new string[] { "Gol", "Sil" },
            new string[] { "Phantom", "Bomber Head", "Golem", "Dune" },
            new string[] { "Mimic (32)", "Crabby Hermit", "Dune" },
            new string[] { "Mummy", "Golem", "Dune", "King Mimic (31)" },
            new string[] { "Phantom", "Bomber Head", "Mr. Blare", "Dune" },
            new string[] { "Mimic (32)", "Golem", "Crabby Hermit", "King Mimic (31)", "Blue Dragon" },
            new string[] { "Phantom", "Bomber Head", "Dune", "Steel Giant" },
            new string[] { "Mimic (32)", "King Mimic (31)" },
            new string[] { "Dune", "King Mimic (31)", "Blue Dragon", "Steel Giant" },
        };

        /// <summary>
        /// The monsters of each back floor of the Sun and Moon Temple, from the rows of BtUraEnemyLayout03. The back floor of floor 9 lays out no
        /// monster.
        /// </summary>
        private static readonly string[][] ArraySunMoonTempleBackFloorMonsterPath =
        {
            new string[] { "Golem" },
            new string[] { "Phantom", "Crabby Hermit", "Dune" },
            new string[] { "Mimic (32)", "King Mimic (31)" },
            new string[] { "Bomber Head", "Mr. Blare" },
            new string[] { "Golem", "Dune", "Steel Giant" },
            new string[] { "Crabby Hermit", "Dune" },
            new string[] { "Bomber Head", "Mr. Blare" },
            new string[] { "Mimic (32)", "King Mimic (31)" },
            new string[] { },
            new string[] { "Bomber Head", "Steel Giant" },
            new string[] { "Bomber Head" },
            new string[] { "Bomber Head", "Steel Giant" },
            new string[] { "Bomber Head", "Mr. Blare" },
            new string[] { "Mummy" },
            new string[] { "Phantom" },
            new string[] { "Mimic (32)", "King Mimic (31)" },
            new string[] { "Blue Dragon" },
        };

        /// <summary>
        /// The Sun and Moon Temple's way to the back floor, as program 200 and the coffin's ride (F_32294) take hold of it: the stone door udoor,
        /// stop, the quicksand's omote and gyaku, and the coffin raft d04mob.
        /// </summary>
        private static readonly string[] ArraySunMoonTempleBackFloorEntranceObjectName = { "udoor", "stop", "omote", "gyaku", "d04mob" };

        /// <summary>
        /// The Moon Sea (dungeon 5, selectMapNo 4): its zones (Ruby on floor 4, Osmond on 11, four random among floors 1 to 14), its second map
        /// from floor 9, Osmond's floor 8 (d05inter), the floor title's two pieces of floor04 (the number between them, -0x40 on every floor),
        /// the start functions (F_25e30's door reset, F_c320's cannon landing at in_2 + (0, -1, 0.1)), the exit cannon's lid, the character
        /// doors' rolls (Goro < 10, Ruby < 20, Ungaga < 30, Osmond above 40 from floor 9), and Osmond's scene (program 199 until flag 140).
        /// </summary>
        public const int MoonSeaNumber = 4;

        /// <summary>
        /// The Moon Factory (map 5, gedit/e05), the georama whose robot the player builds, where Minotaur Joe's defeat sends the player
        /// (_MAP_JUMP(5, 301)); its ways out lead to Yellow Drops.
        /// </summary>
        private const int MoonFactoryTownMap = 5;
        private const string MoonFactoryTownFolder = "gedit/e05";

        /// <summary>
        /// Yellow Drops (map 24, gedit/s13), where the party walks out of the Moon Sea (its exit's _MAP_JUMP(24), the leave choice) and where
        /// floor 8's scene sends it to Osmond's place (event 302, the interior s2201); its way 1 leads to the Moon Sea's entrance (map 38,
        /// gedit/s27), its doors 2 to 5 to the robot's inside (map 42, gedit/s31) until game flag 22, then to the Moon Factory.
        /// The robot's inside only plays scenes: its first sets flag 22 and goes back to Yellow Drops (event 301); once the Moon Factory's
        /// reward ran (its program 131, then Yellow Drops' 303 and Osmond's 302), Osmond empties the Moon Factory (_DELETE_ROBO_PARTS) and
        /// sends the party back in (event 300), whose robot takes off and flies on map 49.
        /// </summary>
        private const int YellowDropsSceneMap = 24;
        private const string YellowDropsSceneFolder = "gedit/s13";
        private const int RobotInsideSceneMap = 42;
        private const string RobotInsideSceneFolder = "gedit/s31";

        /// <summary>
        /// The Moon Sea's entrance (map 38, gedit/s27), walked to from Yellow Drops' way 1: its program 1 walks back to Yellow Drops, its
        /// program 2 (Confirm at the cannon) shoots the leader into the dungeon (_MAP_JUMP(205), Bright Sky's board).
        /// </summary>
        private const int MoonSeaEntranceSceneMap = 38;
        private const string MoonSeaEntranceSceneFolder = "gedit/s27";

        /// <summary>
        /// The robot's flight (map 49, gedit/s38, scenes only): its event 300 flies the Sun Giant over the sea, then goes on to Dark Heaven
        /// Castle's entrance hall (map 39, _MAP_JUMP(39, 302)), a scene map of the Gallery of Time, which the jump loads.
        /// </summary>
        private const int RobotFlightSceneMap = 49;
        private const string RobotFlightSceneFolder = "gedit/s38";
        private const int MoonSeaRubyFloor = 4;
        private const int MoonSeaOsmondFloor = 11;
        private const int MoonSeaRandomZoneCount = 4;
        private const int MoonSeaRandomZoneFloors = 14;
        private const int MoonSeaSecondMapFloor = 9;
        private const int MoonSeaOsmondSceneFloor = 8;
        private static readonly int[] ArrayMoonSeaInterludeFloor = { 8 };
        private const int MoonSeaTitleFirstPieceX = 0xC3;
        private const int MoonSeaTitleFirstPieceWidth = 0x4B;
        private const int MoonSeaTitleSecondPieceX = 0x13B;
        private const int MoonSeaTitleSecondPieceU = 0x60;
        private const int MoonSeaTitleSecondPieceWidth = 0xC0;
        private const int MoonSeaTitleDigitShift = -0x40;
        private const int MoonSeaGoroDoorMaximumRoll = 10;
        private const int MoonSeaRubyDoorMaximumRoll = 20;
        private const int MoonSeaUngagaDoorMaximumRoll = 30;
        private const int MoonSeaOsmondPartMinimumRoll = 41;
        private const int MoonSeaFirstOsmondFloor = 9;
        private const int MoonSeaDoorResetFunction = 0x25e30;
        private const int MoonSeaCannonLandingFunction = 0xc320;
        private static readonly string[] ArrayMoonSeaStairObjectName = { "futa" };
        private static readonly Vector3 MoonSeaArrivalOffset = new Vector3(0f, -1f, 0.1f);
        private const int MoonSeaOsmondSceneProgram = 199;
        private const int MoonSeaOsmondSceneFlag = 140;
        private static readonly string[] ArrayMoonSeaRoomGateObjectName = { "ndoor_r", "ndoor_ar", "ndoor_vr", "ndoor_l", "ndoor_al", "ndoor_vl" };
        private static readonly string[] ArrayMoonSeaCharacterPartObjectName = { "u03_top", "u03_a", "cdoor_r", "cdoor_l", "cdoor2_ar", "cdoor2_al",
            "cdoor2_vr", "cdoor2_vl", "cdoor3_ar", "cdoor3_al", "cdoor3_vr", "cdoor3_vl", "red_on", "red_off", "blue_on", "blue_off", "yellow_on",
            "yellow_off", "green_on", "green_off", "pink_on", "pink_off", "u05_a", "cdoor4_on", "cdoor4_off" };
        private static readonly string[] ArrayMoonSeaBackFloorEntranceObjectName = { "fumikiri" };

        /// <summary>
        /// Minotaur Joe's Coliseum (d05boss): his slot 0, the Wine Keg slot 1 (thrown in three times); the gates turn (boss_door, boss_door2),
        /// cyl10 and cyl11 hide once he is beaten (flag 56: the gatekeeper hides, programs 404 and 405 go off); once the fight started (29) or
        /// the Admission Ticket was given (30) the gate stands open, 404 takes no more items and 405 starts the fight.
        /// </summary>
        private const int JoeDefeatFlag = 56;
        private static readonly int[] ArrayJoeOpenFlag = { 29, 30 };
        private const int JoeGateProgram = 404;
        private const int JoeFightProgram = 405;
        private const int JoeGatekeeperNpc = 0;
        private const float JoeGateOpenTurn = 1.57f;
        private static readonly string[] ArrayJoeDefeatHiddenObjectName = { "cyl10", "cyl11" };
        private static readonly string[] ArrayJoeLeftGateObjectName = { "boss_door_l", "boss_door_al", "boss_door_vl" };
        private static readonly string[] ArrayJoeRightGateObjectName = { "boss_door_r", "boss_door_ar", "boss_door_vr" };
        private static readonly string[] ArrayJoeDoorObjectName = { "boss_door_l", "boss_door_r", "boss_door_al", "boss_door_ar", "boss_door_vl", "boss_door_vr",
            "boss_door2_l", "boss_door2_r", "boss_door2_al", "boss_door2_ar", "boss_door2_vl", "boss_door2_vr", "cyl10", "cyl11" };

        /// <summary>
        /// BtEnemyLayout04 and BtUraEnemyLayout04 by floor (floor 8 is Osmond's), the mimics 34 and 33.
        /// </summary>
        private static readonly string[][] ArrayMoonSeaMonsterPath =
        {
            new string[] { "Hell Pockle", "Moon Bug", "Witch Hellza" },
            new string[] { "Hell Pockle", "Moon Bug", "Witch Hellza", "Space Gyon" },
            new string[] { "Hell Pockle", "Moon Bug", "Space Gyon", "Mimic (34)" },
            new string[] { "Moon Bug", "Witch Hellza", "Space Gyon", "Mimic (34)" },
            new string[] { "Hell Pockle", "Moon Digger" },
            new string[] { "Witch Hellza", "Space Gyon", "Mimic (34)", "White Fang" },
            new string[] { "Moon Bug", "Moon Digger", "White Fang", "Vulcan" },
            new string[] { },
            new string[] { "Space Gyon", "Moon Digger", "Vulcan", "King Mimic (33)" },
            new string[] { "Moon Digger", "White Fang", "Vulcan", "Titan" },
            new string[] { "Moon Bug", "Titan" },
            new string[] { "Witch Hellza", "Vulcan", "Titan", "Crescent Baron" },
            new string[] { "Moon Digger", "Vulcan", "Crescent Baron", "Arthur" },
            new string[] { "King Mimic (33)", "Titan", "Crescent Baron", "Arthur" },
        };

        private static readonly string[][] ArrayMoonSeaBackFloorMonsterPath =
        {
            new string[] { "Moon Digger" },
            new string[] { "Titan", "Arthur" },
            new string[] { "Hell Pockle", "Crescent Baron" },
            new string[] { "Witch Hellza", "Titan" },
            new string[] { "Moon Bug" },
            new string[] { "Hell Pockle", "Mimic (34)", "King Mimic (33)" },
            new string[] { "Moon Bug", "Crescent Baron" },
            new string[] { },
            new string[] { "Hell Pockle", "Moon Digger" },
            new string[] { "Vulcan" },
            new string[] { "Arthur" },
            new string[] { "Space Gyon" },
            new string[] { "Hell Pockle", "Mimic (34)", "King Mimic (33)" },
            new string[] { "Witch Hellza", "White Fang", "Crescent Baron" },
        };

        /// <summary>
        /// The Gallery of Time (dungeon 6, selectMapNo 5): d06main_a on floors 1 to 6, _b 7 to 12, _c 13 to 18, _d 19 to 24, whose floors 19 to
        /// 23 are each one character's (Xiao, Goro, Ruby, Ungaga, Osmond, after _SET_MAIN_CHR2); the Dark Genie on 25. Its floors are named by
        /// year (kYearFloorTable, BtGetFloorLevel) in the title, on the entrance board and in the floor's message.
        /// </summary>
        public const int GalleryOfTimeNumber = 5;
        private static readonly int[] ArrayGalleryOfTimeZoneFloor = { 19, 20, 21, 22, 23 };
        private static readonly DungeonLimitZone.LimitZones[] ArrayGalleryOfTimeZone = { DungeonLimitZone.LimitZones.Xiao, DungeonLimitZone.LimitZones.Goro,
            DungeonLimitZone.LimitZones.Ruby, DungeonLimitZone.LimitZones.Ungaga, DungeonLimitZone.LimitZones.Osmond };
        private const int GalleryOfTimeRandomZoneCount = 4;
        private const int GalleryOfTimeRandomZoneFloors = 23;
        private const int GalleryOfTimeSecondMapFloor = 7;
        private const int GalleryOfTimeThirdMapFloor = 13;
        private const int GalleryOfTimeFourthMapFloor = 19;
        private const int GalleryOfTimeTitleNameX = 0x108;
        private const int GalleryOfTimeTitleNameWidth = 0xE1;
        private const int GalleryOfTimeTitleDigitShift = -0x80;
        private static readonly int[] ArrayGalleryOfTimeShownFloor = { 5, 18, 23, 38, 51, 66, 102, 109, 122, 140, 151, 162, 205, 208, 213, 225, 238,
            249, 300, 310, 322, 340, 356, 382, 400 };
        private const int GalleryOfTimeGoroDoorMaximumRoll = 10;
        private const int GalleryOfTimeRubyDoorMaximumRoll = 20;
        private const int GalleryOfTimeUngagaDoorMaximumRoll = 30;
        private const int GalleryOfTimeOsmondPartMinimumRoll = 41;

        /// <summary>
        /// Program 100's start of a random floor: F_194ec resets the doors, F_21bb0 fades in from white and walks the player from in_2 to
        /// (0, 0.2, 40), the clock's hands put back and hidden (chousin, tansin), the carpet at rest and its collision (jutan_a) off.
        /// </summary>
        private const int GalleryOfTimeDoorResetFunction = 0x194ec;
        private const int GalleryOfTimeArrivalFunction = 0x21bb0;
        private static readonly string[] ArrayGalleryOfTimeStairObjectName = { "chousin", "tansin" };
        private static readonly Vector3 GalleryOfTimeArrivalOffset = new Vector3(0f, 0.2f, 40f);

        private static readonly string[] ArrayGalleryOfTimeRoomGateObjectName = { "ndoor_r", "ndoor_ar", "ndoor_l", "ndoor_al", "ndoor_on", "ndoor_off" };

        /// <summary>
        /// The painting's carpet (part 40, map character 0, jutan.chr), which the Flapping Duster lifts (program 200) and flies to the back floor.
        /// </summary>
        private static readonly string[] ArrayGalleryOfTimeBackFloorEntranceObjectName = { "jutan_a", "o11_0" };

        /// <summary>
        /// BtEnemyLayout05 and BtUraEnemyLayout05 by floor, the mimics 75 and 74.
        /// </summary>
        private static readonly string[][] ArrayGalleryOfTimeMonsterPath =
        {
            new string[] { "Evilbat", "Curse Dancer", "Dark Flower" },
            new string[] { "Evilbat", "Curse Dancer", "Dark Flower", "Billy" },
            new string[] { "Evilbat", "Dark Flower", "Billy", "Living Armor" },
            new string[] { "Evilbat", "Curse Dancer", "Living Armor", "Mimic (75)" },
            new string[] { "Curse Dancer", "Dark Flower", "Living Armor", "Rash Dasher" },
            new string[] { "Evilbat", "Billy", "Mimic (75)", "Club" },
            new string[] { "Evilbat", "Mimic (75)", "Rash Dasher", "Heart" },
            new string[] { "Dark Flower", "Billy", "Living Armor", "Diamond" },
            new string[] { "Evilbat", "Dark Flower", "Rash Dasher", "Spade" },
            new string[] { "Living Armor", "Mimic (75)", "Rash Dasher", "Joker" },
            new string[] { "Club", "Heart", "Diamond", "Spade", "Joker" },
            new string[] { "Rash Dasher", "Heart", "Joker", "King Mimic (74)" },
            new string[] { "Rash Dasher", "Club", "Diamond", "Lich" },
            new string[] { "Dark Flower", "King Mimic (74)", "Lich", "Blizzard" },
            new string[] { "Living Armor", "Lich", "Blizzard", "Alexander" },
            new string[] { "King Mimic (74)", "Lich", "Alexander", "Black Dragon" },
            new string[] { "Evilbat", "Blizzard", "Alexander", "Black Dragon" },
            new string[] { "Living Armor", "Mimic (75)", "King Mimic (74)" },
            new string[] { "Evilbat", "Curse Dancer", "Billy", "Lich" },
            new string[] { "Dark Flower", "Living Armor", "Rash Dasher", "Black Dragon" },
            new string[] { "Evilbat", "Billy", "Heart", "Blizzard" },
            new string[] { "Joker", "King Mimic (74)", "Alexander", "Black Dragon" },
            new string[] { "Club", "Heart", "Diamond", "Spade", "Joker" },
            new string[] { "Lich", "Blizzard", "Alexander", "Black Dragon" },
        };

        private static readonly string[][] ArrayGalleryOfTimeBackFloorMonsterPath =
        {
            new string[] { "Heart", "Lich" },
            new string[] { "Living Armor", "Alexander" },
            new string[] { "Evilbat", "Black Dragon" },
            new string[] { "Evilbat", "Dark Flower" },
            new string[] { "Living Armor", "Mimic (75)", "King Mimic (74)", "Alexander" },
            new string[] { "Rash Dasher", "Blizzard", "Alexander", "Black Dragon" },
            new string[] { "Living Armor", "Alexander" },
            new string[] { "Evilbat", "Black Dragon" },
            new string[] { "Living Armor", "Alexander" },
            new string[] { "Evilbat", "Dark Flower" },
            new string[] { "Living Armor", "Mimic (75)", "King Mimic (74)", "Alexander" },
            new string[] { "Rash Dasher", "Blizzard", "Alexander", "Black Dragon" },
            new string[] { "Evilbat", "Black Dragon" },
            new string[] { "Curse Dancer", "Billy" },
            new string[] { "Living Armor", "Mimic (75)", "King Mimic (74)", "Alexander" },
            new string[] { "Evilbat" },
            new string[] { "Evilbat", "Dark Flower" },
            new string[] { "Mimic (75)", "Diamond", "King Mimic (74)" },
            new string[] { "Mimic (75)", "Club", "King Mimic (74)" },
            new string[] { "Mimic (75)", "Heart", "King Mimic (74)" },
            new string[] { "Mimic (75)", "Spade", "King Mimic (74)" },
            new string[] { "Mimic (75)", "Joker", "King Mimic (74)" },
            new string[] { "Club", "Heart", "Diamond", "Spade", "Joker" },
            new string[] { "Evilbat" },
        };

        /// <summary>
        /// The Dark Genie's chamber (d06boss), row 24 of BtEnemyLayout05: the Genie, its left and right hands, its light, wind, beams and
        /// shockwave, in the order program 199's _SET_MONSTOR_ID places them; the fight's sound set 205 and music 155.
        /// </summary>
        private static readonly string[] ArrayDarkGenieMonsterPath = { "c17b", "Right Hand", "c17_hikari", "c17_kaze", "c17_beem", "c17_beem_s",
            "c17_syougeki" };
        private const int DarkGenieProgram = 199;

        /// <summary>
        /// Program 100's stages on floor 25, by game int 10 (game flag 41 keeps the stage its defeat program 510 brings the player back to, on
        /// _SET_DUNGEON_FLOOR(24)): 1 the Genie (program 199), 2 its second form on d06boss2 (program 198: row 25 of BtEnemyLayout05, sound set
        /// 206, music 156), 3 the ending on d06boss (program 197, story number 600). The first arrival, while int 10 is 0, goes to King Seda's
        /// corridor (map 26, gedit/s15), whose scenes come back to floor 25.
        /// </summary>
        private const int DarkGenieStageIntFlag = 10;
        private const int DarkGenieStageKeptFlag = 41;
        private const int DarkGenieFirstVisitSceneMap = 26;
        private static readonly string[] ArrayDarkGenieSecondMonsterPath = { "Gacious", "last_mc", "last_gw1", "c23_beem", "c23_beem_s" };
        private const int DarkGenieSecondProgram = 198;
        private const int DarkGenieEndingProgram = 197;
        private const int DarkGenieEndingStory = 600;

        /// <summary>
        /// Dark Heaven Castle's entrance hall (map 39, gedit/s28), where the party walks out of the Gallery of Time (GAME_TASK_EXIT's 0x26):
        /// its event 302, from the Moon Sea's robot flight, is Seda and the Fairy King's scene, then the cloud passage (48, 300); its program 128
        /// plays Seda's story once (game flag 39) and sends the party into the dungeon (_SET_DUNGEON_FLOOR(-1), _MAP_JUMP(206)); its event
        /// points lead to the castle's approach (program 1) and into the Gallery (program 11); the Fairy King (PEOPLE2 c03p) talks and keeps
        /// shops (program 256).
        /// </summary>
        private const int CastleEntranceSceneMap = 39;
        private const string CastleEntranceSceneFolder = "gedit/s28";
        private static readonly string[] ArrayCastleEntranceObjectName = { "door1", "door2", "7", "tama__M" };

        /// <summary>
        /// Before Dark Heaven Castle (map 41, gedit/s30): event 301 shows the castle and the Genie, event 302 is Dran's landing, after which the
        /// party walks; its door (ground kind 1, program 1) opens on the entrance hall.
        /// </summary>
        private const int CastleApproachSceneMap = 41;
        private const string CastleApproachSceneFolder = "gedit/s30";
        private static readonly string[] ArrayCastleApproachObjectName = { "door1", "door2", "inazuma" };

        /// <summary>
        /// The way in: the Sun Giant through the clouds (map 48, gedit/s37, events 300 and 301) and its battle with the Genie in the sky (map 51,
        /// gedit/s40, event 300), which ends in Dran's landing (41, 302).
        /// </summary>
        private const int CloudPassageSceneMap = 48;
        private const string CloudPassageSceneFolder = "gedit/s37";
        private const int CastleSkySceneMap = 51;
        private const string CastleSkySceneFolder = "gedit/s40";
        private static readonly string[] ArrayCastleSkyObjectName = { "siro", "inazuma" };

        /// <summary>
        /// 400 years ago: the corridor before Seda's room (map 26, gedit/s15, program 128), where floor 25's first arrival goes, and Seda's room
        /// (map 27, gedit/s16), whose event 300 comes back to floor 25 (_SET_DUNGEON_FLOOR(24)) and whose event 301 is the new history.
        /// </summary>
        private const int SedaCorridorSceneMap = 26;
        private const string SedaCorridorSceneFolder = "gedit/s15";
        private static readonly string[] ArraySedaCorridorObjectName = { "door1", "door2" };
        private const int SedaRoomSceneMap = 27;
        private const string SedaRoomSceneFolder = "gedit/s16";

        /// <summary>
        /// The end: the final event in Seda's room (map 50, gedit/s39, event 300, after the Genie's last stage), Seda's room again (27, 301) and
        /// the ending over Norune (map 52, gedit/s41, program 128), which asks for the ending save (_MAP_JUMP(1001)).
        /// </summary>
        private const int FinalEventSceneMap = 50;
        private const string FinalEventSceneFolder = "gedit/s39";
        private static readonly string[] ArrayFinalEventObjectName = { "yuka_1", "yuka_2" };
        private const int EndingSceneMap = 52;
        private const string EndingSceneFolder = "gedit/s41";

        /// <summary>
        /// The Demon Shaft (dungeon 7, selectMapNo 6), the bonus pit open once the game is cleared: d07main_a on floors 1 to 20, _b 21 to 40, _c 41
        /// to 60, _d 61 to 80, _e 81 to 98 and _f on 99, each run loading its own sound set (program 100's _LOAD_SOUND_SET, 106 to 110), and the
        /// Black Knight (d07boss) on 100. It has no Atla, no character parts and no zones.
        /// </summary>
        public const int DemonShaftNumber = 6;
        private const int DemonShaftSecondMapFloor = 21;
        private const int DemonShaftThirdMapFloor = 41;
        private const int DemonShaftFourthMapFloor = 61;
        private const int DemonShaftFifthMapFloor = 81;
        private const int DemonShaftLastMapFloor = 99;
        private static readonly int[] ArrayDemonShaftSoundSet = { 106, 107, 108, 109, 110, 110 };
        private const int DemonShaftMusicSet = 106;
        private const int DemonShaftTitleNameX = 0xDC;
        private const int DemonShaftTitleNameWidth = 0x8E;
        private const int DemonShaftTitleDigitShift = 0x10;

        /// <summary>
        /// Program 100's start of a random floor: F_96cc puts the room gate's door down and its lamp on, F_11c34 fades in and lifts the player out
        /// of the in-stair on fly01 (from -40 to in_2), the exit's lift fly02 put back, the gate's crest and the back floor statue's eye hidden.
        /// The gate takes the Black Knight Crest (206) set in the pedestal; the room gates the Silver Key (222), their door rising.
        /// </summary>
        private const int DemonShaftRoomGateResetFunction = 0x96cc;
        private const int DemonShaftLiftArrivalFunction = 0x11c34;
        private static readonly string[] ArrayDemonShaftStairObjectName = { "fly01", "fly02", "gatekey" };
        private static readonly string[] ArrayDemonShaftRoomGateObjectName = { "ndoor", "ndoor_a", "ndoor_on", "ndoor_off" };

        /// <summary>
        /// The statue of part 40 (d07o11_2): the Crystal Eyeball (231) fills its eye (program 200), then the wall (mov) turns to the back floor.
        /// </summary>
        private static readonly string[] ArrayDemonShaftBackFloorEntranceObjectName = { "eye", "mov", "o11" };

        /// <summary>
        /// The Black Knight (program 199's intro, sound set 207, music 157), the horse in slot 0 (c22a) and the rider in slot 1 (c21a, hung from
        /// the horse's frame), while story int 0 is below 700 (program 510 sets it and gives the Chronicle 2); afterwards the floor is empty and
        /// the player arrives at (0, 0, -265.66).
        /// </summary>
        private static readonly string[] ArrayBlackKnightMonsterPath = { "Black Knight (166)", "Black Knight" };
        private const int BlackKnightProgram = 199;
        private const int BlackKnightDefeatStory = 700;
        private static readonly Vector3 BlackKnightEmptyFloorPosition = new Vector3(0f, 0f, -265.66f);

        /// <summary>
        /// The Demon Shaft from outside (map 61, gedit/s50, the world map's place 15 once the game is cleared), where its exit window and
        /// GAME_TASK_EXIT (0x3C) go: program 128 places the party by the map it came from and loads BGM 36; its event point (program 1) leads into
        /// the entrance hall (map 62, gedit/s51), whose event points go back out (1) and ride the lift "fly" up into the shaft (2, _MAP_JUMP(207),
        /// the floor choice).
        /// </summary>
        private const int DemonShaftOutsideSceneMap = 61;
        private const string DemonShaftOutsideSceneFolder = "gedit/s50";
        private const int DemonShaftEntranceSceneMap = 62;
        private const string DemonShaftEntranceSceneFolder = "gedit/s51";
        private static readonly string[] ArrayDemonShaftEntranceObjectName = { "fly" };

        /// <summary>
        /// BtEnemyLayout06 and BtUraEnemyLayout06 by floor: five 20-floor blocks of the stronger copies, four monsters a row.
        /// </summary>
        private static readonly string[][] ArrayDemonShaftMonsterPath =
        {
            new string[] { "Mummy (119)", "Gemron", "Sil (115)", "Nikapous" },
            new string[] { "Mummy (119)", "Halloween (116)", "Master Jacket (117)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Diamond (120)", "White Fang (113)", "Arthur (114)" },
            new string[] { "Diamond (120)", "Gemron", "Sil (115)", "Nikapous" },
            new string[] { "Mummy (119)", "Gemron", "Master Jacket (117)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Master Jacket (117)", "White Fang (113)", "Nikapous" },
            new string[] { "Mummy (119)", "White Fang (113)", "Sil (115)", "Arthur (114)" },
            new string[] { "Halloween (116)", "Gemron", "Sil (115)", "Vulcan (118)" },
            new string[] { "Diamond (120)", "White Fang (113)", "Vulcan (118)", "Nikapous" },
            new string[] { "Halloween (116)", "Gemron", "Nikapous", "Arthur (114)" },
            new string[] { "Diamond (120)", "Master Jacket (117)", "Vulcan (118)", "Arthur (114)" },
            new string[] { "Halloween (116)", "Gemron", "White Fang (113)", "Nikapous" },
            new string[] { "Mummy (119)", "Master Jacket (117)", "Sil (115)", "Arthur (114)" },
            new string[] { "Mummy (119)", "Halloween (116)", "White Fang (113)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Diamond (120)", "Sil (115)", "Nikapous" },
            new string[] { "Diamond (120)", "Gemron", "Nikapous", "Arthur (114)" },
            new string[] { "Gemron", "Master Jacket (117)", "Sil (115)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Diamond (120)", "Master Jacket (117)", "White Fang (113)" },
            new string[] { "White Fang (113)", "Sil (115)", "Nikapous", "Arthur (114)" },
            new string[] { "Sil (115)", "Vulcan (118)", "Nikapous", "Arthur (114)" },
            new string[] { "Corcea (129)", "Club (128)", "Gemron (121)", "Rockanoff (124)" },
            new string[] { "Corcea (129)", "HornHead", "Mimic (130)", "Auntie Medu (123)" },
            new string[] { "HornHead", "Yammich (125)", "Gemron (121)", "King Mimic (131)" },
            new string[] { "Yammich (125)", "Club (128)", "Witch Hellza (126)", "Steel Giant (127)" },
            new string[] { "HornHead", "Club (128)", "Mimic (130)", "Rockanoff (124)" },
            new string[] { "Yammich (125)", "Mimic (130)", "Gemron (121)", "Auntie Medu (123)" },
            new string[] { "Corcea (129)", "Gemron (121)", "Witch Hellza (126)", "King Mimic (131)" },
            new string[] { "HornHead", "Witch Hellza (126)", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "Yammich (125)", "Gemron (121)", "Rockanoff (124)", "Auntie Medu (123)" },
            new string[] { "Club (128)", "Witch Hellza (126)", "Auntie Medu (123)", "King Mimic (131)" },
            new string[] { "Yammich (125)", "Mimic (130)", "King Mimic (131)", "Steel Giant (127)" },
            new string[] { "HornHead", "Gemron (121)", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "Corcea (129)", "Club (128)", "Witch Hellza (126)", "Auntie Medu (123)" },
            new string[] { "Corcea (129)", "HornHead", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "HornHead", "Yammich (125)", "Auntie Medu (123)", "Steel Giant (127)" },
            new string[] { "Yammich (125)", "Club (128)", "Auntie Medu (123)", "King Mimic (131)" },
            new string[] { "Club (128)", "Mimic (130)", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "Mimic (130)", "Gemron (121)", "Rockanoff (124)", "Auntie Medu (123)" },
            new string[] { "HornHead", "Gemron (121)", "Witch Hellza (126)", "Steel Giant (127)" },
            new string[] { "Rockanoff (124)", "Auntie Medu (123)", "King Mimic (131)", "Steel Giant (127)" },
            new string[] { "Captain (140)", "Spade (138)", "Gemron (132)", "Gol (135)" },
            new string[] { "Captain (140)", "Cave Bat (134)", "Mimic (141)", "Bishop Q" },
            new string[] { "Cave Bat (134)", "Gyon (137)", "Gemron (132)", "King Mimic (142)" },
            new string[] { "Gyon (137)", "Spade (138)", "Rash Dasher (139)", "Mask of Prajna (136)" },
            new string[] { "Cave Bat (134)", "Spade (138)", "Mimic (141)", "Gol (135)" },
            new string[] { "Gyon (137)", "Mimic (141)", "Gemron (132)", "Bishop Q" },
            new string[] { "Captain (140)", "Gemron (132)", "Rash Dasher (139)", "King Mimic (142)" },
            new string[] { "Cave Bat (134)", "Rash Dasher (139)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Gyon (137)", "Gemron (132)", "Gol (135)", "Bishop Q" },
            new string[] { "Spade (138)", "Rash Dasher (139)", "Bishop Q", "King Mimic (142)" },
            new string[] { "Gyon (137)", "Mimic (141)", "King Mimic (142)", "Mask of Prajna (136)" },
            new string[] { "Cave Bat (134)", "Gemron (132)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Captain (140)", "Spade (138)", "Rash Dasher (139)", "Bishop Q" },
            new string[] { "Captain (140)", "Cave Bat (134)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Cave Bat (134)", "Gyon (137)", "Bishop Q", "Mask of Prajna (136)" },
            new string[] { "Gyon (137)", "Spade (138)", "Bishop Q", "King Mimic (142)" },
            new string[] { "Spade (138)", "Mimic (141)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Mimic (141)", "Gemron (132)", "Gol (135)", "Bishop Q" },
            new string[] { "Cave Bat (134)", "Gemron (132)", "Rash Dasher (139)", "Mask of Prajna (136)" },
            new string[] { "Gol (135)", "Bishop Q", "King Mimic (142)", "Mask of Prajna (136)" },
            new string[] { "Bomber Head (147)", "Silver Gear", "Gemron (143)", "Pirate's Chariot (150)" },
            new string[] { "Bomber Head (147)", "Crabby Hermit (148)", "Mimic (152)", "Space Gyon (151)" },
            new string[] { "Crabby Hermit (148)", "Cursed Rose (149)", "Gemron (143)", "King Mimic (153)" },
            new string[] { "Cursed Rose (149)", "Silver Gear", "Heart (146)", "Alexander (145)" },
            new string[] { "Crabby Hermit (148)", "Silver Gear", "Mimic (152)", "Pirate's Chariot (150)" },
            new string[] { "Cursed Rose (149)", "Mimic (152)", "Gemron (143)", "Space Gyon (151)" },
            new string[] { "Bomber Head (147)", "Gemron (143)", "Heart (146)", "King Mimic (153)" },
            new string[] { "Crabby Hermit (148)", "Heart (146)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Cursed Rose (149)", "Gemron (143)", "Pirate's Chariot (150)", "Space Gyon (151)" },
            new string[] { "Silver Gear", "Heart (146)", "Space Gyon (151)", "King Mimic (153)" },
            new string[] { "Cursed Rose (149)", "Mimic (152)", "King Mimic (153)", "Alexander (145)" },
            new string[] { "Crabby Hermit (148)", "Gemron (143)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Bomber Head (147)", "Silver Gear", "Heart (146)", "Space Gyon (151)" },
            new string[] { "Bomber Head (147)", "Crabby Hermit (148)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Crabby Hermit (148)", "Cursed Rose (149)", "Space Gyon (151)", "Alexander (145)" },
            new string[] { "Cursed Rose (149)", "Silver Gear", "Space Gyon (151)", "King Mimic (153)" },
            new string[] { "Silver Gear", "Mimic (152)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Mimic (152)", "Gemron (143)", "Pirate's Chariot (150)", "Space Gyon (151)" },
            new string[] { "Crabby Hermit (148)", "Gemron (143)", "Heart (146)", "Alexander (145)" },
            new string[] { "Pirate's Chariot (150)", "Space Gyon (151)", "King Mimic (153)", "Alexander (145)" },
            new string[] { "Living Armor (162)", "StatueDog (158)", "Gemron (154)", "Joker (159)" },
            new string[] { "Living Armor (162)", "Evilbat (156)", "Mimic (163)", "Gacious (155)" },
            new string[] { "Evilbat (156)", "Lich (160)", "Gemron (154)", "King Mimic (164)" },
            new string[] { "Lich (160)", "StatueDog (158)", "Titan (161)", "Crescent Baron (157)" },
            new string[] { "Evilbat (156)", "StatueDog (158)", "Mimic (163)", "Joker (159)" },
            new string[] { "Lich (160)", "Mimic (163)", "Gemron (154)", "Gacious (155)" },
            new string[] { "Living Armor (162)", "Gemron (154)", "Titan (161)", "King Mimic (164)" },
            new string[] { "Evilbat (156)", "Titan (161)", "Joker (159)", "Crescent Baron (157)" },
            new string[] { "Lich (160)", "Gemron (154)", "Joker (159)", "Gacious (155)" },
            new string[] { "StatueDog (158)", "Titan (161)", "Gacious (155)", "King Mimic (164)" },
            new string[] { "Lich (160)", "Mimic (163)", "King Mimic (164)", "Crescent Baron (157)" },
            new string[] { "Evilbat (156)", "Gemron (154)", "Joker (159)", "Crescent Baron (157)" },
            new string[] { "Living Armor (162)", "StatueDog (158)", "Titan (161)", "Gacious (155)" },
            new string[] { "Evilbat (156)", "Titan (161)", "Joker (159)", "Crescent Baron (157)" },
            new string[] { "Evilbat (156)", "Lich (160)", "Gacious (155)", "Crescent Baron (157)" },
            new string[] { "Lich (160)", "StatueDog (158)", "Gacious (155)", "King Mimic (164)" },
            new string[] { "StatueDog (158)", "Mimic (163)", "Joker (159)", "Crescent Baron (157)" },
            new string[] { "Mimic (163)", "Gemron (154)", "Joker (159)", "Gacious (155)" },
            new string[] { "Joker (159)", "Gacious (155)", "King Mimic (164)", "Crescent Baron (157)" },
        };

        private static readonly string[][] ArrayDemonShaftBackFloorMonsterPath =
        {
            new string[] { "Diamond (120)", "Gemron", "Nikapous", "Arthur (114)" },
            new string[] { "Gemron", "Master Jacket (117)", "Sil (115)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Diamond (120)", "Master Jacket (117)", "White Fang (113)" },
            new string[] { "White Fang (113)", "Sil (115)", "Nikapous", "Arthur (114)" },
            new string[] { "Sil (115)", "Vulcan (118)", "Nikapous", "Arthur (114)" },
            new string[] { "Mummy (119)", "Gemron", "Sil (115)", "Nikapous" },
            new string[] { "Mummy (119)", "Halloween (116)", "Master Jacket (117)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Diamond (120)", "White Fang (113)", "Arthur (114)" },
            new string[] { "Diamond (120)", "Gemron", "Sil (115)", "Nikapous" },
            new string[] { "Mummy (119)", "Gemron", "Master Jacket (117)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Master Jacket (117)", "White Fang (113)", "Nikapous" },
            new string[] { "Mummy (119)", "White Fang (113)", "Sil (115)", "Arthur (114)" },
            new string[] { "Halloween (116)", "Gemron", "Sil (115)", "Vulcan (118)" },
            new string[] { "Diamond (120)", "White Fang (113)", "Vulcan (118)", "Nikapous" },
            new string[] { "Halloween (116)", "Gemron", "Nikapous", "Arthur (114)" },
            new string[] { "Diamond (120)", "Master Jacket (117)", "Vulcan (118)", "Arthur (114)" },
            new string[] { "Halloween (116)", "Gemron", "White Fang (113)", "Nikapous" },
            new string[] { "Mummy (119)", "Master Jacket (117)", "Sil (115)", "Arthur (114)" },
            new string[] { "Mummy (119)", "Halloween (116)", "White Fang (113)", "Vulcan (118)" },
            new string[] { "Halloween (116)", "Diamond (120)", "Sil (115)", "Nikapous" },
            new string[] { "Club (128)", "Mimic (130)", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "Mimic (130)", "Gemron (121)", "Rockanoff (124)", "Auntie Medu (123)" },
            new string[] { "HornHead", "Gemron (121)", "Witch Hellza (126)", "Steel Giant (127)" },
            new string[] { "Rockanoff (124)", "Auntie Medu (123)", "King Mimic (131)", "Steel Giant (127)" },
            new string[] { "Corcea (129)", "Club (128)", "Gemron (121)", "Rockanoff (124)" },
            new string[] { "Corcea (129)", "HornHead", "Mimic (130)", "Auntie Medu (123)" },
            new string[] { "HornHead", "Yammich (125)", "Gemron (121)", "King Mimic (131)" },
            new string[] { "Yammich (125)", "Club (128)", "Witch Hellza (126)", "Steel Giant (127)" },
            new string[] { "HornHead", "Club (128)", "Mimic (130)", "Rockanoff (124)" },
            new string[] { "Yammich (125)", "Mimic (130)", "Gemron (121)", "Auntie Medu (123)" },
            new string[] { "Corcea (129)", "Gemron (121)", "Witch Hellza (126)", "King Mimic (131)" },
            new string[] { "HornHead", "Witch Hellza (126)", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "Yammich (125)", "Gemron (121)", "Rockanoff (124)", "Auntie Medu (123)" },
            new string[] { "Club (128)", "Witch Hellza (126)", "Auntie Medu (123)", "King Mimic (131)" },
            new string[] { "Yammich (125)", "Mimic (130)", "King Mimic (131)", "Steel Giant (127)" },
            new string[] { "HornHead", "Gemron (121)", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "Corcea (129)", "Club (128)", "Witch Hellza (126)", "Auntie Medu (123)" },
            new string[] { "Corcea (129)", "HornHead", "Rockanoff (124)", "Steel Giant (127)" },
            new string[] { "HornHead", "Yammich (125)", "Auntie Medu (123)", "Steel Giant (127)" },
            new string[] { "Yammich (125)", "Club (128)", "Auntie Medu (123)", "King Mimic (131)" },
            new string[] { "Gyon (137)", "Spade (138)", "Bishop Q", "King Mimic (142)" },
            new string[] { "Spade (138)", "Mimic (141)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Mimic (141)", "Gemron (132)", "Gol (135)", "Bishop Q" },
            new string[] { "Cave Bat (134)", "Gemron (132)", "Rash Dasher (139)", "Mask of Prajna (136)" },
            new string[] { "Gol (135)", "Bishop Q", "King Mimic (142)", "Mask of Prajna (136)" },
            new string[] { "Captain (140)", "Spade (138)", "Gemron (132)", "Gol (135)" },
            new string[] { "Captain (140)", "Cave Bat (134)", "Mimic (141)", "Bishop Q" },
            new string[] { "Cave Bat (134)", "Gyon (137)", "Gemron (132)", "King Mimic (142)" },
            new string[] { "Gyon (137)", "Spade (138)", "Rash Dasher (139)", "Mask of Prajna (136)" },
            new string[] { "Cave Bat (134)", "Spade (138)", "Mimic (141)", "Gol (135)" },
            new string[] { "Gyon (137)", "Mimic (141)", "Gemron (132)", "Bishop Q" },
            new string[] { "Captain (140)", "Gemron (132)", "Rash Dasher (139)", "King Mimic (142)" },
            new string[] { "Cave Bat (134)", "Rash Dasher (139)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Gyon (137)", "Gemron (132)", "Gol (135)", "Bishop Q" },
            new string[] { "Spade (138)", "Rash Dasher (139)", "Bishop Q", "King Mimic (142)" },
            new string[] { "Gyon (137)", "Mimic (141)", "King Mimic (142)", "Mask of Prajna (136)" },
            new string[] { "Cave Bat (134)", "Gemron (132)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Captain (140)", "Spade (138)", "Rash Dasher (139)", "Bishop Q" },
            new string[] { "Captain (140)", "Cave Bat (134)", "Gol (135)", "Mask of Prajna (136)" },
            new string[] { "Cave Bat (134)", "Gyon (137)", "Bishop Q", "Mask of Prajna (136)" },
            new string[] { "Cursed Rose (149)", "Silver Gear", "Space Gyon (151)", "King Mimic (153)" },
            new string[] { "Silver Gear", "Mimic (152)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Mimic (152)", "Gemron (143)", "Pirate's Chariot (150)", "Space Gyon (151)" },
            new string[] { "Crabby Hermit (148)", "Gemron (143)", "Heart (146)", "Alexander (145)" },
            new string[] { "Pirate's Chariot (150)", "Space Gyon (151)", "King Mimic (153)", "Alexander (145)" },
            new string[] { "Bomber Head (147)", "Silver Gear", "Gemron (143)", "Pirate's Chariot (150)" },
            new string[] { "Bomber Head (147)", "Crabby Hermit (148)", "Mimic (152)", "Space Gyon (151)" },
            new string[] { "Crabby Hermit (148)", "Cursed Rose (149)", "Gemron (143)", "King Mimic (153)" },
            new string[] { "Cursed Rose (149)", "Silver Gear", "Heart (146)", "Alexander (145)" },
            new string[] { "Crabby Hermit (148)", "Silver Gear", "Mimic (152)", "Pirate's Chariot (150)" },
            new string[] { "Cursed Rose (149)", "Mimic (152)", "Gemron (143)", "Space Gyon (151)" },
            new string[] { "Bomber Head (147)", "Gemron (143)", "Heart (146)", "King Mimic (153)" },
            new string[] { "Crabby Hermit (148)", "Heart (146)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Cursed Rose (149)", "Gemron (143)", "Pirate's Chariot (150)", "Space Gyon (151)" },
            new string[] { "Silver Gear", "Heart (146)", "Space Gyon (151)", "King Mimic (153)" },
            new string[] { "Cursed Rose (149)", "Mimic (152)", "King Mimic (153)", "Alexander (145)" },
            new string[] { "Crabby Hermit (148)", "Gemron (143)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Bomber Head (147)", "Silver Gear", "Heart (146)", "Space Gyon (151)" },
            new string[] { "Bomber Head (147)", "Crabby Hermit (148)", "Pirate's Chariot (150)", "Alexander (145)" },
            new string[] { "Crabby Hermit (148)", "Cursed Rose (149)", "Space Gyon (151)", "Alexander (145)" },
            new string[] { "Evilbat (156)", "Lich (160)", "Gacious (155)", "Crescent Baron (157)" },
            new string[] { "Lich (160)", "StatueDog (158)", "Gacious (155)", "King Mimic (164)" },
            new string[] { "StatueDog (158)", "Mimic (163)", "Joker (159)", "Crescent Baron (157)" },
            new string[] { "Mimic (163)", "Gemron (154)", "Joker (159)", "Gacious (155)" },
            new string[] { "Joker (159)", "Gacious (155)", "King Mimic (164)", "Crescent Baron (157)" },
            new string[] { "Living Armor (162)", "StatueDog (158)", "Gemron (154)", "Joker (159)" },
            new string[] { "Living Armor (162)", "Evilbat (156)", "Mimic (163)", "Gacious (155)" },
            new string[] { "Evilbat (156)", "Lich (160)", "Gemron (154)", "King Mimic (164)" },
            new string[] { "Lich (160)", "StatueDog (158)", "Titan (161)", "Crescent Baron (157)" },
            new string[] { "Evilbat (156)", "StatueDog (158)", "Mimic (163)", "Joker (159)" },
            new string[] { "Lich (160)", "Mimic (163)", "Gemron (154)", "Gacious (155)" },
            new string[] { "Living Armor (162)", "Gemron (154)", "Titan (161)", "King Mimic (164)" },
            new string[] { "Evilbat (156)", "Titan (161)", "Joker (159)", "Crescent Baron (157)" },
            new string[] { "Lich (160)", "Gemron (154)", "Joker (159)", "Gacious (155)" },
            new string[] { "StatueDog (158)", "Titan (161)", "Gacious (155)", "King Mimic (164)" },
            new string[] { "Lich (160)", "Mimic (163)", "King Mimic (164)", "Crescent Baron (157)" },
            new string[] { "Evilbat (156)", "Gemron (154)", "Joker (159)", "Crescent Baron (157)" },
            new string[] { "Living Armor (162)", "StatueDog (158)", "Titan (161)", "Gacious (155)" },
            new string[] { "Evilbat (156)", "Titan (161)", "Joker (159)", "Crescent Baron (157)" },
        };


        /// <summary>
        /// The dungeon's own file (.bsd): what its treasure boxes hold and where boxes and monsters stand. Its name is the dungeon's.
        /// </summary>
        public readonly string DungeonPath;

        /// <summary>
        /// The dungeon's number in the game (selectMapNo).
        /// </summary>
        public readonly int Number;
        public readonly int MonsterCount;

        /// <summary>
        /// The keys the floor's monsters hold, one each (CMonstorUnit::SetKey); the gate takes one of them, drawn as the floor is built
        /// (CDungeonMap's gate_key_no).
        /// </summary>
        public readonly List<string> ListGateKeyName;

        /// <summary>
        /// The game's item number of each gate key of ListGateKeyName, as the dungeon's script items number them.
        /// </summary>
        public readonly List<int> ListGateKeyItem;

        /// <summary>
        /// LostGateKey's keys, besides the room keys: every dungeon's gate keys, which the player loses on each floor and on the way out.
        /// </summary>
        public static readonly int[] ArrayGateKeyItem = { 195, 196, 198, 201, 202, 203, 204, 205, 206 };

        /// <summary>
        /// The objects of the room gate part that the dungeon's program 250 moves and switches (its doors, their collision, its lamps).
        /// </summary>
        public readonly List<string> ListRoomGateObjectName;

        /// <summary>
        /// BuildCharaSpecialParts: the first floor, counted from 1, where a roll can give Xiao's passage (the first dungeon's floor 9), the
        /// dungeon's tests for the other characters' parts, and the objects of those parts that their programs move and switch.
        /// </summary>
        public int FirstXiaoPassageFloor;
        public readonly List<DungeonCharacterPartRule> ListCharacterPartRule;

        /// <summary>
        /// buildDummyModel runs on this dungeon's random floors (the Moon Sea only: selectMapNo == DUNGEON_MOON_SEA).
        /// </summary>
        public bool HasDummyModels;

        /// <summary>
        /// Whether BuildCharaSpecialParts runs on the random floors (selectMapNo below the Demon Shaft's): the Demon Shaft draws no roll at all.
        /// </summary>
        public bool HasCharacterParts;
        public readonly List<string> ListCharacterPartObjectName;

        /// <summary>
        /// The functions of the dungeon's script that program 100 calls as each random floor starts, in order, by their offset from the start of
        /// the code (as its CALL names them), and the objects of the stair parts they move: the Shipwreck resets its doors (F_126a0) and lifts
        /// the player on the stair-down crane (F_1987c, o01crane and its load, the stair-up crane and its hook put back).
        /// </summary>
        public readonly List<int> ListFloorStartFunction;
        public readonly List<string> ListStairObjectName;

        /// <summary>
        /// The element Ruby's doors wait for (BtRubyDoorKey) is drawn as each map's cfg loads (TEIGIAnalyz), so it changes with the map; on
        /// this floor, counted from 1, it is always fire (the Shipwreck's floor 9). 0 for none.
        /// </summary>
        public int FireRubyElementFloor;

        /// <summary>
        /// The random floor whose monsters hold no gate key (SetKey), counted from 1, and the program its map's own door runs until the
        /// dungeon's story reaches KeylessFloorEndStory. 0 for none.
        /// </summary>
        public int KeylessFloor;
        public int KeylessFloorProgram;
        public int KeylessFloorEndStory;

        /// <summary>
        /// The dungeon's sound set (sound/set/sndNNN.snd): the game loads set 100 plus the dungeon's map number.
        /// </summary>
        public readonly int SoundSet;

        /// <summary>
        /// The music set the floors play (sound/bgm/bgmNNN.snd), 100 plus the dungeon's map number as the game loads it on entering.
        /// </summary>
        public readonly int MusicSet;

        /// <summary>
        /// The looping sounds a floor starts silent, whose volume the fires and water set afterwards (the game's dungeon init).
        /// </summary>
        public readonly int[] ArrayAmbientSound;

        /// <summary>
        /// Where the player arrives, from the centre of the stair part, before its turn.
        /// </summary>
        public readonly Vector3 ArrivalOffset;

        /// <summary>
        /// The map packs of the random floors, by the floor each starts on, in order.
        /// </summary>
        public readonly List<DungeonRandomMap> ListRandomMap;

        /// <summary>
        /// For each random floor, from the first, the monsters it can hold, in the order the game loads them.
        /// </summary>
        public readonly List<List<string>> ListFloorMonsterPath;

        /// <summary>
        /// For each random floor, from the first, the monsters its back floor can hold (BtUraEnemyLayoutList), and the objects of the way
        /// to the back floor that program 200 moves and switches.
        /// </summary>
        public readonly List<List<string>> ListBackFloorMonsterPath;
        public readonly List<string> ListBackFloorEntranceObjectName;

        /// <summary>
        /// The floors the game plays on a fixed map of their own between the random ones (_SET_DUNGEON_MAP with mode 0), where no zone is drawn.
        /// Those ListInterludeMap gives are built from their map; the others are built as random floors without monsters.
        /// </summary>
        public readonly List<int> ListInterludeFloor;
        public readonly List<DungeonInterludeFloor> ListInterludeMap;

        public readonly DungeonBossFloor BossFloor;

        /// <summary>
        /// The stage of the boss floor being played (DungeonBossFloor.ListNextStage), from FirstBossStage, which the floor's start chooses.
        /// </summary>
        public int BossStage;
        public const int FirstBossStage = 1;

        /// <summary>
        /// The town editor maps the dungeon's script jumps to for its scenes (_MAP_JUMP), such as the Shipwreck's map 45.
        /// </summary>
        public readonly List<DungeonSceneMap> ListSceneMap;

        /// <summary>
        /// Where leaving the dungeon goes (GAME_TASK_EXIT_FADE_WAIT's MapJump(map, -1): its program 128), counted from 1 as the scripts give it;
        /// NoLeaveMap, or a map not among ListSceneMap, keeps Bright Sky's entrance board.
        /// </summary>
        public int LeaveMapNumber;
        public const int NoLeaveMap = 0;
        public const int LeaveMapProgram = 128;

        /// <summary>
        /// The story scenes program 100 jumps to on the first visit of some random floors, such as the Sun and Moon Temple's floors 4 and 7.
        /// </summary>
        public readonly List<DungeonFloorScene> ListFloorScene;

        /// <summary>
        /// The scenes played on the random floors themselves, and the frame of the stair-down part whose place and turn are their world coord.
        /// </summary>
        public readonly List<DungeonStartScene> ListStartScene;
        public string StartSceneFrameName;

        /// <summary>
        /// Whether the floors' start function is the walk in from the stairs, which fades the floor in itself; the player then stands at
        /// ArrivalOffset with the camera behind (program 100's _RESET_CAMERA_ANGLE(3.14)).
        /// </summary>
        public bool HasStairWalkIn;

        /// <summary>
        /// The floor title's sheet (LoadStartLogo's floor0N, from dname0N.img), the pieces of the dungeon's name on it, and how far right of
        /// 0x15A the floor's number ends: TitleDigitShift from floor 10 on, TitleLowFloorDigitShift below.
        /// </summary>
        public string TitleSheetName;
        public readonly List<DungeonTitlePiece> ListTitlePiece;
        public int TitleDigitShift;
        public int TitleLowFloorDigitShift;

        /// <summary>
        /// The number the title, the entrance board and the floor's message show for each floor from the first (the Gallery of Time's years,
        /// BtGetFloorLevel), or null for the floor's own.
        /// </summary>
        public int[] ArrayShownFloorNumber;

        /// <summary>
        /// The floors, counted from 1, that the dungeon's event script makes limited zones as they load, whatever was drawn for them.
        /// </summary>
        public readonly Dictionary<int, DungeonLimitZone.LimitZones> DicLimitZoneByFloor;

        /// <summary>
        /// How many zones InitResLimmitZone draws for the dungeon, among its floors 1 to RandomZoneFloors; none for the first dungeon.
        /// </summary>
        public int RandomZoneCount;
        public int RandomZoneFloors;

        /// <summary>
        /// The zones drawn for this game (DrawRandomZones), by floor counted from 1.
        /// </summary>
        public readonly Dictionary<int, DungeonLimitZone.LimitZones> DicRandomZoneByFloor;

        /// <summary>
        /// The random floors; the boss floor comes after them.
        /// </summary>
        public int FloorCount
        {
            get
            {
                return ListFloorMonsterPath.Count;
            }
        }

        public int BossFloorNumber
        {
            get
            {
                return ListFloorMonsterPath.Count + 1;
            }
        }

        public DungeonFloorSetup(string DungeonPath, int Number, int MonsterCount, int SoundSet, int MusicSet, int[] ArrayAmbientSound, Vector3 ArrivalOffset,
            DungeonBossFloor BossFloor)
        {
            this.DungeonPath = DungeonPath;
            this.Number = Number;
            this.MonsterCount = MonsterCount;
            this.SoundSet = SoundSet;
            this.MusicSet = MusicSet;
            this.ArrayAmbientSound = ArrayAmbientSound;
            this.ArrivalOffset = ArrivalOffset;
            this.BossFloor = BossFloor;
            BossStage = FirstBossStage;
            ListGateKeyName = new List<string>();
            ListGateKeyItem = new List<int>();
            ListRoomGateObjectName = new List<string>();
            ListCharacterPartRule = new List<DungeonCharacterPartRule>();
            ListCharacterPartObjectName = new List<string>();
            ListFloorStartFunction = new List<int>();
            ListStairObjectName = new List<string>();
            FireRubyElementFloor = 0;
            KeylessFloor = 0;
            KeylessFloorProgram = 0;
            KeylessFloorEndStory = 0;
            FirstXiaoPassageFloor = 1;
            HasDummyModels = false;
            HasCharacterParts = true;
            ListRandomMap = new List<DungeonRandomMap>();
            ListFloorMonsterPath = new List<List<string>>();
            ListBackFloorMonsterPath = new List<List<string>>();
            ListBackFloorEntranceObjectName = new List<string>();
            ListInterludeFloor = new List<int>();
            ListInterludeMap = new List<DungeonInterludeFloor>();
            ListSceneMap = new List<DungeonSceneMap>();
            LeaveMapNumber = NoLeaveMap;
            ListFloorScene = new List<DungeonFloorScene>();
            ListStartScene = new List<DungeonStartScene>();
            StartSceneFrameName = string.Empty;
            HasStairWalkIn = false;
            DicLimitZoneByFloor = new Dictionary<int, DungeonLimitZone.LimitZones>();
            DicRandomZoneByFloor = new Dictionary<int, DungeonLimitZone.LimitZones>();
            TitleSheetName = string.Empty;
            ListTitlePiece = new List<DungeonTitlePiece>();
            TitleDigitShift = 0;
            TitleLowFloorDigitShift = 0;
            ArrayShownFloorNumber = null;
            RandomZoneCount = 0;
            RandomZoneFloors = 0;
        }

        /// <summary>
        /// The dungeon's own map as the scripts give it to _MAP_JUMP, counted from 1: map 200 plus its number, such as 203 for the Shipwreck.
        /// </summary>
        public int MapNumber
        {
            get
            {
                return FirstDungeonMapNumber + Number;
            }
        }

        /// <summary>
        /// The scene map a script's _MAP_JUMP names, or null when the dungeon has none of that number.
        /// </summary>
        public DungeonSceneMap GetSceneMap(int MapNumber)
        {
            foreach (DungeonSceneMap ActiveSceneMap in ListSceneMap)
            {
                if (ActiveSceneMap.MapNumber == MapNumber)
                {
                    return ActiveSceneMap;
                }
            }

            return null;
        }

        /// <summary>
        /// The game number of the key that opens the dungeon's room gates.
        /// </summary>
        public int RoomKeyItem
        {
            get
            {
                return FirstRoomKeyItem + Number;
            }
        }

        /// <summary>
        /// The map parts of a random floor, counting floors from 1: the last run that starts on or before it.
        /// </summary>
        public DungeonRandomMap GetRandomMap(int FloorNumber)
        {
            DungeonRandomMap FloorMap = ListRandomMap[0];
            foreach (DungeonRandomMap ActiveMap in ListRandomMap)
            {
                if (ActiveMap.FirstFloor <= FloorNumber)
                {
                    FloorMap = ActiveMap;
                }
            }

            return FloorMap;
        }

        /// <summary>
        /// The fixed map of an interlude floor, counting floors from 1, or null when the floor has none.
        /// </summary>
        public DungeonInterludeFloor GetInterludeMap(int FloorNumber)
        {
            foreach (DungeonInterludeFloor ActiveMap in ListInterludeMap)
            {
                if (ActiveMap.FloorNumber == FloorNumber)
                {
                    return ActiveMap;
                }
            }

            return null;
        }

        /// <summary>
        /// The monsters a floor can hold, counting floors from 1. The boss floor holds its boss.
        /// </summary>
        public List<string> GetMonsterPaths(int FloorNumber)
        {
            if (FloorNumber == BossFloorNumber)
            {
                return new List<string>(GetActiveBossFloor().ListMonsterPath);
            }

            return ListFloorMonsterPath[FloorNumber - 1];
        }

        /// <summary>
        /// The monsters a floor's back floor can hold, counting floors from 1; none past the list.
        /// </summary>
        public List<string> GetBackFloorMonsterPaths(int FloorNumber)
        {
            if (FloorNumber < 1 || FloorNumber > ListBackFloorMonsterPath.Count)
            {
                return new List<string>();
            }

            return ListBackFloorMonsterPath[FloorNumber - 1];
        }

        /// <summary>
        /// Every monster of the dungeon, its floors', its back floors' then its boss, each once.
        /// </summary>
        public List<string> GetAllMonsterPaths()
        {
            List<string> ListMonsterPath = new List<string>();
            List<List<string>> ListAllFloorPath = new List<List<string>>();
            ListAllFloorPath.AddRange(ListFloorMonsterPath);
            ListAllFloorPath.AddRange(ListBackFloorMonsterPath);
            foreach (List<string> ListFloorPath in ListAllFloorPath)
            {
                foreach (string MonsterPath in ListFloorPath)
                {
                    if (!ListMonsterPath.Contains(MonsterPath))
                    {
                        ListMonsterPath.Add(MonsterPath);
                    }
                }
            }

            List<DungeonBossFloor> ListStage = new List<DungeonBossFloor>();
            ListStage.Add(BossFloor);
            ListStage.AddRange(BossFloor.ListNextStage);
            foreach (DungeonBossFloor ActiveStage in ListStage)
            {
                foreach (string BossPath in ActiveStage.ListMonsterPath)
                {
                    if (!ListMonsterPath.Contains(BossPath))
                    {
                        ListMonsterPath.Add(BossPath);
                    }
                }
            }

            return ListMonsterPath;
        }

        /// <summary>
        /// Whether a shot that flinches as its step says makes the monster flinch on a floor: always on a boss floor where shots always do.
        /// </summary>
        public bool GetShotFlinches(int FloorNumber, bool Flinches)
        {
            if (FloorNumber == BossFloorNumber && GetActiveBossFloor().ShotsAlwaysFlinch)
            {
                return true;
            }

            return Flinches;
        }

        /// <summary>
        /// The sound set a floor plays its effects from: the boss floor's own, the dungeon's elsewhere.
        /// </summary>
        public int GetSoundSet(int FloorNumber)
        {
            if (FloorNumber == BossFloorNumber)
            {
                if (GetActiveBossFloor().IsFightSoundLoadedByScript)
                {
                    return SoundSet;
                }

                return GetActiveBossFloor().SoundSet;
            }

            if (ListRandomMap.Count > 0 && GetRandomMap(FloorNumber).SoundSet != DungeonRandomMap.NoSoundSet)
            {
                return GetRandomMap(FloorNumber).SoundSet;
            }

            return SoundSet;
        }

        /// <summary>
        /// The zone a floor is, counting floors from 1: the script's own zone for the floor, else the one drawn for it on a random floor.
        /// </summary>
        public DungeonLimitZone.LimitZones GetLimitZone(int FloorNumber)
        {
            DungeonLimitZone.LimitZones Zone;
            if (DicLimitZoneByFloor.TryGetValue(FloorNumber, out Zone))
            {
                return Zone;
            }

            if (FloorNumber < BossFloorNumber && !ListInterludeFloor.Contains(FloorNumber) && DicRandomZoneByFloor.TryGetValue(FloorNumber, out Zone))
            {
                return Zone;
            }

            return DungeonLimitZone.LimitZones.None;
        }

        /// <summary>
        /// How far right of 0x15A the floor title's number ends on a floor.
        /// </summary>
        /// <summary>
        /// The boss floor of the stage being played.
        /// </summary>
        public DungeonBossFloor GetActiveBossFloor()
        {
            return BossFloor.GetStage(BossStage);
        }

        /// <summary>
        /// The number shown for the floor, counted from 1: its year in the Gallery of Time, else the floor itself.
        /// </summary>
        public int GetShownFloorNumber(int FloorNumber)
        {
            if (ArrayShownFloorNumber == null || FloorNumber < 1 || FloorNumber > ArrayShownFloorNumber.Length)
            {
                return FloorNumber;
            }

            return ArrayShownFloorNumber[FloorNumber - 1];
        }

        public int GetTitleDigitShift(int FloorNumber)
        {
            if (FloorNumber < 10)
            {
                return TitleLowFloorDigitShift;
            }

            return TitleDigitShift;
        }

        private void AddGateKey(string KeyName, int ItemNumber)
        {
            ListGateKeyName.Add(KeyName);
            ListGateKeyItem.Add(ItemNumber);
        }

        /// <summary>
        /// The item of the key the gate of a floor takes (_GET_GATEKEY_NO), drawn among the dungeon's keys (one for most dungeons, three in the
        /// forest).
        /// </summary>
        public int DrawGateKeyItem(Random Generator)
        {
            if (ListGateKeyItem.Count == 1)
            {
                return ListGateKeyItem[0];
            }

            return ListGateKeyItem[Generator.Next(ListGateKeyItem.Count)];
        }

        /// <summary>
        /// The item number of a gate key of the dungeon, or 0 for a name that is none.
        /// </summary>
        public int GetGateKeyItem(string KeyName)
        {
            int KeyIndex = ListGateKeyName.IndexOf(KeyName);
            if (KeyIndex < 0)
            {
                return 0;
            }

            return ListGateKeyItem[KeyIndex];
        }

        /// <summary>
        /// InitResLimmitZone, once a game: each draw picks a floor among the first RandomZoneFloors and makes it a thirst zone or one without
        /// weapon change, even odds; a later draw on the same floor replaces the earlier.
        /// </summary>
        public void DrawRandomZones(Random Generator)
        {
            DicRandomZoneByFloor.Clear();
            for (int Z = 0; Z < RandomZoneCount; ++Z)
            {
                int FloorIndex = Generator.Next(RandomZoneFloors);
                DungeonLimitZone.LimitZones Zone = DungeonLimitZone.LimitZones.NoWeaponChange;
                if (Generator.Next(100) < RandomZoneThirstChance)
                {
                    Zone = DungeonLimitZone.LimitZones.Thirst;
                }

                DicRandomZoneByFloor[FloorIndex + 1] = Zone;
            }
        }

        /// <summary>
        /// The dungeons Bright Sky has, in the game's order.
        /// </summary>
        public static List<DungeonFloorSetup> CreateDungeons()
        {
            List<DungeonFloorSetup> ListDungeon = new List<DungeonFloorSetup>();
            ListDungeon.Add(CreateDivineBeastCave());
            ListDungeon.Add(CreateWiseOwlForest());
            ListDungeon.Add(CreateShipwreck());
            ListDungeon.Add(CreateSunMoonTemple());
            ListDungeon.Add(CreateMoonSea());
            ListDungeon.Add(CreateGalleryOfTime());
            ListDungeon.Add(CreateDemonShaft());
            return ListDungeon;
        }

        /// <summary>
        /// The Divine Beast Cave, built from the parts of d01main_a, then d01main_b.
        /// Its event script sets the d01boss map on floor 15; Dran stands there, and his defeat runs the script's program 510.
        /// The player arrives at event01, the marker past the boss door where the game starts the fight (event 500).
        /// In this dungeon a player who falls to -30 loses 40 HP and the script restarts at program 5, which puts them back at (0, 0, -309).
        /// It is map 0, so its sounds are set 100 and its music set 100; the script's fight start loads sound set 200 (_LOAD_SOUND_SET, set
        /// 100 with Dran's monster bank d01b_g and chapter table 21) and music set 150 for Dran.
        /// Its floors start the water's hiss and the fires' crackle, in that order.
        /// Its event script's floor start makes floor 7 a zone without weapon change (_SET_LIMMIT_ZONE(10)), and floor 11 a zone for Xiao
        /// alone (_SET_LIMMIT_ZONE(1)), after summoning her (_SET_MAIN_CHR2(1)). Being the first dungeon, it draws none of the random zones of
        /// the later ones (InitResLimmitZone).
        /// Its floors open on the title of floor00: a B, then the floor's number. Its gates take Dran's Crest.
        /// Floor 4 is the d01inter2 map: three skeletons rise as Toan comes in (program 102), and once they are beaten the fight goes on as an
        /// event battle (program 110), which leaves the gate key in a box.
        /// Floor 8 is the d01inter map: Seda waits there (program 300) and duels Toan in an event battle, until he wins; the gate key lies in a
        /// box, and Xiao alone jumps its two gaps (programs 301 and 302).
        /// </summary>
        public static DungeonFloorSetup CreateDivineBeastCave()
        {
            DungeonBossFloor DranFloor = new DungeonBossFloor("dun/mpd_pack/d01boss.mpd", "dun/d01boss.cfg", "in_2", "Dran", 510, 200, 150, true);
            DranFloor.IsPlacedByScript = true;
            DranFloor.IsFightSoundLoadedByScript = true;
            DranFloor.SetArrivalOffset(DivineBeastCaveArrivalOffset);
            DranFloor.ListStartFunction.Add(DivineBeastCaveWalkInFunction);
            DranFloor.ListTurnedObjectName.AddRange(ArrayDivineBeastCaveStairObjectName);
            DranFloor.ListTurnedObjectName.AddRange(ArrayDranDoorObjectName);
            DranFloor.ListTurnedObjectName.Add(DranLandingObjectName);
            DungeonBossFlagState DranDoorState = new DungeonBossFlagState(DranDoorFlag);
            foreach (string DoorName in ArrayDranDoorObjectName)
            {
                DranFloor.DicStartObjectOffset.Add(DoorName, DranClosedDoorOffset);
                DranDoorState.DicObjectOffset.Add(DoorName, Vector3.Zero);
            }

            DranDoorState.ListOnProgram.Add(DranFightProgram);
            DranDoorState.ListOffProgram.Add(DranKeyProgram);
            DranFloor.ListFlagState.Add(DranDoorState);
            DranFloor.DefeatStory = DranDefeatStory;
            DranFloor.ListDefeatFlagOffProgram.Add(DranKeyProgram);
            DranFloor.ListDefeatFlagOffProgram.Add(DranFightProgram);
            DranFloor.SetFallRule(-30f, 40, new Vector3(0f, 0f, -309f));
            // Program 510: game int flag 0 at 100, Dran's take-off, then Norune's program 300 (the World Map, the west gate open).
            DranFloor.IsDefeatProgramRun = true;
            DungeonFloorSetup Setup = new DungeonFloorSetup("Divine Beast Cave", DivineBeastCaveNumber, DefaultMonsterCount, 100, 100,
                new int[] { DungeonSoundNumbers.AmbientWater, DungeonSoundNumbers.AmbientFire }, DivineBeastCaveArrivalOffset, DranFloor);
            Setup.AddGateKey("Dran's Crest", 195);
            Setup.ListSceneMap.Add(new DungeonSceneMap(NoruneTownMap, NoruneTownFolder, true, GeoramaTown.CreateNorune()));
            Setup.LeaveMapNumber = NoruneTownMap;
            Setup.ListRoomGateObjectName.AddRange(new string[] { "ndoor_r", "ndoor_ar", "ndoor_l", "ndoor_al", "ndoor_on", "ndoor_off" });
            Setup.FirstXiaoPassageFloor = DivineBeastCaveFirstXiaoPassageFloor;
            Setup.ListRandomMap.Add(new DungeonRandomMap(1, "dun/mpd_pack/d01main_a.mpd", "dun/d01main_a.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(DivineBeastCaveSecondMapFloor, "dun/mpd_pack/d01main_b.mpd", "dun/d01main_b.cfg"));
            Setup.ListInterludeFloor.AddRange(ArrayDivineBeastCaveInterludeFloor);
            Setup.ListStartScene.AddRange(ArrayDivineBeastCaveStartScene);
            Setup.StartSceneFrameName = "in_2";
            Setup.HasStairWalkIn = true;
            Setup.ListFloorStartFunction.Add(DivineBeastCaveWalkInFunction);
            Setup.ListStairObjectName.AddRange(ArrayDivineBeastCaveStairObjectName);
            Setup.ListStairObjectName.AddRange(ArrayDivineBeastCaveExitObjectName);
            DungeonInterludeFloor SkeletonFloor = new DungeonInterludeFloor(DivineBeastCaveSkeletonFloor, "dun/mpd_pack/d01inter2.mpd", "dun/d01inter2.cfg",
                "in_2", DivineBeastCaveArrivalOffset);
            SkeletonFloor.ListSwitchObjectName.AddRange(ArrayDivineBeastCaveExitObjectName);
            SkeletonFloor.ListSwitchObjectName.AddRange(ArrayDivineBeastCaveStairObjectName);
            SkeletonFloor.ListStartFunction.Add(DivineBeastCaveWalkInFunction);
            Setup.ListInterludeMap.Add(SkeletonFloor);
            DungeonInterludeFloor SedaFloor = new DungeonInterludeFloor(DivineBeastCaveSedaFloor, "dun/mpd_pack/d01inter.mpd", "dun/d01inter.cfg", "in_2",
                DivineBeastCaveArrivalOffset);
            SedaFloor.ListSwitchObjectName.AddRange(ArrayDivineBeastCaveExitObjectName);
            SedaFloor.ListSwitchObjectName.AddRange(ArrayDivineBeastCaveStairObjectName);
            SedaFloor.ListStartFunction.Add(DivineBeastCaveWalkInFunction);
            SedaFloor.DicSwitchedOffProgramByGameFlag.Add(DivineBeastCaveSedaFlag, DivineBeastCaveSedaProgram);
            SedaFloor.ListStartBox.Add(new DungeonStartBox(DivineBeastCaveSedaFloorKeyPosition, DivineBeastCaveGateKeyItem));
            SedaFloor.ListStartAtla.Add(new DungeonStartAtla(DivineBeastCaveStrayCatPosition, DivineBeastCaveStrayCatAtla, DivineBeastCaveSedaFlag));
            Setup.ListInterludeMap.Add(SedaFloor);
            foreach (string[] ArrayFloorMonsterPath in ArrayDivineBeastCaveMonsterPath)
            {
                Setup.ListFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            foreach (string[] ArrayFloorMonsterPath in ArrayDivineBeastCaveBackFloorMonsterPath)
            {
                Setup.ListBackFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            Setup.ListBackFloorEntranceObjectName.AddRange(ArrayDivineBeastCaveBackFloorEntranceObjectName);

            Setup.DicLimitZoneByFloor.Add(DivineBeastCaveNoWeaponChangeFloor, DungeonLimitZone.LimitZones.NoWeaponChange);
            Setup.DicLimitZoneByFloor.Add(DivineBeastCaveXiaoFloor, DungeonLimitZone.LimitZones.Xiao);
            Setup.TitleSheetName = "floor00";
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(DivineBeastCaveTitleNameX, 0, DivineBeastCaveTitleNameWidth, true));
            Setup.TitleDigitShift = DivineBeastCaveTitleDigitShift;
            Setup.TitleLowFloorDigitShift = DivineBeastCaveTitleDigitShift;

            return Setup;
        }

        /// <summary>
        /// The Wise Owl Forest, built from the parts of d02main_a, then d02main_b.
        /// Its event script sets the d02boss map on floor 17; Masterutan stands there, and his defeat runs the script's program 510, which takes
        /// away the rock (rock2, rock2_a) that closed the way on. The player walks in as on the other floors; the fight starts at the marker event11
        /// (event 500), which also closes the way back with rock1 and rock1_a. The map's other switchable objects follow the Moon Grass grown at
        /// the marker bosskey (program 400) and the fight won (the script's before, after1 and after2 are not in this map).
        /// It is map 1, so its sounds are set 101 and its music set 101; the fight loads sound set 201 and music set 151, and the defeat music
        /// set 101 again. Its floors start no looping sound.
        /// Three monsters of a floor hold its keys, Shiny Stone, Red Berry and Pointy Chestnut, and the gate takes one of the three.
        /// Floor 9 is the d02inter map, where the Killer Snake waits (event10_1), with the snake's nest (event10_2), the door of Goro's switches
        /// and the exit (out_2).
        /// Its floors open on the title of floor01: the forest's name, then the floor's number.
        /// </summary>
        public static DungeonFloorSetup CreateWiseOwlForest()
        {
            DungeonBossFloor MasterutanFloor = new DungeonBossFloor("dun/mpd_pack/d02boss.mpd", "dun/d02boss.cfg", "in_2", "Masterutan", 510, 201, 151, false);
            MasterutanFloor.IsPlacedByScript = true;
            MasterutanFloor.IsFightSoundLoadedByScript = true;
            MasterutanFloor.SetArrivalOffset(WiseOwlForestArrivalOffset);
            MasterutanFloor.ListStartFunction.Add(WiseOwlForestWalkInFunction);
            MasterutanFloor.ListHiddenObjectName.AddRange(new string[] { "me", "mika", "mika_a", "master_a", "rock1", "rock1_a" });
            MasterutanFloor.ListTurnedObjectName.AddRange(ArrayWiseOwlForestStairObjectName);
            DungeonBossFlagState GrassState = new DungeonBossFlagState(WiseOwlForestGrassFlag);
            GrassState.ListShownObjectName.Add("me");
            MasterutanFloor.ListFlagState.Add(GrassState);
            DungeonBossFlagState GrownState = new DungeonBossFlagState(WiseOwlForestGrownFlag);
            GrownState.ListHiddenObjectName.Add("me");
            GrownState.ListShownObjectName.Add("mika");
            GrownState.ListShownObjectName.Add("mika_a");
            GrownState.ListOffProgram.Add(WiseOwlForestGrassProgram);
            MasterutanFloor.ListFlagState.Add(GrownState);
            DungeonBossFlagState BeatenState = new DungeonBossFlagState(WiseOwlForestMasterutanFlag);
            BeatenState.ListShownObjectName.Add("master_a");
            BeatenState.ListShownMapNpc.Add(0);
            BeatenState.ListOnProgram.Add(WiseOwlForestWayOutProgram);
            MasterutanFloor.ListFlagState.Add(BeatenState);
            MasterutanFloor.ListDefeatHiddenObjectName.AddRange(new string[] { "rock2", "rock2_a" });
            // Program 510: game flag 34 and the four Masterutans' scene (gedit/s96/chara); program 100 later keeps the rocks away and the fight
            // (event 500) off once flag 34 is set.
            MasterutanFloor.IsDefeatProgramRun = true;
            MasterutanFloor.DefeatFlag = WiseOwlForestMasterutanFlag;
            MasterutanFloor.ListDefeatFlagHiddenObjectName.AddRange(new string[] { "rock2", "rock2_a" });
            MasterutanFloor.ListDefeatFlagOffProgram.Add(WiseOwlForestMasterutanProgram);
            DungeonFloorSetup Setup = new DungeonFloorSetup("Wise Owl Forest", WiseOwlForestNumber, DefaultMonsterCount, 101, 101, new int[0],
                WiseOwlForestArrivalOffset, MasterutanFloor);
            Setup.ListSceneMap.Add(new DungeonSceneMap(MatatakiTownMap, MatatakiTownFolder, true, GeoramaTown.CreateMatataki()));
            Setup.ListSceneMap.Add(new DungeonSceneMap(GoroHouseSceneMap, "gedit/s01", true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(TreantSceneMap, "gedit/s03", true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(DriedTreantSceneMap, "gedit/s23", true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(BrownbooSceneMap, BrownbooSceneFolder, true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(MoonTaleSceneMap, MoonTaleSceneFolder));
            Setup.LeaveMapNumber = MatatakiTownMap;
            Setup.HasStairWalkIn = true;
            Setup.ListFloorStartFunction.Add(WiseOwlForestWalkInFunction);
            Setup.ListStairObjectName.AddRange(ArrayWiseOwlForestStairObjectName);
            Setup.ListStairObjectName.Add(WiseOwlForestExitDoorObjectName);
            Setup.AddGateKey("Shiny Stone", 196);
            Setup.AddGateKey("Red Berry", 198);
            Setup.AddGateKey("Pointy Chestnut", 205);
            Setup.ListRoomGateObjectName.AddRange(new string[] { "ndoor", "ndoor_a", "ndoor_on", "ndoor_off" });
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(3, 11, 100, WiseOwlForestFirstGoroDoorFloor, DungeonFloorLayout.CharacterGoro));
            Setup.ListCharacterPartObjectName.AddRange(ArrayWiseOwlForestGoroDoorObjectName);
            Setup.ListRandomMap.Add(new DungeonRandomMap(1, "dun/mpd_pack/d02main_a.mpd", "dun/d02main_a.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(WiseOwlForestSecondMapFloor, "dun/mpd_pack/d02main_b.mpd", "dun/d02main_b.cfg"));
            Setup.ListInterludeFloor.AddRange(ArrayWiseOwlForestInterludeFloor);
            DungeonInterludeFloor SnakeFloor = new DungeonInterludeFloor(WiseOwlForestSnakeFloor, "dun/mpd_pack/d02inter.mpd", "dun/d02inter.cfg", "in_2",
                WiseOwlForestArrivalOffset);
            SnakeFloor.ListSwitchObjectName.AddRange(ArrayWiseOwlForestSnakeFloorObjectName);
            SnakeFloor.ListSwitchObjectName.AddRange(ArrayWiseOwlForestStairObjectName);
            SnakeFloor.ListStartFunction.Add(WiseOwlForestWalkInFunction);
            SnakeFloor.DicStartOffsetByObject.Add(WiseOwlForestExitDoorObjectName, WiseOwlForestExitDoorRaise);
            SnakeFloor.DicSwitchedOffProgramByGameFlag.Add(WiseOwlForestFluteFlag, WiseOwlForestNestProgram);
            SnakeFloor.DicSwitchedOffProgramByGameFlag.Add(WiseOwlForestSnakeFlag, WiseOwlForestSnakeProgram);
            Setup.ListInterludeMap.Add(SnakeFloor);
            foreach (string[] ArrayFloorMonsterPath in ArrayWiseOwlForestMonsterPath)
            {
                Setup.ListFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            foreach (string[] ArrayFloorMonsterPath in ArrayWiseOwlForestBackFloorMonsterPath)
            {
                Setup.ListBackFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            Setup.ListBackFloorEntranceObjectName.AddRange(ArrayWiseOwlForestBackFloorEntranceObjectName);

            Setup.DicLimitZoneByFloor.Add(WiseOwlForestXiaoFloor, DungeonLimitZone.LimitZones.Xiao);
            Setup.DicLimitZoneByFloor.Add(WiseOwlForestGoroFloor, DungeonLimitZone.LimitZones.Goro);
            Setup.RandomZoneCount = WiseOwlForestRandomZoneCount;
            Setup.RandomZoneFloors = WiseOwlForestRandomZoneFloors;
            Setup.TitleSheetName = "floor01";
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(WiseOwlForestTitleNameX, 0, WiseOwlForestTitleNameWidth, false));
            Setup.TitleDigitShift = WiseOwlForestTitleDigitShift;
            Setup.TitleLowFloorDigitShift = WiseOwlForestTitleLowFloorDigitShift;

            return Setup;
        }

        /// <summary>
        /// The Shipwreck, built from the parts of d03main_a, then d03main_b and d03main_c.
        /// Each floor starts with the player lifted out of the stair-down part on its crane (program 100's F_1987c, after its door reset
        /// F_126a0), and the Hook (201), which one monster of the floor holds, opens the gate. Floor 9 is d03inter, where three pirates wait.
        /// Its event script sends the player to map 45 for the Ice Queen's scene before floor 18 (d03boss); Bright Sky starts the fight where the
        /// scene leaves the player, with its sound set 202 and music 152. Her defeat runs program 510.
        /// It is map 2, so its sounds are set 102 and its music set 102. Its floors start the creaking (SE 65) at volume 0, and nothing raises it.
        /// Its floors open on the title of floor02: the Shipwreck's name, then the floor's number.
        /// </summary>
        public static DungeonFloorSetup CreateShipwreck()
        {
            DungeonBossFloor IceQueenFloor = new DungeonBossFloor("dun/mpd_pack/d03boss.mpd", "dun/d03boss.cfg", string.Empty, "Ice Queen", 510, 202, 152, false);
            IceQueenFloor.SetStartPosition(IceQueenStartPosition, IceQueenStartFacing);
            IceQueenFloor.StartProgram = IceQueenStartProgram;
            IceQueenFloor.SetArrivalScene(IceQueenSceneMap, IceQueenArrivalEvent, IceQueenSceneFlag, IceQueenDefeatStory);
            IceQueenFloor.IsDefeatProgramRun = true;
            IceQueenFloor.ListTurnedObjectName.AddRange(ArrayIceQueenSceneObjectName);
            DungeonFloorSetup Setup = new DungeonFloorSetup("Shipwreck", ShipwreckNumber, DefaultMonsterCount, 102, 102,
                new int[] { DungeonSoundNumbers.AmbientShipwreck }, ShipwreckArrivalOffset, IceQueenFloor);
            Setup.AddGateKey("Hook", 201);
            DungeonSceneMap ChurchMap = new DungeonSceneMap(IceQueenSceneMap, IceQueenSceneFolder);
            ChurchMap.ListSwitchObjectName.AddRange(ArrayIceQueenSceneObjectName);
            Setup.ListSceneMap.Add(ChurchMap);
            Setup.ListSceneMap.Add(new DungeonSceneMap(IceQueenHallSceneMap, IceQueenHallSceneFolder));
            Setup.ListSceneMap.Add(new DungeonSceneMap(QueensHarborSceneMap, QueensHarborSceneFolder, true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(QueensTownMap, QueensTownFolder, true, GeoramaTown.CreateQueens()));
            Setup.ListSceneMap.Add(new DungeonSceneMap(ShipwreckEntranceSceneMap, "gedit/s25", true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(TurtleRideSceneMap, "gedit/s29"));
            Setup.ListSceneMap.Add(new DungeonSceneMap(MoonOrbVisionSceneMap, "gedit/s33"));
            Setup.ListSceneMap.Add(new DungeonSceneMap(KingHouseSceneMap, "gedit/s36"));
            Setup.LeaveMapNumber = QueensHarborSceneMap;
            Setup.ListRoomGateObjectName.AddRange(new string[] { "ndoor_r", "ndoor_ar", "ndoor_l", "ndoor_al", "ndoor_on", "ndoor_off" });
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(3, 0, ShipwreckGoroDoorMaximumRoll, 1, DungeonFloorLayout.CharacterGoro));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(4, ShipwreckGoroDoorMaximumRoll, 100, ShipwreckFirstRubyDoorFloor,
                DungeonFloorLayout.CharacterRuby));
            Setup.ListCharacterPartObjectName.AddRange(ArrayShipwreckCharacterPartObjectName);
            Setup.ListFloorStartFunction.Add(ShipwreckDoorResetFunction);
            Setup.ListFloorStartFunction.Add(ShipwreckCraneRideFunction);
            Setup.ListStairObjectName.AddRange(ArrayShipwreckStairObjectName);
            Setup.FireRubyElementFloor = ShipwreckPirateFloor;
            Setup.KeylessFloor = ShipwreckThirdMapFloor;
            Setup.KeylessFloorProgram = ShipwreckMusicBoxProgram;
            Setup.KeylessFloorEndStory = ShipwreckMusicBoxStory;
            Setup.ListRandomMap.Add(new DungeonRandomMap(1, "dun/mpd_pack/d03main_a.mpd", "dun/d03main_a.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(ShipwreckSecondMapFloor, "dun/mpd_pack/d03main_b.mpd", "dun/d03main_b.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(ShipwreckThirdMapFloor, "dun/mpd_pack/d03main_c.mpd", "dun/d03main_c.cfg"));
            Setup.ListInterludeFloor.AddRange(ArrayShipwreckInterludeFloor);
            DungeonInterludeFloor PirateFloor = new DungeonInterludeFloor(ShipwreckPirateFloor, "dun/mpd_pack/d03inter.mpd", "dun/d03inter.cfg", "in_2",
                ShipwreckArrivalOffset);
            PirateFloor.ListSwitchObjectName.AddRange(ArrayShipwreckStairObjectName);
            PirateFloor.ListSwitchObjectName.AddRange(ArrayShipwreckCharacterPartObjectName);
            PirateFloor.ListStartBox.Add(new DungeonStartBox(ShipwreckHookBoxPosition, ShipwreckHookItem));
            PirateFloor.ListStartFunction.Add(ShipwreckDoorResetFunction);
            PirateFloor.ListStartFunction.Add(ShipwreckCraneRideFunction);
            PirateFloor.StartProgram = ShipwreckPirateSceneProgram;
            PirateFloor.StartProgramFlag = ShipwreckPirateSceneFlag;
            PirateFloor.ListStartMonster.AddRange(ArrayShipwreckPirate);
            Setup.ListInterludeMap.Add(PirateFloor);
            foreach (string[] ArrayFloorMonsterPath in ArrayShipwreckMonsterPath)
            {
                Setup.ListFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            foreach (string[] ArrayFloorMonsterPath in ArrayShipwreckBackFloorMonsterPath)
            {
                Setup.ListBackFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            Setup.ListBackFloorEntranceObjectName.AddRange(ArrayShipwreckBackFloorEntranceObjectName);

            Setup.DicLimitZoneByFloor.Add(ShipwreckXiaoFloor, DungeonLimitZone.LimitZones.Xiao);
            Setup.DicLimitZoneByFloor.Add(ShipwreckRubyFloor, DungeonLimitZone.LimitZones.Ruby);
            Setup.RandomZoneCount = ShipwreckRandomZoneCount;
            Setup.RandomZoneFloors = ShipwreckRandomZoneFloors;
            Setup.TitleSheetName = "floor02";
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(ShipwreckTitleNameX, 0, ShipwreckTitleNameWidth, false));
            Setup.TitleDigitShift = ShipwreckTitleDigitShift;
            Setup.TitleLowFloorDigitShift = 0;

            return Setup;
        }

        /// <summary>
        /// The Sun and Moon Temple (dungeon 4, selectMapNo 3), built from the parts of d04main_a, then d04main_b from floor 10. Floor 9 is
        /// d04inter, where Gol and Sil wait; floor 18 is d04boss, the King's Curse's bedroom. Its sounds and music are set 103 (203 and music
        /// 153 for the King's Curse), and its floors start the falling wind (SE 66) at volume 0, which nothing raises. Its gates take the King's
        /// Slate, its room gates the Stone Key (219). Its first visits of floors 4 and 7 jump to Muska Racka's story scenes.
        /// </summary>
        public static DungeonFloorSetup CreateSunMoonTemple()
        {
            DungeonBossFloor KingsCurseFloor = new DungeonBossFloor("dun/mpd_pack/d04boss.mpd", "dun/d04boss.cfg", "in_2", "King's Curse", 510, 203, 153, false);
            KingsCurseFloor.ListMonsterPath.Add("King's Curse (82)");
            KingsCurseFloor.IsPlacedByScript = true;
            KingsCurseFloor.SetArrivalOffset(SunMoonTempleArrivalOffset);
            KingsCurseFloor.ListStartFunction.Add(SunMoonTempleLiftFunction);
            KingsCurseFloor.IsDefeatProgramRun = true;
            KingsCurseFloor.ListHiddenObjectName.AddRange(ArrayKingsCurseSignetObjectName);
            KingsCurseFloor.ListTurnedObjectName.AddRange(ArrayKingsCurseDoorObjectName);
            KingsCurseFloor.DicShownObjectByGameFlag.Add(KingsCurseMoonFlag, ArrayKingsCurseSignetObjectName[0]);
            KingsCurseFloor.DicShownObjectByGameFlag.Add(KingsCurseSunFlag, ArrayKingsCurseSignetObjectName[1]);
            KingsCurseFloor.ReturnProgram = KingsCurseReturnProgram;
            KingsCurseFloor.SwarmModelNumber = KingsCurseSpiritModel;
            DungeonFloorSetup Setup = new DungeonFloorSetup("Sun and Moon Temple", SunMoonTempleNumber, DefaultMonsterCount, 103, 103,
                new int[] { DungeonSoundNumbers.AmbientDeepDungeon }, SunMoonTempleArrivalOffset, KingsCurseFloor);
            Setup.AddGateKey("King's Slate", 202);
            Setup.ListSceneMap.Add(new DungeonSceneMap(MuskaRackaSceneMap, MuskaRackaSceneFolder, true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(MuskaRackaTownMap, MuskaRackaTownFolder, true, GeoramaTown.CreateMuskaRacka()));
            // The chamber's ship is a BUILD line and its scripts count it with the GROUND ones (part 3), as a walkable map does.
            Setup.ListSceneMap.Add(new DungeonSceneMap(MoonShipChamberSceneMap, MoonShipChamberSceneFolder, true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(MoonShipRiseSceneMap, MoonShipRiseSceneFolder));
            Setup.ListSceneMap.Add(new DungeonSceneMap(MoonShipFlightSceneMap, MoonShipFlightSceneFolder));
            Setup.LeaveMapNumber = MuskaRackaSceneMap;
            Setup.ListFloorScene.AddRange(ArraySunMoonTempleFloorScene);
            Setup.ListRoomGateObjectName.AddRange(new string[] { "ndoor_r", "ndoor_ar", "ndoor_l", "ndoor_al", "ndoor_on", "ndoor_off" });
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(3, 0, SunMoonTempleGoroDoorMaximumRoll, 1, DungeonFloorLayout.CharacterGoro));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(4, 0, SunMoonTempleRubyDoorMaximumRoll, 1, DungeonFloorLayout.CharacterRuby));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(5, SunMoonTempleRubyDoorMaximumRoll, 100, SunMoonTempleFirstUngagaFloor,
                DungeonFloorLayout.CharacterUngaga));
            Setup.ListCharacterPartObjectName.AddRange(ArraySunMoonTempleCharacterPartObjectName);
            Setup.ListFloorStartFunction.Add(SunMoonTempleDoorResetFunction);
            Setup.ListFloorStartFunction.Add(SunMoonTempleLiftFunction);
            Setup.ListStairObjectName.AddRange(ArraySunMoonTempleStairObjectName);
            Setup.ListRandomMap.Add(new DungeonRandomMap(1, "dun/mpd_pack/d04main_a.mpd", "dun/d04main_a.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(SunMoonTempleSecondMapFloor, "dun/mpd_pack/d04main_b.mpd", "dun/d04main_b.cfg"));
            Setup.ListInterludeFloor.AddRange(ArraySunMoonTempleInterludeFloor);
            DungeonInterludeFloor TwinFloor = new DungeonInterludeFloor(SunMoonTempleTwinFloor, "dun/mpd_pack/d04inter.mpd", "dun/d04inter.cfg", "in_2",
                SunMoonTempleArrivalOffset);
            TwinFloor.ListSwitchObjectName.AddRange(ArraySunMoonTempleStairObjectName);
            TwinFloor.ListSwitchObjectName.AddRange(ArraySunMoonTempleCharacterPartObjectName);
            TwinFloor.DicStartOffsetByObject.Add("out_door_r", new Vector3(SunMoonTempleOpenGateOffset, 0f, 0f));
            TwinFloor.DicStartOffsetByObject.Add("out_door_l", new Vector3(-SunMoonTempleOpenGateOffset, 0f, 0f));
            TwinFloor.DicStartSwitchByProgram.Add(SunMoonTempleGateKeyProgram, false);
            TwinFloor.DicStartSwitchByProgram.Add(SunMoonTempleExitProgram, true);
            TwinFloor.ListStartFunction.Add(SunMoonTempleDoorResetFunction);
            TwinFloor.ListStartFunction.Add(SunMoonTempleLiftFunction);
            TwinFloor.StartProgram = SunMoonTempleTwinSceneProgram;
            TwinFloor.StartProgramFlag = SunMoonTempleTwinSceneFlag;
            TwinFloor.ListStartMonster.AddRange(ArraySunMoonTempleTwin);
            Setup.ListInterludeMap.Add(TwinFloor);
            foreach (string[] ArrayFloorMonsterPath in ArraySunMoonTempleMonsterPath)
            {
                Setup.ListFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            foreach (string[] ArrayFloorMonsterPath in ArraySunMoonTempleBackFloorMonsterPath)
            {
                Setup.ListBackFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            Setup.ListBackFloorEntranceObjectName.AddRange(ArraySunMoonTempleBackFloorEntranceObjectName);

            Setup.DicLimitZoneByFloor.Add(SunMoonTempleGoroFloor, DungeonLimitZone.LimitZones.Goro);
            Setup.DicLimitZoneByFloor.Add(SunMoonTempleUngagaFloor, DungeonLimitZone.LimitZones.Ungaga);
            Setup.RandomZoneCount = SunMoonTempleRandomZoneCount;
            Setup.RandomZoneFloors = SunMoonTempleRandomZoneFloors;
            Setup.TitleSheetName = "floor03";
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(SunMoonTempleTitleNameX, 0, SunMoonTempleTitleNameWidth, true));
            Setup.TitleDigitShift = SunMoonTempleTitleDigitShift;
            Setup.TitleLowFloorDigitShift = SunMoonTempleTitleDigitShift;

            return Setup;
        }

        /// <summary>
        /// The Moon Sea (dungeon 5, selectMapNo 4): d05main_a on floors 1 to 7, Osmond's d05inter on floor 8, d05main_b on 9 to 14 and Minotaur
        /// Joe's Coliseum (d05boss) on 15. Its sounds and music are set 104 (204 and music 154 for Joe), its floors start the deep wind (SE 66) at
        /// volume 0. Toan lands from a cannon on every floor and leaves by the exit cannon, whose lid takes Gun Powder; its room gates take the
        /// Handle (220) and swing shut, as its character doors do.
        /// </summary>
        public static DungeonFloorSetup CreateMoonSea()
        {
            DungeonBossFloor JoeFloor = new DungeonBossFloor("dun/mpd_pack/d05boss.mpd", "dun/d05boss.cfg", "in_2", "Minotaur Joe", 510, 204, 154, false);
            JoeFloor.ListMonsterPath.Add("Wine Keg");
            JoeFloor.IsPlacedByScript = true;
            JoeFloor.SetArrivalOffset(MoonSeaArrivalOffset);
            JoeFloor.ListStartFunction.Add(MoonSeaCannonLandingFunction);
            JoeFloor.IsDefeatProgramRun = true;
            JoeFloor.ListTurnedObjectName.AddRange(ArrayJoeDoorObjectName);
            JoeFloor.DefeatFlag = JoeDefeatFlag;
            JoeFloor.ListDefeatFlagHiddenObjectName.AddRange(ArrayJoeDefeatHiddenObjectName);
            JoeFloor.ListDefeatFlagHiddenMapNpc.Add(JoeGatekeeperNpc);
            JoeFloor.ListDefeatFlagOffProgram.Add(JoeGateProgram);
            JoeFloor.ListDefeatFlagOffProgram.Add(JoeFightProgram);
            JoeFloor.ListOpenFlag.AddRange(ArrayJoeOpenFlag);
            foreach (string DoorName in ArrayJoeLeftGateObjectName)
            {
                JoeFloor.DicOpenObjectTurn.Add(DoorName, new Vector3(0f, JoeGateOpenTurn, 0f));
            }

            foreach (string DoorName in ArrayJoeRightGateObjectName)
            {
                JoeFloor.DicOpenObjectTurn.Add(DoorName, new Vector3(0f, -JoeGateOpenTurn, 0f));
            }

            JoeFloor.ListOpenHeldProgram.Add(JoeGateProgram);
            JoeFloor.ListOpenOnProgram.Add(JoeFightProgram);
            DungeonFloorSetup Setup = new DungeonFloorSetup("Moon Sea", MoonSeaNumber, DefaultMonsterCount, 104, 104,
                new int[] { DungeonSoundNumbers.AmbientDeepDungeon }, MoonSeaArrivalOffset, JoeFloor);
            Setup.AddGateKey("Gun Powder", 203);
            Setup.ListSceneMap.Add(new DungeonSceneMap(YellowDropsSceneMap, YellowDropsSceneFolder, true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(RobotInsideSceneMap, RobotInsideSceneFolder));
            Setup.ListSceneMap.Add(new DungeonSceneMap(MoonSeaEntranceSceneMap, MoonSeaEntranceSceneFolder, true, null));
            Setup.ListSceneMap.Add(new DungeonSceneMap(RobotFlightSceneMap, RobotFlightSceneFolder));
            Setup.ListSceneMap.Add(new DungeonSceneMap(MoonFactoryTownMap, MoonFactoryTownFolder, true, GeoramaTown.CreateMoonFactory()));
            Setup.LeaveMapNumber = YellowDropsSceneMap;
            Setup.HasDummyModels = true;
            Setup.ListRoomGateObjectName.AddRange(ArrayMoonSeaRoomGateObjectName);
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(3, 0, MoonSeaGoroDoorMaximumRoll, 1, DungeonFloorLayout.CharacterGoro));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(4, 0, MoonSeaRubyDoorMaximumRoll, 1, DungeonFloorLayout.CharacterRuby));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(5, 0, MoonSeaUngagaDoorMaximumRoll, 1, DungeonFloorLayout.CharacterUngaga));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(6, MoonSeaOsmondPartMinimumRoll, 100, MoonSeaFirstOsmondFloor,
                DungeonFloorLayout.CharacterOsmond));
            Setup.ListCharacterPartObjectName.AddRange(ArrayMoonSeaCharacterPartObjectName);
            Setup.ListFloorStartFunction.Add(MoonSeaDoorResetFunction);
            Setup.ListFloorStartFunction.Add(MoonSeaCannonLandingFunction);
            Setup.ListStairObjectName.AddRange(ArrayMoonSeaStairObjectName);
            Setup.ListRandomMap.Add(new DungeonRandomMap(1, "dun/mpd_pack/d05main_a.mpd", "dun/d05main_a.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(MoonSeaSecondMapFloor, "dun/mpd_pack/d05main_b.mpd", "dun/d05main_b.cfg"));
            Setup.ListInterludeFloor.AddRange(ArrayMoonSeaInterludeFloor);
            DungeonInterludeFloor OsmondFloor = new DungeonInterludeFloor(MoonSeaOsmondSceneFloor, "dun/mpd_pack/d05inter.mpd", "dun/d05inter.cfg", "in_2",
                MoonSeaArrivalOffset);
            OsmondFloor.ListSwitchObjectName.AddRange(ArrayMoonSeaStairObjectName);
            OsmondFloor.ListStartFunction.Add(MoonSeaCannonLandingFunction);
            OsmondFloor.StartProgram = MoonSeaOsmondSceneProgram;
            OsmondFloor.StartProgramFlag = MoonSeaOsmondSceneFlag;
            Setup.ListInterludeMap.Add(OsmondFloor);
            foreach (string[] ArrayFloorMonsterPath in ArrayMoonSeaMonsterPath)
            {
                Setup.ListFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            foreach (string[] ArrayFloorMonsterPath in ArrayMoonSeaBackFloorMonsterPath)
            {
                Setup.ListBackFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            Setup.ListBackFloorEntranceObjectName.AddRange(ArrayMoonSeaBackFloorEntranceObjectName);
            Setup.DicLimitZoneByFloor.Add(MoonSeaRubyFloor, DungeonLimitZone.LimitZones.Ruby);
            Setup.DicLimitZoneByFloor.Add(MoonSeaOsmondFloor, DungeonLimitZone.LimitZones.Osmond);
            Setup.RandomZoneCount = MoonSeaRandomZoneCount;
            Setup.RandomZoneFloors = MoonSeaRandomZoneFloors;
            Setup.TitleSheetName = "floor04";
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(MoonSeaTitleFirstPieceX, 0, MoonSeaTitleFirstPieceWidth, true));
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(MoonSeaTitleSecondPieceX, MoonSeaTitleSecondPieceU, MoonSeaTitleSecondPieceWidth, false));
            Setup.TitleDigitShift = MoonSeaTitleDigitShift;
            Setup.TitleLowFloorDigitShift = MoonSeaTitleDigitShift;

            return Setup;
        }

        /// <summary>
        /// The Gallery of Time (dungeon 6, selectMapNo 5), Dark Heaven Castle's halls: d06main_a on floors 1 to 6, _b 7 to 12, _c 13 to 18 and
        /// _d 19 to 24, the Dark Genie's chamber (d06boss) on 25. Its sounds and music are set 105 (205 and music 155 for the Genie), its floors
        /// start the deep wind (SE 66) at volume 0. The player comes in from the white by the in-stair; the gate is a clock without hands, which
        /// the Clock Hands complete and which spins open; its room gates take the Pitchdark Key (221) and slide, and the painting's carpet flies to
        /// the back floor once the Flapping Duster (230) lifts it.
        /// </summary>
        public static DungeonFloorSetup CreateGalleryOfTime()
        {
            DungeonBossFloor GenieFloor = new DungeonBossFloor("dun/mpd_pack/d06boss.mpd", "dun/d06boss.cfg", "in_2", "Dark Genie", 510, 205, 155, true);
            GenieFloor.ListMonsterPath.AddRange(ArrayDarkGenieMonsterPath);
            GenieFloor.IsPlacedByScript = true;
            GenieFloor.IsDefeatProgramRun = true;
            GenieFloor.StartProgram = DarkGenieProgram;
            GenieFloor.StageIntFlag = DarkGenieStageIntFlag;
            GenieFloor.StageKeptFlag = DarkGenieStageKeptFlag;
            GenieFloor.FirstVisitSceneMap = DarkGenieFirstVisitSceneMap;
            DungeonBossFloor SecondFormFloor = new DungeonBossFloor("dun/mpd_pack/d06boss2.mpd", "dun/d06boss2.cfg", "in_2", "Dark Genie (106)", 510, 206, 156,
                true);
            SecondFormFloor.ListMonsterPath.AddRange(ArrayDarkGenieSecondMonsterPath);
            SecondFormFloor.IsPlacedByScript = true;
            SecondFormFloor.IsDefeatProgramRun = true;
            SecondFormFloor.StartProgram = DarkGenieSecondProgram;
            GenieFloor.ListNextStage.Add(SecondFormFloor);
            DungeonBossFloor EndingFloor = new DungeonBossFloor("dun/mpd_pack/d06boss.mpd", "dun/d06boss.cfg", "in_2", "Dark Genie", 510, 205, 155, true);
            EndingFloor.IsPlacedByScript = true;
            EndingFloor.StartProgram = DarkGenieEndingProgram;
            EndingFloor.StageStory = DarkGenieEndingStory;
            GenieFloor.ListNextStage.Add(EndingFloor);
            DungeonFloorSetup Setup = new DungeonFloorSetup("Gallery of Time", GalleryOfTimeNumber, DefaultMonsterCount, 105, 105,
                new int[] { DungeonSoundNumbers.AmbientDeepDungeon }, GalleryOfTimeArrivalOffset, GenieFloor);
            Setup.AddGateKey("Clock Hands", 204);
            Setup.ListRoomGateObjectName.AddRange(ArrayGalleryOfTimeRoomGateObjectName);
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(3, 0, GalleryOfTimeGoroDoorMaximumRoll, 1, DungeonFloorLayout.CharacterGoro));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(4, 0, GalleryOfTimeRubyDoorMaximumRoll, 1, DungeonFloorLayout.CharacterRuby));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(5, 0, GalleryOfTimeUngagaDoorMaximumRoll, 1, DungeonFloorLayout.CharacterUngaga));
            Setup.ListCharacterPartRule.Add(new DungeonCharacterPartRule(6, GalleryOfTimeOsmondPartMinimumRoll, 100, 1, DungeonFloorLayout.CharacterOsmond));
            Setup.ListCharacterPartObjectName.AddRange(ArraySunMoonTempleCharacterPartObjectName);
            Setup.ListFloorStartFunction.Add(GalleryOfTimeDoorResetFunction);
            Setup.ListFloorStartFunction.Add(GalleryOfTimeArrivalFunction);
            Setup.ListStairObjectName.AddRange(ArrayGalleryOfTimeStairObjectName);
            Setup.ListRandomMap.Add(new DungeonRandomMap(1, "dun/mpd_pack/d06main_a.mpd", "dun/d06main_a.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(GalleryOfTimeSecondMapFloor, "dun/mpd_pack/d06main_b.mpd", "dun/d06main_b.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(GalleryOfTimeThirdMapFloor, "dun/mpd_pack/d06main_c.mpd", "dun/d06main_c.cfg"));
            Setup.ListRandomMap.Add(new DungeonRandomMap(GalleryOfTimeFourthMapFloor, "dun/mpd_pack/d06main_d.mpd", "dun/d06main_d.cfg"));
            foreach (string[] ArrayFloorMonsterPath in ArrayGalleryOfTimeMonsterPath)
            {
                Setup.ListFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            foreach (string[] ArrayFloorMonsterPath in ArrayGalleryOfTimeBackFloorMonsterPath)
            {
                Setup.ListBackFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            Setup.ListBackFloorEntranceObjectName.AddRange(ArrayGalleryOfTimeBackFloorEntranceObjectName);
            for (int Z = 0; Z < ArrayGalleryOfTimeZoneFloor.Length; ++Z)
            {
                Setup.DicLimitZoneByFloor.Add(ArrayGalleryOfTimeZoneFloor[Z], ArrayGalleryOfTimeZone[Z]);
            }

            Setup.RandomZoneCount = GalleryOfTimeRandomZoneCount;
            Setup.RandomZoneFloors = GalleryOfTimeRandomZoneFloors;
            Setup.TitleSheetName = "floor05";
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(GalleryOfTimeTitleNameX, 0, GalleryOfTimeTitleNameWidth, false));
            Setup.TitleDigitShift = GalleryOfTimeTitleDigitShift;
            Setup.TitleLowFloorDigitShift = GalleryOfTimeTitleDigitShift;
            Setup.ArrayShownFloorNumber = ArrayGalleryOfTimeShownFloor;
            DungeonSceneMap EntranceMap = new DungeonSceneMap(CastleEntranceSceneMap, CastleEntranceSceneFolder, true, null);
            EntranceMap.ListSwitchObjectName.AddRange(ArrayCastleEntranceObjectName);
            Setup.ListSceneMap.Add(EntranceMap);
            DungeonSceneMap ApproachMap = new DungeonSceneMap(CastleApproachSceneMap, CastleApproachSceneFolder, true, null);
            ApproachMap.ListSwitchObjectName.AddRange(ArrayCastleApproachObjectName);
            Setup.ListSceneMap.Add(ApproachMap);
            Setup.ListSceneMap.Add(new DungeonSceneMap(CloudPassageSceneMap, CloudPassageSceneFolder));
            DungeonSceneMap SkyMap = new DungeonSceneMap(CastleSkySceneMap, CastleSkySceneFolder);
            SkyMap.ListSwitchObjectName.AddRange(ArrayCastleSkyObjectName);
            Setup.ListSceneMap.Add(SkyMap);
            DungeonSceneMap CorridorMap = new DungeonSceneMap(SedaCorridorSceneMap, SedaCorridorSceneFolder);
            CorridorMap.ListSwitchObjectName.AddRange(ArraySedaCorridorObjectName);
            Setup.ListSceneMap.Add(CorridorMap);
            Setup.ListSceneMap.Add(new DungeonSceneMap(SedaRoomSceneMap, SedaRoomSceneFolder));
            DungeonSceneMap FinalMap = new DungeonSceneMap(FinalEventSceneMap, FinalEventSceneFolder);
            FinalMap.ListSwitchObjectName.AddRange(ArrayFinalEventObjectName);
            Setup.ListSceneMap.Add(FinalMap);
            Setup.ListSceneMap.Add(new DungeonSceneMap(EndingSceneMap, EndingSceneFolder));
            Setup.LeaveMapNumber = CastleEntranceSceneMap;

            return Setup;
        }

        /// <summary>
        /// The Demon Shaft (dungeon 7, selectMapNo 6): d07main_a to _f on floors 1 to 99 (sound sets 106 to 110), the Black Knight on 100 (d07boss,
        /// sound set 207, music 157); music 106, the water's hiss and the deep wind at volume 0. Gates take the Black Knight Crest and lift the
        /// player out; room gates take the Silver Key and rise; the statue takes the Crystal Eyeball and turns to the back floor.
        /// </summary>
        public static DungeonFloorSetup CreateDemonShaft()
        {
            DungeonBossFloor BlackKnightFloor = new DungeonBossFloor("dun/mpd_pack/d07boss.mpd", "dun/d07boss.cfg", string.Empty, ArrayBlackKnightMonsterPath[0],
                510, 207, 157, false);
            BlackKnightFloor.ListMonsterPath.Add(ArrayBlackKnightMonsterPath[1]);
            BlackKnightFloor.IsPlacedByScript = true;
            BlackKnightFloor.IsDefeatProgramRun = true;
            BlackKnightFloor.StartProgram = BlackKnightProgram;
            BlackKnightFloor.StartProgramStory = BlackKnightDefeatStory;
            BlackKnightFloor.SetStartPosition(BlackKnightEmptyFloorPosition, 0f);
            DungeonFloorSetup Setup = new DungeonFloorSetup("Demon Shaft", DemonShaftNumber, DefaultMonsterCount, ArrayDemonShaftSoundSet[0], DemonShaftMusicSet,
                new int[] { DungeonSoundNumbers.AmbientWater, DungeonSoundNumbers.AmbientDeepDungeon }, Vector3.Zero, BlackKnightFloor);
            Setup.AddGateKey("Black Knight Crest", 206);
            Setup.ListRoomGateObjectName.AddRange(ArrayDemonShaftRoomGateObjectName);
            Setup.HasCharacterParts = false;
            Setup.ListFloorStartFunction.Add(DemonShaftRoomGateResetFunction);
            Setup.ListFloorStartFunction.Add(DemonShaftLiftArrivalFunction);
            Setup.ListStairObjectName.AddRange(ArrayDemonShaftStairObjectName);
            Setup.ListRandomMap.Add(new DungeonRandomMap(1, "dun/mpd_pack/d07main_a.mpd", "dun/d07main_a.cfg", ArrayDemonShaftSoundSet[0]));
            Setup.ListRandomMap.Add(new DungeonRandomMap(DemonShaftSecondMapFloor, "dun/mpd_pack/d07main_b.mpd", "dun/d07main_b.cfg", ArrayDemonShaftSoundSet[1]));
            Setup.ListRandomMap.Add(new DungeonRandomMap(DemonShaftThirdMapFloor, "dun/mpd_pack/d07main_c.mpd", "dun/d07main_c.cfg", ArrayDemonShaftSoundSet[2]));
            Setup.ListRandomMap.Add(new DungeonRandomMap(DemonShaftFourthMapFloor, "dun/mpd_pack/d07main_d.mpd", "dun/d07main_d.cfg", ArrayDemonShaftSoundSet[3]));
            Setup.ListRandomMap.Add(new DungeonRandomMap(DemonShaftFifthMapFloor, "dun/mpd_pack/d07main_e.mpd", "dun/d07main_e.cfg", ArrayDemonShaftSoundSet[4]));
            Setup.ListRandomMap.Add(new DungeonRandomMap(DemonShaftLastMapFloor, "dun/mpd_pack/d07main_f.mpd", "dun/d07main_f.cfg", ArrayDemonShaftSoundSet[5]));
            foreach (string[] ArrayFloorMonsterPath in ArrayDemonShaftMonsterPath)
            {
                Setup.ListFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            foreach (string[] ArrayFloorMonsterPath in ArrayDemonShaftBackFloorMonsterPath)
            {
                Setup.ListBackFloorMonsterPath.Add(new List<string>(ArrayFloorMonsterPath));
            }

            Setup.ListBackFloorEntranceObjectName.AddRange(ArrayDemonShaftBackFloorEntranceObjectName);
            Setup.TitleSheetName = "floor06";
            Setup.ListTitlePiece.Add(new DungeonTitlePiece(DemonShaftTitleNameX, 0, DemonShaftTitleNameWidth, true));
            Setup.TitleDigitShift = DemonShaftTitleDigitShift;
            Setup.TitleLowFloorDigitShift = DemonShaftTitleDigitShift;
            Setup.ListSceneMap.Add(new DungeonSceneMap(DemonShaftOutsideSceneMap, DemonShaftOutsideSceneFolder, true, null));
            DungeonSceneMap ShaftEntranceMap = new DungeonSceneMap(DemonShaftEntranceSceneMap, DemonShaftEntranceSceneFolder, true, null);
            ShaftEntranceMap.ListSwitchObjectName.AddRange(ArrayDemonShaftEntranceObjectName);
            Setup.ListSceneMap.Add(ShaftEntranceMap);
            Setup.LeaveMapNumber = DemonShaftOutsideSceneMap;

            return Setup;
        }
    }
}
