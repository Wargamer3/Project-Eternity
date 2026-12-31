using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.Scene;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A dungeon floor played the way Dark Cloud plays it: Toan explores a random floor, fights its monsters with his weapon,
    /// fills the weapon's ABS to level it up, and needs the key one monster carries to open the gate to the next floor.
    /// Past the last random floor waits the boss on its fixed map; defeating it clears the dungeon.
    /// </summary>
    public class BrightSkyScreen : GameScreen, IDungeonEventHost, IEditedSceneWorld
    {
        private const float TickSeconds = 1f / DungeonPlayer.TicksPerSecond;
        private const int SeatCount = 2;

        /// <summary>
        /// The line between the players' halves, in pixels.
        /// </summary>
        private const int SeatBorderWidth = 4;

        /// <summary>
        /// How long the second player holds Start to leave.
        /// </summary>
        private const double SecondLeaveSeconds = 1.5;

        /// <summary>
        /// A second player arrives this far beside the first one, and keeps its own place when the first one has not gone farther than that.
        /// </summary>
        private const float SecondPlayerSide = 12f;
        private const int SecondPlayerSteps = 4;
        private const float KeptPlaceDistance = 100f;

        /// <summary>
        /// A player helps the other one up by standing this near, for three seconds, and gives it a third of its life.
        /// </summary>
        private const float RescueDistance = 20f;
        private const float RescueStep = 1f / 180f;
        private const int RescuedLifeRate = 3;
        private const int RescueGaugeWidth = 160;
        private const int RescueGaugeHeight = 8;
        private const int RescueTextY = 150;
        private const int WaitingTextY = 440;
        private const int MaximumTicksPerUpdate = 4;
        private const int MessageTicks = 180;

        /// <summary>
        /// ItemGetMes from the event script (_ITEM_GET_MES): the system message lasts 40 frames, and with its input key it holds at its
        /// second-to-last frame until Confirm (SystemMesStep).
        /// </summary>
        private const int ScriptItemMessageTicks = 40;

        /// <summary>
        /// LostGateKey takes back the room keys from 216 (the Bone Key) to 222 (the Silver Key).
        /// </summary>
        private const int RoomKeyCount = 7;
        private const int KeyedMessageWaitTicks = 2;

        /// <summary>
        /// System message 0x50, shown 90 ticks at the bottom when OK is pressed by a hovering character over a drop.
        /// </summary>
        public const string FallWarning = "Be careful or you'll\nfall.";
        private const int FallWarningTicks = 90;
        private const int MessageWindowWidth = 300;
        private const int StayFrameTextX = 0x10;
        private const int StayFrameTextY = 0xE;
        private const int StayFrameExtraWidth = 0x20;
        private const int StayFrameExtraHeight = 0x1C;
        private const int StayFrameAlpha = 100;
        private const int MonsterNameLetterWidth = 14;
        private const int FirstMember = 0;

        /// <summary>
        /// GAME_TASK_CHARA_CHANGED: ceffe_s.chr of dun/pack/maindat.pac at the new character's place and facing, motion 0 from key 1 at 0.26 a
        /// frame until 0.3 before its last key, and SE_SPARKLE.
        /// </summary>
        private const string ChangeEffectModelName = "ceffe_s";
        private const int ChangeEffectMotionIndex = 0;
        private const float ChangeEffectEndMargin = 0.3f;
        private const int ChangeSound = 15;

        /// <summary>
        /// Water_Splash: water_sp.chr of dun/pack/maindat.pac, motion 0, where the character meets healing water.
        /// </summary>
        private const string WaterSplashModelName = "water_sp";
        private const int WaterSplashMotionIndex = 0;
        private const float SparkleFullAlpha = 128f;
        private static readonly Rectangle WaterRingSource = new Rectangle(0, 64, 64, 64);

        /// <summary>
        /// The weapon hangs from the character's "weapon" frame, in the right hand (EquipWeaponFrame); thrown items leave from the "item"
        /// frame, in the left hand (the throw in gameloop).
        /// </summary>
        private const string WeaponFrame = "weapon";
        private const string ItemHandFrame = "item";
        private const float AbsUpMultiplier = 1.2f;
        private const int PowerMessageTicks = 150;
        private const int AutoSaveTicks = 90;

        /// <summary>
        /// Hard mode: the monsters' life and their blows.
        /// </summary>
        private const float HardModeRate = 1.5f;

        /// <summary>
        /// The part of its ABS a weapon worn to nothing loses with the Lasting weapons option (Dark Cloud 2's AddAbsRate).
        /// </summary>
        private const float WornOutAbsShare = 0.1f;
        private const string AutoSaveText = "Game saved.";
        private const int AutoSaveTextX = 30;
        private const int AutoSaveTextY = 380;
        private const int ChampionMessageTicks = 240;
        private static readonly string[] ArrayElementName = { "Fire", "Ice", "Thunder", "Wind", "Holy" };
        private const int CriticalChance = 1;
        private const int StealChance = 10;
        private const float StealLift = 12f;
        private const float PercentScale = 100f;
        private const string FeatherWornOutMessage = "\" broke and disappeared.";
        private const float ThirstKillWater = 10f;
        private const float GuardedWear = 0.1f;
        private const float BlowRadius = 8f;
        private const int BlowTicks = 5;
        private const float ItemBlastScale = 1f;
        private const float LockedThrowSpeed = 4.5f;
        private const float LockedThrowLift = 5f;
        private const float CursorWidth = 12f;
        private const float CursorHeight = 6f;
        private const int CursorCornerSize = 0x10;
        private const float LockNameLift = 10f;
        private const int LifeGaugeOffsetY = 42;
        private const int LifeGaugeWidth = 64;
        private const int LifeGaugeHeight = 4;
        private const int HitPointMarkU = 0;
        private const int HitPointMarkV = 0x20;
        private const int HitPointMarkTexels = 0x30;
        private const int DefeatMusicFadeTicks = 60;

        /// <summary>
        /// A trap's explosion (_BOM_SET, SetBombEffect): at Toan's chest a little behind him, at scale 0.8, hurting 20 plus 20 a dungeon and
        /// throwing toward +Z (the hit's velocity is set to (0, 0, 0.8)). OK on an
        /// event is ignored for 30 ticks after it (event_block_frames). A trap's ailment comes with a hit of 2 once play resumes.
        /// </summary>
        private const float TrapBombScale = 0.8f;
        private const int TrapBombDamageBase = 20;
        private const int TrapBombDamagePerDungeon = 20;
        private const int TrapBombBlockTicks = 30;
        private const int TrapHitDamage = 2;
        private static readonly Vector3 TrapBombOffset;
        private static readonly Vector3 TrapHitOffset;
        private const Item.ItemUses AilmentMask = Item.ItemUses.Freeze | Item.ItemUses.Poison | Item.ItemUses.Goo;

        /// <summary>
        /// The game only drops an attachment when no character is credited with the kill, such as a kill with an item:
        /// a kill with the character's own weapon gives ABS and never an attachment.
        /// </summary>
        private const bool OnlyUncreditedKillsDropAttachments = true;

        private const int MaximumShotEffectCount = 5;

        /// <summary>
        /// The "!" over Toan while an event can be opened (bicCursorFrame, dun/etc/bic.mds): 0.7 times its size, 22 up plus the character's
        /// height less 15, bobbing by 0.5 with a phase that starts at -pi and gains 6 degrees a tick.
        /// </summary>
        private const string EventMarkerModelName = "bic.mds";

        /// <summary>
        /// The cursor model (cursorFrame, dun/etc/cursor.mds) the game puts its body height above the monster Toan would lock on to
        /// (SetNearLockOnTarget) and above every monster held asleep past the four nearest (DrawMonstorCursor), drawn without filtering.
        /// </summary>
        private const string CursorModelPath = "dun/etc/cursor";

        /// <summary>
        /// System message 70 after the character's name (NotGetAtraMes).
        /// </summary>
        private const string AtlaRefusalMessage = " can't touch \n Atla.";

        /// <summary>
        /// Leaving the dungeon (BtEscape_Init and BtEscape_Loop): monsters and effects hide and Toan stands still while escape.chr plays its
        /// motion from Toan's place and facing (KEY 0 of its info.cfg: frames 10 to 70 at 0.5, so 120 ticks), the special sound 8 plays and
        /// the screen fades to black over 120 frames (EdFadeOut); then the dungeon is left.
        /// </summary>
        private const string EscapeModelPath = "dun/effect/escape";
        private const int EscapeMotionIndex = 0;
        private const int EscapeSoundSpecial = 8;
        private const float EscapeFadeTicks = 120f;

        /// <summary>
        /// The entrance board's sheets (dunenter.img of commenu/dunenter/dunenterN.pak): the board, the floor names, and each dungeon's
        /// background, written as dunframe and the dungeon's number.
        /// </summary>
        private const string EntranceBoardSheetName = "dunenter";
        private const string EntranceFloorNameSheetName = "kaisou";
        private const string EntranceFrameSheetName = "dunframe";
        private static readonly MonsterMotion EscapeMotion;
        private static readonly MonsterMotion ChangeEffectMotion;

        /// <summary>
        /// The model of an item a Steal weapon takes (StealModel): kara0N.mds of maindat.pac, N being the dungeon's number plus 1.
        /// </summary>
        private const string StolenItemModelName = "kara01.mds";
        private const float EventMarkerScale = 0.7f;
        private const float EventMarkerLift = 22f;
        private const float EventMarkerHeightBase = 15f;
        private const float EventMarkerBob = 0.5f;
        private const float EventMarkerPhaseStep = 0.10471976f;

        /// <summary>
        /// The pose of a weapon rising from a large box, by its owner (BtGetTreasureboxBig_Loop): the slingshot, the gun and the ring turn
        /// otherwise and shift along X, and the ring shows twice its size.
        /// </summary>

        /// <summary>
        /// Xiao's stone (CSHOT): 120 ticks of life, a hit record of radius 3 that lasts one tick, left on the map too. Its picture is the cell
        /// of basefx01 numbered by the slingshot's item less 300 (items count weapons from 257), 32 texels square, 4 a row, 1 across.
        /// </summary>
        private const int StoneCellSize = 32;
        private const int StoneCellsPerRow = 4;
        private const float StoneSize = 1f;

        /// <summary>
        /// Osmond's bullet (CSHOT_MACHINGUN): 240 ticks of life, unseen, a hit record of radius 4 that lasts two ticks, none on the map.
        /// </summary>
        private const int FlameCellSize = 128;
        private const float SpriteAlphaScale = 128f;

        /// <summary>
        /// The attack numbers of the hit ids monsters read: Osmond's bullets and flame are his attack 6, Ungaga's spirit his attack 2, Goro's
        /// smash his attack 1; Ruby's shots and Osmond's heavy shot count by their element.
        /// </summary>
        private const int HitIdPerCharacter = 10;

        /// <summary>
        /// Program 100's fade in once the floor's start functions end (_FADE_IN(30)).
        /// </summary>
        private const int StartFadeInTicks = 30;
        private const int WalkInFadeOutTicks = 10;

        /// <summary>
        /// A map character loads the info.cfg of its character file (SetNPC's LoadPackData2), and _SET_MOTION_OBJHDL's flags stop it (1), hold
        /// its motion at the end (2) or start it again (4).
        /// </summary>
        private const string MapNpcConfigName = "info.cfg";

        /// <summary>
        /// The game's story number (_SGET_GAME_INT_FLAG 0) the boss floors' arrival scenes compare with.
        /// </summary>
        private const int StoryIntFlag = 0;

        /// <summary>
        /// _MAP_JUMP(1001) at the end of the ending (s41): MapJump(1000), the ending's save (SAVE_MENU_MODE_ENDING).
        /// </summary>
        private const int EndingSaveMap = 1001;

        /// <summary>
        /// EdLoop's program for a town's door to "dungeon" (Norune's way into the Divine Beast Cave).
        /// </summary>
        private const int DungeonWayProgram = 130;

        /// <summary>
        /// A script header with no program, for a house that has no event.stb.
        /// </summary>
        private const int EmptyScriptSize = 0x20;

        /// <summary>
        /// Matataki's water gate: game flag 20 once the water flows, program 11 that opens it.
        /// </summary>
        private const int MatatakiWaterFlag = 20;
        private const int MatatakiWaterProgram = 11;

        /// <summary>
        /// EdSetBgmVol's hours on the town's clock, and the music's default volume (SndGetDefaultBgmVol, the sequence's own, taken here as
        /// full) with the least that still plays.
        /// </summary>
        private const float TownMusicFadeStart = 3f;
        private const float InteriorAmbientVolume = 0.3f;
        private const float TownMusicSilentStart = 4f;
        private const float TownMusicSilentEnd = 11f;
        private const float DefaultBgmVolume = 128f;
        private const float MinimumBgmVolume = 2f;

        /// <summary>
        /// _GET_OLD_MAPNO after the title's Continue: OldMapNo -1 at boot, plus 1.
        /// </summary>
        private const int TitleOldMapNumber = 0;

        /// <summary>
        /// _GET_OLD_MAPNO in Norune right after the opening: map 400, plus 1. The village's program 128 puts Toan where the party was.
        /// </summary>
        private const int OpeningOldMapNumber = 401;

        /// <summary>
        /// The new game's first map, Norune Village (MapJump(0, -1)), counted from 1, and the dungeon it belongs to.
        /// </summary>
        private const int FirstMapNumber = 1;
        private const int FirstMapDungeon = 0;

        /// <summary>
        /// InitMenuMove's "demon shaft On": once the game is cleared, a world map opened after s30 was visited (40 from 0) marks s50 (60) visited.
        /// </summary>
        private const int WorldMapCastleApproachMap = 40;
        private const int WorldMapDemonShaftMap = 60;
        private const int MapNpcStoppedFlag = 1;
        private const int MapNpcHeldFlag = 2;
        private const int MapNpcRestartFlag = 4;
        private const int ElementFormCount = 5;

        /// <summary>
        /// The range of Xiao's, Ruby's and Osmond's hits (mu 1461-1580): from Toan's feet to the hit, 1.5 times at 20 or less, at 50 or more
        /// (150 - distance) / 100 times, never under half.
        /// </summary>
        private const float CloseRange = 20f;
        private const float FarRange = 50f;
        private const float CloseRangeMultiplier = 1.5f;
        private const float FarRangeScale = 100f;
        private const float FarRangeMinimum = 0.5f;

        /// <summary>
        /// The eye camera opens and closes with R2, which the input helper has no button for: the V key stands in, next to R1's C. L1 and
        /// Cancel close it too. From it Xiao's stones fly at 3.5 (not 5), and Osmond fires from 10 above his feet; the view looks 10 ahead.
        /// </summary>
        private const Keys FirstPersonKey = MenuKeys.R2Key;

        /// <summary>
        /// Select opens the quick change ring; the input helper has no button for it, so the Q key stands in, next to Command 1's A.
        /// </summary>
        private const Keys QuickChangeKey = Keys.Q;

        /// <summary>
        /// Select starts and ends building in a town (ED_MODE_GEORAMA); the input helper has no button for it, so the G key stands in. L2 and
        /// R2 turn the chosen part a quarter, with the menus' keys for them. Triangle, which opens the edit menu, picks the next part found instead.
        /// </summary>
        private const Keys GeoramaKey = Keys.G;
        private const Keys GeoramaTurnLeftKey = MenuKeys.L2Key;
        private const Keys GeoramaTurnRightKey = MenuKeys.R2Key;

        /// <summary>
        /// EditLoop runs a ground's program only once the map has looped more than 10 times (loop_counter).
        /// </summary>
        private const int TownEventDelayTicks = 10;
        private const int StoryEventDelayTicks = 60;

        /// <summary>
        /// The doors (GotoInterior, edit_in's way out): the count going in and out, the open sound at 100, the fade out over 100, the interior
        /// loaded once the count is below 150 and the fade over, the fade in over 64; the camera looks at 14 over the player at the door, 17 over
        /// him from an interior's camera. An interior with no start event runs 128; leaving Brooke's house (i04h04) by its script plays no close
        /// sound.
        /// </summary>
        private const int DoorInTicks = 160;
        private const int DoorOutTicks = 140;
        private const int DoorSoundTicks = 100;
        private const int DoorFadeTicks = 100;
        private const int DoorLoadTicks = 150;
        private const int DoorFadeInTicks = 64;
        private const float DoorCameraLift = 14f;
        private const float InteriorCameraLift = 17f;

        /// <summary>
        /// VillagerCollision: the ray that looks for the ground under an event's character starts 20 above its feet and goes 1000 down.
        /// </summary>
        private const float EventGroundLift = 20f;
        private const float EventGroundDepth = 1000f;
        private const string SilentExitInterior = "i04h04";
        private const int TownStartProgram = 128;
        private const int TalkProgram = 256;
        private const int PeriodProgram = 132;
        private const int WorkFlagCount = 32;

        /// <summary>
        /// NowTime's step a tick while the player walks in town (EditLoop), on the 12 steps of the town clock.
        /// </summary>
        private const float TownClockStep = 0.0011133334f;
        private const float TownClockLoop = 12f;
        private const string VillagerFolder = "/chara/";
        private const string VillagerExtension = ".chr";
        private const string VillagerConfigExtension = ".cfg";

        /// <summary>
        /// EdDrawSysCursor's villager marks (gedit/system/esys.pak): cursor01 over the villager Toan can talk to, 2 above its body height, with
        /// its name 70 pixels over that point; cursor02, 2.5 times its size, over each villager too far to be drawn, outside the houses, rising
        /// from 2.5 to 0 by 0.1 a tick and again.
        /// </summary>
        private const string VillagerMarkPackPath = "gedit/system/esys.pak";
        private const string TalkMarkModelName = "cursor01.mds";

        /// <summary>
        /// The town's treasure box (TreasureCursor) and the one that opens (TreasureCursorOpen), of the villager marks' pack.
        /// </summary>
        private const string TownBoxModelName = "ibox_0.mds";
        private const string TownOpenBoxModelName = "ibox_1.mds";

        /// <summary>
        /// CSaveData's map flags (GetMapInitFlag and GetMapFlag), kept with the game's flags past all of the game's own: for each map, the
        /// flags it knows, then the flags set.
        /// </summary>
        private const int FirstMapFlagNumber = 100000;
        private const int MapFlagNumbersPerMap = 2000;
        private const int SetMapFlagShift = 1000;

        /// <summary>
        /// The Treant's clearing before (gedit/s33) and after the flood (s13) shares its five boxes' flags (EdGetMapFlag).
        /// </summary>
        private const int TreantFloodedMap = 13;
        private const int TreantDryMap = 33;
        private const int TreantFirstBoxFlag = 360;
        private const int TreantLastBoxFlag = 364;

        /// <summary>
        /// The dungeons whose floors the towns' boxes wait for.
        /// </summary>
        private const int TownBoxDungeonCount = 5;
        private const string FarMarkModelName = "cursor02.mds";
        private const float VillagerMarkLift = 2f;
        private const float FarMarkScale = 2.5f;
        private const float FarMarkBobStart = 2.5f;
        private const float FarMarkBobStep = 0.1f;
        private const int VillagerNameRise = 70;
        private const float BalloonPointHeight = 0.85f;
        private const float ScreenPointLimit = 4096f;

        /// <summary>
        /// ShopNoInput: shop numbers from 100 on are the storage shops.
        /// </summary>
        private const int ItemShopNumberLimit = 100;

        /// <summary>
        /// The buttons pressed for a town tick, kept from the frame to its first tick.
        /// </summary>
        private const int TownPadConfirm = 0x1;
        private const int TownPadDelete = 0x2;
        private const int TownPadMenu = 0x4;

        /// <summary>
        /// The world map's targets: the dungeons' maps start at 200 (MapJump), and Matataki (map 1) always counts as visited there.
        /// </summary>
        private const int WorldMapDungeonMaps = 200;
        private const int WorldMapMatatakiMap = 1;
        private const int TownPadCancel = 0x8;
        private const int TownPadSelect = 0x10;
        private const int TownPadUp = 0x20;
        private const int TownPadDown = 0x40;
        private const int TownPadLeft = 0x80;
        private const int TownPadRight = 0x100;
        private const int TownPadTurnLeft = 0x200;
        private const int TownPadTurnRight = 0x400;

        /// <summary>
        /// SQUARE: a town's program takes an item with it (the Cave Key at the cave's door), and building takes the part under the cursor away.
        /// </summary>
        private const int TownPadItem = 0x800;

        /// <summary>
        /// CPartsCursor's pieces (gedit/e01/mds/e01a03_0 to e01a05_0, which Muska Racka's mds.pak holds too): a corner, an edge and the middle,
        /// a quarter cell each, 5 above the ground and dim (ambient 60, no lights) where the part cannot go; the chosen part floats 50 above the
        /// cursor, easing an eighth of the way a tick.
        /// </summary>
        private static readonly string[] ArrayCursorPieceName = { "e01a03_0.mds", "e01a04_0.mds", "e01a05_0.mds" };
        private const int CursorCornerPiece = 0;
        private const int CursorEdgePiece = 1;
        private const int CursorMiddlePiece = 2;
        private const float CursorLift = 5f;
        private const float PreviewLift = 50f;
        private const float PreviewEase = 8f;
        private const float PreviewSnap = 1f;
        private const float BlockedCursorAmbient = 60f;

        /// <summary>
        /// GAME_TASK_DEAD_CHANGE_CHARA: once the knocked out motion has played, DeadMes ("X is nearly destroyed.") shows after 0x3C frames
        /// (DeadKeyStartWait) for 0x168; the cross or the circle opens the ring on its prompt. GAME_TASK_EXIT_FADE_START darkens the screen by
        /// 8 a frame when the party leaves from the prompt (SetDead keeps half the money).
        /// </summary>
        private const int FallenMessageWait = 0x3C;

        /// <summary>
        /// EditInit after GAME_MODE_OPENING: the music of the village the Dark Genie left.
        /// </summary>
        private const int AfterOpeningMusic = 0;
        private const int FallenMessageTicks = 0x168;
        private const string FallenMessageEnd = " is\nnearly destroyed.";
        private const string AllFallenMessageEnd = " & allies\nare nearly dead.";
        private const float ExitFadeStep = 8f;
        private const float FirstPersonLookReach = 10f;

        /// <summary>
        /// The cell of c05w_h the flame shows by its element: fire, ice, thunder, wind, holy, then none.
        /// </summary>
        private static readonly Point[] ArrayFlameCell;

        /// <summary>
        /// The players, those who play now, and the one the game works for at the moment.
        /// </summary>
        private readonly DungeonSeat FirstSeat;
        private DungeonSeat SecondSeat;
        private readonly List<DungeonSeat> ListSeat;
        private DungeonSeat ActiveSeat;

        /// <summary>
        /// The camera of the player whose picture is drawn while another one's character is, or null.
        /// </summary>
        private DungeonCamera ViewCamera;

        /// <summary>
        /// The player the scene of the moment is about.
        /// </summary>
        private DungeonSeat EventSeat;

        /// <summary>
        /// A second player holds a pad, waiting or playing, how long it has held Start, and whether the one that asks to join was already held.
        /// </summary>
        private bool IsSecondPlayerIn;
        private double SecondStartSeconds;
        private bool IsStartHeld;

        /// <summary>
        /// The picture of each player's half.
        /// </summary>
        private readonly RenderTarget2D[] ArraySeatTarget;

        /// <summary>
        /// The sounds and the music wait for the second player's part of the tick; what the towns do once a tick was done.
        /// </summary>
        private bool AreSoundsHeld;
        private bool IsTownStepped;
        private bool IsTownWalked;

        /// <summary>
        /// The dungeons the entrance board offers, what the session keeps of each (deepest floor, kills), the board, and the dungeon the
        /// player is in with the key its current floor's gate takes.
        /// </summary>
        private readonly List<DungeonFloorSetup> ListDungeonSetup;
        private readonly List<DungeonRecord> ListDungeonRecord;
        private DungeonEntranceMenu EntranceMenu;
        private DungeonFloorSetup FloorSetup;
        private int DungeonIndex;
        private int FloorGateKeyItem;

        /// <summary>
        /// SetGateKeyStack: the gate keys monsters of the floor dropped already; each falls once.
        /// </summary>
        private readonly List<string> ListDroppedGateKeyName;
        private readonly Random GameRandom;

        /// <summary>
        /// The draws' own randoms (a shaking shot's offset), apart from the game's so that drawing more or less often changes nothing it does.
        /// </summary>
        private readonly Random DrawRandom;

        /// <summary>
        /// EdWind: the wind outdoors, on the player's cloths and the events'.
        /// </summary>
        private readonly DungeonWind TownWind;

        /// <summary>
        /// EdThunderEffect on Dark Heaven Castle's maps.
        /// </summary>
        private readonly DungeonThunder Thunder;

        /// <summary>
        /// GameClearFlag: the card's clear word (BrightSkySaveFile.ReadGameClear) as the screen and the Continue board read it, ORed with the
        /// ending's; never cleared in a session.
        /// </summary>
        private bool IsGameCleared;
        private readonly HashSet<string> SetShownCard;

        /// <summary>
        /// New game plus: what the party starts with, from ReadKeptParty; empty for an ordinary game.
        /// </summary>
        private readonly byte[] ArrayStartParty;

        /// <summary>
        /// The ending's save board (SAVE_MENU_MODE_ENDING): its save writes the clear word alone, no game file.
        /// </summary>
        private bool IsEndingSave;
        private readonly List<string> ListLoadError;
        private readonly List<DungeonMonster> ListMonster;
        private readonly MonsterViewLevel ViewLevel;
        private readonly List<DungeonDrop> ListDrop;

        /// <summary>
        /// The powers of the weapons (WeaponPowerContext's messages are shown as the floor's).
        /// </summary>
        private WeaponPowers Powers;
        private readonly VillagerQuests Quests;
        private readonly AllyTalks Allies;

        /// <summary>
        /// The member chosen to walk in the towns. Toan takes his place back while a scene of the story runs.
        /// </summary>
        private int TownMember;

        /// <summary>
        /// A champion waits on the floor and the player has not been told yet.
        /// </summary>
        private bool IsChampionAnnounced;

        /// <summary>
        /// The game saves itself as soon as the player is free, then says so for a while.
        /// </summary>
        private bool IsAutoSaveDue;
        private int AutoSaveTicksLeft;
        private readonly List<Attachment> ListAttachment;
        private readonly Dictionary<string, Item> DicItemByName;
        private readonly ItemPack Pack;
        private readonly Dictionary<string, CharacterModel> DicModelByPath;
        private readonly Dictionary<string, DungeonMapNpcTextures> DicMapNpcTexturesByPath;

        /// <summary>
        /// The texture animations of the towns' main character (CharaTexAnimeData): Toan blinks as he walks. Null when the import has no such cfg.
        /// </summary>
        private DungeonEventTextures PlayerTextures;
        private readonly Dictionary<string, ShadowMesh> DicShadowMeshByPath;

        /// <summary>
        /// The pictures of each monster kind's pack its texture animations read and draw on, by picture name, by model path.
        /// </summary>
        private readonly Dictionary<string, Dictionary<string, MonsterPicture>> DicMonsterPicturesByPath;
        private readonly Dictionary<string, Animated3DModel> DicFloorModelByPath;

        /// <summary>
        /// The texture scrolls of the part models in DicFloorModelByPath (the flowing water), stepped every tick.
        /// </summary>
        private readonly DungeonMapTextures MapTextures;
        private readonly Dictionary<string, Monster> DicMonsterByPath;
        private readonly Dictionary<string, MonsterScript> DicScriptByPath;
        private readonly List<string> ListScriptWarning;
        private readonly Dictionary<int, DungeonShotEffect> DicShotEffectByNumber;
        private DungeonPartyMember[] ArrayMember;
        private readonly List<DungeonShotHit> ListShotHit;
        private readonly List<DungeonBlast> ListBlast;
        private readonly List<ThrownItem> ListThrownItem;
        private readonly List<ItemHit> ListItemHit;
        private readonly DungeonPellets Pellets;
        private readonly DungeonRunDust RunDust;

        /// <summary>
        /// The pictures of the towns' chimney smoke and waterfall spray.
        /// </summary>
        private Texture2D SmokeSheet;
        private Texture2D SpraySheet;
        private readonly List<ItemBurst> ListItemBurst;
        private DungeonTreasureBoxes Boxes;
        private DungeonAtlaBalls AtlaBalls;
        private readonly DungeonTrapCircles TrapCircles;
        private readonly Dictionary<int, WeaponStock> DicWeaponStockByOwner;

        private AlphaTestEffect ModelEffect;
        private MarkerMesh Marker;
        private BillboardSprite Billboard;
        private WeaponTrailMesh TrailMesh;
        private DungeonFireEffect FireEffect;
        private DungeonHeatShimmer HeatShimmer;
        private Texture2D LensFlareSheet;

        /// <summary>
        /// The town's day banner (_DRAW_DAY) and its picture; the adventure's days (SaveData's day), one more each time the town's clock
        /// reaches morning (AddNowTime past 8.5).
        /// </summary>
        private readonly DungeonDayBanner DayBanner;
        private Texture2D DayBannerSheet;
        private Texture2D TownClockSheet;
        private Texture2D NamePlateSheet;
        private Texture2D BuildCursorSheet;
        private int TownDay;

        /// <summary>
        /// CDngStatusData::party_size, which the scripts read and set (_SGET_PARTY_NUM, _SSET_PARTY_NUM).
        /// </summary>
        private int StoryPartyCount;

        /// <summary>
        /// Fishing in the towns, and what the save keeps of it.
        /// </summary>
        private FishingGame Fishing;
        private FishingRecords FishingRecords;
        private const float NewDayClock = 8.5f;
        private const int DayLimit = 9998;

        /// <summary>
        /// TecGetMes's names (system message 500 + technique): Toan's Windmill Slash.
        /// </summary>
        private static readonly string[] ArrayTechniqueName = { "Windmill Slash" };

        /// <summary>
        /// The picture of the King's Curse's spirit's swarm (DungeonBeeSwarm), loaded with the first swarm.
        /// </summary>
        private Texture2D BeeSheet;
        private DungeonShadows Shadows;

        /// <summary>
        /// Farther than any part of a town stands from the camera.
        /// </summary>
        private const float MapShadowReach = 100000f;
        private DungeonSoundPlayer SoundPlayer;
        private DungeonMusic Music;
        private DungeonMusicPlayer MusicPlayer;
        private DungeonDefinition Dungeon;
        private MonsterScriptContext MonsterContext;
        private BrightSkyInterface Interface;
        private DungeonMiniMap MiniMap;

        /// <summary>
        /// The other side of the tram: the floor's back floor while the player is on the floor, the floor while on its back floor, null when
        /// the floor has none.
        /// </summary>
        private DungeonFloorState OtherFloorState;

        /// <summary>
        /// The dungeon's mini map tiles (the MINIMAP_IMG of its floor cfg), null on a fixed floor or when the sheet is missing.
        /// </summary>
        private Texture2D MiniMapSheet;
        private readonly List<GeoramaGround> ListTownBoard;
        private int LoadedSoundSet;
        private readonly ItemAging Aging;
        private bool IsExitFading;
        private GameTime LastGameTime;
        private double TickTimeLeft;
        private int FloorNumber;
        private bool IsDungeonCleared;
        private DungeonLimitZone.LimitZones LimitZone;
        private DungeonFloorTitle FloorTitle;
        private Texture2D FloorTitleSheet;
        private Texture2D DropSheet;
        private float SpinTime;
        private DungeonBoxScene BoxScene;
        private DungeonAtlaScene AtlaScene;
        private DungeonKeyScene KeyScene;
        private CharacterModel AtlaBallModel;
        private CharacterModel EventMarkerModel;
        private CharacterModel CursorModel;
        private CharacterModel StolenItemModel;
        private CharacterModel EscapeModel;
        private CharacterModel ChangeEffectModel;
        private CharacterModel WaterSplashModel;
        private bool IsEscaping;
        private float EscapeFrame;
        private float EscapeFade;

        private float EventMarkerPhase;

        /// <summary>
        /// BtEquipMap and BtEquipMasuisyou: the floor's Map and Magical Crystal were taken from their boxes.
        /// </summary>
        private bool HasMap;
        private bool HasMagicalCrystal;

        private int EventBlockTicks;

        /// <summary>
        /// The fixed map of the floor when it is an interlude floor (FloorSetup.ListInterludeMap), else null.
        /// </summary>
        private DungeonInterludeFloor InterludeMap;

        /// <summary>
        /// The element Ruby's doors of the floor's map wait for (BtRubyDoorKey): TEIGIAnalyz draws it, 0 to 4, as a map's cfg loads, so it stays
        /// while the next floors use the same map; RubyElementConfigPath is the cfg it was drawn for, empty once entering a dungeon clears the
        /// cache (BtMapJumpCashClear).
        /// </summary>
        private int RubyElement;
        private string RubyElementConfigPath;

        /// <summary>
        /// What the floor's start still has to run, one after the other as each ends: the functions program 100 calls (the Shipwreck's door reset
        /// and crane ride), then an interlude's scene or the boss floor's start program.
        /// </summary>
        private readonly List<int> ListPendingStartFunction;
        private int PendingStartProgram;

        /// <summary>
        /// Program 100 fades the floor in (_FADE_IN(30)) after its start functions, unless it runs a scene, which fades in itself.
        /// </summary>
        private bool IsStartFadeInPending;

        /// <summary>
        /// The scene the floor's start plays after its functions (DungeonStartScene), or null; and whether the floor's play still has to begin
        /// after what the start runs (program 100's _GO_DUNGEON).
        /// </summary>
        private DungeonStartScene PendingStartScene;
        private bool IsFloorPlayPending;

        /// <summary>
        /// Whether the floor's start walks in from the stairs (DungeonFloorSetup.HasStairWalkIn), and whether the fade out between it and a
        /// start scene runs.
        /// </summary>
        private bool IsWalkInPlayed;
        private bool IsWalkInFadingOut;

        /// <summary>
        /// The game's story flags the scripts set (_SSET_GAME_FLAG), such as 111 once the Killer Snake is beaten.
        /// </summary>
        private readonly List<int> ListGameFlag;

        /// <summary>
        /// The game's story numbers the scripts set (_SSET_GAME_INT_FLAG), such as number 0 at 300 once the Ice Queen is beaten.
        /// </summary>
        private readonly Dictionary<int, int> DicGameIntFlag;

        /// <summary>
        /// On a town map the player walks: the building mode, the cursor's pieces, where the chosen part floats, the ticks since the map came
        /// up, the buttons for the next tick, whether a program asked for the "!" this tick, the georama state the floor shows, and the map the
        /// player came from (_GET_OLD_MAPNO).
        /// </summary>
        private readonly GeoramaEditor GeoramaEdit;
        private readonly CharacterModel[] ArrayCursorPieceModel;
        private Vector3 GeoramaPreviewPosition;
        private int ShownGeoramaRevision;
        private int OldMapNumber;

        private readonly int[] ArrayWorkFlag;
        private readonly DungeonMessageWindowSetting[] ArrayTownWindowSetting;
        private byte[] ArrayLegendMessage;
        private int TownPeriod;

        private readonly ItemStorage Storage;
        private byte[] ArrayShopMenuMessage;
        private byte[] ArrayShopKeeperMessage;

        /// <summary>
        /// The georama edit menu and its messages (the menu's allmenu.mes, the Atla board's atrames.bin, the part names' SystemMes).
        /// </summary>
        private GeoramaEditMenu EditMenu;
        private byte[] ArrayEditMenuMessage;
        private byte[] ArrayAtlaMessage;
        private byte[] ArraySystemMessage;

        /// <summary>
        /// The town's own help messages (editsys.bin), the building mode's among them.
        /// </summary>
        private byte[] ArrayEditHelpMessage;

        /// <summary>
        /// Each town's georama as the save keeps it between visits (EditSave / EditLoad), by its number, made at the first visit or the first Atla
        /// taken for it.
        /// </summary>
        private readonly Dictionary<int, GeoramaTownSave> DicTownSave;

        /// <summary>
        /// The developer's start (main mode 7 with gdata0.edt) instead of a new game's empty town: a town seen for the first time has its first 22
        /// parts found and whole, laid out as the developer's layout. For tests.
        /// </summary>
        public bool IsDeveloperTownStart;

        /// <summary>
        /// The save board of Continue (SAVE_MENU_MODE_LOAD), the play time (play_time, counted in seconds, shown in frames), the times the
        /// dungeons were entered from the board (quest_dungeon_total), and where a loaded save resumes: its town map and time of day.
        /// </summary>
        private SaveBoardMenu LoadBoard;

        /// <summary>
        /// VisitMap: the game's map numbers (from 0) of the scene maps entered, which the world map marks and picks its region from.
        /// </summary>
        private readonly HashSet<int> SetVisitedMap;

        /// <summary>
        /// The Options screen's settings, read at start and written when the screen closes.
        /// </summary>
        private readonly BrightSkyOptions Options;
        private double PlaySeconds;
        private int DungeonEntryCount;
        private int ResumeMapNumber;

        /// <summary>
        /// CSaveData's now_time: the towns' time, kept from one map to the next; a map whose time stands still leaves it as it was.
        /// </summary>
        private float TownTime;
        private CharacterModel TalkMarkModel;
        private CharacterModel TownBoxModel;
        private CharacterModel TownOpenBoxModel;
        private readonly DungeonTownBoxOpening TownBoxOpening;
        private CharacterModel FarMarkModel;
        private float FarMarkBob;
        private byte[] ArrayNameMessage;

        /// <summary>
        /// The event battle's sheets (img/ebat.pak), loaded with the first battle.
        /// </summary>
        private Texture2D EventBattleButtonSheet;
        private Texture2D EventBattleWordSheet;
        private bool IsEventBattleSheetLoaded;

        /// <summary>
        /// The sheets the event script's sprites name (_SP_SET_TEX), each loaded the first time a sprite shows it; null for a missing one.
        /// </summary>
        private readonly Dictionary<string, Texture2D> DicEventSpriteSheet;

        /// <summary>
        /// The monsters of the floor in its list's order (BtLoadMonstor), which _SET_MONSTOR_ID numbers.
        /// </summary>
        private readonly List<Monster> ListFloorMonster;

        /// <summary>
        /// The window _ITEM_USE_WINDOW opens on the bag (eventmnu of eventmnu2.pak), and the serial of the player's script motion shown.
        /// </summary>
        private EventItemWindow EventItemWindow;

        /// <summary>
        /// The window _OPEN_ESCAPE_WINDOW opens at a floor's way out, over each dungeon's town picture (commenu/d0No.img, the town's number
        /// one past the dungeon's).
        /// </summary>
        private DungeonExitWindow ExitWindow;
        private const string ExitTownSheetStart = "d0";
        private const string ExitTownSheetEnd = "o";

        private const string EventItemBoardSheetName = "eventmnu";

        /// <summary>
        /// The storybook, the name board and the opening of a new game while they play, else null; and whether the screen starts with them.
        /// </summary>
        private NewGameStory Story;
        private bool IsNewGameWanted;

        /// <summary>
        /// The game's title while it is shown, over the entrance board, else null.
        /// </summary>
        private TitleScreen Title;

        /// <summary>
        /// The movie the title shows when left alone, while it plays, else null.
        /// </summary>
        private AttractPlayer Attract;

        /// <summary>
        /// The name board _NAME_REGISTRY opens in a town as a character joins.
        /// </summary>
        private AllyNaming AllyNaming;

        /// <summary>
        /// The scene of the scene editor shown in place of the running program's own, which waits until it is over.
        /// </summary>
        private EditedScene EditedScene;

        /// <summary>
        /// Whether a game was started or loaded here: a new game then needs a screen of its own, with nothing of this one.
        /// </summary>
        private bool IsGameStarted;

        /// <summary>
        /// The music the town was entered with, NoMusic for an event's silence (now_bgm_no), and whether the opening has just ended, after which Norune
        /// plays another music than its own until it is left.
        /// </summary>
        private int TownMusic;
        private bool IsOpeningOver;

        /// <summary>
        /// What the program that asks for a map jump said of the music (DungeonEventScript.IsJumpMusicKept), and whether the scene between two floors
        /// leaves the party's HP as it is (_NO_STATUS_RECOVER).
        /// </summary>
        private bool IsMusicKeptOnJump;
        private bool IsFloorMusicHeld;
        private bool IsLifeKept;

        /// <summary>
        /// The blur of what is far in a town.
        /// </summary>
        private TownDepthBlur DepthBlur;

        static BrightSkyScreen()
        {
            TrapBombOffset = new Vector3(0f, 16f, -3f);
            TrapHitOffset = new Vector3(0f, 16f, 0f);
            EscapeMotion = new MonsterMotion(10, 70, 0.5f);
            ChangeEffectMotion = new MonsterMotion(1, 15, 0.26f);
            ArrayFlameCell = new Point[] { new Point(0, 1), new Point(1, 1), new Point(1, 0), new Point(0, 0), new Point(2, 1), new Point(0, 1) };
        }

        public BrightSkyScreen()
        {
            FirstSeat = new DungeonSeat(true);
            FirstSeat.Place = new DungeonPlace(null);
            ActiveSeat = FirstSeat;
            SecondSeat = null;
            ListSeat = new List<DungeonSeat>();
            ListSeat.Add(FirstSeat);
            ViewCamera = null;
            EventSeat = FirstSeat;
            IsSecondPlayerIn = false;
            SecondStartSeconds = 0;
            IsStartHeld = false;
            ArraySeatTarget = new RenderTarget2D[SeatCount];
            AreSoundsHeld = false;
            IsTownStepped = false;
            IsTownWalked = false;
            GameRandom = new Random();
            ListDungeonSetup = DungeonFloorSetup.CreateDungeons();
            ListDungeonRecord = new List<DungeonRecord>();
            foreach (DungeonFloorSetup ActiveSetup in ListDungeonSetup)
            {
                ActiveSetup.DrawRandomZones(GameRandom);
                ListDungeonRecord.Add(new DungeonRecord(DungeonEntranceMenu.GetMaximumFloor(ActiveSetup)));
            }

            DicTownSave = new Dictionary<int, GeoramaTownSave>();
            ListTownBoard = new List<GeoramaGround>();
            IsDeveloperTownStart = false;
            Options = new BrightSkyOptions();
            SetVisitedMap = new HashSet<int>();
            PlaySeconds = 0;
            DungeonEntryCount = 0;
            TownDay = 0;
            StoryPartyCount = 1;
            FishingRecords = new FishingRecords();
            ResumeMapNumber = 0;
            TownTime = 0f;
            DungeonIndex = 0;
            FloorSetup = ListDungeonSetup[DungeonIndex];
            FloorGateKeyItem = 0;
            ListDroppedGateKeyName = new List<string>();
            EntranceMenu = null;
            DrawRandom = new Random();
            TownWind = new DungeonWind(DrawRandom);
            Thunder = new DungeonThunder();
            IsGameCleared = BrightSkySaveFile.ReadGameClear();
            IsEndingSave = false;
            ListLoadError = new List<string>();
            ListMonster = new List<DungeonMonster>();
            ListFloorMonster = new List<Monster>();
            DicEventSpriteSheet = new Dictionary<string, Texture2D>();
            ViewLevel = new MonsterViewLevel();
            ListDrop = new List<DungeonDrop>();
            ListGameFlag = new List<int>();
            DicGameIntFlag = new Dictionary<int, int>();
            Quests = new VillagerQuests(DicGameIntFlag);
            Allies = new AllyTalks();
            TownMember = FirstMember;
            ListAttachment = new List<Attachment>();
            DicItemByName = new Dictionary<string, Item>();
            Pack = new ItemPack();
            Aging = new ItemAging(Pack);
            DicModelByPath = new Dictionary<string, CharacterModel>();
            DicMapNpcTexturesByPath = new Dictionary<string, DungeonMapNpcTextures>();
            PlayerTextures = null;
            DicShadowMeshByPath = new Dictionary<string, ShadowMesh>();
            DicMonsterPicturesByPath = new Dictionary<string, Dictionary<string, MonsterPicture>>();
            DicFloorModelByPath = new Dictionary<string, Animated3DModel>();
            MapTextures = new DungeonMapTextures();
            DicMonsterByPath = new Dictionary<string, Monster>();
            DicScriptByPath = new Dictionary<string, MonsterScript>();
            ListScriptWarning = new List<string>();
            DicShotEffectByNumber = new Dictionary<int, DungeonShotEffect>();
            ArrayMember = new DungeonPartyMember[0];
            ListShotHit = new List<DungeonShotHit>();
            ListPendingStartFunction = new List<int>();
            PendingStartProgram = DungeonInterludeFloor.NoProgram;
            IsStartFadeInPending = false;
            PendingStartScene = null;
            IsFloorPlayPending = false;
            RubyElement = 0;
            RubyElementConfigPath = string.Empty;
            ListBlast = new List<DungeonBlast>();
            ListThrownItem = new List<ThrownItem>();
            ListItemHit = new List<ItemHit>();
            Pellets = new DungeonPellets();
            RunDust = new DungeonRunDust();
            ListItemBurst = new List<ItemBurst>();
            Boxes = new DungeonTreasureBoxes();
            AtlaBalls = new DungeonAtlaBalls();
            TrapCircles = new DungeonTrapCircles();
            GeoramaEdit = new GeoramaEditor();
            ArrayCursorPieceModel = new CharacterModel[ArrayCursorPieceName.Length];
            GeoramaPreviewPosition = Vector3.Zero;
            ShownGeoramaRevision = 0;
            OldMapNumber = 0;
            ArrayWorkFlag = new int[WorkFlagCount];
            ArrayTownWindowSetting = DungeonMessageWindowSetting.CreateTownWindows();
            ArrayLegendMessage = null;
            TownPeriod = DungeonPartSet.DayPeriod;
            EditMenu = null;
            ArrayEditMenuMessage = null;
            ArrayAtlaMessage = null;
            ArraySystemMessage = null;
            ArrayEditHelpMessage = null;
            Storage = new ItemStorage();
            DayBanner = new DungeonDayBanner();
            ArrayShopMenuMessage = null;
            ArrayShopKeeperMessage = null;
            TalkMarkModel = null;
            TownBoxModel = null;
            TownOpenBoxModel = null;
            TownBoxOpening = new DungeonTownBoxOpening();
            FarMarkModel = null;
            FarMarkBob = FarMarkBobStart;
            ArrayNameMessage = null;
            OtherFloorState = null;
            DicWeaponStockByOwner = new Dictionary<int, WeaponStock>();

            LastGameTime = new GameTime();
            Story = null;
            Title = null;
            Attract = null;
            ArrayStartParty = new byte[0];
            SetShownCard = new HashSet<string>();
            IsNewGameWanted = false;
            IsGameStarted = false;
            TownMusic = DungeonMusic.NoMusic;
            IsOpeningOver = false;
            IsMusicKeptOnJump = false;
            IsFloorMusicHeld = false;
            IsLifeKept = false;
            DepthBlur = null;
        }

        /// <summary>
        /// The screen that takes the place of one already played on: it opens on the storybook. The clear flag outlives the new game.
        /// </summary>
        private BrightSkyScreen(bool IsGameCleared, byte[] ArrayStartParty)
            : this()
        {
            this.ArrayStartParty = ArrayStartParty;
            this.IsGameCleared = IsGameCleared;
            IsNewGameWanted = true;
        }

        #region Active seat

        private DungeonStolenItems StolenItems
        {
            get
            {
                return ActiveSeat.StolenItems;
            }
        }

        private PlayerPad Pad
        {
            get
            {
                return ActiveSeat.Pad;
            }
        }

        private int TownPadBits
        {
            get
            {
                return ActiveSeat.TownPadBits;
            }

            set
            {
                ActiveSeat.TownPadBits = value;
            }
        }

        private int ShopPadBits
        {
            get
            {
                return ActiveSeat.ShopPadBits;
            }

            set
            {
                ActiveSeat.ShopPadBits = value;
            }
        }

        private int EventPadDownBits
        {
            get
            {
                return ActiveSeat.EventPadDownBits;
            }

            set
            {
                ActiveSeat.EventPadDownBits = value;
            }
        }

        private int CurrentMember
        {
            get
            {
                return ActiveSeat.CurrentMember;
            }

            set
            {
                ActiveSeat.CurrentMember = value;
            }
        }

        private DungeonPlayer Player
        {
            get
            {
                return ActiveSeat.Player;
            }

            set
            {
                ActiveSeat.Player = value;
            }
        }

        private PlayerCharacter Character
        {
            get
            {
                return ActiveSeat.Character;
            }

            set
            {
                ActiveSeat.Character = value;
            }
        }

        private CharacterModel PlayerModel
        {
            get
            {
                return ActiveSeat.PlayerModel;
            }

            set
            {
                ActiveSeat.PlayerModel = value;
            }
        }

        private CharacterModel PlayerHandModel
        {
            get
            {
                return ActiveSeat.PlayerHandModel;
            }

            set
            {
                ActiveSeat.PlayerHandModel = value;
            }
        }

        private CharacterModel PlayerShadowModel
        {
            get
            {
                return ActiveSeat.PlayerShadowModel;
            }

            set
            {
                ActiveSeat.PlayerShadowModel = value;
            }
        }

        private ShadowMesh PlayerShadowMesh
        {
            get
            {
                return ActiveSeat.PlayerShadowMesh;
            }

            set
            {
                ActiveSeat.PlayerShadowMesh = value;
            }
        }

        private Weapon StartingWeapon
        {
            get
            {
                return ActiveSeat.StartingWeapon;
            }

            set
            {
                ActiveSeat.StartingWeapon = value;
            }
        }

        private Weapon BrokenWeapon
        {
            get
            {
                return ActiveSeat.BrokenWeapon;
            }

            set
            {
                ActiveSeat.BrokenWeapon = value;
            }
        }

        private List<DungeonShotEffect> ListPlayerShotEffect
        {
            get
            {
                return ActiveSeat.ListPlayerShotEffect;
            }

            set
            {
                ActiveSeat.ListPlayerShotEffect = value;
            }
        }

        private string HeldWeaponModelName
        {
            get
            {
                return ActiveSeat.HeldWeaponModelName;
            }

            set
            {
                ActiveSeat.HeldWeaponModelName = value;
            }
        }

        private CharacterModel HeldWeaponModel
        {
            get
            {
                return ActiveSeat.HeldWeaponModel;
            }

            set
            {
                ActiveSeat.HeldWeaponModel = value;
            }
        }

        private DungeonFloor ClothFloor
        {
            get
            {
                return ActiveSeat.ClothFloor;
            }

            set
            {
                ActiveSeat.ClothFloor = value;
            }
        }

        private DungeonCamera Camera
        {
            get
            {
                if (ViewCamera != null)
                {
                    return ViewCamera;
                }

                return ActiveSeat.Camera;
            }

            set
            {
                ActiveSeat.Camera = value;
            }
        }

        private DungeonLockOn LockOn
        {
            get
            {
                return ActiveSeat.LockOn;
            }
        }

        private DungeonHealingWater HealingWater
        {
            get
            {
                return ActiveSeat.HealingWater;
            }
        }

        private DungeonFlameBar FlameBar
        {
            get
            {
                return ActiveSeat.FlameBar;
            }
        }

        private DungeonWeaponTrail WeaponTrail
        {
            get
            {
                return ActiveSeat.WeaponTrail;
            }
        }

        private DungeonShot ChargeOrb
        {
            get
            {
                return ActiveSeat.ChargeOrb;
            }

            set
            {
                ActiveSeat.ChargeOrb = value;
            }
        }

        private DungeonHud Hud
        {
            get
            {
                return ActiveSeat.Hud;
            }

            set
            {
                ActiveSeat.Hud = value;
            }
        }

        private ItemMenu Menu
        {
            get
            {
                return ActiveSeat.Menu;
            }

            set
            {
                ActiveSeat.Menu = value;
            }
        }

        private DungeonMenu MenuBar
        {
            get
            {
                return ActiveSeat.MenuBar;
            }

            set
            {
                ActiveSeat.MenuBar = value;
            }
        }

        private WeaponMenu WeaponPage
        {
            get
            {
                return ActiveSeat.WeaponPage;
            }

            set
            {
                ActiveSeat.WeaponPage = value;
            }
        }

        private QuickChangeRing ChangeRing
        {
            get
            {
                return ActiveSeat.ChangeRing;
            }

            set
            {
                ActiveSeat.ChangeRing = value;
            }
        }

        private OptionMenu OptionPage
        {
            get
            {
                return ActiveSeat.OptionPage;
            }

            set
            {
                ActiveSeat.OptionPage = value;
            }
        }

        private DungeonDrop RefusedDrop
        {
            get
            {
                return ActiveSeat.RefusedDrop;
            }

            set
            {
                ActiveSeat.RefusedDrop = value;
            }
        }

        private Item ThrowingItem
        {
            get
            {
                return ActiveSeat.ThrowingItem;
            }

            set
            {
                ActiveSeat.ThrowingItem = value;
            }
        }

        private int ThrowingSlot
        {
            get
            {
                return ActiveSeat.ThrowingSlot;
            }

            set
            {
                ActiveSeat.ThrowingSlot = value;
            }
        }

        private Item DrinkingItem
        {
            get
            {
                return ActiveSeat.DrinkingItem;
            }

            set
            {
                ActiveSeat.DrinkingItem = value;
            }
        }

        private int DrinkingSlot
        {
            get
            {
                return ActiveSeat.DrinkingSlot;
            }

            set
            {
                ActiveSeat.DrinkingSlot = value;
            }
        }

        private int SelectedQuickSlot
        {
            get
            {
                return ActiveSeat.SelectedQuickSlot;
            }

            set
            {
                ActiveSeat.SelectedQuickSlot = value;
            }
        }

        private int FallenKeyTicks
        {
            get
            {
                return ActiveSeat.FallenKeyTicks;
            }

            set
            {
                ActiveSeat.FallenKeyTicks = value;
            }
        }

        private int FallenWaitTicks
        {
            get
            {
                return ActiveSeat.FallenWaitTicks;
            }

            set
            {
                ActiveSeat.FallenWaitTicks = value;
            }
        }

        private string Message
        {
            get
            {
                return ActiveSeat.Message;
            }

            set
            {
                ActiveSeat.Message = value;
            }
        }

        private int MessageTicksLeft
        {
            get
            {
                return ActiveSeat.MessageTicksLeft;
            }

            set
            {
                ActiveSeat.MessageTicksLeft = value;
            }
        }

        private bool IsMessageKeyed
        {
            get
            {
                return ActiveSeat.IsMessageKeyed;
            }

            set
            {
                ActiveSeat.IsMessageKeyed = value;
            }
        }

        private float ChangeEffectFrame
        {
            get
            {
                return ActiveSeat.ChangeEffectFrame;
            }

            set
            {
                ActiveSeat.ChangeEffectFrame = value;
            }
        }

        private bool IsChangeEffectShown
        {
            get
            {
                return ActiveSeat.IsChangeEffectShown;
            }

            set
            {
                ActiveSeat.IsChangeEffectShown = value;
            }
        }

        private DungeonTreasureBox EventBox
        {
            get
            {
                return ActiveSeat.EventBox;
            }

            set
            {
                ActiveSeat.EventBox = value;
            }
        }

        private DungeonAtlaBall EventAtla
        {
            get
            {
                return ActiveSeat.EventAtla;
            }

            set
            {
                ActiveSeat.EventAtla = value;
            }
        }

        private DungeonMapMarker EventMarker
        {
            get
            {
                return ActiveSeat.EventMarker;
            }

            set
            {
                ActiveSeat.EventMarker = value;
            }
        }

        private DungeonMapMarker HitMarker
        {
            get
            {
                return ActiveSeat.HitMarker;
            }

            set
            {
                ActiveSeat.HitMarker = value;
            }
        }

        private bool HasTrapHit
        {
            get
            {
                return ActiveSeat.HasTrapHit;
            }

            set
            {
                ActiveSeat.HasTrapHit = value;
            }
        }

        private float EventPlayerSeconds
        {
            get
            {
                return ActiveSeat.EventPlayerSeconds;
            }

            set
            {
                ActiveSeat.EventPlayerSeconds = value;
            }
        }

        private int ShownPlayerMotionSerial
        {
            get
            {
                return ActiveSeat.ShownPlayerMotionSerial;
            }

            set
            {
                ActiveSeat.ShownPlayerMotionSerial = value;
            }
        }

        private DungeonLensFlare LensFlare
        {
            get
            {
                return ActiveSeat.LensFlare;
            }

            set
            {
                ActiveSeat.LensFlare = value;
            }
        }

        private bool IsLensFlareShown
        {
            get
            {
                return ActiveSeat.IsLensFlareShown;
            }

            set
            {
                ActiveSeat.IsLensFlareShown = value;
            }
        }

        private Vector2 LensFlarePlace
        {
            get
            {
                return ActiveSeat.LensFlarePlace;
            }

            set
            {
                ActiveSeat.LensFlarePlace = value;
            }
        }

        private int TownWalkTicks
        {
            get
            {
                return ActiveSeat.TownWalkTicks;
            }

            set
            {
                ActiveSeat.TownWalkTicks = value;
            }
        }

        private bool IsTownMarkShown
        {
            get
            {
                return ActiveSeat.IsTownMarkShown;
            }

            set
            {
                ActiveSeat.IsTownMarkShown = value;
            }
        }

        private Vector3 TownPlayerPosition
        {
            get
            {
                return ActiveSeat.TownPlayerPosition;
            }

            set
            {
                ActiveSeat.TownPlayerPosition = value;
            }
        }

        private float TownPlayerFacing
        {
            get
            {
                return ActiveSeat.TownPlayerFacing;
            }

            set
            {
                ActiveSeat.TownPlayerFacing = value;
            }
        }

        private bool IsDoorRunning
        {
            get
            {
                return ActiveSeat.IsDoorRunning;
            }

            set
            {
                ActiveSeat.IsDoorRunning = value;
            }
        }

        private bool IsDoorEntering
        {
            get
            {
                return ActiveSeat.IsDoorEntering;
            }

            set
            {
                ActiveSeat.IsDoorEntering = value;
            }
        }

        private bool IsDoorFromScript
        {
            get
            {
                return ActiveSeat.IsDoorFromScript;
            }

            set
            {
                ActiveSeat.IsDoorFromScript = value;
            }
        }

        private GeoramaDoor OpenedDoor
        {
            get
            {
                return ActiveSeat.OpenedDoor;
            }

            set
            {
                ActiveSeat.OpenedDoor = value;
            }
        }

        private int DoorTicksLeft
        {
            get
            {
                return ActiveSeat.DoorTicksLeft;
            }

            set
            {
                ActiveSeat.DoorTicksLeft = value;
            }
        }

        private DungeonEventCharacter DoorCharacter
        {
            get
            {
                return ActiveSeat.DoorCharacter;
            }

            set
            {
                ActiveSeat.DoorCharacter = value;
            }
        }

        private int DoorSoundKind
        {
            get
            {
                return ActiveSeat.DoorSoundKind;
            }

            set
            {
                ActiveSeat.DoorSoundKind = value;
            }
        }

        private string DoorInterior
        {
            get
            {
                return ActiveSeat.DoorInterior;
            }

            set
            {
                ActiveSeat.DoorInterior = value;
            }
        }

        private int DoorPlot
        {
            get
            {
                return ActiveSeat.DoorPlot;
            }

            set
            {
                ActiveSeat.DoorPlot = value;
            }
        }

        private int DoorStartEvent
        {
            get
            {
                return ActiveSeat.DoorStartEvent;
            }

            set
            {
                ActiveSeat.DoorStartEvent = value;
            }
        }

        private int OutsideProgram
        {
            get
            {
                return ActiveSeat.OutsideProgram;
            }

            set
            {
                ActiveSeat.OutsideProgram = value;
            }
        }

        private GeoramaTalk Talk
        {
            get
            {
                return ActiveSeat.Talk;
            }
        }

        private int TalkSlot
        {
            get
            {
                return ActiveSeat.TalkSlot;
            }

            set
            {
                ActiveSeat.TalkSlot = value;
            }
        }

        private int TalkTargetSlot
        {
            get
            {
                return ActiveSeat.TalkTargetSlot;
            }

            set
            {
                ActiveSeat.TalkTargetSlot = value;
            }
        }

        private ItemShop TownShop
        {
            get
            {
                return ActiveSeat.TownShop;
            }

            set
            {
                ActiveSeat.TownShop = value;
            }
        }

        private StorageShop TownStorage
        {
            get
            {
                return ActiveSeat.TownStorage;
            }

            set
            {
                ActiveSeat.TownStorage = value;
            }
        }

        private ShopBoardMenu ActiveShop
        {
            get
            {
                return ActiveSeat.ActiveShop;
            }

            set
            {
                ActiveSeat.ActiveShop = value;
            }
        }

        private int VillagerNameMessage
        {
            get
            {
                return ActiveSeat.VillagerNameMessage;
            }

            set
            {
                ActiveSeat.VillagerNameMessage = value;
            }
        }

        private string VillagerName
        {
            get
            {
                return ActiveSeat.VillagerName;
            }

            set
            {
                ActiveSeat.VillagerName = value;
            }
        }

        private DungeonFloor Floor
        {
            get
            {
                return ActiveSeat.Place.Floor;
            }

            set
            {
                ActiveSeat.Place.Floor = value;
            }
        }

        private DungeonSceneMap SceneMap
        {
            get
            {
                return ActiveSeat.Place.SceneMap;
            }

            set
            {
                ActiveSeat.Place.SceneMap = value;
            }
        }

        private DungeonEventScript EventScript
        {
            get
            {
                return ActiveSeat.Place.EventScript;
            }

            set
            {
                ActiveSeat.Place.EventScript = value;
            }
        }

        private DungeonEventScript DungeonScript
        {
            get
            {
                return ActiveSeat.Place.DungeonScript;
            }

            set
            {
                ActiveSeat.Place.DungeonScript = value;
            }
        }

        private DungeonFloor TownFloor
        {
            get
            {
                if (ActiveSeat.Place.OuterPlace == null)
                {
                    return null;
                }

                return ActiveSeat.Place.OuterPlace.Floor;
            }
        }

        private DungeonSceneMap TownSceneMap
        {
            get
            {
                if (ActiveSeat.Place.OuterPlace == null)
                {
                    return null;
                }

                return ActiveSeat.Place.OuterPlace.SceneMap;
            }
        }

        private GeoramaVillagers Villagers
        {
            get
            {
                return ActiveSeat.Place.Villagers;
            }

            set
            {
                ActiveSeat.Place.Villagers = value;
            }
        }

        private MessageBubble EventBubble
        {
            get
            {
                return ActiveSeat.EventBubble;
            }
        }

        private List<DungeonEventCharacter> ListMotionPartCharacter
        {
            get
            {
                return ActiveSeat.Place.ListMotionPartCharacter;
            }
        }

        private int OutsideMusic
        {
            get
            {
                return ActiveSeat.Place.OutsideMusic;
            }

            set
            {
                ActiveSeat.Place.OutsideMusic = value;
            }
        }

        private int DoorInMusic
        {
            get
            {
                return ActiveSeat.Place.DoorInMusic;
            }

            set
            {
                ActiveSeat.Place.DoorInMusic = value;
            }
        }

        #endregion

        #region Players

        /// <summary>
        /// What the game does next is for that player. The money is the party's: the one before it leaves it its own.
        /// </summary>
        private void SelectSeat(DungeonSeat Seat)
        {
            if (Seat != ActiveSeat && Seat.Player != null && ActiveSeat.Player != null)
            {
                Seat.Player.Money = ActiveSeat.Player.Money;
            }

            ActiveSeat = Seat;
            if (Player != null)
            {
                Player.Sounds.VoiceSet = Character.VoiceSet;
            }

            for (int M = 0; M < ArrayMember.Length; ++M)
            {
                ArrayMember[M].IsTaken = ListSeat.Count == SeatCount && GetOtherSeat(Seat).CurrentMember == M;
            }
        }

        private DungeonSeat GetOtherSeat(DungeonSeat Seat)
        {
            if (Seat == FirstSeat)
            {
                return SecondSeat;
            }

            return FirstSeat;
        }

        /// <summary>
        /// The player who controls the character of that number, or the first one when nobody does any more.
        /// </summary>
        private void SelectSeatOf(int CharacterNumber)
        {
            foreach (DungeonSeat Seat in ListSeat)
            {
                if (Seat.Character.Number == CharacterNumber)
                {
                    SelectSeat(Seat);
                    return;
                }
            }

            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// The characters the monsters go for.
        /// </summary>
        private void ListFloorPlayers()
        {
            if (MonsterContext == null)
            {
                return;
            }

            MonsterContext.ListPlayer.Clear();
            foreach (DungeonSeat Seat in ListSeat)
            {
                MonsterContext.ListPlayer.Add(Seat.Player);
            }

            MonsterContext.Player = MonsterContext.ListPlayer[0];
        }

        /// <summary>
        /// Start on a pad nobody holds calls a second player in; held by the second player, it sends it away, as an unplugged pad does.
        /// </summary>
        private void CheckSecondPad(GameTime gameTime)
        {
            if (!IsSecondPlayerIn)
            {
                PlayerIndex JoiningPad;
                bool IsStartPressed = PlayerPad.FindJoiningPad(FirstSeat.Pad, out JoiningPad);
                if (!IsStartPressed)
                {
                    IsStartHeld = false;
                }

                if (IsStartPressed && !IsStartHeld && Player != null && Story == null && Title == null && !EntranceMenu.IsOpen)
                {
                    AddSecondPlayer();
                    SecondSeat.Pad.SetController(JoiningPad);
                    FirstSeat.Pad.TakeOtherPad(JoiningPad);
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                }

                return;
            }

            GamePadState SecondPadState = GamePad.GetState(SecondSeat.Pad.Controller);
            if (SecondPadState.IsButtonDown(Buttons.Start))
            {
                SecondStartSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            }
            else
            {
                SecondStartSeconds = 0;
            }

            bool IsLeaving = SecondStartSeconds >= SecondLeaveSeconds || !SecondPadState.IsConnected;
            if (IsLeaving && !(ListSeat[0] == SecondSeat && IsSceneShown(SecondSeat)))
            {
                RemoveSecondPlayer();
                SecondSeat.Pad.RemoveController();
                FirstSeat.Pad.ReturnPads();
                IsStartHeld = SecondPadState.IsConnected;
            }
        }

        private void AddSecondPlayer()
        {
            if (SecondSeat == null)
            {
                SecondSeat = new DungeonSeat(false);
                SecondSeat.Place = FirstSeat.Place;
                SelectSeat(SecondSeat);
                CreateSeatMenus();
                SelectSeat(FirstSeat);
            }

            MovePlace(SecondSeat, FirstSeat.Place);
            SecondSeat.LeftFloor = null;
            SecondSeat.KeptMember = DungeonSeat.NoMember;
            FirstSeat.KeptMember = FirstSeat.CurrentMember;
            SecondStartSeconds = 0;
            IsSecondPlayerIn = true;
        }

        private void RemoveSecondPlayer()
        {
            LeadWithSeat(FirstSeat);
            IsSecondPlayerIn = false;
            SecondStartSeconds = 0;
        }

        /// <summary>
        /// Whether the active player's part of the screen shows a scene, which one player goes through for both.
        /// </summary>
        private bool IsSceneShown(DungeonSeat Seat)
        {
            return (BoxScene != null && (BoxScene.IsPlaying || AtlaScene.IsPlaying || KeyScene.IsPlaying)) || EditedScene.IsPlaying
                || (Seat.Place.EventScript != null && Seat.Place.EventScript.IsRunning);
        }

        /// <summary>
        /// Both players have their half: nothing that is for the whole party goes on, and a second character stands.
        /// </summary>
        private bool IsFloorShared()
        {
            if (Player == null || Floor == null || Story != null || Title != null || EntranceMenu.IsOpen || LoadBoard.IsOpen || IsEscaping || IsExitFading || AllyNaming.IsOpen
                || IsFloorPlayPending || GeoramaEdit.IsOpen || Fishing.IsActive || IsSceneOnlyMap())
            {
                return false;
            }

            if ((BoxScene != null && (BoxScene.IsPlaying || AtlaScene.IsPlaying || KeyScene.IsPlaying)) || EditedScene.IsPlaying)
            {
                return false;
            }

            // A scene in a house the other player is not in stays in its half, but for what asks the whole screen.
            foreach (DungeonSeat Seat in ListSeat)
            {
                DungeonEventScript SeatScript = Seat.Place.EventScript;
                bool IsScreenAsked = SeatScript.IsAskingItem || SeatScript.IsAskingExit || SeatScript.IsAskingWorldMap || SeatScript.IsAskingName
                    || SeatScript.AskedFishingBoard != DungeonEventScript.FishingBoards.None || SeatScript.Battle.IsRunning || SeatScript.Battle.IsIntroRunning;
                if (Seat.IsDoorForBoth)
                {
                    return false;
                }

                if (SeatScript.IsRunning && (ListSeat.Count < SeatCount || IsPlaceShared() || IsScreenAsked))
                {
                    return false;
                }
            }

            if (ListSeat.Count < SeatCount)
            {
                return Player.HP > 0 && !IsMenuOpen() && GetJoiningMember() != DungeonSeat.NoMember;
            }

            return true;
        }

        /// <summary>
        /// The character the other player takes: the one it had, else the first one standing.
        /// </summary>
        private int GetJoiningMember()
        {
            int WantedMember = GetOtherSeat(ListSeat[0]).KeptMember;
            if (WantedMember != DungeonSeat.NoMember && WantedMember != CurrentMember && ArrayMember[WantedMember].IsAlive)
            {
                return WantedMember;
            }

            for (int M = 0; M < ArrayMember.Length; ++M)
            {
                if (M != CurrentMember && ArrayMember[M].IsAlive)
                {
                    return M;
                }
            }

            return DungeonSeat.NoMember;
        }

        /// <summary>
        /// Once a frame: the second player joins as soon as the floor can be shared, and the screen is one player's again while it cannot.
        /// </summary>
        private void CheckSecondSeat()
        {
            bool IsShared = IsSecondPlayerIn && IsFloorShared();
            if (IsShared && ListSeat.Count < SeatCount)
            {
                JoinOtherSeat();
            }
            else if (!IsShared && ListSeat.Count == SeatCount)
            {
                LeadWithSeat(EventSeat);
            }

            FirstSeat.Pad.Helper = null;
            if (SecondSeat == null)
            {
                return;
            }

            // On the whole screen, both pads do the same.
            SecondSeat.Pad.Helper = null;
            if (IsSecondPlayerIn && ListSeat.Count < SeatCount)
            {
                ListSeat[0].Pad.Helper = GetOtherSeat(ListSeat[0]).Pad;
            }
        }

        /// <summary>
        /// A house of the town the other place is or is in too, the town still being the one it was entered from; or that town itself.
        /// </summary>
        private static bool IsHouseOf(DungeonPlace House, DungeonPlace OtherPlace)
        {
            if (OtherPlace.OuterPlace == House)
            {
                return true;
            }

            DungeonPlace Town = OtherPlace;
            if (OtherPlace.OuterPlace != null)
            {
                Town = OtherPlace.OuterPlace;
            }

            return House.OuterPlace == Town && House.OuterFloor == Town.Floor;
        }

        /// <summary>
        /// The other player takes its half: its character stands where it was left when the first one is still near, else beside it.
        /// </summary>
        private void JoinOtherSeat()
        {
            DungeonSeat LeadSeat = ListSeat[0];
            DungeonSeat JoiningSeat = GetOtherSeat(LeadSeat);
            if (LeadSeat.KeptMember != DungeonSeat.NoMember && JoiningSeat.KeptMember == CurrentMember && LeadSeat.KeptMember != CurrentMember
                && ArrayMember[LeadSeat.KeptMember].IsAlive)
            {
                // A scene is the main character's: each player takes its own again.
                TakeMember(LeadSeat.KeptMember);
            }

            // The zone of one character alone opens to both.
            if (DungeonLimitZone.IsSingleCharacter(LimitZone))
            {
                LimitZone = DungeonLimitZone.LimitZones.None;
            }

            int JoiningMember = GetJoiningMember();
            DungeonPlayer LeadPlayer = Player;
            ListSeat.Clear();
            ListSeat.Add(FirstSeat);
            ListSeat.Add(SecondSeat);
            // Only what takes the party elsewhere takes the other player out of its house.
            bool IsHouseKept = JoiningSeat.Place != LeadSeat.Place && JoiningSeat.LeftFloor == JoiningSeat.Place.Floor && IsHouseOf(JoiningSeat.Place, LeadSeat.Place);
            if (!IsHouseKept)
            {
                MovePlace(JoiningSeat, LeadSeat.Place);
            }

            JoiningSeat.Player = null;
            SelectSeat(JoiningSeat);
            ArrayMember[JoiningMember].Player.TakeOver(LeadPlayer);
            SetCurrentMember(JoiningMember);
            ResetSeat();
            Player.IsInTown = LeadPlayer.IsInTown;
            Player.IsInHouse = LeadPlayer.IsInHouse;
            float CameraYaw = MathHelper.Pi;
            if (IsHouseKept || (JoiningSeat.LeftFloor == Floor && Vector3.Distance(JoiningSeat.LeadPosition, LeadPlayer.Position) < KeptPlaceDistance))
            {
                Player.Position = JoiningSeat.LeftPosition;
                Player.Facing = JoiningSeat.LeftFacing;
            }
            else
            {
                Player.Position = GetPlaceBeside(LeadPlayer);
                Player.Facing = LeadPlayer.Facing;
                CameraYaw = LeadSeat.Camera.Angle - Player.Facing;
            }

            JoiningSeat.LeftFloor = null;
            JoiningSeat.KeptMember = CurrentMember;
            LeadSeat.KeptMember = LeadSeat.CurrentMember;
            Player.ResetMovePower();
            Camera.Reset(Player.Position, Player.Facing, CameraYaw);
            Hud.StartSlide();
            ListFloorPlayers();
            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// The active player goes on as another character of the party, where it stands.
        /// </summary>
        private void TakeMember(int Member)
        {
            ClearShots();
            ArrayMember[Member].Player.TakeOver(Player);
            SetCurrentMember(Member);
        }

        private void ClearShots()
        {
            foreach (DungeonShotEffect PlayerShotEffect in ListPlayerShotEffect)
            {
                PlayerShotEffect.Clear();
            }
        }

        /// <summary>
        /// A place on the ground at the side of a character, or its own when walls or a drop are all around.
        /// </summary>
        private Vector3 GetPlaceBeside(DungeonPlayer LeadPlayer)
        {
            int Mode = LeadPlayer.Character.CollisionMode;
            if (LeadPlayer.IsInTown)
            {
                Mode = DungeonCollision.TownMode;
            }

            DungeonMoveInfo SideInfo = new DungeonMoveInfo();
            Vector3 Side = new Vector3((float)Math.Cos(LeadPlayer.Facing), 0f, -(float)Math.Sin(LeadPlayer.Facing)) * (SecondPlayerSide / SecondPlayerSteps);
            for (int D = 0; D < 4; ++D)
            {
                Vector3 SidePosition = LeadPlayer.Position;
                bool IsOnGround = true;
                for (int S = 0; S < SecondPlayerSteps; ++S)
                {
                    Floor.Collision.MoveCheck(SidePosition, new Vector3(Side.X, -1f, Side.Z), Mode, SideInfo);
                    SidePosition = SideInfo.Position;
                    IsOnGround &= SideInfo.IsLanded;
                }

                Vector3 Aside = SidePosition - LeadPlayer.Position;
                if (IsOnGround && new Vector2(Aside.X, Aside.Z).Length() > SecondPlayerSide / 2f)
                {
                    return SidePosition;
                }

                Side = new Vector3(-Side.Z, 0f, Side.X);
                if (D == 0)
                {
                    // The other side comes before the front and the back.
                    Side = new Vector3(Side.Z, 0f, -Side.X) * -1f;
                }
            }

            return LeadPlayer.Position;
        }

        /// <summary>
        /// One player has the whole screen, for a scene, a journey or because the other one left; the other waits where it stands.
        /// </summary>
        private void LeadWithSeat(DungeonSeat LeadSeat)
        {
            if (ListSeat[0] == LeadSeat && ListSeat.Count < SeatCount)
            {
                return;
            }

            DungeonSeat LeavingSeat = GetOtherSeat(LeadSeat);
            if (ListSeat.Count < SeatCount)
            {
                // The one who waited goes on in the place of the one who leaves.
                SelectSeat(LeavingSeat);
                int LeftMember = CurrentMember;
                ResetSeat();
                MovePlace(LeadSeat, LeavingSeat.Place);
                ListSeat.Clear();
                ListSeat.Add(LeadSeat);
                LeadSeat.Player = null;
                SelectSeat(LeadSeat);
                SetCurrentMember(LeftMember);
                ResetSeat();
                Camera.Reset(Player.Position, Player.Facing);
                ListFloorPlayers();
                return;
            }

            LeadSeat.KeptMember = LeadSeat.CurrentMember;
            LeavingSeat.KeptMember = LeavingSeat.CurrentMember;
            SelectSeat(LeavingSeat);
            LeavingSeat.LeftFloor = Floor;
            LeavingSeat.LeftPosition = Player.Position;
            LeavingSeat.LeftFacing = Player.Facing;
            LeavingSeat.LeadPosition = LeadSeat.Player.Position;
            if (GeoramaEdit.IsOpen && LeavingSeat.Place == LeadSeat.Place)
            {
                // What is built may stand there.
                LeavingSeat.LeftFloor = null;
            }

            if (Player.HP <= 0 && LeadSeat.Player.HP > 0)
            {
                RaisePlayer();
            }

            ResetSeat();
            SelectSeat(LeadSeat);
            ListSeat.Clear();
            ListSeat.Add(LeadSeat);
            SelectSeat(LeadSeat);
            ListFloorPlayers();
            if (SoundPlayer != null)
            {
                SoundPlayer.HasSecondCamera = false;
            }
        }

        /// <summary>
        /// The active player starts afresh on a floor: no menu, no target, no shot nor message of before.
        /// </summary>
        private void ResetSeat()
        {
            if (MenuBar.IsOpen)
            {
                MenuBar.CloseAtOnce();
            }

            ChangeRing.IsOpen = false;
            ClearShots();
            FlameBar.PutOut();
            ChargeOrb = null;
            WeaponTrail.Reset();
            LockOn.LockOff();
            HealingWater.Reset();
            StolenItems.Clear();
            ThrowingItem = null;
            DrinkingItem = null;
            RefusedDrop = null;
            EventBox = null;
            EventAtla = null;
            EventMarker = null;
            HitMarker = null;
            HasTrapHit = false;
            IsChangeEffectShown = false;
            MessageTicksLeft = 0;
            FallenWaitTicks = 0;
            EventPadDownBits = 0;
            TownPadBits = 0;
            ShopPadBits = 0;
            IsDoorRunning = false;
            DoorCharacter = null;
            ActiveSeat.IsDoorForBoth = false;
            ActiveSeat.DoorShade = 0f;
            ActiveSeat.DoorShadeStep = 0f;
            Talk.Close();
            TalkSlot = GeoramaVillagers.NoSlot;
            TalkTargetSlot = GeoramaVillagers.NoSlot;
            IsTownMarkShown = false;
            if (ActiveShop != null)
            {
                ActiveShop.CloseAtOnce();
            }

            TownWalkTicks = 0;
            ActiveSeat.IsAttackPressed = false;
            ActiveSeat.RescueRate = 0f;
        }

        private void RaisePlayer()
        {
            Player.Revive();
            Player.HP = Math.Max(1, Player.MaximumHP / RescuedLifeRate);
            ActiveSeat.RescueRate = 0f;
            FallenWaitTicks = 0;
            MessageTicksLeft = 0;
        }

        /// <summary>
        /// A fallen player gets up once the other one stood by it long enough. Both fallen, the party's rule for its leader is back.
        /// </summary>
        private void StepRescue()
        {
            if (ListSeat.Count < SeatCount)
            {
                return;
            }

            int FallenCount = 0;
            foreach (DungeonSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                DungeonPlayer Helper = GetOtherSeat(Seat).Player;
                if (Player.HP > 0)
                {
                    ActiveSeat.RescueRate = 0f;
                    continue;
                }

                if (Player.IsKnockedOutMotionDone)
                {
                    ++FallenCount;
                }

                bool IsHelped = Helper.HP > 0 && Player.IsKnockedOutMotionDone && Vector3.Distance(Helper.Position, Player.Position) < RescueDistance;
                if (!IsHelped)
                {
                    ActiveSeat.RescueRate = Math.Max(0f, ActiveSeat.RescueRate - RescueStep);
                    continue;
                }

                ActiveSeat.RescueRate += RescueStep;
                if (ActiveSeat.RescueRate >= 1f)
                {
                    RaisePlayer();
                    Player.Sounds.Play(DungeonSoundNumbers.CharacterRecover);
                }
            }

            SelectSeat(ListSeat[0]);
            if (FallenCount == SeatCount)
            {
                LeadWithSeat(FirstSeat);
            }
        }

        #endregion

        public override void Load()
        {
            ModelEffect = new AlphaTestEffect(GraphicsDevice);
            Marker = new MarkerMesh(GraphicsDevice);
            Billboard = new BillboardSprite(GraphicsDevice);
            TrailMesh = new WeaponTrailMesh(GraphicsDevice);

            if (!LoadParty())
            {
                return;
            }

            Interface = new BrightSkyInterface(GraphicsDevice, sprPixel, ListLoadError);
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.Character.FaceSheetPath.Length > 0)
                {
                    ActiveMember.FaceSheet = Interface.GetCharacterSheet(GraphicsDevice, ActiveMember.Character.FaceSheetPath, ListLoadError);
                }

                if (ActiveMember.Character.MenuShadowSheetPath.Length > 0)
                {
                    ActiveMember.ShadowSheet = Interface.GetCharacterSheet(GraphicsDevice, ActiveMember.Character.MenuShadowSheetPath, ListLoadError);
                }
            }

            SmokeSheet = Interface.GetCharacterSheet(GraphicsDevice, DungeonTownPuffs.SmokeSheetName, ListLoadError);
            SpraySheet = Interface.GetCharacterSheet(GraphicsDevice, DungeonTownPuffs.SpraySheetName, ListLoadError);
            EventItemWindow = new EventItemWindow(Interface, Interface.GetCharacterSheet(GraphicsDevice, EventItemBoardSheetName, ListLoadError),
                Interface.GetCharacterSheet(GraphicsDevice, FishingContent.BaitSheetName, ListLoadError), ReadDataFile(FishingContent.RefusalMessagePath));
            FloorTitle = new DungeonFloorTitle();
            FloorTitleSheet = null;

            FireEffect = new DungeonFireEffect(GraphicsDevice, new DungeonFireAnimation(new Random()), ListLoadError);
            DepthBlur = new TownDepthBlur(GraphicsDevice);
            HeatShimmer = new DungeonHeatShimmer(GraphicsDevice, FireEffect.Animation, ListLoadError);
            LensFlareSheet = null;
            DayBannerSheet = null;
            TownClockSheet = null;
            NamePlateSheet = null;
            BuildCursorSheet = null;
            BeeSheet = null;
            IsLensFlareShown = false;
            Shadows = new DungeonShadows(GraphicsDevice);
            EventMarkerModel = GetCharacterModel(BrightSkyContent.GetPackedModelPath(DungeonBoxScene.EffectPackPath, EventMarkerModelName));
            TalkMarkModel = GetCharacterModel(BrightSkyContent.GetPackedModelPath(VillagerMarkPackPath, TalkMarkModelName));
            TownBoxModel = GetCharacterModel(BrightSkyContent.GetPackedModelPath(VillagerMarkPackPath, TownBoxModelName));
            TownOpenBoxModel = GetCharacterModel(BrightSkyContent.GetPackedModelPath(VillagerMarkPackPath, TownOpenBoxModelName));
            ArrayLegendMessage = ReadDataFile(DungeonMessageWindowSetting.LegendMessagePath);
            ArrayEditMenuMessage = ReadDataFile(GeoramaMenuFiles.MenuMessagePath);
            ArrayAtlaMessage = ReadDataFile(GeoramaMenuFiles.BoardMessagePath);
            ArraySystemMessage = ReadDataFile(GeoramaMenuFiles.SystemMessagePath);
            ArrayEditHelpMessage = ReadDataFile(FishingContent.HelpMessagePath);
            ArrayShopMenuMessage = ReadDataFile(ItemShop.MenuMessagePath);
            ArrayShopKeeperMessage = ReadDataFile(ItemShop.KeeperMessagePath);
            FarMarkModel = GetCharacterModel(BrightSkyContent.GetPackedModelPath(VillagerMarkPackPath, FarMarkModelName));
            if (File.Exists(BrightSkyContent.DataPath + GeoramaVillagers.NameMessagePath))
            {
                ArrayNameMessage = File.ReadAllBytes(BrightSkyContent.DataPath + GeoramaVillagers.NameMessagePath);
            }
            else
            {
                ListLoadError.Add("No villager names " + GeoramaVillagers.NameMessagePath);
            }
            CursorModel = GetCharacterModel(BrightSkyContent.GetLooseModelPath(CursorModelPath));
            AtlaBallModel = GetCharacterModel(BrightSkyContent.GetLooseModelPath(DungeonAtlaBalls.BallModelPath));
            KeyScene = new DungeonKeyScene();
            AtlaScene = new DungeonAtlaScene(GetCharacterModel(BrightSkyContent.GetCharacterModelPath(DungeonAtlaScene.EffectModelPath)));
            StolenItemModel = GetCharacterModel(BrightSkyContent.GetPackedModelPath(DungeonBoxScene.EffectPackPath, StolenItemModelName));
            EscapeModel = GetCharacterModel(BrightSkyContent.GetCharacterModelPath(EscapeModelPath));
            ChangeEffectModel = GetCharacterModel(BrightSkyContent.GetPackedCharacterModelPath(DungeonBoxScene.EffectPackPath, ChangeEffectModelName));
            WaterSplashModel = GetCharacterModel(BrightSkyContent.GetPackedCharacterModelPath(DungeonBoxScene.EffectPackPath, WaterSplashModelName));

            if (Directory.Exists(Attachment.ContentPath))
            {
                foreach (string AttachmentFile in Directory.GetFiles(Attachment.ContentPath, "*" + Attachment.FileExtension))
                {
                    ListAttachment.Add(new Attachment(Path.GetFileNameWithoutExtension(AttachmentFile)));
                }
            }

            LoadItems();

            if (ListLoadError.Count > 0)
            {
                return;
            }

            DungeonSounds PartySounds = new DungeonSounds();
            DungeonHitValues PartyHitValues = new DungeonHitValues();
            for (int M = 0; M < ArrayMember.Length; ++M)
            {
                DungeonPartyMember NewMember = ArrayMember[M];
                NewMember.Player = new DungeonPlayer(Vector3.Zero, 0f, new OwnedWeapon(NewMember.StartingWeapon, false), NewMember.Character, PartySounds, PartyHitValues);
                NewMember.Player.Pack = Pack;
                NewMember.Stock = GetWeaponStock(NewMember.StartingWeapon.Owner);
                NewMember.Stock.Add(NewMember.Player.Weapon);
            }

            if (FMODSystem != null && FMOD.SoundSystem.AudioFound)
            {
                SoundPlayer = new DungeonSoundPlayer(FMODSystem.System, FloorSetup.SoundSet);
                MusicPlayer = new DungeonMusicPlayer(FMODSystem.System);
            }

            Music = new DungeonMusic();

            Interface.ArrayMember = ArrayMember;
            MiniMap = new DungeonMiniMap();
            MiniMapSheet = null;
            DungeonPartyMember StartingMember = ArrayMember[FirstMember];
            CreateSeatMenus();
            EditMenu = new GeoramaEditMenu(Interface, OptionPage);
            EditMenu.Board.ArrayMemoryMessage = MenuBar.AtlaPage.ArrayMemoryMessage;
            EditMenu.Manual.ArrayMessage = MenuBar.Manual.ArrayMessage;
            SetCurrentMember(FirstMember);

            Texture2D[] ArrayFrameSheet = new Texture2D[ListDungeonSetup.Count];
            for (int D = 0; D < ListDungeonSetup.Count; ++D)
            {
                ArrayFrameSheet[D] = Interface.GetCharacterSheet(GraphicsDevice, EntranceFrameSheetName + ListDungeonSetup[D].Number, ListLoadError);
            }

            EntranceMenu = new DungeonEntranceMenu(Interface, Interface.GetCharacterSheet(GraphicsDevice, EntranceBoardSheetName, ListLoadError),
                Interface.GetCharacterSheet(GraphicsDevice, EntranceFloorNameSheetName, ListLoadError), ArrayFrameSheet, ListDungeonSetup, ListDungeonRecord);

            Texture2D[] ArrayTownSheet = new Texture2D[ListDungeonSetup.Count];
            for (int D = 0; D < ListDungeonSetup.Count; ++D)
            {
                ArrayTownSheet[D] = Interface.GetCharacterSheet(GraphicsDevice, ExitTownSheetStart + (ListDungeonSetup[D].Number + 1) + ExitTownSheetEnd, ListLoadError);
            }

            ExitWindow = new DungeonExitWindow(Interface, ArrayTownSheet);
            AllyNaming = new AllyNaming();
            EditedScene = new EditedScene(this);
            LoadBoard = new SaveBoardMenu(Interface);
            LoadBoard.LoadSheets(GraphicsDevice, ListLoadError);
            Options.Load();
            Powers = new WeaponPowers(ListLoadError);
            Interface.Powers = Powers;
            Powers.IsOn = Options.IsOn(BrightSkyOptions.Rows.WeaponPowers);
            ApplyOptions();
            EntranceMenu.ContinueSheet = LoadBoard.Sheet;
            EntranceMenu.HasContinue = BrightSkySaveFile.HasAnySave();
            EntranceMenu.IsDemonShaftShown = IsGameCleared;
            EntranceMenu.HasNewGame = File.Exists(BrightSkyContent.DataPath + OpeningContent.StorybookMessagePath);
            if (IsNewGameWanted)
            {
                IsNewGameWanted = false;
                StartNewGame();
                return;
            }

            if (EntranceMenu.HasContinue)
            {
                EntranceMenu.Open(DungeonEntranceMenu.ContinueRow);
            }
            else if (EntranceMenu.HasNewGame)
            {
                EntranceMenu.Open(DungeonEntranceMenu.NewGameRow);
            }
            else
            {
                EntranceMenu.Open(DungeonIndex);
            }

            OpenTitle();
        }

        /// <summary>
        /// The active player's camera, boards, menus and shops.
        /// </summary>
        private void CreateSeatMenus()
        {
            Camera = new DungeonCamera(GraphicsDevice.Viewport.AspectRatio);
            LensFlare = new DungeonLensFlare(GraphicsDevice);
            Talk.Bubble.LoadContent(GraphicsDevice);
            EventBubble.LoadContent(GraphicsDevice);
            TownShop = new ItemShop(Interface, GameRandom);
            TownShop.Keeper.Bubble.LoadContent(GraphicsDevice);
            TownStorage = new StorageShop(Interface, GameRandom);
            TownStorage.Keeper.Bubble.LoadContent(GraphicsDevice);
            OptionPage = new OptionMenu(Interface, Options);
            OptionPage.LoadSheet(GraphicsDevice, ListLoadError);
            Hud = new DungeonHud(Interface);
            MenuMessages Messages = new MenuMessages(ArrayEditMenuMessage, ArraySystemMessage);
            Menu = new ItemMenu(Interface, Pad, Pack, Messages, GameRandom);
            WeaponPage = new WeaponMenu(Interface, Pad, Pack, Messages, GameRandom, FindItem(Item.SpecialEffects.RepairWeapon), FindItem(Item.SpecialEffects.PowerUpWeapon));
            WeaponPage.Commands.Records = FishingRecords;
            MenuBar = new DungeonMenu(Interface, Pad, Menu, WeaponPage, new EscapeMenu(Interface, Pad, Pack, FindItem(Item.SpecialEffects.Escape)), new AlliesMenu(Interface, Pad), OptionPage);
            MenuBar.ArrayMenuMessage = ArrayEditMenuMessage;
            MenuBar.ArrayBoardMessage = ArrayAtlaMessage;
            MenuBar.ArraySystemMessage = ArraySystemMessage;
            MenuBar.AtlaPage.ArrayMemoryMessage = ReadDataFile(GeoramaMenuFiles.MemoryMessagePath);
            MenuBar.Manual.ArrayMessage = ReadDataFile(ManualPage.MessagePath);
            MenuBar.WorldMap.LoadSheet(GraphicsDevice, ListLoadError);
            ChangeRing = new QuickChangeRing(Interface, Pack, FindItem(Item.SpecialEffects.StandIn));
        }

        /// <summary>
        /// The sound system the story's own sounds play on, or null when there is none.
        /// </summary>
        private FMOD.SoundSystem GetStorySoundSystem()
        {
            if (FMODSystem != null && FMOD.SoundSystem.AudioFound)
            {
                return FMODSystem;
            }

            return null;
        }

        /// <summary>
        /// init_now_loading: the name of a place loaded for the first time. A place already loaded opens at once, without it.
        /// </summary>
        private void ShowAreaCard(int MapIndex)
        {
            string CardName = AreaCard.GetPictureName(MapIndex);
            if (SetShownCard.Add(CardName) && File.Exists(BrightSkyContent.InterfacePath + CardName + BrightSkyContent.InterfaceExtension))
            {
                AreaCard.Show(GraphicsDevice, Interface.GetCharacterSheet(GraphicsDevice, CardName, ListLoadError));
            }
        }

        /// <summary>
        /// GAME_MODE_TITLE: the title from its start, the entrance board waiting under it.
        /// </summary>
        private void OpenTitle()
        {
            CloseTitle();
            Title = new TitleScreen(GraphicsDevice, Content, Interface, GetStorySoundSystem(), GameRandom, ListLoadError);
        }

        private void CloseTitle()
        {
            CloseAttract();
            if (Title != null)
            {
                Title.Release();
                Title = null;
            }
        }

        private void CloseAttract()
        {
            if (Attract != null)
            {
                Attract.Release();
                Attract = null;
            }
        }

        /// <summary>
        /// The movie the title shows by itself; the title starts again once it is over or left.
        /// </summary>
        private void UpdateAttract(GameTime gameTime)
        {
            int PressedPad = GetStoryPadBits(true);
            Attract.Update(gameTime, (PressedPad & NameEntry.PadStart) != 0, (PressedPad & (NameEntry.PadCross | NameEntry.PadCircle)) != 0);
            if (Attract.IsDone)
            {
                CloseAttract();
                Title.Start();
            }
        }

        /// <summary>
        /// The title's frame: the save board or the options over it, else its own pads and what it asks for.
        /// </summary>
        private void UpdateTitle(GameTime gameTime)
        {
            if (Attract != null)
            {
                UpdateAttract(gameTime);
                return;
            }

            if (LoadBoard.IsOpen || OptionPage.IsOpen)
            {
                Title.Update(gameTime, 0, 0);
                if (LoadBoard.IsOpen)
                {
                    UpdateLoadBoard();
                }
                else
                {
                    UpdateTitleOptions();
                }

                return;
            }

            Title.Update(gameTime, GetStoryPadBits(false), GetStoryPadBits(true));
            TitleScreen.Results TitleResult = Title.Result;
            Title.Result = TitleScreen.Results.None;
            switch (TitleResult)
            {
                case TitleScreen.Results.NewGame:
                    CloseTitle();
                    StartNewGame();
                    break;

                case TitleScreen.Results.Load:
                    OpenLoadBoard();
                    break;

                case TitleScreen.Results.Options:
                    OptionPage.Open();
                    break;

                case TitleScreen.Results.Attract:
                    Attract = new AttractPlayer(GraphicsDevice, Content, Interface, new DungeonDefinition(ListDungeonSetup[FirstMapDungeon].DungeonPath),
                        GetStorySoundSystem(), GameRandom, ListLoadError);
                    break;

                case TitleScreen.Results.Leave:
                    // The board under the title chooses any dungeon and floor: for the developer, not for the console.
                    if (PlayerPad.IsFirstPadOnKeyboard)
                    {
                        Title.Start();
                    }
                    else
                    {
                        CloseTitle();
                    }
                    break;
            }
        }

        private void UpdateTitleOptions()
        {
            OptionPage.Update(GetShopPadBits());
            if (OptionPage.SoundToPlay != SaveBoardMenu.NoSound)
            {
                Player.Sounds.Play(OptionPage.SoundToPlay);
                OptionPage.SoundToPlay = SaveBoardMenu.NoSound;
            }

            if (SoundPlayer != null)
            {
                SoundPlayer.PlayRequests(Player.Sounds, Vector3.Zero, Vector3.UnitX);
            }
            else
            {
                Player.Sounds.ClearRequests();
            }

            if (!OptionPage.IsOpen)
            {
                WriteOptions();
                Title.ReturnToMenu();
            }
        }

        /// <summary>
        /// The options the page left are saved and take effect.
        /// </summary>
        private void WriteOptions()
        {
            Options.Save();
            ApplyOptions();
        }

        /// <summary>
        /// Continue: the board of the saved games, which may hold a cleared one.
        /// </summary>
        private void OpenLoadBoard()
        {
            IsGameCleared |= BrightSkySaveFile.ReadGameClear();
            LoadBoard.Open(SaveBoardMenu.MenuModes.Load, BrightSkySaveFile.ReadAllToLoad(), BrightSkySaveFile.ReadLastSlotToLoad(), ArrayEditMenuMessage);
        }

        /// <summary>
        /// StartNewGame: the storybook opens, over a game with nothing done yet.
        /// </summary>
        private void StartNewGame()
        {
            byte[] ArrayKeptParty = ReadKeptParty();
            if (IsGameStarted || ArrayKeptParty.Length > 0)
            {
                PushScreen(new BrightSkyScreen(IsGameCleared, ArrayKeptParty));
                RemoveScreen(this);
                return;
            }

            Story = new NewGameStory(GraphicsDevice, Content, Interface, new DungeonDefinition(ListDungeonSetup[FirstMapDungeon].DungeonPath), GetStorySoundSystem(),
                GetCharacterNames(), ArraySystemMessage, GameRandom, ListLoadError);
        }

        /// <summary>
        /// New game plus: the weapons, the bodies and the money of the last save, once the game was finished; empty without them. The save is read over this
        /// game, which another screen then takes the place of.
        /// </summary>
        private byte[] ReadKeptParty()
        {
            if (ArrayStartParty.Length > 0 || !IsGameCleared || !Options.IsOn(BrightSkyOptions.Rows.NewGamePlus) || !LoadGame(BrightSkySaveFile.ReadLastSlotToLoad()))
            {
                return new byte[0];
            }

            MemoryStream PartyStream = new MemoryStream();
            BinaryWriter BW = new BinaryWriter(PartyStream);
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                WeaponStock Stock = GetWeaponStock(ActiveMember.StartingWeapon.Owner);
                BrightSkySaveData.WriteStock(BW, Stock);
                BW.Write(Array.IndexOf(Stock.ArrayWeapon, ActiveMember.Player.Weapon));
                BW.Write(ActiveMember.Player.MaximumHP);
                BW.Write(ActiveMember.Player.Defense);
                BW.Write(ActiveMember.Player.MaximumWater);
                BW.Write(ActiveMember.Player.Money);
            }

            BW.Close();
            return PartyStream.ToArray();
        }

        private void TakeStartParty()
        {
            if (ArrayStartParty.Length == 0)
            {
                return;
            }

            BinaryReader BR = new BinaryReader(new MemoryStream(ArrayStartParty));
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                WeaponStock Stock = GetWeaponStock(ActiveMember.StartingWeapon.Owner);
                List<Weapon> ListKnownWeapon = new List<Weapon>();
                ListKnownWeapon.Add(ActiveMember.StartingWeapon);
                ListKnownWeapon.Add(ActiveMember.BrokenWeapon);
                BrightSkySaveData.ReadStock(BR, Stock, ListKnownWeapon);
                int WeaponCell = BR.ReadInt32();
                DungeonPlayer MemberPlayer = ActiveMember.Player;
                if (WeaponCell >= 0 && WeaponCell < Stock.ArrayWeapon.Length && Stock.ArrayWeapon[WeaponCell] != null)
                {
                    MemberPlayer.Weapon = Stock.ArrayWeapon[WeaponCell];
                }

                MemberPlayer.MaximumHP = BR.ReadInt32();
                MemberPlayer.HP = MemberPlayer.MaximumHP;
                MemberPlayer.Defense = BR.ReadInt32();
                MemberPlayer.MaximumWater = BR.ReadSingle();
                MemberPlayer.Water = MemberPlayer.MaximumWater;
                MemberPlayer.Money = BR.ReadInt32();
            }

            BR.Close();
        }

        /// <summary>
        /// The storybook, the name board or the opening, then Norune.
        /// </summary>
        private void UpdateStory(GameTime gameTime)
        {
            Story.Update(gameTime, GetStoryPadBits(false), GetStoryPadBits(true));
            if (Story.Sound != NameEntry.NoSound)
            {
                Player.Sounds.Play(Story.Sound);
            }

            if (SoundPlayer != null)
            {
                SoundPlayer.PlayRequests(Player.Sounds, Vector3.Zero, Vector3.UnitX);
            }
            else
            {
                Player.Sounds.ClearRequests();
            }

            if (Story.IsDone)
            {
                FinishStory();
            }
        }

        /// <summary>
        /// GAME_MODE_OPENING's end: MapJump(0, -1), the village after the Dark Genie, with Toan under the name given.
        /// </summary>
        private void FinishStory()
        {
            string GivenName = Story.GivenName;
            Story.Release();
            Story = null;
            ArrayMember[FirstMember].Name = GivenName;
            TakeStartParty();
            SetCurrentMember(FirstMember);
            // The entrance board waits under the title: a game started from there leaves it.
            EntranceMenu.Close();
            if (!LoadDungeon(FirstMapDungeon))
            {
                return;
            }

            IsGameStarted = true;
            FloorNumber = 1;
            OldMapNumber = OpeningOldMapNumber;
            IsOpeningOver = true;
            StartSceneMap(FloorSetup.GetSceneMap(FirstMapNumber), DungeonEventScript.NoMapEvent);
        }

        /// <summary>
        /// The pads the story reads, those held or those just pressed. L2 and R2 are the first and second command keys, or the menus' keys for them.
        /// </summary>
        private int GetStoryPadBits(bool IsPressed)
        {
            int PadBits = 0;
            if ((IsPressed && Pad.InputUpPressed()) || (!IsPressed && Pad.InputUpHold()))
            {
                PadBits |= NameEntry.PadUp;
            }

            if ((IsPressed && Pad.InputDownPressed()) || (!IsPressed && Pad.InputDownHold()))
            {
                PadBits |= NameEntry.PadDown;
            }

            if ((IsPressed && Pad.InputLeftPressed()) || (!IsPressed && Pad.InputLeftHold()))
            {
                PadBits |= NameEntry.PadLeft;
            }

            if ((IsPressed && Pad.InputRightPressed()) || (!IsPressed && Pad.InputRightHold()))
            {
                PadBits |= NameEntry.PadRight;
            }

            if ((IsPressed && Pad.InputConfirmPressed()) || (!IsPressed && Pad.InputConfirmHold()))
            {
                PadBits |= NameEntry.PadCross;
            }

            if ((IsPressed && Pad.InputCancelPressed()) || (!IsPressed && Pad.InputCancelHold()))
            {
                PadBits |= NameEntry.PadCircle;
            }

            if ((IsPressed && Pad.InputLButtonPressed()) || (!IsPressed && Pad.InputLButtonHold()))
            {
                PadBits |= NameEntry.PadL1;
            }

            if ((IsPressed && Pad.InputRButtonPressed()) || (!IsPressed && Pad.InputRButtonHold()))
            {
                PadBits |= NameEntry.PadR1;
            }

            if ((IsPressed && (Pad.InputCommand1Pressed() || Pad.KeyPressed(MenuKeys.L2Key)))
                || (!IsPressed && (Pad.InputCommand1Hold() || Pad.KeyHold(MenuKeys.L2Key))))
            {
                PadBits |= NameEntry.PadL2;
            }

            if ((IsPressed && (Pad.InputCommand2Pressed() || Pad.KeyPressed(MenuKeys.R2Key)))
                || (!IsPressed && (Pad.InputCommand2Hold() || Pad.KeyHold(MenuKeys.R2Key))))
            {
                PadBits |= NameEntry.PadR2;
            }

            if ((IsPressed && Pad.InputSkipPressed()) || (!IsPressed && Pad.InputSkipHold()))
            {
                PadBits |= NameEntry.PadStart;
            }

            return PadBits;
        }

        /// <summary>
        /// The entrance board's choice: the dungeon's own files (its .bsd, its event script, its maps' cfgs), the floor title, the opened box
        /// models of its first map pack and its monsters, then the floor chosen, counted from 1. Monsters loaded for another dungeon stay.
        /// </summary>
        public void EnterDungeon(int NewDungeonIndex, int NewFloorNumber)
        {
            IsGameStarted = true;
            CloseTitle();
            EntranceMenu.Close();
            if (!LoadDungeon(NewDungeonIndex))
            {
                return;
            }

            IsLifeKept = false;
            RecoverParty();
            FloorNumber = NewFloorNumber;
            StartFloor();
        }

        /// <summary>
        /// The dungeon's own files, script, title and box models; false when one is missing. Each floor loads its monsters (BtLoadMonstor).
        /// </summary>
        private bool LoadDungeon(int NewDungeonIndex)
        {
            DungeonIndex = NewDungeonIndex;
            FloorSetup = ListDungeonSetup[DungeonIndex];
            RubyElementConfigPath = string.Empty;
            foreach (DungeonRandomMap ActiveMap in FloorSetup.ListRandomMap)
            {
                if (!CheckFile(BrightSkyContent.DataPath + ActiveMap.PartConfigPath))
                {
                    return false;
                }
            }

            if (!CheckFile(BrightSkyContent.DataPath + FloorSetup.BossFloor.PartConfigPath)
                || !CheckFile(DungeonDefinition.ContentPath + FloorSetup.DungeonPath + DungeonDefinition.FileExtension))
            {
                return false;
            }

            Dungeon = new DungeonDefinition(FloorSetup.DungeonPath);
            if (!CheckFile(BrightSkyContent.DataPath + Dungeon.EventScriptPath + MonsterScript.FileExtension))
            {
                return false;
            }

            EventScript = new DungeonEventScript(new MonsterScript(Dungeon.EventScriptPath), Dungeon, this, GameRandom);
            Fishing = new FishingGame(GraphicsDevice, Interface, Dungeon, this, GameRandom, ReadDataFile(FishingContent.MenuMessagePath),
                ReadDataFile(FishingContent.HelpMessagePath), ArraySystemMessage, ListLoadError);
            LoadTrapCircle();
            FloorTitleSheet = null;
            if (FloorSetup.TitleSheetName.Length > 0)
            {
                FloorTitleSheet = Interface.GetCharacterSheet(GraphicsDevice, FloorSetup.TitleSheetName, ListLoadError);
            }

            DropSheet = Interface.GetCharacterSheet(GraphicsDevice, DungeonDrop.SheetNameStart + (FloorSetup.Number + 1), ListLoadError);

            string BoxPackPath = FloorSetup.ListRandomMap[0].PartPackPath;
            BoxScene = new DungeonBoxScene(GetCharacterModel(BrightSkyContent.GetPackedModelPath(BoxPackPath, DungeonBoxScene.SmallOpenModelName)),
                GetCharacterModel(BrightSkyContent.GetPackedModelPath(BoxPackPath, DungeonBoxScene.LargeOpenModelName)),
                GetCharacterModel(BrightSkyContent.GetPackedModelPath(DungeonBoxScene.EffectPackPath, DungeonBoxScene.SmallLightModelName)),
                GetCharacterModel(BrightSkyContent.GetPackedModelPath(DungeonBoxScene.EffectPackPath, DungeonBoxScene.LargeLightModelName)));

            if (ListLoadError.Count > 0)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Leaving the dungeon (the escape, the ring's Leave, or a fallen party): the game goes back to the town, Bright Sky to the entrance
        /// board with the hand on the dungeon left. The sounds and music stop; a party whose leader has fallen comes back whole.
        /// </summary>
        private void ReturnToEntrance()
        {
            LeadWithSeat(ActiveSeat);
            LeaveSceneMap();
            IsEscaping = false;
            IsExitFading = false;
            EscapeFade = 0f;
            MessageTicksLeft = 0;
            if (SoundPlayer != null)
            {
                SoundPlayer.StopAll();
            }

            if (MusicPlayer != null)
            {
                MusicPlayer.Release();
            }

            Music = new DungeonMusic();
            RecoverParty();
            LoseFloorKeys();
            EntranceMenu.IsDemonShaftShown = IsGameCleared;
            EntranceMenu.Open(DungeonIndex);
        }

        /// <summary>
        /// GAME_TASK_EXIT_FADE_WAIT: the party leaves the dungeon for its town's map (MapJump(map, -1), the Sun and Moon Temple's square before
        /// Muska Racka), where it walks; a dungeon without one goes back to the entrance board.
        /// </summary>
        private void LeaveDungeon()
        {
            DungeonSceneMap LeaveMap = FloorSetup.GetSceneMap(FloorSetup.LeaveMapNumber);
            if (LeaveMap == null || SceneMap != null)
            {
                ReturnToEntrance();
                return;
            }

            IsEscaping = false;
            IsExitFading = false;
            EscapeFade = 0f;
            MessageTicksLeft = 0;
            if (SoundPlayer != null)
            {
                SoundPlayer.StopAll();
            }

            LoseFloorKeys();
            OldMapNumber = FloorSetup.MapNumber;
            StartSceneMap(LeaveMap, DungeonFloorSetup.LeaveMapProgram);
        }

        /// <summary>
        /// LostGateKey, as each floor starts and as the party leaves: every room gate's key from 216 to 222 and every dungeon's gate keys the
        /// dungeon's script knows go from the bag.
        /// </summary>
        private void LoseFloorKeys()
        {
            for (int K = 0; K < RoomKeyCount; ++K)
            {
                LoseKeyItem(DungeonFloorSetup.FirstRoomKeyItem + K);
            }

            foreach (int GateKeyItem in DungeonFloorSetup.ArrayGateKeyItem)
            {
                LoseKeyItem(GateKeyItem);
            }
        }

        private void LoseKeyItem(int ItemNumber)
        {
            DungeonBoxItem KeyItem = Dungeon.GetScriptItem(ItemNumber);
            while (KeyItem != null && OwnsItem(KeyItem))
            {
                LoseItem(KeyItem);
            }
        }

        /// <summary>
        /// GetRoomLinkInfo's box: on a floor with a room gate, a small box holding the dungeon's room key, put down in the key room before the
        /// floor's other boxes.
        /// </summary>
        private void PlaceRoomKeyBox()
        {
            if (!Floor.Layout.HasRoomGate)
            {
                return;
            }

            DungeonBoxItem RoomKey = Dungeon.GetScriptItem(FloorSetup.RoomKeyItem);
            if (RoomKey == null)
            {
                ListLoadError.Add("No room key item " + FloorSetup.RoomKeyItem + " in the dungeon's script items");
                return;
            }

            PlaceBox(Floor.GetRoomKeyPosition(), RoomKey);
        }

        /// <summary>
        /// The save board of Continue: its sounds, the file read when it asks, then the game resumed in its town or the dungeon list back.
        /// </summary>
        private void UpdateLoadBoard()
        {
            LoadBoard.Update(GetShopPadBits());
            if (LoadBoard.SoundToPlay != SaveBoardMenu.NoSound)
            {
                Player.Sounds.Play(LoadBoard.SoundToPlay);
                LoadBoard.SoundToPlay = SaveBoardMenu.NoSound;
            }

            if (SoundPlayer != null)
            {
                SoundPlayer.PlayRequests(Player.Sounds, Vector3.Zero, Vector3.UnitX);
            }
            else
            {
                Player.Sounds.ClearRequests();
            }

            if (LoadBoard.IsReadRequested)
            {
                IsGameStarted = true;
                LoadBoard.FinishLoad(LoadGame(LoadBoard.FileCursor));
            }

            if (LoadBoard.IsWriteRequested)
            {
                if (IsEndingSave)
                {
                    LoadBoard.FinishSave(WriteGameClear(), BrightSkySaveFile.ReadAll());
                }
                else
                {
                    LoadBoard.FinishSave(SaveGame(LoadBoard.FileCursor), BrightSkySaveFile.ReadAll());
                }
            }

            if (LoadBoard.Result == SaveBoardMenu.MenuResults.Loaded)
            {
                LoadBoard.Result = SaveBoardMenu.MenuResults.None;
                ResumeSavedGame();
            }
            else if (LoadBoard.Result == SaveBoardMenu.MenuResults.Closed)
            {
                LoadBoard.Result = SaveBoardMenu.MenuResults.None;
                EntranceMenu.IsDemonShaftShown = IsGameCleared;
                EntranceMenu.ResumeList();
                if (Title != null)
                {
                    Title.ReturnToMenu();
                }
                else if (IsEndingSave)
                {
                    IsEndingSave = false;
                    OpenTitle();
                }
            }
        }

        /// <summary>
        /// MapJump(map_no, -1) after a load: the save's dungeon is loaded as the board would, then its town map opens with its own start
        /// (program 128), where EditLoad puts the georama back, at the save's time of day.
        /// </summary>
        private void ResumeSavedGame()
        {
            CloseTitle();
            EntranceMenu.Close();
            if (!LoadDungeon(DungeonIndex))
            {
                return;
            }

            FloorNumber = 1;
            DungeonSceneMap ResumeMap = FloorSetup.GetSceneMap(ResumeMapNumber);
            if (ResumeMap == null)
            {
                AddScriptWarning("The save's map " + ResumeMapNumber + " is not one of the dungeon " + DungeonIndex + "'s");
                ReturnToEntrance();
                return;
            }

            // The title's Continue: MapJump from MapNo -1 (_GET_OLD_MAPNO gives 0), so program 128 takes its own start, not the dungeon's way out.
            OldMapNumber = TitleOldMapNumber;
            StartSceneMap(ResumeMap, DungeonEventScript.NoMapEvent);
        }

        /// <summary>
        /// The save board's write (McAccess SAVE): EditSave first, then the header and the game into a file beside the slot's, which then takes
        /// its place; the slot becomes the last used. False when the file could not be written.
        /// </summary>
        /// <summary>
        /// The ending's save: the clear word alone; false when the folder cannot be written.
        /// </summary>
        private bool WriteGameClear()
        {
            try
            {
                BrightSkySaveFile.WriteGameClear(true);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        private bool SaveGame(int Slot)
        {
            KeepTownGeorama();
            KeepTownBoards();
            try
            {
                Directory.CreateDirectory(BrightSkySaveFile.GetFolder());
                string FilePath = BrightSkySaveFile.GetFilePath(Slot);
                string WritingPath = FilePath + ".new";
                FileStream FS = new FileStream(WritingPath, FileMode.Create, FileAccess.Write);
                BinaryWriter BW = new BinaryWriter(FS);
                int PlayFrames = (int)Math.Min(PlaySeconds * 60.0, int.MaxValue);
                int MapNumber = Math.Max(GetResumeMapNumber() - 1, 0);
                new BrightSkySaveFile(Slot, true, ArrayMember[FirstMember].Name, PlayFrames, StoryPartyCount, MapNumber, DungeonEntryCount).WriteHeader(BW);
                WriteGame(BW);
                BW.Close();
                FS.Close();
                SavedFile.Replace(WritingPath, FilePath);
                if (Slot != BrightSkySaveFile.AutoSlot)
                {
                    BrightSkySaveFile.WriteLastSlot(Slot);
                    // Every save writes the card's system config again, its clear word with it.
                    BrightSkySaveFile.WriteGameClear(IsGameCleared);
                }

                return true;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// The save board's read (McAccess LOAD): the slot's file replaces the game; false when it cannot be read or is not a save.
        /// </summary>
        private bool LoadGame(int Slot)
        {
            try
            {
                FileStream FS = new FileStream(BrightSkySaveFile.GetFilePath(Slot), FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(FS);
                BrightSkySaveFile Info = BrightSkySaveFile.ReadHeader(BR, Slot);
                bool IsRead = Info.IsPresent;
                if (IsRead)
                {
                    PlaySeconds = Info.PlayFrames / 60.0;
                    DungeonEntryCount = Info.DungeonCount;
                    ReadGame(BR);
                    if (Slot != BrightSkySaveFile.AutoSlot)
                    {
                        BrightSkySaveFile.WriteLastSlot(Slot);
                    }
                }

                BR.Close();
                FS.Close();
                return IsRead;
            }
            catch (IOException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
        }

        /// <summary>
        /// What CSaveData keeps, after the header: the dungeon and town map the game resumes on and its time of day, the leader, the game flags
        /// and numbers, each dungeon's record, each town's georama, the pack, the storage, then each member's weapons and body.
        /// </summary>
        private void WriteGame(BinaryWriter BW)
        {
            BW.Write(DungeonIndex);
            int MapNumber = GetResumeMapNumber();
            BW.Write(MapNumber);
            KeepTownTime();
            BW.Write(TownTime);
            BW.Write(CurrentMember);
            BW.Write(ListGameFlag.Count);
            foreach (int GameFlag in ListGameFlag)
            {
                BW.Write(GameFlag);
            }

            BW.Write(DicGameIntFlag.Count);
            foreach (KeyValuePair<int, int> ActiveFlag in DicGameIntFlag)
            {
                BW.Write(ActiveFlag.Key);
                BW.Write(ActiveFlag.Value);
            }

            BW.Write(ListDungeonSetup.Count);
            for (int D = 0; D < ListDungeonSetup.Count; ++D)
            {
                BrightSkySaveData.WriteDungeon(BW, ListDungeonRecord[D], ListDungeonSetup[D]);
            }

            BW.Write(DicTownSave.Count);
            foreach (GeoramaTownSave TownSave in DicTownSave.Values)
            {
                BrightSkySaveData.WriteTown(BW, TownSave);
            }

            BW.Write(SetVisitedMap.Count);
            foreach (int VisitedMap in SetVisitedMap)
            {
                BW.Write(VisitedMap);
            }

            BrightSkySaveData.WritePack(BW, Pack);
            BrightSkySaveData.WriteStorage(BW, Storage);
            BW.Write(ArrayMember.Length);
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                WeaponStock Stock = GetWeaponStock(ActiveMember.StartingWeapon.Owner);
                DungeonPlayer MemberPlayer = ActiveMember.Player;
                BrightSkySaveData.WriteStock(BW, Stock);
                BW.Write(Array.IndexOf(Stock.ArrayWeapon, MemberPlayer.Weapon));
                BW.Write(MemberPlayer.HP);
                BW.Write(MemberPlayer.MaximumHP);
                BW.Write(MemberPlayer.Defense);
                BW.Write(MemberPlayer.Water);
                BW.Write(MemberPlayer.MaximumWater);
                BW.Write(MemberPlayer.Money);
                BW.Write(MemberPlayer.HasChargeSkill);
                BW.Write(ActiveMember.Name);
            }

            BW.Write(TownDay);
            BW.Write(StoryPartyCount);
            FishingRecords.Write(BW);
        }

        /// <summary>
        /// Reads what WriteGame wrote into the game's own objects; the town saves are made again for the towns of Bright Sky's dungeons.
        /// </summary>
        private void ReadGame(BinaryReader BR)
        {
            DungeonIndex = Math.Max(0, Math.Min(ListDungeonSetup.Count - 1, BR.ReadInt32()));
            FloorSetup = ListDungeonSetup[DungeonIndex];
            ResumeMapNumber = BR.ReadInt32();
            TownTime = BR.ReadSingle();
            int SavedMember = BR.ReadInt32();
            ListGameFlag.Clear();
            int FlagCount = BR.ReadInt32();
            for (int F = 0; F < FlagCount; ++F)
            {
                ListGameFlag.Add(BR.ReadInt32());
            }

            DicGameIntFlag.Clear();
            int IntFlagCount = BR.ReadInt32();
            for (int F = 0; F < IntFlagCount; ++F)
            {
                int Key = BR.ReadInt32();
                DicGameIntFlag[Key] = BR.ReadInt32();
            }

            int DungeonCount = BR.ReadInt32();
            for (int D = 0; D < DungeonCount; ++D)
            {
                DungeonRecord Record = new DungeonRecord(0);
                DungeonFloorSetup Setup = FloorSetup;
                if (D < ListDungeonSetup.Count)
                {
                    Record = ListDungeonRecord[D];
                    Setup = ListDungeonSetup[D];
                }

                BrightSkySaveData.ReadDungeon(BR, Record, Setup);
            }

            DicTownSave.Clear();
            int TownCount = BR.ReadInt32();
            for (int T = 0; T < TownCount; ++T)
            {
                int TownNumber = BR.ReadInt32();
                GeoramaTown Town = FindTown(TownNumber);
                GeoramaTownSave TownSave;
                if (Town != null)
                {
                    TownSave = GetTownSave(Town);
                }
                else
                {
                    TownSave = GetMissingTownSave(TownNumber);
                }

                BrightSkySaveData.ReadTown(BR, TownSave);
            }

            SetVisitedMap.Clear();
            int VisitedCount = BR.ReadInt32();
            for (int V = 0; V < VisitedCount; ++V)
            {
                SetVisitedMap.Add(BR.ReadInt32());
            }

            Dictionary<string, Item> DicItemByPath = new Dictionary<string, Item>();
            foreach (Item LoadedItem in DicItemByName.Values)
            {
                DicItemByPath[LoadedItem.RelativePath] = LoadedItem;
            }

            BrightSkySaveData.ReadPack(BR, Pack, DicItemByPath);
            BrightSkySaveData.ReadStorage(BR, Storage, DicItemByPath);
            int MemberCount = BR.ReadInt32();
            for (int M = 0; M < MemberCount; ++M)
            {
                DungeonPartyMember ActiveMember = ArrayMember[Math.Min(M, ArrayMember.Length - 1)];
                WeaponStock Stock = GetWeaponStock(ActiveMember.StartingWeapon.Owner);
                List<Weapon> ListKnownWeapon = new List<Weapon>();
                ListKnownWeapon.Add(ActiveMember.StartingWeapon);
                ListKnownWeapon.Add(ActiveMember.BrokenWeapon);
                BrightSkySaveData.ReadStock(BR, Stock, ListKnownWeapon);
                int WeaponCell = BR.ReadInt32();
                DungeonPlayer MemberPlayer = ActiveMember.Player;
                if (WeaponCell >= 0 && WeaponCell < Stock.ArrayWeapon.Length && Stock.ArrayWeapon[WeaponCell] != null)
                {
                    MemberPlayer.Weapon = Stock.ArrayWeapon[WeaponCell];
                }

                MemberPlayer.HP = BR.ReadInt32();
                MemberPlayer.MaximumHP = BR.ReadInt32();
                MemberPlayer.Defense = BR.ReadInt32();
                MemberPlayer.Water = BR.ReadSingle();
                MemberPlayer.MaximumWater = BR.ReadSingle();
                MemberPlayer.Money = BR.ReadInt32();
                MemberPlayer.HasChargeSkill = BR.ReadBoolean();
                ActiveMember.Name = BR.ReadString();
            }

            TownDay = BR.ReadInt32();
            StoryPartyCount = BR.ReadInt32();
            FishingRecords.Read(BR);

            SetCurrentMember(Math.Max(0, Math.Min(ArrayMember.Length - 1, SavedMember)));
        }

        /// <summary>
        /// The town of that number among Bright Sky's dungeons' scene maps; null when none has it.
        /// </summary>
        private GeoramaTown FindTown(int TownNumber)
        {
            foreach (DungeonFloorSetup ActiveSetup in ListDungeonSetup)
            {
                foreach (DungeonSceneMap ActiveMap in ActiveSetup.ListSceneMap)
                {
                    if (ActiveMap.Town != null && ActiveMap.Town.TownNumber == TownNumber)
                    {
                        return ActiveMap.Town;
                    }
                }

                if (ActiveSetup.BoardTown != null && ActiveSetup.BoardTown.TownNumber == TownNumber)
                {
                    return ActiveSetup.BoardTown;
                }
            }

            return null;
        }

        /// <summary>
        /// The entrance board's frame: the pads held, its sounds, then the dungeon entered or the screen left.
        /// </summary>
        private void UpdateEntranceMenu()
        {
            int PadBits = 0;
            if (Pad.InputUpHold())
            {
                PadBits |= DungeonEntranceMenu.PadUp;
            }

            if (Pad.InputDownHold())
            {
                PadBits |= DungeonEntranceMenu.PadDown;
            }

            if (Pad.InputLeftHold())
            {
                PadBits |= DungeonEntranceMenu.PadLeft;
            }

            if (Pad.InputRightHold())
            {
                PadBits |= DungeonEntranceMenu.PadRight;
            }

            if (MenuKeys.IsPreviousHeld(Pad))
            {
                PadBits |= DungeonEntranceMenu.PadL;
            }

            if (MenuKeys.IsNextHeld(Pad))
            {
                PadBits |= DungeonEntranceMenu.PadR;
            }

            if (Pad.InputConfirmHold())
            {
                PadBits |= DungeonEntranceMenu.PadConfirm;
            }

            if (Pad.InputCancelHold())
            {
                PadBits |= DungeonEntranceMenu.PadCancel;
            }

            DungeonEntranceMenu.MenuResults Result = EntranceMenu.Update(PadBits, Player.Sounds);
            if (SoundPlayer != null)
            {
                SoundPlayer.PlayRequests(Player.Sounds, Vector3.Zero, Vector3.UnitX);
            }
            else
            {
                Player.Sounds.ClearRequests();
            }

            if (Result == DungeonEntranceMenu.MenuResults.Enter)
            {
                DungeonEntryCount = Math.Min(DungeonEntryCount + 1, BrightSkySaveFile.DungeonCountLimit);
                EnterDungeon(EntranceMenu.SelectedDungeon, EntranceMenu.SelectedFloor + 1);
            }
            else if (Result == DungeonEntranceMenu.MenuResults.Continue)
            {
                OpenLoadBoard();
            }
            else if (Result == DungeonEntranceMenu.MenuResults.NewGame)
            {
                StartNewGame();
            }
            else if (Result == DungeonEntranceMenu.MenuResults.Exit)
            {
                if (PlayerPad.IsFirstPadOnKeyboard)
                {
                    OpenTitle();
                }
                else
                {
                    RemoveScreen(this);
                }
            }
        }

        /// <summary>
        /// Every character of Content/Bright Sky/Characters (*.bsc), all in the party from the start in the order of their numbers, with their
        /// files, models, the weapons they start with and their own shots (CharaMainEffect, of six slots), loaded once for the
        /// dungeon as CharaChangeInitToGL reads them on a change. False when there is no character or a file is missing.
        /// </summary>
        private bool LoadParty()
        {
            List<PlayerCharacter> ListCharacter = LoadCharacters();
            if (ListCharacter.Count == 0)
            {
                ListLoadError.Add("No character in " + PlayerCharacter.ContentPath);
                return false;
            }

            ArrayMember = new DungeonPartyMember[ListCharacter.Count];
            for (int M = 0; M < ArrayMember.Length; ++M)
            {
                PlayerCharacter MemberCharacter = ListCharacter[M];
                if (!CheckFile(Weapon.ContentPath + MemberCharacter.StartingWeaponPath + Weapon.FileExtension)
                    || !CheckFile(Weapon.ContentPath + MemberCharacter.BrokenWeaponPath + Weapon.FileExtension))
                {
                    return false;
                }

                CharacterModel MemberModel = GetCharacterModel(BrightSkyContent.FindCharacterModelPath(MemberCharacter.ModelPath));
                DungeonPartyMember NewMember = new DungeonPartyMember(MemberCharacter, MemberModel, new Weapon(MemberCharacter.StartingWeaponPath),
                    new Weapon(MemberCharacter.BrokenWeaponPath));
                GetCharacterModel(BrightSkyContent.GetHeldWeaponModelPath(NewMember.StartingWeapon.ModelPath));
                GetCharacterModel(BrightSkyContent.GetHeldWeaponModelPath(NewMember.BrokenWeapon.ModelPath));
                if (MemberCharacter.HandModelName.Length > 0)
                {
                    NewMember.HandModel = GetCharacterModel(BrightSkyContent.GetCharacterPackModelPath(MemberCharacter.ModelPath, MemberCharacter.HandModelName));
                }

                LoadShadow(NewMember);

                foreach (MonsterShot ActiveShot in MemberCharacter.ListShot)
                {
                    CharacterModel ShotModel = GetCharacterModel(BrightSkyContent.FindCharacterModelPath(ActiveShot.ModelPath));
                    if (ShotModel != null)
                    {
                        NewMember.ListShotEffect.Add(new DungeonShotEffect(ActiveShot, ShotModel, DungeonShotEffect.PlayerSlotCount, true));
                    }
                }

                ArrayMember[M] = NewMember;
            }

            return true;
        }

        /// <summary>
        /// The character files of Content/Bright Sky/Characters and its folders, by number, then by path when two share one.
        /// </summary>
        private static List<PlayerCharacter> LoadCharacters()
        {
            List<PlayerCharacter> ListCharacter = new List<PlayerCharacter>();
            if (!Directory.Exists(PlayerCharacter.ContentPath))
            {
                return ListCharacter;
            }

            string[] ArrayFilePath = Directory.GetFiles(PlayerCharacter.ContentPath, "*" + PlayerCharacter.FileExtension, SearchOption.AllDirectories);
            Array.Sort(ArrayFilePath, StringComparer.OrdinalIgnoreCase);
            foreach (string FilePath in ArrayFilePath)
            {
                string RelativePath = FilePath.Substring(PlayerCharacter.ContentPath.Length).Replace('\\', '/');
                RelativePath = RelativePath.Substring(0, RelativePath.Length - PlayerCharacter.FileExtension.Length);
                PlayerCharacter LoadedCharacter = new PlayerCharacter(RelativePath);
                int Index = ListCharacter.Count;
                while (Index > 0 && ListCharacter[Index - 1].Number > LoadedCharacter.Number)
                {
                    --Index;
                }

                ListCharacter.Insert(Index, LoadedCharacter);
            }

            return ListCharacter;
        }

        /// <summary>
        /// The weapons a character of this number carries, an empty stock the first time.
        /// </summary>
        private WeaponStock GetWeaponStock(int Owner)
        {
            WeaponStock Stock;
            if (!DicWeaponStockByOwner.TryGetValue(Owner, out Stock))
            {
                Stock = new WeaponStock();
                DicWeaponStockByOwner.Add(Owner, Stock);
            }

            return Stock;
        }

        /// <summary>
        /// The name of the party's character of this number, or its number when no member has it.
        /// </summary>
        public string GetCharacterName(int Number)
        {
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.Character.Number == Number)
                {
                    return ActiveMember.Name;
                }
            }

            return "Character " + Number;
        }

        private string[] GetCharacterNames()
        {
            string[] ArrayCharacterName = new string[DungeonEventScript.CharacterCount];
            for (int C = 0; C < ArrayCharacterName.Length; ++C)
            {
                ArrayCharacterName[C] = GetCharacterName(C);
            }

            return ArrayCharacterName;
        }

        /// <summary>
        /// The party's character of this number, or null.
        /// </summary>
        private PlayerCharacter FindCharacter(int Number)
        {
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.Character.Number == Number)
                {
                    return ActiveMember.Character;
                }
            }

            return null;
        }

        /// <summary>
        /// The member the player controls from now on: its body, model, weapons, shots and voice set (SndVoiceLoad(cur_chara)).
        /// </summary>
        private void SetCurrentMember(int Member)
        {
            DungeonPartyMember NewMember = ArrayMember[Member];
            CurrentMember = Member;
            Player = NewMember.Player;
            Character = NewMember.Character;
            PlayerModel = NewMember.Model;
            PlayerModel.ForgetCloths();
            PlayerHandModel = NewMember.HandModel;
            PlayerShadowModel = NewMember.ShadowModel;
            PlayerShadowMesh = NewMember.ShadowMesh;
            StartingWeapon = NewMember.StartingWeapon;
            BrokenWeapon = NewMember.BrokenWeapon;
            ListPlayerShotEffect = NewMember.ListShotEffect;
            Player.Sounds.VoiceSet = Character.VoiceSet;
            ListFloorPlayers();
        }

        /// <summary>
        /// BtMenuLoadChara and GAME_TASK_CHARA_CHANGED: the member takes the last one's place and facing, the lock-on lets go, the last one's
        /// shots vanish with it, the change effect plays with SE_SPARKLE, and the new member flashes white, or red with 0xA0 invincible frames
        /// when it stands in for a fallen character.
        /// </summary>
        private void ChangeCharacter(int Member, bool IsStandIn)
        {
            DungeonPlayer Previous = Player;
            foreach (DungeonShotEffect PlayerShotEffect in ListPlayerShotEffect)
            {
                PlayerShotEffect.Clear();
            }

            ArrayMember[Member].Player.TakeOver(Previous);
            SetCurrentMember(Member);
            Player.FlashChange();
            WeaponTrail.Reset();
            LockOn.LockOff();
            if (IsStandIn)
            {
                Player.StandIn();
            }

            Player.Sounds.Play(ChangeSound);
            IsChangeEffectShown = ChangeEffectModel != null;
            ChangeEffectFrame = ChangeEffectMotion.Start;
        }

        /// <summary>
        /// A fallen leader with another member to stand in waits for the knocked out motion, then 0x3C frames before DeadMes; the cross or
        /// the circle opens the ring on its prompt, as does the wait of 0x168 frames. Without one (GAME_TASK_DEAD_GAMEOVER) they send the party out of
        /// the dungeon with half its money.
        /// </summary>
        private void UpdateFallenLeader()
        {
            bool CanStandIn = CanAnotherMemberStandIn();
            if (!CanStandIn && ListSeat.Count >= SeatCount)
            {
                return;
            }

            if (!Player.IsKnockedOutMotionDone)
            {
                FallenWaitTicks = FallenMessageWait;
                FallenKeyTicks = FallenMessageTicks;
                return;
            }

            if (FallenWaitTicks > 0)
            {
                --FallenWaitTicks;
                if (FallenWaitTicks == 0)
                {
                    if (!CanStandIn && GetPartyCount() > 1)
                    {
                        ShowMessage(ArrayMember[CurrentMember].Name + AllFallenMessageEnd, FallenMessageTicks);
                    }
                    else
                    {
                        ShowMessage(ArrayMember[CurrentMember].Name + FallenMessageEnd, FallenMessageTicks);
                    }
                }
            }

            --FallenKeyTicks;
            if (!Pad.InputConfirmPressed() && !Pad.InputCancelPressed() && FallenKeyTicks > 0)
            {
                return;
            }

            if (CanStandIn)
            {
                OpenChangeRing(QuickChangeRing.RingModes.Fallen);
            }
            else
            {
                MessageTicksLeft = 0;
                GiveUpDungeon();
            }
        }

        /// <summary>
        /// The next member after the current one, in the order of the party, that still has HP; -1 when nobody else does.
        /// </summary>
        private int GetLivingMember()
        {
            int PartySize = GetParty().Length;
            for (int O = 1; O < PartySize; ++O)
            {
                int Member = (CurrentMember + O) % PartySize;
                if (ArrayMember[Member].CanBeChosen)
                {
                    return Member;
                }
            }

            return -1;
        }

        /// <summary>
        /// The fallen leader goes to GAME_TASK_DEAD_CHANGE_CHARA rather than to the game over when another member of a party of two or more
        /// still has HP (GetLiveUnit).
        /// </summary>
        private bool CanAnotherMemberStandIn()
        {
            return GetLivingMember() >= 0;
        }

        /// <summary>
        /// BtMiniChrSelect_Init: the messages go and the ring opens on the frozen world, on its prompt when the leader has fallen.
        /// </summary>
        private void OpenChangeRing(QuickChangeRing.RingModes Mode)
        {
            MessageTicksLeft = 0;
            ChangeRing.Open(Player, GetParty(), CurrentMember, Mode, QuickChangeRing.GetBlock(LimitZone, Player));
        }

        /// <summary>
        /// GAME_TASK_CHARA_SELECT_LOOP: leaving keeps half the money and fades out; another member takes the leader's place with the change
        /// effect, standing in for the fallen one when a Stand-in Powder went.
        /// </summary>
        private void UpdateChangeRing()
        {
            QuickChangeRing.RingResults Result = ChangeRing.Update(Pad.InputConfirmPressed(), Pad.InputCancelPressed(), Pad.InputUpPressed(),
                Pad.InputDownPressed(), Pad.InputLeftPressed(), Pad.InputRightPressed());

            if (Result == QuickChangeRing.RingResults.Leave)
            {
                GiveUpDungeon();
            }
            else if (Result == QuickChangeRing.RingResults.Changed)
            {
                ChangeCharacter(ChangeRing.SelectedMember, ChangeRing.IsStandIn);
            }
        }

        /// <summary>
        /// Entering a dungeon (GameInit) and leaving it: the whole party has its HP back and no ailment, and Toan leads. With two players each keeps the
        /// character it plays.
        /// </summary>
        private void RecoverParty()
        {
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.Player != null)
                {
                    ActiveMember.Player.Recover();
                }
            }

            if (!IsSecondPlayerIn && CurrentMember != FirstMember)
            {
                ArrayMember[FirstMember].Player.TakeOver(Player);
                SetCurrentMember(FirstMember);
            }
        }

        /// <summary>
        /// SetDead then GAME_TASK_EXIT_FADE_START: the party that gives up or has fallen keeps half its money and the picture fades out to its town.
        /// </summary>
        private void GiveUpDungeon()
        {
            EventSeat = ActiveSeat;
            Player.Money >>= 1;
            IsExitFading = true;
            EscapeFade = 0f;
        }

        /// <summary>
        /// Every item of the import, found by name: drops name the item they leave.
        /// </summary>
        private void LoadItems()
        {
            if (!Directory.Exists(Item.ContentPath))
            {
                ListLoadError.Add("Missing " + Item.ContentPath);
                return;
            }

            foreach (string ItemFile in Directory.GetFiles(Item.ContentPath, "*" + Item.FileExtension))
            {
                Item LoadedItem = new Item(Path.GetFileNameWithoutExtension(ItemFile));
                if (!DicItemByName.ContainsKey(LoadedItem.Name))
                {
                    DicItemByName.Add(LoadedItem.Name, LoadedItem);
                }

                if (LoadedItem.ThrowModelPath.Length > 0)
                {
                    GetCharacterModel(BrightSkyContent.GetCharacterModelPath(LoadedItem.ThrowModelPath));
                }
            }
        }

        private bool CheckFile(string FilePath)
        {
            if (File.Exists(FilePath))
            {
                return true;
            }

            ListLoadError.Add("Missing " + FilePath);
            return false;
        }

        /// <summary>
        /// Loads a monster with its model, its script and the models of its shots. A monster missing any of them stays out of the floors.
        /// </summary>
        /// <summary>
        /// The monsters of the floor being played: its boss's, its back floor's or its own; an empty set when the dungeon lists none.
        /// </summary>
        private DungeonMonsterSet GetFloorMonsterSet()
        {
            DungeonMonsterSet FloorMonsterSet = null;
            if (Floor.IsBackFloor)
            {
                FloorMonsterSet = Dungeon.GetBackFloorMonsterSet(FloorNumber);
            }
            else if (FloorNumber != FloorSetup.BossFloorNumber)
            {
                FloorMonsterSet = Dungeon.GetFloorMonsterSet(FloorNumber);
            }

            if (FloorMonsterSet != null)
            {
                return FloorMonsterSet;
            }

            FloorMonsterSet = new DungeonMonsterSet(FloorNumber, DungeonMonsterSet.DefaultMonsterCount);
            if (FloorNumber == FloorSetup.BossFloorNumber)
            {
                foreach (string BossPath in FloorSetup.GetBossMonsterPaths())
                {
                    FloorMonsterSet.ListMonster.Add(new DungeonMonsterChoice(BossPath));
                }
            }

            return FloorMonsterSet;
        }

        private void LoadMonster(string MonsterPath)
        {
            if (!CheckFile(Monster.ContentPath + MonsterPath + Monster.FileExtension))
            {
                return;
            }

            Monster LoadedMonster = new Monster(MonsterPath);
            if (GetCharacterModel(BrightSkyContent.FindCharacterModelPath(LoadedMonster.ModelPath)) == null || !LoadMonsterScript(LoadedMonster.ScriptPath))
            {
                return;
            }

            foreach (MonsterShot ActiveShot in LoadedMonster.ListShot)
            {
                if (GetCharacterModel(BrightSkyContent.FindCharacterModelPath(ActiveShot.ModelPath)) == null)
                {
                    return;
                }
            }

            ShadowMesh LoadedShadowMesh;
            GetShadowModel(LoadedMonster.ModelPath, LoadedMonster.ShadowModelName, out LoadedShadowMesh);
            LoadMonsterPictures(LoadedMonster);
            DicMonsterByPath.Add(MonsterPath, LoadedMonster);
        }

        /// <summary>
        /// The pictures the kind's texture animations name, as the import wrote them; one that is missing is reported and its records draw
        /// nothing.
        /// </summary>
        private void LoadMonsterPictures(Monster LoadedMonster)
        {
            if (LoadedMonster.ListTextureGroup.Count == 0 || DicMonsterPicturesByPath.ContainsKey(LoadedMonster.ModelPath))
            {
                return;
            }

            Dictionary<string, MonsterPicture> DicPictureByName = new Dictionary<string, MonsterPicture>();
            foreach (MonsterTextureGroup ActiveGroup in LoadedMonster.ListTextureGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    LoadMonsterPicture(LoadedMonster.ModelPath, ActiveFrame.SourceName, DicPictureByName);
                    LoadMonsterPicture(LoadedMonster.ModelPath, ActiveFrame.DestinationName, DicPictureByName);
                }
            }

            DicMonsterPicturesByPath.Add(LoadedMonster.ModelPath, DicPictureByName);
        }

        /// <summary>
        /// LoadDungeonData's Trap_Circle: trap01.chr of the effect pack, with its own copies of the pictures its texture animations paint.
        /// </summary>
        private void LoadTrapCircle()
        {
            CharacterModel CircleModel = GetCharacterModel(BrightSkyContent.GetPackedCharacterModelPath(DungeonBoxScene.EffectPackPath, DungeonTrapCircles.ModelName));
            DungeonMonsterTextures CircleTextures = null;
            if (CircleModel != null && Dungeon.ListTrapCircleTextureGroup.Count > 0)
            {
                Dictionary<string, MonsterPicture> DicPictureByName = new Dictionary<string, MonsterPicture>();
                foreach (MonsterTextureGroup ActiveGroup in Dungeon.ListTrapCircleTextureGroup)
                {
                    foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                    {
                        LoadMonsterPicture(DungeonTrapCircles.PicturePackPath, ActiveFrame.SourceName, DicPictureByName);
                        LoadMonsterPicture(DungeonTrapCircles.PicturePackPath, ActiveFrame.DestinationName, DicPictureByName);
                    }
                }

                CircleTextures = new DungeonMonsterTextures(GraphicsDevice, CircleModel, DicPictureByName, Dungeon.ListTrapCircleTextureGroup);
                if (!CircleTextures.HasCanvases)
                {
                    CircleTextures.Dispose();
                    CircleTextures = null;
                }
            }

            TrapCircles.SetModel(CircleModel, CircleTextures, Dungeon.ListTrapCircleTextureGroup);
        }

        /// <summary>
        /// What buildEventData and ArrangementPos keep 20 away from: the boxes, the trap circles and the Atla already on the floor.
        /// </summary>
        private List<Vector3> GetPlacedObjectPositions()
        {
            List<Vector3> ListPosition = Boxes.GetBoxPositions();
            TrapCircles.AddPositions(ListPosition);
            AtlaBalls.AddPositions(ListPosition);
            return ListPosition;
        }

        /// <summary>
        /// Run_TrapCircle gives stamina to a character holding their default weapon (defWeapon, broken, or the one after it, their first).
        /// </summary>
        private bool IsHoldingDefaultWeapon()
        {
            return Player.Weapon.IsBroken || Player.Weapon.Definition.RelativePath == Player.Character.StartingWeaponPath;
        }

        private void LoadMonsterPicture(string CharacterPath, string PictureName, Dictionary<string, MonsterPicture> DicPictureByName)
        {
            if (DicPictureByName.ContainsKey(PictureName))
            {
                return;
            }

            string PicturePath = BrightSkyContent.GetCharacterPicturePath(CharacterPath, PictureName);
            if (!CheckFile(PicturePath))
            {
                return;
            }

            DicPictureByName.Add(PictureName, MonsterPicture.Load(GraphicsDevice, PicturePath));
        }

        /// <summary>
        /// The monster's own copies of the pictures its texture animations draw on, or null when its kind has none its model wears.
        /// </summary>
        private DungeonMonsterTextures CreateMonsterTextures(Monster Definition, CharacterModel Model)
        {
            Dictionary<string, MonsterPicture> DicPictureByName;
            if (!DicMonsterPicturesByPath.TryGetValue(Definition.ModelPath, out DicPictureByName))
            {
                return null;
            }

            DungeonMonsterTextures NewTextures = new DungeonMonsterTextures(GraphicsDevice, Model, DicPictureByName, Definition.ListTextureGroup);
            if (!NewTextures.HasCanvases)
            {
                return null;
            }

            return NewTextures;
        }

        /// <summary>
        /// CMonstorUnit's draw runs each drawn monster's TextureAnime, a held world included (only the town editor stops the animations).
        /// </summary>
        private void StepMonsterTextures()
        {
            if (IsSceneHidingMonsters)
            {
                return;
            }

            foreach (DungeonMonster ActiveMonster in ViewLevel.ListAwakeMonster)
            {
                if (IsMonsterInAnyView(ActiveMonster))
                {
                    ActiveMonster.StepTextureAnimation();
                }
            }
        }

        private bool IsMonsterInAnyView(DungeonMonster ActiveMonster)
        {
            foreach (DungeonSeat Seat in ListSeat)
            {
                if ((ActiveMonster.Position - Seat.Camera.Target).Length() <= DungeonFloor.DrawDistance)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Monsters leave the floor with the textures their animations drew.
        /// </summary>
        private void ReleaseMonsterTextures(DungeonMonster ActiveMonster)
        {
            if (ActiveMonster.Textures != null)
            {
                ActiveMonster.Textures.Dispose();
                ActiveMonster.Textures = null;
            }
        }

        /// <summary>
        /// Monsters of the same kind share their script file; each monster runs it on a machine of its own.
        /// </summary>
        private bool LoadMonsterScript(string ScriptPath)
        {
            if (DicScriptByPath.ContainsKey(ScriptPath))
            {
                return true;
            }

            if (!CheckFile(BrightSkyContent.DataPath + ScriptPath + MonsterScript.FileExtension))
            {
                return false;
            }

            DicScriptByPath.Add(ScriptPath, new MonsterScript(ScriptPath));
            return true;
        }

        /// <summary>
        /// CSHOT_EFFECT_PACK::Entry for each shot of a monster: monsters firing the same effect share it, and the first monster of the floor
        /// to use it gives its slot count. The game holds at most five effects, set up again on each floor.
        /// </summary>
        private void LoadShotEffects(Monster LoadedMonster)
        {
            foreach (MonsterShot ActiveShot in LoadedMonster.ListShot)
            {
                if (DicShotEffectByNumber.ContainsKey(ActiveShot.EffectNumber) || DicShotEffectByNumber.Count >= MaximumShotEffectCount)
                {
                    continue;
                }

                CharacterModel ShotModel = GetCharacterModel(BrightSkyContent.FindCharacterModelPath(ActiveShot.ModelPath));
                if (ShotModel == null)
                {
                    continue;
                }

                int ShotCount = DungeonShotEffect.SlotCount;
                if (LoadedMonster.Kind == Monster.MonsterKinds.NoLockOn)
                {
                    ShotCount = DungeonShotEffect.NoLockOnSlotCount;
                }

                DicShotEffectByNumber.Add(ActiveShot.EffectNumber, new DungeonShotEffect(ActiveShot, ShotModel, ShotCount, false));
            }
        }

        /// <summary>
        /// A member's shadow: its SHADOW_MODEL, posed as its body, and the triangles read from the same file. None when the character names no
        /// shadow model or its export is missing.
        /// </summary>
        private void LoadShadow(DungeonPartyMember NewMember)
        {
            PlayerCharacter MemberCharacter = NewMember.Character;
            NewMember.ShadowModel = GetShadowModel(MemberCharacter.ModelPath, MemberCharacter.ShadowModelName, out NewMember.ShadowMesh);
        }

        /// <summary>
        /// A pack's SHADOW_MODEL and the triangles read from the same file, loaded once and shared by everyone of that pack. Null for a
        /// pack that names none or whose export is missing: the casters then go without a shadow, with no warning, as a shadow is no part of
        /// the play. As in the game
        /// (CommandSHADOW_MODEL prints not found), Dran's c12a and e04a name a SHADOW_MODEL their packs do not hold.
        /// </summary>
        private CharacterModel GetShadowModel(string CharacterPath, string ShadowModelName, out ShadowMesh Mesh)
        {
            Mesh = null;
            if (ShadowModelName.Length == 0)
            {
                return null;
            }

            string ShadowPath = BrightSkyContent.GetCharacterPackModelPath(CharacterPath, ShadowModelName);
            if (!File.Exists(ShadowPath))
            {
                return null;
            }

            CharacterModel ShadowModel = GetOptionalModel(ShadowPath);

            if (!DicShadowMeshByPath.TryGetValue(ShadowPath, out Mesh))
            {
                Mesh = new ShadowMesh(ShadowPath);
                DicShadowMeshByPath.Add(ShadowPath, Mesh);
            }

            return ShadowModel;
        }

        /// <summary>
        /// CMonUnitHyde and CEffectHyde: a box scene or an event script (BtAllClear) hides the monsters, their shadows (BtEventMode), their
        /// shots and the effects.
        /// </summary>
        private bool IsSceneHidingMonsters
        {
            get
            {
                return BoxScene.IsPlaying || AtlaScene.IsPlaying || KeyScene.IsPlaying || EventScript.IsRunning || IsEscaping;
            }
        }

        /// <summary>
        /// Draw_MainUnitShadow, light 0 with its x and z scaled: the character's shadow, while it is seen (not in the eye view, player_visible)
        /// and no box opens (shadow_visible), on the plane ShadowDrop below its feet; then DrawShadowMonstor, unless a scene hides the
        /// monsters: each drawn monster whose shadow is on and that has not faded, on the plane ShadowLength below it.
        /// While a script's stand-in (LOAD_CHARA -1) takes Toan's place, his shadow is left out with him.
        /// </summary>
        private void DrawShadows()
        {
            // _DRAW_SHADOW(0): the program's scene has no shadows in a dungeon; a town's still has its characters' (EdDrawOffMapShadow).
            bool IsTown = SceneMap != null;
            if (!IsTown && EventScript != null && EventScript.IsRunning && EventScript.AreShadowsHidden)
            {
                return;
            }

            // shadow_on: no character casts one while the party talks in a town or a message shows (EdSystemMesCheck), but for a program's
            // scene; an interior always has them.
            if (IsTown && (Talk.IsOpen || MessageTicksLeft > 0) && !EventScript.IsRunning && !IsInInterior())
            {
                return;
            }

            Shadows.Begin();
            Vector3 Direction = DungeonShadows.GetShadowDirection(Floor.PartSet.Lighting.ArrayLightDirection[0]);
            if (IsTown)
            {
                Direction = DungeonShadows.GetTownDirection(GetDrawnLighting().ArrayLightDirection[0]);
            }

            DungeonSeat ViewingSeat = ActiveSeat;
            foreach (DungeonSeat ViewedSeat in GetSeatsInView())
            {
                SelectSeat(ViewedSeat);
                if (PlayerShadowModel != null && !(ViewedSeat == ViewingSeat && Player.IsFirstPerson) && !BoxScene.IsPlaying && !AtlaScene.IsPlaying && !IsPlayerStoodFor())
                {
                    Player.PoseShadowModel(PlayerShadowModel);
                    Shadows.AddCaster(PlayerShadowMesh, PlayerShadowModel, Player.World, Player.Position.Y - Character.ShadowDrop, Direction);
                }

                if (DoorCharacter != null)
                {
                    AddEventShadow(DoorCharacter, Direction);
                }
            }

            SelectSeat(ViewingSeat);

            if (!IsSceneHidingMonsters)
            {
                foreach (DungeonMonster ActiveMonster in ViewLevel.ListShownMonster)
                {
                    if (ActiveMonster.ShadowModel == null || !ActiveMonster.IsShadowSeen || !IsMonsterInView(ActiveMonster))
                    {
                        continue;
                    }

                    ActiveMonster.PoseShadowModel();
                    Shadows.AddCaster(ActiveMonster.ShadowMesh, ActiveMonster.ShadowModel, ActiveMonster.World,
                        ActiveMonster.Position.Y - ActiveMonster.ShadowLength, Direction);
                }
            }

            // Draw_MainUnit's shadows: while a script runs, the six characters it loaded that have a SHADOW_MODEL, drawn with their shadows on. An
            // edited scene shows those lent to it in their place.
            if (EditedScene.IsPlaying)
            {
                foreach (EditedSceneCharacter LentCharacter in EditedScene.LentCharacters)
                {
                    AddEventShadow(LentCharacter.Character, Direction);
                }
            }
            else if (EventScript != null && EventScript.IsRunning)
            {
                for (int C = 0; C < DungeonEventScript.CharacterCount; ++C)
                {
                    if (!EventScript.IsDrawnBeforeShadows(C))
                    {
                        AddEventShadow(EventScript.GetLoadedCharacter(C), Direction);
                    }
                }

                // The town's main character casts its shadow by player_shadow_draw alone, hidden by _NPC_DRAW or not.
                if (IsTown)
                {
                    AddCharacterShadow(EventScript.MainCharacter, Direction);
                }
            }
            else if (Fishing.IsActive)
            {
                AddEventShadow(Fishing.Angler.Character, Direction);
            }

            if (Villagers != null)
            {
                foreach (GeoramaVillager ActiveSlot in Villagers.ArraySlot)
                {
                    if (ActiveSlot.IsNearCamera)
                    {
                        AddEventShadow(ActiveSlot.Character, Direction);
                    }
                }
            }

            if (IsTown)
            {
                Shadows.DrawTown(Camera.View, Camera.Projection);
            }
            else
            {
                Shadows.Draw(Camera.View, Camera.Projection);
            }
        }

        /// <summary>
        /// A town map's own shadows, its houses' and trees', drawn once the characters are, so that they fall on them too (EditLoop's
        /// CEditGround::DrawShadow): the near parts', then the far ones', fainter; all of them faint and at once in the building mode.
        /// </summary>
        private void DrawMapShadows()
        {
            if (SceneMap == null || (EventScript.IsRunning && EventScript.AreShadowsHidden))
            {
                return;
            }

            Vector3 Direction = DungeonShadows.GetTownDirection(GetDrawnLighting().ArrayLightDirection[0]);
            if (Floor.IsEditView)
            {
                DrawMapShadows(Direction, -MapShadowReach, MapShadowReach, DungeonPartSet.DefaultShadowFarShade);
                return;
            }

            if (Floor.PartSet.ShadowLevel > 0)
            {
                DrawMapShadows(Direction, -MapShadowReach, Floor.PartSet.ShadowNear, Floor.PartSet.ShadowNearShade);
            }

            if (Floor.PartSet.ShadowLevel > 1)
            {
                DrawMapShadows(Direction, Floor.PartSet.ShadowNear, Floor.PartSet.ShadowFar, Floor.PartSet.ShadowFarShade);
            }
        }

        private void DrawMapShadows(Vector3 Direction, float Near, float Far, int TakenShade)
        {
            Shadows.Begin();
            Floor.AddPartShadows(Shadows, Camera.View, Direction, Near, Far);
            Shadows.DrawMap(Camera.View, Camera.Projection, DungeonShadows.GetKeptColor(TakenShade));
        }

        /// <summary>
        /// The character with the rod in the player's place; a program that runs draws it itself, as the town's main character.
        /// </summary>
        private void DrawAngler()
        {
            if (Fishing.IsActive && !EventScript.IsRunning)
            {
                Fishing.Angler.Character.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
            }
        }

        private void AddEventShadow(DungeonEventCharacter ShadowCharacter, Vector3 Direction)
        {
            if (ShadowCharacter != null && ShadowCharacter.IsDrawn)
            {
                AddCharacterShadow(ShadowCharacter, Direction);
            }
        }

        private void AddCharacterShadow(DungeonEventCharacter ShadowCharacter, Vector3 Direction)
        {
            if (ShadowCharacter == null || !ShadowCharacter.IsShadowDrawn || ShadowCharacter.ActiveModel == null || ShadowCharacter.ShadowDefinition == null)
            {
                return;
            }

            ShadowMesh EventShadowMesh;
            CharacterModel EventShadowModel = GetEventShadowModel(ShadowCharacter.ShadowDefinition, out EventShadowMesh);
            if (EventShadowModel == null)
            {
                return;
            }

            if (ShadowCharacter.ShadowDefinition != ShadowCharacter.ActiveDefinition)
            {
                ShadowCharacter.Pose();
                Shadows.AddBodyCaster(EventShadowMesh, ShadowCharacter.ActiveModel, ShadowCharacter.ShadowWorld,
                    ShadowCharacter.Position.Y - DungeonEventCharacter.ShadowDrop, Direction);
                return;
            }

            ShadowCharacter.Pose(EventShadowModel);
            Shadows.AddCaster(EventShadowMesh, EventShadowModel, ShadowCharacter.ShadowWorld, ShadowCharacter.Position.Y - DungeonEventCharacter.ShadowDrop,
                Direction);
        }

        /// <summary>
        /// The SHADOW_MODEL of an event character's cfg, from its pack, and the volume mesh built from it.
        /// </summary>
        private CharacterModel GetEventShadowModel(DungeonEventModel Definition, out ShadowMesh Mesh)
        {
            Mesh = null;
            string ShadowPath = BrightSkyContent.GetPackedModelPath(Definition.PackPath, Definition.ShadowModelName);
            if (!File.Exists(ShadowPath))
            {
                return null;
            }

            CharacterModel ShadowModel = GetOptionalModel(ShadowPath);
            if (!DicShadowMeshByPath.TryGetValue(ShadowPath, out Mesh))
            {
                Mesh = new ShadowMesh(ShadowPath);
                DicShadowMeshByPath.Add(ShadowPath, Mesh);
            }

            return ShadowModel;
        }

        /// <summary>
        /// A monster close enough to the camera's target to be drawn.
        /// </summary>
        private bool IsMonsterInView(DungeonMonster ActiveMonster)
        {
            return (ActiveMonster.Position - Camera.Target).Length() <= DungeonFloor.DrawDistance;
        }

        private CharacterModel GetCharacterModel(string ModelPath)
        {
            CharacterModel LoadedModel;
            if (DicModelByPath.TryGetValue(ModelPath, out LoadedModel))
            {
                return LoadedModel;
            }

            if (!CheckFile(ModelPath))
            {
                return null;
            }

            LoadedModel = new CharacterModel(GraphicsDevice, Content, ModelPath);
            DicModelByPath.Add(ModelPath, LoadedModel);
            return LoadedModel;
        }

        /// <summary>
        /// Every floor shares the models loaded for the dungeon, so they are freed only here.
        /// </summary>
        public override void Unload()
        {
            foreach (DungeonMonster UnloadedMonster in ListMonster)
            {
                ReleaseMonsterTextures(UnloadedMonster);
            }

            TrapCircles.SetModel(null, null, new List<MonsterTextureGroup>());
            if (Story != null)
            {
                Story.Release();
                Story = null;
            }

            CloseTitle();
            ReleasePlayerTextures();
            if (DepthBlur != null)
            {
                DepthBlur.Dispose();
                DepthBlur = null;
            }
            if (EditedScene != null)
            {
                EditedScene.End();
            }

            foreach (CharacterModel LoadedModel in DicModelByPath.Values)
            {
                if (LoadedModel != null)
                {
                    LoadedModel.Dispose();
                }
            }

            DicModelByPath.Clear();
            HeldWeaponModelName = string.Empty;
            HeldWeaponModel = null;
            MapTextures.Clear();
            foreach (Animated3DModel FloorModel in DicFloorModelByPath.Values)
            {
                if (FloorModel != null)
                {
                    FloorModel.Dispose();
                }
            }

            DicFloorModelByPath.Clear();
            if (SoundPlayer != null)
            {
                SoundPlayer.Release();
            }

            if (MusicPlayer != null)
            {
                MusicPlayer.Release();
            }
        }

        /// <summary>
        /// A script's door is for the player who waits in the same place too.
        /// </summary>
        private void TakeOtherThroughDoor()
        {
            if (!IsSecondPlayerIn || GetOtherSeat(ActiveSeat).Place != ActiveSeat.Place)
            {
                return;
            }

            LeadWithSeat(ActiveSeat);
            GetOtherSeat(ActiveSeat).LeftFloor = null;
            ActiveSeat.IsDoorForBoth = true;
        }

        /// <summary>
        /// Builds a new random floor, puts Toan on its stairs and spreads its monsters. One of them carries the gate key.
        /// The boss floor is the fixed map instead: Toan arrives at its marker and the boss appears where its script puts it.
        /// </summary>
        /// <summary>
        /// The jump the program that ended asked for: the next floor, a map (_MAP_JUMP), or out (_WORLD_MAP in a town).
        /// </summary>
        private void FollowMapJump()
        {
            DungeonEventScript EndedScript = EventScript;
            DungeonEventScript.MapJumps Jump = EndedScript.MapJump;
            EndedScript.MapJump = DungeonEventScript.MapJumps.None;
            if (Jump == DungeonEventScript.MapJumps.NextFloor)
            {
                // Program 100 builds the floor _SET_DUNGEON_FLOOR gave (_GET_DUNGEON_FLOOR), as the Dark Genie's defeat program brings the
                // player back to floor 25 for the next stage; else the next one.
                if (EndedScript.MapJumpFloor != DungeonEventScript.NoJumpFloor)
                {
                    FloorNumber = EndedScript.MapJumpFloor + 1;
                }
                else
                {
                    ++FloorNumber;
                }

                StartFloor();
            }
            else if (Jump == DungeonEventScript.MapJumps.Map)
            {
                IsMusicKeptOnJump = EndedScript.IsJumpMusicKept;
                IsFloorMusicHeld = EndedScript.IsFloorMusicHeld;
                JumpToMap(EndedScript.MapJumpMap, EndedScript.MapJumpEvent, EndedScript.MapJumpFloor);
                IsMusicKeptOnJump = false;
                IsFloorMusicHeld = false;
            }
            else if (Jump == DungeonEventScript.MapJumps.Interior)
            {
                TakeOtherThroughDoor();
                StartDoorIn(null, EndedScript.MapJumpInterior, EndedScript.MapJumpEntrance, EndedScript.MapJumpEvent);
            }
            else if (Jump == DungeonEventScript.MapJumps.Outside)
            {
                TakeOtherThroughDoor();
                StartDoorOut(null, EndedScript.MapJumpEvent);
            }
            else
            {
                ReturnToEntrance();
            }
        }

        /// <summary>
        /// _MAP_JUMP once the program that asked for it ends: a scene map of the dungeon runs its event; the dungeon's own map comes back on
        /// the floor _SET_DUNGEON_FLOOR gave, counted from 0, as the church's scenes send the player to the Ice Queen's floor; another
        /// dungeon's scene map or map loads that dungeon first, as the Moon Sea's robot flies on to Dark Heaven Castle (map 39); any other map
        /// is outside the dungeon.
        /// </summary>
        private void JumpToMap(int MapNumber, int MapEvent, int JumpFloor)
        {
            if (MapNumber == EndingSaveMap)
            {
                // GameFollowMapJump's 1000 (SAVE_MENU_MODE_ENDING): InitMenuSave sets the clear word at once; the board's save writes it alone
                // (MC_OPERATION_SAVE_CONFIG), no game file, and the player goes on from an earlier save. Then the title.
                IsGameCleared = true;
                IsEndingSave = true;
                LeaveSceneMap();
                ReturnToEntrance();
                LoadBoard.Open(SaveBoardMenu.MenuModes.Save, BrightSkySaveFile.ReadAll(), BrightSkySaveFile.ReadLastSlot(), ArrayEditMenuMessage);
                return;
            }

            OldMapNumber = GetShownMapNumber();
            DungeonSceneMap JumpSceneMap = FloorSetup.GetSceneMap(MapNumber);
            if (JumpSceneMap != null)
            {
                StartSceneMap(JumpSceneMap, MapEvent);
                return;
            }

            int OtherDungeon = FindSceneMapDungeon(MapNumber, out JumpSceneMap);
            if (OtherDungeon < 0 && MapNumber >= DungeonFloorSetup.FirstDungeonMapNumber)
            {
                OtherDungeon = FindDungeonIndex(MapNumber - DungeonFloorSetup.FirstDungeonMapNumber);
            }

            if (OtherDungeon >= 0 && OtherDungeon != DungeonIndex)
            {
                LeaveSceneMap();
                if (!LoadDungeon(OtherDungeon))
                {
                    return;
                }

                if (JumpSceneMap != null)
                {
                    StartSceneMap(JumpSceneMap, MapEvent);
                    return;
                }
            }

            LeaveSceneMap();
            if (MapNumber == FloorSetup.MapNumber && JumpFloor != DungeonEventScript.NoJumpFloor)
            {
                FloorNumber = JumpFloor + 1;
                if (!IsLifeKept)
                {
                    RecoverParty();
                }

                IsLifeKept = false;
                StartFloor();
                return;
            }

            ReturnToEntrance();
            if (MapNumber == FloorSetup.MapNumber)
            {
                // Program 100 with no floor and no old floor: _OPEN_ENTRANCE_WINDOW, the floor choice (the Demon Shaft's lift, the castle's way in).
                EntranceMenu.OpenFloors();
            }
        }

        /// <summary>
        /// EdMapJump to a scene map: the floor's monsters, boxes, Atla, drops and markers go, the map's models, lights and background come up,
        /// and its script runs the event, the dungeon's script kept for the jump back. Toan is not drawn there, nor the HUD; the scenes load
        /// their own stand-in.
        /// </summary>
        private void StartSceneMap(DungeonSceneMap NewSceneMap, int MapEvent)
        {
            LeadWithSeat(ActiveSeat);
            if (!CheckFile(BrightSkyContent.DataPath + NewSceneMap.EventScriptPath + MonsterScript.FileExtension)
                || !CheckFile(BrightSkyContent.DataPath + NewSceneMap.ConfigPath))
            {
                LeaveSceneMap();
                ReturnToEntrance();
                return;
            }

            if (MapEvent == DungeonEventScript.NoMapEvent)
            {
                ShowAreaCard(NewSceneMap.MapNumber - 1);
            }

            LeaveHouse();
            KeepTownTime();
            ClearTown();
            Fishing.End();
            if (ActiveShop != null)
            {
                ActiveShop.CloseAtOnce();
            }

            if (SceneMap == null)
            {
                DungeonScript = EventScript;
                LoseFloorKeys();
                if (!IsLifeKept)
                {
                    RecoverParty();
                }
            }

            // EditExit: the music stops with the map left, unless its program kept it (_MAP_JUMP_BGM_STOP).
            if (!IsMusicKeptOnJump)
            {
                Music.Play(DungeonMusic.NoMusic);
            }

            SceneMap = NewSceneMap;
            IsAutoSaveDue = NewSceneMap.IsWalkable && IsGameStarted;
            SetVisitedMap.Add(NewSceneMap.MapNumber - 1);
            Color LastFadeColor = EventScript.FadeColor;
            EventScript = new DungeonEventScript(new MonsterScript(NewSceneMap.EventScriptPath), Dungeon, this, GameRandom);
            EventScript.SetArrivalFade(LastFadeColor);
            EventScript.SetTownWindows(ArrayTownWindowSetting);
            ReadMapMessages(NewSceneMap);
            bool HasTalkMessages = File.Exists(BrightSkyContent.DataPath + NewSceneMap.TalkMessagePath);
            if (HasTalkMessages)
            {
                EventScript.SetTalkMessages(File.ReadAllBytes(BrightSkyContent.DataPath + NewSceneMap.TalkMessagePath));
            }

            LoadPlayerTextures();
            EventScript.SetMainCharacterBase(DungeonSceneMap.MainCharacterPackPath, DungeonSceneMap.MainCharacterConfigName, PlayerTextures);
            if (PlayerTextures == null)
            {
                AddScriptWarning("No main character " + DungeonSceneMap.MainCharacterPackPath + " " + DungeonSceneMap.MainCharacterConfigName);
            }

            WeaponTrail.Reset();
            InterludeMap = null;
            EventMarker = null;
            HitMarker = null;
            DisposeFloorSky();
            Floor = new DungeonFloor(GraphicsDevice, Content, NewSceneMap, DicFloorModelByPath, MapTextures);
            // EditLoad: the map opens at the time kept.
            if (!Floor.PartSet.IsTimeStopped)
            {
                Floor.PartSet.Clock = TownTime;
                Floor.PartSet.ApplyClock();
            }

            TownPeriod = DungeonPartSet.GetTimePeriod(Floor.PartSet.Clock);
            LoadMapFlags();
            Thunder.Reset();
            // SndSoundLoad: a town map's SOUND_SET, its placed sounds' set; without one the set loaded stays.
            if (Floor.PartSet.SoundSetNumber != DungeonPartSet.NoSoundSet)
            {
                SetSoundSet(Floor.PartSet.SoundSetNumber);
            }
            else
            {
                // EditExit: the ambience of the map left stops all the same.
                Music.StopAmbient();
            }

            foreach (string MissingModelPath in Floor.ListMissingModelPath)
            {
                ListLoadError.Add("Missing " + MissingModelPath);
            }

            // A map of scenes only, as the robot's inside (s31), or with no one living there, as the Moon Sea's entrance (s27), has no talk
            // messages.
            if (!HasTalkMessages && NewSceneMap.IsWalkable && (Floor.ListMapNpc.Count > 0 || Floor.Georama != null))
            {
                AddScriptWarning("No talk messages " + NewSceneMap.TalkMessagePath);
            }

            LoadMotionParts();
            MiniMapSheet = null;
            Boxes.Clear();
            TrapCircles.Clear();
            AtlaBalls.Clear();
            EventAtla = null;
            OtherFloorState = null;
            ListPendingStartFunction.Clear();
            PendingStartProgram = DungeonInterludeFloor.NoProgram;
            IsStartFadeInPending = false;
            PendingStartScene = null;
            IsFloorPlayPending = false;
            EventBox = null;
            ListDrop.Clear();
            StolenItems.Clear();
            ClearFloorMonsters();
            Player.Position = Vector3.Zero;
            Player.Facing = 0f;
            Player.ResetMovePower();
            Camera.Reset(Player.Position, Player.Facing);
            TownWalkTicks = 0;
            TownPadBits = 0;
            Player.IsInTown = NewSceneMap.IsWalkable;
            GeoramaEdit.Close();
            if (Floor.Georama != null)
            {
                OpenTownGeorama(NewSceneMap);
                ShownGeoramaRevision = Floor.Georama.Revision;
                // EdCreateVillagerTable as the town opens; the start program loads the hour's villagers (_LOAD_VILLAGER).
                Villagers = new GeoramaVillagers(Floor.Georama.MapInfo, Floor.Georama.Town, GameRandom);
            }
            else if (NewSceneMap.IsWalkable && !NewSceneMap.IsInterior && Floor.PartSet.Georama.ListVillager.Count > 0)
            {
                // A town map with no georama keeps its PEOPLE2 villagers (Dark Heaven Castle's Fairy King): they stand at their VILLAGER records.
                Villagers = new GeoramaVillagers(Floor.PartSet.Georama, null, GameRandom);
            }

            // EditInit: a town arrived in without an event plays its own music (BGM_NO), another one than usual after the opening; an event starts in silence
            // and brings its music itself.
            TownMusic = Music.MusicSet;
            if (NewSceneMap.IsWalkable && Floor.PartSet.MusicNumber != DungeonPartSet.NoMusic
                && (MapEvent == DungeonEventScript.NoMapEvent || MapEvent == DungeonFloorSetup.LeaveMapProgram))
            {
                TownMusic = Floor.PartSet.MusicNumber;
                if (IsOpeningOver)
                {
                    TownMusic = AfterOpeningMusic;
                }

                PlayMusic(TownMusic);
            }

            IsOpeningOver = false;

            // MapJump(map, -1): EditInit runs program 128.
            if (MapEvent == DungeonEventScript.NoMapEvent)
            {
                MapEvent = DungeonFloorSetup.LeaveMapProgram;
            }

            if (!EventScript.HasProgram(MapEvent))
            {
                AddScriptWarning(NewSceneMap.EventScriptPath + " has no program " + MapEvent);
                LeaveSceneMap();
                ReturnToEntrance();
                return;
            }

            StartProgramEvent(MapEvent, DungeonEventScript.BoxActionMode, false);
        }

        /// <summary>
        /// EditLoop's SetNowTime: the time of the map the player is on, unless its time stands still.
        /// </summary>
        private void KeepTownTime()
        {
            DungeonFloor TimeFloor = Floor;
            if (TownFloor != null)
            {
                TimeFloor = TownFloor;
            }

            if (SceneMap != null && TimeFloor != null && !TimeFloor.PartSet.IsTimeStopped)
            {
                TownTime = TimeFloor.PartSet.Clock;
            }
        }

        /// <summary>
        /// Back from a scene map: the dungeon's event script runs the floors again.
        /// </summary>
        private void LeaveSceneMap()
        {
            if (SceneMap == null)
            {
                return;
            }

            LeaveHouse();
            KeepTownTime();
            ClearTown();
            SceneMap = null;
            EventScript = DungeonScript;
            DungeonScript = null;
        }

        /// <summary>
        /// Program 100 on a boss floor with an arrival scene, while the story number 0 is below the scene's: without the scene's flag the player
        /// goes to the scene, which comes back to this floor once it set the flag; with it, the flag is cleared and the floor starts.
        /// </summary>
        private bool StartArrivalScene()
        {
            foreach (DungeonFloorScene ActiveScene in FloorSetup.ListFloorScene)
            {
                DungeonSceneMap FloorSceneMap = FloorSetup.GetSceneMap(ActiveScene.SceneMap);
                if (ActiveScene.FloorNumber == FloorNumber && FloorSceneMap != null && !IsGameFlagSet(ActiveScene.GameFlag))
                {
                    SetGameFlag(ActiveScene.GameFlag, true);
                    // _NO_STATUS_RECOVER: the scene between two floors heals nobody.
                    IsLifeKept = true;
                    StartSceneMap(FloorSceneMap, ActiveScene.SceneEvent);
                    return true;
                }
            }

            if (FloorNumber != FloorSetup.BossFloorNumber)
            {
                return false;
            }

            if (ChooseBossStage())
            {
                return true;
            }

            DungeonBossFloor BossFloor = FloorSetup.GetActiveBossFloor();
            DungeonSceneMap ArrivalSceneMap = FloorSetup.GetSceneMap(BossFloor.ArrivalSceneMap);
            if (ArrivalSceneMap == null || GetGameIntFlag(StoryIntFlag) >= BossFloor.ArrivalSceneStory)
            {
                return false;
            }

            if (IsGameFlagSet(BossFloor.ArrivalSceneFlag))
            {
                SetGameFlag(BossFloor.ArrivalSceneFlag, false);
                return false;
            }

            StartSceneMap(ArrivalSceneMap, BossFloor.ArrivalSceneEvent);
            return true;
        }

        /// <summary>
        /// Program 100's stage machine (DungeonBossFloor.ListNextStage): the boss floor's stage by its game int, 1 for a fresh arrival unless
        /// the kept flag says a stage was just won; while the int is 0 the first arrival goes to the scene map instead. Returns whether it did.
        /// </summary>
        private bool ChooseBossStage()
        {
            DungeonBossFloor BaseFloor = FloorSetup.BossFloor;
            FloorSetup.BossStage = DungeonFloorSetup.FirstBossStage;
            if (BaseFloor.StageIntFlag == DungeonBossFloor.NoFlag)
            {
                return false;
            }

            int Stage = GetGameIntFlag(BaseFloor.StageIntFlag);
            if (Stage == 0)
            {
                SetGameIntFlag(BaseFloor.StageIntFlag, DungeonFloorSetup.FirstBossStage);
                SetGameFlag(BaseFloor.StageKeptFlag, false);
                DungeonSceneMap FirstVisitMap = FloorSetup.GetSceneMap(BaseFloor.FirstVisitSceneMap);
                if (FirstVisitMap != null)
                {
                    StartSceneMap(FirstVisitMap, DungeonEventScript.NoMapEvent);
                    return true;
                }
            }

            if (!IsGameFlagSet(BaseFloor.StageKeptFlag))
            {
                Stage = DungeonFloorSetup.FirstBossStage;
                SetGameIntFlag(BaseFloor.StageIntFlag, Stage);
            }

            SetGameFlag(BaseFloor.StageKeptFlag, false);
            FloorSetup.BossStage = Stage;
            if (FloorSetup.GetActiveBossFloor().StageStory != DungeonBossFloor.NoStory)
            {
                SetGameIntFlag(StoryIntFlag, FloorSetup.GetActiveBossFloor().StageStory);
            }

            return false;
        }

        private void StartFloor()
        {
            LeadWithSeat(ActiveSeat);
            if (StartArrivalScene())
            {
                return;
            }

            ShowAreaCard(AreaCard.FirstDungeonMap + FloorSetup.Number);
            LoseFloorKeys();
            WeaponTrail.Reset();
            Player.IsInTown = false;
            Player.IsInHouse = false;
            Player.Sounds.Reset();
            if (SoundPlayer != null)
            {
                SoundPlayer.StopAll();
            }

            SetSoundSet(FloorSetup.GetSoundSet(FloorNumber));

            DungeonAmbience.Start(Player.Sounds, FloorSetup.ArrayAmbientSound);

            bool IsBossFloor = FloorNumber == FloorSetup.BossFloorNumber;
            DisposeFloorSky();
            InterludeMap = FloorSetup.GetInterludeMap(FloorNumber);
            EventMarker = null;
            HitMarker = null;
            if (EventScript != null)
            {
                EventScript.ClearFade();
                EventScript.ClearProgram = DungeonEventScript.NoProgram;
            }

            StartFloorMusic(IsBossFloor);
            DrawRubyElement(IsBossFloor);
            if (IsBossFloor)
            {
                DungeonBossFloor BossFloor = FloorSetup.GetActiveBossFloor();
                Floor = new DungeonFloor(GraphicsDevice, Content, BossFloor.PartPackPath, BossFloor.PartConfigPath, BossFloor.StartMarkerName,
                    BossFloor.GetSwitchObjectNames(), DicFloorModelByPath, MapTextures);
                foreach (string HiddenObjectName in BossFloor.ListHiddenObjectName)
                {
                    Floor.SetObjectShown(HiddenObjectName, false);
                }
            }
            else if (InterludeMap != null)
            {
                Floor = new DungeonFloor(GraphicsDevice, Content, InterludeMap.PartPackPath, InterludeMap.PartConfigPath, InterludeMap.StartMarkerName,
                    InterludeMap.ListSwitchObjectName, DicFloorModelByPath, MapTextures);
                foreach (KeyValuePair<string, Vector3> ActiveOffset in InterludeMap.DicStartOffsetByObject)
                {
                    Floor.SetObjectOffset(ActiveOffset.Key, ActiveOffset.Value);
                }
            }
            else
            {
                Floor = new DungeonFloor(GraphicsDevice, Content, FloorSetup, FloorNumber, Dungeon, DungeonFloorLayout.GetRandomSeed(GameRandom), StoryPartyCount,
                    DicFloorModelByPath, MapTextures);
            }

            // GameInit: the dungeon's Atla are spread over its floors on its first visit (BtAtraListMake).
            if (ListDungeonRecord[DungeonIndex].FloorReached == DungeonRecord.NotEntered)
            {
                ListDungeonRecord[DungeonIndex].MakeAtlaList(Dungeon, GameRandom);
            }

            ListDungeonRecord[DungeonIndex].EnterFloor(FloorNumber);

            MiniMapSheet = null;
            if (Floor.Layout != null)
            {
                MiniMap.Reset(Floor.Layout);
                if (Floor.PartSet.MiniMapName.Length > 0)
                {
                    MiniMapSheet = Interface.GetCharacterSheet(GraphicsDevice, Floor.PartSet.MiniMapName, ListLoadError);
                }
            }

            Boxes.Clear();
            if (Floor.Layout != null || InterludeMap != null)
            {
                ListLoadError.AddRange(Boxes.Load(Floor, GraphicsDevice, Content, Floor.PartPackPath));
            }

            if (Floor.Layout != null)
            {
                PlaceRoomKeyBox();
                Boxes.Place(Floor, Dungeon, FloorNumber, GameRandom, GetWeaponCounts());
            }

            // buildEventData: the trap circles come after the boxes and before the Atla, on random floors only.
            TrapCircles.Clear();
            if (Floor.Layout != null)
            {
                TrapCircles.Place(Floor, Boxes.GetBoxPositions(), GameRandom);
            }

            AtlaBalls.Clear();
            EventAtla = null;
            if (Floor.Layout != null || InterludeMap != null)
            {
                ListLoadError.AddRange(AtlaBalls.Load(Floor.Collision));
            }

            if (Floor.Layout != null)
            {
                List<int> ListFloorAtla = ListDungeonRecord[DungeonIndex].ChooseFloorAtla(Dungeon, FloorNumber - 1, GameRandom);
                AtlaBalls.Place(Floor, GetPlacedObjectPositions(), ListFloorAtla, GameRandom);
            }

            // BtCleatRandomMap: the back floor follows the floor, and the event flags start cleared (ClearEventFlag).
            OtherFloorState = null;
            if (Floor.Layout != null)
            {
                EventScript.ClearEventFlags();
                if (!IsBossFloor && InterludeMap == null && Floor.Layout.GetBackFloorEntranceIndex() >= 0)
                {
                    BuildBackFloor();
                }
            }

            foreach (string MissingModelPath in Floor.ListMissingModelPath)
            {
                ListLoadError.Add("Missing " + MissingModelPath);
            }

            StartLimitZone();
            FloorTitle.Start();
            Hud.StartSlide();
            Player.ResetHudShake();
            HealingWater.Reset();
            RunDust.Reset();
            Player.Position = Floor.GetStartPosition();
            Player.Facing = 0f;
            if (IsBossFloor && FloorSetup.GetActiveBossFloor().HasStartPosition)
            {
                Player.Position = FloorSetup.GetActiveBossFloor().StartPosition;
                Player.Facing = FloorSetup.GetActiveBossFloor().StartFacing;
            }

            QueueFloorStart(IsBossFloor);
            LoadMapNpcs();
            if (InterludeMap != null)
            {
                PlaceAtInterludeStart();
            }
            else if (IsBossFloor && FloorSetup.GetActiveBossFloor().HasArrivalOffset)
            {
                PlaceAtBossFloorStart(FloorSetup.GetActiveBossFloor());
            }

            Player.ResetMovePower();
            Camera.Reset(Player.Position, Player.Facing);
            EventBox = null;
            HasMap = false;
            EventBlockTicks = 0;
            HasTrapHit = false;
            HasMagicalCrystal = false;
            ListDroppedGateKeyName.Clear();
            IsDungeonCleared = false;
            RefusedDrop = null;
            IsChampionAnnounced = false;
            IsAutoSaveDue = !IsBossFloor;
            ListDrop.Clear();
            StolenItems.Clear();
            ClearFloorMonsters();
            DungeonMonsterSet FloorMonsterSet = GetFloorMonsterSet();
            LoadFloorMonsters(FloorMonsterSet.GetMonsterPaths());
            if (IsBossFloor && !FloorSetup.GetActiveBossFloor().IsPlacedByScript)
            {
                PlaceBoss(ListFloorMonster);
            }
            else if (Floor.Layout != null)
            {
                PlaceMonsters(ListFloorMonster, FloorMonsterSet.MonsterCount);
            }

            AppearMonsters();

            if (IsBossFloor)
            {
                foreach (DungeonMonster BossMonster in ListMonster)
                {
                    ShowMessage("Floor " + FloorSetup.GetShownFloorNumber(FloorNumber) + ". " + BossMonster.Definition.Name + " awaits.");
                }

                StartBossFloorObjects();

                ShowLimitZoneMessage();
                return;
            }

            if (InterludeMap != null)
            {
                StartInterludeMarkers();
                ShowMessage("Floor " + FloorSetup.GetShownFloorNumber(FloorNumber) + ".");
                ShowLimitZoneMessage();
                return;
            }

            FloorGateKeyItem = FloorSetup.DrawGateKeyItem(GameRandom);
            if (FloorNumber == FloorSetup.KeylessFloor && GetGameIntFlag(StoryIntFlag) >= FloorSetup.KeylessFloorEndStory)
            {
                SetMarkerSwitch(FloorSetup.KeylessFloorProgram, false);
            }

            ChooseKeyHolders();
            if (Options.IsOn(BrightSkyOptions.Rows.Champions))
            {
                IsChampionAnnounced = DungeonChampion.Choose(ListMonster, FloorSetup.Number, Dungeon.GetBoxItemSet(FloorNumber), GameRandom) != null;
            }

            ShowMessage("Floor " + FloorSetup.GetShownFloorNumber(FloorNumber) + ".");

            ShowLimitZoneMessage();
        }

        /// <summary>
        /// The monsters placed come out (and the view levels are set for them).
        /// </summary>
        private void AppearMonsters()
        {
            foreach (DungeonMonster AppearingMonster in ListMonster)
            {
                AppearingMonster.HitValues = Player.HitValues;
                AppearingMonster.Appear(MonsterContext);
            }

            UpdateViewLevel();
        }

        /// <summary>
        /// CleanViewMonstor: the floor's monsters, their shots and the thrown items go, and Toan lets go of his lock.
        /// </summary>
        private void ClearFloorMonsters()
        {
            foreach (DungeonMonster ClearedMonster in ListMonster)
            {
                ReleaseMonsterTextures(ClearedMonster);
            }

            ListMonster.Clear();
            ViewLevel.Clear();
            ListBlast.Clear();
            ListShotHit.Clear();
            foreach (DungeonShotEffect PlayerShotEffect in ListPlayerShotEffect)
            {
                PlayerShotEffect.Clear();
            }

            Pellets.Clear();
            FlameBar.PutOut();
            ListThrownItem.Clear();
            ListItemHit.Clear();
            ListItemBurst.Clear();
            ThrowingItem = null;
            DrinkingItem = null;
            LockOn.LockOff();
        }

        /// <summary>
        /// BtLoadMonstor: the monsters of the paths that can come out, their shots, and the context their scripts run in.
        /// </summary>
        private void LoadFloorMonsters(List<string> ListMonsterPath)
        {
            ListFloorMonster.Clear();
            foreach (string MonsterPath in ListMonsterPath)
            {
                if (!DicMonsterByPath.ContainsKey(MonsterPath))
                {
                    LoadMonster(MonsterPath);
                }

                Monster FloorMonster;
                if (DicMonsterByPath.TryGetValue(MonsterPath, out FloorMonster))
                {
                    ListFloorMonster.Add(FloorMonster);
                }
            }

            DicShotEffectByNumber.Clear();
            foreach (Monster FloorMonster in ListFloorMonster)
            {
                LoadShotEffects(FloorMonster);
            }

            MonsterContext = new MonsterScriptContext(Player, Floor.Collision, GameRandom, ListMonster, DicShotEffectByNumber);
        }

        /// <summary>
        /// BtCleatRandomMap's back floor (UraDungeonMap, buildRandomMap 6 then buildEventData with special 1): built on from the floor's
        /// generator, with boxes from the back floor's lists (no Map nor Magical Crystal), trap circles and a mini map of its own, but no Atla.
        /// It waits for the tram. A back floor without an entrance is dropped.
        /// </summary>
        private void BuildBackFloor()
        {
            DungeonFloor BackFloor = new DungeonFloor(GraphicsDevice, Content, FloorSetup, FloorNumber, Dungeon, Floor, DicFloorModelByPath, MapTextures);
            if (BackFloor.Layout.GetBackFloorEntranceIndex() < 0)
            {
                return;
            }

            foreach (string MissingModelPath in BackFloor.ListMissingModelPath)
            {
                ListLoadError.Add("Missing " + MissingModelPath);
            }

            DungeonTreasureBoxes BackBoxes = new DungeonTreasureBoxes();
            ListLoadError.AddRange(BackBoxes.Load(BackFloor, GraphicsDevice, Content, BackFloor.PartPackPath));
            BackBoxes.Place(BackFloor, Dungeon, FloorNumber, GameRandom, GetWeaponCounts());

            List<DungeonTrapCircle> ListFrontCircle = new List<DungeonTrapCircle>(TrapCircles.ListCircle);
            TrapCircles.Clear();
            TrapCircles.Place(BackFloor, BackBoxes.GetBoxPositions(), GameRandom);
            List<DungeonTrapCircle> ListBackCircle = new List<DungeonTrapCircle>(TrapCircles.ListCircle);
            TrapCircles.SetCircles(ListFrontCircle);

            DungeonAtlaBalls BackAtlaBalls = new DungeonAtlaBalls();
            ListLoadError.AddRange(BackAtlaBalls.Load(BackFloor.Collision));
            DungeonMiniMap BackMiniMap = new DungeonMiniMap();
            BackMiniMap.Reset(BackFloor.Layout);
            OtherFloorState = new DungeonFloorState(BackFloor, BackBoxes, ListBackCircle, BackAtlaBalls, BackMiniMap, new List<DungeonDrop>());
        }

        /// <summary>
        /// GAME_TASK_URA_SWAP: the floor the tram leaves keeps its boxes (less the mimics', RsetMimicEvent), circles, Atla, mini map and the
        /// items lying on it; its monsters go. On the floor it arrives at, the monsters are laid out again (ArrangementPos): 8 from the back
        /// floor's list on a back floor, the floor's 15 otherwise, picked alike whatever their rates. Back on the floor, the gate key goes to a
        /// monster again if the party has none and none lies on the floor (SetKey).
        /// </summary>
        public void SwapBackFloor()
        {
            if (OtherFloorState == null)
            {
                AddScriptWarning("_SET_URA_DUNGEON: floor " + FloorNumber + " has no back floor");
                return;
            }

            Boxes.RemoveMimicBoxes();
            DungeonFloorState ArrivingState = OtherFloorState;
            OtherFloorState = new DungeonFloorState(Floor, Boxes, TrapCircles.ListCircle, AtlaBalls, MiniMap, ListDrop);
            Floor = ArrivingState.Floor;
            Boxes = ArrivingState.Boxes;
            TrapCircles.SetCircles(ArrivingState.ListTrapCircle);
            AtlaBalls = ArrivingState.AtlaBalls;
            MiniMap = ArrivingState.MiniMap;
            ListDrop.Clear();
            ListDrop.AddRange(ArrivingState.ListDrop);

            ClearFloorMonsters();
            DungeonMonsterSet FloorMonsterSet = GetFloorMonsterSet();
            LoadFloorMonsters(FloorMonsterSet.GetMonsterPaths());
            PlaceMonsters(ListFloorMonster, FloorMonsterSet.MonsterCount);
            if (!Floor.IsBackFloor)
            {
                ChooseKeyHolders();
            }

            AppearMonsters();
            LoadMapNpcs();
        }

        /// <summary>
        /// Program 100 on an interlude floor: the event places of a program go off once its story flag is set, such as the snake's once it
        /// was beaten, and its boxes are placed (_SET_IBOX), such as the cave's gate key on floor 8.
        /// </summary>
        /// <summary>
        /// Program 100 on a boss floor: the objects shown by their flags (the King's Curse's signets on their stands) and, with all of them set,
        /// the event places of the return program switched on.
        /// </summary>
        private void StartBossFloorObjects()
        {
            DungeonBossFloor BossFloor = FloorSetup.GetActiveBossFloor();
            StartBossFloorFlags(BossFloor);
            if (BossFloor.DicShownObjectByGameFlag.Count == 0)
            {
                return;
            }

            bool IsEveryFlagSet = true;
            foreach (KeyValuePair<int, string> ActiveObject in BossFloor.DicShownObjectByGameFlag)
            {
                if (IsGameFlagSet(ActiveObject.Key))
                {
                    Floor.SetObjectShown(ActiveObject.Value, true);
                }
                else
                {
                    IsEveryFlagSet = false;
                }
            }

            if (IsEveryFlagSet && BossFloor.ReturnProgram != DungeonInterludeFloor.NoProgram)
            {
                SetMarkerSwitch(BossFloor.ReturnProgram, true);
            }
        }

        /// <summary>
        /// Program 100's boss block by flags (the Coliseum): the boss beaten, its objects, map characters and programs go; the fight started or
        /// the ticket given, its gate stands open, the gate's item event takes no more items and the fight's program waits.
        /// </summary>
        private void StartBossFloorFlags(DungeonBossFloor BossFloor)
        {
            foreach (KeyValuePair<string, Vector3> ActiveOffset in BossFloor.DicStartObjectOffset)
            {
                Floor.SetObjectOffset(ActiveOffset.Key, ActiveOffset.Value);
            }

            foreach (DungeonBossFlagState ActiveState in BossFloor.ListFlagState)
            {
                if (IsGameFlagSet(ActiveState.GameFlag))
                {
                    ApplyBossFlagState(ActiveState);
                }
            }

            if (BossFloor.DefeatStory != DungeonBossFloor.NoStory && GetGameIntFlag(StoryIntFlag) >= BossFloor.DefeatStory)
            {
                foreach (KeyValuePair<string, Vector3> ActiveOffset in BossFloor.DicStartObjectOffset)
                {
                    Floor.SetObjectOffset(ActiveOffset.Key, ActiveOffset.Value);
                }

                foreach (int Program in BossFloor.ListDefeatFlagOffProgram)
                {
                    SetMarkerSwitch(Program, false);
                }

                return;
            }

            if (BossFloor.DefeatFlag != DungeonBossFloor.NoFlag && IsGameFlagSet(BossFloor.DefeatFlag))
            {
                foreach (string HiddenName in BossFloor.ListDefeatFlagHiddenObjectName)
                {
                    Floor.SetObjectShown(HiddenName, false);
                }

                foreach (int NpcIndex in BossFloor.ListDefeatFlagHiddenMapNpc)
                {
                    if (NpcIndex >= 0 && NpcIndex < Floor.ListMapNpc.Count)
                    {
                        Floor.ListMapNpc[NpcIndex].IsVisible = false;
                    }
                }

                foreach (int Program in BossFloor.ListDefeatFlagOffProgram)
                {
                    SetMarkerSwitch(Program, false);
                }

                return;
            }

            bool IsOpen = false;
            foreach (int OpenFlag in BossFloor.ListOpenFlag)
            {
                IsOpen |= IsGameFlagSet(OpenFlag);
            }

            if (!IsOpen)
            {
                return;
            }

            foreach (KeyValuePair<string, Vector3> ActiveTurn in BossFloor.DicOpenObjectTurn)
            {
                Floor.SetObjectRotation(ActiveTurn.Key, ActiveTurn.Value);
            }

            foreach (int Program in BossFloor.ListOpenHeldProgram)
            {
                ReleaseItemEvent(Program);
            }

            foreach (int Program in BossFloor.ListOpenOnProgram)
            {
                SetMarkerSwitch(Program, true);
            }
        }

        private void ApplyBossFlagState(DungeonBossFlagState ActiveState)
        {
            foreach (KeyValuePair<string, Vector3> ActiveOffset in ActiveState.DicObjectOffset)
            {
                Floor.SetObjectOffset(ActiveOffset.Key, ActiveOffset.Value);
            }

            foreach (string ShownName in ActiveState.ListShownObjectName)
            {
                Floor.SetObjectShown(ShownName, true);
            }

            foreach (string HiddenName in ActiveState.ListHiddenObjectName)
            {
                Floor.SetObjectShown(HiddenName, false);
            }

            foreach (int NpcIndex in ActiveState.ListShownMapNpc)
            {
                SetMapNpcVisible(NpcIndex, true);
            }

            foreach (int Program in ActiveState.ListOnProgram)
            {
                SetMarkerSwitch(Program, true);
            }

            foreach (int Program in ActiveState.ListOffProgram)
            {
                SetMarkerSwitch(Program, false);
            }
        }

        private void StartInterludeMarkers()
        {
            foreach (KeyValuePair<int, bool> ActiveSwitch in InterludeMap.DicStartSwitchByProgram)
            {
                SetMarkerSwitch(ActiveSwitch.Key, ActiveSwitch.Value);
            }

            foreach (KeyValuePair<int, int> ActiveFlag in InterludeMap.DicSwitchedOffProgramByGameFlag)
            {
                if (IsGameFlagSet(ActiveFlag.Key))
                {
                    SetMarkerSwitch(ActiveFlag.Value, false);
                }
            }

            foreach (DungeonStartBox ActiveBox in InterludeMap.ListStartBox)
            {
                DungeonBoxItem StartItem = Dungeon.GetScriptItem(ActiveBox.ItemNumber);
                if (StartItem == null)
                {
                    AddScriptWarning("_SET_IBOX: no item " + ActiveBox.ItemNumber);
                    continue;
                }

                PlaceBox(ActiveBox.Position, StartItem);
            }

            foreach (DungeonStartAtla ActiveAtla in InterludeMap.ListStartAtla)
            {
                DungeonAtla StartAtla = Dungeon.GetAtla(ActiveAtla.AtlaNumber);
                if (IsGameFlagSet(ActiveAtla.GameFlag) && StartAtla != null && !HasAtla(StartAtla.Id))
                {
                    PlaceAtla(ActiveAtla.Position, ActiveAtla.AtlaNumber);
                }
            }

            // Once the floor's scene was seen, the monsters it placed come back, but those that fell; the first placed clears the floor's.
            if (InterludeMap.StartProgram != DungeonInterludeFloor.NoProgram && !IsGameFlagSet(InterludeMap.StartProgramFlag))
            {
                return;
            }

            bool ClearsMonsters = true;
            foreach (DungeonStartMonster ActiveMonster in InterludeMap.ListStartMonster)
            {
                if (!IsGameFlagSet(ActiveMonster.GameFlag))
                {
                    SetupMonster(ActiveMonster.ModelNumber, ActiveMonster.Position, ClearsMonsters, ActiveMonster.Program);
                    ClearsMonsters = false;
                }
            }
        }

        /// <summary>
        /// SearchDataSlotPos2 and CheckCollisionDataHit, once a tick while Toan stands free: the first switched-on event place he stands at
        /// shows the "!" (a hit place the character already answered is passed by). OK at a hit place runs its program in mode 0, asking for
        /// the character's help (and marks it answered when that character pressed); a fading place runs its program as soon as he steps in
        /// (the game's 120-frame fade is cleared by the script's start); SQUARE at a held place runs it in mode 2 (using an item there), else OK
        /// at any place runs it in mode 1. A hit place set off by a weapon runs its program in mode 1.
        /// </summary>
        private bool UpdateMarkers(bool IsAttackPressed)
        {
            EventMarker = null;
            if (HitMarker != null)
            {
                DungeonMapMarker StartedMarker = HitMarker;
                HitMarker = null;
                StartMarkerEvent(StartedMarker, DungeonEventScript.BoxActionMode, false);
                return true;
            }

            if (Floor.ListMarker.Count == 0 || Player.State != DungeonPlayer.PlayerStates.Free || Player.RecoilTicks > 0 || Player.IsFirstPerson)
            {
                return false;
            }

            int CurrentCharacter = GetCurrentCharacter();
            foreach (DungeonMapMarker ActiveMarker in Floor.ListMarker)
            {
                if (!ActiveMarker.IsReachedFrom(Player.Position) || (ActiveMarker.IsHitMarker && ActiveMarker.DoneCharacter == CurrentCharacter))
                {
                    continue;
                }

                EventMarker = ActiveMarker;
                break;
            }

            if (EventMarker == null)
            {
                return false;
            }

            if (EventMarker.IsHitMarker)
            {
                if (!IsAttackPressed || EventBlockTicks > 0)
                {
                    return false;
                }

                if (CurrentCharacter == EventMarker.CharacterNumber)
                {
                    EventMarker.DoneCharacter = CurrentCharacter;
                }

                StartMarkerEvent(EventMarker, DungeonEventScript.HitActionMode, true);
                return true;
            }

            if (EventMarker.Fades)
            {
                StartMarkerEvent(EventMarker, DungeonEventScript.BoxActionMode, false);
                return true;
            }

            if (EventMarker.IsHeld && Pad.InputCommand1Pressed() && EventBlockTicks <= 0)
            {
                StartMarkerEvent(EventMarker, DungeonEventScript.ItemActionMode, false);
                return true;
            }

            if (IsAttackPressed && EventBlockTicks <= 0)
            {
                StartMarkerEvent(EventMarker, DungeonEventScript.BoxActionMode, false);
                return true;
            }

            return false;
        }

        /// <summary>
        /// GAME_TASK_SCRIPT_START for an event place or the floor's monsters gone: Toan lets go of his lock and stands in his standing motion
        /// while the program runs.
        /// </summary>
        private void StartMarkerEvent(DungeonMapMarker StartedMarker, int ActionMode, bool IsCharacterHelp)
        {
            EventScript.SetEventPlace(StartedMarker.Position, StartedMarker.Direction);
            StartProgramEvent(StartedMarker.Program, ActionMode, IsCharacterHelp);
        }

        private void StartProgramEvent(int Program, int ActionMode, bool IsCharacterHelp)
        {
            PrepareScriptEvent();
            if (!EventScript.Start(Program, null, Player.Sounds, ActionMode, IsCharacterHelp))
            {
                EndBoxEvent();
                // A program that ends at once with a jump (s36's 300: _GOTO_INTERIOR into the King's house) goes there.
                if (EventScript.MapJump != DungeonEventScript.MapJumps.None)
                {
                    FollowMapJump();
                }
            }
            else
            {
                StartEditedScene(Program);
            }
        }

        /// <summary>
        /// Shows the scene editor's scene of the program just started, when there is one: the program holds until it is over.
        /// </summary>
        private void StartEditedScene(int Program)
        {
            string ScenePath = EditedScene.FindScene(GetEventScriptPath(), Program);
            if (ScenePath.Length == 0)
            {
                return;
            }

            Dictionary<string, string> DicGivenName = new Dictionary<string, string>();
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                DicGivenName.Add(ActiveMember.Character.Name, ActiveMember.Name);
            }

            string SceneWarning = EditedScene.Start(ScenePath, GraphicsDevice, Content, DicGivenName);
            if (SceneWarning.Length > 0)
            {
                AddScriptWarning(SceneWarning);
                return;
            }

            Player.Sounds.ClearRequests();
        }

        /// <summary>
        /// One tick of the scene editor's scene. Once it is over, the program does what it does to the game and goes on after its own scene.
        /// </summary>
        private void UpdateEditedScene()
        {
            int AnswerStep = 0;
            if ((EventPadDownBits & DungeonEventScript.PadUp) != 0)
            {
                AnswerStep = -1;
            }
            else if ((EventPadDownBits & DungeonEventScript.PadDown) != 0)
            {
                AnswerStep = 1;
            }

            EditedScene.Update(TickSeconds, (EventPadDownBits & DungeonEventScript.PadConfirm) != 0, AnswerStep);
            EventPadDownBits = 0;
            if (EditedScene.IsFinished)
            {
                EditedScene.End();
                EventScript.PassScene();
                if (!EventScript.IsRunning)
                {
                    EndBoxEvent();
                    if (EventScript.MapJump != DungeonEventScript.MapJumps.None)
                    {
                        FollowMapJump();
                        return;
                    }

                    AfterTownProgram();
                }
            }

            StepEventWorld();
        }

        /// <summary>
        /// The game's own camera, for a scene that shows none.
        /// </summary>
        Matrix ICinematicWorld.View
        {
            get
            {
                return Camera.View;
            }
        }

        Matrix ICinematicWorld.Projection
        {
            get
            {
                return Camera.Projection;
            }
        }

        float ICinematicWorld.NearPlane
        {
            get
            {
                return Camera.ActiveNearPlane;
            }
        }

        float ICinematicWorld.FarPlane
        {
            get
            {
                return DungeonCamera.FarPlane;
            }
        }

        CinematicWorldCharacter ICinematicWorld.GetCharacter(string CharacterName)
        {
            return EditedScene.LendCharacter(CharacterName);
        }

        /// <summary>
        /// The event character an edited scene names by its pack and cfg, with the motions of the cfgs named after them, as _LOAD_CHARA makes it.
        /// </summary>
        EditedSceneCharacter IEditedSceneWorld.CreateSceneCharacter(string WorldName)
        {
            DungeonEventCharacter NewCharacter = null;
            int CopyIndex = WorldName.IndexOf(EditedSceneCharacter.CopySeparator);
            if (CopyIndex >= 0)
            {
                WorldName = WorldName.Substring(0, CopyIndex);
            }

            Vector3 AddedLight = EditedSceneCharacter.TakeLight(ref WorldName);
            if (WorldName.IndexOf(EditedSceneCharacter.ConfigSeparator) < 0)
            {
                CharacterModel ObjectModel = GetOptionalModel(EditedScene.ContentFolder + WorldName);
                if (ObjectModel == null)
                {
                    return null;
                }

                NewCharacter = new DungeonEventCharacter(new DungeonEventModel(WorldName, string.Empty, WorldName), ObjectModel);
                NewCharacter.AmbientOffset = AddedLight;
                return new EditedSceneCharacter(NewCharacter);
            }

            foreach (string SetName in WorldName.Split(new string[] { EditedSceneCharacter.SetSeparator }, StringSplitOptions.None))
            {
                string[] ArrayPart = SetName.Split(EditedSceneCharacter.ConfigSeparator);
                if (ArrayPart.Length != 2)
                {
                    return null;
                }

                DungeonEventModel Definition = Dungeon.GetEventModel(ArrayPart[0], ArrayPart[1]);
                if (Definition == null)
                {
                    return null;
                }

                CharacterModel SetModel = GetEventModel(Definition.PackPath, Definition.ModelName);
                if (SetModel == null)
                {
                    return null;
                }

                if (NewCharacter == null)
                {
                    NewCharacter = new DungeonEventCharacter(Definition, SetModel);
                }
                else
                {
                    NewCharacter.SetBaseMotions(Definition, SetModel);
                }
            }

            NewCharacter.AmbientOffset = AddedLight;
            return new EditedSceneCharacter(NewCharacter);
        }

        EditedScenePart IEditedSceneWorld.CreateScenePart(string WorldName)
        {
            int PartIndex;
            List<string> ListObjectName = new List<string>();
            if (!EditedScenePart.ReadName(WorldName, out PartIndex, ListObjectName))
            {
                return null;
            }

            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            if (ActivePart == null)
            {
                return null;
            }

            return new EditedScenePart(Floor, ActivePart, ListObjectName);
        }

        /// <summary>
        /// The map under an edited scene, seen by the scene's camera.
        /// </summary>
        void ICinematicWorld.Draw(CustomSpriteBatch g, Matrix View, Matrix Projection, List<CinematicWorldCharacter> ListLentCharacter)
        {
            Camera.ShowScene(View, Projection);
            EditedScene.PlaceCharacters(ListLentCharacter);
            DrawWorld(g);
        }

        /// <summary>
        /// A function of the dungeon's script that the floor's start calls, run as a program is.
        /// </summary>
        private void StartFunctionEvent(int CodeFunctionOffset)
        {
            PrepareScriptEvent();
            if (!EventScript.StartFunction(CodeFunctionOffset, Player.Sounds))
            {
                EndBoxEvent();
            }
        }

        private void PrepareScriptEvent()
        {
            EventSeat = ActiveSeat;
            EventMarker = null;
            LockOn.LockOff();
            MessageTicksLeft = 0;
            Player.StartScene(Player.Position, Player.Facing);
            EventPlayerSeconds = 0f;
            Player.PoseScene(0, EventPlayerSeconds);
            EventPadDownBits = 0;
            ShownPlayerMotionSerial = 0;
        }

        /// <summary>
        /// What the floor's start runs once it is built: on a random floor (not a back floor) the functions program 100 calls; on an interlude
        /// floor its own, then its scene while its story flag is not set; on the boss floor its start program.
        /// </summary>
        private void QueueFloorStart(bool IsBossFloor)
        {
            ListPendingStartFunction.Clear();
            PendingStartProgram = DungeonInterludeFloor.NoProgram;
            IsStartFadeInPending = false;
            PendingStartScene = null;
            if (IsBossFloor)
            {
                ListPendingStartFunction.AddRange(FloorSetup.GetActiveBossFloor().ListStartFunction);
                PendingStartProgram = FloorSetup.GetActiveBossFloor().StartProgram;
                int StartProgramStory = FloorSetup.GetActiveBossFloor().StartProgramStory;
                if (StartProgramStory != DungeonBossFloor.NoStory && GetGameIntFlag(StoryIntFlag) >= StartProgramStory)
                {
                    PendingStartProgram = DungeonInterludeFloor.NoProgram;
                }
            }
            else if (InterludeMap != null)
            {
                ListPendingStartFunction.AddRange(InterludeMap.ListStartFunction);
                if (!IsGameFlagSet(InterludeMap.StartProgramFlag))
                {
                    PendingStartProgram = InterludeMap.StartProgram;
                }
            }
            else if (!Floor.IsBackFloor)
            {
                ListPendingStartFunction.AddRange(FloorSetup.ListFloorStartFunction);
                PendingStartScene = GetStartScene();
            }

            IsWalkInPlayed = FloorSetup.HasStairWalkIn && ListPendingStartFunction.Count > 0;
            IsWalkInFadingOut = false;
            IsStartFadeInPending = ListPendingStartFunction.Count > 0 && !IsWalkInPlayed;
            IsFloorPlayPending = ListPendingStartFunction.Count > 0 || PendingStartScene != null || PendingStartProgram != DungeonInterludeFloor.NoProgram;
        }

        /// <summary>
        /// F_129a8: the world coord is the start frame (F_8ef8 on in_2), and the player stands at the arrival offset in it, facing its turn.
        /// </summary>
        private void PlaceAtInterludeStart()
        {
            float StartTurn = Floor.GetStartTurn();
            Player.Position = Floor.GetStartPosition() + Vector3.Transform(InterludeMap.ArrivalOffset, Matrix.CreateRotationY(StartTurn));
            Player.Facing = StartTurn;
        }

        private void PlaceAtBossFloorStart(DungeonBossFloor BossFloor)
        {
            float StartTurn = Floor.GetStartTurn();
            Player.Position = Floor.GetStartPosition() + Vector3.Transform(BossFloor.ArrivalOffset, Matrix.CreateRotationY(StartTurn));
            Player.Facing = StartTurn;
        }

        /// <summary>
        /// The floor's scene while its game flag is not set, or null.
        /// </summary>
        private DungeonStartScene GetStartScene()
        {
            foreach (DungeonStartScene ActiveScene in FloorSetup.ListStartScene)
            {
                if (ActiveScene.FloorNumber == FloorNumber && !IsGameFlagSet(ActiveScene.GameFlag))
                {
                    return ActiveScene;
                }
            }

            return null;
        }

        /// <summary>
        /// Program 100's scene on the floor itself: its flag is set first, then its program runs, or its function in the stairs' world coord.
        /// </summary>
        private void PlayStartScene(DungeonStartScene StartScene)
        {
            SetGameFlag(StartScene.GameFlag, true);
            if (StartScene.Program != DungeonStartScene.NoProgram)
            {
                StartProgramEvent(StartScene.Program, DungeonEventScript.BoxActionMode, false);
                return;
            }

            PrepareScriptEvent();
            Vector3 Origin = GetObjectPosition(FloorSetup.StartSceneFrameName);
            float Turn = GetObjectTurn(FloorSetup.StartSceneFrameName);
            if (!EventScript.StartSceneFunction(StartScene, Origin, Turn, Player.Sounds))
            {
                EndBoxEvent();
            }
        }

        /// <summary>
        /// The next of the floor start's functions and program, while no script runs; one that ends at once lets the next start the same tick.
        /// Between the walk in and a scene that does not follow on from it, the screen fades out (_FADE_OUT(10)). True while one runs.
        /// </summary>
        private bool StartPendingFloorEvent()
        {
            while (ListPendingStartFunction.Count > 0 || PendingStartScene != null || PendingStartProgram != DungeonInterludeFloor.NoProgram)
            {
                if (ListPendingStartFunction.Count > 0)
                {
                    int StartFunction = ListPendingStartFunction[0];
                    ListPendingStartFunction.RemoveAt(0);
                    StartFunctionEvent(StartFunction);
                }
                else if (PendingStartScene != null)
                {
                    if (!PendingStartScene.FollowsWalkIn && !IsWalkInFadingOut)
                    {
                        IsWalkInFadingOut = true;
                        EventScript.FadeOut(WalkInFadeOutTicks);
                    }

                    if (IsWalkInFadingOut && !EventScript.IsFadeOver())
                    {
                        return true;
                    }

                    IsWalkInFadingOut = false;
                    DungeonStartScene StartScene = PendingStartScene;
                    PendingStartScene = null;
                    IsStartFadeInPending = false;
                    PlayStartScene(StartScene);
                }
                else
                {
                    int StartProgram = PendingStartProgram;
                    PendingStartProgram = DungeonInterludeFloor.NoProgram;
                    if (!EventScript.HasProgram(StartProgram))
                    {
                        continue;
                    }

                    IsStartFadeInPending = false;
                    StartProgramEvent(StartProgram, DungeonEventScript.BoxActionMode, false);
                }

                if (EventScript.IsRunning)
                {
                    return true;
                }
            }

            if (IsStartFadeInPending)
            {
                IsStartFadeInPending = false;
                EventScript.FadeIn(StartFadeInTicks);
            }

            if (IsWalkInPlayed)
            {
                // Program 100 after the walk in and the scene: _SET_NPC_POS(-1, 0, 0, 40) in the stairs' world coord, _RESET_CAMERA_ANGLE(3.14).
                IsWalkInPlayed = false;
                if (InterludeMap != null)
                {
                    PlaceAtInterludeStart();
                    // Program 100 opens floor 9's exit door of the forest after the walk in put it back.
                    foreach (KeyValuePair<string, Vector3> ActiveOffset in InterludeMap.DicStartOffsetByObject)
                    {
                        Floor.SetObjectOffset(ActiveOffset.Key, ActiveOffset.Value);
                    }
                }
                else if (FloorNumber == FloorSetup.BossFloorNumber && FloorSetup.GetActiveBossFloor().HasArrivalOffset)
                {
                    PlaceAtBossFloorStart(FloorSetup.GetActiveBossFloor());
                }
                else
                {
                    Player.Position = Floor.GetStartPosition();
                }

                Camera.Reset(Player.Position, Player.Facing);
            }

            if (IsFloorPlayPending)
            {
                IsFloorPlayPending = false;
                StartFloorPlay();
            }

            return false;
        }

        /// <summary>
        /// TEIGIAnalyz's draw of the element Ruby's doors wait for, when the floor's map is not the one it was drawn for; the dungeon's fire floor
        /// always takes fire.
        /// </summary>
        private void DrawRubyElement(bool IsBossFloor)
        {
            string ConfigPath = FloorSetup.GetRandomMap(FloorNumber).PartConfigPath;
            if (IsBossFloor)
            {
                ConfigPath = FloorSetup.GetActiveBossFloor().PartConfigPath;
            }
            else if (InterludeMap != null)
            {
                ConfigPath = InterludeMap.PartConfigPath;
            }

            if (ConfigPath == RubyElementConfigPath)
            {
                return;
            }

            RubyElementConfigPath = ConfigPath;
            RubyElement = (int)(ElementFormCount * GameRandom.NextDouble());
            if (FloorNumber == FloorSetup.FireRubyElementFloor)
            {
                RubyElement = 0;
            }
        }

        /// <summary>
        /// CheckCollisionDataHit: a live hit at HitCenter of a character's weapon or shot, with its attack number (a shot of Ruby's carries her
        /// weapon's element), sets off the hit place it reaches.
        /// </summary>
        private void HitMarkers(Vector3 HitCenter, int HitCharacter, int AttackNumber)
        {
            if (HitMarker != null)
            {
                return;
            }

            foreach (DungeonMapMarker ActiveMarker in Floor.ListMarker)
            {
                if (ActiveMarker.IsHitBy(HitCharacter, AttackNumber, HitCenter, RubyElement))
                {
                    HitMarker = ActiveMarker;
                    return;
                }
            }
        }

        /// <summary>
        /// The floor's zone, as its event script sets it while the floor loads. A zone for one character summons that character first, without
        /// the change's effect (_SET_MAIN_CHR2, selectChrUnit), with 1 HP if it had none left (the floor start's CheckLife). Every member drains
        /// water as the zone says.
        /// </summary>
        private void StartLimitZone()
        {
            LimitZone = FloorSetup.GetLimitZone(FloorNumber);
            if (IsSecondPlayerIn && DungeonLimitZone.IsSingleCharacter(LimitZone))
            {
                // Two players keep a character each.
                LimitZone = DungeonLimitZone.LimitZones.None;
            }

            if (DungeonLimitZone.IsSingleCharacter(LimitZone))
            {
                SummonMember((int)LimitZone);
            }

            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.Player != null)
                {
                    ActiveMember.Player.IsInThirstZone = LimitZone == DungeonLimitZone.LimitZones.Thirst;
                    ActiveMember.Player.DungeonNumber = FloorSetup.Number;
                }
            }
        }

        /// <summary>
        /// _SET_MAIN_CHR2: the member with the character's number takes over, if the party has it.
        /// </summary>
        private void SummonMember(int CharacterNumber)
        {
            for (int M = 0; M < ArrayMember.Length; ++M)
            {
                if (M == CurrentMember || ArrayMember[M].Character.Number != CharacterNumber || ArrayMember[M].Player == null)
                {
                    continue;
                }

                foreach (DungeonShotEffect PlayerShotEffect in ListPlayerShotEffect)
                {
                    PlayerShotEffect.Clear();
                }

                ArrayMember[M].Player.TakeOver(Player);
                SetCurrentMember(M);
                if (Player.HP <= 0)
                {
                    Player.HP = 1;
                }

                return;
            }
        }

        /// <summary>
        /// A zone's floor starts with its message, which names the character played, and its sound (CDngMessageMan::LimmitZone, SndSPSePlay(0x1B)).
        /// </summary>
        private void ShowLimitZoneMessage()
        {
            string FloorMessage = DungeonLimitZone.GetFloorMessage(LimitZone, ArrayMember[CurrentMember].Name);
            if (FloorMessage == null)
            {
                return;
            }

            ShowMessage(FloorMessage, DungeonLimitZone.FloorMessageTicks);
            Player.Sounds.PlaySpecial(DungeonLimitZone.ZoneSoundSpecial);
        }

        /// <summary>
        /// SetupViewMonstor: the monster with its script, and each model it carries (chara[monster][1 to 3]) whose export is there.
        /// </summary>
        private DungeonMonster CreateMonster(Monster Definition, CharacterModel Model, Vector3 Position, float Facing)
        {
            DungeonMonster NewMonster = new DungeonMonster(Definition, Model, DicScriptByPath[Definition.ScriptPath], Position, Facing);
            NewMonster.ShadowModel = GetShadowModel(Definition.ModelPath, Definition.ShadowModelName, out NewMonster.ShadowMesh);
            NewMonster.Textures = CreateMonsterTextures(Definition, Model);
            if (Options.IsOn(BrightSkyOptions.Rows.StrongMonsters))
            {
                NewMonster.Strengthen(HardModeRate);
            }

            foreach (MonsterAttachment ActiveAttachment in Definition.ListAttachment)
            {
                CharacterModel AttachmentModel = GetOptionalModel(BrightSkyContent.GetCharacterModelPath(ActiveAttachment.ModelPath));
                if (AttachmentModel != null)
                {
                    NewMonster.ListAttachment.Add(new DungeonMonsterAttachment(ActiveAttachment, AttachmentModel));
                }
            }

            return NewMonster;
        }

        /// <summary>
        /// The dungeon script's _SET_MONSTOR_ID(0, 1) brings the boss in with no place of its own: its first program sets its position.
        /// </summary>
        private void PlaceBoss(List<Monster> ListFloorMonster)
        {
            foreach (Monster BossMonster in ListFloorMonster)
            {
                CharacterModel BossModel = GetCharacterModel(BrightSkyContent.FindCharacterModelPath(BossMonster.ModelPath));
                ListMonster.Add(CreateMonster(BossMonster, BossModel, Vector3.Zero, 0f));
            }
        }

        /// <summary>
        /// CMonstorUnit::ArrangementPos: each place takes one of the floor's monsters at random. A monster that is neither ordinary nor a
        /// small mimic appears at most once per floor; a place left with no monster to take stays empty.
        /// </summary>
        private void PlaceMonsters(List<Monster> ListFloorMonster, int MonsterCount)
        {
            List<Monster> ListPlacedSingleMonster = new List<Monster>();

            foreach (Vector3 MonsterPosition in Floor.GetMonsterPositions(MonsterCount, GameRandom, GetPlacedObjectPositions()))
            {
                List<Monster> ListMonsterChoice = new List<Monster>();
                foreach (Monster FloorMonster in ListFloorMonster)
                {
                    if (!ListPlacedSingleMonster.Contains(FloorMonster))
                    {
                        ListMonsterChoice.Add(FloorMonster);
                    }
                }

                if (ListMonsterChoice.Count == 0)
                {
                    continue;
                }

                Monster ChosenMonster = ListMonsterChoice[GameRandom.Next(ListMonsterChoice.Count)];
                if (ChosenMonster.Kind != Monster.MonsterKinds.Normal && ChosenMonster.Kind != Monster.MonsterKinds.MimicSmall)
                {
                    ListPlacedSingleMonster.Add(ChosenMonster);
                }

                CharacterModel MonsterModel = GetCharacterModel(BrightSkyContent.FindCharacterModelPath(ChosenMonster.ModelPath));
                if (ChosenMonster.Kind == Monster.MonsterKinds.MimicSmall || ChosenMonster.Kind == Monster.MonsterKinds.MimicLarge)
                {
                    PlaceMimic(ChosenMonster, MonsterModel, MonsterPosition);
                    continue;
                }

                // SetupViewMonstor turns every monster to rotation 0; its first program may turn it.
                ListMonster.Add(CreateMonster(ChosenMonster, MonsterModel, MonsterPosition, 0f));
            }
        }

        /// <summary>
        /// SetupViewMonstor for a mimic: it stands unturned at its place, hidden in a box of its size (SetMimicEvent) until Toan opens it.
        /// </summary>
        private void PlaceMimic(Monster MimicDefinition, CharacterModel MonsterModel, Vector3 MonsterPosition)
        {
            DungeonMonster Mimic = CreateMonster(MimicDefinition, MonsterModel, MonsterPosition, 0f);
            DungeonTreasureBox.BoxKinds Kind = DungeonTreasureBox.BoxKinds.Small;
            if (MimicDefinition.Kind == Monster.MonsterKinds.MimicLarge)
            {
                Kind = DungeonTreasureBox.BoxKinds.Large;
            }

            Mimic.IsHiddenInBox = Boxes.AddMimic(Mimic, Kind);
            ListMonster.Add(Mimic);
        }

        /// <summary>
        /// OK on a box's event (SndSePlay(1), then BtGetTreasureboxSmall_Init or BtGetTreasureboxBig_Init). A box whose item Toan cannot carry is
        /// refused: its lid lifts until OK and it can be opened later. Otherwise the opening scene starts with Toan at the box.
        /// </summary>
        private void OpenBox(DungeonTreasureBox OpenedBox)
        {
            EventSeat = ActiveSeat;
            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            string Refusal = GetBoxRefusal(OpenedBox.Content);
            if (Refusal.Length > 0)
            {
                BoxScene.StartRefusal(OpenedBox, Player.Sounds);
                Player.StartScene(Player.Position, Player.Facing);
                Player.PoseScene(0, 0f);
                ShowHeldMessage(Refusal);
                return;
            }

            Matrix ItemRotation = Matrix.Identity;
            Vector3 ItemShift = Vector3.Zero;
            float ItemScale = 1f;
            if (OpenedBox.Content.Kind == DungeonBoxItem.BoxItemKinds.Weapon)
            {
                Weapon BoxWeapon = new Weapon(OpenedBox.Content.Path);
                GetWeaponPose(FindCharacter(BoxWeapon.Owner), out ItemRotation, out ItemShift, out ItemScale);
            }

            CharacterModel ItemModel = GetItemModel(OpenedBox.Content);

            BoxScene.Start(OpenedBox, ItemModel, ItemRotation, ItemShift, ItemScale);
            Player.StartScene(OpenedBox.Position, 0f);
            Player.PoseScene(BoxScene.GetPlayerMotion(), BoxScene.GetPlayerMotionSeconds());
        }

        /// <summary>
        /// OK on a trapped large box (movechara): the Happy Clown's box loses its event for good and runs program 16, a locked box runs program
        /// 15 and keeps its event. Neither sounds the confirm sound. Toan lets go of his lock and stands in his standing motion while it runs.
        /// </summary>
        private void StartBoxEvent(DungeonTreasureBox EventedBox)
        {
            EventSeat = ActiveSeat;
            int Program = DungeonEventScript.LockedBoxProgram;
            if (EventedBox.TrapNumber == DungeonEventScript.ClownTrap)
            {
                Program = DungeonEventScript.ClownProgram;
                EventedBox.HasEvent = false;
            }

            LockOn.LockOff();
            MessageTicksLeft = 0;
            Player.StartScene(Player.Position, Player.Facing);
            EventPlayerSeconds = 0f;
            Player.PoseScene(0, EventPlayerSeconds);
            EventPadDownBits = 0;
            if (!EventScript.Start(Program, EventedBox, Player.Sounds))
            {
                EndBoxEvent();
            }
        }

        /// <summary>
        /// One tick of an event script: the world is held while the script runs with the pad of the tick, its camera shows when it has one.
        /// </summary>
        private void UpdateBoxEvent()
        {
            if (EditedScene.IsPlaying)
            {
                UpdateEditedScene();
                return;
            }

            if (EventScript.IsAskingItem)
            {
                UpdateEventItemWindow();
                return;
            }

            if (EventScript.IsAskingExit)
            {
                UpdateExitWindow();
                return;
            }

            if (EventScript.IsAskingWorldMap)
            {
                UpdateScriptWorldMap();
                return;
            }

            if (EventScript.IsAskingName)
            {
                StartAllyNaming();
                return;
            }

            if (EventScript.AskedFishingBoard != DungeonEventScript.FishingBoards.None)
            {
                UpdateFishingBoard();
                return;
            }

            int PadHeldBits = EventPadDownBits & DungeonEventScript.PadConfirm;
            if (Pad.InputConfirmHold())
            {
                PadHeldBits |= DungeonEventScript.PadConfirm;
            }

            float StickY = 0f;
            if (Pad.InputUpHold())
            {
                StickY = -1f;
            }
            else if (Pad.InputDownHold())
            {
                StickY = 1f;
            }

            EventScript.Update(EventPadDownBits, PadHeldBits, StickY);
            EventPadDownBits = 0;
            if (EventScript.Battle.IsRunning || EventScript.Battle.IsIntroRunning)
            {
                LoadEventBattleSheets();
            }

            if (!EventScript.IsRunning && EventScript.MapJump != DungeonEventScript.MapJumps.None)
            {
                EndBoxEvent();
                FollowMapJump();
                return;
            }

            EventPlayerSeconds += TickSeconds * Player.GetSceneMotionRate(EventScript.PlayerMotion, EventScript.PlayerMotionSpeed);
            if (EventScript.PlayerMotionSerial != ShownPlayerMotionSerial)
            {
                ShownPlayerMotionSerial = EventScript.PlayerMotionSerial;
                EventPlayerSeconds = 0f;
            }

            if (SceneMap == null && EventScript.IsPlayerFootSoundOn)
            {
                Player.StepScene(EventScript.PlayerMotion, EventPlayerSeconds, !EventScript.IsPlayerMotionHeld, EventScript.PlayerFootSound);
            }
            else
            {
                Player.PoseScene(EventScript.PlayerMotion, EventPlayerSeconds, !EventScript.IsPlayerMotionHeld);
            }

            Camera.SetProjectionScale(EventScript.ProjectionScale);
            if (EventScript.HasCamera)
            {
                Camera.ShowScene(EventScript.CameraEye, EventScript.CameraLookAt, EventScript.CameraRoll, EventScript.ProjectionScale);
            }

            EventScript.PlaceMessage();
            if (!EventScript.IsRunning)
            {
                EndBoxEvent();
                AfterTownProgram();
            }

            StepEventWorld();
        }

        /// <summary>
        /// What goes on around an event script each tick: the villagers, the HUD, the ambience, the music and the sounds.
        /// </summary>
        private void StepEventWorld()
        {
            if (Villagers != null)
            {
                StepVillagerCharacters();
            }

            Hud.Update(Player);
            DungeonAmbience.Update(Player.Sounds, Floor.ListFire, Floor.ListWaterPosition, Camera.Position, Player.Position, false);
            UpdateMusic();
            StepSounds();
        }

        /// <summary>
        /// GAME_TASK_SCRIPT_ITEM_SELECT: the world and the script hold while the item window opens on the bag and is answered.
        /// </summary>
        private void UpdateEventItemWindow()
        {
            if (!EventItemWindow.IsOpen)
            {
                DungeonEventScript BaitScript = null;
                if (EventScript.IsAskingBait)
                {
                    BaitScript = EventScript;
                }

                EventItemWindow.Open(Pack, BaitScript);
            }
            else if (EventItemWindow.Update(GetEventItemPad(EventPadDownBits), Player.Sounds))
            {
                if (EventItemWindow.SelectedCopy != null && EventScript.IsItemUsedUp(EventItemWindow.SelectedItem))
                {
                    Pack.RemoveCopy(EventItemWindow.SelectedCopy);
                }

                EventScript.AnswerItem(EventItemWindow.SelectedItem);
            }

            EventPadDownBits = 0;
            StepSounds();
        }

        /// <summary>
        /// ED_MENU_FP_CHANGE and ED_MENU_FISH_RANKING: the script holds while the exchange or the records show; a prize taken goes into the bag.
        /// </summary>
        private void UpdateFishingBoard()
        {
            int PadBits = ShopPadBits;
            ShopPadBits = 0;
            FishingBoard Board = Fishing.RecordBoard;
            if (EventScript.AskedFishingBoard == DungeonEventScript.FishingBoards.Exchange)
            {
                Board = Fishing.Exchange;
            }

            if (!Board.IsOpen)
            {
                if (Board == Fishing.Exchange)
                {
                    WeaponStock[] ArrayStock = new WeaponStock[ArrayMember.Length];
                    for (int M = 0; M < ArrayStock.Length; ++M)
                    {
                        ArrayStock[M] = GetWeaponStock(M);
                    }

                    Fishing.Exchange.Open(FishingRecords, Pack, ArrayStock, GetPartyCount(),
                        FishingRecords.GarayanCount > 0 && !IsGameFlagSet(FishingGame.MardanEinsFlag));
                }
                else
                {
                    Fishing.RecordBoard.Open(FishingRecords);
                }
            }
            else if (Board.Update(PadBits))
            {
                EventScript.EndFishingBoard();
            }

            TakeFishingPrize();
            int BoardSound = Board.TakeSound();
            if (BoardSound >= 0)
            {
                Player.Sounds.Play(BoardSound);
            }

            EventPadDownBits = 0;
            StepSounds();
        }

        /// <summary>
        /// GiveItem of the prize taken. Mardan Eins is given once (flag 0xCA), and the count of Garayan caught starts again.
        /// </summary>
        private void TakeFishingPrize()
        {
            int TakenItem = Fishing.Exchange.TakenItem;
            if (TakenItem == FishingExchange.NoPrize)
            {
                return;
            }

            Fishing.Exchange.TakenItem = FishingExchange.NoPrize;
            GiveBoxItem(Dungeon.GetScriptItem(TakenItem));
            if (Fishing.Exchange.IsMardanEinsTaken)
            {
                Fishing.Exchange.IsMardanEinsTaken = false;
                SetGameFlag(FishingGame.MardanEinsFlag, true);
                SetGameIntFlag(FishingGame.GarayanIntFlag, 0);
            }
        }

        /// <summary>
        /// BT_GAME_MODE_ESCAPE_MSG: the world and the script hold while the exit window opens on the dungeon's town and is answered.
        /// </summary>
        private void UpdateExitWindow()
        {
            if (!ExitWindow.IsOpen)
            {
                ExitWindow.Open(DungeonIndex);
            }
            else if (ExitWindow.Update(GetEventItemPad(EventPadDownBits), Player.Sounds))
            {
                EventScript.AnswerExit(ExitWindow.Answer);
            }

            EventPadDownBits = 0;
            StepSounds();
        }

        /// <summary>
        /// ED_MENU_WORLD_MAP: the town and its script hold while the world map opens over them and a place is chosen on it.
        /// </summary>
        private void UpdateScriptWorldMap()
        {
            int PadBits = ShopPadBits;
            ShopPadBits = 0;
            EventPadDownBits = 0;
            WorldMapPage Page = MenuBar.WorldMap;
            if (!Page.IsOpen)
            {
                PrepareWorldMap();
                if (!MenuBar.OpenDirectWorldMap())
                {
                    AddScriptWarning("No world map to leave the town by");
                    EventScript.AnswerWorldMap(0);
                    return;
                }
            }
            else
            {
                Page.Update(PadBits, true);
            }

            if (Page.SoundToPlay != SaveBoardMenu.NoSound)
            {
                Player.Sounds.Play(Page.SoundToPlay);
                Page.SoundToPlay = SaveBoardMenu.NoSound;
            }

            if (Page.Result == WorldMapPage.PageResults.Jump)
            {
                Page.Result = WorldMapPage.PageResults.None;
                EventScript.AnswerWorldMap(Page.ResultMap + 1);
            }

            StepSounds();
        }

        /// <summary>
        /// The scene at half its brightness (FrameImageDraw(0x40)), the 3D map, then its marks, its names and its title.
        /// </summary>
        private void DrawScriptWorldMap(CustomSpriteBatch g)
        {
            Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight,
                BrightSkyInterface.GetColor(0, 0, 0, BrightSkyInterface.FullIntensity / 2));
            if (MenuBar.WorldMap.IsMapShown)
            {
                g.End();
                DrawWorldMap();
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            }

            MenuBar.DrawDirectWorldMap(g);
        }

        /// <summary>
        /// The ticks before the name board opens. Without the opening's pictures imported, the character keeps its name.
        /// </summary>
        private void StartAllyNaming()
        {
            PlayerCharacter NamedCharacter = FindCharacter(EventScript.NamedCharacter);
            if (NamedCharacter == null || !File.Exists(BrightSkyContent.DataPath + OpeningContent.NameMessagePath))
            {
                EventScript.IsAskingName = false;
            }
            else if (AllyNaming.WaitStart())
            {
                AllyNaming.Open(GraphicsDevice, Interface, NamedCharacter.Number, NamedCharacter.Name, GetCharacterNames(), ArraySystemMessage, ListLoadError);
            }

            EventPadDownBits = 0;
            StepSounds();
        }

        /// <summary>
        /// ED_MENU_NAME_REGISTRY: the town, its fades and its script hold still behind the board (EdDrawOffAll) until the name is given.
        /// </summary>
        private void UpdateAllyNaming()
        {
            AllyNaming.Step();
            if (AllyNaming.Sound != NameEntry.NoSound)
            {
                Player.Sounds.Play(AllyNaming.Sound);
            }

            if (AllyNaming.IsDone)
            {
                foreach (DungeonPartyMember ActiveMember in ArrayMember)
                {
                    if (ActiveMember.Character.Number == EventScript.NamedCharacter)
                    {
                        ActiveMember.Name = AllyNaming.Name;
                    }
                }

                AllyNaming.Close();
                EventScript.IsAskingName = false;
            }

            StepSounds();
        }

        /// <summary>
        /// The item window's buttons from the event pad's (the exit window takes the same).
        /// </summary>
        private static int GetEventItemPad(int PadDownBits)
        {
            int Pad = 0;
            int[] ArrayEventBit = { DungeonEventScript.PadUp, DungeonEventScript.PadDown, DungeonEventBattle.PadLeft, DungeonEventBattle.PadRight,
                DungeonEventScript.PadConfirm, DungeonEventBattle.PadCross, DungeonEventBattle.PadSquare };
            int[] ArrayWindowBit = { EventItemWindow.PadUp, EventItemWindow.PadDown, EventItemWindow.PadLeft, EventItemWindow.PadRight, EventItemWindow.PadConfirm,
                EventItemWindow.PadCancel, EventItemWindow.PadSquare };
            for (int B = 0; B < ArrayEventBit.Length; ++B)
            {
                if ((PadDownBits & ArrayEventBit[B]) != 0)
                {
                    Pad |= ArrayWindowBit[B];
                }
            }

            return Pad;
        }

        /// <summary>
        /// BtSystemScriptAfter: Toan stands free where the script left him; a trap's ailment hits him now.
        /// </summary>
        private void EndBoxEvent()
        {
            Player.EndScene(Player.Position, Player.Facing);
            SetInteriorViewer();
            Floor.InteriorCamera.ResetDelay();
            Camera.SetProjectionScale(DungeonCamera.ProjectionScale);
            if (EventScript.ResetsCamera)
            {
                EventScript.ResetsCamera = false;
                Camera.Reset(Player.Position, Player.Facing, EventScript.CameraResetYaw);
            }

            MessageTicksLeft = 0;
            if (HasTrapHit)
            {
                HasTrapHit = false;
                Player.ReceiveHit(TrapHitDamage, DungeonPlayer.HitEffects.None, false, Player.Position, Player.Position + TrapHitOffset, null);
            }

            ReportScriptWarnings();
        }

        /// <summary>
        /// The path of the event script that runs: the scene map's, or the dungeon's.
        /// </summary>
        private string GetEventScriptPath()
        {
            if (SceneMap != null)
            {
                return SceneMap.EventScriptPath;
            }

            return Dungeon.EventScriptPath;
        }

        /// <summary>
        /// The external functions the script called that Bright Sky does not know, and its runtime error.
        /// </summary>
        private void ReportScriptWarnings()
        {
            string ScriptPath = GetEventScriptPath();
            foreach (int UnknownFunction in EventScript.ListUnknownFunction)
            {
                AddScriptWarning(ScriptPath + " calls external function " + UnknownFunction);
            }

            if (EventScript.Machine.RuntimeError.Length > 0)
            {
                AddScriptWarning(ScriptPath + " stopped: " + EventScript.Machine.RuntimeError);
            }
        }

        /// <summary>
        /// _GET_PADDOWN's bits for the buttons pressed (OK already swapped to circle): OK, cancel (cross), the menu (triangle), the item
        /// (square) and the four directions, as the event battle asks for them.
        /// </summary>
        private int GetEventPadDownBits()
        {
            int PadDownBits = 0;
            if (Pad.InputConfirmPressed())
            {
                PadDownBits |= DungeonEventScript.PadConfirm;
            }

            if (Pad.InputCancelPressed())
            {
                PadDownBits |= DungeonEventBattle.PadCross;
            }

            if (Pad.InputCommand2Pressed())
            {
                PadDownBits |= DungeonEventBattle.PadTriangle;
            }

            if (Pad.InputCommand1Pressed())
            {
                PadDownBits |= DungeonEventBattle.PadSquare;
            }

            if (Pad.InputUpPressed())
            {
                PadDownBits |= DungeonEventScript.PadUp;
            }

            if (Pad.InputDownPressed())
            {
                PadDownBits |= DungeonEventScript.PadDown;
            }

            if (Pad.InputLeftPressed())
            {
                PadDownBits |= DungeonEventBattle.PadLeft;
            }

            if (Pad.InputRightPressed())
            {
                PadDownBits |= DungeonEventBattle.PadRight;
            }

            return PadDownBits;
        }

        /// <summary>
        /// _LOAD_SPRITE_TEXTURE("ebat.img"): the event battle's two sheets, once. A missing sheet is a warning; the battle plays without it.
        /// </summary>
        private void LoadEventBattleSheets()
        {
            if (IsEventBattleSheetLoaded)
            {
                return;
            }

            IsEventBattleSheetLoaded = true;
            List<string> ListSheetError = new List<string>();
            EventBattleButtonSheet = Interface.GetCharacterSheet(GraphicsDevice, DungeonEventBattle.ButtonSheetName, ListSheetError);
            EventBattleWordSheet = Interface.GetCharacterSheet(GraphicsDevice, DungeonEventBattle.WordSheetName, ListSheetError);
            foreach (string SheetError in ListSheetError)
            {
                AddScriptWarning(SheetError);
            }
        }

        public bool HasItem(DungeonBoxItem Item)
        {
            return OwnsItem(Item) || (Item.Kind == DungeonBoxItem.BoxItemKinds.Item && Powers.OpensDoor(Player, Item.Path));
        }

        private bool OwnsItem(DungeonBoxItem Item)
        {
            return Item.Kind == DungeonBoxItem.BoxItemKinds.Item && Pack.CountItem(GetBoxItemDefinition(Item)) > 0;
        }

        public void LoseItem(DungeonBoxItem Item)
        {
            if (Item.Kind == DungeonBoxItem.BoxItemKinds.Item)
            {
                Pack.RemoveItem(GetBoxItemDefinition(Item));
            }
        }

        public void GiveItem(DungeonBoxItem Item)
        {
            GiveBoxItem(Item);
        }

        public void ShowItemMessage(DungeonBoxItem Item)
        {
            Message = GetAcquiredMessage(Item);
            MessageTicksLeft = ScriptItemMessageTicks;
            IsMessageKeyed = true;
        }

        public void ClearItemMessage()
        {
            MessageTicksLeft = 0;
        }

        public int GetWeaponOwner(DungeonBoxItem Item)
        {
            if (Item.Kind != DungeonBoxItem.BoxItemKinds.Weapon)
            {
                return -1;
            }

            return new Weapon(Item.Path).Owner;
        }

        /// <summary>
        /// ItemPaths: a weapon rises as the model its character holds, an item or attachment as its dun/item/main_data model, unturned. Null
        /// for an item without a model.
        /// </summary>
        public CharacterModel GetItemModel(DungeonBoxItem Item)
        {
            if (Item.Kind == DungeonBoxItem.BoxItemKinds.Weapon)
            {
                return GetOptionalModel(BrightSkyContent.GetHeldWeaponModelPath(new Weapon(Item.Path).ModelPath));
            }

            if (Item.ModelPath.Length == 0)
            {
                return null;
            }

            string ItemModelPath = BrightSkyContent.GetLooseModelPath(Item.ModelPath);
            if (ItemModelPath.Length == 0)
            {
                AddScriptWarning("Missing " + BrightSkyContent.ModelsPath + Item.ModelPath + ".mds__*" + BrightSkyContent.ModelExtension);
                return null;
            }

            return GetOptionalModel(ItemModelPath);
        }

        public CharacterModel GetEventModel(string PackPath, string ModelName)
        {
            return GetOptionalModel(BrightSkyContent.GetPackedModelPath(PackPath, ModelName));
        }

        public void LoadFishingSpot(int Spot, float X1, float Z1, float X2, float Z2, float WaterLevel, float GroundLevel)
        {
            Fishing.LoadSpot((FishingSpot.Spots)Spot, X1, Z1, X2, Z2, WaterLevel, GroundLevel);
        }

        public void PlaceFish(float X1, float Z1, float X2, float Z2)
        {
            Fishing.PlaceFish(X1, Z1, X2, Z2);
        }

        public void SetFishingBait(int ItemNumber)
        {
            Fishing.SetBait(ItemNumber);
        }

        /// <summary>
        /// ED_MODE_FISHING, with the voices of the fishing set.
        /// </summary>
        public void StartFishing(DungeonEventCharacter Character)
        {
            EventSeat = ActiveSeat;
            Fishing.Start(Character);
        }

        public void EndFishing()
        {
            Fishing.End();
            Player.Sounds.VoiceSet = Character.VoiceSet;
        }

        public byte[] GetTalkMessages()
        {
            return EventScript.GetTalkMessages();
        }

        public bool IsEventRunning()
        {
            return EventScript.IsRunning;
        }

        public void PlacePlayer(Vector3 Position)
        {
            Player.Position = Position;
        }

        public void TurnPlayer(float Facing)
        {
            Player.Facing = Facing;
        }

        public void HangPlayer(Matrix PlayerWorld)
        {
            Player.Hang(PlayerWorld);
        }

        public void ReleasePlayer()
        {
            Player.Release();
        }

        public void SetTrapAilment(DungeonPlayer.Ailments Ailment)
        {
            Player.SetAilment(Ailment);
            HasTrapHit = true;
        }

        public void SetTrapBomb()
        {
            DungeonBlast TrapBlast = DungeonBlast.AddBlast(ListBlast, Player.Position + TrapBombOffset, TrapBombScale,
                TrapBombDamageBase + Dungeon.MapNumber * TrapBombDamagePerDungeon, DungeonBlast.PlayerTarget, Player.Sounds);
            if (TrapBlast != null)
            {
                TrapBlast.BlowDirection = Vector3.UnitZ;
            }

            EventBlockTicks = TrapBombBlockTicks;
        }

        public int GetGateKeyItem()
        {
            return FloorGateKeyItem;
        }

        public int GetFloorNumber()
        {
            return FloorNumber;
        }

        public int GetDungeonNumber()
        {
            return FloorSetup.Number;
        }

        public Vector3 GetPlayerPosition()
        {
            return Player.Position;
        }

        public float GetPlayerBodyHeight()
        {
            return Player.Character.Height;
        }

        public float GetPlayerFacing()
        {
            return Player.Facing;
        }

        public int GetCurrentCharacter()
        {
            return ArrayMember[CurrentMember].Character.Number;
        }

        public void SetMarkerSwitch(int Program, bool IsOn)
        {
            foreach (DungeonMapMarker ActiveMarker in Floor.ListMarker)
            {
                if (ActiveMarker.Program == Program)
                {
                    ActiveMarker.IsSwitchedOn = IsOn;
                }
            }
        }

        /// <summary>
        /// The back floor is a copy of the floor (UraDungeonMap = MainDungeonMap) whose parts share their frames: an object moved, turned or
        /// switched on one floor is on the other too, such as the forest's leaf, gone once its boat is made.
        /// </summary>
        public void SetObjectOffset(string ObjectName, Vector3 Offset)
        {
            Floor.SetObjectOffset(ObjectName, Offset);
            if (OtherFloorState != null)
            {
                OtherFloorState.Floor.SetObjectOffset(ObjectName, Offset);
            }
        }

        public void SetGeoramaObjectOffset(int Plot, string FrameName, Vector3 Offset)
        {
            if (TownFloor != null)
            {
                TownFloor.SetGeoramaObjectOffset(Plot, FrameName, Offset);
            }
            else if (Floor != null)
            {
                Floor.SetGeoramaObjectOffset(Plot, FrameName, Offset);
            }
        }

        public void SetGeoramaObjectRotation(int Plot, string FrameName, Vector3 Rotation)
        {
            if (TownFloor != null)
            {
                TownFloor.SetGeoramaObjectRotation(Plot, FrameName, Rotation);
            }
            else if (Floor != null)
            {
                Floor.SetGeoramaObjectRotation(Plot, FrameName, Rotation);
            }
        }

        public void SetObjectShown(string ObjectName, bool IsShown)
        {
            Floor.SetObjectShown(ObjectName, IsShown);
            if (OtherFloorState != null)
            {
                OtherFloorState.Floor.SetObjectShown(ObjectName, IsShown);
            }
        }

        public bool IsGameFlagSet(int Flag)
        {
            return ListGameFlag.Contains(Flag);
        }

        public void SetGameFlag(int Flag, bool IsSet)
        {
            ListGameFlag.Remove(Flag);
            if (IsSet)
            {
                ListGameFlag.Add(Flag);
            }
        }

        public int GetGameIntFlag(int Flag)
        {
            int Value;
            if (DicGameIntFlag.TryGetValue(Flag, out Value))
            {
                return Value;
            }

            return 0;
        }

        public void SetGameIntFlag(int Flag, int Value)
        {
            DicGameIntFlag[Flag] = Value;
        }

        public DungeonLighting GetLighting()
        {
            return Floor.PartSet.Lighting;
        }

        public DungeonWind GetClothWind()
        {
            if (SceneMap == null || IsInInterior())
            {
                return null;
            }

            return TownWind;
        }

        /// <summary>
        /// MainEditMode: the map's wind, or the event's, leans the way the stick is pushed.
        /// </summary>
        private void StepTownWind()
        {
            if (GetClothWind() == null)
            {
                return;
            }

            Vector3 Direction = Floor.PartSet.WindDirection;
            float Velocity = Floor.PartSet.WindVelocity;
            if (EventScript != null && EventScript.WindVelocity > 0f)
            {
                Direction = EventScript.WindDirection;
                Velocity = EventScript.WindVelocity;
            }

            TownWind.Set(Direction + GetStickDirection(), Velocity);
            TownWind.Step();
        }

        /// <summary>
        /// Chara->ClothStep(0): the player's cloths, once a tick after its motion and place. They start over once another character stood for it.
        /// </summary>
        private void StepPlayerCloths()
        {
            if (!PlayerModel.HasCloths)
            {
                return;
            }

            if (IsPlayerStoodFor())
            {
                PlayerModel.ForgetCloths();
                return;
            }

            if (ClothFloor != Floor)
            {
                ClothFloor = Floor;
                PlayerModel.ForgetCloths();
            }

            Player.PoseModel(PlayerModel);
            PlayerModel.StepCloths(Player.World, GetClothWind(), true, Player.World.Translation.Y);
        }

        /// <summary>
        /// EdLoadMainChara: the towns' main character is read again with each town, and blinks again if a scene had stopped it.
        /// </summary>
        private void LoadPlayerTextures()
        {
            ReleasePlayerTextures();
            DungeonEventModel Definition = Dungeon.GetEventModel(DungeonSceneMap.MainCharacterPackPath, DungeonSceneMap.MainCharacterConfigName);
            if (Definition != null)
            {
                PlayerTextures = new DungeonEventTextures(Definition);
            }
        }

        private void ReleasePlayerTextures()
        {
            if (PlayerTextures != null)
            {
                PlayerTextures.Release();
                PlayerTextures = null;
            }
        }

        /// <summary>
        /// EdDrawChara's TextureAnime on the player, while it stands for itself in a town. In a dungeon the game never calls it.
        /// </summary>
        private void StepPlayerTextures()
        {
            if (SceneMap != null && PlayerTextures != null && !Player.IsFirstPerson && !IsPlayerStoodFor())
            {
                PlayerTextures.Step();
            }
        }

        /// <summary>
        /// Whether the event's main character or the angler is drawn in the player's place, or nobody.
        /// </summary>
        private bool IsPlayerStoodFor()
        {
            return (EventScript != null && EventScript.IsRunning && EventScript.MainCharacter != null) || IsSceneOnlyMap() || Fishing.IsActive || EditedScene.IsPlaying
                || DoorCharacter != null;
        }

        public void SetClock(float Hour)
        {
            Floor.PartSet.SetClock(Hour);
        }

        /// <summary>
        /// Frees the sky of the scene map left behind.
        /// </summary>
        private void DisposeFloorSky()
        {
            if (Floor != null)
            {
                Floor.TownSounds.StopAll(Player.Sounds);
                Floor.DisposeTownEffects();
            }
        }

        /// <summary>
        /// A town scene map's frame (MainEditMode, then EdSetSoundSrcVol): its water ripples, its object timers show their frames for the hour,
        /// and its placed sounds play as heard from the eye.
        /// </summary>
        private void StepTownMap()
        {
            Floor.SyncOwnedWater();
            Floor.StepWater(GameRandom);
            Floor.ApplyObjectTimers(Floor.PartSet.Clock);
            Floor.ApplyTownFires(Floor.PartSet.Clock);
            Floor.StepSceneAnimations();
            Floor.StepTownPuffs(Floor.PartSet.Clock, SceneMap.MapNumber == DungeonTownPuffs.SprayMap && !SceneMap.IsInterior);
            if (DungeonThunder.HasThunder(SceneMap.MapNumber))
            {
                Thunder.Update(Floor, Player.Sounds, DrawRandom);
            }

            if (!IsMusicSeat())
            {
                return;
            }

            Matrix Eye = Matrix.Invert(Camera.View);
            // GetNearParts leaves the rivers out while building, and _DRAW_EDIT_WATER silences them.
            Floor.TownSounds.ListRiverPlace.Clear();
            if (Floor.Georama != null && !GeoramaEdit.IsOpen && !Floor.IsEditWaterHidden)
            {
                foreach (GeoramaPlacedPart ActivePart in Floor.Georama.ArrayPlaced)
                {
                    if (ActivePart != null && ActivePart.Subtype == GeoramaMapInfo.PartSubtypes.River && ActivePart.DrawnPart != null)
                    {
                        Floor.TownSounds.ListRiverPlace.Add(ActivePart.Position);
                    }
                }
            }

            Floor.TownSounds.Step(Player.Sounds, Floor.PartSet.Clock, Eye.Translation, Eye.Right);
        }

        /// <summary>
        /// A town map the player walks on with no program running (ED_MODE_WALK or ED_MODE_GEORAMA).
        /// </summary>
        private bool IsTownWalking()
        {
            return SceneMap != null && SceneMap.IsWalkable && !EventScript.IsRunning;
        }

        /// <summary>
        /// A scene map only its scripts move on, where Toan is not drawn.
        /// </summary>
        private bool IsSceneOnlyMap()
        {
            return SceneMap != null && !SceneMap.IsWalkable;
        }

        /// <summary>
        /// The map shown, counted from 1 as the scripts give it: the scene map's, or the dungeon's own.
        /// </summary>
        private int GetShownMapNumber()
        {
            if (SceneMap != null)
            {
                return SceneMap.MapNumber;
            }

            return FloorSetup.MapNumber;
        }

        private int GetTownPadBits()
        {
            int PadBits = 0;
            if (Pad.InputConfirmPressed())
            {
                PadBits |= TownPadConfirm;
            }

            if (Pad.InputSkipPressed())
            {
                PadBits |= TownPadDelete;
            }

            if (Pad.InputCommand1Pressed())
            {
                PadBits |= TownPadItem;
            }

            if (Pad.InputCommand2Pressed())
            {
                PadBits |= TownPadMenu;
            }

            if (Pad.InputCancelPressed())
            {
                PadBits |= TownPadCancel;
            }

            if (Pad.KeyPressed(GeoramaKey))
            {
                PadBits |= TownPadSelect;
            }

            if (Pad.InputUpPressed())
            {
                PadBits |= TownPadUp;
            }

            if (Pad.InputDownPressed())
            {
                PadBits |= TownPadDown;
            }

            if (Pad.InputLeftPressed())
            {
                PadBits |= TownPadLeft;
            }

            if (Pad.InputRightPressed())
            {
                PadBits |= TownPadRight;
            }

            if (Pad.KeyPressed(GeoramaTurnLeftKey))
            {
                PadBits |= TownPadTurnLeft;
            }

            if (Pad.KeyPressed(GeoramaTurnRightKey))
            {
                PadBits |= TownPadTurnRight;
            }

            return PadBits;
        }

        /// <summary>
        /// A town tick (EditLoop in ED_MODE_WALK): Toan walks on the map's collision with no weapon, the dungeon's camera follows, and once
        /// the map has looped 10 times the ground he landed on, of a kind above 0, runs the map's program of that number, as Muska Racka's way
        /// to the world map (1) and to the temple (2). Select starts building.
        /// </summary>
        private void UpdateTownWalk()
        {
            ++TownWalkTicks;
            Player.IsInTown = true;
            Player.IsInHouse = IsInInterior();
            int PadBits = TownPadBits;
            TownPadBits = 0;
            if (ActiveShop != null && ActiveShop.IsOpen)
            {
                UpdateShop();
                return;
            }

            IsTownMarkShown = false;
            StepTownOnce();
            if (EditMenu != null && EditMenu.IsOpen)
            {
                UpdateEditMenu();
                return;
            }

            if (GeoramaEdit.IsOpen)
            {
                UpdateGeoramaEdit(PadBits);
                return;
            }

            if (IsDoorRunning)
            {
                UpdateDoor();
                return;
            }

            if (Talk.IsOpen)
            {
                UpdateTalk(PadBits);
                return;
            }

            if (Player.State == DungeonPlayer.PlayerStates.Free && !Fishing.IsActive)
            {
                TakeTownMember();
                AutoSave();
            }

            if ((PadBits & TownPadSelect) != 0 && Floor.Georama != null && Player.State == DungeonPlayer.PlayerStates.Free && !Fishing.IsActive)
            {
                OpenGeorama();
                return;
            }

            // EditLoop in ED_MODE_WALK: Triangle opens the town's menu (BattleMenuInit in town mode), Toan standing.
            bool CanOpenMenu = !Fishing.IsActive || Fishing.Angler.CanWalk;
            if ((PadBits & TownPadMenu) != 0 && Player.State == DungeonPlayer.PlayerStates.Free && CanOpenMenu)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                PrepareWorldMap();
                MenuBar.IsSerpentSwordFree = IsGameFlagSet(WeaponRules.SerpentSwordFlag);
                MenuBar.IsManualOwned = IsManualOwned();
                PrepareQuests();
                int BoardTown = Math.Min(GeoramaTown.GetBoardTown(GetResumeMapNumber() - 1), GetFurthestTown());
                MenuBar.CanChangeInTown = Options.IsOn(BrightSkyOptions.Rows.TownAllies) && !IsSecondPlayerIn && !Fishing.IsActive;
                MenuBar.OpenTown(Player, GetParty(), CurrentMember, IsInInterior(), CreateTownBoards(MenuBar.AtlaPage, BoardTown), GraphicsDevice);
                return;
            }

            if (Pad.InputLButtonHold())
            {
                Camera.Turn(DungeonCamera.ButtonTurn);
            }

            if (Pad.InputRButtonHold())
            {
                Camera.Turn(-DungeonCamera.ButtonTurn);
            }

            Camera.Turn(-DungeonCamera.ButtonTurn * Pad.GetLook().X);
            if (Fishing.IsActive)
            {
                UpdateFishing(PadBits);
                return;
            }

            StepTownFloor();
            Player.IsGuardHeld = false;
            Player.IsAttackHeld = false;
            Player.Update(GetStickDirection(), false, Floor.Collision, PlayerModel, ViewLevel.ListAwakeMonster);
            for (int D = 0; D < Player.DustPuffCount; ++D)
            {
                RunDust.Start(Player.Position);
            }

            IsTownWalked = true;

            UpdateVillagers();
            // A box's item message waits for OK, which does nothing else.
            EventPadDownBits = 0;
            if ((PadBits & TownPadConfirm) != 0 && MessageTicksLeft > 0 && IsMessageKeyed)
            {
                EventPadDownBits = DungeonEventScript.PadConfirm;
                PadBits &= ~TownPadConfirm;
            }

            if ((PadBits & TownPadConfirm) != 0 && Player.State == DungeonPlayer.PlayerStates.Free && OpenNearDoor(PadBits))
            {
                UpdateMusic();
                StepSounds();
                return;
            }

            if ((PadBits & TownPadConfirm) != 0 && Player.State == DungeonPlayer.PlayerStates.Free && OpenNearTownBox())
            {
                PadBits &= ~TownPadConfirm;
            }

            // EdLoop: a door to "dungeon" the player stands at runs program 130 (the way into the town's dungeon), no button needed.
            if (!EventScript.IsRunning && Player.State == DungeonPlayer.PlayerStates.Free && !IsInInterior() && EventScript.HasProgram(DungeonWayProgram))
            {
                foreach (GeoramaDoor NearDoor in Floor.ListDoor)
                {
                    if (NearDoor.IsDungeonWay && NearDoor.IsReached(Player.Position, Player.Facing, GeoramaDoor.TownFacingRange))
                    {
                        StartTownProgram(DungeonWayProgram, PadBits);
                        break;
                    }
                }
            }

            if (!EventScript.IsRunning && Player.State == DungeonPlayer.PlayerStates.Free)
            {
                StartNearTalk(PadBits);
            }

            if (!EventScript.IsRunning && TownWalkTicks > TownEventDelayTicks && Player.GroundKind > 0 && EventScript.HasProgram(Player.GroundKind))
            {
                StartTownProgram(Player.GroundKind, PadBits);
            }

            if (!EventScript.IsRunning)
            {
                if (IsMusicSeat())
                {
                    SetTownMusicVolume();
                    PlayTownAmbient();
                }
            }

            // EdGetEvent's event points (kind 18): the program of the point the player stands in runs, and waits for OK itself.
            if (!EventScript.IsRunning && TownWalkTicks > TownEventDelayTicks && Player.State == DungeonPlayer.PlayerStates.Free)
            {
                DungeonEventPoint StoodPoint = DungeonEventPoint.Find(Floor.ListEventPoint, Player.Position);
                if (StoodPoint != null && EventScript.HasProgram(StoodPoint.Program))
                {
                    StartTownProgram(StoodPoint.Program, PadBits);
                }
            }

            // EditLoop past its 60th loop: a complete story building underfoot whose event has not run runs it (plot + 200).
            if (!EventScript.IsRunning && TownWalkTicks > StoryEventDelayTicks && Floor.Georama != null && Player.State == DungeonPlayer.PlayerStates.Free)
            {
                int StoryPlot = Floor.Georama.GetStoryEventPlot(Player.Position);
                if (StoryPlot != GeoramaGround.NoPlacement && EventScript.HasProgram(GeoramaTown.FirstStoryEventProgram + StoryPlot))
                {
                    StartTownProgram(GeoramaTown.FirstStoryEventProgram + StoryPlot, 0);
                }
            }

            if (!EventScript.IsRunning && !Talk.IsOpen && !IsClockHeld())
            {
                ActiveSeat.Place.IsClockStepped = true;
                StepTownClock();
            }

            if (!EventScript.IsRunning && !Talk.IsOpen)
            {
                UpdateWalkCamera();
            }

            UpdateMusic();
            StepSounds();
        }

        /// <summary>
        /// What the towns do once a tick, whoever walks.
        /// </summary>
        private void StepTownOnce()
        {
            if (IsTownStepped)
            {
                return;
            }

            IsTownStepped = true;
            Aging.Step();
            TownBoxOpening.Step();
            FarMarkBob -= FarMarkBobStep;
            if (FarMarkBob < 0f)
            {
                FarMarkBob = FarMarkBobStart;
            }
        }

        /// <summary>
        /// A town tick in ED_MODE_FISHING: the town's clock and its people stand still while the angler walks along the water, or keeps his place
        /// from the cast to the catch. OK casts and strikes, Cancel asks to stop and Delete to change the bait.
        /// </summary>
        private void UpdateFishing(int PadBits)
        {
            int PadDown = 0;
            if ((PadBits & TownPadConfirm) != 0)
            {
                PadDown |= FishingAngler.PadCast;
            }

            if ((PadBits & TownPadCancel) != 0)
            {
                PadDown |= FishingAngler.PadQuit;
            }

            if ((PadBits & (TownPadDelete | TownPadItem)) != 0)
            {
                PadDown |= FishingAngler.PadBait;
            }

            StepTownFloor();
            Player.IsGuardHeld = false;
            Player.IsAttackHeld = false;
            FishingAngler Angler = Fishing.Angler;
            Vector3 StickDirection = Vector3.Zero;
            if (Angler.CanWalk)
            {
                StickDirection = GetStickDirection();
            }

            Player.Update(StickDirection, false, Floor.Collision, PlayerModel, ViewLevel.ListAwakeMonster);
            Player.Position = Fishing.KeepInBounds(Player.Position);
            // The fixed beach has no georama ground: its line and its fish fall to the spot's own depth.
            DungeonCollision WaterCollision = null;
            if (Floor.Georama != null)
            {
                WaterCollision = Floor.Collision;
            }

            float Facing = Player.Facing;
            Player.Sounds.VoiceSet = FishingGame.VoiceSet;
            Fishing.Step(PadDown, GetStickX(), StickDirection != Vector3.Zero, Player.Position, ref Facing, Player.Sounds, WaterCollision, FishingRecords);
            if (FishingRecords.CaughtKind != FishKind.NoKind)
            {
                if (Options.IsOn(BrightSkyOptions.Rows.VillagerQuests))
                {
                    string QuestMessage = Quests.CountFish(FishingRecords.CaughtKind, FishingRecords.CaughtSize);
                    if (QuestMessage.Length > 0)
                    {
                        ShowMessage(QuestMessage);
                    }
                }

                FishingRecords.CaughtKind = FishKind.NoKind;
            }

            Angler.Character.StepCloths(GetClothWind());
            if (!Angler.CanWalk)
            {
                Player.Facing = Facing;
            }

            SetTownMusicVolume();
            if (Angler.FrontCameraDistance != FishingAngler.NoFrontCamera)
            {
                Camera.ShowFront(Player.Position, Player.Facing, Angler.FrontCameraDistance, FishingAngler.FrontCameraHeight);
            }
            else
            {
                Camera.UpdateFishing(Player.Position, GetStickX(), FishingAngler.FishingCameraHeight, Angler.IsLineFollowed,
                    (Angler.Line.FloatPosition + Player.Position) / 2f, Floor.CameraCollision);
            }

            if (Angler.EventProgram != FishingAngler.NoProgram && EventScript.HasProgram(Angler.EventProgram))
            {
                StartTownProgram(Angler.EventProgram, 0);
            }

            UpdateMusic();
            StepSounds();
        }

        /// <summary>
        /// RunEvent of a town's program: its first slice reads the press of this tick. One that ends at once, as the temple door's while it
        /// only shows the "!", leaves Toan walking; one that goes on holds him for its scene.
        /// </summary>
        /// <summary>
        /// The ally chosen to walk in town takes the place Toan had for a scene, or Toan his own again once allies are no longer let in.
        /// </summary>
        private void TakeTownMember()
        {
            int Member = TownMember;
            if (!Options.IsOn(BrightSkyOptions.Rows.TownAllies))
            {
                Member = FirstMember;
            }

            if (IsSecondPlayerIn || Member == CurrentMember || !ArrayMember[Member].CanBeChosen)
            {
                return;
            }

            ArrayMember[Member].Player.TakeOver(Player);
            SetCurrentMember(Member);
        }

        private void StartTownProgram(int Program, int PadBits)
        {
            EventSeat = ActiveSeat;
            EventScript.StartPadDownBits = 0;
            if ((PadBits & TownPadConfirm) != 0)
            {
                EventScript.StartPadDownBits = DungeonEventScript.PadConfirm;
            }

            if ((PadBits & TownPadItem) != 0)
            {
                EventScript.StartPadDownBits |= DungeonEventBattle.PadSquare;
            }

            if ((PadBits & TownPadMenu) != 0)
            {
                EventScript.StartPadDownBits |= DungeonEventBattle.PadTriangle;
            }

            if ((PadBits & TownPadCancel) != 0)
            {
                EventScript.StartPadDownBits |= DungeonEventBattle.PadCross;
            }

            Vector3 WalkPosition = Player.Position;
            float WalkFacing = Player.Facing;
            if (!EventScript.Start(Program, null, Player.Sounds, DungeonEventScript.BoxActionMode, false))
            {
                ReportScriptWarnings();
                if (EventScript.MapJump != DungeonEventScript.MapJumps.None)
                {
                    FollowMapJump();
                }
                else
                {
                    AfterTownProgram();
                }

                return;
            }

            if (Program != TalkProgram && CurrentMember != FirstMember && !IsSecondPlayerIn)
            {
                ArrayMember[FirstMember].Player.TakeOver(Player);
                SetCurrentMember(FirstMember);
            }

            EventMarker = null;
            MessageTicksLeft = 0;
            Player.StartScene(WalkPosition, WalkFacing);
            EventPlayerSeconds = 0f;
            Player.PoseScene(0, EventPlayerSeconds);
            EventPadDownBits = 0;
            ShownPlayerMotionSerial = 0;
            StartEditedScene(Program);
        }

        /// <summary>
        /// Select while walking (ED_MODE_WALK to ED_MODE_GEORAMA): the cursor starts at Toan's feet with no part chosen, the edit camera where
        /// the walking camera stands, turned as it is.
        /// </summary>
        private void OpenGeorama()
        {
            EventSeat = ActiveSeat;
            Vector3 Forward = Camera.GetGroundForward();
            GeoramaEdit.Open(Player.Position, (float)Math.Atan2(-Forward.X, -Forward.Z), Camera.Position, Camera.Target);
            GeoramaPreviewPosition = Player.Position;
            for (int P = 0; P < ArrayCursorPieceModel.Length; ++P)
            {
                if (ArrayCursorPieceModel[P] == null)
                {
                    ArrayCursorPieceModel[P] = GetCharacterModel(SceneMap.GetPackedModelPath(ArrayCursorPieceName[P]));
                }
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
        }

        /// <summary>
        /// A building tick (MoveEditCursor): the pad steps the cursor a cell on a grid, or moves it off them; L2 and R2 turn the chosen part; OK
        /// places it, or picks up the part under the cursor once the menu gave Move/Remove; Square then takes that part away; Triangle and
        /// Cancel open the menu. The wishes are read again every tick (RequestCheck). Select goes back to walking where the cursor
        /// stands on a grid's ground or a road (CheckEditToWalk), then the town's reward runs once every wish is met (FadeOutToEvent(131)).
        /// </summary>
        private void UpdateGeoramaEdit(int PadBits)
        {
            GeoramaGround Ground = Floor.Georama;
            Ground.QueensShopName = GetGameIntFlag(GeoramaTown.QueensShopNameFlag);
            if ((PadBits & TownPadSelect) != 0)
            {
                Vector3 WalkPosition;
                if (GeoramaEdit.CanWalkHere(Ground, Floor.Collision, out WalkPosition))
                {
                    GeoramaEdit.Close();
                    Player.Position = WalkPosition;
                    Player.ResetMovePower();
                    Camera.Reset(Player.Position, Player.Facing);
                    Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                    // FadeOutToEvent(0xB, 0xA) in Matataki: its river chained before the water flows (game flag 20) runs program 11, which outranks
                    // the reward (131, level 9), left for the next time the building mode closes.
                    if (Ground.Town.TownNumber == GeoramaTown.MatatakiTown && !IsGameFlagSet(MatatakiWaterFlag)
                        && Ground.GetRequest(GeoramaGround.MatatakiRiverPlot) && EventScript.HasProgram(MatatakiWaterProgram))
                    {
                        StartTownProgram(MatatakiWaterProgram, 0);
                    }
                    else if (Ground.IsCompleteEventDue() && EventScript.HasProgram(GeoramaTown.CompleteProgram))
                    {
                        StartTownProgram(GeoramaTown.CompleteProgram, 0);
                    }
                }
                else
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }

                StepSounds();
                return;
            }

            // EdInitMenu(ED_MENU_EDIT): Triangle or Circle opens the edit menu, straight on the Atla board while a part from it is held.
            if ((PadBits & (TownPadMenu | TownPadCancel)) != 0)
            {
                CreateTownBoards(EditMenu.Board, Ground.Town.TownNumber);
                EditMenu.IsManualOwned = IsManualOwned();
                EditMenu.Open(GraphicsDevice, Ground, GeoramaEdit.Mode == GeoramaEditor.EditModes.Place, ArrayEditMenuMessage, ArrayAtlaMessage,
                    ArraySystemMessage, ListLoadError);
                ShopPadBits = 0;
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                StepSounds();
                return;
            }

            int StepForward = GetPadStep(PadBits, TownPadUp, TownPadDown);
            int StepRight = GetPadStep(PadBits, TownPadRight, TownPadLeft);
            int TurnStep = GetPadStep(PadBits, TownPadTurnLeft, TownPadTurnRight);
            float CameraTurn = 0f;
            if (Pad.InputLButtonHold())
            {
                CameraTurn += GeoramaEditor.ButtonTurn;
            }

            if (Pad.InputRButtonHold())
            {
                CameraTurn -= GeoramaEditor.ButtonTurn;
            }

            CameraTurn -= GeoramaEditor.ButtonTurn * Pad.GetLook().X;
            GeoramaEdit.Update(Ground, StepForward, StepRight, new Vector2(GetStickX(), GetStickUp()), TurnStep, (PadBits & TownPadConfirm) != 0,
                (PadBits & (TownPadDelete | TownPadItem)) != 0, CameraTurn);
            if (GeoramaEdit.Sound != GeoramaEditor.NoSound)
            {
                Player.Sounds.Play(GeoramaEdit.Sound);
            }

            Ground.StoryProgress = GetGameIntFlag(StoryIntFlag);
            Ground.RequestCheck();
            if (Ground.Revision != ShownGeoramaRevision)
            {
                ShownGeoramaRevision = Ground.Revision;
                Floor.SyncGeorama(GraphicsDevice, Content);
            }

            Camera.ShowScene(GeoramaEdit.CameraEye, GeoramaEdit.CameraLookAt);
            StepTownFloor();
            UpdateMusic();
            StepSounds();
        }

        /// <summary>
        /// 1 for the first button pressed, -1 for the second, 0 for neither or both.
        /// </summary>
        private static int GetPadStep(int PadBits, int PlusBit, int MinusBit)
        {
            int Step = 0;
            if ((PadBits & PlusBit) != 0)
            {
                ++Step;
            }

            if ((PadBits & MinusBit) != 0)
            {
                --Step;
            }

            return Step;
        }

        /// <summary>
        /// While building (edit_mode_draw, the grids' ground being drawn with the floor in every mode): DrawPartsCursor: the pieces around the cells the chosen part would take, dim where
        /// it cannot go, and the part itself floating above, turned as the cursor eases. With no part chosen there are no
        /// pieces: the cursor's picture (DrawGeoramaCursor) and the blue of the part under it (DungeonFloor.SetLighting) show where it is.
        /// </summary>
        private void DrawGeorama()
        {
            if (!GeoramaEdit.IsOpen || Floor.Georama == null)
            {
                return;
            }

            GeoramaGround Ground = Floor.Georama;
            Vector3 At = GeoramaEdit.CursorPosition;
            At.Y = Ground.GetAltitude(At);
            int AreaIndex = Ground.GetAreaIndex(At);
            if (AreaIndex < 0)
            {
                GeoramaPreviewPosition = At;
                return;
            }

            GeoramaArea Area = Ground.ListArea[AreaIndex];
            int Plot = GeoramaEdit.SelectedPlot;
            GeoramaShape Shape = Ground.GetPlotShape(Plot);
            if (Shape == null || !Area.ContainsRect(At, Shape.Width, Shape.Height))
            {
                GeoramaPreviewPosition = At;
                return;
            }

            int Width = Shape.Width;
            int Height = Shape.Height;
            bool CanPlace = Ground.CanPlace(Plot, At, GeoramaEdit.SelectedTurn);

            Vector3 Cell = Area.GetCellCorner(At);
            Cell.Y = Area.GetAltitude(At) + CursorLift;
            if (Width % 2 == 1)
            {
                Cell.X += 0.5f * Area.UnitSize;
            }

            if (Height % 2 == 1)
            {
                Cell.Z += 0.5f * Area.UnitSize;
            }

            DrawCursorPieces(Cell, Width, Height, Area.UnitSize, CanPlace);
            Vector3 Goal = Cell + new Vector3(0f, PreviewLift, 0f);
            Vector3 Step = Goal - GeoramaPreviewPosition;
            if (Step.Length() < PreviewSnap)
            {
                GeoramaPreviewPosition = Goal;
            }
            else
            {
                GeoramaPreviewPosition += Step / PreviewEase;
            }

            DungeonScenePart PreviewPart = Ground.GetPlotPart(Plot);
            if (PreviewPart != null && Ground.MapInfo.ArrayPlotSubtype[Plot] != GeoramaMapInfo.PartSubtypes.River
                && Ground.MapInfo.ArrayPlotSubtype[Plot] != GeoramaMapInfo.PartSubtypes.Bridge)
            {
                // A water mill's preview takes the turn of the river under the cursor (DrawPartsCursor).
                float PreviewTurn = GeoramaEdit.CursorTurn;
                GeoramaPlacedPart RiverUnder = Ground.GetPartAt(Cell);
                if (Ground.MapInfo.ArrayPlotSubtype[Plot] == GeoramaMapInfo.PartSubtypes.OnRiver && RiverUnder != null)
                {
                    PreviewTurn = GeoramaPlacedPart.GetTurnAngle(RiverUnder.Turn);
                }

                DungeonLighting PreviewLighting = GetDrawnLighting();
                if (!CanPlace)
                {
                    PreviewLighting = new DungeonLighting();
                    PreviewLighting.Ambient = new Vector3(BlockedCursorAmbient);
                }

                Floor.DrawScenePart(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, PreviewPart, Plot,
                    Matrix.CreateRotationY(PreviewTurn) * Matrix.CreateTranslation(GeoramaPreviewPosition), PreviewLighting);
            }
        }

        /// <summary>
        /// CPartsCursor::Draw: a quarter-cell piece on each half cell of Width by Height cells centred on Center, corners and edges turned to
        /// face out, scaled to the grid (unit / 100).
        /// </summary>
        private void DrawCursorPieces(Vector3 Center, int Width, int Height, float UnitSize, bool CanPlace)
        {
            int Columns = Width * 2;
            int Rows = Height * 2;
            Vector3 Corner = Center - new Vector3(0.5f * UnitSize * Width - 0.25f * UnitSize, 0f, 0.5f * UnitSize * Height - 0.25f * UnitSize);
            DungeonLighting Lighting = GetDrawnLighting();
            Vector3 Ambient = Lighting.Ambient;
            if (!CanPlace)
            {
                Lighting = new DungeonLighting();
                Ambient = new Vector3(BlockedCursorAmbient);
            }

            float Scale = UnitSize / 100f;
            for (int I = 0; I < Columns; ++I)
            {
                for (int J = 0; J < Rows; ++J)
                {
                    int Piece = CursorMiddlePiece;
                    int Turn = 0;
                    bool IsFirstColumn = I == 0;
                    bool IsLastColumn = I == Columns - 1;
                    bool IsFirstRow = J == 0;
                    bool IsLastRow = J == Rows - 1;
                    if (IsFirstColumn && IsFirstRow)
                    {
                        Piece = CursorCornerPiece;
                    }
                    else if (IsLastColumn && IsFirstRow)
                    {
                        Piece = CursorCornerPiece;
                        Turn = -1;
                    }
                    else if (IsLastColumn && IsLastRow)
                    {
                        Piece = CursorCornerPiece;
                        Turn = 2;
                    }
                    else if (IsFirstColumn && IsLastRow)
                    {
                        Piece = CursorCornerPiece;
                        Turn = 1;
                    }
                    else if (IsFirstRow)
                    {
                        Piece = CursorEdgePiece;
                        Turn = 2;
                    }
                    else if (IsLastColumn)
                    {
                        Piece = CursorEdgePiece;
                        Turn = 1;
                    }
                    else if (IsLastRow)
                    {
                        Piece = CursorEdgePiece;
                    }
                    else if (IsFirstColumn)
                    {
                        Piece = CursorEdgePiece;
                        Turn = -1;
                    }

                    CharacterModel PieceModel = ArrayCursorPieceModel[Piece];
                    if (PieceModel == null)
                    {
                        continue;
                    }

                    Matrix PieceWorld = Matrix.CreateScale(Scale) * Matrix.CreateRotationY(MathHelper.PiOver2 * Turn)
                        * Matrix.CreateTranslation(Corner + new Vector3(0.5f * UnitSize * I, 0f, 0.5f * UnitSize * J));
                    PieceModel.Pose(0, 0f, false);
                    PieceModel.SetLighting(Lighting, Ambient, PieceWorld);
                    PieceModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, PieceWorld, 1f);
                    PieceModel.SetUnlit();
                }
            }
        }

        /// <summary>
        /// The lights the map and the characters take: the running script's (_SET_LIGHT, _SET_AMBIENT) once it set them, the map's otherwise.
        /// A dungeon's floors only know their own: DngMainDraw has no lighting_override. An edited scene sets its own in place of the script's.
        /// </summary>
        private DungeonLighting GetDrawnLighting()
        {
            if (EditedScene.IsPlaying)
            {
                return EditedScene.GetLighting(Floor.PartSet.Lighting);
            }

            if (SceneMap != null && EventScript.IsRunning && EventScript.HasLighting)
            {
                return EventScript.Lighting;
            }

            return Floor.PartSet.Lighting;
        }

        public void SetResumeFloor(int ResumeFloorNumber)
        {
            // The Dark Genie's second form sets floor level 25 (its monster row, the 26th) for a moment: no floor past the boss's is reached.
            ListDungeonRecord[DungeonIndex].EnterFloor(Math.Min(ResumeFloorNumber, FloorSetup.BossFloorNumber));
        }

        public int GetMusic()
        {
            return Music.MusicSet;
        }

        public void PlayMusic(int MusicSet)
        {
            if (IsMusicSeat())
            {
                Music.Play(MusicSet);
            }
        }

        public void SetVillagerBodyWidth(int Slot, float Width)
        {
            if (Villagers != null && Slot >= 0 && Slot < GeoramaVillagers.SlotCount)
            {
                Villagers.ArraySlot[Slot].Width = Width;
            }
        }

        public int GetOutsideMusic()
        {
            if (OutsideMusic != DungeonMusic.NoMusic)
            {
                return OutsideMusic;
            }

            if (IsInInterior())
            {
                return DoorInMusic;
            }

            return DungeonMusic.NoMusic;
        }

        public void SetOutsideMusic(int MusicSet)
        {
            OutsideMusic = MusicSet;
        }

        /// <summary>
        /// _SGET_PARTY_NUM: the story's party size (party_size), 1 at a new game and raised by the scenes where a character joins (Xiao 2,
        /// Goro 3, Ruby 4, Ungaga 5, Osmond 6).
        /// </summary>
        public int GetPartyCount()
        {
            return StoryPartyCount;
        }

        /// <summary>
        /// Those who have joined, whom the menus show and the quick change calls. A second player brings the next ally along before the story does.
        /// </summary>
        private DungeonPartyMember[] GetParty()
        {
            int Count = StoryPartyCount;
            foreach (DungeonSeat Seat in ListSeat)
            {
                Count = Math.Max(Count, Seat.CurrentMember + 1);
            }

            DungeonPartyMember[] ArrayJoinedMember = new DungeonPartyMember[Math.Min(Count, ArrayMember.Length)];
            Array.Copy(ArrayMember, ArrayJoinedMember, ArrayJoinedMember.Length);
            return ArrayJoinedMember;
        }

        public void SetPartyCount(int Count)
        {
            StoryPartyCount = Math.Max(1, Math.Min(ArrayMember.Length, Count));
        }

        /// <summary>
        /// _DELETE_ROBO_PARTS, which only Osmond's place (s2201) calls, away from the Moon Factory: its save is emptied.
        /// </summary>
        public void DeleteRobotParts()
        {
            GeoramaTownSave TownSave = GetTownSaveByScriptNumber(GeoramaTown.YellowDropsTown + 1);
            if (TownSave == null)
            {
                TownSave = GetMissingTownSave(GeoramaTown.YellowDropsTown);
            }

            TownSave.DeleteRobotParts();
        }

        public void SetMapFlag(int Flag, bool IsSet)
        {
            if (IsSet)
            {
                Floor.SetMapFlag.Add(Flag);
            }
            else
            {
                Floor.SetMapFlag.Remove(Flag);
            }

            int FlagNumber = GetMapFlagNumber(GetShownMapNumber() - 1, Flag);
            SetGameFlag(FlagNumber, true);
            SetGameFlag(FlagNumber + SetMapFlagShift, IsSet);
            Floor.RefreshTownBoxes();
        }

        /// <summary>
        /// Where the game's flags keep a map's flag, the map counted from 0.
        /// </summary>
        private static int GetMapFlagNumber(int Map, int Flag)
        {
            if (Map == TreantDryMap && Flag >= TreantFirstBoxFlag && Flag <= TreantLastBoxFlag)
            {
                Map = TreantFloodedMap;
            }

            return FirstMapFlagNumber + Map * MapFlagNumbersPerMap + Flag;
        }

        /// <summary>
        /// LoadPTS and EdGetMapFlag as a town map or a house comes up: a flag its records name that the map does not know yet starts clear, or
        /// set for a record that starts off; the map then shows its flags as the game kept them, and its boxes wait for their dungeon's floors.
        /// </summary>
        private void LoadMapFlags()
        {
            int Map = GetShownMapNumber() - 1;
            Floor.SetMapFlag.Clear();
            foreach (DungeonSceneFunction ActiveFunction in Floor.ListSceneFunction)
            {
                if (ActiveFunction.CompletionFlag <= 0)
                {
                    continue;
                }

                int FlagNumber = GetMapFlagNumber(Map, ActiveFunction.CompletionFlag);
                if (!IsGameFlagSet(FlagNumber))
                {
                    SetGameFlag(FlagNumber, true);
                    SetGameFlag(FlagNumber + SetMapFlagShift, !ActiveFunction.StartsShown);
                }

                if (IsGameFlagSet(FlagNumber + SetMapFlagShift))
                {
                    Floor.SetMapFlag.Add(ActiveFunction.CompletionFlag);
                }
            }

            Floor.TownFloorReached = GetTownFloorReached(Map);
            TownBoxOpening.Clear();
            Floor.RefreshTownBoxes();
        }

        /// <summary>
        /// CheckEventPoint's floor for a town map's boxes: the deepest floor, counted from 1, of the dungeon the map belongs to; a map past the
        /// fifth dungeon's waits for none.
        /// </summary>
        private int GetTownFloorReached(int Map)
        {
            int Number = Map;
            switch (Map)
            {
                case 11:
                case TreantFloodedMap:
                case TreantDryMap:
                    Number = 1;
                    break;

                case 19:
                    Number = 2;
                    break;

                case 42:
                    Number = 3;
                    break;

                case 23:
                    Number = 4;
                    break;
            }

            if (Number < 0 || Number >= TownBoxDungeonCount)
            {
                return int.MaxValue;
            }

            int TownDungeon = FindDungeonIndex(Number);
            if (TownDungeon < 0)
            {
                return 0;
            }

            return ListDungeonRecord[TownDungeon].FloorReached + 1;
        }

        /// <summary>
        /// OK in front of a town's treasure box: a full bag refuses it, else its item is taken, its flag set and the box opens and fades.
        /// </summary>
        private bool OpenNearTownBox()
        {
            DungeonTownBox NearBox = DungeonTownBox.Find(Floor.ListTownBox, Player.Position);
            if (NearBox == null)
            {
                return false;
            }

            DungeonBoxItem Content = Dungeon.GetScriptItem(NearBox.ItemNumber);
            if (Content == null)
            {
                AddScriptWarning("No item " + NearBox.ItemNumber + " for a town's box");
                return false;
            }

            Player.Sounds.Play(DungeonSoundNumbers.TownBoxOpen);
            string Refusal = GetBoxRefusal(Content);
            if (Refusal.Length > 0)
            {
                ShowMessage(Refusal);
                return true;
            }

            for (int C = 0; C < NearBox.Count; ++C)
            {
                GiveBoxItem(Content);
            }

            ShowItemMessage(Content);
            TownBoxOpening.Start(NearBox);
            SetMapFlag(NearBox.Flag, true);
            return true;
        }

        /// <summary>
        /// EdEventPointDraw and EdDrawOpenItemBox: the town's boxes, then the one opening.
        /// </summary>
        private void DrawTownBoxes(DungeonLighting Lighting)
        {
            if (TownBoxModel != null)
            {
                foreach (DungeonTownBox ActiveBox in Floor.ListTownBox)
                {
                    DrawVillagerMark(TownBoxModel, Lighting, ActiveBox.GetWorld());
                }
            }

            if (TownOpenBoxModel != null && TownBoxOpening.IsOpening)
            {
                Matrix OpenWorld = TownBoxOpening.GetWorld();
                TownOpenBoxModel.Pose(0, 0f, false);
                TownOpenBoxModel.SetNodeTurnX(DungeonTownBoxOpening.LidNodeName, TownBoxOpening.GetLidTurn());
                TownOpenBoxModel.SetLighting(Lighting, Lighting.Ambient, OpenWorld);
                TownOpenBoxModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, OpenWorld, TownBoxOpening.GetOpacity());
                TownOpenBoxModel.SetUnlit();
            }
        }

        public int AddMapVisit(int MapNumber, int Count)
        {
            if (Count > 0)
            {
                SetVisitedMap.Add(MapNumber);
            }
            else if (Count < 0)
            {
                SetVisitedMap.Remove(MapNumber);
            }

            return BoolToVisitCount(SetVisitedMap.Contains(MapNumber));
        }

        private static int BoolToVisitCount(bool IsVisited)
        {
            if (IsVisited)
            {
                return 1;
            }

            return 0;
        }

        public void SetMapPartShown(int PartIndex, string FrameName, bool IsShown)
        {
            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            if (ActivePart != null)
            {
                ActivePart.SetShown(FrameName, IsShown, Floor.Collision, Floor.CameraCollision);
            }
        }

        public void SetMapPartPosition(int PartIndex, string FrameName, Vector3 Position)
        {
            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            if (ActivePart != null)
            {
                ActivePart.SetPosition(FrameName, Position, Floor.Collision, Floor.CameraCollision);
            }
        }

        public void SetMapPartRotation(int PartIndex, string FrameName, Vector3 Rotation)
        {
            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            if (ActivePart != null)
            {
                ActivePart.SetRotation(FrameName, Rotation, Floor.Collision, Floor.CameraCollision);
            }
        }

        public void SetMapPartScale(int PartIndex, string FrameName, Vector3 Scale)
        {
            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            if (ActivePart != null)
            {
                ActivePart.SetScale(FrameName, Scale, Floor.Collision, Floor.CameraCollision);
            }
        }

        public Vector3 GetMapPartPosition(int PartIndex, string FrameName)
        {
            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            if (ActivePart == null)
            {
                return Vector3.Zero;
            }

            return ActivePart.GetPosition(FrameName);
        }

        public Vector3 GetMapPartRotation(int PartIndex, string FrameName)
        {
            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            if (ActivePart == null)
            {
                return Vector3.Zero;
            }

            return ActivePart.GetRotation(FrameName);
        }

        public Vector3 GetMapPartWorldPosition(int PartIndex, string FrameName)
        {
            DungeonMapPart ActivePart = Floor.GetMapPart(PartIndex);
            Vector3 WorldPosition;
            if (ActivePart == null || !ActivePart.GetWorldPosition(FrameName, out WorldPosition))
            {
                AddScriptWarning("_HOBJ_FIXPARTS: the map's part " + PartIndex + " has no frame " + FrameName);
                return Vector3.Zero;
            }

            return WorldPosition;
        }

        public void SetThunder(bool IsOn)
        {
            Thunder.IsOn = IsOn;
        }

        public bool IsMusicFading()
        {
            return Music.IsFading;
        }

        public int GetTownRequestPercent(int TownScriptNumber)
        {
            GeoramaGround Ground = GetGeorama();
            if (Ground != null && Ground.Town.ScriptNumber == TownScriptNumber)
            {
                return Ground.GetRequestPercent();
            }

            GeoramaTownSave TownSave;
            if (DicTownSave.TryGetValue(TownScriptNumber - 1, out TownSave))
            {
                return TownSave.GetRequestPercent();
            }

            return 0;
        }

        public void FadeOutMusic(int Ticks)
        {
            Music.FadeTo(DungeonMusic.NoMusic, Ticks);
        }

        public void FadeInMusic(int Ticks)
        {
            Music.FadeIn(Ticks);
        }

        public void SetObjectRotation(string ObjectName, Vector3 Rotation)
        {
            Floor.SetObjectRotation(ObjectName, Rotation);
            if (OtherFloorState != null)
            {
                OtherFloorState.Floor.SetObjectRotation(ObjectName, Rotation);
            }
        }

        public void ReleaseItemEvent(int Program)
        {
            ReleaseItemEvent(Floor, Program);
            if (OtherFloorState != null)
            {
                ReleaseItemEvent(OtherFloorState.Floor, Program);
            }
        }

        private static void ReleaseItemEvent(DungeonFloor MarkedFloor, int Program)
        {
            foreach (DungeonMapMarker ActiveMarker in MarkedFloor.ListMarker)
            {
                if (ActiveMarker.Program == Program)
                {
                    ActiveMarker.IsHeld = false;
                }
            }
        }

        public void ShowFloorTitle()
        {
            FloorTitle.Start();
        }

        public void StartFloorPlay()
        {
            FloorTitle.Restart();
            Hud.StartSlide();
        }

        public void HideFloorTitle()
        {
            FloorTitle.IsHidden = true;
        }

        public void SetMapNpcDrawn(int NpcNumber, bool IsDrawn)
        {
            foreach (DungeonMapNpc ActiveMapNpc in Floor.ListMapNpc)
            {
                if (ActiveMapNpc.Npc.NpcNumber == NpcNumber && ActiveMapNpc.Character != null)
                {
                    ActiveMapNpc.Character.IsDrawn = IsDrawn;
                }
            }
        }

        public void SetMapNpcVisible(int NpcNumber, bool IsVisible)
        {
            foreach (DungeonMapNpc ActiveMapNpc in Floor.ListMapNpc)
            {
                if (ActiveMapNpc.Npc.NpcNumber == NpcNumber && ActiveMapNpc.Character != null)
                {
                    ActiveMapNpc.IsVisible = IsVisible;
                }
            }
        }

        public void SetMapNpcMotion(int NpcNumber, int Motion, float Speed, int MotionFlags)
        {
            foreach (DungeonMapNpc ActiveMapNpc in Floor.ListMapNpc)
            {
                if (ActiveMapNpc.Npc.NpcNumber != NpcNumber || ActiveMapNpc.Character == null)
                {
                    continue;
                }

                ActiveMapNpc.Character.MotionSpeed = Speed;
                ActiveMapNpc.Character.IsStopped = (MotionFlags & MapNpcStoppedFlag) != 0;
                ActiveMapNpc.Character.SetMotion(Motion, (MotionFlags & MapNpcHeldFlag) != 0, (MotionFlags & MapNpcRestartFlag) != 0);
            }
        }

        /// <summary>
        /// SetNPC for the floor's map characters not looked for yet: the info.cfg of the character file in the map pack, from the dungeon's
        /// event models, with its model; it stands where the floor puts it, plays its cfg motion and casts no shadow (DrawNPCDraw draws none).
        /// A character the import did not write is reported once and left out.
        /// </summary>
        private void LoadMapNpcs()
        {
            foreach (DungeonMapNpc ActiveMapNpc in Floor.ListMapNpc)
            {
                if (ActiveMapNpc.IsLoaded)
                {
                    continue;
                }

                ActiveMapNpc.IsLoaded = true;
                string PackPath = BrightSkyContent.GetMapCharacterPackPath(Floor.PartPackPath, ActiveMapNpc.Npc.CharacterFile);
                DungeonEventModel Definition = Dungeon.GetEventModel(PackPath, MapNpcConfigName);
                if (Definition == null)
                {
                    AddScriptWarning("PT_NPC: no " + PackPath + " " + MapNpcConfigName);
                    continue;
                }

                string NpcModelPath = BrightSkyContent.GetMapCharacterModelPath(Floor.PartPackPath, ActiveMapNpc.Npc.CharacterFile, Definition.ModelName);
                CharacterModel NpcModel = GetOptionalModel(NpcModelPath);
                ActiveMapNpc.Textures = GetMapNpcTextures(ActiveMapNpc.Npc.CharacterFile, NpcModelPath, NpcModel, Definition.ListTextureGroup);
                DungeonEventCharacter NewCharacter = new DungeonEventCharacter(Definition, NpcModel);
                NewCharacter.Position = ActiveMapNpc.Position;
                // DrawNPCDraw turns it about Y only: the cfg's X and Z turns are read but not drawn.
                NewCharacter.Rotation = new Vector3(0f, ActiveMapNpc.Turn, 0f);
                NewCharacter.IsShadowDrawn = false;
                NewCharacter.SetMotion(ActiveMapNpc.Npc.Motion, false, false);
                ActiveMapNpc.Character = NewCharacter;
            }
        }

        /// <summary>
        /// The MOTION_PARTS of a town map or an interior (LoadPackData2 on info.cfg): each plays its motion 0 where its line stands it, without a
        /// shadow.
        /// </summary>
        private void LoadMotionParts()
        {
            foreach (DungeonEventCharacter LeftCharacter in ListMotionPartCharacter)
            {
                LeftCharacter.ReleaseTextures();
            }

            ListMotionPartCharacter.Clear();
            foreach (DungeonMotionPart ActivePart in Floor.PartSet.ListMotionPart)
            {
                string PackPath = ActivePart.CharacterFile;
                if (!ActivePart.IsOwnPack)
                {
                    PackPath = BrightSkyContent.GetMapCharacterPackPath(SceneMap.Folder + "/" + DungeonSceneMap.PackedModelPackName, ActivePart.CharacterFile);
                }

                DungeonEventModel Definition = Dungeon.GetEventModel(PackPath, MapNpcConfigName);
                if (Definition == null)
                {
                    AddScriptWarning("MOTION_PARTS: no " + PackPath + " " + MapNpcConfigName);
                    continue;
                }

                string PartModelPath = BrightSkyContent.GetPackedModelPath(PackPath, Definition.ModelName);
                if (!ActivePart.IsOwnPack)
                {
                    PartModelPath = BrightSkyContent.GetMapCharacterModelPath(SceneMap.Folder + "/" + DungeonSceneMap.PackedModelPackName,
                        ActivePart.CharacterFile, Definition.ModelName);
                }

                DungeonEventCharacter NewCharacter = new DungeonEventCharacter(Definition, GetOptionalModel(PartModelPath));
                NewCharacter.Position = ActivePart.Position;
                NewCharacter.Rotation = ActivePart.Rotation;
                NewCharacter.Scale = ActivePart.Scale;
                NewCharacter.IsShadowDrawn = false;
                ActivePart.Character = NewCharacter;
                ListMotionPartCharacter.Add(NewCharacter);
            }
        }

        /// <summary>
        /// The texture animations of a map character's model, made the first time a place of it loads: its pictures the import wrote beside
        /// the model, its own copies of those it draws on. Null without groups, model or a picture its model wears.
        /// </summary>
        private DungeonMapNpcTextures GetMapNpcTextures(string CharacterFile, string ModelPath, CharacterModel NpcModel, List<MonsterTextureGroup> ListGroup)
        {
            if (NpcModel == null || ListGroup.Count == 0)
            {
                return null;
            }

            DungeonMapNpcTextures LoadedTextures;
            if (DicMapNpcTexturesByPath.TryGetValue(ModelPath, out LoadedTextures))
            {
                return LoadedTextures;
            }

            Dictionary<string, MonsterPicture> DicPictureByName = new Dictionary<string, MonsterPicture>();
            foreach (MonsterTextureGroup ActiveGroup in ListGroup)
            {
                foreach (MonsterTextureFrame ActiveFrame in ActiveGroup.ListFrame)
                {
                    LoadMapNpcPicture(CharacterFile, ActiveFrame.SourceName, DicPictureByName);
                    LoadMapNpcPicture(CharacterFile, ActiveFrame.DestinationName, DicPictureByName);
                }
            }

            DungeonMonsterTextures NewTextures = new DungeonMonsterTextures(GraphicsDevice, NpcModel, DicPictureByName, ListGroup);
            if (!NewTextures.HasCanvases)
            {
                NewTextures.Dispose();
                DicMapNpcTexturesByPath.Add(ModelPath, null);
                return null;
            }

            LoadedTextures = new DungeonMapNpcTextures(NpcModel, NewTextures, ListGroup);
            DicMapNpcTexturesByPath.Add(ModelPath, LoadedTextures);
            return LoadedTextures;
        }

        private void LoadMapNpcPicture(string CharacterFile, string PictureName, Dictionary<string, MonsterPicture> DicPictureByName)
        {
            if (DicPictureByName.ContainsKey(PictureName))
            {
                return;
            }

            string PicturePath = BrightSkyContent.GetMapCharacterPicturePath(Floor.PartPackPath, CharacterFile, PictureName);
            if (!CheckFile(PicturePath))
            {
                return;
            }

            DicPictureByName.Add(PictureName, MonsterPicture.Load(GraphicsDevice, PicturePath));
        }

        /// <summary>
        /// StepNPC: each shown map character plays its motion, events and scenes included. Then DrawNPCDraw's TextureAnime: each map character's
        /// texture animations step once for each of its shown places the floor draws (every place on a fixed map, those within the drawing
        /// distance of what the camera looks at on a random floor).
        /// </summary>
        private void StepMapNpcs()
        {
            foreach (DungeonMapNpc ActiveMapNpc in Floor.ListMapNpc)
            {
                if (ActiveMapNpc.Character != null && ActiveMapNpc.IsVisible)
                {
                    ActiveMapNpc.Character.Step();
                }
            }

            foreach (DungeonMotionPart ActivePart in Floor.PartSet.ListMotionPart)
            {
                if (ActivePart.Character != null)
                {
                    ActivePart.Character.Step();
                }
            }

            foreach (DungeonMapNpcTextures ActiveTextures in DicMapNpcTexturesByPath.Values)
            {
                if (ActiveTextures == null)
                {
                    continue;
                }

                int DrawnCount = 0;
                foreach (DungeonMapNpc ActiveMapNpc in Floor.ListMapNpc)
                {
                    if (ActiveMapNpc.Textures == ActiveTextures && ActiveMapNpc.Character != null && ActiveMapNpc.IsVisible && IsMapNpcPlaceDrawn(ActiveMapNpc))
                    {
                        ++DrawnCount;
                    }
                }

                ActiveTextures.Step(DrawnCount);
            }
        }

        private bool IsMapNpcPlaceDrawn(DungeonMapNpc ActiveMapNpc)
        {
            if (Floor.Layout == null)
            {
                return true;
            }

            Vector3 Difference = ActiveMapNpc.Position - Camera.Target;
            return Difference.X * Difference.X + Difference.Z * Difference.Z <= DungeonFloor.DrawDistance * DungeonFloor.DrawDistance;
        }

        /// <summary>
        /// Whether the scene under way leaves the map out: the edited scene in place of the script's.
        /// </summary>
        private bool IsSceneMapHidden()
        {
            if (EditedScene.IsPlaying)
            {
                return EditedScene.IsMapHidden;
            }

            return EventScript.IsRunning && EventScript.IsBackgroundHidden;
        }

        private void DrawMapNpcs()
        {
            if (!IsSceneMapHidden())
            {
                foreach (DungeonMotionPart ActivePart in Floor.PartSet.ListMotionPart)
                {
                    if (ActivePart.Character != null)
                    {
                        ActivePart.Character.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
                    }
                }
            }

            foreach (DungeonMapNpc ActiveMapNpc in Floor.ListMapNpc)
            {
                if (ActiveMapNpc.Character == null || !ActiveMapNpc.IsVisible)
                {
                    continue;
                }

                if (ActiveMapNpc.Textures != null)
                {
                    ActiveMapNpc.Textures.Model.SetMaterialTextures(ActiveMapNpc.Textures.Textures.DicTexture);
                }

                ActiveMapNpc.Character.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
                if (ActiveMapNpc.Textures != null)
                {
                    ActiveMapNpc.Textures.Model.SetMaterialTextures(null);
                }
            }
        }

        public int GetRubyElement()
        {
            return RubyElement;
        }

        public Vector3 GetCameraEye()
        {
            return Camera.Position;
        }

        public Vector3 GetCameraLookAt()
        {
            return Camera.Target;
        }

        public Point GetScreenPoint(Vector3 World)
        {
            Vector3 Screen = ProjectToScreen(World);
            return new Point((int)MathHelper.Clamp(Screen.X, -ScreenPointLimit, ScreenPointLimit),
                (int)MathHelper.Clamp(Screen.Y, -ScreenPointLimit, ScreenPointLimit));
        }

        public MessageBubble GetEventBubble()
        {
            return EventBubble;
        }

        public byte[] GetLegendMessages()
        {
            return ArrayLegendMessage;
        }

        public void SetSoundSet(int SoundSet)
        {
            LoadedSoundSet = SoundSet;
            Music.StopAmbient();
            if (SoundPlayer != null)
            {
                SoundPlayer.SoundSet = SoundSet;
            }
        }

        public string GetEquippedWeaponPath(int CharacterNumber)
        {
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.Character.Number == CharacterNumber && ActiveMember.Player != null && ActiveMember.Player.Weapon != null)
                {
                    return ActiveMember.Player.Weapon.Definition.RelativePath;
                }
            }

            return string.Empty;
        }

        /// <summary>
        /// selectChrUnit: the member takes the last one's place quietly, standing in the scene.
        /// </summary>
        public void StopBattleMusic()
        {
            Music.StopBattle();
        }

        public void SetupMonster(int ModelNumber, Vector3 Position, bool Clears, int EventProgram)
        {
            if (Clears)
            {
                foreach (DungeonMonster ClearedMonster in ListMonster)
                {
                    ReleaseMonsterTextures(ClearedMonster);
                    ViewLevel.Remove(ClearedMonster);
                }

                ListMonster.Clear();
                LockOn.LockOff();
            }

            if (ModelNumber < 0 || ModelNumber >= ListFloorMonster.Count)
            {
                AddScriptWarning("_SET_MONSTOR_ID: floor " + FloorNumber + " has no monster " + ModelNumber);
                return;
            }

            Monster Definition = ListFloorMonster[ModelNumber];
            CharacterModel MonsterModel = GetCharacterModel(BrightSkyContent.FindCharacterModelPath(Definition.ModelPath));
            DungeonMonster NewMonster = CreateMonster(Definition, MonsterModel, Position, 0f);
            NewMonster.EventProgram = EventProgram;
            if (FloorNumber == FloorSetup.BossFloorNumber && FloorSetup.GetActiveBossFloor().SwarmModelNumber == ModelNumber && MonsterModel != null)
            {
                NewMonster.BeeSwarm = new DungeonBeeSwarm(MonsterModel.NodeCount, DrawRandom);
            }

            NewMonster.HitValues = Player.HitValues;
            // The monster takes its slot before its first program runs, as the Dark Genie's hands set their own element shares there.
            ListMonster.Add(NewMonster);
            NewMonster.Appear(MonsterContext);
        }

        public void DrawBeeSwarm(DungeonBeeSwarm Swarm, CharacterModel PosedModel, Matrix World)
        {
            if (BeeSheet == null)
            {
                BeeSheet = LoadBeeSheet();
            }

            Swarm.Draw(GraphicsDevice, Billboard, Camera.View, Camera.Projection, PosedModel, World, BeeSheet);
        }

        private Texture2D LoadBeeSheet()
        {
            string PicturePath = BrightSkyContent.GetCharacterPicturePath(DungeonBeeSwarm.PicturePackPath, DungeonBeeSwarm.PictureName);
            if (!CheckFile(PicturePath))
            {
                return null;
            }

            FileStream PictureStream = new FileStream(PicturePath, FileMode.Open, FileAccess.Read);
            Texture2D Picture = Texture2D.FromStream(GraphicsDevice, PictureStream);
            PictureStream.Close();
            Texture2D Sheet = DungeonBeeSwarm.CreateSheet(GraphicsDevice, Picture);
            Picture.Dispose();
            return Sheet;
        }

        public void SetupScriptBoss(int ModelNumber, bool Clears)
        {
            if (FloorNumber != FloorSetup.BossFloorNumber || !FloorSetup.GetActiveBossFloor().IsPlacedByScript || SceneMap != null)
            {
                return;
            }

            SetupMonster(ModelNumber, Vector3.Zero, Clears, DungeonMonster.NoEventProgram);
        }

        public void PlaceBox(Vector3 Position, DungeonBoxItem Item)
        {
            if (!Boxes.AddScriptBox(Position, Item))
            {
                AddScriptWarning("_SET_IBOX: every box of the floor is taken");
            }
        }

        public bool HasAtla(int AtlaId)
        {
            return ListDungeonRecord[DungeonIndex].SetCollectedAtlaId.Contains(AtlaId);
        }

        public void PlaceAtla(Vector3 Position, int AtlaNumber)
        {
            if (Dungeon.GetAtla(AtlaNumber) == null)
            {
                AddScriptWarning("_SET_ATRA: no Atla " + AtlaNumber);
                return;
            }

            if (!AtlaBalls.Add(Position, AtlaNumber))
            {
                AddScriptWarning("_SET_ATRA: every Atla of the floor is taken");
            }
        }

        /// <summary>
        /// A frame's place: the marker standing on it, else the switchable object of the map's models, such as the tram's cart.
        /// </summary>
        public Vector3 GetObjectPosition(string ObjectName)
        {
            DungeonMapMarker FoundMarker = FindMarkerFrame(ObjectName);
            if (FoundMarker != null)
            {
                return FoundMarker.Position;
            }

            Matrix ObjectWorld;
            if (Floor.GetObjectWorld(ObjectName, out ObjectWorld))
            {
                return ObjectWorld.Translation;
            }

            AddScriptWarning("_GET_OBJHDL_POS: no marker nor object stands on " + ObjectName);
            return Vector3.Zero;
        }

        /// <summary>
        /// A frame's turn about Y (atan2 of its matrix's third row), from its marker or its object.
        /// </summary>
        public float GetObjectTurn(string ObjectName)
        {
            DungeonMapMarker FoundMarker = FindMarkerFrame(ObjectName);
            if (FoundMarker != null)
            {
                return FoundMarker.Direction;
            }

            Matrix ObjectWorld;
            if (Floor.GetObjectWorld(ObjectName, out ObjectWorld))
            {
                return (float)Math.Atan2(ObjectWorld.M31, ObjectWorld.M33);
            }

            AddScriptWarning("_GET_OBJHDL_ROT: no marker nor object stands on " + ObjectName);
            return 0f;
        }

        public void ShowExclamationMark()
        {
            IsTownMarkShown = true;
        }

        public int GetOldMapNumber()
        {
            return OldMapNumber;
        }

        public GeoramaGround GetGeorama()
        {
            if (TownFloor != null)
            {
                return TownFloor.Georama;
            }

            if (Floor == null)
            {
                return null;
            }

            return Floor.Georama;
        }

        public GeoramaVillagers GetVillagers()
        {
            return Villagers;
        }

        /// <summary>
        /// _LOAD_VILLAGER (EdSelectVillager, EdInitVilager, EdInitVilagerPosition): the hour's villagers out, each with its character, placed
        /// away from the player.
        /// </summary>
        public void LoadVillagers()
        {
            GeoramaGround Ground = GetGeorama();
            if (Villagers == null || IsInInterior())
            {
                return;
            }

            if (Ground == null)
            {
                LoadFixedMapVillagers();
                return;
            }

            TownPeriod = DungeonPartSet.GetTimePeriod(Floor.PartSet.Clock);
            Villagers.Select(TownPeriod);
            foreach (GeoramaVillager ActiveSlot in Villagers.ArraySlot)
            {
                GeoramaVillagerInfo Info = Villagers.GetInfo(ActiveSlot.Villager);
                if (Info != null)
                {
                    ActiveSlot.Character = LoadVillagerCharacter(Info.CharacterName);
                }
            }

            Villagers.Place(Ground, Floor.ListSceneFunction, true, Player.Position);
            StepVillagerCharacters();
        }

        /// <summary>
        /// _LOAD_VILLAGER on a town map with no georama: the hour's villagers chosen and loaded, each at its own place on the map's parts.
        /// </summary>
        private void LoadFixedMapVillagers()
        {
            TownPeriod = DungeonPartSet.GetTimePeriod(Floor.PartSet.Clock);
            Villagers.Select(TownPeriod);
            foreach (GeoramaVillager ActiveSlot in Villagers.ArraySlot)
            {
                GeoramaVillagerInfo Info = Villagers.GetInfo(ActiveSlot.Villager);
                if (Info != null)
                {
                    ActiveSlot.Character = LoadVillagerCharacter(Info.CharacterName);
                }
            }

            Villagers.PlaceOnFixedMap(Floor.ListSceneFunction, Floor.PartSet.ListGround);
            StepVillagerCharacters();
        }

        /// <summary>
        /// _LOAD_IN_VILLAGER and _LOAD_OUT_VILLAGER: the villager stands in the slot in its first motion, always shown (event_status 1, no
        /// walk of its own).
        /// </summary>
        public void LoadVillager(int Slot, int Villager, string CharacterName, Vector3 Position, float Turn, bool IsTalkable)
        {
            if (Villagers == null || Slot < 0 || Slot >= GeoramaVillagers.SlotCount)
            {
                return;
            }

            GeoramaVillager ActiveSlot = Villagers.ArraySlot[Slot];
            ActiveSlot.Clear();
            ActiveSlot.Villager = Villager;
            ActiveSlot.Character = LoadVillagerCharacter(CharacterName);
            ActiveSlot.IsPlaced = true;
            ActiveSlot.Walks = true;
            ActiveSlot.IsTalkable = IsTalkable && Villagers.GetInfo(Villager) != null;
            ActiveSlot.IsDrawEnabled = true;
            ActiveSlot.IsSequenceEnabled = false;
            ActiveSlot.Position = Position;
            ActiveSlot.Turn = Turn;
            ActiveSlot.HomePosition = Position;
            ActiveSlot.HomeTurn = Turn;
            ActiveSlot.Alpha = GeoramaVillager.FullAlpha;
            ActiveSlot.IsNearCamera = true;
            ActiveSlot.Motion = GeoramaVillager.StandMotion;
            StepVillagerCharacters();
        }

        public int GetTalkVillager()
        {
            if (Villagers == null || TalkSlot == GeoramaVillagers.NoSlot)
            {
                return GeoramaVillager.NoVillager;
            }

            return Villagers.ArraySlot[TalkSlot].Villager;
        }

        public bool IsInInterior()
        {
            return SceneMap != null && SceneMap.IsInterior;
        }

        public float GetClockHour()
        {
            return DungeonPartSet.GetHour(GetTownClock());
        }

        public int GetTimePeriod()
        {
            return DungeonPartSet.GetTimePeriod(GetTownClock());
        }

        private float GetTownClock()
        {
            if (TownFloor != null)
            {
                return TownFloor.PartSet.Clock;
            }

            if (Floor == null)
            {
                return 0f;
            }

            return Floor.PartSet.Clock;
        }

        public void SetWorkFlag(int Index, int Value)
        {
            if (Index >= 0 && Index < WorkFlagCount)
            {
                ArrayWorkFlag[Index] = Value;
            }
        }

        public void GetDungeonStatus(int Dungeon, out int EntryCount, out int DeepestFloor)
        {
            EntryCount = 0;
            DeepestFloor = DungeonRecord.NotEntered;
            if (Dungeon < 0 || Dungeon >= ListDungeonRecord.Count)
            {
                return;
            }

            DeepestFloor = ListDungeonRecord[Dungeon].FloorReached;
            if (DeepestFloor != DungeonRecord.NotEntered)
            {
                EntryCount = 1;
            }
        }

        public bool HasItemAnywhere(DungeonBoxItem Item)
        {
            if (OwnsItem(Item))
            {
                return true;
            }

            if (Item.Kind != DungeonBoxItem.BoxItemKinds.Item)
            {
                return false;
            }

            Item Definition = GetBoxItemDefinition(Item);
            foreach (OwnedItem StoredItem in Storage.ArrayItem)
            {
                if (StoredItem != null && StoredItem.Definition.IsSameItem(Definition))
                {
                    return true;
                }
            }

            return false;
        }

        public int GetObtainedPlotCount(int TownScriptNumber)
        {
            GeoramaGround Ground = GetGeorama();
            if (Ground != null && Ground.Town.ScriptNumber == TownScriptNumber)
            {
                return Ground.GetObtainedPlotCount();
            }

            foreach (GeoramaTownSave ActiveSave in DicTownSave.Values)
            {
                if (ActiveSave.Town != null && ActiveSave.Town.ScriptNumber == TownScriptNumber)
                {
                    return ActiveSave.GetObtainedPlotCount();
                }
            }

            return 0;
        }

        /// <summary>
        /// _SSKILL_GET: skill_owned[character]; Toan's (0) lets his charge reach its last level, the Windmill Slash.
        /// </summary>
        public void GrantSkill(int Character)
        {
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.StartingWeapon.Owner == Character)
                {
                    ActiveMember.Player.HasChargeSkill = true;
                }
            }
        }

        /// <summary>
        /// EdAddMaxItem: the bag grows (or shrinks) by Amount, kept within 0 and 100.
        /// </summary>
        public void AddPackCells(int Amount)
        {
            Pack.Size = Math.Max(0, Math.Min(ItemPack.MaximumSize, Pack.Size + Amount));
        }

        /// <summary>
        /// TecGetMes: system message 50, '"Windmill Slash" mastered.'
        /// </summary>
        public void ShowSkillMessage(int Technique)
        {
            string Name = string.Empty;
            if (Technique >= 0 && Technique < ArrayTechniqueName.Length)
            {
                Name = ArrayTechniqueName[Technique];
            }

            Message = "\"" + Name + "\" mastered.";
            MessageTicksLeft = ScriptItemMessageTicks;
            IsMessageKeyed = true;
        }

        /// <summary>
        /// MaxUpMes: system message 51, "Allows you to carry N items."; a negative size is the bag's own.
        /// </summary>
        public void ShowPackSizeMessage(int Size)
        {
            if (Size < 0)
            {
                Size = Pack.Size;
            }

            Message = "Allows you to carry " + Size + " items.";
            MessageTicksLeft = ScriptItemMessageTicks;
            IsMessageKeyed = true;
        }

        public void StartDayBanner()
        {
            DayBanner.Start();
        }

        public void ClearDayBanner()
        {
            DayBanner.Clear();
        }

        public int GetDay()
        {
            return TownDay;
        }

        public void PlayAmbientMusic(int Track)
        {
            Music.PlayAmbient(LoadedSoundSet, Track);
        }

        public void SetAmbientMusicVolume(float Volume)
        {
            Music.SetAmbientVolume(Volume);
        }

        public void StopAmbientMusic()
        {
            Music.StopAmbient();
        }

        public void SetMusicVolume(float Volume)
        {
            if (Music.MusicSet != DungeonMusic.NoMusic && Volume >= 0f && Volume <= 1f)
            {
                Music.MusicVolume = Volume;
            }
        }

        public void SetEditWaterHidden(bool IsHidden)
        {
            Floor.IsEditWaterHidden = IsHidden;
        }

        /// <summary>
        /// Whether a scene shows the map with its own camera.
        /// </summary>
        private bool IsSceneFilmed()
        {
            return EditedScene.IsPlaying || (EventScript.IsRunning && EventScript.HasCamera);
        }

        public void SetDepthBlurLevel(int Level)
        {
            Floor.PartSet.DepthOfField.SetLevel(Level);
        }

        public int GetGarayanCount()
        {
            return FishingRecords.GarayanCount;
        }

        public bool GetGroundUnder(Vector3 Position, out float Height, out int FootSound)
        {
            Height = 0f;
            FootSound = DungeonEventScript.NoFootSound;
            if (SceneMap == null || !Floor.HasSceneGround)
            {
                return false;
            }

            Vector3 GroundPoint;
            int GroundFootSound;
            int GroundKind;
            if (Floor.Collision.GetFootHit(Position + new Vector3(0f, EventGroundLift, 0f), EventGroundDepth, DungeonCollision.TownMode, out GroundPoint,
                out GroundFootSound, out GroundKind))
            {
                Height = GroundPoint.Y;
                FootSound = GroundFootSound;
            }

            return true;
        }

        /// <summary>
        /// What a character of an edited scene sounds like on the ground it walks on, as EventScript's own.
        /// </summary>
        public void PlayCharacterSounds(DungeonEventCharacter SceneCharacter, bool IsSilent, int Ticks)
        {
            float Height;
            int FootSound;
            bool AreStepsHeard = GetGroundUnder(SceneCharacter.World.Translation, out Height, out FootSound) && FootSound != DungeonEventScript.NoFootSound;
            if (AreStepsHeard)
            {
                SceneCharacter.FootSound = FootSound;
            }

            SceneCharacter.PlayMotionSounds(Player.Sounds, AreStepsHeard && !IsSilent, Ticks);
        }

        public void SetWaterSurfaceDrawn(int Surface, bool IsDrawn)
        {
            foreach (DungeonWaterSurface ActiveWater in Floor.ListWaterSurface)
            {
                if (ActiveWater.SurfaceIndex == Surface)
                {
                    ActiveWater.IsDrawn = IsDrawn;
                }
            }
        }

        public int GetWorkFlag(int Index)
        {
            if (Index < 0 || Index >= WorkFlagCount)
            {
                return 0;
            }

            return ArrayWorkFlag[Index];
        }

        /// <summary>
        /// EdLoadVillager: the villager's pack (chara/name.chr beside the town's map) from its info.cfg, with its model. Reported once missing.
        /// </summary>
        private DungeonEventCharacter LoadVillagerCharacter(string CharacterName)
        {
            DungeonSceneMap Town = SceneMap;
            if (TownSceneMap != null)
            {
                Town = TownSceneMap;
            }

            // EdLoadVillager: the pack's info.cfg, else the cfg named after it (Dark Heaven Castle's Fairy King, c03p.chr's c03p.cfg).
            string PackPath = Town.Folder + VillagerFolder + CharacterName + VillagerExtension;
            DungeonEventModel Definition = Dungeon.GetEventModel(PackPath, MapNpcConfigName);
            if (Definition == null)
            {
                Definition = Dungeon.GetEventModel(PackPath, CharacterName + VillagerConfigExtension);
            }

            if (Definition == null)
            {
                AddScriptWarning("No villager " + PackPath + " " + MapNpcConfigName);
                return null;
            }

            DungeonEventCharacter NewCharacter = new DungeonEventCharacter(Definition, GetEventModel(Definition.PackPath, Definition.ModelName));
            NewCharacter.SetMotion(GeoramaVillager.StandMotion, false, false);
            return NewCharacter;
        }

        /// <summary>
        /// The villagers' characters stand where their slots are, turned and fading as they are, in their motion, and step.
        /// </summary>
        private void StepVillagerCharacters()
        {
            for (int S = 0; S < Villagers.ArraySlot.Length; ++S)
            {
                GeoramaVillager ActiveSlot = Villagers.ArraySlot[S];
                DungeonEventCharacter ActiveCharacter = ActiveSlot.Character;
                if (ActiveCharacter == null)
                {
                    continue;
                }

                ActiveCharacter.Position = ActiveSlot.Position;
                ActiveCharacter.Rotation = new Vector3(0f, ActiveSlot.Turn, 0f);
                ActiveCharacter.SetMotion(ActiveSlot.Motion, false, false);
                ActiveCharacter.AmbientAlpha = ActiveSlot.Alpha;
                ActiveCharacter.IsDrawn = ActiveSlot.IsDrawEnabled && ActiveSlot.IsDrawn && !EditedScene.IsVillagerHidden(S);
                ActiveCharacter.Step();
                ActiveCharacter.PlayMotionSounds(Player.Sounds, ActiveSlot.AreStepsHeard && ActiveCharacter.IsDrawn, 1);
                ActiveCharacter.StepCloths(null);
            }
        }

        private void DrawVillagers()
        {
            if (Villagers == null)
            {
                return;
            }

            foreach (GeoramaVillager ActiveSlot in Villagers.ArraySlot)
            {
                if (ActiveSlot.Character != null && ActiveSlot.Character.IsDrawn)
                {
                    ActiveSlot.Character.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
                }
            }
        }

        /// <summary>
        /// A walk tick of the villagers: EdMoveVillager in town, the house's own in an interior; then each shown villager keeps the player 7
        /// out of it and his width more (the wall EdSetNPCCollision stands in front of it, which CheckWidth keeps him 5 from).
        /// </summary>
        private void UpdateVillagers()
        {
            if (Villagers == null)
            {
                return;
            }

            // Two players in the same place step its villagers together, after both.
            bool IsStepped = !IsPlaceShared();
            if (IsStepped && (IsInInterior() || Floor.Georama == null))
            {
                // An interior's and a georama-less map's villagers stand where they were put.
                Villagers.UpdateInterior();
            }
            else if (IsStepped)
            {
                Vector3 CameraDirection = Camera.Target - Camera.Position;
                Villagers.Update(Player.Position, Camera.Position, CameraDirection, Floor.Georama, Floor.Collision);
            }

            foreach (GeoramaVillager ActiveSlot in Villagers.ArraySlot)
            {
                if (!ActiveSlot.IsUsed || !ActiveSlot.IsPlaced || !ActiveSlot.IsDrawEnabled)
                {
                    continue;
                }

                Vector3 Away = Player.Position - ActiveSlot.Position;
                Away.Y = 0f;
                float Reach = ActiveSlot.Width + DungeonCollision.WidthRadius;
                float Distance = Away.Length();
                if (Distance < Reach && Distance > 0f && Math.Abs(Player.Position.Y - ActiveSlot.Position.Y) <= GeoramaVillagers.PlayerBodyHeight)
                {
                    Player.Position += Away / Distance * (Reach - Distance);
                }
            }

            if (IsStepped)
            {
                StepVillagerCharacters();
            }
        }

        /// <summary>
        /// The talk start (ebattle's walk tick): near a villager the player can talk to, its talk event runs every tick when it has one (Jibubu's
        /// program 11, which talks on OK itself); otherwise OK runs program 256, which sets the talk up.
        /// </summary>
        private void StartNearTalk(int PadBits)
        {
            if (Villagers == null)
            {
                return;
            }

            int Slot = Villagers.FindTalkTarget(Player.Position);
            TalkTargetSlot = Slot;
            if (Slot == GeoramaVillagers.NoSlot || (IsPlaceShared() && GetOtherSeat(ActiveSeat).Talk.IsOpen && GetOtherSeat(ActiveSeat).Talk.Slot == Slot))
            {
                return;
            }

            GeoramaVillagerInfo Info = Villagers.GetInfo(Villagers.ArraySlot[Slot].Villager);
            int Program = 0;
            if (Info != null && Info.HasTalkEvent)
            {
                Program = Info.TalkEvent;
            }
            else if ((PadBits & TownPadConfirm) != 0)
            {
                Program = TalkProgram;
            }

            if (Program <= 0 || !EventScript.HasProgram(Program))
            {
                return;
            }

            TalkSlot = Slot;
            StartTownProgram(Program, PadBits);
        }

        /// <summary>
        /// The quests the menu's notebook shows, once a villager has given one.
        /// </summary>
        private void PrepareQuests()
        {
            MenuBar.HasQuests = Options.IsOn(BrightSkyOptions.Rows.VillagerQuests) && Quests.HasNotebook;
            if (MenuBar.HasQuests)
            {
                MenuBar.ListQuest = Quests.GetEntries(ListDungeonSetup);
            }
        }

        /// <summary>
        /// What a villager answers to the hello of an ally, or null when Toan greets him.
        /// </summary>
        private DungeonEventMessage GetAllyHello(GeoramaVillager Talker)
        {
            GeoramaVillagerInfo Info = Villagers.GetInfo(Talker.Villager);
            if (Info == null || GetGeorama() == null || !Options.IsOn(BrightSkyOptions.Rows.TownAllies))
            {
                return null;
            }

            return Allies.GetTalk(GetGeorama().Town.TownNumber, Character.Number, Info.CharacterName, CharacterNameTag.GetNames(ArrayMember));
        }

        /// <summary>
        /// The quests of this villager, or null when he has none or they are turned off.
        /// </summary>
        private VillagerQuestGiver GetQuestGiver(GeoramaVillager Talker)
        {
            GeoramaVillagerInfo Info = Villagers.GetInfo(Talker.Villager);
            if (Info == null || !Options.IsOn(BrightSkyOptions.Rows.VillagerQuests))
            {
                return null;
            }

            return Quests.GetGiver(Info.CharacterName);
        }

        /// <summary>
        /// The villager answers about his quests, with the reward of the one done.
        /// </summary>
        private void AnswerWork(GeoramaVillager Talker)
        {
            VillagerQuestGiver Giver = GetQuestGiver(Talker);
            if (Giver == null)
            {
                Talk.Close();
                return;
            }

            Talk.ShowText(Quests.Ask(Giver, ListDungeonSetup, ListDungeonRecord, Pack.CanTakeItem()));
            Item Reward;
            if (Quests.IsPowderGiven && DicItemByName.TryGetValue(VillagerQuests.MonsterReward, out Reward))
            {
                Pack.AddItem(OwnedItem.CreateFresh(Reward, GameRandom));
                Player.Sounds.Play(DungeonSoundNumbers.ItemGet);
            }

            if (Quests.GivenPoints > 0)
            {
                FishingRecords.Points += Quests.GivenPoints;
                Player.Sounds.Play(DungeonSoundNumbers.ItemGet);
            }
        }

        /// <summary>
        /// Once a town or house program ends: its _FADEOUT_TO_EVENT program runs, or the talk it set up opens (_SET_RETURN_CODE(9)).
        /// </summary>
        private void AfterTownProgram()
        {
            if (SceneMap == null || !SceneMap.IsWalkable)
            {
                return;
            }

            if (EventScript.FadeOutEvent != DungeonEventScript.NoFadeOutEvent)
            {
                int FadeOutEvent = EventScript.FadeOutEvent;
                EventScript.FadeOutEvent = DungeonEventScript.NoFadeOutEvent;
                if (EventScript.HasProgram(FadeOutEvent))
                {
                    StartTownProgram(FadeOutEvent, 0);
                }

                return;
            }

            if (EventScript.ReturnCode == DungeonEventScript.TalkReturnCode && Villagers != null && TalkSlot != GeoramaVillagers.NoSlot)
            {
                GeoramaVillager Talker = Villagers.ArraySlot[TalkSlot];
                int CameraView = 0;
                if (Talker.Walks)
                {
                    CameraView = GameRandom.Next(GeoramaTalk.CameraViewCount);
                }

                Talk.Open(TalkSlot, Talker.Villager, CameraView, EventScript.ListTalkMessage, EventScript.TalkSelectKind, EventScript.TalkSelectMessage,
                    EventScript, GetQuestGiver(Talker) != null, GetAllyHello(Talker));
                Player.StartScene(Player.Position, Player.Facing);
                EventPlayerSeconds = 0f;
                Player.PoseScene(GeoramaVillager.StandMotion, EventPlayerSeconds);
                return;
            }

            TalkSlot = GeoramaVillagers.NoSlot;
        }

        /// <summary>
        /// A talk tick (TalkMode): the player and the villager turn to each other, the others fade out at once, the camera stands beside the two
        /// in town; once the talk ends the player walks again.
        /// </summary>
        private void UpdateTalk(int PadBits)
        {
            GeoramaVillager Talker = Villagers.ArraySlot[Talk.Slot];
            bool IsOpen = Talk.Update((PadBits & TownPadConfirm) != 0, (PadBits & TownPadCancel) != 0, (PadBits & TownPadUp) != 0,
                (PadBits & TownPadDown) != 0, EventScript);
            GeoramaGround Ground = GetGeorama();
            if (Talk.IsHomeAsked)
            {
                Talk.IsHomeAsked = false;
                if (Ground != null && Talk.Villager >= 0 && Talk.Villager < GeoramaGround.VillagerSaveCount)
                {
                    Ground.ArrayVillagerFlags[Talk.Villager] |= GeoramaGround.AskedHomeFlag;
                }
            }

            if (Talk.IsWorkAsked)
            {
                Talk.IsWorkAsked = false;
                AnswerWork(Talker);
            }

            Vector3 Look = Talker.Position - Player.Position;
            float PlayerYaw = (float)Math.Atan2(Look.X, Look.Z);
            Player.Facing = GeoramaEditor.StepAngle(Player.Facing, PlayerYaw, GeoramaTalk.TurnStep);
            // EdTalkMode: a villager with TALK_ROT keeps its facing inside a house (Matataki's Couscous and Mr. Mustache).
            GeoramaVillagerInfo TalkerInfo = Villagers.GetInfo(Talker.Villager);
            if (!IsInInterior() || TalkerInfo == null || !TalkerInfo.IsTalkTurnKept)
            {
                Talker.Turn = GeoramaEditor.StepAngle(Talker.Turn, MathHelper.WrapAngle(PlayerYaw + MathHelper.Pi), GeoramaTalk.TurnStep);
            }

            Talker.IsSequenceEnabled = false;
            Talker.Motion = Talk.GetVillagerMotion();
            if (IsPlaceShared())
            {
                Talker.IsTalking = true;
            }
            else
            {
                foreach (GeoramaVillager ActiveSlot in Villagers.ArraySlot)
                {
                    ActiveSlot.AlphaStepOverride = GeoramaVillager.FullAlpha;
                    ActiveSlot.IsNearCamera = ActiveSlot == Talker;
                    if (ActiveSlot != Talker)
                    {
                        ActiveSlot.PlayStep();
                    }

                    ActiveSlot.StepAlpha();
                }

                StepVillagerCharacters();
            }
            EventPlayerSeconds += TickSeconds;
            Player.PoseScene(GeoramaVillager.StandMotion, EventPlayerSeconds);
            if (!IsInInterior())
            {
                Vector3 Eye;
                Vector3 LookAt;
                Talk.GetCamera(Player.Position, Talker.Position, out Eye, out LookAt);
                Camera.ShowScene(Eye, LookAt);
            }
            else
            {
                UpdateWalkCamera();
            }

            // GetScrPosFromChar: each one's point 0.85 of its body height up.
            Vector3 PlayerScreen = ProjectToScreen(Player.Position + new Vector3(0f, BalloonPointHeight * Character.Height, 0f));
            float TalkerHeight = 0f;
            if (Talker.Character != null)
            {
                TalkerHeight = Talker.Character.Definition.BodyHeight;
            }

            Vector3 TalkerScreen = ProjectToScreen(Talker.Position + new Vector3(0f, BalloonPointHeight * TalkerHeight, 0f));
            Talk.PlaceBubble(new Point((int)PlayerScreen.X, (int)PlayerScreen.Y), new Point((int)TalkerScreen.X, (int)TalkerScreen.Y));

            if (!IsOpen)
            {
                Talker.Motion = GeoramaVillager.StandMotion;
                Player.EndScene(Player.Position, Player.Facing);
                if (!IsInInterior())
                {
                    Camera.Reset(Player.Position, Player.Facing);
                }

                if (Talk.ShopNumber != GeoramaTalk.NoShop)
                {
                    OpenShop(Talk.ShopNumber);
                }
                else if (Talk.EventNumber != GeoramaTalk.NoEvent && EventScript.HasProgram(Talk.EventNumber))
                {
                    StartTownProgram(Talk.EventNumber, 0);
                }

                TalkSlot = GeoramaVillagers.NoSlot;
            }

            StepTownFloor();
            UpdateMusic();
            StepSounds();
        }

        private void SetInteriorViewer()
        {
            Floor.InteriorCamera.Viewer = 0;
            if (!ActiveSeat.IsFirst)
            {
                Floor.InteriorCamera.Viewer = 1;
            }
        }

        /// <summary>
        /// The walking camera: an interior's fixed camera for the player's place (its CAMERA records) looks at 17 over the player through the cfg's PROJECTION, a town's
        /// follows him.
        /// </summary>
        private void UpdateWalkCamera()
        {
            if (Floor.InteriorCamera.HasCamera)
            {
                SetInteriorViewer();
                float Projection = DungeonCamera.ProjectionScale;
                if (Floor.PartSet.Projection != DungeonPartSet.NoProjection)
                {
                    Projection = Floor.PartSet.Projection;
                }

                if (Floor.InteriorCamera.Step(Player.Position))
                {
                    Camera.WatchFrom(Floor.InteriorCamera.GetEye(), Player.Position + new Vector3(0f, InteriorCameraLift, 0f), Projection);
                }

                return;
            }

            Camera.Update(Player.Position, Player.Facing, GetStickX(), false, Vector3.Zero, Floor.CameraCollision);
        }

        /// <summary>
        /// EditLoop's NowTime: the town clock goes on while the player walks, the lights with it; a new part of the day runs program 132, which
        /// chooses the villagers again; a map with no georama only shows the day.
        /// </summary>
        private void StepTownClock()
        {
            if (IsInInterior() || Floor.PartSet.IsTimeStopped)
            {
                return;
            }

            float OldClock = Floor.PartSet.Clock;
            float Clock = OldClock + TownClockStep * Options.TownTimeFactor;
            if (OldClock < NewDayClock && Clock >= NewDayClock)
            {
                TownDay = Math.Min(TownDay + 1, DayLimit);
            }

            if (Clock >= TownClockLoop)
            {
                Clock -= TownClockLoop;
            }

            Floor.PartSet.Clock = Clock;
            Floor.PartSet.ApplyClock();
            int Period = DungeonPartSet.GetTimePeriod(Clock);
            if (Period != TownPeriod)
            {
                TownPeriod = Period;
                if (Floor.Georama == null)
                {
                    StartDayBanner();
                }
                else if (EventScript.HasProgram(PeriodProgram))
                {
                    StartTownProgram(PeriodProgram, 0);
                }
            }
        }

        /// <summary>
        /// EdGetEvent and SearchMapJump on OK: in town, the door the player faces within 10 of runs its program with its place, turn and camera
        /// (_GET_V_ARG), or opens on its interior; in a house, any door opens on the town.
        /// </summary>
        private bool OpenNearDoor(int PadBits)
        {
            bool IsInside = IsInInterior();
            float Range = GeoramaDoor.TownFacingRange;
            if (IsInside)
            {
                Range = GeoramaDoor.InteriorFacingRange;
            }

            foreach (GeoramaDoor NearDoor in Floor.ListDoor)
            {
                if (NearDoor.IsDungeonWay || !NearDoor.IsReached(Player.Position, Player.Facing, Range))
                {
                    continue;
                }

                if (IsInside)
                {
                    StartDoorOut(NearDoor, DungeonEventScript.NoMapEvent);
                    return true;
                }

                if (NearDoor.Program > GeoramaDoor.NoProgram && EventScript.HasProgram(NearDoor.Program))
                {
                    EventScript.ArrayVectorArgument[0] = NearDoor.Position;
                    EventScript.ArrayVectorArgument[1] = new Vector3(0f, NearDoor.Turn, 0f);
                    EventScript.ArrayVectorArgument[2] = NearDoor.CameraPosition;
                    StartTownProgram(NearDoor.Program, PadBits);
                    return true;
                }

                StartDoorIn(NearDoor, NearDoor.InteriorName, NearDoor.Plot, DungeonEventScript.NoMapEvent);
                return true;
            }

            return false;
        }

        /// <summary>
        /// GotoInterior: the screen fades out over 100; through a door the player stands on it in its motion, the camera at its extent looking at
        /// him, its sound at 100. A script's way in (_GOTO_INTERIOR) has neither.
        /// </summary>
        private void StartDoorIn(GeoramaDoor Door, string InteriorName, int Plot, int StartEvent)
        {
            IsDoorRunning = true;
            IsDoorEntering = true;
            IsDoorFromScript = Door == null;
            OpenedDoor = Door;
            DoorTicksLeft = DoorInTicks;
            DoorInterior = InteriorName;
            DoorPlot = Plot;
            // SndGetBgmNo: the music loaded, silent or not.
            DoorInMusic = GetLoadedMusic();
            DoorStartEvent = StartEvent;
            DoorSoundKind = GeoramaDoor.NoSound;
            DoorCharacter = null;
            TownPlayerPosition = Player.Position;
            TownPlayerFacing = Player.Facing;
            Player.StartScene(Player.Position, Player.Facing);
            if (Door != null)
            {
                DoorSoundKind = Door.SoundKind;
                Player.StartScene(Door.Position, Door.Turn);
                StartDoorMotion(GeoramaDoor.GetMotion(Door.SoundKind, Door.Side == GeoramaDoor.SideA));
                Camera.ShowScene(Door.CameraPosition, Door.Position + new Vector3(0f, DoorCameraLift, 0f));
            }

            EventPlayerSeconds = 0f;
            Player.PoseScene(GeoramaVillager.StandMotion, EventPlayerSeconds);
            FadeOutDoor();
        }

        /// <summary>
        /// edit_in's way out: through the door the player stands at its side in its motion, its sound at 100; the count runs out over 140
        /// behind a fade of 100. A script's way out (_GOTO_OUTSIDE) has neither, and names the town's program to run outside.
        /// </summary>
        private void StartDoorOut(GeoramaDoor Door, int Program)
        {
            IsDoorRunning = true;
            IsDoorEntering = false;
            IsDoorFromScript = Door == null;
            OpenedDoor = Door;
            DoorTicksLeft = DoorOutTicks;
            OutsideProgram = Program;
            DoorSoundKind = GeoramaDoor.NoSound;
            DoorCharacter = null;
            Player.StartScene(Player.Position, Player.Facing);
            if (Door != null)
            {
                DoorSoundKind = Door.SoundKind;
                Player.StartScene(Door.StandPosition, Door.StandTurn);
                StartDoorMotion(GeoramaDoor.GetMotion(Door.SoundKind, Door.Side == GeoramaDoor.SideA));
            }

            EventPlayerSeconds = 0f;
            Player.PoseScene(GeoramaVillager.StandMotion, EventPlayerSeconds);
            FadeOutDoor();
        }

        /// <summary>
        /// Chara->SetMotion(EdGetDoorMotion, 6): the door's motions, played once, are those of the towns' own Toan. The same numbers are blows for the
        /// character of the dungeons that walks here, who only stands when another than Toan opens.
        /// </summary>
        private void StartDoorMotion(int TownMotion)
        {
            DungeonEventModel Definition = Dungeon.GetEventModel(DungeonSceneMap.MainCharacterPackPath, DungeonSceneMap.MainCharacterConfigName);
            if (GetCurrentCharacter() != FirstMember || Definition == null)
            {
                return;
            }

            DoorCharacter = new DungeonEventCharacter(Definition, GetEventModel(Definition.PackPath, Definition.ModelName));
            if (PlayerTextures != null)
            {
                DoorCharacter.UsePlayerTextures(PlayerTextures);
            }

            DoorCharacter.Position = Player.Position;
            DoorCharacter.Rotation = new Vector3(0f, Player.Facing, 0f);
            DoorCharacter.SetMotion(TownMotion, true, true);
            DoorCharacter.ClearCloths();
        }

        /// <summary>
        /// A door tick: the count goes down, the open sound plays at 100; in goes once below 150 with the fade over, out once below 0.
        /// </summary>
        private void UpdateDoor()
        {
            --DoorTicksLeft;
            EventPlayerSeconds += TickSeconds;
            Player.PoseScene(GeoramaVillager.StandMotion, EventPlayerSeconds);
            if (DoorCharacter != null)
            {
                DoorCharacter.Step();
                DoorCharacter.StepCloths(GetClothWind());
            }

            if (DoorTicksLeft == DoorSoundTicks)
            {
                PlayDoorSound(GeoramaDoor.GetOpenSound(DoorSoundKind));
            }

            if (IsDoorEntering && DoorTicksLeft < DoorLoadTicks && IsDoorFadeOver())
            {
                EnterInterior();
            }
            else if (!IsDoorEntering && DoorTicksLeft < 0)
            {
                LeaveInterior();
            }

            StepTownFloor();
            UpdateMusic();
            StepSounds();
        }

        private void ReadMapMessages(DungeonSceneMap MessageMap)
        {
            if (File.Exists(BrightSkyContent.DataPath + MessageMap.EventMessagePath))
            {
                EventScript.SetMapMessages(File.ReadAllBytes(BrightSkyContent.DataPath + MessageMap.EventMessagePath));
            }
        }

        private void PlayDoorSound(int Sound)
        {
            if (Sound != GeoramaDoor.NoSound)
            {
                Player.Sounds.Play(Sound);
            }
        }

        /// <summary>
        /// edit_in's start: the house's map for the part of the day (m, e or n), its script with the town's talk messages, its lights and
        /// projection; the player on its door facing in, the close sound, the start event (128 unless given) and a fade in over 64.
        /// </summary>
        private void EnterInterior()
        {
            IsDoorRunning = false;
            DoorCharacter = null;
            ActiveSeat.IsDoorForBoth = false;
            DungeonPlace VisitedHouse = FindVisitedHouse(DoorInterior);
            if (VisitedHouse != null)
            {
                ActiveSeat.Place = VisitedHouse;
                ArriveInHouse();
                FadeInDoor();
                return;
            }

            DungeonSceneMap InteriorMap = new DungeonSceneMap(SceneMap, DoorInterior, GetTimePeriod());
            List<string> ListInteriorHidden = new List<string>();
            GeoramaGround DoorGround = Floor.Georama;
            if (DoorGround != null && DoorPlot >= 0 && DoorPlot < GeoramaMapInfo.PlotCount)
            {
                // EdInteriorJumpID: the link of the house's MAPJUMP that names this interior (0 when none does).
                int DoorLink = 0;
                foreach (DungeonMapJump ActiveMapJump in DoorGround.MapInfo.ArrayPlotMapJump[DoorPlot])
                {
                    if (ActiveMapJump.MapName == DoorInterior)
                    {
                        DoorLink = ActiveMapJump.LinkNumber;
                    }
                }

                DoorGround.GetInteriorObjects(DoorPlot, DoorLink, InteriorMap.ListSwitchObjectName, ListInteriorHidden);
            }
            // A house without a script of its own (Matataki's water mills i02c15 and i02c16) still opens: LoadScript then runs nothing.
            bool HasInteriorScript = File.Exists(BrightSkyContent.DataPath + InteriorMap.EventScriptPath + MonsterScript.FileExtension);
            if (!CheckFile(BrightSkyContent.DataPath + InteriorMap.ConfigPath))
            {
                Player.EndScene(TownPlayerPosition, TownPlayerFacing);
                Camera.Reset(Player.Position, Player.Facing);
                FadeInDoor();
                return;
            }

            bool IsMusicChanged = ActiveSeat == ListSeat[0];
            if (IsMusicChanged)
            {
                Floor.TownSounds.StopAll(Player.Sounds);
                // The town's ambience goes on indoors, lower.
                Music.SetAmbientVolume(InteriorAmbientVolume);
            }

            DungeonPlace TownPlace = ActiveSeat.Place;
            bool IsTownEmpty = !IsPlaceShared();
            ActiveSeat.Place = new DungeonPlace(TownPlace);
            SceneMap = InteriorMap;
            MonsterScript InteriorScript = new MonsterScript(new byte[EmptyScriptSize]);
            if (HasInteriorScript)
            {
                InteriorScript = new MonsterScript(InteriorMap.EventScriptPath);
            }

            EventScript = new DungeonEventScript(InteriorScript, Dungeon, this, GameRandom);
            EventScript.SetTownWindows(ArrayTownWindowSetting);
            ReadMapMessages(InteriorMap);
            if (File.Exists(BrightSkyContent.DataPath + InteriorMap.TalkMessagePath))
            {
                EventScript.SetTalkMessages(File.ReadAllBytes(BrightSkyContent.DataPath + InteriorMap.TalkMessagePath));
            }

            EventScript.SetMainCharacterBase(DungeonSceneMap.MainCharacterPackPath, DungeonSceneMap.MainCharacterConfigName, PlayerTextures);
            Floor = new DungeonFloor(GraphicsDevice, Content, InteriorMap, DicFloorModelByPath, MapTextures);
            foreach (string MissingModelPath in Floor.ListMissingModelPath)
            {
                ListLoadError.Add("Missing " + MissingModelPath);
            }

            foreach (string HiddenName in ListInteriorHidden)
            {
                Floor.SetObjectShown(HiddenName, false);
            }

            LoadMapFlags();
            LoadMapNpcs();
            LoadMotionParts();
            if (IsMusicChanged && Floor.PartSet.MusicNumber != DungeonPartSet.NoMusic)
            {
                PlayMusic(Floor.PartSet.MusicNumber);
            }

            // A house of a map with no georama (Yellow Drops' s2201) has no villagers of the town to put away.
            if (TownPlace.Villagers != null)
            {
                Villagers = new GeoramaVillagers(TownPlace.Villagers);
                if (IsTownEmpty)
                {
                    TownPlace.Villagers.ClearSlots();
                }
            }

            ArriveInHouse();
            int StartEvent = DoorStartEvent;
            if (StartEvent == DungeonEventScript.NoMapEvent)
            {
                StartEvent = TownStartProgram;
            }

            if (EventScript.HasProgram(StartEvent))
            {
                StartTownProgram(StartEvent, 0);
            }

            if (!EventScript.HasFade() || ActiveSeat.DoorShade > 0f)
            {
                FadeInDoor();
            }
        }

        /// <summary>
        /// The active player stands at the way in of its house.
        /// </summary>
        private void ArriveInHouse()
        {
            TalkSlot = GeoramaVillagers.NoSlot;
            // GetMapJumpPos: the door of the link walked through in town, as the upper rooms' (i01h011, link 1); a script comes by link 0.
            int ArrivalLink = 0;
            if (OpenedDoor != null)
            {
                ArrivalLink = OpenedDoor.LinkNumber;
            }

            GeoramaDoor WayOut = GetInteriorWayOut(ArrivalLink);
            Vector3 Arrival = Vector3.Zero;
            float ArrivalFacing = 0f;
            if (WayOut != null)
            {
                Arrival = WayOut.Position;
                ArrivalFacing = MathHelper.WrapAngle(MathHelper.Pi + WayOut.Turn);
            }

            Player.EndScene(Arrival, ArrivalFacing);
            StepAside();
            Player.ResetMovePower();
            Camera.Reset(Player.Position, Player.Facing);
            UpdateWalkCamera();
            TownWalkTicks = 0;
            PlayDoorSound(GeoramaDoor.GetCloseSound(DoorSoundKind));
        }

        /// <summary>
        /// The house's door of that link to the town, where the player arrives.
        /// </summary>
        private GeoramaDoor GetInteriorWayOut(int LinkNumber)
        {
            foreach (GeoramaDoor ActiveDoor in Floor.ListDoor)
            {
                if (ActiveDoor.LinkNumber == LinkNumber)
                {
                    return ActiveDoor;
                }
            }

            return null;
        }

        /// <summary>
        /// Back in town (edit_in's end): the player at the house's door facing out, the camera at its extent following him, the town's music,
        /// the close sound, a fade in over 64, the hour's villagers again, then the program _GOTO_OUTSIDE named.
        /// </summary>
        private void LeaveInterior()
        {
            IsDoorRunning = false;
            DoorCharacter = null;
            ActiveSeat.IsDoorForBoth = false;
            string LeftInterior = SceneMap.InteriorName;
            int HouseOutsideMusic = OutsideMusic;
            LeaveHouse();
            bool IsTownWalked = IsPlaceShared();
            bool IsMusicChanged = ActiveSeat == ListSeat[0];
            if (!IsTownWalked)
            {
                LoadMapFlags();
            }

            Camera.SetProjectionScale(DungeonCamera.ProjectionScale);
            GeoramaDoor TownDoor = Floor.GetDoorTo(LeftInterior);
            if (TownDoor != null)
            {
                Player.EndScene(TownDoor.Position, MathHelper.WrapAngle(TownDoor.Turn + MathHelper.Pi));
                Vector3 ToEye = TownDoor.CameraPosition - TownDoor.Position;
                Camera.Reset(Player.Position, Player.Facing, MathHelper.WrapAngle((float)Math.Atan2(ToEye.X, ToEye.Z) - Player.Facing));
            }
            else
            {
                Player.EndScene(TownPlayerPosition, TownPlayerFacing);
                Camera.Reset(Player.Position, Player.Facing);
            }

            StepAside();
            Player.ResetMovePower();
            if (IsMusicChanged)
            {
                if (HouseOutsideMusic != DungeonMusic.NoMusic)
                {
                    PlayMusic(HouseOutsideMusic);
                }
                else
                {
                    PlayMusic(DoorInMusic);
                }

                PlayTownAmbient();
                Music.SetAmbientVolume(1f);
            }

            if (!(IsDoorFromScript && LeftInterior == SilentExitInterior))
            {
                PlayDoorSound(GeoramaDoor.GetCloseSound(DoorSoundKind));
            }

            TownWalkTicks = 0;
            TalkSlot = GeoramaVillagers.NoSlot;
            if (!IsTownWalked)
            {
                LoadVillagers();
            }

            bool IsProgramStarted = false;
            if (OutsideProgram >= 0 && EventScript.HasProgram(OutsideProgram))
            {
                int Program = OutsideProgram;
                OutsideProgram = DungeonEventScript.NoMapEvent;
                IsProgramStarted = true;
                StartTownProgram(Program, 0);
            }

            // The town's script still holds the way in's fade out unless a program started since.
            if (!IsProgramStarted || !EventScript.HasFade() || IsTownWalked)
            {
                FadeInDoor();
            }
        }

        /// <summary>
        /// EditLoad as a town map opens: the town's save puts its parts, chips and villagers back on the empty ground. A town never seen starts
        /// as a new game's (nothing found) or, with IsDeveloperTownStart, as the developer's layout. Then the wishes are checked and drawn.
        /// </summary>
        private void OpenTownGeorama(DungeonSceneMap TownMap)
        {
            GeoramaGround Ground = Floor.Georama;
            bool IsNewTown = !DicTownSave.ContainsKey(Ground.Town.TownNumber);
            GeoramaTownSave TownSave = GetTownSave(Ground.Town);
            if (IsNewTown && IsDeveloperTownStart)
            {
                Ground.UnlockDeveloperParts();
                if (File.Exists(BrightSkyContent.DataPath + TownMap.LayoutPath))
                {
                    Ground.LoadLayout(File.ReadAllBytes(BrightSkyContent.DataPath + TownMap.LayoutPath));
                }
                else
                {
                    ListLoadError.Add("Missing " + BrightSkyContent.DataPath + TownMap.LayoutPath);
                }
            }
            else
            {
                TownSave.Restore(Ground);
            }

            Ground.StoryProgress = GetGameIntFlag(StoryIntFlag);
            Ground.RequestCheck();
            Floor.SyncGeorama(GraphicsDevice, Content);
        }

        /// <summary>
        /// EditSave as the town map closes: what the player built stays for the next visit. Once the scene map is left its floor stays behind
        /// until the next one loads, and is no longer kept (a loaded save may have replaced the town since).
        /// </summary>
        private void KeepTownGeorama()
        {
            if (SceneMap != null && GetGeorama() != null)
            {
                GetTownSave(GetGeorama().Town).Keep(GetGeorama());
            }
        }

        /// <summary>
        /// InitMenuMove(MENU_MOVE_WORLD_MAP) as the town menu opens: the furthest region's map (IsLoadMapNo), the map Toan stands on, and by place
        /// whether it was visited (GetVisitInfo: the maps entered, the dungeons entered, Matataki always) and whether Bright Sky has its map.
        /// </summary>
        private void PrepareWorldMap()
        {
            if (IsGameCleared && SetVisitedMap.Contains(WorldMapCastleApproachMap))
            {
                SetVisitedMap.Add(WorldMapDemonShaftMap);
            }

            bool[] ArrayVisited = new bool[WorldMapPage.PlaceCount];
            bool[] ArrayReachable = new bool[WorldMapPage.PlaceCount];
            for (int P = 0; P < WorldMapPage.PlaceCount; ++P)
            {
                int Target = WorldMapPage.ArrayPlaceMap[P];
                if (Target >= WorldMapDungeonMaps)
                {
                    int TargetDungeon = FindDungeonIndex(Target - WorldMapDungeonMaps);
                    ArrayReachable[P] = TargetDungeon >= 0;
                    ArrayVisited[P] = TargetDungeon >= 0 && ListDungeonRecord[TargetDungeon].FloorReached != DungeonRecord.NotEntered;
                }
                else
                {
                    int TargetDungeon;
                    ArrayReachable[P] = FindWorldMapSceneMap(Target, out TargetDungeon) != null;
                    ArrayVisited[P] = SetVisitedMap.Contains(Target) || Target == WorldMapMatatakiMap;
                }
            }

            int Region = WorldMapPage.GetRegion(SetVisitedMap, GetDungeonsEntered());
            CharacterModel MapModel = GetOptionalModel(BrightSkyContent.GetPackedModelPath(WorldMapPage.GetPackPath(Region), WorldMapPage.GetModelMember(Region)));
            MenuBar.PrepareWorldMap(MapModel, GetResumeMapNumber() - 1, ArrayVisited, ArrayReachable);
        }

        /// <summary>
        /// QuestDungeon: by the game's dungeon number, whether it was entered.
        /// </summary>
        private bool[] GetDungeonsEntered()
        {
            bool[] ArrayDungeonEntered = new bool[WorldMapPage.RegionCount];
            for (int D = 0; D < ListDungeonSetup.Count; ++D)
            {
                int Number = ListDungeonSetup[D].Number;
                if (Number >= 0 && Number < ArrayDungeonEntered.Length && ListDungeonRecord[D].FloorReached != DungeonRecord.NotEntered)
                {
                    ArrayDungeonEntered[Number] = true;
                }
            }

            return ArrayDungeonEntered;
        }

        /// <summary>
        /// GetAtoraMaxVillage: the furthest town whose map or dungeon was entered, whose Atla board is the last of those L1 and R1 turn through.
        /// </summary>
        private int GetFurthestTown()
        {
            bool[] ArrayDungeonEntered = GetDungeonsEntered();
            if (ArrayDungeonEntered[GeoramaTown.DarkHeavenCastleTown])
            {
                return GeoramaTown.DarkHeavenCastleTown;
            }

            int Furthest = GeoramaTown.NoruneTown;
            for (int T = 0; T <= GeoramaTown.YellowDropsTown; ++T)
            {
                if (SetVisitedMap.Contains(T) || ArrayDungeonEntered[T])
                {
                    Furthest = T;
                }
            }

            return Furthest;
        }

        /// <summary>
        /// The dungeon of that number (the game's, Divine Beast Cave 0), -1 when Bright Sky has none.
        /// </summary>
        private int FindDungeonIndex(int Number)
        {
            for (int D = 0; D < ListDungeonSetup.Count; ++D)
            {
                if (ListDungeonSetup[D].Number == Number)
                {
                    return D;
                }
            }

            return -1;
        }

        /// <summary>
        /// The dungeon whose scene maps hold the map (counted from 1, as _MAP_JUMP gives it), and that scene map; -1 and null when none does.
        /// </summary>
        private int FindSceneMapDungeon(int MapNumber, out DungeonSceneMap FoundMap)
        {
            for (int D = 0; D < ListDungeonSetup.Count; ++D)
            {
                FoundMap = ListDungeonSetup[D].GetSceneMap(MapNumber);
                if (FoundMap != null)
                {
                    return D;
                }
            }

            FoundMap = null;
            return -1;
        }

        /// <summary>
        /// The walkable scene map of the game's map number among Bright Sky's dungeons, and its dungeon; null when there is none.
        /// </summary>
        private DungeonSceneMap FindWorldMapSceneMap(int MapNumber, out int DungeonOfMap)
        {
            DungeonOfMap = -1;
            for (int D = 0; D < ListDungeonSetup.Count; ++D)
            {
                DungeonSceneMap FoundMap = ListDungeonSetup[D].GetSceneMap(MapNumber + 1);
                if (FoundMap != null && FoundMap.IsWalkable)
                {
                    DungeonOfMap = D;
                    return FoundMap;
                }
            }

            return null;
        }

        /// <summary>
        /// MapJump from the world map: a dungeon's place opens its entrance board on its floors (the game's dungeon entrance); a town's or a
        /// field's opens its map with its own start (program 128), loading its dungeon first when it is another's.
        /// </summary>
        private void JumpFromWorldMap(int TargetMap)
        {
            if (TargetMap >= WorldMapDungeonMaps)
            {
                int TargetDungeon = FindDungeonIndex(TargetMap - WorldMapDungeonMaps);
                if (TargetDungeon < 0)
                {
                    return;
                }

                ReturnToEntrance();
                EntranceMenu.Open(TargetDungeon);
                EntranceMenu.OpenFloors();
                return;
            }

            int MapDungeon;
            DungeonSceneMap TargetSceneMap = FindWorldMapSceneMap(TargetMap, out MapDungeon);
            if (TargetSceneMap == null)
            {
                return;
            }

            OldMapNumber = GetShownMapNumber();
            LeaveSceneMap();
            if (MapDungeon != DungeonIndex || Dungeon == null)
            {
                if (!LoadDungeon(MapDungeon))
                {
                    return;
                }
            }

            StartSceneMap(TargetSceneMap, DungeonEventScript.NoMapEvent);
        }

        /// <summary>
        /// The 3D world map between the dimmed scene and the page's sprites (DrawWorldMap): the menu's light (96 from (0.3, 1, 0.3), ambient 80),
        /// no fog, on a cleared depth, at the page's alpha.
        /// </summary>
        private void DrawWorldMap()
        {
            WorldMapPage Page = MenuBar.WorldMap;
            DungeonLighting MapLighting = new DungeonLighting();
            MapLighting.Ambient = new Vector3(80f, 80f, 80f);
            MapLighting.SetLight(1, new Vector3(0.3f, 1f, 0.3f), new Vector3(96f, 96f, 96f));
            Matrix MapWorld = Page.GetWorld();
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Page.Model.SetLighting(MapLighting, MapLighting.Ambient, MapWorld);
            Page.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, WorldMapPage.View, WorldMapPage.ProjectionMatrix, MapWorld,
                Page.MapAlpha / (float)BrightSkyInterface.FullIntensity);
        }

        /// <summary>
        /// The models the menu's pages ask for: the effect of a changed weapon or of a used item when it starts (CMenuEffectDataLoad), and the weapons
        /// of the weapon page, no more than one from a file a frame.
        /// </summary>
        private void LoadMenuModels()
        {
            WeaponChangeEffect ChangeEffect = WeaponPage.Commands.Effect;
            if (ChangeEffect.IsWaiting)
            {
                ChangeEffect.SetModel(GetOptionalModel(ChangeEffect.ModelPath));
            }

            if (Menu.Effect.IsWaiting)
            {
                Menu.Effect.SetModel(GetOptionalModel(ItemUseEffect.ModelPath));
            }

            string FigurePath = Menu.Panel.GetWantedFigurePath();
            if (MenuBar.IsItemPageShown && FigurePath.Length > 0)
            {
                Menu.Panel.SetFigure(GetOptionalModel(FigurePath));
            }

            if (!MenuBar.IsWeaponPageShown)
            {
                return;
            }

            bool IsLoadedFromFile = false;
            string WantedPath = WeaponPage.GetWantedModelPath();
            while (!IsLoadedFromFile && WantedPath.Length > 0)
            {
                IsLoadedFromFile = !DicModelByPath.ContainsKey(WantedPath);
                WeaponPage.SetWantedModel(GetOptionalModel(WantedPath));
                WantedPath = WeaponPage.GetWantedModelPath();
            }
        }

        /// <summary>
        /// The weapons in sight on the weapon page under the menu's light (BtlWeaponDraw), through the menu's camera on a cleared depth.
        /// </summary>
        private void DrawMenuWeapons()
        {
            DungeonLighting WeaponLighting = new DungeonLighting();
            WeaponLighting.Ambient = new Vector3(80f, 80f, 80f);
            WeaponLighting.SetLight(1, new Vector3(0.3f, 1f, 0.3f), new Vector3(96f, 96f, 96f));
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            for (int S = 0; S < WeaponStock.Capacity; ++S)
            {
                CharacterModel WeaponModel = WeaponPage.GetShownModel(S);
                float WeaponOpacity = WeaponPage.GetWeaponOpacity(S);
                if (WeaponModel == null || WeaponOpacity <= 0f)
                {
                    continue;
                }

                Matrix WeaponWorld = WeaponPage.GetWeaponWorld(S);
                WeaponModel.Pose(0, 0f, false);
                WeaponModel.SetLighting(WeaponLighting, WeaponLighting.Ambient, WeaponWorld);
                WeaponModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, WorldMapPage.View, WeaponMenu.ProjectionMatrix, WeaponWorld, WeaponOpacity);
                WeaponModel.SetUnlit();
            }
        }

        /// <summary>
        /// The figure of the item page under the menu's light, or its ailment's, cut by its window (MenuPolygonDraw of MenuCharaPolyDraw).
        /// </summary>
        private void DrawItemPageFigure()
        {
            CharacterModel Figure = Menu.Panel.ShownFigure;
            Matrix FigureWorld = Menu.Panel.GetFigureWorld();
            DungeonLighting FigureLighting = new DungeonLighting();
            FigureLighting.Ambient = Menu.Panel.GetFigureAmbient(new Vector3(80f, 80f, 80f));
            FigureLighting.SetLight(1, new Vector3(0.3f, 1f, 0.3f), new Vector3(96f, 96f, 96f));

            Viewport ScreenViewport = GraphicsDevice.Viewport;
            Rectangle Window = ItemCharacterPanel.GetFigureWindow();
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            GraphicsDevice.Viewport = new Viewport(ScreenViewport.X + Window.X * ScreenViewport.Width / BrightSkyInterface.ScreenWidth,
                ScreenViewport.Y + Window.Y * ScreenViewport.Height / BrightSkyInterface.ScreenHeight,
                Window.Width * ScreenViewport.Width / BrightSkyInterface.ScreenWidth, Window.Height * ScreenViewport.Height / BrightSkyInterface.ScreenHeight);
            Figure.SetLighting(FigureLighting, FigureLighting.Ambient, FigureWorld);
            Figure.Draw(GraphicsDevice, LastGameTime, ModelEffect, WorldMapPage.View, ItemCharacterPanel.GetFigureProjection(), FigureWorld, 1f);
            Figure.SetUnlit();
            GraphicsDevice.Viewport = ScreenViewport;
        }

        /// <summary>
        /// The effect of an upgrade, a repair, a status break or a build up around the weapon of the row.
        /// </summary>
        private void DrawWeaponEffect()
        {
            WeaponChangeEffect Effect = WeaponPage.Commands.Effect;
            if (Effect.Model != null)
            {
                GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
                Effect.PoseModel();
                Effect.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, WorldMapPage.View, WeaponMenu.ProjectionMatrix, Effect.GetWorld(), 1f);
            }
        }

        /// <summary>
        /// The effect of an item used from the item page, where it was used.
        /// </summary>
        private void DrawItemUseEffect()
        {
            ItemUseEffect Effect = Menu.Effect;
            if (Effect.Model != null && !Effect.IsFinished)
            {
                GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
                Effect.PoseModel();
                Effect.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, WorldMapPage.View, WeaponMenu.ProjectionMatrix, Effect.GetWorld(), 1f);
            }
        }

        /// <summary>
        /// The map a save resumes on: the town's, also from inside one of its houses.
        /// </summary>
        private int GetResumeMapNumber()
        {
            if (TownSceneMap != null)
            {
                return TownSceneMap.MapNumber;
            }

            if (SceneMap != null)
            {
                return SceneMap.MapNumber;
            }

            // On a floor, the town the dungeon is left for.
            if (FloorSetup.GetSceneMap(FloorSetup.LeaveMapNumber) != null)
            {
                return FloorSetup.LeaveMapNumber;
            }

            return 0;
        }

        /// <summary>
        /// The game saved by itself once the player is free on a new floor or in a town: a crash or a cut never costs more than a floor. A floor's
        /// save resumes in the dungeon's town, whose board lets the party back in down to that floor. The bosses' floors have none, their story being
        /// halfway.
        /// </summary>
        private void AutoSave()
        {
            if (!IsAutoSaveDue || !Options.IsOn(BrightSkyOptions.Rows.AutoSave) || !IsGameStarted || Player.State != DungeonPlayer.PlayerStates.Free || EventScript.IsRunning || EditedScene.IsPlaying)
            {
                return;
            }

            IsAutoSaveDue = false;
            if (GetResumeMapNumber() != 0 && SaveGame(BrightSkySaveFile.AutoSlot))
            {
                AutoSaveTicksLeft = AutoSaveTicks;
            }
        }

        private GeoramaTownSave GetTownSave(GeoramaTown Town)
        {
            GeoramaTownSave TownSave;
            if (!DicTownSave.TryGetValue(Town.TownNumber, out TownSave))
            {
                TownSave = new GeoramaTownSave(Town);
                DicTownSave.Add(Town.TownNumber, TownSave);
            }
            else if (TownSave.Town == null)
            {
                TownSave = TownSave.Adopt(Town);
                DicTownSave[Town.TownNumber] = TownSave;
            }

            return TownSave;
        }

        /// <summary>
        /// The save of a town Bright Sky does not have yet: it keeps the Atla given to it until the town comes.
        /// </summary>
        private GeoramaTownSave GetMissingTownSave(int TownNumber)
        {
            GeoramaTownSave TownSave;
            if (!DicTownSave.TryGetValue(TownNumber, out TownSave))
            {
                TownSave = new GeoramaTownSave(TownNumber, null);
                DicTownSave.Add(TownNumber, TownSave);
            }

            return TownSave;
        }

        /// <summary>
        /// The save of the town whose script number is given (counted from 1), from the dungeon's scene maps; null when the dungeon has none.
        /// </summary>
        private GeoramaTownSave GetTownSaveByScriptNumber(int ScriptNumber)
        {
            foreach (DungeonSceneMap ActiveMap in FloorSetup.ListSceneMap)
            {
                if (ActiveMap.Town != null && ActiveMap.Town.ScriptNumber == ScriptNumber)
                {
                    return GetTownSave(ActiveMap.Town);
                }
            }

            return null;
        }

        /// <summary>
        /// The town the dungeon's Atla go to (getAtraToSaveData's georama, the dungeon's own number): its board's town, else its scene maps'; null
        /// when none.
        /// </summary>
        private GeoramaTownSave GetDungeonTownSave()
        {
            if (FloorSetup.BoardTown != null)
            {
                return GetTownSave(FloorSetup.BoardTown);
            }

            foreach (DungeonSceneMap ActiveMap in FloorSetup.ListSceneMap)
            {
                if (ActiveMap.Town != null)
                {
                    return GetTownSave(ActiveMap.Town);
                }
            }

            return null;
        }

        /// <summary>
        /// InitMenuAtora1 in a dungeon: the Atla board of the dungeon's town, with those of the other towns reached; null when the dungeon has no town.
        /// </summary>
        private GeoramaGround CreateDungeonBoard()
        {
            GeoramaTownSave TownSave = GetDungeonTownSave();
            if (TownSave == null)
            {
                return null;
            }

            return CreateTownBoards(MenuBar.AtlaPage, TownSave.Town.TownNumber);
        }

        /// <summary>
        /// The boards an Atla page turns through, up to the furthest town reached: the open town's own ground, and the others as their saves have
        /// them, on grounds without their maps. Returns the board of town OpenedTown.
        /// </summary>
        private GeoramaGround CreateTownBoards(AtlaBoard Board, int OpenedTown)
        {
            ListTownBoard.Clear();
            Board.ListTownGround.Clear();
            Board.Music = Music;
            GeoramaGround OpenedGround = null;
            int LastTown = Math.Max(GetFurthestTown(), OpenedTown);
            for (int T = 0; T <= LastTown; ++T)
            {
                GeoramaTown Town = FindTown(T);
                if (Town == null)
                {
                    continue;
                }

                GeoramaGround TownGround = GetGeorama();
                if (SceneMap == null || TownGround == null || TownGround.Town.TownNumber != T)
                {
                    // A town without a save has nothing on its board, and stays without one until it is entered.
                    GeoramaTownSave TownSave = new GeoramaTownSave(Town);
                    if (DicTownSave.ContainsKey(T))
                    {
                        TownSave = GetTownSave(Town);
                    }

                    TownGround = new GeoramaGround(Town, new GeoramaMapInfo(), new List<DungeonScenePart>());
                    TownSave.RestoreBoard(TownGround);
                    ListTownBoard.Add(TownGround);
                }

                TownGround.QueensShopName = GetGameIntFlag(GeoramaTown.QueensShopNameFlag);
                Board.ListTownGround.Add(TownGround);
                if (T == OpenedTown)
                {
                    OpenedGround = TownGround;
                }
            }

            return OpenedGround;
        }

        /// <summary>
        /// CEditPartsInfo::Save: the chips of the boards made from the towns' saves go back to them; the open town keeps its own ground.
        /// </summary>
        private void KeepTownBoards()
        {
            foreach (GeoramaGround ActiveBoard in ListTownBoard)
            {
                if (DicTownSave.ContainsKey(ActiveBoard.Town.TownNumber))
                {
                    GetTownSave(ActiveBoard.Town).KeepBoard(ActiveBoard);
                }
            }
        }

        /// <summary>
        /// An Atla page's boards, while the floor or the town waits: a memory that has begun leaves its game flag, the music follows the memories'
        /// fades, and the chips go back to the towns' saves as a memory begins and as the menu closes.
        /// </summary>
        private void UpdateTownBoards(AtlaBoard Board, bool IsMusicPlayed, bool IsMenuOpen)
        {
            if (Board.ListTownGround.Count == 0)
            {
                return;
            }

            if (Board.StartedMemory != AtlaBoard.NoMemory)
            {
                SetGameFlag(MemoryScene.FirstGameFlag + Board.StartedMemory, true);
                Board.StartedMemory = AtlaBoard.NoMemory;
                KeepTownBoards();
            }

            if (IsMusicPlayed)
            {
                Music.Update();
                if (MusicPlayer != null)
                {
                    MusicPlayer.Play(Music, FloorSetup.SoundSet);
                }
            }

            if (!IsMenuOpen)
            {
                KeepTownBoards();
                ListTownBoard.Clear();
                Board.ListTownGround.Clear();
            }
        }

        /// <summary>
        /// _SATRA_PARTS_GET and _SATRA_CHIP_GET: the town's part or chip, on its ground while the town is open, else in its save.
        /// </summary>
        public void GiveTownAtla(int TownScriptNumber, int AtlaId)
        {
            GeoramaGround Ground = GetGeorama();
            if (Ground != null && Ground.Town.ScriptNumber == TownScriptNumber)
            {
                bool IsGiven;
                if (AtlaId < DungeonAtla.FirstElement)
                {
                    IsGiven = GeoramaTownSave.GivePart(Ground.Town, Ground.ArrayPartState, AtlaId);
                }
                else
                {
                    IsGiven = GeoramaTownSave.GiveChip(Ground.ArrayChip, AtlaId - DungeonAtla.FirstElement);
                }

                if (IsGiven)
                {
                    ++Ground.Revision;
                }

                return;
            }

            GeoramaTownSave TownSave = GetTownSaveByScriptNumber(TownScriptNumber);
            if (TownSave == null)
            {
                TownSave = GetMissingTownSave(TownScriptNumber - 1);
            }

            TownSave.GiveAtla(AtlaId);
        }

        /// <summary>
        /// The town left: no house, door, talk nor villager remains.
        /// </summary>
        private void ClearTown()
        {
            KeepTownGeorama();
            IsDoorRunning = false;
            DoorCharacter = null;
            Talk.Close();
            TalkSlot = GeoramaVillagers.NoSlot;
            TalkTargetSlot = GeoramaVillagers.NoSlot;
            Villagers = null;
        }

        private static byte[] ReadDataFile(string RelativePath)
        {
            if (!File.Exists(BrightSkyContent.DataPath + RelativePath))
            {
                return null;
            }

            return File.ReadAllBytes(BrightSkyContent.DataPath + RelativePath);
        }

        /// <summary>
        /// The shop keys from the pad: the arrows, Cross (confirm), Circle (cancel), Triangle, Square, L1 and R1.
        /// </summary>
        private int GetShopPadBits()
        {
            return ShopBoardMenu.GetPressedPadBits(Pad);
        }

        /// <summary>
        /// EdSetShopNo then ShopNoInput: an item shop below 100, or a storage from 100, opens over the town with its keeper.
        /// </summary>
        private void OpenShop(int ShopNumber)
        {
            WeaponStock[] ArrayStock = new WeaponStock[ItemShop.CharacterCount];
            OwnedWeapon[] ArrayEquipped = new OwnedWeapon[ItemShop.CharacterCount];
            bool[] ArrayJoined = new bool[ItemShop.CharacterCount];
            Weapon[] ArrayDefault = new Weapon[ItemShop.CharacterCount];
            Weapon[] ArrayRepaired = new Weapon[ItemShop.CharacterCount];
            for (int C = 0; C < ItemShop.CharacterCount; ++C)
            {
                ArrayStock[C] = GetWeaponStock(C);
            }

            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember == null)
                {
                    continue;
                }

                int Owner = ActiveMember.StartingWeapon.Owner;
                if (Owner < 0 || Owner >= ItemShop.CharacterCount)
                {
                    continue;
                }

                ArrayJoined[Owner] = true;
                ArrayDefault[Owner] = ActiveMember.BrokenWeapon;
                ArrayRepaired[Owner] = ActiveMember.StartingWeapon;
                if (ActiveMember.Player != null)
                {
                    ArrayEquipped[Owner] = ActiveMember.Player.Weapon;
                }
            }

            if (ShopNumber >= ItemShopNumberLimit)
            {
                TownStorage.Open(ShopNumber, Storage, Pack, ArrayStock, ArrayEquipped, ArrayJoined, ArrayDefault, ArrayRepaired, Player, ArrayShopMenuMessage,
                    ArrayShopKeeperMessage, LoadShopKeeper(StorageShop.GetKeeperPackPath(ShopNumber)));
                ActiveShop = TownStorage;
            }
            else
            {
                DungeonShop OpenedShop = Dungeon.GetShop(ShopNumber);
                if (Options.IsOn(BrightSkyOptions.Rows.DailyGoods))
                {
                    OpenedShop = DailyGoods.Add(OpenedShop, TownDay, Dungeon, FloorSetup.FloorCount);
                }

                TownShop.Open(ShopNumber, OpenedShop, Pack, ArrayStock, ArrayEquipped, ArrayJoined, ArrayDefault, ArrayRepaired, Player,
                    ArrayShopMenuMessage, ArrayShopKeeperMessage, LoadShopKeeper(ItemShop.GetKeeperPackPath(ShopNumber)));
                ActiveShop = TownShop;
            }

            ShopPadBits = 0;
        }

        private DungeonEventCharacter LoadShopKeeper(string PackPath)
        {
            DungeonEventModel Definition = Dungeon.GetEventModel(PackPath, ItemShop.KeeperConfigName);
            if (Definition == null)
            {
                AddScriptWarning("No shopkeeper " + PackPath + " " + ItemShop.KeeperConfigName);
                return null;
            }

            DungeonEventCharacter NewCharacter = new DungeonEventCharacter(Definition, GetEventModel(Definition.PackPath, Definition.ModelName));
            NewCharacter.IsShadowDrawn = false;
            return NewCharacter;
        }

        /// <summary>
        /// An edit menu tick (EditMenuLoop); once it ends the placement editor takes the part chosen on the board (NowSelectParts), goes to
        /// moving parts, or only looks around. The town stands still behind it.
        /// </summary>
        private void UpdateEditMenu()
        {
            int Bits = ShopPadBits;
            ShopPadBits = 0;
            bool IsDone = EditMenu.Update(Bits, Bits != 0);
            UpdateTownBoards(EditMenu.Board, EditMenu.IsBoardShown, EditMenu.IsOpen);
            if (EditMenu.SaveBoard.IsWriteRequested)
            {
                bool IsSaved = SaveGame(EditMenu.SaveBoard.FileCursor);
                EditMenu.SaveBoard.FinishSave(IsSaved, BrightSkySaveFile.ReadAll());
            }

            if (EditMenu.SoundToPlay >= 0)
            {
                Player.Sounds.Play(EditMenu.SoundToPlay);
                EditMenu.SoundToPlay = -1;
            }

            if (IsDone)
            {
                if (EditMenu.Result == GeoramaEditMenu.MenuResults.Place)
                {
                    GeoramaEdit.SelectedPlot = EditMenu.ResultPlot;
                    GeoramaEdit.Mode = GeoramaEditor.EditModes.Place;
                }
                else if (EditMenu.Result == GeoramaEditMenu.MenuResults.Move)
                {
                    GeoramaEdit.SelectedPlot = GeoramaEditor.NoPlot;
                    GeoramaEdit.Mode = GeoramaEditor.EditModes.Move;
                }
                else
                {
                    // Left without a choice, the menu leaves the cursor empty and looking around (EDIT_MENU_MODE_CLOSED).
                    GeoramaEdit.SelectedPlot = GeoramaEditor.NoPlot;
                    GeoramaEdit.Mode = GeoramaEditor.EditModes.None;
                }

                if (Floor.Georama != null && Floor.Georama.Revision != ShownGeoramaRevision)
                {
                    ShownGeoramaRevision = Floor.Georama.Revision;
                    Floor.SyncGeorama(GraphicsDevice, Content);
                }
            }

            Camera.ShowScene(GeoramaEdit.CameraEye, GeoramaEdit.CameraLookAt);
            StepSounds();
        }

        /// <summary>
        /// A shop tick: its keys, its sound, and back to the town once it has faded out.
        /// </summary>
        private void UpdateShop()
        {
            int Bits = ShopPadBits;
            ShopPadBits = 0;
            ActiveShop.Update(Bits);
            int Sound = ActiveShop.TakeSound();
            if (Sound >= 0)
            {
                Player.Sounds.Play(Sound);
            }
        }

        /// <summary>
        /// ShopPersonDraw: the keeper through the menu camera, under one parallel light of 96 from (0.3, 1, 0.3) and an ambient of 80.
        /// </summary>
        private void DrawShopKeeper()
        {
            DungeonEventCharacter Keeper = ActiveShop.Keeper.Character;
            if (Keeper == null || ActiveShop.Keeper.DrawDelay < 4)
            {
                return;
            }

            DungeonLighting KeeperLighting = new DungeonLighting();
            KeeperLighting.Ambient = new Vector3(80f, 80f, 80f);
            KeeperLighting.SetLight(1, new Vector3(0.3f, 1f, 0.3f), new Vector3(96f, 96f, 96f));
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            Keeper.Draw(GraphicsDevice, LastGameTime, ModelEffect, ShopKeeper.GetView(), ShopKeeper.GetProjection(), KeeperLighting);
        }

        /// <summary>
        /// Whether the villager marks show (draw_npc_cursor): only while Toan walks a georama town or house, no event, talk or door running.
        /// </summary>
        private bool IsVillagerMarkShown()
        {
            return Villagers != null && SceneMap != null && SceneMap.IsWalkable && !GeoramaEdit.IsOpen && !EventScript.IsRunning && !Talk.IsOpen
                && !IsDoorRunning && GetGeorama() != null;
        }

        /// <summary>
        /// Where a villager's marks stand: 2 above its body height.
        /// </summary>
        private static Vector3 GetVillagerMarkPosition(GeoramaVillager ActiveSlot)
        {
            return ActiveSlot.Position + new Vector3(0f, VillagerMarkLift + ActiveSlot.Character.Definition.BodyHeight, 0f);
        }

        /// <summary>
        /// EdDrawSysCursor's marks: the villager Toan can talk to, drawn, gets cursor01; outside the houses, each villager too far to be drawn
        /// (CheckDraw: no fade left) that is not the one he can talk to gets the rising cursor02.
        /// </summary>
        private void DrawVillagerMarks(DungeonLighting Lighting)
        {
            if (!IsVillagerMarkShown() || TalkMarkModel == null || FarMarkModel == null)
            {
                return;
            }

            bool IsInside = IsInInterior();
            // A town map with no georama (Dark Heaven Castle's hall) marks every villager as Norune's would.
            int TownNumber = GeoramaTown.NoruneTown;
            if (GetGeorama() != null)
            {
                TownNumber = GetGeorama().Town.TownNumber;
            }

            for (int S = 0; S < Villagers.ArraySlot.Length; ++S)
            {
                GeoramaVillager ActiveSlot = Villagers.ArraySlot[S];
                if (!ActiveSlot.IsUsed || !ActiveSlot.IsDrawEnabled || ActiveSlot.Character == null)
                {
                    continue;
                }

                Vector3 MarkPosition = GetVillagerMarkPosition(ActiveSlot);
                bool IsDrawn = ActiveSlot.Alpha > 0f;
                bool IsTarget = S == TalkTargetSlot;
                if (!IsInside && !IsDrawn && !IsTarget)
                {
                    if (GeoramaVillagers.HasFarMark(TownNumber, ActiveSlot.Villager))
                    {
                        DrawVillagerMark(FarMarkModel, Lighting, Matrix.CreateScale(FarMarkScale) * Matrix.CreateTranslation(MarkPosition + new Vector3(0f, FarMarkBob, 0f)));
                    }
                }
                else if (IsDrawn && IsTarget)
                {
                    DrawVillagerMark(TalkMarkModel, Lighting, Matrix.CreateTranslation(MarkPosition));
                }
            }
        }

        private void DrawVillagerMark(CharacterModel MarkModel, DungeonLighting Lighting, Matrix MarkWorld)
        {
            MarkModel.Pose(0, 0f, false);
            MarkModel.SetLighting(Lighting, Lighting.Ambient, MarkWorld);
            MarkModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, MarkWorld, 1f);
            MarkModel.SetUnlit();
        }

        /// <summary>
        /// The name of the villager Toan can talk to (MonsterNameMake, MonsterNamePosSet), 70 pixels over its mark, in the monsters' name frame.
        /// </summary>
        private void DrawVillagerName(CustomSpriteBatch g)
        {
            if (!IsVillagerMarkShown() || TalkTargetSlot == GeoramaVillagers.NoSlot || !Options.IsOn(BrightSkyOptions.Rows.Names))
            {
                return;
            }

            GeoramaVillager Target = Villagers.ArraySlot[TalkTargetSlot];
            if (!Target.IsUsed || !Target.IsDrawEnabled || Target.Character == null || Target.Alpha <= 0f)
            {
                return;
            }

            // The villagers' names are the georama towns' (EdGetVillagerName); a map with none shows no name.
            if (GetGeorama() == null)
            {
                return;
            }

            string Name = GetVillagerName(GeoramaVillagers.GetNameMessage(GetGeorama().Town.TownNumber, Target.Villager));
            Vector3 NameScreen = ProjectToScreen(GetVillagerMarkPosition(Target));
            if (Name.Length > 0 && NameScreen.Z < 1f)
            {
                DrawMonsterName(g, Name, (int)NameScreen.X, (int)NameScreen.Y - VillagerNameRise);
            }
        }

        /// <summary>
        /// A villager's name from the georama's system messages, its first line; the last one asked for is kept.
        /// </summary>
        private string GetVillagerName(int MessageNumber)
        {
            if (MessageNumber == VillagerNameMessage)
            {
                return VillagerName;
            }

            VillagerNameMessage = MessageNumber;
            VillagerName = string.Empty;
            if (ArrayNameMessage == null)
            {
                return VillagerName;
            }

            short[] ArrayCode = MonsterScript.ReadMessageCodes(ArrayNameMessage, 0, MessageNumber);
            if (ArrayCode == null)
            {
                return VillagerName;
            }

            DungeonEventMessage NameMessage = new DungeonEventMessage(ArrayCode, string.Empty, GetCharacterNames());
            if (NameMessage.ListPage.Count > 0 && NameMessage.ListPage[0].Count > 0)
            {
                VillagerName = NameMessage.ListPage[0][0].Text;
            }

            return VillagerName;
        }

        /// <summary>
        /// The floor's marker standing on the frame of that name, or null.
        /// </summary>
        private DungeonMapMarker FindMarkerFrame(string FrameName)
        {
            foreach (DungeonMapMarker ActiveMarker in Floor.ListMarker)
            {
                if (ActiveMarker.FrameName == FrameName)
                {
                    return ActiveMarker;
                }
            }

            return null;
        }

        public void SelectCharacter(int CharacterNumber)
        {
            for (int M = 0; M < ArrayMember.Length; ++M)
            {
                if (ArrayMember[M].Character.Number != CharacterNumber || M == CurrentMember)
                {
                    continue;
                }

                ArrayMember[M].Player.TakeOver(Player);
                SetCurrentMember(M);
                Player.StartScene(Player.Position, Player.Facing);
                return;
            }
        }

        public string GetItemName(DungeonBoxItem Item)
        {
            switch (Item.Kind)
            {
                case DungeonBoxItem.BoxItemKinds.Weapon:
                    return new Weapon(Item.Path).Name;

                case DungeonBoxItem.BoxItemKinds.Attachment:
                    return new Attachment(Item.Path).Name;

                default:
                    return GetBoxItemDefinition(Item).Name;
            }
        }

        /// <summary>
        /// A model asked for while the dungeon plays (a box's or a script's): a missing one is a warning, not a load error.
        /// </summary>
        private CharacterModel GetOptionalModel(string ModelPath)
        {
            CharacterModel LoadedModel;
            if (DicModelByPath.TryGetValue(ModelPath, out LoadedModel))
            {
                return LoadedModel;
            }

            if (!File.Exists(ModelPath))
            {
                AddScriptWarning("Missing " + ModelPath);
                return null;
            }

            LoadedModel = new CharacterModel(GraphicsDevice, Content, ModelPath);
            DicModelByPath.Add(ModelPath, LoadedModel);
            return LoadedModel;
        }

        /// <summary>
        /// One tick of a box scene: the world and Toan are held, the scene steps and carries the camera. Its first OK after the models stopped
        /// takes the item: Toan steps 10 in front of the box and faces it. A refused box closes again on OK.
        /// </summary>
        private void UpdateBoxScene(bool IsOkPressed)
        {
            if (BoxScene.Update(Player.Sounds))
            {
                ShowHeldMessage(GetAcquiredMessage(BoxScene.Box.Content));
            }

            if (BoxScene.HidesBoxes)
            {
                Player.PoseScene(BoxScene.GetPlayerMotion(), BoxScene.GetPlayerMotionSeconds());
                Vector3 SceneEye;
                Vector3 SceneLookAt;
                if (BoxScene.GetCameraPass(out SceneEye, out SceneLookAt))
                {
                    Camera.ShowScene(SceneEye, SceneLookAt);
                }
            }

            if (IsOkPressed && BoxScene.State == DungeonBoxScene.SceneStates.Opened)
            {
                DungeonTreasureBox OpenedBox = BoxScene.Box;
                GiveBoxItem(OpenedBox.Content);
                Player.EndScene(OpenedBox.Position + new Vector3(0f, 0f, DungeonBoxScene.StepAfterOpening), MathHelper.Pi);
                BoxScene.Finish();
                MessageTicksLeft = 0;
            }
            else if (IsOkPressed && BoxScene.State == DungeonBoxScene.SceneStates.Refused)
            {
                BoxScene.Box.LidAngle = 0f;
                Player.EndScene(Player.Position, Player.Facing);
                BoxScene.Finish();
                MessageTicksLeft = 0;
            }

            Hud.Update(Player);
            DungeonAmbience.Update(Player.Sounds, Floor.ListFire, Floor.ListWaterPosition, Camera.Position, Player.Position, false);
            UpdateMusic();
            StepSounds();
        }

        /// <summary>
        /// OK on an Atla's event (DNG_EVENT_ATRA). Toan takes it (SndSePlay(1), GAME_TASK_ATRA_GET_INIT): the ball goes, the town has the Atla
        /// and the floor's slot is collected (getAtraToSaveData), and the scene starts with Toan at the ball. Another character is told it
        /// cannot touch it (NotGetAtraMes, 0x5A ticks).
        /// </summary>
        private void TakeAtla(DungeonAtlaBall TakenBall)
        {
            EventSeat = ActiveSeat;
            int CurrentCharacter = GetCurrentCharacter();
            if (CurrentCharacter != DungeonAtlaScene.ToanNumber)
            {
                ShowMessage(GetCharacterName(CurrentCharacter) + AtlaRefusalMessage, DungeonAtlaScene.RefusalTicks);
                return;
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
            string AtlaName = string.Empty;
            DungeonAtla TakenAtla = Dungeon.GetAtla(TakenBall.AtlaNumber);
            if (TakenAtla != null)
            {
                AtlaName = TakenAtla.Name;
            }

            AtlaBalls.Remove(TakenBall);
            ListDungeonRecord[DungeonIndex].CollectAtla(FloorNumber - 1, TakenBall.AtlaNumber);
            GeoramaTownSave TownSave = GetDungeonTownSave();
            if (TakenAtla != null && TownSave != null)
            {
                TownSave.GiveAtla(TakenAtla.Id);
            }

            AtlaScene.Start(TakenBall, AtlaName);
            Player.StartScene(TakenBall.Position, 0f);
            Player.PoseScene(AtlaScene.GetPlayerMotion(), AtlaScene.GetPlayerMotionSeconds());
        }

        /// <summary>
        /// One tick of the Atla scene: the world is held, Toan plays his Atla motion and the effect carries the camera. Its message ("" acquired,
        /// system message 40) stays until the board is up and OK or cancel fades the screen out; then Toan stands free at the ball's place,
        /// turned around, as the screen fades in.
        /// </summary>
        private void UpdateAtlaScene(bool IsKeyPressed)
        {
            if (AtlaScene.Update(Player.Sounds, IsKeyPressed))
            {
                ShowHeldMessage("\"" + AtlaScene.AtlaName + "\" acquired.");
            }

            Player.PoseScene(AtlaScene.GetPlayerMotion(), AtlaScene.GetPlayerMotionSeconds());
            Vector3 SceneEye;
            Vector3 SceneLookAt;
            if (AtlaScene.GetCameraPass(out SceneEye, out SceneLookAt))
            {
                Camera.ShowScene(SceneEye, SceneLookAt);
            }

            if (AtlaScene.IsFadedOut)
            {
                Vector3 EndPosition = AtlaScene.Ball.Position;
                AtlaScene.Finish();
                MessageTicksLeft = 0;
                Player.EndScene(EndPosition, -MathHelper.Pi);
            }

            Hud.Update(Player);
            DungeonAmbience.Update(Player.Sounds, Floor.ListFire, Floor.ListWaterPosition, Camera.Position, Player.Position, false);
            UpdateMusic();
            StepSounds();
        }

        /// <summary>
        /// BtGetGateKey_Init: the key goes into the bag, then the player lifts it over their head.
        /// </summary>
        private void StartKeyScene(DungeonBoxItem Key)
        {
            EventSeat = ActiveSeat;
            GiveBoxItem(Key);
            LockOn.LockOff();
            KeyScene.Start(GetItemModel(Key), GetAcquiredMessage(Key), Player.GetSceneMotionSeconds(DungeonKeyScene.LiftMotion, DungeonKeyScene.LiftEndKeys));
            Player.StartScene(Player.Position, Player.Facing);
            Player.PoseScene(KeyScene.GetPlayerMotion(), KeyScene.GetPlayerMotionSeconds());
            Player.Sounds.Play(DungeonSoundNumbers.GateKeyGet);
            MessageTicksLeft = 0;
        }

        /// <summary>
        /// One tick of the key's scene: the world is held, and OK or cancel ends it once the message shows.
        /// </summary>
        private void UpdateKeyScene(bool IsKeyPressed)
        {
            if (KeyScene.Update())
            {
                ShowHeldMessage(KeyScene.Message);
            }
            else if (IsKeyPressed && KeyScene.State == DungeonKeyScene.SceneStates.Holding)
            {
                KeyScene.Finish();
                MessageTicksLeft = 0;
                Player.EndScene(Player.Position, Player.Facing);
            }

            if (KeyScene.IsPlaying)
            {
                Player.PoseScene(KeyScene.GetPlayerMotion(), KeyScene.GetPlayerMotionSeconds());
                Camera.ShowScene(KeyScene.GetEye(Player.Position, Player.Forward), KeyScene.GetLookAt(Player.Position));
            }

            Hud.Update(Player);
            DungeonAmbience.Update(Player.Sounds, Floor.ListFire, Floor.ListWaterPosition, Camera.Position, Player.Position, false);
            UpdateMusic();
            StepSounds();
        }

        /// <summary>
        /// CheckItemGet and CheckWeaponRot: the message of a box Toan cannot take from, or an empty string. The Map and the Magical Crystal
        /// are always taken.
        /// </summary>
        private string GetBoxRefusal(DungeonBoxItem Content)
        {
            switch (Content.Kind)
            {
                case DungeonBoxItem.BoxItemKinds.Item:
                    if (!Pack.CanTakeItem())
                    {
                        return "Bag is full. Can't carry any more.";
                    }
                    break;

                case DungeonBoxItem.BoxItemKinds.Attachment:
                    if (!Pack.CanTakeAttachment())
                    {
                        return "Attachment bag is full. Can't carry any more.";
                    }
                    break;

                case DungeonBoxItem.BoxItemKinds.Weapon:
                    int Owner = new Weapon(Content.Path).Owner;
                    if (GetWeaponStock(Owner).IsFull)
                    {
                        return "It's " + GetCharacterName(Owner) + "'s weapon. Can't carry any more.";
                    }
                    break;
            }

            return string.Empty;
        }

        /// <summary>
        /// ItemGetMes: the item's name in quotes, then "acquired.".
        /// </summary>
        private string GetAcquiredMessage(DungeonBoxItem Content)
        {
            return "\"" + GetItemName(Content) + "\" acquired.";
        }

        /// <summary>
        /// GetItem: an item goes into the bag, an attachment into the attachment bag, a weapon into its owner's stock. The Map and the Magical
        /// Crystal only let the floor's map or crystal work.
        /// </summary>
        private void GiveBoxItem(DungeonBoxItem Content)
        {
            switch (Content.Kind)
            {
                case DungeonBoxItem.BoxItemKinds.Map:
                    HasMap = true;
                    break;

                case DungeonBoxItem.BoxItemKinds.MagicalCrystal:
                    HasMagicalCrystal = true;
                    break;

                case DungeonBoxItem.BoxItemKinds.Item:
                    Pack.AddItem(OwnedItem.CreateFresh(GetBoxItemDefinition(Content), GameRandom));
                    break;

                case DungeonBoxItem.BoxItemKinds.Attachment:
                    AddFoundAttachment(new Attachment(Content.Path));
                    break;

                case DungeonBoxItem.BoxItemKinds.Weapon:
                    Weapon BoxWeapon = new Weapon(Content.Path);
                    GetOptionalModel(BrightSkyContent.GetHeldWeaponModelPath(BoxWeapon.ModelPath));
                    GetWeaponStock(BoxWeapon.Owner).Add(OwnedWeapon.CreateFresh(BoxWeapon, IsStartingWeapon(BoxWeapon), GameRandom));
                    break;
            }
        }

        /// <summary>
        /// IsDefaultWeapon: the starting weapon of a party member, broken or not.
        /// </summary>
        private bool IsStartingWeapon(Weapon CheckedWeapon)
        {
            foreach (DungeonPartyMember ActiveMember in ArrayMember)
            {
                if (ActiveMember.StartingWeapon.RelativePath == CheckedWeapon.RelativePath || ActiveMember.BrokenWeapon.RelativePath == CheckedWeapon.RelativePath)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The item the screen already knows by the name of the box's item, so that copies of it stack and sort with the others.
        /// </summary>
        private Item GetBoxItemDefinition(DungeonBoxItem Content)
        {
            Item LoadedItem = new Item(Content.Path);
            Item KnownItem;
            if (DicItemByName.TryGetValue(LoadedItem.Name, out KnownItem))
            {
                return KnownItem;
            }

            return LoadedItem;
        }

        /// <summary>
        /// How a weapon rises from its box, by its owner's file: turned about X, then Y, then Z as the game's frames turn, shifted along its own X
        /// and sized. A weapon of no party member rises as it is.
        /// </summary>
        private static void GetWeaponPose(PlayerCharacter Owner, out Matrix Rotation, out Vector3 Shift, out float Scale)
        {
            Rotation = Matrix.Identity;
            Shift = Vector3.Zero;
            Scale = 1f;
            if (Owner == null)
            {
                return;
            }

            Rotation = Matrix.CreateRotationX(MathHelper.ToRadians(Owner.BoxWeaponTurnX)) * Matrix.CreateRotationY(MathHelper.ToRadians(Owner.BoxWeaponTurnY))
                * Matrix.CreateRotationZ(MathHelper.ToRadians(Owner.BoxWeaponTurnZ));
            Shift = new Vector3(Owner.BoxWeaponShift, 0f, 0f);
            Scale = Owner.BoxWeaponScale;
        }

        /// <summary>
        /// A message that stays until the scene showing it ends.
        /// </summary>
        private void ShowHeldMessage(string NewMessage)
        {
            Message = NewMessage;
            MessageTicksLeft = int.MaxValue;
            IsMessageKeyed = false;
        }

        /// <summary>
        /// The cursor above every monster held asleep past the four nearest (DrawMonstorCursor, which the game skips while an event plays) and,
        /// when Toan is not locked on, above the monster he would lock on to (setTargetCursor's cursorFrame).
        /// </summary>
        private void DrawMonsterCursors(DungeonLighting Lighting)
        {
            if (CursorModel == null)
            {
                return;
            }

            GraphicsDevice.SamplerStates[0] = SamplerState.PointWrap;
            CursorModel.Pose(0, 0f, false);
            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (ActiveMonster.IsViewHeld && !ActiveMonster.IsDistant)
                {
                    DrawCursor(Lighting, ActiveMonster);
                }
            }

            if (LockOn.Target != null && !LockOn.IsLocked && Player.State != DungeonPlayer.PlayerStates.Dead)
            {
                DrawCursor(Lighting, LockOn.Target);
            }

            CursorModel.SetUnlit();
            GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
        }

        private void DrawCursor(DungeonLighting Lighting, DungeonMonster CursorMonster)
        {
            Matrix CursorWorld = Matrix.CreateTranslation(CursorMonster.Position + new Vector3(0f, CursorMonster.Definition.BodyHeight, 0f));
            CursorModel.SetLighting(Lighting, Lighting.Ambient, CursorWorld);
            CursorModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, CursorWorld, 1f);
        }

        /// <summary>
        /// The "!" over Toan while he can open the box he stands at.
        /// </summary>
        private void DrawEventMarker(DungeonLighting Lighting)
        {
            if ((EventBox == null && EventAtla == null && EventMarker == null && !IsTownMarkShown) || EventMarkerModel == null || BoxScene.IsPlaying || AtlaScene.IsPlaying
                || EventScript.IsRunning)
            {
                return;
            }

            float Lift = EventMarkerLift + EventMarkerBob * (float)Math.Sin(EventMarkerPhase - MathHelper.Pi) + Character.Height - EventMarkerHeightBase;
            Matrix MarkerWorld = Matrix.CreateScale(EventMarkerScale) * Matrix.CreateTranslation(Player.Position + new Vector3(0f, Lift, 0f));
            EventMarkerModel.Pose(0, 0f, false);
            EventMarkerModel.SetLighting(Lighting, Lighting.Ambient, MarkerWorld);
            EventMarkerModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, MarkerWorld, 1f);
            EventMarkerModel.SetUnlit();
        }

        /// <summary>
        /// How many copies of each weapon the party holds, for the large boxes' draw (GetNumHowManyItemsHave).
        /// </summary>
        private Dictionary<string, int> GetWeaponCounts()
        {
            Dictionary<string, int> DicWeaponCountByPath = new Dictionary<string, int>();
            foreach (WeaponStock ActiveStock in DicWeaponStockByOwner.Values)
            {
                ActiveStock.CountWeapons(DicWeaponCountByPath);
            }

            return DicWeaponCountByPath;
        }

        /// <summary>
        /// CheckViewLevel: which monsters are awake, the game's 4 nearest rule left off on the last floor.
        /// </summary>
        private void UpdateViewLevel()
        {
            ViewLevel.HasSecondPlayer = ListSeat.Count == SeatCount;
            if (ViewLevel.HasSecondPlayer)
            {
                ViewLevel.SecondPlayerPosition = GetOtherSeat(ActiveSeat).Player.Position;
            }

            ViewLevel.AreDistantMonstersShown = Options.IsOn(BrightSkyOptions.Rows.DistantMonsters);
            ViewLevel.Update(Player.Position, ListMonster, FloorNumber == FloorSetup.BossFloorNumber);
        }

        /// <summary>
        /// CMonstorUnit::SetKey: monsters that drop items hold the dungeon's keys, one each, in the order the dungeon lists them (three in the
        /// forest, one elsewhere), but the keys that fell already; with no monster to hold one, it lies where the player stands (the game always
        /// has some). The keyless floor's door takes no gate key.
        /// </summary>
        private void ChooseKeyHolders()
        {
            if (FloorNumber == FloorSetup.KeylessFloor)
            {
                return;
            }

            List<DungeonMonster> ListKeyHolderChoice = new List<DungeonMonster>();
            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (ActiveMonster.Definition.DropsItems && ActiveMonster.Definition.Kind != Monster.MonsterKinds.NoLockOn)
                {
                    ListKeyHolderChoice.Add(ActiveMonster);
                }
            }

            for (int K = 0; K < FloorSetup.ListGateKeyName.Count; ++K)
            {
                if (ListDroppedGateKeyName.Contains(FloorSetup.ListGateKeyName[K]))
                {
                    continue;
                }

                if (ListKeyHolderChoice.Count == 0)
                {
                    ListDroppedGateKeyName.Add(FloorSetup.ListGateKeyName[K]);
                    ListDrop.Add(new DungeonDrop(DungeonDrop.DropKinds.Key, Player.Position, 0, FloorSetup.ListGateKeyName[K], null));
                    continue;
                }

                DungeonMonster KeyHolder = ListKeyHolderChoice[GameRandom.Next(ListKeyHolderChoice.Count)];
                KeyHolder.HeldKeyName = FloorSetup.ListGateKeyName[K];
                ListKeyHolderChoice.Remove(KeyHolder);
            }
        }

        /// <summary>
        /// GetGameFlagForManualMenu: whether the pack holds the Manual, which adds its page to the menus.
        /// </summary>
        private bool IsManualOwned()
        {
            Item ManualItem;
            return DicItemByName.TryGetValue(ManualPage.ItemName, out ManualItem) && Pack.CountItem(ManualItem) > 0;
        }

        /// <summary>
        /// The first item the game has with this special effect, or null.
        /// </summary>
        private Item FindItem(Item.SpecialEffects SpecialEffect)
        {
            foreach (Item LoadedItem in DicItemByName.Values)
            {
                if (LoadedItem.SpecialEffect == SpecialEffect)
                {
                    return LoadedItem;
                }
            }

            return null;
        }

        /// <summary>
        /// BtEscape_Init: the menu closed on Yes; the monsters, their shots and the effects hide (CMonUnitHyde, CEffectHyde), the messages
        /// stop and Toan stands in his standing motion (step_disable) while the escape plays.
        /// </summary>
        private void StartEscape()
        {
            EventSeat = ActiveSeat;
            IsEscaping = true;
            EscapeFrame = EscapeMotion.Start;
            EscapeFade = 0f;
            MessageTicksLeft = 0;
            Player.EndScene(Player.Position, Player.Facing);
            Player.Sounds.PlaySpecial(EscapeSoundSpecial);
            PlaySounds();
        }

        /// <summary>
        /// BtEscape_Loop's ticks: the effect advances, the fade darkens by 128/120 a tick and the camera keeps following (autoCamTrial).
        /// </summary>
        private void UpdateEscape()
        {
            EscapeFrame = Math.Min(EscapeFrame + EscapeMotion.Speed, EscapeMotion.End);
            EscapeFade = Math.Min(BrightSkyInterface.FullIntensity, EscapeFade + BrightSkyInterface.FullIntensity / EscapeFadeTicks);
            Camera.Update(Player.Position, Player.Facing, 0f, false, Vector3.Zero, Floor.CameraCollision);
            StepSounds();
        }

        private void ShowMessage(string NewMessage)
        {
            ShowMessage(NewMessage, MessageTicks);
        }

        private void ShowMessage(string NewMessage, int Ticks)
        {
            Message = NewMessage;
            MessageTicksLeft = Ticks;
            IsMessageKeyed = false;
        }

        public override void Update(GameTime gameTime)
        {
            LastGameTime = gameTime;
            FirstSeat.Pad.Update();
            if (IsSecondPlayerIn)
            {
                SecondSeat.Pad.Update();
            }

            CheckSecondPad(gameTime);
            UpdateGame(gameTime);
            CheckSecondSeat();
        }

        private void UpdateGame(GameTime gameTime)
        {
            if (ListLoadError.Count == 0 && Story != null)
            {
                UpdateStory(gameTime);
                return;
            }

            if (ListLoadError.Count == 0 && Title != null)
            {
                UpdateTitle(gameTime);
                return;
            }

            if (ListLoadError.Count == 0 && EntranceMenu != null && EntranceMenu.IsOpen)
            {
                if (LoadBoard.IsOpen)
                {
                    UpdateLoadBoard();
                }
                else
                {
                    Aging.Step();
                    UpdateEntranceMenu();
                }

                return;
            }

            if (ListLoadError.Count > 0 || Player == null)
            {
                if (Pad.InputCancelPressed())
                {
                    RemoveScreen(this);
                }

                return;
            }

            PlaySeconds += gameTime.ElapsedGameTime.TotalSeconds;
            WriteChosenOptions(FirstSeat);
            if (SecondSeat != null)
            {
                WriteChosenOptions(SecondSeat);
            }

            if (UpdateSeatMenus())
            {
                return;
            }

            if (IsEscaping)
            {
                ClearAttacks();
                RunTicks(gameTime);
                if (EscapeFade >= BrightSkyInterface.FullIntensity)
                {
                    LeaveDungeon();
                }

                return;
            }

            if (IsExitFading)
            {
                EscapeFade = Math.Min(BrightSkyInterface.FullIntensity, EscapeFade + ExitFadeStep);
                if (EscapeFade >= BrightSkyInterface.FullIntensity)
                {
                    LeaveDungeon();
                }

                return;
            }

            // Cancel erases a letter on the name board, however long it is held.
            if (AllyNaming.IsOpen)
            {
                AllyNaming.AddPads(GetStoryPadBits(false), GetStoryPadBits(true));
                ClearAttacks();
                RunTicks(gameTime);
                return;
            }

            for (int S = 0; S < ListSeat.Count; ++S)
            {
                SelectSeat(ListSeat[S]);
                if (IsMenuOpen())
                {
                    continue;
                }

                ReadKeys();
            }

            SelectSeat(ListSeat[0]);
            if (SceneMap == null && IsAnyMenuOpen())
            {
                return;
            }

            RunTicks(gameTime);
        }

        private void WriteChosenOptions(DungeonSeat Seat)
        {
            if (Seat.OptionPage != null && Seat.OptionPage.IsWritten)
            {
                Seat.OptionPage.IsWritten = false;
                WriteOptions();
            }
        }

        /// <summary>
        /// The menu and the ring of the active player.
        /// </summary>
        private bool IsMenuOpen()
        {
            return (MenuBar != null && MenuBar.IsOpen) || (ChangeRing != null && ChangeRing.IsOpen);
        }

        private bool IsAnyMenuOpen()
        {
            DungeonSeat ReadingSeat = ActiveSeat;
            bool IsAnyOpen = false;
            foreach (DungeonSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                IsAnyOpen |= IsMenuOpen();
            }

            SelectSeat(ReadingSeat);
            return IsAnyOpen;
        }

        /// <summary>
        /// The menus, each in its player's half. In a dungeon one menu holds the floor for both, and the other player may open its own; in a town the
        /// other player goes on. True when nothing else moves.
        /// </summary>
        private bool UpdateSeatMenus()
        {
            if (!IsAnyMenuOpen())
            {
                return false;
            }

            Aging.Step();
            int OpenCount = 0;
            bool IsTown = SceneMap != null;
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                SelectSeat(ListSeat[S]);
                if (MenuBar.IsOpen)
                {
                    ++OpenCount;
                    UpdateMenuBar();
                }
                else if (ChangeRing.IsOpen)
                {
                    ++OpenCount;
                    UpdateChangeRing();
                }
                else if (!IsTown)
                {
                    CheckMenuKeys();
                }
            }

            SelectSeat(ListSeat[0]);
            PlaySounds();
            if (IsTown && OpenCount < ListSeat.Count)
            {
                return false;
            }

            TickTimeLeft = 0;
            return true;
        }

        private void UpdateMenuBar()
        {
            MenuBar.Update();
            UpdateTownBoards(MenuBar.AtlaPage, MenuBar.IsDungeonBoardShown, MenuBar.IsOpen);
            LoadMenuModels();
            if (MenuBar.SaveBoard.IsWriteRequested)
            {
                bool IsSaved = SaveGame(MenuBar.SaveBoard.FileCursor);
                MenuBar.SaveBoard.FinishSave(IsSaved, BrightSkySaveFile.ReadAll());
            }

            if (MenuBar.IsLeavingInterior)
            {
                MenuBar.IsLeavingInterior = false;
                StartDoorOut(null, DungeonEventScript.NoMapEvent);
            }

            if (MenuBar.IsJumping)
            {
                MenuBar.IsJumping = false;
                JumpFromWorldMap(MenuBar.JumpMap);
            }

            if (MenuBar.IsChangingCharacter)
            {
                MenuBar.IsChangingCharacter = false;
                ChangeCharacter(MenuBar.ChangedMember, false);
                if (SceneMap != null)
                {
                    TownMember = MenuBar.ChangedMember;
                }
            }

            if (MenuBar.IsLeaving)
            {
                PlaySounds();
                StartEscape();
            }
        }

        private void ClearAttacks()
        {
            foreach (DungeonSeat Seat in ListSeat)
            {
                Seat.IsAttackPressed = false;
            }
        }

        /// <summary>
        /// The keys of the active player for the next ticks.
        /// </summary>
        private void ReadKeys()
        {
            ActiveSeat.IsAttackPressed = false;
            if (BoxScene.IsPlaying || AtlaScene.IsPlaying || KeyScene.IsPlaying)
            {
                ActiveSeat.IsAttackPressed = Pad.InputConfirmPressed() || Pad.InputCancelPressed();
                return;
            }

            if (EventScript.IsRunning)
            {
                if (EventScript.AskedFishingBoard != DungeonEventScript.FishingBoards.None || EventScript.IsAskingWorldMap)
                {
                    ShopPadBits |= GetShopPadBits();
                }

                EventPadDownBits |= GetEventPadDownBits();
                if (EditedScene.IsPlaying)
                {
                    EditedScene.ReadButtons();
                }

                return;
            }

            // A town has no fight: walking and building take their own buttons.
            if (IsTownWalking())
            {
                if ((ActiveShop != null && ActiveShop.IsOpen) || (EditMenu != null && EditMenu.IsOpen))
                {
                    ShopPadBits |= GetShopPadBits();
                }

                TownPadBits |= GetTownPadBits();
                return;
            }

            ReadFloorKeys();
        }

        private void ReadFloorKeys()
        {
            bool IsFirstPersonClosing = false;
            if (Player.IsFirstPerson)
            {
                if (Pad.KeyPressed(FirstPersonKey) || Pad.InputLButtonPressed() || Pad.InputCancelPressed())
                {
                    Player.LeaveFirstPerson();
                    IsFirstPersonClosing = true;
                }
            }
            else if (Pad.KeyPressed(FirstPersonKey) && Player.CanEnterFirstPerson)
            {
                EnterFirstPerson();
            }

            bool IsThirdPerson = !Player.IsFirstPerson && !IsFirstPersonClosing;
            if (IsThirdPerson && Player.State != DungeonPlayer.PlayerStates.Dead && Pad.InputCancelPressed())
            {
                if (LockOn.Toggle())
                {
                    Camera.FaceBehind(Player.Facing);
                }
                else if (LockOn.IsLocked)
                {
                    Player.Sounds.Play(DungeonSoundNumbers.LockOn);
                }
                else
                {
                    Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                }
            }

            if (LockOn.IsLocked && Pad.InputLButtonPressed() && !Player.HasAilment(DungeonPlayer.Ailments.Freeze))
            {
                LockOn.Shift(Player, ViewLevel.ListAwakeMonster);
                Player.Sounds.Play(DungeonSoundNumbers.LockOn);
            }

            if (CheckMenuKeys())
            {
                return;
            }

            CheckElementKeys();
            if (Pad.InputSkipPressed())
            {
                SelectedQuickSlot = (SelectedQuickSlot + 1) % ItemPack.QuickSlotCount;
                Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            }

            if (Player.State == DungeonPlayer.PlayerStates.Dead)
            {
                UpdateFallenLeader();
                if (ChangeRing.IsOpen)
                {
                    return;
                }
            }

            if (Pad.InputCommand1Pressed())
            {
                if (Player.Weapon.CanLevelUp)
                {
                    Player.Weapon.LevelUp(GameRandom);
                    Player.Sounds.PlaySpecial(DungeonSoundNumbers.WeaponLevelUpSpecial);
                    ShowMessage(Player.Weapon.Name + " is now level " + Player.Weapon.Level + ".");
                }
                else
                {
                    UseQuickSlot();
                }
            }

            ActiveSeat.IsAttackPressed = Pad.InputConfirmPressed();
        }

        /// <summary>
        /// Up and down of the cross change the element of the weapon in hand, as the fan patch Dark Cloud Enhanced does, while the player stands, walks
        /// or guards.
        /// </summary>
        private void CheckElementKeys()
        {
            int Step = Pad.GetElementStep();
            if (Step == 0 || !Options.IsOn(BrightSkyOptions.Rows.ElementChange)
                || (Player.State != DungeonPlayer.PlayerStates.Free && Player.State != DungeonPlayer.PlayerStates.Guarding))
            {
                return;
            }

            int OldElement = Player.Weapon.Element;
            Player.Weapon.ChangeElement(Step, Player.Character.NeedsWeaponElement(Player.Weapon.Definition));
            if (Player.Weapon.Element == OldElement)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
                return;
            }

            Player.Sounds.Play(DungeonSoundNumbers.MenuCursor);
            string ElementName = "None";
            if (Player.Weapon.Element != OwnedWeapon.NoElement)
            {
                ElementName = ArrayElementName[Player.Weapon.Element];
            }

            ShowMessage("Element: " + ElementName + ".");
        }

        /// <summary>
        /// Whether the cross's up and down are taken by the elements, so that they do not walk.
        /// </summary>
        private bool IsCrossForElements()
        {
            return Pad.IsCrossHeld && Options.IsOn(BrightSkyOptions.Rows.ElementChange) && !IsTownWalking();
        }

        /// <summary>
        /// The button that opens the menu, and the one that opens the ring: true once one is open.
        /// </summary>
        private bool CheckMenuKeys()
        {
            if (Player.State != DungeonPlayer.PlayerStates.Dead && Player.State != DungeonPlayer.PlayerStates.Aiming && Player.State != DungeonPlayer.PlayerStates.Throwing
                && Player.State != DungeonPlayer.PlayerStates.Drinking && Player.State != DungeonPlayer.PlayerStates.Guarding && Pad.InputCommand2Pressed())
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuConfirm);
                DungeonAmbience.Update(Player.Sounds, Floor.ListFire, Floor.ListWaterPosition, Camera.Position, Player.Position, true);
                PlaySounds();
                MenuBar.IsSerpentSwordFree = IsGameFlagSet(WeaponRules.SerpentSwordFlag);
                MenuBar.IsManualOwned = IsManualOwned();
                PrepareQuests();
                MenuBar.Open(Player, ListMonster.Count, GetParty(), CurrentMember, LimitZone);
                MenuBar.SetDungeonBoard(CreateDungeonBoard(), GraphicsDevice);
                return true;
            }

            if (Pad.KeyPressed(QuickChangeKey) && !Player.IsFirstPerson && GetParty().Length >= 2 && Player.State == DungeonPlayer.PlayerStates.Free)
            {
                OpenChangeRing(QuickChangeRing.RingModes.Change);
                PlaySounds();
                return true;
            }

            return false;
        }

        private void RunTicks(GameTime gameTime)
        {
            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            int TickCount = 0;

            while (TickTimeLeft >= TickSeconds && TickCount < MaximumTicksPerUpdate)
            {
                TickTimeLeft -= TickSeconds;
                UpdateTick();
                ClearAttacks();
                ++TickCount;
            }

            if (TickTimeLeft > TickSeconds)
            {
                TickTimeLeft = 0;
            }
        }

        /// <summary>
        /// A tick of the game, then of the players' cloths and faces.
        /// </summary>
        private void UpdateTick()
        {
            StepTownWind();
            StepGame();
            if (ListSeat.Count == SeatCount && !IsFloorShared())
            {
                LeadWithSeat(EventSeat);
            }

            for (int S = 0; S < ListSeat.Count; ++S)
            {
                SelectSeat(ListSeat[S]);
                StepPlayerCloths();
                StepPlayerTextures();
            }

            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// The active player is the first of those in its place: what the place does is stepped with it.
        /// </summary>
        private bool IsPlaceLead()
        {
            return ActiveSeat == ListSeat[0] || ActiveSeat.Place != ListSeat[0].Place;
        }

        private void StepMessage()
        {
            bool IsMessageWaiting = IsMessageKeyed && MessageTicksLeft == KeyedMessageWaitTicks
                && (EventPadDownBits & DungeonEventScript.PadConfirm) == 0;
            if (MessageTicksLeft > 0 && !IsMessageWaiting)
            {
                --MessageTicksLeft;
            }
        }

        /// <summary>
        /// What moves in the active player's place whatever the game does there.
        /// </summary>
        private void StepPlace()
        {
            Floor.StepFrameAnimations();
            StepMapNpcs();
            if (SceneMap != null)
            {
                StepTownMap();
            }
        }

        private void StepGame()
        {
            if (AllyNaming.IsOpen)
            {
                UpdateAllyNaming();
                return;
            }

            SpinTime += TickSeconds;
            if (AutoSaveTicksLeft > 0)
            {
                --AutoSaveTicksLeft;
            }

            EventMarkerPhase += EventMarkerPhaseStep;
            foreach (DungeonSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                if (IsPlaceLead() && EventScript != null && !EditedScene.IsPlaying)
                {
                    EventScript.UpdateFade();
                }

                StepMessage();
            }

            FloorTitle.Update();
            // BtTexAnime.TexAnime(3) runs in every dungeon draw, events and scenes included: the map's water keeps flowing.
            MapTextures.Step(GraphicsDevice);
            DayBanner.Step();
            foreach (DungeonSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                if (IsPlaceLead())
                {
                    StepPlace();
                }
            }

            SelectSeat(ListSeat[0]);
            if (IsEscaping)
            {
                UpdateEscape();
                return;
            }

            if (BoxScene.IsPlaying)
            {
                UpdateBoxScene(ActiveSeat.IsAttackPressed);
                return;
            }

            if (AtlaScene.IsPlaying)
            {
                UpdateAtlaScene(ActiveSeat.IsAttackPressed);
                return;
            }

            if (KeyScene.IsPlaying)
            {
                UpdateKeyScene(ActiveSeat.IsAttackPressed);
                return;
            }

            AtlaScene.UpdateFade();

            if (SceneMap != null)
            {
                StepTown();
                return;
            }

            if (EventScript.IsRunning)
            {
                UpdateBoxEvent();
                return;
            }

            StepDungeon();
        }

        /// <summary>
        /// A tick in the towns: each player where it is.
        /// </summary>
        private void StepTown()
        {
            AreSoundsHeld = ListSeat.Count == SeatCount;
            IsTownStepped = false;
            IsTownWalked = false;
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                SelectSeat(ListSeat[S]);
                ActiveSeat.Place.IsFloorStepped = false;
                ActiveSeat.Place.IsClockStepped = false;
            }

            for (int S = 0; S < ListSeat.Count; ++S)
            {
                SelectSeat(ListSeat[S]);
                StepDoorShade();
                if (IsMenuOpen())
                {
                    continue;
                }

                StepTownSeat();
                if (AreSoundsHeld && !IsFloorShared())
                {
                    // A scene or a journey started: the other player waits for its end.
                    break;
                }
            }

            if (IsTownWalked)
            {
                RunDust.Update();
            }

            if (AreSoundsHeld)
            {
                StepSharedVillagers();
                AreSoundsHeld = false;
                SelectSeat(ListSeat[0]);
                UpdateMusic();
                StepSounds();
            }

            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// The active player shares its place with the other one.
        /// </summary>
        private bool IsPlaceShared()
        {
            return ListSeat.Count == SeatCount && FirstSeat.Place == SecondSeat.Place;
        }

        /// <summary>
        /// The music and the sounds of the towns follow the first player.
        /// </summary>
        private bool IsMusicSeat()
        {
            return ActiveSeat == ListSeat[0] || ActiveSeat.Place == ListSeat[0].Place;
        }

        private void StepTownFloor()
        {
            if (!ActiveSeat.Place.IsFloorStepped)
            {
                ActiveSeat.Place.IsFloorStepped = true;
                Floor.Update();
            }
        }

        /// <summary>
        /// The other player of the town holds its clock, in a talk, a shop or a door, as one player does.
        /// </summary>
        private bool IsClockHeld()
        {
            if (ActiveSeat.Place.IsClockStepped)
            {
                return true;
            }

            if (!IsPlaceShared())
            {
                return false;
            }

            DungeonSeat OtherSeat = GetOtherSeat(ActiveSeat);
            return OtherSeat.Talk.IsOpen || OtherSeat.IsDoorRunning || (OtherSeat.ActiveShop != null && OtherSeat.ActiveShop.IsOpen) || OtherSeat.MenuBar.IsOpen;
        }

        private void StepDoorShade()
        {
            ActiveSeat.DoorShade = MathHelper.Clamp(ActiveSeat.DoorShade + ActiveSeat.DoorShadeStep, 0f, BrightSkyInterface.FullIntensity);
            if (ActiveSeat.DoorShade == 0f || ActiveSeat.DoorShade == BrightSkyInterface.FullIntensity)
            {
                ActiveSeat.DoorShadeStep = 0f;
            }
        }

        /// <summary>
        /// A door darkens the screen, or its player's half alone while the other one stays in the same place.
        /// </summary>
        private void FadeOutDoor()
        {
            if (IsPlaceShared())
            {
                ActiveSeat.DoorShadeStep = BrightSkyInterface.FullIntensity / (float)DoorFadeTicks;
                return;
            }

            EventScript.FadeOut(DoorFadeTicks);
        }

        private bool IsDoorFadeOver()
        {
            if (ActiveSeat.DoorShade > 0f || ActiveSeat.DoorShadeStep > 0f)
            {
                return ActiveSeat.DoorShadeStep == 0f;
            }

            return EventScript.IsFadeOver();
        }

        private void FadeInDoor()
        {
            if (IsPlaceShared())
            {
                ActiveSeat.DoorShade = BrightSkyInterface.FullIntensity;
                ActiveSeat.DoorShadeStep = -BrightSkyInterface.FullIntensity / (float)DoorFadeInTicks;
                return;
            }

            ActiveSeat.DoorShade = 0f;
            ActiveSeat.DoorShadeStep = 0f;
            EventScript.FadeIn(DoorFadeInTicks);
        }

        /// <summary>
        /// The villagers of a place both players are in: they go on for both, but for the one who talks with a player.
        /// </summary>
        private void StepSharedVillagers()
        {
            if (!IsPlaceShared() || Villagers == null || EventScript.IsRunning)
            {
                return;
            }

            SelectSeat(FirstSeat);
            if (IsInInterior() || Floor.Georama == null)
            {
                Villagers.UpdateInterior();
            }
            else
            {
                Villagers.HasSecondPlayer = true;
                Villagers.SecondPlayerPosition = SecondSeat.Player.Position;
                Villagers.SecondCameraPosition = SecondSeat.Camera.Position;
                Villagers.SecondCameraDirection = SecondSeat.Camera.Target - SecondSeat.Camera.Position;
                Villagers.Update(Player.Position, Camera.Position, Camera.Target - Camera.Position, Floor.Georama, Floor.Collision);
                Villagers.HasSecondPlayer = false;
            }

            StepVillagerCharacters();
            foreach (GeoramaVillager ActiveSlot in Villagers.ArraySlot)
            {
                ActiveSlot.IsTalking = false;
            }
        }

        /// <summary>
        /// The active player is outside again; the house goes away once nobody is in it.
        /// </summary>
        private void LeaveHouse()
        {
            if (ActiveSeat.Place.OuterPlace != null)
            {
                MovePlace(ActiveSeat, ActiveSeat.Place.OuterPlace);
            }
        }

        private void MovePlace(DungeonSeat Seat, DungeonPlace NewPlace)
        {
            DungeonPlace OldPlace = Seat.Place;
            Seat.Place = NewPlace;
            bool IsHouseEmpty = OldPlace.OuterPlace != null && FirstSeat.Place != OldPlace && (SecondSeat == null || SecondSeat.Place != OldPlace);
            if (OldPlace == NewPlace || !IsHouseEmpty)
            {
                return;
            }

            OldPlace.Floor.TownSounds.StopAll(Player.Sounds);
            OldPlace.Floor.DisposeTownEffects();
            foreach (DungeonEventCharacter LeftCharacter in OldPlace.ListMotionPartCharacter)
            {
                LeftCharacter.ReleaseTextures();
            }
        }

        /// <summary>
        /// Through a door the active player does not arrive in the other one's place.
        /// </summary>
        private void StepAside()
        {
            if (!IsPlaceShared())
            {
                return;
            }

            DungeonPlayer OtherPlayer = GetOtherSeat(ActiveSeat).Player;
            if (Vector3.Distance(OtherPlayer.Position, Player.Position) < SecondPlayerSide / 2f)
            {
                Player.Position = GetPlaceBeside(OtherPlayer);
            }
        }

        /// <summary>
        /// The house of that name the other player is already in, or null.
        /// </summary>
        private DungeonPlace FindVisitedHouse(string InteriorName)
        {
            if (ListSeat.Count < SeatCount)
            {
                return null;
            }

            DungeonPlace OtherPlace = GetOtherSeat(ActiveSeat).Place;
            if (OtherPlace.OuterPlace == ActiveSeat.Place && OtherPlace.OuterFloor == Floor && OtherPlace.SceneMap.InteriorName == InteriorName)
            {
                return OtherPlace;
            }

            return null;
        }

        private void StepTownSeat()
        {
            // A scene map whose program ended without a jump has nothing more to show: the party leaves the dungeon. On a town the player walks.
            if (EventScript.IsRunning)
            {
                UpdateBoxEvent();
                return;
            }

            if (SceneMap.IsWalkable)
            {
                UpdateTownWalk();
                return;
            }

            // A scene map's _GOTO_INTERIOR (s36's King's house) goes through the door first.
            if (IsDoorRunning)
            {
                UpdateDoor();
                return;
            }

            ReturnToEntrance();
        }

        /// <summary>
        /// A tick on a dungeon's floor: the players one after the other, then what they share.
        /// </summary>
        private void StepDungeon()
        {
            if (StartPendingFloorEvent())
            {
                return;
            }

            if (EventBlockTicks > 0)
            {
                --EventBlockTicks;
            }

            foreach (DungeonSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                TurnCamera();
            }

            SelectSeat(ListSeat[0]);
            Floor.Update();
            FireEffect.Animation.Step();
            FireEffect.Animation.StepRaster();
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                SelectSeat(ListSeat[S]);
                if (!StepFloorPlayer(ActiveSeat.IsAttackPressed))
                {
                    // An event started: the rest of the floor waits for its end.
                    StepSounds();
                    return;
                }
            }

            RunDust.Update();
            SelectSeat(ListSeat[0]);
            StepRescue();
            StepFloorWorld();
        }

        private void TurnCamera()
        {
            if (!Player.IsFirstPerson && Pad.InputLButtonHold() && !LockOn.IsLocked)
            {
                Camera.Turn(DungeonCamera.ButtonTurn);
            }

            if (!Player.IsFirstPerson && Pad.InputRButtonHold() && !LockOn.IsLocked)
            {
                Camera.Turn(-DungeonCamera.ButtonTurn);
            }

            if (!Player.IsFirstPerson && !LockOn.IsLocked)
            {
                Camera.Turn(-DungeonCamera.ButtonTurn * Pad.GetLook().X);
            }
        }

        /// <summary>
        /// The active player's part of a tick: its target, what it stands at, its moves and its hits. False when it started an event.
        /// </summary>
        private bool StepFloorPlayer(bool IsAttackPressed)
        {
            LockOn.Update(Player, ViewLevel.ListAwakeMonster);
            if (LockOn.IsLost)
            {
                Player.Sounds.Play(DungeonSoundNumbers.MenuRefuse);
            }

            Player.IsLockedOn = LockOn.IsLocked;
            if (LockOn.IsLocked)
            {
                Player.LockOnPosition = LockOn.Target.Position;
            }

            // The play loop's look_at: Xiao leans toward the locked-on monster outside the eye view.
            Player.IsLookingAtTarget = LockOn.IsLocked && LockOn.Target != null && !Player.IsFirstPerson;
            if (Player.IsLookingAtTarget)
            {
                Player.LookTarget = LockOn.Target.GetLockOnPosition();
            }

            // movechara: in healing water (in_water, from the last check) the character keeps a full gauge and does nothing else, and OK only
            // says the water heals (system message 0x47, 90 ticks).
            if (HealingWater.IsInWater)
            {
                Player.RestInWater();
                if (IsAttackPressed)
                {
                    ShowMessage(DungeonHealingWater.WaterMessage, DungeonHealingWater.WaterMessageTicks);
                    IsAttackPressed = false;
                }
            }

            // movechara: a hovering character over a drop is only warned of a fall by OK (system message 0x50, 90 ticks), which neither
            // fires nor opens anything.
            if (IsAttackPressed && Player.IsOverDrop)
            {
                ShowMessage(FallWarning, FallWarningTicks);
                IsAttackPressed = false;
            }

            // CheckEventFlag2: an awake monster that fell with a program of its own (_SET_MONSTOR_ID's sixth argument) starts it, Toan alive
            // and free; before the program _CLEAN_MONSTOR_SCRIPT_NO set.
            if (EventScript != null && Player.HP > 0 && Player.State == DungeonPlayer.PlayerStates.Free)
            {
                foreach (DungeonMonster FallenMonster in ListMonster)
                {
                    if (FallenMonster.IsEventProgramPending && FallenMonster.IsAwake)
                    {
                        FallenMonster.IsEventProgramPending = false;
                        StartProgramEvent(FallenMonster.EventProgram, DungeonEventScript.BoxActionMode, false);
                        return false;
                    }
                }
            }

            // The program _CLEAN_MONSTOR_SCRIPT_NO set runs once the floor's monsters are gone, Toan alive and free (GAME_TASK_PLAY).
            if (EventScript != null && EventScript.ClearProgram != DungeonEventScript.NoProgram && ListMonster.Count == 0
                && Player.State == DungeonPlayer.PlayerStates.Free)
            {
                int ClearProgram = EventScript.ClearProgram;
                EventScript.ClearProgram = DungeonEventScript.NoProgram;
                StartProgramEvent(ClearProgram, DungeonEventScript.BoxActionMode, false);
                return false;
            }

            // DistTrapCircle: Toan within 5 of a waiting trap circle sets it off (Run_TrapCircle), and its kind's message shows 150 ticks.
            DungeonTrapCircle SteppedCircle = TrapCircles.Trigger(Player.Position);
            if (SteppedCircle != null)
            {
                DungeonTrapCircle.TrapCircleKinds CircleKind = DungeonTrapCircles.Run(Powers.GetCircleKind(Player, SteppedCircle.Kind), Player, IsHoldingDefaultWeapon(), ListMonster, GameRandom);
                ShowMessage(DungeonTrapCircles.GetMessage(CircleKind), DungeonTrapCircles.MessageTicks);
            }

            // GetActiveIvent: the "!" shows while Toan stands free in a box's event, and OK opens the box instead of swinging.
            EventBox = Boxes.GetActiveBox(Player.Position);
            if (EventBox != null && (Player.State != DungeonPlayer.PlayerStates.Free || Player.RecoilTicks > 0 || Player.IsFirstPerson))
            {
                EventBox = null;
            }

            if (EventBox != null && IsAttackPressed && EventBlockTicks <= 0)
            {
                if (EventBox.Mimic != null)
                {
                    // DNG_EVENT_MIMIC: the box goes away with no sound or scene, and the mimic comes out on its next step.
                    Boxes.RemoveBox(EventBox);
                    EventBox.Mimic.Reveal();
                }
                else if (EventBox.Kind == DungeonTreasureBox.BoxKinds.Large && EventBox.TrapNumber != DungeonTreasureBox.NoTrap)
                {
                    StartBoxEvent(EventBox);
                }
                else
                {
                    OpenBox(EventBox);
                }

                EventBox = null;
                return false;
            }

            // DNG_EVENT_ATRA: Toan takes the ball; another character is told it cannot.
            EventAtla = null;
            if (EventBox == null && Player.State == DungeonPlayer.PlayerStates.Free && Player.RecoilTicks <= 0 && !Player.IsFirstPerson)
            {
                EventAtla = AtlaBalls.GetActiveBall(Player.Position);
            }

            if (EventAtla != null && IsAttackPressed && EventBlockTicks <= 0)
            {
                TakeAtla(EventAtla);
                EventAtla = null;
                return false;
            }

            if (EventBox == null && EventAtla == null && EventScript != null && UpdateMarkers(IsAttackPressed))
            {
                return false;
            }

            UpdateFeather();
            if (Player.IsFirstPerson)
            {
                bool CanAttack = Player.CanAttackInFirstPerson;
                Player.IsGuardHeld = false;
                Player.IsAttackHeld = CanAttack && Pad.InputConfirmHold();
                Player.TurnEye(GetStickX(), GetStickUp());
                Player.Update(Vector3.Zero, CanAttack && IsAttackPressed, Floor.Collision, PlayerModel, ViewLevel.ListAwakeMonster);
                if (Player.RecoilTicks > 0 || (Player.State != DungeonPlayer.PlayerStates.Free && !IsAttackState(Player.State)))
                {
                    Player.LeaveFirstPerson();
                }
            }
            else
            {
                Player.IsGuardHeld = Pad.InputRButtonHold() && !HealingWater.IsInWater;
                Player.IsAttackHeld = Pad.InputConfirmHold();
                Player.UpdateAim(GetStickDirection(), Pad.InputCommand1Hold());
                Player.Update(GetStickDirection(), IsAttackPressed, Floor.Collision, PlayerModel, ViewLevel.ListAwakeMonster);
            }

            // HealingWater runs as the character walks or looks around (movechara), StepWaterLing and CHealEffect::Step every tick.
            if (Player.State == DungeonPlayer.PlayerStates.Free || Player.IsFirstPerson)
            {
                HealingWater.UpdateHealing(Player, Floor);
            }

            HealingWater.Update();

            // movechara raises the run dust at the character's feet outside the eye view; CRunFx steps every tick.
            if (!Player.IsFirstPerson)
            {
                for (int D = 0; D < Player.DustPuffCount; ++D)
                {
                    RunDust.Start(Player.Position);
                }
            }

            UpdateChangeEffect();
            if (Player.ReleaseWear > 0f)
            {
                WearWeapon(Player.ReleaseWear, 0);
            }

            FirePlayerShots();
            UpdateChargeOrb();

            if (Player.IsThrowReleased)
            {
                ReleaseThrow();
            }

            if (Player.IsDrinkFinished)
            {
                FinishDrinking();
            }


            ReviveFromQuickSlot();
            UpdatePlayerHit();
            UpdateWeaponTrail();
            PlayerHit ShakeHit = Player.GetShakeHit();
            if (ShakeHit != null)
            {
                Camera.StartShake(ShakeHit.ShakeAmount, ShakeHit.ShakeDecay, ShakeHit.ShakeTicks);
            }

            return true;
        }

        /// <summary>
        /// The monsters, the shots and what lies on the floor, then each player's camera and boards.
        /// </summary>
        private void StepFloorWorld()
        {
            // While Toan drinks, the game holds the monsters and the effects (CMonUnitHold, CEffectHold), but not for two players.
            bool IsWorldHeld = ListSeat.Count < SeatCount && Player.State == DungeonPlayer.PlayerStates.Drinking;
            UpdateViewLevel();
            if (!IsWorldHeld)
            {
                UpdateShotHits();
                UpdateThrownItems();

                foreach (DungeonMonster ActiveMonster in ViewLevel.ListAwakeMonster)
                {
                    MonsterContext.ChoosePlayer(ActiveMonster);
                    ActiveMonster.Update(MonsterContext);
                    AddScriptWarnings(ActiveMonster);
                }

                foreach (DungeonMonster ActiveMonster in ViewLevel.ListShownMonster)
                {
                    if (ActiveMonster.IsDistant && IsMonsterInAnyView(ActiveMonster))
                    {
                        ActiveMonster.StepDistantMotion();
                    }
                }
            }

            for (int M = ListMonster.Count - 1; M >= 0; --M)
            {
                DungeonMonster ActiveMonster = ListMonster[M];
                if (ActiveMonster.IsDead)
                {
                    SelectSeatOf(ActiveMonster.KillerHitId / HitIdPerCharacter);
                    RewardDefeat(ActiveMonster);
                    SelectSeat(ListSeat[0]);
                    ReleaseMonsterTextures(ActiveMonster);
                    ListMonster.RemoveAt(M);
                    ViewLevel.Remove(ActiveMonster);
                }
                else if (ActiveMonster.RequestedEvent == FloorSetup.GetActiveBossFloor().DefeatEvent)
                {
                    ClearDungeon(ActiveMonster);
                    ReleaseMonsterTextures(ActiveMonster);
                    ListMonster.RemoveAt(M);
                    ViewLevel.Remove(ActiveMonster);
                }
            }

            StepMonsterTextures();
            TrapCircles.Step();
            StepTrapCircleTextures();
            if (!IsWorldHeld)
            {
                foreach (DungeonShotEffect ShotEffect in DicShotEffectByNumber.Values)
                {
                    ShotEffect.Update(MonsterContext.ListPlayer, Floor.Collision, ViewLevel.ListAwakeMonster, ListBlast, ListShotHit);
                }

                foreach (DungeonSeat Seat in ListSeat)
                {
                    foreach (DungeonShotEffect PlayerShotEffect in Seat.ListPlayerShotEffect)
                    {
                        PlayerShotEffect.Update(MonsterContext.ListPlayer, Floor.Collision, ViewLevel.ListAwakeMonster, ListBlast, ListShotHit);
                    }
                }

                Pellets.Update(Floor.Collision, ViewLevel.ListAwakeMonster, ListShotHit);
                foreach (DungeonSeat Seat in ListSeat)
                {
                    Seat.FlameBar.Update(ListShotHit);
                }

                for (int B = ListBlast.Count - 1; B >= 0; --B)
                {
                    ListBlast[B].Update(MonsterContext.ListPlayer, ViewLevel.ListAwakeMonster);
                    if (!ListBlast[B].IsActive)
                    {
                        ListBlast.RemoveAt(B);
                    }
                }
            }

            Player.HitValues.Update();
            foreach (DungeonSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                Player.UpdateHitPointMarks();
                foreach (string HitMessage in Player.ListMessage)
                {
                    ShowMessage(HitMessage);
                }

                Player.ListMessage.Clear();
                UpdateFall();
                if (!IsWorldHeld)
                {
                    TakeDrops();
                    StepPowers();
                    AnnounceChampion();
                    AutoSave();
                }
            }

            if (!IsWorldHeld)
            {
                StepDrops();
            }

            foreach (DungeonSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                if (!IsWorldHeld)
                {
                    UpdateStolenItems();
                }

                StepFloorCamera();
                if (!IsWorldHeld)
                {
                    Camera.StepShake(GameRandom);
                }

                Hud.Update(Player);
                if (Floor.Layout != null)
                {
                    MiniMap.Update(Floor.Layout, Player.Position);
                }
            }

            SelectSeat(ListSeat[0]);
            DungeonAmbience.Update(Player.Sounds, Floor.ListFire, Floor.ListWaterPosition, Camera.Position, Player.Position, false);
            UpdateMusic();
            StepSounds();
        }

        private void StepFloorCamera()
        {
            Vector3 LockTargetPosition = Vector3.Zero;
            if (LockOn.IsLocked)
            {
                LockTargetPosition = LockOn.Target.Position;
            }

            if (Player.IsFirstPerson)
            {
                Camera.Update(Player.Position, Player.Facing, 0f, false, Vector3.Zero, Floor.CameraCollision);
                Camera.ShowScene(Player.EyePosition, Player.EyePosition + Player.EyeDirection * FirstPersonLookReach);
            }
            else
            {
                Camera.Update(Player.Position, Player.Facing, GetStickX(), LockOn.IsLocked, LockTargetPosition, Floor.CameraCollision);
            }
        }

        /// <summary>
        /// The trap circles' pictures move while one is drawn for a player.
        /// </summary>
        private void StepTrapCircleTextures()
        {
            foreach (DungeonSeat Seat in ListSeat)
            {
                if (TrapCircles.IsAnyDrawn(Seat.Player.Position))
                {
                    TrapCircles.StepTextures(Seat.Player.Position);
                    return;
                }
            }
        }

        /// <summary>
        /// A floor's music: the battle music starts over, silent, and the floors' music carries on, or starts when Toan enters the dungeon.
        /// The boss floor plays the fight's music, which the dungeon script starts as the fight begins.
        /// </summary>
        /// <summary>
        /// now_bgm_no: the music the map's script loaded last, else a house's own or the one the town was entered with.
        /// </summary>
        private int GetLoadedMusic()
        {
            int LoadedMusic = EventScript.GetLoadedMusic();
            if (LoadedMusic != DungeonMusic.NoMusic)
            {
                return LoadedMusic;
            }

            if (IsInInterior())
            {
                return Floor.PartSet.MusicNumber;
            }

            return TownMusic;
        }

        private void StartFloorMusic(bool IsBossFloor)
        {
            Music.StartFloor();
            if (IsFloorMusicHeld)
            {
                // _MAP_JUMP_BGM_PLAY(0): the scene's music goes on over the floor.
                IsFloorMusicHeld = false;
            }
            else if (IsBossFloor && !FloorSetup.GetActiveBossFloor().IsFightSoundLoadedByScript)
            {
                Music.Play(FloorSetup.GetActiveBossFloor().MusicSet);
            }
            else
            {
                Music.Play(FloorSetup.MusicSet);
            }

            if (MusicPlayer != null)
            {
                MusicPlayer.RestartBattleMusic();
            }
        }

        /// <summary>
        /// SetBattleStyle, once a tick: before the boss floor, the battle music follows the nearest monster (any monster on the floor but a mimic
        /// still hidden in its box, by the straight distance to Toan). Then the music fades if it is fading and plays at its volumes.
        /// </summary>
        /// <summary>
        /// EditLoop in ED_MODE_WALK: EdSetBgmVol, or SndBgmPlay(0) on a map whose clock stands. The music the map's script loaded (_LOAD_BGM),
        /// else its BGM_NO, plays at full from 11 to 3 on the town's clock, fades out over the hour before 4 and is silent from 4 to 11; music
        /// playing is turned down, or stopped once below 2 of its default volume.
        /// </summary>
        private void SetTownMusicVolume()
        {
            int LoadedMusic = GetLoadedMusic();
            float Level = 1f;
            float Clock = Floor.PartSet.Clock;
            if (!Floor.PartSet.IsTimeStopped)
            {
                if (DungeonSceneFunction.CheckTime(Clock, TownMusicSilentStart, TownMusicSilentEnd))
                {
                    Level = 0f;
                }

                if (Clock >= TownMusicFadeStart && Clock < TownMusicSilentStart)
                {
                    Level = TownMusicSilentStart - Clock;
                }

                if (Level * DefaultBgmVolume < MinimumBgmVolume)
                {
                    Level = 0f;
                }
            }

            if (Music.MusicSet != DungeonMusic.NoMusic)
            {
                if (Level > 0f)
                {
                    Music.MusicVolume = Level * Fishing.MusicLevel;
                }
                else
                {
                    Music.Play(DungeonMusic.NoMusic);
                }
            }
            else if (Level > 0f && LoadedMusic != DungeonMusic.NoMusic)
            {
                Music.Play(LoadedMusic);
                Music.MusicVolume = Level;
            }
        }

        /// <summary>
        /// PlayAmbient, as the player walks outdoors: the sound set's ambience of the hour, unless the map has none (SE_AMBIENT_OFF).
        /// </summary>
        private void PlayTownAmbient()
        {
            if (!IsInInterior() && !Floor.PartSet.IsAmbientOff)
            {
                Music.PlayAmbient(LoadedSoundSet, Floor.PartSet.GetAmbientTrack());
            }
        }

        private void UpdateMusic()
        {
            if (AreSoundsHeld)
            {
                return;
            }

            if (FloorNumber < FloorSetup.BossFloorNumber)
            {
                float NearestDistance = DungeonMusic.NoMonsterDistance;
                foreach (DungeonMonster ActiveMonster in ListMonster)
                {
                    if (!ActiveMonster.IsHiddenInBox)
                    {
                        foreach (DungeonSeat Seat in ListSeat)
                        {
                            NearestDistance = Math.Min(NearestDistance, Vector3.Distance(Seat.Player.Position, ActiveMonster.Position));
                        }
                    }
                }

                Music.UpdateBattle(NearestDistance);
            }

            Music.Update();
            if (MusicPlayer != null)
            {
                MusicPlayer.Play(Music, FloorSetup.SoundSet);
            }
        }

        /// <summary>
        /// The sounds' tick and what it plays. Two players in the towns share it: it waits for both.
        /// </summary>
        private void StepSounds()
        {
            if (AreSoundsHeld)
            {
                return;
            }

            Player.Sounds.Step();
            PlaySounds();
        }

        /// <summary>
        /// What the tick asked to hear, as heard from the camera. Without sound, the requests are dropped.
        /// </summary>
        private void PlaySounds()
        {
            if (SoundPlayer == null)
            {
                Player.Sounds.ClearRequests();
                return;
            }

            SoundPlayer.HasSecondCamera = ListSeat.Count == SeatCount;
            if (SoundPlayer.HasSecondCamera)
            {
                DungeonCamera OtherCamera = GetOtherSeat(ActiveSeat).Camera;
                SoundPlayer.SecondCameraPosition = OtherCamera.Position;
                SoundPlayer.SecondCameraRight = OtherCamera.GetGroundRight();
            }

            SoundPlayer.PlayRequests(Player.Sounds, Camera.Position, Camera.GetGroundRight());
        }

        /// <summary>
        /// The item in the selected quick-use slot, while Toan stands free: waters are drunk and food eaten when they would do something,
        /// and an item to throw puts Toan in his aiming pose. A frozen Toan uses nothing.
        /// </summary>
        private void UseQuickSlot()
        {
            QuickSlot ActiveSlot = Pack.ArrayQuickSlot[SelectedQuickSlot];
            if (ActiveSlot.IsEmpty || Player.State != DungeonPlayer.PlayerStates.Free || Player.HasAilment(DungeonPlayer.Ailments.Freeze))
            {
                return;
            }

            Item Definition = ActiveSlot.Definition;
            switch (Definition.QuickUse)
            {
                case Item.QuickUses.Drink:
                    if (!ItemUse.CanUseFromQuickSlot(Definition, Player))
                    {
                        return;
                    }

                    DrinkingItem = Definition;
                    DrinkingSlot = SelectedQuickSlot;
                    Player.StartDrinking();
                    break;

                case Item.QuickUses.Eat:
                    if (!ItemUse.CanUseFromQuickSlot(Definition, Player))
                    {
                        return;
                    }

                    ItemUse.UseFromQuickSlot(Definition, Player);
                    Pack.SpendQuickSlot(SelectedQuickSlot);
                    ShowMessage(Definition.Name + " used.");
                    Player.StartFlash(DungeonPlayer.RecoveryFlashTicks, DungeonPlayer.RecoveryFlashColor);
                    Player.Sounds.Play(DungeonSoundNumbers.EffectChime);
                    Player.Sounds.Play(DungeonSoundNumbers.CharacterRecover);
                    break;

                case Item.QuickUses.Throw:
                    ThrowingItem = Definition;
                    ThrowingSlot = SelectedQuickSlot;
                    if (LockOn.IsLocked)
                    {
                        Player.StartThrowing();
                    }
                    else
                    {
                        Player.StartAiming();
                    }
                    break;
            }
        }

        /// <summary>
        /// Dran's Feather (the game's Square held): while the use button is held, Toan stands free and is not locked on, and the selected
        /// quick-use slot holds the feather, he runs faster and the feather loses a tick of its volume, moving or not. Worn out, it leaves its
        /// slot with the game's message (0xB6).
        /// </summary>
        private void UpdateFeather()
        {
            Player.IsSpeedBoosted = false;
            QuickSlot ActiveSlot = Pack.ArrayQuickSlot[SelectedQuickSlot];
            if (!Pad.InputCommand1Hold() || LockOn.IsLocked || Player.State != DungeonPlayer.PlayerStates.Free
                || Player.HasAilment(DungeonPlayer.Ailments.Freeze) || ActiveSlot.IsEmpty || ActiveSlot.Definition.QuickUse != Item.QuickUses.Feather)
            {
                return;
            }

            Player.IsSpeedBoosted = true;
            string FeatherName = ActiveSlot.Definition.Name;
            if (Pack.WearQuickSlot(SelectedQuickSlot))
            {
                ShowMessage("\"" + FeatherName + FeatherWornOutMessage);
            }
        }

        /// <summary>
        /// The drink takes effect as Toan's drinking motion ends, and one copy is spent from its slot then (usedActiveItem). Nothing happens
        /// when the slot no longer holds the item.
        /// </summary>
        private void FinishDrinking()
        {
            QuickSlot ActiveSlot = Pack.ArrayQuickSlot[DrinkingSlot];
            if (DrinkingItem == null || ActiveSlot.IsEmpty || ActiveSlot.Definition != DrinkingItem)
            {
                DrinkingItem = null;
                return;
            }

            ItemUse.UseFromQuickSlot(DrinkingItem, Player);
            Pack.SpendQuickSlot(DrinkingSlot);
            ShowMessage(DrinkingItem.Name + " used.");
            DrinkingItem = null;
        }

        /// <summary>
        /// The item leaves Toan's hand toward the landing point he aimed at; one copy is spent from its slot then (SpendActiveItem).
        /// Locked on, it flies straight at the monster's lock-on point, aimed 5 higher, at 4.5 a tick. Nothing is thrown when the slot no
        /// longer holds the item.
        /// </summary>
        private void ReleaseThrow()
        {
            QuickSlot ActiveSlot = Pack.ArrayQuickSlot[ThrowingSlot];
            if (ThrowingItem == null || ActiveSlot.IsEmpty || ActiveSlot.Definition != ThrowingItem)
            {
                ThrowingItem = null;
                return;
            }

            Pack.SpendQuickSlot(ThrowingSlot);
            Player.PoseModel(PlayerModel);
            Vector3 HandPosition = Vector3.Transform(Vector3.Zero, PlayerModel.GetNodeMatrix(ItemHandFrame) * Player.World);
            Vector3 Velocity = ThrownItem.GetLaunchVelocity(HandPosition, Player.AimPosition);
            if (LockOn.IsLocked)
            {
                Velocity = LockOn.Target.GetLockOnPosition() - HandPosition;
                Velocity.Y += LockedThrowLift;
                if (Velocity.LengthSquared() > 0f)
                {
                    Velocity.Normalize();
                }

                Velocity *= LockedThrowSpeed;
            }

            ListThrownItem.Add(new ThrownItem(ThrowingItem, HandPosition, Velocity));
            ThrowingItem = null;
        }

        /// <summary>
        /// Thrown items fly and land, then the gem effects record their hits, then the hits thrown items left reach the monsters.
        /// </summary>
        private void UpdateThrownItems()
        {
            for (int T = ListThrownItem.Count - 1; T >= 0; --T)
            {
                ThrownItem ActiveItem = ListThrownItem[T];
                if (ActiveItem.Update(Floor.Collision, ViewLevel.ListAwakeMonster))
                {
                    LandThrownItem(ActiveItem);
                    ListThrownItem.RemoveAt(T);
                }
            }

            for (int B = ListItemBurst.Count - 1; B >= 0; --B)
            {
                ListItemBurst[B].Update(ListItemHit);
                if (!ListItemBurst[B].IsActive)
                {
                    ListItemBurst.RemoveAt(B);
                }
            }

            for (int H = ListItemHit.Count - 1; H >= 0; --H)
            {
                ListItemHit[H].Update(ViewLevel.ListAwakeMonster);
                if (!ListItemHit[H].IsActive)
                {
                    ListItemHit.RemoveAt(H);
                }
            }
        }

        /// <summary>
        /// What the item does where it lands (CMainItemModel::Step): a blow with its ailment, the bomb's explosion, which reaches Toan too,
        /// or the effect of its element. The explosion and the effects are as many times stronger as the dungeon's number, counted from 1.
        /// </summary>
        private void LandThrownItem(ThrownItem LandedItem)
        {
            Item Definition = LandedItem.Definition;

            switch (Definition.ThrowEffect)
            {
                case Item.ThrowEffects.Blow:
                    ListItemHit.Add(new ItemHit(LandedItem.Position, BlowRadius, Definition.ThrowDamage, BlowTicks, Definition.Uses & AilmentMask, false));
                    break;

                case Item.ThrowEffects.Blast:
                    DungeonBlast.AddBlast(ListBlast, LandedItem.Position, ItemBlastScale, Definition.ThrowDamage * (FloorSetup.Number + 1), DungeonBlast.BothTargets, Player.Sounds);
                    break;

                case Item.ThrowEffects.Burst:
                    if (ItemBurst.HasFreeSlot(ListItemBurst, Definition.Uses & ItemBurst.ElementMask))
                    {
                        ListItemBurst.Add(new ItemBurst(LandedItem.Position, Definition, Definition.ThrowDamage * (FloorSetup.Number + 1)));
                        int ElementSound = GetElementSound(Definition.Uses & ItemBurst.ElementMask);
                        if (ElementSound >= 0)
                        {
                            Player.Sounds.Play(ElementSound);
                        }

                        Player.Sounds.Play(DungeonSoundNumbers.Explosion);
                    }
                    break;
            }
        }

        /// <summary>
        /// The sound of an element, 101 for fire to 105 for holy (the gems' item number less 0x3C), or -1 for none.
        /// </summary>
        private static int GetElementSound(Item.ItemUses Element)
        {
            switch (Element)
            {
                case Item.ItemUses.Fire:
                    return DungeonSoundNumbers.FirstElement;

                case Item.ItemUses.Ice:
                    return DungeonSoundNumbers.FirstElement + 1;

                case Item.ItemUses.Thunder:
                    return DungeonSoundNumbers.FirstElement + 2;

                case Item.ItemUses.Wind:
                    return DungeonSoundNumbers.FirstElement + 3;

                case Item.ItemUses.Holy:
                    return DungeonSoundNumbers.HolyGem;
            }

            return -1;
        }

        /// <summary>
        /// Revival Powder in a quick-use slot brings Toan back with half his HP the moment he falls.
        /// </summary>
        private void ReviveFromQuickSlot()
        {
            if (Player.State != DungeonPlayer.PlayerStates.Dead)
            {
                return;
            }

            int RevivalSlot = Pack.FindQuickSlot(Item.SpecialEffects.Revive);
            if (RevivalSlot < 0)
            {
                return;
            }

            string RevivalName = Pack.ArrayQuickSlot[RevivalSlot].Definition.Name;
            Pack.SpendQuickSlot(RevivalSlot);
            Player.Revive();
            ShowMessage(RevivalName + " used.");
        }

        /// <summary>
        /// The stick's left and right, -1 to 1, which swings the camera as Toan moves sideways.
        /// </summary>
        private float GetStickX()
        {
            float StickX = Pad.GetMove().X;
            if (StickX != 0f)
            {
                return StickX;
            }

            if (Pad.InputRightHold())
            {
                StickX += 1f;
            }

            if (Pad.InputLeftHold())
            {
                StickX -= 1f;
            }

            return StickX;
        }

        /// <summary>
        /// The stick's up and down, 1 pushed up.
        /// </summary>
        private float GetStickUp()
        {
            float StickUp = Pad.GetMove().Y;
            if (StickUp != 0f)
            {
                return StickUp;
            }

            if (Pad.InputUpHold() && !IsCrossForElements())
            {
                StickUp += 1f;
            }

            if (Pad.InputDownHold() && !IsCrossForElements())
            {
                StickUp -= 1f;
            }

            return StickUp;
        }

        /// <summary>
        /// The eye camera opens (EyeCameraOn): the lock lets go and the character stops and hides.
        /// </summary>
        private void EnterFirstPerson()
        {
            LockOn.LockOff();
            Player.EnterFirstPerson();
        }

        /// <summary>
        /// The ranged attacks, which go on from the eye camera.
        /// </summary>
        private static bool IsAttackState(DungeonPlayer.PlayerStates State)
        {
            return State == DungeonPlayer.PlayerStates.Shooting || State == DungeonPlayer.PlayerStates.Casting || State == DungeonPlayer.PlayerStates.Firing;
        }

        /// <summary>
        /// Where the stick or the arrows point on the ground, as long as the stick is pushed, 1 at most.
        /// </summary>
        private Vector3 GetStickDirection()
        {
            Vector2 Stick = Pad.GetMove();
            if (Stick != Vector2.Zero)
            {
                return Camera.GetGroundForward() * Stick.Y + Camera.GetGroundRight() * Stick.X;
            }

            Vector3 Direction = Vector3.Zero;

            if (Pad.InputUpHold() && !IsCrossForElements())
            {
                Direction += Camera.GetGroundForward();
            }

            if (Pad.InputDownHold() && !IsCrossForElements())
            {
                Direction -= Camera.GetGroundForward();
            }

            if (Pad.InputRightHold())
            {
                Direction += Camera.GetGroundRight();
            }

            if (Pad.InputLeftHold())
            {
                Direction -= Camera.GetGroundRight();
            }

            if (Direction.LengthSquared() > 0.0001f)
            {
                Direction.Normalize();
            }

            return Direction;
        }

        private Matrix GetHeldWeaponWorld()
        {
            return PlayerModel.GetNodeMatrix(WeaponFrame) * Player.World;
        }

        /// <summary>
        /// _LOAD_CHARA(-1) loads the script's cfg on CharaMain itself, so the weapon EquipWeaponFrame referenced to its "weapon" frame stays
        /// there: the model standing for the player holds the player's weapon while weapon_visible, lit like it. A town map's main character
        /// (chara/c01d.chr, on the scene maps) carries no weapon.
        /// </summary>
        private void DrawStandInWeapon()
        {
            DungeonEventCharacter StandIn = EventScript.MainCharacter;
            if (SceneMap != null || !EventScript.IsRunning || !EventScript.IsWeaponShown || StandIn == null || StandIn.Model == null || !StandIn.IsDrawn
                || !StandIn.Model.HasNode(WeaponFrame))
            {
                return;
            }

            CharacterModel WeaponModel = GetHeldWeaponModel();
            if (WeaponModel == null)
            {
                return;
            }

            StandIn.Pose();
            Matrix WeaponWorld = StandIn.GetNodeWorld(WeaponFrame);
            DungeonLighting FloorLighting = Floor.PartSet.Lighting;
            WeaponModel.Pose(0, 0f, false);
            WeaponModel.SetLighting(FloorLighting, FloorLighting.Ambient + StandIn.AmbientOffset, WeaponWorld);
            WeaponModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, WeaponWorld, 1f);
            WeaponModel.SetUnlit();
        }

        /// <summary>
        /// The model of the weapon in the character's hand, loaded when the weapon first comes there: it may be bought, repaired or read from a
        /// save as well as found in a box (LoadWeapon2 loads it each time the weapon changes). Looked for only when the weapon is another one.
        /// </summary>
        private CharacterModel GetHeldWeaponModel()
        {
            string WeaponModelName = Player.Weapon.Definition.ModelPath;
            if (HeldWeaponModelName != WeaponModelName)
            {
                HeldWeaponModelName = WeaponModelName;
                HeldWeaponModel = GetOptionalModel(BrightSkyContent.GetHeldWeaponModelPath(WeaponModelName));
            }

            return HeldWeaponModel;
        }

        /// <summary>
        /// While a combo or charge hit is live, the sphere at each of its frames of the weapon hurts every monster body it touches, once per swing.
        /// </summary>
        private void UpdatePlayerHit()
        {
            PlayerHit ActiveHit = Player.GetActiveHit();
            CharacterModel WeaponModel = GetHeldWeaponModel();
            if (ActiveHit == null || WeaponModel == null)
            {
                return;
            }

            Player.PoseModel(PlayerModel);
            WeaponModel.Pose(0, 0f, false);
            foreach (string HitFrame in ActiveHit.ListHitFrame)
            {
                Vector3 HitCenter = Vector3.Transform(Vector3.Zero, WeaponModel.GetNodeMatrix(HitFrame) * GetHeldWeaponWorld());
                HitMonsters(ActiveHit, HitCenter);
                HitMarkers(HitCenter, GetCurrentCharacter(), ActiveHit.AttackNumber);
            }
        }

        /// <summary>
        /// The weapon trail (CWeaponFx): a hit whose key window the motion stands in starts it over (ToanKey_Play, UngagaKey_Play), then it
        /// steps once (motionDrive), both where the weapon's dcol0 and dcol1 stand this tick. It takes the colour of the weapon's element
        /// (SetWeaponColor). A weapon without both frames leaves no trail and holds the old one still, as the game's CWeaponFx without root or tip.
        /// </summary>
        private void UpdateWeaponTrail()
        {
            WeaponTrail.SetElement(Player.Weapon.Element);
            CharacterModel WeaponModel = GetHeldWeaponModel();
            if (WeaponModel == null || !WeaponModel.HasNode(DungeonWeaponTrail.RootFrame) || !WeaponModel.HasNode(DungeonWeaponTrail.TipFrame))
            {
                return;
            }

            PlayerHit TrailHit = Player.GetTrailHit();
            if (TrailHit == null && !WeaponTrail.LaysNextStep())
            {
                WeaponTrail.Step(Vector3.Zero, Vector3.Zero);
                return;
            }

            Player.PoseModel(PlayerModel);
            WeaponModel.Pose(0, 0f, false);
            Matrix WeaponWorld = GetHeldWeaponWorld();
            Vector3 Root = Vector3.Transform(Vector3.Zero, WeaponModel.GetNodeMatrix(DungeonWeaponTrail.RootFrame) * WeaponWorld);
            Vector3 Tip = Vector3.Transform(Vector3.Zero, WeaponModel.GetNodeMatrix(DungeonWeaponTrail.TipFrame) * WeaponWorld);
            if (TrailHit != null)
            {
                WeaponTrail.Start(TrailHit.TrailHoldTicks, TrailHit.TrailFade, TrailHit.TrailFadeOut, Root, Tip);
            }

            WeaponTrail.Step(Root, Tip);
        }

        /// <summary>
        /// The sphere of a hit at one point hurts every monster body it touches that this swing has not hurt yet.
        /// </summary>
        private void HitMonsters(PlayerHit ActiveHit, Vector3 HitCenter)
        {
            foreach (DungeonMonster ActiveMonster in ViewLevel.ListAwakeMonster)
            {
                if (!ActiveMonster.CanBeHit(Player.SwingId))
                {
                    continue;
                }

                ActiveMonster.PoseModel();
                MonsterSphere HitSphere = ActiveMonster.GetHitBodySphere(HitCenter, ActiveHit.Radius);
                if (HitSphere == null)
                {
                    continue;
                }

                if (ActiveMonster.IsGuarding())
                {
                    ActiveMonster.ReceiveGuardedHit(Player.SwingId, Player.Position, ActiveHit.KnockbackSpeed, ActiveHit.KnockbackDecay);
                    Player.Sounds.Play(DungeonSoundNumbers.HitBlocked);
                    WearWeapon(GuardedWear, ActiveMonster.Definition.Hardness);
                    continue;
                }

                HitMonster(ActiveMonster, ActiveHit, HitSphere);
            }
        }

        /// <summary>
        /// A swing's hit on a monster: the attack times the hit's multiplier, through the body sphere it reached. It pushes the monster away.
        /// </summary>
        private void HitMonster(DungeonMonster ActiveMonster, PlayerHit ActiveHit, MonsterSphere HitSphere)
        {
            ApplyWeaponHitFlags(ActiveMonster);
            int HitId = Player.Character.Number * HitIdPerCharacter + ActiveHit.AttackNumber;
            int HitDamage = Powers.GetAttackDamage(Player, Player.GetHitDamage(PlayerShotStep.DamageSources.Attack, ActiveHit.DamageMultiplier));
            int Damage = GetWeaponDamage(ActiveMonster, HitDamage, HitSphere, Player.Character, Player.Position);
            ActiveMonster.ReceiveHit(Damage, Player.Weapon.Element, Player.SwingId, HitId, Player.Position, ActiveHit.KnockbackSpeed,
                ActiveHit.KnockbackDecay);
            RunHitPowers(ActiveMonster, Damage, HitId);
            WearWeapon(1f, ActiveMonster.Definition.Hardness);
        }

        /// <summary>
        /// A shot's hit on a monster: the damage it carries, through the body sphere it reached, counted by the character that fired it. It
        /// pushes nothing. It wears the weapon when its character's hits do (Toan, Goro and Ungaga); the others wore theirs when they fired.
        /// </summary>
        private void HitMonster(DungeonMonster ActiveMonster, DungeonShotHit ShotHit, MonsterSphere HitSphere)
        {
            SelectSeatOf(ShotHit.Character);
            ApplyWeaponHitFlags(ActiveMonster);
            PlayerCharacter ShotCharacter = FindCharacter(ShotHit.Character);
            if (ShotCharacter == null)
            {
                ShotCharacter = Player.Character;
            }

            int Damage = GetWeaponDamage(ActiveMonster, ShotHit.Damage, HitSphere, ShotCharacter, ShotHit.Position);
            bool Flinches = FloorSetup.GetShotFlinches(FloorNumber, ShotHit.Flinches);
            ActiveMonster.ReceiveShotHit(Damage, Player.Weapon.Element, ShotHit.HitId, Flinches);
            RunHitPowers(ActiveMonster, Damage, ShotHit.HitId);
            if (ShotCharacter.WearsWeaponOnHit)
            {
                WearWeapon(1f, ActiveMonster.Definition.Hardness);
            }

            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// The powers of the weapon in hand once it hurt a monster.
        /// </summary>
        private void RunHitPowers(DungeonMonster HurtMonster, int Damage, int HitId)
        {
            Powers.HurtMonster(Player, HurtMonster, ViewLevel.ListAwakeMonster, Damage, HitId);
            TakePowerGifts();
        }

        /// <summary>
        /// The attachments the powers give and what they say.
        /// </summary>
        private void TakePowerGifts()
        {
            foreach (string AttachmentName in Powers.Context.ListGivenAttachmentName)
            {
                Attachment GivenAttachment = FindAttachment(AttachmentName);
                if (GivenAttachment != null && Pack.CanTakeAttachment())
                {
                    Pack.AddAttachment(GivenAttachment);
                    Player.Sounds.Play(DungeonSoundNumbers.ItemGet);
                }
                else
                {
                    Powers.Context.Message = string.Empty;
                }
            }

            Powers.Context.ListGivenAttachmentName.Clear();
            ShowPowerMessage();
        }

        private void ShowPowerMessage()
        {
            if (Powers.Context.Message.Length > 0)
            {
                ShowMessage(Powers.Context.Message, PowerMessageTicks);
                Powers.Context.Message = string.Empty;
            }
        }

        /// <summary>
        /// An attachment found goes into the bag, with those the power of the weapon in hand adds while there is room.
        /// </summary>
        private void AddFoundAttachment(Attachment FoundAttachment)
        {
            Pack.AddAttachment(FoundAttachment);
            int CopyCount = Powers.GetCopyCount(Player, FoundAttachment);
            for (int C = 0; C < CopyCount; ++C)
            {
                if (!Pack.CanTakeAttachment())
                {
                    Powers.Context.Message = string.Empty;
                    return;
                }

                Pack.AddAttachment(new Attachment(FoundAttachment.RelativePath));
            }
        }

        /// <summary>
        /// The floor's champion is told once the player is free and the floor's own messages are over.
        /// </summary>
        private void AnnounceChampion()
        {
            if (IsChampionAnnounced && MessageTicksLeft <= 0 && Player.State == DungeonPlayer.PlayerStates.Free)
            {
                IsChampionAnnounced = false;
                ShowMessage(DungeonChampion.WarningMessage, ChampionMessageTicks);
            }
        }

        /// <summary>
        /// The powers that work by the tick or when the player is hurt.
        /// </summary>
        private void StepPowers()
        {
            if (Player.Weapon.ListEffectName.Count == 0)
            {
                Player.WasHurt = false;
                return;
            }

            List<DungeonPlayer> ListAlly = new List<DungeonPlayer>();
            foreach (DungeonPartyMember ActiveMember in GetParty())
            {
                if (ActiveMember.Player != null)
                {
                    ListAlly.Add(ActiveMember.Player);
                }
            }

            Powers.Step(Player, ListAlly, Player.GetHitDamage(PlayerShotStep.DamageSources.AttackAndMagic, 1f));
            ShowPowerMessage();
        }

        /// <summary>
        /// The range factor of a hit of a character that counts it (Xiao, Ruby, Osmond), Distance from the current character's feet.
        /// </summary>
        private static float GetRangeMultiplier(float Distance)
        {
            if (Distance <= CloseRange)
            {
                return CloseRangeMultiplier;
            }

            if (Distance >= FarRange)
            {
                float FarMultiplier = EmotionEngineFloat.Divide(EmotionEngineFloat.Subtract(FarRangeScale, EmotionEngineFloat.Subtract(Distance, FarRange)),
                    FarRangeScale);
                return Math.Max(FarRangeMinimum, FarMultiplier);
            }

            return 1f;
        }

        /// <summary>
        /// CheckDmg's weapon flags (hit_attributes) for a hit of the player's weapon, swing or shot, before its damage: a Steal weapon takes the
        /// monster's item one time in ten when Toan has room for it, which flies to him from 12 above the monster; then Poison and Stop.
        /// </summary>
        private void ApplyWeaponHitFlags(DungeonMonster ActiveMonster)
        {
            Weapon.WeaponAbilities HitAbilities = Player.Weapon.GetTotalAbilities();
            string StealItemName = ActiveMonster.StealItem;

            if ((HitAbilities & Weapon.WeaponAbilities.Steal) != 0 && StealItemName.Length > 0 && GameRandom.Next(100) < StealChance && CanTakeStolenItem(StealItemName))
            {
                StolenItems.Add(ActiveMonster.Position + new Vector3(0f, StealLift, 0f), StealItemName);
                ActiveMonster.LoseStealItem();
            }

            float StatusRoll = (float)GameRandom.NextDouble() * PercentScale;
            float PoisonRoll = (float)GameRandom.NextDouble() * PercentScale;
            float StopRoll = (float)GameRandom.NextDouble() * PercentScale;
            ActiveMonster.ReceiveWeaponAilments(HitAbilities, StatusRoll, PoisonRoll, StopRoll);
        }

        /// <summary>
        /// CheckItemGet: room in the bag for an item, or in the attachment bag for an attachment. Anything else is always taken.
        /// </summary>
        private bool CanTakeStolenItem(string ItemName)
        {
            if (DicItemByName.ContainsKey(ItemName))
            {
                return Pack.CanTakeItem();
            }

            if (FindAttachment(ItemName) != null)
            {
                return Pack.CanTakeAttachment();
            }

            return true;
        }

        /// <summary>
        /// The stolen items fly on; one that reached Toan is his while he stands (BtGetAttach_Init), with the item sound and its message.
        /// </summary>
        private void UpdateStolenItems()
        {
            StolenItems.Update(Player.Position);
            if (Player.HP <= 0)
            {
                return;
            }

            string StolenItemName = StolenItems.TakeArrivedItem();
            if (StolenItemName.Length == 0)
            {
                return;
            }

            Item StolenItem;
            if (DicItemByName.TryGetValue(StolenItemName, out StolenItem))
            {
                Pack.AddItem(OwnedItem.CreateFresh(StolenItem, GameRandom));
            }
            else
            {
                Attachment StolenAttachment = FindAttachment(StolenItemName);
                if (StolenAttachment != null)
                {
                    AddFoundAttachment(StolenAttachment);
                }
            }

            Player.Sounds.Play(DungeonSoundNumbers.ItemGet);
            ShowMessage("Got " + StolenItemName + ".");
        }

        /// <summary>
        /// The stolen items in flight, spinning about X (StealItem.Draw).
        /// </summary>
        private void DrawStolenItems(DungeonLighting Lighting)
        {
            if (StolenItemModel == null)
            {
                return;
            }

            StolenItemModel.Pose(0, 0f, false);
            for (int S = 0; S < DungeonStolenItems.MaximumItemCount; ++S)
            {
                if (StolenItems.ArrayState[S] == DungeonStolenItems.FlightStates.None)
                {
                    continue;
                }

                Matrix ItemWorld = Matrix.CreateRotationX(StolenItems.Spin) * Matrix.CreateTranslation(StolenItems.ArrayPosition[S]);
                StolenItemModel.SetLighting(Lighting, Lighting.Ambient, ItemWorld);
                StolenItemModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, ItemWorld, 1f);
            }

            StolenItemModel.SetUnlit();
        }

        /// <summary>
        /// CheckDmg's second half for a hit of the player's weapon, swing or shot: the damage the hit carries through the body sphere it
        /// reached, halved on an angry monster, counted by the character that dealt it: a range factor from the current character's
        /// feet to HitPosition (Xiao, Ruby, Osmond), half the monster's defense (Ruby). A Drain weapon heals 1 for each 100 of the damage before it is rounded up, a Critical weapon may
        /// take all the HP of a monster that can be locked on, and a hit with an element plays its sound for a character that plays them.
        /// </summary>
        private int GetWeaponDamage(DungeonMonster ActiveMonster, int HitDamage, MonsterSphere HitSphere, PlayerCharacter HitCharacter, Vector3 HitPosition)
        {
            OwnedWeapon Weapon = Player.Weapon;
            float Multiplier = 1f;
            if (ActiveMonster.IsAngry)
            {
                Multiplier = 0.5f;
            }

            float RangedDamage = HitDamage;
            if (HitCharacter.UsesRangeFactor)
            {
                RangedDamage = EmotionEngineFloat.Multiply(RangedDamage, GetRangeMultiplier(Vector3.Distance(Player.Position, HitPosition)));
            }

            bool IsDefenseHalved = HitCharacter.HalvesDefense;
            float DamageValue = Weapon.GetDamageValue(ActiveMonster.Definition, ActiveMonster.ArrayElementRate, RangedDamage, HitSphere.GetDamageRate(Weapon.Definition.Owner),
                Multiplier, IsDefenseHalved);
            int Damage = OwnedWeapon.RoundUpDamage(DamageValue);

            if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.Drain) && Player.HP > 0)
            {
                Player.HP = Math.Min(Player.MaximumHP, Player.HP + OwnedWeapon.GetDrainedHP(DamageValue));
            }

            if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.Critical) && ActiveMonster.Definition.Kind != Monster.MonsterKinds.NoLockOn
                && GameRandom.Next(100) < CriticalChance)
            {
                Damage = ActiveMonster.HP;
            }

            int Element = Weapon.Element;
            if (Damage > 0 && Element >= 0 && HitCharacter.PlaysElementSounds)
            {
                Player.Sounds.Play(DungeonSoundNumbers.FirstElement + Element);
            }

            return Damage;
        }

        /// <summary>
        /// The shots the character's attack fired this tick, from the step's frame or the character's feet, each carrying the hit damage of
        /// its step. Letting go of the flame puts it out; the end of Ungaga's charge bursts his spirits still flying.
        /// </summary>
        private void FirePlayerShots()
        {
            if (Player.IsFlameCut)
            {
                FlameBar.PutOut();
            }

            if (Player.AreShotsEnded)
            {
                foreach (DungeonShotEffect PlayerShotEffect in ListPlayerShotEffect)
                {
                    PlayerShotEffect.EndShots(ListBlast, Player.Sounds);
                }
            }

            int Character = Player.Character.Number;
            foreach (PlayerShotStep ShotStep in Player.ListFiredShotStep)
            {
                Vector3 Start = GetShotStart(ShotStep.SourceFrame);
                int Damage = Player.GetHitDamage(ShotStep.DamageSource, ShotStep.DamageMultiplier * Player.GetChargeRate());
                Damage = Powers.GetAttackDamage(Player, Damage);
                switch (ShotStep.ShotKind)
                {
                    case PlayerShotStep.ShotKinds.Pellet:
                        FirePellets(ShotStep, Start, Damage, Character);
                        break;

                    case PlayerShotStep.ShotKinds.Flame:
                        HoldFlame(ShotStep, Start, Damage, Character);
                        break;

                    default:
                        FireShotEffect(ShotStep, Start, Damage, Character);
                        break;
                }
            }
        }

        /// <summary>
        /// Locked on, a shot whose step aims (a stone, a bullet, Ruby's magic, Osmond's heavy shot) flies at the monster's lock-on point
        /// (target_position).
        /// </summary>
        private bool IsAimingAtLockOn()
        {
            return LockOn.IsLocked && LockOn.Target != null;
        }

        /// <summary>
        /// Pellets (Xiao's stones, Osmond's bullets): along the way the character faces, flat, or at the monster locked on when the step aims;
        /// from the eye camera along the view, at the step's eye speed, from its feet when the step says so. Life, hit and look are the step's.
        /// </summary>
        private void FirePellets(PlayerShotStep ShotStep, Vector3 Start, int Damage, int Character)
        {
            Vector3 Direction = Player.Forward;
            float Speed = ShotStep.Speed;
            if (Player.IsFirstPerson)
            {
                Direction = Player.EyeDirection;
                Start = GetEyeShotStart(ShotStep, Start);
                if (ShotStep.EyeSpeed > 0f)
                {
                    Speed = ShotStep.EyeSpeed;
                }
            }
            else if (ShotStep.IsAimedAtLockOn && IsAimingAtLockOn())
            {
                Direction = LockOn.Target.GetLockOnPosition() - Start;
                if (Direction.LengthSquared() > 0.000001f)
                {
                    Direction.Normalize();
                }
            }

            for (int S = 0; S < ShotStep.ShotCount; ++S)
            {
                DungeonPellet NewPellet = Pellets.GetFreePellet();
                if (NewPellet == null)
                {
                    return;
                }

                NewPellet.IsActive = true;
                NewPellet.Position = Start;
                NewPellet.Velocity = Direction * Speed;
                NewPellet.Damage = Damage;
                NewPellet.Character = Character;
                NewPellet.Flinches = ShotStep.Flinches;
                NewPellet.TicksLeft = ShotStep.PelletLifeTicks;
                NewPellet.HitRadius = ShotStep.PelletHitRadius;
                NewPellet.HitTicks = ShotStep.PelletHitTicks;
                NewPellet.HitsOnMap = ShotStep.PelletHitsMap;
                NewPellet.HitId = GetShotHitId(ShotStep, Character);
                NewPellet.Cell = -1;
                NewPellet.SparkStep = null;
                if (ShotStep.MapSparkTicks > 0)
                {
                    NewPellet.SparkStep = ShotStep;
                }
                if (ShotStep.IsPelletSeen)
                {
                    NewPellet.Cell = Math.Max(0, Player.Weapon.Definition.IconIndex + ShotStep.PelletCellFromWeaponIcon);
                }
            }
        }

        /// <summary>
        /// A flame (Osmond's): lit on its first tick, then held along the way the character faces, flat whatever it locks on, or from the eye
        /// camera along the view.
        /// </summary>
        private void HoldFlame(PlayerShotStep ShotStep, Vector3 Start, int Damage, int Character)
        {
            Vector3 Direction = Player.Forward;
            if (Player.IsFirstPerson)
            {
                Direction = Player.EyeDirection;
                Start = GetEyeShotStart(ShotStep, Start);
            }

            if (Player.IsFlameLighting)
            {
                FlameBar.Light(Start, Direction);
            }

            FlameBar.Hold(Start, Direction, GameRandom);
            FlameBar.Damage = Damage;
            FlameBar.Element = Player.Weapon.Element;
            FlameBar.Character = Character;
            FlameBar.HitId = GetShotHitId(ShotStep, Character);
            FlameBar.Flinches = ShotStep.Flinches;
        }

        /// <summary>
        /// Where a shot leaves from in the eye camera: its frame, or the character's feet raised by the step's eye lift.
        /// </summary>
        private Vector3 GetEyeShotStart(PlayerShotStep ShotStep, Vector3 FrameStart)
        {
            if (ShotStep.EyeStartsAtFeet)
            {
                return Player.Position + new Vector3(0f, ShotStep.EyeLift, 0f);
            }

            return FrameStart;
        }

        /// <summary>
        /// The weapon's element as the shots count it: fire without one.
        /// </summary>
        private int GetShotElement()
        {
            int Element = Player.Weapon.Element;
            if (Element < 0 || Element >= ElementFormCount)
            {
                return 0;
            }

            return Element;
        }

        /// <summary>
        /// The hit id of a shot: the character's number x 10 plus the step's attack number, or the weapon's element for a step that counts it.
        /// </summary>
        private int GetShotHitId(PlayerShotStep ShotStep, int Character)
        {
            int AttackNumber = ShotStep.AttackNumber;
            if (ShotStep.AttackNumberIsElement)
            {
                AttackNumber = GetShotElement();
            }

            return Character * HitIdPerCharacter + AttackNumber;
        }

        /// <summary>
        /// The character's shot effect the step chooses (the first, the weapon's element, the weapon's shot), toward the way the character
        /// faces (an effect of speed 0 stays where it starts), at the monster locked on when the step aims, or along the view from the eye
        /// camera. It waits the step's hit interval between hits.
        /// </summary>
        private void FireShotEffect(PlayerShotStep ShotStep, Vector3 Start, int Damage, int Character)
        {
            if (ListPlayerShotEffect.Count == 0)
            {
                return;
            }

            int EffectIndex = GetShotEffectIndex(ShotStep.EffectChoice);
            Vector3 Target = Start + Player.Forward;
            if (Player.IsFirstPerson)
            {
                Start = GetEyeShotStart(ShotStep, Start);
                Target = Start + Player.EyeDirection;
            }
            else if (ShotStep.IsAimedAtLockOn && IsAimingAtLockOn())
            {
                Target = LockOn.Target.GetLockOnPosition();
            }

            for (int S = 0; S < ShotStep.ShotCount; ++S)
            {
                DungeonShot FiredShot = ListPlayerShotEffect[EffectIndex].Fire(Start, Target, Damage, ShotStep.StartsInFlight);
                if (FiredShot != null)
                {
                    FiredShot.HitWait = ShotStep.HitInterval;
                    FiredShot.Character = Character;
                    FiredShot.HitId = GetShotHitId(ShotStep, Character);
                    FiredShot.Flinches = ShotStep.Flinches;
                    if (S > 0 && ShotStep.RepeatJitter != DungeonShot.NoJitter)
                    {
                        FiredShot.Jitter = ShotStep.RepeatJitter;
                        FiredShot.IsSilent = true;
                    }
                }
            }
        }

        /// <summary>
        /// Which of the character's shot effects a choice takes: the first, the weapon's element, or the weapon's own shot; the first when
        /// the character has no such effect.
        /// </summary>
        private int GetShotEffectIndex(PlayerShotStep.EffectChoices EffectChoice)
        {
            int EffectIndex = 0;
            switch (EffectChoice)
            {
                case PlayerShotStep.EffectChoices.Element:
                    EffectIndex = GetShotElement();
                    break;

                case PlayerShotStep.EffectChoices.WeaponShot:
                    EffectIndex = Player.Weapon.Definition.ShotIndex;
                    break;
            }

            if (EffectIndex < 0 || EffectIndex >= ListPlayerShotEffect.Count)
            {
                EffectIndex = 0;
            }

            return EffectIndex;
        }

        /// <summary>
        /// The effect a charge holds (Ruby's form, Set on her item frame with SetLoop(1) the tick her charge starts) is put out (OffEffect) once
        /// the character no longer holds it. A charge started with every slot taken holds none.
        /// </summary>
        private void UpdateChargeOrb()
        {
            if (ChargeOrb != null && (!ChargeOrb.IsActive || ChargeOrb.LoopPhase == DungeonShot.NoLoop))
            {
                ChargeOrb = null;
            }

            if (ChargeOrb != null && !Player.HasChargeOrb)
            {
                ChargeOrb.IsActive = false;
                ChargeOrb = null;
            }

            if (ChargeOrb == null && Player.IsChargeOrbLighting && Player.HasChargeOrb && ListPlayerShotEffect.Count > 0)
            {
                int EffectIndex = GetShotEffectIndex(Character.ChargeOrbEffectChoice);
                ChargeOrb = ListPlayerShotEffect[EffectIndex].Hold(Character.ChargeOrbFrame, Character.ChargeOrbLoopPhase);
            }
        }

        /// <summary>
        /// Xiao's stones in flight, each its slingshot's cell of basefx01 (set3DCellModel, alpha 128). Osmond's bullets are never drawn, only
        /// their sparks.
        /// </summary>
        private void DrawPellets()
        {
            DrawSparks();

            Texture2D StoneSheet = Interface.StoneSheet;
            if (StoneSheet == null)
            {
                return;
            }

            foreach (DungeonPellet ActivePellet in Pellets.ArrayPellet)
            {
                if (!ActivePellet.IsActive || ActivePellet.Cell < 0)
                {
                    continue;
                }

                Rectangle Source = new Rectangle((ActivePellet.Cell % StoneCellsPerRow) * StoneCellSize, (ActivePellet.Cell / StoneCellsPerRow) * StoneCellSize,
                    StoneCellSize, StoneCellSize);
                if (Source.Bottom > StoneSheet.Height)
                {
                    continue;
                }

                Billboard.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActivePellet.Position, StoneSize, StoneSheet, Source, true, 1f);
            }
        }

        /// <summary>
        /// The sparks where Osmond's bullets met the map (CHIT_MACHINGUN_EFFECT::Draw): the cell of their step's row of basefx00 their ticks
        /// left reach, at their step's size, alpha 128.
        /// </summary>
        private void DrawSparks()
        {
            if (Interface.HitMarkSheet == null)
            {
                return;
            }

            foreach (DungeonSpark ActiveSpark in Pellets.ArraySpark)
            {
                if (!ActiveSpark.IsShown)
                {
                    continue;
                }

                int Texels = ActiveSpark.Look.MapSparkTexels;
                Rectangle Source = new Rectangle(ActiveSpark.GetCell() * Texels, ActiveSpark.Look.MapSparkV, Texels, Texels);
                Billboard.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveSpark.Position, ActiveSpark.Look.MapSparkSize, Interface.HitMarkSheet,
                    Source, true, 1f);
            }
        }

        /// <summary>
        /// Osmond's flame: each particle seen, its element's cell of c05w_h, as large as its size, as bright as its opacity over 128.
        /// </summary>
        private void DrawFlameBar()
        {
            Texture2D FlameSheet = Interface.FlameSheet;
            if (FlameSheet == null)
            {
                return;
            }

            int Form = FlameBar.Element;
            if (Form < 0 || Form >= ElementFormCount)
            {
                Form = ElementFormCount;
            }

            Point Cell = ArrayFlameCell[Form];
            Rectangle Source = new Rectangle(Cell.X * FlameCellSize, Cell.Y * FlameCellSize, FlameCellSize, FlameCellSize);
            for (int P = 0; P < DungeonFlameBar.ParticleCount; ++P)
            {
                if (FlameBar.ArrayIsShown[P])
                {
                    Billboard.Draw(GraphicsDevice, Camera.View, Camera.Projection, FlameBar.ArrayPosition[P], FlameBar.ArraySize[P], FlameSheet, Source,
                        true, FlameBar.ArrayOpacity[P] / SpriteAlphaScale);
                }
            }
        }

        /// <summary>
        /// Where a shot of the character leaves: a frame of its model or of its weapon, as posed now, or its feet without a frame.
        /// </summary>
        private Vector3 GetShotStart(string SourceFrame)
        {
            if (SourceFrame.Length == 0)
            {
                return Player.Position;
            }

            Matrix HandFrameWorld;
            if (TryGetHandFrameWorld(SourceFrame, out HandFrameWorld))
            {
                return HandFrameWorld.Translation;
            }

            Player.PoseModel(PlayerModel);
            if (PlayerModel.HasNode(SourceFrame))
            {
                return Vector3.Transform(Vector3.Zero, PlayerModel.GetNodeMatrix(SourceFrame) * Player.World);
            }

            CharacterModel WeaponModel = GetHeldWeaponModel();
            if (WeaponModel != null && WeaponModel.HasNode(SourceFrame))
            {
                WeaponModel.Pose(0, 0f, false);
                return Vector3.Transform(Vector3.Zero, WeaponModel.GetNodeMatrix(SourceFrame) * GetHeldWeaponWorld());
            }

            return Player.Position;
        }

        /// <summary>
        /// Where a frame of the character's model is in the world, as GetShotStart finds it: the character's own place without that frame.
        /// </summary>
        private Matrix GetFrameWorld(string SourceFrame)
        {
            Matrix HandFrameWorld;
            if (TryGetHandFrameWorld(SourceFrame, out HandFrameWorld))
            {
                return HandFrameWorld;
            }

            Player.PoseModel(PlayerModel);
            if (PlayerModel.HasNode(SourceFrame))
            {
                return PlayerModel.GetNodeMatrix(SourceFrame) * Player.World;
            }

            return Player.World;
        }

        /// <summary>
        /// In the eye camera a character acting by its hand finds a frame on its hand model, posed by the motion where the hand stands, then on
        /// the weapon it holds in that hand (EquipWeaponFrame held out), posed by the same motion. False to look on the body.
        /// </summary>
        private bool TryGetHandFrameWorld(string SourceFrame, out Matrix FrameWorld)
        {
            FrameWorld = Matrix.Identity;
            if (!Player.IsUsingHand || PlayerHandModel == null)
            {
                return false;
            }

            Matrix HandWorld = Player.HandWorld;
            Player.PoseModel(PlayerHandModel);
            if (PlayerHandModel.HasNode(SourceFrame))
            {
                FrameWorld = PlayerHandModel.GetNodeMatrix(SourceFrame) * HandWorld;
                return true;
            }

            CharacterModel WeaponModel = GetHandWeaponModel();
            if (WeaponModel != null && WeaponModel.HasNode(SourceFrame))
            {
                Player.PoseModel(WeaponModel);
                FrameWorld = WeaponModel.GetNodeMatrix(SourceFrame) * GetHandWeaponWorld();
                return true;
            }

            return false;
        }

        /// <summary>
        /// The weapon the hand model holds in the eye camera, or null when the character keeps it on its body.
        /// </summary>
        private CharacterModel GetHandWeaponModel()
        {
            string HandWeaponFrame = Player.Character.HandWeaponFrame;
            if (HandWeaponFrame.Length == 0 || !PlayerHandModel.HasNode(HandWeaponFrame))
            {
                return null;
            }

            return GetHeldWeaponModel();
        }

        /// <summary>
        /// The weapon at the hand model's weapon frame, the hand posed as now.
        /// </summary>
        private Matrix GetHandWeaponWorld()
        {
            return PlayerHandModel.GetNodeMatrix(Player.Character.HandWeaponFrame) * Player.HandWorld;
        }

        /// <summary>
        /// CharaHand.Draw in the eye camera: the hand of a character that shows it, then the weapon it holds (NowWeapon), both stepped through
        /// the body's motion by their own keys and lit as the character.
        /// </summary>
        private void DrawHand(DungeonLighting FloorLighting, Vector3 Ambient, float Opacity)
        {
            if (!Player.IsUsingHand || !Player.Character.IsHandSeen || PlayerHandModel == null)
            {
                return;
            }

            Matrix HandWorld = Player.HandWorld;
            Player.PoseModel(PlayerHandModel);
            PlayerHandModel.SetLighting(FloorLighting, Ambient, HandWorld);
            PlayerHandModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, HandWorld, Opacity);

            CharacterModel WeaponModel = GetHandWeaponModel();
            if (WeaponModel == null)
            {
                return;
            }

            Player.PoseModel(WeaponModel);
            Matrix WeaponWorld = GetHandWeaponWorld();
            WeaponModel.SetLighting(FloorLighting, Ambient, WeaponWorld);
            WeaponModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, WeaponWorld, Opacity);
            WeaponModel.SetUnlit();
        }

        /// <summary>
        /// CheckDmg for the hits of the player's shots: each monster in turn takes the first hit one of its body spheres live at this key frame
        /// reaches, which ends that hit. A guarding monster blocks a hit and leaves it to the others. A hit nobody took fades after two ticks.
        /// A hit of a monster's shot is passed over: by its shooter, and by the others after a roll that may anger them (SE_POWER_UP), each tick
        /// it reaches them. A hit of the party's still live then sets off the hit place it reaches (CheckCollisionDataHit), with its attack
        /// number: Ruby's shot carries its element, which her doors compare with the one they wait for.
        /// </summary>
        private void UpdateShotHits()
        {
            foreach (DungeonMonster ActiveMonster in ViewLevel.ListAwakeMonster)
            {
                if (ListShotHit.Count == 0)
                {
                    break;
                }

                if (!ActiveMonster.CanBeHitByItem())
                {
                    continue;
                }

                ActiveMonster.PoseModel();
                for (int H = 0; H < ListShotHit.Count; ++H)
                {
                    MonsterSphere HitSphere = ActiveMonster.GetHitBodySphere(ListShotHit[H].Position, ListShotHit[H].Radius);
                    if (HitSphere == null)
                    {
                        continue;
                    }

                    DungeonMonster Shooter = ListShotHit[H].Shooter;
                    if (Shooter != null)
                    {
                        if (Shooter != ActiveMonster && ActiveMonster.ReceiveMonsterShotHit(ListShotHit[H].HitFlags, (float)(100.0 * GameRandom.NextDouble())))
                        {
                            Player.Sounds.Play(DungeonSoundNumbers.PowerUp);
                        }

                        continue;
                    }

                    if (ActiveMonster.IsGuarding())
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.HitBlocked);
                        break;
                    }

                    HitMonster(ActiveMonster, ListShotHit[H], HitSphere);
                    ListShotHit.RemoveAt(H);
                    break;
                }
            }

            foreach (DungeonShotHit ActiveHit in ListShotHit)
            {
                if (ActiveHit.Shooter == null)
                {
                    HitMarkers(ActiveHit.Position, ActiveHit.Character, ActiveHit.HitId % HitIdPerCharacter);
                }
            }

            for (int H = ListShotHit.Count - 1; H >= 0; --H)
            {
                --ListShotHit[H].TicksLeft;
                if (ListShotHit[H].TicksLeft <= 0)
                {
                    ListShotHit.RemoveAt(H);
                }
            }
        }

        /// <summary>
        /// A weapon worn to nothing breaks, unless Auto Repair Powder waits in a quick-use slot: it repairs the weapon fully instead.
        /// </summary>
        private void WearWeapon(float Amount, int Hardness)
        {
            bool WasWornOut = Player.Weapon.IsWornOut;
            if (!Player.Weapon.Wear(Amount, Hardness))
            {
                return;
            }

            int AutoRepairSlot = Pack.FindQuickSlot(Item.SpecialEffects.AutoRepairWeapon);
            if (AutoRepairSlot >= 0)
            {
                string AutoRepairName = Pack.ArrayQuickSlot[AutoRepairSlot].Definition.Name;
                Pack.SpendQuickSlot(AutoRepairSlot);
                Player.Weapon.WHP = Player.Weapon.MaximumWHP;
                Player.Sounds.Play(DungeonSoundNumbers.WeaponRepair);
                ShowMessage(AutoRepairName + " used.");
                return;
            }

            if (Options.IsOn(BrightSkyOptions.Rows.LastingWeapons))
            {
                Player.Weapon.WHP = 0f;
                if (!WasWornOut)
                {
                    Player.Weapon.LoseAbs(Player.Weapon.Abs * WornOutAbsShare);
                    Player.Sounds.Play(DungeonSoundNumbers.WeaponBreak);
                    ShowMessage(Player.Weapon.Name + " is worn out: repair it.");
                }

                return;
            }

            Player.Sounds.Play(DungeonSoundNumbers.WeaponBreak);
            ShowMessage(Player.Weapon.Name + " broke!");
            OwnedWeapon BrokenCopy = new OwnedWeapon(BrokenWeapon, true);
            BrokenCopy.CheckElement(Player.Character.NeedsWeaponElement(BrokenWeapon));
            GetWeaponStock(Player.Weapon.Definition.Owner).Replace(Player.Weapon, BrokenCopy);
            Player.Weapon = BrokenCopy;
        }

        /// <summary>
        /// Once a defeated monster's script has finished with it: the weapon that defeated it gains its ABS, or loses as much in a zone without
        /// weapon change; a Thirst weapon gives back water, and the monster leaves its drop.
        /// </summary>
        private void RewardDefeat(DungeonMonster DefeatedMonster)
        {
            OwnedWeapon Weapon = Player.Weapon;

            if (DefeatedMonster.IsKilledByWeapon)
            {
                int Abs = DefeatedMonster.Definition.Abs;
                if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.AbsUp))
                {
                    Abs = (int)(Abs * AbsUpMultiplier);
                }

                if (DefeatedMonster.Champion != null)
                {
                    Abs *= DungeonChampion.AbsRate;
                }

                if (LimitZone == DungeonLimitZone.LimitZones.NoWeaponChange)
                {
                    Weapon.LoseAbs(Abs);
                }
                else
                {
                    Weapon.GainAbs(Abs);
                }

                if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.Thirst))
                {
                    Player.Drink(ThirstKillWater);
                }

                Powers.DefeatMonster(Player, DefeatedMonster);
                TakePowerGifts();
            }

            ListDungeonRecord[DungeonIndex].AddKill(FloorNumber);
            if (Options.IsOn(BrightSkyOptions.Rows.VillagerQuests))
            {
                string QuestMessage = Quests.CountMonster(DungeonIndex, FloorSetup, DefeatedMonster.Definition);
                if (QuestMessage.Length > 0)
                {
                    ShowMessage(QuestMessage);
                }
            }

            DungeonDrop.AddDrops(DefeatedMonster, Weapon, ListAttachment, OnlyUncreditedKillsDropAttachments, GameRandom, ListDrop);
            if (DefeatedMonster.HeldKeyName.Length > 0)
            {
                ListDroppedGateKeyName.Add(DefeatedMonster.HeldKeyName);
            }
        }

        /// <summary>
        /// The boss asks for the dungeon script's defeat program instead of dying: the game plays its cutscene there and the dungeon is cleared.
        /// Bright Sky has no cutscene, so the boss leaves at once. The fight's music fades out over 60 ticks and the floors' music comes back,
        /// as the script's FADE_OUT(60) then LOAD_BGM(100) and PLAY_BGM(0) do (read from the event script, whose programs were not followed).
        /// </summary>
        private void ClearDungeon(DungeonMonster BossMonster)
        {
            IsDungeonCleared = true;
            foreach (string DefeatHiddenName in FloorSetup.GetActiveBossFloor().ListDefeatHiddenObjectName)
            {
                Floor.SetObjectShown(DefeatHiddenName, false);
            }

            ShowMessage(BossMonster.Definition.Name + " is defeated. The dungeon is cleared.");

            // The Ice Queen's defeat plays the dungeon script's program (510: her cutscene, then the church's scene on map 45).
            if (FloorSetup.GetActiveBossFloor().IsDefeatProgramRun && EventScript.HasProgram(FloorSetup.GetActiveBossFloor().DefeatEvent))
            {
                StartProgramEvent(FloorSetup.GetActiveBossFloor().DefeatEvent, DungeonEventScript.BoxActionMode, false);
            }
            Music.FadeTo(FloorSetup.MusicSet, DefeatMusicFadeTicks);
        }

        /// <summary>
        /// Script functions Bright Sky does not run and scripts the machine had to stop, listed once each on the HUD.
        /// </summary>
        private void AddScriptWarnings(DungeonMonster ActiveMonster)
        {
            foreach (int UnknownFunction in ActiveMonster.ListUnknownScriptFunction)
            {
                AddScriptWarning(ActiveMonster.Definition.ScriptPath + " calls external function " + UnknownFunction);
            }

            if (ActiveMonster.ScriptMachine.RuntimeError.Length > 0)
            {
                AddScriptWarning(ActiveMonster.Definition.ScriptPath + " stopped: " + ActiveMonster.ScriptMachine.RuntimeError);
            }
        }

        private void AddScriptWarning(string Warning)
        {
            if (!ListScriptWarning.Contains(Warning))
            {
                ListScriptWarning.Add(Warning);
            }
        }

        /// <summary>
        /// CRandomItem::CheckPosition, then Step: a drop Toan steps on is taken when it has stopped rising and there is room for it. A refused drop
        /// stays on the floor and says so once; it is not offered again until Toan has gone 8.5 away from it. Taken money hops before it goes.
        /// </summary>
        private void TakeDrops()
        {
            for (int D = ListDrop.Count - 1; D >= 0; --D)
            {
                DungeonDrop ActiveDrop = ListDrop[D];
                if (ActiveDrop.State != DungeonDrop.DropStates.Waiting)
                {
                    continue;
                }

                float Distance = Vector3.Distance(ActiveDrop.Position + new Vector3(0f, DungeonDrop.PickUpHeight, 0f), Player.Position);
                if (ActiveDrop == RefusedDrop && Distance >= DungeonDrop.RefusedDistance)
                {
                    RefusedDrop = null;
                }

                if (Distance > DungeonDrop.PickUpRadius || ActiveDrop == RefusedDrop)
                {
                    continue;
                }

                if (!PickUp(ActiveDrop))
                {
                    continue;
                }

                if (ActiveDrop.Kind == DungeonDrop.DropKinds.Money)
                {
                    ActiveDrop.State = DungeonDrop.DropStates.Taken;
                }
                else
                {
                    ListDrop.RemoveAt(D);
                }
            }
        }

        /// <summary>
        /// What fell rises, lands and goes away.
        /// </summary>
        private void StepDrops()
        {
            for (int D = ListDrop.Count - 1; D >= 0; --D)
            {
                DungeonDrop ActiveDrop = ListDrop[D];
                if (ActiveDrop.Step())
                {
                    if (ActiveDrop.Kind == DungeonDrop.DropKinds.Money)
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.DropMoneyLanded);
                    }
                    else
                    {
                        Player.Sounds.Play(DungeonSoundNumbers.DropItemLanded);
                    }
                }

                if (ActiveDrop.IsGone)
                {
                    ListDrop.RemoveAt(D);
                }
            }
        }

        /// <summary>
        /// Items go into the pack and attachments into the attachment bag. A rare item can be an attachment; one that is neither is only announced.
        /// </summary>
        private bool PickUp(DungeonDrop ActiveDrop)
        {
            switch (ActiveDrop.Kind)
            {
                case DungeonDrop.DropKinds.Money:
                    Player.Money += ActiveDrop.Money;
                    Player.HitValues.Add(ActiveDrop.Position, ActiveDrop.Money, DungeonHitValue.HitValueKinds.Gold, false);
                    break;

                case DungeonDrop.DropKinds.Key:
                    // The key's scene takes the player over: it waits until they are free.
                    if (Player.State != DungeonPlayer.PlayerStates.Free || EventScript.IsRunning)
                    {
                        return false;
                    }

                    if (!Pack.CanTakeItem())
                    {
                        RefuseDrop(ActiveDrop, "The bag is full.");
                        return false;
                    }

                    StartKeyScene(Dungeon.GetScriptItem(FloorSetup.GetGateKeyItem(ActiveDrop.Name)));
                    return true;

                case DungeonDrop.DropKinds.Item:
                    Item DroppedItem;
                    if (DicItemByName.TryGetValue(ActiveDrop.ItemName, out DroppedItem))
                    {
                        if (!Pack.CanTakeItem())
                        {
                            RefuseDrop(ActiveDrop, "The bag is full.");
                            return false;
                        }

                        Pack.AddItem(OwnedItem.CreateFresh(DroppedItem, GameRandom));
                        break;
                    }

                    Attachment DroppedAttachment = FindAttachment(ActiveDrop.ItemName);
                    if (DroppedAttachment != null)
                    {
                        return PickUpAttachment(ActiveDrop, DroppedAttachment);
                    }
                    break;

                case DungeonDrop.DropKinds.Attachment:
                    return PickUpAttachment(ActiveDrop, ActiveDrop.DroppedAttachment);

                case DungeonDrop.DropKinds.Treasure:
                    string Refusal = GetBoxRefusal(ActiveDrop.Treasure);
                    if (Refusal.Length > 0)
                    {
                        RefuseDrop(ActiveDrop, Refusal);
                        return false;
                    }

                    GiveBoxItem(ActiveDrop.Treasure);
                    Player.Sounds.Play(DungeonSoundNumbers.ItemGet);
                    ShowMessage(GetAcquiredMessage(ActiveDrop.Treasure));
                    return true;
            }

            Player.Sounds.Play(DungeonSoundNumbers.ItemGet);
            ShowMessage("Got " + ActiveDrop.Name + ".");
            return true;
        }

        private bool PickUpAttachment(DungeonDrop ActiveDrop, Attachment DroppedAttachment)
        {
            if (!Pack.CanTakeAttachment())
            {
                RefuseDrop(ActiveDrop, "The attachment bag is full.");
                return false;
            }

            AddFoundAttachment(DroppedAttachment);
            Player.Sounds.Play(DungeonSoundNumbers.ItemGet);
            ShowMessage("Got " + DroppedAttachment.Name + ".");
            return true;
        }

        private void RefuseDrop(DungeonDrop ActiveDrop, string RefusalMessage)
        {
            if (ActiveDrop != RefusedDrop)
            {
                RefusedDrop = ActiveDrop;
                ShowMessage(RefusalMessage);
            }
        }

        private Attachment FindAttachment(string AttachmentName)
        {
            foreach (Attachment ActiveAttachment in ListAttachment)
            {
                if (ActiveAttachment.Name == AttachmentName)
                {
                    return ActiveAttachment;
                }
            }

            return null;
        }

        /// <summary>
        /// On the boss floor, a player who falls too low is hurt and put back on the map, facing the way the floor starts.
        /// The game fades out and plays a short scene first.
        /// </summary>
        private void UpdateFall()
        {
            DungeonBossFloor BossFloor = FloorSetup.GetActiveBossFloor();
            if (!BossFloor.HasFallRule || FloorNumber != FloorSetup.BossFloorNumber || Player.Position.Y > BossFloor.FallHeight)
            {
                return;
            }

            Player.TakeDamage(BossFloor.FallDamage);
            Player.StartFlash(DungeonPlayer.FallFlashTicks, DungeonPlayer.HurtFlashColor);
            Player.Position = BossFloor.FallReturnPosition;
            Player.Facing = 0f;
            Player.ResetMovePower();
            Camera.Reset(Player.Position, Player.Facing);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Viewport ScreenView = GraphicsDevice.Viewport;
            if (ListSeat.Count < SeatCount)
            {
                if (Camera != null)
                {
                    Camera.SetAspectRatio(ScreenView.AspectRatio);
                }

                DrawSeat(g);
                DrawWaitingPlayer(g);
                return;
            }

            g.End();
            RenderTargetBinding[] ArrayBinding = GraphicsDevice.GetRenderTargets();
            Matrix ScreenScale = g.Scale;
            int SeatWidth = (ScreenView.Width - SeatBorderWidth) / SeatCount;
            g.Scale = Matrix.CreateScale(SeatWidth / (float)BrightSkyInterface.ScreenWidth, ScreenView.Height / (float)BrightSkyInterface.ScreenHeight, 1f);
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                ArraySeatTarget[S] = PrepareSeatTarget(ArraySeatTarget[S], SeatWidth, ScreenView.Height);
                SelectSeat(ListSeat[S]);
                Camera.SetAspectRatio(SeatWidth / (float)ScreenView.Height);
                GraphicsDevice.SetRenderTarget(ArraySeatTarget[S]);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                DrawSeat(g);
                DrawFallenPlayer(g);
                g.End();
            }

            SelectSeat(ListSeat[0]);
            GraphicsDevice.SetRenderTargets(ArrayBinding);
            GraphicsDevice.Viewport = ScreenView;
            GraphicsDevice.Clear(Color.Black);
            g.Scale = Matrix.Identity;
            g.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                g.Draw(ArraySeatTarget[S], new Vector2(S * (SeatWidth + SeatBorderWidth), 0f), Color.White);
            }

            g.End();
            g.Scale = ScreenScale;
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }

        private RenderTarget2D PrepareSeatTarget(RenderTarget2D OldTarget, int Width, int Height)
        {
            if (OldTarget != null)
            {
                if (OldTarget.Width == Width && OldTarget.Height == Height)
                {
                    return OldTarget;
                }

                OldTarget.Dispose();
            }

            return new RenderTarget2D(GraphicsDevice, Width, Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0, RenderTargetUsage.PreserveContents);
        }

        /// <summary>
        /// Why the second player has no half yet, while nothing else fills the screen.
        /// </summary>
        private void DrawWaitingPlayer(CustomSpriteBatch g)
        {
            if (!IsSecondPlayerIn || Player == null || Story != null || Title != null || EntranceMenu.IsOpen || IsMenuOpen() || AllyNaming.IsOpen || IsSceneShown(ListSeat[0])
                || IsEscaping || IsExitFading || GeoramaEdit.IsOpen || Fishing.IsActive)
            {
                return;
            }

            string WaitingText = "Player 2 waits.";
            if (!ListSeat[0].IsFirst)
            {
                WaitingText = "Player 1 waits.";
            }

            DrawSeatText(g, WaitingText, WaitingTextY);
        }

        private void DrawSeatText(CustomSpriteBatch g, string Text, int Y)
        {
            int Width = Interface.Font.MeasureWidth(Text, GaijiFont.NameStyle);
            Interface.DrawText(g, Text, (BrightSkyInterface.ScreenWidth - Width) / 2, Y, GaijiFont.NameStyle, BrightSkyInterface.FullIntensity);
        }

        /// <summary>
        /// Over each half, how to help the player who fell and how far the help is.
        /// </summary>
        private void DrawFallenPlayer(CustomSpriteBatch g)
        {
            if (IsMenuOpen())
            {
                return;
            }

            foreach (DungeonSeat Seat in ListSeat)
            {
                if (Seat.Player.HP > 0 || !Seat.Player.IsKnockedOutMotionDone)
                {
                    continue;
                }

                string FallenText = "Your partner can help you up.";
                if (Seat != ActiveSeat)
                {
                    FallenText = "Stay by your partner to help.";
                }

                DrawSeatText(g, FallenText, RescueTextY);
                int GaugeX = (BrightSkyInterface.ScreenWidth - RescueGaugeWidth) / 2;
                int GaugeY = RescueTextY + GaijiFont.NameStyle.CharHeight + RescueGaugeHeight;
                Interface.FillBox(g, GaugeX, GaugeY, RescueGaugeWidth, RescueGaugeHeight, Color.Black * 0.6f);
                Interface.FillBox(g, GaugeX + 1, GaugeY + 1, (int)((RescueGaugeWidth - 2) * Seat.RescueRate), RescueGaugeHeight - 2, Color.LightSkyBlue);
            }
        }

        /// <summary>
        /// The players in the place of the one who looks, that one first.
        /// </summary>
        private List<DungeonSeat> GetSeatsInView()
        {
            List<DungeonSeat> ListViewedSeat = new List<DungeonSeat>();
            ListViewedSeat.Add(ActiveSeat);
            foreach (DungeonSeat Seat in ListSeat)
            {
                if (Seat != ActiveSeat && Seat.Place == ActiveSeat.Place)
                {
                    ListViewedSeat.Add(Seat);
                }
            }

            return ListViewedSeat;
        }

        /// <summary>
        /// What the active player sees, on the whole screen or in its half.
        /// </summary>
        private void DrawSeat(CustomSpriteBatch g)
        {
            if (ListLoadError.Count > 0 || Player == null)
            {
                DrawLoadErrors(g);
                return;
            }

            if (Story != null)
            {
                g.End();
                Story.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (Title != null)
            {
                g.End();
                if (Attract != null)
                {
                    Attract.Draw(g);
                    g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                    return;
                }

                Title.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                LoadBoard.Draw(g);
                OptionPage.Draw(g);
                OptionPage.DrawTitleHelp(g, ArrayEditMenuMessage);
                return;
            }

            if (EntranceMenu.IsOpen)
            {
                g.End();
                GraphicsDevice.Clear(Color.Black);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                EntranceMenu.Draw(g);
                LoadBoard.Draw(g);
                return;
            }

            // The board just left: the screen goes away before anything was entered.
            if (Floor == null)
            {
                return;
            }

            g.End();
            if (Talk.IsOpen)
            {
                Talk.Bubble.Render(GraphicsDevice, Interface.BalloonPaperSheet);
            }

            EventScript.RenderMessage(GraphicsDevice, Interface.BalloonPaperSheet);
            if (ActiveShop != null && ActiveShop.IsOpen)
            {
                ActiveShop.RenderBubble(GraphicsDevice);
            }

            Camera.SetNearPlane(GetNearPlane());
            DungeonSeat ViewingSeat = ActiveSeat;
            ViewCamera = Camera;
            FireEffect.CreateFlame(GraphicsDevice);
            HeatShimmer.BeginScene(GraphicsDevice);
            if (IsPictureHidden())
            {
                GraphicsDevice.Clear(Color.Black);
            }
            else if (EditedScene.IsPlaying)
            {
                // The scene draws the world with its camera, then its own characters over the depth the world left.
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                EditedScene.Draw(g);
                g.End();
            }
            else
            {
                DrawWorld(g);
            }

            ViewCamera = null;
            SelectSeat(ViewingSeat);
            HeatShimmer.EndScene(GraphicsDevice);
            DrawInterface(g);
        }

        /// <summary>
        /// BtAllDrawFlag: the running program hides everything but the fade.
        /// </summary>
        private bool IsPictureHidden()
        {
            return EventScript.IsRunning && EventScript.IsPictureHidden && !EditedScene.IsPlaying;
        }

        /// <summary>
        /// The depth nearer than which nothing is drawn, which the game sets on the floors, in the towns and from the character's eyes there.
        /// </summary>
        private float GetNearPlane()
        {
            if (SceneMap == null)
            {
                return DungeonCamera.NearPlane;
            }

            if (Player.IsFirstPerson && !EventScript.IsRunning && !EditedScene.IsPlaying)
            {
                return DungeonCamera.TownEyeNearPlane;
            }

            return DungeonCamera.TownNearPlane;
        }

        /// <summary>
        /// The map and what stands on it, seen by the camera, into the target the device draws into.
        /// </summary>
        private void DrawWorld(CustomSpriteBatch g)
        {
            // _DRAW_BACK: a scene can leave the map out and clear the screen with a colour of its own, as the white before the Ice Queen.
            bool IsMapHidden = IsSceneMapHidden();
            Color BackgroundColor = Floor.PartSet.BackgroundColor;
            if (IsMapHidden && EventScript.HasBackgroundColor && !EditedScene.IsPlaying)
            {
                BackgroundColor = EventScript.BackgroundColor;
            }

            // ED_MODE_GEORAMA: the building mode has its own scenery, on black, with no sky nor sun and the fog ten times farther.
            Floor.IsEditView = Floor.Georama != null && GeoramaEdit.IsOpen && !EventScript.IsRunning;
            Floor.PartSet.FogDepthScale = 1f;
            if (Floor.IsEditView)
            {
                BackgroundColor = Color.Black;
                Floor.PartSet.FogDepthScale = DungeonPartSet.EditFogDepthScale;
            }

            GraphicsDevice.Clear(BackgroundColor);
            GraphicsDevice.BlendState = BlendState.AlphaBlend;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            // EdDrawSky: a town's sky around the camera, before the map.
            if (Floor.Sky != null && !IsMapHidden && !Floor.IsEditView)
            {
                Floor.Sky.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Matrix.Invert(Camera.View).Translation);
                GraphicsDevice.RasterizerState = RasterizerState.CullNone;
                GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            }

            // DrawBGModel: the map's background models (the Moon Sea's sky, stars and land) around the camera, unfogged, before the map.
            if (!IsMapHidden)
            {
                Floor.DrawBackground(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Matrix.Invert(Camera.View).Translation);
                GraphicsDevice.RasterizerState = RasterizerState.CullNone;
                GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
            }

            // The floor's FOG fogs its parts, the boxes, the event characters, the monsters, Toan and his weapon (fog_enable in TEIGIAnalyz,
            // LoadChara2, the monster and NPC loads); the shots and the effects are loaded without it.
            Floor.PartSet.ApplyFog(ModelEffect, true);
            // DrawMapCalc around what the camera looks at: a script's camera, such as the tram's in its tunnel, takes the parts with it.
            Vector3 MapViewCenter = Camera.Target;
            if (EditedScene.IsPlaying)
            {
                MapViewCenter = EditedScene.CameraLookAt;
            }
            else if (EventScript.IsRunning && EventScript.HasCamera)
            {
                MapViewCenter = EventScript.CameraLookAt;
            }

            // An event's end lets every georama part be drawn again (clip_plane[3] = -1); then the town leaves out its far grids while it is
            // walked (EditAreaClip), none while it is built.
            if (Floor.Georama != null)
            {
                GeoramaPlacedPart FocusPart = null;
                if (GeoramaEdit.IsOpen && (EditMenu == null || !EditMenu.IsOpen))
                {
                    FocusPart = GeoramaEdit.GetFocusPart(Floor.Georama);
                }

                Floor.SelectDetail(Camera.View);
                Floor.SetLighting(GetDrawnLighting(), FocusPart);
                if (GeoramaEdit.IsOpen)
                {
                    Floor.Georama.ClearAreaClip();
                }
                else
                {
                    if (!EventScript.IsRunning)
                    {
                        Floor.Georama.ClipDistance = GeoramaGround.NoClip;
                    }

                    Floor.Georama.ClipAreas(Matrix.Invert(Camera.View).Translation, MapViewCenter, new BoundingFrustum(Camera.View * Camera.Projection));
                }
            }
            else
            {
                Floor.SetLighting(GetDrawnLighting(), null);
            }

            if (!IsMapHidden)
            {
                Floor.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, MapViewCenter);
                Fishing.DrawUnderWater(LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
                Floor.DrawGeoramaWater(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, false);
                // DrawWaterSurface: a town's water over its map and under its characters, showing the picture drawn so far.
                if (Floor.ListWaterSurface.Count > 0)
                {
                    foreach (DungeonWaterSurface ActiveWater in Floor.ListWaterSurface)
                    {
                        ActiveWater.IsHiddenByScene = EditedScene.IsWaterHidden(ActiveWater.SurfaceIndex);
                    }

                    Matrix Eye = Matrix.Invert(Camera.View);
                    Floor.DrawWater(GraphicsDevice, Camera.View, Camera.Projection, Eye.Translation, Eye.Forward, HeatShimmer.CopyScene(GraphicsDevice));
                }

                Floor.DrawGeoramaWater(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, true);
                // EdDrawDOF: the map and its water are blurred past their distances, before the characters. Walking in town, FARSIDE SOFT FOCUS
                // decides; the scenes always have it.
                if (SceneMap != null && !IsInInterior() && Floor.PartSet.DepthOfField.IsDrawn
                    && (IsSceneFilmed() || Options.IsOn(BrightSkyOptions.Rows.FarsideSoftFocus)) && !EditedScene.IsDepthBlurHidden)
                {
                    DepthBlur.Draw(GraphicsDevice, HeatShimmer.CopyScene(GraphicsDevice), Camera.Projection, Floor.PartSet.DepthOfField);
                }

                Fishing.DrawAboveWater(LastGameTime, ModelEffect, Billboard, Camera.View, Camera.Projection, GetDrawnLighting());

                DrawGeorama();
            }

            DrawBackSprites(g);
            if (BoxScene.HidesBoxes)
            {
                BoxScene.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Floor.PartSet.Lighting);
            }
            else
            {
                Boxes.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Floor.PartSet.Lighting, Player.Position);
            }

            // While an Atla is taken only its effect is drawn (DrawAtraBoll waits for atraGetStatus to clear).
            if (AtlaScene.IsPlaying)
            {
                AtlaScene.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection);
            }
            else
            {
                AtlaBalls.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, AtlaBallModel, Floor.PartSet.Lighting, Player.Position);
            }

            TrapCircles.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Player.Position);

            // The shadows fall on the map alone: the characters are drawn over them, but those a town's program puts before.
            if (!EditedScene.IsPlaying)
            {
                EventScript.DrawBeforeShadows(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
            }

            DrawShadows();
            if (EditedScene.IsPlaying)
            {
                foreach (EditedSceneCharacter LentCharacter in EditedScene.LentCharacters)
                {
                    LentCharacter.Character.PrepareTextures(GraphicsDevice);
                    LentCharacter.Character.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
                }
            }
            else
            {
                EventScript.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GetDrawnLighting());
            }

            DrawAngler();
            DrawMapNpcs();
            DrawVillagers();
            if (!EditedScene.IsPlaying)
            {
                DrawStandInWeapon();
            }

            bool IsSceneHiding = IsSceneHidingMonsters;
            foreach (DungeonMonster ActiveMonster in ViewLevel.ListShownMonster)
            {
                if (IsSceneHiding)
                {
                    break;
                }

                if (!IsMonsterInView(ActiveMonster))
                {
                    continue;
                }

                // Monsters of a kind share their model: each is lit with its own ambient light (PalletSet) and facing.
                ActiveMonster.PoseModel();
                if (ActiveMonster.BeeSwarm != null)
                {
                    DrawBeeSwarm(ActiveMonster.BeeSwarm, ActiveMonster.Model, ActiveMonster.World);
                    continue;
                }

                ActiveMonster.Model.SetLighting(Floor.PartSet.Lighting, ActiveMonster.GetAmbient(Floor.PartSet.Lighting.Ambient), ActiveMonster.World);
                if (ActiveMonster.Textures != null && ActiveMonster.Textures.DicTexture.Count > 0)
                {
                    ActiveMonster.Model.SetMaterialTextures(ActiveMonster.Textures.DicTexture);
                }

                ActiveMonster.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, ActiveMonster.World, ActiveMonster.Opacity);
                ActiveMonster.Model.SetMaterialTextures(null);

                // What it carries hangs from its root frame, so it is drawn where the monster stands, lit and faded as the monster.
                foreach (DungeonMonsterAttachment ActiveAttachment in ActiveMonster.ListAttachment)
                {
                    ActiveMonster.PoseAttachment(ActiveAttachment);
                    ActiveAttachment.Model.SetLighting(Floor.PartSet.Lighting, ActiveMonster.GetAmbient(Floor.PartSet.Lighting.Ambient), ActiveMonster.World);
                    ActiveAttachment.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, ActiveMonster.World,
                        ActiveMonster.Opacity);
                }
            }

            if (!IsSceneHiding)
            {
                Floor.PartSet.ApplyFog(ModelEffect, false);
                DrawShots();
                Floor.PartSet.ApplyFog(ModelEffect, true);
            }

            DungeonSeat ViewingSeat = ActiveSeat;
            List<DungeonSeat> ListViewedSeat = GetSeatsInView();
            DungeonLighting FloorLighting = GetDrawnLighting();
            if (AtlaScene.IsPlaying)
            {
                FloorLighting = AtlaScene.GetPlayerLighting(FloorLighting, Player.Position);
            }

            foreach (DungeonSeat ViewedSeat in ListViewedSeat)
            {
                SelectSeat(ViewedSeat);
                DrawPlayer(ViewedSeat == ViewingSeat);
            }

            SelectSeat(ViewingSeat);
            if (!IsMapHidden)
            {
                DrawMapShadows();
            }

            Floor.PartSet.ApplyFog(ModelEffect, false);

            if (!IsSceneHiding)
            {
                DrawMonsterCursors(FloorLighting);
            }

            DrawEventMarker(FloorLighting);
            DrawTownBoxes(FloorLighting);
            DrawVillagerMarks(FloorLighting);
            if (!IsSceneHiding)
            {
                DrawDrops();
            }

            if (!IsSceneHiding)
            {
                foreach (DungeonSeat ViewedSeat in ListViewedSeat)
                {
                    SelectSeat(ViewedSeat);
                    DrawStolenItems(FloorLighting);
                }

                DrawThrownItems();
                DrawPellets();
                foreach (DungeonSeat ViewedSeat in ListViewedSeat)
                {
                    SelectSeat(ViewedSeat);
                    DrawFlameBar();
                    TrailMesh.Draw(GraphicsDevice, Camera.View, Camera.Projection, WeaponTrail);
                }

                SelectSeat(ViewingSeat);
            }

            DrawEscapeEffect();
            foreach (DungeonSeat ViewedSeat in ListViewedSeat)
            {
                SelectSeat(ViewedSeat);
                DrawChangeEffect();
                DrawHealingWater();
            }

            SelectSeat(ViewingSeat);
            DrawRunDust();

            // The game draws its explosion sprite here; a marker half the blast's reach stands in for it.
            foreach (DungeonBlast ActiveBlast in ListBlast)
            {
                Marker.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveBlast.Position, ActiveBlast.Radius * 0.5f, SpinTime * 4f, Color.OrangeRed);
            }

            // The game reads the heat above the fires before it draws them (DrawRaster, then DrawFire). A fixed map has no cells for it.
            if (Floor.Layout != null)
            {
                HeatShimmer.Draw(GraphicsDevice, DungeonHeatShimmer.GetShimmeringFires(Floor.ListFire, Player.Position, Camera.Position), Camera.View, Camera.Projection);
            }

            FireEffect.Draw(GraphicsDevice, Billboard, Camera.View, Camera.Projection, Floor.ListFire, Floor.Layout == null, Camera.Target,
                Options.IsOn(BrightSkyOptions.Rows.LightHalos));
            if (!IsMapHidden)
            {
                Floor.TownPuffs.Draw(GraphicsDevice, Billboard, Camera.View, Camera.Projection, SmokeSheet, SpraySheet);
            }

            foreach (DungeonSeat ViewedSeat in ListViewedSeat)
            {
                SelectSeat(ViewedSeat);
                DrawHitPointMarks();
            }

            SelectSeat(ViewingSeat);
            MeasureLensFlare(IsMapHidden);
        }

        /// <summary>
        /// The active player's character, with its weapon or, for its own eyes, its hand.
        /// </summary>
        private void DrawPlayer(bool IsViewer)
        {
            Player.PoseModel(PlayerModel);
            float PlayerOpacity = 1f;
            if (Player.RecoilTicks > 0 && (Player.RecoilTicks / 4) % 2 == 0)
            {
                PlayerOpacity = 0.4f;
            }

            // The floor's lights fall on Toan and what he holds, with an ailment's or a flash's ambient colour (BtStatusErrColorSet, unitAmbientAnime).
            DungeonLighting FloorLighting = GetDrawnLighting();
            if (AtlaScene.IsPlaying)
            {
                FloorLighting = AtlaScene.GetPlayerLighting(FloorLighting, Player.Position);
            }

            Vector3 PlayerAmbient = Player.GetAmbient(FloorLighting.Ambient);
            PlayerModel.SetLighting(FloorLighting, PlayerAmbient, Player.World);
            if (!(IsViewer && Player.IsFirstPerson) && !IsPlayerStoodFor())
            {
                if (SceneMap != null && PlayerTextures != null)
                {
                    PlayerModel.SetMaterialTextures(PlayerTextures.GetTextures(GraphicsDevice, PlayerModel.ArrayMaterialName));
                }

                PlayerModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Player.World, PlayerOpacity);
                PlayerModel.SetMaterialTextures(null);
            }

            if (DoorCharacter != null)
            {
                DoorCharacter.PrepareTextures(GraphicsDevice);
                DoorCharacter.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, FloorLighting);
            }

            KeyScene.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, FloorLighting, PlayerModel, Player.World);

            CharacterModel WeaponModel = GetHeldWeaponModel();
            if (WeaponModel != null && !(IsViewer && Player.IsFirstPerson) && !IsPlayerStoodFor() && (!EventScript.IsRunning || EventScript.IsWeaponShown) && SceneMap == null)
            {
                WeaponModel.Pose(0, 0f, false);
                Matrix WeaponWorld = GetHeldWeaponWorld();
                WeaponModel.SetLighting(FloorLighting, PlayerAmbient, WeaponWorld);
                WeaponModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, WeaponWorld, PlayerOpacity);
                WeaponModel.SetUnlit();
            }

            if (IsViewer)
            {
                DrawHand(FloorLighting, PlayerAmbient, PlayerOpacity);
            }
        }

        /// <summary>
        /// The menus, the HUD and the windows over the world. The batch is begun here.
        /// </summary>
        private void DrawInterface(CustomSpriteBatch g)
        {
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            if (MenuBar.IsOpen)
            {
                MenuBar.DrawBackground(g);
                if (MenuBar.IsWorldMapShown)
                {
                    g.End();
                    DrawWorldMap();
                    g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                }

                if (MenuBar.IsWeaponPageShown)
                {
                    MenuBar.Scene = HeatShimmer.Picture;
                    MenuBar.DrawWeaponPageBack(g);
                    g.End();
                    DrawMenuWeapons();
                    g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                }

                if (MenuBar.IsItemPageShown)
                {
                    MenuBar.DrawItemPageBack(g);
                    if (Menu.Panel.IsFigureShown)
                    {
                        g.End();
                        DrawItemPageFigure();
                        g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                    }
                }

                MenuBar.DrawFront(g);
                if (WeaponPage.Commands.Effect.IsShown)
                {
                    WeaponPage.Commands.DrawEffectSphere(g);
                    g.End();
                    DrawWeaponEffect();
                    g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                    WeaponPage.Commands.DrawEffectFront(g);
                }
                else if (Menu.Effect.IsShown)
                {
                    g.End();
                    DrawItemUseEffect();
                    g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                    Menu.DrawEffectFront(g);
                }

                return;
            }

            if (EditedScene.IsPlaying)
            {
                DrawHudText(g);
                return;
            }

            if (IsPictureHidden())
            {
                DrawEventScreen(g);
                return;
            }

            DrawLensFlare(g);
            DrawTownClock(g);
            DrawDayBanner(g);
            if (!BoxScene.IsPlaying && !KeyScene.IsPlaying && !EventScript.IsRunning && !IsEscaping)
            {
                DrawLockOn(g);
            }

            DrawVillagerName(g);

            DrawHitValues(g);

            // BtAllClear: no title, map nor HUD while a script runs.
            if (SceneMap == null && !EventScript.IsRunning && !IsFloorPlayPending)
            {
                int ShownFloorNumber = FloorSetup.GetShownFloorNumber(FloorNumber);
                FloorTitle.Draw(g, Interface, FloorTitleSheet, FloorSetup.ListTitlePiece, FloorSetup.GetTitleDigitShift(ShownFloorNumber), ShownFloorNumber,
                    LimitZone != DungeonLimitZone.LimitZones.None, Floor.IsBackFloor);
                DrawMiniMap(g);
                Hud.Draw(g, Player, Pack, SelectedQuickSlot, FloorNumber, FloorNumber == FloorSetup.BossFloorNumber);
            }
            if (IsEscaping || IsExitFading)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, (int)EscapeFade));
                return;
            }

            DrawEventScreen(g);
            DrawHudText(g);
            EventScript.DrawMessage(g, Interface);
            Talk.Draw(g, Interface);
            if (EditMenu != null && EditMenu.IsOpen)
            {
                EditMenu.Draw(g);
            }
            else if (GeoramaEdit.IsOpen && Floor.Georama != null)
            {
                DrawGeoramaCursor(g);
            }
            else if (Floor.Georama != null && GeoramaHelpLine.IsWalkHelpShown(TownWalkTicks) && !Talk.IsOpen && !EventScript.IsRunning && !Fishing.IsActive
                && (ActiveShop == null || !ActiveShop.IsOpen))
            {
                GeoramaHelpLine.DrawWalkHelp(g, Interface, ArrayEditHelpMessage);
            }

            if (ActiveShop != null && ActiveShop.IsOpen)
            {
                ActiveShop.Draw(g);
                g.End();
                DrawShopKeeper();
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                ActiveShop.DrawOver(g);
            }
            EventItemWindow.Draw(g);
            Fishing.DrawWindows(g);
            ChangeRing.Draw(g);
            ExitWindow.Draw(g);
            AllyNaming.Draw(g);
            if (AtlaScene.FadeLevel > 0f)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, (int)AtlaScene.FadeLevel));
            }
        }

        /// <summary>
        /// EdDrawLensFlare after the effects: in its hours, the sun of a town's sky on the frame with nothing drawn in front of it.
        /// </summary>
        private void MeasureLensFlare(bool IsMapHidden)
        {
            IsLensFlareShown = false;
            if (Floor.Sky == null || IsMapHidden || Floor.IsEditView || !DungeonLensFlare.IsShownAt(Floor.Sky.GetDrawClock()))
            {
                return;
            }

            Vector3 Light;
            if (!Floor.Sky.GetFlarePosition(Matrix.Invert(Camera.View).Translation, out Light))
            {
                return;
            }

            LensFlare.Measure(GraphicsDevice, Camera.View, Camera.Projection, Light);
            Vector2 FlarePlace;
            bool IsPlaced = DungeonLensFlare.GetScreenPlace(Light, Camera.View, Camera.Projection, out FlarePlace);
            LensFlarePlace = FlarePlace;
            if (!IsPlaced || !DungeonLensFlare.IsOnFrame(FlarePlace))
            {
                return;
            }

            IsLensFlareShown = LensFlare.IsUnhidden;
        }

        /// <summary>
        /// Whether the towns' clock shows (draw_clock): outside, where the time goes on, while nothing runs over the town and CLOCK DISPLAY is on.
        /// </summary>
        private bool IsTownClockShown()
        {
            if (SceneMap == null || !SceneMap.IsWalkable || IsInInterior() || Floor.PartSet.IsTimeStopped || !Options.IsOn(BrightSkyOptions.Rows.ClockDisplay))
            {
                return false;
            }

            if (EventScript.IsRunning || Talk.IsOpen || Fishing.IsActive || MenuBar.IsOpen || (EditMenu != null && EditMenu.IsOpen))
            {
                return false;
            }

            return ActiveShop == null || !ActiveShop.IsOpen;
        }

        /// <summary>
        /// EdDrawClock. Its picture is loaded the first time.
        /// </summary>
        private void DrawTownClock(CustomSpriteBatch g)
        {
            if (!IsTownClockShown())
            {
                return;
            }

            if (TownClockSheet == null)
            {
                List<string> ListSheetError = new List<string>();
                TownClockSheet = Interface.GetCharacterSheet(GraphicsDevice, TownClock.PictureName, ListSheetError);
                foreach (string SheetError in ListSheetError)
                {
                    AddScriptWarning(SheetError);
                }
            }

            TownClock.Draw(g, Interface, TownClockSheet, Floor.PartSet.Clock);
        }

        /// <summary>
        /// DrawDay over the town, once _DRAW_DAY started it.
        /// </summary>
        private void DrawDayBanner(CustomSpriteBatch g)
        {
            if (!DayBanner.IsShown)
            {
                return;
            }

            if (DayBannerSheet == null)
            {
                List<string> ListSheetError = new List<string>();
                DayBannerSheet = Interface.GetCharacterSheet(GraphicsDevice, DungeonDayBanner.PictureName, ListSheetError);
                foreach (string SheetError in ListSheetError)
                {
                    AddScriptWarning(SheetError);
                }
            }

            DayBanner.Draw(g, Interface, DayBannerSheet, TownDay, GetTimePeriod());
        }

        /// <summary>
        /// ParamDraw while building: the cursor, the help and the name of the part under the cursor. Their pictures are loaded the first time.
        /// </summary>
        private void DrawGeoramaCursor(CustomSpriteBatch g)
        {
            if (NamePlateSheet == null)
            {
                List<string> ListSheetError = new List<string>();
                BuildCursorSheet = Interface.GetCharacterSheet(GraphicsDevice, GeoramaNamePlate.CursorSheetName, ListSheetError);
                NamePlateSheet = Interface.GetCharacterSheet(GraphicsDevice, GeoramaNamePlate.PlateSheetName, ListSheetError);
                foreach (string SheetError in ListSheetError)
                {
                    AddScriptWarning(SheetError);
                }
            }

            GeoramaNamePlate.DrawCursor(g, Interface, BuildCursorSheet, ProjectToScreen(GeoramaEdit.DrawnCursorPosition));
            Vector3 WalkPosition;
            bool CanWalk = GeoramaEdit.Mode == GeoramaEditor.EditModes.None && GeoramaEdit.CanWalkHere(Floor.Georama, Floor.Collision, out WalkPosition);
            GeoramaPartState HeldState = null;
            if (GeoramaEdit.SelectedPlot >= 0 && GeoramaEdit.SelectedPlot < Floor.Georama.ArrayPartState.Length)
            {
                HeldState = Floor.Georama.ArrayPartState[GeoramaEdit.SelectedPlot];
            }

            GeoramaHelpLine.Draw(g, Interface, ArrayEditHelpMessage, GeoramaEdit.Mode, CanWalk,
                GeoramaNamePlate.GetPartName(Floor.Georama, GeoramaEdit.SelectedPlot, ArraySystemMessage), HeldState);
            GeoramaPlacedPart FocusPart = Floor.Georama.GetPartAt(GeoramaEdit.CursorPosition);
            if (FocusPart == null || !GeoramaEdit.IsNameShown)
            {
                return;
            }

            GeoramaNamePlate.Draw(g, Interface, NamePlateSheet, GeoramaNamePlate.GetPartName(Floor.Georama, FocusPart.Plot, ArraySystemMessage));
        }

        /// <summary>
        /// LensFlare's pictures and wash, under the event sprites and the HUD. Its picture is the town's "lensfler", loaded the first time.
        /// </summary>
        private void DrawLensFlare(CustomSpriteBatch g)
        {
            if (!IsLensFlareShown)
            {
                return;
            }

            if (LensFlareSheet == null)
            {
                List<string> ListSheetError = new List<string>();
                LensFlareSheet = Interface.GetCharacterSheet(GraphicsDevice, DungeonLensFlare.PictureName, ListSheetError);
                foreach (string SheetError in ListSheetError)
                {
                    AddScriptWarning(SheetError);
                }
            }

            LensFlare.Draw(g, Interface, LensFlareSheet, LensFlarePlace, Floor.Sky.GetDrawClock());
        }

        /// <summary>
        /// The event script's screen filter, its event battle (EBDraw) and its fade (EdFadeInOut), over the floor and the HUD.
        /// </summary>
        private void DrawEventScreen(CustomSpriteBatch g)
        {
            if (EventScript == null)
            {
                return;
            }

            if (EventScript.HasScreenFilter && EventScript.IsRunning)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight,
                    BrightSkyInterface.GetColor(EventScript.FilterRed, EventScript.FilterGreen, EventScript.FilterBlue, EventScript.FilterAlpha));
            }

            DrawEventSprites(g);
            EventScript.Battle.Draw(g, Interface, EventBattleButtonSheet, EventBattleWordSheet);
            if (EventScript.FadeLevel > 0f)
            {
                Color FadeColor = BrightSkyInterface.GetColor(EventScript.FadeColor.R / 2, EventScript.FadeColor.G / 2, EventScript.FadeColor.B / 2, (int)EventScript.FadeLevel);
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, FadeColor);
            }

            if (ActiveSeat.DoorShade > 0f)
            {
                Interface.FillBox(g, 0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight, BrightSkyInterface.GetColor(0, 0, 0, (int)ActiveSeat.DoorShade));
            }

            if (EventScript.IsAskingWorldMap)
            {
                DrawScriptWorldMap(g);
            }
        }

        /// <summary>
        /// EdEventSpriteDraw while the script runs: each sprite shown, in its order, the part of its sheet at its place and size, in its colours.
        /// </summary>
        private void DrawEventSprites(CustomSpriteBatch g)
        {
            if (!EventScript.IsRunning)
            {
                return;
            }

            // _DRAW_SPRITE's table comes after the script's own sprites.
            List<DungeonEventSprite> ListDrawnSprite = new List<DungeonEventSprite>(EventScript.ArraySprite);
            ListDrawnSprite.AddRange(EventScript.ListTableSprite);
            foreach (DungeonEventSprite ActiveSprite in ListDrawnSprite)
            {
                if (!ActiveSprite.IsShown)
                {
                    continue;
                }

                Texture2D Sheet = GetEventSpriteSheet(ActiveSprite.SheetName);
                if (Sheet == null)
                {
                    continue;
                }

                Rectangle ScreenRectangle = new Rectangle((int)ActiveSprite.X, (int)ActiveSprite.Y, ActiveSprite.GetDrawWidth(), ActiveSprite.GetDrawHeight());
                Color SpriteColor = BrightSkyInterface.GetColor(ActiveSprite.Red, ActiveSprite.Green, ActiveSprite.Blue, ActiveSprite.Alpha);
                Interface.DrawStretchedSprite(g, Sheet, ScreenRectangle, ActiveSprite.SourceX, ActiveSprite.SourceY, ActiveSprite.SourceWidth,
                    ActiveSprite.SourceHeight, SpriteColor);
            }
        }

        /// <summary>
        /// EdEventBackSpriteDraw: the pictures of _DRAW_BG_SPRITE over the map and behind the characters.
        /// </summary>
        private void DrawBackSprites(CustomSpriteBatch g)
        {
            if (!EventScript.IsRunning || EventScript.ListBackSprite.Count == 0 || EditedScene.IsPlaying)
            {
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            foreach (DungeonEventSprite ActiveSprite in EventScript.ListBackSprite)
            {
                Texture2D Sheet = GetEventSpriteSheet(ActiveSprite.SheetName);
                if (Sheet != null)
                {
                    Interface.DrawStretchedSprite(g, Sheet, new Rectangle((int)ActiveSprite.X, (int)ActiveSprite.Y, ActiveSprite.GetDrawWidth(),
                        ActiveSprite.GetDrawHeight()), ActiveSprite.SourceX, ActiveSprite.SourceY, ActiveSprite.SourceWidth, ActiveSprite.SourceHeight,
                        BrightSkyInterface.GetColor(ActiveSprite.Red, ActiveSprite.Green, ActiveSprite.Blue, ActiveSprite.Alpha));
                }
            }

            g.End();
            GraphicsDevice.BlendState = BlendState.AlphaBlend;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;
        }

        /// <summary>
        /// The sheet of an event sprite, loaded once; a missing sheet is a warning and its sprites are not drawn.
        /// </summary>
        private Texture2D GetEventSpriteSheet(string SheetName)
        {
            Texture2D Sheet;
            if (DicEventSpriteSheet.TryGetValue(SheetName, out Sheet))
            {
                return Sheet;
            }

            List<string> ListSheetError = new List<string>();
            Sheet = Interface.GetCharacterSheet(GraphicsDevice, SheetName, ListSheetError);
            DicEventSpriteSheet.Add(SheetName, Sheet);
            foreach (string SheetError in ListSheetError)
            {
                AddScriptWarning(SheetError);
            }

            return Sheet;
        }

        /// <summary>
        /// The mini map (infoMap) on a random floor: it shows once the HUD has slid into place (rogoY3 at 0x20) and hides while a treasure box
        /// opens or an Atla is taken (SetMIniMapStatus of the box and Atla scenes).
        /// </summary>
        private void DrawMiniMap(CustomSpriteBatch g)
        {
            if (Floor.Layout == null || Hud.SlideY < DungeonHud.SlideRestY || BoxScene.IsPlaying || AtlaScene.IsPlaying || KeyScene.IsPlaying
                || EventItemWindow.IsOpen)
            {
                return;
            }

            if (Options.Get(BrightSkyOptions.Rows.MapDensity) == BrightSkyOptions.MapHidden)
            {
                return;
            }

            MiniMap.Draw(g, MiniMapSheet, Interface.ItemPackSheet, Floor.Layout, Floor.PartSet.ListPartMapTile, Player.Position, Player.Facing, HasMap, HasMagicalCrystal,
                Boxes.ListBox, AtlaBalls.ListBall, ListMonster, ListDrop);
            if (IsPlaceShared())
            {
                DungeonPlayer Partner = GetOtherSeat(ActiveSeat).Player;
                MiniMap.DrawPartner(g, Interface.ItemPackSheet, Partner.Position, Partner.Facing);
            }
        }

        /// <summary>
        /// setTargetCursor's drawing. Locked on: the four corners of the cursor (d01e04) around the monster's lock-on point, 12 plus the cursor's
        /// opening wide and 6 plus half of it high, with the monster's name and its life gauge under it (DrawTargetLife: 64 wide, red to orange
        /// over dark blue in a light blue border). Not locked on, only the name shows here: the cursor model above the target is drawn with
        /// the monsters (DrawMonsterCursors).
        /// </summary>
        private void DrawLockOn(CustomSpriteBatch g)
        {
            DungeonMonster Target = LockOn.Target;
            if (Target == null || Player.State == DungeonPlayer.PlayerStates.Dead)
            {
                return;
            }

            Vector3 LockPosition = Target.GetLockOnPosition();
            Vector3 NameScreen = ProjectToScreen(LockPosition + new Vector3(0f, LockNameLift, 0f));

            if (LockOn.IsLocked)
            {
                float Width = (CursorWidth + LockOn.CursorCount) * Target.LockOnScaleX;
                float Height = (CursorHeight + LockOn.CursorCount / 2f) * Target.LockOnScaleY;
                DrawCursorCorners(g, LockPosition, Width, Height);

                if (Target.Definition.Name.Length > 0 && Target.Definition.Kind != Monster.MonsterKinds.NoLockOn && NameScreen.Z < 1f)
                {
                    if (Options.IsOn(BrightSkyOptions.Rows.EnemyLife))
                    {
                        DrawLifeGauge(g, (int)NameScreen.X - LifeGaugeWidth / 2, (int)NameScreen.Y + LifeGaugeOffsetY, Target.HP, Target.MaximumHP);
                    }
                }
            }

            if (Target.Definition.Name.Length > 0 && NameScreen.Z < 1f && Options.IsOn(BrightSkyOptions.Rows.Names))
            {
                DrawMonsterName(g, Target.Definition.Name, (int)NameScreen.X, (int)NameScreen.Y);
            }
        }

        /// <summary>
        /// MonsterNamePosSet and MonsterNameDraw: the name starts half its letter count times 14 left of the point, on an even row, in its
        /// stay frame. It is not drawn when it would start near the screen's edges or its frame would be 0xFB wide or more.
        /// </summary>
        private void DrawMonsterName(CustomSpriteBatch g, string Name, int X, int Y)
        {
            GaijiTextStyle Style = GaijiFont.NameStyle;
            int TextX = X - Name.Length * MonsterNameLetterWidth / 2;
            int TextY = Y + Y % 2;
            int FrameWidth = Style.CharWidth * Name.Length + StayFrameExtraWidth;
            if (TextX < 0x22 || TextX >= 0x26D || TextY < 0x1E || TextY >= 0x199 || FrameWidth >= 0xFB || FrameWidth < 10)
            {
                return;
            }

            Interface.DrawWindow(g, TextX - StayFrameTextX, TextY - StayFrameTextY, FrameWidth, Style.CharHeight + StayFrameExtraHeight, StayFrameAlpha);
            Interface.DrawText(g, Name, TextX, TextY, Style, BrightSkyInterface.FullIntensity);
        }

        private void DrawCursorCorners(CustomSpriteBatch g, Vector3 Center, float Width, float Height)
        {
            Matrix CameraWorld = Matrix.Invert(Camera.View);
            Vector3 CenterScreen = ProjectToScreen(Center);
            if (CenterScreen.Z >= 1f)
            {
                return;
            }

            Vector3 RightScreen = ProjectToScreen(Center + CameraWorld.Right * (Width / 2f));
            Vector3 UpScreen = ProjectToScreen(Center + CameraWorld.Up * (Height / 2f));
            float HalfWidth = Math.Abs(RightScreen.X - CenterScreen.X);
            float HalfHeight = Math.Abs(CenterScreen.Y - UpScreen.Y);
            int Left = (int)(CenterScreen.X - HalfWidth);
            int Top = (int)(CenterScreen.Y - HalfHeight);
            int Right = (int)(CenterScreen.X + HalfWidth);
            int Bottom = (int)(CenterScreen.Y + HalfHeight);

            Interface.DrawSprite(g, Interface.CursorSheet, Left, Top, 0, 0x20, CursorCornerSize, CursorCornerSize);
            Interface.DrawSprite(g, Interface.CursorSheet, Right, Top, 0, 0, CursorCornerSize, CursorCornerSize);
            Interface.DrawSprite(g, Interface.CursorSheet, Left, Bottom, 0, 0x30, CursorCornerSize, CursorCornerSize);
            Interface.DrawSprite(g, Interface.CursorSheet, Right, Bottom, 0, 0x10, CursorCornerSize, CursorCornerSize);
        }

        private void DrawLifeGauge(CustomSpriteBatch g, int X, int Y, int Life, int MaximumLife)
        {
            if (MaximumLife <= 0)
            {
                return;
            }

            int LifeWidth = (int)((float)LifeGaugeWidth / MaximumLife * Life);
            Interface.FillBox(g, X - 1, Y - 1, LifeGaugeWidth + 2, LifeGaugeHeight + 2, BrightSkyInterface.GetPlainColor(0x80, 0x9B, 0xFF, 0x80));
            Interface.FillBox(g, X, Y, LifeGaugeWidth, LifeGaugeHeight, BrightSkyInterface.GetPlainColor(0x00, 0x00, 0x20, 0x80));
            Interface.DrawGradient(g, X, Y, LifeWidth, LifeGaugeHeight, BrightSkyInterface.GetPlainColor(0xFF, 0x00, 0x00, 0x80), BrightSkyInterface.GetPlainColor(0xFF, 0xB4, 0x00, 0x80));
        }

        /// <summary>
        /// CHitValue::Draw: each number hops over its point projected on the screen, its digits 12 pixels apart leftward from the units, or the
        /// mark of a hit that did nothing, 72 by 24 from the point rightward. A number that follows Toan hops over where he stands now.
        /// </summary>
        /// <summary>
        /// CHitValue::Draw: the options may hide the monsters' damage (and the zeros) and the party's.
        /// </summary>
        private bool IsHitValueShown(DungeonHitValue.HitValueKinds Kind)
        {
            if (Kind == DungeonHitValue.HitValueKinds.Player)
            {
                return Options.IsOn(BrightSkyOptions.Rows.PlayerDamage);
            }

            if (Kind == DungeonHitValue.HitValueKinds.Monster || Kind == DungeonHitValue.HitValueKinds.Zero)
            {
                return Options.IsOn(BrightSkyOptions.Rows.EnemyDamage);
            }

            return true;
        }

        /// <summary>
        /// ExitMenuOption's effects: the event windows' letter rate and the mini map's density; the other settings are read where they act
        /// (the town's time step, the damage numbers, the enemy's life gauge, the names). Vibration, the sound's stereo, the clock display and the
        /// town's soft focus are kept for the save but have nothing to drive in Bright Sky.
        /// </summary>
        private void ApplyOptions()
        {
            DungeonEventWindow.TextRate = Options.TextRate;
            DungeonPlayer.MonsterStrength = 1f;
            if (Options.IsOn(BrightSkyOptions.Rows.StrongMonsters))
            {
                DungeonPlayer.MonsterStrength = HardModeRate;
            }

            Powers.IsOn = Options.IsOn(BrightSkyOptions.Rows.WeaponPowers);
            if (MiniMap != null)
            {
                MiniMap.Density = Options.Get(BrightSkyOptions.Rows.MapDensity);
            }
        }

        private void DrawHitValues(CustomSpriteBatch g)
        {
            foreach (DungeonHitValue ActiveValue in Player.HitValues.ArrayHitValue)
            {
                if (!ActiveValue.IsActive || !IsHitValueShown(ActiveValue.Kind))
                {
                    continue;
                }

                Vector3 World = ActiveValue.Position;
                if (ActiveValue.FollowsPlayer && ActiveValue.FollowedPlayer != null)
                {
                    World += ActiveValue.FollowedPlayer.Position;
                }

                Vector3 Screen = ProjectToScreen(World);
                if (Screen.Z >= 1f)
                {
                    continue;
                }

                Color ValueColor = BrightSkyInterface.GetAlpha((int)ActiveValue.Alpha);
                int X = (int)Screen.X;
                int Y = (int)(Screen.Y - DungeonHitValue.Lift);

                if (ActiveValue.Kind == DungeonHitValue.HitValueKinds.Zero)
                {
                    Interface.DrawSprite(g, Interface.ItemPackSheet, X, Y - ActiveValue.GetBounce(0), DungeonHitValue.MarkU, DungeonHitValue.MarkV,
                        DungeonHitValue.MarkWidth, DungeonHitValue.MarkHeight, ValueColor);
                    continue;
                }

                for (int P = 0; P < DungeonHitValue.PlaceCount; ++P)
                {
                    int Digit = ActiveValue.ArrayDigit[P];
                    if (Digit == DungeonHitValue.NoDigit)
                    {
                        continue;
                    }

                    Interface.DrawSprite(g, Interface.StayFrameSheet, X - P * DungeonHitValue.DigitWidth, Y - ActiveValue.GetBounce(P),
                        Digit * DungeonHitValue.DigitWidth, ActiveValue.DigitV, DungeonHitValue.DigitWidth, DungeonHitValue.DigitHeight, ValueColor);
                }
            }
        }

        /// <summary>
        /// A point of the world on the 640 by 480 screen the interface draws on; Z at 1 or more is behind the camera.
        /// </summary>
        private Vector3 ProjectToScreen(Vector3 World)
        {
            Viewport InterfaceViewport = new Viewport(0, 0, BrightSkyInterface.ScreenWidth, BrightSkyInterface.ScreenHeight);
            return InterfaceViewport.Project(World, Camera.Projection, Camera.View, Matrix.Identity);
        }

        /// <summary>
        /// CRandomItem::Draw: each drop within 200 of Toan as its cell of the dungeon's gatekey sheet, at full brightness (0x80).
        /// </summary>
        private void DrawDrops()
        {
            if (DropSheet == null)
            {
                return;
            }

            foreach (DungeonDrop ActiveDrop in ListDrop)
            {
                if (Vector3.Distance(ActiveDrop.Position, Player.Position) > DungeonDrop.DrawDistance)
                {
                    continue;
                }

                Attachment CellAttachment = ActiveDrop.DroppedAttachment;
                if (ActiveDrop.Kind == DungeonDrop.DropKinds.Item)
                {
                    CellAttachment = FindAttachment(ActiveDrop.ItemName);
                }

                Rectangle Cell = DungeonDrop.GetCell(ActiveDrop.Kind, ActiveDrop.ItemName, CellAttachment);
                Billboard.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveDrop.DrawPosition, DungeonDrop.DrawSize, DropSheet, Cell, true, 1f);
            }
        }

        /// <summary>
        /// Markers stand in for the landing point Toan aims at and the items in flight; the gem effects show their own model.
        /// </summary>
        private void DrawThrownItems()
        {
            if (Player.State == DungeonPlayer.PlayerStates.Aiming)
            {
                Marker.Draw(GraphicsDevice, Camera.View, Camera.Projection, Player.AimPosition + new Vector3(0f, 1f, 0f), 2f, SpinTime * 3f, Color.White);
            }

            foreach (ThrownItem ActiveItem in ListThrownItem)
            {
                Marker.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveItem.Position, 1.5f, SpinTime * 6f, GetThrowColor(ActiveItem.Definition));
            }

            foreach (ItemBurst ActiveBurst in ListItemBurst)
            {
                DrawItemBurst(ActiveBurst);
            }
        }

        /// <summary>
        /// The change effect's frame, once a tick, until 0.3 before its last key.
        /// </summary>
        private void UpdateChangeEffect()
        {
            if (!IsChangeEffectShown)
            {
                return;
            }

            ChangeEffectFrame += ChangeEffectMotion.Speed;
            if (ChangeEffectFrame >= ChangeEffectMotion.End - ChangeEffectEndMargin)
            {
                IsChangeEffectShown = false;
            }
        }

        /// <summary>
        /// NewChangeFx: ceffe_s.chr at the character's place and facing, unlit.
        /// </summary>
        private void DrawChangeEffect()
        {
            if (!IsChangeEffectShown)
            {
                return;
            }

            ChangeEffectModel.Pose(ChangeEffectMotionIndex, ChangeEffectMotion.GetSeconds(ChangeEffectFrame), false);
            ChangeEffectModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Player.World, 1f);
        }

        /// <summary>
        /// CRunEffect::Draw: each puff facing the camera, unlit, fading as it grows.
        /// </summary>
        private void DrawRunDust()
        {
            Texture2D DustSheet = Interface.FootDustSheet;
            if (RunDust.IsSecondSheet)
            {
                DustSheet = Interface.FootDustSecondSheet;
            }

            if (DustSheet == null)
            {
                return;
            }

            for (int P = 0; P < DungeonRunDust.PuffCount; ++P)
            {
                int Life = RunDust.ArrayLife[P];
                if (Life == 0)
                {
                    continue;
                }

                Billboard.Draw(GraphicsDevice, Camera.View, Camera.Projection, RunDust.ArrayPosition[P], DungeonRunDust.GetWidth(Life), DungeonRunDust.GetHeight(Life),
                    DustSheet, DungeonRunDust.Source, true, DungeonRunDust.GetBrightness(Life));
            }
        }

        /// <summary>
        /// Healing water: the splash where the character met the surface, the rings on it (DrawWaterLing, a level cell of d00e01 added at
        /// 2.84 x its life over 128) and the sparkles around the character (CHealEffect::Draw, basefx00 at its alpha over 128).
        /// </summary>
        private void DrawHealingWater()
        {
            if (HealingWater.IsSplashing && WaterSplashModel != null)
            {
                WaterSplashModel.Pose(WaterSplashMotionIndex, DungeonHealingWater.SplashMotion.GetSeconds(HealingWater.SplashFrame), false);
                WaterSplashModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Matrix.CreateTranslation(HealingWater.SplashPosition), 1f);
            }

            Texture2D RingSheet = Interface.WaterRingSheet;
            if (RingSheet != null)
            {
                foreach (DungeonWaterRipple ActiveRipple in HealingWater.GetLiveRipples())
                {
                    Billboard.DrawLevel(GraphicsDevice, Camera.View, Camera.Projection, ActiveRipple.Center, ActiveRipple.Radius * 2f, RingSheet, WaterRingSource, true,
                        DungeonHealingWater.GetRippleBrightness(ActiveRipple));
                }
            }

            Texture2D SparkleSheet = Interface.HitMarkSheet;
            DungeonHealEffect HealEffect = HealingWater.HealEffect;
            if (SparkleSheet == null || !HealEffect.IsActive)
            {
                return;
            }

            for (int P = 0; P < DungeonHealEffect.ParticleCount; ++P)
            {
                if (HealEffect.IsShown(P))
                {
                    Billboard.Draw(GraphicsDevice, Camera.View, Camera.Projection, Player.Position + HealEffect.ArrayOffset[P], HealEffect.ArraySize[P], SparkleSheet,
                        DungeonHealEffect.Source, true, HealEffect.ArrayAlpha[P] / SparkleFullAlpha);
                }
            }
        }

        /// <summary>
        /// EscapeEffect: escape.chr at Toan's place and facing, at the key frame its motion reached, unlit as the effects are.
        /// </summary>
        private void DrawEscapeEffect()
        {
            if (!IsEscaping || EscapeModel == null)
            {
                return;
            }

            EscapeModel.Pose(EscapeMotionIndex, EscapeMotion.GetSeconds(EscapeFrame), false);
            EscapeModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Player.World, 1f);
        }

        /// <summary>
        /// MasekiEffect's draw: the effect model of the burst's item at the key frame it reached, as shots are drawn.
        /// </summary>
        private void DrawItemBurst(ItemBurst ActiveBurst)
        {
            Item Definition = ActiveBurst.Definition;
            if (!ActiveBurst.IsActive || Definition.ThrowModelPath.Length == 0 || Definition.ThrowMotionIndex == Item.NoThrowMotion)
            {
                return;
            }

            CharacterModel BurstModel = GetOptionalModel(BrightSkyContent.GetCharacterModelPath(Definition.ThrowModelPath));
            if (BurstModel == null)
            {
                return;
            }

            Matrix BurstWorld = ActiveBurst.Rotation * Matrix.CreateTranslation(ActiveBurst.Position);
            BurstModel.Pose(Definition.ThrowMotionIndex, Definition.ThrowMotion.GetSeconds(ActiveBurst.MotionFrame), false);
            BurstModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, BurstWorld, 1f);
        }

        private static Color GetThrowColor(Item ThrownDefinition)
        {
            switch (ThrownDefinition.Uses & (ItemBurst.ElementMask | AilmentMask))
            {
                case Item.ItemUses.Fire:
                    return Color.OrangeRed;

                case Item.ItemUses.Ice:
                case Item.ItemUses.Freeze:
                    return Color.LightBlue;

                case Item.ItemUses.Thunder:
                    return Color.Yellow;

                case Item.ItemUses.Wind:
                    return Color.LightGreen;

                case Item.ItemUses.Holy:
                    return Color.LightYellow;

                case Item.ItemUses.Poison:
                    return Color.MediumPurple;

                case Item.ItemUses.Goo:
                    return Color.Pink;
            }

            if (ThrownDefinition.ThrowEffect == Item.ThrowEffects.Blast)
            {
                return Color.DarkSlateGray;
            }

            return Color.Gray;
        }

        /// <summary>
        /// The marks blinking where hits reached Toan (CHitPointMark::Draw): 48 texels of basefx00 from (0, 0x20), 5 across, added to the picture.
        /// </summary>
        private void DrawHitPointMarks()
        {
            Rectangle Source = new Rectangle(HitPointMarkU, HitPointMarkV, HitPointMarkTexels, HitPointMarkTexels);

            foreach (DungeonHitPointMark ActiveMark in Player.ArrayHitPointMark)
            {
                if (ActiveMark.IsShown)
                {
                    Billboard.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveMark.Position, DungeonHitPointMark.Size, Interface.HitMarkSheet, Source, true);
                }
            }
        }

        private void DrawShots()
        {
            foreach (DungeonShotEffect ShotEffect in DicShotEffectByNumber.Values)
            {
                DrawShotEffect(ShotEffect);
            }

            DungeonSeat ViewingSeat = ActiveSeat;
            foreach (DungeonSeat ViewedSeat in GetSeatsInView())
            {
                SelectSeat(ViewedSeat);
                foreach (DungeonShotEffect PlayerShotEffect in ListPlayerShotEffect)
                {
                    DrawShotEffect(PlayerShotEffect);
                }
            }

            SelectSeat(ViewingSeat);
        }

        private void DrawShotEffect(DungeonShotEffect ShotEffect)
        {
            foreach (DungeonShot ActiveShot in ShotEffect.ArrayShot)
            {
                if (!ActiveShot.IsActive)
                {
                    continue;
                }

                MonsterMotion ShownMotion = ShotEffect.Definition.GetPhaseMotion(ActiveShot.Phase);
                if (ShownMotion == null)
                {
                    continue;
                }

                Matrix ShotWorld = ActiveShot.World;
                if (ActiveShot.ParentFrame.Length > 0)
                {
                    ShotWorld = Matrix.CreateRotationY(-MathHelper.PiOver2) * GetFrameWorld(ActiveShot.ParentFrame);
                }

                if (ActiveShot.Jitter != DungeonShot.NoJitter)
                {
                    ShotWorld.Translation += new Vector3(GetJitter(ActiveShot.Jitter), GetJitter(ActiveShot.Jitter), GetJitter(ActiveShot.Jitter));
                }

                ShotEffect.Model.Pose(ActiveShot.Motion, ShownMotion.GetSeconds(ActiveShot.MotionFrame), false);
                ShotEffect.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, ShotWorld, 1f);
            }
        }

        /// <summary>
        /// CSHOT_EFFECT::Draw's offset of a shaking shot on one axis: 2 x rate x rand / 2^31 - rate.
        /// </summary>
        private float GetJitter(float Rate)
        {
            return 2f * Rate * (float)DrawRandom.NextDouble() - Rate;
        }

        private void DrawLoadErrors(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Bright Sky cannot start: run Dark Cloud Import in the Bright Sky editor first.", new Vector2(20, 20), Color.White);

            for (int E = 0; E < ListLoadError.Count && E < 20; ++E)
            {
                TextHelper.DrawText(g, ListLoadError[E], new Vector2(20, 50 + E * 20), Color.LightGray);
            }

            TextHelper.DrawText(g, "Cancel to go back.", new Vector2(20, 470), Color.White);
        }

        /// <summary>
        /// What the HUD pictures do not show: the gate key, the level-up prompt, script warnings and the message window.
        /// </summary>
        private void DrawHudText(CustomSpriteBatch g)
        {
            int ScreenWidth = BrightSkyInterface.ScreenWidth;
            int ScreenHeight = BrightSkyInterface.ScreenHeight;

            if (IsDungeonCleared)
            {
                //Not over the defeat scenes, such as the Ice Queen's on the church map.
                if (SceneMap == null && !EventScript.IsRunning)
                {
                    TextHelper.DrawTextRightAligned(g, "Dungeon cleared", new Vector2(ScreenWidth - 16, 70), Color.Gold);
                }
            }

            int WarningY = 100;
            foreach (string ScriptWarning in ListScriptWarning)
            {
                TextHelper.DrawText(g, ScriptWarning, new Vector2(ScreenWidth - 420, WarningY), Color.Orange);
                WarningY += 20;
            }

            if (Player.Weapon.CanLevelUp)
            {
                TextHelper.DrawText(g, "ABS full: Command 1 to level up " + Player.Weapon.Name, new Vector2(176, ScreenHeight - 74), Color.Gold);
            }

            if (AutoSaveTicksLeft > 0)
            {
                Interface.DrawText(g, AutoSaveText, AutoSaveTextX, AutoSaveTextY, GaijiFont.MenuStyle, BrightSkyInterface.FullIntensity);
            }

            string ShownMessage = string.Empty;
            if (MessageTicksLeft > 0)
            {
                ShownMessage = Message;
            }

            if (ShownMessage.Length > 0)
            {
                DrawMessageWindow(g, ShownMessage);
            }
        }

        /// <summary>
        /// The game's message window at the bottom right of the screen, the dark rounded box behind the text.
        /// </summary>
        private void DrawMessageWindow(CustomSpriteBatch g, string ShownMessage)
        {
            GaijiTextStyle Style = GaijiFont.MessageStyle;
            List<string> ListLine = Interface.Font.FitToWidth(ShownMessage, MessageWindowWidth - StayFrameExtraWidth, Style);
            int WindowHeight = ListLine.Count * Style.CharHeight + StayFrameExtraHeight;
            int WindowX = 16 + 0x260 - MessageWindowWidth;
            int WindowY = 16 + 0x1A0 - WindowHeight;

            Interface.DrawWindow(g, WindowX, WindowY, MessageWindowWidth, WindowHeight, StayFrameAlpha);
            for (int L = 0; L < ListLine.Count; ++L)
            {
                Interface.DrawText(g, ListLine[L], WindowX + StayFrameTextX, WindowY + StayFrameTextY + L * Style.CharHeight, Style, BrightSkyInterface.FullIntensity);
            }
        }
    }
}
