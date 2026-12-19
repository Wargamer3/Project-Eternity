using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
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
    public class BrightSky2Screen : GameScreen, IMonsterBoxOwner
    {
        private const float TickSeconds = 1f / ActionCharacter.TicksPerSecond;
        private const int MaximumTicksPerUpdate = 4;

        /// <summary>
        /// Underground Channel, floor 1: map/d/d01/f01/d01f01.map laid out by dungeon/cfg_file/d01f01.cfg, without border trees.
        /// </summary>
        private const string FloorFolder = "map/d/d01/f01";
        private const string FloorName = "d01f01";
        private const string RoomScriptName = "d01f01";
        private const int FloorGenerationFlags = 0;
        private const int DungeonNumber = 1;

        /// <summary>
        /// d01.stb's event 300 (func_446d8), the way on's gate: closed (local flag 0), Confirm in its box shows message 0 of d01_1.mes and Square
        /// (there or while the message shows) opens the item choice (_GOTO_USE_ITEM with the Gate Key); the key opens it (func_40750: the key
        /// piece shows, sp_030's sound 2, 20 ticks later sound 0 and the bar rises 80 over 60 ticks). Open, its box asks message 10 and Yes goes
        /// to the next floor; on the ridepod message 20 tells to get off.
        /// </summary>
        private const int GateEventNumber = 300;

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
        /// AutoSetMonster tries until it finds a place; here a monster is left out after this many tries.
        /// </summary>
        private const int MonsterPlaceTries = 200;

        /// <summary>
        /// Ticks after the character falls before the floor starts again (the game's death event is not ported).
        /// </summary>
        private const int DeathTicks = 150;

        /// <summary>
        /// Event 1200 for the monster form (d01sys func_16834): the message of the fallen character (func_9474: sysmes 60 + the character, 63 for
        /// the form), then _SET_FADE_OUT(30) and a wait of 30 frames (15 ticks each) before _MENU_CHARA_CHENGE opens the partner menu.
        /// </summary>
        private const int FallenMessageBase = 60;
        private const int FormDeathFadeTicks = 15;
        private const int FormDeathWaitTicks = 15;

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
        /// Program 1120's coin, in the script's frames (two a tick): the ring's motions, the camera on the circle 30 up from 80 at speed 8, the coin
        /// from 30 under the circle to 40 over it, grown in 40 frames, spinning 0.6 a frame; sp_011's sounds (0 spin, 1 Angel, 2 Devil, 3 stop) and
        /// the hint at frame 30, the stop at the button or past 300 frames, 4 to 13 frames more before it slows by 0.9 a frame and stops on the
        /// face within 0.08 of the eye.
        /// </summary>
        private const int ScriptFramesPerTick = 2;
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
        private const float ScriptFrameSeconds = 1f / 60f;
        private const float CoinGrowFrames = 40f;
        private const float CoinSpinSpeed = 0.6f;
        private const int CoinSpinSound = 0;
        private const int CoinAngelSound = 1;
        private const int CoinStopSound = 3;
        private const int CoinSoundFrame = 10;
        private const int CoinHintFrame = 30;
        private const int CoinSpinFrames = 300;
        private const string CoinHintText = "It stops with (O) button.";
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
        private const string RidepodDriverPartName = "mints";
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
        private const string BaseSoundBank = "BS_110";

        /// <summary>
        /// The system bank (SY_000) and the menu's sounds of it (SYSTEM_SE_CURSOR, SYSTEM_SE_DECIDE, SYSTEM_SE_CANCEL, SYSTEM_SE_EQUIP).
        /// </summary>
        private const string SystemSoundBank = "SY_000";
        private const int SystemSoundCursor = 0;
        private const int SystemSoundDecide = 1;
        private const int SystemSoundCancel = 5;
        private const int SystemSoundEquip = 8;
        private const int SystemSoundDenied = 0x1C;

        /// <summary>
        /// menu_item_swap_sndtbl: a pile picked up or swapped, an item put into a Gift Capsule.
        /// </summary>
        private const int SystemSoundSwap = 3;
        private const int SystemSoundGiftBox = 1;

        /// <summary>
        /// allmenu.mes's messages of the item menu: too many items (150) and Discard's question (176).
        /// </summary>
        private const int TooManyItemsMessage = 150;
        private const int ThrowAwayMessage = 176;

        /// <summary>
        /// The board cells the weapons of the import may take at the start, shared between the members.
        /// </summary>
        private const int StartingWeaponCells = 99;

        /// <summary>
        /// The lock-on diamond is unlit with its frame colour at 255 on the PS2's 128 scale (MG_FRAME_ATTR_COLOR).
        /// </summary>
        private const float LockOnModelColor = 255f;
        private const float LitLightRate = 0.3f;

        /// <summary>
        /// cam_table_dist for Max and Monica: the camera keeps between 110 and 140 from them on the ground.
        /// </summary>
        private const float CameraMinimumDistance = 110f;
        private const float CameraMaximumDistance = 140f;

        private readonly List<string> ListLoadError;
        private readonly Dictionary<string, Animated3DModel> DicFloorModelByPath;
        private readonly Dictionary<string, DungeonCollisionMesh> DicMeshByPath;
        private readonly Random GameRandom;
        private readonly DungeonLighting Lighting;
        private readonly ActionCharacterInput PlayerInput;
        private readonly ActionMonsters Monsters;
        private readonly ActionEffects Effects;
        private readonly Dictionary<string, CharacterModel> DicMonsterModelByPath;
        private readonly Dictionary<int, Monster> DicMonsterByNumber;
        private readonly Dictionary<string, MonsterScript> DicMonsterScriptByPath;
        private readonly List<int> ListFloorMonster;
        private readonly List<int> ListFloorMonsterParam;
        private readonly ActionSounds Sounds;
        private readonly ActionBattleEffects BattleEffects;

        private AlphaTestEffect ModelEffect;
        private GridFloorCamera Camera;
        private GridRoomScript RoomScript;
        private GridFloor Floor;
        private readonly List<ActionPartyMember> ListPartyMember;
        private ActionPartyMember ActiveMember;
        private Weapon MainWeapon;
        private Weapon SubWeapon;
        private CharacterModel MainWeaponModel;
        private CharacterModel SubWeaponModel;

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
        private ActionSoundPlayer SoundPlayer;
        private ActionCharacter Player;
        private bool IsConfirmLatched;
        private bool IsSquareLatched;

        /// <summary>
        /// The floor of the dungeon (DNG_GET_FLOOR_ID), from 1, and its way on's gate: which part of its event runs, the box the player is in,
        /// whether the gate is open (the floor's local flag 0), whether the player stood in an open gate's box last tick (its question asks again
        /// once the player left it), and the tick of its opening (-1 when it is not opening).
        /// </summary>
        private enum GateSteps { None, Locked, ChooseItem, Proceed, Refused }

        /// <summary>
        /// The monster box (CMenuMosSelect) the partner menu opens.
        /// </summary>
        private ActionMonsterBox MonsterBox;

        /// <summary>
        /// Monica's monster forms loaded so far, by monster number.
        /// </summary>
        private readonly Dictionary<int, ActionPartyMember> DicMonsterFormByNumber;

        /// <summary>
        /// Event 1200 for the monster form: the partner menu opened by _MENU_CHARA_CHENGE once the form fell.
        /// </summary>
        private bool IsFormDeathMenu;

        /// <summary>
        /// The floor's scripted event while it runs with the floor paused (DNG_PAUSE): the form's fall, a monster's talk, a random circle.
        /// </summary>
        private enum FloorEventSteps { None, FormDeathNotice, FormDeathFade, MonsterTalk, CircleRefused, CircleCoin }

        /// <summary>
        /// Program 1120's coin: it spins until the button (or 300 frames), slows to a face, may be turned once more, then shows its face and what
        /// it did.
        /// </summary>
        private enum CoinSteps { Spin, Slow, Settle, Tease, Brighten, FaceMessage, TrapMessage }

        private FloorEventSteps FloorEventStep;
        private int FloorEventTicks;
        private MenuMessageBank EventMessages;

        /// <summary>
        /// The dungeon's talk file (@param, then the lines): what each placed monster says to Monica in its form; the monster talking.
        /// </summary>
        private readonly Dictionary<int, string> DicMonsterTalkByParam;
        private ActionMonster TalkingMonster;
        private int FloorNumber;
        private GateSteps GateStep;
        private GridPlacedEvent GateEvent;
        private bool IsGateOpen;
        private bool IsGateTouched;
        private int GateTicks;
        private MenuMessageBank DungeonMessages;
        private GameTime LastGameTime;
        private double TickTimeLeft;
        private int FloorSeed;
        private int DeadTicks;
        private BrightSky2Interface HudInterface;
        private ActionStatusBoard StatusBoard;
        private ActionMiniMap MiniMap;
        private ActionItemMenu ItemMenu;
        private ActionCommandWindow CommandWindow;
        private MenuMessageBank MenuMessages;

        /// <summary>
        /// The board entry the command window was opened on.
        /// </summary>
        private int CommandEntry;
        private ActionPartnerMenu PartnerMenu;

        /// <summary>
        /// The townspeople who can join (npc1.cfg) and npc_heal_cnt, the ticks toward the healer's next 5%.
        /// </summary>
        private DarkCloud2Townspeople Townspeople;
        private int AllyHealTicks;

        /// <summary>
        /// The life the healer gave that does not make a whole point yet (the game's life gauge is a float, COMMON_GAGE::AddRate).
        /// </summary>
        private float AllyHealFraction;
        private ActionQuickChange QuickChange;

        /// <summary>
        /// How dark the floor still is while it fades in after the partner menu (0 to 1).
        /// </summary>
        private float FloorShade;
        private Texture2D MiniMapSheet;
        private readonly ActionDamageScores DamageScores;
        private readonly PartyBag Bag;
        private readonly ActionMessageTasks MessageTasks;
        private readonly ActionLevelUpInfo LevelUpInfo;
        private DarkCloud2ItemTable ItemTable;
        private DarkCloud2ActiveItems ActiveItems;
        private readonly ActionLockOnMark LockOnMark;
        private bool IsCancelLatched;
        private readonly ActionLifeGauge BossLifeGauge;
        private readonly Dictionary<string, CharacterModel> DicWeaponModelByPath;
        private readonly List<Vector3> ListMapMonsterPosition;
        private readonly List<bool> ListMapMonsterBlink;
        private readonly List<Vector3> ListMapCirclePosition;

        /// <summary>
        /// The random circles of the floor and event 1120's models: the ring that vanishes (event/dng/ring.chr) and the coin
        /// (randomcoin.chr), the scene's brightness (_BSCN_SET_BLIGHT_RATE) and where the camera was heading before it.
        /// </summary>
        private readonly ActionRandomCircles RandomCircles;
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
        /// EventScene's CFadeInOut for _SET_CROSSFADE: the seconds the event's last picture still dissolves over the floor (FadeStep takes 128 / 15
        /// off its alpha each 60th of a second, whatever the floor does), and that picture (the screen drawn into it while the coin runs, as
        /// CaptureScreen stores the back buffer).
        /// </summary>
        private float CrossfadeTimeLeft;
        private RenderTarget2D CrossfadeTarget;
        private Vector3 SavedCameraPosition;
        private Vector3 SavedCameraTarget;
        private readonly List<Vector3> ListGiftMarkPosition;

        /// <summary>
        /// The models of the party's chains by path (the ridepod's legs and parts, loaded once whatever pieces are fitted).
        /// </summary>
        private readonly Dictionary<string, CharacterModel> DicChainModelByPath;
        private readonly ActionRidepodVoice RidepodVoice;

        public BrightSky2Screen()
        {
            ListLoadError = new List<string>();
            DicFloorModelByPath = new Dictionary<string, Animated3DModel>();
            DicMeshByPath = new Dictionary<string, DungeonCollisionMesh>();
            GameRandom = new Random();
            Lighting = new DungeonLighting();
            Lighting.Ambient = new Vector3(CharacterModel.FullIntensity, CharacterModel.FullIntensity, CharacterModel.FullIntensity);
            PlayerInput = new ActionCharacterInput();
            Monsters = new ActionMonsters(GameRandom);
            DicMonsterModelByPath = new Dictionary<string, CharacterModel>();
            DicMonsterByNumber = new Dictionary<int, Monster>();
            DicMonsterFormByNumber = new Dictionary<int, ActionPartyMember>();
            IsFormDeathMenu = false;
            FloorEventStep = FloorEventSteps.None;
            FloorEventTicks = 0;
            DicMonsterScriptByPath = new Dictionary<string, MonsterScript>();
            Effects = new ActionEffects(Monsters.Primitives, DicMonsterModelByPath, DicMonsterScriptByPath);
            Effects.Monsters = Monsters;
            Monsters.Effects = Effects;
            Sounds = new ActionSounds();
            BattleEffects = new ActionBattleEffects(GameRandom);
            Monsters.Sounds = Sounds;
            Monsters.BattleEffects = BattleEffects;
            Monsters.BattleSoundBank = BattleSoundBank;
            Monsters.BaseSoundBank = BaseSoundBank;
            Effects.Sounds = Sounds;
            Effects.BattleSoundBank = BattleSoundBank;
            Effects.BaseSoundBank = BaseSoundBank;
            ListFloorMonster = new List<int>();
            ListFloorMonsterParam = new List<int>();
            DicMonsterTalkByParam = new Dictionary<int, string>();
            FloorNumber = 1;
            GateStep = GateSteps.None;
            GateTicks = -1;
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
            MessageTasks = new ActionMessageTasks();
            LevelUpInfo = new ActionLevelUpInfo();
            ItemTable = null;
            LockOnMark = new ActionLockOnMark();
            Monsters.DamageScores = DamageScores;
            BossLifeGauge = new ActionLifeGauge(0);
            ListPartyMember = new List<ActionPartyMember>();
            ActiveMember = null;
            DicWeaponModelByPath = new Dictionary<string, CharacterModel>();
            ListMapMonsterPosition = new List<Vector3>();
            ListMapMonsterBlink = new List<bool>();
            ListMapCirclePosition = new List<Vector3>();
            RandomCircles = new ActionRandomCircles();
            CircleRandom = new Random();
            ListCoinTurn = new List<float>();
            ListCoinTurnFrames = new List<int>();
            SceneBrightness = 1f;
            CoinMoveCount = 0;
            CoinEaseFrames = 0;
            CrossfadeTimeLeft = 0f;
            CrossfadeTarget = null;
            ListGiftMarkPosition = new List<Vector3>();
            DicChainModelByPath = new Dictionary<string, CharacterModel>();
            RidepodVoice = new ActionRidepodVoice();
        }

        public override void Load()
        {
            ModelEffect = new AlphaTestEffect(GraphicsDevice);
            Camera = new GridFloorCamera(GraphicsDevice.Viewport.AspectRatio, CameraMinimumDistance, CameraMaximumDistance);

            string RoomScriptPath = BrightSky2Content.GetRoomScriptPath(RoomScriptName);
            if (!CheckFile(RoomScriptPath))
            {
                return;
            }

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

            TrimBagWeapons();

            ActiveMember = ListPartyMember[0];
            SetActiveWeapons();

            HudInterface = new BrightSky2Interface(GraphicsDevice, ListLoadError);
            ItemTable = new DarkCloud2ItemTable(ListLoadError);
            Monsters.Bag = Bag;
            Monsters.ItemTable = ItemTable;
            ActiveItems = new DarkCloud2ActiveItems(Bag, ItemTable);
            ActiveItems.Sounds = Sounds;
            ActiveItems.SystemBank = SystemSoundBank;
            ActiveItems.Max = GetPartyMember(ActionCharacter.CharacterMax);
            ActiveItems.Monica = GetPartyMember(ActionCharacter.CharacterMonica);
            for (int T = 0; T < DarkCloud2ActiveItems.ArrayThrowModelName.Length; ++T)
            {
                ActiveItems.ArrayThrowModel[T] = GetMonsterModel(BrightSky2Content.GetThrowItemModelPath(DarkCloud2ActiveItems.ArrayThrowModelName[T]));
            }
            StatusBoard = new ActionStatusBoard();
            MiniMap = new ActionMiniMap();
            MiniMapSheet = BrightSky2Interface.LoadSheet(GraphicsDevice, BrightSky2Content.GetTexturePath(BrightSky2Content.MiniMapTextureFolder + FloorName,
                BrightSky2Content.MiniMapPicture), ListLoadError);
            ItemMenu = new ActionItemMenu(GraphicsDevice, HudInterface, ListLoadError);
            MessageWindow MenuWindow = new MessageWindow(HudInterface, BrightSky2Interface.LoadSheet(GraphicsDevice,
                BrightSky2Content.GetTexturePath(BrightSky2Content.InterfaceTextureFolder, BrightSky2Content.WindowPicture), ListLoadError));
            CommandWindow = new ActionCommandWindow(HudInterface, MenuWindow, ListLoadError);
            MenuMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.MenuMessageName,
                HudInterface.Font, ListLoadError);
            CommandEntry = 0;
            PartnerMenu = new ActionPartnerMenu(GraphicsDevice, HudInterface, ListLoadError);
            MonsterBox = new ActionMonsterBox(GraphicsDevice, HudInterface, MenuWindow, GetMonsterModel(BrightSky2Content.ClassChangeEffectModelPath),
                ListLoadError);
            Townspeople = new DarkCloud2Townspeople(ListLoadError);
            AllyHealTicks = 0;
            AllyHealFraction = 0f;
            QuickChange = new ActionQuickChange(GraphicsDevice, ListLoadError);
            FloorShade = 0f;

            if (CheckFile(BrightSky2Content.SwordTrailTexturePath))
            {
                FileStream TextureStream = new FileStream(BrightSky2Content.SwordTrailTexturePath, FileMode.Open, FileAccess.Read);
                SwordTrailTexture = Texture2D.FromStream(GraphicsDevice, TextureStream);
                TextureStream.Close();
                SwordTrailMesh = new SwordAfterEffectMesh(GraphicsDevice, SwordTrailTexture);
            }

            BulletMesh = new ActionBulletMesh(GraphicsDevice);
            EffectMesh = new ActionEffectMesh(GraphicsDevice);
            if (FMODSystem != null && FMOD.SoundSystem.AudioFound)
            {
                SoundPlayer = new ActionSoundPlayer(FMODSystem.System);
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
            RoomScript = GridRoomScript.Parse(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(RoomScriptPath)));

            DungeonMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.DungeonMessagePath, HudInterface.Font, ListLoadError);
            RandomCircles.SetModel(GetMonsterModel(BrightSky2Content.FloorCircleModelPath),
                ActionRandomCircles.ReadMotionKeys(BrightSky2Content.DataPath + BrightSky2Content.FloorCircleScriptPath, ListLoadError));
            EventRingModel = GetMonsterModel(BrightSky2Content.RandomCircleModelPath);
            EventRingMotion = ActionRandomCircles.ReadMotionKeys(BrightSky2Content.DataPath + BrightSky2Content.RandomCircleScriptPath, ListLoadError);
            CoinModel = GetMonsterModel(BrightSky2Content.RandomCoinModelPath);
            EventMessages = new MenuMessageBank(BrightSky2Content.DataPath + BrightSky2Content.MenuDataFolder + BrightSky2Content.EventMessageName,
                HudInterface.Font, ListLoadError);
            string MonsterTalkPath = BrightSky2Content.DataPath + BrightSky2Content.MonsterTalkPath;
            if (CheckFile(MonsterTalkPath))
            {
                ReadMonsterTalk(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(MonsterTalkPath)));
            }
            BuildFloor(GameRandom.Next());
        }

        /// <summary>
        /// _LOAD_MONSTER_FILE: the monsters of the floor's lines of the dungeon's table.
        /// </summary>
        private void ReadFloorMonsters()
        {
            ListFloorMonster.Clear();
            ListFloorMonsterParam.Clear();
            string MonsterPlacePath = BrightSky2Content.GetMonsterPlacePath(DungeonNumber);
            if (CheckFile(MonsterPlacePath))
            {
                ListFloorMonster.AddRange(ActionMonsters.ReadFloorMonsters(System.Text.Encoding.Latin1.GetString(File.ReadAllBytes(MonsterPlacePath)), FloorNumber,
                    ListFloorMonsterParam));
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

            ActionPartyMember NewMember = new ActionPartyMember(LoadedCharacter, new CharacterModel(GraphicsDevice, Content, ModelPath), LoadedScript);
            foreach (PlayerCharacterPart ActivePart in LoadedCharacter.ListPart)
            {
                string PartModelPath = BrightSky2Content.ModelsPath + ActivePart.ModelPath + BrightSky2Content.ModelExtension;
                if (!CheckFile(PartModelPath))
                {
                    return null;
                }

                NewMember.ListPartModel.Add(LoadChainModel(PartModelPath));
            }

            LoadBag(NewMember, CharacterPath);
            if (LoadedCharacter.Number == ActionCharacter.CharacterRidepod)
            {
                FitRidepodPieces(NewMember);
            }

            return NewMember;
        }

        /// <summary>
        /// DngMain's voice unit: while the ridepod is on the floor its voice starts when off and steps with its life and the monsters within
        /// 340 (the voice unit is taken as fitted); another character stops it.
        /// </summary>
        private void StepRidepodVoice()
        {
            if (ActiveMember.Character.Number != ActionCharacter.CharacterRidepod)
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
        private void FitRidepodPieces(ActionPartyMember Member)
        {
            string BodyModelPath = string.Empty;
            PlayerCharacterPart BodyPart = FindChainPart(Member.Character, RidepodBodyPartName);
            if (BodyPart != null)
            {
                BodyModelPath = BodyPart.ModelPath;
            }

            for (int W = Member.ListBagWeapon.Count - 1; W >= 0; --W)
            {
                Weapon Piece = Member.ListBagWeapon[W].Definition;
                if (Member.HeldLegs == null && Piece.RidepodPart == Weapon.RidepodParts.Legs && Piece.ModelPath == Member.Character.ModelPath)
                {
                    Member.HeldLegs = Member.ListBagWeapon[W];
                    Member.ListBagWeapon.RemoveAt(W);
                }
                else if (Member.HeldBody == null && Piece.RidepodPart == Weapon.RidepodParts.Body && Piece.ModelPath == BodyModelPath)
                {
                    Member.HeldBody = Member.ListBagWeapon[W];
                    Member.ListBagWeapon.RemoveAt(W);
                }
            }

            ApplyRidepodPieces(Member);
        }

        /// <summary>
        /// GetRoboPartsInfo and SetupRobo for the pieces fitted: the legs are the character (their model, motions, sounds, size, entry objects
        /// and move type), the arm hangs from their "body" frame of its number with its motions, its attack type and its sound bank, placed on
        /// the body's "arm" frame of the body's number; the body gives the defence and seats the Max inside of its number; the energy pack
        /// gives the life (CopyGameData: the life left is kept within it). The chain's models are then loaded.
        /// </summary>
        private void ApplyRidepodPieces(ActionPartyMember Member)
        {
            PlayerCharacter Ridepod = Member.Character;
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

                PlayerCharacterPart DriverPart = FindChainPart(Ridepod, RidepodDriverPartName);
                PlayerCharacterPart DriverChoice = FindPartChoice(Ridepod, RidepodDriverPartName, string.Empty, Body.PartOffset);
                if (DriverPart != null && DriverChoice != null)
                {
                    DriverPart.ModelPath = DriverChoice.ModelPath;
                }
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
        /// A piece of the ridepod's bag fitted in the place of the one of its kind (the arm, legs, body or energy pack), which goes to the
        /// bag; the ridepod takes the floor again with its new chain.
        /// </summary>
        private void EquipRidepodPiece(int Index)
        {
            List<OwnedWeapon> ListBagWeapon = ActiveMember.ListBagWeapon;
            OwnedWeapon NewPiece = ListBagWeapon[Index];
            OwnedWeapon OldPiece;
            switch (NewPiece.Definition.RidepodPart)
            {
                case Weapon.RidepodParts.Arm:
                    OldPiece = ActiveMember.HeldMainWeapon;
                    ActiveMember.HeldMainWeapon = NewPiece;
                    break;

                case Weapon.RidepodParts.Pack:
                    OldPiece = ActiveMember.HeldSubWeapon;
                    ActiveMember.HeldSubWeapon = NewPiece;
                    break;

                case Weapon.RidepodParts.Legs:
                    OldPiece = ActiveMember.HeldLegs;
                    ActiveMember.HeldLegs = NewPiece;
                    break;

                case Weapon.RidepodParts.Body:
                    OldPiece = ActiveMember.HeldBody;
                    ActiveMember.HeldBody = NewPiece;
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

            ActiveMember.HP = Player.HP;
            ApplyRidepodPieces(ActiveMember);
            ActionCharacter OldPlayer = Player;
            OldPlayer.Leave();
            SetActiveWeapons();
            CreatePlayer(OldPlayer.Position, OldPlayer.Facing);
            Player.HP = Math.Max(1, ActiveMember.HP);
            Player.TargetNumber = OldPlayer.TargetNumber;
            Player.IsLockedOn = OldPlayer.IsLockedOn;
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
        /// A character's weapons: the two it starts with in its hands, every other weapon of its folder (its melee weapons, then its second
        /// weapons, each kind in its numbers' order) in the bag.
        /// </summary>
        private void LoadBag(ActionPartyMember Member, string CharacterPath)
        {
            Member.ListBagWeapon.Clear();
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

            string WeaponFolder = BrightSky2Content.WeaponsPath + CharacterPath;
            if (!Directory.Exists(WeaponFolder))
            {
                return;
            }

            List<string> ListMainWeaponName = new List<string>();
            List<string> ListSubWeaponName = new List<string>();
            foreach (string WeaponFilePath in Directory.GetFiles(WeaponFolder, "*" + Weapon.FileExtension))
            {
                string WeaponPath = CharacterPath + "/" + Path.GetFileNameWithoutExtension(WeaponFilePath);
                if (WeaponPath == Member.Character.StartingWeaponPath || WeaponPath == Member.Character.StartingSubWeaponPath)
                {
                    continue;
                }

                if (Member.IsSubWeaponFile(WeaponPath))
                {
                    ListSubWeaponName.Add(WeaponPath);
                }
                else
                {
                    ListMainWeaponName.Add(WeaponPath);
                }
            }

            ListMainWeaponName.Sort(string.CompareOrdinal);
            ListSubWeaponName.Sort(string.CompareOrdinal);
            ListMainWeaponName.AddRange(ListSubWeaponName);
            foreach (string WeaponPath in ListMainWeaponName)
            {
                Member.ListBagWeapon.Add(new OwnedWeapon(new Weapon(BrightSky2Content.WeaponsPath, WeaponPath), false));
            }
        }

        /// <summary>
        /// EquipDirect: the bag's weapon at Index changes places with the one the character holds of its kind; its hands take it from the next
        /// tick on.
        /// </summary>
        private void EquipFromBag(int Index)
        {
            if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod)
            {
                EquipRidepodPiece(Index);
                return;
            }

            List<OwnedWeapon> ListBagWeapon = ActiveMember.ListBagWeapon;
            OwnedWeapon NewWeapon = ListBagWeapon[Index];
            if (ActiveMember.IsSubWeaponFile(NewWeapon.Definition.RelativePath))
            {
                ListBagWeapon[Index] = ActiveMember.HeldSubWeapon;
                ActiveMember.HeldSubWeapon = NewWeapon;
            }
            else
            {
                ListBagWeapon[Index] = ActiveMember.HeldMainWeapon;
                ActiveMember.HeldMainWeapon = NewWeapon;
            }

            if (ListBagWeapon[Index] == null)
            {
                ListBagWeapon.RemoveAt(Index);
            }

            SetActiveWeapons();
            Player.SetWeapons(MainWeapon, SubWeapon, MainWeaponModel, SubWeaponModel);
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
        /// ChangeSetUnit's partner for L3: Max and Monica take each other's place; the ridepod has none.
        /// </summary>
        private ActionPartyMember GetQuickPartner()
        {
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMax)
            {
                return GetPartyMember(ActionCharacter.CharacterMonica);
            }

            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonica)
            {
                return GetPartyMember(ActionCharacter.CharacterMax);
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

            ActionPartyMember RidepodMember = GetPartyMember(ActionCharacter.CharacterRidepod);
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

            if (Partner == null || Partner.HP <= 0)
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
        /// The partner menu (MenuCharaChangeInit for the dungeon) with the party's life, the floor standing still.
        /// </summary>
        private void OpenPartnerMenu()
        {
            StoreActiveLife();
            PartnerMenu.ClearMembers();
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                PartnerMenu.SetMember(Member.Character.Number, Member.HP, Member.MaximumHP);
            }

            // The monster's place: in the party with the Badge Box and a badge, its life the form's WHP, none once the form has fallen.
            MonsterBadge FormBadge = Bag.GetBadgeOfForm(Bag.MonsterFormNumber);
            if (Bag.HasMonsterForms() && FormBadge != null)
            {
                int FormLife = (int)Math.Ceiling(FormBadge.HP);
                if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster && (Player.HP <= 0 || Player.IsFormSpent))
                {
                    FormLife = 0;
                }

                PartnerMenu.SetMember(ActionCharacter.CharacterMonster, FormLife, (int)FormBadge.MaximumHP);
            }

            RidepodVoice.Stop(Sounds, RidepodVoicePause);
            Player.RemoveThrowItem();
            PartnerMenu.AllyText = GetAllyText();
            PartnerMenu.Open(ActiveMember.Character.Number);
            StatusBoard.HideForMenu();
        }

        /// <summary>
        /// The partner menu while it is open: the arrows pressed this frame give a direction from those held; once it has closed, the partner
        /// it chose takes the floor and the floor fades in.
        /// </summary>
        private void UpdatePartnerMenu()
        {
            if (MonsterBox.IsOpen)
            {
                UpdateMonsterBox();
                PartnerMenu.Update(-1, false, false, false, false);
                PlaySoundRequests();
                return;
            }

            int Direction = -1;
            if (InputHelper.InputUpPressed() || InputHelper.InputDownPressed() || InputHelper.InputLeftPressed() || InputHelper.InputRightPressed())
            {
                Direction = ActionPartnerMenu.GetDirection(InputHelper.InputUpHold(), InputHelper.InputDownHold(), InputHelper.InputLeftHold(),
                    InputHelper.InputRightHold());
            }

            ActionPartnerMenu.MenuResults Result = PartnerMenu.Update(Direction, InputHelper.InputLeftPressed(), InputHelper.InputRightPressed(),
                InputHelper.InputConfirmPressed(), InputHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.R));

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
                    OpenMonsterBox();
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case ActionPartnerMenu.MenuResults.Decide:
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case ActionPartnerMenu.MenuResults.Closed:
                    if (PartnerMenu.ChosenNumber >= 0)
                    {
                        ChangePartner(PartnerMenu.ChosenNumber);
                    }

                    if (IsFormDeathMenu)
                    {
                        LeaveFallenForm();
                    }

                    StatusBoard.ShowAfterMenu();
                    TickTimeLeft = 0;
                    break;
            }

            PlaySoundRequests();
        }

        /// <summary>
        /// CHR_CNG_ACTION_MONSTER_BOX: the monster box over the partner menu, the hand on the badge of the form Monica has.
        /// </summary>
        private void OpenMonsterBox()
        {
            MonsterBox.Open(this, Bag, ItemTable, Bag.MonsterFormNumber);
        }

        /// <summary>
        /// The monster box while it is open: once it has faded out after Transform, the partner menu changes Monica into the form chosen.
        /// </summary>
        private void UpdateMonsterBox()
        {
            ActionMonsterBox.BoxResults Result = MonsterBox.Update(InputHelper.InputUpPressed(), InputHelper.InputDownPressed(), InputHelper.InputLeftPressed(),
                InputHelper.InputRightPressed(), InputHelper.InputConfirmPressed(), InputHelper.InputCancelPressed(), InputHelper.InputLButtonPressed(),
                InputHelper.InputRButtonPressed());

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

            Monsters.Player = Player;
            Player.DefaultFootSound = Floor.Map.DefaultFootSound;
            if (ActiveMember.Character.Number == ActionCharacter.CharacterMonster)
            {
                SetFormPlayer();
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
        /// Event 1200 for the monster form: the floor pauses on the message of the fallen character (func_9474, its window waiting for a button).
        /// </summary>
        private void StartFormDeathEvent()
        {
            DeadTicks = 0;
            Player.RemoveThrowItem();
            FloorEventStep = FloorEventSteps.FormDeathNotice;
            FloorEventTicks = 0;
            CommandWindow.OpenNotice(EventMessages.GetText(FallenMessageBase + ActionCharacter.CharacterMonster));
        }

        /// <summary>
        /// The floor's event while it runs: its windows take the pad, its waits count in ticks; the floor itself stands still.
        /// </summary>
        private void UpdateFloorEvent(GameTime gameTime)
        {
            switch (FloorEventStep)
            {
                case FloorEventSteps.FormDeathNotice:
                    CommandWindow.Update(false, false, false, false, InputHelper.InputConfirmPressed(), InputHelper.InputCancelPressed());
                    if (!CommandWindow.IsOpen)
                    {
                        FloorEventStep = FloorEventSteps.FormDeathFade;
                        FloorEventTicks = 0;
                    }

                    TickTimeLeft = 0;
                    break;

                case FloorEventSteps.FormDeathFade:
                    TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
                    while (TickTimeLeft >= TickSeconds && FloorEventStep == FloorEventSteps.FormDeathFade)
                    {
                        TickTimeLeft -= TickSeconds;
                        ++FloorEventTicks;
                        FloorShade = Math.Min(1f, FloorEventTicks / (float)FormDeathFadeTicks);
                        if (FloorEventTicks >= FormDeathFadeTicks + FormDeathWaitTicks)
                        {
                            FloorEventStep = FloorEventSteps.None;
                            StartFormDeathMenu();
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
        /// GetBuffMesIdPtr's file: each "@number" line starts the text of that number, which runs to the next one.
        /// </summary>
        private void ReadMonsterTalk(string Text)
        {
            DicMonsterTalkByParam.Clear();
            int Param = -1;
            System.Text.StringBuilder Lines = new System.Text.StringBuilder();
            string[] ArrayLine = Text.Replace("\r", string.Empty).Split('\n');
            for (int L = 0; L <= ArrayLine.Length; ++L)
            {
                bool IsEnd = L == ArrayLine.Length;
                int NewParam;
                if (IsEnd || (ArrayLine[L].StartsWith("@") && int.TryParse(ArrayLine[L].Substring(1).Trim(), out NewParam)))
                {
                    if (Param != -1 && !DicMonsterTalkByParam.ContainsKey(Param))
                    {
                        DicMonsterTalkByParam.Add(Param, Lines.ToString().TrimEnd('\n'));
                    }

                    if (IsEnd)
                    {
                        break;
                    }

                    int.TryParse(ArrayLine[L].Substring(1).Trim(), out Param);
                    Lines.Clear();
                }
                else if (Param != -1)
                {
                    if (Lines.Length > 0)
                    {
                        Lines.Append('\n');
                    }

                    Lines.Append(ArrayLine[L]);
                }
            }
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
            string TalkText;
            if (Talker == null || !DicMonsterTalkByParam.TryGetValue(Talker.LocateParam, out TalkText))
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
        /// the way in and 40 from the other circles and the stones (CheckObjectPutArea), a hundred tries each.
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

                    if (RandomCircles.CheckArea(PlacePosition, CirclePutDistance) && Monsters.RandomStones.Search(PlacePosition, CirclePutDistance) == null)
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
        /// The random circle's event: the ridepod's or the form's refusal waits for its window, then the coin runs two of the script's frames a tick.
        /// </summary>
        private void UpdateRandomCircleEvent(GameTime gameTime)
        {
            if (FloorEventStep == FloorEventSteps.CircleRefused)
            {
                CommandWindow.Update(false, false, false, false, InputHelper.InputConfirmPressed(), InputHelper.InputCancelPressed());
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

            bool IsConfirmPressed = InputHelper.InputConfirmPressed();
            if (CoinStep == CoinSteps.FaceMessage || CoinStep == CoinSteps.TrapMessage)
            {
                CommandWindow.Update(false, false, false, false, IsConfirmPressed, InputHelper.InputCancelPressed());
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

                for (int F = 0; F < ScriptFramesPerTick && FloorEventStep == FloorEventSteps.CircleCoin; ++F)
                {
                    StepCoinFrame();
                }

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
                    RepairCircleWeapons(GetPartyMember(ActionCharacter.CharacterMax));
                    RepairCircleWeapons(GetPartyMember(ActionCharacter.CharacterMonica));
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

        private static void RepairCircleWeapons(ActionPartyMember Member)
        {
            if (Member == null)
            {
                return;
            }

            if (Member.HeldMainWeapon != null)
            {
                Member.HeldMainWeapon.WHP = Math.Min(Member.HeldMainWeapon.WHP + DarkCloud2ItemUse.RepairPoints, Member.HeldMainWeapon.MaximumWHP);
            }

            if (Member.HeldSubWeapon != null)
            {
                Member.HeldSubWeapon.WHP = Math.Min(Member.HeldSubWeapon.WHP + DarkCloud2ItemUse.RepairPoints, Member.HeldSubWeapon.MaximumWHP);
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
            if (CrossfadeTarget != null)
            {
                CrossfadeTimeLeft = CrossfadeFrames * ScriptFrameSeconds;
            }

            FloorEventStep = FloorEventSteps.None;
            TickTimeLeft = 0;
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
                    CommandWindow.Update(false, false, false, false, InputHelper.InputConfirmPressed(), InputHelper.InputCancelPressed());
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

                default:
                    UpdateRandomCircleEvent(gameTime);
                    break;
            }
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
            FloorSeed = Seed;
            ReadFloorMonsters();
            GateStep = GateSteps.None;
            GateTicks = -1;
            IsGateOpen = false;
            IsGateTouched = false;
            GateEvent = null;
            CommandWindow.Close();
            Floor = new GridFloor(GraphicsDevice, Content, FloorFolder, FloorName, RoomScript, FloorGenerationFlags, FloorNumber, Seed,
                DicFloorModelByPath, DicMeshByPath);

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
            BattleEffects.Clear();
            Monsters.Quake.Clear();
            Monsters.GunShots.Clear();
            Sounds.Clear();
            Sounds.ClearRequests();
            if (SoundPlayer != null)
            {
                SoundPlayer.StopAll();
            }

            Monsters.Collision = Floor.Collision;
            Effects.Collision = Floor.Collision;
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                Member.HP = Member.MaximumHP;
            }

            Bag.IsMapRevealed = Bag.AllyNumber == PartyBag.AllyGateKeySeeker;
            AllyHealTicks = 0;
            Bag.IsSymbolRevealed = false;

            CreatePlayer(Floor.StartPosition, Floor.StartFacing);
            StatusBoard.Reset();
            DamageScores.Clear();
            BossLifeGauge.ResetRage(0);
            MiniMap.SetFloor(Floor, FloorName, MiniMapSheet);
            ItemMenu.Close();
            PartnerMenu.IsOpen = false;
            QuickChange.IsActive = false;
            FloorShade = 0f;
            Camera.Reset(Player.Position, Player.Facing);
            Monsters.RandomStones.SetFloor(GraphicsDevice, Content, Floor, DungeonNumber - 1, FloorNumber - 1);
            string PickupBank = BrightSky2Content.GetPickupBankName(DungeonNumber - 1, FloorNumber - 1);
            Monsters.PullItems.SetFloor(GraphicsDevice, Floor.Collision, BrightSky2Content.GetTexturePath(BrightSky2Content.PickupTextureFolder + PickupBank,
                BrightSky2Content.PickupPicture), ListLoadError);
            MessageTasks.Clear();
            LevelUpInfo.Clear();
            Monsters.RandomStones.Place(Monsters, Floor, Floor.StartPosition);
            PlaceRandomCircles();
            PlaceMonsters();
            DeadTicks = 0;
            IsConfirmLatched = false;
            IsSquareLatched = false;
            IsCancelLatched = false;
            AddUnknownFunctions();
        }

        /// <summary>
        /// AutoSetMonster: each monster of the floor's table (at most 24) at a flat place more than 520 from the way in, facing nowhere in
        /// particular.
        /// </summary>
        private void PlaceMonsters()
        {
            for (int M = 0; M < ListFloorMonster.Count && M < ActionMonsters.MonsterCount; ++M)
            {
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
                    if (Monsters.SearchFlatPosition(Floor, out PlacePosition) && Monsters.IsFarFromStart(PlacePosition, Floor.StartPosition))
                    {
                        ActionMonster PlacedMonster = Monsters.Place(Definition, Script, Model, PlacePosition, 0f);
                        if (PlacedMonster != null && M < ListFloorMonsterParam.Count)
                        {
                            PlacedMonster.LocateParam = ListFloorMonsterParam[M];
                        }

                        if (M == 0 && PlacedMonster != null)
                        {
                            PlacedMonster.GateKey = BrightSky2Content.GetGateKey(DungeonNumber - 1, FloorNumber - 1);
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
            }

            DicMonsterModelByPath.Add(ModelPath, Model);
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

            if (EffectMesh != null)
            {
                EffectMesh.Dispose();
            }

            if (SoundPlayer != null)
            {
                SoundPlayer.Release();
            }

            if (CrossfadeTarget != null)
            {
                CrossfadeTarget.Dispose();
            }
        }

        public override void Update(GameTime gameTime)
        {
            LastGameTime = gameTime;
            CrossfadeTimeLeft = Math.Max(0f, CrossfadeTimeLeft - (float)gameTime.ElapsedGameTime.TotalSeconds);

            if (Player == null)
            {
                if (InputHelper.InputCancelPressed())
                {
                    RemoveScreen(this);
                }

                return;
            }

            if (PartnerMenu.IsOpen)
            {
                UpdatePartnerMenu();
                return;
            }

            if (QuickChange.IsActive)
            {
                UpdateQuickChange();
                return;
            }

            if (ItemMenu.IsOpen)
            {
                UpdateItemMenu();
                return;
            }

            if (FloorEventStep != FloorEventSteps.None)
            {
                UpdateFloorEvent(gameTime);
                return;
            }

            if (GateTicks >= 0 || CommandWindow.IsOpen)
            {
                UpdateGate(gameTime);
                return;
            }

            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
                return;
            }

            FloorShade = PartnerMenu.StepFadeIn();

            if (KeyboardHelper.KeyPressed(Keys.W) && Player.CanOpenMenu && Player.HP > 0)
            {
                RidepodVoice.Stop(Sounds, RidepodVoicePause);
                Player.RemoveThrowItem();
                ItemMenu.Open(ActiveMember.Character.Number);
                StatusBoard.HideForMenu();
                return;
            }

            if (KeyboardHelper.KeyPressed(Keys.R) && Player.CanOpenMenu && Player.HP > 0)
            {
                OpenPartnerMenu();
                return;
            }

            if (KeyboardHelper.KeyPressed(Keys.Tab))
            {
                MiniMap.CycleMode();
            }

            // The active item's cursor (the pad's left and right while standing).
            if (Player.CanOpenMenu && (KeyboardHelper.KeyPressed(Keys.D1) || KeyboardHelper.KeyPressed(Keys.D2)))
            {
                int Step = 1;
                if (KeyboardHelper.KeyPressed(Keys.D1))
                {
                    Step = -1;
                }

                ActiveItems.MoveCursor(Step);
                PlaySystemSound(SystemSoundCursor);
            }

            if (KeyboardHelper.KeyPressed(Keys.V))
            {
                StartQuickChange(false);
                return;
            }

            if (KeyboardHelper.KeyPressed(Keys.B))
            {
                StartQuickChange(true);
                return;
            }

            if (InputHelper.InputCommand1Pressed())
            {
                BuildFloor(GameRandom.Next());
                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                IsConfirmLatched = true;
            }

            if (InputHelper.InputCommand2Pressed())
            {
                IsSquareLatched = true;
            }

            if (KeyboardHelper.KeyPressed(Keys.F))
            {
                IsCancelLatched = true;
            }

            if (CheckRandomCircle())
            {
                return;
            }

            if (CheckGateEvent())
            {
                return;
            }

            if (CheckMonsterTalk())
            {
                return;
            }

            TickTimeLeft += gameTime.ElapsedGameTime.TotalSeconds;
            int TickCount = 0;

            while (TickTimeLeft >= TickSeconds && TickCount < MaximumTicksPerUpdate)
            {
                TickTimeLeft -= TickSeconds;
                Monsters.Quake.Step();
                ReadPad();
                Player.RunScript(PlayerInput, Floor.Collision);
                Player.Step(Floor.Collision);
                Monsters.ThinkHost(Camera.Position);
                Effects.Step();
                Monsters.StepPrimitives();
                Player.CheckDamage(GameRandom);
                Player.StepStatus();
                StepAllyHeal();
                Monsters.CheckDamage();
                Monsters.RandomStones.Step(Monsters.Primitives, Sounds, Monsters.BattleSoundBank, Monsters.PullItems);
                RandomCircles.Step();
                Monsters.PullItems.Step(Player, Sounds, Monsters.BattleSoundBank, SystemSoundBank, Bag, ItemTable, MessageTasks, LevelUpInfo);
                Monsters.PullItems.CheckGet(Player.Position, Sounds, SystemSoundBank);
                MessageTasks.Step();
                LevelUpInfo.Step();
                Monsters.GunShots.Step();
                BattleEffects.Step();
                UpdateCamera();
                Sounds.MicrophonePosition = Camera.Position;
                Sounds.MicrophoneDirection = Camera.Target - Camera.Position;
                Sounds.Step();
                StatusBoard.Step(Player.CanOpenMenu);
                LockOnMark.Step();
                DamageScores.Step();
                MiniMap.CheckSight(Player.Position);
                if (Bag.IsMapRevealed)
                {
                    MiniMap.RevealRooms();
                }
                StepLifeGauges();
                StepMonsterForm();
                ++TickCount;

                if (Player.HP <= 0 || Player.IsFormSpent)
                {
                    ++DeadTicks;
                }

                StepRidepodVoice();
            }

            PlaySoundRequests();

            AddUnknownFunctions();

            if (DeadTicks >= DeathTicks && ActiveMember.Character.Number == ActionCharacter.CharacterMonster)
            {
                StartFormDeathEvent();
            }
            else if (DeadTicks >= DeathTicks)
            {
                // Event 1200 sends the party out of the dungeon, which takes Max out of the ridepod.
                if (ActiveMember.Character.Number == ActionCharacter.CharacterRidepod && GetPartyMember(ActionCharacter.CharacterMax) != null)
                {
                    RidepodVoice.Stop(Sounds, RidepodVoicePause);
                    ActiveMember = GetPartyMember(ActionCharacter.CharacterMax);
                    SetActiveWeapons();
                }

                BuildFloor(GameRandom.Next());
            }

            if (TickTimeLeft > TickSeconds)
            {
                TickTimeLeft = 0;
            }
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
        /// The townsperson slot of the partner menu: the next townsperson of npc1.cfg joins (JoinPartyChara with PARTY_CHARA_STATUS_IN_PARTY)
        /// with all its ability points, after the last none does. The game's townspeople join in town, which the mod does not have.
        /// </summary>
        private void ChooseNextAlly()
        {
            int Next = 0;
            for (int T = 0; T < Townspeople.ListTownsperson.Count; ++T)
            {
                if (Townspeople.ListTownsperson[T].Number == Bag.AllyNumber)
                {
                    Next = T + 1;
                }
            }

            Bag.AllyNumber = 0;
            Bag.AllyPoints = 0;
            if (Next < Townspeople.ListTownsperson.Count)
            {
                Bag.AllyNumber = Townspeople.ListTownsperson[Next].Number;
                Bag.AllyPoints = Townspeople.ListTownsperson[Next].MaximumPoints;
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
            if (Ally == null || Bag.AllyNumber != PartyBag.AllyHealer || Player.HP >= ActiveMember.MaximumHP)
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

        private void ClearLatches()
        {
            IsConfirmLatched = false;
            IsSquareLatched = false;
            IsCancelLatched = false;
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

            bool IsSquarePressed = InputHelper.InputCommand2Pressed();
            ActionCommandWindow.WindowResults Result = CommandWindow.Update(InputHelper.InputUpPressed(), InputHelper.InputDownPressed(), InputHelper.InputLeftPressed(),
                InputHelper.InputRightPressed(), InputHelper.InputConfirmPressed(), InputHelper.InputCancelPressed());
            if (GateStep == GateSteps.Locked && IsSquarePressed)
            {
                CommandWindow.Close();
                OpenGateItemChoice();
                PlaySoundRequests();
                return;
            }

            if (Result == ActionCommandWindow.WindowResults.Cursor)
            {
                PlaySystemSound(SystemSoundCursor);
            }
            else if (Result == ActionCommandWindow.WindowResults.Yes && GateStep == GateSteps.Proceed)
            {
                PlaySystemSound(SystemSoundDecide);
                GoToNextFloor();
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
            RidepodVoice.Stop(Sounds, RidepodVoicePause);
            Player.RemoveThrowItem();
            ItemMenu.Open(ActiveMember.Character.Number);
            ItemMenu.IsSelecting = true;
            StatusBoard.HideForMenu();
        }

        /// <summary>
        /// CItemSelect's choice (CheckUse takes one of the item when it is the one asked for): the floor's gate key opens the gate; another item
        /// is refused (the game's だめだめ motion is not ported: the refusal sound plays); none ends the event.
        /// </summary>
        private void EndGateItemChoice(int SlotIndex)
        {
            ItemMenu.Close();
            StatusBoard.ShowAfterMenu();
            TickTimeLeft = 0;
            GateStep = GateSteps.None;
            if (SlotIndex < 0)
            {
                PlaySystemSound(SystemSoundCancel);
                return;
            }

            PartyBagSlot Slot = Bag.ArraySlot[SlotIndex];
            if (Slot.ItemNumber != BrightSky2Content.GetGateKey(DungeonNumber - 1, FloorNumber - 1))
            {
                PlaySystemSound(SystemSoundDenied);
                return;
            }

            PlaySystemSound(SystemSoundDecide);
            Slot.Remove(1);
            IsGateOpen = true;
            IsGateTouched = false;
            GateTicks = 0;
            Floor.MovePiece(GateEvent, GateKeyPiece, Vector3.Zero);
            Sounds.Play(GateSoundBank, GateSoundKey);
        }

        /// <summary>
        /// func_40750 after the key: 20 ticks, then the bar's sound and its rise of 80 over 60 ticks.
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
        /// _GET_NEXT_FLOOR and _DNG_SET_FLOOR_ID: the next floor of the dungeon, laid out anew; the party keeps its life (the floor's first
        /// story events, _GOTO_EDIT, are not ported).
        /// </summary>
        private void GoToNextFloor()
        {
            ActiveMember.HP = Player.HP;
            int[] ArrayLife = new int[ListPartyMember.Count];
            for (int M = 0; M < ListPartyMember.Count; ++M)
            {
                ArrayLife[M] = ListPartyMember[M].HP;
            }

            ++FloorNumber;
            BuildFloor(GameRandom.Next());
            for (int M = 0; M < ListPartyMember.Count; ++M)
            {
                ListPartyMember[M].HP = ArrayLife[M];
            }

            Player.HP = ActiveMember.HP;
        }

        /// <summary>
        /// The item menu while it is open: the floor stands still.
        /// </summary>
        private void UpdateItemMenu()
        {
            List<int> ListItemSlot = ActionItemMenu.GetBoardItems(Bag);
            if (CommandWindow.IsOpen)
            {
                UpdateCommandWindow(ListItemSlot);
                PlaySoundRequests();
                return;
            }

            bool HasActiveSlots = Bag.GetActiveItems(ActiveMember.Character.Number) != null;
            ActionItemMenu.MenuResults Result = ItemMenu.Update(ActiveMember.ListBagWeapon.Count, ListItemSlot.Count, HasActiveSlots, InputHelper.InputLeftPressed(),
                InputHelper.InputRightPressed(), InputHelper.InputUpPressed(), InputHelper.InputDownPressed(), InputHelper.InputConfirmPressed(),
                InputHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.W), InputHelper.InputLButtonPressed() || InputHelper.InputRButtonPressed(),
                InputHelper.InputCommand2Pressed());

            switch (Result)
            {
                case ActionItemMenu.MenuResults.Close:
                    if (ItemMenu.IsSelecting)
                    {
                        EndGateItemChoice(-1);
                    }
                    else
                    {
                        CloseItemMenu();
                    }
                    break;

                case ActionItemMenu.MenuResults.Select:
                    EndGateItemChoice(ListItemSlot[ItemMenu.Cursor - ActiveMember.ListBagWeapon.Count]);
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
                    ItemMenu.CarriedSlot = ListItemSlot[ItemMenu.Cursor - ActiveMember.ListBagWeapon.Count];
                    ItemMenu.CarriedIcon = ItemTable.GetIcon(Bag.ArraySlot[ItemMenu.CarriedSlot].ItemNumber);
                    PlaySystemSound(SystemSoundSwap);
                    break;

                case ActionItemMenu.MenuResults.Place:
                    PlaceCarriedItem(ListItemSlot);
                    break;

                case ActionItemMenu.MenuResults.Drop:
                    EndCarry();
                    PlaySystemSound(SystemSoundCancel);
                    break;

                case ActionItemMenu.MenuResults.TakeBack:
                    int ActiveIndex = ItemMenu.EquipmentCursor - ActionItemMenu.EquipmentFirstActive;
                    if (Bag.TakeBackActiveItem(ActiveMember.Character.Number, ActiveIndex))
                    {
                        PlaySystemSound(SystemSoundEquip);
                    }
                    else
                    {
                        PlaySystemSound(SystemSoundCancel);
                    }
                    break;
            }

            PlaySoundRequests();
        }

        /// <summary>
        /// MENU_ITEM_KEY_ACTION_PLACE_ITEM through MenuDataSwap: on an active slot the pile goes active (when it may); on a Gift Capsule with
        /// room an item that can be thrown away goes in, one at a time, and the rest stays carried (no aquarium, fish, Badge Box, key, story
        /// item or weapon); on another pile the two swap places. A weapon's cell or the pile's own place puts it back.
        /// </summary>
        private void PlaceCarriedItem(List<int> ListItemSlot)
        {
            PartyBagSlot Carried = Bag.ArraySlot[ItemMenu.CarriedSlot];
            DarkCloud2ItemInfo CarriedInfo = ItemTable.GetInfo(Carried.ItemNumber);
            if (Carried.IsEmpty || CarriedInfo == null)
            {
                EndCarry();
                PlaySystemSound(SystemSoundCancel);
                return;
            }

            if (ItemMenu.IsOnEquipment)
            {
                int ActiveIndex = ItemMenu.EquipmentCursor - ActionItemMenu.EquipmentFirstActive;
                if (CarriedInfo.ActiveSet == 0 || Bag.GetActiveItems(ActiveMember.Character.Number) == null)
                {
                    PlaySystemSound(SystemSoundCancel);
                    return;
                }

                Bag.SetActiveItem(ActiveMember.Character.Number, ActiveIndex, ItemMenu.CarriedSlot, ItemTable);
                EndCarry();
                PlaySystemSound(SystemSoundEquip);
                return;
            }

            int ItemIndex = ItemMenu.Cursor - ActiveMember.ListBagWeapon.Count;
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

        private void EndCarry()
        {
            ItemMenu.CarriedSlot = -1;
            ItemMenu.CarriedIcon = -1;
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

            ItemMenu.Close();
            StatusBoard.ShowAfterMenu();
            PlaySystemSound(SystemSoundCancel);
            TickTimeLeft = 0;
        }

        /// <summary>
        /// MenuItemCmdOpen: the command window of the bag weapon or the item pile under the board's cursor.
        /// </summary>
        private void OpenItemCommands(List<int> ListItemSlot)
        {
            CommandEntry = ItemMenu.Cursor;
            int WeaponCount = ActiveMember.ListBagWeapon.Count;
            List<DarkCloud2ItemCommand> ListCommand;
            if (CommandEntry < WeaponCount)
            {
                OwnedWeapon BagWeapon = ActiveMember.ListBagWeapon[CommandEntry];
                ListCommand = DarkCloud2ItemCommands.GetWeaponCommands(BagWeapon, GetWeaponInfo(BagWeapon), ActiveMember, Bag);
            }
            else
            {
                PartyBagSlot Slot = Bag.ArraySlot[ListItemSlot[CommandEntry - WeaponCount]];
                DarkCloud2ItemInfo Info = ItemTable.GetInfo(Slot.ItemNumber);
                if (Info == null)
                {
                    PlaySystemSound(SystemSoundDenied);
                    return;
                }

                ListCommand = DarkCloud2ItemCommands.GetItemCommands(Slot, Info, ActiveMember, GetPartyMember(ActionCharacter.CharacterMax),
                    GetPartyMember(ActionCharacter.CharacterMonica), GetPartyMember(ActionCharacter.CharacterRidepod), Bag, ItemTable, ActiveItems.UseRandom);
            }

            if (ListCommand.Count == 0)
            {
                PlaySystemSound(SystemSoundDenied);
                return;
            }

            CommandWindow.OpenCommands(ListCommand, ItemMenu.CursorPlace.X, ItemMenu.CursorPlace.Y);
            PlaySystemSound(SystemSoundDecide);
        }

        /// <summary>
        /// The item of a weapon file, found by its name among the weapons or the ridepod parts.
        /// </summary>
        private DarkCloud2ItemInfo GetWeaponInfo(OwnedWeapon BagWeapon)
        {
            DarkCloud2ItemInfo.UsedTypes UsedType = DarkCloud2ItemInfo.UsedTypes.Weapon;
            if (BagWeapon.Definition.RidepodPart != Weapon.RidepodParts.None)
            {
                UsedType = DarkCloud2ItemInfo.UsedTypes.RidepodPart;
            }

            return ItemTable.FindByName(BagWeapon.Definition.Name, UsedType);
        }

        private void UpdateCommandWindow(List<int> ListItemSlot)
        {
            ActionCommandWindow.WindowResults Result = CommandWindow.Update(InputHelper.InputUpPressed(), InputHelper.InputDownPressed(),
                InputHelper.InputLeftPressed(), InputHelper.InputRightPressed(), InputHelper.InputConfirmPressed(),
                InputHelper.InputCancelPressed() || KeyboardHelper.KeyPressed(Keys.W));

            switch (Result)
            {
                case ActionCommandWindow.WindowResults.Cursor:
                    PlaySystemSound(SystemSoundCursor);
                    break;

                case ActionCommandWindow.WindowResults.Refused:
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
                    ThrowAwayEntry(ListItemSlot);
                    break;
            }
        }

        /// <summary>
        /// MenuItemCmd: what the command chosen does to the weapon or the pile the window was opened on.
        /// </summary>
        private void RunItemCommand(int Number, List<int> ListItemSlot)
        {
            int WeaponCount = ActiveMember.ListBagWeapon.Count;
            OwnedWeapon BagWeapon = null;
            PartyBagSlot Slot = null;
            if (CommandEntry < WeaponCount)
            {
                BagWeapon = ActiveMember.ListBagWeapon[CommandEntry];
            }
            else if (CommandEntry - WeaponCount < ListItemSlot.Count)
            {
                Slot = Bag.ArraySlot[ListItemSlot[CommandEntry - WeaponCount]];
            }

            switch (Number)
            {
                case DarkCloud2ItemCommands.Equip:
                case DarkCloud2ItemCommands.EquipRidepodPart:
                    if (BagWeapon != null)
                    {
                        EquipFromBag(CommandEntry);
                        PlaySystemSound(SystemSoundEquip);
                    }
                    break;

                case DarkCloud2ItemCommands.Status:
                    PlaySystemSound(SystemSoundDecide);
                    break;

                case DarkCloud2ItemCommands.Repair:
                    RepairBagWeapon(BagWeapon);
                    break;

                case DarkCloud2ItemCommands.SetActive:
                    if (Slot != null)
                    {
                        SetMenuActiveItem(ListItemSlot[CommandEntry - WeaponCount]);
                        PlaySystemSound(SystemSoundEquip);
                    }
                    break;

                case DarkCloud2ItemCommands.ThrowAway:
                    AskThrowAway(BagWeapon, Slot);
                    break;

                case DarkCloud2ItemCommands.GiftBoxContents:
                    TakeOutGifts(Slot);
                    break;

                case DarkCloud2ItemCommands.EscapeDungeon:
                    if (Slot != null)
                    {
                        Slot.Remove(1);
                        ItemMenu.Close();
                        StatusBoard.ShowAfterMenu();
                        PlaySystemSound(SystemSoundDecide);
                        LeaveDungeon();
                    }
                    break;

                default:
                    UseMenuItem(Number, Slot);
                    break;
            }

            RefreshWeaponCount();
            ClampItemCursor();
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

            ActionPartyMember Target = ActiveMember;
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

                case DarkCloud2ItemCommands.UseOnPrimary:
                case DarkCloud2ItemCommands.RepairRidepod:
                    TargetKind = DarkCloud2ItemUse.Targets.Weapon;
                    TargetWeapon = ActiveMember.HeldMainWeapon;
                    break;

                case DarkCloud2ItemCommands.UseOnSecondary:
                    TargetKind = DarkCloud2ItemUse.Targets.Weapon;
                    TargetWeapon = ActiveMember.HeldSubWeapon;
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
            int Sound;
            int Used = DarkCloud2ItemUse.Use(Slot, ItemTable, TargetKind, Target, TargetWeapon, GetPartyMember(ActionCharacter.CharacterMax),
                GetPartyMember(ActionCharacter.CharacterMonica), true, ActiveItems.UseRandom, out Sound);
            Player.HP = ActiveMember.HP;
            Player.DefenseBonus = ActiveMember.DefenseBonus;
            Player.MaximumHP = ActiveMember.MaximumHP;
            if (Used == 0)
            {
                PlaySystemSound(SystemSoundDenied);
                return;
            }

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
        /// Repair on a bag weapon: the first pile of its repair powder used on it.
        /// </summary>
        private void RepairBagWeapon(OwnedWeapon BagWeapon)
        {
            if (BagWeapon == null)
            {
                return;
            }

            int RepairItem = DarkCloud2ItemUse.GetRepairItem(ActiveMember, BagWeapon);
            for (int S = 0; S < Bag.ArraySlot.Length; ++S)
            {
                if (Bag.ArraySlot[S].ItemNumber == RepairItem && !Bag.ArraySlot[S].IsEmpty)
                {
                    int Sound;
                    DarkCloud2ItemUse.Use(Bag.ArraySlot[S], ItemTable, DarkCloud2ItemUse.Targets.Weapon, ActiveMember, BagWeapon, null, null, true,
                        ActiveItems.UseRandom, out Sound);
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
                Name = BagWeapon.Definition.Name;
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
        private void ThrowAwayEntry(List<int> ListItemSlot)
        {
            int WeaponCount = ActiveMember.ListBagWeapon.Count;
            if (CommandEntry < WeaponCount)
            {
                ActiveMember.ListBagWeapon.RemoveAt(CommandEntry);
                RefreshWeaponCount();
            }
            else if (CommandEntry - WeaponCount < ListItemSlot.Count)
            {
                Bag.ArraySlot[ListItemSlot[CommandEntry - WeaponCount]].Clear();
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
            int EntryCount = ActiveMember.ListBagWeapon.Count + ActionItemMenu.GetBoardItems(Bag).Count;
            ItemMenu.Cursor = Math.Max(0, Math.Min(ItemMenu.Cursor, EntryCount - 1));
        }

        /// <summary>
        /// The board cells the party's weapons take (the bags' weapons of every member).
        /// </summary>
        private void RefreshWeaponCount()
        {
            int Total = 0;
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                Total += Member.ListBagWeapon.Count;
            }

            Bag.WeaponCount = Total;
        }

        /// <summary>
        /// The mod's start keeps every weapon of the import in the bags, but they share the item board: each member keeps an even spread of
        /// its weapons (all its kinds) within a third of StartingWeaponCells, the rest are left out.
        /// </summary>
        private void TrimBagWeapons()
        {
            int MemberLimit = StartingWeaponCells / Math.Max(1, ListPartyMember.Count);
            foreach (ActionPartyMember Member in ListPartyMember)
            {
                List<OwnedWeapon> ListBagWeapon = Member.ListBagWeapon;
                if (ListBagWeapon.Count <= MemberLimit)
                {
                    continue;
                }

                List<OwnedWeapon> ListKept = new List<OwnedWeapon>();
                for (int K = 0; K < MemberLimit; ++K)
                {
                    ListKept.Add(ListBagWeapon[K * ListBagWeapon.Count / MemberLimit]);
                }

                ListBagWeapon.Clear();
                ListBagWeapon.AddRange(ListKept);
            }

            RefreshWeaponCount();
        }

        /// <summary>
        /// Escape dungeon (event 1200's way out, as the Escape Powder takes it): the party goes back to the dungeon's first floor, Max out of the
        /// ridepod.
        /// </summary>
        private void LeaveDungeon()
        {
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

            BuildFloor(GameRandom.Next());
        }

        /// <summary>
        /// MenuItemCmd's active set: the pile onto the active slot of the same item, or into the first empty one, or in place of the one under
        /// the floor's active cursor.
        /// </summary>
        private void SetMenuActiveItem(int SlotIndex)
        {
            int CharacterNumber = ActiveMember.Character.Number;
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

                ActiveMonster.LifeGauge.SetView(Player.IsLockedOn && ActiveMonster.CharacterId == Player.TargetNumber);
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
            ActionMonster LockedMonster = null;
            if (Player.IsLockedOn && Player.TargetNumber >= 0)
            {
                LockedMonster = Monsters.GetMonster(Player.TargetNumber);
            }

            Vector3 LockedPosition = Vector3.Zero;
            if (LockedMonster != null)
            {
                LockedPosition = LockedMonster.Position;
            }

            Camera.Update(Player.Position, Player.Facing, GetCameraTurn(), 0f, Monsters.Quake.GetLift(), LockedMonster != null, LockedPosition,
                Floor.CameraCollision);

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
            PlayerInput.IsConfirmPressed = IsConfirmLatched;
            PlayerInput.IsSquarePressed = IsSquareLatched;
            PlayerInput.IsConfirmHeld = InputHelper.InputConfirmHold();
            PlayerInput.IsL1Held = InputHelper.InputLButtonHold();
            PlayerInput.IsR1Held = InputHelper.InputRButtonHold();
            PlayerInput.IsCancelPressed = IsCancelLatched;
            IsConfirmLatched = false;
            IsSquareLatched = false;
            IsCancelLatched = false;

            Vector3 Direction = GetStickDirection();
            if (ActiveMember.Status.Has(ActionCharacterStatus.Slow))
            {
                Direction *= 0.5f;
            }

            PlayerInput.MoveX = Direction.X;
            PlayerInput.MoveZ = Direction.Z;
            PlayerInput.StickX = 0f;
            PlayerInput.StickY = 0f;
            if (InputHelper.InputRightHold())
            {
                PlayerInput.StickX += 1f;
            }

            if (InputHelper.InputLeftHold())
            {
                PlayerInput.StickX -= 1f;
            }

            if (InputHelper.InputDownHold())
            {
                PlayerInput.StickY += 1f;
            }

            if (InputHelper.InputUpHold())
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
            if (KeyboardHelper.KeyHold(Keys.Q))
            {
                Turn += GridFloorCamera.StickTurn;
            }

            if (KeyboardHelper.KeyHold(Keys.E))
            {
                Turn -= GridFloorCamera.StickTurn;
            }

            return Turn;
        }

        private Vector3 GetStickDirection()
        {
            Vector3 Direction = Vector3.Zero;

            if (InputHelper.InputUpHold())
            {
                Direction += Camera.GetGroundForward();
            }

            if (InputHelper.InputDownHold())
            {
                Direction -= Camera.GetGroundForward();
            }

            if (InputHelper.InputRightHold())
            {
                Direction += Camera.GetGroundRight();
            }

            if (InputHelper.InputLeftHold())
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
        /// The screen; while the coin runs it is drawn into the crossfade's picture and copied out, and once it has ended that picture dissolves
        /// over the floor.
        /// </summary>
        public override void Draw(CustomSpriteBatch g)
        {
            if (Player == null)
            {
                DrawLoadErrors(g);
                return;
            }

            Lighting.BrightRate = SceneBrightness;
            Viewport ScreenView = GraphicsDevice.Viewport;
            RenderTargetBinding[] ArrayBinding = null;
            if (FloorEventStep == FloorEventSteps.CircleCoin && !PartnerMenu.IsOpen)
            {
                ArrayBinding = BeginCrossfadeCapture(ScreenView);
            }

            DrawScreen(g);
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

            float CrossfadeAlpha = 1f;
            if (ArrayBinding == null)
            {
                CrossfadeAlpha = CrossfadeTimeLeft / (CrossfadeFrames * ScriptFrameSeconds);
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            g.Draw(CrossfadeTarget, new Rectangle(0, 0, ScreenView.Width, ScreenView.Height), new Rectangle(0, 0, CrossfadeTarget.Width, CrossfadeTarget.Height),
                Color.White * CrossfadeAlpha);
        }

        /// <summary>
        /// CaptureScreen's picture: a target the size of the screen (made again when that changes) that the frame is drawn into; returns the targets
        /// to put back.
        /// </summary>
        private RenderTargetBinding[] BeginCrossfadeCapture(Viewport ScreenView)
        {
            if (CrossfadeTarget == null || CrossfadeTarget.Width != ScreenView.Width || CrossfadeTarget.Height != ScreenView.Height)
            {
                if (CrossfadeTarget != null)
                {
                    CrossfadeTarget.Dispose();
                }

                CrossfadeTarget = new RenderTarget2D(GraphicsDevice, ScreenView.Width, ScreenView.Height, false, SurfaceFormat.Color,
                    DepthFormat.Depth24Stencil8);
            }

            RenderTargetBinding[] ArrayBinding = GraphicsDevice.GetRenderTargets();
            GraphicsDevice.SetRenderTarget(CrossfadeTarget);
            return ArrayBinding;
        }

        /// <summary>
        /// The floor, its characters, the menus and the HUD, as the game draws them each frame.
        /// </summary>
        private void DrawScreen(CustomSpriteBatch g)
        {
            g.End();
            GraphicsDevice.Clear(Color.Black);
            if (PartnerMenu.IsOpen)
            {
                PartnerMenu.Draw(g);
                if (MonsterBox.IsOpen)
                {
                    MonsterBox.Draw(g, LastGameTime, ModelEffect);
                }

                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            GraphicsDevice.BlendState = BlendState.AlphaBlend;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            GraphicsDevice.SamplerStates[0] = SamplerState.LinearWrap;

            Floor.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Camera.Target);
            Monsters.RandomStones.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Camera.Target);
            RandomCircles.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Player.Position);
            DrawCoinEvent();

            CharacterModel PlayerModel = ActiveMember.Model;
            Player.PoseModel(PlayerModel);
            Vector3 PlayerAmbient = Player.GetAmbient(Lighting.Ambient);
            PlayerModel.SetLighting(Lighting, PlayerAmbient, Player.World);
            PlayerModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, Player.World, 1f);
            foreach (ActionCharacterPart ActivePart in Player.ListPart)
            {
                ActivePart.Model.SetLighting(Lighting, PlayerAmbient, ActivePart.World);
                ActivePart.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, ActivePart.World, 1f);
            }

            if (Player.IsMainWeaponShown)
            {
                DrawWeapon(MainWeaponModel, Player.GetMainWeaponWorld(), PlayerAmbient);
            }

            if (Player.IsSubWeaponShown)
            {
                DrawWeapon(SubWeaponModel, Player.GetSubWeaponWorld(), PlayerAmbient);
            }

            if (SwordTrailMesh != null)
            {
                SwordTrailMesh.Draw(GraphicsDevice, Camera.View, Camera.Projection, Player.Trail);
            }

            DrawMonsters();
            Monsters.PullItems.Draw(GraphicsDevice, Camera.View, Camera.Projection);
            Monsters.GetGiftMarkPositions(ListGiftMarkPosition);
            Monsters.PullItems.DrawGiftMarks(GraphicsDevice, Camera.View, Camera.Projection, ListGiftMarkPosition);
            DrawEffects();
            DrawGunShots();
            BulletMesh.Draw(GraphicsDevice, Camera.View, Camera.Projection, Player.ListBullet);
            Vector3 LitColor = LitLightRate * Lighting.ArrayLightColor[0] + Lighting.Ambient;
            EffectMesh.Draw(Camera.View, Camera.Projection, Effects.GetEffects(), BattleEffects, Monsters.GunShots, LitColor);
            DrawLockOnMark(g);

            if (QuickChange.IsActive)
            {
                QuickChange.Draw(g, HudInterface);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            if (FloorShade > 0f)
            {
                HudInterface.BeginMenu(g, false, Rectangle.Empty);
                HudInterface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.MenuHeight, Color.Black * FloorShade);
                g.End();
            }


            if (ItemMenu.IsOpen)
            {
                ItemMenu.DrawBack(g);
                DrawLensWeapon();
                ItemMenu.DrawPanels(g, Player.HP, ActiveMember.MaximumHP, ActiveMember.Defense,
                    ActiveMember.HeldMainWeapon, ActiveMember.HeldSubWeapon, ActiveMember.ListBagWeapon, Bag, ItemTable, ActiveMember.Character.Number);
                CommandWindow.Draw(g);
                g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
                return;
            }

            DrawHud(g);
            if (CommandWindow.IsOpen)
            {
                CommandWindow.Draw(g);
            }

            g.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend);
            TextHelper.DrawText(g, "Underground Channel " + FloorNumber + "F, seed " + FloorSeed + ": X attack (hold to charge), D gun, magic or item,",
                new Vector2(10, GraphicsDevice.Viewport.Height - 64), Color.White);
            TextHelper.DrawText(g, "C guard (Monica: X lifts then throws, D swings the magic sword),", new Vector2(10, GraphicsDevice.Viewport.Height - 44), Color.White);
            TextHelper.DrawText(g, "F lock-on, V partner, B ride, R partner menu, Q/E camera, W menu, Tab map, 1/2 item, A new floor, Z leave.",
                new Vector2(10, GraphicsDevice.Viewport.Height - 24), Color.White);
            for (int E = 0; E < ListLoadError.Count && E < 5; ++E)
            {
                TextHelper.DrawText(g, ListLoadError[E], new Vector2(10, 120 + E * 20), Color.LightGray);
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

            LockOnMark.DrawName(g, HudInterface, Camera.View, Camera.Projection, Target, EntryPosition);
        }

        /// <summary>
        /// The HUD in the game's order (DngDraw): the monsters' life gauges, the damage numbers, the character's status board with its warnings, then the
        /// mini map with the monsters' marks and the character's arrow.
        /// </summary>
        private void DrawHud(CustomSpriteBatch g)
        {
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

                if (!ActiveMonster.Definition.IsBoss)
                {
                    ActiveMonster.LifeGauge.Draw(g, HudInterface, Camera.View, Camera.Projection, false);
                }
            }

            BossLifeGauge.Draw(g, HudInterface, Camera.View, Camera.Projection, false);
            DamageScores.Draw(g, HudInterface, Camera.View, Camera.Projection, Player.Position);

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
            RandomCircles.GetActivePositions(ListMapCirclePosition);
            MiniMap.Draw(g, HudInterface, Player.Position, Player.Facing, ListMapMonsterPosition, ListMapMonsterBlink, ListMapCirclePosition,
                Bag.IsSymbolRevealed);
            LevelUpInfo.Draw(g, HudInterface);
            MessageTasks.Draw(g, HudInterface);
        }

        /// <summary>
        /// The weapon the item menu shows, turning in the main frame's lens with the menu's camera, unlit as the menu's ambient leaves it.
        /// </summary>
        private void DrawLensWeapon()
        {
            OwnedWeapon ShownWeapon = ItemMenu.GetShownWeapon(ActiveMember.HeldMainWeapon, ActiveMember.HeldSubWeapon, ActiveMember.ListBagWeapon);
            if (ShownWeapon == null)
            {
                return;
            }

            CharacterModel ShownModel = LoadWeaponModel(ShownWeapon.Definition);
            if (ShownModel == null)
            {
                return;
            }

            GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1f, 0);
            GraphicsDevice.BlendState = BlendState.AlphaBlend;
            GraphicsDevice.DepthStencilState = DepthStencilState.Default;
            GraphicsDevice.RasterizerState = RasterizerState.CullNone;
            Matrix LensWorld = ItemMenu.GetLensWorld(ShownModel.RestBox);
            ShownModel.SetColor(new Vector3(CharacterModel.FullIntensity));
            ShownModel.SetUnlit();
            ShownModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, ItemMenu.GetLensView(), ItemMenu.GetLensProjection(), LensWorld, 1f);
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
                ActiveMonster.Motion.Pose(ActiveMonster.Model);
                ActiveMonster.Model.SetLighting(Lighting, ActiveMonster.GetAmbient(Lighting.Ambient), MonsterWorld);
                ActiveMonster.Model.SetColor(new Vector3(CharacterModel.FullIntensity));
                ActiveMonster.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, MonsterWorld, ActiveMonster.DrawAlpha);
            }
        }

        /// <summary>
        /// The effects' models (the poison spit, the clown's knife), each posed on its own motion, in its colour attribute (_CHR_SET_LIGHT_COLOR)
        /// and faded by its own alpha times the attribute's.
        /// </summary>
        private void DrawEffects()
        {
            foreach (ActionEffect ActiveEffect in Effects.GetEffects())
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
                ActiveEffect.Model.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, EffectWorld, EffectAlpha);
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

        private void DrawWeapon(CharacterModel WeaponModel, Matrix WeaponWorld, Vector3 Ambient)
        {
            if (WeaponModel == null)
            {
                return;
            }

            WeaponModel.SetLighting(Lighting, Ambient, WeaponWorld);
            WeaponModel.Draw(GraphicsDevice, LastGameTime, ModelEffect, Camera.View, Camera.Projection, WeaponWorld, 1f);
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
    }
}
