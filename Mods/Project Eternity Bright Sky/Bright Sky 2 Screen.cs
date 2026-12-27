using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Scene;
using ProjectEternity.Core.Rendering;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A Dark Cloud 2 dungeon floor: Max and Monica explore a floor CAutoMapGen builds from the floor's room script and library map, with Bright
    /// Sky's collision and Dark Cloud 2's camera (GridFloorCamera). Dark Cloud 2's rules come in as data: the floor, its collision, the party's
    /// motions and action scripts (ActionCharacter running mainchr/c01.stb with Max's wrench and gun, mainchr/c02.stb with Monica's sword and
    /// armlet) are the game's own files, as are the floor's
    /// monsters (mos_place0.cfg's table, each monster's .bsm running its .stb script), the effects they start (ActionEffects: the frog's spit,
    /// the clown's knife, with their sprites) and the hits both ways (ActionMonsters) with the battle effects (sparks, flashes, death clouds).
    /// The sounds are the game's banks: Max's (CH_000), Monica's (CH_020), the battle bank (FG_000), the base bank (BS_110, the steps) and
    /// each monster's, heard from the camera.
    /// Everything steps at the game's 30 ticks a second. The pad: Confirm is circle (attack, held to charge), Command2 square (item),
    /// LButton L1 (gun or magic), RButton R1 (guard; while guarding Monica lifts a monster with circle and throws it with circle, or swings her magic sword with L1), F the action cancel
    /// button (lock-on, which also swings the camera behind the character); V (L3) changes the character on the floor for the partner at
    /// the same place, the screen standing still while the partner's strip crosses it (ActionQuickChange); Q and E turn the camera; Command1
    /// builds a new floor from another seed; Cancel leaves.
    /// Presses are kept until the next tick reads them.
    /// Over the floor stands the game's HUD (BrightSky2Interface on its 512 x 480 screen): the character's status board (with Monica's magic
    /// sword charges), the warnings, the monsters' life gauges and damage numbers, the character's own damage and the mini map, which Tab
    /// (Select) cycles. W (Triangle) opens the item menu (ActionItemMenu) when the character is free to act, where it swaps a weapon in its
    /// hands for another of its bag, and R the partner menu (ActionPartnerMenu, which the game opens from its main menu's list), where
    /// another character of the party takes the floor.
    /// </summary>
    public class BrightSky2Screen : GameScreen, IMonsterBoxOwner, IStoryEventStage, IStorySceneWorld
    {
        private const float TickSeconds = 1f / ActionCharacter.TicksPerSecond;
        private const int MaximumTicksPerUpdate = 4;

        /// <summary>
        /// d01.stb's event 300 (func_446d8), the way on's gate: closed (local flag 0), Confirm in its box shows message 0 of d01_1.mes and Square
        /// (there or while the message shows) opens the item choice (_GOTO_USE_ITEM with the Gate Key); the key opens it (func_40750: the key
        /// piece shows, sp_030's sound 2, 20 frames later sound 0 and the bar rises 80 over 60 frames, one a tick). Open, its box asks message 10 and Yes goes
        /// to the next floor; on the ridepod message 20 tells to get off.
        /// </summary>
        private const int GateEventNumber = 300;

        /// <summary>
        /// What the scenes in the town between two visits of the fourth floor leave behind (_GOTO_EDIT's events 530 and 540), which the mod does
        /// not have.
        /// </summary>

        /// <summary>
        /// The usual start of a made floor (_GOTO_DNG's program 1000), and no program at all.
        /// </summary>
        private const int FloorStartProgram = 1000;
        private const int NoProgram = -1;
        private const int StoryFadeTicks = 30;
        private const int NoFloor = -1;

        /// <summary>
        /// The dungeon's map asks for the floor to go to, unless the event goes on in a room: the hall of the palace is the floor 0 itself.
        /// </summary>
        private const int EntranceFloorNumber = 0;

        /// <summary>
        /// npc_heal_cnt's period, the healer's ability (UseNpcAbility(10, 3)) and its share of the most life (AddRate(0.05)).
        /// </summary>
        private const int AllyHealPeriod = 150;
        private const int AllyHealAbility = 3;
        private const float AllyHealRate = 0.05f;
        private const int GateLockedMessage = 0;
        private const int GateProceedMessage = 10;
        private const int GateRidepodMessage = 20;
        private const int GateMonsterMessage = 21;

        /// <summary>
        /// RefreshParamater for the monster form: the badge's WHP drains 0.005 a tick (0.0025 with the 12th badge) and the 11th badge raises
        /// its attack and defence by a quarter.
        /// </summary>
        private const float MonsterFormDrain = 0.005f;
        private const float SlowerMonsterFormDrain = 0.0025f;

        /// <summary>
        /// RefreshParamater's robo_hp_drain: what the ridepod spends each tick with its core full.
        /// </summary>
        private const float RidepodDrain = 0.006f;
        private const float StrongerMonsterFormRate = 1.25f;

        /// <summary>
        /// The monster box's commands (MOS_SELECT_CMD_TRANSFORM, STATUS and CLASS_CHANGE: system messages 5302 to 5304) and where its windows
        /// open over the partner menu.
        /// </summary>
        private const string GateKeyPiece = "d01w10_5-m0";
        private const string GateBarPiece = "d01w10_4-m0";
        private const string GateSoundBank = "sp_030";
        private const int GateSoundKey = 2;
        private const int GateSoundBar = 0;
        private const int GateBarStart = 20;
        private const int GateBarTicks = 60;
        private const float GateBarRise = 80f;

        /// <summary>
        /// d01.stb's event 348, the locked room's door: Confirm in its box shows message 2500 of d01_1.mes and Square opens the item choice with the
        /// door key (Donny, helper 4, opens it by himself); then the door rises 80 over 60 frames to sp_030's sound 0 while the camera swings
        /// round behind it (func_46040), and what blocked the way and the camera is gone.
        /// </summary>
        private const int DoorEventNumber = 348;
        private const int DoorLockedMessage = 2500;
        private const int DoorHelper = 4;
        private const string DoorHelpText = "You just need to get through here, right?";
        private const string DoorPiece = "d01d01_00-m0";
        private const string DoorCollisionPiece = "d01da00-a";
        private const string DoorCameraPiece = "d01dv00-c";
        private const int DoorTicksLength = 60;
        private const float DoorRise = 80f;

        /// <summary>
        /// func_10990, a wrong item: Max or Monica turns to the camera in 6 frames, shakes the head and turns back once the script's delay is
        /// over (Max's 86 frames, Monica's 64).
        /// </summary>
        private const string RefusalMotion = "だめだめ";
        private const int RefusalTurnTicks = 6;
        private const int RefusalMaxTicks = 86;
        private const int RefusalMonicaTicks = 64;

        /// <summary>
        /// CheckEventFieldStart's treasure box: within 30 of the character (50 for the ridepod), unless the first monster of the priorities is
        /// closer than 200. The box's traps take 0.7 of the highest life, all of a weapon's WHP and a tenth of the ABS its next level asks.
        /// </summary>
        private const float TreasureDistance = 30f;
        private const float RidepodTreasureDistance = 50f;
        private const float TreasureMonsterDistance = 200f;
        private const float TreasurePoisonRate = 0.7f;
        private const float TreasureWeaponDamage = 999f;
        private const float TreasureAbsRate = 0.1f;

        /// <summary>
        /// func_19574's explosion: the battle bank's sound 11 and the effect 爆発 (its value 5, no character's own) 4 over the box's place.
        /// </summary>
        private const string ExplosionEffect = "爆発";
        private const int ExplosionSound = 11;
        private const int ExplosionValue = 5;
        private const int ExplosionOwner = -1;
        private const float ExplosionHeight = 4f;

        /// <summary>
        /// func_1446c: the sound of a box that opens, by dungeon from 0.
        /// </summary>
        private static readonly int[] ArrayTreasureOpenSound = { 0, 0, 0, 112, 0, 111, 110 };

        /// <summary>
        /// CRedMarkModel over the character by something to use: 1.3 times its height up, bobbing by 2 with the sine of an angle that turns by a
        /// sixteenth of a half turn a tick, turned toward the camera, its colour at 255.
        /// </summary>
        private const float RedMarkHeightRate = 1.3f;
        private const float RedMarkBob = 2f;
        private const float RedMarkTurn = MathHelper.Pi / 16f;

        /// <summary>
        /// The mark over a monster: twice its height up, less 32.
        /// </summary>
        private const float MonsterMarkHeightRate = 2f;
        private const float MonsterMarkDrop = 32f;

        /// <summary>
        /// AutoSetMonster tries until it finds a place; here a monster is left out after this many tries.
        /// </summary>
        private const int MonsterPlaceTries = 200;

        /// <summary>
        /// Ticks after the character falls before the floor starts again (the game's death event is not ported).
        /// </summary>
        private const int DeathTicks = 150;

        /// <summary>
        /// Event 1150 of the wood: its first talk with a pumpkin monster gives the Sundrop the sprout of the last floor needs.
        /// </summary>
        private const int MonsterTalkEvent = 1150;

        /// <summary>
        /// Those a scene of the scene editor names without a pack.
        /// </summary>
        private const string MaxSceneName = "Max";
        private const string MonicaSceneName = "Monica";
        private const int SundropMonsterNumber = 52;
        private const int SundropGivenFlag = 290;

        /// <summary>
        /// Event 1200 (d01sys func_16834): the message of the fallen character (func_9474: sysmes 60 + the character, 63 for the form), then
        /// _SET_FADE_OUT(30) and a wait of 30 frames before the party leaves the dungeon, or _MENU_CHARA_CHENGE opens the partner menu for the form.
        /// It has its music, and the ridepod breaks down.
        /// </summary>
        private const int FallenMessageBase = 60;
        private const int FallenMusic = 60;
        private const string BreakdownMotion = "故障";
        private const string BreakdownEffect = "ロボ故障";
        private const int FallenFadeTicks = 30;
        private const int FallenWaitTicks = 30;

        /// <summary>
        /// Program 1150's motions: the monster talks (会話) and both stand (立ち) once it has spoken.
        /// </summary>
        private const string TalkMotion = "会話";
        private const string TalkStandMotion = "立ち";

        /// <summary>
        /// The random circles (AutoSetTreasure): a hundred tries for each, more than 320 from the way in and 40 from the circles and stones.
        /// </summary>
        private const int CirclePlaceRetries = 100;
        private const float CircleStartDistance = 320f;
        private const float CirclePutDistance = 40f;

        /// <summary>
        /// Program 1120: the ridepod's and the form's refusal (d01_1.mes 22 and 23), moved 25 from the circle.
        /// </summary>
        private const int CircleRefusedRidepodMessage = 22;
        private const int CircleRefusedMonsterMessage = 23;
        private const float CircleRefusedPush = 25f;

        /// <summary>
        /// Program 1120's coin, in the script's frames (EventLoop resumes it once a tick, mgFrameRate's two fields): the ring's motions, the camera on the circle 30 up from 80 at speed 8, the coin
        /// from 30 under the circle to 40 over it, grown in 40 frames, spinning 0.6 a frame; sp_011's sounds (0 spin, 1 Angel, 2 Devil, 3 stop) and
        /// the hint at frame 30, the stop at the button or past 300 frames, 4 to 13 frames more before it slows by 0.9 a frame and stops on the
        /// face within 0.08 of the eye.
        /// </summary>
        private const string CircleRingLoopMotion = "ループ";
        private const string CircleRingVanishMotion = "消滅";
        private const float CoinCameraLift = 30f;
        private const float CoinCameraDistance = 80f;
        private const float CoinCameraSpeed = 8f;
        private const float CoinStartDrop = -30f;
        private const float CoinRiseHeight = 40f;
        private const int CoinRiseFrames = 30;
        private const float CoinRiseEase = 0.5f;
        private const int CrossfadeFrames = 15;
        private const float ScriptFrameSeconds = 1f / 30f;

        /// <summary>
        /// _SET_STATUSBAR_SHOW's speed in the floor's events.
        /// </summary>
        private const float EventStatusBarSpeed = 1f / 6f;

        /// <summary>
        /// CheckRunEvent's healing spring (COL_AREA_HEALING) and its 9999 points: all of the life.
        /// </summary>
        private const int AreaKindHealing = 8;
        private const float GroundProbeLift = 4f;
        private const string HealingEffectName = "\u901A\u5E38\u56DE\u5FA9";
        private const int HealingGlowTicks = 45;

        /// <summary>
        /// Program 1500 (a floor without monsters left) and func_114cc's messages of its medals.
        /// </summary>
        private const int FloorClearWaitTicks = 10;
        private const int FloorClearFadeFrames = 30;

        /// <summary>
        /// The light of the hour is set again twice a second; EditLoop's CrossFade(10) where the lights of the hours do not blend.
        /// </summary>
        private const int HourRefreshTicks = 15;
        private const int HourCrossfadeFrames = 10;
        private const int FloorClearMusic = 193;
        private const int FloorClearMessage = 2130;

        /// <summary>
        /// Program 1500's words about what can be played on the floor, and the flags that open Spheda and the fishing.
        /// </summary>
        private const int SphedaFloorMessage = 2100;
        private const int FishingFloorMessage = 2110;
        private const int BothGamesFloorMessage = 2120;
        private const int SphedaAskMessage = 2002;
        private const string MonicaSphedaAskText = "Move Monica to the Sphere?";
        private const int SphedaFlag = 317;
        private const int FishingFlag = 220;

        /// <summary>
        /// CSphida::Step: how near the ball the character strikes it, and how far it can be called from. The last program is for the last shot.
        /// </summary>
        private const float SphedaShotDistance = 40f;
        private const float SphedaMoveDistance = 160f;
        private const string SphedaWallName = "spheda";

        /// <summary>
        /// func_12ee8: the party goes to the middle of the ball's part, away from the treasure boxes, and the camera behind it.
        /// </summary>
        private const string PartPointName = "point";
        private const float SphedaBoxDistance = 30f;
        private const float SphedaBoxPush = 30.1f;
        private const int SphedaBoxPushes = 7;
        private const float SphedaCameraHeight = 30f;
        private const float SphedaCameraDistance = 100f;
        private const int FloorTaskMessage = 2700;
        private const int FloorRecordMessage = 2750;
        private const int FloorMedalMessage = 2760;
        private static readonly string[] ArraySealBrokenText = { "The Red Seal has been broken.", "The Blue Seal has been broken.",
            "The White Seal has been broken." };
        private const string FloorTwoMedalsText = "You got 2 Medals!";
        private const int SystemSoundMedal = 18;
        private static readonly Vector2 FloorNoticeAnchor = new Vector2(0.5f, 0.83f);

        /// <summary>
        /// FPMODEIN: the bubble place 19 of the help on a rod's points.
        /// </summary>
        private static readonly Vector2 RodPointsAnchor = new Vector2(0.5f, 0.375f);
        private const float CoinGrowFrames = 40f;
        private const float CoinSpinSpeed = 0.6f;
        private const int CoinSpinSound = 0;
        private const int CoinAngelSound = 1;
        private const int CoinStopSound = 3;
        private const int CoinSoundFrame = 10;
        private const int CoinHintFrame = 30;
        private const int CoinSpinFrames = 300;
        private const string CoinHintText = "It stops with X button.";
        private const int CoinStopFramesMinimum = 4;
        private const float CoinSlowRate = 0.9f;
        private const float CoinSnapRange = 0.08f;
        private const float CoinSideRange = 1f;
        private const int CoinSettleWait = 21;
        private const int CoinTeaseChance = 6;
        private const int CoinAngelTurnChance = 2;
        private const int CoinDevilTurnChance = 4;
        private const float CoinHalfTurn = 3.14f;
        private const float CoinQuarterTurn = 1.57f;
        private const int CoinTurnOverFrames = 8;
        private const int CoinTurnOverWait = 11;
        private const int CoinSpinHalfFrames = 6;
        private const int CoinSpinQuarterFrames = 3;
        private const int CoinBrightFrames = 30;
        private const float CoinBrightStep = 0.03f;

        /// <summary>
        /// The face's messages (2310 the Angel, 2320 the Devil) and what it did (2311 to 2329).
        /// </summary>
        private const int CoinAngelMessage = 2310;
        private const int CoinDevilMessageOffset = 10;
        private const int CoinPoisonMaxMessage = 2321;
        private const int CoinPoisonMonicaMessage = 2322;
        private const int CoinHalveMaxMessage = 2323;
        private const int CoinHalveMonicaMessage = 2324;
        private const int CoinHalveRidepodMessage = 2325;
        private const int CoinWrenchMessage = 2326;
        private const int CoinSwordMessage = 2327;
        private const int CoinGunMessage = 2328;
        private const int CoinArmbandMessage = 2329;

        /// <summary>
        /// RANDOM_CIRCLE trap numbers (userdata.hpp), GetRandomCircleTrapID's tables and SetRandamCircleStatus's rates; the ABS bonus falls as ten
        /// orbs from the third pickup (GetList(2)).
        /// </summary>
        private const int CircleTrapNone = 0;
        private const int CircleTrapAbsBonus = 1;
        private const int CircleTrapHeal = 2;
        private const int CircleTrapRepair = 3;
        private const int CircleTrapChest = 4;
        private const int CircleTrapPoison = 5;
        private const int CircleTrapHalveHP = 6;
        private const int CircleTrapWeaponDamage = 7;
        private const int CircleTrapMaxSubWHP = 8;
        private const int CircleTrapMaxMainWHP = 9;
        private const int CircleTrapMonicaSubWHP = 10;
        private const int CircleTrapMonicaMainWHP = 11;
        private static readonly int[] ArrayAngelTrap = { CircleTrapAbsBonus, CircleTrapHeal, CircleTrapRepair, CircleTrapChest };
        private static readonly int[] ArrayDevilTrap = { CircleTrapHalveHP, CircleTrapWeaponDamage };
        private const float CircleAbsBonusRate = 0.1f;
        private const float CircleHalveRate = 0.5f;
        private const int CircleAbsOrbCount = 10;
        private const int CircleOrbStart = 2;

        /// <summary>
        /// The ridepod's chain: the names of its parts, and GetRoboSoundFileName's banks (CH_0 then the arm's number plus 0x27, within 0x28
        /// to 0x32). StopVoice(10) keeps its voice quiet 10 ticks when a menu opens or the party changes.
        /// </summary>
        private const string RidepodLegPartName = "leg";
        private const string RidepodArmPartName = "arm";
        private const string RidepodBodyPartName = "body";
        private const string RidepodPackPartName = "bpack";
        private const int RidepodSoundOffset = 0x27;
        private const int RidepodFirstSoundBank = 0x28;
        private const int RidepodLastSoundBank = 0x32;
        private const int RidepodVoicePause = 10;

        /// <summary>
        /// The party's character files, the first starting on the floor.
        /// </summary>
        private static readonly string[] ArrayPartyCharacterPath = new string[] { "Max", "Monica", "Ridepod" };

        /// <summary>
        /// The scene's banks: se_battle_id and se_base_id (dng_main).
        /// </summary>
        private const string BattleSoundBank = "FG_000";

        private const int FirstFloorNumber = 1;

        /// <summary>
        /// StatusWarningSnd: every 20 ticks under 0.3 of the most life, twice as often under 0.15.
        /// </summary>
        private const int LowLifeSound = 10;
        private const int LowLifePeriod = 20;
        private const int VeryLowLifePeriodStart = 10;
        private const float LowLifeRate = 0.3f;
        private const float VeryLowLifeRate = 0.15f;

        /// <summary>
        /// The system bank (SY_000) and the menu's sounds of it (SYSTEM_SE_CURSOR, SYSTEM_SE_DECIDE, SYSTEM_SE_CANCEL, SYSTEM_SE_EQUIP).
        /// </summary>
        private const string SystemSoundBank = BrightSky2Content.SystemSoundBank;
        private const int SystemSoundCursor = 0;
        private const int SystemSoundDecide = 1;
        private const int SystemSoundPage = 2;
        private const int SystemSoundCancel = 5;
        private const int SystemSoundShutter = 11;
        private const int SystemSoundIdea = 14;
        private const int SystemSoundEquip = 8;
        private const int SystemSoundDenied = 0x1C;
        private const int SystemSoundParameterUp = 0x1E;

        /// <summary>
        /// The texts of the rod's page: what the points are for, the end of the page, the points given for good.
        /// </summary>
        private const int RodPointsMessage = 207;
        private const int RodPointsLeaveMessage = 208;
        private const int RodPointsKeepMessage = 209;

        /// <summary>
        /// CheckFishCondition's maps without fishing, and the lures' lengths (InitLureObj).
        /// </summary>
        private static readonly int[] ArrayNoFishingMap = { 0x7D, 0x63, 0x5F };
        private const string LureEndFrame = "obj1";
        private const float OtherLureLength = 4f;

        /// <summary>
        /// menu_item_swap_sndtbl: a pile picked up or swapped, an item put into a Gift Capsule.
        /// </summary>
        private const int SystemSoundSwap = 3;
        private const int SystemSoundGiftBox = 1;
        private const int SystemSoundAquarium = 6;
        private const int SystemSoundShieldKit = 0xF;

        /// <summary>
        /// allmenu.mes's messages of the item menu: too many items (150) and Discard's question (176).
        /// </summary>
        private const int TooManyItemsMessage = 150;
        private const int TooHeavyMessage = 180;
        private const int CoreFullMessage = 200;
        private const int NameRefusedMessage = 4052;
        private const int ThrowAwayMessage = 176;

        /// <summary>
        /// The lock-on diamond and the red mark are unlit with their frame colour at 255 on the PS2's 128 scale (MG_FRAME_ATTR_COLOR).
        /// </summary>
        private const float LockOnModelColor = 255f;

        /// <summary>
        /// DrawShadowActMonster's and CTreasureBox::DrawShadow's limits.
        /// </summary>
        private const float ShadowPlaneDrop = 20f;
        private const float MonsterShadowReach = 0.6f;
        private const float MonsterShadowAlpha = 0.6f;
        private const float BoxShadowDistance = 1000f;
        private const float BoxShadowLift = 2f;

        /// <summary>
        /// cam_table_dist for Max and Monica: the camera keeps between 110 and 140 from them on the ground.
        /// </summary>
        private const float CameraMinimumDistance = 110f;
        private const float CameraMaximumDistance = 140f;

        /// <summary>
        /// CCameraControl's own distances, which the town keeps.
        /// </summary>
        private const float TownCameraMinimumDistance = 100f;
        private const float TownCameraMaximumDistance = 160f;

        /// <summary>
        /// The camera that stays in its place is looked for every 16 ticks (FixCameraChgCnt).
        /// </summary>
        private const int FixedCameraTicks = 16;

        /// <summary>
        /// The players' own characters, cameras and menus: the first player's, the second's once somebody has asked to play (null before), the one the
        /// screen works for now, and those on the floor.
        /// </summary>
        private readonly PlayerSeat FirstSeat;

        /// <summary>
        /// Where the party is; a player alone in a house has another place.
        /// </summary>
        private readonly TownPlace MainPlace;
        private PlayerSeat SecondSeat;
        private PlayerSeat ActiveSeat;
        private readonly List<PlayerSeat> ListSeat;

        /// <summary>
        /// Somebody asked to be the second player. The seat is on the floor only where both can play: a dungeon, outside of the story's scenes.
        /// </summary>
        private bool IsSecondPlayerIn;
        private double SecondStartSeconds;
        private const int SeatCount = 2;

        /// <summary>
        /// The picture of each player's half of the screen.
        /// </summary>
        private readonly RenderTarget2D[] ArraySeatTarget;
        private const int SeatBorderWidth = 4;

        /// <summary>
        /// How long the second player holds Start to leave.
        /// </summary>
        private const double SecondLeaveSeconds = 1.5;

        /// <summary>
        /// Where the second player stands by the first one as it comes, and how a fallen one is helped up: the other one stays by its side three seconds.
        /// </summary>
        private const float SecondPlayerSide = 25f;
        private const float SecondPlayerProbe = 20f;
        private const float KeptPlaceDistance = 100f;
        private const float RescueDistance = 40f;
        private const float ArrivalShadeStep = 1f / 30f;

        /// <summary>
        /// The places behind a door both players go to: the train leaves from there, or the party's contests are held.
        /// </summary>
        private static readonly int[] ArraySharedHouseMap = { PalmBrinksRoom.StationMap, PalmBrinksRoom.EntranceMap, TownRoom.ContestMap, TownRoom.RaceStandMap,
            TownRoom.RacePoolMap };
        private const float RescueStep = 1f / 90f;
        private const int RescueWaitTicks = 60;
        private const float RescuedLifeRate = 1f / 3f;
        private const int BagStateFactor = 31;
        private const int WaitingTextTop = 396;
        private const int RescueTextTop = 150;
        private const int SeatTextShade = 0x80;
        private const int RescueGaugeLeft = 176;
        private const int RescueGaugeTop = 178;
        private const int RescueGaugeWidth = 160;
        private const int RescueGaugeHeight = 10;

        /// <summary>
        /// The pad's Start that let the second player go is still held.
        /// </summary>
        private bool IsStartHeld;

        /// <summary>
        /// The first player last played beside the other one as Max, and wants him again after the story has led the party its own way.
        /// </summary>
        private bool IsMaxFirst;
        private readonly List<string> ListLoadError;
        private readonly Dictionary<string, Animated3DModel> DicFloorModelByPath;
        private readonly Dictionary<string, GridMapTextures> DicMapTexturesByPath;
        private readonly Dictionary<string, DungeonCollisionMesh> DicMeshByPath;
        private readonly Random GameRandom;
        private readonly DungeonLighting Lighting;

        /// <summary>
        /// The light of the map on its treasure boxes.
        /// </summary>
        private readonly DungeonLighting BoxLighting;
        private GridFireEffect Fires;
        private DungeonShadows Shadows;

        /// <summary>
        /// The shadow of each body model that has one, or null where its file is missing.
        /// </summary>
        private readonly Dictionary<CharacterModel, ActionShadow> DicShadowByModel;
        private readonly ActionMonsters Monsters;
        private readonly ActionEffects Effects;
        private readonly Dictionary<string, CharacterModel> DicMonsterModelByPath;

        /// <summary>
        /// Monica's own model while she wears another one, null otherwise.
        /// </summary>
        private CharacterModel MonicaModel;
        private readonly Dictionary<int, Monster> DicMonsterByNumber;
        private readonly Dictionary<string, MonsterScript> DicMonsterScriptByPath;
        private readonly List<int> ListFloorMonster;
        private readonly List<int> ListFloorMonsterParam;
        private readonly ActionSounds Sounds;
        private readonly ActionBattleEffects BattleEffects;

        private AlphaTestEffect ModelEffect;
        private GridRoomScript RoomScript;

        /// <summary>
        /// The library map of the floor's group, and the name of the script RoomScript was read from.
        /// </summary>
        private GridFloorGroup FloorGroup;
        private string LayoutName;

        /// <summary>
        /// The dungeon the party is in and the library map of its floor.
        /// </summary>
        private GridDungeon Dungeon;
        private GridDungeonDefinition DungeonTables;
        private string FloorName;
        private readonly List<ActionPartyMember> ListPartyMember;

        /// <summary>
        /// The pages of the item menu: Max, Monica, the ridepod and the monster form.
        /// </summary>
        private const int PageCount = 4;

        /// <summary>
        /// How long an item used in the menu colours the member or the weapon of the lens, and the items that do it whoever they are used on.
        /// </summary>
        private const int ItemGlowTicks = 45;
        private const int RepairGlowTicks = 41;
        private static readonly int[] ArrayPartyGlowItem = { DarkCloud2ItemTable.ItemDoublePudding, DarkCloud2ItemTable.ItemResurrectionPowder,
            DarkCloud2ItemTable.ItemBoiledFish, DarkCloud2ItemTable.ItemMellowBanana };

        /// <summary>
        /// GetMainCharaModelName keeps a weapon's model number within 0 to 3.
        /// </summary>
        private const int HighestWeaponActionCode = 3;
        private readonly Dictionary<string, List<Weapon>> DicBuildUpTarget;

        /// <summary>
        /// The models of the grenades (ワイン樽弾 of Max's effects) and of the laser beams, or null when missing.
        /// </summary>
        private CharacterModel GrenadeModel;
        private CharacterModel LaserModel;

        /// <summary>
        /// The lock-on diamond (CLockOnModel's frame), or null when missing.
        /// </summary>
        private CharacterModel LockOnModel;
        private Texture2D SwordTrailTexture;
        private SwordAfterEffectMesh SwordTrailMesh;
        private ActionBulletMesh BulletMesh;
        private ActionEffectMesh EffectMesh;

        /// <summary>
        /// The fire of Mount Gundor over Heim Rada, and the steam of its geysers.
        /// </summary>
        private EmberRain Embers;
        private GeyserSteam Steam;
        private ActionSoundPlayer SoundPlayer;
        private ActionMusicPlayer MusicPlayer;
        private readonly ActionMusic Music;

        /// <summary>
        /// The floor's treasure boxes, what they may hold, and event 1100 on one of them; whether the character stands by something to use this
        /// update, and the red mark that says so.
        /// </summary>
        private readonly ActionTreasureBoxes TreasureBoxes;
        private readonly ActionTreasureEvent TreasureEvent;
        private readonly Random TreasureRandom;
        private readonly List<Vector3> ListMapBoxPosition;
        private DarkCloud2TreasureTable TreasureTable;
        private Monster MimicDefinition;
        private bool IsTreasureCameraMoved;
        private float RedMarkAngle;
        private CharacterModel RedMarkModel;

        /// <summary>
        /// Monica's monster forms loaded so far, by monster number.
        /// </summary>
        private readonly Dictionary<int, ActionPartyMember> DicMonsterFormByNumber;

        /// <summary>
        /// Program 1120's coin: it spins until the button (or 300 frames), slows to a face, may be turned once more, then shows its face and what
        /// it did.
        /// </summary>
        private enum CoinSteps { Spin, Slow, Settle, Tease, Brighten, FaceMessage, TrapMessage }

        private MenuMessageBank EventMessages;
        private SphedaBoard ShotBoard;
        private DungeonCollisionMesh SphedaWallMesh;
        private bool IsSphedaAskDue;

        /// <summary>
        /// The dungeon's talk file (@param, then the lines): what each placed monster says to Monica in its form; the monster talking.
        /// </summary>
        private StoryEventTexts MonsterTalkTexts;
        private ActionMonster TalkingMonster;
        private int FloorNumber;
        private bool IsGateOpen;
        private MenuMessageBank DungeonMessages;
        private GameTime LastGameTime;
        private int FloorSeed;
        private BrightSky2Interface HudInterface;
        private MenuMessageBank MenuMessages;

        /// <summary>
        /// The story's flag of a weapon once built up.
        /// </summary>
        private const int BuiltUpFlag = 0x31;

        /// <summary>
        /// What the command window was opened on: a weapon of the member with its place in the bag, or an item pile with its slot of the bag. The
        /// places are NoCommandPlace for what the member holds or for an active item.
        /// </summary>
        private const int NoCommandPlace = -1;

        /// <summary>
        /// The townspeople who can join (npc1.cfg).
        /// </summary>
        private DarkCloud2Townspeople Townspeople;

        /// <summary>
        /// The shops' menu, what the whole party has to trade, the music of the shops (BG_050) and the mall's box of the scene the Himarra Badge starts.
        /// </summary>

        /// <summary>
        /// The Aquarium item's tanks, and the hours their fish live by: a tick of play is 0.00088 hour (CEditMap's clock).
        /// </summary>
        private DarkCloud2AquariumMenu AquariumMenu;
        private DarkCloud2RaceFishMenu RaceFishMenu;

        /// <summary>
        /// The pools of the room the party is in, or null.
        /// </summary>
        private bool IsRaceDue;
        private DarkCloud2FishRace FishRace;
        private DarkCloud2FishRaceView RaceView;

        /// <summary>
        /// The train's shooting game, asked for by the event before it.
        /// </summary>
        private bool IsTrainBattleDue;
        private TrainBattle ShootingGame;
        private TrainBattleView ShootingGameView;
        private readonly TrainBattlePad ShootingGamePad;
        private DarkCloud2RivalFish Rivals;
        private MenuMessageBank RaceLines;
        private const int SteamOffsetX = 40;
        private const double TankRefreshSeconds = 0.5;
        private const double TankUnitsPerSecond = 60.0;
        private const float AquariumMusicRate = 0.6f;
        private const string RoastedNameStart = "Grilled ";
        private double TankRefreshTime;
        private DarkCloud2PartyGoods PartyGoods;
        private const int ShopMusic = 50;

        /// <summary>
        /// The music of the menus the title opens (TITLE_MODE_MENU).
        /// </summary>
        private const int TitleMenuMusic = 48;
        private const string HimarraEventBox = "e277";

        /// <summary>
        /// The part of a point of energy the ridepod has spent.
        /// </summary>
        private float SpentEnergy;

        /// <summary>
        /// How dark the floor still is while it fades in after the partner menu (0 to 1).
        /// </summary>
        private Dictionary<string, Texture2D> DicMiniMapSheet;
        private readonly ActionDamageScores DamageScores;
        private readonly PartyBag Bag;

        /// <summary>
        /// The floor's medals, title, victory scene and healing spring (null without one); the messages still to show and whether each comes with
        /// the medals' sound.
        /// </summary>
        private readonly ActionFloorTask FloorTask;
        private readonly List<string> ListNoticeText;
        private readonly List<bool> ListNoticeMedal;
        private ActionFloorTitle FloorTitle;
        private ActionFloorClear FloorClear;
        private ActionHealingSpring HealingSpring;
        private DarkCloud2ItemTable ItemTable;
        private readonly ActionLifeGauge BossLifeGauge;
        private readonly Dictionary<string, CharacterModel> DicWeaponModelByPath;
        private readonly Dictionary<string, CharacterModel> DicStatusModelByPath;
        private readonly List<Vector3> ListMapMonsterPosition;
        private readonly List<bool> ListMapMonsterBlink;
        private readonly List<Vector3> ListMapCirclePosition;
        private readonly List<Vector3> ListMapGeostonePosition;
        private readonly List<Vector3> ListMapPartnerPosition;

        /// <summary>
        /// The random circles of the floor and event 1120's models: the ring that vanishes (event/dng/ring.chr) and the coin
        /// (randomcoin.chr), the scene's brightness (_BSCN_SET_BLIGHT_RATE) and where the camera was heading before it.
        /// </summary>
        private readonly ActionRandomCircles RandomCircles;
        private readonly ActionGeoStone GeoStone;
        private readonly Random CircleRandom;
        private readonly List<float> ListCoinTurn;
        private readonly List<int> ListCoinTurnFrames;
        private CharacterModel EventRingModel;
        private ActionMotion EventRingMotion;
        private CharacterModel CoinModel;
        private CoinSteps CoinStep;
        private int CoinFrame;
        private int CoinStopFrame;
        private int CoinWait;
        private Vector3 CirclePosition;
        private Vector3 CoinPosition;
        private float CoinScale;
        private float CoinAngle;
        private float CoinSpeed;
        private float CoinFrontAngle;
        private int CoinSide;
        private int CoinTrap;
        private float CoinAbsBonus;
        private float CoinTurnFrom;
        private float CoinTurnTo;
        private int CoinTurnFrame;
        private bool IsCoinStopPressed;
        private float SceneBrightness;
        private int CoinMoveCount;
        private int CoinEaseFrames;
        private Vector3 CoinMoveSpeed;
        private Vector3 CoinEaseSpeed;
        private Vector3 CoinEaseAcceleration;

        /// <summary>
        /// The target the screen is being drawn into, whose picture the water of the village bends; null while it goes straight to the screen.
        /// </summary>
        private RenderTarget2D ActiveScreenTarget;

        /// <summary>
        /// A scene of the scene editor in place of one of the scripts'.
        /// </summary>
        private StoryScene EditedStory;

        /// <summary>
        /// The player whose event plays that scene.
        /// </summary>
        private PlayerSeat EditedSeat;
        private const int FirstEditedNumber = 1000;
        private int PendingFloor;

        /// <summary>
        /// The boss room the party is in, or null on a made floor.
        /// </summary>
        private BossRoom ActiveBossRoom;

        /// <summary>
        /// The finished room a story event goes on in, null for the one its floor starts in.
        /// </summary>
        private BossRoom PendingBossRoom;

        /// <summary>
        /// The Fish Monster Swamp among the floors of the wood, and where the station's map of them opens.
        /// </summary>
        private const int SwampFloorNumber = 6;

        /// <summary>
        /// The pad's select button: from the walk in the village to its edition, and back.
        /// </summary>
        private const Keys VillageEditKey = Keys.G;
        private const Keys SaveKey = Keys.F5;
        private const int FloorChoiceX = 200;
        private const int FloorChoiceY = 120;

        /// <summary>
        /// The villages as the party builds them, the one it is in or was in last, and the made parts they share.
        /// </summary>
        private readonly List<VillagePlace> ListVillage;
        private VillagePlace ActiveVillage;
        private readonly Dictionary<int, int> DicMadePartCount;
        private bool IsVillageEditDue;

        /// <summary>
        /// The people of Jurak Mall, null anywhere else, and the treasure boxes of the finished maps.
        /// </summary>
        private MapPeopleTable PeopleTable;

        /// <summary>
        /// Max's camera, the photos of the party and what they lead to.
        /// </summary>
        private readonly PhotoRecord Photos;
        private readonly DonnyPrizes Prizes;
        private InventionTables InventionLists;
        private GridMapTitles MapTitles;
        private PhotoNames PhotoTitles;

        /// <summary>
        /// The fishing, what it draws, the motions of Max with a rod, and the weapon the rod took the place of (pre_equip).
        /// </summary>
        private DarkCloud2FishingGame Fishing;
        private DarkCloud2FishingView FishingView;
        private readonly DarkCloud2RodPoints RodPoints;
        private StoryEventPack AnglerPack;

        /// <summary>
        /// The export of the angler's motions, read once for all the clothes Max wears.
        /// </summary>
        private SharpGLTF.Schema2.ModelRoot AnglerMotions;
        private OwnedWeapon ReplacedWeapon;
        private bool IsZoomLatched;
        private PhotoLens Lens;
        private bool IsPhotoDrawn;

        /// <summary>
        /// The main menu (Triangle) with its Options page and its world map, and the dungeon the world map asks the floor of.
        /// </summary>
        private DarkCloud2Options Options;
        private GridDungeon WorldDungeon;
        private const int MoveKnownFlag = 54;
        private const int FutureHolesFlag = 0x258;
        private const int FutureHealedFlag = 0x2E0;
        private const float EyeTargetDistance = 10f;
        private const Keys InventionKey = Keys.I;

        /// <summary>
        /// The main menu's Help, which the party reads with its Help Receiver.
        /// </summary>
        private DarkCloud2MoviePlayer Movies;
        private const Keys HelpKey = Keys.H;

        /// <summary>
        /// R2 of the game: the view from the character's eye.
        /// </summary>
        private const Keys EyeKey = Keys.T;

        /// <summary>
        /// The programs that explain something the first time it happens, and the flags that tell they did (IsEventRun): the random stones, a level of a
        /// weapon, the Ridepod's wheels, and Monica's magic sword. The stones' program sets its flag itself.
        /// </summary>
        private const int StoneGuideProgram = 2500;
        private const int StoneGuideFlag = 0x32;
        private const int LevelGuideProgram = 2520;
        private const int LevelGuideFlag = 0x34;
        private const int WheelGuideProgram = 2530;
        private const int WheelGuideFlag = 0x35;
        private const int SwordGuideProgram = 2540;
        private const int SwordGuideFlag = 0x3B;

        /// <summary>
        /// What Max or Monica reads in a book; the numbers after are for a screen and a writing.
        /// </summary>
        private const int BookIdeaMessage = 3000;
        private const int BookPlainMessage = 3003;
        private const int BookMonicaMessage = 3013;

        /// <summary>
        /// The stations the train may take the party to.
        /// </summary>
        private readonly List<TrainStop> ListStation;

        /// <summary>
        /// Who stands at the Chinese Stand now, and whether the screen is dark for the next one to come.
        /// </summary>
        private const int StandFadeOutTicks = 18;
        private const int StandFadeInTicks = 20;
        private const float LadderFootDistance = 20f;
        private const float LadderTopDistance = 14.5f;
        private const int SystemSoundItemFound = 0x12;
        private const string PlugDustEffect = "砂煙2";
        private const float PlugDustSize = 8f;
        private readonly List<int> ListGeostone;
        private readonly VillageMenuPad VillagePad;
        private const int TreeWishFlag = 0x21;
        private const int GeostoneProgram = 1130;
        private const int GeostonesPerDungeon = 100;
        private const int TreeToldFlag = 0x22;
        private const int TreeWishProgram = 507;
        private const int FutureChangeProgram = 310;

        /// <summary>
        /// The map of a dungeon, and whether an event ends on it.
        /// </summary>
        private DarkCloud2FloorMap FloorMap;

        /// <summary>
        /// The model loaded for a page of the Monster Notes alone, freed with the page.
        /// </summary>
        private bool IsFloorMapDue;
        private bool IsStationChoiceOpen;

        /// <summary>
        /// The save menu, opened by a save point, by the player's key or by the title's Continue, and the title's menu, null once the game runs.
        /// </summary>
        private BrightSky2SaveMenu SaveMenu;
        private readonly bool IsBackToTitle;
        private BrightSky2StartMenu StartMenu;
        private DarkCloud2ClothesMenu ClothesMenu;

        /// <summary>
        /// Monica wears at the castle what was chosen for her, and not the clothes of a princess.
        /// </summary>
        private bool AreMonicaClothesChosen;

        /// <summary>
        /// The party is in the clothes of the end of the story (GetItemFileName), from the place built after its flag was set.
        /// </summary>
        private bool AreLateClothesWorn;
        private MessageWindow MenuWindow;
        private Texture2D WindowSheet;

        /// <summary>
        /// save->play_time.
        /// </summary>
        private double PlaySeconds;
        private readonly WorldClock Clock;

        /// <summary>
        /// The board to type a name or an event's keyword on.
        /// </summary>
        private bool IsKeywordAsked;

        /// <summary>
        /// Spheda's nine holes, which the title's extras open in place of the story, null in the story.
        /// </summary>
        private SphedaTour Tour;
        private SphedaTourMenu TourMenu;
        private SphedaScoreCard TourCard;
        private const Keys TourCardKey = Keys.Enter;

        /// <summary>
        /// The title's Free Race, null in the game and in Spheda's holes: its menu, and the tent of Palm Brinks' square with the program it starts on.
        /// </summary>
        private DarkCloud2FreeRaceMenu FreeRaceMenu;
        private const string RaceTentName = "i03h04";
        private const int RaceTentProgram = 100;
        private const int PasswordMessage = 211;
        private const int SphedaAwayProgram = 3003;
        private GridLensFlare LensFlare;
        private GridDepthBlur DepthBlur;

        /// <summary>
        /// The pictures of the characters and the monsters that move by themselves.
        /// </summary>
        private ModelMovingPictures MovingPictures;
        private int HourTicks;

        /// <summary>
        /// The map of the town a story event asked for, the program the place it asked for starts with, and the program of the place the party is in.
        /// </summary>
        private TownRoom PendingTownRoom;

        /// <summary>
        /// The party comes to a map from an event, which may have put it where it then stands there.
        /// </summary>
        private bool IsPlaceKept;
        private GridDungeon PendingDungeon;

        /// <summary>
        /// The items a story event wants from the item board, and the point its camera looks at in the place of the player.
        /// </summary>
        private List<int> ListEventItem;
        private bool IsEventItemUsedUp;

        /// <summary>
        /// The item chosen is a fish for the contest's scales.
        /// </summary>
        private bool IsWeighing;
        private bool HasEventCameraFollow;
        private Vector3 EventCameraFollow;
        private int PendingProgram;

        /// <summary>
        /// The shop takes its usual look once the event running in it is over.
        /// </summary>
        private Dictionary<string, Texture2D> DicEventPictureByName;
        private readonly List<Vector3> ListGiftMarkPosition;

        /// <summary>
        /// The models of the party's chains by path (the ridepod's legs and parts, loaded once whatever pieces are fitted).
        /// </summary>
        private readonly Dictionary<string, CharacterModel> DicChainModelByPath;
        private readonly ActionRidepodVoice RidepodVoice;

        public BrightSky2Screen()
            : this(false)
        {
        }

        /// <summary>
        /// The title again, without who made the game before it.
        /// </summary>
        private BrightSky2Screen(bool IsBackToTitle)
        {
            this.IsBackToTitle = IsBackToTitle;
            GameRandom = new Random();
            Monsters = new ActionMonsters(GameRandom);
            FirstSeat = new PlayerSeat(true, Monsters.Vibration);
            MainPlace = new TownPlace(null, new List<int>());
            FirstSeat.Place = MainPlace;
            SecondSeat = null;
            ActiveSeat = FirstSeat;
            ListSeat = new List<PlayerSeat>();
            ListSeat.Add(FirstSeat);
            ArraySeatTarget = new RenderTarget2D[SeatCount];
            IsSecondPlayerIn = false;
            SecondStartSeconds = 0;
            IsStartHeld = false;
            IsMaxFirst = true;
            EditedSeat = FirstSeat;
            ListLoadError = new List<string>();
            DicFloorModelByPath = new Dictionary<string, Animated3DModel>();
            DicMapTexturesByPath = new Dictionary<string, GridMapTextures>();
            DicMeshByPath = new Dictionary<string, DungeonCollisionMesh>();
            Lighting = new DungeonLighting();
            BoxLighting = new DungeonLighting();
            DicShadowByModel = new Dictionary<CharacterModel, ActionShadow>();
            Lighting.Ambient = new Vector3(CharacterModel.FullIntensity, CharacterModel.FullIntensity, CharacterModel.FullIntensity);
            ShootingGamePad = new TrainBattlePad();
            ShootingGame = null;
            IsTrainBattleDue = false;
            RodPoints = new DarkCloud2RodPoints();
            DicMonsterModelByPath = new Dictionary<string, CharacterModel>();
            MonicaModel = null;
            DicMonsterByNumber = new Dictionary<int, Monster>();
            DicMonsterFormByNumber = new Dictionary<int, ActionPartyMember>();
            IsFormDeathMenu = false;
            FloorEventStep = FloorEventSteps.None;
            FloorEventTicks = 0;
            DicMonsterScriptByPath = new Dictionary<string, MonsterScript>();
            Effects = new ActionEffects(Monsters.Primitives, DicMonsterModelByPath, DicMonsterScriptByPath);
            Effects.Monsters = Monsters;
            LensEffects = new ActionEffects(Monsters.Primitives, DicMonsterModelByPath, DicMonsterScriptByPath);
            LensEffects.Monsters = Monsters;
            Monsters.Effects = Effects;
            Sounds = new ActionSounds();
            BattleEffects = new ActionBattleEffects(GameRandom);
            Monsters.Sounds = Sounds;
            Monsters.BattleEffects = BattleEffects;
            Monsters.BattleSoundBank = BattleSoundBank;
            Effects.Sounds = Sounds;
            Effects.BattleSoundBank = BattleSoundBank;
            LensEffects.Sounds = Sounds;
            LensEffects.BattleSoundBank = BattleSoundBank;
            ListFloorMonster = new List<int>();
            ListFloorMonsterParam = new List<int>();
            MonsterTalkTexts = null;
            FloorNumber = FirstFloorNumber;
            Dungeon = GridDungeon.GetDungeon(GridDungeon.FirstDungeon);
            FloorName = string.Empty;
            GateStep = GateSteps.None;
            GateTicks = -1;
            RefusalTicks = -1;
            Music = new ActionMusic();
            LowLifeTicks = 0;
            IsGateOpen = false;
            IsGateTouched = false;
            GateEvent = null;
            IsConfirmLatched = false;
            IsSquareLatched = false;
            IsCancelLatched = false;
            LastGameTime = new GameTime();
            TickTimeLeft = 0;
            FloorSeed = 0;
            DeadTicks = 0;
            DamageScores = new ActionDamageScores();
            Bag = new PartyBag();
            Photos = new PhotoRecord();
            Prizes = new DonnyPrizes(Photos);
            IsPhotoDrawn = false;
            FloorTask = new ActionFloorTask();
            Monsters.FloorTask = FloorTask;
            ListNoticeText = new List<string>();
            ListNoticeMedal = new List<bool>();
            HealingSpring = null;
            ItemTable = null;
            Monsters.DamageScores = DamageScores;
            BossLifeGauge = new ActionLifeGauge(0);
            ListPartyMember = new List<ActionPartyMember>();
            DicBuildUpTarget = new Dictionary<string, List<Weapon>>();
            ActiveMember = null;
            DicWeaponModelByPath = new Dictionary<string, CharacterModel>();
            DicStatusModelByPath = new Dictionary<string, CharacterModel>();
            ListMapMonsterPosition = new List<Vector3>();
            ListMapMonsterBlink = new List<bool>();
            ListMapCirclePosition = new List<Vector3>();
            ListMapGeostonePosition = new List<Vector3>();
            ListMapPartnerPosition = new List<Vector3>();
            RandomCircles = new ActionRandomCircles();
            GeoStone = new ActionGeoStone();
            CircleRandom = new Random();
            ListCoinTurn = new List<float>();
            ListCoinTurnFrames = new List<int>();
            SceneBrightness = 1f;
            CoinMoveCount = 0;
            CoinEaseFrames = 0;
            CrossfadeTimeLeft = 0f;
            CrossfadeTime = CrossfadeFrames * ScriptFrameSeconds;
            CrossfadeTarget = null;
            DissolvedTarget = null;
            LensFlare = null;
            DepthBlur = null;
            MovingPictures = null;
            ActiveScreenTarget = null;
            TreasureRandom = new Random();
            TreasureBoxes = new ActionTreasureBoxes();
            TreasureEvent = new ActionTreasureEvent(TreasureBoxes, Sounds, TreasureRandom);
            ListMapBoxPosition = new List<Vector3>();
            IsRedMarkShown = false;
            RedMarkAngle = 0f;
            ActiveTownRoom = null;
            LeftMapNumber = 0;
            ListVillage = VillagePlace.CreateVillages(ListLoadError);
            ActiveVillage = ListVillage[VillagePlace.SindainNumber];
            DicMadePartCount = new Dictionary<int, int>();
            ListStation = new List<TrainStop>();
            IsStationChoiceOpen = false;
            IsVillageEditDue = false;
            ListGeostone = new List<int>();
            StandResident = VillagePlacedPart.NoResident;
            IsStandFading = false;
            PeopleOfMap = null;
            PeopleTable = null;
            ShownResident = VillagePlacedPart.NoResident;
            PendingHouseBox = null;
            VillagePad = new VillageMenuPad();
            IsFloorMapDue = false;
            SaveMenu = null;
            Inventions = null;
            Memo = null;
            PartyGoods = null;
            StartMenu = null;
            ClothesMenu = null;
            AreMonicaClothesChosen = false;
            AreLateClothesWorn = false;
            MapSavePoint = null;
            PlaySeconds = 0;
            Clock = new WorldClock();
            HourTicks = 0;
            TankRefreshTime = 0;
            Sky = null;
            EntryProgram = FloorStartProgram;
            IsShopWalkDue = false;
            DoorEvent = null;
            DoorTicks = -1;
            ListGiftMarkPosition = new List<Vector3>();
            DicChainModelByPath = new Dictionary<string, CharacterModel>();
            RidepodVoice = new ActionRidepodVoice();
        }

        public override void Load()
        {
            ModelEffect = new AlphaTestEffect(GraphicsDevice);
            Camera = new GridFloorCamera(GraphicsDevice.Viewport.AspectRatio, CameraMinimumDistance, CameraMaximumDistance);

            foreach (string PartyCharacterPath in ArrayPartyCharacterPath)
            {
                ActionPartyMember NewMember = LoadPartyMember(PartyCharacterPath);
                if (NewMember != null)
                {
                    ListPartyMember.Add(NewMember);
                }
            }

            if (ListPartyMember.Count == 0)
            {
                return;
            }

            ItemTable = new DarkCloud2ItemTable(ListLoadError);
            Monsters.WeaponEffects = new WeaponEffects(ListLoadError);
            PartyGoods = new DarkCloud2PartyGoods(Bag, ItemTable, ListPartyMember, ArrayPartyCharacterPath);
            PartyGoods.RefreshWeaponCount();

            ActiveMember = ListPartyMember[0];
            MenuMember = ActiveMember;
            SetActiveWeapons();

            HudInterface = new BrightSky2Interface(GraphicsDevice, ListLoadError);
            Monsters.SparePictures = new MonsterSparePictures(GraphicsDevice, ListLoadError);
            MovingPictures = new ModelMovingPictures(GraphicsDevice);
            LensFlare = new GridLensFlare(GraphicsDevice);
            DepthBlur = new GridDepthBlur(GraphicsDevice);
            Monsters.Bag = Bag;
            Monsters.ItemTable = ItemTable;
            CreateActiveItems();
            FloorTitle = new ActionFloorTitle(HudInterface, BrightSky2Interface.LoadSheet(GraphicsDevice,
                BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.SecondFramePicture), ListLoadError));
            FloorClear = new ActionFloorClear(HudInterface, BrightSky2Interface.LoadSheet(GraphicsDevice,
                BrightSky2Content.GetTexturePath(BrightSky2Content.EventTextureFolder, BrightSky2Content.FloorClearPicture), ListLoadError));
            DicMiniMapSheet = new Dictionary<string, Texture2D>();
            WindowSheet = BrightSky2Interface.LoadSheet(GraphicsDevice,
                BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.WindowPicture), ListLoadError);
            MenuWindow = new MessageWindow(HudInterface, WindowSheet);
            CreateSeatBoards();
            DicEventPictureByName = new Dictionary<string, Texture2D>();
            PendingFloor = NoFloor;
            PendingTownRoom = null;
            IsPlaceKept = false;
            PendingDungeon = Dungeon;
            ListEventItem = new List<int>();
            IsEventItemUsedUp = false;
            HasEventCameraFollow = false;
            EventCameraFollow = Vector3.Zero;
            SavedCameraHeight = 0f;
            StoryBox = null;
            ShotBoard = new SphedaBoard(HudInterface);
            SphedaWallMesh = GridCollisionMesh.Read(BrightSky2Content.DataPath + BrightSky2Content.SphedaCollisionPath);
            Movies = new DarkCloud2MoviePlayer(GraphicsDevice, Content, HudInterface);
            StoryEvents = new StoryEventPlayer(this, HudInterface, MenuWindow, WindowSheet, Sounds, Music, Effects, Movies, new StoryEventRecord(StoryEventPlayer.ChannelProgress));
            EditedStory = new StoryScene(this, Music);
            StoryEvents.Fishing = new StoryEventFishing(this, StoryEvents, new DarkCloud2FishPrizes(ListLoadError));
            Monsters.EventClock = StoryEvents.Stopwatch;
            Effects.EventScene = StoryEvents.Scene;
            LensEffects.EventScene = StoryEvents.Scene;
            PartyGoods.StoryEvents = StoryEvents;
            MenuMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName,
                HudInterface.Font, false, ListLoadError);
            Townspeople = new DarkCloud2Townspeople(ListLoadError);
            PeopleTable = new MapPeopleTable(ListLoadError);
            InventionLists = new InventionTables(ListLoadError);
            FishingView = new DarkCloud2FishingView(GraphicsDevice, HudInterface, GetTackleModel(DarkCloud2FishingContent.RodName),
                GetTackleModel(DarkCloud2FishingContent.LureRodName), GetTackleModel(DarkCloud2FishingContent.CursorName),
                GetTackleModel(DarkCloud2FishingContent.FloatName), GetTackleModel(DarkCloud2FishingContent.HookName), ListLoadError);
            Lens = new PhotoLens(GraphicsDevice);

            if (CheckFile(BrightSky2Content.SwordTrailTexturePath))
            {
                FileStream TextureStream = new FileStream(BrightSky2Content.SwordTrailTexturePath, FileMode.Open, FileAccess.Read);
                SwordTrailTexture = Texture2D.FromStream(GraphicsDevice, TextureStream);
                TextureStream.Close();
                SwordTrailMesh = new SwordAfterEffectMesh(GraphicsDevice, SwordTrailTexture);
            }

            Shadows = new DungeonShadows(GraphicsDevice, DungeonShadows.GridFloorShade);
            BulletMesh = new ActionBulletMesh(GraphicsDevice);
            EffectMesh = new ActionEffectMesh(GraphicsDevice);
            Fires = new GridFireEffect(GraphicsDevice);
            Embers = new EmberRain(GraphicsDevice, BrightSky2Interface.LoadSheet(GraphicsDevice,
                BrightSky2Content.GetTexturePath(BrightSky2Content.EventTextureFolder, BrightSky2Content.EmberPicture), ListLoadError));
            Steam = new GeyserSteam(GraphicsDevice, BrightSky2Interface.LoadSheet(GraphicsDevice,
                BrightSky2Content.GetTexturePath(BrightSky2Content.EventTextureFolder, BrightSky2Content.GeyserPicture), ListLoadError));
            if (FMODSystem != null && FMOD.SoundSystem.AudioFound)
            {
                SoundPlayer = new ActionSoundPlayer(FMODSystem.System);
                MusicPlayer = new ActionMusicPlayer(FMODSystem.System, Music);
            }

            foreach (ActionPartyMember LoadedMember in ListPartyMember)
            {
                LoadEffects(LoadedMember.Character.ListEffect);
                MonsterEffect GrenadeEffect = LoadedMember.Character.GetEffect(ActionGunShots.GrenadeModelEffectName);
                if (GrenadeModel == null && GrenadeEffect != null && GrenadeEffect.ModelPath != string.Empty)
                {
                    GrenadeModel = GetMonsterModel(GrenadeEffect.ModelPath);
                }
            }

            LaserModel = GetMonsterModel(BrightSky2Content.LaserModelPath);
            LockOnModel = GetMonsterModel(BrightSky2Content.LockOnModelPath);
            DungeonMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.DungeonMessagePath, HudInterface.Font, true, ListLoadError);
            RandomCircles.SetModel(GetMonsterModel(BrightSky2Content.FloorCircleModelPath),
                ActionRandomCircles.ReadMotionKeys(BrightSky2Content.DataPath + BrightSky2Content.FloorCircleScriptPath, ListLoadError));
            EventRingModel = GetMonsterModel(BrightSky2Content.RandomCircleModelPath);
            GeoStone.SetCharacter(LoadEventCharacter(ActionGeoStone.PackPath));
            EventRingMotion = ActionRandomCircles.ReadMotionKeys(BrightSky2Content.DataPath + BrightSky2Content.RandomCircleScriptPath, ListLoadError);
            CoinModel = GetMonsterModel(BrightSky2Content.RandomCoinModelPath);
            EventMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.EventMessageName,
                HudInterface.Font, true, ListLoadError);
            Fishing = new DarkCloud2FishingGame(Camera, Sounds, Music, Bag, ItemTable, EventMessages, FloorTask,
                new ActionCommandWindow(HudInterface, MenuWindow, ListLoadError), Monsters.Vibration, ListLoadError);
            Fishing.StoryEvents = StoryEvents;
            LoadTreasure();
            MapSavePoint = new SavePoint(LoadEventCharacter(BrightSky2Content.SavePointPackPath), LoadEventCharacter(BrightSky2Content.SaveBookPackPath));
            FloorMap = new DarkCloud2FloorMap(GraphicsDevice, HudInterface, MenuWindow, ItemTable, ListLoadError);
            SaveMenu = new BrightSky2SaveMenu(GraphicsDevice, HudInterface, MenuWindow, CommandWindow, MenuMessages, ListLoadError);
            MapTitles = new GridMapTitles(ListLoadError);
            PhotoTitles = new PhotoNames(InventionLists, Townspeople, MapTitles, this);
            Options = new DarkCloud2Options();
            CreateSeatMenus();
            IsKeywordAsked = false;
            SpentEnergy = 0f;
            AquariumMenu = new DarkCloud2AquariumMenu(GraphicsDevice, Content, HudInterface, MenuWindow, Bag, ItemTable,
                NameBoard, GameRandom, ListLoadError);
            RaceFishMenu = new DarkCloud2RaceFishMenu(HudInterface, MenuWindow, MenuMessages, AquariumMenu.Board, ItemTable, ListLoadError);
            RaceView = new DarkCloud2FishRaceView(GraphicsDevice, HudInterface, AquariumMenu.Models, EffectMesh);
            ShootingGameView = new TrainBattleView(GraphicsDevice, HudInterface, ListLoadError);
            Rivals = new DarkCloud2RivalFish(GameRandom, ListLoadError);
            RaceLines = new MenuMessageBank(BrightSky2Content.DataPath + DarkCloud2FishRaceContent.MessagePath, HudInterface.Font, false, ListLoadError);
            SetDungeon(Dungeon);
            BrightSky2SaveFile[] ArraySaveFile = BrightSky2SaveFile.ReadAll();
            bool HasSave = BrightSky2SaveFile.GetNewestSlot(ArraySaveFile) != BrightSky2SaveFile.NoSlot;
            GridFloor TitleFloor = new GridFloor(GraphicsDevice, Content, BossRoom.GetRoom(DarkCloud2TitleScene.MapName), 0, FloorNumber, GridFloor.DefaultHour,
                new GridRoomScript(), DicFloorModelByPath, DicMeshByPath, DicMapTexturesByPath);
            DarkCloud2TitleScene TitleScene = new DarkCloud2TitleScene(TitleFloor, CreateSky(TitleFloor, false), Camera);
            StartMenu = new BrightSky2StartMenu(GraphicsDevice, HudInterface, MenuWindow, Movies, TitleScene, Sounds, Music, HasSave, BrightSky2SaveFile.IsTourOpen(ArraySaveFile),
                BrightSky2SavedParty.IsRaceKnown(BrightSky2SavedParty.ReadAll(ArraySaveFile)), ListLoadError);
            if (IsBackToTitle)
            {
                StartMenu.Restart(false);
            }

            ClothesMenu = new DarkCloud2ClothesMenu(GraphicsDevice, HudInterface, MenuWindow, MenuMessages, ItemTable, ListLoadError);
        }

        /// <summary>
        /// The gauges, the board and the windows of the active seat.
        /// </summary>
        private void CreateSeatBoards()
        {
            StatusBoard = new ActionStatusBoard();
            MiniMap = new ActionMiniMap();
            ItemMenu = new ActionItemMenu(GraphicsDevice, HudInterface, MenuWindow, Monsters.WeaponEffects, ListLoadError);
            CommandWindow = new ActionCommandWindow(HudInterface, MenuWindow, ListLoadError);
        }

        private void CreateActiveItems()
        {
            ActiveItems = new DarkCloud2ActiveItems(Bag, ItemTable);
            ActiveItems.Sounds = Sounds;
            ActiveItems.SystemBank = SystemSoundBank;
            ActiveItems.FloorTask = FloorTask;
            ActiveItems.Max = GetPartyMember(ActionCharacter.CharacterMax);
            ActiveItems.Monica = GetPartyMember(ActionCharacter.CharacterMonica);
            for (int T = 0; T < DarkCloud2ActiveItems.ArrayThrowModelName.Length; ++T)
            {
                ActiveItems.ArrayThrowModel[T] = GetMonsterModel(BrightSky2Content.GetThrowItemModelPath(DarkCloud2ActiveItems.ArrayThrowModelName[T]));
            }
        }

        /// <summary>
        /// The menus of the active seat, which each player opens in its own part of the screen.
        /// </summary>
        private void CreateSeatMenus()
        {
            SynthesisMenu = new WeaponSynthesisMenu(GraphicsDevice, HudInterface, ItemMenu, CommandWindow, MenuMessages, this, ItemTable, PartyGoods, Monsters.KillCounts,
                Monsters.WeaponEffects, GetMonsterModel(BrightSky2Content.BuildUpEffectModelPath), ListLoadError);
            UseEffects = new ItemUseEffects(HudInterface, ItemMenu.GetSheet("menueff0"), ItemMenu.GetSheet("mt0"),
                GetMonsterModel(BrightSky2Content.RepairEffectModelPath));
            CommandWeapon = null;
            CommandSlot = null;
            CommandWeaponIndex = NoCommandPlace;
            CommandSlotIndex = NoCommandPlace;
            LensStage = null;
            PartnerMenu = new ActionPartnerMenu(GraphicsDevice, HudInterface, ListLoadError);
            MonsterBox = new ActionMonsterBox(GraphicsDevice, HudInterface, MenuWindow, GetMonsterModel(BrightSky2Content.ClassChangeEffectModelPath),
                ListLoadError);
            MaxCamera = new PhotoCamera(GraphicsDevice, HudInterface, ListLoadError);
            AllyHealTicks = 0;
            AllyHealFraction = 0f;
            QuickChange = new ActionQuickChange(GraphicsDevice, ListLoadError);
            FloorShade = 0f;
            MonsterBook = new DarkCloud2MonsterBook(GraphicsDevice, HudInterface, ItemTable, MapTitles, ListLoadError);
            BookModelPath = string.Empty;
            ShopMenu = new DarkCloud2ShopMenu(GraphicsDevice, HudInterface, MenuWindow, CommandWindow, MenuMessages, ItemMenu, PartyGoods, Bag, ItemTable, ListLoadError);
            Inventions = new InventionMenu(GraphicsDevice, HudInterface, MenuWindow, CommandWindow, MenuMessages, ItemMenu, PartyGoods, Bag, ItemTable, Photos,
                InventionLists, PhotoTitles, ListLoadError);
            MainMenu = new DarkCloud2MainMenu(GraphicsDevice, HudInterface, MenuWindow, MenuMessages, ListLoadError);
            OptionMenu = new DarkCloud2OptionMenu(GraphicsDevice, HudInterface, MenuWindow, MenuMessages, Options, ListLoadError);
            WorldMap = new DarkCloud2WorldMap(GraphicsDevice, HudInterface, MenuWindow, MenuMessages, MapTitles, ListLoadError);
            HelpMenu = new DarkCloud2HelpMenu(GraphicsDevice, Movies, HudInterface, MenuWindow, MenuMessages, Music, StoryEvents, ListLoadError);
            Memo = new ScoopMemo(GraphicsDevice, HudInterface, MenuWindow, MenuMessages, Photos, InventionLists, ListLoadError);
            Notebook = new QuestMemo(GraphicsDevice, HudInterface, MenuWindow, MenuMessages, StoryEvents.Recruits, ListLoadError);
            OpenMemo = Memo;
            NameBoard = new DarkCloud2NameBoard(GraphicsDevice, HudInterface, MenuWindow, MenuMessages, ListLoadError);
            NamedWeapon = null;
            IsRidepodNamed = false;
            FishSteam = new DarkCloud2FishSteam(GraphicsDevice, HudInterface, GameRandom, ListLoadError);
        }

        /// <summary>
        /// The title's menu: a new game or one of the saves.
        /// </summary>
        private void UpdateStart(GameTime gameTime)
        {
            if (StartMenu == null)
            {
                if (ActivePad.InputCancelPressed())
                {
                    RemoveScreen(this);
                }

                return;
            }

            if (SaveMenu.IsOpen)
            {
                UpdateSaveMenu();
                if (StartMenu != null && !SaveMenu.IsOpen)
                {
                    CloseTitleMenu();
                }

                return;
            }

            if (ClothesMenu.IsOpen)
            {
                UpdateClothesMenu(gameTime);
                return;
            }

            if (OptionMenu.IsOpen)
            {
                ReadVillageMenuPad();
                OptionMenu.Update(VillagePad);
                PlayMenuSounds(OptionMenu.ListSound);
                if (!OptionMenu.IsOpen)
                {
                    ApplyOptions();
                    CloseTitleMenu();
                }

                return;
            }

            ReadVillageMenuPad();
            List<int> ListSound = new List<int>();
            BrightSky2StartMenu.MenuResults Result = StartMenu.Update(VillagePad, ActivePad.KeyPressed(Keys.Enter), ListSound);
            PlayMenuSounds(ListSound);
            switch (Result)
            {
                case BrightSky2StartMenu.MenuResults.NewGame:
                    Music.PlayMusic(TitleMenuMusic);
                    OpenClothesMenu();
                    break;

                case BrightSky2StartMenu.MenuResults.Continue:
                    Music.PlayMusic(TitleMenuMusic);
                    SaveMenu.Open(BrightSky2SaveMenu.Modes.Load);
                    break;

                case BrightSky2StartMenu.MenuResults.Options:
                    Music.PlayMusic(TitleMenuMusic);
                    OptionMenu.Open();
                    break;

                case BrightSky2StartMenu.MenuResults.Spheda:
                    LeaveTitle();
                    StartTour();
                    break;

                case BrightSky2StartMenu.MenuResults.FreeRace:
                    LeaveTitle();
                    StartFreeRace();
                    break;

                case BrightSky2StartMenu.MenuResults.Closed:
                    RemoveScreen(this);
                    break;
            }
        }

        /// <summary>
        /// Back on the title from one of its menus.
        /// </summary>
        private void CloseTitleMenu()
        {
            Music.StopMusic();
            StartMenu.Restart(true);
        }

        private void LeaveTitle()
        {
            if (StartMenu != null)
            {
                StartMenu.Dispose();
                StartMenu = null;
            }
        }

        /// <summary>
        /// A new game first asks for the clothes it starts with.
        /// </summary>
        private void OpenClothesMenu()
        {
            List<int> ListFoundItem = new List<int>();
            bool HasLateSave = BrightSky2SavedParty.FindClothes(BrightSky2SavedParty.ReadAll(BrightSky2SaveFile.ReadAll()), ListFoundItem);
            Bag.ListFoundClothes.Clear();
            Bag.ListFoundClothes.AddRange(ListFoundItem);
            ClothesMenu.Open(HasLateSave, ListFoundItem);
            DressClothesMenu();
        }

        /// <summary>
        /// Max or Monica on the menu of the clothes, in the chosen ones.
        /// </summary>
        private void DressClothesMenu()
        {
            ActionPartyMember Wearer = GetPartyMember(ClothesMenu.CharacterNumber);
            ClothesMenu.Wear(Wearer.ArrayWornItem);
            if (ClothesMenu.CharacterNumber == ActionCharacter.CharacterMax)
            {
                ClothesMenu.SetCharacter(LoadMenuCharacter(BrightSky2Content.InventionThinkPackPath, BrightSky2Content.InventionThinkPackPath, Wearer));
            }
            else
            {
                ClothesMenu.SetCharacter(LoadLensHuman(Wearer));
            }
        }

        private void UpdateClothesMenu(GameTime gameTime)
        {
            ReadVillageMenuPad();
            float TurnWay = 0f;
            float ZoomWay = 0f;
            if (ActivePad.KeyHold(Keys.Q))
            {
                TurnWay -= 1f;
            }

            if (ActivePad.KeyHold(Keys.E))
            {
                TurnWay += 1f;
            }

            if (ActivePad.KeyHold(Keys.PageUp))
            {
                ZoomWay += 1f;
            }

            if (ActivePad.KeyHold(Keys.PageDown))
            {
                ZoomWay -= 1f;
            }

            DarkCloud2ClothesMenu.MenuResults Result = ClothesMenu.Update(VillagePad, TurnWay, ZoomWay);
            PlayMenuSounds(ClothesMenu.ListSound);
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                ClothesMenu.StepCharacter(Sounds);
            }

            switch (Result)
            {
                case DarkCloud2ClothesMenu.MenuResults.Dressed:
                    DressClothesMenu();
                    break;

                case DarkCloud2ClothesMenu.MenuResults.Started:
                    TickTimeLeft = 0;
                    Music.StopMusic();
                    LeaveTitle();
                    AreMonicaClothesChosen = ClothesMenu.IsMonicaDressed;
                    if (!AreMonicaClothesChosen)
                    {
                        WearStartingClothes(GetPartyMember(ActionCharacter.CharacterMonica));
                    }

                    DressParty();
                    DressMenus(GetPartyMember(ActionCharacter.CharacterMax));
                    DressMenus(GetPartyMember(ActionCharacter.CharacterMonica));
                    StartStory();
                    break;

                case DarkCloud2ClothesMenu.MenuResults.Closed:
                    TickTimeLeft = 0;
                    WearStartingClothes(GetPartyMember(ActionCharacter.CharacterMax));
                    WearStartingClothes(GetPartyMember(ActionCharacter.CharacterMonica));
                    CloseTitleMenu();
                    break;
            }
        }

        private static void WearStartingClothes(ActionPartyMember Member)
        {
            CostumePiece.GetStartingItems(Member.Character.Number).CopyTo(Member.ArrayWornItem, 0);
        }

        /// <summary>
        /// A new game starts at Raybrandt Castle, with Monica alone and the Royal Sword in her hand.
        /// </summary>
        private void StartStory()
        {
            StoryEvents.SetPartyMember(ActionCharacter.CharacterMax, false);
            StoryEvents.SetPartyMember(ActionCharacter.CharacterMonica, true);
            ActiveMember = GetPartyMember(ActionCharacter.CharacterMonica);
            PartyGoods.GiveItem(DarkCloud2ItemTable.ItemRoyalSword, 1);
            PartyGoods.EquipWeapon(ActiveMember, DarkCloud2ItemTable.ItemRoyalSword);
            ActiveMember.ListBagWeapon.Clear();
            PartyGoods.RefreshWeaponCount();
            SetActiveWeapons();
            ActiveTownRoom = null;
            FloorNumber = BossRoom.CastleFloor;
            BuildPlace(GameRandom.Next());
            StoryEvents.Scene.Fade.FadeOut(0, Vector3.Zero);
            StoryEvents.Scene.Fade.Step();
        }

        /// <summary>
        /// InitOmakeEnv: Max alone, with the clubs and nothing else, goes to the menu of the nine holes.
        /// </summary>
        private void StartTour()
        {
            Tour = new SphedaTour(GameRandom);
            SphedaTourFrame TourFrame = new SphedaTourFrame(GraphicsDevice, HudInterface, ListLoadError);
            TourMenu = new SphedaTourMenu(HudInterface, MenuWindow, MenuMessages, TourFrame, NameBoard, Tour, ListLoadError);
            TourCard = new SphedaScoreCard(GraphicsDevice, HudInterface, TourFrame, Tour, ListLoadError);
            StoryEvents.Scene.Spheda.Tour = Tour;
            EmptyPartyBag();
            PartyGoods.GiveItem(SphedaTour.HeldClub, 1);
            ActiveMember.HeldMainWeapon = ActiveMember.ListBagWeapon[0];
            ActiveMember.HeldSubWeapon = null;
            ActiveMember.ListBagWeapon.Clear();
            foreach (int ClubNumber in SphedaTour.ArrayBagClub)
            {
                PartyGoods.GiveItem(ClubNumber, 1);
            }

            PartyGoods.RefreshWeaponCount();
            SetActiveWeapons();
            EntryProgram = Tour.FloorHole.Program;
            BuildPlace(GameRandom.Next());
        }

        private void EmptyPartyBag()
        {
            ActiveMember = GetPartyMember(ActionCharacter.CharacterMax);
            ActiveMember.ListBagWeapon.Clear();
            foreach (PartyBagSlot ActiveSlot in Bag.ArraySlot)
            {
                ActiveSlot.Clear();
            }
        }

        /// <summary>
        /// InitOmakeEnv(GYORACE): Max alone, without any weapon, in the tent of the Finny Frenzy.
        /// </summary>
        private void StartFreeRace()
        {
            BrightSky2Extras Extras = BrightSky2Extras.Read();
            FreeRaceMenu = new DarkCloud2FreeRaceMenu(HudInterface, MenuWindow, MenuMessages, new SphedaTourFrame(GraphicsDevice, HudInterface, ListLoadError),
                NameBoard, SaveMenu, ItemMenu, AquariumMenu.Board, ItemTable, Extras, ListLoadError);
            StoryEvents.Fishing.RaceEntry.Roster = Extras.Roster;
            EmptyPartyBag();
            ActiveMember.HeldMainWeapon = null;
            ActiveMember.HeldSubWeapon = null;
            PartyGoods.RefreshWeaponCount();
            SetActiveWeapons();
            ActiveTownRoom = TownRoom.GetRoom(RaceTentName);
            EntryProgram = RaceTentProgram;
            BuildPlace(GameRandom.Next());
        }

        public void OpenEventFreeRaceMenu()
        {
            FreeRaceMenu.Open();
        }

        /// <summary>
        /// A race starts from the black of the menu, which the script lights again.
        /// </summary>
        private void UpdateFreeRaceMenu()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            DarkCloud2FreeRaceMenu.MenuResults Result = FreeRaceMenu.Update(VillagePad);
            PlayMenuSounds(FreeRaceMenu.ListSound);
            if (Result == DarkCloud2FreeRaceMenu.MenuResults.None)
            {
                return;
            }

            StoryEvents.Fishing.EndFreeRaceMenu(Result == DarkCloud2FreeRaceMenu.MenuResults.Started);
            if (Result == DarkCloud2FreeRaceMenu.MenuResults.Started)
            {
                StoryEvents.Scene.Fade.FadeOut(0, Vector3.Zero);
            }
        }

        /// <summary>
        /// One of the title's extras is played, and not the party's story.
        /// </summary>
        private bool IsExtra()
        {
            return Tour != null || FreeRaceMenu != null;
        }

        public void OpenEventSphedaMenu()
        {
            TourMenu.Open();
        }

        public void OpenEventSphedaCard()
        {
            TourCard.Open();
        }

        public void GoToEventSphedaHole(SphedaHole NewHole)
        {
            Tour.FloorHole = NewHole;
            GoToEventDungeon(GridDungeon.GetDungeon(NewHole.DungeonNumber), NewHole.FloorNumber, NewHole.Program);
        }

        /// <summary>
        /// The menu fades to black before it is left, and the script lights the hole again.
        /// </summary>
        private void UpdateTourMenu()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            SphedaTourMenu.MenuResults Result = TourMenu.Update(VillagePad);
            PlayMenuSounds(TourMenu.ListSound);
            if (Result != SphedaTourMenu.MenuResults.None)
            {
                StoryEvents.EndSphedaMenu(Result == SphedaTourMenu.MenuResults.Started);
                StoryEvents.Scene.Fade.FadeOut(0, Vector3.Zero);
                Music.StartFloor(Dungeon.GetFloorMusic(FloorNumber));
            }
        }

        private void UpdateTourCard()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            List<int> ListSound = new List<int>();
            TourCard.Update(VillagePad, ListSound);
            PlayMenuSounds(ListSound);
            if (!TourCard.IsOpen)
            {
                ClearLatches();
            }
        }

        private void ReturnToTitle()
        {
            RemoveScreen(this);
            PushScreen(new BrightSky2Screen(true));
        }

        private void PlayMenuSounds(List<int> ListSound)
        {
            foreach (int ActiveSound in ListSound)
            {
                PlaySystemSound(ActiveSound);
            }

            PlaySoundRequests();
        }

        public void OpenEventSaveMenu()
        {
            SaveMenu.Open(BrightSky2SaveMenu.Modes.Save);
        }

        public void OpenEventShop(int ShopNumber)
        {
            ShopMenu.Open(new DarkCloud2Shop(ShopNumber, StoryEvents.GetChapter(), Prizes, ListLoadError));
            Music.StartMenuMusic(ShopMusic);
        }

        public PhotoRecord GetPhotos()
        {
            return Photos;
        }

        public InventionTables GetInventionTables()
        {
            return InventionLists;
        }

        public DonnyPrizes GetDonnyPrizes()
        {
            return Prizes;
        }

        public void RepairRidepod()
        {
            PartyGoods.RepairRidepod();
        }

        public bool HasMonsterForm(int MonsterNumber)
        {
            MonsterBadge FormBadge = Bag.GetBadgeOfForm(MonsterNumber);
            return FormBadge != null && FormBadge.IsEnabled;
        }

        public int GetTownspersonServiceCount(int TownspersonNumber)
        {
            DarkCloud2Townsperson Townsperson = Townspeople.GetTownsperson(TownspersonNumber);
            if (Townsperson == null)
            {
                return 0;
            }

            return Townsperson.ServiceCount;
        }

        /// <summary>
        /// Max's inventions, or only the photos while he looks through his camera. His models are read the first time.
        /// </summary>
        private void OpenInventions(bool IsPhotoMenu)
        {
            if (Inventions.Stage == null)
            {
                ActionPartyMember Max = GetPartyMember(ActionCharacter.CharacterMax);
                StoryEventCharacter Thinker = LoadMenuCharacter(BrightSky2Content.InventionThinkPackPath, BrightSky2Content.InventionThinkPackPath, Max);
                StoryEventCharacter[] ArrayPose = { Thinker, Thinker, Thinker,
                    LoadMenuCharacter(BrightSky2Content.InventionThinkPackPath, BrightSky2Content.InventionSuccessPackPath, Max),
                    LoadMenuCharacter(BrightSky2Content.InventionThinkPackPath, BrightSky2Content.InventionRegretPackPath, Max),
                    LoadMenuCharacter(BrightSky2Content.InventionThinkPackPath, BrightSky2Content.InventionFailurePackPath, Max),
                    LoadMenuCharacter(BrightSky2Content.PhotoMenuPackPath, BrightSky2Content.PhotoMotionPackPath, Max) };
                Inventions.Stage = new InventionStage(ArrayPose, GetMonsterModel(BrightSky2Content.PhotoCameraModelPath),
                    GetMonsterModel(BrightSky2Content.InventionSuccessLightPath), GetMonsterModel(BrightSky2Content.InventionFailureLightPath));
            }

            ClearLatches();
            PlaySystemSound(SystemSoundDecide);
            Inventions.Open(IsPhotoMenu);
        }

        /// <summary>
        /// The menus' Max or Monica (Wearer) in the clothes worn, with the motions of MotionPackPath after those of his own pack when they differ.
        /// </summary>
        private StoryEventCharacter LoadMenuCharacter(string PackPath, string MotionPackPath, ActionPartyMember Wearer)
        {
            string CostumeEnd = BrightSky2Content.MenuCostumeModelEnd;
            if (Wearer.Character.Number == ActionCharacter.CharacterMonica)
            {
                CostumeEnd = BrightSky2Content.MonicaMenuCostumeModelEnd;
            }

            StoryEventPack Pack = new StoryEventPack();
            Pack.Read(PackPath, ListLoadError);
            if (MotionPackPath != PackPath)
            {
                Pack.Read(MotionPackPath, ListLoadError);
            }

            Pack.ReadTextureAnimations(GetClothesPath(Wearer));
            CharacterModel Model = GetDressedModel(MotionPackPath + BrightSky2Content.PackSeparator + Pack.ModelName + CostumeEnd, GetCostumePieces(Wearer, false));
            if (Model == null)
            {
                return null;
            }

            return CreateEventCharacter(Pack, Model, null);
        }

        private void UpdateInventions(GameTime gameTime)
        {
            ReadVillageMenuPad();
            InventionMenu.MenuResults Result = Inventions.Update(VillagePad, Sounds);
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                Inventions.StepStage(Sounds);
            }

            if (Result == InventionMenu.MenuResults.Invented)
            {
                Inventions.SetInventedModel(GetItemModel(Inventions.InventedItem));
            }
            else if (Result == InventionMenu.MenuResults.Closed)
            {
                ClearLatches();
            }

            PlayMenuSounds(Inventions.ListSound);
        }

        /// <summary>
        /// ManualMenuOkFlag: the Help is read with the Help Receiver, and in the title's Spheda without it.
        /// </summary>
        private bool HasHelp()
        {
            return HelpMenu.IsReady && FreeRaceMenu == null && (Tour != null || PartyGoods.GetCount(DarkCloud2ItemTable.ItemHelpReceiver) > 0);
        }

        private void UpdateHelpMenu()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            if (MainMenu.IsOpen)
            {
                MainMenu.StepBack();
            }

            HelpMenu.Update(VillagePad, ActivePad.KeyPressed(Keys.Enter));
            PlayMenuSounds(HelpMenu.ListSound);
            if (!HelpMenu.IsOpen)
            {
                ClearLatches();
            }
        }

        /// <summary>
        /// CMenuCommonInfo::RefreshFishParam: the time that passed for the fish of the tanks, twice a second.
        /// </summary>
        private void StepTankClock()
        {
            double Elapsed = PlaySeconds - TankRefreshTime;
            if (Elapsed < TankRefreshSeconds)
            {
                return;
            }

            TankRefreshTime = PlaySeconds;
            Bag.Fishing.RefreshTanks((int)(Elapsed * TankUnitsPerSecond), Clock.GetDay(), Clock.GetHour(), GameRandom);
            StepTour();
        }

        /// <summary>
        /// The tours of Palm Brinks' square as the days pass: the entries of a new contest and the fish of new races start anew.
        /// </summary>
        private void StepTour()
        {
            DarkCloud2Tour Tour = Bag.Fishing.Tour;
            bool IsContestKnown = StoryEvents.GetFlag(DarkCloud2Tour.ContestFlag) != 0;
            if (IsContestKnown)
            {
                Tour.StartCount(GetDay());
            }

            if (!Tour.Step(GetDay(), StoryEvents.GetFlag(DarkCloud2Tour.RaceFlag) != 0, IsContestKnown))
            {
                return;
            }

            if (Tour.GetTour() == DarkCloud2Tour.Tours.Contest)
            {
                Bag.Fishing.ListContestEntry.Clear();
            }
            else if (Tour.GetTour() == DarkCloud2Tour.Tours.Race)
            {
                RestFish();
            }
        }

        private void RestFish()
        {
            Bag.Fishing.RestFish();
            foreach (PartyBagSlot ActiveSlot in Bag.ArraySlot)
            {
                ActiveSlot.Fish.Rest();
            }
        }

        public DarkCloud2PartyFishing GetPartyFishing()
        {
            return Bag.Fishing;
        }

        public void StartFishRace()
        {
            IsRaceDue = true;
        }

        public void StartTrainBattle()
        {
            IsTrainBattleDue = true;
        }

        public void EndTour()
        {
            RestFish();
            Bag.Fishing.Tour.Finish(GetDay());
        }

        public int GetDay()
        {
            return Clock.GetDay();
        }

        /// <summary>
        /// The Monster Notes on the monsters the party defeated, in the order of their pages.
        /// </summary>
        private void OpenMonsterBook()
        {
            SortedDictionary<int, Monster> DicMonsterByPage = new SortedDictionary<int, Monster>();
            foreach (int ActiveNumber in Monsters.KillCounts.GetMonsterNumbers())
            {
                Monster Definition = GetMonsterDefinition(ActiveNumber);
                if (Definition != null && Definition.BookNumber != Monster.NoBookPage)
                {
                    DicMonsterByPage[Definition.BookNumber] = Definition;
                }
            }

            MonsterBook.Open(new List<Monster>(DicMonsterByPage.Values), Monsters.KillCounts);
        }

        private void UpdateMonsterBook()
        {
            ReadVillageMenuPad();
            MonsterBook.Update(VillagePad);
            PlayMenuSounds(MonsterBook.ListSound);
            Monster MissingMonster = MonsterBook.GetMissingMonster();
            if (MissingMonster != null)
            {
                FreeBookModel();
                if (!DicMonsterModelByPath.ContainsKey(MissingMonster.ModelPath))
                {
                    BookModelPath = MissingMonster.ModelPath;
                }

                MonsterBook.SetModel(GetMonsterModel(MissingMonster.ModelPath));
            }

            if (!MonsterBook.IsOpen)
            {
                FreeBookModel();
                ClearLatches();
                TickTimeLeft = 0;
            }
        }

        private void FreeBookModel()
        {
            CharacterModel BookModel;
            if (DicMonsterModelByPath.TryGetValue(BookModelPath, out BookModel))
            {
                if (BookModel != null)
                {
                    BookModel.Dispose();
                }

                DicMonsterModelByPath.Remove(BookModelPath);
            }

            BookModelPath = string.Empty;
        }

        private void OpenAquarium()
        {
            ItemMenu.Close();
            MainMenu.Close();
            StatusBoard.ShowAfterMenu();
            PlaySystemSound(SystemSoundDecide);
            Music.StartQuiet(AquariumMusicRate);
            AquariumMenu.Open();
            PlayAquariumSounds();
        }

        /// <summary>
        /// The aquarium while it is open; Q and E turn its camera, Page Up and Page Down raise and lower it.
        /// </summary>
        private void UpdateAquarium()
        {
            ReadVillageMenuPad();
            ReadStick();
            DarkCloud2AquariumPad Pad = AquariumMenu.Pad;
            Pad.IsUpPressed |= VillagePad.IsUpPressed;
            Pad.IsDownPressed |= VillagePad.IsDownPressed;
            Pad.IsLeftPressed |= VillagePad.IsLeftPressed;
            Pad.IsRightPressed |= VillagePad.IsRightPressed;
            Pad.IsConfirmPressed |= VillagePad.IsConfirmPressed;
            Pad.IsCancelPressed |= VillagePad.IsCancelPressed;
            Pad.IsMenuPressed |= ActivePad.KeyPressed(Keys.W);
            Pad.StickX = PlayerInput.StickX;
            Pad.StickY = PlayerInput.StickY;
            Pad.LookX = 0f;
            Pad.LookY = 0f;
            if (ActivePad.KeyHold(Keys.Q))
            {
                Pad.LookX -= 1f;
            }

            if (ActivePad.KeyHold(Keys.E))
            {
                Pad.LookX += 1f;
            }

            if (ActivePad.KeyHold(Keys.PageUp))
            {
                Pad.LookY -= 1f;
            }

            if (ActivePad.KeyHold(Keys.PageDown))
            {
                Pad.LookY += 1f;
            }

            AquariumMenu.Day = GetDay();
            AquariumMenu.Hour = Clock.GetHour();
            DarkCloud2AquariumMenu.MenuResults Result = AquariumMenu.Update(VillagePad);
            if (AquariumMenu.FoodItem > 0)
            {
                AquariumMenu.SetFoodModel(GetItemModel(AquariumMenu.FoodItem));
            }

            PlayAquariumSounds();
            if (Result == DarkCloud2AquariumMenu.MenuResults.Closed)
            {
                Music.EndQuiet();
                ClearLatches();
                TickTimeLeft = 0;
                RefreshFishing();
            }
        }

        private void PlayAquariumSounds()
        {
            PlayMenuSounds(AquariumMenu.ListSound);
            foreach (int ActiveSound in AquariumMenu.ListEffectSound)
            {
                Sounds.Play(DarkCloud2AquariumContent.SoundBank, ActiveSound);
            }

            AquariumMenu.ListSound.Clear();
            AquariumMenu.ListEffectSound.Clear();
        }

        /// <summary>
        /// CGameDataUsed::Boiled: the fish is roasted on the Cooking Stove.
        /// </summary>
        private void RoastFish(PartyBagSlot Slot)
        {
            Slot.Fish.Name = RoastedNameStart + DarkCloud2Aquarium.GetFishName(Slot, ItemTable);
            Slot.ItemNumber = DarkCloud2ItemTable.ItemBoiledFish;
            Sounds.Play(DarkCloud2AquariumContent.RoastSoundBank, 0);
            FishSteam.Start(ItemMenu.CursorPlace.X + SteamOffsetX, ItemMenu.CursorPlace.Y);
        }

        /// <summary>
        /// The shop while it is open; the piles of the bag are moved as in the item menu. The Himarra Badge starts the mall's scene of Monica's first form.
        /// </summary>
        private void UpdateShopMenu()
        {
            ReadVillageMenuPad();
            DarkCloud2ShopMenu.MenuResults Result = ShopMenu.Update(VillagePad);
            int WeaponCount = Bag.WeaponCount;
            switch (Result)
            {
                case DarkCloud2ShopMenu.MenuResults.Closed:
                    Music.EndMenuMusic();
                    ClearLatches();
                    break;

                case DarkCloud2ShopMenu.MenuResults.Sold:
                    Sounds.Play(BrightSky2Content.ShopSoundBank, 0);
                    if (ShopMenu.BoughtItem == DarkCloud2ItemTable.ItemScoopMemo)
                    {
                        Photos.LearnScoops(InventionLists, StoryEvents);
                    }

                    if (ShopMenu.BoughtItem == DarkCloud2ItemTable.ItemHimarraBadge)
                    {
                        Floor.ShowEvent(string.Empty, HimarraEventBox, true);
                    }
                    break;

                case DarkCloud2ShopMenu.MenuResults.Pick:
                    PickItem(ActionItemMenu.GetBoardItems(Bag), WeaponCount);
                    break;

                case DarkCloud2ShopMenu.MenuResults.Place:
                    PlaceCarriedItem(ActionItemMenu.GetBoardItems(Bag), WeaponCount);
                    break;

                case DarkCloud2ShopMenu.MenuResults.Drop:
                    EndCarry();
                    PlaySystemSound(SystemSoundCancel);
                    break;
            }

            PlayMenuSounds(ShopMenu.ListSound);
            TickTimeLeft = 0;
        }

        private void UpdateSaveMenu()
        {
            ReadVillageMenuPad();
            BrightSky2SaveMenu.MenuResults Result = SaveMenu.Update(VillagePad);
            PlayMenuSounds(SaveMenu.ListSound);
            TickTimeLeft = 0;
            switch (Result)
            {
                case BrightSky2SaveMenu.MenuResults.Write:
                    SaveMenu.EndAccess(SaveGame(SaveMenu.Slot));
                    FloorMap.SetSaved();
                    break;

                case BrightSky2SaveMenu.MenuResults.Read:
                    if (LoadGame(SaveMenu.Slot))
                    {
                        SaveMenu.Close();
                        LeaveTitle();
                    }
                    else
                    {
                        SaveMenu.EndAccess(false);
                    }
                    break;

                case BrightSky2SaveMenu.MenuResults.Closed:
                    ClearLatches();
                    break;
            }
        }

        private bool SaveGame(int Slot)
        {
            StoreActiveLife();
            string PlaceName = GetFloorPlaceName();
            if (ActiveTownRoom != null)
            {
                PlaceName = GetTownPlaceName();
            }

            MemoryStream GameStream = new MemoryStream();
            BinaryWriter BW = new BinaryWriter(GameStream);
            WriteGame(BW);
            BW.Close();
            BrightSky2SaveFile NewFile = new BrightSky2SaveFile(Slot, true, PlaySeconds, StoryEvents.GameProgress, PlaceName, DateTime.Now);
            return NewFile.Write(GameStream.ToArray());
        }

        private string GetFloorPlaceName()
        {
            if (ActiveBossRoom != null && ActiveBossRoom.PlaceName != string.Empty)
            {
                return ActiveBossRoom.PlaceName;
            }

            return Dungeon.Title + " " + FloorNumber + "F";
        }

        /// <summary>
        /// The name of the place the party is in; a house has the one of its village.
        /// </summary>
        private string GetTownPlaceName()
        {
            if (VillageHouseRoom.IsHouse(ActiveTownRoom.MapNumber))
            {
                return TownRoom.GetRoom(ActiveVillage.Number).PlaceName;
            }

            return ActiveTownRoom.PlaceName;
        }

        private bool LoadGame(int Slot)
        {
            byte[] ArrayGameData = BrightSky2SaveFile.ReadGameData(Slot);
            if (ArrayGameData == null)
            {
                return false;
            }

            ReadGame(new BinaryReader(new MemoryStream(ArrayGameData)));
            return true;
        }

        /// <summary>
        /// Inside a house of the village or a shop of the temple, the save is made at its door.
        /// </summary>
        private void WriteGame(BinaryWriter BW)
        {
            TownRoom SavedRoom = ActiveTownRoom;
            Vector3 SavedPosition = Player.Position;
            float SavedFacing = Player.Facing;
            Vector3 SavedCameraPosition = Camera.Position;
            Vector3 SavedCameraTarget = Camera.Target;
            int SavedLeftMap = LeftMapNumber;
            if (SavedRoom != null && TownRoom.GetOuterMap(SavedRoom.MapNumber, ActiveVillage.Number, StoryEvents) != TownRoom.NoMap)
            {
                SavedLeftMap = SavedRoom.MapNumber;
                SavedRoom = TownRoom.GetRoom(TownRoom.GetOuterMap(SavedRoom.MapNumber, ActiveVillage.Number, StoryEvents));
                SavedPosition = HouseDoor.ReturnPosition;
                SavedFacing = HouseDoor.ReturnFacing;
                SavedCameraPosition = HouseDoor.ReturnCameraPosition;
                SavedCameraTarget = HouseDoor.ReturnCameraTarget;
            }

            string RoomName = string.Empty;
            if (SavedRoom != null)
            {
                RoomName = SavedRoom.Name;
            }

            BW.Write(PlaySeconds);
            Options.Save(BW);
            Clock.Save(BW);
            BW.Write(Dungeon.Number);
            BW.Write(FloorNumber);
            BW.Write(RoomName);
            BW.Write(EntryProgram);
            BW.Write(FloorMap.IsOpen);
            BW.Write(SavedLeftMap);
            BrightSky2SaveData.WritePosition(BW, SavedPosition);
            BW.Write(SavedFacing);
            BrightSky2SaveData.WritePosition(BW, SavedCameraPosition);
            BrightSky2SaveData.WritePosition(BW, SavedCameraTarget);
            BW.Write(ActiveMember.Character.Number);
            Bag.Save(BW);
            BW.Write(ListPartyMember.Count);
            foreach (ActionPartyMember ActiveCharacter in ListPartyMember)
            {
                BW.Write(ActiveCharacter.Character.Number);
                BrightSky2SaveData.WriteMember(BW, ActiveCharacter);
            }

            StoryEvents.Save(BW);
            FloorTask.Save(BW);
            BrightSky2SaveData.WriteNumbers(BW, ListGeostone);
            TownBoxes.Save(BW);
            BrightSky2SaveData.WriteValues(BW, DicMadePartCount);
            Monsters.KillCounts.Save(BW);
            Photos.Save(BW);
            foreach (VillagePlace SavedVillage in ListVillage)
            {
                SavedVillage.Analysis.Save(BW);
                BW.Write(SavedVillage.Map != null);
                if (SavedVillage.Map != null)
                {
                    SavedVillage.Map.Save(BW);
                }
            }
        }

        /// <summary>
        /// The game goes on from the start of its floor, or from the way into the map of the town; in the village, from where the party stood.
        /// </summary>
        private void ReadGame(BinaryReader BR)
        {
            PlaySeconds = BR.ReadDouble();
            Options.Load(BR);
            ApplyOptions();
            Clock.Load(BR);
            TankRefreshTime = PlaySeconds;
            int DungeonNumber = BR.ReadInt32();
            FloorNumber = BR.ReadInt32();
            string RoomName = BR.ReadString();
            int SavedProgram = BR.ReadInt32();
            bool IsOnFloorMap = BR.ReadBoolean();
            LeftMapNumber = BR.ReadInt32();
            Vector3 SavedPosition = BrightSky2SaveData.ReadPosition(BR);
            float SavedFacing = BR.ReadSingle();
            Vector3 SavedCameraPosition = BrightSky2SaveData.ReadPosition(BR);
            Vector3 SavedCameraTarget = BrightSky2SaveData.ReadPosition(BR);
            int ActiveNumber = BR.ReadInt32();
            Bag.Load(BR);
            int MemberCount = BR.ReadInt32();
            for (int M = 0; M < MemberCount; ++M)
            {
                ActionPartyMember LoadedMember = GetPartyMember(BR.ReadInt32());
                BrightSky2SaveData.ReadMember(BR, LoadedMember, ListLoadError);
            }

            PartyGoods.RefreshWeaponCount();
            StoryEvents.Load(BR);
            AreLateClothesWorn = AreClothesLate();
            foreach (ActionPartyMember LoadedMember in ListPartyMember)
            {
                if (LoadedMember.Character.Number == ActionCharacter.CharacterRidepod)
                {
                    ApplyRidepodPieces(LoadedMember);
                }
                else
                {
                    DressMember(LoadedMember);
                    DressMenus(LoadedMember);
                }
            }

            FloorTask.Load(BR);
            BrightSky2SaveData.ReadNumbers(BR, ListGeostone);
            TownBoxes.Load(BR);
            BrightSky2SaveData.ReadValues(BR, DicMadePartCount);
            Monsters.KillCounts.Load(BR);
            Photos.Load(BR);
            foreach (VillagePlace LoadedVillage in ListVillage)
            {
                LoadedVillage.Analysis.Load(BR);
                if (BR.ReadBoolean())
                {
                    CreateVillage(LoadedVillage);
                    LoadedVillage.Map.Load(BR);
                }
            }

            if (ActiveNumber == ActionCharacter.CharacterMonster)
            {
                ActiveNumber = ActionCharacter.CharacterMonica;
            }

            ActiveMember = GetPartyMember(ActiveNumber);
            SetActiveWeapons();
            SetDungeon(GridDungeon.GetDungeon(DungeonNumber));
            FloorMap.Close();
            ResumePlace(RoomName, SavedProgram);
            if (IsOnFloorMap)
            {
                OpenFloorMap(Dungeon, FloorNumber, true);
            }

            if (ActiveTownRoom != null && (IsInVillage() || ActiveTownRoom.HasTrainCamera()
                || TownRoom.GetShopStreet(LeftMapNumber, StoryEvents) == ActiveTownRoom.MapNumber))
            {
                Player.Position = SavedPosition;
                Player.OldPosition = SavedPosition;
                Player.Facing = SavedFacing;
                Camera.Reset(Player.Position, Player.Facing);
                Camera.Restore(SavedCameraPosition, SavedCameraTarget);
            }
        }

        private void ResumePlace(string RoomName, int SavedProgram)
        {
            ActiveTownRoom = null;
            EntryProgram = FloorStartProgram;
            if (RoomName == string.Empty)
            {
                BuildPlaceWithLife();
                return;
            }

            ActiveTownRoom = TownRoom.GetRoom(RoomName);
            if (IsInVillage())
            {
                EntryProgram = NoProgram;
                BuildPlaceWithLife();
                return;
            }

            EntryProgram = TownRoom.WalkInEvent;
            StoryEvents.IsSaveLoaded = true;
            BuildPlaceWithLife();
            EntryProgram = SavedProgram;
        }

        /// <summary>
        /// Another dungeon: its map, its floors' names and tasks and the items of its treasure boxes.
        /// </summary>
        private void SetDungeon(GridDungeon NewDungeon)
        {
            Dungeon = NewDungeon;
            Dungeon.ReadMap(ListLoadError);
            LayoutName = string.Empty;
            string MonsterTalkPath = BrightSky2Content.DataPath + BrightSky2Content.GetMonsterTalkPath(Dungeon.Number);
            CheckFile(MonsterTalkPath);
            MonsterTalkTexts = new StoryEventTexts(MonsterTalkPath);

            DungeonTables = new GridDungeonDefinition(Dungeon.Number, ListLoadError);
            FloorTask.SetFloors(Dungeon.Number, DungeonTables);
            TreasureTable = new DarkCloud2TreasureTable(DungeonTables);
            TreasureEvent.SetInterface(CommandWindow, StatusBoard, DungeonMessages, EventMessages, ItemTable, SystemSoundBank,
                ArrayTreasureOpenSound[Dungeon.Number - 1]);
        }

        /// <summary>
        /// The rooms the floors of a group are made of.
        /// </summary>
        private void SetFloorGroup(GridFloorGroup NewGroup)
        {
            FloorGroup = NewGroup;
            if (LayoutName == NewGroup.LayoutName)
            {
                return;
            }

            SetLayout(NewGroup.LayoutName);
        }

        private void SetLayout(string NewLayoutName)
        {
            LayoutName = NewLayoutName;
            string RoomScriptText = string.Empty;
            string RoomScriptPath = BrightSky2Content.GetRoomScriptPath(LayoutName);
            if (CheckFile(RoomScriptPath))
            {
                RoomScriptText = LatinText.Encoding.GetString(File.ReadAllBytes(RoomScriptPath));
            }

            RoomScript = GridRoomScript.Parse(RoomScriptText);
        }

        /// <summary>
        /// The mini map's tiles of a floor's library map; none for a game that goes on in a town before any floor.
        /// </summary>
        private Texture2D GetMiniMapSheet(string LibraryName)
        {
            Texture2D MiniMapSheet;
            if (LibraryName == string.Empty)
            {
                return null;
            }

            if (!DicMiniMapSheet.TryGetValue(LibraryName, out MiniMapSheet))
            {
                MiniMapSheet = BrightSky2Interface.LoadSheet(GraphicsDevice, BrightSky2Content.GetTexturePath(BrightSky2Content.MiniMapTextureFolder + LibraryName,
                    BrightSky2Content.MiniMapPicture), ListLoadError);
                DicMiniMapSheet.Add(LibraryName, MiniMapSheet);
            }

            return MiniMapSheet;
        }

        /// <summary>
        /// The models of event 1100 and the red mark.
        /// </summary>
        private void LoadTreasure()
        {
            RedMarkModel = GetMonsterModel(BrightSky2Content.RedMarkModelPath);
            TreasureEvent.SetLight(GetMonsterModel(BrightSky2Content.ItemGetModelPath), ReadEventMotion(BrightSky2Content.ItemGetScriptPath));
            TreasureEvent.SetClown(GetMonsterModel(BrightSky2Content.ClownModelPath), ReadEventMotion(BrightSky2Content.ClownScriptPath),
                GetMonsterModel(BrightSky2Content.ClownSmokeModelPath), ReadEventMotion(BrightSky2Content.ClownSmokeScriptPath));
            TreasureEvent.SetClownHands(GetMonsterModel(BrightSky2Content.ClownLeftBoxModelPath), GetMonsterModel(BrightSky2Content.ClownLeftSmokeModelPath),
                ReadEventMotion(BrightSky2Content.ClownLeftSmokeScriptPath), GetMonsterModel(BrightSky2Content.ClownRightBoxModelPath),
                GetMonsterModel(BrightSky2Content.ClownRightSmokeModelPath), ReadEventMotion(BrightSky2Content.ClownRightSmokeScriptPath));
        }

        private ActionMotion ReadEventMotion(string ScriptPath)
        {
            return ActionRandomCircles.ReadMotionKeys(BrightSky2Content.DataPath + ScriptPath, ListLoadError);
        }

        /// <summary>
        /// _LOAD_MONSTER_FILE: the monsters of the floor's lines of the dungeon's table.
        /// </summary>
        private void ReadFloorMonsters()
        {
            ListFloorMonster.Clear();
            ListFloorMonsterParam.Clear();
            GridFloorDefinition MonsterFloor = DungeonTables.GetFloor(FloorNumber);
            if (MonsterFloor == null || Tour != null)
            {
                return;
            }

            foreach (GridFloorMonster ActiveMonster in MonsterFloor.ListMonster)
            {
                ListFloorMonster.Add(ActiveMonster.Number);
                ListFloorMonsterParam.Add(ActiveMonster.TalkNumber);
            }
        }

        /// <summary>
        /// A character of the party with its model, its action script, the weapons it starts with in its hands and its bag, or null when its
        /// file or its model is missing.
        /// </summary>
        private ActionPartyMember LoadPartyMember(string CharacterPath)
        {
            if (!CheckFile(BrightSky2Content.CharactersPath + CharacterPath + PlayerCharacter.FileExtension))
            {
                return null;
            }

            PlayerCharacter LoadedCharacter = new PlayerCharacter(BrightSky2Content.CharactersPath, CharacterPath);
            string ModelPath = BrightSky2Content.ModelsPath + LoadedCharacter.ModelPath + BrightSky2Content.ModelExtension;
            if (!CheckFile(ModelPath))
            {
                return null;
            }

            MonsterScript LoadedScript = null;
            string ActionScriptPath = BrightSky2Content.DataPath + LoadedCharacter.ActionScriptPath;
            if (LoadedCharacter.ActionScriptPath != string.Empty && CheckFile(ActionScriptPath))
            {
                LoadedScript = new MonsterScript(File.ReadAllBytes(ActionScriptPath));
            }

            if (LoadedCharacter.Number == ActionCharacter.CharacterMax)
            {
                AnglerPack = new StoryEventPack();
                AnglerPack.Read(DarkCloud2FishingContent.AnglerPackPath, ListLoadError);
            }

            CharacterModel LoadedModel = LoadMemberModel(LoadedCharacter, new List<CostumePiece>());
            ActionPartyMember NewMember = new ActionPartyMember(LoadedCharacter, LoadedModel, LoadedScript);
            foreach (PlayerCharacterPart ActivePart in LoadedCharacter.ListPart)
            {
                string PartModelPath = BrightSky2Content.ModelsPath + ActivePart.ModelPath + BrightSky2Content.ModelExtension;
                if (!CheckFile(PartModelPath))
                {
                    return null;
                }

                NewMember.ListPartModel.Add(LoadChainModel(PartModelPath));
            }

            LoadWeaponMoves(NewMember, CharacterPath);
            LoadStartingWeapons(NewMember);
            if (LoadedCharacter.Number == ActionCharacter.CharacterRidepod)
            {
                FitRidepodPieces(NewMember, CharacterPath);
            }

            return NewMember;
        }

        /// <summary>
        /// The motions a member has with the other kinds of melee weapons: hammers and mallets for Max, heavier and lighter swords for Monica.
        /// </summary>
        private void LoadWeaponMoves(ActionPartyMember Member, string CharacterPath)
        {
            if (Member.Character.Number != ActionCharacter.CharacterMax && Member.Character.Number != ActionCharacter.CharacterMonica)
            {
                return;
            }

            for (int A = 1; A <= HighestWeaponActionCode; ++A)
            {
                string MovesPath = BrightSky2Content.GetWeaponMovesPath(CharacterPath, A);
                if (File.Exists(BrightSky2Content.CharactersPath + MovesPath + PlayerCharacter.FileExtension))
                {
                    PlayerCharacter WeaponCharacter = new PlayerCharacter(BrightSky2Content.CharactersPath, CharacterPath);
                    WeaponCharacter.TakeMoves(new PlayerCharacter(BrightSky2Content.CharactersPath, MovesPath));
                    Member.DicCharacterByActionCode.Add(A, WeaponCharacter);
                }
            }
        }

        /// <summary>
        /// The model a character has on the floor in the clothes of ListPiece, with the angler's motions after Max's own.
        /// </summary>
        private CharacterModel LoadMemberModel(PlayerCharacter Character, List<CostumePiece> ListPiece)
        {
            string ModelPath = BrightSky2Content.ModelsPath + Character.ModelPath + BrightSky2Content.ModelExtension;
            string ModelName = ModelPath + GetCostumeKey(ListPiece);
            CharacterModel LoadedModel;
            if (!DicChainModelByPath.TryGetValue(ModelName, out LoadedModel))
            {
                List<SharpGLTF.Schema2.ModelRoot> ListMotionRoot = new List<SharpGLTF.Schema2.ModelRoot>();
                string AnglerModelPath = BrightSky2Content.ModelsPath + DarkCloud2FishingContent.AnglerModelPath + BrightSky2Content.ModelExtension;
                if (Character.Number == ActionCharacter.CharacterMax && CheckFile(AnglerModelPath))
                {
                    if (AnglerMotions == null)
                    {
                        AnglerMotions = MapFrameCodes.Load(AnglerModelPath);
                    }

                    ListMotionRoot.Add(AnglerMotions);
                }

                LoadedModel = new CharacterModel(GraphicsDevice, Content, ModelPath, ListMotionRoot, Character.ListMotion.Count, ListPiece);
                DicChainModelByPath.Add(ModelName, LoadedModel);
            }

            return LoadedModel;
        }

        /// <summary>
        /// SAVE_FLAG_COSTUME_UNLOCK.
        /// </summary>
        private bool AreClothesLate()
        {
            return StoryEvents.GetFlag(PalmBrinksRoom.SeventhChapterEndFlag) != 0;
        }

        /// <summary>
        /// GetItemFileName for something Max or Monica wears.
        /// </summary>
        private string GetWornFileName(int WornItem, CostumePiece.Kinds Kind)
        {
            string FileName = ItemTable.GetInfo(WornItem).FileName;
            if (Kind == CostumePiece.Kinds.Clothes && AreLateClothesWorn)
            {
                FileName += BrightSky2Content.LateClothesEnd;
            }

            return FileName;
        }

        /// <summary>
        /// The pieces a member wears that are not the ones of its models, or, on Monica's models of the castle, not the ones of a princess.
        /// </summary>
        private List<CostumePiece> GetCostumePieces(ActionPartyMember Member, bool IsPrincess)
        {
            List<CostumePiece> ListPiece = new List<CostumePiece>();
            if (IsPrincess && !AreMonicaClothesChosen)
            {
                return ListPiece;
            }

            int CharacterNumber = Member.Character.Number;
            int[] ArrayModelItem = CostumePiece.GetStartingItems(CharacterNumber);
            if (IsPrincess)
            {
                ArrayModelItem = CostumePiece.GetPrincessItems();
            }

            for (int K = 0; K < CostumePiece.KindCount; ++K)
            {
                CostumePiece.Kinds Kind = (CostumePiece.Kinds)K;
                int WornItem = Member.ArrayWornItem[K];
                if (WornItem != 0 && (WornItem != ArrayModelItem[K] || (Kind == CostumePiece.Kinds.Clothes && AreLateClothesWorn)))
                {
                    string PiecePath = BrightSky2Content.GetCostumePiecePath(GetWornFileName(WornItem, Kind));
                    if (CheckFile(PiecePath))
                    {
                        ListPiece.Add(new CostumePiece(Kind, CharacterNumber, PiecePath));
                    }
                }
            }

            return ListPiece;
        }

        private static string GetCostumeKey(List<CostumePiece> ListPiece)
        {
            string CostumeKey = string.Empty;
            foreach (CostumePiece ActivePiece in ListPiece)
            {
                CostumeKey += " " + ActivePiece.FilePath;
            }

            return CostumeKey;
        }

        /// <summary>
        /// The clothes Max or Monica wears, as their pack is named, for the faces of its picture banks.
        /// </summary>
        private string GetClothesPath(ActionPartyMember Member)
        {
            return BrightSky2Content.GetClothesPath(GetWornFileName(Member.ArrayWornItem[(int)CostumePiece.Kinds.Clothes], CostumePiece.Kinds.Clothes));
        }

        /// <summary>
        /// The model of a member on the floor after its clothes or its weapon changed. At the castle Monica takes hers once she leaves it.
        /// </summary>
        private void DressMember(ActionPartyMember Member)
        {
            PlayerCharacter WeaponCharacter = Member.GetWeaponCharacter();
            CharacterModel NewModel = LoadMemberModel(WeaponCharacter, GetCostumePieces(Member, false));
            if (Member.Character.Number == ActionCharacter.CharacterMonica && MonicaModel != null)
            {
                MonicaModel = NewModel;
                return;
            }

            bool AreMovesNew = Member.Character != WeaponCharacter;
            Member.Character = WeaponCharacter;
            Member.Model = NewModel;
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (AreMovesNew && Member == Seat.ActiveMember && Seat.Player != null)
                {
                    PlayerSeat TurnSeat = ActiveSeat;
                    SelectSeat(Seat);
                    RestartPlayer();
                    SelectSeat(TurnSeat);
                }
            }
        }

        /// <summary>
        /// MENU_ETC_FLAG_CHARA_RELOAD: Max and Monica take the clothes and the weapon chosen in the menu once it closes.
        /// </summary>
        private void DressParty()
        {
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                if (Member.Character.Number != ActionCharacter.CharacterRidepod)
                {
                    DressMember(Member);
                }
            }
        }

        /// <summary>
        /// The clothes change once with the end of the seventh chapter, as the next place is built.
        /// </summary>
        private void CheckLateClothes()
        {
            if (AreLateClothesWorn == AreClothesLate())
            {
                return;
            }

            AreLateClothesWorn = !AreLateClothesWorn;
            DressParty();
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                if (Member.Character.Number == ActionCharacter.CharacterRidepod)
                {
                    RefreshRidepod(Member);
                }
                else
                {
                    DressMenus(Member);
                }
            }
        }

        /// <summary>
        /// The Max or the Monica of the menus in the clothes worn.
        /// </summary>
        private void DressMenus(ActionPartyMember Member)
        {
            if (LensStage != null)
            {
                LensStage.SetHuman(Member.Character.Number, LoadLensHuman(Member));
            }

            // The poses of the invention menu are made again the next time it opens.
            Inventions.Stage = null;
        }

        /// <summary>
        /// ItemCmdEquipChange for something Max or Monica wears: it takes the place of what they had on, which goes in its slot of the bag. The
        /// Max inside the ridepod changes with him.
        /// </summary>
        private void WearClothes(PartyBagSlot Slot)
        {
            int ItemNumber = Slot.ItemNumber;
            int ItemType = ItemTable.GetInfo(ItemNumber).Type;
            ActionPartyMember Wearer = GetPartyMember(CostumePiece.GetOwner(ItemType));
            int Kind = (int)CostumePiece.GetKind(ItemType);
            Slot.ItemNumber = Wearer.ArrayWornItem[Kind];
            Wearer.ArrayWornItem[Kind] = ItemNumber;
            DressMenus(Wearer);
            ActionPartyMember Ridepod = GetPartyMember(ActionCharacter.CharacterRidepod);
            if (Wearer.Character.Number == ActionCharacter.CharacterMax && Ridepod != null)
            {
                RefreshRidepod(Ridepod);
            }

            LensStage.SetMachine(CreateLensMachine());
            PlaySystemSound(SystemSoundEquip);
        }

        /// <summary>
        /// DngMain's voice unit: while the ridepod is on the floor its voice starts when off and steps with its life and the monsters within
        /// 340, while the party's Voice Unit is on; another character stops it.
        /// </summary>
        private void StepRidepodVoice()
        {
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
                {
                    SelectSeat(Seat);
                }
            }

            StepActiveVoice();
            SelectSeat(ListSeat[0]);
        }

        private void StepActiveVoice()
        {
            if (ActiveMember.Character.Number != ActionCharacter.CharacterRidepod || !Bag.IsVoiceOn)
            {
                if (RidepodVoice.State != ActionRidepodVoice.VoiceStates.Off)
                {
                    RidepodVoice.Stop(Sounds, RidepodVoicePause);
                }

                return;
            }

            if (RidepodVoice.State == ActionRidepodVoice.VoiceStates.Off)
            {
                RidepodVoice.Start();
            }

            int NearMonsterCount = 0;
            foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
            {
                if (ActiveMonster.State != ActionMonster.StateNone && ActiveMonster.Life > 0
                    && ActionRidepodVoice.IsNearMonster(Vector3.Distance(ActiveMonster.Position, Player.Position)))
                {
                    ++NearMonsterCount;
                }
            }

            float LifeRate = 0f;
            if (ActiveMember.MaximumHP > 0)
            {
                LifeRate = Player.HP / (float)ActiveMember.MaximumHP;
            }

            RidepodVoice.Step(Sounds, LifeRate, NearMonsterCount);
        }

        /// <summary>
        /// A model of a chain (its full path), loaded the first time it is asked for.
        /// </summary>
        private CharacterModel LoadChainModel(string ModelPath)
        {
            CharacterModel LoadedModel;
            if (!DicChainModelByPath.TryGetValue(ModelPath, out LoadedModel))
            {
                LoadedModel = new CharacterModel(GraphicsDevice, Content, ModelPath);
                DicChainModelByPath.Add(ModelPath, LoadedModel);
            }

            return LoadedModel;
        }

        /// <summary>
        /// InitializeRobo's pieces: the arm and energy pack the ridepod starts with in its hands, and from its bag the legs and body whose
        /// models its file's chain has; then the chain as they make it.
        /// </summary>
        private void FitRidepodPieces(ActionPartyMember Member, string CharacterPath)
        {
            string BodyModelPath = string.Empty;
            PlayerCharacterPart BodyPart = FindChainPart(Member.Character, RidepodBodyPartName);
            if (BodyPart != null)
            {
                BodyModelPath = BodyPart.ModelPath;
            }

            Member.HeldLegs = null;
            Member.HeldBody = null;
            string PieceFolder = BrightSky2Content.WeaponsPath + CharacterPath;
            if (Directory.Exists(PieceFolder))
            {
                foreach (string PieceFilePath in Directory.GetFiles(PieceFolder, "*" + Weapon.FileExtension))
                {
                    Weapon Piece = new Weapon(BrightSky2Content.WeaponsPath, CharacterPath + "/" + Path.GetFileNameWithoutExtension(PieceFilePath));
                    if (Member.HeldLegs == null && Piece.RidepodPart == Weapon.RidepodParts.Legs && Piece.ModelPath == Member.Character.ModelPath)
                    {
                        Member.HeldLegs = new OwnedWeapon(Piece, false);
                    }
                    else if (Member.HeldBody == null && Piece.RidepodPart == Weapon.RidepodParts.Body && Piece.ModelPath == BodyModelPath)
                    {
                        Member.HeldBody = new OwnedWeapon(Piece, false);
                    }
                }
            }

            ApplyRidepodPieces(Member);
        }

        /// <summary>
        /// GetRoboPartsInfo and SetupRobo for the pieces fitted: the legs are the character (their model, motions, sounds, size, entry objects
        /// and move type), the arm hangs from their "body" frame of its number with its motions, its attack type and its sound bank, placed on
        /// the body's "arm" frame of the body's number; the body gives the defence and seats the Max inside of its number; the energy pack
        /// gives the life (CopyGameData: the life left is kept within it). The Max inside has the clothes and the cap Max wears. The chain's
        /// models are then loaded.
        /// </summary>
        private void ApplyRidepodPieces(ActionPartyMember Member)
        {
            PlayerCharacter Ridepod = Member.Character;
            int[] ArrayMaxItem = GetPartyMember(ActionCharacter.CharacterMax).ArrayWornItem;
            if (Member.HeldLegs != null)
            {
                Weapon Legs = Member.HeldLegs.Definition;
                PlayerCharacterPart LegChoice = FindPartChoice(Ridepod, RidepodLegPartName, Legs.ModelPath, 0);
                if (LegChoice != null)
                {
                    Ridepod.ModelPath = LegChoice.ModelPath;
                    Ridepod.ListMotion = new List<MonsterMotion>(LegChoice.ListMotion);
                    Ridepod.ListMotionName = new List<string>(LegChoice.ListMotionName);
                    Ridepod.ListSoundCue = new List<ActionSoundCue>(LegChoice.ListSoundCue);
                    Ridepod.ListEntryObject = new List<ActionEntryObject>(LegChoice.ListEntryObject);
                    Ridepod.Height = LegChoice.Height;
                    Ridepod.BodyWidth = LegChoice.BodyWidth;
                    Ridepod.IdleMotion = FindRidepodMotion(Ridepod, "立ち-足", "立ち-キャタピラ");
                    Ridepod.RunMotion = FindRidepodMotion(Ridepod, "走り-足", "走り-キャタピラ");
                    Ridepod.GuardHoldMotion = Ridepod.ListMotionName.IndexOf("ガード");
                    Ridepod.AttackMotion = Ridepod.ListMotionName.IndexOf("右手攻撃");
                }

                Ridepod.MoveType = Legs.PartType;
            }

            PlayerCharacterPart ArmPart = FindChainPart(Ridepod, RidepodArmPartName);
            if (ArmPart != null && Member.HeldMainWeapon != null)
            {
                Weapon Arm = Member.HeldMainWeapon.Definition;
                PlayerCharacterPart ArmChoice = FindPartChoice(Ridepod, RidepodArmPartName, Arm.ModelPath, 0);
                if (ArmChoice != null)
                {
                    ArmPart.ModelPath = ArmChoice.ModelPath;
                    ArmPart.ParentFrame = ArmChoice.ParentFrame;
                    ArmPart.MovedFrame = ArmChoice.MovedFrame;
                    ArmPart.Offset = ArmChoice.Offset;
                    ArmPart.ListMotion = new List<MonsterMotion>(ArmChoice.ListMotion);
                    ArmPart.ListMotionName = new List<string>(ArmChoice.ListMotionName);
                    ArmPart.ListSoundCue = new List<ActionSoundCue>(ArmChoice.ListSoundCue);
                }

                Ridepod.AttackType = Arm.PartType;
                Ridepod.SoundBank = GetRidepodSoundBank(Arm.PartOffset);
            }

            if (Member.HeldBody != null)
            {
                Weapon Body = Member.HeldBody.Definition;
                Ridepod.Defense = Body.Defense;
                if (ArmPart != null)
                {
                    ArmPart.PlaceFrame = "arm" + Body.PartOffset;
                }

                PlayerCharacterPart BodyPart = FindChainPart(Ridepod, RidepodBodyPartName);
                if (BodyPart != null)
                {
                    BodyPart.ModelPath = Body.ModelPath;
                }

                PlayerCharacterPart DriverPart = FindChainPart(Ridepod, BrightSky2Content.RidepodDriverPartName);
                string DriverName = BrightSky2Content.RidepodDriverPartName + ArrayMaxItem[(int)CostumePiece.Kinds.Clothes];
                if (AreLateClothesWorn)
                {
                    DriverName += BrightSky2Content.LateClothesEnd;
                }

                PlayerCharacterPart DriverChoice = FindPartChoice(Ridepod, DriverName, string.Empty, Body.PartOffset);
                if (DriverPart != null && DriverChoice != null)
                {
                    DriverPart.ModelPath = DriverChoice.ModelPath;
                }
            }

            PlayerCharacterPart CapPart = FindChainPart(Ridepod, BrightSky2Content.RidepodCapPartName);
            PlayerCharacterPart CapChoice = FindPartChoice(Ridepod, BrightSky2Content.RidepodCapPartName + ArrayMaxItem[(int)CostumePiece.Kinds.Head],
                string.Empty, 0);
            if (CapPart != null && CapChoice != null)
            {
                CapPart.ModelPath = CapChoice.ModelPath;
            }

            if (Member.HeldSubWeapon != null)
            {
                Weapon Pack = Member.HeldSubWeapon.Definition;
                PlayerCharacterPart PackPart = FindChainPart(Ridepod, RidepodPackPartName);
                if (PackPart != null)
                {
                    PackPart.ModelPath = Pack.ModelPath;
                }

                Ridepod.MaximumHP = Pack.Energy;
                Member.HP = Math.Min(Member.HP, Ridepod.MaximumHP);
            }

            ApplyRidepodCore(Member);

            Ridepod.ShadowModelName = BrightSky2Content.GetLegShadowName(Ridepod.ModelPath);
            string LegModelPath = BrightSky2Content.ModelsPath + Ridepod.ModelPath + BrightSky2Content.ModelExtension;
            if (CheckFile(LegModelPath))
            {
                CharacterModel LegModel = LoadChainModel(LegModelPath);
                if (Member.Model != LegModel && !DicChainModelByPath.ContainsValue(Member.Model))
                {
                    Member.Model.Dispose();
                }

                Member.Model = LegModel;
            }

            Member.ListPartModel.Clear();
            foreach (PlayerCharacterPart ActivePart in Ridepod.ListPart)
            {
                string PartModelPath = BrightSky2Content.ModelsPath + ActivePart.ModelPath + BrightSky2Content.ModelExtension;
                if (!CheckFile(PartModelPath))
                {
                    break;
                }

                Member.ListPartModel.Add(LoadChainModel(PartModelPath));
            }
        }

        /// <summary>
        /// The first of two motion names the ridepod's legs have (the legs' -足, else the treads' -キャタピラ), or -1.
        /// </summary>
        private static int FindRidepodMotion(PlayerCharacter Ridepod, string LegName, string TreadName)
        {
            int MotionIndex = Ridepod.ListMotionName.IndexOf(LegName);
            if (MotionIndex < 0)
            {
                MotionIndex = Ridepod.ListMotionName.IndexOf(TreadName);
            }

            return MotionIndex;
        }

        private static PlayerCharacterPart FindChainPart(PlayerCharacter Owner, string PartName)
        {
            foreach (PlayerCharacterPart ActivePart in Owner.ListPart)
            {
                if (ActivePart.Name == PartName)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        /// <summary>
        /// A part choice of that name, by its model (when ModelPath is given) or its offset (the Max inside, by the body's number), or null.
        /// </summary>
        private static PlayerCharacterPart FindPartChoice(PlayerCharacter Owner, string PartName, string ModelPath, int Offset)
        {
            foreach (PlayerCharacterPart ActiveChoice in Owner.ListPartChoice)
            {
                if (ActiveChoice.Name != PartName)
                {
                    continue;
                }

                if ((ModelPath != string.Empty && ActiveChoice.ModelPath == ModelPath) || (ModelPath == string.Empty && ActiveChoice.Offset == Offset))
                {
                    return ActiveChoice;
                }
            }

            return null;
        }

        /// <summary>
        /// GetRoboSoundFileName: the sound bank of an arm of that number, CH_0 followed by the number plus 0x27, kept within 0x28 to 0x32.
        /// </summary>
        private static string GetRidepodSoundBank(int ArmOffset)
        {
            int SoundNumber = ArmOffset + RidepodSoundOffset;
            if (SoundNumber < RidepodFirstSoundBank || SoundNumber > RidepodLastSoundBank)
            {
                SoundNumber = RidepodFirstSoundBank;
            }

            return "CH_0" + SoundNumber;
        }

        /// <summary>
        /// What the core gives the ridepod: the name it was given, and the defence of the Shield Kits over its body's.
        /// </summary>
        private void ApplyRidepodCore(ActionPartyMember Member)
        {
            Member.Character.Name = Bag.RidepodName;
            Member.DefenseBonus = DarkCloud2PartyGoods.GetShieldDefense(Bag.ShieldKitsFitted);
            if (Member == ActiveMember && Player != null)
            {
                Player.DefenseBonus = Member.DefenseBonus;
            }
        }

        /// <summary>
        /// A piece of the ridepod's bag fitted in the place of the one of its kind (the arm, legs, body or energy pack), which goes to the
        /// bag; the ridepod takes the floor again with its new chain.
        /// </summary>
        private void EquipRidepodPiece(ActionPartyMember Member, int Index)
        {
            List<OwnedWeapon> ListBagWeapon = Member.ListBagWeapon;
            OwnedWeapon NewPiece = ListBagWeapon[Index];
            OwnedWeapon OldPiece;
            switch (NewPiece.Definition.RidepodPart)
            {
                case Weapon.RidepodParts.Arm:
                    OldPiece = Member.HeldMainWeapon;
                    Member.HeldMainWeapon = NewPiece;
                    if (OldPiece != null)
                    {
                        // robo_data.abs: the ridepod's ABS is its own, whatever its arm.
                        NewPiece.Abs = OldPiece.Abs;
                        OldPiece.Abs = 0f;
                    }
                    break;

                case Weapon.RidepodParts.Pack:
                    OldPiece = Member.HeldSubWeapon;
                    Member.HeldSubWeapon = NewPiece;
                    break;

                case Weapon.RidepodParts.Legs:
                    OldPiece = Member.HeldLegs;
                    Member.HeldLegs = NewPiece;
                    break;

                case Weapon.RidepodParts.Body:
                    OldPiece = Member.HeldBody;
                    Member.HeldBody = NewPiece;
                    break;

                default:
                    return;
            }

            if (OldPiece == null)
            {
                ListBagWeapon.RemoveAt(Index);
            }
            else
            {
                ListBagWeapon[Index] = OldPiece;
            }

            RefreshRidepod(Member);
        }

        /// <summary>
        /// The ridepod's chain made again; on the floor, it takes its place again with it.
        /// </summary>
        private void RefreshRidepod(ActionPartyMember Member)
        {
            PlayerSeat TurnSeat = ActiveSeat;
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.ActiveMember == Member)
                {
                    SelectSeat(Seat);
                }
            }

            if (Member != ActiveMember)
            {
                ApplyRidepodPieces(Member);
                return;
            }

            Member.HP = Player.HP;
            ApplyRidepodPieces(Member);
            ActionCharacter OldPlayer = Player;
            OldPlayer.Leave();
            SetActiveWeapons();
            CreatePlayer(OldPlayer.Position, OldPlayer.Facing);
            Player.HP = Math.Max(1, Member.HP);
            Player.TargetNumber = OldPlayer.TargetNumber;
            Player.IsLockedOn = OldPlayer.IsLockedOn;
            SelectSeat(TurnSeat);
        }

        /// <summary>
        /// A weapon file of Weapons, or null when the path is empty or the file missing.
        /// </summary>
        private Weapon LoadWeapon(string WeaponPath)
        {
            if (WeaponPath == string.Empty || !CheckFile(BrightSky2Content.WeaponsPath + WeaponPath + Weapon.FileExtension))
            {
                return null;
            }

            return new Weapon(BrightSky2Content.WeaponsPath, WeaponPath);
        }

        private CharacterModel LoadWeaponModel(Weapon LoadedWeapon)
        {
            if (LoadedWeapon == null)
            {
                return null;
            }

            string ModelPath = BrightSky2Content.ModelsPath + LoadedWeapon.ModelPath + BrightSky2Content.ModelExtension;
            CharacterModel LoadedModel;
            if (DicWeaponModelByPath.TryGetValue(ModelPath, out LoadedModel))
            {
                return LoadedModel;
            }

            if (!CheckFile(ModelPath))
            {
                return null;
            }

            LoadedModel = new CharacterModel(GraphicsDevice, Content, ModelPath);
            DicWeaponModelByPath.Add(ModelPath, LoadedModel);
            return LoadedModel;
        }

        /// <summary>
        /// MenuItemChrLoad: the model of the weapon's status page, upright, is the item's own one rather than the one held in the hand; a weapon or a part
        /// without it shows the latter.
        /// </summary>
        private CharacterModel LoadStatusModel(OwnedWeapon ShownWeapon)
        {
            CharacterModel StatusModel;
            string WeaponPath = ShownWeapon.Definition.RelativePath;
            if (DicStatusModelByPath.TryGetValue(WeaponPath, out StatusModel))
            {
                return StatusModel;
            }

            DarkCloud2ItemInfo Info = PartyGoods.GetWeaponInfo(ShownWeapon);
            string ModelPath = string.Empty;
            if (Info != null)
            {
                ModelPath = BrightSky2Content.GetItemModelPath(Info);
            }

            if (ModelPath == string.Empty)
            {
                StatusModel = LoadWeaponModel(ShownWeapon.Definition);
            }
            else
            {
                StatusModel = GetMonsterModel(ModelPath);
            }

            DicStatusModelByPath.Add(WeaponPath, StatusModel);
            return StatusModel;
        }

        /// <summary>
        /// The two weapons a character starts with, in its hands. Max finds his first ones in the story.
        /// </summary>
        private void LoadStartingWeapons(ActionPartyMember Member)
        {
            Member.HeldMainWeapon = null;
            Member.HeldSubWeapon = null;
            Member.ListBagWeapon.Clear();
            if (Member.Character.Number == ActionCharacter.CharacterMax)
            {
                return;
            }

            Weapon StartingWeapon = LoadWeapon(Member.Character.StartingWeaponPath);
            Weapon StartingSubWeapon = LoadWeapon(Member.Character.StartingSubWeaponPath);
            if (StartingWeapon != null)
            {
                Member.HeldMainWeapon = new OwnedWeapon(StartingWeapon, false);
            }

            if (StartingSubWeapon != null)
            {
                Member.HeldSubWeapon = new OwnedWeapon(StartingSubWeapon, false);
            }
        }

        /// <summary>
        /// EquipDirect: the bag's weapon at Index changes places with the one the character holds of its kind; its hands take it from the next
        /// tick on.
        /// </summary>
        private void EquipFromBag(ActionPartyMember Member, int Index)
        {
            if (Member.Character.Number == ActionCharacter.CharacterRidepod)
            {
                EquipRidepodPiece(Member, Index);
                return;
            }

            List<OwnedWeapon> ListBagWeapon = Member.ListBagWeapon;
            OwnedWeapon NewWeapon = ListBagWeapon[Index];
            if (Member.IsSubWeaponFile(NewWeapon.Definition.RelativePath))
            {
                ListBagWeapon[Index] = Member.HeldSubWeapon;
                Member.HeldSubWeapon = NewWeapon;
            }
            else
            {
                if (DarkCloud2FishingRod.IsRod(NewWeapon) && !DarkCloud2FishingRod.IsRod(Member.HeldMainWeapon))
                {
                    ReplacedWeapon = Member.HeldMainWeapon;
                }

                ListBagWeapon[Index] = Member.HeldMainWeapon;
                Member.HeldMainWeapon = NewWeapon;
            }

            if (ListBagWeapon[Index] == null)
            {
                ListBagWeapon.RemoveAt(Index);
            }

            if (Member == ActiveMember)
            {
                SetActiveWeapons();
                Player.SetWeapons(MainWeapon, SubWeapon, MainWeaponModel, SubWeaponModel);
            }
        }

        /// <summary>
        /// The weapons and models of the character on the floor.
        /// </summary>
        private void SetActiveWeapons()
        {
            MainWeapon = ActiveMember.MainWeapon;
            SubWeapon = ActiveMember.SubWeapon;
            MainWeaponModel = null;
            SubWeaponModel = null;

            // The ridepod's arm and pack are parts of its chain, not weapons held in a hand.
            if (ActiveMember.Character.MainWeaponFrame != string.Empty)
            {
                MainWeaponModel = LoadWeaponModel(MainWeapon);
            }

            if (ActiveMember.Character.SubWeaponFrame != string.Empty)
            {
                SubWeaponModel = LoadWeaponModel(SubWeapon);
            }
        }

        /// <summary>
        /// The member of the party with that number, or null.
        /// </summary>
        private ActionPartyMember GetPartyMember(int CharacterNumber)
        {
            if (CharacterNumber == ActionCharacter.CharacterMonster)
            {
                if (!Bag.HasMonsterForms())
                {
                    return null;
                }

                return GetMonsterForm(Bag.MonsterFormNumber);
            }

            foreach (ActionPartyMember Member in ListPartyMember)
            {
                if (Member.Character.Number == CharacterNumber)
                {
                    return Member;
                }
            }

            return null;
        }

        /// <summary>
        /// GetNowPartyMember: the character with that number once the story has it in the party, or null. The monster form comes with Monica.
        /// </summary>
        private ActionPartyMember GetJoinedMember(int CharacterNumber)
        {
            int StoryNumber = CharacterNumber;
            if (CharacterNumber == ActionCharacter.CharacterMonster)
            {
                StoryNumber = ActionCharacter.CharacterMonica;
            }

            if (!StoryEvents.HasPartyMember(StoryNumber))
            {
                return null;
            }

            return GetPartyMember(CharacterNumber);
        }

        /// <summary>
        /// ChangeSetUnit's partner for L3: Max and Monica take each other's place; the ridepod has none.
        /// </summary>
        private ActionPartyMember GetQuickPartner()
        {
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMax)
            {
                return GetJoinedMember(ActionCharacter.CharacterMonica);
            }

            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonica)
            {
                return GetJoinedMember(ActionCharacter.CharacterMax);
            }

            return null;
        }

        /// <summary>
        /// ChangeSetUnit's ride for R3 (DNG_CHANGE_UNIT_RIDE): Max climbs into the ridepod and the ridepod lets Max out; Monica takes her
        /// monster form and the form gives Monica back. The ridepod only runs with life left in it and in Max, the form with WHP left in its
        /// badge (CheckQuickChange); the form and Monica share their life.
        /// </summary>
        private ActionPartyMember GetRidePartner()
        {
            ActionPartyMember MonicaMember = GetPartyMember(ActionCharacter.CharacterMonica);
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster)
            {
                if (MonicaMember != null)
                {
                    MonicaMember.HP = Player.HP;
                }

                return MonicaMember;
            }

            if (ActiveMember == MonicaMember)
            {
                ActionPartyMember Form = GetPartyMember(ActionCharacter.CharacterMonster);
                MonsterBadge FormBadge = Bag.GetBadgeOfForm(Bag.MonsterFormNumber);
                if (Form == null || FormBadge == null || FormBadge.HP <= 0f)
                {
                    return null;
                }

                Form.HP = Player.HP;
                return Form;
            }

            ActionPartyMember MaxMember = GetPartyMember(ActionCharacter.CharacterMax);
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                return MaxMember;
            }

            ActionPartyMember RidepodMember = GetJoinedMember(ActionCharacter.CharacterRidepod);
            if (ActiveMember != MaxMember || RidepodMember == null || RidepodMember.HP <= 0 || Player.HP <= 0)
            {
                return null;
            }

            return RidepodMember;
        }

        /// <summary>
        /// DNG_CHANGE_UNIT_PARTNER (L3) or DNG_CHANGE_UNIT_RIDE (R3) while the character is free to act: the strip of change_logo crosses the
        /// screen, then the partner takes the floor at the same place, facing the same way, with the same target and its own life.
        /// </summary>
        private void StartQuickChange(bool IsRide)
        {
            if (!Player.CanOpenMenu || Player.HP <= 0 || Player.Status.Has(ActionCharacterStatus.Immobile))
            {
                return;
            }

            ActionPartyMember Partner = GetQuickPartner();
            if (IsRide)
            {
                Partner = GetRidePartner();
            }

            if (Partner == null || Partner.HP <= 0 || IsPlayedByOther(Partner.Character.Number) || FloorTask.IsSealedFor(Partner.Character.Number))
            {
                return;
            }

            RidepodVoice.Stop(Sounds, RidepodVoicePause);
            QuickChange.Start(Partner.Character.Number);
            StatusBoard.HideForMenu();
        }

        /// <summary>
        /// The quick change while it runs: the floor stands still; once the strip has crossed, the partner takes the floor.
        /// </summary>
        private void UpdateQuickChange()
        {
            if (QuickChange.Update())
            {
                ChangePartner(QuickChange.CharacterNumber);
                StatusBoard.ShowAfterMenu();
                TickTimeLeft = 0;
            }
        }

        /// <summary>
        /// The main menu with what the party can open now, its lens on the place it is in.
        /// </summary>
        private void OpenMainMenu()
        {
            MainMenu.IsMakeKnown = PartyGoods.GetCount(DarkCloud2ItemTable.ItemCamera) > 0;
            MainMenu.IsHelpKnown = HasHelp();
            MainMenu.IsMoveKnown = StoryEvents.GetFlag(MoveKnownFlag) != 0;
            // The first player leads the party to another floor.
            MainMenu.IsMoveKnown &= ActiveSeat.IsFirst;
            MainMenu.IsMoveLocked = StoryEvents.IsPartyLocked;
            MainMenu.IsCharacterLocked = !CanChangePartner();
            MainMenu.IsInFuture = ActiveTownRoom != null && TownRoom.IsFutureMap(ActiveTownRoom.MapNumber);
            MainMenu.IsFutureClosed = StoryEvents.GetFlag(FutureHolesFlag) != 0 && StoryEvents.GetFlag(FutureHealedFlag) == 0;
            MainMenu.PlaceName = GetMenuPlaceName();
            MainMenu.Day = Clock.GetDay();
            MainMenu.Hour = Clock.GetHour();
            MainMenu.SetTopic(Bag.Fishing.Tour.GetRunningTour(), Bag.Fishing.Tour.GetHoursLeft(Clock.GetDay(), Clock.GetHour()));
            MainMenu.Open(ActiveTownRoom != null, Options.GetChoice(DarkCloud2Options.Lines.CursorMemory) == 0);
        }

        /// <summary>
        /// The place on the main menu's board: the dungeon without its floor, or the map.
        /// </summary>
        private string GetMenuPlaceName()
        {
            if (ActiveTownRoom != null)
            {
                return GetTownPlaceName();
            }

            if (ActiveBossRoom != null && ActiveBossRoom.PlaceName != string.Empty)
            {
                return ActiveBossRoom.PlaceName;
            }

            return Dungeon.Title;
        }

        /// <summary>
        /// The main menu between its pages: the one it opens takes over until it closes, then the frame comes back.
        /// </summary>
        private void UpdateMainMenu()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            DarkCloud2MainMenu.Pages ChosenPage = MainMenu.Update(VillagePad, ActivePad.KeyPressed(Keys.W));
            PartnerMenu.SetLens(MainMenu.LensPlace);
            PlayMenuSounds(MainMenu.ListSound);
            switch (ChosenPage)
            {
                case DarkCloud2MainMenu.Pages.Item:
                    OpenItemPage();
                    ItemMenu.LensX = MainMenu.LensPlace;
                    break;

                case DarkCloud2MainMenu.Pages.Character:
                    OpenPartnerMenu();
                    PartnerMenu.IsFromMenu = true;
                    PartnerMenu.SetLens(MainMenu.LensPlace);
                    break;

                case DarkCloud2MainMenu.Pages.Make:
                    OpenInventions(false);
                    break;

                case DarkCloud2MainMenu.Pages.Options:
                    OptionMenu.Open();
                    break;

                case DarkCloud2MainMenu.Pages.Help:
                    HelpMenu.Open(false);
                    break;

                case DarkCloud2MainMenu.Pages.FloorMap:
                    OpenFloorMap(Dungeon, FloorNumber, false);
                    FloorMap.IsFromMenu = true;
                    FloorMap.IsPaid = ActiveBossRoom == null && !FloorTask.IsBattleClear;
                    break;

                case DarkCloud2MainMenu.Pages.WorldMap:
                    WorldMap.Open(StoryEvents, ActiveTownRoom.MapNumber);
                    break;
            }

            if (!MainMenu.IsOpen)
            {
                LeaveMainMenu();
            }
        }

        /// <summary>
        /// The floor goes on without the menu.
        /// </summary>
        private void LeaveMainMenu()
        {
            MainMenu.Close();
            StatusBoard.ShowAfterMenu();
            TickTimeLeft = 0;
            ClearLatches();
        }

        private void UpdateOptionMenu()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            MainMenu.StepBack();
            OptionMenu.Update(VillagePad);
            PlayMenuSounds(OptionMenu.ListSound);
            if (!OptionMenu.IsOpen)
            {
                ApplyOptions();
            }
        }

        /// <summary>
        /// What the options change right away; the others are asked when they count.
        /// </summary>
        private void ApplyOptions()
        {
            MiniMap.Mode = (ActionMiniMap.MapModes)Options.GetChoice(DarkCloud2Options.Lines.Map);
            ApplyEventOptions();
            Clock.IsFast = Options.GetChoice(DarkCloud2Options.Lines.TimeSpeed) != 0;
            FirstSeat.Vibration.IsEnabled = Options.GetChoice(DarkCloud2Options.Lines.Vibration) == 0;
            if (SecondSeat != null)
            {
                SecondSeat.Vibration.IsEnabled = FirstSeat.Vibration.IsEnabled;
            }

            if (SoundPlayer != null)
            {
                SoundPlayer.SetMono(Options.GetChoice(DarkCloud2Options.Lines.Sound) != 0);
            }
        }

        private void ApplyEventOptions()
        {
            StoryEvents.SetTalkSpeed(Options.GetChoice(DarkCloud2Options.Lines.MessageSpeed) != 0);
            StoryEvents.Movie.AreCaptionsHidden = Options.GetChoice(DarkCloud2Options.Lines.Captions) != 0;
        }

        private void UpdateWorldMap()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            DarkCloud2WorldMap.MapResults Result = WorldMap.Update(VillagePad);
            PlayMenuSounds(WorldMap.ListSound);
            if (Result != DarkCloud2WorldMap.MapResults.Chosen)
            {
                return;
            }

            WorldMapPlace ChosenPlace = WorldMap.ChosenPlace;
            if (ChosenPlace.IsDungeon && ChosenPlace.FloorNumber == WorldMapPlace.AskedFloor)
            {
                WorldDungeon = GridDungeon.GetDungeon(ChosenPlace.DungeonNumber);
                OpenFloorMap(WorldDungeon, EntranceFloorNumber, false);
                return;
            }

            LeaveMainMenu();
            if (ChosenPlace.IsDungeon)
            {
                GoToEventDungeon(GridDungeon.GetDungeon(ChosenPlace.DungeonNumber), ChosenPlace.FloorNumber, FloorStartProgram);
                LeaveStoryFloor();
                return;
            }

            // A future is shown as the village made it.
            foreach (VillagePlace ActivePlace in ListVillage)
            {
                if (ActivePlace.FutureNumber == ChosenPlace.MapNumber)
                {
                    ActiveTownRoom = TownRoom.GetRoom(ActivePlace.Number);
                }
            }

            PendingFloor = NoFloor;
            GoToEventMap(ChosenPlace.MapNumber, TownRoom.WalkInEvent);
            LeaveStoryFloor();
        }

        /// <summary>
        /// The floor map opened by the main menu: the entrance of the dungeon the party is in, or a floor of the one the world map gave.
        /// </summary>
        private void EndMenuFloorMap(DarkCloud2FloorMap.MapResults Result)
        {
            bool IsWorldChoice = MainMenu.OpenedPage == DarkCloud2MainMenu.Pages.WorldMap;
            if (Result == DarkCloud2FloorMap.MapResults.Closed)
            {
                if (IsWorldChoice)
                {
                    WorldMap.Open(StoryEvents, ActiveTownRoom.MapNumber);
                }

                return;
            }

            LeaveMainMenu();
            if (IsWorldChoice)
            {
                GoToEventDungeon(WorldDungeon, FloorMap.ChosenFloor, FloorStartProgram);
                LeaveStoryFloor();
                return;
            }

            if (FloorMap.IsPaid)
            {
                Bag.Money -= (Bag.Money + 1) / 2;
            }

            LeaveFloorMap(FloorMap.ChosenFloor);
        }

        /// <summary>
        /// The main menu, or the page the frame moves for, under what the page draws itself.
        /// </summary>
        private void DrawMainMenu(CustomSpriteBatch g)
        {
            g.End();
            MainMenu.DrawBack(g, 0f);
            if (MainMenu.OpenedPage == DarkCloud2MainMenu.Pages.Character)
            {
                PartnerMenu.DrawPage(g);
            }

            if (ItemMenu.IsOpen)
            {
                DrawItemMenu(g);
            }

            MainMenu.DrawFront(g);
            MonsterBox.Draw(g, LastGameTime, ModelEffect);
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }

        /// <summary>
        /// The picture the main menu keeps of the scene, without the marks and the gauges.
        /// </summary>
        private void TakeMenuPicture(CustomSpriteBatch g)
        {
            Viewport ScreenView = GraphicsDevice.Viewport;
            if (MainMenu.PictureTarget == null || MainMenu.PictureTarget.Width != ScreenView.Width || MainMenu.PictureTarget.Height != ScreenView.Height)
            {
                if (MainMenu.PictureTarget != null)
                {
                    MainMenu.PictureTarget.Dispose();
                }

                MainMenu.PictureTarget = new RenderTarget2D(GraphicsDevice, ScreenView.Width, ScreenView.Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0,
                    RenderTargetUsage.PreserveContents);
            }

            RenderTargetBinding[] ArrayBinding = GraphicsDevice.GetRenderTargets();
            GraphicsDevice.SetRenderTarget(MainMenu.PictureTarget);
            ActiveScreenTarget = MainMenu.PictureTarget;
            IsPhotoDrawn = true;
            DrawScreen(g);
            g.End();
            IsPhotoDrawn = false;
            ActiveScreenTarget = null;
            GraphicsDevice.SetRenderTargets(ArrayBinding);
            GraphicsDevice.Viewport = ScreenView;
            MainMenu.IsPictureNeeded = false;
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }

        /// <summary>
        /// The partner menu (MenuCharaChangeInit for the dungeon) with the party's life, the floor standing still.
        /// </summary>
        private void OpenPartnerMenu()
        {
            StoreActiveLife();
            PartnerMenu.ClearMembers();
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                if (StoryEvents.HasPartyMember(Member.Character.Number) && !IsPlayedByOther(Member.Character.Number)
                    && (ActiveTownRoom == null || Member.Character.Number != ActionCharacter.CharacterRidepod))
                {
                    PartnerMenu.SetMember(Member.Character.Number, Member.HP, Member.MaximumHP);
                }
            }

            // The monster's place: in the party with the Badge Box and a badge, its life the form's WHP, none once the form has fallen.
            MonsterBadge FormBadge = Bag.GetBadgeOfForm(Bag.MonsterFormNumber);
            if (GetJoinedMember(ActionCharacter.CharacterMonster) != null && FormBadge != null && !IsPlayedByOther(ActionCharacter.CharacterMonster))
            {
                int FormLife = (int)Math.Ceiling(FormBadge.HP);
                if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster && (Player.HP <= 0 || Player.IsFormSpent))
                {
                    FormLife = 0;
                }

                PartnerMenu.SetMember(ActionCharacter.CharacterMonster, FormLife, (int)FormBadge.MaximumHP);
            }

            for (int C = ActionCharacter.CharacterMax; C <= ActionCharacter.CharacterMonster; ++C)
            {
                PartnerMenu.SetSealed(C, FloorTask.IsSealedFor(C));
            }

            RidepodVoice.Stop(Sounds, RidepodVoicePause);
            Player.RemoveThrowItem();
            PartnerMenu.AllyText = GetAllyText();
            PartnerMenu.IsFromMenu = false;
            PartnerMenu.Open(ActiveMember.Character.Number);
            StatusBoard.HideForMenu();
        }

        /// <summary>
        /// The partner menu while it is open: the arrows pressed this frame give a direction from those held; once it has closed, the partner
        /// it chose takes the floor and the floor fades in.
        /// </summary>
        private void UpdatePartnerMenu()
        {
            if (MainMenu.IsOpen)
            {
                MainMenu.StepBack();
                PartnerMenu.SetLens(MainMenu.LensPlace);
            }

            if (MonsterBox.IsOpen)
            {
                UpdateMonsterBox();
                PartnerMenu.Update(-1, false, false, false, false);
                PlaySoundRequests();
                return;
            }

            int Direction = -1;
            if (ActivePad.InputUpPressed() || ActivePad.InputDownPressed() || ActivePad.InputLeftPressed() || ActivePad.InputRightPressed())
            {
                Direction = ActionPartnerMenu.GetDirection(ActivePad.InputUpHold(), ActivePad.InputDownHold(), ActivePad.InputLeftHold(),
                    ActivePad.InputRightHold());
            }

            ActionPartnerMenu.MenuResults Result = PartnerMenu.Update(Direction, ActivePad.InputLeftPressed(), ActivePad.InputRightPressed(),
                ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed() || ActivePad.KeyPressed(Keys.R));

            switch (Result)
            {
                case ActionPartnerMenu.MenuResults.Cursor:
                    PlaySystemSound(SystemSoundCursor);
                    break;

                case ActionPartnerMenu.MenuResults.Refused:
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case ActionPartnerMenu.MenuResults.NextAlly:
                    ChooseNextAlly();
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case ActionPartnerMenu.MenuResults.MonsterBox:
                    OpenMonsterBox(ActiveTownRoom == null);
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case ActionPartnerMenu.MenuResults.Decide:
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case ActionPartnerMenu.MenuResults.Closed:
                    TickTimeLeft = 0;
                    if (MainMenu.IsOpen && PartnerMenu.ChosenNumber < 0)
                    {
                        PlaySystemSound(SystemSoundCancel);
                        MainMenu.Return();
                        break;
                    }

                    MainMenu.Close();
                    if (PartnerMenu.ChosenNumber >= 0)
                    {
                        ChangePartner(PartnerMenu.ChosenNumber);
                    }

                    if (IsFormDeathMenu)
                    {
                        LeaveFallenForm();
                    }

                    StatusBoard.ShowAfterMenu();
                    break;
            }

            PlaySoundRequests();
        }

        /// <summary>
        /// CHR_CNG_ACTION_MONSTER_BOX and MENU_ITEM_SUB_MENU_MONSTER_BOX: the monster box over the partner menu or the item menu, the hand on the
        /// badge of the form Monica has. Transform is only offered from the partner menu of a dungeon.
        /// </summary>
        private void OpenMonsterBox(bool IsTransformOffered)
        {
            MonsterBox.IsTransformOffered = IsTransformOffered;
            MonsterBox.Open(this, Bag, ItemTable, Bag.MonsterFormNumber);
        }

        /// <summary>
        /// The monster box while it is open: once it has faded out after Transform, the partner menu changes Monica into the form chosen.
        /// </summary>
        private void UpdateMonsterBox()
        {
            ActionMonsterBox.BoxResults Result = MonsterBox.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(), ActivePad.InputLeftPressed(),
                ActivePad.InputRightPressed(), ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed(), ActivePad.InputLButtonPressed(),
                ActivePad.InputRButtonPressed());

            if (Result == ActionMonsterBox.BoxResults.Transform)
            {
                Bag.MonsterFormNumber = MonsterBox.ChosenForm;
                PartnerMenu.ChooseMonster();
            }
        }

        /// <summary>
        /// MOS_SELECT_ACTION_COMMANDS's Transform: faint when Monica has no life, is cursed, stopped or stoned, or the badge's WHP is gone.
        /// </summary>
        public bool CanTransform(MonsterBadge ActiveBadge)
        {
            int MonicaLife = Player.HP;
            ActionPartyMember MonicaMember = GetPartyMember(ActionCharacter.CharacterMonica);
            if (ActiveMember.Character.Number != ActionCharacter.CharacterMonica && ActiveMember.Character.Number != ActionCharacter.CharacterMonster
                && MonicaMember != null)
            {
                MonicaLife = MonicaMember.HP;
            }

            int Blocking = ActionCharacterStatus.Curse | ActionCharacterStatus.Stop | ActionCharacterStatus.Stone;
            return MonicaLife > 0 && ActiveBadge.HP > 0f && (ActiveMember.Status.Flags & Blocking) == 0;
        }

        /// <summary>
        /// The form list's dark line: the form Monica has on the floor.
        /// </summary>
        public bool IsFormOnFloor(int MonsterNumber)
        {
            return ActiveMember.Character.Number == ActionCharacter.CharacterMonster && Bag.MonsterFormNumber == MonsterNumber;
        }

        /// <summary>
        /// GetAttackVol for the status page: the form's weapon by the badge's level, raised by the stronger form badge.
        /// </summary>
        public int GetFormAttack(MonsterBadge ActiveBadge, int MonsterNumber)
        {
            ActionPartyMember Form = GetMonsterForm(MonsterNumber);
            if (Form == null || Form.MainWeapon == null)
            {
                return 0;
            }

            return (int)(GetFormRate() * ActiveBadge.GetAttack(Form.MainWeapon.Attack));
        }

        /// <summary>
        /// GetDefenceVol for the status page: the form's defence by the badge's level and degree, raised by the stronger form badge.
        /// </summary>
        public int GetFormDefense(MonsterBadge ActiveBadge, int MonsterNumber)
        {
            ActionPartyMember Form = GetMonsterForm(MonsterNumber);
            if (Form == null)
            {
                return 0;
            }

            return (int)(GetFormRate() * ActiveBadge.GetDefense(Form.Character.Defense));
        }

        private float GetFormRate()
        {
            if (Bag.HasBadge(PartyBag.BadgeStrongerForm))
            {
                return StrongerMonsterFormRate;
            }

            return 1f;
        }

        public void PlayMenuSound(string Bank, int SoundNumber)
        {
            Sounds.Play(Bank, SoundNumber);
        }

        /// <summary>
        /// The name of a form: its monster's in the base table.
        /// </summary>
        public string GetFormName(int MonsterNumber)
        {
            Monster FormMonster = GetMonsterDefinition(MonsterNumber);
            if (FormMonster == null)
            {
                return MonsterNumber.ToString();
            }

            return FormMonster.Name;
        }

        /// <summary>
        /// The floor's logo script puts Monica in the lead on a floor whose seal keeps Max out, and Max on one that keeps her out.
        /// </summary>
        private void LeadWithAllowedMember()
        {
            if (!FloorTask.IsSealedFor(ActiveMember.Character.Number))
            {
                return;
            }

            int LeaderNumber = ActionCharacter.CharacterMax;
            if (FloorTask.IsSealedFor(LeaderNumber))
            {
                LeaderNumber = ActionCharacter.CharacterMonica;
            }

            ChangePartner(LeaderNumber);
        }

        /// <summary>
        /// The character of the party with that number takes the floor at the same place, facing the same way, with its life and its weapons.
        /// </summary>
        private void ChangePartner(int CharacterNumber)
        {
            ActionPartyMember Partner = GetPartyMember(CharacterNumber);
            if (Partner == null || Partner == ActiveMember)
            {
                return;
            }

            StoreActiveLife();
            Player.Leave();
            ActiveMember = Partner;
            if (CharacterNumber == ActionCharacter.CharacterMonster)
            {
                SyncFormLife(Partner);
            }

            SetActiveWeapons();
            ActionCharacter OldPlayer = Player;
            CreatePlayer(OldPlayer.Position, OldPlayer.Facing);
            Player.HP = Math.Max(1, ActiveMember.HP);
            Player.TargetNumber = OldPlayer.TargetNumber;
            Player.IsLockedOn = OldPlayer.IsLockedOn;
            if (ActiveTownRoom != null)
            {
                StoryEvents.Scene.RestorePartyCharacter();
            }
        }

        /// <summary>
        /// The character on the floor, standing at a place, taking the monsters' and the floor's ties.
        /// </summary>
        private void CreatePlayer(Vector3 StartPosition, float StartFacing)
        {
            Player = new ActionCharacter(ActiveMember.Character, ActiveMember.ActionScript, MainWeapon, SubWeapon, ActiveMember.Model,
                ActiveMember.ListPartModel, MainWeaponModel, SubWeaponModel, Monsters, StartPosition, StartFacing);
            Player.WornWeapon = ActiveMember.HeldMainWeapon;
            Player.DefenseBonus = ActiveMember.DefenseBonus;
            Player.MaximumHP = ActiveMember.MaximumHP;
            Player.Status = ActiveMember.Status;
            if (ActiveItems != null)
            {
                ActiveItems.Member = ActiveMember;
                ActiveItems.BattleBank = Monsters.BattleSoundBank;
                Player.ActiveItems = ActiveItems;
            }
            if (ActiveMember.Character.Number != ActionCharacter.CharacterRidepod)
            {
                Player.WornSubWeapon = ActiveMember.HeldSubWeapon;
            }

            Player.CharacterId = ActionCollisionPrimitive.PlayerCharacterId;
            if (!ActiveSeat.IsFirst && ListSeat.Count == SeatCount)
            {
                Player.CharacterId = ActionCollisionPrimitive.SecondPlayerCharacterId;
            }

            Monsters.Player = Player;
            ListFloorPlayers();
            Player.DefaultFootSound = Floor.Map.DefaultFootSound;
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMax)
            {
                Player.AddMotions(AnglerPack);
            }

            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster)
            {
                SetFormPlayer();
            }
        }

        /// <summary>
        /// The characters the monsters and the pickups see: those of the players on the floor.
        /// </summary>
        private void ListFloorPlayers()
        {
            Monsters.ListPlayer.Clear();
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.Player != null)
                {
                    Monsters.ListPlayer.Add(Seat.Player);
                }
            }
        }

        /// <summary>
        /// The monster form Monica takes, loaded once: Characters/Monster/000.bsc with its model, script, effects and attack.
        /// </summary>
        public ActionPartyMember GetMonsterForm(int MonsterNumber)
        {
            ActionPartyMember Form;
            if (DicMonsterFormByNumber.TryGetValue(MonsterNumber, out Form))
            {
                return Form;
            }

            Form = LoadPartyMember(BrightSky2Content.GetMonsterFormPath(MonsterNumber));
            if (Form != null)
            {
                LoadEffects(Form.Character.ListEffect);
            }

            DicMonsterFormByNumber.Add(MonsterNumber, Form);
            return Form;
        }

        /// <summary>
        /// The life of the character leaving the floor; the monster form's is Monica's (SetChrNo gives the form Monica's HP gauge).
        /// </summary>
        private void StoreActiveLife()
        {
            ActiveMember.HP = Player.HP;
            ActionPartyMember MonicaMember = GetPartyMember(ActionCharacter.CharacterMonica);
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster && MonicaMember != null)
            {
                MonicaMember.HP = Player.HP;
            }
        }

        /// <summary>
        /// The form's life and its top are Monica's.
        /// </summary>
        private void SyncFormLife(ActionPartyMember Form)
        {
            ActionPartyMember MonicaMember = GetPartyMember(ActionCharacter.CharacterMonica);
            if (MonicaMember == null)
            {
                return;
            }

            Form.MaximumHPBonus = MonicaMember.MaximumHP - Form.Character.MaximumHP;
            Form.HP = MonicaMember.HP;
        }

        /// <summary>
        /// SetChrNo and RefreshParamater for USER_CHARA_MONSTER: the form on the floor gets its badge, its monster's numbers, Monica's life
        /// and the badge's attack and defence.
        /// </summary>
        private void SetFormPlayer()
        {
            Player.FormBadge = Bag.GetBadgeOfForm(Bag.MonsterFormNumber);
            Player.FormMonsterNumber = Bag.MonsterFormNumber;
            Player.FormUserMonsterId = -1;
            Monster FormMonster = GetMonsterDefinition(Bag.MonsterFormNumber);
            if (FormMonster != null)
            {
                Player.FormUserMonsterId = FormMonster.BadgeNumber;
            }

            SyncFormLife(ActiveMember);
            Player.MaximumHP = ActiveMember.MaximumHP;
            Player.HP = Math.Max(0, ActiveMember.HP);
            RefreshFormParameters();
        }

        /// <summary>
        /// RefreshParamater's monster branch: the badge's attack (GetAttackVol) and defence (GetDefenceVol) from the form's, a quarter more
        /// with the 11th badge.
        /// </summary>
        private void RefreshFormParameters()
        {
            MonsterBadge FormBadge = Player.FormBadge;
            if (FormBadge == null)
            {
                return;
            }

            float Rate = 1f;
            if (Bag.HasBadge(PartyBag.BadgeStrongerForm))
            {
                Rate = StrongerMonsterFormRate;
            }

            int FormAttack = 0;
            if (ActiveMember.MainWeapon != null)
            {
                FormAttack = ActiveMember.MainWeapon.Attack;
            }

            Player.FormAttack = (int)(Rate * FormBadge.GetAttack(FormAttack));
            Player.DefenseBonus = (int)(Rate * FormBadge.GetDefense(ActiveMember.Character.Defense)) - ActiveMember.Character.Defense;
        }

        /// <summary>
        /// CBattleCharaInfo::Step for USER_CHARA_MONSTER: the badge's WHP drains each tick; once gone the form falls (IsRunDeadEvent).
        /// </summary>
        private void StepMonsterForm()
        {
            MonsterBadge FormBadge = Player.FormBadge;
            if (FormBadge == null)
            {
                return;
            }

            float Drain = MonsterFormDrain;
            if (Bag.HasBadge(PartyBag.BadgeSlowerDrain))
            {
                Drain = SlowerMonsterFormDrain;
            }

            FormBadge.HP = Math.Max(0f, FormBadge.HP - Drain);
            Player.IsFormSpent = FormBadge.HP <= 0f;
            RefreshFormParameters();
        }

        /// <summary>
        /// CBattleCharaInfo::Step for USER_CHARA_ROBO: the ridepod on the floor spends its energy, the faster the more of its core's capacity its
        /// parts take.
        /// </summary>
        private void StepRidepodDrain()
        {
            if (ActiveMember.Character.Number != ActionCharacter.CharacterRidepod || Player.HP <= 0)
            {
                return;
            }

            int Capacity = PartyGoods.GetCapacity();
            if (Capacity <= 0)
            {
                return;
            }

            SpentEnergy += RidepodDrain * DarkCloud2PartyGoods.GetUsedCapacity(ActiveMember) / Capacity;
            if (SpentEnergy >= 1f)
            {
                SpentEnergy -= 1f;
                --Player.HP;
            }
        }

        /// <summary>
        /// Event 1200: the floor pauses on the message of the fallen character (func_9474, its window waiting for a button).
        /// </summary>
        private void StartFallenEvent()
        {
            DeadTicks = 0;
            Player.RemoveThrowItem();
            FloorEventStep = FloorEventSteps.FallenNotice;
            FloorEventTicks = 0;
            Music.StartMenuMusic(FallenMusic);
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                Player.SetEventMotion(BreakdownMotion, ActionMotion.Hold | ActionMotion.Restart, StoryEventObject.OwnStep);
                CreateEventEffect(BreakdownEffect, -1, false);
            }

            CommandWindow.OpenNotice(EventMessages.GetText(FallenMessageBase + ActiveMember.Character.Number));
        }

        /// <summary>
        /// _DNG_PAUSE: only the ridepod breaking down and its smoke move behind the message.
        /// </summary>
        private void StepFallen()
        {
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                Player.StepMotion();
                Effects.Step();
            }
        }

        /// <summary>
        /// The floor's event while it runs: its windows take the pad, its waits count in ticks; the floor itself stands still.
        /// </summary>
        private void UpdateFloorEvent(GameTime gameTime)
        {
            switch (FloorEventStep)
            {
                case FloorEventSteps.FloorClearWait:
                case FloorEventSteps.FloorClearScene:
                    UpdateFloorClear(gameTime);
                    break;

                case FloorEventSteps.BookNotice:
                    UpdateBook();
                    break;

                case FloorEventSteps.FloorNotice:
                case FloorEventSteps.LeaveNotice:
                    UpdateFloorNotice(gameTime);
                    break;

                case FloorEventSteps.SphedaAsk:
                    UpdateSphedaAsk(gameTime);
                    break;

                case FloorEventSteps.Story:
                    UpdateStoryEvent(gameTime);
                    break;

                case FloorEventSteps.FishRace:
                    UpdateFishRace(gameTime);
                    break;

                case FloorEventSteps.TrainBattle:
                    UpdateTrainBattle(gameTime);
                    break;

                case FloorEventSteps.VillageEdit:
                    UpdateVillageEdit(gameTime);
                    break;

                case FloorEventSteps.VillageHouse:
                    UpdateHouseMenu(gameTime);
                    break;

                case FloorEventSteps.HouseDoor:
                    UpdateHouseDoor(gameTime);
                    break;

                case FloorEventSteps.TownBox:
                    UpdateTownBox(gameTime);
                    break;

                case FloorEventSteps.FallenNotice:
                    CommandWindow.Update(false, false, false, false, ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
                    if (!CommandWindow.IsOpen)
                    {
                        FloorEventStep = FloorEventSteps.FallenFade;
                        FloorEventTicks = 0;
                    }

                    TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
                    while (TickTimeLeft >= TickSeconds)
                    {
                        TickTimeLeft -= TickSeconds;
                        StepFallen();
                    }

                    break;

                case FloorEventSteps.FallenFade:
                    TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
                    while (TickTimeLeft >= TickSeconds && FloorEventStep == FloorEventSteps.FallenFade)
                    {
                        TickTimeLeft -= TickSeconds;
                        ++FloorEventTicks;
                        StepFallen();
                        FloorShade = Math.Min(1f, FloorEventTicks / (float)FallenFadeTicks);
                        if (FloorEventTicks >= FallenFadeTicks + FallenWaitTicks)
                        {
                            FloorEventStep = FloorEventSteps.None;
                            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster)
                            {
                                Music.EndMenuMusic();
                                StartFormDeathMenu();
                            }
                            else
                            {
                                LeaveDungeon();
                            }
                        }
                    }

                    break;

                default:
                    UpdateFloorEventMore(gameTime);
                    break;
            }

            PlaySoundRequests();
        }

        /// <summary>
        /// CheckEventFieldStart's monster talk (DNG_EVENT_MONSTER_TALK, d01_1.stb's program 1150): in the form, Confirm or the item button by a
        /// monster that can talk (CheckMonsterTolk) pauses the floor; they turn to each other, the monster talks (会話) and its line of the
        /// talk file shows until a button; then it stands again.
        /// </summary>
        private bool CheckMonsterTalk()
        {
            if (ActiveMember.Character.Number != ActionCharacter.CharacterMonster || (!IsConfirmLatched && !IsSquareLatched) || !Player.CanOpenMenu
                || Player.HP <= 0 || Player.IsFormSpent)
            {
                return false;
            }

            ActionMonster Talker = Monsters.GetTalkingMonster(Player.FormUserMonsterId);
            if (Talker != null && Talker.Definition.Number == SundropMonsterNumber && Dungeon.Number == GridDungeon.ButterflyWood
                && StoryEvents.GetFlag(SundropGivenFlag) == 0 && StoryEvents.HasProgram(MonsterTalkEvent))
            {
                StopForStoryEvent();
                StoryEvents.StartMonsterTalk(MonsterTalkEvent, Talker, Camera.Position, Camera.Target);
                return true;
            }

            string TalkText = string.Empty;
            if (Talker != null)
            {
                TalkText = MonsterTalkTexts.GetText(Talker.LocateParam);
            }

            if (TalkText == string.Empty)
            {
                return false;
            }

            ClearLatches();
            Player.RemoveThrowItem();
            Vector3 Gap = Talker.Position - Player.Position;
            Player.Facing = (float)Math.Atan2(Gap.X, Gap.Z);
            Talker.Facing = (float)Math.Atan2(-Gap.X, -Gap.Z);
            Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
            Talker.Motion.SetMotion(TalkMotion, ActionMotion.Restart);
            TalkingMonster = Talker;
            FloorEventStep = FloorEventSteps.MonsterTalk;
            CommandWindow.OpenNotice(TalkText);
            return true;
        }

        /// <summary>
        /// AutoSetTreasure's random circles: one more for each of three rolls of 100 past 75, 80 and 90, each at a flat place more than 320 from
        /// the way in and 40 from the other circles and the treasure boxes (CheckObjectPutArea; the stones come after), a hundred tries each.
        /// </summary>
        private void PlaceRandomCircles()
        {
            RandomCircles.Clear();
            int CircleNumber = 0;
            if (CircleRandom.Next(100) > 75)
            {
                ++CircleNumber;
            }

            if (CircleRandom.Next(100) > 80)
            {
                ++CircleNumber;
            }

            if (CircleRandom.Next(100) > 90)
            {
                ++CircleNumber;
            }

            for (int C = 0; C < CircleNumber; ++C)
            {
                for (int R = 0; R <= CirclePlaceRetries; ++R)
                {
                    Vector3 PlacePosition;
                    if (!Monsters.SearchFlatPosition(Floor, out PlacePosition))
                    {
                        break;
                    }

                    if (Vector3.Distance(Floor.StartPosition, PlacePosition) <= CircleStartDistance)
                    {
                        continue;
                    }

                    if (RandomCircles.CheckArea(PlacePosition, CirclePutDistance) && TreasureBoxes.CheckArea(PlacePosition, CirclePutDistance))
                    {
                        RandomCircles.SetCircle(PlacePosition);
                        break;
                    }
                }
            }
        }

        /// <summary>
        /// CheckEventFieldStart's random circle: the player able to run an event standing on a circle starts program 1120 (DNG_EVENT_RANDOM_CIRCLE)
        /// with the floor paused. The ridepod and the form are told to get off and moved 25 away from it; Max and Monica throw its coin.
        /// </summary>
        private bool CheckRandomCircle()
        {
            if (!Player.CanOpenMenu || Player.HP <= 0 || Player.IsFormSpent || RandomCircles.CheckEvent(Player.Position) == -1)
            {
                return false;
            }

            ClearLatches();
            Player.Velocity = Vector3.Zero;
            Player.RemoveThrowItem();
            RandomCircles.GetPosition(-1, out CirclePosition);
            int CharacterNumber = ActiveMember.Character.Number;
            if (CharacterNumber == ActionCharacter.CharacterRidepod || CharacterNumber == ActionCharacter.CharacterMonster)
            {
                FloorEventStep = FloorEventSteps.CircleRefused;
                int RefusalMessage = CircleRefusedMonsterMessage;
                if (CharacterNumber == ActionCharacter.CharacterRidepod)
                {
                    RefusalMessage = CircleRefusedRidepodMessage;
                }

                CommandWindow.OpenNotice(DungeonMessages.GetText(RefusalMessage));
                return true;
            }

            StartCoin();
            return true;
        }

        /// <summary>
        /// Program 1120 for Max and Monica: the camera looks at the circle from 80 (speed 8), the circle leaves the floor and its ring plays out
        /// its loop from the floor's frame then vanishes (消滅), the coin rises from under the circle while it grows in 40 frames, spinning 0.6 a
        /// frame from a random turn.
        /// </summary>
        private void StartCoin()
        {
            SavedCameraPosition = Camera.NextPosition;
            SavedCameraTarget = Camera.NextTarget;
            float RingFrame = RandomCircles.GetMotionFrame();
            RandomCircles.TurnOff(-1);
            if (EventRingMotion != null)
            {
                EventRingMotion.SetMotion(CircleRingLoopMotion, ActionMotion.Restart | ActionMotion.Hold);
                EventRingMotion.Frame = RingFrame;
            }

            CoinPosition = CirclePosition + new Vector3(0f, CoinStartDrop, 0f);
            CoinScale = 0f;
            CoinAngle = MathHelper.WrapAngle((float)(CircleRandom.NextDouble() * MathHelper.TwoPi) - MathHelper.Pi);
            CoinSpeed = CoinSpinSpeed;
            ListCoinTurn.Clear();
            ListCoinTurnFrames.Clear();
            CoinTurnFrame = 0;
            CoinFrame = 0;
            CoinWait = 0;
            IsCoinStopPressed = false;
            CoinMoveCount = 0;
            CoinEaseFrames = 0;
            SceneBrightness = 1f;
            CoinStep = CoinSteps.Spin;
            FloorEventStep = FloorEventSteps.CircleCoin;
        }

        /// <summary>
        /// The random circle's event: the ridepod's or the form's refusal waits for its window, then the coin runs one of the script's frames a tick.
        /// </summary>
        private void UpdateRandomCircleEvent(GameTime gameTime)
        {
            if (FloorEventStep == FloorEventSteps.CircleRefused)
            {
                CommandWindow.Update(false, false, false, false, ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
                if (!CommandWindow.IsOpen)
                {
                    Vector3 Away = Player.Position - CirclePosition;
                    float Angle = (float)Math.Atan2(Away.X, Away.Z);
                    Player.Position = new Vector3(CirclePosition.X + (float)Math.Sin(Angle) * CircleRefusedPush, CirclePosition.Y,
                        CirclePosition.Z + (float)Math.Cos(Angle) * CircleRefusedPush);
                    FloorEventStep = FloorEventSteps.None;
                }

                TickTimeLeft = 0;
                return;
            }

            bool IsConfirmPressed = ActivePad.InputConfirmPressed();
            if (CoinStep == CoinSteps.FaceMessage || CoinStep == CoinSteps.TrapMessage)
            {
                CommandWindow.Update(false, false, false, false, IsConfirmPressed, ActivePad.InputCancelPressed());
                if (!CommandWindow.IsOpen)
                {
                    ShowCoinTrap();
                }
            }
            else if (IsConfirmPressed)
            {
                IsCoinStopPressed = true;
            }

            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            while (TickTimeLeft >= TickSeconds && FloorEventStep == FloorEventSteps.CircleCoin)
            {
                TickTimeLeft -= TickSeconds;
                if (EventRingMotion != null)
                {
                    EventRingMotion.NormalDrive();
                    if (EventRingMotion.NowMotionName == CircleRingLoopMotion && EventRingMotion.CheckMotionEnd())
                    {
                        EventRingMotion.SetMotion(CircleRingVanishMotion, ActionMotion.Restart | ActionMotion.Hold);
                    }
                }

                StepCoinFrame();
                Sounds.Step();
            }
        }

        /// <summary>
        /// _OBJS_MOVE2(coin, circle + 40, 30, SCENE_SEQ_EASE_OUT, 0.5) as scsMove2 runs it: the first frame takes the speed (the way over 30) and
        /// the easing (15 frames); the coin then moves at that speed until 7 frames before the 30th, then slows by a fifteenth of it a frame, and
        /// stops after 37 frames, 29 thirtieths of the way up.
        /// </summary>
        private void StepCoinRise()
        {
            if (CoinMoveCount > 0 && CoinMoveCount >= CoinRiseFrames + CoinEaseFrames / 2)
            {
                return;
            }

            if (CoinMoveCount <= 0)
            {
                Vector3 CoinTop = CirclePosition + new Vector3(0f, CoinRiseHeight, 0f);
                CoinMoveSpeed = (CoinTop - CoinPosition) / CoinRiseFrames;
                CoinEaseFrames = (int)(CoinRiseFrames * CoinRiseEase);
                CoinEaseAcceleration = CoinMoveSpeed / CoinEaseFrames;
                CoinEaseSpeed = CoinMoveSpeed;
            }
            else if (CoinMoveCount >= CoinRiseFrames - CoinEaseFrames / 2)
            {
                CoinEaseSpeed -= CoinEaseAcceleration;
                CoinPosition += CoinEaseSpeed;
            }
            else
            {
                CoinPosition += CoinMoveSpeed;
            }

            ++CoinMoveCount;
        }

        /// <summary>
        /// One frame of the coin's objects (its growth, its rise, the turns asked by _OBJS_ROTATION in their order) and of the camera.
        /// </summary>
        private void StepCoinObjects()
        {
            CoinScale = Math.Min(1f, CoinScale + 1f / CoinGrowFrames);
            StepCoinRise();
            if (ListCoinTurn.Count > 0)
            {
                if (CoinTurnFrame == 0)
                {
                    CoinTurnFrom = CoinAngle;
                    CoinTurnTo = ListCoinTurn[0];
                }

                ++CoinTurnFrame;
                float Turn = MathHelper.WrapAngle(CoinTurnTo - CoinTurnFrom);
                if (Turn < 0f)
                {
                    Turn += MathHelper.TwoPi;
                }

                CoinAngle = MathHelper.WrapAngle(CoinTurnFrom + Turn * CoinTurnFrame / ListCoinTurnFrames[0]);
                if (CoinTurnFrame >= ListCoinTurnFrames[0])
                {
                    CoinAngle = CoinTurnTo;
                    ListCoinTurn.RemoveAt(0);
                    ListCoinTurnFrames.RemoveAt(0);
                    CoinTurnFrame = 0;
                }
            }

            Camera.FollowEvent(CirclePosition + new Vector3(0f, CoinCameraLift, 0f), CoinCameraDistance, 0f, CoinCameraSpeed);
        }

        /// <summary>
        /// One of the script's frames (WAIT) of program 1120's coin.
        /// </summary>
        private void StepCoinFrame()
        {
            StepCoinObjects();
            switch (CoinStep)
            {
                case CoinSteps.Spin:
                    CoinAngle = MathHelper.WrapAngle(CoinAngle + CoinSpeed);
                    if (CoinFrame == CoinSoundFrame)
                    {
                        Sounds.Play(BrightSky2Content.RandomCircleSoundBank, CoinSpinSound);
                    }

                    if (CoinFrame == CoinHintFrame)
                    {
                        CommandWindow.OpenNotice(CoinHintText);
                    }

                    if ((CoinFrame >= CoinHintFrame && IsCoinStopPressed) || CoinFrame > CoinSpinFrames)
                    {
                        Sounds.Stop(BrightSky2Content.RandomCircleSoundBank, CoinSpinSound);
                        Sounds.Play(BrightSky2Content.RandomCircleSoundBank, CoinStopSound);
                        CommandWindow.Close();
                        CoinFrontAngle = Camera.GetAngle();
                        CoinStopFrame = CircleRandom.Next(10) + CoinStopFramesMinimum;
                        CoinFrame = 0;
                        CoinStep = CoinSteps.Slow;
                        break;
                    }

                    IsCoinStopPressed = false;
                    ++CoinFrame;
                    break;

                case CoinSteps.Slow:
                    CoinAngle = MathHelper.WrapAngle(CoinAngle + CoinSpeed);
                    if (CoinFrame >= CoinStopFrame)
                    {
                        if (CoinSpeed > CoinSnapRange)
                        {
                            CoinSpeed *= CoinSlowRate;
                        }

                        float Back = MathHelper.WrapAngle(CoinFrontAngle - MathHelper.Pi);
                        if (Math.Abs(MathHelper.WrapAngle(CoinAngle - CoinFrontAngle)) < CoinSnapRange)
                        {
                            CoinAngle = CoinFrontAngle;
                            StartCoinSettle();
                            break;
                        }

                        if (Math.Abs(MathHelper.WrapAngle(CoinAngle - Back)) < CoinSnapRange)
                        {
                            CoinAngle = Back;
                            StartCoinSettle();
                            break;
                        }
                    }

                    ++CoinFrame;
                    break;

                case CoinSteps.Settle:
                    if (--CoinWait < 0)
                    {
                        TeaseCoin();
                    }

                    break;

                case CoinSteps.Tease:
                    if (--CoinWait < 0 && ListCoinTurn.Count == 0)
                    {
                        CoinSide = GetCoinSide();
                        CoinTrap = GetRandomCircleTrap(CoinSide);
                        Sounds.Play(BrightSky2Content.RandomCircleSoundBank, CoinAngelSound + CoinSide);
                        SceneBrightness = 1f;
                        CoinFrame = 0;
                        CoinStep = CoinSteps.Brighten;
                    }

                    break;

                case CoinSteps.Brighten:
                    if (CoinFrame < CoinBrightFrames)
                    {
                        if (CoinSide == 0)
                        {
                            SceneBrightness += CoinBrightStep;
                        }
                        else
                        {
                            SceneBrightness -= CoinBrightStep;
                        }

                        ++CoinFrame;
                        break;
                    }

                    CoinStep = CoinSteps.FaceMessage;
                    CommandWindow.OpenNotice(DungeonMessages.GetText(CoinAngelMessage + CoinSide * CoinDevilMessageOffset));
                    break;
            }
        }

        /// <summary>
        /// The coin stopped on a face: its side is the one nearest the camera (within 1 of the eye's angle, the Angel), then 20 frames pass.
        /// </summary>
        private void StartCoinSettle()
        {
            CoinSide = GetCoinSide();
            CoinWait = CoinSettleWait;
            CoinStep = CoinSteps.Settle;
        }

        private int GetCoinSide()
        {
            if (Math.Abs(MathHelper.WrapAngle(CoinAngle - Camera.GetAngle())) <= CoinSideRange)
            {
                return 0;
            }

            return 1;
        }

        /// <summary>
        /// The tease of program 1120: six times in ten the coin may turn over (the Angel two in ten, the Devil four in ten) in 8 frames, or else
        /// once in ten spin round in 12 frames and stay.
        /// </summary>
        private void TeaseCoin()
        {
            CoinStep = CoinSteps.Tease;
            CoinWait = 0;
            float Turn = CoinAngle;
            if (CircleRandom.Next(10) >= CoinTeaseChance)
            {
                return;
            }

            int TurnChance = CoinAngelTurnChance;
            if (CoinSide == 1)
            {
                TurnChance = CoinDevilTurnChance;
            }

            if (CircleRandom.Next(10) < TurnChance)
            {
                Turn = MathHelper.WrapAngle(Turn + CoinHalfTurn);
                ListCoinTurn.Add(Turn);
                ListCoinTurnFrames.Add(CoinTurnOverFrames);
                CoinSide = 1 - CoinSide;
                CoinWait = CoinTurnOverWait;
                return;
            }

            if (CircleRandom.Next(10) < 1)
            {
                Turn = MathHelper.WrapAngle(Turn + CoinHalfTurn);
                ListCoinTurn.Add(Turn);
                ListCoinTurnFrames.Add(CoinSpinHalfFrames);
                Turn = MathHelper.WrapAngle(Turn + CoinQuarterTurn);
                ListCoinTurn.Add(Turn);
                ListCoinTurnFrames.Add(CoinSpinQuarterFrames);
                Turn = MathHelper.WrapAngle(Turn + CoinQuarterTurn);
                ListCoinTurn.Add(Turn);
                ListCoinTurnFrames.Add(CoinSpinQuarterFrames);
                CoinWait = CoinSettleWait;
            }
        }

        /// <summary>
        /// GetRandomCircleTrapID: the Angel gives the ABS bonus, the cure or the repair (roll % 3 of its four); the Devil halves the life or one
        /// weapon's WHP (Max's gun or wrench, Monica's armband or sword).
        /// </summary>
        private int GetRandomCircleTrap(int Side)
        {
            int Roll = CircleRandom.Next(int.MaxValue);
            int Trap = CircleTrapNone;
            if (Side == 0)
            {
                Trap = ArrayAngelTrap[Roll % 3];
            }
            else
            {
                Trap = ArrayDevilTrap[Roll % 2];
                if (Trap == CircleTrapWeaponDamage)
                {
                    Trap = (CircleRandom.Next(11) + CircleRandom.Next(21)) % 2 + CircleTrapMaxSubWHP;
                    if (ActiveMember.Character.Number == ActionCharacter.CharacterMonica)
                    {
                        Trap += 2;
                    }
                }
            }

            return Trap;
        }

        /// <summary>
        /// After the face's message: SetRandamCircleStatus and the message of what it did; after that one, the end of the event.
        /// </summary>
        private void ShowCoinTrap()
        {
            if (CoinStep == CoinSteps.TrapMessage)
            {
                EndCoin();
                return;
            }

            ApplyCoinTrap();
            int TrapMessage = GetCoinTrapMessage();
            if (TrapMessage < 0)
            {
                EndCoin();
                return;
            }

            CoinStep = CoinSteps.TrapMessage;
            CommandWindow.OpenNotice(DungeonMessages.GetText(TrapMessage));
        }

        /// <summary>
        /// SetRandamCircleStatus: the ABS bonus (a tenth of both weapons' ABS gauges), the cure (full life, every condition but the power), the
        /// repair of Max's and Monica's weapons, the poison, the life halved (keeping one) or a weapon's WHP halved.
        /// </summary>
        private void ApplyCoinTrap()
        {
            CoinAbsBonus = 0f;
            switch (CoinTrap)
            {
                case CircleTrapAbsBonus:
                    if (Player.WornWeapon != null)
                    {
                        CoinAbsBonus += CircleAbsBonusRate * Player.WornWeapon.AbsForNextLevel;
                    }

                    if (Player.WornSubWeapon != null)
                    {
                        CoinAbsBonus += CircleAbsBonusRate * Player.WornSubWeapon.AbsForNextLevel;
                    }

                    break;

                case CircleTrapHeal:
                    Player.HP = Player.MaximumHP;
                    ActiveMember.Status.Clear(ActionCharacterStatus.Bad);
                    StoreActiveLife();
                    break;

                case CircleTrapRepair:
                    RepairHeldWeapons(GetPartyMember(ActionCharacter.CharacterMax), DarkCloud2ItemUse.RepairPoints);
                    RepairHeldWeapons(GetPartyMember(ActionCharacter.CharacterMonica), DarkCloud2ItemUse.RepairPoints);
                    break;

                case CircleTrapPoison:
                    ActiveMember.Status.Add(ActionCharacterStatus.Poison);
                    break;

                case CircleTrapHalveHP:
                    Player.HP = Math.Max(1, (int)(Player.HP - Player.HP * CircleHalveRate));
                    StoreActiveLife();
                    break;

                case CircleTrapMaxSubWHP:
                case CircleTrapMonicaSubWHP:
                    if (Player.WornSubWeapon != null)
                    {
                        Player.WornSubWeapon.WHP *= CircleHalveRate;
                    }

                    break;

                case CircleTrapMaxMainWHP:
                case CircleTrapMonicaMainWHP:
                    if (Player.WornWeapon != null)
                    {
                        Player.WornWeapon.WHP *= CircleHalveRate;
                    }

                    break;
            }
        }

        private static void RepairHeldWeapons(ActionPartyMember Member, int Points)
        {
            if (Member == null)
            {
                return;
            }

            if (Member.HeldMainWeapon != null)
            {
                Member.HeldMainWeapon.WHP = Math.Min(Member.HeldMainWeapon.WHP + Points, Member.HeldMainWeapon.MaximumWHP);
            }

            if (Member.HeldSubWeapon != null)
            {
                Member.HeldSubWeapon.WHP = Math.Min(Member.HeldSubWeapon.WHP + Points, Member.HeldSubWeapon.MaximumWHP);
            }
        }

        /// <summary>
        /// Program 1120's message of what the face did: 2311 to 2313 for the Angel, 2321 to 2329 for the Devil (whose life or whose weapon).
        /// </summary>
        private int GetCoinTrapMessage()
        {
            int CharacterNumber = ActiveMember.Character.Number;
            bool IsMonica = CharacterNumber == ActionCharacter.CharacterMonica || CharacterNumber == ActionCharacter.CharacterMonster;
            switch (CoinTrap)
            {
                case CircleTrapAbsBonus:
                case CircleTrapHeal:
                case CircleTrapRepair:
                    return CoinAngelMessage + CoinTrap;

                case CircleTrapPoison:
                    if (IsMonica)
                    {
                        return CoinPoisonMonicaMessage;
                    }

                    return CoinPoisonMaxMessage;

                case CircleTrapHalveHP:
                    if (IsMonica)
                    {
                        return CoinHalveMonicaMessage;
                    }

                    if (CharacterNumber == ActionCharacter.CharacterRidepod)
                    {
                        return CoinHalveRidepodMessage;
                    }

                    return CoinHalveMaxMessage;

                case CircleTrapMaxSubWHP:
                    return CoinGunMessage;

                case CircleTrapMaxMainWHP:
                    return CoinWrenchMessage;

                case CircleTrapMonicaSubWHP:
                    return CoinArmbandMessage;

                case CircleTrapMonicaMainWHP:
                    return CoinSwordMessage;
            }

            return -1;
        }

        /// <summary>
        /// The end of program 1120: the scene's brightness back, the ABS bonus dropped as ten orbs at the circle (_SET_PULL_ITEM), the camera
        /// back where it was heading, the ring and the coin gone, and the last picture of the event dissolving over 15 frames (_SET_CROSSFADE).
        /// </summary>
        private void EndCoin()
        {
            SceneBrightness = 1f;
            if (CoinTrap == CircleTrapAbsBonus)
            {
                for (int O = 0; O < CircleAbsOrbCount; ++O)
                {
                    ActionPullItem Orb = Monsters.PullItems.SetItem(CircleOrbStart, CirclePosition, Monsters.PullItems.GetScatterVelocity(),
                        ActionPullItem.Kinds.WeaponExp);
                    if (Orb != null)
                    {
                        Orb.Exp = CoinAbsBonus / CircleAbsOrbCount;
                        Orb.ExpOwner = ActiveMember.Character.Number;
                        Orb.ItemNumber = ActionHit.SourceItem;
                    }
                }
            }

            Camera.Restore(SavedCameraPosition, SavedCameraTarget);
            StartCrossfade(CrossfadeFrames);
            FloorEventStep = FloorEventSteps.None;
            TickTimeLeft = 0;
        }

        /// <summary>
        /// _SET_CROSSFADE: the event's last picture dissolves over Frames.
        /// </summary>
        private void StartCrossfade(int Frames)
        {
            if (CrossfadeTarget != null)
            {
                CrossfadeTime = Frames * ScriptFrameSeconds;
                CrossfadeTimeLeft = CrossfadeTime;
            }
        }

        /// <summary>
        /// Event 1120's ring and coin while it runs: the ring unlit on the circle, the coin lit at its height, turn and growth.
        /// </summary>
        private void DrawCoinEvent()
        {
            if (FloorEventStep != FloorEventSteps.CircleCoin)
            {
                return;
            }

            if (EventRingModel != null && EventRingMotion != null)
            {
                EventRingMotion.Pose(EventRingModel);
                EventRingModel.SetUnlit();
                EventRingModel.SetColor(new Vector3(CharacterModel.FullIntensity));
                EventRingModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Matrix.CreateTranslation(CirclePosition), 1f);
            }

            if (CoinModel != null && CoinScale > 0f)
            {
                Matrix CoinWorld = Matrix.CreateScale(CoinScale) * Matrix.CreateRotationY(CoinAngle) * Matrix.CreateTranslation(CoinPosition);
                CoinModel.SetLighting(Lighting, Lighting.Ambient, CoinWorld);
                CoinModel.SetColor(new Vector3(CharacterModel.FullIntensity));
                CoinModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, CoinWorld, 1f);
            }
        }

        /// <summary>
        /// The floor's events past the form's fall: a monster's talk and the random circles.
        /// </summary>
        private void UpdateFloorEventMore(GameTime gameTime)
        {
            switch (FloorEventStep)
            {
                case FloorEventSteps.MonsterTalk:
                    CommandWindow.Update(false, false, false, false, ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
                    TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
                    while (TickTimeLeft >= TickSeconds)
                    {
                        TickTimeLeft -= TickSeconds;
                        TalkingMonster.Motion.NormalDrive();
                    }

                    if (!CommandWindow.IsOpen)
                    {
                        TalkingMonster.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
                        TalkingMonster = null;
                        FloorEventStep = FloorEventSteps.None;
                        TickTimeLeft = 0;
                    }

                    break;

                case FloorEventSteps.Treasure:
                    UpdateTreasureEvent(gameTime);
                    break;

                default:
                    UpdateRandomCircleEvent(gameTime);
                    break;
            }
        }

        /// <summary>
        /// CheckEventFieldStart's treasure box: standing by an unopened one shows the red mark, and Confirm starts event 1100 on it.
        /// </summary>
        private bool CheckTreasureBox()
        {
            float Distance = TreasureDistance;
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                Distance = RidepodTreasureDistance;
            }

            ActionTreasureBox NearBox = TreasureBoxes.GetNearBox(Player.Position, Distance);
            if (NearBox == null || !Player.CanOpenMenu || Player.HP <= 0 || Player.IsFormSpent)
            {
                return false;
            }

            ActionMonster NearMonster = Monsters.GetMonster(Monsters.GetPriorityLevelIndex(0));
            if (NearMonster != null && Vector3.Distance(NearMonster.Position, Player.Position) < TreasureMonsterDistance)
            {
                return false;
            }

            if (!IsConfirmLatched)
            {
                IsRedMarkShown = true;
                return false;
            }

            StartTreasure(NearBox);
            return true;
        }

        /// <summary>
        /// The character stands (func_1144c), the box's models are loaded and the event starts.
        /// </summary>
        private void StartTreasure(ActionTreasureBox Box)
        {
            ClearLatches();
            RidepodVoice.Stop(Sounds, RidepodVoicePause);
            Player.Velocity = Vector3.Zero;
            Player.RemoveThrowItem();
            Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
            SavedCameraPosition = Camera.NextPosition;
            SavedCameraTarget = Camera.NextTarget;

            MimicDefinition = null;
            TreasureEvent.MimicModel = null;
            TreasureEvent.MimicMotion = null;
            TreasureEvent.FirstItemModel = null;
            TreasureEvent.SecondItemModel = null;
            if ((Box.Flags & ActionTreasureBox.FlagMimic) != 0)
            {
                MimicDefinition = GetMonsterDefinition(Box.FirstItem);
                if (MimicDefinition != null)
                {
                    TreasureEvent.MimicModel = GetMonsterModel(MimicDefinition.ModelPath);
                    TreasureEvent.MimicMotion = new ActionMotion(MimicDefinition.ListMotion, MimicDefinition.ListMotionName);
                }
            }
            else
            {
                TreasureEvent.FirstItemModel = GetItemModel(Box.FirstItem);
                TreasureEvent.SecondItemModel = GetItemModel(Box.SecondItem);
            }

            IsTreasureCameraMoved = false;
            TreasureEvent.SetSeat(CommandWindow, StatusBoard);
            FloorEventStep = FloorEventSteps.Treasure;
            TickTimeLeft = 0;
            int CharacterNumber = ActiveMember.Character.Number;
            TreasureEvent.Start(Box, Bag.AllyNumber, CharacterNumber == ActionCharacter.CharacterMax || CharacterNumber == ActionCharacter.CharacterRidepod);
        }

        private CharacterModel GetItemModel(int ItemNumber)
        {
            DarkCloud2ItemInfo Info = ItemTable.GetInfo(ItemNumber);
            if (Info == null)
            {
                return null;
            }

            string ModelPath = BrightSky2Content.GetItemModelPath(Info);
            if (ModelPath == string.Empty)
            {
                return null;
            }

            return GetMonsterModel(ModelPath);
        }

        /// <summary>
        /// Event 1100 while it runs: its window takes the pad, then one of the script's frames a tick.
        /// </summary>
        private void UpdateTreasureEvent(GameTime gameTime)
        {
            if (CommandWindow.IsOpen)
            {
                TreasureEvent.UseWindow(CommandWindow.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(), false, false,
                    ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed()));
                RunTreasureRequest();
            }

            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            while (TickTimeLeft >= TickSeconds && FloorEventStep == FloorEventSteps.Treasure && !ItemMenu.IsOpen)
            {
                TickTimeLeft -= TickSeconds;
                TreasureEvent.StepFrame();
                if (TreasureEvent.CrossfadeFrames > 0)
                {
                    StartCrossfade(TreasureEvent.CrossfadeFrames);
                    TreasureEvent.CrossfadeFrames = 0;
                }

                RunTreasureRequest();
                TreasureEvent.StepMotions();
                if (TreasureEvent.IsScene)
                {
                    Vector3 EventPosition;
                    Vector3 EventTarget;
                    TreasureEvent.GetCamera(out EventPosition, out EventTarget);
                    Camera.Restore(EventPosition, EventTarget);
                    IsTreasureCameraMoved = true;
                }
                else
                {
                    Player.Motion.NormalDrive();
                }

                StatusBoard.Step(false);
                Sounds.Step();
            }
        }

        /// <summary>
        /// What the event asks of the floor, the bag and the character; the event over, the camera goes back where it was heading, and a bag too
        /// full opens the item menu (_GOTO_MENU(17)).
        /// </summary>
        private void RunTreasureRequest()
        {
            ActionTreasureEvent.Requests Request = TreasureEvent.Request;
            TreasureEvent.Request = ActionTreasureEvent.Requests.None;
            switch (Request)
            {
                case ActionTreasureEvent.Requests.ChooseKey:
                    OpenItemChoice();
                    return;

                case ActionTreasureEvent.Requests.Poison:
                    ActiveMember.Status.Add(ActionCharacterStatus.Poison);
                    Player.HP = Math.Max(1, (int)(Player.HP - TreasurePoisonRate * Player.MaximumHP));
                    StoreActiveLife();
                    break;

                case ActionTreasureEvent.Requests.BreakWeapons:
                    DamageTreasureWeapon(Player.WornWeapon, false);
                    DamageTreasureWeapon(Player.WornSubWeapon, false);
                    break;

                case ActionTreasureEvent.Requests.WearWeapons:
                    DamageTreasureWeapon(Player.WornWeapon, true);
                    DamageTreasureWeapon(Player.WornSubWeapon, true);
                    break;

                case ActionTreasureEvent.Requests.Explosion:
                    ExplodeTreasure();
                    break;

                case ActionTreasureEvent.Requests.SpawnMimic:
                    SpawnMimic();
                    break;

                case ActionTreasureEvent.Requests.GiveItem:
                    if (ActiveBossRoom != null)
                    {
                        MineTreasure.SetTaken(StoryEvents, TreasureEvent.GivenItem);
                    }

                    TreasureEvent.GivenCount = GiveTreasureItem(TreasureEvent.GivenItem, TreasureEvent.GivenCount);
                    TreasureEvent.ShowItemText();
                    break;
            }

            if (TreasureEvent.Step != ActionTreasureEvent.Steps.None)
            {
                return;
            }

            if (IsTreasureCameraMoved)
            {
                Camera.Restore(SavedCameraPosition, SavedCameraTarget);
            }

            FloorEventStep = FloorEventSteps.None;
            TickTimeLeft = 0;
            if (Bag.GetOverflowCount() > 0)
            {
                OpenItemPage();
                StatusBoard.HideForMenu();
            }
        }

        /// <summary>
        /// _ADD_WHP(-999), with _UDATA_ADD_ABS's loss of a tenth of the ABS its next level asks.
        /// </summary>
        private static void DamageTreasureWeapon(OwnedWeapon DamagedWeapon, bool IsAbsLost)
        {
            if (DamagedWeapon == null)
            {
                return;
            }

            DamagedWeapon.WHP = Math.Max(0f, DamagedWeapon.WHP - TreasureWeaponDamage);
            if (IsAbsLost)
            {
                DamagedWeapon.Abs = Math.Max(0f, DamagedWeapon.Abs - TreasureAbsRate * WeaponGrowth.GetAbsMaximum(DamagedWeapon));
            }
        }

        /// <summary>
        /// The box gone in an explosion that hurts whoever stands by once the floor moves again.
        /// </summary>
        private void ExplodeTreasure()
        {
            Vector3 ExplosionPosition = TreasureEvent.Box.Position + new Vector3(0f, ExplosionHeight, 0f);
            TreasureBoxes.Remove(TreasureEvent.Box);
            Sounds.Play(BattleSoundBank, ExplosionSound);
            ActionEffect Explosion = Effects.Create(ExplosionEffect, ActiveMember.Character, ExplosionOwner, false);
            if (Explosion != null)
            {
                Explosion.WorkVector1 = ExplosionPosition;
                Explosion.SetValue(0, ExplosionValue);
            }
        }

        /// <summary>
        /// _AUTO_SET_MONSTER: the mimic takes its box's place on the floor.
        /// </summary>
        private void SpawnMimic()
        {
            if (MimicDefinition == null)
            {
                return;
            }

            MonsterScript Script = GetMonsterScript(MimicDefinition.ScriptPath);
            CharacterModel Model = GetMonsterModel(MimicDefinition.ModelPath);
            if (Script == null || Model == null)
            {
                return;
            }

            LoadEffects(MimicDefinition.ListEffect);
            ActionMonster Mimic = Monsters.Place(MimicDefinition, Script, Model, TreasureEvent.Box.Position, TreasureEvent.Box.Facing);
            if (Mimic != null)
            {
                Mimic.LocateParam = TreasureEvent.Box.FirstCount;
            }
        }

        /// <summary>
        /// _CHECK_GET_ITEM_LIMIT and _ADD_ITEM: as many of the item as the bag has room for; a weapon goes to the bag of the character who holds
        /// its kind. Returns how many were taken.
        /// </summary>
        private int GiveTreasureItem(int ItemNumber, int Count)
        {
            int Room = Bag.GetRoom(ItemNumber, Count, ItemTable);
            if (Room <= 0 || !PartyGoods.GiveItem(ItemNumber, Room))
            {
                return 0;
            }

            return Room;
        }

        /// <summary>
        /// _MENU_CHARA_CHENGE(-1) of event 1200: the partner menu opens for another character to take the floor.
        /// </summary>
        private void StartFormDeathMenu()
        {
            DeadTicks = 0;
            IsFormDeathMenu = true;
            OpenPartnerMenu();
        }

        /// <summary>
        /// The partner menu closed with the fallen form still on the floor: Monica when she has life, else Max, else the party leaves as a
        /// fallen character does.
        /// </summary>
        private void LeaveFallenForm()
        {
            IsFormDeathMenu = false;
            if (ActiveMember.Character.Number != ActionCharacter.CharacterMonster || (Player.HP > 0 && !Player.IsFormSpent))
            {
                return;
            }

            StoreActiveLife();
            ActionPartyMember MonicaMember = GetPartyMember(ActionCharacter.CharacterMonica);
            ActionPartyMember MaxMember = GetPartyMember(ActionCharacter.CharacterMax);
            if (MonicaMember != null && MonicaMember.HP > 0)
            {
                ChangePartner(ActionCharacter.CharacterMonica);
            }
            else if (MaxMember != null && MaxMember.HP > 0)
            {
                ChangePartner(ActionCharacter.CharacterMax);
            }
            else
            {
                LeaveDungeon();
            }
        }

        /// <summary>
        /// A new floor from Seed, with the first character of the party standing in its way in.
        /// </summary>
        private void BuildFloor(int Seed)
        {
            ActiveTownRoom = null;
            EntryProgram = FloorStartProgram;
            BuildPlace(Seed);
        }

        /// <summary>
        /// The floor of FloorNumber, or the map of the town the party goes to from there.
        /// </summary>
        private void BuildPlace(int Seed)
        {
            GatherPlaces();
            LeadWithSeat(FirstSeat);
            EndFishing();
            CheckLateClothes();
            FloorSeed = Seed;
            ReadFloorMonsters();
            ActiveBossRoom = null;
            BossRoom FloorRoom = null;
            if (Tour == null)
            {
                FloorRoom = BossRoom.GetRoom(Dungeon.Number, FloorNumber);
            }

            if (ActiveTownRoom == null && PendingBossRoom == null && FloorRoom != null && FloorRoom.IsWalkedRoom(StoryEvents))
            {
                VisitFloor(FloorNumber);
                LeftMapNumber = TownRoom.GetFloorMapNumber(Dungeon.Number);
                ActiveTownRoom = TownRoom.GetRoom(FloorRoom.GetMapNumber());
                EntryProgram = TownRoom.WalkInEvent;
            }

            SetFloorGroup(Dungeon.GetFloorGroup(FloorNumber));
            SetAmbience(FloorGroup.AmbienceBank);
            EventHour = GetPlaceHour(GridFloor.DefaultHour);
            if (ActiveTownRoom != null)
            {
                PrepareFinishedRoom(ActiveTownRoom);
                if (TownRoom.GetRoom(LeftMapNumber) == null)
                {
                    SetMaxAlone();
                }
            }
            else if (PendingBossRoom != null)
            {
                ActiveBossRoom = PendingBossRoom;
            }
            else
            {
                ActiveBossRoom = FloorRoom;
                if (ActiveBossRoom != null)
                {
                    ActiveBossRoom = ActiveBossRoom.GetStartRoom(StoryEvents);
                    EntryProgram = ActiveBossRoom.StartProgram;
                }
            }

            if (ActiveBossRoom != null)
            {
                PrepareBossRoom();
            }

            DressMonica();
            GateStep = GateSteps.None;
            GateTicks = -1;
            IsGateOpen = false;
            IsGateTouched = false;
            GateEvent = null;
            DoorEvent = null;
            DoorTicks = -1;
            IsRedMarkShown = false;
            CommandWindow.Close();
            FinishedRoom ActiveRoom = GetActiveRoom();
            if (RoomWater != null)
            {
                RoomWater.Dispose();
                RoomWater = null;
            }

            if (ActiveRoom != null)
            {
                Floor = new GridFloor(GraphicsDevice, Content, ActiveRoom, StoryEvents.GetChapter(), FloorNumber, EventHour, RoomScript, DicFloorModelByPath,
                    DicMeshByPath, DicMapTexturesByPath);
                Floor.StartPosition = Floor.Map.StartPosition;
                if (IsPlaceKept && Floor.StartPosition == Vector3.Zero)
                {
                    Floor.StartPosition = Player.Position;
                    Floor.StartFacing = Player.Facing;
                }

                if (ActiveTownRoom != null && ActiveTownRoom.HasPool())
                {
                    RoomWater = new RoomWaterView(GraphicsDevice,
                        GridMapStatement.Split(GridFloor.ReadText(BrightSky2Content.GetRoomEventPath(ActiveRoom.Folder, ActiveRoom.Name))));
                }

                if (IsInVillage())
                {
                    BuildVillage();
                }
                else if (ActiveTownRoom != null && TownRoom.GetOuterMap(ActiveTownRoom.MapNumber, ActiveVillage.Number, StoryEvents) != TownRoom.NoMap)
                {
                    SetHouseStart();
                }
                else if (ActiveTownRoom != null)
                {
                    SetFutureParts();
                }

                TownBoxes.SetFloor(Floor);
                MapSavePoint.SetMap(NoFloor);
                if (ActiveTownRoom != null)
                {
                    MapSavePoint.SetMap(ActiveTownRoom.MapNumber);
                }
            }
            else
            {
                int GenerationFlags = FloorGroup.GenerationFlags;
                if (Tour != null)
                {
                    FloorName = Tour.FloorHole.MapName;
                    SetLayout(Tour.FloorHole.LayoutName);
                    GenerationFlags = GridFloorGenerator.FlagFixedFloor;
                }
                else
                {
                    FloorName = FloorGroup.ChooseMapName(Dungeon.RainPeriod, GameRandom);
                }

                Floor = new GridFloor(GraphicsDevice, Content, Dungeon, FloorName, RoomScript, FloorNumber, GenerationFlags, Seed, DicFloorModelByPath, DicMeshByPath,
                    DicMapTexturesByPath);
            }

            foreach (string MissingPath in Floor.ListMissingPath)
            {
                string MissingError = "Missing " + MissingPath;
                if (!ListLoadError.Contains(MissingError))
                {
                    ListLoadError.Add(MissingError);
                }
            }

            Effects.Clear();
            Monsters.Clear();
            Monsters.ListBase.Clear();
            BattleEffects.Clear();
            Monsters.Quake.Clear();
            Monsters.GunShots.Clear();
            Sounds.Clear();
            Sounds.ClearRequests();
            if (SoundPlayer != null)
            {
                SoundPlayer.StopAll();
            }

            LowLifeTicks = 0;
            int PlaceMusic = Dungeon.GetFloorMusic(FloorNumber);
            if (ActiveRoom != null)
            {
                PlaceMusic = ActiveRoom.Music;
            }

            if (ActiveTownRoom != null && ActiveTownRoom.IsQuiet(EntryProgram))
            {
                PlaceMusic = ActionMusic.NoMusic;
            }

            Music.StartFloor(PlaceMusic);
            StoryEvents.SetMap(PlaceMusic, AreEventCharactersKept());
            SetMapScenery();
            Floor.Map.Light.SetCharacterLighting(Lighting);
            HealingSpring = null;
            if (Floor.ListHealingPoint.Count > 0)
            {
                HealingSpring = new ActionHealingSpring(Floor.ListHealingPoint[0], GameRandom);
            }

            FloorTask.Start(FloorNumber, ListFloorMonster.Count > 0, StoryEvents.HasPartyMember(ActionCharacter.CharacterMonica));
            LeadWithAllowedMember();
            if (ActiveRoom != null || Tour != null)
            {
                FloorTitle.Stop();
                FloorTask.IsBattleClear = true;
            }
            else
            {
                FloorTitle.Start(FloorTask.Record.Title);
            }

            if (ActiveTownRoom == null && Tour == null && (ActiveBossRoom != null || Dungeon.EntryProgram == NoProgram)
                && (ActiveBossRoom == null || !ActiveBossRoom.IsBeforeStory()))
            {
                VisitFloor(FloorNumber);
            }

            FloorEventStep = FloorEventSteps.None;
            Monsters.Collision = Floor.Collision;
            Monsters.Floor = Floor;
            Effects.Collision = Floor.Collision;
            LensEffects.Collision = Floor.Collision;
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                // PlayerPartyCure leaves the ridepod its energy: only fuel, Cedric or the story fill it.
                if (Member.Character.Number != ActionCharacter.CharacterRidepod)
                {
                    Member.HP = Member.MaximumHP;
                }
            }

            Bag.IsMapRevealed = Bag.AllyNumber == PartyBag.AllyGateKeySeeker || Tour != null;
            AllyHealTicks = 0;
            Bag.IsSymbolRevealed = false;

            CreatePlayer(Floor.StartPosition, Floor.StartFacing);
            StatusBoard.Reset();
            DamageScores.Clear();
            BossLifeGauge.ResetRage(0);
            MiniMap.SetFloor(Floor, FloorName, GetMiniMapSheet(FloorName));
            ItemMenu.Close();
            PartnerMenu.IsOpen = false;
            QuickChange.IsActive = false;
            FloorShade = 0f;
            Camera.Reset(Player.Position, Player.Facing);
            Monsters.RandomStones.SetFloor(GraphicsDevice, Content, Floor, Dungeon.Number - 1, FloorNumber - 1);
            string PickupBank = BrightSky2Content.GetPickupBankName(Dungeon.Number - 1, FloorNumber - 1);
            Monsters.PullItems.SetFloor(GraphicsDevice, Floor.Collision, BrightSky2Content.GetTexturePath(BrightSky2Content.PickupTextureFolder + PickupBank,
                BrightSky2Content.PickupPicture), ListLoadError);
            MessageTasks.Clear();
            LevelUpInfo.Clear();
            RandomCircles.Clear();
            GeoStone.Clear();
            TreasureBoxes.SetFloor(GetMonsterModel(FloorGroup.Folder + "/" + BrightSky2Content.TreasureBoxModelName),
                BrightSky2Content.DataPath + FloorGroup.Folder + "/" + BrightSky2Content.TreasureBoxCollisionName, Floor.Collision, ListLoadError);
            if (ActiveRoom == null && Tour == null)
            {
                TreasureBoxes.PlaceItemBoxes(Monsters, Floor, FloorNumber, TreasureTable, TreasureRandom);
                TreasureBoxes.PlaceMimics(Monsters, Floor, ListFloorMonster, ListFloorMonsterParam, TreasureRandom);
                PlaceRandomCircles();
                if (FloorTask.GetRecord(FloorNumber).HasGeostone && !ListGeostone.Contains(GetGeostoneNumber()))
                {
                    GeoStone.Place(Monsters, Floor, TreasureBoxes, RandomCircles);
                }

                Monsters.RandomStones.Place(Monsters, Floor, Floor.StartPosition, TreasureBoxes, RandomCircles, GeoStone);
                TreasureBoxes.PlaceKeyBox(Monsters, Floor, RandomCircles, GeoStone, BrightSky2Content.GetDoorKey(Dungeon.Number - 1, FloorNumber - 1));
                PlaceMonsters();
            }

            DeadTicks = 0;
            IsConfirmLatched = false;
            IsSquareLatched = false;
            IsCancelLatched = false;
            AddUnknownFunctions();
            SetStoryFloor();
        }

        /// <summary>
        /// EditMapJump: the parts of the village take their places on its map.
        /// </summary>
        private void BuildVillage()
        {
            ActiveVillage = ListVillage[ActiveTownRoom.MapNumber];
            CreateVillage(ActiveVillage);
            ActiveVillage.Map.SetFloor(Floor, ActiveVillage.RiverView);
            ActiveVillage.Building.SetFloor(Floor);
            if (ActiveVillage.Number == VillagePlace.SindainNumber && StoryEvents.GetFlag(VillageMap.TreeStoryFlag) != 0
                && StoryEvents.GetFlag(VillageMap.TreePlacedFlag) == 0)
            {
                ActiveVillage.Map.PlaceStoryTrees();
                StoryEvents.SetFlag(VillageMap.TreePlacedFlag, 1);
            }

            ActiveVillage.Analysis.Update(ActiveVillage.Map, StoryEvents);
        }

        private bool IsInVillage()
        {
            return ActiveTownRoom != null && (ActiveTownRoom.MapNumber == TownRoom.VillageMap || ActiveTownRoom.MapNumber == TownRoom.BalanceMap
                || ActiveTownRoom.MapNumber == TownRoom.VeniccioMap || ActiveTownRoom.MapNumber == TownRoom.HeimRadaMap
                || ActiveTownRoom.MapNumber == TownRoom.PalaceMap);
        }

        private void CreateVillage(VillagePlace NewVillage)
        {
            if (NewVillage.Map != null)
            {
                return;
            }

            NewVillage.CreateMap(ListLoadError);
            if (NewVillage.Map.Layout.HasRiver)
            {
                NewVillage.RiverView = new VillageRiverView(GraphicsDevice, NewVillage.Map.Layout);
            }

            CreateVillageBuilding(NewVillage);
        }

        /// <summary>
        /// The map may be what a hundred years make of one of the villages.
        /// </summary>
        private void SetFutureParts()
        {
            foreach (VillagePlace PastVillage in ListVillage)
            {
                if (PastVillage.FutureNumber != ActiveTownRoom.MapNumber)
                {
                    continue;
                }

                for (int R = 0; R < PastVillage.Analysis.ListRequest.Count; ++R)
                {
                    SetFutureParts(PastVillage.Analysis.ListRequest[R], PastVillage.Analysis.IsRequestMet(R));
                }
            }
        }

        /// <summary>
        /// CEditMap::PartsOnOff: what each wish for the future shows and hides there.
        /// </summary>
        private void SetFutureParts(VillageRequest Request, bool IsMet)
        {
            foreach (string ShownPart in Request.ListShownPart)
            {
                Floor.ShowFuturePart(ShownPart, IsMet);
            }

            foreach (string HiddenPart in Request.ListHiddenPart)
            {
                Floor.ShowFuturePart(HiddenPart, !IsMet);
            }
        }

        private void CreateVillageBuilding(VillagePlace NewVillage)
        {
            VillageStock Stock = new VillageStock(NewVillage, ListVillage, Bag, ItemTable, ListGeostone, DicMadePartCount);
            VillageEditor Editor = new VillageEditor(NewVillage.Map, Stock, NewVillage.LimitHeight);
            Texture2D StarSheet = BrightSky2Interface.LoadSheet(GraphicsDevice,
                BrightSky2Content.GetTexturePath(BrightSky2Content.MenuTextureFolder, BrightSky2Content.BuildEffectPicture), ListLoadError);
            VillageEditView View = new VillageEditView(GraphicsDevice, Editor, NewVillage.Map, LoadEventCharacter(BrightSky2Content.ShovelPackPath),
                LoadEventCharacter(BrightSky2Content.ArmPackPath), LoadEventCharacter(BrightSky2Content.BrushPackPath), GetMonsterModel(BrightSky2Content.ConeModelPath), StarSheet);
            VillageBalanceGauge BalanceGauge = null;
            if (NewVillage.Map.Balance != null)
            {
                BalanceGauge = new VillageBalanceGauge(NewVillage.Map, StarSheet);
            }

            VillageEditMenu Menu = new VillageEditMenu(GraphicsDevice, HudInterface, NewVillage, Stock, ItemTable, Townspeople, ListLoadError);
            NewVillage.Residents = new VillageResidents(NewVillage, ListVillage, Townspeople);
            NewVillage.HouseMenu = new VillageHouseMenu(GraphicsDevice, HudInterface, Menu, NewVillage.Map, NewVillage.Residents, Townspeople, EventMessages, ListLoadError);
            NewVillage.Building = new VillageBuilding(HudInterface, NewVillage, Stock, StoryEvents, Editor, View, BalanceGauge, Menu, CommandWindow, EventMessages);
        }

        /// <summary>
        /// StartEditMode: the party looks at its village from above, once the story gave it the means to build.
        /// </summary>
        private void StartVillageEdit()
        {
            // The building and its windows are the first player's.
            LeadWithSeat(FirstSeat);
            IsVillageEditDue = false;
            FloorEventStep = FloorEventSteps.VillageEdit;
            TickTimeLeft = 0;
            Player.ResetAction();
            Camera.SetProjection(VillageEditor.ProjectionScale);
            ActiveVillage.Building.Enter(Player.Position, Camera);
        }

        private void UpdateVillageEdit(GameTime gameTime)
        {
            VillageBuilding Building = ActiveVillage.Building;
            if (Building.Menu.IsOpen)
            {
                ReadVillageMenuPad();
                Building.UpdateMenu(VillagePad, Sounds);
                TickTimeLeft = 0;
                return;
            }

            if (ActivePad.KeyPressed(Keys.W) && !Building.Editor.IsDigging)
            {
                Building.OpenMenu(Sounds);
                return;
            }

            Vector3 WalkPosition;
            if (ActivePad.KeyPressed(VillageEditKey) && Building.Editor.GetWalkPosition(out WalkPosition))
            {
                EndVillageEdit(WalkPosition);
                return;
            }

            VillageEditPad Pad = Building.Pad;
            Pad.IsConfirmPressed |= ActivePad.InputConfirmPressed();
            Pad.IsCancelPressed |= ActivePad.InputCancelPressed();
            Pad.IsSquarePressed |= ActivePad.KeyPressed(Keys.S);
            Pad.IsTurnUpPressed |= ActivePad.InputRButtonPressed();
            Pad.IsTurnDownPressed |= ActivePad.InputLButtonPressed();
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                ReadVillageStick(Pad);
                Building.Step(Camera, Sounds);
                foreach (Vector3 ActivePosition in Building.Editor.ListDustPosition)
                {
                    ActionEffect Dust = Effects.Create(PlugDustEffect, ActiveMember.Character, ActionCollisionPrimitive.PlayerCharacterId, false);
                    if (Dust != null)
                    {
                        Dust.WorkVector1 = ActivePosition;
                        Dust.WorkVector2 = new Vector3(PlugDustSize);
                    }
                }

                StepMap();
                Music.StepFadeOut();
                StepFloorEventEffects();
            }
        }

        private void ReadVillageMenuPad()
        {
            VillagePad.IsUpPressed = ActivePad.InputUpPressed();
            VillagePad.IsDownPressed = ActivePad.InputDownPressed();
            VillagePad.IsLeftPressed = ActivePad.InputLeftPressed();
            VillagePad.IsRightPressed = ActivePad.InputRightPressed();
            VillagePad.IsConfirmPressed = ActivePad.InputConfirmPressed();
            VillagePad.IsCancelPressed = ActivePad.InputCancelPressed();
            VillagePad.IsSquarePressed = ActivePad.KeyPressed(Keys.S);
            VillagePad.IsTrianglePressed = ActivePad.KeyPressed(SaveKey) || ActivePad.InputCommand1Pressed();
            VillagePad.IsPageUpPressed = ActivePad.InputLButtonPressed();
            VillagePad.IsPageDownPressed = ActivePad.InputRButtonPressed();
        }

        /// <summary>
        /// The arrows move the cursor, by one unit a tick with Shift; Q and E turn the camera and Page Up and Page Down move it.
        /// </summary>
        private void ReadVillageStick(VillageEditPad Pad)
        {
            if (ActivePad.InputRightHold())
            {
                Pad.StickX += 1f;
            }

            if (ActivePad.InputLeftHold())
            {
                Pad.StickX -= 1f;
            }

            if (ActivePad.InputDownHold())
            {
                Pad.StickY += 1f;
            }

            if (ActivePad.InputUpHold())
            {
                Pad.StickY -= 1f;
            }

            Pad.IsStep = ActivePad.KeyHold(Keys.LeftShift);
            if (ActivePad.KeyHold(Keys.Q))
            {
                Pad.CameraTurn += VillageEditor.CameraTurnStep;
            }

            if (ActivePad.KeyHold(Keys.E))
            {
                Pad.CameraTurn -= VillageEditor.CameraTurnStep;
            }

            if (ActivePad.KeyHold(Keys.PageDown))
            {
                Pad.CameraPull += 1f;
            }

            if (ActivePad.KeyHold(Keys.PageUp))
            {
                Pad.CameraPull -= 1f;
            }
        }

        /// <summary>
        /// EndEditMode: the party walks from where the cursor was; someone may have something to say about what it changed.
        /// </summary>
        private void EndVillageEdit(Vector3 WalkPosition)
        {
            FloorEventStep = FloorEventSteps.None;
            ActiveVillage.Building.Leave();
            ShowStandResident();
            Player.Position = WalkPosition;
            Camera.SetProjection(GridFloorCamera.ProjectionScale);
            ResetCameraRange();
            Camera.Restore(Camera.Position, Camera.Target);
            ClearLatches();
            ActiveVillage.Analysis.Update(ActiveVillage.Map, StoryEvents);
            if (ActiveVillage.Number == VillagePlace.SindainNumber && StoryEvents.GetFlag(TreeWishFlag) != 0 && StoryEvents.GetFlag(TreeToldFlag) == 0)
            {
                StartStoryEvent(TreeWishProgram);
            }
            else if (ActiveVillage.Building.IsFutureChanged())
            {
                StartStoryEvent(FutureChangeProgram);
            }
        }

        /// <summary>
        /// The door the party stands at, of a house of the village or out of one, or null.
        /// </summary>
        private GridPlacedEvent GetHouseBox()
        {
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                if (ActiveEvent.IsShown && IsUsedDoor(ActiveEvent.Definition) && ActiveEvent.Contains(Player.Position))
                {
                    return ActiveEvent;
                }
            }

            return null;
        }

        /// <summary>
        /// The way out of an interior, a door of a house of the village, one of the temple's shops, or a door that stays closed.
        /// </summary>
        private bool IsUsedDoor(GridMapEvent Door)
        {
            if (Door.IsClosedDoor || (Door.IsDoor && ActiveTownRoom.IsInsideTrain()))
            {
                return true;
            }

            if (PalmBrinksRoom.IsHouse(ActiveTownRoom.MapNumber) && PalmBrinksRoom.IsOpen(StoryEvents))
            {
                return Door.IsExit || IsRoomDoor(Door);
            }

            if (TownRoom.GetOuterMap(ActiveTownRoom.MapNumber, ActiveVillage.Number, StoryEvents) != TownRoom.NoMap)
            {
                return Door.IsExit;
            }

            if (IsInVillage())
            {
                return Door.IsHouseDoor;
            }

            return ActiveTownRoom.HasShopDoors() && IsRoomDoor(Door);
        }

        /// <summary>
        /// A door to a map of its own: in Palm Brinks, a house's or one between two rooms of a house.
        /// </summary>
        private static bool IsRoomDoor(GridMapEvent Door)
        {
            return Door.IsDoor && TownRoom.GetRoom(Door.Target) != null;
        }

        /// <summary>
        /// Confirm at a door of the village: the menu of the house, or the way out of it.
        /// </summary>
        private bool CheckHouseDoor()
        {
            GridPlacedEvent Box = GetHouseBox();
            if (Box == null || !Player.CanOpenMenu)
            {
                return false;
            }

            IsRedMarkShown = true;
            if (!IsConfirmLatched)
            {
                return false;
            }

            ClearLatches();
            Player.Velocity = Vector3.Zero;
            TickTimeLeft = 0;
            if (!Box.Definition.IsHouseDoor)
            {
                StartHouseDoor(Box);
                return true;
            }

            foreach (VillagePlacedPart ActivePart in ActiveVillage.Map.ListPlacedPart)
            {
                if (ActivePart.Name == Box.PartName)
                {
                    PendingHouseBox = Box;
                    ShownResident = VillagePlacedPart.NoResident;
                    ActiveVillage.Residents.SetStory(StoryEvents);
                    ActiveVillage.Building.KeepAnalysis();
                    ActiveVillage.HouseMenu.Open(ActivePart);
                    HouseDoor.Resident = ActivePart.Resident;
                    FloorEventStep = FloorEventSteps.VillageHouse;
                    PlaySystemSound(SystemSoundDecide);
                    return true;
                }
            }

            return false;
        }

        private void UpdateHouseMenu(GameTime gameTime)
        {
            if (IsStandFading)
            {
                UpdateStandFade(gameTime);
                return;
            }

            VillageHouseMenu HouseMenu = ActiveVillage.HouseMenu;
            ReadVillageMenuPad();
            VillageHouseMenu.MenuResults Result = HouseMenu.Update(VillagePad);
            foreach (int SoundNumber in HouseMenu.ListSound)
            {
                PlaySystemSound(SoundNumber);
            }

            if (HouseMenu.ShownResident != ShownResident)
            {
                ShownResident = HouseMenu.ShownResident;
                HouseMenu.SetPerson(LoadEventCharacter(GetTownspersonPackPath(ShownResident, false)));
            }

            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                HouseMenu.StepPerson(Sounds);
            }

            if (Result == VillageHouseMenu.MenuResults.Enter)
            {
                StartHouseDoor(PendingHouseBox);
            }
            else if (Result == VillageHouseMenu.MenuResults.Closed)
            {
                ClearLatches();
                ActiveVillage.Analysis.Update(ActiveVillage.Map, StoryEvents);
                if (GetStandResident() != StandResident)
                {
                    IsStandFading = true;
                    StoryEvents.Scene.Fade.FadeOut(StandFadeOutTicks, Vector3.Zero);
                    return;
                }

                LeaveHouseMenu();
            }
        }

        private void LeaveHouseMenu()
        {
            FloorEventStep = FloorEventSteps.None;
            if (ActiveVillage.Building.IsFutureChanged())
            {
                StartStoryEvent(FutureChangeProgram);
            }
        }

        /// <summary>
        /// The screen goes dark while someone comes to the Chinese Stand or leaves it.
        /// </summary>
        private void UpdateStandFade(GameTime gameTime)
        {
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                StoryEvents.Scene.Fade.Step();
                StepMap();
                Music.StepFadeOut();
                StepFloorEventEffects();
                if (StoryEvents.Scene.Fade.IsEnd)
                {
                    IsStandFading = false;
                    ShowStandResident();
                    StoryEvents.Scene.Fade.FadeIn(StandFadeInTicks, Vector3.Zero);
                    LeaveHouseMenu();
                    return;
                }
            }
        }

        /// <summary>
        /// The village's Chinese Stand, or null.
        /// </summary>
        private VillagePlacedPart GetChineseStand()
        {
            if (!IsInVillage())
            {
                return null;
            }

            List<VillagePlacedPart> ListStand = ActiveVillage.Map.GetPlacedParts(VillagePart.ChineseStand);
            if (ListStand.Count == 0)
            {
                return null;
            }

            return ListStand[0];
        }

        /// <summary>
        /// Who keeps the Chinese Stand, which has no inside to meet them in.
        /// </summary>
        public int GetStandResident()
        {
            VillagePlacedPart Stand = GetChineseStand();
            if (Stand == null)
            {
                return VillagePlacedPart.NoResident;
            }

            return Stand.Resident;
        }

        /// <summary>
        /// LoadGeoNPC and GeoUpdateNpcPos: who keeps the stand is behind its counter, wherever the party put it.
        /// </summary>
        private void ShowStandResident()
        {
            int NewResident = GetStandResident();
            if (NewResident != StandResident)
            {
                StoryEvents.Scene.DeleteCharacter(TownRoom.StandCharacter);
                StandResident = NewResident;
                if (NewResident != VillagePlacedPart.NoResident)
                {
                    StoryEvents.Scene.LoadPack(TownRoom.StandCharacter, GetTownspersonPackPath(NewResident, false));
                }
            }

            StoryEventObject Keeper = StoryEvents.Scene.GetCharacter(TownRoom.StandCharacter);
            if (Keeper == null)
            {
                return;
            }

            VillagePlacedPart Stand = GetChineseStand();
            GridMapPoint Point = Floor.Map.GetTemplate(Stand.Part.TemplateName).GetPoint(VillageHouseRoom.ResidentPointName);
            Keeper.SetPosition(Vector3.Transform(Point.Position, Stand.GetWorld()));
            Keeper.SetRotation(new Vector3(0f, MathHelper.WrapAngle(Point.Rotation.Y + VillagePlacedPart.GetAngle(Stand.Turn)), 0f));
            Keeper.SetMotion(TalkStandMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
        }

        private void StartHouseDoor(GridPlacedEvent Box)
        {
            if (StoryEvents.HasProgram(Box.Definition.DoorProgram))
            {
                PendingDoorBox = Box;
                StoryEvents.IsDoorKeptShut = false;
                StoryEvents.IsDoorClosed = false;
                RunStoryEvent(Box.Definition.DoorProgram);
                ActiveSeat.IsTalking = ListSeat.Count == SeatCount;
                return;
            }

            OpenHouseDoor(Box, Box.Definition.IsClosedDoor);
        }

        private void OpenHouseDoor(GridPlacedEvent Box, bool IsClosed)
        {
            FloorEventStep = FloorEventSteps.HouseDoor;
            TickTimeLeft = 0;
            if (TownRoom.GetOuterMap(ActiveTownRoom.MapNumber, ActiveVillage.Number, StoryEvents) == TownRoom.NoMap)
            {
                HouseDoor.KeepReturn(Player, Camera);
            }

            HouseDoor.Start(Box, IsClosed, Player, Camera);
        }

        private void UpdateHouseDoor(GameTime gameTime)
        {
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                bool IsThrough = HouseDoor.StepDoor(Player, Sounds);
                Player.StepMotion();
                if (ActiveFixedCamera == null)
                {
                    Camera.StepEvent(Player.Position, Floor.CameraCollision);
                }

                StepStillFloor();
                FloorShade = HouseDoor.Shade;
                if (IsThrough && HouseDoor.IsClosed)
                {
                    FloorEventStep = FloorEventSteps.None;
                    Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
                    Player.Motion.NormalDrive();
                    return;
                }

                if (IsThrough)
                {
                    GoThroughHouseDoor();
                    return;
                }
            }
        }

        /// <summary>
        /// GotoInterior and ExitInterior: the party comes back out where it stood, turned from the door. The train's doors have programs that take it on.
        /// </summary>
        private void GoThroughHouseDoor()
        {
            if (StoryEvents.HasProgram(HouseDoor.EventNumber))
            {
                StoryEvents.Scene.Fade.FadeOut(0, Vector3.Zero);
                FloorEventStep = FloorEventSteps.None;
                FloorShade = 0f;
                StartStoryEvent(HouseDoor.EventNumber);
                return;
            }

            if (HouseDoor.IsExit && ActiveSeat.Place.OuterPlace != null)
            {
                LeaveHouse();
                return;
            }

            if (!HouseDoor.IsExit)
            {
                TownRoom House = TownRoom.GetRoom(HouseDoor.Target);
                if (IsInVillage())
                {
                    House = TownRoom.GetRoom(ActiveVillage.Residents.GetRoomName(HouseDoor.Target, HouseDoor.Resident));
                }

                if (IsHouseVisited(House))
                {
                    VisitHouse(House);
                    return;
                }
            }

            StoryEvents.Scene.Fade.FadeOut(0, Vector3.Zero);
            if (!HouseDoor.IsExit && !IsInVillage())
            {
                GoToTownRoom(TownRoom.GetRoom(HouseDoor.Target), TownRoom.WalkInEvent);
                HouseDoor.PlayClose(Sounds);
                return;
            }

            if (!HouseDoor.IsExit)
            {
                GoToTownRoom(TownRoom.GetRoom(ActiveVillage.Residents.GetRoomName(HouseDoor.Target, HouseDoor.Resident)), TownRoom.WalkInEvent);
                HouseDoor.PlayClose(Sounds);
                return;
            }

            int OuterMap = TownRoom.GetOuterMap(ActiveTownRoom.MapNumber, ActiveVillage.Number, StoryEvents);
            int OuterProgram = NoProgram;
            if (TownRoom.GetShopStreet(ActiveTownRoom.MapNumber, StoryEvents) == OuterMap)
            {
                OuterProgram = TownRoom.WalkInEvent;
            }

            GoToTownRoom(TownRoom.GetRoom(OuterMap), OuterProgram);
            HouseDoor.PlayClose(Sounds);
            Player.Position = HouseDoor.ReturnPosition;
            Player.OldPosition = HouseDoor.ReturnPosition;
            Player.Facing = HouseDoor.ReturnFacing;
            Camera.Reset(Player.Position, Player.Facing);
            Camera.Restore(HouseDoor.ReturnCameraPosition, HouseDoor.ReturnCameraTarget);
            StoryEvents.Scene.Fade.FadeIn(StoryFadeTicks, Vector3.Zero);
        }

        /// <summary>
        /// With two players, only the one at the door goes into a house of the town. The other places a door leads to, as the station, take both.
        /// </summary>
        private bool IsHouseVisited(TownRoom House)
        {
            if (!IsSecondPlayerIn || GetOtherMember() == null || House == null || Array.IndexOf(ArraySharedHouseMap, House.MapNumber) >= 0)
            {
                return false;
            }

            TownPlace OuterPlace = GetOuterPlace();
            return OuterPlace.ActiveTownRoom != null
                && TownRoom.GetOuterMap(House.MapNumber, ActiveVillage.Number, StoryEvents) == OuterPlace.ActiveTownRoom.MapNumber;
        }

        /// <summary>
        /// The town the active player is in, or the one around the house it is in.
        /// </summary>
        private TownPlace GetOuterPlace()
        {
            if (ActiveSeat.Place.OuterPlace != null)
            {
                return ActiveSeat.Place.OuterPlace;
            }

            return ActiveSeat.Place;
        }

        /// <summary>
        /// The active player goes into a house: the town stays as it is, and the other player where it is.
        /// </summary>
        private void VisitHouse(TownRoom House)
        {
            TownPlace LeftPlace = ActiveSeat.Place;
            TownPlace OtherPlace = GetOtherSeat(ActiveSeat).Place;
            int LeftMap = GetMapNumber();
            FloorEventStep = FloorEventSteps.None;
            FloorShade = 0f;
            if (OtherPlace.OuterPlace != null && OtherPlace.ActiveTownRoom == House)
            {
                ActiveSeat.Place = OtherPlace;
                SelectSeat(ActiveSeat);
                SetPlaceLens();
                PutVisitor(Floor.StartPosition, Floor.StartFacing);
            }
            else
            {
                StoryEventRecord Record = StoryEvents.Record;
                string BaseSoundBank = StoryEvents.BaseSoundBank;
                TownPlace OuterPlace = GetOuterPlace();
                ActiveSeat.Place = new TownPlace(OuterPlace, TownBoxes.ListOpenedFlag);
                // The music stays the town's, so what the house plays goes to nobody.
                StoryEvents = new StoryEventPlayer(this, HudInterface, MenuWindow, WindowSheet, Sounds, new ActionMusic(), Effects, Movies, Record);
                StoryEvents.Fishing = OuterPlace.StoryEvents.Fishing;
                StoryEvents.BaseSoundBank = BaseSoundBank;
                ApplyEventOptions();
                ActiveTownRoom = House;
                LeftMapNumber = LeftMap;
                EntryProgram = TownRoom.WalkInEvent;
                EventHour = GetPlaceHour(House.ShownHour);
                Floor = new GridFloor(GraphicsDevice, Content, House, StoryEvents.GetChapter(), FloorNumber, EventHour, RoomScript, DicFloorModelByPath, DicMeshByPath,
                    DicMapTexturesByPath);
                Floor.StartPosition = Floor.Map.StartPosition;
                SetHouseStart();
                TownBoxes.SetFloor(Floor);
                MapSavePoint = new SavePoint(null, null);
                StoryEvents.SetMap(ActionMusic.NoMusic, true);
                SetMapScenery();
                SelectSeat(ActiveSeat);
                PutVisitor(Floor.StartPosition, Floor.StartFacing);
                StoryEvents.SetScript(House.ArrayScriptName[0]);
                StartMapPeople();
                RunVisitProgram(EntryProgram);
            }

            HouseDoor.PlayClose(Sounds);
            LeaveEmptyPlace(LeftPlace);
        }

        /// <summary>
        /// The active player comes out of the house it went into alone, where it went in.
        /// </summary>
        private void LeaveHouse()
        {
            TownPlace House = ActiveSeat.Place;
            int HouseMap = GetMapNumber();
            FloorEventStep = FloorEventSteps.None;
            FloorShade = 0f;
            ActiveSeat.Place = House.OuterPlace;
            LeftMapNumber = HouseMap;
            SelectSeat(ActiveSeat);
            SetPlaceLens();
            PutVisitor(HouseDoor.ReturnPosition, HouseDoor.ReturnFacing);
            if (TownRoom.GetShopStreet(HouseMap, StoryEvents) == GetMapNumber() && !StoryEvents.IsRunning)
            {
                RunVisitProgram(TownRoom.WalkInEvent);
                Player.Position = HouseDoor.ReturnPosition;
                Player.OldPosition = HouseDoor.ReturnPosition;
                Player.Facing = HouseDoor.ReturnFacing;
            }

            Camera.Restore(HouseDoor.ReturnCameraPosition, HouseDoor.ReturnCameraTarget);
            HouseDoor.PlayClose(Sounds);
            LeaveEmptyPlace(House);
        }

        /// <summary>
        /// The program a place starts with, in the part of the screen of the player who comes there.
        /// </summary>
        private void RunVisitProgram(int Program)
        {
            if (StoryEvents.HasProgram(Program))
            {
                RunStoryEvent(Program);
                ActiveSeat.IsTalking = true;
            }
        }

        /// <summary>
        /// The character of the active player stands anew in its place, out of the dark of the door.
        /// </summary>
        private void PutVisitor(Vector3 Position, float Facing)
        {
            StoreActiveLife();
            Player.Leave();
            Player.RemoveThrowItem();
            CreatePlayer(Position, Facing);
            Player.HP = Math.Max(1, ActiveMember.HP);
            ActiveSeat.ArrivalShade = 1f;
            ActiveFixedCamera = null;
            FixedCameraAge = 0;
            StoryBox = null;
            LensEffects.Collision = Floor.Collision;
            ClearLatches();
            Camera.Reset(Player.Position, Player.Facing);
        }

        /// <summary>
        /// A house nobody is in any more is forgotten.
        /// </summary>
        private void LeaveEmptyPlace(TownPlace LeftPlace)
        {
            if (LeftPlace != MainPlace && FirstSeat.Place != LeftPlace && (SecondSeat == null || SecondSeat.Place != LeftPlace))
            {
                LeftPlace.Leave();
            }
        }

        /// <summary>
        /// The party goes on together, to where the active player was about to take it.
        /// </summary>
        private void GatherPlaces()
        {
            TownPlace GoingPlace = ActiveSeat.Place;
            if (GoingPlace != MainPlace)
            {
                MainPlace.ActiveTownRoom = GoingPlace.ActiveTownRoom;
                MainPlace.LeftMapNumber = GoingPlace.LeftMapNumber;
                MainPlace.EntryProgram = GoingPlace.EntryProgram;
            }

            MovePlace(FirstSeat, MainPlace);
            if (SecondSeat != null)
            {
                MovePlace(SecondSeat, MainPlace);
            }
        }

        private void MovePlace(PlayerSeat Seat, TownPlace NewPlace)
        {
            TownPlace OldPlace = Seat.Place;
            Seat.Place = NewPlace;
            if (OldPlace != NewPlace)
            {
                LeaveEmptyPlace(OldPlace);
            }
        }

        /// <summary>
        /// SetInteriorDoorPos: the party comes into the house from its door, or into one of its rooms from the door of the room it left. The train takes it to the
        /// station of Palm Brinks, from which it then goes out into the town.
        /// </summary>
        private void SetHouseStart()
        {
            string LeftRoomName = string.Empty;
            TownRoom LeftRoom = TownRoom.GetRoom(LeftMapNumber);
            if (LeftRoom != null)
            {
                LeftRoomName = LeftRoom.Name;
            }

            if (ActiveTownRoom.MapNumber == PalmBrinksRoom.StationMap && LeftMapNumber != TownRoom.TownMap)
            {
                HouseDoor.SetReturn(PalmBrinksRoom.StationDoorPosition, PalmBrinksRoom.StationDoorFacing);
            }

            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                bool IsLeftRoomDoor = LeftRoomName != string.Empty && ActiveEvent.Definition.Target == LeftRoomName;
                if (ActiveEvent.Definition.IsExit || IsLeftRoomDoor)
                {
                    Floor.StartPosition = ActiveEvent.World.Translation;
                    Floor.StartFacing = MathHelper.WrapAngle(MathHelper.Pi + ActiveEvent.GetAngle());
                }

                if (IsLeftRoomDoor)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// The finished map the party is in, or null on a made floor.
        /// </summary>
        private FinishedRoom GetActiveRoom()
        {
            if (ActiveTownRoom != null)
            {
                return ActiveTownRoom;
            }

            return ActiveBossRoom;
        }

        /// <summary>
        /// No monster of the dungeon's table goes in the maps that are not made.
        /// </summary>
        private void PrepareFinishedRoom(FinishedRoom ActiveRoom)
        {
            ListFloorMonster.Clear();
            ListFloorMonsterParam.Clear();
            SetAmbience(ActiveRoom.AmbienceBank);
            EventHour = GetPlaceHour(ActiveRoom.ShownHour);
        }

        /// <summary>
        /// The hour of a place the party comes to: the scenes of the first chapter and the rooms with an hour of their own do not follow the clock.
        /// </summary>
        private float GetPlaceHour(int ShownHour)
        {
            if (ShownHour != GridFloor.DefaultHour || !PalmBrinksRoom.IsOpen(StoryEvents))
            {
                return ShownHour;
            }

            return Clock.GetHour();
        }

        /// <summary>
        /// The time goes on while the party walks, with the light of the place and what it shows at some hours only.
        /// </summary>
        private void StepClock()
        {
            Clock.Step();
            ++HourTicks;
            if (HourTicks < HourRefreshTicks || !PalmBrinksRoom.IsOpen(StoryEvents))
            {
                return;
            }

            bool IsHourShown = false;
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                SelectSeat(ListSeat[S]);
                bool IsPlaceDone = S > 0 && ListSeat[S].Place == ListSeat[0].Place;
                if (!HasFixedHour() && !IsPlaceDone)
                {
                    ShowHour(Clock.GetHour());
                    IsHourShown = true;
                }
            }

            SelectSeat(ListSeat[0]);
            if (IsHourShown)
            {
                HourTicks = 0;
            }
        }

        private bool HasFixedHour()
        {
            return GetActiveRoom() != null && GetActiveRoom().ShownHour != GridFloor.DefaultHour;
        }

        /// <summary>
        /// The light of the hour; where the lights do not blend, the picture dissolves into the next one's.
        /// </summary>
        private void ShowHour(float Hour)
        {
            int OldSet = Floor.Map.GetHourSet(Floor.Map.GetShownHour(EventHour));
            EventHour = Hour;
            Floor.SetHour(Hour);
            Floor.Map.Light.SetCharacterLighting(Lighting);
            if (Floor.Map.IsHourCrossfaded && Floor.Map.GetHourSet(Floor.Map.GetShownHour(EventHour)) != OldSet)
            {
                StartCrossfade(HourCrossfadeFrames);
            }
        }

        /// <summary>
        /// The ambience of a map and the base bank that goes with it; a room without one keeps the steps and the doors of the place it is in.
        /// </summary>
        private void SetAmbience(string AmbienceBank)
        {
            Music.AmbienceBank = AmbienceBank;
            if (AmbienceBank == string.Empty)
            {
                return;
            }

            SetSceneSounds(AmbienceBank, BrightSky2Content.GetBaseSoundBank(AmbienceBank));
        }

        public void SetSceneSounds(string AmbienceBank, string BaseSoundBank)
        {
            Music.AmbienceBank = AmbienceBank;
            Monsters.BaseSoundBank = BaseSoundBank;
            Effects.BaseSoundBank = BaseSoundBank;
            StoryEvents.BaseSoundBank = BaseSoundBank;
            TreasureEvent.BaseBank = BaseSoundBank;
            HouseDoor.BaseSoundBank = BaseSoundBank;
        }

        /// <summary>
        /// Max arrives alone in the towns and in the rooms of the first dungeon; the partner menu lets another take his place in a town.
        /// </summary>
        private void SetMaxAlone()
        {
            if (ActiveMember.Character.Number != ActionCharacter.CharacterMax && GetPartyMember(ActionCharacter.CharacterMax) != null)
            {
                ActiveMember = GetPartyMember(ActionCharacter.CharacterMax);
                SetActiveWeapons();
            }
        }

        /// <summary>
        /// The sky over the map and the pieces of the map that move on their own.
        /// </summary>
        private void SetMapScenery()
        {
            if (Sky != null)
            {
                Sky.Dispose();
                Sky = null;
            }

            ActiveFixedCamera = null;
            FixedCameraAge = 0;
            if (Floor.Map.HasSky)
            {
                SetSky();
            }

            SetPlaceLens();
            ListMapCharacter.Clear();
            foreach (GridRoomPiece ActivePiece in Floor.ListCharacterPiece)
            {
                string PackPath = Floor.GetCharacterPackPath(ActivePiece);
                StoryEventPack Pack = new StoryEventPack();
                Pack.Read(PackPath, ListLoadError);
                CharacterModel PieceModel = GetMonsterModel(PackPath + "/" + Pack.ModelName);
                if (PieceModel != null)
                {
                    ListMapCharacter.Add(new GridMapCharacter(ActivePiece, PieceModel, Pack));
                }
            }
        }

        /// <summary>
        /// How near and how far the active player's camera sees in its place, and how it follows there.
        /// </summary>
        private void SetPlaceLens()
        {
            Camera.ActiveNearPlane = GridFloorCamera.NearPlane;
            if (ActiveTownRoom != null)
            {
                Camera.ActiveNearPlane = GridFloorCamera.TownNearPlane;
            }

            ResetCameraRange();

            Camera.ActiveFarPlane = GridFloorCamera.FarPlane;
            if (Floor.Map.HasSky)
            {
                Camera.ActiveFarPlane = GridFloorCamera.OpenFarPlane;
            }

            Camera.SetProjection(GridFloorCamera.ProjectionScale);
        }

        /// <summary>
        /// How near and far the camera stays from the character of the dungeon or of the town.
        /// </summary>
        private void ResetCameraRange()
        {
            if (ActiveTownRoom != null)
            {
                Camera.ResetRange(TownCameraMinimumDistance, TownCameraMaximumDistance);
                return;
            }

            Camera.ResetRange(CameraMinimumDistance, CameraMaximumDistance);
        }

        /// <summary>
        /// The map's own sky, or the game's common one; the finished maps have others in the last chapters.
        /// </summary>
        private void SetSky()
        {
            bool IsLate = GetActiveRoom() != null && BrightSky2Content.IsLateSkyShown(StoryEvents.GetChapter());
            Sky = CreateSky(Floor, IsLate);
        }

        private GridSky CreateSky(GridFloor SkyFloor, bool IsLate)
        {
            string SkyPath = SkyFloor.SkyPath;
            string CommonSkyPath = BrightSky2Content.DefaultSkyPath;
            if (IsLate)
            {
                SkyPath = BrightSky2Content.GetLateSkyPath(SkyPath);
                CommonSkyPath = BrightSky2Content.GetLateSkyPath(CommonSkyPath);
            }

            if (!File.Exists(BrightSky2Content.GetSkyScriptPath(SkyPath)))
            {
                SkyPath = CommonSkyPath;
            }

            string ScriptPath = BrightSky2Content.GetSkyScriptPath(SkyPath);
            GridSkyScript SkyScript = new GridSkyScript();
            if (CheckFile(ScriptPath))
            {
                SkyScript = GridSkyScript.Parse(LatinText.Encoding.GetString(File.ReadAllBytes(ScriptPath)));
            }

            return new GridSky(GraphicsDevice, SkyScript, GetSkyModels(SkyPath, SkyScript.ArraySkyName), GetSkyModels(SkyPath, SkyScript.ArrayBackName),
                GetSkyModels(SkyPath, SkyScript.ArraySunName), SkyFloor.Map);
        }

        private CharacterModel[] GetSkyModels(string SkyPath, string[] ArrayModelName)
        {
            CharacterModel[] ArrayModel = new CharacterModel[ArrayModelName.Length];
            for (int M = 0; M < ArrayModelName.Length; ++M)
            {
                if (ArrayModelName[M] != string.Empty)
                {
                    ArrayModel[M] = GetMonsterModel(SkyPath + BrightSky2Content.PackSeparator + ArrayModelName[M]);
                }
            }

            return ArrayModel;
        }

        private bool IsInHeimRada()
        {
            return ActiveTownRoom != null && ActiveTownRoom.MapNumber == TownRoom.HeimRadaMap;
        }

        /// <summary>
        /// Mount Gundor burns over Heim Rada, its station and the place of its scenes.
        /// </summary>
        private bool IsFireFalling()
        {
            return ActiveTownRoom != null && StoryEvents.GetFlag(VillageAnalysis.FireOutFlag) == 0 && (ActiveTownRoom.MapNumber == TownRoom.HeimRadaMap
                || ActiveTownRoom.MapNumber == TownRoom.HeimRadaStationMap || ActiveTownRoom.MapNumber == TownRoom.HeimRadaSceneMap);
        }

        /// <summary>
        /// BurnEditParts: the party leaves Heim Rada, but for one of its houses, and the fire burns what it can there.
        /// </summary>
        private void BurnVillage()
        {
            if (!IsInHeimRada() || !IsFireFalling())
            {
                return;
            }

            List<VillagePlacedPart> ListRemoved = new List<VillagePlacedPart>();
            ActiveVillage.Map.BurnParts(ListRemoved);
            ActiveVillage.Building.Stock.TakeBack(ListRemoved);
            ActiveVillage.Analysis.Update(ActiveVillage.Map, StoryEvents);
        }

        public bool CanVillageBurn()
        {
            return ActiveVillage.Map.HasBurntPart();
        }

        /// <summary>
        /// A tick of what moves in the map by itself.
        /// </summary>
        private void StepMap()
        {
            StepSharedMap();
            StepPlace();
        }

        private void StepSharedMap()
        {
            Fires.Step();
            MovingPictures.Step();
        }

        private void StepPlace()
        {
            Floor.StepAnimations();
            Floor.StepTextures();
            if (Floor.Districts != null)
            {
                foreach (PlayerSeat Seat in ListSeat)
                {
                    if (Seat.Place == ActiveSeat.Place)
                    {
                        Floor.Districts.Step(GetSeatIndex(Seat), Seat.Player.Position);
                    }
                }
            }

            if (Floor.RiverView != null)
            {
                Floor.RiverView.Step(GameRandom);
            }

            if (RoomWater != null)
            {
                RoomWater.Step(GameRandom);
            }

            foreach (GridMapCharacter ActivePiece in ListMapCharacter)
            {
                ActivePiece.Step();
            }

            if (Sky != null)
            {
                Sky.Step();
            }

            if (IsInHeimRada())
            {
                Steam.Step();
            }

            if (IsFireFalling())
            {
                Embers.Step();
            }

            if (ActiveTownRoom != null)
            {
                MapSavePoint.Step(Sounds);
            }
        }

        private bool IsInCastle()
        {
            return ActiveBossRoom != null && ActiveBossRoom.IsCastle();
        }

        /// <summary>
        /// Monica wears the clothes of a princess at the castle, unless the new game chose others for her.
        /// </summary>
        private void DressMonica()
        {
            ActionPartyMember Monica = GetPartyMember(ActionCharacter.CharacterMonica);
            if (Monica == null)
            {
                return;
            }

            if (MonicaModel != null)
            {
                Monica.Character = Monica.GetWeaponCharacter();
                Monica.Model = MonicaModel;
                MonicaModel = null;
            }

            CharacterModel PrincessModel = null;
            if (IsInCastle())
            {
                PrincessModel = GetDressedModel(BrightSky2Content.PrincessModelPath, GetCostumePieces(Monica, true));
            }

            if (PrincessModel != null)
            {
                MonicaModel = Monica.Model;
                Monica.Character = Monica.SceneCharacter;
                Monica.Model = PrincessModel;
            }
        }

        /// <summary>
        /// The boss room is without the monsters of the dungeon's table. Its introduction plays again while neither
        /// the retreat after it nor the victory has come: the game loads a save after a defeat.
        /// </summary>
        private void PrepareBossRoom()
        {
            PrepareFinishedRoom(ActiveBossRoom);
            if (ActiveBossRoom.IsMaxAlone)
            {
                SetMaxAlone();
            }

            if (ActiveBossRoom.IntroductionFlag == BossRoom.NoFlag)
            {
                return;
            }

            bool IsRetreatSeen = ActiveBossRoom.RetreatFlag != BossRoom.NoFlag && StoryEvents.GetFlag(ActiveBossRoom.RetreatFlag) != 0;
            if (!IsRetreatSeen && StoryEvents.GetFlag(ActiveBossRoom.VictoryFlag) == 0)
            {
                StoryEvents.SetFlag(ActiveBossRoom.IntroductionFlag, 0);
            }
        }

        /// <summary>
        /// The story script of the floor just built; the boss room starts on its own program.
        /// </summary>
        private void SetStoryFloor()
        {
            PendingFloor = NoFloor;
            PendingBossRoom = null;
            PendingTownRoom = null;
            StoryBox = null;
            IsShopWalkDue = false;
            Monsters.RequestedEvent = ActionMonsters.NoEvent;
            StoryEvents.Stop();
            if (ActiveTownRoom != null)
            {
                StartTownRoom();
                return;
            }

            if (ActiveBossRoom != null)
            {
                StoryEvents.SetScript(ActiveBossRoom.ArrayScriptName[0]);
                StartStoryEvent(EntryProgram);
                return;
            }

            if (Tour != null)
            {
                StoryEvents.SetScript(Dungeon.TourScriptName);
            }
            else
            {
                StoryEvents.SetScript(Dungeon.StoryScriptName);
            }

            StoryEvents.ClearLocalFlags();
            int Program = EntryProgram;
            if (Program == FloorStartProgram)
            {
                Program = Dungeon.EntryProgram;
            }

            if (StoryEvents.HasProgram(Program))
            {
                StartStoryEvent(Program);
                return;
            }

            if (StoryEvents.Scene.Fade.Opacity > 0f)
            {
                StoryEvents.Scene.Fade.FadeIn(StoryFadeTicks, Vector3.Zero);
            }
        }

        /// <summary>
        /// The map of the town starts with the program that was asked for; Cedric is always in his shop.
        /// </summary>
        private void StartTownRoom()
        {
            StoryEvents.SetScript(ActiveTownRoom.ArrayScriptName[0]);
            StartMapPeople();
            TimeGate.Load(StoryEvents.Scene, ActiveTownRoom.MapNumber);

            if (ActiveTownRoom.MapNumber == TownRoom.ShopMap && !PalmBrinksRoom.IsOpen(StoryEvents))
            {
                StoryEvents.Scene.LoadPack(TownRoom.CedricCharacter, TownRoom.CedricPackPath);
                IsShopWalkDue = EntryProgram == TownRoom.ShopEvent;
            }

            StandResident = VillagePlacedPart.NoResident;
            ShowStandResident();
            StartStoryEvent(EntryProgram);
        }

        /// <summary>
        /// Those who live in the map now. The scenes of Palm Brinks in the first chapter have their own characters.
        /// </summary>
        private void StartMapPeople()
        {
            bool IsPalmBrinks = PalmBrinksRoom.IsHouse(ActiveTownRoom.MapNumber) || ActiveTownRoom.MapNumber == TownRoom.TownMap
                || ActiveTownRoom.MapNumber == PalmBrinksRoom.EntranceMap;
            if (IsPalmBrinks && !PalmBrinksRoom.IsOpen(StoryEvents))
            {
                PeopleOfMap = new MapPeople(StoryEvents.Scene, new List<MapPerson>());
                return;
            }

            PeopleOfMap = new MapPeople(StoryEvents.Scene, PeopleTable.CreatePeople(ActiveTownRoom.MapNumber, StoryEvents.GameProgress, Clock.IsNight(),
                StoryEvents.Recruits));
            if (IsPalmBrinks)
            {
                StoryEvents.LoadTalkTexts();
            }
        }

        /// <summary>
        /// Cedric in his shop: near him, the confirm button gives him the engine part, then starts the scene of the Ridepod.
        /// </summary>
        private bool CheckCedricTalk()
        {
            if (ActiveTownRoom.MapNumber != TownRoom.ShopMap || EntryProgram != TownRoom.ShopEvent || !Player.CanOpenMenu)
            {
                return false;
            }

            StoryEventObject Cedric = StoryEvents.Scene.GetCharacter(TownRoom.CedricCharacter);
            if (Cedric == null || !Cedric.IsActive || Vector3.Distance(Cedric.GetPosition(), Player.Position) > TownRoom.CedricTalkDistance)
            {
                return false;
            }

            IsRedMarkShown = true;
            if (!IsConfirmLatched)
            {
                return false;
            }

            if (StoryEvents.GetFlag(TownRoom.RidepodReadyFlag) != 0)
            {
                StoryEvents.SetScript(TownRoom.CedricReadyScript);
                StartStoryEvent(TownRoom.CedricReadyEvent);
                return true;
            }

            StoryEvents.SetFlag(TownRoom.PartFoundFlag, 1);
            StoryEvents.SetScript(TownRoom.CedricPartScript);
            IsShopWalkDue = true;
            StartStoryEvent(TownRoom.CedricPartEvent);
            return true;
        }

        /// <summary>
        /// EventScriptSetup: the floor stands still for a program of its story script.
        /// </summary>
        private void StartStoryEvent(int Program)
        {
            if (!StoryEvents.HasProgram(Program))
            {
                return;
            }

            LeadWithSeat(ActiveSeat);
            RunStoryEvent(Program);
        }

        /// <summary>
        /// An event of the active player's character, which leads it as character 0 of the script.
        /// </summary>
        private void RunStoryEvent(int Program)
        {
            StopForStoryEvent();
            if (IsSecondPlayerIn && AreEventCharactersKept())
            {
                // The scene puts its new leader where the last one stood.
                Vector3 OwnPosition = Player.Position;
                float OwnFacing = Player.Facing;
                StoryEvents.Scene.RestorePartyCharacter();
                Player.Position = OwnPosition;
                Player.OldPosition = OwnPosition;
                Player.Facing = OwnFacing;
            }

            StoryEvents.Start(Program, Camera.Position, Camera.Target);
        }

        private void StopForStoryEvent()
        {
            EndFishing();
            ClosePhotoCamera();
            ClearLatches();
            Floor.SetEditWalls(SphedaWallName, null, Matrix.Identity);
            Player.RemoveThrowItem();
            Player.Velocity = Vector3.Zero;
            RidepodVoice.Stop(Sounds, RidepodVoicePause);
            SavedCameraPosition = Camera.NextPosition;
            SavedCameraTarget = Camera.NextTarget;
            SavedCameraHeight = Camera.Height;
            HasEventCameraFollow = false;
            FloorEventStep = FloorEventSteps.Story;
            ActiveSeat.IsTalking = false;
            FloorEventTicks = 0;
            TickTimeLeft = 0;
        }

        /// <summary>
        /// The station of Sindain gives what the village would have, as soon as the party can walk in it.
        /// </summary>
        private bool CheckSindain()
        {
            if (ActiveTownRoom.MapNumber != TownRoom.SindainMap || !Player.CanOpenMenu)
            {
                return false;
            }

            SindainStation Gift = SindainStation.GetGift(StoryEvents);
            if (Gift == null)
            {
                return false;
            }

            StoryEvents.SetFlag(Gift.GivenFlag, 1);
            FloorNumber = Gift.FloorNumber;
            LeadWithSeat(ActiveSeat);
            FindItem(Gift.ItemNumber);
            return true;
        }

        private void FindItem(int ItemNumber)
        {
            Bag.GetItem(ItemNumber, 1, ItemTable);
            StopForStoryEvent();
            StoryEvents.StartItemNotice(GetItemName(ItemNumber), Camera.Position, Camera.Target);
        }

        /// <summary>
        /// The people of the swamp and of the locomotive talk to the player who presses Confirm near them.
        /// </summary>
        private bool CheckTownTalk()
        {
            if (!Player.CanOpenMenu || StoryBox != null)
            {
                return false;
            }

            foreach (MapPerson ActivePerson in PeopleOfMap.ListPerson)
            {
                StoryEventObject NearPerson = StoryEvents.Scene.GetCharacter(ActivePerson.GetCharacter());
                if (NearPerson != null && NearPerson.IsActive && Vector3.Distance(ActivePerson.GetTalkPlace(NearPerson), Player.Position) < TownRoom.TalkDistance)
                {
                    return StartTalk(ActivePerson.GetCharacter());
                }
            }

            foreach (int TalkCharacter in ActiveTownRoom.GetTalkers())
            {
                if (IsNearCharacter(TalkCharacter))
                {
                    return StartTalk(TalkCharacter);
                }
            }

            foreach (int TalkCharacter in StoryEvents.GetVillagerCharacters())
            {
                if (IsNearCharacter(TalkCharacter))
                {
                    return StartTalk(TalkCharacter);
                }
            }

            return false;
        }

        private bool IsNearCharacter(int CharacterNumber)
        {
            StoryEventObject NearCharacter = StoryEvents.Scene.GetCharacter(CharacterNumber);
            return NearCharacter != null && NearCharacter.IsActive && Vector3.Distance(NearCharacter.GetPosition(), Player.Position) < TownRoom.TalkDistance;
        }

        private bool StartTalk(int TalkCharacter)
        {
            IsRedMarkShown = true;
            if (!IsConfirmLatched)
            {
                return false;
            }

            StoryEvents.SetTalkCharacter(TalkCharacter);
            if (!StoryEvents.HasProgram(TownRoom.TalkEvent))
            {
                return true;
            }

            RunStoryEvent(TownRoom.TalkEvent);
            ActiveSeat.IsTalking = ListSeat.Count == SeatCount;
            return true;
        }

        private void OpenStationCommands()
        {
            ListStation.Clear();
            ListStation.AddRange(TrainStop.GetOpenStops(StoryEvents));
            int StationCursor = 0;
            List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
            for (int S = 0; S < ListStation.Count; ++S)
            {
                TownRoom StationRoom = ListStation[S].GetRoom();
                ListCommand.Add(new DarkCloud2ItemCommand(0, StationRoom.PlaceName));
                if (StationRoom == ActiveTownRoom)
                {
                    StationCursor = S;
                }
            }

            CommandWindow.OpenCommandsAt(ListCommand, FloorChoiceX, FloorChoiceY, StationCursor);
        }

        /// <summary>
        /// The door of Ixion: the party leaves for a place, or the event goes on.
        /// </summary>
        public void OpenEventStationChoice()
        {
            IsStationChoiceOpen = true;
            OpenStationCommands();
        }

        private void UpdateEventStationChoice()
        {
            ActionCommandWindow.WindowResults Result = CommandWindow.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(), false, false,
                ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                PlaySystemSound(SystemSoundCursor);
            }

            if (Result == ActionCommandWindow.WindowResults.Chosen || Result == ActionCommandWindow.WindowResults.Cancelled)
            {
                TrainStop ChosenStation = ListStation[CommandWindow.Cursor];
                CommandWindow.Close();
                IsStationChoiceOpen = false;
                if (Result == ActionCommandWindow.WindowResults.Chosen && ChosenStation.GetRoom() != ActiveTownRoom)
                {
                    PlaySystemSound(SystemSoundDecide);
                    LeaveForStation(ChosenStation);
                    return;
                }

                PlaySystemSound(SystemSoundCancel);
            }

            PlaySoundRequests();
        }

        private void LeaveForStation(TrainStop ChosenStation)
        {
            if (ChosenStation.VillageNumber != TownRoom.NoMap)
            {
                ActiveTownRoom = TownRoom.GetRoom(ChosenStation.VillageNumber);
            }

            GoToEventRoom(ChosenStation.GetRoom().Name, TownRoom.WalkInEvent);
            LeaveStoryFloor();
        }

        /// <summary>
        /// Whether the characters of the events stay in the map between them: in the maps of the town and in the rooms whose script asks for it.
        /// </summary>
        private bool AreEventCharactersKept()
        {
            return ActiveTownRoom != null || (ActiveBossRoom != null && ActiveBossRoom.AreCharactersKept);
        }

        /// <summary>
        /// Confirm at a treasure box or at a ladder of a finished map: the party goes from an end of the ladder to the other without climbing.
        /// </summary>
        private bool CheckTownBox()
        {
            if (!Player.CanOpenMenu)
            {
                return false;
            }

            GridPlacedEvent Box = TownBoxes.GetBox(Player.Position);
            GridPlacedEvent Ladder = null;
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                if ((ActiveEvent.Definition.IsLadderBottom || ActiveEvent.Definition.IsLadderTop) && ActiveEvent.Contains(Player.Position))
                {
                    Ladder = ActiveEvent;
                }
            }

            if (Box == null && Ladder == null)
            {
                return false;
            }

            IsRedMarkShown = true;
            if (!IsConfirmLatched)
            {
                return false;
            }

            if (Box != null)
            {
                OpenTownBox(Box);
            }
            else
            {
                TakeLadder(Ladder);
            }

            return true;
        }

        /// <summary>
        /// Before a book or a screen (BookshelfMessageMake): Max finds the ideas of an invention in it, Monica nothing.
        /// </summary>
        private bool CheckBook()
        {
            if (!Player.CanOpenMenu)
            {
                return false;
            }

            GridPlacedEvent Book = null;
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                if (ActiveEvent.Definition.IsBook && ActiveEvent.IsShown && ActiveEvent.Contains(Player.Position))
                {
                    Book = ActiveEvent;
                }
            }

            if (Book == null)
            {
                return false;
            }

            IsRedMarkShown = true;
            if (!IsConfirmLatched)
            {
                return false;
            }

            ClearLatches();
            Player.Velocity = Vector3.Zero;
            Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
            CommandWindow.OpenNotice(GetBookText(Book.Definition), FloorNoticeAnchor);
            PlaySystemSound(SystemSoundDecide);
            FloorEventStep = FloorEventSteps.BookNotice;
            return true;
        }

        private string GetBookText(GridMapEvent Book)
        {
            if (ActiveMember.Character.Number != ActionCharacter.CharacterMax)
            {
                return EventMessages.GetText(BookMonicaMessage + Book.BookText);
            }

            InventionRecipe Recipe = InventionLists.GetRecipe(Book.ItemNumber);
            if (Recipe == null)
            {
                return EventMessages.GetText(BookPlainMessage + Book.BookText);
            }

            string BookText = EventMessages.GetText(BookIdeaMessage + Book.BookText);
            char[] ArrayNamePlace = { ActionCommandWindow.NamePlace, ActionCommandWindow.SecondNamePlace, ActionCommandWindow.ThirdNamePlace };
            for (int I = 0; I < ArrayNamePlace.Length; ++I)
            {
                BookText = BookText.Replace(ArrayNamePlace[I].ToString(), InventionLists.GetIdea(Recipe.ArrayIdea[I]).Name);
            }

            return BookText;
        }

        private void UpdateBook()
        {
            ReadVillageMenuPad();
            CommandWindow.Update(VillagePad.IsUpPressed, VillagePad.IsDownPressed, VillagePad.IsLeftPressed, VillagePad.IsRightPressed, VillagePad.IsConfirmPressed,
                VillagePad.IsCancelPressed);
            if (!CommandWindow.IsOpen)
            {
                PlaySystemSound(SystemSoundCancel);
                FloorEventStep = FloorEventSteps.None;
                ClearLatches();
            }

            PlaySoundRequests();
            TickTimeLeft = 0;
        }

        private void OpenTownBox(GridPlacedEvent Box)
        {
            if (Bag.GetRoom(Box.Definition.ItemNumber, Box.Definition.ItemCount, ItemTable) < Box.Definition.ItemCount)
            {
                StopForStoryEvent();
                StoryEvents.StartFullNotice(Camera.Position, Camera.Target);
                ActiveSeat.IsTalking = ListSeat.Count == SeatCount;
                return;
            }

            ClearLatches();
            Player.Velocity = Vector3.Zero;
            Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
            TownBoxes.Open(Box);
            Sounds.Play(TownTreasureBoxes.SoundBank, TownTreasureBoxes.SoundLid);
            TickTimeLeft = 0;
            FloorEventStep = FloorEventSteps.TownBox;
        }

        private void UpdateTownBox(GameTime gameTime)
        {
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                Player.StepMotion();
                StepStillFloor();
                GridMapEvent Opened = TownBoxes.OpenedBox.Definition;
                if (TownBoxes.StepLid())
                {
                    PlaySystemSound(SystemSoundItemFound);
                    Bag.GetItem(Opened.ItemNumber, Opened.ItemCount, ItemTable);
                    StopForStoryEvent();
                    StoryEvents.StartItemNotice(GetItemName(Opened.ItemNumber), Camera.Position, Camera.Target);
                    ActiveSeat.IsTalking = ListSeat.Count == SeatCount;
                    return;
                }
            }
        }

        /// <summary>
        /// InitLadder's two ends: 20 in front of the foot, or 14.5 past the top.
        /// </summary>
        private void TakeLadder(GridPlacedEvent Ladder)
        {
            ClearLatches();
            Vector3 LadderEnd = new Vector3(0f, -Ladder.Definition.LadderHeight, LadderFootDistance);
            float LadderFacing = 0f;
            if (Ladder.Definition.IsLadderBottom)
            {
                LadderEnd = new Vector3(0f, Ladder.Definition.LadderHeight, -LadderTopDistance);
                LadderFacing = MathHelper.Pi;
            }

            float LadderAngle = Ladder.GetAngle();
            StartCrossfade(CrossfadeFrames);
            Player.Velocity = Vector3.Zero;
            Player.Position = Ladder.World.Translation + Vector3.Transform(LadderEnd, Matrix.CreateRotationY(LadderAngle));
            Player.OldPosition = Player.Position;
            Player.Facing = MathHelper.WrapAngle(LadderAngle + LadderFacing);
            Camera.Reset(Player.Position, Player.Facing);
        }

        /// <summary>
        /// GetGameObjectEvent: Confirm by the book of a save point.
        /// </summary>
        private bool CheckSavePoint()
        {
            if (!MapSavePoint.IsNear(Player.Position) || !Player.CanOpenMenu)
            {
                return false;
            }

            IsRedMarkShown = true;
            if (!IsConfirmLatched)
            {
                return false;
            }

            StoryEvents.SetSavePoint(MapSavePoint.PointNumber);
            StartStoryEvent(SavePoint.SaveEvent);
            return true;
        }

        /// <summary>
        /// GetGameObjectEvent: Confirm in the time gate, a hundred years on or back.
        /// </summary>
        private bool CheckTimeGate()
        {
            if (!Player.CanOpenMenu || !StoryEvents.HasProgram(TimeGate.TravelEvent) || !TimeGate.IsNear(StoryEvents.Scene, ActiveTownRoom.MapNumber, Player.Position))
            {
                return false;
            }

            IsRedMarkShown = true;
            if (!IsConfirmLatched)
            {
                return false;
            }

            StartStoryEvent(TimeGate.TravelEvent);
            return true;
        }

        /// <summary>
        /// Confirm near someone of the map.
        /// </summary>
        private bool CheckTalk()
        {
            return CheckCedricTalk() || CheckTownTalk();
        }

        /// <summary>
        /// IsEventRun: the event a monster asked for, once the character stands on the ground, alive and able to move.
        /// </summary>
        private bool CheckMonsterEvent()
        {
            if (Monsters.RequestedEvent == ActionMonsters.NoEvent || Player.HP <= 0 || !Player.IsOnGround || Player.Status.Has(ActionCharacterStatus.Immobile))
            {
                return false;
            }

            int Program = Monsters.RequestedEvent;
            Monsters.RequestedEvent = ActionMonsters.NoEvent;
            StartStoryEvent(Program);
            return FloorEventStep == FloorEventSteps.Story;
        }

        /// <summary>
        /// The explanation of Program starts unless its flag tells the party had it. True when it started.
        /// </summary>
        private bool StartGuide(int Program, int GuideFlag)
        {
            if (StoryEvents.GetFlag(GuideFlag) != 0 || !StoryEvents.HasProgram(Program))
            {
                return false;
            }

            StoryEvents.SetFlag(GuideFlag, 1);
            StartStoryEvent(Program);
            return true;
        }

        /// <summary>
        /// The magic sword was charged for the first time.
        /// </summary>
        private bool CheckSwordGuide()
        {
            if (Player.MagicSwordCharges <= 0 || Player.HP <= 0 || !Player.IsOnGround || Player.Status.Has(ActionCharacterStatus.Immobile))
            {
                return false;
            }

            return StartGuide(SwordGuideProgram, SwordGuideFlag);
        }

        /// <summary>
        /// What is explained the first time it happens on a floor: the wheels of the Ridepod, a random stone at hand, and a weapon's new level.
        /// </summary>
        private bool CheckGuides()
        {
            if (!Player.CanOpenMenu || Player.HP <= 0 || Player.IsFormSpent || !Player.IsOnGround)
            {
                return false;
            }

            int CharacterNumber = ActiveMember.Character.Number;
            if (CharacterNumber == ActionCharacter.CharacterRidepod && ActiveMember.Character.MoveType == ActionCharacter.MoveRidepodBike
                && StartGuide(WheelGuideProgram, WheelGuideFlag))
            {
                return true;
            }

            if ((CharacterNumber == ActionCharacter.CharacterMax || CharacterNumber == ActionCharacter.CharacterMonica) && StoryEvents.GetFlag(StoneGuideFlag) == 0
                && StoryEvents.HasProgram(StoneGuideProgram) && Monsters.RandomStones.Search(Player.Position, ActionRandomStones.LiftRadius) != null)
            {
                if (IsConfirmLatched)
                {
                    StartStoryEvent(StoneGuideProgram);
                    return true;
                }

                IsRedMarkShown = true;
            }

            return LevelUpInfo.Phase != ActionLevelUpInfo.Phases.None && StartGuide(LevelGuideProgram, LevelGuideFlag);
        }

        /// <summary>
        /// CheckMapEvent for the boss room's doors: their programs start when the character walks into their boxes, or presses a button in them.
        /// </summary>
        private bool CheckStoryBox()
        {
            GridPlacedEvent TouchedBox = null;
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                if (ActiveEvent.IsShown && (ActiveTownRoom == null || ActiveTownRoom.HasOpenBox(ActiveEvent.Definition, StoryEvents))
                    && StoryEvents.HasProgram(ActiveEvent.EventNumber) && ActiveEvent.Contains(Player.Position))
                {
                    TouchedBox = ActiveEvent;
                }
            }

            if (TouchedBox == null)
            {
                StoryBox = null;
                return false;
            }

            if (!Player.CanOpenMenu || Player.HP <= 0)
            {
                return false;
            }

            int Button = GetEventButton();
            if ((StoryBox == TouchedBox && Button == StoryEventPlayer.ButtonTouch) || !TouchedBox.IsStartedBy(Button))
            {
                IsRedMarkShown = TouchedBox.Definition.IsMarked;
                return false;
            }

            StoryBox = TouchedBox;
            StoryEvents.SetEventBox(TouchedBox, Button);
            StartStoryEvent(TouchedBox.EventNumber);
            return true;
        }

        /// <summary>
        /// CheckMapEvent's button this tick: the item button, else Confirm, else none (the player only stands there).
        /// </summary>
        private int GetEventButton()
        {
            if (IsSquareLatched)
            {
                return StoryEventPlayer.ButtonItem;
            }

            if (IsConfirmLatched)
            {
                return StoryEventPlayer.ButtonConfirm;
            }

            return StoryEventPlayer.ButtonTouch;
        }

        /// <summary>
        /// CheckMapEvent on a made floor whose gates and doors are its script's: the red mark in the nearest box, whose program Confirm or Square starts.
        /// </summary>
        private bool CheckFloorBox()
        {
            GridPlacedEvent TouchedBox = null;
            float NearestDistance = 0f;
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                float BoxDistance = Vector3.Distance(ActiveEvent.World.Translation, Player.Position);
                if (StoryEvents.HasProgram(ActiveEvent.EventNumber) && (TouchedBox == null || BoxDistance < NearestDistance) && ActiveEvent.Contains(Player.Position))
                {
                    TouchedBox = ActiveEvent;
                    NearestDistance = BoxDistance;
                }
            }

            if (TouchedBox == null || !Player.CanOpenMenu || Player.HP <= 0)
            {
                return false;
            }

            int Button = GetEventButton();
            if (Button == StoryEventPlayer.ButtonTouch || !TouchedBox.IsStartedBy(Button))
            {
                IsRedMarkShown = TouchedBox.Definition.IsMarked;
                return false;
            }

            StoryEvents.SetEventBox(TouchedBox, Button);
            StartStoryEvent(TouchedBox.EventNumber);
            return true;
        }

        /// <summary>
        /// The geostones are numbered by a hundred to a dungeon, then their floor.
        /// </summary>
        private int GetGeostoneNumber()
        {
            return (Dungeon.Number - 1) * GeostonesPerDungeon + FloorNumber;
        }

        public ActionGeoStone GetGeoStone()
        {
            return GeoStone;
        }

        public void TakeGeostone()
        {
            ListGeostone.Add(GetGeostoneNumber());
        }

        /// <summary>
        /// CheckEventFieldStart's geostone: Confirm near it starts program 1130.
        /// </summary>
        private bool CheckGeoStone()
        {
            if (!GeoStone.CheckEvent(Player.Position) || !Player.CanOpenMenu || Player.HP <= 0 || Player.IsFormSpent)
            {
                return false;
            }

            if (!IsConfirmLatched)
            {
                IsRedMarkShown = true;
                return false;
            }

            StartStoryEvent(GeostoneProgram);
            return true;
        }

        /// <summary>
        /// Shows the scene editor's scene in place of the one the program just started, when there is one: the program holds until it is over.
        /// </summary>
        private void StartEditedStory()
        {
            if (!StoryEvents.IsRunning || !StoryEvents.TakeSceneStart())
            {
                return;
            }

            string ScenePath = StoryScene.FindScene(StoryEvents.GetScriptName(), StoryEvents.SceneNumber);
            if (ScenePath.Length == 0)
            {
                return;
            }

            EditedSeat = ActiveSeat;
            string SceneWarning = EditedStory.Start(ScenePath, GraphicsDevice, Content);
            if (SceneWarning.Length > 0)
            {
                ListLoadError.Add(SceneWarning);
                return;
            }

            StoryEvents.Scene.ListEditedCharacter = EditedStory.ListLentCharacter;
            Sounds.ClearRequests();
        }

        /// <summary>
        /// One tick of the scene editor's scene. Once it is over, or skipped, the program goes on after its own.
        /// </summary>
        private void StepEditedStory()
        {
            StoryEventPad Pad = StoryEvents.Pad;
            int AnswerStep = 0;
            if (Pad.IsUpPressed)
            {
                AnswerStep = -1;
            }
            else if (Pad.IsDownPressed)
            {
                AnswerStep = 1;
            }

            EditedStory.Update(TickSeconds, Pad.IsConfirmPressed, AnswerStep);
            if (EditedStory.IsFinished || Pad.IsStartPressed)
            {
                LeaveSceneLeader();
                EditedStory.End();
                StoryEvents.Scene.ListEditedCharacter = null;
                StoryEvents.Scene.DicEditedCharacter.Clear();
                StoryEvents.Scene.DicEditedHandle.Clear();
                StoryEvents.PassScene();
            }

            Pad.Clear();
        }

        /// <summary>
        /// The party goes on from where the scene leaves its leader.
        /// </summary>
        private void LeaveSceneLeader()
        {
            string LeaderName = MaxSceneName;
            if (Player.Character.Number == ActionCharacter.CharacterMonica)
            {
                LeaderName = MonicaSceneName;
            }

            StoryEventCharacter SceneLeader = EditedStory.FindCharacter(LeaderName);
            StoryEventObject ScriptLeader = StoryEvents.Scene.GetCharacter(StoryEventScene.PartyCharacter);
            if (SceneLeader != null && ScriptLeader != null)
            {
                ScriptLeader.SetPosition(SceneLeader.GetPosition());
                ScriptLeader.SetRotation(SceneLeader.GetRotation());
            }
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
                return Camera.ActiveFarPlane;
            }
        }

        CinematicWorldCharacter ICinematicWorld.GetCharacter(string CharacterName)
        {
            return EditedStory.LendCharacter(CharacterName);
        }

        /// <summary>
        /// The map under an edited scene, seen by the scene's camera.
        /// </summary>
        void ICinematicWorld.Draw(CustomSpriteBatch g, Matrix View, Matrix Projection, List<CinematicWorldCharacter> ListLentCharacter)
        {
            Camera.ShowScene(View, Projection);
            EditedStory.PlaceCharacters(ListLentCharacter);
            RenderTarget2D OwnScreenTarget = ActiveScreenTarget;
            ActiveScreenTarget = GetBoundTarget();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            DrawScreen(g);
            g.End();
            ActiveScreenTarget = OwnScreenTarget;
        }

        /// <summary>
        /// The target the water, the blur and the sun read the picture from: a scene that blurs or colours its stage draws it in one of its own.
        /// </summary>
        private RenderTarget2D GetBoundTarget()
        {
            RenderTargetBinding[] ArrayBinding = GraphicsDevice.GetRenderTargets();
            if (ActiveScreenTarget == null || ArrayBinding.Length == 0)
            {
                return ActiveScreenTarget;
            }

            RenderTarget2D BoundTarget = ArrayBinding[0].RenderTarget as RenderTarget2D;
            if (BoundTarget == null)
            {
                return ActiveScreenTarget;
            }

            return BoundTarget;
        }

        /// <summary>
        /// The character an edited scene names by its pack, or Max or Monica in the clothes they wear, with the packs of motions named after it.
        /// </summary>
        StoryEventCharacter IStorySceneWorld.CreateSceneCharacter(string WorldName)
        {
            List<string> ListPackPath = new List<string>(WorldName.Split(new string[] { StorySceneCharacter.PackSeparator }, StringSplitOptions.None));
            string FirstName = ListPackPath[0];
            ListPackPath.RemoveAt(0);
            if (FirstName == MaxSceneName)
            {
                return LoadEventCostume(ActionCharacter.CharacterMax, ListPackPath);
            }

            if (FirstName == MonicaSceneName)
            {
                return LoadEventCostume(ActionCharacter.CharacterMonica, ListPackPath);
            }

            if (!StoryEventPack.IsOnDisc(FirstName))
            {
                return null;
            }

            if (ListPackPath.Count > 0)
            {
                return LoadEventCharacterMotions(FirstName, ListPackPath[0]);
            }

            return LoadEventCharacter(FirstName);
        }

        StoryScenePart IStorySceneWorld.CreateScenePart(string WorldName)
        {
            if (WorldName.StartsWith(StoryScenePart.LampNameStart, StringComparison.Ordinal))
            {
                GridMapPointLight MapLamp = Floor.Map.GetPointLight(WorldName.Substring(StoryScenePart.LampNameStart.Length));
                if (MapLamp == null)
                {
                    return null;
                }

                return new StoryScenePart(new StoryEventPointLight(MapLamp), null);
            }

            string[] ArrayName = WorldName.Substring(StoryScenePart.NameStart.Length).Split(StoryScenePart.PieceSeparator);
            GridRoomPart RoomPart = Floor.GetRoomPart(ArrayName[0]);
            if (RoomPart == null)
            {
                return null;
            }

            if (ArrayName.Length == 1)
            {
                return new StoryScenePart(new StoryEventPart(Floor, RoomPart), null);
            }

            GridRoomPiece RoomPiece = RoomPart.GetPiece(ArrayName[1]);
            if (RoomPiece == null)
            {
                return null;
            }

            return new StoryScenePart(new StoryEventPiece(Floor, RoomPiece), RoomPart);
        }

        ActionEffect IStorySceneWorld.CreateSceneEffect(string EffectName, StoryEventObject Holder, int HandleNumber, StoryEventObject Target)
        {
            ActionPartyMember MaxMember = GetPartyMember(ActionCharacter.CharacterMax);
            if (MaxMember == null)
            {
                return null;
            }

            int HolderNumber = -1;
            if (Holder != null)
            {
                HolderNumber = AddEditedNumber(Holder);
                StoryEvents.Scene.DicEditedHandle[HandleNumber] = Holder;
            }

            ActionEffect NewEffect = Effects.Create(EffectName, MaxMember.Character, HolderNumber, false);
            if (NewEffect != null && Target != null)
            {
                NewEffect.TargetId = AddEditedNumber(Target);
            }

            return NewEffect;
        }

        /// <summary>
        /// The number the effects know somebody of an edited scene by, past those of the scripts.
        /// </summary>
        private int AddEditedNumber(StoryEventObject EditedObject)
        {
            Dictionary<int, StoryEventObject> DicEditedCharacter = StoryEvents.Scene.DicEditedCharacter;
            foreach (KeyValuePair<int, StoryEventObject> ActiveObject in DicEditedCharacter)
            {
                if (ActiveObject.Value == EditedObject)
                {
                    return ActiveObject.Key;
                }
            }

            int NewNumber = FirstEditedNumber + DicEditedCharacter.Count;
            DicEditedCharacter.Add(NewNumber, EditedObject);
            return NewNumber;
        }

        void IStorySceneWorld.ClearSceneEffects()
        {
            Effects.Clear();
        }

        void IStorySceneWorld.DeleteSceneEffect(ActionEffect DeletedEffect)
        {
            Effects.Delete(DeletedEffect);
        }

        void IStorySceneWorld.ShowWaves(Vector3 Wave)
        {
            StoryEvents.Raster.Show(Wave.X, Wave.Y, Wave.Z);
        }

        void IStorySceneWorld.ShowMapPoint(string PartName, string PointName, bool IsShown)
        {
            Floor.ShowEvent(PartName, PointName, IsShown);
        }

        void IStorySceneWorld.SetSceneRain(bool IsFalling, StoryEventObject RainedObject)
        {
            int RainedNumber = StoryEventRain.NoCharacter;
            if (RainedObject != null)
            {
                RainedNumber = AddEditedNumber(RainedObject);
            }

            StoryEvents.Scene.Rain.SetCharacter(RainedNumber);
            StoryEvents.Scene.Rain.SetFalling(IsFalling, Camera.Position, Camera.Target);
        }

        void IStorySceneWorld.StepSceneRain()
        {
            StoryEvents.Scene.StepRain(Camera.Position, Camera.Target);
        }

        void IStorySceneWorld.ShowMonsters(bool AreShown)
        {
            StoryEvents.ShowMonsters(AreShown);
        }

        void IStorySceneWorld.DissolvePicture(int TickCount)
        {
            StartCrossfade(TickCount);
        }

        /// <summary>
        /// The picture of the game, or the one of an edited scene, which draws the game's under its own.
        /// </summary>
        private void DrawView(CustomSpriteBatch g)
        {
            if (EditedStory.IsPlaying)
            {
                EditedStory.Draw(g);
            }
            else
            {
                DrawScreen(g);
            }
        }

        /// <summary>
        /// EdEventLoop: the story event's ticks; the rest of the floor stands still but for its moving frames, its effects and its sounds.
        /// </summary>
        private void UpdateStoryEvent(GameTime gameTime)
        {
            if (IsStationChoiceOpen)
            {
                UpdateEventStationChoice();
                return;
            }

            StoryEventPad Pad = StoryEvents.Pad;
            Pad.IsConfirmPressed |= ActivePad.InputConfirmPressed();
            Pad.IsCancelPressed |= ActivePad.InputCancelPressed();
            Pad.IsSquarePressed |= ActivePad.InputCommand2Pressed();
            Pad.IsStartPressed |= ActivePad.InputSkipPressed() || ActivePad.KeyPressed(Keys.Enter);
            Pad.IsSelectPressed |= ActivePad.KeyPressed(VillageEditKey);
            Pad.IsUpPressed |= ActivePad.InputUpPressed();
            Pad.IsDownPressed |= ActivePad.InputDownPressed();
            Pad.IsLeftPressed |= ActivePad.InputLeftPressed();
            Pad.IsRightPressed |= ActivePad.InputRightPressed();
            if (EditedStory.IsPlaying)
            {
                EditedStory.ReadButtons();
            }

            StoryEventSpheda Spheda = StoryEvents.Scene.Spheda;
            if (Spheda.IsMapShown && ActivePad.KeyPressed(Keys.Tab))
            {
                Spheda.MapMode = ActionMiniMap.GetNextMode(Spheda.MapMode);
            }

            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds && FloorEventStep == FloorEventSteps.Story)
            {
                TickTimeLeft -= TickSeconds;
                if (EditedStory.IsPlaying)
                {
                    StepEditedStory();
                }
                else
                {
                    ReadEventStick();
                    StoryEvents.Step();
                    StartEditedStory();
                }

                if (StoryEvents.IsRunning)
                {
                    Camera.ShowEvent(StoryEvents.Scene.GetCameraPosition(), StoryEvents.Scene.GetCameraReference(), StoryEvents.Scene.ProjectionScale);
                }

                StepStillFloor();
                if (PendingFloor != NoFloor || PendingTownRoom != null)
                {
                    LeaveStoryFloor();
                    return;
                }

                if (!StoryEvents.IsRunning)
                {
                    EndStoryEvent();
                }

                if (IsStationChoiceOpen || FloorMap.IsOpen)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// What moves on by itself while an event holds a player, unless the other one walks: the floor's own ticks move it then.
        /// </summary>
        private void StepStillFloor()
        {
            if (!IsOtherWalking() || GetOtherSeat(ActiveSeat).Place != ActiveSeat.Place)
            {
                StepPlace();
            }

            if (IsOtherWalking())
            {
                return;
            }

            GeoStone.Step(Sounds);
            StepSharedMap();
            Music.StepFadeOut();
            StepFloorEventEffects();
        }

        /// <summary>
        /// In a town a player goes on while the other one talks, buys or reads its menus.
        /// </summary>
        private bool IsOtherWalking()
        {
            return ActiveTownRoom != null && ListSeat.Count == SeatCount && !GetOtherSeat(ActiveSeat).IsBusy;
        }

        /// <summary>
        /// The stick of an event, which the arrows push, and the map of a shot of Spheda: Tab gives it another size, I, J, K and L pull it.
        /// </summary>
        private void ReadEventStick()
        {
            ReadStick();
            StoryEvents.Pad.PushStick(PlayerInput.StickX, PlayerInput.StickY);
            StoryEventSpheda Spheda = StoryEvents.Scene.Spheda;
            if (Spheda.IsMapShown)
            {
                Spheda.PullMap(GetKeyWay(Keys.J, Keys.L), GetKeyWay(Keys.I, Keys.K), Floor.CellWidth);
            }
        }

        private float GetKeyWay(Keys BackKey, Keys ForwardKey)
        {
            float Way = 0f;
            if (ActivePad.KeyHold(BackKey))
            {
                Way -= 1f;
            }

            if (ActivePad.KeyHold(ForwardKey))
            {
                Way += 1f;
            }

            return Way;
        }

        /// <summary>
        /// The floor goes on: its camera is where the event left it to follow the character, or where it was before.
        /// </summary>
        private void EndStoryEvent()
        {
            FloorEventStep = FloorEventSteps.None;
            StoryEvents.IsSaveLoaded = false;
            Camera.SetProjection(GridFloorCamera.ProjectionScale);
            ResetCameraRange();
            PutSphedaWalls();
            Player.LeaveWalls(Floor.Collision);
            if (StoryEvents.HasFollowCamera)
            {
                Vector3 SavedOffset = SavedCameraPosition - SavedCameraTarget;
                float FollowDistance = StoryEvents.FollowDistance;
                if (FollowDistance == 0f)
                {
                    FollowDistance = MathHelper.Clamp(new Vector2(SavedOffset.X, SavedOffset.Z).Length(), Camera.MinimumDistance, Camera.MaximumDistance);
                }

                float FollowHeight = StoryEvents.FollowHeight;
                if (StoryEvents.IsFollowHeightKept)
                {
                    FollowHeight = SavedOffset.Y;
                }

                Camera.SetFollow(Player.Position, StoryEvents.FollowAngle, FollowHeight, FollowDistance);
            }
            else
            {
                Camera.Restore(SavedCameraPosition, SavedCameraTarget);
                Camera.Height = SavedCameraHeight;
            }

            Player.ResetAction();
            StatusBoard.SetStatusBar(Tour == null, EventStatusBarSpeed);
            Music.ResetBattle();
            ClearLatches();
            GridPlacedEvent OpenedDoorBox = PendingDoorBox;
            PendingDoorBox = null;
            if (OpenedDoorBox != null)
            {
                if (!StoryEvents.IsDoorKeptShut)
                {
                    OpenHouseDoor(OpenedDoorBox, StoryEvents.IsDoorClosed);
                }

                return;
            }

            if (StoryEvents.IsExitAsked)
            {
                StoryEvents.IsExitAsked = false;
                if (IsExtra())
                {
                    ReturnToTitle();
                    return;
                }

                if (PalmBrinksRoom.IsChapterDue(StoryEvents))
                {
                    StartLastChapter();
                    return;
                }

                LeaveDungeon();
            }
            else if (IsShopWalkDue)
            {
                IsShopWalkDue = false;
                StartStoryEvent(TownRoom.ShopWalkEvent);
            }
            else if (IsVillageEditDue)
            {
                StartVillageEdit();
            }
            else if (IsRaceDue)
            {
                OpenFishRace();
            }
            else if (IsTrainBattleDue)
            {
                OpenTrainBattle();
            }
        }

        private void OpenTrainBattle()
        {
            IsTrainBattleDue = false;
            ShootingGamePad.ClearPresses();
            ShootingGameView.Reset();
            Music.PlayMusic(TrainBattleContent.MusicNumber);
            ShootingGame = new TrainBattle(StoryEvents.Scene, StoryEvents.GetMessage(StoryEventPlayer.SystemMessageIndex), GetSystemMessage(TrainBattle.HelpMessage),
                Camera, Floor.Collision, Floor.CameraCollision, Sounds, Effects, GetPartyMember(ActionCharacter.CharacterMax).Character, GameRandom);
            FloorEventStep = FloorEventSteps.TrainBattle;
            TickTimeLeft = 0;
        }

        private void UpdateTrainBattle(GameTime gameTime)
        {
            ShootingGamePad.IsConfirmPressed |= ActivePad.InputConfirmPressed();
            ShootingGamePad.IsCancelPressed |= ActivePad.InputCancelPressed();
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds && ShootingGame.GetEndEvent() == TrainBattle.NoEvent)
            {
                TickTimeLeft -= TickSeconds;
                ReadStick();
                ShootingGamePad.SetStick(PlayerInput.StickX, PlayerInput.StickY);
                ShootingGamePad.CameraTurn = GetCameraTurn();
                ShootingGamePad.IsR1Held = ActivePad.InputRButtonHold();
                ShootingGame.Step(ShootingGamePad);
                ShootingGamePad.ClearPresses();
                ShootingGameView.Step(ShootingGame);
                StoryEvents.Scene.Fade.Step();
                StepMap();
                StepFloorEventEffects();
            }

            PlaySoundRequests();
            int EndEvent = ShootingGame.GetEndEvent();
            if (EndEvent != TrainBattle.NoEvent)
            {
                ShootingGame.End();
                ShootingGame = null;
                Music.StopMusic();
                StopEventSounds();

                // The event starts at once, before the tunnel shows again.
                StartStoryEvent(EndEvent);
                TickTimeLeft = TickSeconds;
                UpdateStoryEvent(gameTime);
            }
        }

        private void DrawTrainBattle(CustomSpriteBatch g)
        {
            ShootingGameView.Draw(g, ShootingGame);
            StoryEvents.DrawMessages(g, Camera.View, Camera.Projection);
            StoryEvents.DrawFade(g);
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

            // At the top: the buggy's gauge is at the bottom.
            TextHelper.DrawText(g, "Arrows walk, C + X near the bomb takes it, X throws it, Q/E camera.", new Vector2(10, 2), Color.White);
        }

        /// <summary>
        /// The characters of a story event, those of the train's shooting game and those who stay in the map are drawn.
        /// </summary>
        private bool AreSceneCharactersDrawn()
        {
            return FloorEventStep == FloorEventSteps.Story || FloorEventStep == FloorEventSteps.TrainBattle || StoryEvents.AreCharactersStaying();
        }

        private void OpenFishRace()
        {
            IsRaceDue = false;
            DarkCloud2RaceEntry Entry = StoryEvents.Fishing.RaceEntry;
            FishRace = new DarkCloud2FishRace(Entry, ItemTable, Rivals, GameRandom, Floor, RoomWater, StoryEvents.Scene.Fade, StoryEvents.GetMessage(0),
                RaceLines, Sounds, ListLoadError);
            FloorEventStep = FloorEventSteps.FishRace;
            TickTimeLeft = 0;
            Camera.ShowEvent(FishRace.CameraPosition, FishRace.CameraTarget, GridFloorCamera.ProjectionScale);
        }

        private void UpdateFishRace(GameTime gameTime)
        {
            TickTimeLeft = Math.Min(TickTimeLeft + gameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds && FishRace.Mode != DarkCloud2FishRace.Modes.End)
            {
                TickTimeLeft -= TickSeconds;
                FishRace.Step();
                StoryEvents.GetMessage(0).Step();
                StepMap();
                Music.StepFadeOut();
                Camera.ShowEvent(FishRace.CameraPosition, FishRace.CameraTarget, GridFloorCamera.ProjectionScale);
                StepFloorEventEffects();
            }

            PlaySoundRequests();
            if (FishRace.Mode == DarkCloud2FishRace.Modes.End)
            {
                if (!FishRace.IsFree)
                {
                    StoryEvents.Fishing.RaceEntry.SetRanking(FishRace.ListFish[FishRace.Hero].Place, StoryEvents);
                }

                FishRace = null;

                // The event starts at once: a picture of the pool would show between the race's fade and the event's own.
                StartStoryEvent(StoryEvents.Fishing.GetRaceEndEvent());
                TickTimeLeft = TickSeconds;
                UpdateStoryEvent(gameTime);
            }
        }

        /// <summary>
        /// After the end of the seventh chapter and its save, the last one starts in Palm Brinks as if that save was loaded.
        /// </summary>
        private void StartLastChapter()
        {
            StoryEvents.IsSaveLoaded = true;
            ActiveTownRoom = TownRoom.GetRoom(TownRoom.TownMap);
            EntryProgram = TownRoom.WalkInEvent;
            GoToPlace();
        }

        /// <summary>
        /// The floor or the map of the town the event asked for.
        /// </summary>
        private void LeaveStoryFloor()
        {
            Camera.SetProjection(GridFloorCamera.ProjectionScale);
            StatusBoard.SetStatusBar(Tour == null, EventStatusBarSpeed);
            if (PendingTownRoom != null)
            {
                IsPlaceKept = true;
                GoToTownRoom(PendingTownRoom, PendingProgram);
                IsPlaceKept = false;
                return;
            }

            if (PendingDungeon != Dungeon)
            {
                SetDungeon(PendingDungeon);
            }

            if (IsFloorMapDue)
            {
                IsFloorMapDue = false;
                BurnVillage();
                ActiveTownRoom = null;
                FloorNumber = PendingFloor;
                OpenFloorMap(Dungeon, FloorNumber, true);
                return;
            }

            GoToFloor(PendingFloor, PendingProgram);
        }

        public GridFloor GetFloor()
        {
            return Floor;
        }

        public int GetFloorNumber()
        {
            return FloorNumber;
        }

        public int GetNextFloorNumber()
        {
            if (!FloorTask.HasVisitedFloor())
            {
                return FloorNumber;
            }

            return FloorNumber + 1;
        }

        public ActionCharacter GetPlayer()
        {
            return Player;
        }

        public StoryEventObject CreatePartyCharacter()
        {
            return new StoryEventPartyCharacter(Player, ActiveMember.Model);
        }

        public StoryEventCharacter LoadEventCharacter(string PackPath)
        {
            StoryEventPack Pack = new StoryEventPack();
            Pack.Read(PackPath, ListLoadError);
            string ModelPath = PackPath + BrightSky2Content.PackSeparator + Pack.ModelName;
            bool IsOnlyShadow = Pack.ShadowModelName != string.Empty && !File.Exists(BrightSky2Content.ModelsPath + ModelPath + BrightSky2Content.ModelExtension);
            string DrawnModelPath = ModelPath;
            if (IsOnlyShadow)
            {
                DrawnModelPath = BrightSky2Content.GetPackShadowPath(ModelPath, Pack.ShadowModelName);
            }

            CharacterModel Model = GetMonsterModel(DrawnModelPath);
            if (Model == null)
            {
                return null;
            }

            StoryEventCharacter NewCharacter = CreateEventCharacter(Pack, Model, GetShadow(Model, ModelPath, Pack.ShadowModelName));
            NewCharacter.SetModelShown(!IsOnlyShadow);
            return NewCharacter;
        }

        public StoryEventCharacter LoadEventCharacterMotions(string PackPath, string MotionPackPath)
        {
            StoryEventPack Pack = new StoryEventPack();
            Pack.Read(PackPath, ListLoadError);
            Pack.Read(MotionPackPath, ListLoadError);
            CharacterModel Model = GetMonsterModel(MotionPackPath + BrightSky2Content.PackSeparator + Pack.ModelName);
            if (Model == null)
            {
                return null;
            }

            return CreateEventCharacter(Pack, Model, GetShadow(Model, PackPath + BrightSky2Content.PackSeparator + Pack.ModelName, Pack.ShadowModelName));
        }

        /// <summary>
        /// Max's or Monica's own motions, then the event's, in the clothes they wear with the faces of these.
        /// </summary>
        public StoryEventCharacter LoadEventCostume(int CharacterNumber, List<string> ListPackPath)
        {
            ActionPartyMember Member = GetPartyMember(CharacterNumber);
            if (Member == null)
            {
                return null;
            }

            bool IsPrincess = CharacterNumber == ActionCharacter.CharacterMonica && IsInCastle();
            List<CostumePiece> ListPiece = GetCostumePieces(Member, IsPrincess);
            string ClothesPath = GetClothesPath(Member);
            if (IsPrincess && !AreMonicaClothesChosen)
            {
                ClothesPath = BrightSky2Content.GetClothesPath(BrightSky2Content.PrincessClothesName);
            }

            List<string> ListSortedPath = SortMotionPacks(ListPackPath);
            CharacterModel Model;
            if (ListSortedPath.Count == 0)
            {
                Model = GetDressedModel(BrightSky2Content.GetPlainCostumeModelPath(CharacterNumber, IsPrincess), ListPiece);
            }
            else
            {
                Model = GetCostumeModel(ListSortedPath, BrightSky2Content.GetEventCostumeModelEnd(CharacterNumber, IsPrincess), Member.SceneCharacter.ListMotion.Count,
                    ListPiece);
            }

            if (Model == null)
            {
                return null;
            }

            StoryEventPack Pack = new StoryEventPack();
            Pack.AddCharacter(Member.SceneCharacter, BrightSky2Content.GetEventMotionCount(CharacterNumber));
            Pack.ReadTextureAnimations(ClothesPath);
            foreach (string PackPath in ListSortedPath)
            {
                Pack.Read(PackPath, ListLoadError);
            }

            StoryEventCharacter Costume = CreateEventCharacter(Pack, Model, GetShadow(Model, Member.SceneCharacter.ModelPath, Member.SceneCharacter.ShadowModelName));
            Costume.SetSoundBank(Member.Character.SoundBank);
            Costume.SetFootSound(Floor.Map.DefaultFootSound);
            Costume.SetMotion(Member.SceneCharacter.ListMotionName[0], ActionMotion.Restart, StoryEventObject.OwnStep);
            return Costume;
        }

        /// <summary>
        /// The packs of motions in the order the game looks a motion up, without the ones another took the place of.
        /// </summary>
        private static List<string> SortMotionPacks(List<string> ListPackPath)
        {
            List<string> ListSortedPath = new List<string>();
            List<int> ListPlace = new List<int>();
            foreach (string PackPath in ListPackPath)
            {
                int Place = StoryEventPack.ReadMotionPlace(PackPath);
                int Index = ListPlace.BinarySearch(Place);
                if (Index >= 0)
                {
                    ListSortedPath[Index] = PackPath;
                }
                else
                {
                    ListPlace.Insert(~Index, Place);
                    ListSortedPath.Insert(~Index, PackPath);
                }
            }

            return ListSortedPath;
        }

        /// <summary>
        /// A costume's model: the export of its first pack of motions, with the ones of the others, each after the FirstAddedMotion motions of the
        /// character's own, wearing the pieces of ListPiece.
        /// </summary>
        private CharacterModel GetCostumeModel(List<string> ListPackPath, string ModelEnd, int FirstAddedMotion, List<CostumePiece> ListPiece)
        {
            if (ListPackPath.Count == 1)
            {
                return GetDressedModel(ListPackPath[0] + ModelEnd, ListPiece);
            }

            string ModelName = string.Join(" ", ListPackPath) + GetCostumeKey(ListPiece);
            CharacterModel Model;
            if (DicMonsterModelByPath.TryGetValue(ModelName, out Model))
            {
                return Model;
            }

            List<string> ListModelPath = new List<string>();
            foreach (string PackPath in ListPackPath)
            {
                string ModelPath = BrightSky2Content.ModelsPath + PackPath + ModelEnd + BrightSky2Content.ModelExtension;
                if (CheckFile(ModelPath))
                {
                    ListModelPath.Add(ModelPath);
                }
            }

            Model = null;
            if (ListModelPath.Count == ListPackPath.Count)
            {
                string FirstPath = ListModelPath[0];
                ListModelPath.RemoveAt(0);
                Model = new CharacterModel(GraphicsDevice, Content, FirstPath, ListModelPath, FirstAddedMotion, ListPiece);
            }

            DicMonsterModelByPath.Add(ModelName, Model);
            return Model;
        }

        private StoryEventCharacter CreateEventCharacter(StoryEventPack Pack, CharacterModel Model, ActionShadow Shadow)
        {
            Dictionary<string, MonsterPicture> DicPictureByName = new Dictionary<string, MonsterPicture>();
            foreach (string ActiveFolder in Pack.ListPictureFolder)
            {
                string FolderPath = BrightSky2Content.TexturesPath + ActiveFolder;
                if (!Directory.Exists(FolderPath))
                {
                    AddLoadError("Missing " + FolderPath);
                    continue;
                }

                foreach (string PicturePath in Directory.GetFiles(FolderPath, "*" + BrightSky2Content.PictureExtension))
                {
                    DicPictureByName[Path.GetFileNameWithoutExtension(PicturePath)] = MonsterPicture.Load(GraphicsDevice, PicturePath);
                }
            }

            return new StoryEventCharacter(GraphicsDevice, Pack, Model, Shadow, DicPictureByName, Monsters.BaseSoundBank, Monsters.BattleSoundBank);
        }

        public Texture2D LoadEventPicture(string PictureName)
        {
            Texture2D Picture;
            if (!DicEventPictureByName.TryGetValue(PictureName, out Picture))
            {
                Picture = BrightSky2Interface.LoadSheet(GraphicsDevice, BrightSky2Content.GetTexturePath(BrightSky2Content.EventTextureFolder, PictureName),
                    ListLoadError);
                DicEventPictureByName.Add(PictureName, Picture);
            }

            return Picture;
        }

        public MonsterScript LoadEventScript(string ScriptName)
        {
            if (Tour != null)
            {
                return GetMonsterScript(Dungeon.TourScriptPath);
            }

            GridDungeon ScriptDungeon = GridDungeon.GetScriptDungeon(ScriptName);
            if (ScriptDungeon != null)
            {
                return GetMonsterScript(ScriptDungeon.StoryScriptPath);
            }

            string ScriptPath = BossRoom.GetScriptPath(ScriptName);
            if (ScriptPath == string.Empty)
            {
                ScriptPath = TownRoom.GetScriptPath(ScriptName);
            }

            return GetMonsterScript(ScriptPath);
        }

        public void StartEventCrossfade(int TickCount)
        {
            StartCrossfade(TickCount);
        }

        public string GetSystemMessage(int MessageNumber)
        {
            return EventMessages.GetText(MessageNumber);
        }

        public string GetSystemName(int NameNumber)
        {
            string Text = CommandWindow.GetSystemText(NameNumber);
            if (Text == string.Empty)
            {
                return EventMessages.GetText(NameNumber);
            }

            return Text;
        }

        public string GetEventMessage(int MessageNumber)
        {
            string Text = DungeonMessages.GetText(MessageNumber);
            if (Text == string.Empty)
            {
                return EventMessages.GetText(MessageNumber);
            }

            if (DungeonMessages.IsNotice(MessageNumber))
            {
                return StoryEventMessage.NoticeMark + Text;
            }

            return Text;
        }

        public void AddEventError(string LoadError)
        {
            AddLoadError(LoadError);
        }

        public void SetMainUnit(int CharacterNumber)
        {
            Effects.Clear();
            ChangePartner(CharacterNumber);
        }

        public void PlaceEventMonster(int MonsterNumber, Vector3 Position, float Facing)
        {
            LoadEventMonster(MonsterNumber);
            Monsters.Create(MonsterNumber, Position, Facing);
            if (ActiveBossRoom != null && StoryEvents.HasProgram(BossRoom.ClearProgram))
            {
                FloorTask.IsBattleClear = false;
            }
        }

        public void LoadEventMonster(int MonsterNumber)
        {
            foreach (ActionMonsterBase ActiveBase in Monsters.ListBase)
            {
                if (ActiveBase.Definition.Number == MonsterNumber)
                {
                    return;
                }
            }

            Monster Definition = GetMonsterDefinition(MonsterNumber);
            if (Definition == null)
            {
                return;
            }

            MonsterScript Script = GetMonsterScript(Definition.ScriptPath);
            CharacterModel Model = GetMonsterModel(Definition.ModelPath);
            if (Script == null || Model == null)
            {
                return;
            }

            LoadEffects(Definition.ListEffect);
            Monsters.ListBase.Add(new ActionMonsterBase(Definition, Script, Model));
        }

        public void RemoveEventMonsters()
        {
            Monsters.Clear();
            Monsters.GunShots.Clear();
        }

        public void ResetEventTimer()
        {
            Monsters.BattleTimer = 0;
        }

        public int CreateEventEffect(string EffectName, int UserId, bool IsSlotUsed)
        {
            ActionPartyMember MaxMember = GetPartyMember(ActionCharacter.CharacterMax);
            if (MaxMember == null)
            {
                return -1;
            }

            ActionEffect NewEffect = Effects.Create(EffectName, MaxMember.Character, UserId, IsSlotUsed);
            if (NewEffect == null)
            {
                return -1;
            }

            return NewEffect.Slot;
        }

        public int GetLeftMapNumber()
        {
            return LeftMapNumber;
        }

        public void StopEventSounds()
        {
            if (SoundPlayer != null)
            {
                SoundPlayer.StopAll();
            }
        }

        public void CaptureEventSepia(StoryEventSepia Sepia)
        {
            if (CrossfadeTarget != null)
            {
                Sepia.Capture(GraphicsDevice, CrossfadeTarget);
            }
        }

        public void SetEventStatusBar(bool IsShown, float Speed)
        {
            StatusBoard.SetStatusBar(IsShown, Speed);
        }

        public void GoToEventFloor(int NewFloorNumber, int Program)
        {
            PendingFloor = NewFloorNumber;
            PendingDungeon = Dungeon;
            PendingProgram = Program;
            if (Program == NoProgram)
            {
                PendingProgram = FloorStartProgram;
            }
        }

        /// <summary>
        /// Leaves for a floor of another dungeon, or of the one the party is in.
        /// </summary>
        public void GoToEventDungeon(GridDungeon NewDungeon, int NewFloorNumber, int Program)
        {
            GoToEventFloor(NewFloorNumber, Program);
            PendingDungeon = NewDungeon;
        }

        public TownRoom GetOtherTownRoom(string RoomName)
        {
            if (ActiveTownRoom != null && ActiveTownRoom.Name == RoomName)
            {
                return null;
            }

            return TownRoom.GetRoom(RoomName);
        }

        public bool IsFloorMap(string MapName)
        {
            return Dungeon.HasFloorMap(MapName);
        }

        public int GetMapNumber()
        {
            if (ActiveTownRoom != null)
            {
                return ActiveTownRoom.MapNumber;
            }

            if (ActiveBossRoom != null)
            {
                return ActiveBossRoom.GetMapNumber();
            }

            return TownRoom.GetFloorMapNumber(Dungeon.Number);
        }

        public void LeaveEventAlly()
        {
            Bag.AllyNumber = 0;
            Bag.AllyPoints = 0;
            PartnerMenu.AllyText = GetAllyText();
        }

        public bool IsVillageResident(int TownspersonNumber)
        {
            return VillageResidents.IsHoused(ListVillage, TownspersonNumber);
        }

        public void AddEventHit(Vector3 Position)
        {
            BattleEffects.SetMaxHit(Position, Camera.Position);
        }

        public BossRoom GetOtherBossRoom(string RoomName)
        {
            if (ActiveBossRoom == null || ActiveBossRoom.Name == RoomName)
            {
                return null;
            }

            return BossRoom.GetRoom(RoomName);
        }

        public void GoToEventBossRoom(BossRoom Room, int Program)
        {
            GoToEventFloor(FloorNumber, Program);
            PendingBossRoom = Room;
        }

        public float GetEventCameraAngle()
        {
            return Camera.GetAngle();
        }

        public int GetStageNumber()
        {
            return Dungeon.Number - GridDungeon.FirstDungeon;
        }

        public int GetNextFloor(int LeftFloorNumber, int Route)
        {
            return Dungeon.Map.GetNextFloor(LeftFloorNumber, Route);
        }

        public void OpenEventItemChoice(List<int> ListWantedItem, bool IsUsedUp)
        {
            IsWeighing = false;
            ListEventItem = ListWantedItem;
            IsEventItemUsedUp = IsUsedUp;
            OpenItemPage();
            ItemMenu.IsSelecting = true;
        }

        public void OpenEventWeighChoice()
        {
            IsWeighing = true;
            OpenItemPage();
            ItemMenu.IsSelecting = true;
        }

        public void OpenEventRaceFishChoice()
        {
            RaceFishMenu.Open(Bag.Fishing, StoryEvents.Fishing.RaceEntry.Heat);
        }

        /// <summary>
        /// The fish that races: its place in the tank, the classes it may enter and whether this Finny Frenzy already gave it a prize; -1 for none.
        /// </summary>
        private void UpdateRaceFishMenu()
        {
            ReadVillageMenuPad();
            ActionCommandWindow.WindowResults Result = RaceFishMenu.Update(VillagePad);
            TickTimeLeft = 0;
            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                PlaySystemSound(SystemSoundCursor);
            }
            else if (Result == ActionCommandWindow.WindowResults.Chosen)
            {
                PlaySystemSound(SystemSoundDecide);
                PartyBagSlot ChosenFish = RaceFishMenu.GetChosenFish();
                StoryEvents.Fishing.RaceEntry.FishSlot = ChosenFish;
                StoryEvents.Fishing.SetMenuResults(Array.IndexOf(Bag.Fishing.ArrayTank[DarkCloud2PartyFishing.TankFirst], ChosenFish),
                    DarkCloud2RaceFishMenu.GetOpenClasses(ChosenFish.Fish), ChosenFish.Fish.RacePlacementFlags & DarkCloud2RaceEntry.PlacedFlag, 0, 0);
            }
            else if (!RaceFishMenu.IsOpen)
            {
                PlaySystemSound(SystemSoundCancel);
                StoryEvents.Fishing.SetMenuResults(-1, 0, 0, 0, 0);
            }
        }

        public void OpenEventKeyword(string Topic)
        {
            IsKeywordAsked = true;
            NameBoard.OpenKeyword(Topic);
        }

        private void UpdateKeyword()
        {
            ReadVillageMenuPad();
            TickTimeLeft = 0;
            NameBoard.ListSound.Clear();
            DarkCloud2NameBoard.BoardResults Result = NameBoard.Update(VillagePad);
            PlayMenuSounds(NameBoard.ListSound);
            if (Result == DarkCloud2NameBoard.BoardResults.None)
            {
                return;
            }

            IsKeywordAsked = false;
            if (Result == DarkCloud2NameBoard.BoardResults.Named)
            {
                StoryEvents.EndKeyword(NameBoard.Name);
            }
            else
            {
                StoryEvents.EndKeyword(string.Empty);
            }
        }

        public void AddEventItem(int ItemNumber, int Count)
        {
            PartyGoods.GiveItem(ItemNumber, Count);
        }

        public void EquipEventItem(int CharacterNumber, int ItemNumber)
        {
            ActionPartyMember Member = GetPartyMember(CharacterNumber);
            if (Member != null && PartyGoods.EquipWeapon(Member, ItemNumber) && Member == ActiveMember)
            {
                SetActiveWeapons();
                Player.SetWeapons(MainWeapon, SubWeapon, MainWeaponModel, SubWeaponModel);
            }
        }

        public void RemoveEventItem(int ItemNumber, int Count)
        {
            PartyGoods.TakeItem(ItemNumber, Count);
        }

        public string GetHeldWeaponPackPath(int CharacterNumber, int Part)
        {
            ActionPartyMember Member = GetPartyMember(CharacterNumber);
            if (Member == null)
            {
                return string.Empty;
            }

            Weapon HeldWeapon = Member.MainWeapon;
            if (Part != 0)
            {
                HeldWeapon = Member.SubWeapon;
            }

            if (HeldWeapon == null)
            {
                return string.Empty;
            }

            return HeldWeapon.ModelPath.Substring(0, HeldWeapon.ModelPath.IndexOf(BrightSky2Content.PackSeparator));
        }

        public void ResetEventEquipment()
        {
            ActionPartyMember Monica = GetPartyMember(ActionCharacter.CharacterMonica);
            if (Monica == null)
            {
                return;
            }

            LoadStartingWeapons(Monica);
            PartyGoods.RefreshWeaponCount();
            if (Monica == ActiveMember)
            {
                SetActiveWeapons();
                Player.SetWeapons(MainWeapon, SubWeapon, MainWeaponModel, SubWeaponModel);
            }
        }

        public void RepairEventWeapons(int CharacterNumber, int Points)
        {
            RepairHeldWeapons(GetPartyMember(CharacterNumber), Points);
        }

        public void ReturnMonicaItems()
        {
            Bag.ReturnActiveItems(ActionCharacter.CharacterMonica, ItemTable);
        }

        public void SetEventCondition(int CharacterNumber, int Condition, bool IsOn)
        {
            ActionPartyMember Member = GetPartyMember(CharacterNumber);
            if (Member == null || CharacterNumber == ActionCharacter.CharacterRidepod)
            {
                return;
            }

            if (IsOn)
            {
                Member.Status.Add(Condition);
            }
            else
            {
                Member.Status.Clear(Condition);
            }
        }

        public void AddEventMoney(int Amount)
        {
            Bag.AddMoney(Amount);
        }

        public int GetRodBait(int RodNumber)
        {
            return Bag.Fishing.GetBaitItem(RodNumber);
        }

        public int GetMoney()
        {
            return Bag.Money;
        }

        public int GetEventItemCount(int ItemNumber)
        {
            return PartyGoods.GetCount(ItemNumber);
        }

        public int GetEventAlly()
        {
            return Bag.AllyNumber;
        }

        public void SetEventAlly(int TownspersonNumber)
        {
            DarkCloud2Townsperson Ally = Townspeople.GetTownsperson(TownspersonNumber);
            if (Ally != null)
            {
                Bag.AllyNumber = Ally.Number;
                Bag.AllyPoints = Ally.MaximumPoints;
                PartnerMenu.AllyText = GetAllyText();
            }
        }

        public int GetHouseResident()
        {
            return HouseDoor.Resident;
        }

        public ActionFloorTask.TaskResults CheckEventTask()
        {
            return FloorTask.CheckTask(true, Bag);
        }

        public int GetEventTaskMessage()
        {
            return FloorTask.GetTaskMessage();
        }

        public int GetFloorSeals()
        {
            return FloorTask.Seals;
        }

        public void SetFloorSeals(int Seals)
        {
            FloorTask.Seals = Seals;
        }

        public int GetHeldWeaponNumber(int CharacterNumber)
        {
            ActionPartyMember Member = GetPartyMember(CharacterNumber);
            if (Member == null || Member.HeldMainWeapon == null)
            {
                return 0;
            }

            DarkCloud2ItemInfo WeaponInfo = PartyGoods.GetWeaponInfo(Member.HeldMainWeapon);
            if (WeaponInfo == null)
            {
                return 0;
            }

            return WeaponInfo.ItemNumber;
        }

        public int GetSphedaStageCount()
        {
            return FloorTask.GetSphedaStageCount();
        }

        /// <summary>
        /// RF_INFO's three prizes: the first two wins and those after.
        /// </summary>
        public GridFloorPrize GetSphedaPrize(int WinCount)
        {
            GridFloorDefinition WonFloor = DungeonTables.GetFloor(FloorNumber);
            if (WonFloor == null)
            {
                return null;
            }

            return WonFloor.ListPrize[Math.Min(WinCount, WonFloor.ListPrize.Count - 1)];
        }

        public void AddEventMedal(int Count)
        {
            Bag.AddMedal(Count);
        }

        public ActionTreasureBox GetNearTreasureBox(Vector3 Position)
        {
            return TreasureBoxes.GetPlacedBox(Position, SphedaBoxDistance);
        }

        public void OpenEventDoor(Vector3 Position)
        {
            MiniMap.OpenDoor(Floor.GetColumn(Position), Floor.GetRow(Position));
        }

        public void TurnEventCamera(float Angle)
        {
            Camera.RotateBack(Angle);
        }

        public void SetEventCameraAngle(float Angle)
        {
            Camera.SetRotate(Angle);
        }

        public Vector3 GetCameraPositionBefore()
        {
            return SavedCameraPosition;
        }

        public Vector3 GetCameraReferenceBefore()
        {
            return SavedCameraTarget;
        }

        public void SetEventCameraRange(float NearRise, float FarRise, float MinimumDistance, float MaximumDistance)
        {
            Camera.SetEventRange(NearRise, FarRise, MinimumDistance, MaximumDistance);
        }

        public void SetEventCameraHeight(float Height)
        {
            Camera.SetFollowHeight(Height);
        }

        public void PutEventTreasureBox(Vector3 Position, float Facing, int ItemNumber, int ItemCount)
        {
            TreasureBoxes.Put(Position, Facing, ActionTreasureBox.FlagPlain | ActionTreasureBox.FlagOneItem, ItemNumber, ItemCount, ActionTreasureBox.NoItem, 0);
        }

        public MapPersonInfo GetPersonInfo(int PersonNumber)
        {
            return PeopleTable.GetInfo(PersonNumber);
        }

        public void SetEventCameraFollow(Vector3 FollowPoint)
        {
            HasEventCameraFollow = true;
            EventCameraFollow = FollowPoint;
        }

        public void StepEventCamera(float FollowRise, out Vector3 Position, out Vector3 Reference)
        {
            Camera.SetFollowRise(FollowRise);
            Vector3 FollowPoint = Player.Position;
            if (HasEventCameraFollow)
            {
                FollowPoint = EventCameraFollow;
            }

            Camera.StepScript(FollowPoint, Floor.CameraCollision);
            Position = Camera.Position;
            Reference = Camera.Target;
        }

        public void GoToEventMap(int MapNumber, int EventNumber)
        {
            BossRoom MapRoom = BossRoom.GetMapRoom(MapNumber);
            if (MapRoom != null && TownRoom.GetRoom(MapNumber) == null)
            {
                GoToEventBossRoom(MapRoom, EventNumber);
                return;
            }

            GoToRoom(TownRoom.GetEventRoom(MapNumber, StoryEvents), TownRoom.GetRoomEvent(MapNumber, EventNumber, StoryEvents));
        }

        public void GoToEventRoom(string MapName, int EventNumber)
        {
            if (MapName == TownRoom.MallName && !ListVillage[VillagePlace.SindainNumber].Analysis.IsRequestMet(VillageAnalysis.JurakRequest))
            {
                MapName = TownRoom.DeadMallName;
            }

            if (MapName == TownRoom.PaznosBridgeOtherName)
            {
                MapName = TownRoom.PaznosBridgeName;
            }

            if (PalmBrinksRoom.IsDistrict(MapName) && PalmBrinksRoom.IsOpen(StoryEvents))
            {
                GoToRoom(TownRoom.GetRoom(TownRoom.TownMap), EventNumber);
                return;
            }

            BossRoom NextRoom = BossRoom.GetRoom(MapName);
            if (NextRoom != null && TownRoom.GetRoom(MapName) == null)
            {
                GoToEventBossRoom(NextRoom, EventNumber);
                return;
            }

            GoToRoom(TownRoom.GetRoom(MapName), EventNumber);
        }

        /// <summary>
        /// A map the first dungeon's story does not have, where the train of the reservoir takes the party, starts the channel again from its first floor.
        /// </summary>
        private void GoToRoom(TownRoom NewRoom, int EventNumber)
        {
            if (NewRoom == null)
            {
                GoToEventFloor(FirstFloorNumber, FloorStartProgram);
                return;
            }

            PendingTownRoom = NewRoom;
            PendingProgram = EventNumber;
        }

        public bool IsVillageRequestMet(int Request)
        {
            return ListVillage[VillagePlace.GetRequestVillage(Request)].Analysis.IsRequestMet(VillagePlace.GetRequestNumber(Request));
        }

        public int GetVillagePercent(int VillageNumber)
        {
            return ListVillage[VillageNumber].Analysis.GetPercent();
        }

        public VillagePlacedPart GetVillagePart(string TemplateName)
        {
            if (!IsInVillage())
            {
                return null;
            }

            return ActiveVillage.Map.GetTemplatePart(TemplateName);
        }

        public void OpenVillageEdit()
        {
            IsVillageEditDue = true;
        }

        public string GetTownspersonPackPath(int TownspersonNumber, bool IsInTrain)
        {
            DarkCloud2Townsperson Townsperson = Townspeople.GetTownsperson(TownspersonNumber);
            if (Townsperson == null)
            {
                return string.Empty;
            }

            string PackStart = BrightSky2Content.TownspersonPackFolder;
            if (IsInTrain)
            {
                PackStart = BrightSky2Content.TrainPersonPackStart;
            }

            return PackStart + Townsperson.ModelName + BrightSky2Content.CharacterPackExtension;
        }

        /// <summary>
        /// The map of a dungeon, seen from its way in.
        /// </summary>
        public void OpenEventFloorChoice(int DungeonNumber)
        {
            OpenFloorMap(GridDungeon.GetDungeon(DungeonNumber), EntranceFloorNumber, false);
        }

        /// <summary>
        /// The map between two floors (_GOTO_DNG_MAP), where the party saves and leaves the dungeon; the floor it left is kept until it chose.
        /// </summary>
        public void GoToEventFloorMap(GridDungeon NewDungeon, int LeftFloorNumber)
        {
            GoToEventDungeon(NewDungeon, LeftFloorNumber, FloorStartProgram);
            IsFloorMapDue = true;
        }

        private void OpenFloorMap(GridDungeon MapDungeon, int PartyFloor, bool IsSavePoint)
        {
            GridDungeonDefinition MapTables = DungeonTables;
            if (MapDungeon != Dungeon)
            {
                MapDungeon.ReadMap(ListLoadError);
                MapTables = new GridDungeonDefinition(MapDungeon.Number, ListLoadError);
            }

            FloorMap.Open(MapDungeon, MapTables, FloorTask, PartyFloor, IsSavePoint);
            FloorMap.SetParty(MapTables, Bag.Medals, ListGeostone, (MapDungeon.Number - 1) * GeostonesPerDungeon, StoryEvents.GetFlag(FishingFlag) != 0,
                StoryEvents.GetFlag(SphedaFlag) != 0);
        }

        private void UpdateFloorMap()
        {
            ReadVillageMenuPad();
            DarkCloud2FloorMap.MapResults Result = FloorMap.Update(VillagePad);
            PlayMenuSounds(FloorMap.ListSound);
            FloorMap.ListSound.Clear();
            TickTimeLeft = 0;
            if (MainMenu.IsOpen && Result != DarkCloud2FloorMap.MapResults.None)
            {
                EndMenuFloorMap(Result);
                return;
            }

            switch (Result)
            {
                case DarkCloud2FloorMap.MapResults.Save:
                    SaveMenu.Open(BrightSky2SaveMenu.Modes.Save);
                    break;

                case DarkCloud2FloorMap.MapResults.Closed:
                    StoryEvents.EndFloorChoice(EntranceFloorNumber);
                    break;

                case DarkCloud2FloorMap.MapResults.Chosen:
                    if (FloorMap.IsSavePoint)
                    {
                        LeaveFloorMap(FloorMap.ChosenFloor);
                    }
                    else
                    {
                        StoryEvents.EndFloorChoice(FloorMap.ChosenFloor);
                    }

                    break;
            }
        }

        /// <summary>
        /// The dungeon script's program 1000 after the map: the floor chosen, or the way out of the dungeon for its entrance.
        /// </summary>
        private void LeaveFloorMap(int ChosenFloor)
        {
            if (ChosenFloor != EntranceFloorNumber)
            {
                GoToFloor(ChosenFloor, FloorStartProgram);
                return;
            }

            PendingFloor = NoFloor;
            GoToEventMap(Dungeon.EntranceMapNumber, TownRoom.WalkInEvent);
            LeaveStoryFloor();
        }

        /// <summary>
        /// The scripts of the other dungeons and of their rooms count the visits of their floors themselves.
        /// </summary>
        private void VisitFloor(int NewFloorNumber)
        {
            ActionFloorRecord VisitedRecord = FloorTask.GetRecord(NewFloorNumber);
            VisitedRecord.IsOpen = true;
            VisitedRecord.VisitCount = Math.Max(1, VisitedRecord.VisitCount);
        }

        public int GetEventFloorInfo(int DungeonNumber, int NewFloorNumber, ActionFloorRecord.InfoKinds Kind)
        {
            return FloorTask.GetRecord(DungeonNumber, NewFloorNumber).GetInfo(Kind);
        }

        public void SetEventFloorInfo(int DungeonNumber, int NewFloorNumber, ActionFloorRecord.InfoKinds Kind, int Value)
        {
            FloorTask.GetRecord(DungeonNumber, NewFloorNumber).SetInfo(Kind, Value);
        }

        public bool HasNextFloor()
        {
            return Dungeon.Map.GetRouteBits(FloorNumber) != 0;
        }

        public string GetItemPackPath(int ItemNumber)
        {
            return BrightSky2Content.GetItemPackPath(ItemTable.GetInfo(ItemNumber));
        }

        public string GetItemName(int ItemNumber)
        {
            return ItemTable.GetName(ItemNumber);
        }

        /// <summary>
        /// CScene::SetTime: the clock goes on from the hour of the scene.
        /// </summary>
        public void SetEventHour(float Hour)
        {
            Clock.SetHour(Hour);
            EventHour = Hour;
            Floor.SetHour(Hour);
            Floor.Map.Light.SetCharacterLighting(Lighting);
        }

        public float GetEventHour()
        {
            return Clock.GetHour();
        }

        public void SetEventLight(int LightSet)
        {
            Floor.Map.SetActiveLightSet(LightSet, EventHour);
            Floor.Map.Light.SetCharacterLighting(Lighting);
        }

        public void SetEventBackColor(Color BackColor)
        {
            Floor.Map.Light.BackColor = BackColor;
        }

        public void SetPieceMotion(string PartName, string PieceName, string MotionName)
        {
            foreach (GridMapCharacter ActivePiece in ListMapCharacter)
            {
                if (ActivePiece.RoomPiece.Part.Name == PartName && ActivePiece.RoomPiece.Piece.Name == PieceName)
                {
                    ActivePiece.SetMotion(MotionName);
                }
            }
        }

        /// <summary>
        /// AutoSetMonster: each monster of the floor's table (at most 24, the mimics wait in their boxes) at a flat place more than 520 from the way
        /// in and 40 from the boxes, circles and stones, facing nowhere in particular.
        /// </summary>
        private void PlaceMonsters()
        {
            for (int M = 0; M < ListFloorMonster.Count && M < ActionMonsters.MonsterCount; ++M)
            {
                if (ActionTreasureBoxes.IsMimic(ListFloorMonster[M]))
                {
                    continue;
                }

                Monster Definition = GetMonsterDefinition(ListFloorMonster[M]);
                if (Definition == null)
                {
                    continue;
                }

                MonsterScript Script = GetMonsterScript(Definition.ScriptPath);
                CharacterModel Model = GetMonsterModel(Definition.ModelPath);
                if (Script == null || Model == null)
                {
                    continue;
                }

                LoadEffects(Definition.ListEffect);

                for (int T = 0; T < MonsterPlaceTries; ++T)
                {
                    Vector3 PlacePosition;
                    if (Monsters.SearchFlatPosition(Floor, out PlacePosition) && Monsters.IsFarFromStart(PlacePosition, Floor.StartPosition)
                        && TreasureBoxes.CheckArea(PlacePosition, CirclePutDistance) && RandomCircles.CheckArea(PlacePosition, CirclePutDistance)
                        && Monsters.RandomStones.Search(PlacePosition, CirclePutDistance) == null && GeoStone.CheckArea(PlacePosition, CirclePutDistance))
                    {
                        ActionMonster PlacedMonster = Monsters.Place(Definition, Script, Model, PlacePosition, 0f);
                        if (PlacedMonster != null && M < ListFloorMonsterParam.Count)
                        {
                            PlacedMonster.LocateParam = ListFloorMonsterParam[M];
                        }

                        if (M == 0 && PlacedMonster != null)
                        {
                            PlacedMonster.GateKey = BrightSky2Content.GetGateKey(Dungeon.Number - 1, FloorNumber - 1);
                        }

                        break;
                    }
                }
            }
        }

        /// <summary>
        /// _LOAD_EFFECT_SCRIPT: the effects a character starts are loaded before it runs.
        /// </summary>
        private void LoadEffects(List<MonsterEffect> ListEffect)
        {
            foreach (MonsterEffect ActiveEffect in ListEffect)
            {
                GetMonsterScript(ActiveEffect.ScriptPath);
                if (ActiveEffect.ModelPath != string.Empty)
                {
                    GetMonsterModel(ActiveEffect.ModelPath);
                }
            }
        }

        private Monster GetMonsterDefinition(int Number)
        {
            Monster Definition;
            if (DicMonsterByNumber.TryGetValue(Number, out Definition))
            {
                return Definition;
            }

            Definition = null;
            string MonsterPath = BrightSky2Content.GetMonsterPath(Number);
            if (CheckFile(MonsterPath))
            {
                FileStream MonsterStream = new FileStream(MonsterPath, FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(MonsterStream, System.Text.Encoding.UTF8);
                Definition = new Monster(BR);
                BR.Close();
                MonsterStream.Close();
            }

            DicMonsterByNumber.Add(Number, Definition);
            return Definition;
        }

        private MonsterScript GetMonsterScript(string ScriptPath)
        {
            MonsterScript Script;
            if (DicMonsterScriptByPath.TryGetValue(ScriptPath, out Script))
            {
                return Script;
            }

            Script = null;
            if (CheckFile(BrightSky2Content.DataPath + ScriptPath))
            {
                Script = new MonsterScript(File.ReadAllBytes(BrightSky2Content.DataPath + ScriptPath));
            }

            DicMonsterScriptByPath.Add(ScriptPath, Script);
            return Script;
        }

        private CharacterModel GetMonsterModel(string ModelPath)
        {
            CharacterModel Model;
            if (DicMonsterModelByPath.TryGetValue(ModelPath, out Model))
            {
                return Model;
            }

            Model = null;
            string FullPath = BrightSky2Content.ModelsPath + ModelPath + BrightSky2Content.ModelExtension;
            if (CheckFile(FullPath))
            {
                Model = new CharacterModel(GraphicsDevice, Content, FullPath);
                if (MovingPictures != null && ModelPath.StartsWith(BrightSky2Content.FloorCharacterFolder))
                {
                    MovingPictures.Load(GetPackFolder(ModelPath));
                }
            }

            DicMonsterModelByPath.Add(ModelPath, Model);
            return Model;
        }

        /// <summary>
        /// A model of Max or Monica in their starting clothes with the pieces of ListPiece in their place.
        /// </summary>
        private CharacterModel GetDressedModel(string ModelPath, List<CostumePiece> ListPiece)
        {
            if (ListPiece.Count == 0)
            {
                return GetMonsterModel(ModelPath);
            }

            string ModelName = ModelPath + GetCostumeKey(ListPiece);
            CharacterModel Model;
            if (DicMonsterModelByPath.TryGetValue(ModelName, out Model))
            {
                return Model;
            }

            Model = null;
            string FullPath = BrightSky2Content.ModelsPath + ModelPath + BrightSky2Content.ModelExtension;
            if (CheckFile(FullPath))
            {
                Model = new CharacterModel(GraphicsDevice, Content, FullPath, new List<string>(), 0, ListPiece);
            }

            DicMonsterModelByPath.Add(ModelName, Model);
            return Model;
        }

        private bool CheckFile(string FilePath)
        {
            if (File.Exists(FilePath))
            {
                return true;
            }

            AddLoadError("Missing " + FilePath);
            return false;
        }

        /// <summary>
        /// Lists the action script functions the player met that are not ported, once each.
        /// </summary>
        private void AddUnknownFunctions()
        {
            foreach (int UnknownFunction in Player.ListUnknownFunction)
            {
                AddLoadError("Action script function " + UnknownFunction + " is not ported.");
            }

            foreach (int UnknownFunction in Monsters.ListUnknownFunction)
            {
                AddLoadError("Monster script function " + UnknownFunction + " is not ported.");
            }

            foreach (int UnknownFunction in Effects.ListUnknownFunction)
            {
                AddLoadError("Effect script function " + UnknownFunction + " is not ported.");
            }

            if (EffectMesh != null)
            {
                foreach (string MissingTexture in EffectMesh.ListMissingTexture)
                {
                    AddLoadError("Missing " + MissingTexture);
                }
            }

            if (SoundPlayer != null)
            {
                foreach (string MissingSound in SoundPlayer.ListMissingSound)
                {
                    AddLoadError("Missing " + MissingSound);
                }
            }

            if (MusicPlayer != null)
            {
                foreach (string MissingMusic in MusicPlayer.ListMissingMusic)
                {
                    AddLoadError("Missing " + MissingMusic);
                }
            }
        }

        private void AddLoadError(string Error)
        {
            if (!ListLoadError.Contains(Error))
            {
                ListLoadError.Add(Error);
            }
        }

        public override void Unload()
        {
            if (SoundPlayer != null)
            {
                SoundPlayer.SetMono(false);
            }

            if (Monsters != null)
            {
                foreach (PlayerSeat Seat in ListSeat)
                {
                    Seat.Vibration.Stop();
                }

                GatherPlaces();
                LeadWithSeat(FirstSeat);
            }

            ActiveBossRoom = null;
            DressMonica();
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                if (!DicChainModelByPath.ContainsValue(Member.Model))
                {
                    Member.Model.Dispose();
                }
            }

            foreach (CharacterModel ChainModel in DicChainModelByPath.Values)
            {
                ChainModel.Dispose();
            }

            Monsters.RandomStones.Unload();
            Monsters.PullItems.Unload();

            if (MainWeaponModel != null)
            {
                MainWeaponModel.Dispose();
            }

            if (SubWeaponModel != null)
            {
                SubWeaponModel.Dispose();
            }

            if (SwordTrailTexture != null)
            {
                SwordTrailTexture.Dispose();
            }

            foreach (CharacterModel MonsterModel in DicMonsterModelByPath.Values)
            {
                if (MonsterModel != null)
                {
                    MonsterModel.Dispose();
                }
            }

            DicMonsterModelByPath.Clear();

            foreach (Animated3DModel FloorModel in DicFloorModelByPath.Values)
            {
                if (FloorModel != null)
                {
                    FloorModel.Dispose();
                }
            }

            DicFloorModelByPath.Clear();

            foreach (GridMapTextures ActiveTextures in DicMapTexturesByPath.Values)
            {
                ActiveTextures.Dispose();
            }

            DicMapTexturesByPath.Clear();

            if (Embers != null)
            {
                Embers.Dispose();
            }

            if (Steam != null)
            {
                Steam.Dispose();
            }

            if (EffectMesh != null)
            {
                EffectMesh.Dispose();
            }

            if (SoundPlayer != null)
            {
                SoundPlayer.Release();
            }

            if (MusicPlayer != null)
            {
                MusicPlayer.Release();
            }

            if (Movies != null)
            {
                Movies.Dispose();
            }

            if (CrossfadeTarget != null)
            {
                CrossfadeTarget.Dispose();
            }

            if (DissolvedTarget != null)
            {
                DissolvedTarget.Dispose();
            }

            if (MovingPictures != null)
            {
                MovingPictures.Dispose();
                LensFlare.Dispose();
                DepthBlur.Dispose();
            }

            foreach (VillagePlace ActivePlace in ListVillage)
            {
                if (ActivePlace.RiverView != null)
                {
                    ActivePlace.RiverView.Dispose();
                }

                if (ActivePlace.Building != null)
                {
                    ActivePlace.Building.Dispose();
                }
            }

            if (Sky != null)
            {
                Sky.Dispose();
            }

            LeaveTitle();
            Photos.Dispose();
            if (RaceView != null)
            {
                RaceView.Dispose();
            }

            if (ShootingGameView != null)
            {
                ShootingGameView.Dispose();
            }

            if (FishingView != null)
            {
                FishingView.Dispose();
            }

            foreach (RenderTarget2D SeatTarget in ArraySeatTarget)
            {
                if (SeatTarget != null)
                {
                    SeatTarget.Dispose();
                }
            }

            if (SecondSeat != null)
            {
                SecondSeat.MaxCamera.Dispose();
                if (SecondSeat.CrossfadeTarget != null)
                {
                    SecondSeat.CrossfadeTarget.Dispose();
                }

                if (SecondSeat.DissolvedTarget != null)
                {
                    SecondSeat.DissolvedTarget.Dispose();
                }
            }

            if (MaxCamera != null)
            {
                MaxCamera.Dispose();
                Lens.Dispose();
            }
        }

        public override void Update(GameTime gameTime)
        {
            LastGameTime = gameTime;
            foreach (PlayerSeat Seat in ListSeat)
            {
                Seat.CrossfadeTimeLeft = Math.Max(0f, Seat.CrossfadeTimeLeft - (float)gameTime.ElapsedGameTime.TotalSeconds);
            }

            if (Player == null)
            {
                UpdateStart(gameTime);
                return;
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                Seat.Vibration.Update(gameTime.ElapsedGameTime.TotalSeconds);
            }

            FirstSeat.Pad.Update();
            if (IsSecondPlayerIn)
            {
                SecondSeat.Pad.Update();
            }

            CheckSecondPad(gameTime);
            FloorTask.PlaySeconds += gameTime.ElapsedGameTime.TotalSeconds;
            PlaySeconds += gameTime.ElapsedGameTime.TotalSeconds;
            StepTankClock();
            UpdateGame(gameTime);
            CheckSecondSeat();
        }

        /// <summary>
        /// The menus and the events of each player, then the floor once nobody holds it still.
        /// </summary>
        private void UpdateGame(GameTime gameTime)
        {
            if (UpdateSharedMenu(gameTime))
            {
                return;
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                Seat.ArrivalShade = Math.Max(0f, Seat.ArrivalShade - ArrivalShadeStep);
            }

            // A player's menu may send the other one off the floor.
            List<PlayerSeat> ListTurn = new List<PlayerSeat>(ListSeat);
            int BusyCount = 0;
            for (int T = 0; T < ListTurn.Count && ListSeat.Contains(ListTurn[T]); ++T)
            {
                StoreLives();
                SelectSeat(ListTurn[T]);
                int BagState = GetBagState();
                ListTurn[T].IsBusy = UpdateSeatMenu(gameTime);
                if (ListTurn[T].IsBusy)
                {
                    ++BusyCount;
                }

                RefreshOtherPlayer(ListTurn[T]);

                if (BagState != GetBagState())
                {
                    CheckOtherHand(ListTurn[T]);
                }
            }

            bool IsHeld = BusyCount == ListTurn.Count || (BusyCount > 0 && ActiveTownRoom == null);
            bool IsStarted = false;
            for (int T = 0; T < ListTurn.Count && !IsStarted; ++T)
            {
                if (!ListSeat.Contains(ListTurn[T]) || ListTurn[T].IsBusy)
                {
                    continue;
                }

                SelectSeat(ListTurn[T]);
                if (IsHeld || IsEventRunningHere())
                {
                    // Nothing else starts for a player while an event holds the other one.
                    IsStarted = CheckMenuKeys();
                    IsRedMarkShown = false;
                    FloorShade = PartnerMenu.StepFadeIn();
                    ClearLatches();
                }
                else
                {
                    IsStarted = CheckSeatActions();
                }
            }

            SelectSeat(ListSeat[0]);
            if (IsHeld || IsStarted || ListSeat.Count != ListTurn.Count)
            {
                return;
            }

            UpdateFloor(gameTime);
        }

        /// <summary>
        /// The event of a player waits for what it opened, a shop or the board of items.
        /// </summary>
        private bool IsEventWaitingHere()
        {
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.Place == ActiveSeat.Place && Seat.FloorEventStep != FloorEventSteps.None && (Seat.ShopMenu.IsOpen || Seat.ItemMenu.IsOpen))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// An event holds one of the players of the active one's place.
        /// </summary>
        private bool IsEventRunningHere()
        {
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.Place == ActiveSeat.Place && Seat.FloorEventStep != FloorEventSteps.None)
                {
                    return true;
                }
            }

            return false;
        }

        private int GetSeatIndex(PlayerSeat Seat)
        {
            if (Seat == FirstSeat)
            {
                return 0;
            }

            return 1;
        }

        /// <summary>
        /// What takes the whole screen: the title's extras, the saves, the map of the floors and the fish. True while one is open.
        /// </summary>
        private bool UpdateSharedMenu(GameTime gameTime)
        {
            if (FreeRaceMenu != null && FreeRaceMenu.IsOpen)
            {
                UpdateFreeRaceMenu();
                return true;
            }

            if (SaveMenu.IsOpen)
            {
                UpdateSaveMenu();
                return true;
            }

            if (FloorMap.IsOpen)
            {
                UpdateFloorMap();
                return true;
            }

            if (Tour != null && TourMenu.IsOpen)
            {
                UpdateTourMenu();
                return true;
            }

            if (Tour != null && TourCard.IsOpen)
            {
                UpdateTourCard();
                return true;
            }

            if (AquariumMenu.IsOpen)
            {
                UpdateAquarium();
                return true;
            }

            if (RaceFishMenu.IsOpen)
            {
                UpdateRaceFishMenu();
                return true;
            }

            if (IsKeywordAsked)
            {
                UpdateKeyword();
                return true;
            }

            return false;
        }

        /// <summary>
        /// The menus and the events of the active seat. True while one is under way.
        /// </summary>
        private bool UpdateSeatMenu(GameTime gameTime)
        {
            if (ShopMenu.IsOpen)
            {
                UpdateShopMenu();
                return true;
            }

            if (OpenMemo.IsOpen)
            {
                ReadVillageMenuPad();
                OpenMemo.Update(VillagePad);
                PlayMenuSounds(OpenMemo.ListSound);
                return true;
            }

            if (MonsterBook.IsOpen)
            {
                UpdateMonsterBook();
                return true;
            }

            if (Inventions.IsOpen)
            {
                UpdateInventions(gameTime);
                return true;
            }

            if (HelpMenu.IsOpen)
            {
                UpdateHelpMenu();
                return true;
            }

            if (OptionMenu.IsOpen)
            {
                UpdateOptionMenu();
                return true;
            }

            if (WorldMap.IsOpen)
            {
                UpdateWorldMap();
                return true;
            }

            if (PartnerMenu.IsOpen)
            {
                UpdatePartnerMenu();
                return true;
            }

            if (QuickChange.IsActive)
            {
                UpdateQuickChange();
                return true;
            }

            if (ItemMenu.IsOpen)
            {
                UpdateItemMenu();
                return true;
            }

            if (MainMenu.IsOpen)
            {
                UpdateMainMenu();
                return true;
            }

            if (RefusalTicks >= 0)
            {
                UpdateRefusal(gameTime);
                return true;
            }

            if (FloorEventStep != FloorEventSteps.None)
            {
                UpdateFloorEvent(gameTime);
                return true;
            }

            if (GateTicks >= 0 || DoorTicks >= 0 || CommandWindow.IsOpen)
            {
                UpdateGate(gameTime);
                return true;
            }

            return false;
        }

        /// <summary>
        /// What the active seat's player presses on the floor, and what waits for it where it stands. True when something started.
        /// </summary>
        private bool CheckSeatActions()
        {
            FloorShade = PartnerMenu.StepFadeIn();
            if (MaxCamera.IsOpen)
            {
                UpdatePhotoCamera();
            }
            else if (Fishing.IsOpen)
            {
                if (CheckFishingKeys())
                {
                    return true;
                }
            }
            else if (CheckKeys())
            {
                return true;
            }

            if (ActivePad.InputConfirmPressed())
            {
                IsConfirmLatched = true;
            }

            if (ActivePad.InputCommand2Pressed())
            {
                IsSquareLatched = true;
            }

            if (ActivePad.KeyPressed(Keys.F))
            {
                IsCancelLatched = true;
            }

            if (Fishing.IsOpen)
            {
                if (CheckFishingEvents())
                {
                    return true;
                }
            }
            else if (!MaxCamera.IsOpen && CheckFloorEvents())
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// The ticks of the floor and of everybody on it.
        /// </summary>
        private void UpdateFloor(GameTime gameTime)
        {
            PlayerSeat WalkingSeat = ListSeat[0];
            if (WalkingSeat.IsBusy)
            {
                WalkingSeat = GetOtherSeat(WalkingSeat);
            }

            WalkingSeat.TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            int TickCount = 0;
            bool IsEventStarted = false;

            while (WalkingSeat.TickTimeLeft >= TickSeconds && TickCount < MaximumTicksPerUpdate && !IsEventStarted)
            {
                WalkingSeat.TickTimeLeft -= TickSeconds;
                StepFloor();
                ++TickCount;
                for (int S = 0; S < ListSeat.Count && !IsEventStarted; ++S)
                {
                    if (ListSeat[S].IsBusy)
                    {
                        continue;
                    }

                    SelectSeat(ListSeat[S]);
                    IsEventStarted = CheckMonsterEvent() || CheckFloorClear() || CheckSwordGuide() || CheckFishingRequests();
                }

                SelectSeat(ListSeat[0]);
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                if (FloorEventStep != FloorEventSteps.None)
                {
                    ClosePhotoCamera();
                }
            }

            SelectSeat(ListSeat[0]);

            PlaySoundRequests();
            AddUnknownFunctions();
            CheckFallenPlayers();
            if (WalkingSeat.TickTimeLeft > TickSeconds)
            {
                WalkingSeat.TickTimeLeft = 0;
            }
        }

        private void StepFloor()
        {
            Monsters.Quake.Step();
            bool IsEventRunning = IsEventRunningHere();
            if (!IsEventRunning)
            {
                StoryEvents.Stopwatch.Step();
            }

            Monsters.ListCameraPosition.Clear();
            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                Monsters.ListCameraPosition.Add(Camera.Position);
                if (Seat.IsBusy)
                {
                    StandStill();
                    continue;
                }

                ReadPad();
                if (Fishing.IsOpen)
                {
                    StepFishing();
                }
                else if (!Monsters.IsPlayerPaused)
                {
                    Player.RunScript(PlayerInput, Floor.Collision);
                    Player.Step(Floor.Collision);
                }
            }

            SelectSeat(ListSeat[0]);
            Monsters.ThinkHost(Camera.Position);
            Effects.Step();
            Monsters.StepPrimitives();
            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                // One who has fallen beside the other is left alone.
                if (ListSeat.Count == 1 || Player.HP > 0)
                {
                    Player.CheckDamage(GameRandom);
                }

                Player.StepStatus();
            }

            SelectSeat(ListSeat[0]);
            StepClock();
            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                StepAllyHeal();
            }

            SelectSeat(ListSeat[0]);
            Monsters.CheckDamage();
            Monsters.RandomStones.Step(Monsters.Primitives, Sounds, Monsters.BattleSoundBank, Monsters.PullItems);
            RandomCircles.Step();
            GeoStone.Step(Sounds);
            Monsters.PullItems.ChooseTakers(Monsters.ListPlayer);
            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                Monsters.PullItems.Step(Player, Sounds, Monsters.BattleSoundBank, SystemSoundBank, Bag, ItemTable, MessageTasks, LevelUpInfo);
            }

            Monsters.PullItems.StepSparks();
            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                if (ListSeat.Count == 1 || Player.HP > 0)
                {
                    Monsters.PullItems.CheckGet(Player, Sounds, SystemSoundBank);
                }

                MessageTasks.Step();
                LevelUpInfo.Step();
            }

            Monsters.GunShots.Step();
            BattleEffects.Step();
            StepCameras();
            Sounds.Step();
            Music.StepBattle(GetBattleDistance(), IsBossFloor());
            Music.StepSources(Floor.ListSound, Sounds);
            DamageScores.Step();
            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                StepLowLifeSound();
                StatusBoard.Step(Player.CanOpenMenu);
                LockOnMark.Step();
                StepMiniMap();
                StepMonsterForm();
                StepRidepodDrain();
                if (Player.HP <= 0 || Player.IsFormSpent)
                {
                    ++DeadTicks;
                }
            }

            SelectSeat(ListSeat[0]);
            StepLifeGauges();
            StepRedMark();
            StepRescue();
            StepRidepodVoice();
            ++FloorTask.Ticks;
            FloorTitle.Step();
            if (HealingSpring != null)
            {
                HealingSpring.Step();
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                UseHealingSpring();
            }

            StepSharedMap();
            StepPlaces();
        }

        /// <summary>
        /// The places where a player walks: their maps, their people, and the characters their events left there.
        /// </summary>
        private void StepPlaces()
        {
            List<TownPlace> ListSteppedPlace = new List<TownPlace>();
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.IsBusy || ListSteppedPlace.Contains(Seat.Place))
                {
                    continue;
                }

                ListSteppedPlace.Add(Seat.Place);
                SelectSeat(Seat);
                StepPlace();
                StepPeople();
            }

            SelectSeat(ListSeat[0]);
        }

        private void StepPeople()
        {
            bool IsEventRunning = IsEventRunningHere();
            if (ActiveTownRoom != null)
            {
                if (!IsEventRunning)
                {
                    PeopleOfMap.Step(StoryEvents.Scene, Floor.Collision);
                }

                MapSavePoint.MoveNear(Player.Position);
            }

            if (IsEventRunning && !IsEventWaitingHere())
            {
                // The talk of the other player moves them.
                return;
            }

            if (StoryEvents.AreCharactersStaying())
            {
                StoryEvents.Scene.StepCharacters(Sounds);
            }

            StoryEvents.Scene.Fade.Step();
        }

        /// <summary>
        /// A character whose player reads its menus breathes where it stands; an event moves its own.
        /// </summary>
        private void StandStill()
        {
            if (FloorEventStep != FloorEventSteps.None || Monsters.IsPlayerPaused)
            {
                return;
            }

            PlayerInput.Clear();
            Player.RunScript(PlayerInput, Floor.Collision);
            Player.Step(Floor.Collision);
        }

        /// <summary>
        /// Each player's camera, which also hears the sounds for it.
        /// </summary>
        private void StepCameras()
        {
            bool IsResetAsked = Monsters.IsCameraResetAsked;
            for (int S = ListSeat.Count - 1; S >= 0; --S)
            {
                SelectSeat(ListSeat[S]);
                Monsters.IsCameraResetAsked = IsResetAsked;
                if (!ListSeat[S].IsBusy)
                {
                    UpdateCamera();
                }
            }

            Sounds.MicrophonePosition = Camera.Position;
            Sounds.MicrophoneDirection = Camera.Target - Camera.Position;
            Sounds.HasSecondMicrophone = ListSeat.Count > 1 && FirstSeat.Place == SecondSeat.Place;
            if (Sounds.HasSecondMicrophone)
            {
                Sounds.SecondMicrophonePosition = SecondSeat.Camera.Position;
                Sounds.SecondMicrophoneDirection = SecondSeat.Camera.Target - SecondSeat.Camera.Position;
            }
        }

        /// <summary>
        /// How near the fight is to whoever is the nearest to it.
        /// </summary>
        private float GetBattleDistance()
        {
            float BattleDistance = float.MaxValue;
            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                BattleDistance = Math.Min(BattleDistance, Monsters.GetBattleDistance(Player.FormUserMonsterId));
            }

            SelectSeat(ListSeat[0]);
            return BattleDistance;
        }

        /// <summary>
        /// The map shows everybody where the party has been.
        /// </summary>
        private void StepMiniMap()
        {
            foreach (ActionCharacter ActivePlayer in Monsters.ListPlayer)
            {
                MiniMap.CheckSight(ActivePlayer.Position);
            }

            if (Bag.IsMapRevealed)
            {
                MiniMap.RevealRooms();
            }
        }

        /// <summary>
        /// The screen and the monsters work for one of the players.
        /// </summary>
        private void SelectSeat(PlayerSeat Seat)
        {
            ActiveSeat = Seat;
            Monsters.Vibration = Seat.Vibration;
            if (Floor != null)
            {
                Monsters.Collision = Floor.Collision;
                Monsters.Floor = Floor;
                Effects.Collision = Floor.Collision;
                Monsters.EventClock = StoryEvents.Stopwatch;
                Effects.EventScene = StoryEvents.Scene;
            }

            if (Seat.Player != null)
            {
                Monsters.Player = Seat.Player;
            }
        }

        /// <summary>
        /// Start on a pad nobody plays with calls the second player in; held, it lets that player go.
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

                if (IsStartPressed && !IsStartHeld && !IsExtra())
                {
                    if (SecondSeat == null)
                    {
                        CreateSecondSeat();
                    }

                    MovePlace(SecondSeat, FirstSeat.Place);
                    SecondSeat.LeftFloor = null;
                    SecondSeat.Pad.SetController(JoiningPad);
                    SecondSeat.Vibration.SetPad(JoiningPad);
                    FirstSeat.Pad.TakeOtherPad(JoiningPad);
                    if (FirstSeat.Pad.HasController)
                    {
                        FirstSeat.Vibration.SetPad(FirstSeat.Pad.Controller);
                    }

                    IsSecondPlayerIn = true;
                    IsMaxFirst = IsMaxOrRidepod(FirstSeat.ActiveMember.Character.Number);
                    SecondStartSeconds = 0;
                    PlaySystemSound(SystemSoundDecide);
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

            // The pad that called the player in is still held then.
            bool IsEventRunning = SecondSeat.FloorEventStep != FloorEventSteps.None;
            if (!IsEventRunning && (SecondStartSeconds >= SecondLeaveSeconds || !SecondPadState.IsConnected))
            {
                LeadWithSeat(FirstSeat);
                IsSecondPlayerIn = false;
                SecondStartSeconds = 0;
                SecondSeat.Vibration.Stop();
                SecondSeat.Pad.RemoveController();
                FirstSeat.Pad.ReturnPads();
                FirstSeat.Vibration.SetPad(PlayerIndex.One);
                IsStartHeld = SecondPadState.IsConnected;
            }
        }

        /// <summary>
        /// The second player's own camera, gauges and menus, made the first time somebody asks to play.
        /// </summary>
        private void CreateSecondSeat()
        {
            SecondSeat = new PlayerSeat(false, new PadVibration());
            SecondSeat.Place = FirstSeat.Place;
            SecondSeat.Vibration.IsEnabled = FirstSeat.Vibration.IsEnabled;
            SelectSeat(SecondSeat);
            Camera = new GridFloorCamera(GraphicsDevice.Viewport.AspectRatio, CameraMinimumDistance, CameraMaximumDistance);
            LensEffects = new ActionEffects(Monsters.Primitives, DicMonsterModelByPath, DicMonsterScriptByPath);
            LensEffects.Monsters = Monsters;
            LensEffects.Sounds = Sounds;
            LensEffects.BattleSoundBank = BattleSoundBank;
            LensEffects.EventScene = StoryEvents.Scene;
            CrossfadeTime = CrossfadeFrames * ScriptFrameSeconds;
            CreateActiveItems();
            CreateSeatBoards();
            CreateSeatMenus();
            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// Both players are on the floor as soon as both can play there; one of them has the whole screen for what is shown on it.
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
                PlayerSeat LeadSeat = FirstSeat;
                if (!IsStepShared(SecondSeat) || Fishing.IsOpen)
                {
                    LeadSeat = SecondSeat;
                }

                LeadWithSeat(LeadSeat);
            }

            if (ListSeat.Count == SeatCount)
            {
                IsMaxFirst = IsMaxOrRidepod(FirstSeat.ActiveMember.Character.Number);
            }

            FirstSeat.Pad.Helper = null;
            if (SecondSeat != null)
            {
                SecondSeat.Pad.Helper = null;
            }

            if (IsSecondPlayerIn && !GamePad.GetState(SecondSeat.Pad.Controller).IsConnected)
            {
                // The first player ends the talk of a second one whose pad is gone.
                SecondSeat.Pad.Helper = FirstSeat.Pad;
            }

            // Either player goes on with the words of a scene; what the second one does on the whole screen, the first one can do too.
            if (IsSecondPlayerIn && ListSeat.Count < SeatCount)
            {
                if (ListSeat[0] == SecondSeat)
                {
                    SecondSeat.Pad.Helper = FirstSeat.Pad;
                }
                else if (FirstSeat.FloorEventStep == FloorEventSteps.Story && SecondSeat.Pad.Helper == null)
                {
                    FirstSeat.Pad.Helper = SecondSeat.Pad;
                }
            }
        }

        private PlayerSeat GetOtherSeat(PlayerSeat Seat)
        {
            if (Seat == FirstSeat)
            {
                return SecondSeat;
            }

            return FirstSeat;
        }

        /// <summary>
        /// Both play in the dungeons and the towns, outside of the scenes and the games of the story. A boss that keeps the party from changing its character
        /// still meets both.
        /// </summary>
        private bool IsFloorShared()
        {
            if (Player == null || IsExtra() || StoryEvents.Scene.Spheda.IsPlaying || Fishing.IsOpen || SaveMenu.IsOpen || FloorMap.IsOpen || AquariumMenu.IsOpen
                || RaceFishMenu.IsOpen || IsKeywordAsked || GetOtherMember() == null)
            {
                return false;
            }

            if (ListSeat.Count < SeatCount)
            {
                bool IsFree = FloorEventStep == FloorEventSteps.None || (FloorEventStep == FloorEventSteps.Story && IsStepShared(ActiveSeat));
                return IsFree && (Player.HP > 0 || DeadTicks == 0);
            }

            return IsStepShared(FirstSeat) && IsStepShared(SecondSeat);
        }

        /// <summary>
        /// The event of a player leaves the other one its part of the screen.
        /// </summary>
        private bool IsStepShared(PlayerSeat Seat)
        {
            switch (Seat.FloorEventStep)
            {
                case FloorEventSteps.None:
                case FloorEventSteps.MonsterTalk:
                case FloorEventSteps.CircleRefused:
                case FloorEventSteps.CircleCoin:
                case FloorEventSteps.Treasure:
                case FloorEventSteps.FloorNotice:
                case FloorEventSteps.VillageHouse:
                case FloorEventSteps.HouseDoor:
                case FloorEventSteps.TownBox:
                case FloorEventSteps.BookNotice:
                    return true;

                case FloorEventSteps.Story:
                    // A talk that turns into a scene takes the whole screen for its rest.
                    StoryEventPlayer SeatEvents = Seat.Place.StoryEvents;
                    bool IsFadeShared = Seat.Place == GetOtherSeat(Seat).Place && SeatEvents.Scene.Fade.Opacity > 0f;
                    bool IsSceneEdited = EditedStory.IsPlaying && EditedSeat == Seat;
                    Seat.IsTalking &= !IsSceneEdited && !SeatEvents.Movie.IsShown && !IsFadeShared && !IsStationChoiceOpen;
                    return Seat.IsTalking;

                default:
                    return false;
            }
        }

        /// <summary>
        /// Who is left for the other player: Max and his ridepod or Monica and her form, whichever the one on the floor is not. Null when the story or the
        /// floor's seal keeps that one away.
        /// </summary>
        private ActionPartyMember GetOtherMember()
        {
            int OtherNumber = ActionCharacter.CharacterMax;
            if (IsMaxOrRidepod(ListSeat[0].ActiveMember.Character.Number))
            {
                OtherNumber = ActionCharacter.CharacterMonica;
            }

            if (FloorTask.IsSealedFor(OtherNumber))
            {
                return null;
            }

            return GetJoinedMember(OtherNumber);
        }

        private static bool IsMaxOrRidepod(int CharacterNumber)
        {
            return CharacterNumber == ActionCharacter.CharacterMax || CharacterNumber == ActionCharacter.CharacterRidepod;
        }

        /// <summary>
        /// The other player plays that character, or is in its ridepod or its monster form.
        /// </summary>
        private bool IsPlayedByOther(int CharacterNumber)
        {
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat != ActiveSeat && IsMaxOrRidepod(Seat.ActiveMember.Character.Number) == IsMaxOrRidepod(CharacterNumber))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The other player takes the floor beside the one who is there, each with the character it had before.
        /// </summary>
        private void JoinOtherSeat()
        {
            PlayerSeat LeadSeat = ListSeat[0];
            PlayerSeat JoiningSeat = GetOtherSeat(LeadSeat);
            ActionPartyMember JoiningMember = GetOtherMember();
            if (FloorEventStep == FloorEventSteps.None && IsMaxOrRidepod(ActiveMember.Character.Number) != (IsMaxFirst == LeadSeat.IsFirst))
            {
                ActionPartyMember LeadMember = GetPartyMember(ActionCharacter.CharacterMonica);
                if (IsMaxOrRidepod(JoiningMember.Character.Number))
                {
                    LeadMember = GetPartyMember(ActionCharacter.CharacterMax);
                }

                ChangePartner(LeadMember.Character.Number);
                JoiningMember = GetOtherMember();
            }

            Vector3 LeadPosition = Player.Position;
            float LeadFacing = Player.Facing;
            Vector3 Side = new Vector3((float)Math.Cos(LeadFacing), 0f, -(float)Math.Sin(LeadFacing)) * SecondPlayerSide;
            int LockedTarget = Player.TargetNumber;
            ListSeat.Clear();
            ListSeat.Add(FirstSeat);
            ListSeat.Add(SecondSeat);
            if (JoiningSeat.Place != LeadSeat.Place && JoiningSeat.LeftFloor != JoiningSeat.Place.Floor)
            {
                MovePlace(JoiningSeat, LeadSeat.Place);
            }

            bool IsApart = JoiningSeat.Place != LeadSeat.Place;
            SelectSeat(JoiningSeat);
            ActiveMember = JoiningMember;
            MenuMember = ActiveMember;
            SetActiveWeapons();
            Vector3 JoiningPosition = GetFreePlace(LeadPosition, Side);
            float JoiningFacing = LeadFacing;
            if (JoiningSeat.LeftFloor == Floor && (IsApart || Vector3.Distance(JoiningSeat.LeadPosition, LeadPosition) < KeptPlaceDistance))
            {
                // The other player saved, bought or fished; only what takes the party elsewhere brings them together.
                JoiningPosition = JoiningSeat.LeftPosition;
                JoiningFacing = JoiningSeat.LeftFacing;
            }

            JoiningSeat.LeftFloor = null;
            CreatePlayer(JoiningPosition, JoiningFacing);
            Player.HP = Math.Max(1, ActiveMember.HP);
            Player.TargetNumber = LockedTarget;
            ResetSeat();
            MiniMap.SetFloor(Floor, FloorName, GetMiniMapSheet(FloorName));
            MiniMap.CopySight(LeadSeat.MiniMap);
            MiniMap.Mode = LeadSeat.MiniMap.Mode;
            ActiveFixedCamera = null;
            FixedCameraAge = 0;
            SetPlaceLens();
            Camera.Reset(Player.Position, Player.Facing);
            if (JoiningFacing == LeadFacing && !IsApart)
            {
                Vector3 Aside = Player.Position - LeadPosition;
                Camera.Restore(LeadSeat.Camera.NextPosition + Aside, LeadSeat.Camera.NextTarget + Aside);
            }

            FirstSeat.Player.CharacterId = ActionCollisionPrimitive.PlayerCharacterId;
            SecondSeat.Player.CharacterId = ActionCollisionPrimitive.SecondPlayerCharacterId;
            ListFloorPlayers();
            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// Beside the first player, or on the same spot when a wall or a drop is there.
        /// </summary>
        private Vector3 GetFreePlace(Vector3 Center, Vector3 Side)
        {
            Vector3 Lift = new Vector3(0f, SecondPlayerProbe, 0f);
            for (int T = 0; T < SeatCount; ++T)
            {
                Vector3 HitPosition;
                int PieceNumber;
                Vector3 HitNormal;
                float Ground;
                if (!Floor.Collision.GetSurfaceHit(Center + Lift, Side, DungeonCollision.PlayerMode, out HitPosition, out PieceNumber, out HitNormal)
                    && Floor.Collision.GetGroundHeight(Center + Side + Lift, 0f, DungeonCollision.PlayerMode, out Ground)
                    && Math.Abs(Ground - Center.Y) < SecondPlayerProbe)
                {
                    return new Vector3(Center.X + Side.X, Ground, Center.Z + Side.Z);
                }

                Side = -Side;
            }

            return Center;
        }

        /// <summary>
        /// The active seat with nothing open nor under way.
        /// </summary>
        private void ResetSeat()
        {
            GateStep = GateSteps.None;
            GateTicks = -1;
            GateEvent = null;
            IsGateTouched = false;
            DoorEvent = null;
            DoorTicks = -1;
            RefusalTicks = -1;
            IsRedMarkShown = false;
            FloorEventStep = FloorEventSteps.None;
            IsFormDeathMenu = false;
            ActiveSeat.RescueRate = 0f;
            CrossfadeTimeLeft = 0f;
            LowLifeTicks = 0;
            DeadTicks = 0;
            TickTimeLeft = 0;
            FloorShade = 0f;
            CommandWindow.Close();
            SynthesisMenu.Close();
            ItemMenu.Close();
            PartnerMenu.IsOpen = false;
            MonsterBox.IsOpen = false;
            QuickChange.IsActive = false;
            MainMenu.Close();
            if (ShopMenu.IsOpen)
            {
                Music.EndMenuMusic();
            }

            ShopMenu.CloseAtOnce();
            Inventions.CloseAtOnce();
            OptionMenu.CloseAtOnce();
            HelpMenu.CloseAtOnce();
            WorldMap.CloseAtOnce();
            MonsterBook.CloseAtOnce();
            OpenMemo.CloseAtOnce();
            NamedWeapon = null;
            IsRidepodNamed = false;
            LensEffects.Clear();
            LensEffects.Collision = Floor.Collision;
            StatusBoard.Reset();
            MessageTasks.Clear();
            LevelUpInfo.Clear();
            ClosePhotoCamera();
            ClearLatches();
        }

        /// <summary>
        /// One player goes on alone; the other's character keeps its life and joins again where both can play. Alone already, the party is handed to that
        /// player where it stands.
        /// </summary>
        private void LeadWithSeat(PlayerSeat LeadSeat)
        {
            if (ListSeat.Count < SeatCount && ListSeat[0] == LeadSeat)
            {
                return;
            }

            PlayerSeat LeavingSeat = GetOtherSeat(LeadSeat);
            SelectSeat(LeavingSeat);
            Vector3 LeftPosition = Player.Position;
            float LeftFacing = Player.Facing;
            Vector3 LeftCameraPosition = Camera.NextPosition;
            Vector3 LeftCameraTarget = Camera.NextTarget;
            bool IsAlone = ListSeat.Count < SeatCount;
            LeavingSeat.LeftFloor = null;
            if (!IsAlone)
            {
                LeavingSeat.LeftFloor = Floor;
                LeavingSeat.LeftPosition = LeftPosition;
                LeavingSeat.LeftFacing = LeftFacing;
                LeavingSeat.LeadPosition = LeadSeat.Player.Position;
            }

            if (Player.HP <= 0)
            {
                Player.HP = GetRescuedLife();
            }

            if (FloorEventStep == FloorEventSteps.Story && LeavingSeat.Place != LeadSeat.Place)
            {
                StoryEvents.GiveUp();
            }

            ResetSeat();
            StoreActiveLife();
            Player.Leave();
            Player.RemoveThrowItem();
            ListSeat.Clear();
            ListSeat.Add(LeadSeat);
            SelectSeat(LeadSeat);
            if (IsAlone)
            {
                MovePlace(LeadSeat, LeavingSeat.Place);
                SelectSeat(LeadSeat);
                ResetSeat();
                Player.Position = LeftPosition;
                Player.OldPosition = LeftPosition;
                Player.Facing = LeftFacing;
                Player.Velocity = Vector3.Zero;
                Player.HP = Math.Max(1, ActiveMember.HP);
                Camera.CopyLens(LeavingSeat.Camera);
                Camera.Restore(LeftCameraPosition, LeftCameraTarget);
            }

            if (Player.HP <= 0)
            {
                RaisePlayer();
            }

            Player.CharacterId = ActionCollisionPrimitive.PlayerCharacterId;
            ListFloorPlayers();
            Monsters.ListCameraPosition.Clear();
            Sounds.HasSecondMicrophone = false;
        }

        private int GetRescuedLife()
        {
            return Math.Max(1, (int)(RescuedLifeRate * ActiveMember.MaximumHP));
        }

        /// <summary>
        /// The fallen character of the active seat stands again.
        /// </summary>
        private void RaisePlayer()
        {
            ActionCharacter FallenPlayer = Player;
            FallenPlayer.Leave();
            SetActiveWeapons();
            CreatePlayer(FallenPlayer.Position, FallenPlayer.Facing);
            Player.HP = GetRescuedLife();
            DeadTicks = 0;
            ActiveSeat.RescueRate = 0f;
            StoreActiveLife();
        }

        /// <summary>
        /// One of two who has fallen gets up once the other has stayed by its side long enough.
        /// </summary>
        private void StepRescue()
        {
            if (ListSeat.Count < SeatCount)
            {
                return;
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                PlayerSeat HelperSeat = FirstSeat;
                if (Seat == FirstSeat)
                {
                    HelperSeat = SecondSeat;
                }

                if (Player.HP > 0)
                {
                    ActiveSeat.RescueRate = 0f;
                    continue;
                }

                bool IsHelped = HelperSeat.Player.HP > 0 && DeadTicks >= RescueWaitTicks && Vector3.Distance(HelperSeat.Player.Position, Player.Position) < RescueDistance;
                if (!IsHelped)
                {
                    ActiveSeat.RescueRate = Math.Max(0f, ActiveSeat.RescueRate - RescueStep);
                    continue;
                }

                ActiveSeat.RescueRate += RescueStep;
                if (ActiveSeat.RescueRate >= 1f)
                {
                    RaisePlayer();
                    ShowHealingGlow();
                }
            }

            SelectSeat(ListSeat[0]);
        }

        /// <summary>
        /// A character without life: alone, it leads the party out of the dungeon. Beside another player it lies there until it is helped up, but for Max,
        /// who climbs out of his broken ridepod, and Monica, whose form left her.
        /// </summary>
        private void CheckFallenPlayers()
        {
            if (ListSeat.Count == SeatCount)
            {
                int FallenCount = 0;
                foreach (PlayerSeat Seat in ListSeat)
                {
                    SelectSeat(Seat);
                    if (DeadTicks < DeathTicks)
                    {
                        continue;
                    }

                    if (Player.HP > 0 && !Player.IsFormSpent)
                    {
                        DeadTicks = 0;
                        continue;
                    }

                    int OwnerNumber = ActionCharacter.CharacterMonica;
                    if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
                    {
                        OwnerNumber = ActionCharacter.CharacterMax;
                    }

                    StoreActiveLife();
                    ActionPartyMember Owner = GetPartyMember(OwnerNumber);
                    if (Owner != ActiveMember && ActiveMember.Character.Number != ActionCharacter.CharacterMax && Owner.HP > 0)
                    {
                        ChangePartner(OwnerNumber);
                        DeadTicks = 0;
                    }
                    else
                    {
                        ++FallenCount;
                    }
                }

                SelectSeat(ListSeat[0]);
                if (FallenCount < SeatCount)
                {
                    return;
                }

                LeadWithSeat(FirstSeat);
            }

            if (DeadTicks < DeathTicks)
            {
                return;
            }

            if (ActiveBossRoom != null && StoryEvents.GetFlag(ActiveBossRoom.VictoryFlag) == 0
                && (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod || StoryEvents.IsPartyLocked || IsInCastle()))
            {
                DeadTicks = 0;
                StartStoryEvent(BossRoom.DefeatProgram);
            }
            else
            {
                StartFallenEvent();
            }
        }

        /// <summary>
        /// The menus read the life of both characters from the party.
        /// </summary>
        private void StoreLives()
        {
            if (ListSeat.Count < SeatCount)
            {
                return;
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                SelectSeat(Seat);
                StoreActiveLife();
            }
        }

        /// <summary>
        /// What a player's menu gave the character of the other one: life, conditions gone, another weapon.
        /// </summary>
        private void RefreshOtherPlayer(PlayerSeat ChangingSeat)
        {
            if (ListSeat.Count < SeatCount)
            {
                return;
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat == ChangingSeat)
                {
                    continue;
                }

                SelectSeat(Seat);
                bool IsRaised = Player.HP <= 0 && ActiveMember.HP > 0;
                int NewLife = ActiveMember.HP;
                if (IsRaised)
                {
                    RaisePlayer();
                }

                Player.HP = NewLife;
                Player.MaximumHP = ActiveMember.MaximumHP;
                if (Player.FormBadge == null)
                {
                    Player.DefenseBonus = ActiveMember.DefenseBonus;
                }

                if (MainWeapon != ActiveMember.MainWeapon || SubWeapon != ActiveMember.SubWeapon)
                {
                    SetActiveWeapons();
                    Player.SetWeapons(MainWeapon, SubWeapon, MainWeaponModel, SubWeaponModel);
                }

                Player.WornWeapon = ActiveMember.HeldMainWeapon;
                if (ActiveMember.Character.Number != ActionCharacter.CharacterRidepod)
                {
                    Player.WornSubWeapon = ActiveMember.HeldSubWeapon;
                }
            }

            SelectSeat(ChangingSeat);
        }

        /// <summary>
        /// What tells whether a player changed the bag both share.
        /// </summary>
        private int GetBagState()
        {
            int BagState = 0;
            if (ListSeat.Count < SeatCount)
            {
                return BagState;
            }

            foreach (PartyBagSlot Slot in Bag.ArraySlot)
            {
                BagState = BagState * BagStateFactor + Slot.ItemNumber * BagStateFactor + Slot.Count;
            }

            foreach (OwnedWeapon BagWeapon in PartyGoods.GetBagWeapons())
            {
                BagState = BagState * BagStateFactor + BagWeapon.GetHashCode();
            }

            return BagState;
        }

        /// <summary>
        /// The bag changed under the other player's hand: it lets go of what it carried or was about to do.
        /// </summary>
        private void CheckOtherHand(PlayerSeat ChangingSeat)
        {
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat == ChangingSeat || !Seat.ItemMenu.IsOpen || Seat.ItemMenu.IsLeaving)
                {
                    continue;
                }

                SelectSeat(Seat);
                EndCarry();
                if (NamedWeapon == null && !IsRidepodNamed)
                {
                    CommandWindow.Close();
                    SynthesisMenu.Close();
                }

                ClampItemCursor();
                RefreshItemMarks();
            }

            SelectSeat(ChangingSeat);
        }

        /// <summary>
        /// The keys that leave the game or open something. True when one did.
        /// </summary>
        private bool CheckKeys()
        {
            if (ActivePad.IsLeavePressed())
            {
                if (IsExtra())
                {
                    ReturnToTitle();
                    return true;
                }

                RemoveScreen(this);
                return true;
            }

            if (Tour != null && ActivePad.KeyPressed(TourCardKey))
            {
                TourCard.Open();
                return true;
            }

            if (ActivePad.KeyPressed(VillageEditKey) && ActiveSeat.IsFirst && IsInVillage() && StoryEvents.GetFlag(ActiveVillage.EditFlag) != 0
                && ActiveVillage.Building.Editor.IsEnterAllowed(Player.Position))
            {
                StartVillageEdit();
                return true;
            }

            if (ActivePad.KeyPressed(SaveKey) && Player.CanOpenMenu && Player.HP > 0 && !IsExtra())
            {
                RidepodVoice.Stop(Sounds, RidepodVoicePause);
                Player.RemoveThrowItem();
                SaveMenu.Open(BrightSky2SaveMenu.Modes.Save);
                return true;
            }

            if (ActivePad.KeyPressed(InventionKey) && Player.CanOpenMenu && Player.HP > 0 && PartyGoods.GetCount(DarkCloud2ItemTable.ItemCamera) > 0)
            {
                RidepodVoice.Stop(Sounds, RidepodVoicePause);
                Player.RemoveThrowItem();
                OpenInventions(false);
                return true;
            }

            if (ActivePad.KeyPressed(HelpKey) && Player.CanOpenMenu && Player.HP > 0 && HasHelp())
            {
                RidepodVoice.Stop(Sounds, RidepodVoicePause);
                Player.RemoveThrowItem();
                PlaySystemSound(SystemSoundDecide);
                HelpMenu.Open(Tour != null);
                return true;
            }

            if (CheckMenuKeys())
            {
                return true;
            }

            if (ActivePad.KeyPressed(EyeKey) && Player.CanOpenMenu && Player.HP > 0 && !IsExtra())
            {
                ClearLatches();
                MaxCamera.LookRound(Player.Facing);
                return true;
            }

            if (ActivePad.KeyPressed(Keys.Tab))
            {
                MiniMap.CycleMode();
            }

            // The active item's cursor (the pad's left and right while standing).
            if (Player.CanOpenMenu && ActiveTownRoom == null && (ActivePad.KeyPressed(Keys.D1) || ActivePad.KeyPressed(Keys.D2)))
            {
                int Step = 1;
                if (ActivePad.KeyPressed(Keys.D1))
                {
                    Step = -1;
                }

                ActiveItems.MoveCursor(Step);
                PlaySystemSound(SystemSoundCursor);
            }

            if (ActivePad.KeyPressed(Keys.V) && ActiveTownRoom == null && CanChangePartner())
            {
                StartQuickChange(false);
                return true;
            }

            if (ActivePad.KeyPressed(Keys.B) && ActiveTownRoom == null && CanChangePartner())
            {
                StartQuickChange(true);
                return true;
            }

            if (ActivePad.IsNewFloorPressed() && !IsExtra())
            {
                BuildFloor(GameRandom.Next());
                return true;
            }

            return false;
        }

        /// <summary>
        /// The keys of the main menu and of the partner menu, which also open while the other player reads its own. True when one did.
        /// </summary>
        private bool CheckMenuKeys()
        {
            if (ActivePad.KeyPressed(Keys.W) && Player.CanOpenMenu && Player.HP > 0 && FreeRaceMenu == null)
            {
                RidepodVoice.Stop(Sounds, RidepodVoicePause);
                Player.RemoveThrowItem();
                StatusBoard.HideForMenu();
                if (IsExtra())
                {
                    OpenItemPage();
                }
                else
                {
                    OpenMainMenu();
                }

                return true;
            }

            if (ActivePad.KeyPressed(Keys.R) && Player.CanOpenMenu && Player.HP > 0 && CanChangePartner())
            {
                OpenPartnerMenu();
                return true;
            }

            return false;
        }

        /// <summary>
        /// What waits for the player where it stands. True when it started.
        /// </summary>
        private bool CheckFloorEvents()
        {
            IsRedMarkShown = false;
            if (Tour != null)
            {
                return CheckSpheda();
            }

            if (CheckRandomCircle())
            {
                return true;
            }

            if (GetActiveRoom() != null)
            {
                if (CheckStoryBox() || (ActiveTownRoom != null && (CheckHouseDoor() || CheckTownBox() || CheckBook() || CheckSavePoint() || CheckTimeGate()
                    || CheckTalk() || CheckSindain())))
                {
                    IsRedMarkShown = false;
                    return true;
                }
            }
            else if (Dungeon.EntryProgram != GridDungeon.NoProgram)
            {
                if (CheckFloorBox())
                {
                    IsRedMarkShown = false;
                    return true;
                }
            }
            else if (CheckGateEvent() || CheckDoorEvent())
            {
                IsRedMarkShown = false;
                return true;
            }

            if ((ActiveTownRoom == null && CheckGuides()) || CheckGeoStone())
            {
                IsRedMarkShown = false;
                return true;
            }

            if (CheckTreasureBox() || CheckSpheda())
            {
                return true;
            }

            if (CheckMonsterTalk())
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// The camera at Max's eye: Cancel puts it down. The eye alone closes with its key too.
        /// </summary>
        private void UpdatePhotoCamera()
        {
            if (ActivePad.KeyPressed(Keys.W) && !MaxCamera.IsLookingRound)
            {
                OpenInventions(true);
                return;
            }

            if (ActivePad.InputCancelPressed() || !Player.CanOpenMenu || Player.HP <= 0 || (MaxCamera.IsLookingRound && ActivePad.KeyPressed(EyeKey)))
            {
                ClosePhotoCamera();
            }
        }

        /// <summary>
        /// A model of the fishing's own pack.
        /// </summary>
        private CharacterModel GetTackleModel(string TackleName)
        {
            return GetMonsterModel(DarkCloud2FishingContent.GetTackleModelPath(TackleName));
        }

        private bool IsRodHeld()
        {
            ActionPartyMember Max = GetPartyMember(ActionCharacter.CharacterMax);
            return Max != null && DarkCloud2FishingRod.IsRod(Max.HeldMainWeapon);
        }

        /// <summary>
        /// CheckFishCondition: no rod in three places of the story, nor on a floor whose monsters are left.
        /// </summary>
        private bool CanFish()
        {
            if (ActiveTownRoom != null)
            {
                return Array.IndexOf(ArrayNoFishingMap, ActiveTownRoom.MapNumber) < 0;
            }

            return ActiveBossRoom == null && FloorTask.IsBattleClear;
        }

        /// <summary>
        /// sgInitFishing or sgRestartFishing once the menu closes with a rod in Max's hand, sgExitFishing when it closes without one.
        /// </summary>
        private void RefreshFishing()
        {
            if (!IsRodHeld())
            {
                if (Fishing.IsOpen)
                {
                    Fishing.Close();
                    RestartPlayer();
                }

                ReplacedWeapon = null;
                return;
            }

            // The angler has the whole screen.
            LeadWithSeat(ActiveSeat);
            Fishing.SetSeat(Camera, Monsters.Vibration);
            OwnedWeapon Rod = ActiveMember.HeldMainWeapon;
            bool IsLureRod = new DarkCloud2FishingRod(Rod).IsLureRod;
            PartyBagSlot Bait = Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodBait];
            float LureLength = 0f;
            FishingView.BaitModel = null;
            if (IsLureRod)
            {
                Bait = Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodLure];
                if (!Bait.IsEmpty)
                {
                    int Lure = DarkCloud2FishTable.GetBait(Bait.ItemNumber) - DarkCloud2FishTable.FirstLure;
                    FishingView.BaitModel = GetTackleModel(DarkCloud2FishingContent.ArrayLureName[Lure]);
                    LureLength = OtherLureLength;
                    if (Lure == 0 && FishingView.BaitModel.HasNode(LureEndFrame))
                    {
                        LureLength = FishingView.BaitModel.GetNodeMatrix(LureEndFrame).Translation.Length();
                    }
                }
            }
            else if (!Bait.IsEmpty)
            {
                FishingView.BaitModel = GetItemModel(Bait.ItemNumber);
            }

            Player.PoseModel(ActiveMember.Model);
            Matrix HandWorld;
            Player.GetObjectWorld(DarkCloud2FishingGame.RodFrame, out HandWorld);
            DarkCloud2RodModel RodModel = FishingView.GetRod(IsLureRod);
            Fishing.Start(Player, Rod, GetMapNumber(), (int)EventHour, ActiveTownRoom == null, SystemSoundBank, LureLength, RodModel.GetStart(HandWorld),
                RodModel.GetTip(HandWorld));
        }

        /// <summary>
        /// The fishing ends: Max takes back the weapon he had, or another of his when it is gone.
        /// </summary>
        private void EndFishing()
        {
            if (!Fishing.IsOpen)
            {
                return;
            }

            Fishing.Close();
            int Replacement = ActiveMember.ListBagWeapon.IndexOf(ReplacedWeapon);
            for (int W = 0; W < ActiveMember.ListBagWeapon.Count && Replacement < 0; ++W)
            {
                OwnedWeapon BagWeapon = ActiveMember.ListBagWeapon[W];
                if (!DarkCloud2FishingRod.IsRod(BagWeapon) && !ActiveMember.IsSubWeaponFile(BagWeapon.Definition.RelativePath))
                {
                    Replacement = W;
                }
            }

            if (Replacement >= 0)
            {
                EquipFromBag(ActiveMember, Replacement);
            }
            else
            {
                ActiveMember.ListBagWeapon.Add(ActiveMember.HeldMainWeapon);
                ActiveMember.HeldMainWeapon = null;
            }

            ReplacedWeapon = null;
            RestartPlayer();
        }

        /// <summary>
        /// Max as he stands, back to his own moves.
        /// </summary>
        private void RestartPlayer()
        {
            ActionCharacter OldPlayer = Player;
            SetActiveWeapons();
            CreatePlayer(OldPlayer.Position, OldPlayer.Facing);
            Player.HP = OldPlayer.HP;
            Player.TargetNumber = OldPlayer.TargetNumber;
            Player.IsLockedOn = OldPlayer.IsLockedOn;
        }

        /// <summary>
        /// While he walks with his rod Max can open the menu, or put the rod away. True when the menu opened.
        /// </summary>
        private bool CheckFishingKeys()
        {
            if (Fishing.Mode == DarkCloud2FishingGame.Modes.Walk)
            {
                if (ActivePad.KeyPressed(Keys.W))
                {
                    OpenItemPage();
                    StatusBoard.HideForMenu();
                    return true;
                }

                if (ActivePad.InputCancelPressed())
                {
                    EndFishing();
                    PlaySystemSound(SystemSoundCancel);
                    return true;
                }
            }

            if (ActivePad.InputCancelPressed())
            {
                IsCancelLatched = true;
            }

            if (ActivePad.InputCommand1Pressed())
            {
                IsZoomLatched = true;
            }

            return false;
        }

        /// <summary>
        /// The events of the place that start by themselves when Max walks into them; none asks for a button while he fishes.
        /// </summary>
        private bool CheckFishingEvents()
        {
            if (Fishing.Mode != DarkCloud2FishingGame.Modes.Walk)
            {
                return false;
            }

            bool IsConfirmKept = IsConfirmLatched;
            IsConfirmLatched = false;
            bool IsStarted = CheckFloorEvents();
            IsConfirmLatched = IsConfirmKept;
            IsRedMarkShown = false;
            if (IsStarted)
            {
                EndFishing();
            }

            return IsStarted;
        }

        /// <summary>
        /// The scene of the swamp's pond, and the menu for a catch the bag had no room for.
        /// </summary>
        private bool CheckFishingRequests()
        {
            if (!Fishing.IsOpen)
            {
                return false;
            }

            if (Fishing.RequestedEvent != DarkCloud2FishingGame.NoEvent)
            {
                int Program = Fishing.RequestedEvent;
                EndFishing();
                StartStoryEvent(Program);
                return true;
            }

            if (Fishing.IsMenuAsked && Fishing.Mode == DarkCloud2FishingGame.Modes.Walk)
            {
                Fishing.IsMenuAsked = false;
                OpenItemPage();
                StatusBoard.HideForMenu();
                return true;
            }

            return false;
        }

        /// <summary>
        /// The pad for one tick of the fishing. The stick is read by sides, and also turned by the camera to walk.
        /// </summary>
        private void ReadFishingPad()
        {
            DarkCloud2FishingPad Pad = Fishing.Pad;
            Pad.IsActionPressed = IsConfirmLatched;
            Pad.IsReelHeld = ActivePad.InputConfirmHold();
            Pad.IsFastReelHeld = ActivePad.InputCommand2Hold();
            Pad.IsCancelPressed = IsCancelLatched;
            Pad.IsZoomPressed = IsZoomLatched;
            ClearLatches();
            ReadStick();
            Pad.StickX = PlayerInput.StickX;
            Pad.StickY = PlayerInput.StickY;
            Vector3 Direction = GetStickDirection();
            Pad.MoveX = Direction.X;
            Pad.MoveZ = Direction.Z;
            Pad.CameraTurn = GetCameraTurn();
        }

        private void StepFishing()
        {
            Fishing.Step(Floor.Collision, Floor.CameraCollision);
            IsRedMarkShown = Fishing.IsBiteShown;

            if (Fishing.CaughtKind != null)
            {
                FishingView.FishModel = GetMonsterModel(DarkCloud2FishingContent.GetFishModelPath(Fishing.CaughtKind.FileName));
            }

            Player.PoseModel(ActiveMember.Model);
            Matrix HandWorld;
            Player.GetObjectWorld(DarkCloud2FishingGame.RodFrame, out HandWorld);
            DarkCloud2RodModel Rod = FishingView.GetRod(Fishing.IsLureRod);
            Fishing.StepLine(Rod.GetStart(HandWorld), Rod.GetSecond(HandWorld));
        }

        private void DrawFishingHelp(CustomSpriteBatch g)
        {
            string Text = "W menu, Z put the rod away, Q/E camera.";
            switch (Fishing.Help)
            {
                case DarkCloud2FishingGame.Helps.Start:
                    Text = "X start fishing, " + Text;
                    break;

                case DarkCloud2FishingGame.Helps.Cast:
                    Text = "X cast, up/down how far, left/right turn, Z stop.";
                    break;

                case DarkCloud2FishingGame.Helps.NoCast:
                    Text = "Up/down how far, left/right turn, Z stop.";
                    break;

                case DarkCloud2FishingGame.Helps.WaitBait:
                    Text = "Down/left/right pull when it bites, X reel in, D reel faster, A look at the float.";
                    break;

                case DarkCloud2FishingGame.Helps.WaitLure:
                    Text = "Down/left/right move the lure and pull when it bites, X reel in, D reel faster.";
                    break;

                case DarkCloud2FishingGame.Helps.Battle:
                    Text = "X reel in, down/left/right pull; do not let the line get too tight.";
                    break;

                case DarkCloud2FishingGame.Helps.None:
                    if (Fishing.Mode != DarkCloud2FishingGame.Modes.Walk)
                    {
                        return;
                    }

                    break;
            }

            TextHelper.DrawText(g, Text, new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
        }

        private void ClosePhotoCamera()
        {
            if (!MaxCamera.IsOpen)
            {
                return;
            }

            MaxCamera.Close();
            Camera.SetProjection(GridFloorCamera.ProjectionScale);
            Camera.Restore(Camera.NextPosition, Camera.NextTarget);
        }

        /// <summary>
        /// IsTakePhoto: Max holds the camera, on a floor the item under the cursor, in a town in any of his active slots.
        /// </summary>
        private bool HasCameraReady()
        {
            if (ActiveMember.Character.Number != ActionCharacter.CharacterMax || !Player.CanOpenMenu || Player.HP <= 0)
            {
                return false;
            }

            if (ActiveTownRoom == null)
            {
                PartyBagSlot ActiveSlot = ActiveItems.GetSlot();
                return ActiveSlot != null && ActiveSlot.ItemNumber == DarkCloud2ItemTable.ItemCamera;
            }

            foreach (PartyBagSlot OwnSlot in Bag.GetActiveItems(ActionCharacter.CharacterMax))
            {
                if (OwnSlot.ItemNumber == DarkCloud2ItemTable.ItemCamera)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The camera's tick in place of the player's (LoopTakePhoto and InitEyeCamera's sticks).
        /// </summary>
        private void StepPhotoCamera()
        {
            if (IsCancelLatched)
            {
                ClearLatches();
                ClosePhotoCamera();
                return;
            }

            if (IsSquareLatched)
            {
                MaxCamera.Shoot(Photos);
            }

            ClearLatches();
            float ZoomStick = 0f;
            if (ActivePad.KeyHold(Keys.E))
            {
                ZoomStick += 1f;
            }

            if (ActivePad.KeyHold(Keys.Q))
            {
                ZoomStick -= 1f;
            }

            MaxCamera.Look(Player.Position, PlayerInput.StickX, PlayerInput.StickY,
                Options.GetChoice(DarkCloud2Options.Lines.CameraPitch) != 0, ZoomStick);
            Camera.ShowEvent(MaxCamera.Position, MaxCamera.Position + MaxCamera.GetDirection() * EyeTargetDistance, MaxCamera.ProjectionScale);
            if (ActiveTownRoom == null || MaxCamera.IsLookingRound)
            {
                return;
            }

            float PersonDistance;
            bool IsAimedAt;
            PhotoFinder Finder = new PhotoFinder(Camera);
            MapPerson SeenPerson = Finder.GetPerson(PeopleOfMap, StoryEvents.Scene, out PersonDistance, out IsAimedAt);
            if (SeenPerson != null)
            {
                SeenPerson.Pose(StoryEvents.Scene.GetCharacter(SeenPerson.GetCharacter()), Camera.Position);
            }
        }

        /// <summary>
        /// DrawTakePhoto's shutter: the picture without the player and the marks, what it shows, and its place in the album.
        /// </summary>
        private void TakePhoto(CustomSpriteBatch g)
        {
            Matrix ScreenProjection = Camera.Projection;
            Viewport ScreenView = GraphicsDevice.Viewport;
            RenderTargetBinding[] ArrayBinding = GraphicsDevice.GetRenderTargets();
            Camera.Projection = PhotoLens.GetProjection(ScreenProjection);
            GraphicsDevice.SetRenderTarget(Lens.PictureTarget);
            ActiveScreenTarget = Lens.PictureTarget;
            IsPhotoDrawn = true;
            DrawScreen(g);
            g.End();
            IsPhotoDrawn = false;
            ActiveScreenTarget = null;
            float ShownDistance = Lens.MeasureDistance(LastGameTime, ModelEffect, Floor, Camera);
            Camera.Projection = ScreenProjection;
            GraphicsDevice.SetRenderTargets(ArrayBinding);
            GraphicsDevice.Viewport = ScreenView;
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);

            PhotoFinder Finder = new PhotoFinder(Camera);
            PhotoSubject Subject;
            if (ActiveTownRoom != null)
            {
                Subject = Finder.GetTownSubject(Floor, Sky, EventHour, GetMapNumber(), PeopleOfMap, StoryEvents.Scene, ShownDistance);
            }
            else
            {
                Subject = Finder.GetFloorSubject(Floor, Sky, EventHour, Monsters, ShownDistance);
            }

            Photo NewPhoto = new Photo(GetMapNumber(), Subject, Lens.ReadPicture());
            Photos.ArrayPhoto[PhotoRecord.GetFreeSlot(Photos.ArrayPhoto)] = NewPhoto;
            PlaySystemSound(SystemSoundShutter);
            if (Subject.HasIdea())
            {
                PlaySystemSound(SystemSoundIdea);
            }

            string PhotoTitle = PhotoTitles.GetName(NewPhoto);
            MaxCamera.ShowShot(NewPhoto, PhotoTitle, PhotoTitle != string.Empty && Photos.CountShot(NewPhoto));
        }

        /// <summary>
        /// The party changes in the dungeon only, where its story lets it.
        /// </summary>
        private bool CanChangePartner()
        {
            return !StoryEvents.IsPartyLocked && !IsExtra();
        }

        /// <summary>
        /// battle_area.boss_map: a boss is on the floor, and the mini map shows no marks (CMiniMapSymbol::DrawSymbol).
        /// </summary>
        private bool IsBossFloor()
        {
            foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
            {
                if (ActiveMonster.State != ActionMonster.StateNone && ActiveMonster.Definition.IsBoss)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The townsperson slot of the partner menu: the next one of npc1.cfg who joined the party goes along with it (PARTY_CHARA_STATUS_IN_PARTY) with all
        /// their ability points; after the last none does.
        /// </summary>
        private void ChooseNextAlly()
        {
            List<DarkCloud2Townsperson> ListRecruit = new List<DarkCloud2Townsperson>();
            foreach (DarkCloud2Townsperson ActiveTownsperson in Townspeople.ListTownsperson)
            {
                if (StoryEvents.Recruits.HasJoined(ActiveTownsperson.Number))
                {
                    ListRecruit.Add(ActiveTownsperson);
                }
            }

            int Next = 0;
            for (int R = 0; R < ListRecruit.Count; ++R)
            {
                if (ListRecruit[R].Number == Bag.AllyNumber)
                {
                    Next = R + 1;
                }
            }

            int LeavingNumber = Bag.AllyNumber;
            Bag.AllyNumber = 0;
            Bag.AllyPoints = 0;
            if (Next < ListRecruit.Count)
            {
                Bag.AllyNumber = ListRecruit[Next].Number;
                Bag.AllyPoints = ListRecruit[Next].MaximumPoints;
            }

            if (ActiveTownRoom != null && ActiveTownRoom.HasPassengers())
            {
                StoryEvents.ShowPassenger(LeavingNumber, true);
                StoryEvents.ShowPassenger(Bag.AllyNumber, false);
            }

            PartnerMenu.AllyText = GetAllyText();
        }

        /// <summary>
        /// The townsperson's name and ability points (Name, then Points: left/most), or empty for none.
        /// </summary>
        private string GetAllyText()
        {
            DarkCloud2Townsperson Ally = Townspeople.GetTownsperson(Bag.AllyNumber);
            if (Ally == null)
            {
                return string.Empty;
            }

            return Ally.Name + "\nPoints " + Bag.AllyPoints + "/" + Ally.MaximumPoints;
        }

        /// <summary>
        /// IsEventRun's npc_heal_cnt and UseNPCPoint: while the character stands on the ground with life (not in the ridepod), every 150 ticks
        /// the townsperson 10 gives back 5% of the most life when some is missing, using the points of its fourth ability.
        /// </summary>
        private void StepAllyHeal()
        {
            if (Player.HP <= 0 || !Player.IsOnGround || ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                return;
            }

            ++AllyHealTicks;
            if (AllyHealTicks <= AllyHealPeriod)
            {
                return;
            }

            AllyHealTicks = 0;
            DarkCloud2Townsperson Ally = Townspeople.GetTownsperson(Bag.AllyNumber);
            if (Ally == null || Bag.AllyNumber != PartyBag.AllyHealer || Player.HP >= ActiveMember.MaximumHP || FloorTask.IsHealingSealed())
            {
                return;
            }

            int Cost = Ally.ArrayAbilityCost[AllyHealAbility];
            if (Bag.AllyPoints < Cost)
            {
                return;
            }

            Bag.AllyPoints -= Cost;
            AllyHealFraction += AllyHealRate * ActiveMember.MaximumHP;
            int Heal = (int)AllyHealFraction;
            AllyHealFraction -= Heal;
            Player.HP = Math.Min(ActiveMember.MaximumHP, Player.HP + Heal);
        }

        /// <summary>
        /// CheckMapEvent for the gate, each frame on the floor: the button pressed this frame gives the check (touch, Confirm, Square); the
        /// gate's event starts when the character, under the player's control, stands in its box. Returns whether it started.
        /// </summary>
        private bool CheckGateEvent()
        {
            GridPlacedEvent TouchedEvent = null;
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                if (ActiveEvent.EventNumber == GateEventNumber && ActiveEvent.Contains(Player.Position))
                {
                    TouchedEvent = ActiveEvent;
                }
            }

            if (TouchedEvent == null)
            {
                IsGateTouched = false;
                return false;
            }

            if (!Player.CanOpenMenu || Player.HP <= 0)
            {
                return false;
            }

            GateEvent = TouchedEvent;
            IsRedMarkShown = true;
            if (!IsGateOpen)
            {
                if (IsSquareLatched)
                {
                    ClearLatches();
                    OpenGateItemChoice();
                    return true;
                }

                if (IsConfirmLatched)
                {
                    ClearLatches();
                    GateStep = GateSteps.Locked;
                    CommandWindow.OpenNotice(DungeonMessages.GetText(GateLockedMessage));
                    return true;
                }

                return false;
            }

            bool IsTouchAgain = IsGateTouched && !IsConfirmLatched && !IsSquareLatched;
            IsGateTouched = true;
            if (IsTouchAgain)
            {
                return false;
            }

            ClearLatches();
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                GateStep = GateSteps.Refused;
                CommandWindow.OpenNotice(DungeonMessages.GetText(GateRidepodMessage));
                return true;
            }

            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster)
            {
                GateStep = GateSteps.Refused;
                CommandWindow.OpenNotice(DungeonMessages.GetText(GateMonsterMessage));
                return true;
            }

            GateStep = GateSteps.Proceed;
            CommandWindow.OpenAsk(DungeonMessages.GetText(GateProceedMessage));
            return true;
        }

        /// <summary>
        /// CheckMapEvent for the locked room's door (program 348): the red mark in its box, Confirm for its message, Square for the item choice;
        /// Donny opens it at once.
        /// </summary>
        private bool CheckDoorEvent()
        {
            DoorEvent = null;
            foreach (GridPlacedEvent ActiveEvent in Floor.ListEvent)
            {
                if (ActiveEvent.EventNumber == DoorEventNumber && ActiveEvent.Contains(Player.Position))
                {
                    DoorEvent = ActiveEvent;
                }
            }

            if (DoorEvent == null || !Player.CanOpenMenu || Player.HP <= 0)
            {
                return false;
            }

            IsRedMarkShown = true;
            if (!IsConfirmLatched && !IsSquareLatched)
            {
                return false;
            }

            bool IsItemChosen = IsSquareLatched;
            ClearLatches();
            Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
            if (Bag.AllyNumber == DoorHelper)
            {
                GateStep = GateSteps.DoorHelp;
                CommandWindow.OpenNotice(DoorHelpText);
            }
            else if (IsItemChosen)
            {
                GateStep = GateSteps.DoorChooseItem;
                OpenItemChoice();
            }
            else
            {
                GateStep = GateSteps.DoorLocked;
                CommandWindow.OpenNotice(DungeonMessages.GetText(DoorLockedMessage));
            }

            return true;
        }

        private void StartDoorOpening()
        {
            GateStep = GateSteps.None;
            DoorTicks = 0;
            TickTimeLeft = 0;
            StatusBoard.SetStatusBar(false, EventStatusBarSpeed);
            Sounds.Play(GateSoundBank, GateSoundBar);
            MiniMap.OpenDoor(DoorEvent.Column, DoorEvent.Row);
        }

        /// <summary>
        /// One tick of func_46040: the door rises while the camera swings round behind it (_CTRLC_ROT_BACK of the event's turn less a half turn).
        /// </summary>
        private void StepDoorOpening()
        {
            ++DoorTicks;
            Floor.MovePiece(DoorEvent, DoorPiece, new Vector3(0f, DoorRise * DoorTicks / DoorTicksLength, 0f));
            Camera.FaceBehind(DoorEvent.GetAngle());
            UpdateCamera();
            StatusBoard.Step(false);
            if (DoorTicks >= DoorTicksLength)
            {
                Floor.OpenDoor(DoorEvent, DoorCollisionPiece, DoorCameraPiece);
                StatusBoard.SetStatusBar(true, EventStatusBarSpeed);
                DoorEvent = null;
                DoorTicks = -1;
            }
        }

        /// <summary>
        /// The red mark's bob a tick (CRedMarkModel::Step).
        /// </summary>
        private void StepRedMark()
        {
            RedMarkAngle += RedMarkTurn;
            if (RedMarkAngle > 0f)
            {
                RedMarkAngle -= MathHelper.Pi;
            }
        }

        private void DrawRedMark()
        {
            if (!IsRedMarkShown || RedMarkModel == null || FloorEventStep != FloorEventSteps.None || GateStep != GateSteps.None || DoorTicks >= 0 || GateTicks >= 0)
            {
                return;
            }

            Vector3 MarkPosition = Player.Position + new Vector3(0f, RedMarkHeightRate * Player.BodyHeight + RedMarkBob * (float)Math.Sin(RedMarkAngle), 0f);
            DrawRedMarkAt(MarkPosition);
        }

        /// <summary>
        /// CScene::DrawExclamationMark: the red mark over the monsters whose script asks for it.
        /// </summary>
        private void DrawMonsterMarks()
        {
            if (RedMarkModel == null)
            {
                return;
            }

            foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
            {
                if (ActiveMonster.IsMarked && ActiveMonster.State != ActionMonster.StateNone && ActiveMonster.ViewState != ActionMonster.ViewOut)
                {
                    float MarkHeight = 0f;
                    if (ActiveMonster.BodyHeight > 0f)
                    {
                        MarkHeight = MonsterMarkHeightRate * ActiveMonster.BodyHeight - MonsterMarkDrop;
                    }

                    DrawRedMarkAt(ActiveMonster.Position + new Vector3(0f, MarkHeight, 0f));
                }
            }
        }

        private void DrawRedMarkAt(Vector3 MarkPosition)
        {
            float MarkAngle = (float)Math.Atan2(Camera.Position.X - MarkPosition.X, Camera.Position.Z - MarkPosition.Z);
            RedMarkModel.SetUnlit();
            RedMarkModel.SetColor(new Vector3(LockOnModelColor));
            RedMarkModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection,
                Matrix.CreateRotationY(MarkAngle) * Matrix.CreateTranslation(MarkPosition), 1f);
        }

        private void ClearLatches()
        {
            IsConfirmLatched = false;
            IsSquareLatched = false;
            IsCancelLatched = false;
            IsZoomLatched = false;
        }

        /// <summary>
        /// The gate's event while it runs (DNG_PAUSE: the floor stands still): its message window, or the bar rising.
        /// </summary>
        private void UpdateGate(GameTime gameTime)
        {
            if (GateTicks >= 0)
            {
                TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
                int TickCount = 0;
                while (TickTimeLeft >= TickSeconds && TickCount < MaximumTicksPerUpdate && GateTicks >= 0)
                {
                    TickTimeLeft -= TickSeconds;
                    StepGateOpening();
                    Sounds.Step();
                    ++TickCount;
                }

                PlaySoundRequests();
                return;
            }

            if (DoorTicks >= 0)
            {
                TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
                while (TickTimeLeft >= TickSeconds && DoorTicks >= 0)
                {
                    TickTimeLeft -= TickSeconds;
                    StepDoorOpening();
                    Sounds.Step();
                }

                PlaySoundRequests();
                return;
            }

            bool IsSquarePressed = ActivePad.InputCommand2Pressed();
            ActionCommandWindow.WindowResults Result = CommandWindow.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(), ActivePad.InputLeftPressed(),
                ActivePad.InputRightPressed(), ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
            if (GateStep == GateSteps.Locked && IsSquarePressed)
            {
                CommandWindow.Close();
                OpenGateItemChoice();
                PlaySoundRequests();
                return;
            }

            if (GateStep == GateSteps.DoorLocked && IsSquarePressed)
            {
                CommandWindow.Close();
                GateStep = GateSteps.DoorChooseItem;
                OpenItemChoice();
                PlaySoundRequests();
                return;
            }

            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                PlaySystemSound(SystemSoundCursor);
            }
            else if (Result != ActionCommandWindow.WindowResults.None && GateStep == GateSteps.DoorHelp)
            {
                StartDoorOpening();
            }
            else if (Result == ActionCommandWindow.WindowResults.Yes && GateStep == GateSteps.Proceed)
            {
                PlaySystemSound(SystemSoundDecide);
                GateStep = GateSteps.None;
                LeaveFloor();
            }
            else if (Result != ActionCommandWindow.WindowResults.None && !CommandWindow.IsOpen)
            {
                PlaySystemSound(SystemSoundCancel);
                GateStep = GateSteps.None;
            }

            PlaySoundRequests();
            TickTimeLeft = 0;
        }

        /// <summary>
        /// _GOTO_USE_ITEM(337): the item board chooses one item (CItemSelect); Cancel chooses none.
        /// </summary>
        private void OpenGateItemChoice()
        {
            GateStep = GateSteps.ChooseItem;
            OpenItemChoice();
        }

        /// <summary>
        /// _GOTO_USE_ITEM: the item board over the floor to choose one item for an event.
        /// </summary>
        private void OpenItemChoice()
        {
            RidepodVoice.Stop(Sounds, RidepodVoicePause);
            Player.RemoveThrowItem();
            OpenItemPage();
            ItemMenu.IsSelecting = true;
            StatusBoard.HideForMenu();
        }

        /// <summary>
        /// CItemSelect's choice (CheckUse takes one of the item when it is the one asked for) for the gate, the locked door or a locked treasure
        /// box: another item is refused with a shake of the head; none ends the event.
        /// </summary>
        private void EndItemChoice(int SlotIndex)
        {
            if (FloorEventStep == FloorEventSteps.Story)
            {
                EndEventItemChoice(SlotIndex);
                return;
            }

            GateSteps ChoiceStep = GateStep;
            int KeyItem = BrightSky2Content.GetGateKey(Dungeon.Number - 1, FloorNumber - 1);
            if (FloorEventStep == FloorEventSteps.Treasure)
            {
                KeyItem = DarkCloud2ItemTable.ItemTreasureChestKey;
            }
            else if (ChoiceStep == GateSteps.DoorChooseItem)
            {
                KeyItem = BrightSky2Content.GetDoorKey(Dungeon.Number - 1, FloorNumber - 1);
            }

            ItemMenu.Close();
            TickTimeLeft = 0;
            GateStep = GateSteps.None;
            bool IsKeyUsed = SlotIndex >= 0 && Bag.ArraySlot[SlotIndex].ItemNumber == KeyItem;
            if (IsKeyUsed)
            {
                PlaySystemSound(SystemSoundDecide);
                Bag.ArraySlot[SlotIndex].Remove(1);
            }
            else if (SlotIndex < 0)
            {
                PlaySystemSound(SystemSoundCancel);
            }
            else
            {
                PlaySystemSound(SystemSoundDenied);
                int CharacterNumber = ActiveMember.Character.Number;
                if (CharacterNumber == ActionCharacter.CharacterMax || CharacterNumber == ActionCharacter.CharacterMonica)
                {
                    StartRefusal();
                    return;
                }
            }

            StatusBoard.ShowAfterMenu();
            if (FloorEventStep == FloorEventSteps.Treasure)
            {
                TreasureEvent.EndKeyChoice(IsKeyUsed);
                RunTreasureRequest();
            }
            else if (IsKeyUsed && ChoiceStep == GateSteps.DoorChooseItem)
            {
                StartDoorOpening();
            }
            else if (IsKeyUsed)
            {
                StartGateOpening();
            }
        }

        /// <summary>
        /// The item chosen for a story event, whose script does the rest.
        /// </summary>
        private void EndEventItemChoice(int SlotIndex)
        {
            ItemMenu.Close();
            TickTimeLeft = 0;
            if (IsWeighing)
            {
                EndWeighChoice(SlotIndex);
                return;
            }

            if (SlotIndex < 0)
            {
                PlaySystemSound(SystemSoundCancel);
                StoryEvents.EndItemChoice(0);
                return;
            }

            int ChosenItem = Bag.ArraySlot[SlotIndex].ItemNumber;
            if (!ListEventItem.Contains(ChosenItem))
            {
                PlaySystemSound(SystemSoundDenied);
            }
            else
            {
                PlaySystemSound(SystemSoundDecide);
                if (IsEventItemUsedUp)
                {
                    Bag.ArraySlot[SlotIndex].Remove(1);
                }
            }

            StoryEvents.EndItemChoice(ChosenItem);
        }

        /// <summary>
        /// The contest takes a fish from the wild out of the bag, and tells its size and its weight; anything else cannot be weighed.
        /// </summary>
        private void EndWeighChoice(int SlotIndex)
        {
            if (SlotIndex < 0)
            {
                PlaySystemSound(SystemSoundCancel);
                StoryEvents.Fishing.SetMenuResults(0, -1, 0, 0, 0);
                return;
            }

            PlaySystemSound(SystemSoundDecide);
            PartyBagSlot WeighedSlot = Bag.ArraySlot[SlotIndex];
            DarkCloud2FishKind Kind = DarkCloud2FishTable.GetKindOfItem(WeighedSlot.ItemNumber);
            if (Kind == null || WeighedSlot.Fish.HasFlag(DarkCloud2Fish.FlagRaised))
            {
                StoryEvents.Fishing.SetMenuResults(WeighedSlot.ItemNumber, 0, 0, 0, 0);
                return;
            }

            StoryEvents.Fishing.SetMenuResults(WeighedSlot.ItemNumber, 1, WeighedSlot.Fish.Size, WeighedSlot.Fish.Weight, Kind.BreedSize);
            Bag.Fishing.ListContestEntry.Add(new DarkCloud2ContestEntry(WeighedSlot.ItemNumber, WeighedSlot.Fish.Size, WeighedSlot.Fish.Weight));
            WeighedSlot.Clear();
        }

        private void StartRefusal()
        {
            RefusalTicks = 0;
            IsRedMarkShown = false;
            RefusalStartAngle = Player.Facing;
            Vector3 ToCamera = Camera.Position - Player.Position;
            RefusalTurn = MathHelper.WrapAngle((float)Math.Atan2(ToCamera.X, ToCamera.Z) - RefusalStartAngle);
            Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
        }

        /// <summary>
        /// The refusal while it runs (the floor stands still): the turn to the camera, the shake then the stand (_OBJS_NEXT_MOTION), the turn back;
        /// the status bar returns and a treasure box's event goes on without its key.
        /// </summary>
        private void UpdateRefusal(GameTime gameTime)
        {
            int ShakeTicks = RefusalMaxTicks;
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonica)
            {
                ShakeTicks = RefusalMonicaTicks;
            }

            int BackTick = RefusalTurnTicks + ShakeTicks;
            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            while (TickTimeLeft >= TickSeconds && RefusalTicks >= 0)
            {
                TickTimeLeft -= TickSeconds;
                ++RefusalTicks;
                float TurnRate = Math.Min(1f, RefusalTicks / (float)RefusalTurnTicks);
                if (RefusalTicks > BackTick)
                {
                    TurnRate = 1f - (RefusalTicks - BackTick) / (float)RefusalTurnTicks;
                }

                Player.Facing = MathHelper.WrapAngle(RefusalStartAngle + RefusalTurn * TurnRate);
                if (RefusalTicks == RefusalTurnTicks)
                {
                    Player.Motion.SetMotion(RefusalMotion, ActionMotion.Restart | ActionMotion.Hold);
                }

                Player.Motion.NormalDrive();
                StepFightLeftovers();
                if (Player.Motion.NowMotionName == RefusalMotion && Player.Motion.Status != ActionMotion.StatusBlend && Player.Motion.CheckMotionEnd())
                {
                    Player.Motion.SetMotion(TalkStandMotion, ActionMotion.Restart);
                }

                StatusBoard.Step(false);
                Sounds.Step();
                if (RefusalTicks >= BackTick + RefusalTurnTicks)
                {
                    EndRefusal();
                }
            }

            PlaySoundRequests();
        }

        private void EndRefusal()
        {
            RefusalTicks = -1;
            Player.Facing = RefusalStartAngle;
            StatusBoard.SetStatusBar(true, EventStatusBarSpeed);
            if (FloorEventStep == FloorEventSteps.Treasure)
            {
                TreasureEvent.EndKeyChoice(false);
                RunTreasureRequest();
            }
        }

        private void StartGateOpening()
        {
            IsGateOpen = true;
            IsGateTouched = false;
            GateTicks = 0;
            Floor.MovePiece(GateEvent, GateKeyPiece, Vector3.Zero);
            Sounds.Play(GateSoundBank, GateSoundKey);
        }

        /// <summary>
        /// func_40750 after the key: 20 frames, then the bar's sound and its rise of 80 over 60 frames.
        /// </summary>
        private void StepGateOpening()
        {
            if (GateTicks == GateBarStart)
            {
                Sounds.Play(GateSoundBank, GateSoundBar);
            }

            if (GateTicks >= GateBarStart)
            {
                float Rise = GateBarRise * Math.Min(1f, (GateTicks - GateBarStart) / (float)GateBarTicks);
                Floor.MovePiece(GateEvent, GateBarPiece, new Vector3(0f, Rise, 0f));
            }

            ++GateTicks;
            if (GateTicks > GateBarStart + GateBarTicks)
            {
                GateTicks = -1;
            }
        }

        /// <summary>
        /// _GET_NEXT_FLOOR and _DNG_FLOOR_FINISH: the next floor of the dungeon is open and its map is shown, or the scene of the town that comes first.
        /// </summary>
        private void GoToNextFloor()
        {
            FloorTask.Record.IsCleared = true;
            FloorTask.GetRecord(Dungeon.Map.GetNextFloor(FloorNumber, 0)).IsOpen = true;
            FloorTownEvent TownEvent = FloorTownEvent.GetEvent(Dungeon.Number, FloorNumber, false);
            if (TownEvent != null && StoryEvents.GetFlag(TownEvent.SeenFlag) == 0)
            {
                GoToTownRoom(TownRoom.GetRoom(TownEvent.MapNumber), TownEvent.EventNumber);
                return;
            }

            OpenFloorMap(Dungeon, FloorNumber, true);
        }

        /// <summary>
        /// Another floor of the dungeon; the one past the channel's last battle is the reservoir.
        /// </summary>
        private void GoToFloor(int NewFloorNumber, int Program)
        {
            if (NewFloorNumber == Dungeon.ExitFloorNumber)
            {
                GoToTownRoom(TownRoom.GetRoom(TownRoom.ReservoirMap), TownRoom.ReservoirEvent);
                return;
            }

            FloorTownEvent TownEvent = FloorTownEvent.GetEvent(Dungeon.Number, NewFloorNumber - 1, true);
            if (TownEvent != null && StoryEvents.GetFlag(TownEvent.SeenFlag) == 0)
            {
                FloorNumber = TownEvent.LeftFloorNumber;
                GoToTownRoom(TownRoom.GetRoom(TownEvent.MapNumber), TownEvent.EventNumber);
                return;
            }

            BurnVillage();
            ActiveTownRoom = null;
            FloorNumber = NewFloorNumber;
            EntryProgram = Program;
            GoToPlace();
        }

        /// <summary>
        /// A map of the town; the party stays on the floor it left until it comes back to the dungeon.
        /// </summary>
        private void GoToTownRoom(TownRoom NewRoom, int Program)
        {
            LeftMapNumber = GetMapNumber();
            if (!VillageHouseRoom.IsHouse(NewRoom.MapNumber))
            {
                BurnVillage();
            }

            // The dungeon is still to come after the castle and the circus: the party goes in by its first floor.
            if (ActiveBossRoom != null && ActiveBossRoom.IsBeforeStory())
            {
                FloorNumber = FirstFloorNumber;
            }

            ActiveTownRoom = NewRoom;
            if (NewRoom.MapNumber == TownRoom.SwampMap)
            {
                VisitFloor(SwampFloorNumber);
            }

            EntryProgram = Program;
            GoToPlace();
        }

        /// <summary>
        /// The party keeps its life from a place to the next.
        /// </summary>
        private void GoToPlace()
        {
            GatherPlaces();
            LeadWithSeat(FirstSeat);
            ActiveMember.HP = Player.HP;
            BuildPlaceWithLife();
        }

        private void BuildPlaceWithLife()
        {
            int[] ArrayLife = new int[ListPartyMember.Count];
            for (int M = 0; M < ListPartyMember.Count; ++M)
            {
                ArrayLife[M] = ListPartyMember[M].HP;
            }

            BuildPlace(GameRandom.Next());
            for (int M = 0; M < ListPartyMember.Count; ++M)
            {
                ListPartyMember[M].HP = ArrayLife[M];
            }

            Player.HP = Math.Max(1, ActiveMember.HP);
        }

        /// <summary>
        /// The character standing in the healing spring (CheckRunEvent): on foot, hurt or with a condition, all of its life
        /// comes back and its conditions go, but for the power.
        /// </summary>
        private void UseHealingSpring()
        {
            if (HealingSpring == null)
            {
                return;
            }

            if (Player.HP <= 0 || !Player.IsOnGround || ActiveMember.Character.Number == ActionCharacter.CharacterRidepod
                || (Player.HP >= Player.MaximumHP && !Player.Status.Has(ActionCharacterStatus.Bad))
                || Floor.Collision.GetGroundKind(Player.Position + new Vector3(0f, GroundProbeLift, 0f), 0f, DungeonCollision.PlayerMode) != AreaKindHealing
                || !HealingSpring.Use())
            {
                return;
            }

            Player.HP = Player.MaximumHP;
            Player.Status.Clear(ActionCharacterStatus.Bad);
            StoreActiveLife();
            ShowHealingGlow();
            FloorTask.Actions |= ActionFloorTask.ActionHeal;
        }

        /// <summary>
        /// The glow and the sound of a life given back to the character of the active seat.
        /// </summary>
        private void ShowHealingGlow()
        {
            ActionEffect Glow = Effects.Create(HealingEffectName, ActiveMember.Character, Player.CharacterId, false);
            if (Glow != null)
            {
                Glow.TargetId = Player.CharacterId;
            }

            Player.Palette.Set(0x60, 0xB4, 0xFF, 1, HealingGlowTicks, 0);
            PlaySystemSound(DarkCloud2ItemUse.SoundRecover);
        }

        /// <summary>
        /// CheckRunEvent's DNG_EVENT_FLOOR_CLEAR: no monster left on the floor nor in its boxes, once.
        /// </summary>
        private bool CheckFloorClear()
        {
            if (FloorTask.IsBattleClear || Player.HP <= 0 || Player.IsFormSpent || !Player.IsOnGround
                || Player.Status.Has(ActionCharacterStatus.Immobile) || Monsters.ActiveCount > 0 || TreasureBoxes.GetMimicCount() > 0)
            {
                return false;
            }

            FloorTask.IsBattleClear = true;
            LeadWithSeat(ActiveSeat);
            if (ActiveBossRoom != null)
            {
                StartStoryEvent(BossRoom.ClearProgram);
                return true;
            }

            ClearLatches();
            Player.Velocity = Vector3.Zero;
            StatusBoard.SetStatusBar(false, EventStatusBarSpeed);
            FloorEventStep = FloorEventSteps.FloorClearWait;
            FloorEventTicks = 0;
            TickTimeLeft = 0;
            return true;
        }

        /// <summary>
        /// Program 1500 before its messages: ten frames, then the victory (the ridepod has none).
        /// </summary>
        private void UpdateFloorClear(GameTime gameTime)
        {
            bool IsSkipped = ActivePad.InputCancelPressed();
            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            while (TickTimeLeft >= TickSeconds && (FloorEventStep == FloorEventSteps.FloorClearWait || FloorEventStep == FloorEventSteps.FloorClearScene))
            {
                TickTimeLeft -= TickSeconds;
                if (FloorEventStep == FloorEventSteps.FloorClearScene)
                {
                    if (FloorClear.Step(IsSkipped))
                    {
                        EndFloorClearScene();
                    }
                }
                else
                {
                    ++FloorEventTicks;
                    if (FloorEventTicks >= FloorClearWaitTicks)
                    {
                        StartFloorClearScene();
                    }
                }

                StepFloorEventEffects();
            }

            PlaySoundRequests();
        }

        /// <summary>
        /// What a fight left on the screen goes on while an event holds the floor: the damage numbers and the flash of a hit.
        /// </summary>
        private void StepFightLeftovers()
        {
            DamageScores.Step();
            Player.Palette.Step();
        }

        /// <summary>
        /// What goes on around a floor event: its effects, its sounds and the status bar.
        /// </summary>
        private void StepFloorEventEffects()
        {
            Effects.Step();
            BattleEffects.Step();
            if (HealingSpring != null)
            {
                HealingSpring.Step();
            }

            StepFightLeftovers();
            StatusBoard.Step(false);
            Sounds.MicrophonePosition = Camera.Position;
            Sounds.MicrophoneDirection = Camera.Target - Camera.Position;
            Sounds.Step();
            Music.StepSources(Floor.ListSound, Sounds);
        }

        private void StartFloorClearScene()
        {
            Music.IsBattlePaused = true;
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                AskFloorClearMedals();
                return;
            }

            Player.Leave();
            Player.RemoveThrowItem();
            Player.Trail.Clear();
            SavedCameraPosition = Camera.NextPosition;
            SavedCameraTarget = Camera.NextTarget;
            Music.PlayJingle(BrightSky2Content.FloorClearSoundBank);
            FloorClear.Start(Player, Camera, Sounds);
            StartCrossfade(FloorClearFadeFrames);
            FloorEventStep = FloorEventSteps.FloorClearScene;
        }

        private void EndFloorClearScene()
        {
            FloorClear.End();
            Music.StopJingle();
            Music.PlayMusic(FloorClearMusic);
            Camera.Restore(SavedCameraPosition, SavedCameraTarget);
            StartCrossfade(CrossfadeFrames);
            AskFloorClearMedals();
        }

        /// <summary>
        /// The end of program 1500: the character stands again, then the medals of the time and of the task (_IS_CLEAR_DESTROY, _IS_CLEAR_PRACTICE)
        /// and the floor's own message.
        /// </summary>
        private void AskFloorClearMedals()
        {
            Music.IsBattlePaused = false;
            Player.ResetAction();
            StatusBoard.SetStatusBar(true, EventStatusBarSpeed);
            ActionFloorTask.TimeResults TimeResult = FloorTask.CheckTime(Bag);
            AddMedalNotices(TimeResult, FloorTask.CheckTask(false, Bag));
            FloorTask.Record.IsCleared = true;
            if (FloorTask.IsSealed())
            {
                AddNotice(ArraySealBrokenText[(int)FloorTask.Record.SealType - 1], false);
                FloorTask.BreakSeal();
            }

            AddNotice(DungeonMessages.GetText(FloorClearMessage), false);
            GridFloorDefinition ClearedFloor = DungeonTables.GetFloor(FloorNumber);
            bool IsFishingOpen = ClearedFloor.HasFishing && StoryEvents.GetFlag(FishingFlag) != 0;
            IsSphedaAskDue = ClearedFloor.HasSpheda && StoryEvents.GetFlag(SphedaFlag) != 0 && StartSpheda();
            if (IsSphedaAskDue && IsFishingOpen)
            {
                AddNotice(DungeonMessages.GetText(BothGamesFloorMessage), false);
            }
            else if (IsSphedaAskDue)
            {
                AddNotice(DungeonMessages.GetText(SphedaFloorMessage), false);
            }
            else if (IsFishingOpen)
            {
                AddNotice(DungeonMessages.GetText(FishingFloorMessage), false);
            }

            FloorEventStep = FloorEventSteps.FloorNotice;
            ShowNextNotice();
        }

        /// <summary>
        /// Program 1500 once Spheda is known: the stones leave the floor, then the ball and the distortion come on it.
        /// </summary>
        private bool StartSpheda()
        {
            Monsters.RandomStones.Clear();
            StoryEventSpheda Spheda = StoryEvents.Scene.Spheda;
            SphedaCourse Course = new SphedaCourse(Floor);
            if (!Course.SetUp(Spheda, Monsters, TreasureBoxes, RandomCircles, Player.Position, Dungeon.Number - 1, GameRandom))
            {
                return false;
            }

            StoryEvents.Scene.PlaceSpheda();
            PutSphedaWalls();
            return true;
        }

        /// <summary>
        /// The walls that keep the characters out of the distortion between two shots.
        /// </summary>
        private void PutSphedaWalls()
        {
            if (StoryEvents.Scene.Spheda.IsPlaying)
            {
                Floor.SetEditWalls(SphedaWallName, SphedaWallMesh, Matrix.CreateTranslation(StoryEvents.Scene.Spheda.PinPosition));
            }
        }

        /// <summary>
        /// CSphida::Step on the floor: Confirm near the ball strikes it, Square a little further brings it to the character for one of the shots.
        /// </summary>
        private bool CheckSpheda()
        {
            StoryEventSpheda Spheda = StoryEvents.Scene.Spheda;
            if (!Spheda.IsPlaying || !Player.CanOpenMenu || Player.HP <= 0)
            {
                return false;
            }

            float BallDistance = Vector3.Distance(Player.Position, Spheda.BallPosition);
            if (BallDistance < SphedaShotDistance)
            {
                IsRedMarkShown = true;
                if (IsConfirmLatched)
                {
                    Spheda.PrepareShot(MiniMap.Mode);
                    StartStoryEvent(StoryEventSpheda.ShotProgram);
                    return true;
                }
            }

            bool IsBallAway = BallDistance >= SphedaMoveDistance || Spheda.IsLastChallenge;
            if (!IsSquareLatched || (IsBallAway && Tour == null))
            {
                return false;
            }

            if (IsBallAway)
            {
                StartStoryEvent(SphedaAwayProgram);
                return FloorEventStep == FloorEventSteps.Story;
            }

            int MoveProgram = StoryEventSpheda.MoveProgram;
            if (Spheda.ShotCount < 2)
            {
                MoveProgram = StoryEventSpheda.LastMoveProgram;
            }

            StartStoryEvent(MoveProgram);
            return FloorEventStep == FloorEventSteps.Story;
        }

        /// <summary>
        /// func_12ee8: whether to go to the ball at once.
        /// </summary>
        private void OpenSphedaAsk()
        {
            IsSphedaAskDue = false;
            FloorEventStep = FloorEventSteps.SphedaAsk;
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonica)
            {
                CommandWindow.OpenAsk(MonicaSphedaAskText);
            }
            else
            {
                CommandWindow.OpenAsk(DungeonMessages.GetText(SphedaAskMessage));
            }
        }

        private void UpdateSphedaAsk(GameTime gameTime)
        {
            ActionCommandWindow.WindowResults Result = CommandWindow.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(), ActivePad.InputLeftPressed(),
                ActivePad.InputRightPressed(), ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                Player.Motion.NormalDrive();
                StepFloorEventEffects();
                StoryEvents.Scene.StepCharacters(Sounds);
            }

            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                PlaySystemSound(SystemSoundCursor);
            }
            else if (Result != ActionCommandWindow.WindowResults.None)
            {
                CommandWindow.Close();
                FloorEventStep = FloorEventSteps.None;
                TickTimeLeft = 0;
                ClearLatches();
                if (Result == ActionCommandWindow.WindowResults.Yes)
                {
                    PlaySystemSound(SystemSoundDecide);
                    GoToSpheda();
                }
                else
                {
                    PlaySystemSound(SystemSoundCancel);
                }
            }

            PlaySoundRequests();
        }

        /// <summary>
        /// The character by the ball, in the middle of its part and facing it, pushed out of the treasure boxes.
        /// </summary>
        private void GoToSpheda()
        {
            Vector3 BallPosition = StoryEvents.Scene.Spheda.BallPosition;
            Vector3 Place;
            GridMapTemplate BallPart = Floor.GetNearPart(BallPosition, out Place);
            GridMapPoint PartPoint = BallPart.GetPoint(PartPointName);
            if (PartPoint != null)
            {
                Place += PartPoint.Position;
            }

            ActionTreasureBox NearBox = GetNearTreasureBox(Place);
            for (int P = 0; P < SphedaBoxPushes && NearBox != null; ++P)
            {
                Place = NearBox.Position + Vector3.Normalize(Place - NearBox.Position + new Vector3(1f, 0f, 1f)) * SphedaBoxPush;
                NearBox = GetNearTreasureBox(Place);
            }

            StartCrossfade(CrossfadeFrames);
            Player.Velocity = Vector3.Zero;
            Player.Position = Place;
            Player.OldPosition = Place;
            Player.Facing = (float)Math.Atan2(BallPosition.X - Place.X, BallPosition.Z - Place.Z);
            Camera.SetFollow(Place, MathHelper.WrapAngle(Player.Facing - MathHelper.Pi), SphedaCameraHeight, SphedaCameraDistance);
        }

        /// <summary>
        /// func_114cc: the messages of a floor's two medals.
        /// </summary>
        private void AddMedalNotices(ActionFloorTask.TimeResults TimeResult, ActionFloorTask.TaskResults TaskResult)
        {
            bool IsFirstTime = TimeResult == ActionFloorTask.TimeResults.First;
            bool IsTaskCleared = TaskResult == ActionFloorTask.TaskResults.Cleared;
            if (TimeResult == ActionFloorTask.TimeResults.Record)
            {
                AddNotice(DungeonMessages.GetText(FloorRecordMessage), false);
            }

            if (IsFirstTime && !IsTaskCleared)
            {
                AddNotice(DungeonMessages.GetText(FloorMedalMessage), true);
            }

            if (IsTaskCleared || TaskResult == ActionFloorTask.TaskResults.ClearedAgain)
            {
                AddNotice(DungeonMessages.GetText(FloorTaskMessage + FloorTask.GetTaskMessage()), false);
            }

            if (IsFirstTime && IsTaskCleared)
            {
                AddNotice(FloorTwoMedalsText, true);
            }
            else if (IsTaskCleared)
            {
                AddNotice(DungeonMessages.GetText(FloorMedalMessage), true);
            }
        }

        private void AddNotice(string Text, bool HasMedalSound)
        {
            ListNoticeText.Add(Text);
            ListNoticeMedal.Add(HasMedalSound);
        }

        /// <summary>
        /// Opens the next message; after the last one the floor goes on, or the party goes to the next one.
        /// </summary>
        private void ShowNextNotice()
        {
            if (ListNoticeText.Count > 0)
            {
                CommandWindow.OpenNotice(ListNoticeText[0], FloorNoticeAnchor);
                if (ListNoticeMedal[0])
                {
                    PlaySystemSound(SystemSoundMedal);
                }

                ListNoticeText.RemoveAt(0);
                ListNoticeMedal.RemoveAt(0);
                return;
            }

            if (IsSphedaAskDue)
            {
                OpenSphedaAsk();
                return;
            }

            bool IsLeaving = FloorEventStep == FloorEventSteps.LeaveNotice;
            FloorEventStep = FloorEventSteps.None;
            TickTimeLeft = 0;
            if (IsLeaving)
            {
                GoToNextFloor();
            }
        }

        private void UpdateFloorNotice(GameTime gameTime)
        {
            CommandWindow.Update(false, false, false, false, ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                Player.Motion.NormalDrive();
                StepFloorEventEffects();
            }

            if (!CommandWindow.IsOpen)
            {
                ShowNextNotice();
            }

            PlaySoundRequests();
        }

        /// <summary>
        /// Yes to the next floor (func_449ac): the medal of a floor done without healing is told over a black screen first.
        /// </summary>
        private void LeaveFloor()
        {
            LeadWithSeat(ActiveSeat);
            AddMedalNotices(ActionFloorTask.TimeResults.None, FloorTask.CheckTask(true, Bag));
            FloorEventStep = FloorEventSteps.LeaveNotice;
            ShowNextNotice();
        }

        /// <summary>
        /// The Item page, on the member on the floor. The menus' Max and Monica are read the first time.
        /// </summary>
        private void OpenItemPage()
        {
            if (LensStage == null)
            {
                StoryEventCharacter[] ArrayHuman = { LoadLensHuman(GetPartyMember(ActionCharacter.CharacterMax)),
                    LoadLensHuman(GetPartyMember(ActionCharacter.CharacterMonica)) };
                LensStage = new ItemMenuStage(ArrayHuman);
            }

            StoreActiveLife();
            SynthesisMenu.Close();
            SetMenuMember(ActiveMember);
            ItemMenu.Open(MenuMember.Character.Number);
            RefreshItemMarks();
        }

        private StoryEventCharacter LoadLensHuman(ActionPartyMember Member)
        {
            string PackPath = BrightSky2Content.PhotoMenuPackPath;
            if (Member.Character.Number == ActionCharacter.CharacterMonica)
            {
                PackPath = BrightSky2Content.MonicaMenuPackPath;
            }

            return LoadMenuCharacter(PackPath, PackPath, Member);
        }

        private void SetMenuMember(ActionPartyMember NewMember)
        {
            MenuMember = NewMember;
            LensStage.SetMember(MenuMember, CreateLensMachine());
            LensEffects.Clear();
            UseEffects.Clear();
        }

        /// <summary>
        /// The ridepod or the monster form as it stands in the lens, null for Max and Monica.
        /// </summary>
        private ActionCharacter CreateLensMachine()
        {
            int Number = MenuMember.Character.Number;
            if (Number != ActionCharacter.CharacterRidepod && Number != ActionCharacter.CharacterMonster)
            {
                return null;
            }

            return new ActionCharacter(MenuMember.Character, MenuMember.ActionScript, MenuMember.MainWeapon, MenuMember.SubWeapon, MenuMember.Model,
                MenuMember.ListPartModel, null, null, Monsters, Vector3.Zero, 0f);
        }

        /// <summary>
        /// L1 and R1: the page of the next member of the party that way. Monica's monster form takes her place while she is in it.
        /// </summary>
        private void ChangeItemPage(int PageStep)
        {
            int Number = MenuMember.Character.Number;
            ActionPartyMember NewMember = null;
            while (NewMember == null)
            {
                Number = (Number + PageStep + PageCount) % PageCount;
                bool IsForm = ActiveMember.Character.Number == ActionCharacter.CharacterMonster;
                if ((Number == ActionCharacter.CharacterMonica && IsForm) || (Number == ActionCharacter.CharacterMonster && !IsForm))
                {
                    continue;
                }

                NewMember = GetJoinedMember(Number);
            }

            if (NewMember == MenuMember)
            {
                PlaySystemSound(SystemSoundCancel);
                return;
            }

            ShowItemPage(NewMember);
            PlaySystemSound(SystemSoundPage);
        }

        private void ShowItemPage(ActionPartyMember NewMember)
        {
            SetMenuMember(NewMember);
            ItemMenu.SetMember(NewMember.Character.Number);
            ClampItemCursor();
            RefreshItemMarks();
        }

        /// <summary>
        /// Who a weapon belongs to (IsItemtypeWhoisEquip): the member whose bag has it, or the one of the page when it is in a hand.
        /// </summary>
        private ActionPartyMember GetWeaponOwner(OwnedWeapon ActiveWeapon)
        {
            ActionPartyMember Owner = PartyGoods.GetBagOwner(ActiveWeapon);
            if (Owner == null)
            {
                return MenuMember;
            }

            return Owner;
        }

        /// <summary>
        /// The weapons of the bag that can be built up, and the items the member needs now.
        /// </summary>
        private void RefreshItemMarks()
        {
            List<OwnedWeapon> ListReady = new List<OwnedWeapon>();
            foreach (OwnedWeapon BagWeapon in PartyGoods.GetBagWeapons())
            {
                if (IsBuildUpReady(BagWeapon))
                {
                    ListReady.Add(BagWeapon);
                }
            }

            List<int> ListNeeded = new List<int>();
            bool HasMonica = GetJoinedMember(ActionCharacter.CharacterMonica) != null;
            for (int S = 0; S < PartyBag.BoardSize; ++S)
            {
                DarkCloud2ItemInfo Info = ItemTable.GetInfo(Bag.ArraySlot[S].ItemNumber);
                if (!Bag.ArraySlot[S].IsEmpty && Info != null
                    && (DarkCloud2ItemUse.IsNeeded(Info, MenuMember, GetMenuLife(), HasMonica) || IsRidepodItemNeeded(Info.ItemNumber)))
                {
                    ListNeeded.Add(S);
                }
            }

            ItemMenu.SetMarks(ListReady, ListNeeded);
        }

        /// <summary>
        /// The fuel of a ridepod nearly out of energy, and the Shield Kit its core has room for.
        /// </summary>
        private bool IsRidepodItemNeeded(int ItemNumber)
        {
            ActionPartyMember Ridepod = GetJoinedMember(ActionCharacter.CharacterRidepod);
            if (Ridepod == null)
            {
                return false;
            }

            if (ItemNumber == DarkCloud2ItemTable.ItemShieldKit)
            {
                return Bag.ShieldKitsFitted < PartyGoods.GetShieldLimit();
            }

            int Life = Ridepod.HP;
            if (Ridepod == ActiveMember)
            {
                Life = Player.HP;
            }

            return ItemNumber == DarkCloud2ItemTable.ItemRidepodFuel && DarkCloud2ItemUse.IsFuelNeeded(Ridepod, Life);
        }

        /// <summary>
        /// CheckBuildUp: one of the weapons it can become is reached.
        /// </summary>
        private bool IsBuildUpReady(OwnedWeapon SourceWeapon)
        {
            foreach (Weapon ActiveTarget in GetBuildUpTargets(SourceWeapon))
            {
                if (WeaponSynthesis.IsBuildUpReached(SourceWeapon, ActiveTarget))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The weapons one can become, read once.
        /// </summary>
        private List<Weapon> GetBuildUpTargets(OwnedWeapon SourceWeapon)
        {
            List<Weapon> ListTarget;
            string SourcePath = SourceWeapon.Definition.RelativePath;
            if (DicBuildUpTarget.TryGetValue(SourcePath, out ListTarget))
            {
                return ListTarget;
            }

            ListTarget = new List<Weapon>();
            foreach (string TargetPath in SourceWeapon.Definition.ListBuildUpWeaponPath)
            {
                Weapon Target = LoadWeapon(TargetPath);
                if (Target != null)
                {
                    ListTarget.Add(Target);
                }
            }

            DicBuildUpTarget.Add(SourcePath, ListTarget);
            return ListTarget;
        }

        private int GetMenuLife()
        {
            if (MenuMember == ActiveMember)
            {
                return Player.HP;
            }

            return MenuMember.HP;
        }

        /// <summary>
        /// What stands in the lens, and the camera on the weapon under the hand.
        /// </summary>
        private void StepLens()
        {
            int Hand = ItemMenuStage.NoHand;
            if (ItemMenu.Panel == ActionItemMenu.Panels.Equipment)
            {
                Hand = ItemMenu.SideCursor;
            }

            LensStage.ShowWeapon(ItemMenu.StatusWeapon);
            LensStage.StepFrame(Hand);
            TickTimeLeft = Math.Min(TickTimeLeft + LastGameTime.ElapsedGameTime.TotalSeconds, MaximumTicksPerUpdate * TickSeconds);
            while (TickTimeLeft >= TickSeconds)
            {
                TickTimeLeft -= TickSeconds;
                LensStage.StepMember(Sounds);
                StepLensEffects();
            }
        }

        /// <summary>
        /// The game puts the character of the floor where the one of the lens stands while its effects are stepped.
        /// </summary>
        private void StepLensEffects()
        {
            Vector3 FloorPosition = Player.Position;
            float FloorFacing = Player.Facing;
            Player.Position = LensStage.GetMemberPosition();
            Player.Facing = 0f;
            LensEffects.Step();
            Player.Position = FloorPosition;
            Player.Facing = FloorFacing;
        }

        /// <summary>
        /// SetItemEffect: what an item just used on a member or on a weapon shows.
        /// </summary>
        private void ShowItemEffect(DarkCloud2ItemInfo Info, DarkCloud2ItemUse.Targets TargetKind, ActionPartyMember Target, OwnedWeapon TargetWeapon)
        {
            if (TargetWeapon != null)
            {
                Vector2 Place;
                bool IsInLens = ItemMenu.StatusWeapon == TargetWeapon;
                bool IsPlaceShown = ItemMenu.FindWeaponPlace(TargetWeapon, PartyGoods.GetBagWeapons().IndexOf(TargetWeapon), MenuMember, out Place);
                if (IsPlaceShown && Info.ItemNumber == DarkCloud2ItemTable.ItemLevelUpPowder)
                {
                    UseEffects.StartLevelUp(Place, GetWeaponOwner(TargetWeapon).Character.Number, IsInLens);
                }
                else if (IsPlaceShown && (Info.UseFlags & DarkCloud2ItemInfo.UseRepair) != 0)
                {
                    UseEffects.StartRepair(Place, IsInLens);
                    if (IsInLens)
                    {
                        LensStage.WeaponPalette.Set(0xEB, 0xEB, 0x3C, 1, RepairGlowTicks, 0);
                    }
                }
            }

            bool IsForAll = Array.IndexOf(ArrayPartyGlowItem, Info.ItemNumber) >= 0;
            bool IsForMember = TargetKind == DarkCloud2ItemUse.Targets.Character && Target == MenuMember;
            int GlowFlags = DarkCloud2ItemInfo.UseRestoreHP | DarkCloud2ItemInfo.UseCures | DarkCloud2ItemInfo.UseAddPower;
            if (ActiveTownRoom != null || ItemMenu.StatusWeapon != null || MenuMember.Character.Number == ActionCharacter.CharacterRidepod
                || (!IsForAll && !IsForMember) || (Info.UseFlags & GlowFlags) == 0)
            {
                return;
            }

            int GlowKind = 0;
            LensStage.MemberPalette.Set(0x60, 0xB4, 0xFF, 1, ItemGlowTicks, 0);
            if ((Info.UseFlags & DarkCloud2ItemInfo.UseAddPower) != 0)
            {
                GlowKind = 1;
                LensStage.MemberPalette.Set(0xFA, 0xDC, 0x40, 1, ItemGlowTicks, 0);
            }

            ActionEffect Glow = LensEffects.Create(HealingEffectName, GetPartyMember(ActionCharacter.CharacterMax).Character,
                ActionCollisionPrimitive.PlayerCharacterId, false);
            if (Glow != null)
            {
                Glow.TargetId = ActionCollisionPrimitive.PlayerCharacterId;
                Glow.SetValue(0, GlowKind);
            }
        }

        /// <summary>
        /// ItemCmdNameChange: the board over the menu until the name is taken or left.
        /// </summary>
        private void UpdateWeaponName()
        {
            ReadVillageMenuPad();
            NameBoard.ListSound.Clear();
            DarkCloud2NameBoard.BoardResults Result = NameBoard.Update(VillagePad);
            PlayMenuSounds(NameBoard.ListSound);
            if (Result == DarkCloud2NameBoard.BoardResults.None)
            {
                return;
            }

            if (IsRidepodNamed)
            {
                if (Result == DarkCloud2NameBoard.BoardResults.Named)
                {
                    Bag.RidepodName = NameBoard.Name;
                    ApplyRidepodCore(GetPartyMember(ActionCharacter.CharacterRidepod));
                }

                IsRidepodNamed = false;
                return;
            }

            if (Result == DarkCloud2NameBoard.BoardResults.Named && !PartyGoods.RenameWeapon(GetWeaponOwner(NamedWeapon), NamedWeapon, NameBoard.Name))
            {
                CommandWindow.OpenNotice(MenuMessages.GetText(NameRefusedMessage));
                PlaySystemSound(SystemSoundDenied);
            }

            NamedWeapon = null;
            ClampItemCursor();
            RefreshItemMarks();
        }

        /// <summary>
        /// The item menu while it is open: the floor stands still.
        /// </summary>
        private void UpdateItemMenu()
        {
            if (NamedWeapon != null || IsRidepodNamed)
            {
                UpdateWeaponName();
                return;
            }

            if (MonsterBox.IsOpen)
            {
                UpdateMonsterBox();
                PlaySoundRequests();
                return;
            }

            StepLens();
            ItemMenu.HasBait = MenuMember.Character.Number == ActionCharacter.CharacterMax && DarkCloud2FishingRod.IsRod(MenuMember.HeldMainWeapon)
                && !DarkCloud2FishingRod.GetBait(MenuMember.HeldMainWeapon, Bag).IsEmpty;
            FishSteam.Step();
            UseEffects.Step();
            List<int> ListItemSlot = ActionItemMenu.GetBoardItems(Bag);
            int WeaponCount = PartyGoods.GetBagWeapons().Count;
            if (MainMenu.IsOpen)
            {
                MainMenu.StepBack();
                ItemMenu.LensX = MainMenu.LensPlace;
                if (ItemMenu.IsLeaving || !MainMenu.IsFrameStill)
                {
                    ItemMenu.StepForms(WeaponCount + ListItemSlot.Count);
                    if (ItemMenu.IsLeaving)
                    {
                        LensStage.StepLeave();
                    }

                    if (ItemMenu.IsLeaving && !MainMenu.IsReturning)
                    {
                        ItemMenu.Close();
                    }

                    return;
                }
            }

            if (SynthesisMenu.Mode != WeaponSynthesisMenu.Modes.Closed)
            {
                UpdateSynthesis(ListItemSlot.Count);
                return;
            }

            SynthesisMenu.StepForms();
            if (RodPoints.Step != DarkCloud2RodPoints.Steps.Closed)
            {
                UpdateRodPoints();
                PlaySoundRequests();
                return;
            }

            if (CommandWindow.IsOpen)
            {
                ItemMenu.StepBoard(WeaponCount + ListItemSlot.Count);
                UpdateCommandWindow(ListItemSlot);
                PlaySoundRequests();
                return;
            }

            ActionItemMenu.MenuResults Result = ItemMenu.Update(WeaponCount, ListItemSlot.Count, ActivePad.InputLeftPressed(),
                ActivePad.InputRightPressed(), ActivePad.InputUpPressed(), ActivePad.InputDownPressed(), ActivePad.InputConfirmPressed(),
                ActivePad.InputCancelPressed() || ActivePad.KeyPressed(Keys.W), GetPageStep(), ActivePad.InputCommand2Pressed());

            switch (Result)
            {
                case ActionItemMenu.MenuResults.Close:
                    if (ItemMenu.IsSelecting)
                    {
                        EndItemChoice(-1);
                    }
                    else
                    {
                        CloseItemMenu();
                    }
                    break;

                case ActionItemMenu.MenuResults.Back:
                    ItemMenu.ShowWeapon(null);
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case ActionItemMenu.MenuResults.PageBefore:
                    ChangeItemPage(-1);
                    break;

                case ActionItemMenu.MenuResults.PageAfter:
                    ChangeItemPage(1);
                    break;

                case ActionItemMenu.MenuResults.Select:
                    EndItemChoice(ListItemSlot[ItemMenu.Cursor - WeaponCount]);
                    break;

                case ActionItemMenu.MenuResults.Refused:
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case ActionItemMenu.MenuResults.Cursor:
                    PlaySystemSound(SystemSoundCursor);
                    break;

                case ActionItemMenu.MenuResults.Commands:
                    OpenItemCommands(ListItemSlot);
                    break;

                case ActionItemMenu.MenuResults.Pick:
                    PickItem(ListItemSlot, WeaponCount);
                    break;

                case ActionItemMenu.MenuResults.Place:
                    PlaceCarriedItem(ListItemSlot, WeaponCount);
                    break;

                case ActionItemMenu.MenuResults.Drop:
                    EndCarry();
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case ActionItemMenu.MenuResults.TakeBack:
                    if (ItemMenu.Panel == ActionItemMenu.Panels.Bait)
                    {
                        TakeBackBait(MenuMember.HeldMainWeapon);
                        ItemMenu.Panel = ActionItemMenu.Panels.Equipment;
                        break;
                    }

                    TakeBackActiveItem(ItemMenu.SideCursor);
                    break;
            }

            PlaySoundRequests();
        }

        private int GetPageStep()
        {
            if (ActivePad.InputLButtonPressed())
            {
                return -1;
            }

            if (ActivePad.InputRButtonPressed())
            {
                return 1;
            }

            return 0;
        }

        /// <summary>
        /// A weapon improved: what holds it takes its new values once it changed.
        /// </summary>
        private void UpdateSynthesis(int ItemCount)
        {
            int Hand = 0;
            if (ItemMenu.Panel == ActionItemMenu.Panels.Equipment)
            {
                Hand = ItemMenu.SideCursor;
            }

            SynthesisMenu.LensPlace = LensStage.GetWeaponPlace(Hand);
            SynthesisMenu.Update(ActivePad.InputLeftPressed(), ActivePad.InputRightPressed(), ActivePad.InputUpPressed(), ActivePad.InputDownPressed(),
                ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed() || ActivePad.KeyPressed(Keys.W), GetPageStep());
            SynthesisMenu.StepForms();
            ItemMenu.StepBoard(PartyGoods.GetBagWeapons().Count + ItemCount);
            if (SynthesisMenu.IsFusing)
            {
                LensStage.Shake(SynthesisMenu.FusionTint);
            }
            else
            {
                LensStage.StopShake();
            }

            if (SynthesisMenu.IsWeaponBuilt)
            {
                SynthesisMenu.IsWeaponBuilt = false;
                StoryEvents.SetFlag(BuiltUpFlag, 1);
                if (MenuMember == ActiveMember)
                {
                    SetActiveWeapons();
                    Player.SetWeapons(MainWeapon, SubWeapon, MainWeaponModel, SubWeaponModel);
                }
            }

            if (SynthesisMenu.IsBagChanged)
            {
                SynthesisMenu.IsBagChanged = false;
                PartyGoods.RefreshWeaponCount();
                ClampItemCursor();
                RefreshItemMarks();
            }

            PlayMenuSounds(SynthesisMenu.ListSound);
            SynthesisMenu.ListSound.Clear();
        }

        private void TakeBackActiveItem(int ActiveIndex)
        {
            if (Bag.TakeBackActiveItem(MenuMember.Character.Number, ActiveIndex))
            {
                PlaySystemSound(SystemSoundEquip);
                RefreshItemMarks();
            }
            else
            {
                PlaySystemSound(SystemSoundCancel);
            }
        }

        /// <summary>
        /// MENU_ITEM_KEY_ACTION_USE_ITEM: the pile carried is used on the member or on the weapon it is put on, and stays carried while some is left.
        /// </summary>
        private void UseCarriedItem()
        {
            int CarriedType = ItemMenu.CarriedInfo.Type;
            if (CostumePiece.IsWorn(CarriedType))
            {
                if (ItemMenu.Panel == ActionItemMenu.Panels.Character && CanWearOnPage(CarriedType))
                {
                    WearClothes(Bag.ArraySlot[ItemMenu.CarriedSlot]);
                    EndCarry();
                }
                else
                {
                    PlaySystemSound(SystemSoundCancel);
                }

                return;
            }

            if (ItemMenu.CarriedInfo.ItemNumber == DarkCloud2ItemTable.ItemSpectol && ItemMenu.Panel != ActionItemMenu.Panels.Character)
            {
                OwnedWeapon Target = ItemMenu.StatusWeapon;
                if (ItemMenu.Panel == ActionItemMenu.Panels.Equipment)
                {
                    Target = ItemMenu.GetHeldWeapon(MenuMember);
                }

                if (Target == null)
                {
                    PlaySystemSound(SystemSoundCancel);
                    return;
                }

                SynthesisMenu.OpenFusion(Bag, Bag.ArraySlot[ItemMenu.CarriedSlot], Target, false);
                return;
            }

            if (ItemMenu.Panel == ActionItemMenu.Panels.Weapon)
            {
                if (!UseCarriedOnWeapon(ItemMenu.StatusWeapon))
                {
                    PlaySystemSound(SystemSoundCancel);
                }

                return;
            }

            int Number = DarkCloud2ItemCommands.UseOnMax;
            if (ItemMenu.Panel == ActionItemMenu.Panels.Equipment)
            {
                Number = DarkCloud2ItemCommands.UseOnPrimary;
                if (ItemMenu.GetHeldWeapon(MenuMember) == MenuMember.HeldSubWeapon)
                {
                    Number = DarkCloud2ItemCommands.UseOnSecondary;
                }
            }
            else if (ItemMenu.CarriedInfo.ItemNumber == DarkCloud2ItemTable.ItemRidepodFuel)
            {
                Number = DarkCloud2ItemCommands.Recharge;
            }
            else if (MenuMember.Character.Number == ActionCharacter.CharacterMonica)
            {
                Number = DarkCloud2ItemCommands.UseOnMonica;
            }
            else if (MenuMember.Character.Number != ActionCharacter.CharacterMax)
            {
                Number = DarkCloud2ItemCommands.UseOnMonster;
            }

            UseMenuItem(Number, Bag.ArraySlot[ItemMenu.CarriedSlot]);
            if (Bag.ArraySlot[ItemMenu.CarriedSlot].IsEmpty)
            {
                EndCarry();
            }

            RefreshItemMarks();
        }

        /// <summary>
        /// EquipDirect: Max and Monica put on their own things on their page, and the Max of the ridepod's page his clothes and hats.
        /// </summary>
        private bool CanWearOnPage(int ItemType)
        {
            int OwnerNumber = CostumePiece.GetOwner(ItemType);
            if (GetPartyMember(OwnerNumber).Status.Has(ActionCharacterStatus.Curse | ActionCharacterStatus.Immobile))
            {
                return false;
            }

            if (MenuMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                return ItemType == DarkCloud2ItemInfo.TypeMaxClothes || ItemType == DarkCloud2ItemInfo.TypeMaxHat;
            }

            return MenuMember.Character.Number == OwnerNumber;
        }

        /// <summary>
        /// MENU_SWAP_CHECK_USE_ITEM: one of the pile carried used on a weapon that is not in the hands; tells whether it did something.
        /// </summary>
        private bool UseCarriedOnWeapon(OwnedWeapon Target)
        {
            int Sound;
            PartyBagSlot Carried = Bag.ArraySlot[ItemMenu.CarriedSlot];
            DarkCloud2ItemInfo UsedInfo = ItemTable.GetInfo(Carried.ItemNumber);
            if (DarkCloud2ItemUse.Use(Carried, ItemTable, DarkCloud2ItemUse.Targets.Weapon, GetWeaponOwner(Target), Target, null, null, true, Bag.AllyNumber,
                ActiveItems.UseRandom, FloorTask, out Sound) == 0)
            {
                return false;
            }

            if (Sound >= 0)
            {
                PlaySystemSound(Sound);
            }

            ShowItemEffect(UsedInfo, DarkCloud2ItemUse.Targets.Weapon, null, Target);
            if (Carried.IsEmpty)
            {
                EndCarry();
            }

            RefreshItemMarks();
            return true;
        }

        /// <summary>
        /// MENU_ITEM_KEY_ACTION_PLACE_ITEM through MenuDataSwap: on an active slot the pile goes active (when it may); on a Gift Capsule with
        /// room an item that can be thrown away goes in, one at a time, and the rest stays carried (no aquarium, fish, Badge Box, key, story
        /// item or weapon); on another pile the two swap places. A weapon's cell or the pile's own place puts it back.
        /// </summary>
        private void PlaceCarriedItem(List<int> ListItemSlot, int WeaponCount)
        {
            PartyBagSlot Carried = Bag.ArraySlot[ItemMenu.CarriedSlot];
            DarkCloud2ItemInfo CarriedInfo = ItemTable.GetInfo(Carried.ItemNumber);
            if (Carried.IsEmpty || CarriedInfo == null)
            {
                EndCarry();
                PlaySystemSound(SystemSoundCancel);
                return;
            }

            if (ItemMenu.Panel == ActionItemMenu.Panels.Character || ItemMenu.Panel == ActionItemMenu.Panels.Equipment
                || ItemMenu.Panel == ActionItemMenu.Panels.Weapon)
            {
                UseCarriedItem();
                return;
            }

            if (ItemMenu.Panel == ActionItemMenu.Panels.Active)
            {
                if (CarriedInfo.ActiveSet == 0)
                {
                    PlaySystemSound(SystemSoundCancel);
                    return;
                }

                Bag.SetActiveItem(MenuMember.Character.Number, ItemMenu.SideCursor, ItemMenu.CarriedSlot, ItemTable);
                EndCarry();
                PlaySystemSound(SystemSoundEquip);
                return;
            }

            int ItemIndex = ItemMenu.Cursor - WeaponCount;
            if (ItemIndex < 0 && Carried.ItemNumber == DarkCloud2ItemTable.ItemSpectol)
            {
                SynthesisMenu.OpenFusion(Bag, Carried, PartyGoods.GetBagWeapons()[ItemMenu.Cursor], true);
                return;
            }

            if (ItemIndex < 0 && UseCarriedOnWeapon(PartyGoods.GetBagWeapons()[ItemMenu.Cursor]))
            {
                return;
            }

            if (ItemIndex < 0 || ItemIndex >= ListItemSlot.Count || ListItemSlot[ItemIndex] == ItemMenu.CarriedSlot)
            {
                EndCarry();
                PlaySystemSound(SystemSoundCancel);
                return;
            }

            PartyBagSlot Target = Bag.ArraySlot[ListItemSlot[ItemIndex]];
            DarkCloud2ItemInfo TargetInfo = ItemTable.GetInfo(Target.ItemNumber);
            if (TargetInfo != null && TargetInfo.Type == DarkCloud2ItemInfo.TypeGiftBox && Target.GiftCount < PartyBagSlot.GiftItemCount
                && IsGiftBoxItem(CarriedInfo))
            {
                bool IsPutIn = false;
                for (int G = 0; G < PartyBagSlot.GiftItemCount; ++G)
                {
                    if (!IsPutIn && Target.ArrayGiftItem[G] <= 0)
                    {
                        Target.ArrayGiftItem[G] = Carried.ItemNumber;
                        IsPutIn = true;
                    }
                }

                Carried.Remove(1);
                if (Carried.IsEmpty)
                {
                    EndCarry();
                }

                PlaySystemSound(SystemSoundGiftBox);
                return;
            }

            if (TargetInfo != null && TargetInfo.Type == DarkCloud2ItemInfo.TypeAquarium && CarriedInfo.Type == DarkCloud2ItemInfo.TypeFish
                && Bag.Fishing.GetEmptyPlace(DarkCloud2PartyFishing.TankFirst) != null)
            {
                DarkCloud2PartyFishing.MoveFish(Carried, Bag.Fishing.GetEmptyPlace(DarkCloud2PartyFishing.TankFirst), Clock.GetDay(), Clock.GetHour());
                EndCarry();
                PlaySystemSound(SystemSoundAquarium);
                return;
            }

            if (TargetInfo != null && TargetInfo.Type == DarkCloud2ItemInfo.TypeRidepodCore && CarriedInfo.ItemNumber == DarkCloud2ItemTable.ItemShieldKit
                && UseShieldKit(Carried))
            {
                if (Carried.IsEmpty)
                {
                    EndCarry();
                }

                RefreshItemMarks();
                return;
            }

            Target.Swap(Carried);
            EndCarry();
            PlaySystemSound(SystemSoundSwap);
        }

        /// <summary>
        /// MenuDataSwap's gift box rule: an item that can be thrown away, of the item kinds but the aquarium, fish, the Badge Box, the keys and
        /// the story items, or an attachment but the spectrumized ones and the monster drops.
        /// </summary>
        private static bool IsGiftBoxItem(DarkCloud2ItemInfo Info)
        {
            if ((Info.Attribute & DarkCloud2ItemInfo.AttributeTrush) == 0)
            {
                return false;
            }

            if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.Item)
            {
                return Info.Type != DarkCloud2ItemInfo.TypeAquarium && Info.Type != DarkCloud2ItemInfo.TypeFish && Info.Type != DarkCloud2ItemInfo.TypeBadgeBox
                    && Info.Type != DarkCloud2ItemInfo.TypeDungeonKey && Info.Type != DarkCloud2ItemInfo.TypeKeyItem;
            }

            if (Info.UsedType == DarkCloud2ItemInfo.UsedTypes.Attachment)
            {
                return Info.Type != DarkCloud2ItemInfo.TypeSpectrum && Info.Type != DarkCloud2ItemInfo.TypeMonsterDrop;
            }

            return false;
        }

        /// <summary>
        /// The pile under the board's cursor, which has WeaponCount weapons before the items, goes with the hand.
        /// </summary>
        private void PickItem(List<int> ListItemSlot, int WeaponCount)
        {
            ItemMenu.CarriedSlot = ListItemSlot[ItemMenu.Cursor - WeaponCount];
            ItemMenu.CarriedInfo = ItemTable.GetInfo(Bag.ArraySlot[ItemMenu.CarriedSlot].ItemNumber);
            ItemMenu.CarriedSource = ItemTable.GetInfo(Bag.ArraySlot[ItemMenu.CarriedSlot].Attach.SourceItem);
            PlaySystemSound(SystemSoundSwap);
        }

        private void EndCarry()
        {
            ItemMenu.DropCarried();
        }

        /// <summary>
        /// Leaving the menu (MENU_ITEM_KEY_ACTION_CANCEL): the items over are moved onto the board where it has room; while some are left the
        /// menu stays with message 150 (too many items).
        /// </summary>
        private void CloseItemMenu()
        {
            EndCarry();
            Bag.PackOverflow(ItemTable);
            if (Bag.GetOverflowCount() > 0)
            {
                CommandWindow.OpenNotice(MenuMessages.GetText(TooManyItemsMessage));
                PlaySystemSound(SystemSoundDenied);
                return;
            }

            DressParty();
            if (MainMenu.IsOpen)
            {
                ItemMenu.IsLeaving = true;
                MainMenu.Return();
            }
            else
            {
                ItemMenu.Close();
                StatusBoard.ShowAfterMenu();
            }

            PlaySystemSound(SystemSoundCancel);
            TickTimeLeft = 0;
            RefreshAnglers();
        }

        /// <summary>
        /// Max alone fishes, whichever player has him.
        /// </summary>
        private void RefreshAnglers()
        {
            if (IsRodHeld() && ListSeat.Count == SeatCount && ActiveMember.Character.Number != ActionCharacter.CharacterMax)
            {
                SelectSeat(GetOtherSeat(ActiveSeat));
            }

            RefreshFishing();
        }

        /// <summary>
        /// MenuItemCmdOpen: the command window of what the hand is on: a weapon of the bag or held, an item pile, an active item, the bait of the rod,
        /// or the weapon whose status is read.
        /// </summary>
        private void OpenItemCommands(List<int> ListItemSlot)
        {
            CommandWeapon = null;
            CommandSlot = null;
            CommandWeaponIndex = NoCommandPlace;
            CommandSlotIndex = NoCommandPlace;
            List<OwnedWeapon> ListBagWeapon = PartyGoods.GetBagWeapons();
            List<DarkCloud2ItemCommand> ListCommand = new List<DarkCloud2ItemCommand>();
            DarkCloud2ItemCommands.Places Place = DarkCloud2ItemCommands.Places.Bag;
            switch (ItemMenu.Panel)
            {
                case ActionItemMenu.Panels.Bag:
                    if (ItemMenu.Cursor < ListBagWeapon.Count)
                    {
                        CommandWeaponIndex = ItemMenu.Cursor;
                        CommandWeapon = ListBagWeapon[CommandWeaponIndex];
                    }
                    else
                    {
                        CommandSlotIndex = ListItemSlot[ItemMenu.Cursor - ListBagWeapon.Count];
                        CommandSlot = Bag.ArraySlot[CommandSlotIndex];
                    }
                    break;

                case ActionItemMenu.Panels.Active:
                    Place = DarkCloud2ItemCommands.Places.Active;
                    CommandSlot = Bag.GetActiveItems(MenuMember.Character.Number)[ItemMenu.SideCursor];
                    break;

                case ActionItemMenu.Panels.Equipment:
                    Place = DarkCloud2ItemCommands.Places.Held;
                    CommandWeapon = ItemMenu.GetHeldWeapon(MenuMember);
                    break;

                case ActionItemMenu.Panels.Bait:
                    CommandWeapon = MenuMember.HeldMainWeapon;
                    ListCommand.Add(DarkCloud2ItemCommands.GetBaitCommand(CommandWeapon));
                    break;

                case ActionItemMenu.Panels.Weapon:
                    Place = DarkCloud2ItemCommands.Places.Status;
                    CommandWeapon = ItemMenu.StatusWeapon;
                    CommandWeaponIndex = ListBagWeapon.IndexOf(CommandWeapon);
                    break;
            }

            if (ListCommand.Count > 0)
            {
                CommandWindow.OpenCommands(ListCommand, ItemMenu.CursorPlace.X, ItemMenu.CursorPlace.Y);
                PlaySystemSound(SystemSoundDecide);
                return;
            }

            if (CommandWeapon != null)
            {
                ActionPartyMember Owner = GetWeaponOwner(CommandWeapon);
                bool IsTooHeavy = CommandWeapon.Definition.RidepodPart != Weapon.RidepodParts.None && !PartyGoods.CanFit(Owner, CommandWeapon.Definition);
                ListCommand = DarkCloud2ItemCommands.GetWeaponCommands(CommandWeapon, PartyGoods.GetWeaponInfo(CommandWeapon), Owner, Bag,
                    CanFish() && Owner == ActiveMember, Place, IsBuildUpReady(CommandWeapon), IsTooHeavy);
                if (GetJoinedMember(Owner.Character.Number) == null)
                {
                    DarkCloud2ItemCommands.RemoveEquip(ListCommand);
                }
            }
            else if (CommandSlot != null && !CommandSlot.IsEmpty && ItemTable.GetInfo(CommandSlot.ItemNumber) != null)
            {
                ListCommand = DarkCloud2ItemCommands.GetItemCommands(CommandSlot, ItemTable.GetInfo(CommandSlot.ItemNumber), MenuMember,
                    GetJoinedMember(ActionCharacter.CharacterMax), GetJoinedMember(ActionCharacter.CharacterMonica),
                    GetJoinedMember(ActionCharacter.CharacterRidepod), Bag, ItemTable, ActiveItems.UseRandom, FloorTask,
                    StoryEvents.GetFlag(DarkCloud2Tour.RaceFlag) != 0, Place);
            }

            if (ListCommand.Count == 0)
            {
                PlaySystemSound(SystemSoundDenied);
                return;
            }

            CommandWindow.OpenCommands(ListCommand, ItemMenu.CursorPlace.X, ItemMenu.CursorPlace.Y);
            PlaySystemSound(SystemSoundDecide);
        }

        private void UpdateCommandWindow(List<int> ListItemSlot)
        {
            ActionCommandWindow.WindowResults Result = CommandWindow.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(),
                ActivePad.InputLeftPressed(), ActivePad.InputRightPressed(), ActivePad.InputConfirmPressed(),
                ActivePad.InputCancelPressed() || ActivePad.KeyPressed(Keys.W));

            switch (Result)
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    PlaySystemSound(SystemSoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.Refused:
                    if (CommandWindow.Chosen.Number == DarkCloud2ItemCommands.EquipRidepodPart)
                    {
                        CommandWindow.OpenNotice(MenuMessages.GetText(TooHeavyMessage));
                    }

                    PlaySystemSound(SystemSoundDenied);
                    break;

                case ActionCommandWindow.WindowResults.Cancelled:
                case ActionCommandWindow.WindowResults.No:
                case ActionCommandWindow.WindowResults.Closed:
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case ActionCommandWindow.WindowResults.Chosen:
                    RunItemCommand(CommandWindow.Chosen.Number, ListItemSlot);
                    break;

                case ActionCommandWindow.WindowResults.Yes:
                    ThrowAwayEntry();
                    break;
            }
        }

        /// <summary>
        /// MenuItemCmd: what the command chosen does to the weapon or the pile the window was opened on.
        /// </summary>
        private void RunItemCommand(int Number, List<int> ListItemSlot)
        {
            OwnedWeapon BagWeapon = CommandWeapon;
            PartyBagSlot Slot = CommandSlot;
            switch (Number)
            {
                case DarkCloud2ItemCommands.Equip:
                case DarkCloud2ItemCommands.EquipRidepodPart:
                    if (BagWeapon == null)
                    {
                        WearClothes(Slot);
                        break;
                    }

                    ActionPartyMember Owner = GetWeaponOwner(BagWeapon);
                    EquipFromBag(Owner, Owner.ListBagWeapon.IndexOf(BagWeapon));
                    LensStage.SetMachine(CreateLensMachine());
                    ItemMenu.ShowWeapon(null);
                    PlaySystemSound(SystemSoundEquip);
                    break;

                case DarkCloud2ItemCommands.Status:
                    PlaySystemSound(SystemSoundDecide);
                    if (BagWeapon != null)
                    {
                        ItemMenu.ShowWeapon(BagWeapon);
                    }
                    else if (MenuMember.Character.Number != ActionCharacter.CharacterRidepod)
                    {
                        ShowItemPage(GetPartyMember(ActionCharacter.CharacterRidepod));
                    }
                    break;

                case DarkCloud2ItemCommands.CheckBadge:
                    PlaySystemSound(SystemSoundDecide);
                    OpenMonsterBox(false);
                    break;

                case DarkCloud2ItemCommands.EnableVoice:
                case DarkCloud2ItemCommands.DisableVoice:
                    Bag.IsVoiceOn = Number == DarkCloud2ItemCommands.EnableVoice;
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case DarkCloud2ItemCommands.UseOnCore:
                    if (!UseShieldKit(Slot))
                    {
                        CommandWindow.OpenNotice(MenuMessages.GetText(CoreFullMessage));
                        PlaySystemSound(SystemSoundDenied);
                    }
                    break;

                case DarkCloud2ItemCommands.Spectrumize:
                    DarkCloud2ItemInfo SourceInfo;
                    if (BagWeapon != null)
                    {
                        SourceInfo = PartyGoods.GetWeaponInfo(BagWeapon);
                    }
                    else
                    {
                        SourceInfo = ItemTable.GetInfo(Slot.ItemNumber);
                    }

                    SynthesisMenu.OpenSpectrumize(Bag, BagWeapon, SourceInfo, Slot);
                    break;

                case DarkCloud2ItemCommands.BuildUp:
                    ItemMenu.ReadWeapon(BagWeapon);
                    SynthesisMenu.OpenBuildUp(BagWeapon, GetBuildUpTargets(BagWeapon));
                    break;

                case DarkCloud2ItemCommands.Rename:
                    PlaySystemSound(SystemSoundDecide);
                    if (BagWeapon == null)
                    {
                        IsRidepodNamed = true;
                        NameBoard.OpenRidepod(Bag.RidepodName, PartyBag.DefaultRidepodName);
                        break;
                    }

                    NamedWeapon = BagWeapon;
                    NameBoard.Open(BagWeapon.Name, BagWeapon.Definition.Name);
                    break;

                case DarkCloud2ItemCommands.TakeOne:
                    PickItem(ListItemSlot, PartyGoods.GetBagWeapons().Count);
                    break;

                case DarkCloud2ItemCommands.RemoveActive:
                    TakeBackActiveItem(ItemMenu.SideCursor);
                    break;

                case DarkCloud2ItemCommands.ViewQuests:
                    PlaySystemSound(SystemSoundDecide);
                    OpenMemo = Notebook;
                    OpenMemo.Open();
                    break;

                case DarkCloud2ItemCommands.InsideScoops:
                    PlaySystemSound(SystemSoundDecide);
                    OpenMemo = Memo;
                    OpenMemo.Open();
                    break;

                case DarkCloud2ItemCommands.OpenMonsterBook:
                    PlaySystemSound(SystemSoundDecide);
                    OpenMonsterBook();
                    break;

                case DarkCloud2ItemCommands.Examine:
                    if (ListSeat.Count == SeatCount)
                    {
                        // The tanks take the whole screen.
                        PlaySystemSound(SystemSoundDenied);
                        break;
                    }

                    OpenAquarium();
                    break;

                case DarkCloud2ItemCommands.PutInAquarium:
                    DarkCloud2PartyFishing.MoveFish(Slot, Bag.Fishing.GetEmptyPlace(DarkCloud2PartyFishing.TankFirst), Clock.GetDay(), Clock.GetHour());
                    PlaySystemSound(SystemSoundAquarium);
                    break;

                case DarkCloud2ItemCommands.ViewPassword:
                    string FishName = DarkCloud2Aquarium.GetFishName(Slot, ItemTable);
                    string PasswordText = ActionCommandWindow.Fill(MenuMessages.GetText(PasswordMessage), FishName, 0);
                    CommandWindow.OpenNotice(PasswordText.Replace(ActionCommandWindow.ThirdNamePlace.ToString(), DarkCloud2FishPassword.GetPassword(Slot, FishName)));
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case DarkCloud2ItemCommands.Roast:
                    RoastFish(Slot);
                    break;

                case DarkCloud2ItemCommands.Repair:
                    RepairBagWeapon(BagWeapon);
                    break;

                case DarkCloud2ItemCommands.SetActive:
                    SetMenuActiveItem(CommandSlotIndex);
                    PlaySystemSound(SystemSoundEquip);
                    break;

                case DarkCloud2ItemCommands.ThrowAway:
                    AskThrowAway(BagWeapon, Slot);
                    break;

                case DarkCloud2ItemCommands.GiftBoxContents:
                    TakeOutGifts(Slot);
                    break;

                case DarkCloud2ItemCommands.SetBait:
                    SetBait(Slot, DarkCloud2PartyFishing.RodBait);
                    break;

                case DarkCloud2ItemCommands.SetLure:
                    SetBait(Slot, DarkCloud2PartyFishing.RodLure);
                    break;

                case DarkCloud2ItemCommands.RemoveBait:
                case DarkCloud2ItemCommands.RemoveLure:
                    TakeBackBait(BagWeapon);
                    break;

                case DarkCloud2ItemCommands.ViewRod:
                    ItemMenu.ShowWeapon(BagWeapon);
                    RodPoints.Open(BagWeapon);
                    ItemMenu.RodAbility = RodPoints.Ability;
                    CommandWindow.OpenNotice(MenuMessages.GetText(RodPointsMessage), RodPointsAnchor);
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case DarkCloud2ItemCommands.BreakSeal:
                    if (Slot != null)
                    {
                        Slot.Remove(1);
                        FloorTask.BreakSeal();
                        Sounds.Play(Monsters.BattleSoundBank, DarkCloud2ItemUse.SoundStatusBattle);
                    }
                    break;

                case DarkCloud2ItemCommands.EscapeDungeon:
                    if (Slot != null)
                    {
                        Slot.Remove(1);
                        DressParty();
                        ItemMenu.Close();
                        MainMenu.Close();
                        StatusBoard.ShowAfterMenu();
                        PlaySystemSound(SystemSoundDecide);
                        LeaveDungeon();
                    }
                    break;

                default:
                    UseMenuItem(Number, Slot);
                    break;
            }

            PartyGoods.RefreshWeaponCount();
            ClampItemCursor();
            RefreshItemMarks();
        }

        /// <summary>
        /// One of the pile goes on the rod, and what was there back to the bag.
        /// </summary>
        private void SetBait(PartyBagSlot Slot, int RodNumber)
        {
            if (Slot == null)
            {
                return;
            }

            PartyBagSlot Bait = Bag.Fishing.ArrayBait[RodNumber];
            int NewItem = Slot.ItemNumber;
            int OldItem = Bait.ItemNumber;
            int OldCount = Bait.Count;
            Slot.Remove(1);
            Bait.Clear();
            Bait.ItemNumber = NewItem;
            Bait.Count = 1;
            if (OldCount > 0)
            {
                Bag.GetItem(OldItem, OldCount, ItemTable);
            }

            PlaySystemSound(SystemSoundEquip);
        }

        private void TakeBackBait(OwnedWeapon RodWeapon)
        {
            if (!DarkCloud2FishingRod.IsRod(RodWeapon))
            {
                PlaySystemSound(SystemSoundCancel);
                return;
            }

            PartyBagSlot Bait = Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodBait];
            if (new DarkCloud2FishingRod(RodWeapon).IsLureRod)
            {
                Bait = Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodLure];
            }

            if (Bait.IsEmpty)
            {
                PlaySystemSound(SystemSoundCancel);
                return;
            }

            int BaitItem = Bait.ItemNumber;
            int BaitCount = Bait.Count;
            Bait.Clear();
            Bag.GetItem(BaitItem, BaitCount, ItemTable);
            PlaySystemSound(SystemSoundEquip);
        }

        /// <summary>
        /// The page of a rod's points and its two questions.
        /// </summary>
        private void UpdateRodPoints()
        {
            DarkCloud2RodPoints.PointResults Result = DarkCloud2RodPoints.PointResults.None;
            if (RodPoints.Step == DarkCloud2RodPoints.Steps.Adjust)
            {
                int Side = 0;
                if (ActivePad.InputRightHold())
                {
                    Side = 1;
                }
                else if (ActivePad.InputLeftHold())
                {
                    Side = -1;
                }

                ItemMenu.StepBoard(PartyGoods.GetBagWeapons().Count + ActionItemMenu.GetBoardItems(Bag).Count);
                Result = RodPoints.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(), Side, ActivePad.InputConfirmPressed(),
                    ActivePad.InputCancelPressed());
            }
            else
            {
                ActionCommandWindow.WindowResults Answer = CommandWindow.Update(ActivePad.InputUpPressed(), ActivePad.InputDownPressed(),
                    ActivePad.InputLeftPressed(), ActivePad.InputRightPressed(), ActivePad.InputConfirmPressed(), ActivePad.InputCancelPressed());
                switch (Answer)
                {
                    case ActionCommandWindow.WindowResults.Cursor:
                        Result = DarkCloud2RodPoints.PointResults.Cursor;
                        break;

                    case ActionCommandWindow.WindowResults.Yes:
                        Result = RodPoints.Answer(true);
                        break;

                    case ActionCommandWindow.WindowResults.No:
                    case ActionCommandWindow.WindowResults.Cancelled:
                        Result = RodPoints.Answer(false);
                        break;
                }
            }

            switch (Result)
            {
                case DarkCloud2RodPoints.PointResults.Cursor:
                    PlaySystemSound(SystemSoundCursor);
                    break;

                case DarkCloud2RodPoints.PointResults.Nothing:
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case DarkCloud2RodPoints.PointResults.Back:
                    CommandWindow.OpenNotice(MenuMessages.GetText(RodPointsMessage), RodPointsAnchor);
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case DarkCloud2RodPoints.PointResults.Keep:
                    CommandWindow.OpenAsk(MenuMessages.GetText(RodPointsKeepMessage), 1);
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case DarkCloud2RodPoints.PointResults.Leave:
                    CommandWindow.OpenAsk(MenuMessages.GetText(RodPointsLeaveMessage), 1);
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case DarkCloud2RodPoints.PointResults.Kept:
                    PlaySystemSound(SystemSoundParameterUp);
                    break;

                case DarkCloud2RodPoints.PointResults.Left:
                    PlaySystemSound(SystemSoundDecide);
                    break;
            }

            ItemMenu.RodAbility = RodPoints.Ability;
            if (RodPoints.Step == DarkCloud2RodPoints.Steps.Closed)
            {
                ItemMenu.RodAbility = ActionItemMenu.NoAbility;
            }
        }

        /// <summary>
        /// The uses of an item: on Max or on Monica (or the ridepod's fuel), on the held weapons, on the ridepod's arm.
        /// </summary>
        private void UseMenuItem(int Number, PartyBagSlot Slot)
        {
            if (Slot == null)
            {
                return;
            }

            ActionPartyMember Target = MenuMember;
            DarkCloud2ItemUse.Targets TargetKind = DarkCloud2ItemUse.Targets.Character;
            OwnedWeapon TargetWeapon = null;
            switch (Number)
            {
                case DarkCloud2ItemCommands.UseOnMax:
                    Target = GetPartyMember(ActionCharacter.CharacterMax);
                    break;

                case DarkCloud2ItemCommands.UseOnMonica:
                    Target = GetPartyMember(ActionCharacter.CharacterMonica);
                    break;

                case DarkCloud2ItemCommands.UseOnMonster:
                    break;

                case DarkCloud2ItemCommands.UseOnPrimary:
                case DarkCloud2ItemCommands.RepairRidepod:
                    TargetKind = DarkCloud2ItemUse.Targets.Weapon;
                    TargetWeapon = MenuMember.HeldMainWeapon;
                    break;

                case DarkCloud2ItemCommands.UseOnSecondary:
                    TargetKind = DarkCloud2ItemUse.Targets.Weapon;
                    TargetWeapon = MenuMember.HeldSubWeapon;
                    break;

                case DarkCloud2ItemCommands.Recharge:
                    Target = GetPartyMember(ActionCharacter.CharacterRidepod);
                    TargetKind = DarkCloud2ItemUse.Targets.Ridepod;
                    break;

                default:
                    PlaySystemSound(SystemSoundDenied);
                    return;
            }

            if (Target == null)
            {
                PlaySystemSound(SystemSoundDenied);
                return;
            }

            ActiveMember.HP = Player.HP;
            DarkCloud2ItemInfo UsedInfo = ItemTable.GetInfo(Slot.ItemNumber);
            int Sound;
            int Used = DarkCloud2ItemUse.Use(Slot, ItemTable, TargetKind, Target, TargetWeapon, GetJoinedMember(ActionCharacter.CharacterMax),
                GetJoinedMember(ActionCharacter.CharacterMonica), true, Bag.AllyNumber, ActiveItems.UseRandom, FloorTask, out Sound);
            Player.HP = ActiveMember.HP;
            Player.DefenseBonus = ActiveMember.DefenseBonus;
            Player.MaximumHP = ActiveMember.MaximumHP;
            if (Used == 0)
            {
                PlaySystemSound(SystemSoundDenied);
                return;
            }

            ShowItemEffect(UsedInfo, TargetKind, Target, TargetWeapon);
            if (Sound >= 0)
            {
                PlaySystemSound(Sound);
            }
            else if (Sound == DarkCloud2ItemUse.SoundStatusRequest)
            {
                Sounds.Play(Monsters.BattleSoundBank, DarkCloud2ItemUse.SoundStatusBattle);
            }
        }

        /// <summary>
        /// ITEM_USE_TARGET_ITEM of a Shield Kit on the core: the ridepod's defence rises. False when the core has no room left.
        /// </summary>
        private bool UseShieldKit(PartyBagSlot Slot)
        {
            if (!PartyGoods.UseShieldKit(Slot))
            {
                return false;
            }

            ApplyRidepodCore(GetPartyMember(ActionCharacter.CharacterRidepod));
            PlaySystemSound(SystemSoundShieldKit);
            return true;
        }

        /// <summary>
        /// Repair on a bag weapon: the first pile of its repair powder used on it.
        /// </summary>
        private void RepairBagWeapon(OwnedWeapon BagWeapon)
        {
            if (BagWeapon == null)
            {
                return;
            }

            ActionPartyMember Owner = GetWeaponOwner(BagWeapon);
            int RepairItem = DarkCloud2ItemUse.GetRepairItem(Owner, BagWeapon);
            for (int S = 0; S < Bag.ArraySlot.Length; ++S)
            {
                if (Bag.ArraySlot[S].ItemNumber == RepairItem && !Bag.ArraySlot[S].IsEmpty)
                {
                    int Sound;
                    ShowItemEffect(ItemTable.GetInfo(RepairItem), DarkCloud2ItemUse.Targets.Weapon, null, BagWeapon);
                    DarkCloud2ItemUse.Use(Bag.ArraySlot[S], ItemTable, DarkCloud2ItemUse.Targets.Weapon, Owner, BagWeapon, null, null, true,
                        Bag.AllyNumber, ActiveItems.UseRandom, FloorTask, out Sound);
                    if (Sound >= 0)
                    {
                        PlaySystemSound(Sound);
                    }

                    return;
                }
            }

            PlaySystemSound(SystemSoundDenied);
        }

        /// <summary>
        /// Discard's question (message 176: Discard the count of the item?).
        /// </summary>
        private void AskThrowAway(OwnedWeapon BagWeapon, PartyBagSlot Slot)
        {
            string Name;
            int Count = 1;
            if (BagWeapon != null)
            {
                Name = BagWeapon.Name;
            }
            else if (Slot != null)
            {
                Name = ItemTable.GetName(Slot.ItemNumber);
                Count = Slot.Count;
            }
            else
            {
                return;
            }

            CommandWindow.OpenAsk(ActionCommandWindow.Fill(MenuMessages.GetText(ThrowAwayMessage), Name, Count));
            PlaySystemSound(SystemSoundDecide);
        }

        /// <summary>
        /// IsTrush on Yes: the weapon leaves the bag, or the pile its cell.
        /// </summary>
        private void ThrowAwayEntry()
        {
            if (CommandWeaponIndex != NoCommandPlace)
            {
                PartyGoods.RemoveWeapon(CommandWeapon);
                ItemMenu.ShowWeapon(null);
            }
            else
            {
                CommandSlot.Clear();
            }

            PlaySystemSound(SystemSoundDecide);
            ClampItemCursor();
        }

        /// <summary>
        /// Take Out (ITEM_MENU_COMMAND_GIFT_BOX_CONTENTS): the Gift Capsule's items go back to the bag, those over to the cells over.
        /// </summary>
        private void TakeOutGifts(PartyBagSlot Slot)
        {
            if (Slot == null)
            {
                return;
            }

            for (int G = 0; G < PartyBagSlot.GiftItemCount; ++G)
            {
                if (Slot.ArrayGiftItem[G] > 0)
                {
                    int GiftItem = Slot.ArrayGiftItem[G];
                    Slot.ArrayGiftItem[G] = 0;
                    Bag.GetItem(GiftItem, 1, ItemTable);
                }
            }

            PlaySystemSound(SystemSoundDecide);
        }

        private void ClampItemCursor()
        {
            int EntryCount = PartyGoods.GetBagWeapons().Count + ActionItemMenu.GetBoardItems(Bag).Count;
            ItemMenu.Cursor = Math.Max(0, Math.Min(ItemMenu.Cursor, EntryCount - 1));
        }

        /// <summary>
        /// Event 1200's way out, once the party fell or with the Escape Powder, Max out of the ridepod: the party goes back to the station from
        /// the wood, to the valley from the canyon, and to the start of the floor from the channel.
        /// </summary>
        private void LeaveDungeon()
        {
            GatherPlaces();
            LeadWithSeat(FirstSeat);
            StoreActiveLife();
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod && GetPartyMember(ActionCharacter.CharacterMax) != null)
            {
                RidepodVoice.Stop(Sounds, RidepodVoicePause);
                ActiveMember = GetPartyMember(ActionCharacter.CharacterMax);
                SetActiveWeapons();
            }

            // Leaving the dungeon gives Monica back her own form (dng_main's exit).
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster && GetPartyMember(ActionCharacter.CharacterMonica) != null)
            {
                ActiveMember = GetPartyMember(ActionCharacter.CharacterMonica);
                SetActiveWeapons();
            }

            if (Dungeon.Number != GridDungeon.FirstDungeon || PalmBrinksRoom.IsOpen(StoryEvents))
            {
                LeftMapNumber = TownRoom.GetFloorMapNumber(Dungeon.Number);
                ActiveTownRoom = TownRoom.GetRoom(TownRoom.GetDungeonMap(Dungeon.Number));
                EntryProgram = TownRoom.WalkInEvent;
                BuildPlace(GameRandom.Next());
                return;
            }

            BuildFloor(GameRandom.Next());
        }

        /// <summary>
        /// MenuItemCmd's active set: the pile onto the active slot of the same item, or into the first empty one, or in place of the one under
        /// the floor's active cursor.
        /// </summary>
        private void SetMenuActiveItem(int SlotIndex)
        {
            int CharacterNumber = MenuMember.Character.Number;
            PartyBagSlot[] ArrayActive = Bag.GetActiveItems(CharacterNumber);
            int ActiveIndex = -1;
            for (int A = 0; A < ArrayActive.Length && ActiveIndex < 0; ++A)
            {
                if (ArrayActive[A].ItemNumber == Bag.ArraySlot[SlotIndex].ItemNumber && !ArrayActive[A].IsEmpty)
                {
                    ActiveIndex = A;
                }
            }

            for (int A = 0; A < ArrayActive.Length && ActiveIndex < 0; ++A)
            {
                if (ArrayActive[A].IsEmpty)
                {
                    ActiveIndex = A;
                }
            }

            if (ActiveIndex < 0)
            {
                ActiveIndex = Math.Min(ActiveItems.Cursor, ArrayActive.Length - 1);
            }

            Bag.SetActiveItem(CharacterNumber, ActiveIndex, SlotIndex, ItemTable);
        }

        /// <summary>
        /// The sounds asked for this frame, played or dropped when there is no sound player.
        /// </summary>
        private void PlaySoundRequests()
        {
            if (SoundPlayer != null)
            {
                SoundPlayer.PlayRequests(Sounds);
            }
            else
            {
                Sounds.ClearRequests();
            }

            if (MusicPlayer != null)
            {
                MusicPlayer.Play();
            }
        }

        /// <summary>
        /// StatusWarningSnd, each tick the character is on the floor.
        /// </summary>
        private void StepLowLifeSound()
        {
            if (LowLifeTicks < LowLifePeriod)
            {
                ++LowLifeTicks;
                return;
            }

            LowLifeTicks = 0;
            float LifeRate = Player.HP / (float)Player.MaximumHP;
            if (LifeRate > 0f && LifeRate < LowLifeRate)
            {
                Sounds.Play(BattleSoundBank, LowLifeSound);
                if (LifeRate < VeryLowLifeRate)
                {
                    LowLifeTicks = VeryLowLifePeriodStart;
                }
            }
        }

        /// <summary>
        /// A sound of the system bank, as MenuSePlay plays it.
        /// </summary>
        private void PlaySystemSound(int SoundNumber)
        {
            Sounds.Play(SystemSoundBank, SoundNumber);
        }

        /// <summary>
        /// CMonsterMan::DrawLifeGage, each tick: the gauge of every monster within its clip distance, grown for the one the character targets, with its
        /// gekirin marks; the bosses' gauge at the bottom adds up their life.
        /// </summary>
        private void StepLifeGauges()
        {
            int BossLife = 0;
            int BossMaximumLife = 0;
            foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
            {
                if (ActiveMonster.Definition.IsBoss)
                {
                    BossMaximumLife += ActiveMonster.MaximumLife;
                }

                if (ActiveMonster.State == ActionMonster.StateNone || !(ActiveMonster.TargetDistance <= ActiveMonster.ClipDistance))
                {
                    continue;
                }

                if (ActiveMonster.Definition.IsBoss)
                {
                    BossLife += ActiveMonster.Life;
                    continue;
                }

                bool IsLockedOn = false;
                foreach (ActionCharacter ActivePlayer in Monsters.ListPlayer)
                {
                    IsLockedOn |= ActivePlayer.IsLockedOn && ActiveMonster.CharacterId == ActivePlayer.TargetNumber;
                }

                ActiveMonster.LifeGauge.SetView(IsLockedOn);
                Vector3 GaugePosition = ActiveMonster.GetTargetPosition() + new Vector3(0f, ActiveMonster.BodyHeight, 0f);
                ActiveMonster.LifeGauge.Set(GaugePosition, ActiveMonster.MaximumLife, ActiveMonster.Life, (int)(0.9f + ActiveMonster.Gekirin), false);
                ActiveMonster.LifeGauge.Step();
            }

            BossLifeGauge.Set(Vector3.Zero, BossMaximumLife, BossLife, 0, true);
            BossLifeGauge.Step();
        }

        /// <summary>
        /// The dungeon's follow camera for one tick: locked on, the follow point leans toward the monster and the eye keeps it on the screen;
        /// the cancel button (which also locks on) swings the eye behind the character, or behind it as it looks at the locked monster (RotBack).
        /// </summary>
        private void UpdateCamera()
        {
            if (MaxCamera.IsOpen)
            {
                StepPhotoCamera();
                return;
            }

            // The fishing moved it already.
            if (Fishing.IsOpen)
            {
                return;
            }

            if (ActiveTownRoom != null)
            {
                if (ActiveTownRoom.HasTrainCamera())
                {
                    Camera.ShowTrain(Player.Position, ActiveTownRoom.GetTrainCameraHeight());
                    return;
                }

                if (FixedCameraAge % FixedCameraTicks == 0)
                {
                    ActiveFixedCamera = Floor.Map.GetFixedCamera(Player.Position);
                }

                ++FixedCameraAge;
                if (ActiveFixedCamera != null)
                {
                    Camera.ShowFixed(ActiveFixedCamera.Position, Player.Position);
                    return;
                }
            }

            ActionMonster LockedMonster = null;
            if (Player.IsLockedOn && Player.TargetNumber >= 0)
            {
                LockedMonster = Monsters.GetMonster(Player.TargetNumber);
            }

            if (Monsters.IsCameraResetAsked)
            {
                Camera.ResetHeights();
                Monsters.IsCameraResetAsked = false;
            }

            if (Monsters.IsCameraLed)
            {
                Camera.StepLed(Monsters.LedCameraPosition, Monsters.LedCameraTarget, Player.Position);
                return;
            }

            ActionMonster Boss = Monsters.GetMonster(ActionCollisionPrimitive.FirstMonsterCharacterId);
            if (Monsters.CameraMode == GridFloorCamera.ModeBoss && Boss != null)
            {
                Camera.WatchBoss(Player.Position, Player.BodyHeight, Boss.GetTargetPosition(), Monsters.Quake.GetLift());
                return;
            }

            if (Monsters.CameraMode == GridFloorCamera.ModeFollowLow)
            {
                Camera.LowerHeights();
            }

            Vector3 LockedPosition = Vector3.Zero;
            if (LockedMonster != null)
            {
                LockedPosition = LockedMonster.Position;
            }

            Camera.Update(Player.Position, Player.Facing, GetCameraTurn(), 0f, Monsters.Quake.GetLift(), LockedMonster != null, LockedPosition,
                Floor.CameraCollision);
            Monsters.LedCameraPosition = Camera.NextPosition;
            Monsters.LedCameraTarget = Camera.NextTarget;

            if (PlayerInput.IsCancelPressed)
            {
                float Angle = Player.Facing;
                if (LockedMonster != null)
                {
                    Vector3 ToMonster = LockedMonster.Position - Player.Position;
                    Angle = (float)Math.Atan2(ToMonster.X, ToMonster.Z);
                }

                Camera.FaceBehind(Angle);
            }
        }

        /// <summary>
        /// The pad for one tick: the latched presses (used up here), the held buttons and the stick turned onto the ground by the camera.
        /// </summary>
        private void ReadPad()
        {
            if (Fishing.IsOpen)
            {
                ReadFishingPad();
                return;
            }

            if (!MaxCamera.IsOpen && IsSquareLatched && HasCameraReady())
            {
                ClearLatches();
                MaxCamera.Open(Player.Facing);
            }

            bool IsAiming = MaxCamera.IsOpen;
            PlayerInput.IsConfirmPressed = IsConfirmLatched && !IsAiming;
            PlayerInput.IsSquarePressed = IsSquareLatched && !IsAiming;
            PlayerInput.IsConfirmHeld = ActivePad.InputConfirmHold();
            PlayerInput.IsL1Held = ActivePad.InputLButtonHold();
            PlayerInput.IsR1Held = ActivePad.InputRButtonHold();
            PlayerInput.IsCancelPressed = IsCancelLatched && !IsAiming;
            if (!IsAiming)
            {
                ClearLatches();
            }

            if (ActiveTownRoom != null || IsAiming)
            {
                PlayerInput.IsConfirmPressed = false;
                PlayerInput.IsSquarePressed = false;
                PlayerInput.IsConfirmHeld = false;
                PlayerInput.IsR1Held = false;
                PlayerInput.IsCancelPressed = false;
            }

            Vector3 Direction = Vector3.Zero;
            if (!IsAiming)
            {
                Direction = GetStickDirection();
            }

            if (ActiveMember.Status.Has(ActionCharacterStatus.Slow))
            {
                Direction *= 0.5f;
            }

            PlayerInput.MoveX = Direction.X;
            PlayerInput.MoveZ = Direction.Z;
            ReadStick();
        }

        private void ReadStick()
        {
            Vector2 Stick = ActivePad.GetMove();
            PlayerInput.StickX = Stick.X;
            PlayerInput.StickY = -Stick.Y;
            if (Stick != Vector2.Zero)
            {
                return;
            }

            if (ActivePad.InputRightHold())
            {
                PlayerInput.StickX += 1f;
            }

            if (ActivePad.InputLeftHold())
            {
                PlayerInput.StickX -= 1f;
            }

            if (ActivePad.InputDownHold())
            {
                PlayerInput.StickY += 1f;
            }

            if (ActivePad.InputUpHold())
            {
                PlayerInput.StickY -= 1f;
            }
        }

        /// <summary>
        /// Q and E stand for the right stick's left and right: Q turns the camera by StickTurn a tick, E the other way.
        /// </summary>
        private float GetCameraTurn()
        {
            float Turn = 0f;
            if (ActivePad.KeyHold(Keys.Q))
            {
                Turn += GridFloorCamera.StickTurn;
            }

            if (ActivePad.KeyHold(Keys.E))
            {
                Turn -= GridFloorCamera.StickTurn;
            }

            if (Options.GetChoice(DarkCloud2Options.Lines.CameraRotation) != 0)
            {
                Turn = -Turn;
            }

            return Turn;
        }

        /// <summary>
        /// Where the stick or the arrows point on the ground, as long as the stick is pushed, 1 at most.
        /// </summary>
        private Vector3 GetStickDirection()
        {
            Vector2 Stick = ActivePad.GetMove();
            if (Stick != Vector2.Zero)
            {
                return Camera.GetGroundForward() * Stick.Y + Camera.GetGroundRight() * Stick.X;
            }

            Vector3 Direction = Vector3.Zero;

            if (ActivePad.InputUpHold())
            {
                Direction += Camera.GetGroundForward();
            }

            if (ActivePad.InputDownHold())
            {
                Direction -= Camera.GetGroundForward();
            }

            if (ActivePad.InputRightHold())
            {
                Direction += Camera.GetGroundRight();
            }

            if (ActivePad.InputLeftHold())
            {
                Direction -= Camera.GetGroundRight();
            }

            if (Direction.LengthSquared() > 0.0001f)
            {
                Direction.Normalize();
            }

            return Direction;
        }

        /// <summary>
        /// One player has the whole screen; two have half of it each, with a picture of its own for its blur, its water and its menus.
        /// </summary>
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
            int SeatWidth = (ScreenView.Width - SeatBorderWidth) / SeatCount;
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                ArraySeatTarget[S] = PrepareScreenTarget(ArraySeatTarget[S], new Viewport(0, 0, SeatWidth, ScreenView.Height));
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
            g.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
            for (int S = 0; S < ListSeat.Count; ++S)
            {
                g.Draw(ArraySeatTarget[S], new Vector2(S * (SeatWidth + SeatBorderWidth), 0f), Color.White);
            }

            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }

        /// <summary>
        /// The second player has asked to play and waits for a place where both can.
        /// </summary>
        private void DrawWaitingPlayer(CustomSpriteBatch g)
        {
            if (!IsSecondPlayerIn || FloorEventStep != FloorEventSteps.None || MainMenu.IsOpen || ItemMenu.IsOpen || PartnerMenu.IsOpen || FloorMap.IsOpen || SaveMenu.IsOpen
                || ShopMenu.IsOpen || AquariumMenu.IsOpen || RaceFishMenu.IsOpen || Fishing.IsOpen || IsKeywordAsked)
            {
                return;
            }

            string WaitingText = "Player 2 waits.";
            if (GetOtherMember() == null)
            {
                WaitingText = "Player 2 waits for Max and Monica to be together.";
            }

            g.End();
            HudInterface.Begin(g, false);
            DrawSeatText(g, WaitingText, WaitingTextTop);
            g.End();
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }

        /// <summary>
        /// A line of the game's own letters in the middle of the active player's part of the screen, in a batch already begun.
        /// </summary>
        private void DrawSeatText(CustomSpriteBatch g, string Text, int Top)
        {
            HudInterface.Font.DrawText(g, Text, (BrightSky2Interface.ScreenWidth - HudInterface.Font.GetTextWidth(Text)) / 2, Top, SeatTextShade, SeatTextShade, SeatTextShade,
                SeatTextShade);
        }

        /// <summary>
        /// What a fallen player waits for and what the other one can do, with how far it is.
        /// </summary>
        private void DrawFallenPlayer(CustomSpriteBatch g)
        {
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.Player.HP > 0 || Seat.DeadTicks < RescueWaitTicks || ItemMenu.IsOpen || MainMenu.IsOpen || PartnerMenu.IsOpen)
                {
                    continue;
                }

                string FallenText = "Your partner can help you up.";
                if (Seat != ActiveSeat)
                {
                    FallenText = "Stay by your partner to help.";
                }

                g.End();
                HudInterface.Begin(g, false);
                DrawSeatText(g, FallenText, RescueTextTop);
                HudInterface.FillBox(g, RescueGaugeLeft, RescueGaugeTop, RescueGaugeLeft + RescueGaugeWidth, RescueGaugeTop + RescueGaugeHeight, Color.Black * 0.6f);
                HudInterface.FillBox(g, RescueGaugeLeft + 1, RescueGaugeTop + 1, RescueGaugeLeft + 1 + (int)((RescueGaugeWidth - 2) * Seat.RescueRate),
                    RescueGaugeTop + RescueGaugeHeight - 1, Color.LightSkyBlue);
                g.End();
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            }
        }

        /// <summary>
        /// The part of the screen of the active seat; while the coin or a treasure box runs it is drawn into the crossfade's picture and copied out, and
        /// at the event's crossfade that picture dissolves over the floor.
        /// </summary>
        private void DrawSeat(CustomSpriteBatch g)
        {
            if (SecondSeat != null && FirstSeat.Place != SecondSeat.Place)
            {
                Floor.Map.Light.SetCharacterLighting(Lighting);
            }

            if (Floor != null && Floor.Districts != null)
            {
                Floor.Districts.Viewer = GetSeatIndex(ActiveSeat);
            }

            if (SaveMenu != null && SaveMenu.IsOpen)
            {
                g.End();
                SaveMenu.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorMap != null && FloorMap.IsOpen)
            {
                g.End();
                FloorMap.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (ShopMenu != null && ShopMenu.IsOpen)
            {
                g.End();
                ShopMenu.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (Tour != null && TourMenu.IsOpen)
            {
                g.End();
                TourMenu.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (HelpMenu != null && HelpMenu.IsOpen)
            {
                g.End();
                if (MainMenu.IsOpen && !HelpMenu.IsPageShown)
                {
                    MainMenu.DrawBack(g, HelpMenu.FrameDrop);
                }

                HelpMenu.Draw(g);
                if (!HelpMenu.IsPageShown)
                {
                    MainMenu.DrawTitle(g, DarkCloud2MainMenu.Pages.Help);
                }

                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (StoryEvents != null && StoryEvents.Movie.IsShown)
            {
                g.End();
                StoryEvents.Movie.Draw(g);
                StoryEvents.DrawFade(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (IsKeywordAsked || NamedWeapon != null || IsRidepodNamed)
            {
                g.End();
                NameBoard.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (OpenMemo != null && OpenMemo.IsOpen)
            {
                g.End();
                OpenMemo.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (MonsterBook != null && MonsterBook.IsOpen)
            {
                g.End();
                MonsterBook.Draw(g, LastGameTime, ModelEffect);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (OptionMenu != null && OptionMenu.IsOpen)
            {
                g.End();
                MainMenu.DrawBack(g, OptionMenu.FrameDrop);
                OptionMenu.Draw(g);
                if (StartMenu != null)
                {
                    MainMenu.DrawTitle(g, DarkCloud2MainMenu.Pages.Options);
                }
                else
                {
                    MainMenu.DrawNames(g);
                }

                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (WorldMap != null && WorldMap.IsOpen)
            {
                g.End();
                WorldMap.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (AquariumMenu != null && AquariumMenu.IsOpen)
            {
                g.End();
                AquariumMenu.Draw(g, LastGameTime, ModelEffect);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (RaceFishMenu != null && RaceFishMenu.IsOpen)
            {
                g.End();
                RaceFishMenu.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (Inventions != null && Inventions.IsOpen && !Inventions.IsPhotoMenu)
            {
                g.End();
                Inventions.Draw(g, LastGameTime, ModelEffect, Lighting);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (StartMenu != null)
            {
                g.End();
                if (ClothesMenu.IsOpen)
                {
                    ClothesMenu.Draw(g, LastGameTime, ModelEffect, Lighting);
                }
                else
                {
                    StartMenu.Draw(g, LastGameTime, ModelEffect);
                }

                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (Player == null)
            {
                DrawLoadErrors(g);
                return;
            }

            Lighting.BrightRate = SceneBrightness;
            Floor.Lights.BrightRate = SceneBrightness;
            Floor.Lights.ResetSceneAmbient();
            if (FishRace != null && FishRace.IsUnderWater)
            {
                Floor.Lights.SetSceneAmbient(DarkCloud2FishRaceView.WaterAmbient);
            }

            if (MaxCamera.IsPictureNeeded)
            {
                TakePhoto(g);
            }

            if (MainMenu.IsOpen)
            {
                if (MainMenu.IsPictureNeeded)
                {
                    TakeMenuPicture(g);
                }

                if (!PartnerMenu.IsOpen && !FloorMap.IsOpen)
                {
                    DrawMainMenu(g);
                    return;
                }
            }

            MovingPictures.Prepare();
            Viewport ScreenView = GraphicsDevice.Viewport;
            RenderTargetBinding[] ArrayBinding = null;
            bool IsStory = FloorEventStep == FloorEventSteps.Story && CrossfadeTimeLeft <= 0f;
            ActiveScreenTarget = null;
            if (CrossfadeTimeLeft > 0f && !PartnerMenu.IsOpen)
            {
                DrawDissolvedScreen(g, ScreenView);
                return;
            }

            if (!PartnerMenu.IsOpen)
            {
                ArrayBinding = BeginCrossfadeCapture(ScreenView);
                ActiveScreenTarget = CrossfadeTarget;
                if (FloorEventStep == FloorEventSteps.Treasure && !CommandWindow.IsOpen)
                {
                    TreasureEvent.IsPictureNeeded = false;
                }
            }

            DrawView(g);
            if (ArrayBinding == null && CrossfadeTimeLeft <= 0f)
            {
                return;
            }

            g.End();
            if (ArrayBinding != null)
            {
                GraphicsDevice.SetRenderTargets(ArrayBinding);
                GraphicsDevice.Viewport = ScreenView;
            }

            Rectangle ScreenArea = new Rectangle(0, 0, ScreenView.Width, ScreenView.Height);
            if (IsStory && StoryEvents.Raster.IsShown)
            {
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                StoryEvents.Raster.Draw(g, CrossfadeTarget, ScreenView.Width, ScreenView.Height);
                return;
            }

            if (FloorEventStep == FloorEventSteps.FishRace && ArrayBinding != null)
            {
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                DrawFishRace(g, ScreenView);
                return;
            }

            if (ArrayBinding != null)
            {
                g.Begin(SpriteSortMode.Deferred, BlendState.Opaque);
                g.Draw(CrossfadeTarget, ScreenArea, Color.White);
                g.End();
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(CrossfadeTarget, ScreenArea, Color.White * (CrossfadeTimeLeft / CrossfadeTime));
        }

        /// <summary>
        /// CaptureScreen's picture: a target the size of the screen (made again when that changes) that the frame is drawn into; returns the targets
        /// to put back.
        /// </summary>
        private RenderTargetBinding[] BeginCrossfadeCapture(Viewport ScreenView)
        {
            CrossfadeTarget = PrepareScreenTarget(CrossfadeTarget, ScreenView);
            RenderTargetBinding[] ArrayBinding = GraphicsDevice.GetRenderTargets();
            GraphicsDevice.SetRenderTarget(CrossfadeTarget);
            return ArrayBinding;
        }

        /// <summary>
        /// The same target while it has the size of the screen, or a new one in its place.
        /// </summary>
        private RenderTarget2D PrepareScreenTarget(RenderTarget2D OldTarget, Viewport ScreenView)
        {
            if (OldTarget != null)
            {
                if (OldTarget.Width == ScreenView.Width && OldTarget.Height == ScreenView.Height)
                {
                    return OldTarget;
                }

                OldTarget.Dispose();
            }

            return new RenderTarget2D(GraphicsDevice, ScreenView.Width, ScreenView.Height, false, SurfaceFormat.Color, DepthFormat.Depth24Stencil8, 0,
                RenderTargetUsage.PreserveContents);
        }

        /// <summary>
        /// The scene in a target of its own, for its water, its blur and its sun, under the last picture that dissolves.
        /// </summary>
        private void DrawDissolvedScreen(CustomSpriteBatch g, Viewport ScreenView)
        {
            DissolvedTarget = PrepareScreenTarget(DissolvedTarget, ScreenView);
            RenderTargetBinding[] ArrayBinding = GraphicsDevice.GetRenderTargets();
            GraphicsDevice.SetRenderTarget(DissolvedTarget);
            ActiveScreenTarget = DissolvedTarget;
            DrawView(g);
            g.End();
            GraphicsDevice.SetRenderTargets(ArrayBinding);
            GraphicsDevice.Viewport = ScreenView;
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            Rectangle ScreenArea = new Rectangle(0, 0, ScreenView.Width, ScreenView.Height);
            g.Draw(DissolvedTarget, ScreenArea, Color.White);
            g.Draw(CrossfadeTarget, ScreenArea, Color.White * (CrossfadeTimeLeft / CrossfadeTime));
        }

        private bool IsLensFlareShown()
        {
            return Sky != null && Floor.Map.HasLensFlare && Sky.GetFlareColor(EventHour) != Vector3.Zero;
        }

        /// <summary>
        /// DungeonDraw's and EditLoop's blur of what is far, stronger with the option but never while a village is built.
        /// </summary>
        private void DrawDepthBlur()
        {
            if (ActiveScreenTarget == null)
            {
                return;
            }

            float[] ArrayDistance = GridDepthBlur.ArrayDungeonDistance;
            if (Options.GetChoice(DarkCloud2Options.Lines.Blur) != 0 && FloorEventStep != FloorEventSteps.VillageEdit)
            {
                ArrayDistance = GridDepthBlur.ArrayStrongDistance;
            }
            else if (ActiveTownRoom != null)
            {
                ArrayDistance = GridDepthBlur.ArrayTownDistance;
            }

            DepthBlur.Draw(GraphicsDevice, ActiveScreenTarget, Camera.Projection, ArrayDistance);
        }

        /// <summary>
        /// The sun over everything the scene holds, under the marks and the gauges.
        /// </summary>
        private void DrawLensFlare()
        {
            if (ActiveScreenTarget != null && IsLensFlareShown())
            {
                LensFlare.Draw(GraphicsDevice, ActiveScreenTarget, Camera.View, Camera.Projection, Sky.GetFlarePlace(Camera.Position, EventHour),
                    Sky.GetFlareColor(EventHour));
            }
        }

        /// <summary>
        /// The floor, its characters, the menus and the HUD, as the game draws them each frame.
        /// </summary>
        private void DrawScreen(CustomSpriteBatch g)
        {
            g.End();
            ModelEffect.FogEnabled = false;
            if (PartnerMenu.IsOpen || FloorEventStep == FloorEventSteps.LeaveNotice)
            {
                GraphicsDevice.Clear(Color.Black);
            }
            else
            {
                GraphicsDevice.Clear(Floor.Map.Light.BackColor);
            }

            if (PartnerMenu.IsOpen)
            {
                if (MainMenu.IsOpen)
                {
                    MainMenu.DrawBack(g, 0f);
                    PartnerMenu.DrawPage(g);
                    MainMenu.DrawNames(g);
                    PartnerMenu.DrawFront(g);
                }
                else
                {
                    PartnerMenu.Draw(g);
                    MainMenu.DrawTitle(g, DarkCloud2MainMenu.Pages.Character);
                }

                if (MonsterBox.IsOpen)
                {
                    MonsterBox.Draw(g, LastGameTime, ModelEffect);
                }

                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorEventStep == FloorEventSteps.LeaveNotice)
            {
                CommandWindow.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorEventStep == FloorEventSteps.VillageEdit && ActiveVillage.Building.Menu.IsOpen)
            {
                ActiveVillage.Building.Menu.Draw(g, LastGameTime, ModelEffect, Floor);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorEventStep == FloorEventSteps.VillageHouse && !IsStandFading)
            {
                ActiveVillage.HouseMenu.Draw(g, LastGameTime, ModelEffect, Lighting);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            GraphicsDevice.BlendState = BlendState.AlphaBlend;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;

            if (Sky != null)
            {
                Sky.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Camera.Position, EventHour);
            }

            Floor.Map.Light.SetFog(ModelEffect);
            Floor.ClearCameraWay(Camera.Position);
            Floor.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Camera.Target);
            if (Floor.RiverView != null && Floor.RiverView.HasRiver)
            {
                Floor.RiverView.DrawWater(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, ActiveScreenTarget);
            }

            if (RoomWater != null)
            {
                RoomWater.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveScreenTarget, Floor);
            }

            Floor.Map.Light.SetLastCharacterLights(Lighting);
            foreach (GridMapCharacter ActivePiece in ListMapCharacter)
            {
                ActivePiece.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Lighting);
            }

            if (ActiveTownRoom != null)
            {
                DrawDepthBlur();
                Floor.Lights.SetBoxLighting(BoxLighting);
                TownBoxes.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, BoxLighting, GetMonsterModel(TownTreasureBoxes.ModelPath));
                MapSavePoint.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Lighting);
            }

            if (PeopleOfMap != null)
            {
                PeopleOfMap.CheckView(StoryEvents.Scene, Floor.Districts, Camera.View, Camera.Projection);
            }

            DrawShadows();
            Monsters.RandomStones.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Camera.Target);
            RandomCircles.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Player.Position);
            TreasureBoxes.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Camera.Target, Lighting);
            DrawCoinEvent();

            if (FloorEventStep == FloorEventSteps.Treasure && TreasureEvent.IsScene)
            {
                TreasureEvent.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Lighting);
                if (ActiveTownRoom == null)
                {
                    DrawDepthBlur();
                }

                DrawLensFlare();
                DrawStatusBoard(g);
                CommandWindow.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            DrawPlayers();

            if (FloorEventStep == FloorEventSteps.FishRace)
            {
                RaceView.Draw(LastGameTime, ModelEffect, Camera, Lighting, Floor.Lights, FishRace);
            }

            if (Fishing.IsOpen)
            {
                FishingView.Draw(LastGameTime, ModelEffect, Camera, Lighting, Player.GetAmbient(Lighting.Ambient), Fishing);
            }

            if (AreSceneCharactersDrawn())
            {
                StoryEvents.Scene.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Lighting);
                DrawCostumeWeapons();
            }

            if (FloorEventStep != FloorEventSteps.Story && StoryEvents.Scene.Spheda.IsPlaying)
            {
                StoryEvents.Scene.DrawSphedaCounter(GraphicsDevice, Camera.View, Camera.Projection);
            }

            GeoStone.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Lighting, Player.Position);
            if (FloorEventStep != FloorEventSteps.Story || StoryEvents.AreMonstersShown)
            {
                DrawMonsters();
            }

            if (ActiveTownRoom == null)
            {
                DrawDepthBlur();
            }

            Monsters.PullItems.Draw(GraphicsDevice, Camera.View, Camera.Projection);
            Monsters.GetGiftMarkPositions(ListGiftMarkPosition);
            Monsters.PullItems.DrawGiftMarks(GraphicsDevice, Camera.View, Camera.Projection, ListGiftMarkPosition);
            Fires.Draw(GraphicsDevice, Floor.Lights, Camera.View, Camera.Projection, Camera.Target, Floor.ShownDistance, ActiveScreenTarget);
            if (ActiveSeat.Place == MainPlace)
            {
                DrawEffects(Effects, Camera.View, Camera.Projection);
                DrawGunShots();
            }

            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.Place == ActiveSeat.Place)
                {
                    BulletMesh.Draw(GraphicsDevice, Camera.View, Camera.Projection, Seat.Player.ListBullet);
                }
            }

            Vector3 LitColor = Floor.Map.Light.GetSpriteColor();
            if (ActiveSeat.Place == MainPlace)
            {
                EffectMesh.Draw(Camera.View, Camera.Projection, Effects.GetEffects(), BattleEffects, Monsters.GunShots, LitColor, HealingSpring);
            }

            if (IsInHeimRada())
            {
                Steam.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveVillage.Map, Floor.Map.Light);
            }

            if (IsFireFalling())
            {
                Embers.Draw(GraphicsDevice, Camera.View, Camera.Projection, Camera.Position, Camera.Target);
            }

            ModelEffect.FogEnabled = false;
            DrawLensFlare();
            if (IsPhotoDrawn)
            {
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (MaxCamera.IsOpen && !MaxCamera.IsLookingRound)
            {
                if (Inventions.IsOpen)
                {
                    Inventions.Draw(g, LastGameTime, ModelEffect, Lighting);
                }
                else
                {
                    MaxCamera.Draw(g, Photos);
                }

                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            DrawRedMark();
            DrawMonsterMarks();
            DrawLockOnMark(g);

            if (FloorEventStep == FloorEventSteps.VillageEdit)
            {
                ActiveVillage.Building.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera, Lighting);
                ActiveVillage.Building.DrawInterface(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                DrawVillageEditHelp(g);
                return;
            }

            if (QuickChange.IsActive)
            {
                QuickChange.Draw(g, HudInterface);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorEventStep == FloorEventSteps.Story && EditedStory.IsPlaying)
            {
                // What the scene shows over the map is its own.
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorEventStep == FloorEventSteps.Story)
            {
                if (ActiveTownRoom == null)
                {
                    DrawStatusBoard(g);
                }

                DrawSphedaShot(g);
                DrawStoryEvent(g);
                StoryEvents.Stopwatch.Draw(g);
                StoryEvents.DrawMessages(g, Camera.View, Camera.Projection);
                if (Tour != null && TourCard.IsOpen)
                {
                    TourCard.Draw(g);
                }

                if (StoryEvents.IsAskingSelect())
                {
                    DrawSelectHelp(g);
                }

                if (IsStationChoiceOpen || FloorEventStep == FloorEventSteps.BookNotice)
                {
                    CommandWindow.Draw(g);
                }

                if (ItemMenu.IsOpen)
                {
                    DrawItemMenu(g);
                }

                if (FreeRaceMenu != null && FreeRaceMenu.IsOpen)
                {
                    FreeRaceMenu.Draw(g);
                }

                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorEventStep == FloorEventSteps.FishRace)
            {
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorEventStep == FloorEventSteps.TrainBattle)
            {
                DrawTrainBattle(g);
                return;
            }

            float ShownShade = Math.Max(FloorShade, ActiveSeat.ArrivalShade);
            if (ShownShade > 0f)
            {
                HudInterface.BeginMenu(g, false, Rectangle.Empty);
                HudInterface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * ShownShade);
                g.End();
            }

            if (ItemMenu.IsOpen)
            {
                DrawItemMenu(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (Fishing.IsOpen)
            {
                FishingView.DrawInterface(g, Camera, Fishing);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                DrawFishingHelp(g);
                return;
            }

            if (ActiveTownRoom == null)
            {
                DrawHud(g);
            }
            else
            {
                StoryEvents.Stopwatch.Draw(g);
            }

            if (!IsEventRunningHere())
            {
                StoryEvents.DrawFade(g);
            }

            if (FloorEventStep == FloorEventSteps.FloorClearScene)
            {
                FloorClear.Draw(g);
            }

            if (CommandWindow.IsOpen)
            {
                CommandWindow.Draw(g);
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            if (Tour != null && TourCard.IsOpen)
            {
                g.End();
                TourCard.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            }
            else if (!FloorTitle.IsShown && !CommandWindow.IsOpen && FloorEventStep == FloorEventSteps.None && !IsBossFloor() && ListSeat.Count < SeatCount)
            {
                DrawHelp(g);
            }

            for (int E = 0; E < ListLoadError.Count && E < 5; ++E)
            {
                TextHelper.DrawText(g, ListLoadError[E], new Vector2(10, 120 + E * 20), Color.LightGray);
            }
        }

        /// <summary>
        /// The leader of the party is seen unless a story event hides it or dresses Max for its scene.
        /// </summary>
        private bool IsPlayerDrawn()
        {
            return !MaxCamera.IsOpen && FloorEventStep != FloorEventSteps.FishRace && FloorEventStep != FloorEventSteps.TrainBattle
                && (FloorEventStep != FloorEventSteps.Story || StoryEvents.Scene.IsPartyCharacterShown);
        }

        /// <summary>
        /// The pictures of a story event and its fade, over the status board. The fade ends on the floor once the event is over.
        /// </summary>
        /// <summary>
        /// CSphida::Draw during a shot: the board with its gauge, the map and the keys.
        /// </summary>
        private void DrawSphedaShot(CustomSpriteBatch g)
        {
            StoryEventSpheda Spheda = StoryEvents.Scene.Spheda;
            if (Spheda.IsMapShown && GetActiveRoom() == null)
            {
                MiniMap.DrawShot(g, HudInterface, Spheda, Player.Position, Player.Facing);
            }

            if (!Spheda.IsBoardShown)
            {
                return;
            }

            ShotBoard.Draw(g, StoryEvents.Scene.GetSphedaPicture(), Spheda);
            if (Spheda.IsMapShown)
            {
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                TextHelper.DrawText(g, "Arrows aim, X starts the gauge, X sets the power, X strikes (hold the arrows for the spin).",
                    new Vector2(10, GraphicsDevice.Viewport.Height - 40), Color.White);
                TextHelper.DrawText(g, "Z stops, Tab changes the map, I/J/K/L move it.", new Vector2(10, GraphicsDevice.Viewport.Height - 22), Color.White);
                g.End();
            }
        }

        private void DrawStoryEvent(CustomSpriteBatch g)
        {
            StoryEvents.Scene.DrawSprites(g, HudInterface);
            StoryEvents.Sepia.Draw(g, GraphicsDevice.Viewport.Width, GraphicsDevice.Viewport.Height);
            StoryEvents.DrawFade(g);
        }

        /// <summary>
        /// The picture of the race, bent while the camera is under water, then its board, the speaker's words and the fade.
        /// </summary>
        private void DrawFishRace(CustomSpriteBatch g, Viewport ScreenView)
        {
            if (FishRace.IsUnderWater)
            {
                RaceView.DrawRipples(g, CrossfadeTarget, ScreenView.Width, ScreenView.Height);
            }
            else
            {
                g.Draw(CrossfadeTarget, new Rectangle(0, 0, ScreenView.Width, ScreenView.Height), Color.White);
            }

            g.End();
            StoryEvents.DrawMessages(g, Camera.View, Camera.Projection);
            RaceView.DrawInterface(g, FishRace);
            StoryEvents.DrawFade(g);
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
        }

        /// <summary>
        /// The leader of the party with its parts, its weapons and the trails of its swords.
        /// </summary>
        private void DrawPlayers()
        {
            PlayerSeat ViewSeat = ActiveSeat;
            GridFloorCamera ViewCamera = Camera;
            foreach (PlayerSeat Seat in ListSeat)
            {
                if (Seat.Place != ViewSeat.Place)
                {
                    continue;
                }

                SelectSeat(Seat);
                // Through the character's own eyes only the other one is seen.
                if (Seat != ViewSeat || IsPlayerDrawn())
                {
                    DrawPlayer(ViewCamera);
                }
            }

            SelectSeat(ViewSeat);
        }

        private void DrawPlayer(GridFloorCamera ViewCamera)
        {
            CharacterModel PlayerModel = ActiveMember.Model;
            Player.PoseModel(PlayerModel);
            Floor.Lights.LightCharacter(Lighting, Player.Position, true);
            Vector3 PlayerAmbient = Player.GetAmbient(Lighting.Ambient);
            PlayerModel.SetLighting(Lighting, PlayerAmbient, Player.World);
            PlayerModel.SetMaterialTextures(GetMovingPictures(PlayerModel, ActiveMember.Character.ModelPath, null));
            PlayerModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, ViewCamera.View, ViewCamera.Projection, Player.World, 1f);
            foreach (ActionCharacterPart ActivePart in Player.ListPart)
            {
                ActivePart.Model.SetLighting(Lighting, PlayerAmbient, ActivePart.World);
                ActivePart.Model.SetMaterialTextures(GetMovingPictures(ActivePart.Model, ActivePart.Definition.ModelPath, null));
                ActivePart.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, ViewCamera.View, ViewCamera.Projection, ActivePart.World, 1f);
            }

            bool IsStory = FloorEventStep == FloorEventSteps.Story;
            if (Player.IsMainWeaponShown && ActiveTownRoom == null && !Fishing.IsOpen && (!IsStory || StoryEvents.Scene.IsMainWeaponShown))
            {
                DrawWeapon(MainWeaponModel, Player.GetMainWeaponWorld(), PlayerAmbient, ViewCamera);
            }

            if (Player.IsSubWeaponShown && ActiveTownRoom == null && !Fishing.IsOpen && (!IsStory || StoryEvents.Scene.IsSubWeaponShown))
            {
                DrawWeapon(SubWeaponModel, Player.GetSubWeaponWorld(), PlayerAmbient, ViewCamera);
            }

            if (SwordTrailMesh != null)
            {
                SwordTrailMesh.Draw(GraphicsDevice, ViewCamera.View, ViewCamera.Projection, Player.Trail);
            }
        }

        /// <summary>
        /// The weapons of the dungeon's own character while an event gives it other motions.
        /// </summary>
        private void DrawCostumeWeapons()
        {
            if (ActiveTownRoom != null)
            {
                return;
            }

            if (EditedStory.IsPlaying)
            {
                DrawHeldWeapon(MainWeaponModel, EditedStory.GetWeaponHolder(StoryScene.MainWeaponName), ActiveMember.Character.MainWeaponFrame);
                DrawHeldWeapon(SubWeaponModel, EditedStory.GetWeaponHolder(StoryScene.SubWeaponName), ActiveMember.Character.SubWeaponFrame);
                return;
            }

            StoryEventObject Leader = StoryEvents.Scene.GetArmedCostume();
            if (StoryEvents.Scene.IsMainWeaponShown)
            {
                DrawHeldWeapon(MainWeaponModel, Leader, ActiveMember.Character.MainWeaponFrame);
            }

            if (StoryEvents.Scene.IsSubWeaponShown)
            {
                DrawHeldWeapon(SubWeaponModel, Leader, ActiveMember.Character.SubWeaponFrame);
            }
        }

        private void DrawHeldWeapon(CharacterModel WeaponModel, StoryEventObject Holder, string FrameName)
        {
            if (WeaponModel == null || Holder == null || !Holder.IsShown)
            {
                return;
            }

            Floor.Lights.LightCharacter(Lighting, Holder.GetPosition(), true);
            DrawWeapon(WeaponModel, Holder.GetNodeWorld(FrameName), Player.GetAmbient(Lighting.Ambient), Camera);
        }

        /// <summary>
        /// What moves by itself on a model: the eyes of Max and Monica are in their clothes' bank, the rest in the model's own pack. DicSpareTexture holds
        /// the second pictures a boss wears, which its pack's groups then move.
        /// </summary>
        private Dictionary<int, Texture2D> GetMovingPictures(CharacterModel Model, string ModelPath, ActionMonster Wearer)
        {
            if (Wearer != null && Wearer.DicSpareTexture != null)
            {
                return MovingPictures.GetMaterialTextures(Model, GetPackFolder(ModelPath), BrightSky2Content.GetPictureBankFolder(Wearer.SpareBankPath), Wearer.DicSpareTexture);
            }

            string PackFolder = GetPackFolder(ModelPath);
            if (Wearer == null && Model == ActiveMember.Model && ActiveMember.Character.Number <= ActionCharacter.CharacterMonica)
            {
                PackFolder = GetClothesPath(ActiveMember);
            }

            return MovingPictures.GetMaterialTextures(Model, PackFolder, PackFolder, null);
        }

        private static string GetPackFolder(string ModelPath)
        {
            int PackEnd = ModelPath.IndexOf(BrightSky2Content.CharacterPackExtension);
            if (PackEnd < 0)
            {
                return ModelPath;
            }

            return ModelPath.Substring(0, PackEnd);
        }

        private void DrawSelectHelp(CustomSpriteBatch g)
        {
            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            TextHelper.DrawText(g, "G is the select button.", new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
            g.End();
        }

        private void DrawVillageEditHelp(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Arrows move (Shift by one), Q/E and Page Up/Down camera, W menu, G walk.", new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
        }

        /// <summary>
        /// The keys, at the bottom where the floor's title shows first.
        /// </summary>
        private void DrawHelp(CustomSpriteBatch g)
        {
            if (Tour != null)
            {
                TextHelper.DrawText(g, "Spheda: X by the ball, S near the ball calls it for a shot, S away from it gives the hole up,",
                    new Vector2(10, GraphicsDevice.Viewport.Height - 44), Color.White);
                TextHelper.DrawText(g, "W clubs, H help, Tab map, Q/E camera, Enter score card, Z title.", new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
                return;
            }

            if (FreeRaceMenu != null)
            {
                TextHelper.DrawText(g, "Free Race: X talks to the people at the desk, Q/E view, Z title.", new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
                return;
            }

            if (ActiveTownRoom != null)
            {
                string TownHelp = GetTownPlaceName() + ": X talk, D camera, T look round, R partner, W menu, I inventions, H help, Q/E view, F5 save, Z leave.";
                if (IsInVillage() && StoryEvents.GetFlag(ActiveVillage.EditFlag) != 0)
                {
                    TownHelp = ActiveTownRoom.PlaceName + ": X talk, D camera, T look round, R partner, W menu, I inventions, H help, Q/E view, G build, F5 save, Z leave.";
                }

                TextHelper.DrawText(g, TownHelp, new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
                return;
            }

            if (ActiveBossRoom != null && ActiveBossRoom.IsSphedaWaiting(StoryEvents))
            {
                TextHelper.DrawText(g, "Spheda: X by the ball with the club in Max's hand (W menu), or talk to Monica and she takes the shot.",
                    new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
                return;
            }

            TextHelper.DrawText(g, GetFloorPlaceName() + ", seed " + FloorSeed + ": X attack (hold to charge), D gun, magic or item,",
                new Vector2(10, GraphicsDevice.Viewport.Height - 64), Color.White);
            TextHelper.DrawText(g, "C guard (Monica: X lifts then throws, D swings the magic sword), I inventions, H help, F5 save,", new Vector2(10, GraphicsDevice.Viewport.Height - 44), Color.White);
            TextHelper.DrawText(g, "F lock-on, T look round, V partner, B ride, R partner menu, Q/E camera, W menu, Tab map, 1/2 item, A new floor, Z leave.",
                new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
        }

        private void DrawItemMenu(CustomSpriteBatch g)
        {
            if (!MainMenu.IsOpen)
            {
                ItemMenu.DrawBack(g);
                MainMenu.DrawTitle(g, DarkCloud2MainMenu.Pages.Item);
            }

            if (ItemMenu.StatusWeapon != null)
            {
                if (!SynthesisMenu.IsWeaponHidden)
                {
                    LensStage.DrawWeapon(GraphicsDevice, LastGameTime, ModelEffect, LoadStatusModel(ItemMenu.StatusWeapon));
                }
            }
            else
            {
                LensStage.DrawMember(GraphicsDevice, LastGameTime, ModelEffect, Lighting, LoadWeaponModel(MenuMember.MainWeapon), LoadWeaponModel(MenuMember.SubWeapon));
                DrawEffects(LensEffects, LensStage.GetView(), ItemMenuStage.GetProjection());
                EffectMesh.Draw(LensStage.GetView(), ItemMenuStage.GetProjection(), LensEffects.GetEffects(), null, null, Vector3.One, null);
            }

            UseEffects.DrawLens(g, LastGameTime, ModelEffect, LensStage);
            ItemMenu.DrawPanels(g, MenuMember, GetMenuLife(), Bag.GetBadgeOfForm(Bag.MonsterFormNumber), Bag, ItemTable, PartyGoods);
            SynthesisMenu.DrawBuildUpEffect(GraphicsDevice, LastGameTime, ModelEffect, LensStage);
            SynthesisMenu.Draw(g);
            if (SynthesisMenu.IsHandShown || (SynthesisMenu.Mode == WeaponSynthesisMenu.Modes.Closed && !CommandWindow.IsOpen))
            {
                ItemMenu.DrawHand(g);
            }

            FishSteam.Draw(g);
            UseEffects.Draw(g);
            CommandWindow.Draw(g);
            if (!MainMenu.IsOpen)
            {
                MonsterBox.Draw(g, LastGameTime, ModelEffect);
            }
        }

        /// <summary>
        /// CLockOnModel::Draw and DrawMess while the status board shows: the diamond over the character's target, or the corners round it once locked,
        /// and the monster's name.
        /// </summary>
        private void DrawLockOnMark(CustomSpriteBatch g)
        {
            if (!StatusBoard.IsStatusBarShown || ItemMenu.IsOpen)
            {
                return;
            }

            Vector3 EntryPosition;
            float EntrySize;
            ActionMonster Target = ActionLockOnMark.GetMarkedMonster(Monsters, Player.TargetNumber, out EntryPosition, out EntrySize);
            if (Target == null)
            {
                return;
            }

            if (Player.IsLockedOn)
            {
                LockOnMark.DrawCorners(g, HudInterface, Camera.View, Camera.Projection, EntryPosition, EntrySize);
            }
            else if (LockOnModel != null)
            {
                GraphicsDevice.BlendState = BlendState.AlphaBlend;
                GraphicsDevice.DepthStencilState = DepthStencilState.Default;
                GraphicsDevice.RasterizerState = RasterizerState.CullNone;
                LockOnModel.SetUnlit();
                LockOnModel.SetColor(new Vector3(LockOnModelColor));
                LockOnModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, LockOnMark.GetModelWorld(EntryPosition, EntrySize), 1f);
            }

            if (Options.GetChoice(DarkCloud2Options.Lines.MonsterName) == 0)
            {
                LockOnMark.DrawName(g, HudInterface, Camera.View, Camera.Projection, Target, EntryPosition);
            }
        }

        /// <summary>
        /// The HUD in the game's order (DngDraw): the monsters' life gauges, the damage numbers, the character's status board with its warnings, then the
        /// mini map with the monsters', treasure boxes' and circles' marks and the character's arrow (not while an event runs).
        /// </summary>
        private void DrawHud(CustomSpriteBatch g)
        {
            bool IsLifeShown = Options.GetChoice(DarkCloud2Options.Lines.EnemyLife) == 0;
            bool IsRageHidden = Options.GetChoice(DarkCloud2Options.Lines.AngerCounter) != 0;
            ListMapMonsterPosition.Clear();
            ListMapMonsterBlink.Clear();
            foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
            {
                bool IsInClip = ActiveMonster.TargetDistance <= ActiveMonster.ClipDistance;
                if (ActiveMonster.State == ActionMonster.StateNone || (!IsInClip && !Bag.IsSymbolRevealed))
                {
                    continue;
                }

                if (ActiveMonster.CatchState != ActionMonster.CatchHeld && !IsBossFloor())
                {
                    ListMapMonsterPosition.Add(ActiveMonster.Position);
                    ListMapMonsterBlink.Add(ActiveMonster.GateKey > 0 && Bag.AllyNumber == PartyBag.AllyGateKeySeeker);
                }

                if (!IsInClip)
                {
                    continue;
                }

                if (!ActiveMonster.Definition.IsBoss && IsLifeShown)
                {
                    ActiveMonster.LifeGauge.Draw(g, HudInterface, Camera.View, Camera.Projection, IsRageHidden);
                }
            }

            BossLifeGauge.Draw(g, HudInterface, Camera.View, Camera.Projection, false);
            if (StatusBoard.IsStatusBarShown && Options.GetChoice(DarkCloud2Options.Lines.DamagePoints) == 0)
            {
                DamageScores.Draw(g, HudInterface, Camera.View, Camera.Projection, Monsters.ListPlayer);
            }

            DrawStatusBoard(g);
            StoryEvents.Stopwatch.Draw(g);
            if (FloorEventStep == FloorEventSteps.None && GateStep == GateSteps.None && GateTicks < 0 && DoorTicks < 0 && GetActiveRoom() == null)
            {
                TreasureBoxes.GetUnopenedPositions(ListMapBoxPosition);
                RandomCircles.GetActivePositions(ListMapCirclePosition);
                GeoStone.GetPositions(ListMapGeostonePosition);
                ListMapPartnerPosition.Clear();
                foreach (ActionCharacter ActivePlayer in Monsters.ListPlayer)
                {
                    if (ActivePlayer != Player)
                    {
                        ListMapPartnerPosition.Add(ActivePlayer.Position);
                    }
                }

                MiniMap.Draw(g, HudInterface, Player.Position, Player.Facing, ListMapMonsterPosition, ListMapMonsterBlink, ListMapBoxPosition, ListMapCirclePosition,
                    ListMapGeostonePosition, ListMapPartnerPosition, Bag.IsSymbolRevealed, StoryEvents.Scene.Spheda);
            }

            LevelUpInfo.Draw(g, HudInterface);
            MessageTasks.Draw(g, HudInterface);
            FloorTitle.Draw(g);
        }

        /// <summary>
        /// The status board of the character on the floor, with its weapons' gauges, its active items and its ailments.
        /// </summary>
        private void DrawStatusBoard(CustomSpriteBatch g)
        {
            int[] ArrayItemIcon = { -1, -1, -1 };
            int[] ArrayItemCount = { 0, 0, 0 };
            PartyBagSlot[] ArrayActiveSlot = Bag.GetActiveItems(ActiveMember.Character.Number);
            if (ArrayActiveSlot != null)
            {
                for (int S = 0; S < ArrayActiveSlot.Length && S < ArrayItemIcon.Length; ++S)
                {
                    if (!ArrayActiveSlot[S].IsEmpty)
                    {
                        ArrayItemIcon[S] = ItemTable.GetIcon(ArrayActiveSlot[S].ItemNumber);
                        ArrayItemCount[S] = ArrayActiveSlot[S].Count;
                    }
                }
            }

            StatusBoard.ActiveItem = ActiveItems.Cursor;
            int MainIcon = -1;
            int MainWHP = 0;
            int MainMaximumWHP = 0;
            int MainABS = 0;
            int MainMaximumABS = 0;
            OwnedWeapon HeldMainWeapon = ActiveMember.HeldMainWeapon;
            OwnedWeapon HeldSubWeapon = ActiveMember.HeldSubWeapon;
            if (HeldMainWeapon != null)
            {
                MainIcon = HeldMainWeapon.Definition.IconIndex;
                MainWHP = (int)Math.Ceiling(HeldMainWeapon.WHP);
                MainMaximumWHP = HeldMainWeapon.MaximumWHP;
                MainABS = WeaponGrowth.GetShownValue(HeldMainWeapon.Abs);
                MainMaximumABS = (int)WeaponGrowth.GetAbsMaximum(HeldMainWeapon);
            }

            int SubIcon = -1;
            int SubWHP = 0;
            int SubMaximumWHP = 0;
            int SubABS = 0;
            int SubMaximumABS = 0;
            if (HeldSubWeapon != null)
            {
                SubIcon = HeldSubWeapon.Definition.IconIndex;
                SubWHP = (int)Math.Ceiling(HeldSubWeapon.WHP);
                SubMaximumWHP = HeldSubWeapon.MaximumWHP;
                SubABS = WeaponGrowth.GetShownValue(HeldSubWeapon.Abs);
                SubMaximumABS = (int)WeaponGrowth.GetAbsMaximum(HeldSubWeapon);
            }

            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                StatusBoard.DrawRidepod(g, HudInterface, Player.HP, ActiveMember.MaximumHP, SubIcon, MainIcon, MainWHP, MainMaximumWHP, MainABS);
            }
            else if (Player.FormBadge != null)
            {
                StatusBoard.DrawMonster(g, HudInterface, Player.HP, ActiveMember.MaximumHP, (int)Math.Ceiling(Player.FormBadge.HP), (int)Player.FormBadge.MaximumHP,
                    Player.FormBadge.ABS, Player.FormBadge.MaximumABS);
            }
            else
            {
                StatusBoard.Draw(g, HudInterface, Player.HP, ActiveMember.MaximumHP, ArrayItemIcon, ArrayItemCount, Player.GetMagicSwordCounterMax(),
                    Player.MagicSwordCharges, Player.MagicSwordElementShown, MainIcon, MainWHP, MainMaximumWHP, MainABS, MainMaximumABS, SubIcon, SubWHP,
                    SubMaximumWHP, SubABS, SubMaximumABS);
            }

            StatusBoard.DrawStatusIcons(g, HudInterface, ActiveMember.Status.Flags);
        }

        /// <summary>
        /// The shadow of a body, read once; null when its pack has none.
        /// </summary>
        private ActionShadow GetShadow(CharacterModel BodyModel, string BodyModelPath, string ShadowModelName)
        {
            ActionShadow BodyShadow;
            if (DicShadowByModel.TryGetValue(BodyModel, out BodyShadow))
            {
                return BodyShadow;
            }

            BodyShadow = null;
            if (ShadowModelName != string.Empty)
            {
                string ShadowPath = BrightSky2Content.ModelsPath + BrightSky2Content.GetPackShadowPath(BodyModelPath, ShadowModelName) + BrightSky2Content.ModelExtension;
                if (CheckFile(ShadowPath))
                {
                    BodyShadow = new ActionShadow(ShadowPath, BodyModel);
                }
            }

            DicShadowByModel.Add(BodyModel, BodyShadow);
            return BodyShadow;
        }

        /// <summary>
        /// The shadows of DngDraw, once the floor is drawn: the character's, those of the monsters near enough that are not held nor fading, and
        /// the treasure boxes'. Each falls to a plane 20 under the ground its caster stands on.
        /// </summary>
        private void DrawShadows()
        {
            Shadows.Begin();
            Vector3 Direction = DungeonShadows.GetGridFloorDirection(Floor.Map.Light.GetFirstDirection());
            if (AreSceneCharactersDrawn())
            {
                StoryEvents.Scene.AddShadows(Shadows, Direction);
            }

            if (FloorEventStep != FloorEventSteps.Treasure || !TreasureEvent.IsScene)
            {
                foreach (PlayerSeat Seat in ListSeat)
                {
                    if (Seat.Place != ActiveSeat.Place)
                    {
                        continue;
                    }

                    ActionPartyMember ShownMember = Seat.ActiveMember;
                    Seat.Player.PoseModel(ShownMember.Model);
                    ActionShadow PlayerShadow = GetShadow(ShownMember.Model, ShownMember.Character.ModelPath, ShownMember.Character.ShadowModelName);
                    if (PlayerShadow != null && (Seat != ActiveSeat || IsPlayerDrawn()))
                    {
                        PlayerShadow.Pose(Seat.Player.World);
                        Shadows.AddCaster(PlayerShadow, Seat.Player.GetEntryPosition(ActionEntryObject.GroupShadow).Y - ShownMember.Character.ShadowDrop, Direction);
                    }
                }

                foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
                {
                    if ((FloorEventStep == FloorEventSteps.Story && !StoryEvents.AreMonstersShown)
                        || ActiveMonster.State == ActionMonster.StateNone || ActiveMonster.ViewState == ActionMonster.ViewOut || ActiveMonster.CatchState == ActionMonster.CatchHeld
                        || ActiveMonster.TargetDistance > MonsterShadowReach * ActiveMonster.ClipDistance || ActiveMonster.Alpha < MonsterShadowAlpha)
                    {
                        continue;
                    }

                    ActionShadow MonsterShadow = GetShadow(ActiveMonster.Model, ActiveMonster.Definition.ModelPath, ActiveMonster.Definition.ShadowModelName);
                    if (MonsterShadow != null)
                    {
                        ActiveMonster.Motion.Pose(ActiveMonster.Model);
                        MonsterShadow.Pose(ActiveMonster.World);
                        Vector3 GroundPosition;
                        float GroundSize;
                        ActiveMonster.GetEntryObjectPosition(ActionEntryObject.GroupShadow, 0, out GroundPosition, out GroundSize);
                        Shadows.AddCaster(MonsterShadow, GroundPosition.Y - ShadowPlaneDrop, Direction);
                    }
                }
            }

            if (TreasureBoxes.Model != null)
            {
                string BoxModelPath = FloorGroup.Folder + "/" + BrightSky2Content.TreasureBoxModelName;
                string BoxShadowName = BrightSky2Content.TreasureBoxShadowName;
                if (Dungeon.Number == GridDungeon.MoonFlowerPalace)
                {
                    BoxShadowName = string.Empty;
                }

                ActionShadow BoxShadow = GetShadow(TreasureBoxes.Model, BoxModelPath, BoxShadowName);
                foreach (ActionTreasureBox ActiveBox in TreasureBoxes.ArrayBox)
                {
                    if (BoxShadow == null || ActiveBox.State == ActionTreasureBox.States.None
                        || Vector3.Distance(ActiveBox.Position, Camera.Position) >= BoxShadowDistance)
                    {
                        continue;
                    }

                    BoxShadow.Pose(ActiveBox.World * Matrix.CreateTranslation(0f, BoxShadowLift, 0f));
                    Shadows.AddCaster(BoxShadow, ActiveBox.Position.Y - ShadowPlaneDrop, Direction);
                }
            }

            Shadows.Draw(Camera.View, Camera.Projection);
        }

        /// <summary>
        /// The monsters in sight, each posed on its own motion (the models are shared), lit with its flash and faded by its alphas.
        /// </summary>
        private void DrawMonsters()
        {
            foreach (ActionMonster ActiveMonster in Monsters.GetMonsters())
            {
                if (ActiveMonster.State == ActionMonster.StateNone || ActiveMonster.ViewState == ActionMonster.ViewOut || ActiveMonster.DrawAlpha <= 0f)
                {
                    continue;
                }

                Matrix MonsterWorld = ActiveMonster.World;
                Floor.Lights.LightCharacter(Lighting, ActiveMonster.Position, false);
                ActiveMonster.Motion.Pose(ActiveMonster.Model);
                if (ActiveMonster.IsModelUnlit)
                {
                    ActiveMonster.Model.SetUnlit();
                }
                else
                {
                    ActiveMonster.Model.SetLighting(Lighting, ActiveMonster.GetAmbient(Lighting.Ambient), MonsterWorld);
                }

                ActiveMonster.Model.SetColor(ActiveMonster.ModelColor);
                ActiveMonster.Model.FaceCamera(MonsterWorld, Camera.View);
                ActiveMonster.Model.SetMaterialTextures(GetMovingPictures(ActiveMonster.Model, ActiveMonster.Definition.ModelPath, ActiveMonster));
                ActiveMonster.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, MonsterWorld, ActiveMonster.DrawAlpha);
                if (SwordTrailMesh != null)
                {
                    foreach (SwordAfterEffect ActiveTrail in ActiveMonster.ListTrail)
                    {
                        SwordTrailMesh.Draw(GraphicsDevice, Camera.View, Camera.Projection, ActiveTrail);
                    }
                }
            }
        }

        /// <summary>
        /// The effects' models (the poison spit, the clown's knife), each posed on its own motion, in its colour attribute (_CHR_SET_LIGHT_COLOR)
        /// and faded by its own alpha times the attribute's.
        /// </summary>
        private void DrawEffects(ActionEffects ShownEffects, Matrix View, Matrix Projection)
        {
            foreach (ActionEffect ActiveEffect in ShownEffects.GetEffects())
            {
                if (ActiveEffect.Model == null || ActiveEffect.DrawAlpha <= 0f)
                {
                    continue;
                }

                Matrix EffectWorld = ActiveEffect.World * Matrix.CreateTranslation(ActiveEffect.GetDrawOffset());
                ActiveEffect.Motion.Pose(ActiveEffect.Model);
                if (ActiveEffect.IsModelUnlit)
                {
                    ActiveEffect.Model.SetUnlit();
                }
                else
                {
                    ActiveEffect.Model.SetLighting(Lighting, Lighting.Ambient, EffectWorld);
                }

                ActiveEffect.Model.SetColor(ActiveEffect.ModelColor);
                float EffectAlpha = ActiveEffect.DrawAlpha * MathHelper.Clamp(ActiveEffect.ModelColorAlpha / CharacterModel.FullIntensity, 0f, 1f);
                ActiveEffect.Model.FaceCamera(EffectWorld, View);
                ActiveEffect.Model.SetHiddenNodes(ActiveEffect.ListHiddenNode);
                ActiveEffect.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, View, Projection, EffectWorld, EffectAlpha);
            }
        }

        /// <summary>
        /// The models of the shots in flight (CRocketLauncher::Draw, CLaserGun::Draw): along their direction (mgLookAtMatrixZ), unlit, a laser
        /// beam at its scale and in its colour (its frame colour attribute).
        /// </summary>
        private void DrawGunShots()
        {
            if (GrenadeModel != null)
            {
                foreach (ActionGunShots.TrailShot ActiveGrenade in Monsters.GunShots.ArrayRocket)
                {
                    if (ActiveGrenade.State != ActionGunShots.ShotStates.Free && ActiveGrenade.IsModelDrawn)
                    {
                        Matrix GrenadeWorld = ActionGunShots.GetLookAtMatrix(ActiveGrenade.Direction) * Matrix.CreateTranslation(ActiveGrenade.Position);
                        GrenadeModel.SetUnlit();
                        GrenadeModel.SetColor(new Vector3(CharacterModel.FullIntensity));
                        GrenadeModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, GrenadeWorld, 1f);
                    }
                }
            }

            if (LaserModel != null)
            {
                foreach (ActionGunShots.TrailShot ActiveLaser in Monsters.GunShots.ArrayLaser)
                {
                    if (ActiveLaser.State != ActionGunShots.ShotStates.Free && ActiveLaser.IsModelDrawn)
                    {
                        Matrix LaserWorld = Matrix.CreateScale(ActiveLaser.Scale) * ActionGunShots.GetLookAtMatrix(ActiveLaser.Direction)
                            * Matrix.CreateTranslation(ActiveLaser.Position);
                        LaserModel.SetUnlit();
                        LaserModel.SetColor(ActiveLaser.Color);
                        LaserModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, LaserWorld, 1f);
                    }
                }
            }
        }

        private void DrawWeapon(CharacterModel WeaponModel, Matrix WeaponWorld, Vector3 Ambient, GridFloorCamera ViewCamera)
        {
            if (WeaponModel == null)
            {
                return;
            }

            WeaponModel.SetLighting(Lighting, Ambient, WeaponWorld);
            WeaponModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, ViewCamera.View, ViewCamera.Projection, WeaponWorld, 1f);
        }

        private void DrawLoadErrors(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Bright Sky 2 cannot start: run Dark Cloud 2 Import in the Bright Sky editor first.", new Vector2(20, 20), Color.White);

            for (int E = 0; E < ListLoadError.Count && E < 20; ++E)
            {
                TextHelper.DrawText(g, ListLoadError[E], new Vector2(20, 50 + E * 20), Color.LightGray);
            }

            TextHelper.DrawText(g, "Cancel to go back.", new Vector2(20, 470), Color.White);
        }

        #region Active seat

        private GridFloor Floor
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

        private TownRoom ActiveTownRoom
        {
            get
            {
                return ActiveSeat.Place.ActiveTownRoom;
            }
            set
            {
                ActiveSeat.Place.ActiveTownRoom = value;
            }
        }

        private int LeftMapNumber
        {
            get
            {
                return ActiveSeat.Place.LeftMapNumber;
            }
            set
            {
                ActiveSeat.Place.LeftMapNumber = value;
            }
        }

        private int EntryProgram
        {
            get
            {
                return ActiveSeat.Place.EntryProgram;
            }
            set
            {
                ActiveSeat.Place.EntryProgram = value;
            }
        }

        private float EventHour
        {
            get
            {
                return ActiveSeat.Place.EventHour;
            }
            set
            {
                ActiveSeat.Place.EventHour = value;
            }
        }

        private MapPeople PeopleOfMap
        {
            get
            {
                return ActiveSeat.Place.PeopleOfMap;
            }
            set
            {
                ActiveSeat.Place.PeopleOfMap = value;
            }
        }

        private StoryEventPlayer StoryEvents
        {
            get
            {
                return ActiveSeat.Place.StoryEvents;
            }
            set
            {
                ActiveSeat.Place.StoryEvents = value;
            }
        }

        private RoomWaterView RoomWater
        {
            get
            {
                return ActiveSeat.Place.RoomWater;
            }
            set
            {
                ActiveSeat.Place.RoomWater = value;
            }
        }

        private GridSky Sky
        {
            get
            {
                return ActiveSeat.Place.Sky;
            }
            set
            {
                ActiveSeat.Place.Sky = value;
            }
        }

        private List<GridMapCharacter> ListMapCharacter
        {
            get
            {
                return ActiveSeat.Place.ListMapCharacter;
            }
        }

        private SavePoint MapSavePoint
        {
            get
            {
                return ActiveSeat.Place.MapSavePoint;
            }
            set
            {
                ActiveSeat.Place.MapSavePoint = value;
            }
        }

        private TownTreasureBoxes TownBoxes
        {
            get
            {
                return ActiveSeat.Place.TownBoxes;
            }
        }

        private int StandResident
        {
            get
            {
                return ActiveSeat.Place.StandResident;
            }
            set
            {
                ActiveSeat.Place.StandResident = value;
            }
        }

        private bool IsStandFading
        {
            get
            {
                return ActiveSeat.Place.IsStandFading;
            }
            set
            {
                ActiveSeat.Place.IsStandFading = value;
            }
        }

        private bool IsShopWalkDue
        {
            get
            {
                return ActiveSeat.Place.IsShopWalkDue;
            }
            set
            {
                ActiveSeat.Place.IsShopWalkDue = value;
            }
        }

        private VillageHouseDoor HouseDoor
        {
            get
            {
                return ActiveSeat.HouseDoor;
            }
        }

        private GridPlacedEvent PendingHouseBox
        {
            get
            {
                return ActiveSeat.PendingHouseBox;
            }
            set
            {
                ActiveSeat.PendingHouseBox = value;
            }
        }

        private GridPlacedEvent PendingDoorBox
        {
            get
            {
                return ActiveSeat.PendingDoorBox;
            }
            set
            {
                ActiveSeat.PendingDoorBox = value;
            }
        }

        private int ShownResident
        {
            get
            {
                return ActiveSeat.ShownResident;
            }
            set
            {
                ActiveSeat.ShownResident = value;
            }
        }

        private DarkCloud2ShopMenu ShopMenu
        {
            get
            {
                return ActiveSeat.ShopMenu;
            }
            set
            {
                ActiveSeat.ShopMenu = value;
            }
        }

        private GridPlacedEvent StoryBox
        {
            get
            {
                return ActiveSeat.StoryBox;
            }
            set
            {
                ActiveSeat.StoryBox = value;
            }
        }

        private double TickTimeLeft
        {
            get
            {
                return ActiveSeat.TickTimeLeft;
            }
            set
            {
                ActiveSeat.TickTimeLeft = value;
            }
        }

        private int AllyHealTicks
        {
            get
            {
                return ActiveSeat.AllyHealTicks;
            }
            set
            {
                ActiveSeat.AllyHealTicks = value;
            }
        }

        private float AllyHealFraction
        {
            get
            {
                return ActiveSeat.AllyHealFraction;
            }
            set
            {
                ActiveSeat.AllyHealFraction = value;
            }
        }

        private PlayerPad ActivePad
        {
            get
            {
                return ActiveSeat.Pad;
            }
        }

        private ActionCharacterInput PlayerInput
        {
            get
            {
                return ActiveSeat.PlayerInput;
            }
        }

        private bool IsConfirmLatched
        {
            get
            {
                return ActiveSeat.IsConfirmLatched;
            }
            set
            {
                ActiveSeat.IsConfirmLatched = value;
            }
        }

        private bool IsSquareLatched
        {
            get
            {
                return ActiveSeat.IsSquareLatched;
            }
            set
            {
                ActiveSeat.IsSquareLatched = value;
            }
        }

        private bool IsCancelLatched
        {
            get
            {
                return ActiveSeat.IsCancelLatched;
            }
            set
            {
                ActiveSeat.IsCancelLatched = value;
            }
        }

        private ActionPartyMember ActiveMember
        {
            get
            {
                return ActiveSeat.ActiveMember;
            }
            set
            {
                ActiveSeat.ActiveMember = value;
            }
        }

        private ActionCharacter Player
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

        private Weapon MainWeapon
        {
            get
            {
                return ActiveSeat.MainWeapon;
            }
            set
            {
                ActiveSeat.MainWeapon = value;
            }
        }

        private Weapon SubWeapon
        {
            get
            {
                return ActiveSeat.SubWeapon;
            }
            set
            {
                ActiveSeat.SubWeapon = value;
            }
        }

        private CharacterModel MainWeaponModel
        {
            get
            {
                return ActiveSeat.MainWeaponModel;
            }
            set
            {
                ActiveSeat.MainWeaponModel = value;
            }
        }

        private CharacterModel SubWeaponModel
        {
            get
            {
                return ActiveSeat.SubWeaponModel;
            }
            set
            {
                ActiveSeat.SubWeaponModel = value;
            }
        }

        private GridFloorCamera Camera
        {
            get
            {
                return ActiveSeat.Camera;
            }
            set
            {
                ActiveSeat.Camera = value;
            }
        }

        private GridFixedCamera ActiveFixedCamera
        {
            get
            {
                return ActiveSeat.ActiveFixedCamera;
            }
            set
            {
                ActiveSeat.ActiveFixedCamera = value;
            }
        }

        private int FixedCameraAge
        {
            get
            {
                return ActiveSeat.FixedCameraAge;
            }
            set
            {
                ActiveSeat.FixedCameraAge = value;
            }
        }

        private Vector3 SavedCameraPosition
        {
            get
            {
                return ActiveSeat.SavedCameraPosition;
            }
            set
            {
                ActiveSeat.SavedCameraPosition = value;
            }
        }

        private Vector3 SavedCameraTarget
        {
            get
            {
                return ActiveSeat.SavedCameraTarget;
            }
            set
            {
                ActiveSeat.SavedCameraTarget = value;
            }
        }

        private float SavedCameraHeight
        {
            get
            {
                return ActiveSeat.SavedCameraHeight;
            }
            set
            {
                ActiveSeat.SavedCameraHeight = value;
            }
        }

        private ActionStatusBoard StatusBoard
        {
            get
            {
                return ActiveSeat.StatusBoard;
            }
            set
            {
                ActiveSeat.StatusBoard = value;
            }
        }

        private ActionMiniMap MiniMap
        {
            get
            {
                return ActiveSeat.MiniMap;
            }
            set
            {
                ActiveSeat.MiniMap = value;
            }
        }

        private ActionLockOnMark LockOnMark
        {
            get
            {
                return ActiveSeat.LockOnMark;
            }
        }

        private ActionMessageTasks MessageTasks
        {
            get
            {
                return ActiveSeat.MessageTasks;
            }
        }

        private ActionLevelUpInfo LevelUpInfo
        {
            get
            {
                return ActiveSeat.LevelUpInfo;
            }
        }

        private DarkCloud2ActiveItems ActiveItems
        {
            get
            {
                return ActiveSeat.ActiveItems;
            }
            set
            {
                ActiveSeat.ActiveItems = value;
            }
        }

        private int LowLifeTicks
        {
            get
            {
                return ActiveSeat.LowLifeTicks;
            }
            set
            {
                ActiveSeat.LowLifeTicks = value;
            }
        }

        private int DeadTicks
        {
            get
            {
                return ActiveSeat.DeadTicks;
            }
            set
            {
                ActiveSeat.DeadTicks = value;
            }
        }

        private bool IsRedMarkShown
        {
            get
            {
                return ActiveSeat.IsRedMarkShown;
            }
            set
            {
                ActiveSeat.IsRedMarkShown = value;
            }
        }

        private float FloorShade
        {
            get
            {
                return ActiveSeat.FloorShade;
            }
            set
            {
                ActiveSeat.FloorShade = value;
            }
        }

        private GateSteps GateStep
        {
            get
            {
                return ActiveSeat.GateStep;
            }
            set
            {
                ActiveSeat.GateStep = value;
            }
        }

        private GridPlacedEvent GateEvent
        {
            get
            {
                return ActiveSeat.GateEvent;
            }
            set
            {
                ActiveSeat.GateEvent = value;
            }
        }

        private bool IsGateTouched
        {
            get
            {
                return ActiveSeat.IsGateTouched;
            }
            set
            {
                ActiveSeat.IsGateTouched = value;
            }
        }

        private int GateTicks
        {
            get
            {
                return ActiveSeat.GateTicks;
            }
            set
            {
                ActiveSeat.GateTicks = value;
            }
        }

        private GridPlacedEvent DoorEvent
        {
            get
            {
                return ActiveSeat.DoorEvent;
            }
            set
            {
                ActiveSeat.DoorEvent = value;
            }
        }

        private int DoorTicks
        {
            get
            {
                return ActiveSeat.DoorTicks;
            }
            set
            {
                ActiveSeat.DoorTicks = value;
            }
        }

        private int RefusalTicks
        {
            get
            {
                return ActiveSeat.RefusalTicks;
            }
            set
            {
                ActiveSeat.RefusalTicks = value;
            }
        }

        private float RefusalStartAngle
        {
            get
            {
                return ActiveSeat.RefusalStartAngle;
            }
            set
            {
                ActiveSeat.RefusalStartAngle = value;
            }
        }

        private float RefusalTurn
        {
            get
            {
                return ActiveSeat.RefusalTurn;
            }
            set
            {
                ActiveSeat.RefusalTurn = value;
            }
        }

        private FloorEventSteps FloorEventStep
        {
            get
            {
                return ActiveSeat.FloorEventStep;
            }
            set
            {
                ActiveSeat.FloorEventStep = value;
            }
        }

        private int FloorEventTicks
        {
            get
            {
                return ActiveSeat.FloorEventTicks;
            }
            set
            {
                ActiveSeat.FloorEventTicks = value;
            }
        }

        private bool IsFormDeathMenu
        {
            get
            {
                return ActiveSeat.IsFormDeathMenu;
            }
            set
            {
                ActiveSeat.IsFormDeathMenu = value;
            }
        }

        private float CrossfadeTimeLeft
        {
            get
            {
                return ActiveSeat.CrossfadeTimeLeft;
            }
            set
            {
                ActiveSeat.CrossfadeTimeLeft = value;
            }
        }

        private float CrossfadeTime
        {
            get
            {
                return ActiveSeat.CrossfadeTime;
            }
            set
            {
                ActiveSeat.CrossfadeTime = value;
            }
        }

        private RenderTarget2D CrossfadeTarget
        {
            get
            {
                return ActiveSeat.CrossfadeTarget;
            }
            set
            {
                ActiveSeat.CrossfadeTarget = value;
            }
        }

        private RenderTarget2D DissolvedTarget
        {
            get
            {
                return ActiveSeat.DissolvedTarget;
            }
            set
            {
                ActiveSeat.DissolvedTarget = value;
            }
        }

        private ActionPartyMember MenuMember
        {
            get
            {
                return ActiveSeat.MenuMember;
            }
            set
            {
                ActiveSeat.MenuMember = value;
            }
        }

        private ItemMenuStage LensStage
        {
            get
            {
                return ActiveSeat.LensStage;
            }
            set
            {
                ActiveSeat.LensStage = value;
            }
        }

        private ItemUseEffects UseEffects
        {
            get
            {
                return ActiveSeat.UseEffects;
            }
            set
            {
                ActiveSeat.UseEffects = value;
            }
        }

        private ActionItemMenu ItemMenu
        {
            get
            {
                return ActiveSeat.ItemMenu;
            }
            set
            {
                ActiveSeat.ItemMenu = value;
            }
        }

        private WeaponSynthesisMenu SynthesisMenu
        {
            get
            {
                return ActiveSeat.SynthesisMenu;
            }
            set
            {
                ActiveSeat.SynthesisMenu = value;
            }
        }

        private DarkCloud2FishSteam FishSteam
        {
            get
            {
                return ActiveSeat.FishSteam;
            }
            set
            {
                ActiveSeat.FishSteam = value;
            }
        }

        private ActionEffects LensEffects
        {
            get
            {
                return ActiveSeat.LensEffects;
            }
            set
            {
                ActiveSeat.LensEffects = value;
            }
        }

        private ActionCommandWindow CommandWindow
        {
            get
            {
                return ActiveSeat.CommandWindow;
            }
            set
            {
                ActiveSeat.CommandWindow = value;
            }
        }

        private OwnedWeapon CommandWeapon
        {
            get
            {
                return ActiveSeat.CommandWeapon;
            }
            set
            {
                ActiveSeat.CommandWeapon = value;
            }
        }

        private PartyBagSlot CommandSlot
        {
            get
            {
                return ActiveSeat.CommandSlot;
            }
            set
            {
                ActiveSeat.CommandSlot = value;
            }
        }

        private int CommandWeaponIndex
        {
            get
            {
                return ActiveSeat.CommandWeaponIndex;
            }
            set
            {
                ActiveSeat.CommandWeaponIndex = value;
            }
        }

        private int CommandSlotIndex
        {
            get
            {
                return ActiveSeat.CommandSlotIndex;
            }
            set
            {
                ActiveSeat.CommandSlotIndex = value;
            }
        }

        private ActionPartnerMenu PartnerMenu
        {
            get
            {
                return ActiveSeat.PartnerMenu;
            }
            set
            {
                ActiveSeat.PartnerMenu = value;
            }
        }

        private ActionMonsterBox MonsterBox
        {
            get
            {
                return ActiveSeat.MonsterBox;
            }
            set
            {
                ActiveSeat.MonsterBox = value;
            }
        }

        private ActionQuickChange QuickChange
        {
            get
            {
                return ActiveSeat.QuickChange;
            }
            set
            {
                ActiveSeat.QuickChange = value;
            }
        }

        private DarkCloud2MainMenu MainMenu
        {
            get
            {
                return ActiveSeat.MainMenu;
            }
            set
            {
                ActiveSeat.MainMenu = value;
            }
        }

        private DarkCloud2OptionMenu OptionMenu
        {
            get
            {
                return ActiveSeat.OptionMenu;
            }
            set
            {
                ActiveSeat.OptionMenu = value;
            }
        }

        private DarkCloud2HelpMenu HelpMenu
        {
            get
            {
                return ActiveSeat.HelpMenu;
            }
            set
            {
                ActiveSeat.HelpMenu = value;
            }
        }

        private DarkCloud2WorldMap WorldMap
        {
            get
            {
                return ActiveSeat.WorldMap;
            }
            set
            {
                ActiveSeat.WorldMap = value;
            }
        }

        private InventionMenu Inventions
        {
            get
            {
                return ActiveSeat.Inventions;
            }
            set
            {
                ActiveSeat.Inventions = value;
            }
        }

        private DarkCloud2MonsterBook MonsterBook
        {
            get
            {
                return ActiveSeat.MonsterBook;
            }
            set
            {
                ActiveSeat.MonsterBook = value;
            }
        }

        private string BookModelPath
        {
            get
            {
                return ActiveSeat.BookModelPath;
            }
            set
            {
                ActiveSeat.BookModelPath = value;
            }
        }

        private ScoopMemo Memo
        {
            get
            {
                return ActiveSeat.Memo;
            }
            set
            {
                ActiveSeat.Memo = value;
            }
        }

        private QuestMemo Notebook
        {
            get
            {
                return ActiveSeat.Notebook;
            }
            set
            {
                ActiveSeat.Notebook = value;
            }
        }

        private MemoBoard OpenMemo
        {
            get
            {
                return ActiveSeat.OpenMemo;
            }
            set
            {
                ActiveSeat.OpenMemo = value;
            }
        }

        private DarkCloud2NameBoard NameBoard
        {
            get
            {
                return ActiveSeat.NameBoard;
            }
            set
            {
                ActiveSeat.NameBoard = value;
            }
        }

        private OwnedWeapon NamedWeapon
        {
            get
            {
                return ActiveSeat.NamedWeapon;
            }
            set
            {
                ActiveSeat.NamedWeapon = value;
            }
        }

        private bool IsRidepodNamed
        {
            get
            {
                return ActiveSeat.IsRidepodNamed;
            }
            set
            {
                ActiveSeat.IsRidepodNamed = value;
            }
        }

        private PhotoCamera MaxCamera
        {
            get
            {
                return ActiveSeat.MaxCamera;
            }
            set
            {
                ActiveSeat.MaxCamera = value;
            }
        }

        #endregion
    }
}
