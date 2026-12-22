using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The floor after a dungeon's random floors: a fixed map where its boss waits.
    /// The player arrives at a marker node of the map. The boss asks for a program of the dungeon script with _RUN_SCRIPT once defeated.
    /// On some, falling below a height hurts the player, and the dungeon script's restart program puts them back on the map.
    /// The fight plays its own sound set (sound/set/sndNNN.snd, the boss's monster bank) and music set (sound/bgm/bgmNNN.snd), which the dungeon
    /// script loads when the fight starts.
    /// On some, every shot makes the monster flinch, the ones that never do elsewhere too (CheckDmg's boss floors: Divine Beast Cave floor
    /// 14 and Gallery of Time floor 24, counted from 0).
    /// The script switches some objects of the map on or off (_SET_DRAW_FLAG, with the collision of the ones whose name ends in _a): some are
    /// off from the start, others go when the boss is defeated.
    /// Some wait for the script to place their monsters (_SET_MONSTOR_ID without a place, as the King's Curse's intro does), after the floor's
    /// start functions bring the player in as on the random floors, from the start marker by ArrivalOffset.
    /// </summary>
    public class DungeonBossFloor
    {
        public const int NoSwarm = -1;

        public readonly string PartPackPath;
        public readonly string PartConfigPath;
        public readonly string StartMarkerName;
        public readonly string MonsterPath;
        public readonly int DefeatEvent;
        public readonly int SoundSet;
        public readonly int MusicSet;
        public readonly bool ShotsAlwaysFlinch;

        /// <summary>
        /// The floor's monsters, its boss (MonsterPath) first, numbered as _SET_MONSTOR_ID takes them; and whether they wait for the script to
        /// place them, instead of standing there as the floor starts.
        /// </summary>
        public readonly List<string> ListMonsterPath;
        public bool IsPlacedByScript;

        /// <summary>
        /// Where the player arrives from the start marker, turned as it is, when HasArrivalOffset; the functions of the dungeon's script the
        /// floor's start runs first, by their offset from the start of the code, such as the Sun and Moon Temple's lift (F_26bfc).
        /// </summary>
        public bool HasArrivalOffset;
        public Vector3 ArrivalOffset;
        public readonly List<int> ListStartFunction;

        /// <summary>
        /// Objects of the map hidden from the start that the floor's start shows while a game flag is set, by flag, such as the signets on the
        /// King's Curse's stands; with every one of those flags set, the event places of ReturnProgram are switched on, unless it is NoProgram.
        /// </summary>
        public readonly Dictionary<int, string> DicShownObjectByGameFlag;
        public int ReturnProgram;

        /// <summary>
        /// The monster of ListMonsterPath drawn as a swarm (InitBee, DungeonBeeSwarm) instead of its model, or NoSwarm: the King's Curse's spirit.
        /// </summary>
        public int SwarmModelNumber;

        /// <summary>
        /// Where the player arrives, and facing where, when the fight's cutscene leaves them away from the start marker.
        /// </summary>
        public bool HasStartPosition;
        public Vector3 StartPosition;
        public float StartFacing;

        /// <summary>
        /// The program of the dungeon script the floor's start runs, or DungeonInterludeFloor.NoProgram: such as the Shipwreck's program 199,
        /// which hides the floor's title before the Ice Queen's fight.
        /// </summary>
        public int StartProgram;

        /// <summary>
        /// The scene the floor's start jumps to while ArrivalSceneFlag is not set and the game's story number 0 is below ArrivalSceneStory,
        /// or NoScene: program 100 sends the player arriving at the Ice Queen's floor without having seen her to map 45's event 303. The
        /// scenes set the flag, and the floor's start clears it once the floor is up.
        /// </summary>
        public int ArrivalSceneMap;
        public int ArrivalSceneEvent;
        public int ArrivalSceneFlag;
        public int ArrivalSceneStory;

        /// <summary>
        /// Whether the boss's defeat runs the defeat program (DefeatEvent) of the dungeon's script, as the Ice Queen's cutscene and the scene it
        /// jumps to; otherwise the boss leaves at once.
        /// </summary>
        public bool IsDefeatProgramRun;

        /// <summary>
        /// Whether falling hurts: below FallHeight the player loses FallDamage and is put back at FallReturnPosition.
        /// </summary>
        public bool HasFallRule;
        public float FallHeight;
        public int FallDamage;
        public Vector3 FallReturnPosition;

        /// <summary>
        /// The objects of the map, by node or collision object name, hidden from the start, and those hidden once the boss is defeated.
        /// </summary>
        public readonly List<string> ListHiddenObjectName;
        public readonly List<string> ListDefeatHiddenObjectName;

        /// <summary>
        /// The objects of the map its scripts turn or move, shown from the start, such as the church doors the Ice Queen's defeat opens.
        /// </summary>
        public readonly List<string> ListTurnedObjectName;

        /// <summary>
        /// Program 100's boss block by game flags (Minotaur Joe's Coliseum): once DefeatFlag is set the boss's objects and map characters hide
        /// and its programs go off; else, once any of ListOpenFlag is set (the fight started, the ticket given), objects start turned, the
        /// item events of ListOpenHeldProgram take no more items and the programs of ListOpenOnProgram switch on.
        /// </summary>
        public int DefeatFlag;
        public readonly List<string> ListDefeatFlagHiddenObjectName;
        public readonly List<int> ListDefeatFlagHiddenMapNpc;
        public readonly List<int> ListDefeatFlagOffProgram;
        public readonly List<int> ListOpenFlag;
        public readonly Dictionary<string, Vector3> DicOpenObjectTurn;
        public readonly List<int> ListOpenHeldProgram;
        public readonly List<int> ListOpenOnProgram;
        public const int NoFlag = -1;

        /// <summary>
        /// Where the floor's start moves objects of the map from their place (Dran's door, 56 down), then what each game flag set changes, in
        /// order. From story number (game int 0) DefeatStory on, unless NoStory, the objects are back at their start and the programs of
        /// ListDefeatFlagOffProgram are off, as with DefeatFlag.
        /// </summary>
        public readonly Dictionary<string, Vector3> DicStartObjectOffset;
        public readonly List<DungeonBossFlagState> ListFlagState;
        public int DefeatStory;

        /// <summary>
        /// Whether the floor plays the dungeon's own music and sounds until the fight's scene loads SoundSet and MusicSet (_LOAD_SOUND_SET and
        /// _LOAD_BGM).
        /// </summary>
        public bool IsFightSoundLoadedByScript;

        /// <summary>
        /// Program 100's stage machine on the Gallery of Time's floor 25: the stages after this one (2, 3, ...), each a floor of its own with
        /// its map, monsters, sounds, music and start program. Game int StageIntFlag counts the stage; a fresh arrival starts at 1 unless
        /// StageKeptFlag is set (a stage was just won, its defeat program bringing the player back), and the flag is cleared as the stage is
        /// chosen. While the int is still 0 the floor's first arrival jumps to FirstVisitSceneMap instead, the int set to 1. StageStory, unless
        /// NoStory, is the story number (game int 0) the stage sets as it starts (600 before the ending).
        /// </summary>
        public readonly List<DungeonBossFloor> ListNextStage;
        public int StageIntFlag;
        public int StageKeptFlag;
        public int FirstVisitSceneMap;
        public int StageStory;
        public const int NoStory = -1;

        /// <summary>
        /// The story number (game int 0) from which StartProgram no longer runs, or NoStory: the Black Knight's fight (199) runs while it is below
        /// 700, which his defeat sets; afterwards the floor stands empty.
        /// </summary>
        public int StartProgramStory;

        public DungeonBossFloor(string PartPackPath, string PartConfigPath, string StartMarkerName, string MonsterPath, int DefeatEvent, int SoundSet, int MusicSet,
            bool ShotsAlwaysFlinch)
        {
            this.PartPackPath = PartPackPath;
            this.PartConfigPath = PartConfigPath;
            this.StartMarkerName = StartMarkerName;
            this.MonsterPath = MonsterPath;
            this.DefeatEvent = DefeatEvent;
            this.SoundSet = SoundSet;
            this.MusicSet = MusicSet;
            this.ShotsAlwaysFlinch = ShotsAlwaysFlinch;
            ListMonsterPath = new List<string>();
            ListMonsterPath.Add(MonsterPath);
            IsPlacedByScript = false;
            HasArrivalOffset = false;
            ArrivalOffset = Vector3.Zero;
            ListStartFunction = new List<int>();
            DicShownObjectByGameFlag = new Dictionary<int, string>();
            ReturnProgram = DungeonInterludeFloor.NoProgram;
            SwarmModelNumber = NoSwarm;
            HasStartPosition = false;
            StartPosition = Vector3.Zero;
            StartFacing = 0f;
            StartProgram = DungeonInterludeFloor.NoProgram;
            ArrivalSceneMap = DungeonSceneMap.NoScene;
            ArrivalSceneEvent = DungeonEventScript.NoMapEvent;
            ArrivalSceneFlag = 0;
            ArrivalSceneStory = 0;
            IsDefeatProgramRun = false;
            HasFallRule = false;
            FallHeight = 0f;
            FallDamage = 0;
            FallReturnPosition = Vector3.Zero;
            ListHiddenObjectName = new List<string>();
            ListDefeatHiddenObjectName = new List<string>();
            ListTurnedObjectName = new List<string>();
            DefeatFlag = NoFlag;
            ListDefeatFlagHiddenObjectName = new List<string>();
            ListDefeatFlagHiddenMapNpc = new List<int>();
            ListDefeatFlagOffProgram = new List<int>();
            ListOpenFlag = new List<int>();
            DicStartObjectOffset = new Dictionary<string, Vector3>();
            ListFlagState = new List<DungeonBossFlagState>();
            DefeatStory = NoStory;
            IsFightSoundLoadedByScript = false;
            DicOpenObjectTurn = new Dictionary<string, Vector3>();
            ListOpenHeldProgram = new List<int>();
            ListOpenOnProgram = new List<int>();
            ListNextStage = new List<DungeonBossFloor>();
            StageIntFlag = NoFlag;
            StageKeptFlag = NoFlag;
            FirstVisitSceneMap = DungeonSceneMap.NoScene;
            StageStory = NoStory;
            StartProgramStory = NoStory;
        }

        /// <summary>
        /// The floor of a stage, counted from 1 (this one); this one for a stage it does not have.
        /// </summary>
        public DungeonBossFloor GetStage(int Stage)
        {
            if (Stage < 2 || Stage - 2 >= ListNextStage.Count)
            {
                return this;
            }

            return ListNextStage[Stage - 2];
        }

        public void SetArrivalOffset(Vector3 ArrivalOffset)
        {
            HasArrivalOffset = true;
            this.ArrivalOffset = ArrivalOffset;
        }

        public void SetStartPosition(Vector3 StartPosition)
        {
            SetStartPosition(StartPosition, 0f);
        }

        public void SetStartPosition(Vector3 StartPosition, float StartFacing)
        {
            HasStartPosition = true;
            this.StartPosition = StartPosition;
            this.StartFacing = StartFacing;
        }

        /// <summary>
        /// The objects switched on and off on this floor, those that start hidden first.
        /// </summary>
        public List<string> GetSwitchObjectNames()
        {
            List<string> ListSwitchObjectName = new List<string>(ListHiddenObjectName);
            foreach (string DefeatName in ListDefeatHiddenObjectName)
            {
                if (!ListSwitchObjectName.Contains(DefeatName))
                {
                    ListSwitchObjectName.Add(DefeatName);
                }
            }

            foreach (string TurnedName in ListTurnedObjectName)
            {
                if (!ListSwitchObjectName.Contains(TurnedName))
                {
                    ListSwitchObjectName.Add(TurnedName);
                }
            }

            foreach (string FlagHiddenName in ListDefeatFlagHiddenObjectName)
            {
                if (!ListSwitchObjectName.Contains(FlagHiddenName))
                {
                    ListSwitchObjectName.Add(FlagHiddenName);
                }
            }

            return ListSwitchObjectName;
        }

        public void SetArrivalScene(int SceneMap, int SceneEvent, int SceneFlag, int SceneStory)
        {
            ArrivalSceneMap = SceneMap;
            ArrivalSceneEvent = SceneEvent;
            ArrivalSceneFlag = SceneFlag;
            ArrivalSceneStory = SceneStory;
        }

        public void SetFallRule(float FallHeight, int FallDamage, Vector3 FallReturnPosition)
        {
            HasFallRule = true;
            this.FallHeight = FallHeight;
            this.FallDamage = FallDamage;
            this.FallReturnPosition = FallReturnPosition;
        }
    }
}
