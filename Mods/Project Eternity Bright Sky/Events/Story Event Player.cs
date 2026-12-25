using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Plays the story events of the dungeon from the game's own scripts (EdEventLoop): it runs the program a monster, a door or a floor asks for, a
    /// tick at a time, and answers the functions of its event table. The flags the story keeps stay from an event to the next.
    /// </summary>
    public class StoryEventPlayer : IScriptFunctionHost
    {
        /// <summary>
        /// EdEventInfo.skip_state: Start ends a scene in a fade of 30 ticks.
        /// </summary>
        private enum SkipSteps { None, Allowed, FadeOut }

        private const int SkipFadeTicks = 30;
        private const int MessageCount = 4;
        private const int TalkMessageIndex = 0;
        private const int BalloonSpotArguments = 5;
        private const int LanguageEnglish = 1;
        public const int SystemMessageIndex = 1;

        /// <summary>
        /// The button that starts the event of a box (MAP_EVENT_CHECK_ACTION and _ITEM).
        /// </summary>
        public const int ButtonTouch = 0;
        public const int ButtonConfirm = 1;
        public const int ButtonItem = 2;
        private const int NoButton = -1;

        /// <summary>
        /// _SET_FLOOR_INFO's flags of a floor and the one of its geostone found (DNG_FLOOR_FLAG_GEOSTONE_FOUND).
        /// </summary>
        private const int FloorFlagInfo = 5;
        private const int GeostoneFoundFlag = 0x100;

        private const int StatusCharacter = 1;
        private const int NoProgram = -1;

        /// <summary>
        /// The program of the dungeons' scripts that shows their map first.
        /// </summary>
        private const int FloorMapProgram = 1000;
        private const int PartyLockBit = 1;

        private const float PointOffLine = -1f;

        /// <summary>
        /// _GOTO_MENU's dungeon map and which of its results is the floor, 0 to stay.
        /// </summary>
        private const int MenuDungeonMap = 3;
        private const int MenuFloorResult = 2;
        private const int NoInterior = -1;

        /// <summary>
        /// _GEORAMA_FUNC's place of a house's resident in it.
        /// </summary>
        private const int GeoramaHouseResident = 1;
        private const int GeoramaBurnCheck = 3;

        /// <summary>
        /// _DNG_PAUSE: the monsters are not drawn.
        /// </summary>
        private const int PauseMonsterDraw = 0x10;

        private const float DefaultStatusBarSpeed = 0.02f;
        private const float FullByte = 255f;

        private const int SystemSoundMessage = 0x19;
        private const int SystemSoundCursor = 0;
        private const int SystemSoundDecide = 1;

        /// <summary>
        /// _GET_EVENT_DATA's kinds: the button that started the event, and the place, the part and the turn of its box.
        /// </summary>
        private const int DataFirstArgument = 3;
        private const int DataSecondArgument = 4;
        private const int DataButton = 6;
        private const int DataPlace = 8;
        private const int DataPart = 9;
        private const int DataTurn = 11;
        /// <summary>
        /// _SET_MES_ETC's kinds, _GET_PARTY_CHARA_MES_NO's for what a townsperson can do, how many choices their talk has without a shop,
        /// _SET_NPC_STATUS's status of who goes with the party, of who waits in the train and of who lives in the village, _GET_NOW_PARTY_CHARA's
        /// answer when nobody goes with the party, and how a resident stands at home.
        /// </summary>
        private const int MessageHalfWidth = 2;
        private const int MessageWindowPlace = 4;
        private const int MessageColor = 7;
        private const int MessageOutline = 8;
        private const int MessageTextPlace = 9;
        private const int WindowPlaceArguments = 6;
        private const int TalkChoiceCount = 3;
        private const int StatusNone = 0;
        private const int StatusInParty = 1;
        private const int StatusInTrain = 2;
        private const int StatusAtHome = 4;
        private const int NoAlly = -1;
        private const string ResidentMotion = "立ち";

        private const int DataCharacter = 13;
        private const int DataResident = 14;
        private const int DataSavePoint = 15;

        /// <summary>
        /// _SET_QUEST_ETC's commands: the party accepts what someone asks for, then has done it.
        /// </summary>
        private const int QuestAccept = 0;
        private const int QuestClear = 1;

        /// <summary>
        /// _CHECK_INVENT_PHOTO's kinds of subject, an idea without one, and _GET_MENU_ETC's questions about the photographer.
        /// </summary>
        private const int PhotoOfPerson = 2;
        private const int PhotoOfMonster = 3;
        private const int PhotographerLearnsScoops = 3;
        private const int PhotographerShowsScoops = 4;
        private const int PhotographerScoopTotal = 5;
        private const int PhotographerPrizes = 6;

        /// <summary>
        /// _GET_MENU_ETC's other questions: the stages of Spheda cleared, and the size of the largest fish of a kind.
        /// </summary>
        private const int SphedaStages = 0;
        private const int StickArguments = 2;
        private const int NoTreasureBox = -1;
        private const int FishRecordSize = 2;
        private const int FuncCloseDoor = 0;
        private const int FuncResetEdit = 1;
        private const float CentimetresPerMetre = 100f;
        private const int MenuKeyword = 5;
        private const int KeywordCancelled = -1;
        private const int KeywordWrong = 0;
        private const int KeywordRight = 1;
        private const int LastTownsperson = 32;
        private const int MessagePersonInfo = 3;

        /// <summary>
        /// _GET_SAVEDATA_ETC's kind with a rod before the answer: the bait on it, which this mod's rod never has.
        /// </summary>
        private const int SaveRodBait = 3;
        private const int SaveCaptionOff = 5;
        private const int SaveMonsterForm = 1;

        /// <summary>
        /// The fish charged by the electric worm in the Aquarium.
        /// </summary>
        private const int SaveElectricFish = 2;
        private const int SaveUseElectricFish = 4;
        private const int SaveRepair = 2;

        /// <summary>
        /// The system message of an item just found, and the window mode it is shown in.
        /// </summary>
        private const int ItemFoundMessage = 10;
        private const int BagFullMessage = 12;
        private const int ItemFoundMode = 4;

        /// <summary>
        /// _GOTO_DNG(dungeon, floor): the floor after this one.
        /// </summary>
        private const int FloorAfter = -1;
        private const int FirstFloor = 1;

        /// <summary>
        /// _GET_SYS_SND_ID: the menus' own sounds, which a scene plays by their number too.
        /// </summary>
        private const int SystemBankId = 1;

        /// <summary>
        /// _GET_SND_ID: the sounds every map has.
        /// </summary>
        private const int BaseBankId = 2;

        /// <summary>
        /// _SET_SAVEDATA_ETC's kind of how far the story went, how far it is in the Underground Channel, and how far a progress past the train is from
        /// its chapter (GetNowChapter).
        /// </summary>
        private const int SaveProgress = 0;
        private const int ChannelProgress = 2;
        private const int TrainProgress = 3;
        private const int ProgressBeforeChapter = 2;

        /// <summary>
        /// The counters of _SET_LOCAL_CNT (EVENT_LOCAL_NUM).
        /// </summary>
        private const int LocalCounterCount = 64;
        private const int NoLocalCounter = -1;

        /// <summary>
        /// _GOTO_MENU's save menu.
        /// </summary>
        private const int MenuSave = 7;
        private const int MenuShop = 6;
        private const int MenuWorldMove = 19;

        /// <summary>
        /// The menus of Spheda's nine holes and what theirs answers: to play or to go back to the title.
        /// </summary>
        private const int MenuSpheda = 24;
        private const int MenuExtrasSave = 26;
        private const int MenuSphedaCard = 28;
        private const int SphedaStarted = 0x12;
        private const int SphedaLeft = 0x14;

        /// <summary>
        /// The contest and the races of Palm Brinks' square.
        /// </summary>
        public StoryEventFishing Fishing;

        public readonly StoryEventScene Scene;
        public readonly StoryEventPad Pad;

        /// <summary>
        /// How far the story went (game_progress), which gives the save's chapter.
        /// </summary>
        public int GameProgress;

        /// <summary>
        /// mc_load: the map starts from a save, the party stands by its save point.
        /// </summary>
        public bool IsSaveLoaded;

        /// <summary>
        /// _SET_EXIT_FLAG: the party is beaten and leaves the dungeon once the program ends.
        /// </summary>
        public bool IsExitAsked;

        /// <summary>
        /// _RESET_CAMERA: where the dungeon's camera follows the character from once the event is over, at the distance and the height it had before when none is given.
        /// </summary>
        public bool HasFollowCamera;
        public float FollowAngle;
        public float FollowHeight;
        public float FollowDistance;
        public bool IsFollowHeightKept;

        private readonly IStoryEventStage Stage;
        private readonly BrightSky2Interface Interface;
        private readonly ActionSounds Sounds;
        private readonly ActionMusic Music;
        private readonly ActionEffects Effects;
        private readonly StoryEventVoice Voice;
        private readonly StoryEventMessage[] ArrayMessage;
        private readonly ChapterCard Card;
        public readonly StoryEventMovie Movie;
        public readonly StoryEventRaster Raster;
        public readonly StoryEventSepia Sepia;
        public readonly StoryEventStopwatch Stopwatch;

        /// <summary>
        /// EVENT_REQUEST_RESET_EDIT: the program of a door keeps the party out.
        /// </summary>
        public bool IsDoorKeptShut;

        /// <summary>
        /// The door whose program runs turns out to be closed: the player tries it all the same.
        /// </summary>
        public bool IsDoorClosed;
        private readonly Dictionary<int, int> DicFlagByNumber;
        private readonly Dictionary<int, int> DicLocalFlagByNumber;

        /// <summary>
        /// The save's short flags (_SET_CNT): how far the longer parts of the story went, such as the swamp's.
        /// </summary>
        private readonly Dictionary<int, int> DicCounterByNumber;

        /// <summary>
        /// The townspeople who joined the party and what they asked for.
        /// </summary>
        public readonly TownspeopleRecord Recruits;

        /// <summary>
        /// _SET_MENU_ETC: what the script asks the player to type, its question, and what came of it.
        /// </summary>
        private string KeywordTopic;
        private string Keyword;
        private int KeywordResult;
        private int SphedaResult;

        /// <summary>
        /// _GET_MONSTER_TALK_DATA: the monster the running event talks with, null for the other events, and its number among the characters.
        /// </summary>
        private const int MonsterTalkCharacter = 100;
        private ActionMonster MonsterTalker;

        /// <summary>
        /// _SET_TALK_CAMERA: where the camera of a talk stands, from the middle of the two, by the way the first looks.
        /// </summary>
        private static readonly Vector3 TalkCameraOffset = new Vector3(105f, 32.5f, -28.5f);
        private static readonly Vector3 TalkCameraHeight = new Vector3(0f, 30f, 0f);
        private readonly List<int> ListPartyMember;
        private readonly List<int> ListUnknownFunction;

        private MonsterScriptMachine Machine;
        private StoryEventTexts Texts;
        private StoryEventTexts TalkTexts;
        public string BaseSoundBank;
        private string ScriptName;
        private string NextScriptName;
        private int NextProgram;

        /// <summary>
        /// The finished room whose map the script loads (_LOAD_DUNGEON_MAP_FILE) before the script that goes on there, or null.
        /// </summary>
        private BossRoom NextRoom;

        /// <summary>
        /// The map of the town a floor's script loads, or null, and whether a map of the town loads the one of the floor the party is on.
        /// </summary>
        private TownRoom NextTownRoom;
        private bool IsFloorMapNext;

        /// <summary>
        /// _SET_LOCAL_CNT's counters, and _REGISTER_VILLAGER: which of the townspeople each character of the map is.
        /// </summary>
        private readonly int[] ArrayLocalCounter;
        private readonly Dictionary<int, int> DicVillagerByCharacter;
        private readonly Random EventRandom;

        /// <summary>
        /// _SET_KEEP_TIME: a time a scene leaves for the next one.
        /// </summary>
        private float KeptTime;
        private int PauseBits;
        private int LoadedMusic;
        private int NextFloor;
        private SkipSteps SkipStep;

        /// <summary>
        /// The scene the program started (_INIT_DRAMA_SCENE), by its place among those of the script, from 1.
        /// </summary>
        public int SceneNumber;

        /// <summary>
        /// The program started a scene since the last TakeSceneStart.
        /// </summary>
        private bool IsSceneStarted;
        private bool _IsRunning;
        private bool _IsPartyLocked;

        /// <summary>
        /// The ambience _LOAD_SOUND took for the scenes of the map, empty for the map's own.
        /// </summary>
        private string SceneAmbience;

        /// <summary>
        /// _SET_SKIP_FCOL: the colour a skipped scene fades to.
        /// </summary>
        private Vector3 SkipFadeColor;

        /// <summary>
        /// The characters stay in the map from an event to the next, as in the town.
        /// </summary>
        private bool AreCharactersKept;

        /// <summary>
        /// The box the event started from, null for none, with the button pressed in it, and the script's variable waiting for a chosen item.
        /// </summary>
        private GridPlacedEvent EventBox;
        private int EventButton;
        private int ItemAnswerSlot;
        private int ChosenFloor;

        /// <summary>
        /// The number of a place's effect, which its scripts keep for themselves.
        /// </summary>
        private const int NoMapEffect = -1;
        private int MapEffectNumber;

        /// <summary>
        /// The character of the map the player talks to, and the message of an item found outside of a script.
        /// </summary>
        private int TalkCharacter;

        /// <summary>
        /// The townsperson the script says the talk is with, whoever keeps their shop (_SET_EVENT_DATA), 0 for the one the character is.
        /// </summary>
        private int TalkTownsperson;

        /// <summary>
        /// Which of the map's save points the party is at (EVENT_DATA_GAMEOBJ_NO).
        /// </summary>
        private int SavePointNumber;
        private bool IsItemNotice;

        public StoryEventPlayer(IStoryEventStage Stage, BrightSky2Interface Interface, MessageWindow Window, Texture2D Sheet, ActionSounds Sounds,
            ActionMusic Music, ActionEffects Effects, DarkCloud2MoviePlayer Movies)
        {
            this.Stage = Stage;
            this.Interface = Interface;
            this.Sounds = Sounds;
            this.Music = Music;
            this.Effects = Effects;
            Scene = new StoryEventScene(Stage);
            Pad = new StoryEventPad();
            Voice = new StoryEventVoice(Sounds);
            Card = new ChapterCard(Interface, Sounds, Voice);
            Movie = new StoryEventMovie(Movies, Interface, Scene.Fade);
            Raster = new StoryEventRaster();
            Sepia = new StoryEventSepia();
            Stopwatch = new StoryEventStopwatch(Interface, Window);
            IsDoorKeptShut = false;
            IsDoorClosed = false;
            ArrayMessage = new StoryEventMessage[MessageCount];
            for (int M = 0; M < MessageCount; ++M)
            {
                float LetterSpeed = StoryEventMessage.WholeTextSpeed;
                if (M == TalkMessageIndex)
                {
                    LetterSpeed = StoryEventMessage.TalkDrawSpeed;
                }

                ArrayMessage[M] = new StoryEventMessage(Interface, Window, Sheet, LetterSpeed);
            }

            DicFlagByNumber = new Dictionary<int, int>();
            DicLocalFlagByNumber = new Dictionary<int, int>();
            DicCounterByNumber = new Dictionary<int, int>();
            Recruits = new TownspeopleRecord();
            KeywordTopic = string.Empty;
            Keyword = string.Empty;
            KeywordResult = KeywordCancelled;
            ListPartyMember = new List<int>();
            ListPartyMember.Add(ActionCharacter.CharacterMax);
            ListUnknownFunction = new List<int>();
            Machine = null;
            Texts = null;
            ScriptName = string.Empty;
            NextScriptName = string.Empty;
            NextProgram = NoProgram;
            NextRoom = null;
            NextTownRoom = null;
            IsFloorMapNext = false;
            ArrayLocalCounter = new int[LocalCounterCount];
            DicVillagerByCharacter = new Dictionary<int, int>();
            EventRandom = new Random();
            KeptTime = 0f;
            PauseBits = 0;
            LoadedMusic = 0;
            NextFloor = 0;
            SkipStep = SkipSteps.None;
            _IsRunning = false;
            _IsPartyLocked = false;
            SceneAmbience = string.Empty;
            HasFollowCamera = false;
            FollowAngle = 0f;
            FollowHeight = 0f;
            FollowDistance = 0f;
            IsFollowHeightKept = false;
            SkipFadeColor = Vector3.Zero;
            AreCharactersKept = false;
            EventBox = null;
            EventButton = NoButton;
            ItemAnswerSlot = NoButton;
            ChosenFloor = 0;
            MapEffectNumber = NoMapEffect;
            TalkCharacter = 0;
            TalkTownsperson = 0;
            SavePointNumber = 0;
            IsItemNotice = false;
            GameProgress = ChannelProgress;
            IsSaveLoaded = false;
            IsExitAsked = false;
        }

        /// <summary>
        /// What the story keeps from an event to the next.
        /// </summary>
        public void Save(BinaryWriter BW)
        {
            BW.Write(GameProgress);
            BW.Write(_IsPartyLocked);
            BrightSky2SaveData.WriteNumbers(BW, ListPartyMember);
            BrightSky2SaveData.WriteValues(BW, DicFlagByNumber);
            BrightSky2SaveData.WriteValues(BW, DicCounterByNumber);
            Recruits.Save(BW);
        }

        public void Load(BinaryReader BR)
        {
            GameProgress = BR.ReadInt32();
            _IsPartyLocked = BR.ReadBoolean();
            BrightSky2SaveData.ReadNumbers(BR, ListPartyMember);
            BrightSky2SaveData.ReadValues(BR, DicFlagByNumber);
            BrightSky2SaveData.ReadValues(BR, DicCounterByNumber);
            Recruits.Load(BR);
        }

        public bool IsRunning
        {
            get
            {
                return _IsRunning;
            }
        }

        /// <summary>
        /// _SET_BIT_CTRL(1, on): the party cannot change its character.
        /// </summary>
        public bool IsPartyLocked
        {
            get
            {
                return _IsPartyLocked;
            }
        }

        public bool AreMonstersShown
        {
            get
            {
                return (PauseBits & PauseMonsterDraw) == 0;
            }
        }

        /// <summary>
        /// _SET_MONS_DRAW from outside the program: a scene of the scene editor.
        /// </summary>
        public void ShowMonsters(bool AreNowShown)
        {
            PauseBits |= PauseMonsterDraw;
            if (AreNowShown)
            {
                PauseBits &= ~PauseMonsterDraw;
            }
        }

        public int GetFlag(int FlagNumber)
        {
            return GetValue(DicFlagByNumber, FlagNumber);
        }

        public void SetFlag(int FlagNumber, int Value)
        {
            DicFlagByNumber[FlagNumber] = Value;
        }

        /// <summary>
        /// GetNowChapter: the chapter of the story, by how far it went.
        /// </summary>
        public int GetChapter()
        {
            if (GameProgress < ChannelProgress)
            {
                return 0;
            }

            if (GameProgress <= TrainProgress)
            {
                return 1;
            }

            return GameProgress - ProgressBeforeChapter;
        }

        public int GetCounter(int CounterNumber)
        {
            return GetValue(DicCounterByNumber, CounterNumber);
        }

        public void SetCounter(int CounterNumber, int Value)
        {
            DicCounterByNumber[CounterNumber] = Value;
        }

        public bool HasPartyMember(int CharacterNumber)
        {
            return ListPartyMember.Contains(CharacterNumber);
        }

        public void SetPartyMember(int CharacterNumber, bool IsJoined)
        {
            ListPartyMember.Remove(CharacterNumber);
            if (IsJoined)
            {
                ListPartyMember.Add(CharacterNumber);
            }
        }

        private static int GetValue(Dictionary<int, int> DicValueByNumber, int Number)
        {
            int Value;
            if (DicValueByNumber.TryGetValue(Number, out Value))
            {
                return Value;
            }

            return 0;
        }

        /// <summary>
        /// A new floor: the local flags, such as its open gates, start anew, and no box started its first event.
        /// </summary>
        public void ClearLocalFlags()
        {
            EventBox = null;
            DicLocalFlagByNumber.Clear();
        }

        /// <summary>
        /// The box the next event starts from, and the button that starts it (ButtonConfirm or ButtonItem).
        /// </summary>
        public void SetEventBox(GridPlacedEvent EventBox, int EventButton)
        {
            this.EventBox = EventBox;
            this.EventButton = EventButton;
        }

        /// <summary>
        /// The characters of the map its script made townspeople of, whom the party can talk to as to the others.
        /// </summary>
        public List<int> GetVillagerCharacters()
        {
            return new List<int>(DicVillagerByCharacter.Keys);
        }

        /// <summary>
        /// The seat of a passenger of the train is empty while the passenger goes along with the party.
        /// </summary>
        public void ShowPassenger(int TownspersonNumber, bool IsSeated)
        {
            foreach (KeyValuePair<int, int> ActiveVillager in DicVillagerByCharacter)
            {
                if (ActiveVillager.Value == TownspersonNumber)
                {
                    Scene.GetCharacter(ActiveVillager.Key).IsActive = IsSeated;
                }
            }
        }

        /// <summary>
        /// The character of the map the next event is a talk with (event_data.chara_slot).
        /// </summary>
        public void SetTalkCharacter(int TalkCharacter)
        {
            this.TalkCharacter = TalkCharacter;
            TalkTownsperson = 0;
        }

        public void SetSavePoint(int SavePointNumber)
        {
            this.SavePointNumber = SavePointNumber;
        }

        /// <summary>
        /// What the people of the town say in this chapter (event/talk/npc_talk_c8_1.txt), which their scripts take their lines from.
        /// </summary>
        public void LoadTalkTexts()
        {
            TalkTexts = new StoryEventTexts(BrightSky2Content.DataPath + BrightSky2Content.GetTalkTextPath(GetChapter()));
        }

        public StoryEventMessage GetMessage(int MessageIndex)
        {
            return ArrayMessage[MessageIndex];
        }

        public bool IsTourRunning()
        {
            return Stage.GetPartyFishing().Tour.GetRunningTour() != DarkCloud2Tour.Tours.None;
        }

        /// <summary>
        /// The item chosen for the script that waits for it, 0 or less for none.
        /// </summary>
        public void EndItemChoice(int ItemNumber)
        {
            Machine.SetIntegerAt(ItemAnswerSlot, ItemNumber);
        }

        /// <summary>
        /// The script of a floor, starting anew, whose programs its monsters and its event boxes start.
        /// </summary>
        public void SetScript(string NewScriptName)
        {
            ScriptName = NewScriptName;
            Machine = null;
            Stopwatch.Reset();
            MapEffectNumber = NoMapEffect;
            MonsterScript Script = Stage.LoadEventScript(ScriptName);
            if (Script != null)
            {
                Machine = new MonsterScriptMachine(Script);
            }
        }

        public bool HasProgram(int Program)
        {
            return Machine != null && Machine.HasProgram(Program);
        }

        /// <summary>
        /// EventScriptSetup: the program starts with a camera where the dungeon's is.
        /// </summary>
        /// <summary>
        /// A talk of Monica's monster form with a monster, by the script (event 1150).
        /// </summary>
        public void StartMonsterTalk(int Program, ActionMonster MonsterTalker, Vector3 CameraPosition, Vector3 CameraReference)
        {
            this.MonsterTalker = MonsterTalker;
            Start(Program, CameraPosition, CameraReference);
        }

        public void Start(int Program, Vector3 CameraPosition, Vector3 CameraReference)
        {
            if (!HasProgram(Program))
            {
                return;
            }

            _IsRunning = true;
            HasFollowCamera = false;
            PauseBits = 0;
            NextFloor = 0;
            NextRoom = null;
            NextTownRoom = null;
            IsFloorMapNext = false;
            NextProgram = NoProgram;
            NextScriptName = string.Empty;
            SkipStep = SkipSteps.None;
            IsSceneStarted = false;
            Pad.Clear();
            CloseMessages();
            Scene.ClearOrders();
            LeaveCharacters();
            if (MonsterTalker != null)
            {
                Scene.AddMonster(MonsterTalkCharacter, MonsterTalker);
            }

            Scene.Fade.Clear();
            Scene.SetCamera(CameraPosition, CameraReference);
            SkipFadeColor = Vector3.Zero;
            Scene.ResetProjection();
            Machine.Run(Program, this, null);
            CheckRuntimeError();
        }

        /// <summary>
        /// The message of an item found without a script, until Confirm closes it.
        /// </summary>
        public void StartItemNotice(string ItemName, Vector3 CameraPosition, Vector3 CameraReference)
        {
            StartNotice(ItemFoundMessage, ItemName, CameraPosition, CameraReference);
        }

        /// <summary>
        /// The bag has no room for what a treasure box holds.
        /// </summary>
        public void StartFullNotice(Vector3 CameraPosition, Vector3 CameraReference)
        {
            StartNotice(BagFullMessage, string.Empty, CameraPosition, CameraReference);
        }

        private void StartNotice(int MessageNumber, string ItemName, Vector3 CameraPosition, Vector3 CameraReference)
        {
            HasFollowCamera = false;
            Scene.SetCamera(CameraPosition, CameraReference);
            Scene.ResetProjection();
            Pad.Clear();
            CloseMessages();
            StoryEventMessage Notice = ArrayMessage[SystemMessageIndex];
            Notice.SetPreset(ItemFoundMode);
            Notice.SetWindowMode(ItemFoundMode);
            Notice.SetName(1, ItemName);
            Notice.SetText(Stage.GetSystemMessage(MessageNumber));
            IsItemNotice = true;
            _IsRunning = true;
        }

        private void StepItemNotice()
        {
            StoryEventMessage Notice = ArrayMessage[SystemMessageIndex];
            Notice.Step();
            if (Pad.IsConfirmPressed && Notice.GetStatus() == StoryEventMessage.StatusShown)
            {
                IsItemNotice = false;
                _IsRunning = false;
                CloseMessages();
            }

            Pad.Clear();
        }

        /// <summary>
        /// A map starts with its own music (NoMusic for none), and keeps the characters of its events or not.
        /// </summary>
        public void SetMap(int MapMusic, bool AreCharactersKept)
        {
            LoadedMusic = MapMusic;
            SceneAmbience = string.Empty;
            this.AreCharactersKept = AreCharactersKept;
        }

        /// <summary>
        /// Whether the characters stay in the map between two events: as the map asks, or for a game of Spheda.
        /// </summary>
        public bool AreCharactersStaying()
        {
            return AreCharactersKept || Scene.Spheda.IsPlaying;
        }

        /// <summary>
        /// Between two events the characters go, or stay where they are with nothing holding them.
        /// </summary>
        private void LeaveCharacters()
        {
            Scene.Origin.Clear();
            if (AreCharactersStaying())
            {
                Scene.ClearHandles();
            }
            else
            {
                Scene.ClearCharacters();
            }
        }

        /// <summary>
        /// The floor changes under the event: nothing of it stays but its flags and its fade.
        /// </summary>
        public void Stop()
        {
            MonsterTalker = null;
            DicVillagerByCharacter.Clear();
            Scene.ClearOrders();
            Scene.Origin.Clear();
            _IsRunning = false;
            Voice.Stop();
            Card.Stop();
            Movie.Stop();
            Raster.Clear();
            Sepia.Dispose();
            CloseMessages();
            Scene.ClearOrders();
            Scene.ClearCharacters();
        }

        private void CloseMessages()
        {
            for (int M = 0; M < MessageCount; ++M)
            {
                ArrayMessage[M].Clear();
            }
        }

        private void CheckRuntimeError()
        {
            if (Machine.RuntimeError != string.Empty)
            {
                Stage.AddEventError(ScriptName + ": " + Machine.RuntimeError);
                Finish();
            }
        }

        /// <summary>
        /// EdEventLoop, once a tick: the script goes on to its next wait, then the scene moves.
        /// </summary>
        public void Step()
        {
            if (!_IsRunning)
            {
                return;
            }

            if (IsItemNotice)
            {
                StepItemNotice();
                return;
            }

            if (Card.IsShown)
            {
                Card.Step();
                Pad.Clear();
                return;
            }

            if (Movie.IsShown)
            {
                Movie.Step(Pad);
                Pad.Clear();
                return;
            }

            StepSkip();
            Machine.Resume(this, null);
            CheckRuntimeError();
            if (!_IsRunning)
            {
                SetWaitingScript();
                return;
            }

            Pad.Clear();
            Scene.Step(Sounds);
            Raster.Step();
            Voice.Step();
            for (int M = 0; M < MessageCount; ++M)
            {
                ArrayMessage[M].Step();
            }

            if (NextScriptName != string.Empty)
            {
                StartNextScript();
            }
            else if (Machine.IsEnd)
            {
                Finish();
            }
        }

        /// <summary>
        /// A script loaded as the event ends waits for the floor's next event.
        /// </summary>
        private void SetWaitingScript()
        {
            if (NextScriptName != string.Empty)
            {
                SetScript(NextScriptName);
                NextScriptName = string.Empty;
            }
        }

        /// <summary>
        /// EVENT_REQUEST_LOAD_SCRIPT: another script takes the event on; without a program it only waits for the next event.
        /// </summary>
        private void StartNextScript()
        {
            string LoadedScript = NextScriptName;
            NextScriptName = string.Empty;
            SetScript(LoadedScript);
            if (NextProgram == NoProgram)
            {
                Finish();
                return;
            }

            if (HasProgram(NextProgram))
            {
                IsSceneStarted = false;
                Machine.Run(NextProgram, this, null);
                CheckRuntimeError();
            }
            else
            {
                Finish();
            }
        }

        /// <summary>
        /// Whether the program started a scene since this was asked last.
        /// </summary>
        public bool TakeSceneStart()
        {
            bool HasStarted = IsSceneStarted;
            IsSceneStarted = false;
            return HasStarted;
        }

        /// <summary>
        /// The name of the script, such as g02 for a map or d03 for a dungeon.
        /// </summary>
        public string GetScriptName()
        {
            return ScriptName;
        }

        /// <summary>
        /// A scene of the scene editor played in place of the program's own: the script goes on as after a scene the player skipped, from a dark screen. The moves
        /// its own scene had begun are given up.
        /// </summary>
        public void PassScene()
        {
            Scene.ClearOrders();
            Scene.Fade.FadeOut(1, SkipFadeColor);
            Scene.Fade.Step();
            LeaveScene();
        }

        private void LeaveScene()
        {
            SkipStep = SkipSteps.None;
            CloseMessages();
            Voice.Stop();
            Machine.Skip(this, null);
        }

        private void StepSkip()
        {
            if (SkipStep == SkipSteps.Allowed && Pad.IsStartPressed)
            {
                Scene.Fade.FadeOut(SkipFadeTicks, SkipFadeColor);
                SkipStep = SkipSteps.FadeOut;
            }
            else if (SkipStep == SkipSteps.FadeOut && Scene.Fade.IsEnd)
            {
                LeaveScene();
            }
        }

        /// <summary>
        /// The program of the event is over.
        /// </summary>
        private void Finish()
        {
            _IsRunning = false;
            SkipStep = SkipSteps.None;
            PauseBits = 0;
            Voice.Stop();
            CloseMessages();
            Scene.ClearOrders();
            LeaveCharacters();
            MonsterTalker = null;
        }

        public bool IsAskingSelect()
        {
            for (int M = 0; M < MessageCount; ++M)
            {
                if (ArrayMessage[M].IsAskingSelect())
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The words of the event over its picture, which View and Projection show: a balloon points at who speaks in it.
        /// </summary>
        public void DrawMessages(CustomSpriteBatch g, Matrix View, Matrix Projection)
        {
            if (Card.IsShown)
            {
                Card.Draw(g);
                return;
            }

            for (int M = 0; M < MessageCount; ++M)
            {
                if (Movie.AreCaptionsHidden && Voice.IsPlaying && ArrayMessage[M].WindowMode == StoryEventMessage.ModeSubtitle)
                {
                    continue;
                }

                ArrayMessage[M].Draw(g, Voice.IsPlaying, View, Projection);
            }
        }

        /// <summary>
        /// The scene's fade over everything but its words.
        /// </summary>
        public void DrawFade(CustomSpriteBatch g)
        {
            float Opacity = Scene.Fade.Opacity;
            if (Opacity <= 0f)
            {
                return;
            }

            Interface.Begin(g, false);
            Interface.FillBox(g, 0, 0, BrightSky2Interface.ScreenWidth, BrightSky2Interface.ScreenHeight, new Color(Scene.Fade.CoverColor) * Opacity);
            g.End();
        }

        private static int GetFlag(bool IsSet)
        {
            if (IsSet)
            {
                return 1;
            }

            return 0;
        }

        private static Vector3 GetVector(MonsterScriptMachine Machine, int Index)
        {
            return new Vector3(Machine.GetFloat(Index), Machine.GetFloat(Index + 1), Machine.GetFloat(Index + 2));
        }

        private static Vector3 GetReferencedVector(MonsterScriptMachine Machine, int Index)
        {
            return new Vector3(Machine.GetReferencedFloat(Index), Machine.GetReferencedFloat(Index + 1), Machine.GetReferencedFloat(Index + 2));
        }

        private static void SetVector(MonsterScriptMachine Machine, int Index, Vector3 Value)
        {
            Machine.SetFloat(Index, Value.X);
            Machine.SetFloat(Index + 1, Value.Y);
            Machine.SetFloat(Index + 2, Value.Z);
        }

        public void CallScriptFunction(MonsterScriptMachine Machine, int Function, int FirstArgument, int ArgumentCount, MonsterScriptContext Context)
        {
            if (Fishing.Call(Machine, Function, FirstArgument, ArgumentCount)
                || Scene.CallFunction(Machine, Function, FirstArgument, ArgumentCount) || CallEventFunction(Machine, Function, FirstArgument, ArgumentCount)
                || CallMessageFunction(Machine, Function, FirstArgument, ArgumentCount) || CallSoundFunction(Machine, Function, FirstArgument, ArgumentCount)
                || CallMapFunction(Machine, Function, FirstArgument, ArgumentCount) || CallItemFunction(Machine, Function, FirstArgument, ArgumentCount)
                || CallFloorFunction(Machine, Function, FirstArgument, ArgumentCount) || CallControlFunction(Machine, Function, FirstArgument)
                || CallDungeonFunction(Machine, Function, FirstArgument, ArgumentCount) || CallEffectFunction(Machine, Function, FirstArgument, ArgumentCount)
                || IsLoadFunction(Function))
            {
                return;
            }

            if (!ListUnknownFunction.Contains(Function))
            {
                ListUnknownFunction.Add(Function);
                Stage.AddEventError("Event function " + Function + " in " + ScriptName);
            }
        }

        /// <summary>
        /// What only frees or fills the PS2's memory, loads in the background or shares out its sound channels, and the debug programs' own.
        /// </summary>
        private static bool IsLoadFunction(int Function)
        {
            switch (Function)
            {
                case 11: // _CLEAR_STACK
                case 513: // _SET_TIME_STEP_ENABLE: the hour of a map stands still
                case 526: // _SET_CAMERA_NEXT_POS: the scenes set the camera itself
                case 508: // _SET_CAMERA_NEXT_REF
                case 1063: // _CTRLC_STAY
                case 1026: // _CTRLC_SET_ROT_CANCEL: the scripts turn the camera themselves
                case 1042: // _PAD_AUTO_REPEAT_OFF
                case 23: // _SET_MARKER: a mark for the makers
                case 1227: // _DNG_RUN_EVENT: the scripts only ask for -1, no event
                case 1089: // _SET_SKIP_BOTTON
                case 1094: // _SET_MAP_DRAW
                case 1087: // _LOAD_ARG: points the scene that loads them never reads
                case 12: // _ASSIGN_STACK
                case 36: // _CHECK_LOADBG_FILE(&loading): the packs are read when they are asked for
                case 609: // _SND_SE_ALL_STOP(port): the character's sounds are not held during an event
                case 664: // _SE_ALL_STOP
                case 516: // _SET_ACTIVE_CMRID and _SET_BEFORE_CMRID: the scene's camera gives way to the character's when the program ends
                case 517:
                case 492: // a sound of a sequence the game's own table of functions does not have
                case 27: // _LOAD_IMG
                case 28: // _DEL_IMG
                case 35: // _SET_LOADBG_FILE
                case 642: // _BGM_LOAD_CANCEL
                case 643: // _SOUND_LOAD_CANCEL
                case 644: // _BGM_LOAD_ENABLE
                case 645: // _SOUND_LOAD_ENABLE
                case 667: // _BGM_PLAY_ENABLE
                case 1100: // _ESM_INITIALIZE
                case 1101: // _ESM_INIT_FIX
                case 1103: // _ESM_LOAD_BASE
                case 66: // _AUTO_SET_TREASURE_BOX: the floor's boxes are placed with the floor
                case 552: // _SET_AI(on, character): nobody walks in the town
                case 1242: // _DELETE_VILLAGER: those who leave once their quest is over
                case 1266: // _AUTO_CHENGE_BGM_VOL
                case 85: // _SET_MOTION_BLUR
                case 112: // _SHADOW_CLIP_OFF: the shadows are never cut here
                case 650: // _LOAD_BGM_PACK
                case 1110: // _ESM_LOAD_BASE_PACK
                case 656: // _SND_IN_REVERB
                case 666: // _BGM_PLAY_CANCEL
                case 219: // _MES_SET_BUFF: the system's texts are always at hand
                case 660: // _GET_ACTIVE_BGM_STATUS
                case 1093: // _DNG_COLLISION_ALL_CLR
                case 1079: // _SET_CHARA_CHANGE_FLAG: the party's menu opens for who joined it
                case 1080: // _SET_CHARA_CHANGE_MASK
                case 1098: // _CANCEL_LOAD_VILLAGER
                case 1099: // _CANCEL_NOW_LOADING
                case 34: // _GOTO_SELECT_PARTY: the party's menu opens for who joined it
                case 657: // _SND_STOP_SRC: the map's own sounds stop with the map
                case 1229: // _INIT_SEPIA
                case 1210: // _RESET_SUBJECT_COUNTER
                case 1219: // _SET_FLOOR_EPISODE
                case 61: // _GOTO_DNG_MAP: the way on already chose the floor
                case 519: // _DNGMAP_LOAD: the floors are not picked on the dungeon's map
                case 520: // _DNGMAP_DELETE
                case 521: // _DNGMAP_MOVE_PIECE
                case 522: // _DNGMAP_ONOFF
                case 523: // _DNGMAP_SET_FADE
                case 1036: // _DNG_SET_PREV_FLOOR
                case 1223: // _ADD_FUSION_POINT
                case 1243: // _DNG_SET_WEATHER: the floor's own map has its weather
                case 1253: // _DNG_FLOOR_INIT
                case 600: // _SND_INIT_PORT
                case 1233: // _UNLOCK_STACK
                case 1234: // _RESET_EVENT_TRG
                case 123: // _SET_CHARA_EX_SOUNDID: a character's own sounds come with its pack
                case 124: // _ACTCHR_SOUND_INFO_COPY
                case 575: // _EYE_VIEW_DRAW_ON_OFF
                case 1265: // _DNG_EFFECT_ALL_CLEAR: the shots leave with the room
                case 1273: // _PAUSE_ENABLE_FLAG
                case 1030: // _SWE_INIT: the trails of the weapons of a scene
                case 1032: // _SWE_SET_TEXTURE
                case 1033: // _SWE_START_EFFECT
                    return true;

                default:
                    return false;
            }
        }

        private bool CallEventFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 1: // _GET_PADDOWN(&bits)
                    Machine.SetInteger(A, Pad.GetDirectionBits());
                    return true;

                case 3: // _GET_APAD(&x, &y), or of both sticks for a question, whose directions are read by _GET_PADDOWN
                    if (ArgumentCount == StickArguments)
                    {
                        Machine.SetFloat(A, Pad.StickX);
                        Machine.SetFloat(A + 1, Pad.StickY);
                        return true;
                    }

                    for (int G = 0; G < ArgumentCount; ++G)
                    {
                        Machine.SetFloat(A + G, 0f);
                    }

                    return true;

                case 1226: // _DNG_CHECK_BOSS_MAP(&on): whose fight's music the event stops by itself
                    Machine.SetInteger(A, 1);
                    return true;

                case 590: // _SET_OMAKE_FLAG(on): the scripts only leave the extras, with the exit flag
                    return true;

                case 1059: // _SET_EXIT_FLAG(on)
                    IsExitAsked = Machine.GetInteger(A) != 0;
                    return true;

                case 1062: // _CHK_PAD_CTRL(control, &pressed): 0 for the confirm button, 1 for the cancel one
                    if (Machine.GetInteger(A) == 0)
                    {
                        Machine.SetInteger(A + 1, GetFlag(Pad.IsConfirmPressed));
                    }
                    else
                    {
                        Machine.SetInteger(A + 1, GetFlag(Pad.IsCancelPressed));
                    }

                    return true;

                case 549: // _CHECK_BUTTON(button, &pressed)
                    Machine.SetInteger(A + 1, GetFlag(Pad.IsPressed(Machine.GetInteger(A))));
                    return true;

                case 8: // _INITIALIZE (EdEventInit)
                    Scene.ClearOrders();
                    return true;

                case 25: // _FINISH: the scene is put away, and the program goes on to its own end
                    SkipStep = SkipSteps.None;
                    Scene.ClearOrders();
                    Scene.Origin.Clear();
                    return true;

                case 13: // _SET_FLAG(flag, value)
                    SetFlag(Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    return true;

                case 15: // _SET_CNT(counter, value)
                    SetCounter(Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    return true;

                case 16: // _GET_CNT(counter, &value)
                    Machine.SetInteger(A + 1, GetCounter(Machine.GetInteger(A)));
                    return true;

                case 14: // _GET_FLAG(flag, &value)
                    Machine.SetInteger(A + 1, GetFlag(Machine.GetInteger(A)));
                    return true;

                case 80: // _SET_FADE_IN(ticks, colour)
                    Scene.Fade.FadeIn(GetFadeTicks(Machine.GetInteger(A)), StoryEventScene.GetFadeTint(Machine, A, ArgumentCount));
                    return true;

                case 81: // _SET_FADE_OUT(ticks, colour)
                    Scene.Fade.FadeOut(GetFadeTicks(Machine.GetInteger(A)), StoryEventScene.GetFadeTint(Machine, A, ArgumentCount));
                    return true;

                case 69: // _LOAD_MONSTER_FILE(monster, first): the floor's own monsters are read with the floor
                    if (ArgumentCount == 2)
                    {
                        Stage.LoadEventMonster(Machine.GetInteger(A));
                    }

                    return true;

                case 46: // _SET_CROSSFADE(ticks): the last picture dissolves into the scene
                    Stage.StartEventCrossfade(GetFadeTicks(Machine.GetInteger(A)));
                    return true;

                case 68: // _LOAD_DUNGEON_MAP_FILE(map, ...): a made floor's is drawn with the floor
                    string LoadedMapName = Machine.GetString(A);
                    NextRoom = Stage.GetOtherBossRoom(LoadedMapName);
                    NextTownRoom = Stage.GetOtherTownRoom(LoadedMapName);
                    IsFloorMapNext = Stage.IsFloorMap(LoadedMapName);
                    return true;

                case 86: // _LOAD_SCRIPT(script, program): the dungeon's own script starts the floor the event chose, or the one before; the dungeon's
                    // map asks for it when no way goes on from here
                    if (NextRoom != null)
                    {
                        Stage.GoToEventBossRoom(NextRoom, Machine.GetInteger(A + 1));
                        return true;
                    }

                    if (NextTownRoom != null)
                    {
                        Stage.GoToEventRoom(NextTownRoom.Name, Machine.GetInteger(A + 1));
                        return true;
                    }

                    string LoadedScript = GetScriptName(Machine.GetString(A));
                    SphedaHole NextHole = SphedaTour.GetHole(LoadedScript, Machine.GetInteger(A + 1));
                    if (NextHole != null)
                    {
                        Stage.GoToEventSphedaHole(NextHole);
                        return true;
                    }

                    GridDungeon ScriptDungeon = GridDungeon.GetScriptDungeon(LoadedScript);
                    if (ScriptDungeon != null)
                    {
                        if (NextFloor == 0 && IsFloorMapNext)
                        {
                            NextFloor = Stage.GetFloorNumber();
                        }
                        else if (NextFloor == 0 && Stage.HasNextFloor())
                        {
                            NextFloor = Stage.GetFloorNumber() - 1;
                        }

                        Stage.GoToEventDungeon(ScriptDungeon, NextFloor, Machine.GetInteger(A + 1));
                        return true;
                    }

                    NextScriptName = LoadedScript;
                    NextProgram = Machine.GetInteger(A + 1);
                    return true;

                case 557: // _GOTO_SUBGAME(game)
                    if (Machine.GetInteger(A) != TrainBattle.SubGameNumber)
                    {
                        return false;
                    }

                    Stage.StartTrainBattle();
                    return true;

                case 77: // _GOTO_DRAW_CHAPTER(chapter)
                    Card.Start(Stage, Machine.GetInteger(A) - 1);
                    return true;

                case 572: // _GET_CHAPTER(&chapter)
                    Machine.SetInteger(A, GetChapter());
                    return true;

                case 665: // _SOUND_ALL_STOP
                    Stage.StopEventSounds();
                    return true;

                case 1211: // _SCR_EFF_INIT_RASTER(amplitude, speed, pitch)
                    Raster.Clear();
                    Raster.SetWave(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2));
                    return true;

                case 1212: // _SCR_EFF_START_RASTER(amplitude, speed, pitch, ticks)
                    Raster.Start(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), Machine.GetInteger(A + 3));
                    return true;

                case 1213: // _SCR_EFF_STOP_RASTER(amplitude, speed, pitch, ticks)
                    Raster.Stop(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), Machine.GetInteger(A + 3));
                    return true;

                case 1230: // _START_SEPIA
                    Stage.CaptureEventSepia(Sepia);
                    return true;

                case 1231: // _END_SEPIA
                    Sepia.Dispose();
                    return true;

                case 515: // _INIT_DRAMA_SCENE
                    SkipStep = SkipSteps.Allowed;
                    IsSceneStarted = true;
                    SceneNumber = Machine.GetCallNumber(Function);
                    return true;

                case 1085: // _SET_BIT_CTRL(bit, on)
                    if (Machine.GetInteger(A) == PartyLockBit)
                    {
                        _IsPartyLocked = Machine.GetInteger(A + 1) == 1;
                    }

                    return true;

                case 1086: // _GET_BIT_CTRL(bit, &on)
                    Machine.SetInteger(A + 1, GetFlag(Machine.GetInteger(A) == PartyLockBit && _IsPartyLocked));
                    return true;

                case 1228: // _CHECK_ENABLE_CHARA_CHANGE(character, &can)
                    Machine.SetInteger(A + 1, GetFlag(!_IsPartyLocked && ListPartyMember.Contains(Machine.GetInteger(A))));
                    return true;

                case 94: // _GET_NOW_MAP_NO(&map)
                    Machine.SetInteger(A, Stage.GetMapNumber());
                    return true;

                case 579: // _GET_OLD_INTERIOR_MAP_NO(&map)
                    Machine.SetInteger(A, NoInterior);
                    if (TownRoom.GetShopStreet(Stage.GetLeftMapNumber(), this) != TownRoom.NoMap)
                    {
                        Machine.SetInteger(A, Stage.GetLeftMapNumber());
                    }

                    return true;

                case 95: // _GET_NOW_SUBMAP_NO(&map): the house of the town the party is in
                    Machine.SetInteger(A, NoInterior);
                    if (PalmBrinksRoom.IsHouse(Stage.GetMapNumber()))
                    {
                        Machine.SetInteger(A, Stage.GetMapNumber());
                    }

                    return true;

                case 97: // _GET_OLD_SUBMAP_NO(&map): the insides of the houses are maps of their own here
                    Machine.SetInteger(A, NoInterior);
                    return true;

                case 45: // _INIT_LOCAL_CNT
                    Array.Clear(ArrayLocalCounter, 0, LocalCounterCount);
                    return true;

                case 73: // _SET_LOCAL_CNT(counter, value)
                    ArrayLocalCounter[Machine.GetInteger(A)] = Machine.GetInteger(A + 1);
                    return true;

                case 74: // _GET_LOCAL_CNT(counter, &value)
                    Machine.SetInteger(A + 1, ArrayLocalCounter[Machine.GetInteger(A)]);
                    return true;

                case 75: // _GET_LOCAL_CNT2(value, &counter)
                    Machine.SetInteger(A + 1, Math.Max(NoLocalCounter, Array.IndexOf(ArrayLocalCounter, Machine.GetInteger(A))));
                    return true;

                case 1260: // _SET_KEEP_TIME(time)
                    KeptTime = Machine.GetFloat(A);
                    return true;

                case 1261: // _GET_KEEP_TIME(&time)
                    Machine.SetFloat(A, KeptTime);
                    return true;

                case 583: // _SET_FUNC_ETC(what): the door whose program runs is closed, or stays shut before the player even walks to it
                    IsDoorClosed |= Machine.GetInteger(A) == FuncCloseDoor;
                    IsDoorKeptShut |= Machine.GetInteger(A) == FuncResetEdit;
                    return true;

                case 574: // _REGISTER_VILLAGER(character, townsperson)
                case 670: // _REGISTER_VILLAGER2(character, townsperson, talk)
                    DicVillagerByCharacter[Machine.GetInteger(A)] = Machine.GetInteger(A + 1);
                    return true;

                case 573: // _GET_NPC_TRAIN_ETC(column, resident, &value)
                    Machine.SetInteger(A + 2, TrainSeats.GetResidentValue(Machine.GetInteger(A + 1), Machine.GetInteger(A)));
                    return true;

                case 76: // _GET_TRAIN_NPC_POS(seat, &x, &y, &z, &angle)
                    if (TrainSeats.IsSeat(Machine.GetInteger(A)))
                    {
                        float[] ArraySeatValue = TrainSeats.GetSeat(Machine.GetInteger(A), Stage.GetMapNumber() == TownRoom.IxionGuestMap);
                        for (int V = 0; V < ArraySeatValue.Length; ++V)
                        {
                            Machine.SetFloat(A + 1 + V, ArraySeatValue[V]);
                        }
                    }

                    return true;

                case 88: // _HIT_EFFECT(slot, x, y, z)
                    Stage.AddEventHit(GetVector(Machine, A + 1));
                    return true;

                case 1072: // _CANCEL_DRAMA_SCENE
                    SkipStep = SkipSteps.None;
                    return true;

                case 550: // _GET_LANGUAGE(&language)
                    Machine.SetInteger(A, LanguageEnglish);
                    return true;

                case 1058: // _GET_ROBO_MOVE_TYPE(&kind)
                case 1061: // _GET_E3_VERSION(&on)
                case 1218: // _GET_TRIAL_VERSION(&on)
                    Machine.SetInteger(A, 0);
                    return true;

                case 505: // _GET_CONTROL_CHRID(&character): the player's is always the first
                    Machine.SetInteger(A, StoryEventScene.PartyCharacter);
                    return true;

                case 92: // _GET_MONSTER_TALK_DATA(&character, &talk) or (&character, &kind, &talk): the monster the form talks with
                    Machine.SetInteger(A, MonsterTalkCharacter);
                    if (ArgumentCount > 2)
                    {
                        Machine.SetInteger(A + 1, MonsterTalker.Definition.Number);
                    }

                    Machine.SetInteger(A + ArgumentCount - 1, MonsterTalker.LocateParam);
                    return true;

                case 87: // _SET_TALK_CAMERA(x, y, z, x, y, z, angle, &x, &y, &z, &x, &y, &z)
                    Vector3 TalkCenter = (GetVector(Machine, A) + GetVector(Machine, A + 3)) / 2f + TalkCameraHeight;
                    Vector3 TalkEye = TalkCenter + Vector3.Transform(TalkCameraOffset, Matrix.CreateRotationY(Machine.GetFloat(A + 6)));
                    SetVector(Machine, A + 7, TalkEye);
                    SetVector(Machine, A + 10, TalkCenter);
                    return true;

                case 96: // _GET_OLD_MAP_NO(&map)
                    Machine.SetInteger(A, Stage.GetLeftMapNumber());
                    return true;

                case 1095: // _CHECK_MC_LOAD(&on)
                    Machine.SetInteger(A, GetFlag(IsSaveLoaded));
                    IsSaveLoaded = false;
                    return true;

                case 1092: // _GET_MAP_TYPE(map, &kind)
                    Machine.SetInteger(A + 1, TownRoom.GetMapType(Machine.GetInteger(A)));
                    return true;

                case 561: // _GET_SAVEDATA_ETC(5, &value): the subtitles are on
                    if (Machine.GetInteger(A) == SaveRodBait)
                    {
                        Machine.SetInteger(A + 2, Stage.GetRodBait(Machine.GetInteger(A + 1)));
                        return true;
                    }

                    if (Machine.GetInteger(A) == SaveMonsterForm)
                    {
                        int IsFormHeld = 0;
                        if (Stage.HasMonsterForm(Machine.GetInteger(A + 1)))
                        {
                            IsFormHeld = 1;
                        }

                        Machine.SetInteger(A + 2, IsFormHeld);
                        return true;
                    }

                    if (Machine.GetInteger(A) == SaveCaptionOff)
                    {
                        Machine.SetInteger(A + 1, GetFlag(Movie.AreCaptionsHidden));
                        return true;
                    }

                    Machine.SetInteger(A + 1, GetFlag(Machine.GetInteger(A) == SaveElectricFish && Stage.GetPartyFishing().GetElectricFish() != null));
                    return true;

                case 537: // _DNG_SET_STAGE_ID: the script leaves the dungeon for a map of the town
                case 585: // _SET_CHARA_FAR_DIST: how far a character of the map is drawn
                case 1034: // _SET_CHARA_TYPE: the layer it is drawn in
                case 1259: // _SET_NEAR_DIST
                    return true;

                case 44: // _LOAD_MOVIE(stack, file, stops the sounds)
                    if (ArgumentCount < 3 || Machine.GetInteger(A + 2) != 0)
                    {
                        Voice.Stop();
                        Stage.StopEventSounds();
                        Music.StopMusic();
                    }

                    if (Movie.Start(Path.GetFileNameWithoutExtension(Machine.GetString(A + 1))))
                    {
                        Machine.Pause();
                    }

                    return true;

                case 669: // _SET_MOVIE_CC(0, on) or (1, caption, first frame, text, frames)
                    if (Machine.GetInteger(A) == 0)
                    {
                        Movie.SetCaptions(Machine.GetInteger(A + 1) != 0);
                    }
                    else
                    {
                        Movie.SetCaption(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), Machine.GetString(A + 3), Machine.GetInteger(A + 4));
                    }

                    return true;

                case 1235: // _SET_CHARA_NO(character, number): the townsperson the character is
                    DicVillagerByCharacter[Machine.GetInteger(A)] = Machine.GetInteger(A + 1);
                    return true;

                case 1201: // _ADD_WHP(character, points)
                    Stage.RepairEventWeapons(Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    return true;

                case 1263: // _CHECK_EQUEP_CHANGE
                    Stage.ResetEventEquipment();
                    return true;

                case 1200: // _SET_CHARA_CONDITION(character, conditions, on)
                    Stage.SetEventCondition(Machine.GetInteger(A), Machine.GetInteger(A + 1), Machine.GetInteger(A + 2) != 0);
                    return true;

                case 582: // _STOPWATCH(command, ...)
                    CallStopwatch(Machine, A);
                    return true;

                case 1272: // _LEAVE_MONICA_ITEM_CHECK
                    Stage.ReturnMonicaItems();
                    return true;

                case 560: // _SET_SAVEDATA_ETC(kind, value)
                    if (Machine.GetInteger(A) == SaveProgress)
                    {
                        GameProgress = Machine.GetInteger(A + 1);
                    }
                    else if (Machine.GetInteger(A) == SaveRepair)
                    {
                        Stage.RepairRidepod();
                    }
                    else if (Machine.GetInteger(A) == SaveUseElectricFish)
                    {
                        Stage.GetPartyFishing().GetElectricFish().Clear();
                    }

                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// _GET_MENU_ETC of the photographer: the scoops the memo tells of, those Donny sees, how many he saw of all of them, and his prizes with why there
        /// is none. False for another question.
        /// </summary>
        private bool ReadPhotographer(MonsterScriptMachine Machine, int A)
        {
            switch (Machine.GetInteger(A))
            {
                case PhotographerLearnsScoops:
                    Machine.SetInteger(A + 1, Stage.GetPhotos().LearnScoops(Stage.GetInventionTables(), this));
                    return true;

                case PhotographerShowsScoops:
                    Machine.SetInteger(A + 1, Stage.GetPhotos().ShowScoops(Stage.GetInventionTables()));
                    return true;

                case PhotographerScoopTotal:
                    Machine.SetInteger(A + 1, Stage.GetPhotos().ListObtainedScoop.Count);
                    Machine.SetInteger(A + 2, Stage.GetInventionTables().ListScoop.Count);
                    return true;

                case PhotographerPrizes:
                    Machine.SetInteger(A + 1, Stage.GetDonnyPrizes().GetGoods().Count);
                    Machine.SetInteger(A + 2, Stage.GetDonnyPrizes().GetStatus());
                    return true;

                default:
                    return false;
            }
        }

        private void SetQuest(int Command, int QuestNumber, bool IsOn)
        {
            if (Command == QuestAccept && IsOn)
            {
                Recruits.SetQuest(QuestNumber, TownspeopleRecord.QuestStates.Accepted);
            }
            else if (Command == QuestClear && IsOn)
            {
                Recruits.SetQuest(QuestNumber, TownspeopleRecord.QuestStates.Cleared);
            }
            else
            {
                Recruits.SetQuest(QuestNumber, TownspeopleRecord.QuestStates.None);
            }
        }

        /// <summary>
        /// The menu of the nine holes was left, to play them or not.
        /// </summary>
        public void EndSphedaMenu(bool IsStarted)
        {
            SphedaResult = SphedaLeft;
            if (IsStarted)
            {
                SphedaResult = SphedaStarted;
            }
        }

        /// <summary>
        /// What the player typed on the board, empty when they left it.
        /// </summary>
        public void EndKeyword(string TypedText)
        {
            KeywordResult = KeywordWrong;
            if (TypedText == string.Empty)
            {
                KeywordResult = KeywordCancelled;
            }
            else if (TypedText == Keyword)
            {
                KeywordResult = KeywordRight;
            }
        }

        /// <summary>
        /// The dungeon's map gives the floor to go to, 0 to stay.
        /// </summary>
        public void SetTalkSpeed(bool IsFast)
        {
            ArrayMessage[TalkMessageIndex].IsFast = IsFast;
        }

        public void EndFloorChoice(int FloorNumber)
        {
            ChosenFloor = FloorNumber;
        }

        private void CallStopwatch(MonsterScriptMachine Machine, int A)
        {
            switch (Machine.GetInteger(A))
            {
                case StoryEventStopwatch.CommandStart:
                    Stopwatch.Start();
                    break;

                case StoryEventStopwatch.CommandStop:
                    Stopwatch.Stop();
                    Stopwatch.WriteElapsedTime(Machine, A + 1);
                    break;

                case StoryEventStopwatch.CommandLimit:
                    Stopwatch.SetLimit(Machine.GetInteger(A + 1));
                    break;

                case StoryEventStopwatch.CommandPlace:
                    Stopwatch.SetPlace(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), Machine.GetInteger(A + 3));
                    break;
            }
        }

        private static int GetFadeTicks(int Ticks)
        {
            if (Ticks <= 0)
            {
                return 1;
            }

            return Ticks;
        }

        /// <summary>
        /// "s06/s06b_1.stb": the room's script by its name, the English one when it does not say so.
        /// </summary>
        private static string GetScriptName(string ScriptPath)
        {
            return ScriptPath.Substring(ScriptPath.LastIndexOf('/') + 1).Replace(BrightSky2Content.StoryScriptEnd, string.Empty)
                .Replace(".stb", string.Empty);
        }

        private bool CallMessageFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            if (Function == 227 && Machine.GetInteger(A + 1) == MessagePersonInfo) // _GET_MES_ETC(message, 3, person, &place, &number)
            {
                MapPersonInfo TalkInfo = Stage.GetPersonInfo(Machine.GetInteger(A + 2));
                Machine.SetInteger(A + 3, TalkInfo.TalkPlace);
                Machine.SetInteger(A + 4, TalkInfo.TalkPerson);
                return true;
            }

            if (Function == 228) // _LOAD_MES(message, stack, texts), or (message, -1) once done with them
            {
                Texts = null;
                if (ArgumentCount > 2)
                {
                    Texts = new StoryEventTexts(GetTextPath(Scene.CurrentFolder + Machine.GetString(A + 2)));
                }

                return true;
            }

            if (Function == 222) // _GET_MES_VOICE(&playing)
            {
                Machine.SetInteger(A, GetFlag(Voice.IsPlaying));
                return true;
            }

            if (Function < 192 || Function > 231 || Function == 206 || Function == 208)
            {
                return false;
            }

            if (Function == 218) // _GET_PARTY_CHARA_MES_NO(townsperson, kind, &number, &choices)
            {
                Machine.SetInteger(A + 2, DarkCloud2Townsperson.GetKindMessageNumber(Machine.GetInteger(A), Machine.GetInteger(A + 1)));
                if (ArgumentCount > 3)
                {
                    Machine.SetInteger(A + 3, TalkChoiceCount + Stage.GetTownspersonServiceCount(Machine.GetInteger(A)));
                }

                return true;
            }

            if (Function == 229) // _MES_SE_PLAY(sound)
            {
                PlayMessageSound(Machine.GetInteger(A));
                return true;
            }

            int MessageIndex = Machine.GetInteger(A);
            if (MessageIndex < 0 || MessageIndex >= MessageCount)
            {
                return true;
            }

            StoryEventMessage ActiveMessage = ArrayMessage[MessageIndex];
            switch (Function)
            {
                case 192: // _MES_MAKE(message, text or number, &letters)
                    MakeMessage(MessageIndex, Machine, A);
                    if (ArgumentCount > 2)
                    {
                        Machine.SetInteger(A + 2, ActiveMessage.GetLetterCount());
                    }

                    return true;

                case 193: // _MES_CLOSE(message)
                    ActiveMessage.Close();
                    return true;

                case 194: // _MES_NEXTPAGE(message)
                    ActiveMessage.ShowNextPage();
                    return true;

                case 195: // _SET_MES_AUTOSET(message, speaker, listener), or the two places of the screen
                    PlaceBalloon(ActiveMessage.Balloon, Machine, A, ArgumentCount);
                    return true;

                case 196: // _SET_MES_SHIPPO(message, on, length, half width): the tail of the balloon
                    ActiveMessage.Balloon.HasTail = Machine.GetInteger(A + 1) != 0;
                    if (ArgumentCount > 2)
                    {
                        ActiveMessage.Balloon.TailLength = Machine.GetInteger(A + 2);
                    }

                    if (ArgumentCount > 3)
                    {
                        ActiveMessage.Balloon.TailHalfWidth = Machine.GetInteger(A + 3);
                    }

                    return true;

                case 226: // _SET_MES_ETC(message, kind, value...)
                    if (Machine.GetInteger(A + 1) == MessageWindowPlace && ArgumentCount < WindowPlaceArguments)
                    {
                        ActiveMessage.OwnWindow = new Rectangle(ActiveMessage.OwnWindow.X, ActiveMessage.OwnWindow.Y, Machine.GetInteger(A + 2), Machine.GetInteger(A + 3));
                    }
                    else if (Machine.GetInteger(A + 1) == MessageWindowPlace)
                    {
                        ActiveMessage.OwnWindow = new Rectangle(Machine.GetInteger(A + 2), Machine.GetInteger(A + 3), Machine.GetInteger(A + 4), Machine.GetInteger(A + 5));
                    }
                    else if (Machine.GetInteger(A + 1) == MessageTextPlace)
                    {
                        ActiveMessage.OwnText = new Point(Machine.GetInteger(A + 2), Machine.GetInteger(A + 3));
                    }
                    else if (Machine.GetInteger(A + 1) == MessageColor)
                    {
                        ActiveMessage.TextColor = new Vector4(Machine.GetInteger(A + 2), Machine.GetInteger(A + 3), Machine.GetInteger(A + 4), Machine.GetInteger(A + 5));
                    }
                    else if (Machine.GetInteger(A + 1) == MessageHalfWidth)
                    {
                        ActiveMessage.HalfWidthRate = Machine.GetFloat(A + 2);
                        if (ActiveMessage.HalfWidthRate < 0f)
                        {
                            ActiveMessage.HalfWidthRate = MessageFont.UsualHalfWidthRate;
                        }
                    }
                    else if (Machine.GetInteger(A + 1) == MessageOutline)
                    {
                        ActiveMessage.HasOutline = Machine.GetInteger(A + 2) != 0;
                    }

                    return true;

                case 214: // _SET_MES_ITEM_DIRECT(message, slot, text): the system text a message names, such as the place it leads to
                    ActiveMessage.SetName(Machine.GetInteger(A + 1), Stage.GetSystemName(Machine.GetInteger(A + 2)));
                    return true;

                case 215: // _SET_MES_ITEM(message, slot, item): the item a message of the menus names
                    ActiveMessage.SetName(Machine.GetInteger(A + 1), Stage.GetItemName(Machine.GetInteger(A + 2)));
                    return true;

                case 230: // _SET_MES_STR(message, slot, words)
                    ActiveMessage.SetWord(Machine.GetInteger(A + 1), Machine.GetString(A + 2));
                    return true;

                case 216: // _SET_MES_VALUE(message, slot, number)
                    ActiveMessage.SetNumber(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2));
                    return true;

                case 197: // _SET_MES_POS(message, place)
                    ActiveMessage.Place = Machine.GetInteger(A + 1);
                    return true;

                case 198: // _SET_MES_DRAWSPEED(message, speed, the speed of the next texts)
                    ActiveMessage.DrawSpeed = Machine.GetFloat(A + 1);
                    if (ArgumentCount > 2)
                    {
                        ActiveMessage.UsualDrawSpeed = Machine.GetFloat(A + 2);
                    }

                    return true;

                case 199: // _SET_MES_CURSOR(message, choice)
                    ActiveMessage.SetCursor(Machine.GetInteger(A + 1));
                    return true;

                case 203: // _SET_MES_OKURI(message, on)
                    ActiveMessage.HasButton = Machine.GetInteger(A + 1) != 0;
                    return true;

                case 231: // _GET_MES_OKURI(message, &on)
                    Machine.SetInteger(A + 1, GetFlag(ActiveMessage.HasButton));
                    return true;

                case 212: // _SET_MES_WINDOW_MODE(message, mode)
                    ActiveMessage.SetWindowMode(Machine.GetInteger(A + 1));
                    return true;

                case 220: // _GET_MES_WINDOW_MODE(message, &mode)
                    Machine.SetInteger(A + 1, ActiveMessage.WindowMode);
                    return true;

                case 213: // _SET_MES_PRESET(message, preset)
                    ActiveMessage.SetPreset(Machine.GetInteger(A + 1));
                    return true;

                case 217: // _GET_MES_STATUS(message, &status)
                    Machine.SetInteger(A + 1, ActiveMessage.GetStatus());
                    return true;

                case 223: // _SET_MES_QUESTION_GYOU(message, line)
                    ActiveMessage.QuestionLine = Machine.GetInteger(A + 1);
                    return true;

                case 224: // _GET_MES_QUESTION_GYOU(message, &line)
                    Machine.SetInteger(A + 1, ActiveMessage.QuestionLine);
                    return true;

                default:
                    return false;
            }
        }

        private static string GetTextPath(string TextPath)
        {
            string BasePath = TextPath.Replace(BrightSky2Content.StoryTextEnd, string.Empty).Replace(".txt", string.Empty);
            return BrightSky2Content.DataPath + BasePath + BrightSky2Content.StoryTextEnd;
        }

        /// <summary>
        /// The text comes from the event's own file, else from the dungeon's. The second window (GetSystemMessage) has the system's messages only.
        /// </summary>
        private void PlaceBalloon(DarkCloud2TalkBalloon Balloon, MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ArgumentCount == BalloonSpotArguments)
            {
                Balloon.SetSpots(new Point(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2)), new Point(Machine.GetInteger(A + 3), Machine.GetInteger(A + 4)));
                return;
            }

            StoryEventObject Speaker = Scene.GetCharacter(Machine.GetInteger(A + 1));
            StoryEventObject Listener = Scene.GetCharacter(Machine.GetInteger(A + 2));
            if (Speaker != null && Listener != null)
            {
                Balloon.SetHeads(DarkCloud2TalkBalloon.GetHead(Speaker), DarkCloud2TalkBalloon.GetHead(Listener));
            }
        }

        private void MakeMessage(int MessageIndex, MonsterScriptMachine Machine, int A)
        {
            StoryEventMessage ActiveMessage = ArrayMessage[MessageIndex];
            if (Machine.GetKind(A + 1) == MonsterScriptValue.ValueKinds.String)
            {
                ActiveMessage.SetText(Machine.GetString(A + 1));
                return;
            }

            int MessageNumber = Machine.GetInteger(A + 1);
            if (MessageNumber < 0)
            {
                ActiveMessage.Reopen();
                return;
            }

            if (MessageIndex == SystemMessageIndex)
            {
                ActiveMessage.SetText(Stage.GetSystemMessage(MessageNumber));
                return;
            }

            string Text = string.Empty;
            if (Texts != null)
            {
                Text = Texts.GetText(MessageNumber);
            }

            if (Text == string.Empty && TalkTexts != null)
            {
                Text = TalkTexts.GetText(MessageNumber);
            }

            if (Text == string.Empty && MessageIndex > SystemMessageIndex)
            {
                Text = Stage.GetSystemMessage(MessageNumber);
            }
            else if (Text == string.Empty)
            {
                Text = Stage.GetEventMessage(MessageNumber);
            }

            ActiveMessage.SetText(Text);
        }

        /// <summary>
        /// 0 and 1 are a message's button, 2 a question's hand and 3 its answer.
        /// </summary>
        private void PlayMessageSound(int SoundNumber)
        {
            switch (SoundNumber)
            {
                case 2:
                    Sounds.Play(BrightSky2Content.SystemSoundBank, SystemSoundCursor);
                    break;

                case 3:
                    Sounds.Play(BrightSky2Content.SystemSoundBank, SystemSoundDecide);
                    break;

                default:
                    Sounds.Play(BrightSky2Content.SystemSoundBank, SystemSoundMessage);
                    break;
            }
        }

        private bool CallSoundFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 601: // _SND_LOAD_SOUND(port, row or file, &bank), or (row, &bank)
                    LoadSoundBank(Machine, A);
                    return true;

                case 602: // _SND_SE_PLAY(bank, sound)
                    string PlayedBank = GetSoundBank(Machine.GetInteger(A));
                    if (PlayedBank != string.Empty)
                    {
                        Sounds.Play(PlayedBank, Machine.GetInteger(A + 1));
                    }

                    return true;

                case 1070: // _GET_EVENT_INFO_SNDID(kind, &bank): the bank of the battle's drums, the only one asked for
                    Machine.SetInteger(A + 1, BaseBankId);
                    return true;

                case 663: // _GET_SE_STATUS(bank, sound, &playing): the drums stop with the battle, and nothing plays them again here
                    Machine.SetInteger(A + 2, 0);
                    return true;

                case 654: // _GET_BTL_BGM_VOL(&volume)
                    Machine.SetFloat(A, 0f);
                    return true;

                case 605: // _SND_SE_STOP(bank, sound)
                    Sounds.Stop(StoryEventSoundBanks.GetBank(Machine.GetInteger(A)), Machine.GetInteger(A + 1));
                    return true;

                case 610: // _LOAD_BGM(music)
                    LoadedMusic = Machine.GetInteger(A);
                    return true;

                case 668: // _GET_DEF_BGM_NO([map,] &music)
                    int MusicMap = Stage.GetMapNumber();
                    if (ArgumentCount > 1)
                    {
                        MusicMap = Machine.GetInteger(A);
                    }

                    FinishedRoom MusicRoom = BossRoom.GetMapRoom(MusicMap);
                    if (MusicRoom == null)
                    {
                        MusicRoom = TownRoom.GetRoom(MusicMap);
                    }

                    Machine.SetInteger(A + ArgumentCount - 1, MusicRoom.Music);
                    return true;

                case 647: // _LOAD_SOUND(row): the ambience of the opening's scenes; the others have the one of their room, which its floor already plays
                    int SoundRow = Machine.GetInteger(A);
                    SceneAmbience = StoryEventSoundBanks.GetRowAmbience(SoundRow);
                    if (SceneAmbience != string.Empty)
                    {
                        Stage.SetSceneSounds(SceneAmbience, StoryEventSoundBanks.GetRowBaseBank(SoundRow));
                        Music.PlayAmbience(StoryEventSoundBanks.GetRowAmbienceEntry(SoundRow));
                    }

                    return true;

                case 623: // _PLAY_ENV_BGM(entry): the room's ambience plays from the start
                    if (SceneAmbience != string.Empty)
                    {
                        Music.PlayAmbience(Math.Max(0, Machine.GetInteger(A)));
                    }

                    return true;

                case 634: // _STOP_ENV_BGM
                    if (SceneAmbience != string.Empty)
                    {
                        Music.StopAmbience();
                    }

                    return true;

                case 637: // _SET_BGM_VOL(rate)
                    Music.ScaleMusicVolume(Machine.GetFloat(A));
                    return true;

                case 611: // _PLAY_BGM(track)
                    Music.PlayMusic(LoadedMusic, Machine.GetInteger(A));
                    return true;

                case 612: // _STOP_BGM
                    Music.StopMusic();
                    return true;

                case 639: // _SND_SET_ENV_VOL(volume)
                    Music.SetAmbienceVolume(Machine.GetFloat(A));
                    return true;

                case 658: // _SND_PAUSE_BGM: the music waits for the next _PLAY_BGM
                    Music.PauseMusic();
                    return true;

                case 603: // _GET_SND_ID(kind, &bank)
                    Machine.SetInteger(A + 1, BaseBankId);
                    return true;

                case 620: // _GET_SYS_SND_ID(&bank)
                    Machine.SetInteger(A, SystemBankId);
                    return true;

                case 636: // _FADE_OUT_BGM(ticks)
                    Music.FadeOutMusic(GetFadeTicks(Machine.GetInteger(A)));
                    return true;

                case 659: // _STREAM_OPEN3(stream, voice)
                    Voice.Open(Machine.GetInteger(A + 1));
                    return true;

                case 621: // _STREAM_OPEN_CHECK(&loading)
                    Machine.SetInteger(A, 0);
                    return true;

                case 616: // _STREAM_STANDBY
                    return true;

                case 614: // _STREAM_PLAY
                    Voice.Play();
                    return true;

                case 615: // _STREAM_STOP
                case 648: // _STREAM_CLOSE
                    Voice.Stop();
                    return true;

                case 619: // _STREAM_GET_STATUS(stream, &playing)
                    Machine.SetInteger(A + 1, GetFlag(Voice.IsPlaying));
                    return true;

                case 640: // _STREAM_SILENT_CHECK(stream, &loud)
                    Machine.SetInteger(A + 1, GetFlag(Voice.IsLoud));
                    return true;

                default:
                    return false;
            }
        }

        private string GetSoundBank(int BankId)
        {
            if (BankId == SystemBankId)
            {
                return BrightSky2Content.SystemSoundBank;
            }

            if (BankId == BaseBankId)
            {
                return BaseSoundBank;
            }

            return StoryEventSoundBanks.GetBank(BankId);
        }

        private void LoadSoundBank(MonsterScriptMachine Machine, int A)
        {
            int Source = A;
            if (Machine.GetKind(A + 1) != MonsterScriptValue.ValueKinds.Reference)
            {
                Source = A + 1;
            }

            int BankId;
            if (Machine.GetKind(Source) == MonsterScriptValue.ValueKinds.String)
            {
                BankId = StoryEventSoundBanks.GetFileBankId(Machine.GetString(Source));
            }
            else
            {
                BankId = StoryEventSoundBanks.GetRowBankId(Machine.GetInteger(Source));
            }

            Machine.SetInteger(Source + 1, BankId);
        }

        /// <summary>
        /// The ways between the dungeon and the town's maps, and the light of the map.
        /// </summary>
        private bool CallMapFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 62: // _GOTO_DNG(dungeon, floor, program), or the floor of _DNG_SET_FLOOR_ID
                    if (ArgumentCount < 3)
                    {
                        Stage.GoToEventFloor(NextFloor, NoProgram);
                        return true;
                    }

                    int WantedDungeon = Machine.GetInteger(A) + 1;
                    if (GridDungeon.GetDungeon(WantedDungeon) == null)
                    {
                        WantedDungeon = Stage.GetStageNumber() + 1;
                    }

                    int WantedFloor = Machine.GetInteger(A + 1);
                    if (Machine.GetInteger(A + 2) == FloorMapProgram)
                    {
                        Stage.GoToEventFloorMap(GridDungeon.GetDungeon(WantedDungeon), WantedFloor);
                        return true;
                    }

                    if (WantedFloor == FloorAfter && WantedDungeon != Stage.GetStageNumber() + 1)
                    {
                        WantedFloor = FirstFloor;
                    }
                    else if (WantedFloor == FloorAfter)
                    {
                        WantedFloor = Stage.GetNextFloorNumber();
                    }

                    Stage.GoToEventDungeon(GridDungeon.GetDungeon(WantedDungeon), WantedFloor, Machine.GetInteger(A + 2));
                    return true;

                case 63: // _GOTO_EDIT(map, event)
                    int MapEvent = TownRoom.WalkInEvent;
                    if (ArgumentCount > 1)
                    {
                        MapEvent = Machine.GetInteger(A + 1);
                    }

                    Stage.GoToEventMap(Machine.GetInteger(A), MapEvent);
                    return true;

                case 6: // _GOTO_INTERIOR(way, map, event)
                case 20: // _MAP_JUMP(way, map, event)
                    int JumpEvent = TownRoom.WalkInEvent;
                    if (ArgumentCount > 2)
                    {
                        JumpEvent = Machine.GetInteger(A + 2);
                    }

                    Stage.GoToEventRoom(Machine.GetString(A + 1), JumpEvent);
                    return true;

                case 7: // _GOTO_OUTSIDE(way, map, event)
                    int OutsideEvent = TownRoom.WalkInEvent;
                    if (ArgumentCount > 2)
                    {
                        OutsideEvent = Machine.GetInteger(A + 2);
                    }

                    Stage.GoToEventRoom(Machine.GetString(A + 1), OutsideEvent);
                    return true;

                case 99: // _GET_EDIT_PARTS_POS(template, &x, &y, &z, &angle)
                    VillagePlacedPart PlacedPart = Stage.GetVillagePart(Machine.GetString(A));
                    if (PlacedPart != null)
                    {
                        SetVector(Machine, A + 1, PlacedPart.Position);
                        Machine.SetFloat(A + 4, VillagePlacedPart.GetAngle(PlacedPart.Turn));
                    }

                    return true;

                case 565: // _GET_ANALYZE(request, &met)
                    Machine.SetInteger(A + 1, GetFlag(Stage.IsVillageRequestMet(Machine.GetInteger(A))));
                    return true;

                case 566: // _GET_DIORAMA_PERCENT(village, &percent)
                    Machine.SetInteger(A + 1, Stage.GetVillagePercent(Machine.GetInteger(A)));
                    return true;

                case 567: // _GEORAMA_FUNC(1, character): who lives in the house takes their place in it; (2) is ShowStandResident; (3, &answer): something can burn
                    if (Machine.GetInteger(A) == GeoramaHouseResident)
                    {
                        LoadHouseResident(Machine.GetInteger(A + 1));
                    }
                    else if (Machine.GetInteger(A) == GeoramaBurnCheck)
                    {
                        Machine.SetInteger(A + 1, Convert.ToInt32(Stage.CanVillageBurn()));
                    }

                    return true;

                case 1220: // _FUNC_POINT_GET_POS(part, point, &x, &y, &z)
                    GridMapPoint Point = Stage.GetFloor().Map.GetPoint(Machine.GetString(A + 1));
                    if (Point != null)
                    {
                        SetVector(Machine, A + 2, Point.Position);
                    }

                    return true;

                case 1221: // _FUNC_POINT_GET_ROT(part, point, &angle)
                    GridMapPoint TurnedPoint = Stage.GetFloor().Map.GetPoint(Machine.GetString(A + 1));
                    if (TurnedPoint != null)
                    {
                        Machine.SetFloat(A + 2, TurnedPoint.Rotation.Y);
                    }

                    return true;

                case 571: // _GOTO_EDITMODE
                    Stage.OpenVillageEdit();
                    return true;

                case 47: // _SET_TIME(hour)
                    Stage.SetEventHour(Machine.GetFloat(A));
                    return true;

                case 563: // _SET_MENU_ETC(kind, topic, keyword, code), or the memory of the menus
                    if (Machine.GetInteger(A) == 0 && ArgumentCount > 2)
                    {
                        KeywordTopic = Machine.GetString(A + 1);
                        Keyword = Machine.GetString(A + 2);
                    }

                    return true;

                case 1203: // _GET_TIME(&hour)
                    Machine.SetFloat(A, Stage.GetEventHour());
                    return true;

                case 48: // _SET_ACTIVE_LIGHT(set)
                    Stage.SetEventLight(Machine.GetInteger(A));
                    return true;

                case 60: // _SET_BG_COLOR(r, g, b, a)
                    Vector3 BackColor = GetVector(Machine, A) / FullByte;
                    Stage.SetEventBackColor(new Color(BackColor));
                    return true;

                case 1090: // _SET_SKIP_FCOL(r, g, b)
                    SkipFadeColor = GetVector(Machine, A);
                    return true;

                case 1214: // _SET_MPCHARA_MOTION(part, piece, motion)
                    Stage.SetPieceMotion(Machine.GetString(A), Machine.GetString(A + 1), Machine.GetString(A + 2));
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// What the scenes give and ask for; the bag always has room for it.
        /// </summary>
        private bool CallItemFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 31: // _GOTO_USE_ITEM(&item, wanted item...)
                    OpenItemChoice(Machine, A, 1, ArgumentCount, true);
                    return true;

                case 1247: // _GOTO_USE_ITEM2(&item, used up, wanted item...)
                    OpenItemChoice(Machine, A, 2, ArgumentCount, Machine.GetInteger(A + 1) == 1);
                    return true;

                case 40: // _ADD_ITEM(item[, number])
                    Stage.AddEventItem(Machine.GetInteger(A), GetItemCount(Machine, A, ArgumentCount));
                    return true;

                case 1083: // _SET_CHARA_EQUIP(character, item)
                    Stage.EquipEventItem(Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    return true;

                case 1082: // _SUB_ITEM(item[, number])
                    Stage.RemoveEventItem(Machine.GetInteger(A), GetItemCount(Machine, A, ArgumentCount));
                    return true;

                case 546: // _GET_MONEY(&money)
                    Machine.SetInteger(A, Stage.GetMoney());
                    return true;

                case 547: // _ADD_MONEY(money)
                    Stage.AddEventMoney(Machine.GetInteger(A));
                    return true;

                case 548: // _GET_ITEM_NUM(item, &number)
                case 1088: // _GET_ITEM_HAVE_NUM(item, &number)
                    Machine.SetInteger(A + 1, Stage.GetEventItemCount(Machine.GetInteger(A)));
                    return true;

                case 509: // _GOTO_MENU(menu): the bag is never full
                    if (Machine.GetInteger(A) == MenuDungeonMap && ArgumentCount > 1)
                    {
                        Stage.OpenEventFloorChoice(Machine.GetInteger(A + 1) + GridDungeon.FirstDungeon);
                    }
                    else if (Machine.GetInteger(A) == MenuSave)
                    {
                        Stage.OpenEventSaveMenu();
                    }
                    else if (Machine.GetInteger(A) == MenuWorldMove)
                    {
                        Stage.OpenEventStationChoice();
                    }
                    else if (Machine.GetInteger(A) == MenuKeyword)
                    {
                        KeywordResult = KeywordCancelled;
                        Stage.OpenEventKeyword(KeywordTopic);
                    }
                    else if (Machine.GetInteger(A) == MenuShop)
                    {
                        Stage.OpenEventShop(Machine.GetInteger(A + 1));
                    }
                    else if (Machine.GetInteger(A) == MenuSpheda)
                    {
                        Stage.OpenEventSphedaMenu();
                    }
                    else if (Machine.GetInteger(A) == MenuSphedaCard)
                    {
                        Stage.OpenEventSphedaCard();
                    }
                    else if (Machine.GetInteger(A) == MenuExtrasSave && Scene.Spheda.Tour != null)
                    {
                        // The fish of the Free Race are written as they change.
                        Scene.Spheda.Tour.EnterScore();
                    }

                    return true;

                case 564: // _GET_MENU_ETC(kind, value..., &done): the geostone's page is read at once
                    if (Machine.GetInteger(A) == FishRecordSize)
                    {
                        // The scripts count a fish in metres.
                        Machine.SetFloat(A + 2, Stage.GetPartyFishing().GetRecord(Machine.GetInteger(A + 1)).Size / CentimetresPerMetre);
                    }
                    else if (Machine.GetInteger(A) == SphedaStages)
                    {
                        Machine.SetInteger(A + 1, Stage.GetSphedaStageCount());
                    }
                    else if (!ReadPhotographer(Machine, A))
                    {
                        Machine.SetInteger(A + ArgumentCount - 1, 1);
                    }

                    return true;

                case 64: // _GET_MENU_PARAM(&result...)
                    for (int R = 0; R < ArgumentCount; ++R)
                    {
                        Machine.SetInteger(A + R, 0);
                    }

                    if (ArgumentCount > MenuFloorResult)
                    {
                        Machine.SetInteger(A + MenuFloorResult, ChosenFloor);
                    }

                    if (Keyword != string.Empty)
                    {
                        Machine.SetInteger(A, KeywordResult);
                        Keyword = string.Empty;
                    }

                    if (SphedaResult != 0)
                    {
                        Machine.SetInteger(A, SphedaResult);
                        SphedaResult = 0;
                    }

                    return true;

                case 543: // _GET_INVENTION_ID(item, &place): its place among the inventions made up, -1 for none
                    Machine.SetInteger(A + 1, Stage.GetPhotos().ListInvention.IndexOf(Machine.GetInteger(A)));
                    return true;

                case 551: // _CHECK_INVENT_ITEM(item, &ready): the party has its three ideas
                    InventionRecipe AskedRecipe = Stage.GetInventionTables().GetRecipe(Machine.GetInteger(A));
                    int ReadyResult = 0;
                    if (AskedRecipe != null && Stage.GetPhotos().HasIdeas(AskedRecipe))
                    {
                        ReadyResult = 1;
                    }

                    Machine.SetInteger(A + 1, ReadyResult);
                    return true;

                case 553: // _CHECK_INVENT_PHOTO(subject, &photos), or (subject, kind, &photos)
                    PhotoRecord.SubjectKinds SubjectKind = PhotoRecord.SubjectKinds.Idea;
                    if (ArgumentCount > 2 && Machine.GetInteger(A + 1) == PhotoOfPerson)
                    {
                        SubjectKind = PhotoRecord.SubjectKinds.Person;
                    }
                    else if (ArgumentCount > 2 && Machine.GetInteger(A + 1) == PhotoOfMonster)
                    {
                        SubjectKind = PhotoRecord.SubjectKinds.Monster;
                    }

                    Machine.SetInteger(A + ArgumentCount - 1, Stage.GetPhotos().CountSubject(SubjectKind, Machine.GetInteger(A)));
                    return true;

                case 554: // _GET_PHOTO_NUM(&photos)
                    Machine.SetInteger(A, PhotoRecord.CountPhotos(Stage.GetPhotos().ArrayPhoto));
                    return true;

                case 576: // _SET_QUEST_ETC(command, quest, on)
                    SetQuest(Machine.GetInteger(A), Machine.GetInteger(A + 1), Machine.GetInteger(A + 2) != 0);
                    return true;

                case 577: // _GET_QUEST_ETC(command, quest, &state)
                    Machine.SetInteger(A + 2, (int)Recruits.GetQuest(Machine.GetInteger(A + 1)));
                    return true;

                case 1021: // _POST_TREASURE_BOX(x, y, z, angle, item), or with its count
                    int BoxItemCount = 1;
                    if (ArgumentCount > 5)
                    {
                        BoxItemCount = Machine.GetInteger(A + 5);
                    }

                    Stage.PutEventTreasureBox(GetVector(Machine, A), Machine.GetFloat(A + 3), Machine.GetInteger(A + 4), BoxItemCount);
                    return true;

                case 1204: // _CHECK_GET_ITEM_LIMIT(&over)
                case 1205: // _CHECK_ITEM_OVER(&over)
                case 1206: // _GET_NOW_LOOP_NO(&loop)
                    Machine.SetInteger(A, 0);
                    return true;

                default:
                    return false;
            }
        }

        private static int GetItemCount(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ArgumentCount >= 2)
            {
                return Machine.GetInteger(A + 1);
            }

            return 1;
        }

        /// <summary>
        /// CItemSelect: the item board opens over the event, which goes on with the item chosen.
        /// </summary>
        private void OpenItemChoice(MonsterScriptMachine Machine, int A, int FirstItem, int ArgumentCount, bool IsUsedUp)
        {
            List<int> ListWantedItem = new List<int>();
            for (int I = FirstItem; I < ArgumentCount; ++I)
            {
                ListWantedItem.Add(Machine.GetInteger(A + I));
            }

            ItemAnswerSlot = Machine.GetReference(A);
            Stage.OpenEventItemChoice(ListWantedItem, IsUsedUp);
        }

        /// <summary>
        /// What the scripts of a floor's boxes ask for: the box they started from, the floor's own flags, its task and the way to the next one.
        /// </summary>
        private bool CallFloorFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 1217: // _PARTS_NAME_STRCMP(part, template, &order)
                    Machine.SetInteger(A + 2, GetFlag(Stage.GetFloor().GetRoomPartTemplateName(Machine.GetInteger(A)) != Machine.GetString(A + 1)));
                    return true;

                case 1246: // _PLACE_PARTS_NAME_STRCMP(part, name, &order)
                    Machine.SetInteger(A + 2, GetFlag(Stage.GetFloor().GetRoomPartName(Machine.GetInteger(A)) != Machine.GetString(A + 1)));
                    return true;

                case 1035: // _GET_EVENT_DATA(kind, &value...)
                    GetEventData(Machine, A, ArgumentCount);
                    return true;

                case 32: // _SET_LOCAL_FLAG(flag, value)
                    DicLocalFlagByNumber[Machine.GetInteger(A)] = Machine.GetInteger(A + 1);
                    return true;

                case 33: // _GET_LOCAL_FLAG(flag, &value)
                    Machine.SetInteger(A + 1, GetValue(DicLocalFlagByNumber, Machine.GetInteger(A)));
                    return true;

                case 72: // _GET_NOW_PARTY_CHARA(&townsperson)
                    Machine.SetInteger(A, Stage.GetEventAlly());
                    if (Stage.GetEventAlly() == 0)
                    {
                        Machine.SetInteger(A, NoAlly);
                    }

                    return true;

                case 70: // _GET_NPC_STATUS(townsperson, &status), which leaves the value alone for anyone who is no townsperson of the train
                    if (Machine.GetInteger(A) > LastTownsperson)
                    {
                        return true;
                    }

                    Machine.SetInteger(A + 1, StatusNone);
                    if (Recruits.HasJoined(Machine.GetInteger(A)))
                    {
                        Machine.SetInteger(A + 1, StatusInTrain);
                    }

                    if (Machine.GetInteger(A) == Stage.GetEventAlly())
                    {
                        Machine.SetInteger(A + 1, StatusInParty);
                    }
                    else if (Stage.IsVillageResident(Machine.GetInteger(A)))
                    {
                        Machine.SetInteger(A + 1, StatusAtHome);
                    }

                    return true;

                case 71: // _SET_NPC_STATUS(townsperson, status)
                    if (Machine.GetInteger(A) > 0 && Machine.GetInteger(A + 1) != StatusNone)
                    {
                        Recruits.Join(Machine.GetInteger(A));
                    }

                    if (Machine.GetInteger(A + 1) == StatusInParty)
                    {
                        Stage.SetEventAlly(Machine.GetInteger(A));
                    }
                    else if (Machine.GetInteger(A) == Stage.GetEventAlly())
                    {
                        Stage.LeaveEventAlly();
                    }

                    return true;

                case 512: // _GET_EQUIP_ITEMNO(character, place, &item): the scripts only ask for the weapon of the right hand
                    Machine.SetInteger(A + 2, Stage.GetHeldWeaponNumber(Machine.GetInteger(A)));
                    return true;

                case 1040: // _GET_FLOOR_INFO(dungeon, floor, kind, &value)
                    Machine.SetInteger(A + 3, Stage.GetEventFloorInfo(Machine.GetInteger(A) + GridDungeon.FirstDungeon, Machine.GetInteger(A + 1),
                        (ActionFloorRecord.InfoKinds)Machine.GetInteger(A + 2)));
                    return true;

                case 1250: // _ADD_YARIKOMI_MEDAL(count)
                    Stage.AddEventMedal(Machine.GetInteger(A));
                    return true;

                case 1258: // _AMG_GET_ATTR_STATUS(x, y, z, &out of the floor)
                    Machine.SetInteger(A + 3, GetFlag(Stage.GetFloor().IsOutside(GetVector(Machine, A))));
                    return true;

                case 1028: // _GET_NEAR_TBOX_POS(x, y, z, &x, &y, &z, &box)
                    ActionTreasureBox NearBox = Stage.GetNearTreasureBox(GetVector(Machine, A));
                    if (NearBox == null)
                    {
                        SetVector(Machine, A + 3, Vector3.Zero);
                        Machine.SetInteger(A + 6, NoTreasureBox);
                    }
                    else
                    {
                        SetVector(Machine, A + 3, NearBox.Position);
                        Machine.SetInteger(A + 6, 0);
                    }

                    return true;

                case 1022: // _GET_PARTS_ORIGIN(x, y, z, range, &x, &y, &z)
                    Vector3 PartOrigin;
                    if (Stage.GetFloor().GetNearPart(GetVector(Machine, A), out PartOrigin) != null)
                    {
                        SetVector(Machine, A + 4, PartOrigin);
                    }

                    return true;

                case 1050: // _GET_PARTS_FUNC_POS(x, y, z, range, name, &found, &x, &y, &z)
                    Vector3 PartPosition;
                    GridMapTemplate NearPart = Stage.GetFloor().GetNearPart(GetVector(Machine, A), out PartPosition);
                    if (NearPart == null)
                    {
                        return true;
                    }

                    GridMapPoint PartPoint = NearPart.GetPoint(Machine.GetString(A + 4));
                    Machine.SetInteger(A + 5, 0);
                    if (PartPoint != null)
                    {
                        Machine.SetInteger(A + 5, 1);
                        SetVector(Machine, A + 6, PartPosition + PartPoint.Position);
                    }

                    return true;

                case 1256: // _GET_FLOOR_STATUS(&seals)
                    Machine.SetInteger(A, Stage.GetFloorSeals());
                    return true;

                case 1257: // _SET_FLOOR_STATUS(seals, on)
                    if (Machine.GetInteger(A + 1) != 0)
                    {
                        Stage.SetFloorSeals(Stage.GetFloorSeals() | Machine.GetInteger(A));
                    }
                    else
                    {
                        Stage.SetFloorSeals(Stage.GetFloorSeals() & ~Machine.GetInteger(A));
                    }

                    return true;

                case 1037: // _DNG_GET_PREV_FLOOR(&floor): the one the party is on, so its title is shown and not the dungeon's map
                    Machine.SetInteger(A, Stage.GetFloorNumber());
                    return true;

                case 651: // _GET_BGM_NO(&music)
                    Machine.SetInteger(A, LoadedMusic);
                    return true;

                case 1208: // _IS_CLEAR_PRACTICE(leaving, &result, &message)
                    Machine.SetInteger(A + 1, (int)Stage.CheckEventTask());
                    Machine.SetInteger(A + 2, Stage.GetEventTaskMessage());
                    return true;

                case 1251: // _SET_MAP_EFFECT_ID(number)
                    MapEffectNumber = Machine.GetInteger(A);
                    return true;

                case 1252: // _GET_MAP_EFFECT_ID(&number)
                    Machine.SetInteger(A, MapEffectNumber);
                    return true;

                case 1254: // _DNG_FLOOR_FINISH: the dungeon's map, the piece on the floor the party leaves
                    Stage.GoToEventFloorMap(GridDungeon.GetDungeon(Stage.GetStageNumber() + GridDungeon.FirstDungeon), Stage.GetFloorNumber());
                    return true;

                case 1225: // _MINIMAP_DOOR_ENABLE(x, y, z)
                    Stage.OpenEventDoor(GetVector(Machine, A));
                    return true;

                default:
                    return false;
            }
        }

        private void LoadHouseResident(int CharacterNumber)
        {
            string PackPath = Stage.GetTownspersonPackPath(Stage.GetHouseResident(), false);
            GridMapPoint Point = Stage.GetFloor().Map.GetPoint(VillageHouseRoom.ResidentPointName);
            if (PackPath == string.Empty)
            {
                return;
            }

            // The church has no such place: who lives there stands in the middle of it.
            if (Point == null)
            {
                Point = new GridMapPoint(string.Empty, Vector3.Zero, Vector3.Zero);
            }

            Scene.LoadPack(CharacterNumber, PackPath);
            StoryEventObject Resident = Scene.GetCharacter(CharacterNumber);
            if (Resident != null)
            {
                Resident.SetPosition(Point.Position);
                Resident.SetRotation(new Vector3(0f, Point.Rotation.Y, 0f));
                Resident.SetMotion(ResidentMotion, ActionMotion.Restart, StoryEventObject.OwnStep);
            }
        }

        private void GetEventData(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            switch (Machine.GetInteger(A))
            {
                case DataFirstArgument:
                    Machine.SetInteger(A + 1, EventBox.Definition.FirstArgument);
                    break;

                case DataSecondArgument:
                    Machine.SetInteger(A + 1, EventBox.Definition.SecondArgument);
                    break;

                case DataButton:
                    Machine.SetInteger(A + 1, EventButton);
                    break;

                case DataCharacter:
                    Machine.SetInteger(A + 1, TalkCharacter);
                    break;

                case DataResident:
                    int TownspersonNumber = TalkCharacter;
                    if (TalkTownsperson != 0)
                    {
                        TownspersonNumber = TalkTownsperson;
                    }
                    else if (TalkCharacter >= MapPerson.FirstCharacter)
                    {
                        TownspersonNumber = TalkCharacter - MapPerson.FirstCharacter;
                    }
                    else if (TalkCharacter == VillageHouseRoom.ResidentCharacter)
                    {
                        TownspersonNumber = Stage.GetHouseResident();
                    }
                    else if (TalkCharacter == TownRoom.StandCharacter)
                    {
                        TownspersonNumber = Stage.GetStandResident();
                    }

                    int RegisteredVillager;
                    if (DicVillagerByCharacter.TryGetValue(TalkCharacter, out RegisteredVillager))
                    {
                        TownspersonNumber = RegisteredVillager;
                    }

                    Machine.SetInteger(A + 1, TownspersonNumber);
                    break;

                case DataSavePoint:
                    Machine.SetInteger(A + 1, SavePointNumber);
                    break;

                case DataPlace:
                    Vector3 BoxPosition = EventBox.World.Translation;
                    Machine.SetFloat(A + 1, BoxPosition.X);
                    Machine.SetFloat(A + 2, BoxPosition.Y);
                    Machine.SetFloat(A + 3, BoxPosition.Z);
                    Machine.SetFloat(A + 4, EventBox.GetAngle());
                    break;

                case DataPart:
                    // GetDungeonEventPoint: a floor starts in its way in, whose door its script moves.
                    string EventPartName = Stage.GetFloor().WayInPartName;
                    if (EventBox != null)
                    {
                        EventPartName = EventBox.PartName;
                    }

                    Machine.SetInteger(A + 1, Stage.GetFloor().GetRoomPartNumber(EventPartName));
                    break;

                case DataTurn:
                    if (ArgumentCount == 2)
                    {
                        Machine.SetFloat(A + 1, EventBox.GetAngle());
                    }

                    break;
            }
        }

        /// <summary>
        /// How far a point is from the line between two others, or PointOffLine when it stands before or after it.
        /// </summary>
        private static float GetLineDistance(Vector3 From, Vector3 To, Vector3 Point)
        {
            Vector3 Way = To - From;
            float Length = Way.Length();
            if (Length > 0f)
            {
                Way /= Length;
            }

            float Distance = Vector3.Dot(Point - From, Way);
            if (Distance < 0f || Distance > Length)
            {
                return PointOffLine;
            }

            return Vector3.Distance(Point, From + Way * Distance);
        }

        /// <summary>
        /// The dungeon's camera in the script's hands, and its few sums.
        /// </summary>
        private bool CallControlFunction(MonsterScriptMachine Machine, int Function, int A)
        {
            switch (Function)
            {
                case 1011: // _ANGLE_CMP(angle, other angle, tolerance, &side)
                    float Difference = MathHelper.WrapAngle(Machine.GetFloat(A) - Machine.GetFloat(A + 1));
                    int Side = Math.Sign(Difference);
                    if (Math.Abs(Difference) <= Machine.GetFloat(A + 2))
                    {
                        Side = 0;
                    }

                    Machine.SetInteger(A + 3, Side);
                    return true;

                case 1012: // _ANGLE_LIMIT(&angle)
                    Machine.SetFloat(A, MathHelper.WrapAngle(Machine.GetReferencedFloat(A)));
                    return true;

                case 84: // _GET_ROT_LOOK_POS(y, x, &angle)
                case 1010: // _ATAN2F(y, x, &angle)
                    Machine.SetFloat(A + 2, (float)Math.Atan2(Machine.GetFloat(A), Machine.GetFloat(A + 1)));
                    return true;

                case 1002: // _COPY_VECTOR(&vector, other vector)
                    SetVector(Machine, A, GetVector(Machine, A + 3));
                    return true;

                case 1003: // _ADD_VECTOR(&vector, other vector)
                    SetVector(Machine, A, GetReferencedVector(Machine, A) + GetVector(Machine, A + 3));
                    return true;

                case 1004: // _SUB_VECTOR(&vector, other vector)
                    SetVector(Machine, A, GetReferencedVector(Machine, A) - GetVector(Machine, A + 3));
                    return true;

                case 1005: // _SCALE_VECTOR(&vector, scale)
                    SetVector(Machine, A, GetReferencedVector(Machine, A) * Machine.GetFloat(A + 3));
                    return true;

                case 1000: // _ZERO_VECTOR(&vector)
                    SetVector(Machine, A, Vector3.Zero);
                    return true;

                case 1001: // _NORMAL_VECTOR(&vector)
                    Vector3 Normal = GetReferencedVector(Machine, A);
                    if (Normal.LengthSquared() > 0f)
                    {
                        Normal.Normalize();
                    }

                    SetVector(Machine, A, Normal);
                    return true;

                case 1014: // _LINE_POINT_DIST(from, to, point, &distance)
                    Machine.SetFloat(A + 9, GetLineDistance(GetVector(Machine, A), GetVector(Machine, A + 3), GetVector(Machine, A + 6)));
                    return true;

                case 1008: // _DIST_VECTOR2(from, to, &distance)
                    Machine.SetFloat(A + 6, Vector3.Distance(GetVector(Machine, A), GetVector(Machine, A + 3)));
                    return true;

                case 1224: // _GET_DEBUG_FLAG(&flag)
                    Machine.SetInteger(A, 0);
                    return true;

                case 1007: // _DIST_VECTOR(x, y, z, &length)
                    Machine.SetFloat(A + 3, GetVector(Machine, A).Length());
                    return true;

                case 536: // _GET_REF_ANGLE(from, to, &angle)
                    Vector3 Way = GetVector(Machine, A + 3) - GetVector(Machine, A);
                    Machine.SetFloat(A + 6, (float)Math.Atan2(Way.X, Way.Z));
                    return true;

                case 540: // _GET_FCAMERA_ANGLE(&angle)
                    Machine.SetFloat(A, Stage.GetEventCameraAngle());
                    return true;

                case 1013: // _GET_RAND(limit, &value): a number under the limit, of its kind
                    if (Machine.GetKind(A) == MonsterScriptValue.ValueKinds.Float)
                    {
                        Machine.SetFloat(A + 1, Machine.GetFloat(A) * (float)EventRandom.NextDouble());
                    }
                    else
                    {
                        Machine.SetInteger(A + 1, (int)(Machine.GetInteger(A) * EventRandom.NextDouble()));
                    }

                    return true;

                case 581: // _SET_EVENT_DATA(kind, value): who the talk is with
                    if (Machine.GetInteger(A) == DataCharacter)
                    {
                        SetTalkCharacter(Machine.GetInteger(A + 1));
                    }
                    else if (Machine.GetInteger(A) == DataResident)
                    {
                        TalkTownsperson = Machine.GetInteger(A + 1);
                    }

                    return true;

                case 528: // _SET_FCAMERA_FOLLOW(x, y, z)
                    Stage.SetEventCameraFollow(GetVector(Machine, A));
                    return true;

                case 1027: // _CTRLC_MOVE_RANGE(near height, far height, least distance, most distance)
                    Stage.SetEventCameraRange(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), Machine.GetFloat(A + 3));
                    return true;

                case 1216: // _CTRLC_ROT_BACK(angle)
                    Stage.TurnEventCamera(Machine.GetFloat(A));
                    return true;

                case 1025: // _CTRLC_MOVE_CAMERA(character): done with _CTRLC_STEP
                    return true;

                case 506: // _GET_BEFORE_CAMERA_POS(&x, &y, &z)
                case 524: // _GET_BEFORE_CAMERA_NEXT_POS(&x, &y, &z)
                    SetVector(Machine, A, Stage.GetCameraPositionBefore());
                    return true;

                case 507: // _GET_BEFORE_CAMERA_REF(&x, &y, &z)
                case 525: // _GET_BEFORE_CAMERA_NEXT_REF(&x, &y, &z)
                    SetVector(Machine, A, Stage.GetCameraReferenceBefore());
                    return true;

                case 1024: // _CTRLC_SET_ROTATE(angle)
                    Stage.SetEventCameraAngle(Machine.GetFloat(A));
                    return true;

                case 1039: // _SET_FLOOR_INFO(dungeon, floor, kind, value): the events write the floor's geostone and its Spheda
                    if (Machine.GetInteger(A + 2) == FloorFlagInfo && Machine.GetInteger(A + 3) == GeostoneFoundFlag)
                    {
                        Stage.TakeGeostone();
                    }

                    Stage.SetEventFloorInfo(Machine.GetInteger(A) + GridDungeon.FirstDungeon, Machine.GetInteger(A + 1),
                        (ActionFloorRecord.InfoKinds)Machine.GetInteger(A + 2), Machine.GetInteger(A + 3));

                    return true;

                case 1023: // _CTRLC_STEP
                    Vector3 EyePosition;
                    Vector3 EyeReference;
                    Stage.StepEventCamera(Scene.GetFollowRise(), out EyePosition, out EyeReference);
                    Scene.SetCamera(Scene.Origin.GetScenePosition(EyePosition), Scene.Origin.GetScenePosition(EyeReference));
                    return true;

                default:
                    return false;
            }
        }

        private bool CallDungeonFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 52: // _RESET_CAMERA(which, angle, height)
                    ResetCamera(Machine, A, ArgumentCount);
                    return true;

                case 53: // _GET_ACTIVE_CHR_NO(&character)
                    Machine.SetInteger(A, Stage.GetPlayer().Character.Number);
                    return true;

                case 54: // _SET_ACTIVE_CHR_NO: done by _DNG_SETUP_MAIN_UNIT
                    return true;

                case 1077: // _DNG_SETUP_MAIN_UNIT(character)
                    if (Stage.GetPlayer().Character.Number != Machine.GetInteger(A))
                    {
                        Stage.SetMainUnit(Machine.GetInteger(A));
                        Scene.RestorePartyCharacter();
                    }

                    return true;

                case 1078: // _JOIN_PARTY_MEMBER(character, on), or (character, &joined)
                    if (Machine.GetKind(A + 1) == MonsterScriptValue.ValueKinds.Reference)
                    {
                        Machine.SetInteger(A + 1, GetFlag(ListPartyMember.Contains(Machine.GetInteger(A))));
                    }
                    else
                    {
                        SetPartyMember(Machine.GetInteger(A), Machine.GetInteger(A + 1) == 1);
                    }

                    return true;

                case 1222: // _ACTCHR_SET_DEF_MOTION(character)
                    Stage.GetPlayer().ResetAction();
                    return true;

                case 1202: // _ADD_HP_RATE(rate, mode): the scripts only give all of it back
                    Stage.GetPlayer().HP = Stage.GetPlayer().MaximumHP;
                    return true;

                case 56: // _DNG_GET_FLOOR_ID(&floor)
                    Machine.SetInteger(A, Stage.GetFloorNumber());
                    return true;

                case 538: // _DNG_GET_STAGE_ID(&dungeon)
                    Machine.SetInteger(A, Stage.GetStageNumber());
                    return true;

                case 1041: // _GET_NEXT_FLOOR(floor, way, &next)
                    Machine.SetInteger(A + 2, Stage.GetNextFloor(Machine.GetInteger(A), Machine.GetInteger(A + 1)));
                    return true;

                case 55: // _DNG_SET_FLOOR_ID(floor)
                    NextFloor = Machine.GetInteger(A);
                    return true;

                case 67: // _AUTO_SET_MONSTER(monster, position, rotation), or (-1) for the floor's own, which are placed with it
                    if (ArgumentCount > 1)
                    {
                        Stage.PlaceEventMonster(Machine.GetInteger(A), GetVector(Machine, A + 1), Machine.GetFloat(A + 5));
                    }

                    return true;

                case 562: // _DEL_MONSTER
                    Stage.RemoveEventMonsters();
                    return true;

                case 93: // _FUNC_POINT_SHOW(part, event box, on)
                    string BoxPartName = Scene.GetPartName(Machine, A);
                    VillagePlacedPart BoxPart = Stage.GetVillagePart(BoxPartName);
                    if (BoxPart != null)
                    {
                        BoxPartName = BoxPart.Name;
                    }

                    Stage.GetFloor().ShowEvent(BoxPartName, Machine.GetString(A + 1), Machine.GetInteger(A + 2) != 0);
                    return true;

                case 556: // _SET_STATUS(kind, number, bits[, on]): a character's; the map is not drawn in the fog of its own
                    if (Machine.GetInteger(A) == StatusCharacter)
                    {
                        Scene.SetCharacterStatus(Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), ArgumentCount < 4 || Machine.GetInteger(A + 3) != 0);
                    }

                    return true;

                case 1044: // _DNG_PAUSE(bits, on)
                    PauseBits &= ~Machine.GetInteger(A);
                    if (Machine.GetInteger(A + 1) != 0)
                    {
                        PauseBits |= Machine.GetInteger(A);
                    }

                    return true;

                case 1045: // _DNG_CHECK_PAUSE(bits, &on)
                    Machine.SetInteger(A + 1, PauseBits & Machine.GetInteger(A));
                    return true;

                case 1046: // _DNG_RESET_TIMER
                    Stage.ResetEventTimer();
                    return true;

                case 1067: // _SET_STATUSBAR_SHOW(on, speed)
                    float Speed = DefaultStatusBarSpeed;
                    if (ArgumentCount > 1)
                    {
                        Speed = Machine.GetFloat(A + 1);
                    }

                    Stage.SetEventStatusBar(Machine.GetInteger(A) != 0, Speed);
                    return true;

                default:
                    return false;
            }
        }

        /// <summary>
        /// _RESET_CAMERA: the camera follows the character from where the event's one is, or from an angle to the way the character faces.
        /// </summary>
        private void ResetCamera(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            StoryEventObject Leader = Scene.GetCharacter(ActionCharacter.CharacterMax);
            float Angle = 0f;
            if (ArgumentCount > 1)
            {
                Angle = Machine.GetFloat(A + 1);
            }

            HasFollowCamera = true;
            IsFollowHeightKept = Machine.GetInteger(A) != 0 && ArgumentCount < 3;
            if (Machine.GetInteger(A) == 0)
            {
                Vector3 Offset = Scene.GetCameraPosition() - Leader.GetPosition();
                FollowDistance = new Vector2(Offset.X, Offset.Z).Length();
                FollowHeight = Offset.Y - GridFloorCamera.FollowOffsetHeight;
                FollowAngle = (float)Math.Atan2(Offset.X, Offset.Z);
            }
            else
            {
                FollowDistance = 0f;
                FollowAngle = Leader.GetRotation().Y + Angle;
            }

            if (ArgumentCount > 2)
            {
                FollowHeight = Machine.GetFloat(A + 2);
            }
        }

        private bool CallEffectFunction(MonsterScriptMachine Machine, int Function, int A, int ArgumentCount)
        {
            switch (Function)
            {
                case 1102: // _ESM_CLEAR
                    Effects.Clear();
                    return true;

                case 1104: // _ESM_CREATE(effect, user, &slot)
                    int UserId = -1;
                    if (ArgumentCount > 1)
                    {
                        UserId = Machine.GetInteger(A + 1);
                    }

                    int EffectSlot = Stage.CreateEventEffect(Machine.GetString(A), UserId, ArgumentCount > 2);
                    if (ArgumentCount > 2)
                    {
                        Machine.SetInteger(A + 2, EffectSlot);
                    }

                    return true;

                case 1105: // _ESM_FINISH(user, slot)
                    Effects.SetProgram(Machine.GetInteger(A), Machine.GetInteger(A + 1), ActionEffect.ProgramFinish);
                    return true;

                case 1109: // _ESM_SET_TARGET_ID(character)
                    Effects.SetTargetId(-1, -1, Machine.GetInteger(A));
                    return true;

                case 1111: // _ESM_SET_VALUE(number, value)
                    Effects.SetValue(-1, -1, Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    return true;

                case 1107: // _ESM_SET_VECT1(x, y, z)
                    Effects.SetWorkVector1(-1, -1, GetVector(Machine, A));
                    return true;

                case 1108: // _ESM_SET_VECT2(x, y, z)
                    Effects.SetWorkVector2(-1, -1, GetVector(Machine, A));
                    return true;

                default:
                    return false;
            }
        }
    }
}
