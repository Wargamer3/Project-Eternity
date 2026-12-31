using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A dungeon's event script (dun/script/d01/event) run the way GAME_TASK_SCRIPT_START and GAME_TASK_SCRIPT_RUN run it: the program starts
    /// on the frame OK is pressed at a trapped large box, or at an event place of a fixed map (or walking into one that fades), and runs to its
    /// first WAIT, then resumes once a tick until it ends. Its external functions are the event table's (editloop3 and btsysscript), as far as
    /// programs 15 (the locked box), 16 (the Happy Clown) and the Wise Owl Forest's floor 9 (111 the Killer Snake's event battle, 160 the exit,
    /// 300 the snake's nest with the Odd Tone Flute, 360 and 361 Goro's switches) call them.
    /// The main character (-1) is the player, unless the script loads a cfg on it (_LOAD_CHARA(-1)): then a model of the main character with
    /// the cfg's motions stands for the player (MainCharacter) until the script clears its characters (_INITIALIZE, _FINISH) or ends, and the
    /// player is left where it stood. Action sequences (DungeonActionSequence) move and turn the characters and queue their motions.
    /// _ITEM_USE_WINDOW holds the script until the screen's item window answers (IsAskingItem, AnswerItem).
    /// The handles on the map's objects (_GET_OBJHDL) last from the program's start (BtSystemScriptInit) to its end, through _INITIALIZE; the
    /// scene's handles (_HOBJ_CHARA, _HOBJ_BT_HOBJ) and its object animations (_OBJ_ANIME, stepped after the action sequences) do not.
    /// An object animation turns a map object; one on a character's frame is not played.
    /// The event flags (_CHECK_EVENT_FLG, _SET_EVENT_FLG) last until the screen clears them, as every random floor is built.
    /// The fade (_FADE_OUT, _FADE_IN) and the screen filter outlast the script; the next script start clears them (EdFadeInit).
    /// Each tick goes as EdEventMode goes: the scene steps and moves the camera, the script runs, the action sequences apply their motions,
    /// then the characters step.
    /// </summary>
    public class DungeonEventScript : IScriptFunctionHost
    {
        /// <summary>
        /// The programs a trapped large box starts: 15 for traps 1 to 4, 16 for the Happy Clown (trap 5).
        /// </summary>
        public const int LockedBoxProgram = 15;
        public const int ClownProgram = 16;
        public const int ClownTrap = 5;

        /// <summary>
        /// The pad bits the scripts test, OK already swapped to 0x20 (exch_ok_cancel).
        /// </summary>
        public const int PadConfirm = 0x20;
        public const int PadUp = 0x1000;
        public const int PadDown = 0x4000;

        /// <summary>
        /// BtEventInfo.action_mode: 1 when the script was started from a box or by OK at an event place, 2 by SQUARE at a held place,
        /// 0 by OK at a hit place.
        /// </summary>
        public const int HitActionMode = 0;
        public const int BoxActionMode = 1;
        public const int ItemActionMode = 2;

        /// <summary>
        /// Program 100 builds the floor (the next one, once the player came up a floor).
        /// </summary>
        public const int FloorProgram = 100;

        /// <summary>
        /// InitEastKingEvent's game flags (0xE6 + event): the twelve East King events, which the Gallery of Time's last clock waits for.
        /// </summary>

        /// <summary>
        /// The fade's full darkness (fade_col[3]).
        /// </summary>
        public const float FullFade = 128f;

        /// <summary>
        /// No program waits for the floor's monsters to be gone (BtEventInfo.clear_script_no at -1).
        /// </summary>
        public const int NoProgram = -1;

        public enum FishingBoards { None, Exchange, Records }
        public enum MapJumps { None, NextFloor, LeaveDungeon, Map, Interior, Outside }

        /// <summary>
        /// _SET_RETURN_CODE's codes the town reads (ED_EVENT_RETURN_*): into an interior, out of it, to talk with the villager.
        /// </summary>
        public const int InteriorReturnCode = 4;
        public const int MapJumpReturnCode = 99;
        public const int OutsideReturnCode = 7;
        public const int TalkReturnCode = 9;
        public const int FishingReturnCode = 11;

        /// <summary>
        /// _FADEOUT_TO_EVENT not called (EdEventInfo.fadeout_event_no -1), _GOTO_OUTSIDE without a town program, no talk menu.
        /// </summary>
        public const int NoFadeOutEvent = -1;
        public const int NoTalkSelect = -1;

        /// <summary>
        /// RunEvent's vector arguments (EdEventInfo.vector_arguments[4]), as a door's program reads its place, turn and camera.
        /// </summary>
        public const int VectorArgumentCount = 4;
        private const int TalkMessageCount = 16;

        private const int MainCharacterNumber = -1;

        /// <summary>
        /// No character for the camera to keep looking at (sync_camera_ref_chara null); the camera's reference is 0.8 of the character's body
        /// height above its feet.
        /// </summary>
        private const int NoCameraCharacter = -100;

        /// <summary>
        /// No event character drawn as a swarm (BtEventInfo.bee_npc -1).
        /// </summary>
        private const int NoBeeCharacter = -1;
        private const float CameraCharacterHeightShare = 0.8f;

        /// <summary>
        /// _MAP_JUMP without an event number, and _SET_DUNGEON_FLOOR not called (BtMapJumpFloor -1).
        /// </summary>
        public const int NoMapEvent = -1;

        /// <summary>
        /// The volume _GET_BGM_VOL gives while music plays (a sequence's full MIDI volume).
        /// </summary>
        private const int FullMusicVolume = 127;
        public const int NoJumpFloor = -1;

        /// <summary>
        /// _DRAW_BACK's colours, 0 to 255.
        /// </summary>
        private const float FullColor = 255f;

        /// <summary>
        /// A message opened outside _MES_MAKE, and the window a town map's talk messages go to (EdEventInfo.messages[0], EditMes1).
        /// </summary>
        private const float BubblePointHeight = 0.85f;
        private const int NoCharacter = -2;
        private const int ObjectAnimationCount = 16;
        private const int EventFlagCount = 50;

        /// <summary>
        /// _SET_SPECIAL_SE_VOL's default distances, where the sound starts fading and where it is gone (10 and 500).
        /// </summary>
        private const float SpecialSoundNear = 10f;
        private const float SpecialSoundFar = 500f;
        private const int ObjectHandleCount = 32;
        private const int NoMapNpc = -1;
        private const int RandomLimit = 0x8000;

        /// <summary>
        /// DngEscapeMsgLoop's answers: the first row goes on to the next floor, the second leaves the dungeon for now.
        /// </summary>
        public const int NextFloorAnswer = 1;
        public const int LeaveAnswer = 2;

        /// <summary>
        /// EdEventInfo.npc_count on a town map (EditInit's 10, the villagers' slots; King Seda's room loads characters 6 to 9); a dungeon's
        /// scripts (BtEventInit's 6) use the first six.
        /// </summary>
        public const int CharacterCount = 10;
        private const int SequenceCount = 10;
        private const int HandleCount = 16;
        private const int NoHandle = -1;

        /// <summary>
        /// A handle on no georama part (_HOBJ_EDITPARTS takes a frame of a placed part).
        /// </summary>
        private const int NoHandlePlot = -1;

        /// <summary>
        /// A handle that takes no part of the map (ArrayHandlePart).
        /// </summary>
        private const int NoHandlePart = -1;
        private const int NoItem = -1;

        /// <summary>
        /// _ITEM_USE_WINDOW takes at most 17 arguments, its answer and 16 items; the window reads 13 of them (MiniMenu.usable), none past the
        /// first under ITEM_DUNGEON_START (132).
        /// </summary>
        private const int MaximumItemChoiceArguments = 17;
        private const float NoProjection = -1f;
        private const int ItemChoiceCount = 13;
        private const int DungeonItemStart = 132;
        private const int NotWeapon = -1;

        /// <summary>
        /// What _SGET_EQUIP_WEAPON answers for a weapon none of the dungeon's script items is, and _ITEM_USE_WINDOW for an item none is: the
        /// scripts only test those numbers against the ones they name, or above 0.
        /// </summary>
        public const int UnnamedWeaponNumber = 0;
        public const int UnnamedItemNumber = 0x7FFF;
        public const int CancelledItemNumber = -1;

        /// <summary>
        /// TransWepNoNewToOld: the first item number of each character's weapons (ITEM_WEAPON_DAGGER_BROKEN, WOODENSLINGSHOT_BROKEN,
        /// MALLET_BROKEN, GOLD_RING_BROKEN, FIGHTING_STICK_BROKEN, MACHINE_GUN_BROKEN), the number after its last one, and the old number of
        /// its first.
        /// </summary>
        private static readonly int[] ArrayWeaponFirstItem = { 257, 299, 314, 331, 347, 363 };
        private static readonly int[] ArrayWeaponEndItem = { 278, 311, 327, 343, 359, 374 };
        private static readonly int[] ArrayWeaponFirstOldNumber = { 1, 0x15, 0x21, 0x2E, 0x3A, 0x46 };
        private const int FirstNonWeaponNumber = 81;

        /// <summary>
        /// _SAVE_LIGHT's two sets, which _LOAD_LIGHT(0 or 1) brings back (save_l, save_c, save_a).
        /// </summary>
        private readonly DungeonLighting[] ArraySavedLighting;
        private readonly bool[] ArrayHasSavedLighting;
        private const int SavedLightingCount = 2;

        /// <summary>
        /// _ITEM_GET_CAMERA: the camera 16 up and Distance (10 at least) in front of the main character, looking at 15 up.
        /// </summary>
        private const float ItemCameraHeight = 16f;
        private const float ItemCameraLookHeight = 15f;
        private const float ItemCameraMinimumDistance = 10f;
        private const string SceneCameraFrameName = "cam";
        private const string SceneLookAtFrameName = "int";

        /// <summary>
        /// The frame a motion's camera keys go to (the explorer's GameCamera node: the eye, looking down its -Z), and how far ahead the look point is put.
        /// </summary>
        private const string MotionCameraFrameName = "GameCamera";
        private const float MotionCameraLookDistance = 10f;

        /// <summary>
        /// The clown's draw gives up turning items down after this many draws; the game draws until one is kept.
        /// </summary>
        private const int MaximumClownDraws = 1000;

        public readonly MonsterScriptMachine Machine;
        public readonly DungeonEventWindow Window;

        /// <summary>
        /// The box whose event started the script (BtEventInfo.treasure_box).
        /// </summary>
        public DungeonTreasureBox Box;

        /// <summary>
        /// The external functions the script called that are not run here, by number.
        /// </summary>
        public readonly List<int> ListUnknownFunction;

        /// <summary>
        /// Whether the script moves the camera, and where it looks from and to.
        /// </summary>
        public bool HasCamera;
        public Vector3 CameraEye;
        public Vector3 CameraLookAt;

        /// <summary>
        /// The model standing for the player while the script plays it (_LOAD_CHARA(-1)), or null.
        /// </summary>
        public DungeonEventCharacter MainCharacter;

        /// <summary>
        /// BtActStatus.weapon_visible: whether the player's weapon is drawn, at the weapon frame of the player or of the model standing for
        /// them. _USER_WEAPON_DRAW sets it; the end of a script (BtSystemScriptAfter) shows it again.
        /// </summary>
        public bool IsWeaponShown;

        /// <summary>
        /// _SET_WIND: the program's wind in place of the map's, while its speed is above 0.
        /// </summary>
        public Vector3 WindDirection;
        public float WindVelocity;

        /// <summary>
        /// The event camera's roll (CCamera::SetRoll), from the camera keys of a motion (MOTION_KEY_CAMERA_ROLL, in the GameCamera frame's
        /// turn); it stays when the motion stops, until the script ends.
        /// </summary>
        public float CameraRoll;

        /// <summary>
        /// MGSetRenderInfo's scale this tick: a motion's field of view key (MGSetProjection(240 / tan(fov / 2))), else the script's
        /// _SET_PROJECTION when above 0, else the dungeon's 800 (movechara).
        /// </summary>
        public float ProjectionScale;

        private float ScriptProjection;

        /// <summary>
        /// The event battle the script runs (EB_*).
        /// </summary>
        public readonly DungeonEventBattle Battle;

        /// <summary>
        /// The script's sprites (_SP_*), which the screen draws while the script runs.
        /// </summary>
        public readonly DungeonEventSprite[] ArraySprite;

        /// <summary>
        /// _CLEAN_MONSTOR_SCRIPT_NO: the program the screen runs once every monster of the floor is gone, Toan alive and free; NoProgram for
        /// none. It stays set after the script ends, until it runs or the floor changes.
        /// </summary>
        public int ClearProgram;

        /// <summary>
        /// _SET_RETURN_CODE (EdEventInfo.return_code).
        /// </summary>
        public int ReturnCode;

        /// <summary>
        /// _ITEM_USE_WINDOW: the script waits for an item until the screen answers.
        /// </summary>
        public bool IsAskingItem;

        /// <summary>
        /// _GOTO_CHANGE_ESA: the item asked for is a bait, chosen on the fishing board, which refuses the others.
        /// </summary>
        public bool IsAskingBait;

        /// <summary>
        /// _GOTO_FP_CHANGE and _GOTO_FISH_RANKING: the board the script waits for.
        /// </summary>
        public FishingBoards AskedFishingBoard;

        /// <summary>
        /// The character with the rod that _LOAD_MAIN_CHARA put in the place of the town's; null for the town's own.
        /// </summary>
        public DungeonEventCharacter FishingCharacter;

        /// <summary>
        /// _ITEM_USE_WINDOW's item numbers after its answer (item_select_list, up to 16): an item of the list given to the script is used up
        /// when the script named any (item_select_filtered, the window's vanish), as EventItemSelectKey reads the first 13 down to the first
        /// number under ITEM_DUNGEON_START. Every dungeon script so far names none: any item is answered and kept.
        /// </summary>
        public readonly List<int> ListItemChoice;
        public bool IsItemChoiceFiltered;

        /// <summary>
        /// _OPEN_ESCAPE_WINDOW: the script waits for the floor exit window's answer until the screen gives it (BT_GAME_MODE_ESCAPE_MSG stops
        /// MoveChara, and the script with it).
        /// </summary>
        public bool IsAskingExit;

        /// <summary>
        /// _MAP_JUMP_BGM_STOP(0) and _MAP_JUMP_BGM_PLAY(0): the music goes on over the map jump the program asks for, and the floor it leads to does not
        /// start its own. Neither as a program starts.
        /// </summary>
        public bool IsJumpMusicKept;
        public bool IsFloorMusicHeld;

        /// <summary>
        /// _ALL_DRAW_FLAG(0): only the fade is drawn, as while the program changes the character played.
        /// </summary>
        public bool IsPictureHidden;

        /// <summary>
        /// _WORLD_MAP: the script waits for the place chosen on the world map (ED_MENU_WORLD_MAP).
        /// </summary>
        public bool IsAskingWorldMap;

        /// <summary>
        /// _NAME_REGISTRY: the script waits until the screen's name board names the character of this number.
        /// </summary>
        public bool IsAskingName;
        public int NamedCharacter;

        /// <summary>
        /// _SET_NPC_MOTION on the main character while no model stands for it: the player's motion, and the tick it was set on.
        /// </summary>
        public int PlayerMotion;
        public int PlayerMotionSerial;

        /// <summary>
        /// The player's motion stops at its last key (motion flag 2) instead of coming round again.
        /// </summary>
        public bool IsPlayerMotionHeld;

        /// <summary>
        /// The keys a tick the script gives the player's motion, or OwnMotionSpeed; whether the player's steps sound in the scene
        /// (_SET_NPC_FOOT_SOUND(2, -1)) and on which ground (_SET_NPC_FLOOR_ID).
        /// </summary>
        public float PlayerMotionSpeed;
        public bool IsPlayerFootSoundOn;
        public int PlayerFootSound;
        public const float OwnMotionSpeed = -1f;
        private const int FootSoundOnMode = 2;
        private const int GroundFootSoundMode = 1;

        /// <summary>
        /// The ground of GetGroundUnder has no polygon.
        /// </summary>
        public const int NoFootSound = -1;

        /// <summary>
        /// Where the script sends the player once it ends: _RUN_SCRIPT_NO(100) to the next floor, _MAP_JUMP out of the dungeon.
        /// </summary>
        public MapJumps MapJump;

        /// <summary>
        /// For MapJumps.Map: the map counted from 1, as the script gives it to _MAP_JUMP (MapJump takes one off), and the event the map runs
        /// once it is up, or NoMapEvent.
        /// </summary>
        public int MapJumpMap;
        public int MapJumpEvent;

        /// <summary>
        /// _SET_DUNGEON_FLOOR (BtSetMapJumpFloor): the floor, counted from 0, a jump to the dungeon's own map arrives on, or NoJumpFloor.
        /// </summary>
        public int MapJumpFloor;

        /// <summary>
        /// For MapJumps.Interior (_GOTO_INTERIOR): the interior and the plot of the house it is entered from; MapJumpEvent is its start event
        /// or NoMapEvent (128). For MapJumps.Outside (_GOTO_OUTSIDE): MapJumpEvent is the town's program to run back outside, -1 for none.
        /// </summary>
        public string MapJumpInterior;
        public int MapJumpEntrance;

        /// <summary>
        /// _GET_V_ARG's vectors, which the screen sets before it runs a door's program.
        /// </summary>
        public readonly Vector3[] ArrayVectorArgument;

        /// <summary>
        /// _SET_TALK_MES and _SET_TALK_SELECT_MES (EdEventInfo.talk_messages, talk_select_prompt and talk_select_message): the messages of the
        /// talk the villager program sets up, the menu's kind (NoTalkSelect for a lone message) and its question.
        /// </summary>
        public readonly List<int> ListTalkMessage;
        public int TalkSelectKind;
        public int TalkSelectMessage;

        /// <summary>
        /// _FADEOUT_TO_EVENT: the town's program to run after a fade once this one ends, or NoFadeOutEvent.
        /// </summary>
        public int FadeOutEvent;

        /// <summary>
        /// _DRAW_BACK (EdEventInfo.suppress_background): the map's models are not drawn and the screen is cleared with BackgroundColor when
        /// HasBackgroundColor (a colour of -1 keeps the map's own). Cleared as a program starts.
        /// </summary>
        public bool IsBackgroundHidden;
        public bool HasBackgroundColor;
        public Color BackgroundColor;

        /// <summary>
        /// _SET_LIGHT and _SET_AMBIENT (EdEventInfo.lighting_override): the lights the characters take while the program runs, starting from
        /// the map's own, as the scenes of the church before the Ice Queen dim them. HasLighting is cleared as a program starts.
        /// </summary>
        public bool HasLighting;
        public readonly DungeonLighting Lighting;

        /// <summary>
        /// _DRAW_SPRITE (SpriteTable.AddTable): the sheet parts drawn at their own size over the screen, such as the Ice Queen's name card,
        /// until _INIT_SPRITE clears them.
        /// </summary>
        public readonly List<DungeonEventSprite> ListTableSprite;

        /// <summary>
        /// SpriteTableBack (_DRAW_BG_SPRITE): the pictures drawn over the map and behind the characters, such as Brownboo's sky as the moon ship's
        /// light falls (e211_1).
        /// </summary>
        public readonly List<DungeonEventSprite> ListBackSprite;

        /// <summary>
        /// _RESET_CAMERA and _RESET_CAMERA_ANGLE: once the script ends (BtSystemScriptAfter) the camera turns to the player's facing plus
        /// CameraResetYaw (EdEventInfo.reset_camera_yaw): pi, behind the player, for _RESET_CAMERA, the script's angle for the other.
        /// </summary>
        public bool ResetsCamera;
        public float CameraResetYaw;

        /// <summary>
        /// Where the event that started the program is, and its turn about Y (BtEventInfo.position and direction): the box's, or the event
        /// place's the screen gives (SetEventPlace).
        /// </summary>
        public Vector3 EventPosition;
        public float EventTurn;

        /// <summary>
        /// The fade over the screen (EdFadeInOut): its colour and darkness, 0 to 128.
        /// </summary>
        public float FadeLevel;
        public Color FadeColor;

        /// <summary>
        /// _SCREEN_FILTER: a colour laid over the screen, its alpha on the PS2 scale.
        /// </summary>
        public bool HasScreenFilter;
        public int FilterRed;
        public int FilterGreen;
        public int FilterBlue;
        public int FilterAlpha;

        private readonly DungeonDefinition Dungeon;
        private const float NoWind = -1f;

        private readonly IDungeonEventHost Host;
        private readonly Random GameRandom;
        private readonly DungeonEventCharacter[] ArrayCharacter;

        /// <summary>
        /// npc_draw_before: the characters a town's program wants drawn before the shadows, which then fall on them; they cast none.
        /// </summary>
        private readonly bool[] ArrayDrawnBeforeShadows;

        /// <summary>
        /// EdEventInfo's npc_collision and player_collision (_NPC_COL): whether a character is kept on the ground, none as a program starts.
        /// </summary>
        private readonly bool[] ArrayKeptOnGround;
        private bool IsMainCharacterOnGround;

        /// <summary>
        /// npc_foot_sound and player_foot_sound (_SET_NPC_FOOT_SOUND): no steps (0), those of the ground (1, as a program starts) or those of the ground
        /// _SET_NPC_FLOOR_ID names (2).
        /// </summary>
        private readonly int[] ArrayFootSoundMode;
        private int MainFootSoundMode;

        private bool IsTownScript;
        private readonly DungeonActionSequence[] ArraySequence;
        private readonly int[] ArrayHandleCharacter;
        private readonly string[] ArrayHandleNode;
        private readonly string[] ArrayFileBuffer;

        private readonly string[] ArrayObjectName;

        /// <summary>
        /// The map character a handle names (_GET_NPC_OBJHDL), -1 for a handle on an object of the map.
        /// </summary>
        private readonly int[] ArrayObjectNpc;
        private readonly string[] ArrayHandleObjectName;

        /// <summary>
        /// The turn _SET_OBJ_ROT last gave each object of the map outside its parts, which _GET_OBJ_ROT reads back.
        /// </summary>
        private readonly Dictionary<string, Vector3> DicObjectRotation;

        /// <summary>
        /// The georama part (its plot) whose frame a handle took with _HOBJ_EDITPARTS, and where _SET_OBJ_POS left each handle's frames.
        /// </summary>
        private readonly int[] ArrayHandlePlot;

        /// <summary>
        /// The map's part a handle takes by number (_HOBJ_FIXPARTS, _HOBJ_INTERIORPARTS): its frame named by ArrayHandleObjectName, or with no
        /// name the whole part, as s16's past room and the Turtle that sinks.
        /// </summary>
        private readonly int[] ArrayHandlePart;
        private readonly Vector3[] ArrayHandleOffset;
        private readonly DungeonObjectAnimation[] ArrayObjectAnimation;
        private readonly int[] ArrayEventFlag;

        /// <summary>
        /// On a town map, its talk messages (the map's talk .mes: count, number and offset pairs, then the messages), which window 0 shows; null
        /// in a dungeon.
        /// </summary>
        private byte[] ArrayTalkMessage;
        private byte[] ArrayMapMessage;

        /// <summary>
        /// The pack and cfg of the main character a cfg loaded on -1 goes onto, on a town map; empty in a dungeon, where the player stands for it.
        /// </summary>
        private string MainCharacterBasePackPath;
        private string MainCharacterBaseConfigName;

        /// <summary>
        /// The texture animations of a town's main character, walking or in a program: Toan's eyes that blink. Null in a dungeon.
        /// </summary>
        private DungeonEventTextures PlayerTextures;
        private DungeonSounds Sounds;
        private bool IsStarted;

        /// <summary>
        /// The program cleared its scene (_FINISH): what follows is the game again.
        /// </summary>
        private bool IsSceneOver;
        private int ActionMode;
        private bool IsCharacterHelp;
        private int FadeDirection;
        private float FadeStep;

        /// <summary>
        /// EditInit's fade in, for the first program of a map: its color, and whether it still has to start.
        /// </summary>
        private const int ArrivalFadeTicks = 128;
        private Color ArrivalFadeColor;
        private bool IsArrivalFadePending;
        private bool IsFadeDone;
        private int LoadedMusic;

        /// <summary>
        /// The music _LOAD_BGM loaded last, which a walk on a map with no BGM_NO plays (SndBgmPlay(0) each walk tick: the Demon Shaft's outside).
        /// </summary>
        public int GetLoadedMusic()
        {
            return LoadedMusic;
        }
        private int PadDownBits;
        private int PadHeldBits;
        private float StickY;

        /// <summary>
        /// The buttons pressed as the next program starts, which its first slice reads (a town's ground program runs on the tick of the press).
        /// </summary>
        public int StartPadDownBits;
        private Vector3 WorldOrigin;
        private float WorldTurn;

        /// <summary>
        /// _SET_FOLLOW_CAMERA's orbit, kept for _ADD_CAMERA_ANGLE (CCameraFollow's next_angle): its centre, height, distance and angle.
        /// </summary>
        private bool HasFollowOrbit;
        private Vector3 FollowCenter;
        private float FollowHeight;
        private float FollowDistance;
        private float FollowAngle;

        /// <summary>
        /// _DRAW_SHADOW(0) (suppress_shadows): the map's shadows are left out until the program ends.
        /// </summary>
        public bool AreShadowsHidden;
        private string CurrentFolder;
        private int ActiveFileBuffer;
        private DungeonEventCharacter Scene;
        private bool IsSceneCameraSynced;

        /// <summary>
        /// _SYNC_CAMERA_REF_CHARA: the character the camera keeps looking at each tick, and the offset added to its place.
        /// </summary>
        private int CameraCharacter;
        private Vector3 CameraCharacterOffset;

        /// <summary>
        /// _SYNC_CAMERA_REF_OBJ and _SYNC_CAMERA_POS_OBJ: the handles whose place the camera looks at, plus the offset, and stands at each tick, or
        /// NoHandle.
        /// </summary>
        private int CameraReferenceHandle;
        private Vector3 CameraReferenceOffset;
        private int CameraPositionHandle;

        /// <summary>
        /// _SYNC_CHARA_CHARA on the main character (-1) with no model standing for it: the player hangs from the frame of this character, its
        /// place and turn counted from the frame, until _RELEASE_CHARA_CHARA.
        /// </summary>
        private DungeonEventCharacter PlayerParent;
        private string PlayerParentNode;
        private Vector3 PlayerLocalPosition;
        private Vector3 PlayerLocalRotation;
        private int BeeCharacter;
        private Vector3 CameraEyeTarget;
        private Vector3 CameraLookAtTarget;
        private float CameraSpeed;
        private int ItemAnswerSlot;

        /// <summary>
        /// The ticks a passed scene can take, far past the longest one's.
        /// </summary>
        private const int PassedSceneTicks = 60000;

        /// <summary>
        /// Each message window's look and place (EdEventInfo.messages, 8), the window _MES_MAKE last opened and its message.
        /// </summary>
        private DungeonMessageWindowSetting[] ArrayWindowSetting;
        private int OpenWindowNumber;
        private int OpenMessageNumber;

        /// <summary>
        /// _SET_MES_AUTOSET waits for the tick's camera: the bubble is then placed clear of two points of the screen, the first the speaker's,
        /// or of two characters.
        /// </summary>
        private bool IsBubbleUnplaced;
        private bool IsBubbleBetweenCharacters;
        private Point FirstBubblePoint;
        private Point SecondBubblePoint;
        private int FirstBubbleCharacter;
        private int SecondBubbleCharacter;
        private readonly MessageBubble Bubble;
        private int ExitAnswerSlot;
        private int WorldMapAnswerSlot;
        private DungeonBoxItem LoadedItem;
        private CharacterModel LoadedItemModel;
        private CharacterModel ItemModel;
        private int ItemHandle;
        private int ItemParentHandle;
        private DungeonEventCharacter ItemParent;
        private string ItemParentNode;
        private Vector3 ItemPosition;
        private Vector3 ItemRotation;
        private Vector3 ItemScale;

        public DungeonEventScript(MonsterScript Script, DungeonDefinition Dungeon, IDungeonEventHost Host, Random GameRandom)
        {
            this.Dungeon = Dungeon;
            this.Host = Host;
            Sounds = null;
            this.GameRandom = GameRandom;
            StartPadDownBits = 0;
            CameraCharacter = NoCameraCharacter;
            CameraCharacterOffset = Vector3.Zero;
            CameraReferenceHandle = NoHandle;
            CameraReferenceOffset = Vector3.Zero;
            CameraPositionHandle = NoHandle;
            PlayerParent = null;
            PlayerParentNode = string.Empty;
            PlayerLocalPosition = Vector3.Zero;
            PlayerLocalRotation = Vector3.Zero;
            PlayerMotionSpeed = OwnMotionSpeed;
            IsPlayerFootSoundOn = false;
            PlayerFootSound = 0;
            BeeCharacter = NoBeeCharacter;
            Machine = new MonsterScriptMachine(Script);
            Window = new DungeonEventWindow();
            ListItemChoice = new List<int>();
            ArrayWindowSetting = DungeonMessageWindowSetting.CreateDungeonWindows();
            Bubble = Host.GetEventBubble();
            OpenWindowNumber = DungeonMessageWindowSetting.EventWindow;
            OpenMessageNumber = -1;
            IsBubbleUnplaced = false;
            IsBubbleBetweenCharacters = false;
            FirstBubblePoint = Point.Zero;
            SecondBubblePoint = Point.Zero;
            FirstBubbleCharacter = 0;
            SecondBubbleCharacter = 0;
            ListUnknownFunction = new List<int>();
            ArrayCharacter = new DungeonEventCharacter[CharacterCount];
            ArrayDrawnBeforeShadows = new bool[CharacterCount];
            ArrayKeptOnGround = new bool[CharacterCount];
            ArrayFootSoundMode = new int[CharacterCount];
            MainFootSoundMode = GroundFootSoundMode;
            IsMainCharacterOnGround = false;
            IsTownScript = false;
            ArraySequence = new DungeonActionSequence[SequenceCount];
            for (int S = 0; S < SequenceCount; ++S)
            {
                ArraySequence[S] = new DungeonActionSequence();
            }

            ArrayHandleCharacter = new int[HandleCount];
            ArrayHandleNode = new string[HandleCount];
            ArrayFileBuffer = new string[2];
            ArrayObjectName = new string[ObjectHandleCount];
            ArrayObjectNpc = new int[ObjectHandleCount];
            ArrayHandleObjectName = new string[HandleCount];
            DicObjectRotation = new Dictionary<string, Vector3>();
            ArrayHandlePlot = new int[HandleCount];
            ArrayHandlePart = new int[HandleCount];
            ArrayHandleOffset = new Vector3[HandleCount];
            ArrayObjectAnimation = new DungeonObjectAnimation[ObjectAnimationCount];
            for (int O = 0; O < ObjectAnimationCount; ++O)
            {
                ArrayObjectAnimation[O] = new DungeonObjectAnimation();
            }

            ArrayEventFlag = new int[EventFlagCount];
            MapJumpInterior = string.Empty;
            MapJumpEntrance = 0;
            ArrayVectorArgument = new Vector3[VectorArgumentCount];
            ListTalkMessage = new List<int>();
            TalkSelectKind = NoTalkSelect;
            TalkSelectMessage = 0;
            FadeOutEvent = NoFadeOutEvent;
            ArrayTalkMessage = null;
            ArrayMapMessage = null;
            MainCharacterBasePackPath = string.Empty;
            FishingCharacter = null;
            IsAskingBait = false;
            AskedFishingBoard = FishingBoards.None;
            MainCharacterBaseConfigName = string.Empty;
            for (int H = 0; H < ObjectHandleCount; ++H)
            {
                ArrayObjectName[H] = string.Empty;
                ArrayObjectNpc[H] = NoMapNpc;
            }

            EventPosition = Vector3.Zero;
            EventTurn = 0f;
            ResetsCamera = false;
            Battle = new DungeonEventBattle();
            ArraySprite = new DungeonEventSprite[DungeonEventSprite.SpriteCount];
            for (int S = 0; S < DungeonEventSprite.SpriteCount; ++S)
            {
                ArraySprite[S] = new DungeonEventSprite();
            }

            ClearProgram = NoProgram;
            IsStarted = false;
            ActionMode = BoxActionMode;
            IsCharacterHelp = false;
            MapJump = MapJumps.None;
            MapJumpMap = 0;
            MapJumpEvent = NoMapEvent;
            MapJumpFloor = NoJumpFloor;
            Lighting = new DungeonLighting();
            ArraySavedLighting = new DungeonLighting[SavedLightingCount];
            ArrayHasSavedLighting = new bool[SavedLightingCount];
            for (int L = 0; L < SavedLightingCount; ++L)
            {
                ArraySavedLighting[L] = new DungeonLighting();
            }
            ListTableSprite = new List<DungeonEventSprite>();
            ListBackSprite = new List<DungeonEventSprite>();
            LoadedMusic = DungeonMusic.NoMusic;
            ArrivalFadeColor = Color.Black;
            IsArrivalFadePending = false;
            ClearFade();
            Initialize();
            WorldOrigin = Vector3.Zero;
            WorldTurn = 0f;
        }

        /// <summary>
        /// From the frame the program starts to the frame it ends.
        /// </summary>
        public bool IsRunning
        {
            get
            {
                return IsStarted && !Machine.IsEnd;
            }
        }

        /// <summary>
        /// The program holds while the player answers a window of the game: an item, the way out, a name or a fishing board.
        /// </summary>
        private bool IsAsking
        {
            get
            {
                return IsAskingItem || IsAskingExit || IsAskingWorldMap || IsAskingName || AskedFishingBoard != FishingBoards.None;
            }
        }

        /// <summary>
        /// The character _LOAD_CHARA loaded in that slot (NPCUnit, 0 to 5), or null.
        /// </summary>
        public DungeonEventCharacter GetLoadedCharacter(int Index)
        {
            return ArrayCharacter[Index];
        }

        public byte[] GetTalkMessages()
        {
            return ArrayTalkMessage;
        }

        /// <summary>
        /// The windows of the towns, kept between their maps, instead of the dungeon's.
        /// </summary>
        public void SetTownWindows(DungeonMessageWindowSetting[] ArrayTownWindowSetting)
        {
            ArrayWindowSetting = ArrayTownWindowSetting;
            IsTownScript = true;
        }

        /// <summary>
        /// Whether a town's program draws this character before the shadows (EdDrawCharacter); a dungeon draws them all after (MainDraw).
        /// </summary>
        public bool IsDrawnBeforeShadows(int Index)
        {
            return IsTownScript && ArrayDrawnBeforeShadows[Index];
        }

        /// <summary>
        /// A town map's talk messages (the whole .mes file), which _MES_MAKE on window 0 shows.
        /// </summary>
        public void SetTalkMessages(byte[] ArrayMessage)
        {
            ArrayTalkMessage = ArrayMessage;
        }

        /// <summary>
        /// A town map's own messages in the game's language (DungeonSceneMap.EventMessagePath), which its scenes show in place of the script's.
        /// </summary>
        public void SetMapMessages(byte[] ArrayMessage)
        {
            ArrayMapMessage = ArrayMessage;
        }

        /// <summary>
        /// A town map's main character (EdLoadMainChara), whose own motions a cfg loaded onto it keeps under its KEY_START.
        /// </summary>
        public void SetMainCharacterBase(string PackPath, string ConfigName, DungeonEventTextures PlayerTextures)
        {
            MainCharacterBasePackPath = PackPath;
            MainCharacterBaseConfigName = ConfigName;
            this.PlayerTextures = PlayerTextures;
        }

        public bool HasProgram(int Program)
        {
            return Machine.HasProgram(Program);
        }

        /// <summary>
        /// GAME_TASK_SCRIPT_START: the program starts for the box and runs to its first WAIT. False when it already ended.
        /// The script's sounds go to Toan's.
        /// </summary>
        public bool Start(int Program, DungeonTreasureBox EventBox, DungeonSounds PlayerSounds)
        {
            return Start(Program, EventBox, PlayerSounds, BoxActionMode, false);
        }

        /// <summary>
        /// The program starts from an event place (SearchDataSlotPos2, CheckCollisionDataHit) with its action mode, and for a hit place whether
        /// the character it waits for touched it (CHECK_CHR_HELP). The fade and the screen filter of the last script go (EdFadeInit).
        /// </summary>
        public bool Start(int Program, DungeonTreasureBox EventBox, DungeonSounds PlayerSounds, int NewActionMode, bool NewIsCharacterHelp)
        {
            PrepareStart(EventBox, PlayerSounds, NewActionMode, NewIsCharacterHelp);
            Machine.Run(Program, this, null);
            EndOnDoorReturn();
            UpdateCharacters();
            StepObjectAnimations();
            return IsRunning;
        }

        /// <summary>
        /// One of the script's own functions starts as a program would, named by its offset from the start of the code (as program 100 calls it
        /// while a floor starts). False when it already ended.
        /// </summary>
        public bool StartFunction(int CodeFunctionOffset, DungeonSounds PlayerSounds)
        {
            PrepareStart(null, PlayerSounds, BoxActionMode, false);
            Machine.RunFunction(CodeFunctionOffset, this, null);
            EndOnDoorReturn();
            UpdateCharacters();
            StepObjectAnimations();
            return IsRunning;
        }

        /// <summary>
        /// A start scene's function (DungeonStartScene) in the world coord of the stairs' frame, which program 100's walk in left (F_34d24's
        /// _SET_WORLD_COORD on in_2). Only a scene that follows the walk in takes cur_floor. False when it already ended.
        /// </summary>
        public bool StartSceneFunction(DungeonStartScene StartScene, Vector3 Origin, float Turn, DungeonSounds PlayerSounds)
        {
            PrepareStart(null, PlayerSounds, BoxActionMode, false);
            WorldOrigin = Origin;
            WorldTurn = Turn;
            if (StartScene.FollowsWalkIn)
            {
                Machine.RunFunction(StartScene.CodeFunctionOffset, StartScene.FloorNumber - 1, this, null);
            }
            else
            {
                Machine.RunFunction(StartScene.CodeFunctionOffset, this, null);
            }

            EndOnDoorReturn();
            UpdateCharacters();
            StepObjectAnimations();
            return IsRunning;
        }

        /// <summary>
        /// EdEventMode: a return code (_GOTO_INTERIOR, _GOTO_OUTSIDE, _MAP_JUMP) ends the event at the end of the tick that set it, the code after
        /// it left unrun, as Jack's house goes out after his greeting without Ruby instead of running on into the scene with her, and as the moon
        /// chamber (s24) leaves the loop its fight plays in.
        /// </summary>
        private void EndOnDoorReturn()
        {
            if (ReturnCode == InteriorReturnCode || ReturnCode == OutsideReturnCode || ReturnCode == MapJumpReturnCode
                || ReturnCode == FishingReturnCode)
            {
                IsStarted = false;
            }
        }

        private void PrepareStart(DungeonTreasureBox EventBox, DungeonSounds PlayerSounds, int NewActionMode, bool NewIsCharacterHelp)
        {
            ActionMode = NewActionMode;
            IsCharacterHelp = NewIsCharacterHelp;
            MapJump = MapJumps.None;
            MapJumpFloor = NoJumpFloor;
            IsBackgroundHidden = false;
            AreShadowsHidden = false;
            HasFollowOrbit = false;
            HasBackgroundColor = false;
            HasLighting = false;
            WindVelocity = NoWind;
            ListTableSprite.Clear();
            ListBackSprite.Clear();
            ResetsCamera = false;
            ClearFade();
            if (IsArrivalFadePending)
            {
                IsArrivalFadePending = false;
                StartFade(true, ArrivalFadeTicks, ArrivalFadeColor);
            }

            Battle.Exit();
            Box = EventBox;
            if (EventBox != null)
            {
                EventPosition = EventBox.EventPosition;
                EventTurn = 0f;
            }

            for (int H = 0; H < ObjectHandleCount; ++H)
            {
                ArrayObjectName[H] = string.Empty;
                ArrayObjectNpc[H] = NoMapNpc;
            }

            foreach (DungeonObjectAnimation ActiveAnimation in ArrayObjectAnimation)
            {
                ActiveAnimation.Clear();
            }

            Sounds = PlayerSounds;
            Initialize();
            // RunEvent: the world is at the origin when a program starts; _INITIALIZE and _FINISH keep it.
            WorldOrigin = Vector3.Zero;
            WorldTurn = 0f;
            PadDownBits = StartPadDownBits;
            StartPadDownBits = 0;
            PadHeldBits = 0;
            StickY = 0f;
            ReturnCode = 0;
            MapJumpInterior = string.Empty;
            MapJumpEntrance = 0;
            ListTalkMessage.Clear();
            TalkSelectKind = NoTalkSelect;
            TalkSelectMessage = 0;
            FadeOutEvent = NoFadeOutEvent;
            IsAskingItem = false;
            IsAskingBait = false;
            AskedFishingBoard = FishingBoards.None;
            IsAskingExit = false;
            IsAskingWorldMap = false;
            IsJumpMusicKept = false;
            IsFloorMusicHeld = false;
            IsPictureHidden = false;
            IsAskingName = false;
            PlayerMotion = 0;
            PlayerMotionSerial = 0;
            IsPlayerMotionHeld = false;
            PlayerMotionSpeed = OwnMotionSpeed;
            IsPlayerFootSoundOn = false;
            PlayerFootSound = 0;
            Window.Close();
            foreach (DungeonEventSprite ActiveSprite in ArraySprite)
            {
                ActiveSprite.Clear();
            }

            IsStarted = true;
        }

        /// <summary>
        /// Runs the program up to the end of what it shows (its _FINISH, its own end, or a question it asks) as a player pressing OK at once would (an
        /// item held up waits for the button held), for a scene the scene editor's file showed in its place: what the program does to the game is done, what it sounds is dropped.
        /// </summary>
        public void PassScene()
        {
            IsSceneOver = false;
            for (int T = 0; T < PassedSceneTicks && IsRunning && !IsSceneOver && !IsAsking; ++T)
            {
                int PassPadBits = 0;
                if (T % 2 == 0)
                {
                    PassPadBits = PadConfirm;
                }

                UpdateFade();
                Update(PassPadBits, PassPadBits, 0f);
                if (!IsSceneOver)
                {
                    Sounds.ClearRequests();
                }
            }
        }

        /// <summary>
        /// GAME_TASK_SCRIPT_RUN, once a tick, with the buttons pressed this tick, the buttons held and the left stick's height (up negative).
        /// </summary>
        public void Update(int NewPadDownBits, int NewPadHeldBits, float NewStickY)
        {
            if (!IsRunning || IsAsking)
            {
                return;
            }

            PadDownBits = NewPadDownBits;
            PadHeldBits = NewPadHeldBits;
            StickY = NewStickY;

            if (Scene != null)
            {
                Scene.SetMotion(0, false, false);
                Scene.Step();
                if (IsSceneCameraSynced)
                {
                    ReadSceneCamera();
                }
            }

            Machine.Resume(this, null);
            EndOnDoorReturn();
            StepObjectAnimations();
            if (Battle.MusicFadeFrames > 0)
            {
                Host.FadeOutMusic(Battle.MusicFadeFrames);
                Battle.MusicFadeFrames = 0;
            }

            if (!IsSceneCameraSynced && HasCamera)
            {
                CameraEye += (CameraEyeTarget - CameraEye) / CameraSpeed;
                CameraLookAt += (CameraLookAtTarget - CameraLookAt) / CameraSpeed;
                FollowCameraCharacter();
                FollowCameraHandles();
            }

            UpdateCharacters();
            ReadMotionCameras();
            UpdateMessage();
            foreach (DungeonEventSprite ActiveSprite in ArraySprite)
            {
                ActiveSprite.Drift();
            }

            if (!IsRunning)
            {
                Window.Close();
                Battle.Exit();
                ReleaseMainCharacter();
            }
        }

        /// <summary>
        /// The event place that starts the next program, and its turn about Y (SearchDataSlotPos2's slot_pos and slot_dir).
        /// </summary>
        public void SetEventPlace(Vector3 Position, float Turn)
        {
            EventPosition = Position;
            EventTurn = Turn;
        }

        /// <summary>
        /// ClearEventFlag, as a random floor is built: every event flag goes back to 0.
        /// </summary>
        public void ClearEventFlags()
        {
            for (int F = 0; F < EventFlagCount; ++F)
            {
                ArrayEventFlag[F] = 0;
            }
        }

        /// <summary>
        /// ObjAnimePlay for each object animation, after the script and the action sequences: the turn is set on the handle's map object,
        /// then the animation steps.
        /// </summary>
        private void StepObjectAnimations()
        {
            foreach (DungeonObjectAnimation ActiveAnimation in ArrayObjectAnimation)
            {
                if (!ActiveAnimation.IsActive)
                {
                    continue;
                }

                string ObjectName = ArrayHandleObjectName[ActiveAnimation.Handle];
                int PartIndex = ArrayHandlePart[ActiveAnimation.Handle];
                if (PartIndex != NoHandlePart)
                {
                    if (ActiveAnimation.Property == DungeonObjectAnimation.Properties.Rotation)
                    {
                        Host.SetMapPartRotation(PartIndex, ObjectName, ActiveAnimation.Current);
                    }
                    else if (ActiveAnimation.Property == DungeonObjectAnimation.Properties.Position)
                    {
                        Host.SetMapPartPosition(PartIndex, ObjectName, ActiveAnimation.Current);
                    }
                    else if (ActiveAnimation.Property == DungeonObjectAnimation.Properties.Scale)
                    {
                        Host.SetMapPartScale(PartIndex, ObjectName, ActiveAnimation.Current);
                    }
                }
                else if (ActiveAnimation.Property == DungeonObjectAnimation.Properties.Rotation && ObjectName.Length > 0)
                {
                    Host.SetObjectRotation(ObjectName, ActiveAnimation.Current);
                }
                else if (ActiveAnimation.Property == DungeonObjectAnimation.Properties.Rotation)
                {
                    // _HOBJ_CHARA: the handle is a frame of a character, such as the cart's wheels (tire01, tire02) in the tram tunnel.
                    DungeonEventCharacter TurnedCharacter = GetCharacter(ArrayHandleCharacter[ActiveAnimation.Handle]);
                    string NodeName = ArrayHandleNode[ActiveAnimation.Handle];
                    if (TurnedCharacter != null && NodeName.Length > 0)
                    {
                        TurnedCharacter.DicNodeTurn[NodeName] = ActiveAnimation.Current;
                    }
                }

                ActiveAnimation.Advance(GameRandom);
            }
        }

        /// <summary>
        /// Whether the item given to the window leaves the bag: the script named a list and the item is one of its first 13 numbers, read down
        /// to the first one under ITEM_DUNGEON_START.
        /// </summary>
        public bool IsItemUsedUp(Item GivenItem)
        {
            if (GivenItem == null || !IsItemChoiceFiltered)
            {
                return false;
            }

            return IsItemInChoice(ListItemChoice, GetItemNumber(GivenItem));
        }

        /// <summary>
        /// EventItemSelectKey's accepted test: Number is one of the list's first 13, read down to the first under ITEM_DUNGEON_START.
        /// </summary>
        public static bool IsItemInChoice(List<int> ListChoice, int Number)
        {
            for (int C = 0; C < ListChoice.Count && C < ItemChoiceCount && ListChoice[C] >= DungeonItemStart; ++C)
            {
                if (ListChoice[C] == Number)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// BtMiniItemSelect_Loop's end: the item window's answer (miniItemSelNo) goes into the script's variable, the item's game number among
        /// the dungeon's script items, -1 when none was given, and the script goes on.
        /// </summary>
        public void AnswerItem(Item GivenItem)
        {
            IsAskingItem = false;
            IsAskingBait = false;
            Machine.SetIntegerAt(ItemAnswerSlot, GetItemNumber(GivenItem));
        }

        /// <summary>
        /// The fishing board closed: the script goes on.
        /// </summary>
        public void EndFishingBoard()
        {
            AskedFishingBoard = FishingBoards.None;
        }

        /// <summary>
        /// The escape window's answer (DngEscapeMsgLoop's NextFloorAnswer or LeaveAnswer) goes into the script's variable, and the script goes on.
        /// </summary>
        public void AnswerExit(int Answer)
        {
            IsAskingExit = false;
            Machine.SetIntegerAt(ExitAnswerSlot, Answer);
        }

        /// <summary>
        /// The map chosen on the world map, counted from 1 as _MAP_JUMP counts them (MenuMapJumpMode + 1), or 0 for none, and the script goes on.
        /// </summary>
        public void AnswerWorldMap(int MapNumber)
        {
            IsAskingWorldMap = false;
            Machine.SetIntegerAt(WorldMapAnswerSlot, MapNumber);
        }

        /// <summary>
        /// The number the scripts know an item by: its script item's, or UnnamedItemNumber; CancelledItemNumber for none.
        /// </summary>
        public int GetItemNumber(Item GivenItem)
        {
            if (GivenItem == null)
            {
                return CancelledItemNumber;
            }

            foreach (DungeonScriptItem ActiveScriptItem in Dungeon.ListScriptItem)
            {
                if (ActiveScriptItem.Item.Kind == DungeonBoxItem.BoxItemKinds.Item && ActiveScriptItem.Item.Path == GivenItem.RelativePath)
                {
                    return ActiveScriptItem.Number;
                }
            }

            return UnnamedItemNumber;
        }

        /// <summary>
        /// The old number of a weapon among the dungeon's script items (TransWepNoNewToOld), or UnnamedWeaponNumber.
        /// </summary>
        public int GetOldWeaponNumber(string WeaponPath)
        {
            foreach (DungeonScriptItem ActiveScriptItem in Dungeon.ListScriptItem)
            {
                if (ActiveScriptItem.Item.Kind == DungeonBoxItem.BoxItemKinds.Weapon && ActiveScriptItem.Item.Path == WeaponPath)
                {
                    return GetOldWeaponNumber(ActiveScriptItem.Number);
                }
            }

            return UnnamedWeaponNumber;
        }

        /// <summary>
        /// TransWepNoNewToOld: a weapon's item number counted within its character's weapons, after the weapons of the characters before.
        /// </summary>
        /// <summary>
        /// TransWepNo: a script's item number below 81 is a weapon's old number (1 to 20 Toan's from 257, 21 Xiao's from 299, 33 Goro's from 314,
        /// 46 Ruby's from 331, 58 Ungaga's from 347, 70 Osmond's from 363); other numbers stay.
        /// </summary>
        public static int GetNewItemNumber(int ScriptNumber)
        {
            for (int C = ArrayWeaponFirstItem.Length - 1; C >= 0; --C)
            {
                if (ScriptNumber >= ArrayWeaponFirstOldNumber[C] && ScriptNumber < ArrayWeaponFirstOldNumber[C] + ArrayWeaponEndItem[C] - ArrayWeaponFirstItem[C]
                    && ScriptNumber < FirstNonWeaponNumber)
                {
                    return ScriptNumber - ArrayWeaponFirstOldNumber[C] + ArrayWeaponFirstItem[C];
                }
            }

            return ScriptNumber;
        }

        /// <summary>
        /// The script item a number names, an old weapon number made the weapon's own.
        /// </summary>
        private DungeonBoxItem GetScriptItem(int ScriptNumber)
        {
            DungeonBoxItem Found = Dungeon.GetScriptItem(ScriptNumber);
            if (Found == null)
            {
                Found = Dungeon.GetScriptItem(GetNewItemNumber(ScriptNumber));
            }

            return Found;
        }

        public static int GetOldWeaponNumber(int ItemNumber)
        {
            for (int C = 0; C < ArrayWeaponFirstItem.Length; ++C)
            {
                if (ItemNumber >= ArrayWeaponFirstItem[C] && ItemNumber < ArrayWeaponEndItem[C])
                {
                    return ItemNumber - ArrayWeaponFirstItem[C] + ArrayWeaponFirstOldNumber[C];
                }
            }

            return ItemNumber;
        }

        /// <summary>
        /// EdFadeInOut, once a tick whether a script runs or not: a fade out darkens to 128 and stays, a fade in lightens to 0 and ends.
        /// </summary>
        public void UpdateFade()
        {
            if (FadeDirection == 0)
            {
                return;
            }

            if (FadeDirection > 0)
            {
                FadeLevel -= FadeStep;
                if (FadeLevel <= 0f)
                {
                    FadeLevel = 0f;
                    FadeDirection = 0;
                    IsFadeDone = true;
                }

                return;
            }

            FadeLevel += FadeStep;
            if (FadeLevel >= FullFade)
            {
                FadeLevel = FullFade;
                IsFadeDone = true;
            }
        }

        /// <summary>
        /// EdFadeInit: no fade nor filter.
        /// </summary>
        public void ClearFade()
        {
            FadeLevel = 0f;
            FadeColor = Color.Black;
            FadeDirection = 0;
            FadeStep = 0f;
            IsFadeDone = false;
            HasScreenFilter = false;
        }

        /// <summary>
        /// The characters a town's program wants drawn before the shadows.
        /// </summary>
        public void DrawBeforeShadows(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (!IsRunning)
            {
                return;
            }

            for (int C = 0; C < CharacterCount; ++C)
            {
                if (ArrayCharacter[C] != null && IsDrawnBeforeShadows(C))
                {
                    ArrayCharacter[C].Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                }
            }
        }

        /// <summary>
        /// The script's characters, but those drawn before the shadows, and the item it shows.
        /// </summary>
        public void Draw(GraphicsDevice g, GameTime gameTime, AlphaTestEffect ModelEffect, Matrix View, Matrix Projection, DungeonLighting Lighting)
        {
            if (!IsRunning)
            {
                return;
            }

            for (int C = 0; C < CharacterCount; ++C)
            {
                if (ArrayCharacter[C] != null)
                {
                    ArrayCharacter[C].PrepareTextures(g);
                }

                if (ArrayCharacter[C] != null && !IsDrawnBeforeShadows(C))
                {
                    ArrayCharacter[C].Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
                }
            }

            if (MainCharacter != null)
            {
                MainCharacter.PrepareTextures(g);
                MainCharacter.Draw(g, gameTime, ModelEffect, View, Projection, Lighting);
            }

            if (BeeCharacter != NoBeeCharacter && ArrayCharacter[BeeCharacter] != null && ArrayCharacter[BeeCharacter].BeeSwarm != null
                && ArrayCharacter[BeeCharacter].IsDrawn)
            {
                DungeonEventCharacter SwarmCharacter = ArrayCharacter[BeeCharacter];
                SwarmCharacter.Pose();
                Host.DrawBeeSwarm(SwarmCharacter.BeeSwarm, SwarmCharacter.Model, SwarmCharacter.World);
            }

            if (ItemModel == null)
            {
                return;
            }

            Matrix ItemWorld = Matrix.CreateScale(ItemScale) * Matrix.CreateRotationX(ItemRotation.X) * Matrix.CreateRotationY(ItemRotation.Y)
                * Matrix.CreateRotationZ(ItemRotation.Z) * Matrix.CreateTranslation(ItemPosition);

            if (ItemParent != null && ItemParent.Model != null)
            {
                ItemParent.Pose();
                ItemWorld *= ItemParent.GetNodeWorld(ItemParentNode);
            }
            else if (ItemParentHandle != NoHandle && ArrayHandleCharacter[ItemParentHandle] >= 0)
            {
                DungeonEventCharacter ParentCharacter = ArrayCharacter[ArrayHandleCharacter[ItemParentHandle]];
                if (ParentCharacter != null && ParentCharacter.Model != null)
                {
                    ParentCharacter.Pose();
                    ItemWorld *= ParentCharacter.GetNodeWorld(ArrayHandleNode[ItemParentHandle]);
                }
            }

            ItemModel.Pose(0, 0f, false);
            ItemModel.SetLighting(Lighting, Lighting.Ambient, ItemWorld);
            ItemModel.Draw(g, gameTime, ModelEffect, View, Projection, ItemWorld, 1f);
            ItemModel.SetUnlit();
        }

        /// <summary>
        /// EXT: the event functions programs 15 and 16 call, by number.
        /// </summary>
        public void CallScriptFunction(MonsterScriptMachine CallingMachine, int Function, int FirstArgument, int ArgumentCount, MonsterScriptContext Context)
        {
            int A = FirstArgument;
            DungeonEventCharacter ActiveCharacter;
            DungeonMessageWindowSetting WindowSetting;
            DungeonActionSequence ActiveSequence;
            DungeonEventSprite ActiveSprite;
            DungeonBoxItem ScriptItem;
            int Index;

            switch (Function)
            {
                case 0: // _GET_PADON
                    CallingMachine.SetInteger(A, PadHeldBits);
                    break;

                case 1: // _GET_PADDOWN
                    CallingMachine.SetInteger(A, PadDownBits);
                    break;

                case 10: // _DRAW_EXCLAMATION_MARK: the "!" over the player, as a town's door program asks while he stands at it.
                    Host.ShowExclamationMark();
                    break;

                case 16: // _GET_OLD_MAPNO: the map the player came from, counted from 1.
                    CallingMachine.SetInteger(A, Host.GetOldMapNumber());
                    break;

                case 20: // _WORLD_MAP: the world map opens and the script waits for the place chosen on it.
                    WorldMapAnswerSlot = CallingMachine.GetReference(A);
                    IsAskingWorldMap = true;
                    break;

                case 256: // _CHECK_COMPLETE_PARTS: whether every element of the plot's part is set.
                    if (ArgumentCount >= 2)
                    {
                        CallingMachine.SetInteger(A + 1, GetGeoramaFlag(Host.GetGeorama() != null && Host.GetGeorama().CheckComplete(CallingMachine.GetInteger(A))));
                    }
                    break;

                case 257: // _GET_EDIT_PARTS_POS: where the plot's first copy stands, and with seven arguments how it is turned.
                    GeoramaPlacedPart FoundPart = null;
                    if (Host.GetGeorama() != null)
                    {
                        FoundPart = Host.GetGeorama().GetFirstPart(CallingMachine.GetInteger(A));
                    }

                    if (FoundPart != null && ArgumentCount >= 4)
                    {
                        SetVector(CallingMachine, A + 1, GetScriptPosition(FoundPart.Position));
                        if (ArgumentCount == 7)
                        {
                            SetVector(CallingMachine, A + 4, new Vector3(0f, GeoramaPlacedPart.GetTurnAngle(FoundPart.Turn) - WorldTurn, 0f));
                        }
                    }
                    break;

                case 259: // _SGET_CMP_EVENT: whether the plot's completion event ran.
                    CallingMachine.SetInteger(A + 1, GetGeoramaFlag(Host.GetGeorama() != null && Host.GetGeorama().GetCompletionEvent(CallingMachine.GetInteger(A))));
                    break;

                case 260: // _SSET_CMP_EVENT
                    if (Host.GetGeorama() != null)
                    {
                        Host.GetGeorama().SetCompletionEvent(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1) != 0);
                    }
                    break;

                case 264: // _SGET_REQUEST: the town's wishes met in hundredths (100 once all are), counted from 1, as Osmond asks of the Moon Factory.
                    CallingMachine.SetInteger(A + 1, Host.GetTownRequestPercent(CallingMachine.GetInteger(A)));
                    break;

                case 269: // _DELETE_ROBO_PARTS (EdDeleteE05RoboParts): the robot took off, the Moon Factory has found nothing and stands empty.
                    Host.DeleteRobotParts();
                    break;

                case 268: // _SCHECK_REQUEST: whether the plot's wish is met.
                    CallingMachine.SetInteger(A + 1, GetGeoramaFlag(Host.GetGeorama() != null && Host.GetGeorama().GetRequest(CallingMachine.GetInteger(A))));
                    break;

                case 719: // _SATRA_PARTS_GET: the town's (counted from 1) part of that plot.
                    Host.GiveTownAtla(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1));
                    break;

                case 720: // _SATRA_CHIP_GET: the town's (counted from 1) chip of that element.
                    Host.GiveTownAtla(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1) + DungeonAtla.FirstElement);
                    break;

                case 713: // _SSET_REQUEST_EVENT_FLAG: the town's reward ran (request_event_flag), counted from 1.
                    if (Host.GetGeorama() != null && Host.GetGeorama().Town.ScriptNumber == CallingMachine.GetInteger(A))
                    {
                        Host.GetGeorama().IsRequestEventSeen = CallingMachine.GetInteger(A + 1) != 0;
                    }
                    break;

                case 7: // _SET_WORLD_COORD: only the turn about Y counts.
                    WorldOrigin = GetVector(CallingMachine, A);
                    WorldTurn = 0f;
                    if (ArgumentCount >= 5)
                    {
                        WorldTurn = CallingMachine.GetFloat(A + 4);
                    }
                    break;

                case 8: // _INITIALIZE
                    Initialize();
                    break;

                case 38: // _CLEAR_VILLAGER_BUFF: the villager slots empty (none in a dungeon).
                    if (Host.GetVillagers() != null)
                    {
                        Host.GetVillagers().ClearSlots();
                    }
                    break;

                case 6: // _GOTO_INTERIOR: the plot of the house, the interior, then its start event; the screen goes in once the program ends.
                    MapJump = MapJumps.Interior;
                    MapJumpEntrance = CallingMachine.GetInteger(A);
                    MapJumpInterior = CallingMachine.GetString(A + 1);
                    MapJumpEvent = NoMapEvent;
                    if (ArgumentCount >= 3)
                    {
                        MapJumpEvent = CallingMachine.GetInteger(A + 2);
                    }

                    ReturnCode = InteriorReturnCode;
                    break;

                case 13: // _GOTO_OUTSIDE: back to the town, which runs the program given (-1 none).
                    MapJump = MapJumps.Outside;
                    MapJumpEvent = CallingMachine.GetInteger(A);
                    ReturnCode = OutsideReturnCode;
                    break;

                case 17: // _FADEOUT_TO_EVENT
                    FadeOutEvent = CallingMachine.GetInteger(A);
                    break;

                case 900: // _GET_V_ARG: a vector of the event's start, as many parts as asked.
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < VectorArgumentCount)
                    {
                        Vector3 Argument = ArrayVectorArgument[Index];
                        float[] ArrayPart = new float[] { Argument.X, Argument.Y, Argument.Z };
                        for (int P = 0; P < ArgumentCount - 1 && P < ArrayPart.Length; ++P)
                        {
                            CallingMachine.SetFloat(A + 1 + P, ArrayPart[P]);
                        }
                    }
                    break;

                case 263: // _CHECK_PLACE: 1 inside a house (EdInteriorFlag).
                    CallingMachine.SetInteger(A, GetGeoramaFlag(Host.IsInInterior()));
                    break;

                case 262: // _GET_CLOCK: the hour of the day.
                    CallingMachine.SetFloat(A, Host.GetClockHour());
                    break;

                case 258: // _GET_NOW_TIME: day 0, evening 1, night 2, morning 3.
                    CallingMachine.SetInteger(A, Host.GetTimePeriod());
                    break;

                case 266: // _SGET_DAY: the adventure's days, one more each morning.
                    CallingMachine.SetInteger(A, Host.GetDay());
                    break;

                case 705: // _SET_WORK_FLAG
                    Host.SetWorkFlag(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1));
                    break;

                case 706: // _GET_WORK_FLAG
                    CallingMachine.SetInteger(A + 1, Host.GetWorkFlag(CallingMachine.GetInteger(A)));
                    break;

                case 708: // _SGET_DUNGEON_STATUS: whether the dungeon was entered (QuestDungeon), then the deepest floor reached (floor_reached).
                    int EntryCount;
                    int DeepestFloor;
                    Host.GetDungeonStatus(CallingMachine.GetInteger(A), out EntryCount, out DeepestFloor);
                    CallingMachine.SetInteger(A + 1, EntryCount);
                    if (ArgumentCount >= 3)
                    {
                        CallingMachine.SetInteger(A + 2, DeepestFloor);
                    }
                    break;

                case 724: // _SITEM_CHECK_ALL (PlayerAllItemCheck): 1 when the item is in the bag or in the storage.
                    ScriptItem = GetScriptItem(CallingMachine.GetInteger(A));
                    CallingMachine.SetInteger(A + 1, GetGeoramaFlag(ScriptItem != null && Host.HasItemAnywhere(ScriptItem)));
                    break;

                case 265: // _SGET_ATRA_PARTS_NUM: how many plots of the town (counted from 1) have a part obtained.
                    CallingMachine.SetInteger(A + 1, Host.GetObtainedPlotCount(CallingMachine.GetInteger(A)));
                    break;

                case 715: // _SSKILL_GET: the character's skill (skill_owned), Toan's being the Windmill Slash's charge.
                    Host.GrantSkill(CallingMachine.GetInteger(A));
                    break;

                case 717: // _SADD_MAXITEM (EdAddMaxItem): the bag grows by so many cells, at most 100.
                    Host.AddPackCells(CallingMachine.GetInteger(A));
                    break;

                case 208: // _SKILL_GET_MES (TecGetMes): system message 50 with the technique's name.
                    Host.ShowSkillMessage(CallingMachine.GetInteger(A));
                    break;

                case 209: // _ADD_MAXITEM_MES (MaxUpMes): system message 51 with the size, the bag's own for a negative one.
                    Host.ShowPackSizeMessage(CallingMachine.GetInteger(A));
                    break;

                case 524: // _INIT_DRAW_DAY (EdInitDrawDay)
                    Host.ClearDayBanner();
                    break;

                case 525: // _DRAW_DAY (EdStartDrawDay): the "Day N / period" banner fades in, holds and fades out.
                    Host.StartDayBanner();
                    break;

                case 506: // _DRAW_SHADOW: 0 leaves the map's shadows out until the program ends.
                    AreShadowsHidden = CallingMachine.GetInteger(A) == 0;
                    break;

                case 418: // _ADD_CAMERA_ANGLE: the follow camera's orbit turns by so much.
                    AddFollowAngle(CallingMachine.GetFloat(A));
                    break;

                case 429: // _SET_CAMERA_ANGLE: the camera stays and looks along a yaw (and a pitch); one argument keeps the height it looks at.
                    SetCameraAngle(CallingMachine, A, ArgumentCount);
                    break;

                case 430: // _GET_CAMERA_ANGLE: the yaw (and pitch) the camera looks along.
                    Vector3 LookDirection = GetCameraLookAt() - GetCameraEye();
                    float HorizontalLength = (float)Math.Sqrt(LookDirection.X * LookDirection.X + LookDirection.Z * LookDirection.Z);
                    CallingMachine.SetFloat(A, MathHelper.WrapAngle((float)Math.Atan2(LookDirection.X, LookDirection.Z) - WorldTurn));
                    if (ArgumentCount > 1)
                    {
                        CallingMachine.SetFloat(A + 1, -(float)Math.Atan2(LookDirection.Y, HorizontalLength));
                    }
                    break;

                case 24: // _GOTO_FP_CHANGE: the fishing points' exchange opens and the script waits for it.
                    AskedFishingBoard = FishingBoards.Exchange;
                    break;

                case 26: // _GOTO_FISH_RANKING: the same with the records.
                    AskedFishingBoard = FishingBoards.Records;
                    break;

                case 25: // _GOTO_CHANGE_ESA: the bag's baits, whatever the script lists.
                    ItemAnswerSlot = CallingMachine.GetReference(A);
                    ListItemChoice.Clear();
                    foreach (FishingBait ActiveBait in FishingBait.ArrayBait)
                    {
                        ListItemChoice.Add(ActiveBait.ItemNumber);
                    }

                    IsItemChoiceFiltered = true;
                    IsAskingItem = true;
                    IsAskingBait = true;
                    break;

                case 994: // _SET_FISHING_ESA
                    Host.SetFishingBait(CallingMachine.GetInteger(A));
                    break;

                case 995: // _EXIT_FISHING
                    Host.EndFishing();
                    break;

                case 996: // _INIT_FISH
                    Host.PlaceFish(CallingMachine.GetFloat(A), CallingMachine.GetFloat(A + 1), CallingMachine.GetFloat(A + 2), CallingMachine.GetFloat(A + 3));
                    break;

                case 997: // _GOTO_FISHING: the program ends and the fishing goes on.
                    Host.StartFishing(FishingCharacter);
                    ReturnCode = FishingReturnCode;
                    break;

                case 998: // _LOAD_FISHING_DATA
                    Host.LoadFishingSpot(CallingMachine.GetInteger(A), CallingMachine.GetFloat(A + 1), CallingMachine.GetFloat(A + 2), CallingMachine.GetFloat(A + 3),
                        CallingMachine.GetFloat(A + 4), CallingMachine.GetFloat(A + 5), CallingMachine.GetFloat(A + 6));
                    break;

                case 999: // _LOAD_MAIN_CHARA: the town's character with a rod in its hands, or back as it was.
                    LoadTownCharacter(CallingMachine.GetString(A), CallingMachine.GetString(A + 1), CallingMachine.GetInteger(A + 2) != 0);
                    break;

                case 142: // _NPC_COL: the characters after the first argument stay on the ground (1) or where they are put (0).
                    for (int C = 1; C < ArgumentCount; ++C)
                    {
                        Index = CallingMachine.GetInteger(A + C);
                        if (Index == MainCharacterNumber)
                        {
                            IsMainCharacterOnGround = CallingMachine.GetInteger(A) != 0;
                        }
                        else if (Index >= 0 && Index < CharacterCount)
                        {
                            ArrayKeptOnGround[Index] = CallingMachine.GetInteger(A) != 0;
                        }
                    }
                    break;

                case 1072: // _ALL_DRAW_FLAG
                    IsPictureHidden = ArgumentCount == 1 && CallingMachine.GetInteger(A) == 0;
                    break;

                case 822: // _LOAD_VOICE_SET: every voice is at hand.
                case 826: // _SOUND_OFF_COUNT: the placed sounds are not held.
                    break;

                case 57: // _LOAD_VILLAGER: the hour's villagers are chosen, loaded and placed (EdSelectVillager, EdInitVilagerPosition).
                    Host.LoadVillagers();
                    break;

                case 58: // _CHECK_IN_VILLAGER: whether the villager is in its house now.
                    CallingMachine.SetInteger(A + 1, GetGeoramaFlag(Host.GetVillagers() != null && Host.GetGeorama() != null
                        && Host.GetVillagers().IsInside(CallingMachine.GetInteger(A), Host.GetGeorama())));
                    break;

                case 59: // _APPEAR_VILLAGER_ON
                    SetVillagerAppear(CallingMachine.GetInteger(A), GeoramaVillagers.AppearActions.On);
                    break;

                case 60: // _APPEAR_VILLAGER_OFF
                    SetVillagerAppear(CallingMachine.GetInteger(A), GeoramaVillagers.AppearActions.Off);
                    break;

                case 61: // _APPEAR_VILLAGER_OUT
                    SetVillagerAppear(CallingMachine.GetInteger(A), GeoramaVillagers.AppearActions.Out);
                    break;

                case 62: // _APPEAR_VILLAGER_IN
                    SetVillagerAppear(CallingMachine.GetInteger(A), GeoramaVillagers.AppearActions.In);
                    break;

                case 70: // _APPEAR_VILLAGER_MOVE
                    if (Host.GetVillagers() != null)
                    {
                        Host.GetVillagers().SetDestination(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1));
                    }
                    break;

                case 37: // _LOAD_IN_VILLAGER: the slot, the villager, its character, then where it stands and its turn in the world coord.
                case 71: // _LOAD_OUT_VILLAGER: the same, but it cannot be talked to.
                    Vector3 VillagerPosition = Vector3.Zero;
                    float VillagerTurn = 0f;
                    if (ArgumentCount > 3)
                    {
                        VillagerPosition = GetWorldPosition(GetVector(CallingMachine, A + 3));
                        VillagerTurn = CallingMachine.GetFloat(A + 6) + WorldTurn;
                    }

                    Host.LoadVillager(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1), CallingMachine.GetString(A + 2), VillagerPosition,
                        VillagerTurn, Function == 37);
                    break;

                case 132: // _GET_NPC_PARTS_NO: the plot of the villager's house.
                    if (ArgumentCount >= 2 && Host.GetVillagers() != null)
                    {
                        CallingMachine.SetInteger(A + 1, Host.GetVillagers().Town.GetVillagerHome(CallingMachine.GetInteger(A)).Plot);
                    }
                    break;

                case 134: // _SGET_NPC_TALK_MES: the villager's talk counter.
                    Index = CallingMachine.GetInteger(A);
                    if (ArgumentCount >= 2 && Host.GetGeorama() != null && Index >= 0 && Index < GeoramaGround.VillagerSaveCount)
                    {
                        CallingMachine.SetInteger(A + 1, Host.GetGeorama().ArrayVillagerTalk[Index]);
                    }
                    break;

                case 135: // _SSET_NPC_TALK_MES
                    Index = CallingMachine.GetInteger(A);
                    if (Host.GetGeorama() != null && Index >= 0 && Index < GeoramaGround.VillagerSaveCount)
                    {
                        Host.GetGeorama().ArrayVillagerTalk[Index] = CallingMachine.GetInteger(A + 1);
                    }
                    break;

                case 267: // _CHECK_VILLAGER: whether the villager's house stands with its element set.
                    CallingMachine.SetInteger(A + 1, GetGeoramaFlag(Host.GetVillagers() != null && Host.GetGeorama() != null
                        && Host.GetVillagers().CheckVillager(CallingMachine.GetInteger(A), Host.GetGeorama())));
                    break;

                case 384: // _GET_TALKNPC_INFO_ID: the number of the villager talked to.
                    if (ArgumentCount > 0)
                    {
                        CallingMachine.SetInteger(A, Host.GetTalkVillager());
                    }
                    break;

                case 387: // _SET_TALK_MES: up to sixteen messages of the talk window.
                    ListTalkMessage.Clear();
                    for (int M = 0; M < ArgumentCount && M < TalkMessageCount; ++M)
                    {
                        ListTalkMessage.Add(CallingMachine.GetInteger(A + M));
                    }
                    break;

                case 388: // _SET_TALK_SELECT_MES: the menu's kind, then its question.
                    TalkSelectKind = CallingMachine.GetInteger(A);
                    TalkSelectMessage = CallingMachine.GetInteger(A + 1);
                    break;

                case 39: // _CLEAR_EVENT_BUFF: the files are not held in buffers.
                case 40: // _CLEAR_EVENT_EXBUFF
                    break;

                case 32: // _SET_CURRENT_DIR
                    CurrentFolder = CallingMachine.GetString(A);
                    break;

                case 33: // _LOAD_CHR_FILE
                    ArrayFileBuffer[0] = CurrentFolder + CallingMachine.GetString(A);
                    ArrayFileBuffer[1] = string.Empty;
                    if (ArgumentCount >= 2)
                    {
                        ArrayFileBuffer[1] = CurrentFolder + CallingMachine.GetString(A + 1);
                    }
                    break;

                case 34: // _LOAD_SYNC: everything is loaded at once.
                    CallingMachine.SetInteger(A, 0);
                    break;

                case 4: // _GET_RANDOM: rand().
                    CallingMachine.SetInteger(A, GameRandom.Next(RandomLimit));
                    break;

                case 15: // _MAP_JUMP: the map counted from 1, then the event it runs; the screen goes there once the program ends.
                    MapJump = MapJumps.Map;
                    MapJumpMap = CallingMachine.GetInteger(A);
                    MapJumpEvent = NoMapEvent;
                    if (ArgumentCount >= 2)
                    {
                        MapJumpEvent = CallingMachine.GetInteger(A + 1);
                    }

                    ReturnCode = MapJumpReturnCode;
                    break;

                case 21: // _SET_DUNGEON_FLOOR: the floor, counted from 0, the next jump to the dungeon's map arrives on.
                    MapJumpFloor = CallingMachine.GetInteger(A);
                    break;

                case 23: // _MAP_JUMP_BGM_STOP: whether the music stops as the player leaves the map, as it does unless told.
                    IsJumpMusicKept = CallingMachine.GetInteger(A) == 0;
                    break;

                case 27: // _MAP_JUMP_BGM_PLAY: whether the dungeon arrived in starts its own music, as it does unless told.
                    IsFloorMusicHeld = CallingMachine.GetInteger(A) == 0;
                    break;

                case 527: // _MAP_TITLE_OFF (now_loading_off): there is no loading title.
                    break;

                case 149: // _SET_NPC_FOOT_SOUND: what the steps of the characters after the first argument sound like.
                    for (int C = 1; C < ArgumentCount; ++C)
                    {
                        Index = CallingMachine.GetInteger(A + C);
                        if (Index == MainCharacterNumber)
                        {
                            MainFootSoundMode = CallingMachine.GetInteger(A);
                            IsPlayerFootSoundOn |= MainFootSoundMode == FootSoundOnMode;
                        }
                        else if (Index >= 0 && Index < CharacterCount)
                        {
                            ArrayFootSoundMode[Index] = CallingMachine.GetInteger(A);
                        }
                    }
                    break;

                case 320: // _HOBJ_FIXPARTS: the handle takes a frame of a fixed part of the map (EdEventInfo.fixed_parts), or with no name the whole part.
                case 322: // _HOBJ_INTERIORPARTS: the same on the interior's parts (EdEventInfo.interior_parts), the map's parts there.
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < HandleCount)
                    {
                        ArrayHandleCharacter[Index] = NoCharacter;
                        ArrayHandlePart[Index] = CallingMachine.GetInteger(A + 1);
                        ArrayHandleNode[Index] = string.Empty;
                        ArrayHandleObjectName[Index] = CallingMachine.GetString(A + 2);
                        ArrayHandlePlot[Index] = NoHandlePlot;
                        ArrayHandleOffset[Index] = Vector3.Zero;
                    }
                    break;

                case 321: // _HOBJ_EDITPARTS: the handle takes a frame of the georama part of a plot (EdEventInfo.edit_parts, ObjParts by part number).
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < HandleCount)
                    {
                        ArrayHandleCharacter[Index] = NoCharacter;
                        ArrayHandlePart[Index] = NoHandlePart;
                        ArrayHandleNode[Index] = string.Empty;
                        ArrayHandleObjectName[Index] = CallingMachine.GetString(A + 2);
                        ArrayHandlePlot[Index] = CallingMachine.GetInteger(A + 1);
                        ArrayHandleOffset[Index] = Vector3.Zero;
                    }
                    break;

                case 417: // _SET_FOLLOW_CAMERA: the camera circles a character or a place at a height, a distance and an angle, at a speed.
                    SetFollowCamera(CallingMachine, A, ArgumentCount);
                    break;

                case 503: // _INIT_SPRITE: the sprite tables empty.
                    ListTableSprite.Clear();
                    ListBackSprite.Clear();
                    break;

                case 504: // _DRAW_SPRITE: a sheet's part at its own size at a place of the screen, until _INIT_SPRITE.
                    DungeonEventSprite TableSprite = new DungeonEventSprite();
                    TableSprite.IsEnabled = true;
                    TableSprite.Layer = 1;
                    TableSprite.X = CallingMachine.GetInteger(A);
                    TableSprite.Y = CallingMachine.GetInteger(A + 1);
                    TableSprite.SheetName = CallingMachine.GetString(A + 2);
                    TableSprite.SourceX = CallingMachine.GetInteger(A + 3);
                    TableSprite.SourceY = CallingMachine.GetInteger(A + 4);
                    TableSprite.SourceWidth = CallingMachine.GetInteger(A + 5);
                    TableSprite.SourceHeight = CallingMachine.GetInteger(A + 6);
                    TableSprite.SetTableSize();
                    ListTableSprite.Add(TableSprite);
                    break;

                case 516: // _DRAW_BG_SPRITE: the same behind the characters (SpriteTableBack), until _INIT_SPRITE.
                    DungeonEventSprite BackSprite = new DungeonEventSprite();
                    BackSprite.IsEnabled = true;
                    BackSprite.Layer = 1;
                    BackSprite.X = CallingMachine.GetInteger(A);
                    BackSprite.Y = CallingMachine.GetInteger(A + 1);
                    BackSprite.SheetName = CallingMachine.GetString(A + 2);
                    BackSprite.SourceX = CallingMachine.GetInteger(A + 3);
                    BackSprite.SourceY = CallingMachine.GetInteger(A + 4);
                    BackSprite.SourceWidth = CallingMachine.GetInteger(A + 5);
                    BackSprite.SourceHeight = CallingMachine.GetInteger(A + 6);
                    BackSprite.SetTableSize();
                    ListBackSprite.Add(BackSprite);
                    break;

                case 158: // _NPC_PLIGHT_INIT: the character's point lights go.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.ListPointLight.Clear();
                    }
                    break;

                case 159: // _SET_NPC_PLIGHT: a point light for the character: its place, its inner and outer ranges and its colour.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.ListPointLight.Add(new DungeonPointLight(GetWorldPosition(GetVector(CallingMachine, A + 1)),
                            CallingMachine.GetFloat(A + 4), CallingMachine.GetFloat(A + 5), GetVector(CallingMachine, A + 6)));
                    }
                    break;

                case 507: // _SET_CLIP_POINT: the point (in the event's coordinates) and the distance past which the georama's parts are not drawn.
                    if (Host.GetGeorama() != null)
                    {
                        Host.GetGeorama().ClipPoint = GetWorldPosition(GetVector(CallingMachine, A));
                        Host.GetGeorama().ClipDistance = CallingMachine.GetFloat(A + 3);
                    }
                    break;

                case 505: // _DRAW_BACK: 0 leaves the map out, then a grey or a colour to clear with (-1 keeping the map's); 1 draws it again.
                    SetDrawBack(CallingMachine, A, ArgumentCount);
                    break;

                case 511: // _SET_LIGHT: light 0 to 3 from a direction, normalized, then its colour.
                    Index = CallingMachine.GetInteger(A);
                    TakeLighting();
                    if (Index >= 0 && Index < DungeonLighting.LightCount)
                    {
                        Vector3 LightColor = Lighting.ArrayLightColor[Index];
                        if (ArgumentCount > 4)
                        {
                            LightColor = GetVector(CallingMachine, A + 4);
                        }

                        Lighting.SetLight(Index + 1, GetVector(CallingMachine, A + 1), LightColor);
                    }
                    break;

                case 513: // _SET_AMBIENT
                    TakeLighting();
                    Lighting.Ambient = GetVector(CallingMachine, A);
                    break;

                case 711: // _SSET_GAME_INT_FLAG: the game's story numbers, such as 0 at 300 once the Ice Queen is beaten.
                    Host.SetGameIntFlag(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1));
                    break;

                case 712: // _SGET_GAME_INT_FLAG
                    CallingMachine.SetInteger(A + 1, Host.GetGameIntFlag(CallingMachine.GetInteger(A)));
                    break;

                case 35: // _LOAD_CHARA: on the main character, a cfg of motions it plays.
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < CharacterCount)
                    {
                        // ReadInfo on the same CCharacter: a cfg of motions only (the King's Curse intro's e306c15a.cfg on the coffin) keeps the
                        // character's model and its earlier motions under the cfg's KEY_START.
                        DungeonEventCharacter PreviousCharacter = ArrayCharacter[Index];
                        DungeonEventCharacter LoadedCharacter = LoadCharacter(CallingMachine.GetString(A + 1));
                        if (LoadedCharacter != null && PreviousCharacter != null && LoadedCharacter.Definition.ModelName == LoadedCharacter.Definition.ConfigName)
                        {
                            LoadedCharacter.KeepMotionSets(PreviousCharacter);
                        }

                        RemoveCharacter(Index);
                        ArrayCharacter[Index] = LoadedCharacter;

                        // A georama's event characters are its villagers' own (EdEventInfo.npcs is EdVillager): the scene's character takes the
                        // place of the villager of its slot.
                        if (Host.GetVillagers() != null && Index < GeoramaVillagers.SlotCount)
                        {
                            Host.GetVillagers().ArraySlot[Index].Clear();
                        }
                    }
                    else if (Index == MainCharacterNumber)
                    {
                        LoadMainCharacter(CallingMachine.GetString(A + 1));
                    }
                    break;

                case 56: // _LOAD_SPRITE_TEXTURE: the screen loads the event battle's sheets with the battle, the sprites theirs by name.
                case 72: // _LOAD_BG_SPRITE_TEXTURE: the same.
                    break;

                case 204: // _SET_MES_FUKIDASHI: a speech bubble, or one of the plain looks.
                    WindowSetting = GetWindowSetting(CallingMachine.GetInteger(A));
                    WindowSetting.SetStyle(CallingMachine.GetInteger(A + 1));
                    ShowWindowSetting();
                    break;

                case 143: // _INIT_NPC_CLOTH: the character's cloths at rest.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.ClearCloths();
                    }
                    break;

                case 156: // _NPC_CLOTH_FLOOR: whether the character's cloths stop at the height it stands at.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.HasClothFloor = CallingMachine.GetInteger(A + 1) != 0;
                    }
                    break;

                case 1065: // _USER_WEAPON_DRAW: the player's weapon drawn or not, with exactly one argument.
                    if (ArgumentCount == 1)
                    {
                        IsWeaponShown = CallingMachine.GetInteger(A) != 0;
                    }
                    break;

                case 1063: // _SET_MOTION_OBJHDL: a map character's motion (by its number), its speed when above 0, then flags 1 stop, 2 hold, 4 restart.
                    float NpcMotionSpeed = DungeonEventCharacter.NoMotionSpeed;
                    int NpcMotionFlags = 0;
                    if (ArgumentCount > 2)
                    {
                        NpcMotionSpeed = (int)CallingMachine.GetFloat(A + 2);
                    }

                    if (ArgumentCount > 3)
                    {
                        NpcMotionFlags = CallingMachine.GetInteger(A + 3);
                    }

                    Host.SetMapNpcMotion(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1), NpcMotionSpeed, NpcMotionFlags);
                    break;

                case 1095: // _GET_MAP_CODE: the dungeon's number from 1 (cur_georama + 1).
                    CallingMachine.SetInteger(A, Host.GetDungeonNumber() + 1);
                    break;

                case 1094: // _SET_NPC_ON_OFF: whether a map character shows.
                    Host.SetMapNpcVisible(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1) != 0);
                    break;

                case 958: // _EB_FINISH_SOUND: whether the music fades before the end and the fanfare plays at it.
                    Battle.FadesMusic = CallingMachine.GetInteger(A) != 0;
                    Battle.PlaysFanfare = CallingMachine.GetInteger(A + 1) != 0;
                    break;

                case 152: // _SET_NPC_FLOOR_ID: the character's footstep sound (SetFootSoundID).
                    if (CallingMachine.GetInteger(A) == MainCharacterNumber)
                    {
                        PlayerFootSound = CallingMachine.GetInteger(A + 1);
                    }

                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.FootSound = CallingMachine.GetInteger(A + 1);
                    }
                    break;

                case 1077: // _INIT_BEE: the character's frames hidden and drawn as a swarm (InitBee, DrawBee).
                    BeeCharacter = NoBeeCharacter;
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < CharacterCount && ArrayCharacter[Index] != null && ArrayCharacter[Index].Model != null)
                    {
                        BeeCharacter = Index;
                        ArrayCharacter[Index].IsModelHidden = true;
                        ArrayCharacter[Index].BeeSwarm = new DungeonBeeSwarm(ArrayCharacter[Index].Model.NodeCount, GameRandom);
                    }
                    break;

                case 1078: // _END_BEE: the swarm is no longer drawn; the frames stay hidden.
                    BeeCharacter = NoBeeCharacter;
                    break;

                case 434: // _SYNC_CAMERA_REF_CHARA: the camera keeps looking at the character, plus the offset given with 4 arguments.
                    CameraCharacter = CallingMachine.GetInteger(A);
                    CameraCharacterOffset = Vector3.Zero;
                    if (ArgumentCount == 4)
                    {
                        CameraCharacterOffset = GetVector(CallingMachine, A + 1);
                    }
                    break;

                case 435: // _RELEASE_CAMERA_REF_CHARA: the camera stops following the character (sync_camera_ref_chara = nullptr).
                    CameraCharacter = NoCameraCharacter;
                    break;

                case 437: // _SYNC_CAMERA_REF_OBJ: the camera keeps looking at the handle's object, plus the offset given with 4 arguments.
                    CameraReferenceHandle = CallingMachine.GetInteger(A);
                    CameraReferenceOffset = Vector3.Zero;
                    if (ArgumentCount == 4)
                    {
                        CameraReferenceOffset = GetVector(CallingMachine, A + 1);
                    }
                    break;

                case 438: // _RELEASE_CAMERA_REF_OBJ
                    CameraReferenceHandle = NoHandle;
                    break;

                case 439: // _SYNC_CAMERA_POS_OBJ: the camera stands at the handle's object.
                    TakeCamera();
                    CameraPositionHandle = CallingMachine.GetInteger(A);
                    break;

                case 440: // _RELEASE_CAMERA_POS_OBJ
                    CameraPositionHandle = NoHandle;
                    break;

                case 153: // _NPC_POS_INIT: the characters go back to the world coord's origin, unturned, or to the frame they hang from.
                    for (int C = 0; C < ArgumentCount; ++C)
                    {
                        if (IsHanging(CallingMachine.GetInteger(A + C)))
                        {
                            SetCharacterPosition(CallingMachine.GetInteger(A + C), Vector3.Zero);
                            SetCharacterRotation(CallingMachine.GetInteger(A + C), Vector3.Zero);
                            continue;
                        }

                        SetCharacterPosition(CallingMachine.GetInteger(A + C), GetWorldPosition(Vector3.Zero));
                        SetCharacterRotation(CallingMachine.GetInteger(A + C), new Vector3(0f, WorldTurn, 0f));
                    }
                    break;

                case 144: // _NPC_DRAW_SHADOW: the first argument shows (1) or hides (0) the shadows of the characters after it, a negative number
                          // the town's main character's (player_shadow_draw).
                    for (int C = 1; C < ArgumentCount; ++C)
                    {
                        int ShadowCharacter = CallingMachine.GetInteger(A + C);
                        if (ShadowCharacter >= 0 && ShadowCharacter < CharacterCount && ArrayCharacter[ShadowCharacter] != null)
                        {
                            ArrayCharacter[ShadowCharacter].IsShadowDrawn = CallingMachine.GetInteger(A) != 0;
                        }
                        else if (ShadowCharacter < 0 && MainCharacter != null)
                        {
                            MainCharacter.IsShadowDrawn = CallingMachine.GetInteger(A) != 0;
                        }
                    }
                    break;

                case 140: // _NPC_DRAW: the first argument shows (1) or hides (0) the characters after it.
                case 150: // _NPC_STOP: the first argument stops (1) or starts (0) the motions of the characters after it.
                    bool IsSet = CallingMachine.GetInteger(A) != 0;
                    for (int C = 1; C < ArgumentCount; ++C)
                    {
                        ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A + C));
                        if (ActiveCharacter == null)
                        {
                            continue;
                        }

                        if (Function == 140)
                        {
                            ActiveCharacter.IsDrawn = IsSet;
                        }
                        else
                        {
                            ActiveCharacter.IsStopped = IsSet;
                        }
                    }
                    break;

                case 151: // _NPC_DRAW_BEFORE: the characters after the first argument are drawn before the shadows (1) or after them (0).
                    for (int C = 1; C < ArgumentCount; ++C)
                    {
                        Index = CallingMachine.GetInteger(A + C);
                        if (Index >= 0 && Index < CharacterCount)
                        {
                            ArrayDrawnBeforeShadows[Index] = CallingMachine.GetInteger(A) != 0;
                        }
                    }
                    break;

                case 41: // _LOAD_SCENE: there is one scene, whatever its number.
                    Scene = LoadCharacter(CallingMachine.GetString(A + 1));
                    break;

                case 42: // _SYNC_SCENE_CHARA: the character (-1 the main one) hangs from a frame of the scene (SetReference), its own place in it.
                    ActiveCharacter = GetSceneSyncCharacter(CallingMachine.GetInteger(A + 2));
                    if (ActiveCharacter != null && Scene != null && ActiveCharacter != Scene)
                    {
                        ActiveCharacter.Parent = Scene;
                        ActiveCharacter.ParentNode = CallingMachine.GetString(A + 1);
                    }
                    break;

                case 45: // _RELEASE_SCENE_CHARA: the character stands on its own again (DeleteReference).
                    ActiveCharacter = GetSceneSyncCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.Parent = null;
                    }
                    break;

                case 43: // _SYNC_SCENE_CAMERA
                    IsSceneCameraSynced = Scene != null && Scene.Model != null && Scene.Model.HasNode(SceneCameraFrameName);
                    if (IsSceneCameraSynced)
                    {
                        ReadSceneCamera();
                        HasCamera = true;
                    }
                    break;

                case 44: // _ACTIVE_FILE_BUFFER
                    ActiveFileBuffer = MathHelper.Clamp(CallingMachine.GetInteger(A), 0, ArrayFileBuffer.Length - 1);
                    break;

                case 46: // _RELEASE_SCENE_CAMERA: the camera keeps its last place.
                    IsSceneCameraSynced = false;
                    CameraEyeTarget = CameraEye;
                    CameraLookAtTarget = CameraLookAt;
                    break;

                case 49: // _LOAD_ITEM_FILE
                    LoadedItem = Dungeon.GetScriptItem(CallingMachine.GetInteger(A));
                    LoadedItemModel = null;
                    if (LoadedItem != null)
                    {
                        LoadedItemModel = Host.GetItemModel(LoadedItem);
                    }
                    break;

                case 50: // _LOAD_ITEM
                    ItemModel = LoadedItemModel;
                    ItemPosition = Vector3.Zero;
                    ItemRotation = Vector3.Zero;
                    ItemScale = Vector3.One;
                    ItemParentHandle = NoHandle;
                    ItemParent = null;
                    break;

                case 51: // _SYNC_CHARA_ITEM: the item hangs from a frame of the character (the character itself for none).
                    ItemParent = GetCharacter(CallingMachine.GetInteger(A));
                    ItemParentNode = CallingMachine.GetString(A + 1);
                    break;

                case 53: // _DELETE_ITEM
                    ItemModel = null;
                    ItemParent = null;
                    break;

                case 54: // _SYNC_CHARA_CHARA: the third character hangs from a frame of the first.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A + 2));
                    if (ActiveCharacter == null && CallingMachine.GetInteger(A + 2) == MainCharacterNumber)
                    {
                        PlayerParent = GetCharacter(CallingMachine.GetInteger(A));
                        PlayerParentNode = CallingMachine.GetString(A + 1);
                        PlayerLocalPosition = Host.GetPlayerPosition();
                        PlayerLocalRotation = new Vector3(0f, Host.GetPlayerFacing(), 0f);
                    }
                    else if (ActiveCharacter != null && ActiveCharacter != GetCharacter(CallingMachine.GetInteger(A)))
                    {
                        ActiveCharacter.Parent = GetCharacter(CallingMachine.GetInteger(A));
                        ActiveCharacter.ParentNode = CallingMachine.GetString(A + 1);
                    }
                    break;

                case 55: // _RELEASE_CHARA_CHARA
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        ActiveCharacter.Parent = null;
                    }
                    else if (CallingMachine.GetInteger(A) == MainCharacterNumber)
                    {
                        ReleasePlayer();
                    }
                    break;

                case 47: // _DELETE_CHARA
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < CharacterCount)
                    {
                        RemoveCharacter(Index);
                    }
                    break;

                case 48: // _INIT_CHARA: each character named starts over, as the Mayor's before he is loaded.
                    for (int C = 0; C < ArgumentCount; ++C)
                    {
                        Index = CallingMachine.GetInteger(A + C);
                        if (Index >= 0 && Index < CharacterCount)
                        {
                            RemoveCharacter(Index);
                        }
                    }
                    break;

                case 147: // _SET_NPC_SCALE: one scale for the three axes, or each its own.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        float ScaleX = CallingMachine.GetFloat(A + 1);
                        ActiveCharacter.Scale = new Vector3(ScaleX, ScaleX, ScaleX);
                        if (ArgumentCount > 2)
                        {
                            ActiveCharacter.Scale = new Vector3(ScaleX, CallingMachine.GetFloat(A + 2), CallingMachine.GetFloat(A + 3));
                        }
                    }
                    break;

                case 146: // _SET_NPC_AMBIENT: none, one grey, or red, green and blue, then the alpha.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        SetAmbient(ActiveCharacter, CallingMachine, A, ArgumentCount);
                    }
                    break;

                case 131: // _GET_NPC_POS
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    Vector3 CharacterPosition = Host.GetPlayerPosition();
                    if (ActiveCharacter != null)
                    {
                        CharacterPosition = ActiveCharacter.Position;
                    }
                    else if (CallingMachine.GetInteger(A) != MainCharacterNumber)
                    {
                        break;
                    }

                    SetVector(CallingMachine, A + 1, GetScriptPosition(CharacterPosition));
                    break;

                case 139: // _GET_NPC_ROT
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    Vector3 CharacterRotation = new Vector3(0f, Host.GetPlayerFacing(), 0f);
                    if (ActiveCharacter != null)
                    {
                        CharacterRotation = ActiveCharacter.Rotation;
                    }
                    else if (CallingMachine.GetInteger(A) != MainCharacterNumber)
                    {
                        break;
                    }

                    SetVector(CallingMachine, A + 1, CharacterRotation - new Vector3(0f, WorldTurn, 0f));
                    break;

                case 66: // _TURN_CHARA: the main character turns toward the place by the step.
                    TurnMainCharacter(GetWorldPosition(GetVector(CallingMachine, A)), CallingMachine.GetFloat(A + 3));
                    break;

                case 136: // _TURN_NPC: an event character (-1 the main one) turns toward the place by the step (turn_chara).
                    Index = CallingMachine.GetInteger(A);
                    if (Index == -1)
                    {
                        TurnMainCharacter(GetWorldPosition(GetVector(CallingMachine, A + 1)), CallingMachine.GetFloat(A + 4));
                    }
                    else
                    {
                        ActiveCharacter = GetCharacter(Index);
                        if (ActiveCharacter != null)
                        {
                            Vector3 TurnDirection = GetWorldPosition(GetVector(CallingMachine, A + 1)) - ActiveCharacter.Position;
                            ActiveCharacter.Rotation.Y = DungeonActionSequence.StepAngle(ActiveCharacter.Rotation.Y,
                                (float)Math.Atan2(TurnDirection.X, TurnDirection.Z), CallingMachine.GetFloat(A + 4));
                        }
                    }
                    break;

                case 154: // _SET_NPC_BODY_SIZE: in a town or house the villager slot's width (its talk reach and wall), as the seated King's.
                    if (ArgumentCount > 1)
                    {
                        Host.SetVillagerBodyWidth(CallingMachine.GetInteger(A), CallingMachine.GetFloat(A + 1));
                    }
                    break;

                case 335: // _SET_OBJ_FOG: the handle's character in the map's fog (the Turtle's ride, s29), where every event character already is.
                    break;

                case 814: // _GET_OUT_BGM_NO: the music to play again outside (EdBeforeInBgmNo, the town's as the door opened).
                    CallingMachine.SetInteger(A, Host.GetOutsideMusic());
                    break;

                case 3: // _SET_RETURN_CODE
                    ReturnCode = CallingMachine.GetInteger(A);
                    break;

                case 14: // _FINISH (EdEventAllClear)
                    Initialize();
                    StopPlayerTextures();
                    IsSceneOver = true;
                    break;

                case 12: // _SKIP: the scenes are not skipped.
                case 36: // _LOAD_CHARA_TEXTURE: the models carry their textures.
                case 810: // _LOAD_SPECIAL_SE: every special sound is at hand.
                    break;

                case 160: // _NPC_CLOTH_STEP: so many ticks of the character's cloths at once.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        for (int C = CallingMachine.GetInteger(A + 1); C > 0; --C)
                        {
                            ActiveCharacter.StepCloths(Host.GetClothWind());
                        }
                    }
                    break;

                case 422: // _SET_CAMERA_POS
                    TakeCamera();
                    CameraEyeTarget = GetWorldPosition(GetVector(CallingMachine, A));
                    break;

                case 424: // _SET_CAMERA_REF
                    TakeCamera();
                    CameraLookAtTarget = GetWorldPosition(GetVector(CallingMachine, A));
                    break;

                case 423: // _GET_CAMERA_POS
                    SetVector(CallingMachine, A, GetScriptPosition(GetCameraEye()));
                    break;

                case 425: // _GET_CAMERA_REF
                    SetVector(CallingMachine, A, GetScriptPosition(GetCameraLookAt()));
                    break;

                case 426: // _SET_CAMERA_SPEED: the camera moves a speedth of the way a frame, at once for 1 or less.
                    CameraSpeed = Math.Max(CallingMachine.GetInteger(A), 1);
                    break;

                case 428: // _ITEM_GET_CAMERA
                    SetItemCamera(CallingMachine.GetFloat(A));
                    break;

                case 716: // _SGET_EQUIP_WEAPON: the old number of the character's weapon.
                    CallingMachine.SetInteger(A + 1, GetOldWeaponNumber(Host.GetEquippedWeaponPath(CallingMachine.GetInteger(A))));
                    break;

                case 808: // _STOP_SE
                    Sounds.Stop(CallingMachine.GetInteger(A), 0);
                    break;

                case 811: // _PLAY_SPECIAL_SE
                    Sounds.PlaySpecial(CallingMachine.GetInteger(A));
                    break;

                case 818: // _BGM_FADE_OUT: the music fades to silence over the frames (SndBgmFadeOut).
                    Host.FadeOutMusic(CallingMachine.GetInteger(A));
                    break;

                case 815: // _DELETE_BGM
                    Host.PlayMusic(DungeonMusic.NoMusic);
                    break;

                case 816: // _LOAD_SOUND_SET
                    Host.SetSoundSet(CallingMachine.GetInteger(A));
                    break;

                case 11: // _GOTO_USE_ITEM: a town's item window (ED_MENU_USE_ITEM), answered as _ITEM_USE_WINDOW's.
                case 1021: // _ITEM_USE_WINDOW: the script waits for the item window's answer.
                    ItemAnswerSlot = CallingMachine.GetReference(A);
                    ListItemChoice.Clear();
                    for (int C = 1; C < Math.Min(ArgumentCount, MaximumItemChoiceArguments); ++C)
                    {
                        ListItemChoice.Add(CallingMachine.GetInteger(A + C));
                    }

                    IsItemChoiceFiltered = ArgumentCount > 1;
                    IsAskingItem = true;
                    break;

                case 1067: // _SET_MAIN_CHR2: the character the player plays from now on.
                    Host.SelectCharacter(CallingMachine.GetInteger(A));
                    break;

                case 73: // _SET_SCENE_POS
                    if (Scene != null)
                    {
                        Scene.Position = GetWorldPosition(GetVector(CallingMachine, A + 1));
                    }
                    break;

                case 75: // _SET_SCENE_ROT
                    if (Scene != null)
                    {
                        Scene.Rotation = GetVector(CallingMachine, A + 1) + new Vector3(0f, WorldTurn, 0f);
                    }
                    break;

                case 133: // _SET_NPC_MOTION: on the main character with no model standing for it, the player's motion.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter == null && CallingMachine.GetInteger(A) == MainCharacterNumber)
                    {
                        int PlayerMotionFlags = 0;
                        if (ArgumentCount >= 4)
                        {
                            PlayerMotionFlags = CallingMachine.GetInteger(A + 3);
                        }

                        // The motion already playing goes on, unless flag 4 starts it again.
                        if (PlayerMotion != CallingMachine.GetInteger(A + 1) || (PlayerMotionFlags & 4) != 0)
                        {
                            ++PlayerMotionSerial;
                        }

                        PlayerMotion = CallingMachine.GetInteger(A + 1);
                        IsPlayerMotionHeld = (PlayerMotionFlags & 2) != 0;
                        PlayerMotionSpeed = OwnMotionSpeed;
                        if (ArgumentCount >= 3)
                        {
                            PlayerMotionSpeed = CallingMachine.GetFloat(A + 2);
                        }
                    }
                    else if (ActiveCharacter != null)
                    {
                        bool Restarts = ArgumentCount >= 4 && (CallingMachine.GetInteger(A + 3) & 4) != 0;
                        ActiveCharacter.SetMotion(CallingMachine.GetInteger(A + 1), false, Restarts);
                        ActiveCharacter.MotionSpeed = DungeonEventCharacter.NoMotionSpeed;
                        if (ArgumentCount >= 3)
                        {
                            ActiveCharacter.MotionSpeed = CallingMachine.GetFloat(A + 2);
                        }
                    }
                    break;

                case 145: // _SET_NPC_ANIME: a texture animation shown, or hidden with a third argument of 0; -1 hidden clears them all first.
                    ActiveCharacter = GetCharacter(CallingMachine.GetInteger(A));
                    if (ActiveCharacter != null)
                    {
                        int Animation = CallingMachine.GetInteger(A + 1);
                        bool IsEnabled = ArgumentCount != 3 || CallingMachine.GetInteger(A + 2) != 0;
                        if (Animation == -1 && !IsEnabled)
                        {
                            ActiveCharacter.ClearTextureAnimations();
                        }

                        ActiveCharacter.SetTextureAnimation(Animation, IsEnabled);
                    }
                    break;

                case 431: // _SET_CAMERA_ROTATE: the camera goes about its point of view to the yaw, as far across the ground, at its height.
                    TakeCamera();
                    Vector3 RotatedEye = CameraEye;
                    Vector3 Across = CameraLookAt - CameraEye;
                    Across.Y = 0f;
                    float CameraYaw = DungeonActionSequence.WrapAngle(CallingMachine.GetFloat(A)) + WorldTurn;
                    Vector3 Offset = Vector3.Transform(new Vector3(0f, 0f, Across.Length()), Matrix.CreateRotationY(CameraYaw));
                    RotatedEye.X = CameraLookAt.X + Offset.X;
                    RotatedEye.Z = CameraLookAt.Z + Offset.Z;
                    CameraEyeTarget = RotatedEye;
                    break;

                case 432: // _GET_CAMERA_ROTATE: the yaw from the point of view to the camera.
                    Vector3 Behind = GetCameraEye() - GetCameraLookAt();
                    CallingMachine.SetFloat(A, (float)Math.Atan2(Behind.X, Behind.Z) - WorldTurn);
                    break;

                case 518: // _SP_INIT: one sprite, or every one for a negative number.
                    Index = CallingMachine.GetInteger(A);
                    if (Index < 0)
                    {
                        foreach (DungeonEventSprite ClearedSprite in ArraySprite)
                        {
                            ClearedSprite.Clear();
                        }
                    }
                    else if (Index < DungeonEventSprite.SpriteCount)
                    {
                        ArraySprite[Index].Clear();
                    }
                    break;

                case 519: // _SP_SET_TEX: the sheet's part, then whether it is filtered.
                    ActiveSprite = GetSprite(CallingMachine.GetInteger(A));
                    if (ActiveSprite != null)
                    {
                        ActiveSprite.IsEnabled = true;
                        ActiveSprite.SheetName = CallingMachine.GetString(A + 1);
                        ActiveSprite.SourceX = CallingMachine.GetInteger(A + 2);
                        ActiveSprite.SourceY = CallingMachine.GetInteger(A + 3);
                        ActiveSprite.SourceWidth = CallingMachine.GetInteger(A + 4);
                        ActiveSprite.SourceHeight = CallingMachine.GetInteger(A + 5);
                        if (ArgumentCount > 6)
                        {
                            ActiveSprite.IsBilinear = CallingMachine.GetInteger(A + 6) != 0;
                        }
                    }
                    break;

                case 520: // _SP_SET_POS: the place, then a width and a height for a stretched sprite.
                    ActiveSprite = GetSprite(CallingMachine.GetInteger(A));
                    if (ActiveSprite != null)
                    {
                        ActiveSprite.X = CallingMachine.GetInteger(A + 1);
                        ActiveSprite.Y = CallingMachine.GetInteger(A + 2);
                        ActiveSprite.Width = DungeonEventSprite.OwnSize;
                        ActiveSprite.Height = DungeonEventSprite.OwnSize;
                        if (ArgumentCount > 3)
                        {
                            ActiveSprite.Width = CallingMachine.GetInteger(A + 3);
                        }

                        if (ArgumentCount > 4)
                        {
                            ActiveSprite.Height = CallingMachine.GetInteger(A + 4);
                        }
                    }
                    break;

                case 521: // _SP_SET_RGBA: red, green, blue, then the alpha, 128 when left out (the Dark Genie's name card fades in by it).
                    ActiveSprite = GetSprite(CallingMachine.GetInteger(A));
                    if (ActiveSprite != null)
                    {
                        ActiveSprite.Red = CallingMachine.GetInteger(A + 1);
                        ActiveSprite.Green = CallingMachine.GetInteger(A + 2);
                        ActiveSprite.Blue = CallingMachine.GetInteger(A + 3);
                        ActiveSprite.Alpha = DungeonEventSprite.NeutralColor;
                        if (ArgumentCount > 4)
                        {
                            ActiveSprite.Alpha = CallingMachine.GetInteger(A + 4);
                        }
                    }
                    break;

                case 526: // _SP_SET_MOVE: the sprite drifts this far each drawn frame (the ending's staff roll).
                    ActiveSprite = GetSprite(CallingMachine.GetInteger(A));
                    if (ActiveSprite != null)
                    {
                        ActiveSprite.MoveX = CallingMachine.GetFloat(A + 1);
                        ActiveSprite.MoveY = CallingMachine.GetFloat(A + 2);
                    }
                    break;

                case 74: // _LOAD_TEXTURE: the pack's pictures as sprite sheets; Bright Sky's sprites take theirs by name from the interface pictures.
                    break;

                case 529: // _SET_WIND: the wind's way and speed.
                    WindDirection = GetVector(CallingMachine, A);
                    WindVelocity = CallingMachine.GetFloat(A + 3);
                    break;

                case 515: // _LOAD_LIGHT: -1, the event's light from the map's lights; 0 or 1, the set _SAVE_LIGHT kept there.
                    Index = CallingMachine.GetInteger(A);
                    if (Index < 0)
                    {
                        Lighting.CopyFrom(Host.GetLighting());
                        HasLighting = true;
                    }
                    else if (Index < SavedLightingCount && ArrayHasSavedLighting[Index])
                    {
                        Lighting.CopyFrom(ArraySavedLighting[Index]);
                        HasLighting = true;
                    }
                    break;

                case 514: // _SAVE_LIGHT: the event's light direction, colour and ambient kept in set 0 or 1 (Goro's house, s01).
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < SavedLightingCount)
                    {
                        if (HasLighting)
                        {
                            ArraySavedLighting[Index].CopyFrom(Lighting);
                        }
                        else
                        {
                            ArraySavedLighting[Index].CopyFrom(Host.GetLighting());
                        }

                        ArrayHasSavedLighting[Index] = true;
                    }
                    break;

                case 804: // _SET_BGM_VOL (SndSetBgmVol): the music's volume out of 127; nothing without music.
                    Host.SetMusicVolume(CallingMachine.GetInteger(A) / (float)FullMusicVolume);
                    break;

                case 508: // _DRAW_EDIT_WATER: 0 dries the georama's rivers (no water cells, ripples nor river sound; suppress_water).
                    Host.SetEditWaterHidden(CallingMachine.GetInteger(A) == 0);
                    break;

                case 509: // _DRAW_WATER_SURFACE: the first argument draws (1) or hides (0) the map's water surfaces numbered after it.
                    for (int W = 1; W < ArgumentCount; ++W)
                    {
                        Host.SetWaterSurfaceDrawn(CallingMachine.GetInteger(A + W), CallingMachine.GetInteger(A) != 0);
                    }
                    break;

                case 703: // _SSET_MAP_FLAG: the map's flag is set while the value is 0 (EdSetMapFlag(flag, !value)); its fires go out while it is set.
                    Host.SetMapFlag(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1) == 0);
                    break;

                case 714: // _SADD_VISIT_MAP: the map (counted from 1) visited once more, or no longer for a negative count; then the visits.
                    Index = 1;
                    if (ArgumentCount > 1)
                    {
                        Index = CallingMachine.GetInteger(A + 1);
                    }

                    Index = Host.AddMapVisit(CallingMachine.GetInteger(A) - 1, Index);
                    if (ArgumentCount > 2)
                    {
                        CallingMachine.SetInteger(A + 2, Index);
                    }
                    break;

                case 528: // _DRAW_THUNDER: the thunder of Dark Heaven Castle's maps on or off.
                    Host.SetThunder(CallingMachine.GetInteger(A) != 0);
                    break;

                case 819: // _CHECK_BGM_FADE (SndCheckFade): 1 once no music fade runs.
                    CallingMachine.SetInteger(A, BoolToInteger(!Host.IsMusicFading()));
                    break;

                case 820: // _PLAY_AMB_BGM (SndAmbientPlay): an ambient sequence of the sound set loaded, such as the ending's night over Norune.
                    Host.PlayAmbientMusic(CallingMachine.GetInteger(A));
                    break;

                case 821: // _STOP_AMB_BGM (SndAmbientStop).
                    Host.StopAmbientMusic();
                    break;

                case 824: // _SET_AMB_VOLF (SndAmbientSetVolf): a share of the sequence's default volume.
                    Host.SetAmbientMusicVolume(CallingMachine.GetFloat(A));
                    break;

                case 523: // _SP_DRAW: the layer of the sprites after it, 0 hiding them.
                    for (int S = 1; S < ArgumentCount; ++S)
                    {
                        ActiveSprite = GetSprite(CallingMachine.GetInteger(A + S));
                        if (ActiveSprite != null)
                        {
                            ActiveSprite.Layer = CallingMachine.GetInteger(A);
                        }
                    }
                    break;

                case 436: // _RESET_CAMERA_ANGLE: at the end, the camera at the angle (AngleLimit) from the player's facing.
                    ResetsCamera = true;
                    CameraResetYaw = MathHelper.WrapAngle(CallingMachine.GetFloat(A));
                    break;

                case 500: // _FADE_IN
                case 501: // _FADE_OUT
                    StartFade(Function == 500, CallingMachine.GetInteger(A), CallingMachine, A, ArgumentCount);
                    break;

                case 502: // _CHECK_FADE
                    CallingMachine.SetInteger(A, BoolToInteger(IsFadeDone));
                    break;

                case 510: // _SCREEN_FILTER: a negative red or alpha takes it off.
                    HasScreenFilter = false;
                    if (CallingMachine.GetInteger(A) >= 0 && ArgumentCount >= 4 && CallingMachine.GetInteger(A + 3) >= 0)
                    {
                        HasScreenFilter = true;
                        FilterRed = CallingMachine.GetInteger(A);
                        FilterGreen = CallingMachine.GetInteger(A + 1);
                        FilterBlue = CallingMachine.GetInteger(A + 2);
                        FilterAlpha = CallingMachine.GetInteger(A + 3);
                    }
                    break;

                case 67: // _SET_CHARA_POS: the event's main character, as _SET_NPC_POS -1.
                    SetCharacterPosition(MainCharacterNumber, GetWorldPosition(GetVector(CallingMachine, A)));
                    break;

                case 68: // _SET_CHARA_ROT: its turn about Y, or about the three axes.
                    Vector3 MainRotation = new Vector3(0f, CallingMachine.GetFloat(A), 0f);
                    if (ArgumentCount >= 3)
                    {
                        MainRotation = GetVector(CallingMachine, A);
                    }

                    SetCharacterRotation(MainCharacterNumber, MainRotation + new Vector3(0f, WorldTurn, 0f));
                    break;

                case 137: // _SET_NPC_POS: a character hanging from a frame takes its place from the frame, out of the world coord.
                    if (IsHanging(CallingMachine.GetInteger(A)))
                    {
                        SetCharacterPosition(CallingMachine.GetInteger(A), GetVector(CallingMachine, A + 1));
                        break;
                    }

                    SetCharacterPosition(CallingMachine.GetInteger(A), GetWorldPosition(GetVector(CallingMachine, A + 1)));
                    break;

                case 138: // _SET_NPC_ROT
                    Vector3 Rotation = new Vector3(0f, CallingMachine.GetFloat(A + 1), 0f);
                    if (ArgumentCount >= 4)
                    {
                        Rotation = GetVector(CallingMachine, A + 1);
                    }

                    if (IsHanging(CallingMachine.GetInteger(A)))
                    {
                        SetCharacterRotation(CallingMachine.GetInteger(A), Rotation);
                        break;
                    }

                    SetCharacterRotation(CallingMachine.GetInteger(A), Rotation + new Vector3(0f, WorldTurn, 0f));
                    break;

                case 192: // _MES_MAKE: a fourth argument is an item's number plus 100, which the message may name.
                    string ValueText = string.Empty;
                    if (ArgumentCount >= 4)
                    {
                        ScriptItem = Dungeon.GetScriptItem(CallingMachine.GetInteger(A + 3) - 100);
                        if (ScriptItem != null)
                        {
                            ValueText = Host.GetItemName(ScriptItem);
                        }
                    }

                    OpenMessage(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1), ValueText);
                    break;

                case 193: // _MES_CLOSE
                    Window.Close();
                    break;

                case 203: // _SET_MES_OKURI: the window's page arrow on or off, kept for it until changed.
                    WindowSetting = GetWindowSetting(CallingMachine.GetInteger(A));
                    WindowSetting.IsPageArrowShown = CallingMachine.GetInteger(A + 1) != 0;
                    ShowWindowSetting();
                    break;

                case 194: // _MES_NEXTPAGE
                    Window.NextPage();
                    break;

                case 195: // _SET_MES_AUTOSET: the window places itself clear of two points of the screen, or of two characters (-1 the main one).
                    IsBubbleUnplaced = true;
                    IsBubbleBetweenCharacters = ArgumentCount < 5;
                    if (IsBubbleBetweenCharacters)
                    {
                        FirstBubbleCharacter = CallingMachine.GetInteger(A + 1);
                        SecondBubbleCharacter = CallingMachine.GetInteger(A + 2);
                    }
                    else
                    {
                        FirstBubblePoint = new Point(CallingMachine.GetInteger(A + 1), CallingMachine.GetInteger(A + 2));
                        SecondBubblePoint = new Point(CallingMachine.GetInteger(A + 3), CallingMachine.GetInteger(A + 4));
                    }
                    break;

                case 196: // _SET_MES_SHIPPO: the bubble's tail on or off, then its length and half its width.
                    WindowSetting = GetWindowSetting(CallingMachine.GetInteger(A));
                    WindowSetting.IsTailOn = CallingMachine.GetInteger(A + 1) != 0;
                    if (ArgumentCount > 2)
                    {
                        WindowSetting.TailLength = CallingMachine.GetInteger(A + 2);
                    }

                    if (ArgumentCount > 3)
                    {
                        WindowSetting.TailHalfWidth = CallingMachine.GetInteger(A + 3);
                    }

                    ShowWindowSetting();
                    break;

                case 197: // _SET_MES_POS: one of the nine places, or the best.
                    WindowSetting = GetWindowSetting(CallingMachine.GetInteger(A));
                    WindowSetting.AutoPlace = CallingMachine.GetInteger(A + 1);
                    ShowWindowSetting();
                    break;

                case 427: // _SET_PROJECTION: EdEventInfo.projection, the scale while the script runs when above 0.
                    ScriptProjection = CallingMachine.GetFloat(A);
                    break;

                case 198: // _SET_MES_DRAWSPEED
                    Window.SetDrawSpeed(CallingMachine.GetFloat(A + 1));
                    break;

                case 199: // _SET_MES_CURSOR
                    Window.SetCursor(CallingMachine.GetInteger(A + 1));
                    break;

                case 200: // _CHECK_MES_COMPLETE
                    CallingMachine.SetInteger(A + 1, BoolToInteger(Window.IsComplete && Bubble.IsGrown));
                    break;

                case 201: // _CHECK_MES_WAIT
                    CallingMachine.SetInteger(A + 1, BoolToInteger(Window.IsWaiting && Bubble.IsGrown));
                    break;

                case 202: // _CHECK_MES: whether the window is gone.
                    CallingMachine.SetInteger(A + 1, BoolToInteger(!Window.IsOpen));
                    break;

                case 206: // _ITEM_GET_MES
                    ScriptItem = GetScriptItem(CallingMachine.GetInteger(A));
                    if (ScriptItem != null)
                    {
                        Host.ShowItemMessage(ScriptItem);
                    }
                    break;

                case 207: // _INIT_SYS_MES
                    Host.ClearItemMessage();
                    break;

                case 323: // _OBJ_DRAW: the first argument shows (1) or hides (0) the frames of the handles after it.
                    bool IsShown = CallingMachine.GetInteger(A) != 0;
                    for (int H = 1; H < ArgumentCount; ++H)
                    {
                        SetHandleShown(CallingMachine.GetInteger(A + H), IsShown);
                    }
                    break;

                case 324: // _SET_OBJ_POS: the item, or the frames of a handle moved in their parents (CFrame::SetPosition).
                    Index = CallingMachine.GetInteger(A);
                    if (Index == ItemHandle)
                    {
                        ItemPosition = GetVector(CallingMachine, A + 1);
                    }
                    else if (Index >= 0 && Index < HandleCount && ArrayHandlePart[Index] != NoHandlePart)
                    {
                        Host.SetMapPartPosition(ArrayHandlePart[Index], ArrayHandleObjectName[Index], GetVector(CallingMachine, A + 1));
                    }
                    else if (Index >= 0 && Index < HandleCount && ArrayHandleObjectName[Index].Length > 0)
                    {
                        ArrayHandleOffset[Index] = GetVector(CallingMachine, A + 1);
                        if (ArrayHandlePlot[Index] != NoHandlePlot)
                        {
                            Host.SetGeoramaObjectOffset(ArrayHandlePlot[Index], ArrayHandleObjectName[Index], ArrayHandleOffset[Index]);
                        }
                        else
                        {
                            Host.SetObjectOffset(ArrayHandleObjectName[Index], ArrayHandleOffset[Index]);
                        }
                    }
                    break;

                case 325: // _GET_OBJ_POS: the item's place, the whole part's place, or what was added to the frame's (frame->position).
                    Index = CallingMachine.GetInteger(A);
                    if (ArgumentCount < 4)
                    {
                        break;
                    }

                    if (Index == ItemHandle)
                    {
                        SetVector(CallingMachine, A + 1, ItemPosition);
                    }
                    else if (Index >= 0 && Index < HandleCount && ArrayHandlePart[Index] != NoHandlePart)
                    {
                        SetVector(CallingMachine, A + 1, Host.GetMapPartPosition(ArrayHandlePart[Index], ArrayHandleObjectName[Index]));
                    }
                    else if (Index >= 0 && Index < HandleCount && ArrayHandleObjectName[Index].Length > 0)
                    {
                        SetVector(CallingMachine, A + 1, ArrayHandleOffset[Index]);
                    }
                    break;

                case 326: // _SET_OBJ_ROT: the item, a part of the map or its frame, or a frame of a georama part.
                    Index = CallingMachine.GetInteger(A);
                    if (Index == ItemHandle)
                    {
                        ItemRotation = GetVector(CallingMachine, A + 1);
                    }
                    else if (Index >= 0 && Index < HandleCount && ArrayHandlePart[Index] != NoHandlePart)
                    {
                        Vector3 PartRotation = GetVector(CallingMachine, A + 1);
                        PartRotation = new Vector3(MathHelper.WrapAngle(PartRotation.X), MathHelper.WrapAngle(PartRotation.Y), MathHelper.WrapAngle(PartRotation.Z));
                        Host.SetMapPartRotation(ArrayHandlePart[Index], ArrayHandleObjectName[Index], PartRotation);
                    }
                    else if (Index >= 0 && Index < HandleCount && ArrayHandleObjectName[Index].Length > 0)
                    {
                        Vector3 ObjectRotation = GetVector(CallingMachine, A + 1);
                        ObjectRotation = new Vector3(MathHelper.WrapAngle(ObjectRotation.X), MathHelper.WrapAngle(ObjectRotation.Y), MathHelper.WrapAngle(ObjectRotation.Z));
                        DicObjectRotation[ArrayHandleObjectName[Index]] = ObjectRotation;
                        if (ArrayHandlePlot[Index] != NoHandlePlot)
                        {
                            Host.SetGeoramaObjectRotation(ArrayHandlePlot[Index], ArrayHandleObjectName[Index], ObjectRotation);
                        }
                        else
                        {
                            Host.SetObjectRotation(ArrayHandleObjectName[Index], ObjectRotation);
                        }
                    }
                    break;

                case 327: // _GET_OBJ_ROT: the turn _SET_OBJ_ROT last gave the object, 0 before any; with four arguments only.
                    Index = CallingMachine.GetInteger(A);
                    if (ArgumentCount >= 4 && Index >= 0 && Index < HandleCount && ArrayHandlePart[Index] != NoHandlePart)
                    {
                        SetVector(CallingMachine, A + 1, Host.GetMapPartRotation(ArrayHandlePart[Index], ArrayHandleObjectName[Index]));
                    }
                    else if (ArgumentCount >= 4 && Index >= 0 && Index < HandleCount && ArrayHandleObjectName[Index].Length > 0)
                    {
                        Vector3 KnownRotation;
                        if (!DicObjectRotation.TryGetValue(ArrayHandleObjectName[Index], out KnownRotation))
                        {
                            KnownRotation = Vector3.Zero;
                        }

                        CallingMachine.SetFloat(A + 1, KnownRotation.X);
                        CallingMachine.SetFloat(A + 2, KnownRotation.Y);
                        CallingMachine.SetFloat(A + 3, KnownRotation.Z);
                    }
                    break;

                case 328: // _SET_OBJ_SCALE: the item, or a part of the map or its frame.
                    Index = CallingMachine.GetInteger(A);
                    if (Index == ItemHandle)
                    {
                        ItemScale = GetVector(CallingMachine, A + 1);
                    }
                    else if (Index >= 0 && Index < HandleCount && ArrayHandlePart[Index] != NoHandlePart)
                    {
                        Host.SetMapPartScale(ArrayHandlePart[Index], ArrayHandleObjectName[Index], GetVector(CallingMachine, A + 1));
                    }
                    break;

                case 330: // _HOBJ_CHARA
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < HandleCount)
                    {
                        ArrayHandleObjectName[Index] = string.Empty;
                        ArrayHandlePlot[Index] = NoHandlePlot;
                        ArrayHandleCharacter[Index] = CallingMachine.GetInteger(A + 1);
                        ArrayHandlePart[Index] = NoHandlePart;
                        ArrayHandleNode[Index] = CallingMachine.GetString(A + 2);
                    }
                    break;

                case 333: // _SYNC_OBJ_OBJ: the second handle hangs from the first.
                    if (CallingMachine.GetInteger(A + 1) == ItemHandle)
                    {
                        ItemParentHandle = CallingMachine.GetInteger(A);
                        if (ItemParentHandle < 0 || ItemParentHandle >= HandleCount)
                        {
                            ItemParentHandle = NoHandle;
                        }
                    }
                    break;

                case 336: // _HOBJ_ITEM
                    ItemHandle = CallingMachine.GetInteger(A);
                    break;

                case 416: // _SET_CAMERA
                    TakeCamera();
                    CameraEyeTarget = GetWorldPosition(GetVector(CallingMachine, A));
                    CameraLookAtTarget = GetWorldPosition(GetVector(CallingMachine, A + 3));
                    CameraSpeed = Math.Max(CallingMachine.GetFloat(A + 6), 1f);
                    if (CameraSpeed <= 1f)
                    {
                        CameraEye = CameraEyeTarget;
                        CameraLookAt = CameraLookAtTarget;
                    }

                    HasCamera = true;
                    IsSceneCameraSynced = false;
                    break;

                case 600: // _ASQ_INIT
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.Clear();
                    }
                    break;

                case 601: // _ASQ_SYNC_CHARA: on a dungeon floor, where no model stands for the main character, the sequence plays the player.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        Index = CallingMachine.GetInteger(A + 1);
                        if (Index == MainCharacterNumber && MainCharacter == null)
                        {
                            ActiveSequence.SyncPlayer(Host.GetPlayerPosition(), Host.GetPlayerFacing());
                        }
                        else
                        {
                            ActiveSequence.SyncCharacter(GetCharacter(Index));
                        }
                    }
                    break;

                case 602: // _ASQ_SET_POS: the sequence's character stands there.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.SetPosition(GetWorldPosition(GetVector(CallingMachine, A + 1)));
                    }
                    break;

                case 603: // _ASQ_MOVE: to a place over frames, or with frames only a wait in the move queue.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null && ArgumentCount == 5)
                    {
                        ActiveSequence.Move(GetWorldPosition(GetVector(CallingMachine, A + 1)), CallingMachine.GetInteger(A + 4));
                    }
                    else if (ActiveSequence != null && ArgumentCount == 2)
                    {
                        ActiveSequence.Move(CallingMachine.GetInteger(A + 1));
                    }
                    break;

                case 604: // _ASQ_MOVE_STEP: to a place at a speed a frame.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.MoveAtSpeed(GetWorldPosition(GetVector(CallingMachine, A + 1)), CallingMachine.GetFloat(A + 4));
                    }
                    break;

                case 605: // _ASQ_ROT_REF: turns to face a place by a speed a frame.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.RotateReference(GetWorldPosition(GetVector(CallingMachine, A + 1)), CallingMachine.GetFloat(A + 4));
                    }
                    break;

                case 608: // _ASQ_ROT_MOVE: turns to face the way it moves by a speed a frame.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.RotateMovement(CallingMachine.GetFloat(A + 1));
                    }
                    break;

                case 607: // _ASQ_WAIT_ROT
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.WaitRotation();
                    }
                    break;

                case 609: // _ASQ_SET_ROT: its turn about Y, or about the three axes.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        Vector3 SequenceRotation = new Vector3(0f, CallingMachine.GetFloat(A + 1), 0f);
                        if (ArgumentCount >= 4)
                        {
                            SequenceRotation = GetVector(CallingMachine, A + 1);
                        }

                        ActiveSequence.SetRotation(SequenceRotation + new Vector3(0f, WorldTurn, 0f));
                    }
                    break;

                case 611: // _ASQ_CHECK: 1 while the sequence still has something to play.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        CallingMachine.SetInteger(A + 1, BoolToInteger(!ActiveSequence.IsEnded()));
                    }
                    break;

                case 612: // _ASQ_MOTION_TRG: with a delay in frames as its second argument.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        int MotionDelay = 0;
                        if (ArgumentCount == 2)
                        {
                            MotionDelay = CallingMachine.GetInteger(A + 1);
                        }

                        ActiveSequence.TriggerMotion(MotionDelay);
                    }
                    break;

                case 613: // _ASQ_MOTION_PLAY
                case 614: // _ASQ_MOTION_STOP
                case 615: // _ASQ_MOTION_NEXT: the motion, then its speed (-1 for the cfg's) and its flags, of which only 4 counts.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        DungeonEventMotionStep.StepModes Mode = DungeonEventMotionStep.StepModes.Play;
                        if (Function == 614)
                        {
                            Mode = DungeonEventMotionStep.StepModes.Stop;
                        }
                        else if (Function == 615)
                        {
                            Mode = DungeonEventMotionStep.StepModes.Next;
                        }

                        float MotionSpeed = DungeonEventCharacter.NoMotionSpeed;
                        if (ArgumentCount >= 3)
                        {
                            MotionSpeed = CallingMachine.GetFloat(A + 2);
                        }

                        bool Restarts = ArgumentCount >= 4 && ((int)CallingMachine.GetFloat(A + 3) & 4) != 0;
                        ActiveSequence.QueueMotion(new DungeonEventMotionStep(CallingMachine.GetInteger(A + 1), Mode, MotionSpeed, Restarts));
                    }
                    break;

                case 616: // _ASQ_ANIME_TRG: with a delay in frames as its second argument.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        int AnimationDelay = 0;
                        if (ArgumentCount == 2)
                        {
                            AnimationDelay = CallingMachine.GetInteger(A + 1);
                        }

                        ActiveSequence.TriggerAnimation(AnimationDelay);
                    }
                    break;

                case 617: // _ASQ_ANIME: the texture animation, whether it shows (1 by default), for how many frames, whether it goes after them.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        bool IsAnimationEnabled = ArgumentCount < 3 || CallingMachine.GetInteger(A + 2) != 0;
                        int AnimationFrames = 0;
                        bool DisablesAfter = false;
                        if (ArgumentCount >= 4)
                        {
                            AnimationFrames = CallingMachine.GetInteger(A + 3);
                        }

                        if (ArgumentCount >= 5)
                        {
                            DisablesAfter = CallingMachine.GetInteger(A + 4) != 0;
                        }

                        ActiveSequence.QueueAnimation(CallingMachine.GetInteger(A + 1), IsAnimationEnabled, AnimationFrames, DisablesAfter);
                    }
                    break;

                case 610: // _ASQ_DELAY_ROT
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.DelayRotation(CallingMachine.GetInteger(A + 1));
                    }
                    break;

                case 618: // _ASQ_ROT_ANGLE: to the yaw, by the step a frame.
                    ActiveSequence = GetSequence(CallingMachine.GetInteger(A));
                    if (ActiveSequence != null)
                    {
                        ActiveSequence.RotateAngle(CallingMachine.GetFloat(A + 1) + WorldTurn, CallingMachine.GetFloat(A + 2));
                    }
                    break;

                case 700: // _SSET_GAME_FLAG
                    Host.SetGameFlag(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1) != 0);
                    break;

                case 701: // _SGET_GAME_FLAG
                    CallingMachine.SetInteger(A + 1, BoolToInteger(Host.IsGameFlagSet(CallingMachine.GetInteger(A))));
                    break;

                case 702: // _SITEM_GET
                    ScriptItem = GetScriptItem(CallingMachine.GetInteger(A));
                    if (ScriptItem != null)
                    {
                        Host.GiveItem(ScriptItem);
                    }
                    break;

                case 707: // _SITEM_CHECK: the slot of the item, or -1. Only whether it is there matters.
                    ScriptItem = GetScriptItem(CallingMachine.GetInteger(A));
                    Index = -1;
                    if (ScriptItem != null && Host.HasItem(ScriptItem))
                    {
                        Index = 0;
                    }

                    CallingMachine.SetInteger(A + 1, Index);
                    break;

                case 718: // _SITEM_LOST
                    ScriptItem = Dungeon.GetScriptItem(CallingMachine.GetInteger(A));
                    if (ScriptItem != null)
                    {
                        Host.LoseItem(ScriptItem);
                    }
                    break;

                case 800: // _LOAD_SND_SYNC: everything is loaded at once.
                    CallingMachine.SetInteger(A, 0);
                    break;

                case 801: // _LOAD_BGM
                    LoadedMusic = CallingMachine.GetInteger(A);
                    break;

                case 802: // _PLAY_BGM: the music loaded last.
                    Host.PlayMusic(LoadedMusic);
                    break;

                case 803: // _STOP_BGM
                    Host.PlayMusic(DungeonMusic.NoMusic);
                    break;

                case 805: // _GET_BGM_VOL: the music's volume (now_bgm_vol), which Osmond's scene reads and never uses; full while music plays.
                    Index = 0;
                    if (Host.GetMusic() != DungeonMusic.NoMusic)
                    {
                        Index = FullMusicVolume;
                    }

                    CallingMachine.SetInteger(A, Index);
                    break;

                case 813: // _SET_OUT_BGM_NO
                    Host.SetOutsideMusic(CallingMachine.GetInteger(A));
                    break;

                case 709: // _SGET_PARTY_NUM
                    CallingMachine.SetInteger(A, Host.GetPartyCount());
                    break;

                case 517: // _SET_DOF_LEVEL (EdSetDOFLevel): the map's depth of field.
                    Host.SetDepthBlurLevel(CallingMachine.GetInteger(A));
                    break;

                case 710: // _SSET_PARTY_NUM: the story's party size (party_size), which _SGET_PARTY_NUM gives back.
                    Host.SetPartyCount(CallingMachine.GetInteger(A));
                    break;

                case 725: // _SEQUIP_DEFAULT_WEAPON: each character already holds the weapon he starts with (EquipDefaultWeapon).
                    break;

                case 18: // _NAME_REGISTRY: the script waits for the character's name.
                    NamedCharacter = CallingMachine.GetInteger(A);
                    IsAskingName = true;
                    break;

                case 806: // _GET_BGM_NO
                    CallingMachine.SetInteger(A, Host.GetMusic());
                    break;

                case 807: // _PLAY_SE
                    Sounds.Play(CallingMachine.GetInteger(A));
                    break;

                case 903: // _GET_APAD
                    CallingMachine.SetFloat(A, 0f);
                    CallingMachine.SetFloat(A + 1, StickY);
                    CallingMachine.SetFloat(A + 2, 0f);
                    CallingMachine.SetFloat(A + 3, 0f);
                    break;

                case 950: // _EB_INIT
                    Battle.Initialize(CallingMachine.GetFloat(A));
                    break;

                case 951: // _EB_SET_KEY: time, buttons and how early it lights.
                    int KeyMode = 0;
                    if (ArgumentCount >= 3)
                    {
                        KeyMode = CallingMachine.GetInteger(A + 2);
                    }

                    Battle.AddKey(CallingMachine.GetFloat(A), CallingMachine.GetInteger(A + 1), KeyMode);
                    break;

                case 952: // _EB_LOOP
                    CallingMachine.SetInteger(A, Battle.Update(PadDownBits, Sounds));
                    break;

                case 953: // _EB_SET_MOTION: the character, then its motions in the order they play.
                    SetBattleMotions(CallingMachine, A, ArgumentCount);
                    break;

                case 954: // _EB_DEBUG: the debug keys are not played.
                    break;

                case 955: // _EB_INTRO_START
                    Battle.StartIntro();
                    break;

                case 956: // _EB_INTRO_LOOP
                    CallingMachine.SetInteger(A, BoolToInteger(Battle.UpdateIntro(Sounds)));
                    break;

                case 957: // _EB_INTRO_END
                    Battle.Exit();
                    break;

                case 1010: // _GET_FLOOR_LEVEL: the floor, counted from 0.
                    CallingMachine.SetInteger(A, Host.GetFloorNumber() - 1);
                    break;

                case 1011: // _SET_FLOOR_LEVEL
                    Host.SetResumeFloor(CallingMachine.GetInteger(A) + 1);
                    break;

                case 1064: // _GET_GATEKEY_NO: the key the floor's gate takes, one of the forest's three.
                    CallingMachine.SetInteger(A, Host.GetGateKeyItem());
                    break;

                case 1020: // _GET_ACTION_MODE
                    CallingMachine.SetInteger(A, ActionMode);
                    break;

                case 1030: // _GET_OBJHDL: a handle on an object of the floor's map, by name.
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < ObjectHandleCount)
                    {
                        ArrayObjectName[Index] = CallingMachine.GetString(A + 2);
                        ArrayObjectNpc[Index] = NoMapNpc;
                    }
                    break;

                case 1031: // _SET_OBJHDL_POS: the object moves that far from where the map has it.
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < ObjectHandleCount && ArrayObjectName[Index].Length > 0)
                    {
                        Host.SetObjectOffset(ArrayObjectName[Index], GetVector(CallingMachine, A + 1));
                    }
                    break;

                case 1034: // _GET_OBJHDL_POS: where the frame stands in the world.
                    Vector3 ObjectPosition = Vector3.Zero;
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < ObjectHandleCount && ArrayObjectName[Index].Length > 0)
                    {
                        ObjectPosition = Host.GetObjectPosition(ArrayObjectName[Index]);
                    }

                    CallingMachine.SetFloat(A + 1, ObjectPosition.X);
                    CallingMachine.SetFloat(A + 2, ObjectPosition.Y);
                    CallingMachine.SetFloat(A + 3, ObjectPosition.Z);
                    break;

                case 1035: // _GET_OBJHDL_ROT: the frame's turn about Y.
                    float ObjectTurn = 0f;
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < ObjectHandleCount && ArrayObjectName[Index].Length > 0)
                    {
                        ObjectTurn = Host.GetObjectTurn(ArrayObjectName[Index]);
                    }

                    CallingMachine.SetFloat(A + 1, 0f);
                    CallingMachine.SetFloat(A + 2, ObjectTurn);
                    CallingMachine.SetFloat(A + 3, 0f);
                    break;

                case 1032: // _SET_OBJHDL_ROT: the frame's turn, in place of its own.
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < ObjectHandleCount && ArrayObjectName[Index].Length > 0)
                    {
                        Host.SetObjectRotation(ArrayObjectName[Index], GetVector(CallingMachine, A + 1));
                    }
                    break;

                case 332: // _HOBJ_BT_HOBJ: the scene's handle takes the map objects of the handles after it (the first one counts here).
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < HandleCount)
                    {
                        ArrayHandleCharacter[Index] = NoCharacter;
                        ArrayHandlePart[Index] = NoHandlePart;
                        ArrayHandleObjectName[Index] = string.Empty;
                        for (int H = ArgumentCount - 1; H >= 1; --H)
                        {
                            int ObjectHandle = CallingMachine.GetInteger(A + H);
                            if (ObjectHandle >= 0 && ObjectHandle < ObjectHandleCount && ArrayObjectName[ObjectHandle].Length > 0)
                            {
                                ArrayHandleObjectName[Index] = ArrayObjectName[ObjectHandle];
                            }
                        }
                    }
                    break;

                case 650: // _OBJ_ANIME_INIT: the animations stop where they are.
                    for (int O = 0; O < ArgumentCount; ++O)
                    {
                        Index = CallingMachine.GetInteger(A + O);
                        if (Index < 0)
                        {
                            foreach (DungeonObjectAnimation ClearedAnimation in ArrayObjectAnimation)
                            {
                                ClearedAnimation.Clear();
                            }
                        }
                        else if (Index < ObjectAnimationCount)
                        {
                            ArrayObjectAnimation[Index].Clear();
                        }
                    }
                    break;

                case 651: // _OBJ_ANIME: animation, handle, property, mode, step, then the start and the end (zero without them).
                    StartObjectAnimation(CallingMachine, A, ArgumentCount);
                    break;

                case 812: // _STOP_SPECIAL_SE
                    Sounds.StopSpecial(CallingMachine.GetInteger(A));
                    break;

                case 823: // _SET_SPECIAL_SE_VOL: the special sound as heard from the camera, from a place, with the distances it fades between.
                    float Near = SpecialSoundNear;
                    float Far = SpecialSoundFar;
                    if (ArgumentCount >= 5)
                    {
                        Near = CallingMachine.GetFloat(A + 4);
                    }

                    if (ArgumentCount >= 6)
                    {
                        Far = CallingMachine.GetFloat(A + 5);
                    }

                    Sounds.PlaceSpecial(CallingMachine.GetInteger(A), GetWorldPosition(GetVector(CallingMachine, A + 1)), Near, Far);
                    break;

                case 817: // _BGM_FADE_IN: the music comes back to its volume over the frames (SndBgmFadeIn).
                    Host.FadeInMusic(CallingMachine.GetInteger(A));
                    break;

                case 1033: // _SET_OBJHDL_DRAW_FLAG: on a map character's handle, its frame.
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < ObjectHandleCount && ArrayObjectNpc[Index] != NoMapNpc)
                    {
                        Host.SetMapNpcDrawn(ArrayObjectNpc[Index], CallingMachine.GetInteger(A + 1) != 0);
                    }
                    else if (Index >= 0 && Index < ObjectHandleCount && ArrayObjectName[Index].Length > 0)
                    {
                        Host.SetObjectShown(ArrayObjectName[Index], CallingMachine.GetInteger(A + 1) != 0);
                    }
                    break;

                case 1055: // _SET_EVENT_SW
                    Host.SetMarkerSwitch(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1) != 0);
                    break;

                case 1056: // _SET_MONSTOR_ID: the floor's monster, whether those of the floor go first, then its place in the dungeon's own
                           // coordinates, and with 6 arguments the program it starts when it falls. With no place it is a boss, which the boss
                           // floor brings in itself.
                    if (ArgumentCount >= 5)
                    {
                        int EventProgram = DungeonMonster.NoEventProgram;
                        if (ArgumentCount == 6)
                        {
                            EventProgram = CallingMachine.GetInteger(A + 5);
                        }

                        Host.SetupMonster(CallingMachine.GetInteger(A), GetVector(CallingMachine, A + 2), CallingMachine.GetInteger(A + 1) != 0, EventProgram);
                    }
                    else if (ArgumentCount == 2)
                    {
                        Host.SetupScriptBoss(CallingMachine.GetInteger(A), CallingMachine.GetInteger(A + 1) != 0);
                    }
                    break;

                case 1057: // _CHK_ATRA_HAVE: whether the town has the Atla of that number (GetAtraTipNowHave).
                    CallingMachine.SetInteger(A + 1, BoolToInteger(Host.HasAtla(CallingMachine.GetInteger(A))));
                    break;

                case 1058: // _SET_ATRA: a ball holding the line of the dungeon's Atla table at the place, in the dungeon's own coordinates.
                    Host.PlaceAtla(GetVector(CallingMachine, A), CallingMachine.GetInteger(A + 3));
                    break;

                case 1059: // _SET_IBOX: a small box with the item at the place, in the dungeon's own coordinates.
                    ScriptItem = Dungeon.GetScriptItem(CallingMachine.GetInteger(A + 3));
                    if (ScriptItem != null)
                    {
                        Host.PlaceBox(GetVector(CallingMachine, A), ScriptItem);
                    }
                    break;

                case 1066: // _CLEAN_MONSTOR_SCRIPT_NO: the second argument only says how the game loads the program.
                    ClearProgram = CallingMachine.GetInteger(A);
                    break;

                case 1079: // _EASTKING_COMPLETE (EastKingCheckComplete): whether the twelve East King events (game flags 230 to 241) have all run.
                    bool IsEastKingComplete = true;
                    for (int E = 0; E < MemoryScene.MemoryCount; ++E)
                    {
                        if (!Host.IsGameFlagSet(MemoryScene.FirstGameFlag + E))
                        {
                            IsEastKingComplete = false;
                        }
                    }

                    CallingMachine.SetInteger(A, BoolToInteger(IsEastKingComplete));
                    break;

                case 1096: // _SET_ACTIVE_ITEM_ICON (LoadActiveItemIcon): the HUD draws the active item's icon as it is.
                    break;

                case 1060: // _GET_NOW_USER_ID
                    CallingMachine.SetInteger(A, Host.GetCurrentCharacter());
                    break;

                case 1061: // _RUN_SCRIPT_NO: program 100 builds the next floor once this script ends.
                    if (CallingMachine.GetInteger(A) == FloorProgram)
                    {
                        MapJump = MapJumps.NextFloor;
                    }
                    else if (!ListUnknownFunction.Contains(Function))
                    {
                        ListUnknownFunction.Add(Function);
                    }
                    break;

                case 1070: // _OPEN_ESCAPE_WINDOW: the battle music stops (BtBattleMusic_Stop) and the script waits for the exit window's answer.
                    ExitAnswerSlot = CallingMachine.GetReference(A);
                    Host.StopBattleMusic();
                    IsAskingExit = true;
                    break;

                case 1089: // _CHECK_CHR_HELP
                    CallingMachine.SetInteger(A, BoolToInteger(IsCharacterHelp));
                    break;

                case 1040: // _GET_EVENT_POS
                    CallingMachine.SetFloat(A, EventPosition.X);
                    CallingMachine.SetFloat(A + 1, EventPosition.Y);
                    CallingMachine.SetFloat(A + 2, EventPosition.Z);
                    break;

                case 1041: // _GET_EVENT_ROT
                    CallingMachine.SetFloat(A, 0f);
                    CallingMachine.SetFloat(A + 1, EventTurn);
                    CallingMachine.SetFloat(A + 2, 0f);
                    break;

                case 1023: // _CHECK_EVENT_FLG
                    Index = CallingMachine.GetInteger(A);
                    CallingMachine.SetInteger(A + 1, 0);
                    if (Index >= 0 && Index < EventFlagCount)
                    {
                        CallingMachine.SetInteger(A + 1, ArrayEventFlag[Index]);
                    }
                    break;

                case 1024: // _SET_EVENT_FLG
                    Index = CallingMachine.GetInteger(A);
                    if (Index >= 0 && Index < EventFlagCount)
                    {
                        ArrayEventFlag[Index] = CallingMachine.GetInteger(A + 1);
                    }
                    break;

                case 1090: // _HOLD_ITEM_EVENT: the event places of the program, on the floor and its back floor, take no more items.
                    Host.ReleaseItemEvent(CallingMachine.GetInteger(A));
                    break;

                case 1036: // _SET_URA_DUNGEON: the tram takes the player to the other floor (GAME_TASK_URA_SWAP).
                    Host.SwapBackFloor();
                    break;

                case 1073: // _SET_FLOOR_TITLE (FloorTitleOn)
                    Host.ShowFloorTitle();
                    break;

                case 1076: // _SET_FLOOR_TITLE_OFF: the title is not drawn (floor_title_off), though it keeps its time.
                    Host.HideFloorTitle();
                    break;

                case 1074: // _GET_RUBY_ELEMENT: the element Ruby's doors of the floor's map wait for (BtRubyDoorKey).
                    CallingMachine.SetInteger(A, Host.GetRubyElement());
                    break;

                case 1088: // _SET_RUBY_ELEMENT: reads its argument and does nothing.
                    break;

                case 1053: // _LOAD_MONSTOR: the floor's monsters already stand there before its start runs.
                    break;

                case 1050: // _GO_DUNGEON: the floor already plays once its start is over; its title and HUD come in from there.
                    Host.StartFloorPlay();
                    break;

                case 1062: // _GET_NPC_OBJHDL: a handle on one of the map's own characters (PT_NPC, 0 to 3); another number leaves the handle as it was.
                    Index = CallingMachine.GetInteger(A);
                    int MapNpc = CallingMachine.GetInteger(A + 1);
                    if (Index >= 0 && Index < ObjectHandleCount && MapNpc >= 0 && MapNpc < DungeonPartNpc.NpcCount)
                    {
                        ArrayObjectName[Index] = string.Empty;
                        ArrayObjectNpc[Index] = MapNpc;
                    }
                    break;

                case 261: // _SET_CLOCK: the scene's hour, such as the sunset over East Harbor (17.5).
                    Host.SetClock(CallingMachine.GetFloat(A));
                    break;

                case 433: // _RESET_CAMERA
                    ResetsCamera = CallingMachine.GetInteger(A) != 0;
                    CameraResetYaw = MathHelper.Pi;
                    break;

                case 1081: // _GET_ITEM_TRAPID
                    CallingMachine.SetInteger(A, Box.TrapNumber);
                    break;

                case 1082: // _RESET_ITEM_TRAP
                    Box.TrapNumber = DungeonTreasureBox.NoTrap;
                    break;

                case 1083: // _BOM_SET
                    Host.SetTrapBomb();
                    break;

                case 1084: // _SET_STATUS_ERR: 16 poisons, 32 curses.
                    Host.SetTrapAilment((DungeonPlayer.Ailments)CallingMachine.GetInteger(A));
                    break;

                case 1086: // _CHECK_MARDAN: with a Garayan caught, a trapped box asks its question without telling its trap.
                    CallingMachine.SetInteger(A, Host.GetGarayanCount());
                    break;

                case 1097: // _GET_ITEM_UNIT_NO
                    ScriptItem = Dungeon.GetScriptItem(CallingMachine.GetInteger(A));
                    Index = NotWeapon;
                    if (ScriptItem != null)
                    {
                        Index = Host.GetWeaponOwner(ScriptItem);
                    }

                    CallingMachine.SetInteger(A + 1, Index);
                    break;

                case 1098: // _SET_IBOX_ANGLE
                    Box.LidAngle = CallingMachine.GetFloat(A);
                    break;

                case 1099: // _SET_IBOX_FINISH
                    Box.LidAngle = DungeonBoxScene.OpenedLidAngle;
                    Box.IsClosed = false;
                    break;

                case 1100: // _GET_PIERO_ITEM
                    int BigItem = NoItem;
                    int SmallItem = NoItem;
                    DungeonClownItemSet ClownSet = Dungeon.GetClownItemSet(Host.GetFloorNumber());
                    if (ClownSet != null)
                    {
                        BigItem = PickClownItem(ClownSet.ListBigItemNumber);
                        SmallItem = PickClownItem(ClownSet.ListSmallItemNumber);
                    }

                    CallingMachine.SetInteger(A, BigItem);
                    CallingMachine.SetInteger(A + 1, SmallItem);
                    break;

                default:
                    if (!ListUnknownFunction.Contains(Function))
                    {
                        ListUnknownFunction.Add(Function);
                    }
                    break;
            }
        }

        /// <summary>
        /// EdInitEventParam: no characters, scene, handles nor item. The world coord stays (only a program's start puts it at the origin), as
        /// Xiao's gaps on the Divine Beast Cave's floor 8 need: their program sets it on the gap, and the jump scene's _INITIALIZE and _FINISH
        /// keep it for the landing place.
        /// </summary>
        private void Initialize()
        {
            for (int C = 0; C < CharacterCount; ++C)
            {
                RemoveCharacter(C);
                ArrayDrawnBeforeShadows[C] = false;
                ArrayKeptOnGround[C] = false;
                ArrayFootSoundMode[C] = GroundFootSoundMode;
            }

            IsMainCharacterOnGround = false;
            MainFootSoundMode = GroundFootSoundMode;
            for (int S = 0; S < SequenceCount; ++S)
            {
                ArraySequence[S].Clear();
            }

            for (int H = 0; H < HandleCount; ++H)
            {
                ArrayHandleCharacter[H] = NoCharacter;
                ArrayHandlePart[H] = NoHandlePart;
                ArrayHandleNode[H] = string.Empty;
                ArrayHandleObjectName[H] = string.Empty;
                ArrayHandlePlot[H] = NoHandlePlot;
                ArrayHandleOffset[H] = Vector3.Zero;
            }

            ArrayFileBuffer[0] = string.Empty;
            ArrayFileBuffer[1] = string.Empty;
            ActiveFileBuffer = 0;
            CurrentFolder = string.Empty;
            Scene = null;
            IsSceneCameraSynced = false;
            HasCamera = false;
            CameraSpeed = 1f;
            CameraCharacter = NoCameraCharacter;
            CameraCharacterOffset = Vector3.Zero;
            CameraReferenceHandle = NoHandle;
            CameraPositionHandle = NoHandle;
            ReleasePlayer();
            BeeCharacter = NoBeeCharacter;
            LoadedItem = null;
            LoadedItemModel = null;
            ItemModel = null;
            ItemHandle = NoHandle;
            ItemParentHandle = NoHandle;
            ItemPosition = Vector3.Zero;
            ItemRotation = Vector3.Zero;
            ItemScale = Vector3.One;
            ItemParent = null;
            ItemParentNode = string.Empty;
            ItemAnswerSlot = -1;
            ExitAnswerSlot = -1;
            WorldMapAnswerSlot = -1;
            IsWeaponShown = true;
            WindVelocity = NoWind;
            CameraRoll = 0f;
            ScriptProjection = NoProjection;
            ProjectionScale = DungeonCamera.ProjectionScale;
            ReleaseMainCharacter();
            LoadTownMainCharacter();
        }

        /// <summary>
        /// A town map's main character (EdEventInfo.main_character, the town's Chara): it is always there and drawn, with its own motions, so
        /// a scene that only places it (_SET_NPC_POS -1), such as East Harbor's sunset, shows Toan where it puts him. Nothing in a dungeon.
        /// </summary>
        private void LoadTownMainCharacter()
        {
            if (MainCharacterBasePackPath.Length == 0)
            {
                return;
            }

            if (FishingCharacter != null)
            {
                MainCharacter = FishingCharacter;
                MainCharacter.IsDrawn = true;
                MainCharacter.IsShadowDrawn = true;
                MainCharacter.Position = Host.GetPlayerPosition();
                MainCharacter.Rotation = new Vector3(0f, Host.GetPlayerFacing(), 0f);
                return;
            }

            DungeonEventModel BaseDefinition = Dungeon.GetEventModel(MainCharacterBasePackPath, MainCharacterBaseConfigName);
            if (BaseDefinition == null)
            {
                return;
            }

            MainCharacter = new DungeonEventCharacter(BaseDefinition, Host.GetEventModel(BaseDefinition.PackPath, BaseDefinition.ModelName));
            if (PlayerTextures != null)
            {
                MainCharacter.UsePlayerTextures(PlayerTextures);
            }

            MainCharacter.Position = Host.GetPlayerPosition();
            MainCharacter.Rotation = new Vector3(0f, Host.GetPlayerFacing(), 0f);
        }

        /// <summary>
        /// The player's texture animations stop until its file loads again: EdEventAllClear wipes them as a scene ends, and a cfg loaded onto it
        /// leaves on its own alone.
        /// </summary>
        private void StopPlayerTextures()
        {
            if (PlayerTextures != null)
            {
                PlayerTextures.DisableAll();
            }
        }

        /// <summary>
        /// _LOAD_MAIN_CHARA (EdLoadMainChara): another file for the town's character, standing and shown as the last one was. The one that fishes
        /// stays the town's character for the programs run while it does.
        /// </summary>
        private void LoadTownCharacter(string PackPath, string ConfigName, bool IsFishing)
        {
            DungeonEventModel Definition = Dungeon.GetEventModel(PackPath, ConfigName);
            FishingCharacter = null;
            if (Definition == null)
            {
                return;
            }

            DungeonEventCharacter PreviousCharacter = MainCharacter;
            MainCharacter = new DungeonEventCharacter(Definition, Host.GetEventModel(Definition.PackPath, Definition.ModelName));
            if (PlayerTextures != null && PackPath == MainCharacterBasePackPath && ConfigName == MainCharacterBaseConfigName)
            {
                PlayerTextures.Restart();
                MainCharacter.UsePlayerTextures(PlayerTextures);
            }

            MainCharacter.Position = Host.GetPlayerPosition();
            MainCharacter.Rotation = new Vector3(0f, Host.GetPlayerFacing(), 0f);
            if (PreviousCharacter != null)
            {
                PreviousCharacter.ReleaseTextures();
                MainCharacter.IsDrawn = PreviousCharacter.IsDrawn;
                MainCharacter.IsShadowDrawn = PreviousCharacter.IsShadowDrawn;
                MainCharacter.FootSound = PreviousCharacter.FootSound;
                MainCharacter.Position = PreviousCharacter.Position;
                MainCharacter.Rotation = PreviousCharacter.Rotation;
            }

            if (IsFishing)
            {
                FishingCharacter = MainCharacter;
            }
        }

        /// <summary>
        /// _SET_FOLLOW_CAMERA (CCameraFollow): around a character (a number, -1 the main character) or a place, the eye at Distance along the
        /// angle (sin, cos) and Height above, looking at it; a speed of 1 or less puts the camera there at once.
        /// </summary>
        private void SetFollowCamera(MonsterScriptMachine CallingMachine, int A, int ArgumentCount)
        {
            TakeCamera();
            Vector3 FollowPosition;
            int ValueArgument;
            if (CallingMachine.GetKind(A) == MonsterScriptValue.ValueKinds.Integer)
            {
                FollowPosition = GetCameraEye();
                DungeonEventCharacter FollowedCharacter = GetCharacter(CallingMachine.GetInteger(A));
                if (FollowedCharacter != null)
                {
                    FollowPosition = FollowedCharacter.Position;
                }

                ValueArgument = A + 1;
            }
            else
            {
                FollowPosition = GetWorldPosition(GetVector(CallingMachine, A));
                ValueArgument = A + 3;
            }

            if (ValueArgument + 3 >= A + ArgumentCount)
            {
                return;
            }

            float Height = CallingMachine.GetFloat(ValueArgument);
            float Distance = CallingMachine.GetFloat(ValueArgument + 1);
            float Angle = CallingMachine.GetFloat(ValueArgument + 2) + WorldTurn;
            float Speed = CallingMachine.GetFloat(ValueArgument + 3);
            HasFollowOrbit = true;
            FollowCenter = FollowPosition;
            FollowHeight = Height;
            FollowDistance = Distance;
            FollowAngle = Angle;
            CameraLookAtTarget = FollowPosition;
            CameraEyeTarget = FollowPosition + new Vector3(Distance * (float)Math.Sin(Angle), Height, Distance * (float)Math.Cos(Angle));
            CameraSpeed = Math.Max(Speed, 1f);
            if (Speed <= 1f)
            {
                CameraEye = CameraEyeTarget;
                CameraLookAt = CameraLookAtTarget;
            }
        }

        /// <summary>
        /// _DRAW_BACK: the first argument 0 leaves the map's models out; a second gives the grey to clear with, four a colour, -1 the map's.
        /// </summary>
        private void SetDrawBack(MonsterScriptMachine CallingMachine, int A, int ArgumentCount)
        {
            IsBackgroundHidden = CallingMachine.GetInteger(A) == 0;
            float Red = -1f;
            if (ArgumentCount > 1)
            {
                Red = CallingMachine.GetFloat(A + 1);
            }

            float Green = Red;
            float Blue = Red;
            if (ArgumentCount == 4)
            {
                Green = CallingMachine.GetFloat(A + 2);
                Blue = CallingMachine.GetFloat(A + 3);
            }

            HasBackgroundColor = Red >= 0f;
            if (HasBackgroundColor)
            {
                BackgroundColor = new Color(new Vector3(Red, Green, Blue) / FullColor);
            }
        }

        /// <summary>
        /// The first light the program sets starts from the map's lights (MGGetPLight as the event starts).
        /// </summary>
        private void TakeLighting()
        {
            if (!HasLighting)
            {
                Lighting.CopyFrom(Host.GetLighting());
            }

            HasLighting = true;
        }

        /// <summary>
        /// The model standing for the player goes, the player left where it stood and turned as it was.
        /// </summary>
        private void ReleaseMainCharacter()
        {
            if (MainCharacter != null)
            {
                Host.PlacePlayer(MainCharacter.Position);
                Host.TurnPlayer(MainCharacter.Rotation.Y);
                MainCharacter.ReleaseTextures();
                MainCharacter = null;
            }
        }

        /// <summary>
        /// FollowOff: the script moves the camera from where the dungeon's camera stands, unless it already does.
        /// </summary>
        /// <summary>
        /// _ADD_CAMERA_ANGLE: CCameraFollow::AddAngle, the orbit _SET_FOLLOW_CAMERA set turning about its centre.
        /// </summary>
        private void AddFollowAngle(float Delta)
        {
            if (!HasFollowOrbit)
            {
                return;
            }

            TakeCamera();
            FollowAngle += Delta;
            CameraLookAtTarget = FollowCenter;
            CameraEyeTarget = FollowCenter + new Vector3(FollowDistance * (float)Math.Sin(FollowAngle), FollowHeight,
                FollowDistance * (float)Math.Cos(FollowAngle));
        }

        /// <summary>
        /// _SET_CAMERA_ANGLE: the camera stays where it is and looks as far as before along the yaw (made world by the world turn) and the
        /// pitch; with only a yaw the height it looks at stays and the distance is the level one.
        /// </summary>
        private void SetCameraAngle(MonsterScriptMachine CallingMachine, int A, int ArgumentCount)
        {
            TakeCamera();
            Vector3 Direction = CameraLookAt - CameraEye;
            float Yaw = MathHelper.WrapAngle(CallingMachine.GetFloat(A) + WorldTurn);
            Vector3 NewLookAt;
            if (ArgumentCount > 1)
            {
                float Pitch = CallingMachine.GetFloat(A + 1);
                float Distance = Direction.Length();
                float Level = Distance * (float)Math.Cos(Pitch);
                NewLookAt = CameraEye + new Vector3(Level * (float)Math.Sin(Yaw), -Distance * (float)Math.Sin(Pitch), Level * (float)Math.Cos(Yaw));
            }
            else
            {
                float Distance = (float)Math.Sqrt(Direction.X * Direction.X + Direction.Z * Direction.Z);
                NewLookAt = new Vector3(CameraEye.X + Distance * (float)Math.Sin(Yaw), CameraLookAt.Y, CameraEye.Z + Distance * (float)Math.Cos(Yaw));
            }

            CameraLookAt = NewLookAt;
            CameraLookAtTarget = NewLookAt;
            CameraEyeTarget = CameraEye;
        }

        private void TakeCamera()
        {
            if (!HasCamera)
            {
                CameraEye = Host.GetCameraEye();
                CameraLookAt = Host.GetCameraLookAt();
                CameraEyeTarget = CameraEye;
                CameraLookAtTarget = CameraLookAt;
            }

            HasCamera = true;
            IsSceneCameraSynced = false;
        }

        private Vector3 GetCameraEye()
        {
            if (HasCamera)
            {
                return CameraEye;
            }

            return Host.GetCameraEye();
        }

        private Vector3 GetCameraLookAt()
        {
            if (HasCamera)
            {
                return CameraLookAt;
            }

            return Host.GetCameraLookAt();
        }

        /// <summary>
        /// _ITEM_GET_CAMERA: the camera at once 16 up and Distance in front of the main character, looking at 15 up; negative leaves it.
        /// </summary>
        private void SetItemCamera(float Distance)
        {
            if (Distance < 0f)
            {
                return;
            }

            Distance = Math.Max(Distance, ItemCameraMinimumDistance);
            Vector3 Origin = Host.GetPlayerPosition();
            float Facing = Host.GetPlayerFacing();
            if (MainCharacter != null)
            {
                Origin = MainCharacter.Position;
                Facing = MainCharacter.Rotation.Y;
            }

            TakeCamera();
            Matrix Turn = Matrix.CreateRotationY(Facing);
            CameraEye = Origin + Vector3.Transform(new Vector3(0f, ItemCameraHeight, Distance), Turn);
            CameraLookAt = Origin + new Vector3(0f, ItemCameraLookHeight, 0f);
            CameraEyeTarget = CameraEye;
            CameraLookAtTarget = CameraLookAt;
        }

        /// <summary>
        /// turn_chara: the main character's yaw steps toward the place, the player's when no model stands for it.
        /// </summary>
        private void TurnMainCharacter(Vector3 Target, float Step)
        {
            Vector3 Origin = Host.GetPlayerPosition();
            float Facing = Host.GetPlayerFacing();
            if (MainCharacter != null)
            {
                Origin = MainCharacter.Position;
                Facing = MainCharacter.Rotation.Y;
            }

            Vector3 Direction = Target - Origin;
            float NewFacing = DungeonActionSequence.StepAngle(Facing, (float)Math.Atan2(Direction.X, Direction.Z), Step);
            if (MainCharacter != null)
            {
                MainCharacter.Rotation.Y = NewFacing;
            }
            else
            {
                Host.TurnPlayer(NewFacing);
            }
        }

        /// <summary>
        /// _SET_NPC_AMBIENT: with the character alone, no colour added and opaque; one or two values, one grey; four or more, red, green and
        /// blue, then the alpha (128 opaque) from five.
        /// </summary>
        private static void SetAmbient(DungeonEventCharacter ActiveCharacter, MonsterScriptMachine CallingMachine, int A, int ArgumentCount)
        {
            if (ArgumentCount == 1)
            {
                ActiveCharacter.AmbientOffset = Vector3.Zero;
                ActiveCharacter.AmbientAlpha = DungeonEventCharacter.OpaqueAmbientAlpha;
                return;
            }

            if (ArgumentCount == 2 || ArgumentCount == 3)
            {
                float Grey = CallingMachine.GetInteger(A + 1);
                ActiveCharacter.AmbientOffset = new Vector3(Grey, Grey, Grey);
            }

            if (ArgumentCount >= 4)
            {
                ActiveCharacter.AmbientOffset = new Vector3(CallingMachine.GetInteger(A + 1), CallingMachine.GetInteger(A + 2), CallingMachine.GetInteger(A + 3));
            }

            if (ArgumentCount >= 5)
            {
                ActiveCharacter.AmbientAlpha = CallingMachine.GetInteger(A + 4);
            }
        }

        /// <summary>
        /// SetPosition's inverse of GetWorldPosition: a place in the script's own coordinates.
        /// </summary>
        private Vector3 GetScriptPosition(Vector3 WorldPosition)
        {
            return Vector3.Transform(WorldPosition - WorldOrigin, Matrix.CreateRotationY(-WorldTurn));
        }

        /// <summary>
        /// A georama test as the scripts read it: 1 or 0.
        /// </summary>
        /// <summary>
        /// The appear commands, on the town's villagers (none in a dungeon).
        /// </summary>
        private void SetVillagerAppear(int Villager, GeoramaVillagers.AppearActions Action)
        {
            if (Host.GetVillagers() != null)
            {
                Host.GetVillagers().SetAppear(Villager, Action);
            }
        }

        private static int GetGeoramaFlag(bool IsSet)
        {
            if (IsSet)
            {
                return 1;
            }

            return 0;
        }

        private static void SetVector(MonsterScriptMachine CallingMachine, int Index, Vector3 Value)
        {
            CallingMachine.SetFloat(Index, Value.X);
            CallingMachine.SetFloat(Index + 1, Value.Y);
            CallingMachine.SetFloat(Index + 2, Value.Z);
        }

        /// <summary>
        /// The scene's camera keys: the eye at its "cam" frame, looking at its "int" frame, both moved by the scene's place.
        /// </summary>
        private void ReadSceneCamera()
        {
            Scene.Pose();
            CameraEye = Vector3.Transform(Vector3.Zero, Scene.GetNodeWorld(SceneCameraFrameName));
            CameraLookAt = Vector3.Transform(Vector3.Zero, Scene.GetNodeWorld(SceneLookAtFrameName));
            CameraEyeTarget = CameraEye;
            CameraLookAtTarget = CameraLookAt;
        }

        /// <summary>
        /// Every character _LOAD_CHARA loads gets the event camera as its motion camera (SetMotionCamera), so a motion with camera keys
        /// (MotionProc's MOTION_KEY_CAMERA_POSITION and TARGET) sets the camera's eye and look point where it plays; the last one stepped wins.
        /// </summary>
        private void ReadMotionCameras()
        {
            ProjectionScale = DungeonCamera.ProjectionScale;
            if (ScriptProjection > 0f)
            {
                ProjectionScale = ScriptProjection;
            }

            DungeonEventCharacter CameraCharacter = null;
            if (MainCharacter != null && MainCharacter.HasMotionCamera(MotionCameraFrameName))
            {
                CameraCharacter = MainCharacter;
            }

            foreach (DungeonEventCharacter ActiveCharacter in ArrayCharacter)
            {
                if (ActiveCharacter != null && ActiveCharacter.HasMotionCamera(MotionCameraFrameName))
                {
                    CameraCharacter = ActiveCharacter;
                }
            }

            if (CameraCharacter == null)
            {
                return;
            }

            CameraCharacter.Pose();
            Matrix CameraWorld = CameraCharacter.GetNodeWorld(MotionCameraFrameName);
            Vector3 Forward = CameraWorld.Forward;
            if (Forward.LengthSquared() <= 0f)
            {
                return;
            }

            Forward.Normalize();
            Vector3 CameraUp = CameraWorld.Up;
            if (CameraUp.LengthSquared() > 0f)
            {
                CameraUp.Normalize();
                CameraRoll = DungeonCamera.GetRoll(Forward, CameraUp);
            }

            float FieldOfView = CameraCharacter.GetCameraFieldOfView();
            if (FieldOfView > 0f)
            {
                ProjectionScale = DungeonCamera.GetFieldOfViewProjectionScale(FieldOfView);
            }

            HasCamera = true;
            CameraEye = CameraWorld.Translation;
            CameraLookAt = CameraEye + Forward * MotionCameraLookDistance;
            CameraEyeTarget = CameraEye;
            CameraLookAtTarget = CameraLookAt;
        }

        /// <summary>
        /// VillagerCollision: the characters _NPC_COL names stand on the town's ground wherever the scene walks them, such as down the steps of a
        /// house; the others stay at the height they were given.
        /// </summary>
        private void KeepCharactersOnGround()
        {
            for (int C = 0; C < CharacterCount; ++C)
            {
                if (ArrayCharacter[C] != null && ArrayCharacter[C].IsDrawn)
                {
                    StandCharacter(ArrayCharacter[C], ArrayKeptOnGround[C], ArrayFootSoundMode[C]);
                }
            }

            if (MainCharacter != null)
            {
                StandCharacter(MainCharacter, IsMainCharacterOnGround, MainFootSoundMode);
            }
        }

        /// <summary>
        /// One character over the ground, and the sounds of its motion: its steps are those of the ground, and none where it has no polygon.
        /// </summary>
        private void StandCharacter(DungeonEventCharacter StandingCharacter, bool IsKeptOnGround, int FootSoundMode)
        {
            float Height;
            int GroundFootSound;
            bool AreStepsHeard = false;
            if (Host.GetGroundUnder(StandingCharacter.Position, out Height, out GroundFootSound))
            {
                if (IsKeptOnGround)
                {
                    StandingCharacter.Position.Y = Height;
                }

                AreStepsHeard = FootSoundMode == FootSoundOnMode;
                if (FootSoundMode == GroundFootSoundMode && GroundFootSound != NoFootSound)
                {
                    StandingCharacter.FootSound = GroundFootSound;
                    AreStepsHeard = true;
                }
            }

            StandingCharacter.PlayMotionSounds(Sounds, AreStepsHeard, 1);
        }

        /// <summary>
        /// The action sequences play (ActSeqPlay), then the characters step (motionDrive).
        /// </summary>
        private void UpdateCharacters()
        {
            foreach (DungeonActionSequence ActiveSequence in ArraySequence)
            {
                bool IsPlayerMoved = ActiveSequence.IsPlayerSynced && ActiveSequence.ListMoveStep.Count > 0;
                ActiveSequence.Play();
                if (IsPlayerMoved && MainCharacter == null)
                {
                    Host.PlacePlayer(ActiveSequence.Position);
                    Host.TurnPlayer(ActiveSequence.Rotation.Y);
                }
            }

            foreach (DungeonEventCharacter ActiveCharacter in ArrayCharacter)
            {
                if (ActiveCharacter != null)
                {
                    ActiveCharacter.Step();
                }
            }

            if (MainCharacter != null)
            {
                MainCharacter.Step();
            }

            if (PlayerParent != null)
            {
                Host.HangPlayer(Matrix.CreateRotationX(PlayerLocalRotation.X) * Matrix.CreateRotationY(PlayerLocalRotation.Y)
                    * Matrix.CreateRotationZ(PlayerLocalRotation.Z) * Matrix.CreateTranslation(PlayerLocalPosition) * GetCharacterNodeWorld(PlayerParent, PlayerParentNode));
            }

            KeepCharactersOnGround();
            // EdEventNPCStep: the cloths once every character is in its place, one that hangs from another's frame included.
            foreach (DungeonEventCharacter ActiveCharacter in ArrayCharacter)
            {
                if (ActiveCharacter != null)
                {
                    ActiveCharacter.StepCloths(Host.GetClothWind());
                }
            }

            if (MainCharacter != null)
            {
                MainCharacter.StepCloths(Host.GetClothWind());
            }
        }

        private static Matrix GetCharacterNodeWorld(DungeonEventCharacter NodeCharacter, string NodeName)
        {
            NodeCharacter.Pose();
            return NodeCharacter.GetNodeWorld(NodeName);
        }

        /// <summary>
        /// The player stands on its own again (DeleteReference), where the frame left it.
        /// </summary>
        private void ReleasePlayer()
        {
            if (PlayerParent != null)
            {
                PlayerParent = null;
                Host.ReleasePlayer();
            }
        }

        /// <summary>
        /// Whether the character hangs from a frame of another (frame->parent).
        /// </summary>
        private bool IsHanging(int Character)
        {
            DungeonEventCharacter ActiveCharacter = GetCharacter(Character);
            if (ActiveCharacter == null)
            {
                return Character == MainCharacterNumber && PlayerParent != null;
            }

            return ActiveCharacter.Parent != null;
        }

        /// <summary>
        /// _LOAD_CHARA(-1): a cfg of the active file buffer's pack that adds motions to the main character, played by a model of it standing
        /// where the player stands. A cfg the import did not read changes nothing.
        /// </summary>
        private void LoadMainCharacter(string ConfigName)
        {
            DungeonEventModel Definition = Dungeon.GetEventModel(ArrayFileBuffer[ActiveFileBuffer], ConfigName);
            if (Definition == null)
            {
                return;
            }

            StopPlayerTextures();
            DungeonEventCharacter PreviousCharacter = MainCharacter;
            MainCharacter = new DungeonEventCharacter(Definition, Host.GetEventModel(Definition.PackPath, Definition.ModelName));
            if (PreviousCharacter != null)
            {
                MainCharacter.KeepMotionSets(PreviousCharacter);
                PreviousCharacter.ReleaseTextures();
                MainCharacter.IsShadowDrawn = PreviousCharacter.IsShadowDrawn;
                MainCharacter.FootSound = PreviousCharacter.FootSound;
            }
            else if (MainCharacterBasePackPath.Length > 0)
            {
                DungeonEventModel BaseDefinition = Dungeon.GetEventModel(MainCharacterBasePackPath, MainCharacterBaseConfigName);
                if (BaseDefinition != null)
                {
                    MainCharacter.SetBaseMotions(BaseDefinition, Host.GetEventModel(BaseDefinition.PackPath, BaseDefinition.ModelName));
                }
            }

            MainCharacter.Position = Host.GetPlayerPosition();
            MainCharacter.Rotation = new Vector3(0f, Host.GetPlayerFacing(), 0f);
        }

        /// <summary>
        /// EBSetMotion: the motions of the character, by number, from its cfg's keys; the battle starts with them.
        /// </summary>
        private void SetBattleMotions(MonsterScriptMachine CallingMachine, int A, int ArgumentCount)
        {
            DungeonEventCharacter BattleCharacter = GetCharacter(CallingMachine.GetInteger(A));
            if (BattleCharacter == null)
            {
                return;
            }

            List<MonsterMotion> ListBattleMotion = new List<MonsterMotion>();
            for (int M = 1; M < ArgumentCount; ++M)
            {
                MonsterMotion BattleMotion = BattleCharacter.FindMotion(CallingMachine.GetInteger(A + M));
                if (BattleMotion == null)
                {
                    break;
                }

                ListBattleMotion.Add(BattleMotion);
            }

            Battle.SetMotions(ListBattleMotion);
        }

        /// <summary>
        /// EdFadeIn and EdFadeOut: over Frames frames (at once when negative), in the colour of the arguments, black by default. A fade
        /// started over a fade carries on from its darkness.
        /// </summary>
        private void StartFade(bool IsFadeIn, int Frames, MonsterScriptMachine CallingMachine, int A, int ArgumentCount)
        {
            Color NewFadeColor = Color.Black;
            if (ArgumentCount == 4)
            {
                NewFadeColor = new Color(CallingMachine.GetInteger(A + 1), CallingMachine.GetInteger(A + 2), CallingMachine.GetInteger(A + 3));
            }

            StartFade(IsFadeIn, Frames, NewFadeColor);
        }

        /// <summary>
        /// A black fade in over Frames frames, as a script's _FADE_IN, for what the screen runs after a script (the floor start's fade in).
        /// </summary>
        public void FadeIn(int Frames)
        {
            StartFade(true, Frames, Color.Black);
        }

        /// <summary>
        /// EditInit's fade in (EdFadeIn(128) in the color of the last fade), which runs as the map's first program starts.
        /// </summary>
        public void SetArrivalFade(Color LastFadeColor)
        {
            ArrivalFadeColor = LastFadeColor;
            IsArrivalFadePending = true;
        }

        /// <summary>
        /// EdFadeOut: a black fade out over Frames frames, for the doors.
        /// </summary>
        public void FadeOut(int Frames)
        {
            StartFade(false, Frames, Color.Black);
        }

        /// <summary>
        /// The fade asked last has reached its end.
        /// </summary>
        public bool IsFadeOver()
        {
            return IsFadeDone;
        }

        /// <summary>
        /// A fade runs or holds the screen dark.
        /// </summary>
        public bool HasFade()
        {
            return FadeDirection != 0 || FadeLevel > 0f;
        }

        /// <summary>
        /// A message of the map's talk messages (EditMes1), for the villagers' talks.
        /// </summary>
        public DungeonEventMessage MakeTalkMessage(int MessageNumber)
        {
            short[] ArrayCode = null;
            if (ArrayTalkMessage != null)
            {
                ArrayCode = MonsterScript.ReadMessageCodes(ArrayTalkMessage, 0, MessageNumber);
            }

            if (ArrayCode == null)
            {
                ArrayCode = new short[0];
            }

            string[] ArrayCharacterName = new string[CharacterCount];
            for (int C = 0; C < CharacterCount; ++C)
            {
                ArrayCharacterName[C] = Host.GetCharacterName(C);
            }

            return new DungeonEventMessage(ArrayCode, string.Empty, ArrayCharacterName);
        }

        private void StartFade(bool IsFadeIn, int Frames, Color NewFadeColor)
        {
            if (FadeDirection == 0 || Frames < 0)
            {
                FadeLevel = 0f;
                if (IsFadeIn)
                {
                    FadeLevel = FullFade;
                }
            }

            FadeDirection = -1;
            if (IsFadeIn)
            {
                FadeDirection = 1;
            }

            IsFadeDone = false;
            FadeStep = 0f;
            if (Frames > 0)
            {
                FadeStep = FullFade / Frames;
            }
            else if (Frames == 0)
            {
                FadeStep = FullFade;
            }

            FadeColor = NewFadeColor;
        }

        private void RemoveCharacter(int Index)
        {
            if (ArrayCharacter[Index] != null)
            {
                ArrayCharacter[Index].ReleaseTextures();
                ArrayCharacter[Index] = null;
            }
        }

        /// <summary>
        /// A character of the active file buffer's pack from one of its cfg members. A cfg the import did not read gives no character.
        /// </summary>
        private DungeonEventCharacter LoadCharacter(string ConfigName)
        {
            DungeonEventModel Definition = Dungeon.GetEventModel(ArrayFileBuffer[ActiveFileBuffer], ConfigName);
            if (Definition == null)
            {
                return null;
            }

            return new DungeonEventCharacter(Definition, Host.GetEventModel(Definition.PackPath, Definition.ModelName));
        }

        /// <summary>
        /// EdEventStep's sync_camera_ref_chara: the camera's reference at the character's place plus the offset, 0.8 of its body height up.
        /// </summary>
        private void FollowCameraCharacter()
        {
            if (CameraCharacter == NoCameraCharacter)
            {
                return;
            }

            Vector3 Reference;
            float BodyHeight;
            DungeonEventCharacter FollowedCharacter = GetCharacter(CameraCharacter);
            if (FollowedCharacter != null && CameraCharacter != MainCharacterNumber)
            {
                // The event models keep no BODY_SIZE: their reference stays at their feet.
                Reference = FollowedCharacter.Position;
                BodyHeight = 0f;
            }
            else if (CameraCharacter == MainCharacterNumber)
            {
                Reference = Host.GetPlayerPosition();
                BodyHeight = Host.GetPlayerBodyHeight();
            }
            else
            {
                return;
            }

            CameraLookAt = Reference + CameraCharacterOffset + new Vector3(0f, CameraCharacterHeightShare * BodyHeight, 0f);
            CameraLookAtTarget = CameraLookAt;
        }

        /// <summary>
        /// EdEventStep's sync_camera_ref_obj and sync_camera_pos_obj: the camera looks at the one object's place, plus the offset, and stands at
        /// the other's.
        /// </summary>
        private void FollowCameraHandles()
        {
            Vector3 HandlePosition;
            if (GetHandlePosition(CameraReferenceHandle, out HandlePosition))
            {
                CameraLookAt = HandlePosition + CameraReferenceOffset;
                CameraLookAtTarget = CameraLookAt;
            }

            if (GetHandlePosition(CameraPositionHandle, out HandlePosition))
            {
                CameraEye = HandlePosition;
                CameraEyeTarget = CameraEye;
            }
        }

        /// <summary>
        /// get_obj_world_pos: where the handle's frame of a character or of the map stands. False for a handle that names neither.
        /// </summary>
        private bool GetHandlePosition(int Handle, out Vector3 HandlePosition)
        {
            HandlePosition = Vector3.Zero;
            if (Handle < 0 || Handle >= HandleCount)
            {
                return false;
            }

            if (ArrayHandlePart[Handle] != NoHandlePart)
            {
                HandlePosition = Host.GetMapPartWorldPosition(ArrayHandlePart[Handle], ArrayHandleObjectName[Handle]);
                return true;
            }

            if (ArrayHandleCharacter[Handle] == NoCharacter)
            {
                if (ArrayHandleObjectName[Handle].Length == 0)
                {
                    return false;
                }

                HandlePosition = Host.GetObjectPosition(ArrayHandleObjectName[Handle]);
                return true;
            }

            DungeonEventCharacter HandleCharacter = GetCharacter(ArrayHandleCharacter[Handle]);
            if (HandleCharacter == null)
            {
                return false;
            }

            HandlePosition = GetCharacterNodeWorld(HandleCharacter, ArrayHandleNode[Handle]).Translation;
            return true;
        }

        private DungeonEventCharacter GetCharacter(int Character)
        {
            if (Character == MainCharacterNumber)
            {
                return MainCharacter;
            }

            if (Character < 0 || Character >= CharacterCount)
            {
                return null;
            }

            return ArrayCharacter[Character];
        }

        private DungeonEventSprite GetSprite(int Sprite)
        {
            if (Sprite < 0 || Sprite >= DungeonEventSprite.SpriteCount)
            {
                return null;
            }

            return ArraySprite[Sprite];
        }

        private DungeonActionSequence GetSequence(int Sequence)
        {
            if (Sequence < 0 || Sequence >= SequenceCount)
            {
                return null;
            }

            return ArraySequence[Sequence];
        }

        /// <summary>
        /// The main character (-1) is Toan himself; the others are the script's characters.
        /// </summary>
        /// <summary>
        /// The character a scene sync names: the main character for -1, else the event character of that number.
        /// </summary>
        private DungeonEventCharacter GetSceneSyncCharacter(int Character)
        {
            if (Character == MainCharacterNumber)
            {
                return MainCharacter;
            }

            return GetCharacter(Character);
        }

        private void SetCharacterPosition(int Character, Vector3 Position)
        {
            if (Character == MainCharacterNumber)
            {
                if (PlayerParent != null)
                {
                    PlayerLocalPosition = Position;
                    return;
                }

                Host.PlacePlayer(Position);
                if (MainCharacter != null)
                {
                    MainCharacter.Position = Position;
                }

                return;
            }

            DungeonEventCharacter ActiveCharacter = GetCharacter(Character);
            if (ActiveCharacter != null)
            {
                ActiveCharacter.Position = Position;
            }
        }

        private void SetCharacterRotation(int Character, Vector3 Rotation)
        {
            if (Character == MainCharacterNumber)
            {
                if (PlayerParent != null)
                {
                    PlayerLocalRotation = Rotation;
                    return;
                }

                Host.TurnPlayer(Rotation.Y);
                if (MainCharacter != null)
                {
                    MainCharacter.Rotation = Rotation;
                }

                return;
            }

            DungeonEventCharacter ActiveCharacter = GetCharacter(Character);
            if (ActiveCharacter != null)
            {
                ActiveCharacter.Rotation = Rotation;
            }
        }

        /// <summary>
        /// init_obj_anime: the animation starts on the handle from its start. Its values come in radians for a turn (the game turns them into
        /// degrees and back).
        /// </summary>
        private void StartObjectAnimation(MonsterScriptMachine CallingMachine, int A, int ArgumentCount)
        {
            int AnimationIndex = CallingMachine.GetInteger(A);
            int Handle = CallingMachine.GetInteger(A + 1);
            if (AnimationIndex < 0 || AnimationIndex >= ObjectAnimationCount || Handle < 0 || Handle >= HandleCount)
            {
                return;
            }

            DungeonObjectAnimation.Properties Property = (DungeonObjectAnimation.Properties)CallingMachine.GetInteger(A + 2);
            DungeonObjectAnimation.Modes Mode = (DungeonObjectAnimation.Modes)CallingMachine.GetInteger(A + 3);
            Vector3 Step = GetVector(CallingMachine, A + 4);
            Vector3 From = Vector3.Zero;
            Vector3 To = Vector3.Zero;
            if (ArgumentCount >= 10)
            {
                From = GetVector(CallingMachine, A + 7);
            }

            if (ArgumentCount >= 13)
            {
                To = GetVector(CallingMachine, A + 10);
            }

            ArrayObjectAnimation[AnimationIndex].Start(Handle, Property, Mode, Step, From, To);
        }

        private void SetHandleShown(int Handle, bool IsShown)
        {
            if (Handle < 0 || Handle >= HandleCount)
            {
                return;
            }

            if (ArrayHandlePart[Handle] != NoHandlePart)
            {
                Host.SetMapPartShown(ArrayHandlePart[Handle], ArrayHandleObjectName[Handle], IsShown);
                return;
            }

            if (ArrayHandleCharacter[Handle] == NoCharacter && ArrayHandleObjectName[Handle].Length > 0)
            {
                // A frame of the map's models taken from an object handle (_HOBJ_BT_HOBJ).
                Host.SetObjectShown(ArrayHandleObjectName[Handle], IsShown);
                return;
            }

            DungeonEventCharacter ActiveCharacter = GetCharacter(ArrayHandleCharacter[Handle]);
            if (ActiveCharacter == null)
            {
                return;
            }

            string NodeName = ArrayHandleNode[Handle];
            ActiveCharacter.ListHiddenNode.Remove(NodeName);
            if (!IsShown)
            {
                ActiveCharacter.ListHiddenNode.Add(NodeName);
            }
        }

        /// <summary>
        /// GetMes: a window's look; the events' own window for a number that has none.
        /// </summary>
        private DungeonMessageWindowSetting GetWindowSetting(int Number)
        {
            if (Number < 0 || Number >= ArrayWindowSetting.Length || ArrayWindowSetting[Number] == null)
            {
                return ArrayWindowSetting[DungeonMessageWindowSetting.EventWindow];
            }

            return ArrayWindowSetting[Number];
        }

        /// <summary>
        /// The open window takes its look, changed or not.
        /// </summary>
        private void ShowWindowSetting()
        {
            DungeonMessageWindowSetting OpenSetting = GetWindowSetting(OpenWindowNumber);
            Window.IsPageArrowShown = OpenSetting.IsPageArrowShown;
            OpenSetting.SetUpBubble(Bubble);
        }

        /// <summary>
        /// ClsMes::Step and its typing, which waits for the bubble to be whole; a window without a bubble is whole at once.
        /// </summary>
        private void UpdateMessage()
        {
            if (!Window.IsOpen)
            {
                return;
            }

            if (Bubble.IsGrown || !GetWindowSetting(OpenWindowNumber).IsBubble)
            {
                Bubble.Fade = 1f;
                Window.Update();
                return;
            }

            Bubble.Step();
        }

        /// <summary>
        /// ClsMes::AutoSet with the tick's camera, once the screen has it: a character's point is 0.85 of its body height over its feet
        /// (GetScrPosFromChar).
        /// </summary>
        public void PlaceMessage()
        {
            if (!IsBubbleUnplaced)
            {
                return;
            }

            IsBubbleUnplaced = false;
            if (IsBubbleBetweenCharacters)
            {
                FirstBubblePoint = Host.GetScreenPoint(GetBubblePoint(FirstBubbleCharacter));
                SecondBubblePoint = Host.GetScreenPoint(GetBubblePoint(SecondBubbleCharacter));
            }

            Bubble.AutoSet(FirstBubblePoint.X, FirstBubblePoint.Y, SecondBubblePoint.X, SecondBubblePoint.Y);
            Bubble.PointTail();
        }

        private Vector3 GetBubblePoint(int Character)
        {
            DungeonEventCharacter ActiveCharacter = GetCharacter(Character);
            if (ActiveCharacter == null)
            {
                return Host.GetPlayerPosition() + new Vector3(0f, BubblePointHeight * Host.GetPlayerBodyHeight(), 0f);
            }

            return ActiveCharacter.Position + new Vector3(0f, BubblePointHeight * ActiveCharacter.Definition.BodyHeight, 0f);
        }

        /// <summary>
        /// The bubble's own picture, drawn before the screen's.
        /// </summary>
        public void RenderMessage(GraphicsDevice Device, Texture2D Paper)
        {
            if (Window.IsOpen && GetWindowSetting(OpenWindowNumber).IsBubble)
            {
                Bubble.Render(Device, Paper);
            }
        }

        public void DrawMessage(CustomSpriteBatch g, BrightSkyInterface Interface)
        {
            if (Window.IsOpen)
            {
                GetWindowSetting(OpenWindowNumber).Draw(g, Interface, Window, Bubble);
            }
        }

        /// <summary>
        /// _MES_MAKE: a message of the script's own messages, or of the town map's file when it has one; on a town map, window 0 (EditMes1) takes the
        /// map's talk messages instead, and in a dungeon window 2 (BtEventMes1) those of its own file. The message already open turns its page instead.
        /// </summary>
        private void OpenMessage(int WindowNumber, int MessageNumber, string ValueText)
        {
            if (Window.IsOpen && WindowNumber == OpenWindowNumber && MessageNumber == OpenMessageNumber)
            {
                Bubble.Fade = 1f;
                if (Window.IsWaiting)
                {
                    Window.NextPage();
                }

                return;
            }

            short[] ArrayCode;
            if (WindowNumber == DungeonMessageWindowSetting.TalkWindow && ArrayTalkMessage != null)
            {
                ArrayCode = MonsterScript.ReadMessageCodes(ArrayTalkMessage, 0, MessageNumber);
            }
            else if (WindowNumber == DungeonMessageWindowSetting.LegendWindow && Host.GetLegendMessages() != null)
            {
                ArrayCode = MonsterScript.ReadMessageCodes(Host.GetLegendMessages(), 0, MessageNumber);
            }
            else if (ArrayMapMessage != null)
            {
                ArrayCode = MonsterScript.ReadMessageCodes(ArrayMapMessage, 0, MessageNumber);
            }
            else
            {
                ArrayCode = Machine.Script.ReadMessageCodes(MessageNumber);
            }

            if (ArrayCode == null)
            {
                ArrayCode = new short[0];
            }

            string[] ArrayCharacterName = new string[CharacterCount];
            for (int C = 0; C < CharacterCount; ++C)
            {
                ArrayCharacterName[C] = Host.GetCharacterName(C);
            }

            Window.Open(new DungeonEventMessage(ArrayCode, ValueText, ArrayCharacterName));
            OpenWindowNumber = WindowNumber;
            OpenMessageNumber = MessageNumber;
            ShowWindowSetting();
            int Columns;
            int Rows;
            Window.GetTextSize(out Columns, out Rows);
            Bubble.Open(Columns, Rows);
        }

        /// <summary>
        /// GetWorldPos: a script position from the world coord, turned by its Y turn.
        /// </summary>
        private Vector3 GetWorldPosition(Vector3 ScriptPosition)
        {
            return WorldOrigin + Vector3.Transform(ScriptPosition, Matrix.CreateRotationY(WorldTurn));
        }

        /// <summary>
        /// PickPieroItem: an item drawn from the list, drawn again while the dungeon's refusal chance turns it down.
        /// </summary>
        private int PickClownItem(List<int> ListItemNumber)
        {
            if (ListItemNumber.Count == 0)
            {
                return NoItem;
            }

            int Pick = 0;
            for (int D = 0; D < MaximumClownDraws; ++D)
            {
                Pick = (int)(ListItemNumber.Count * GameRandom.NextDouble());
                if (Pick >= ListItemNumber.Count)
                {
                    Pick = 0;
                }

                int Chance = (int)(100 * GameRandom.NextDouble());
                DungeonBoxItem ScriptItem = Dungeon.GetScriptItem(ListItemNumber[Pick]);
                if (ScriptItem == null || ScriptItem.RefusalRate < Chance)
                {
                    break;
                }
            }

            return ListItemNumber[Pick];
        }

        private static Vector3 GetVector(MonsterScriptMachine CallingMachine, int Index)
        {
            return new Vector3(CallingMachine.GetFloat(Index), CallingMachine.GetFloat(Index + 1), CallingMachine.GetFloat(Index + 2));
        }

        private static int BoolToInteger(bool Value)
        {
            if (Value)
            {
                return 1;
            }

            return 0;
        }
    }
}
