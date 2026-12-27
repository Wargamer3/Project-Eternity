using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What belongs to one of the two players of Dark Cloud 2: the pad, the character on the floor, the camera, the gauges, the menus and the event under
    /// way. The party, its bag and the floor are everyone's.
    /// </summary>
    public class PlayerSeat
    {
        public readonly bool IsFirst;
        public readonly PlayerPad Pad;

        /// <summary>
        /// Where the player is.
        /// </summary>
        public TownPlace Place;
        public readonly PadVibration Vibration;
        public readonly ActionCharacterInput PlayerInput;

        /// <summary>
        /// The presses kept until the next tick.
        /// </summary>
        public bool IsConfirmLatched;
        public bool IsSquareLatched;
        public bool IsCancelLatched;

        /// <summary>
        /// The member of the party on the floor, its character there and the weapons in its hands.
        /// </summary>
        public ActionPartyMember ActiveMember;
        public ActionCharacter Player;
        public Weapon MainWeapon;
        public Weapon SubWeapon;
        public CharacterModel MainWeaponModel;
        public CharacterModel SubWeaponModel;

        public GridFloorCamera Camera;
        public GridFixedCamera ActiveFixedCamera;
        public int FixedCameraAge;

        /// <summary>
        /// Where the camera was heading before an event.
        /// </summary>
        public Vector3 SavedCameraPosition;
        public Vector3 SavedCameraTarget;
        public float SavedCameraHeight;

        /// <summary>
        /// The gauges, the marks and the messages over the floor.
        /// </summary>
        public ActionStatusBoard StatusBoard;
        public ActionMiniMap MiniMap;
        public readonly ActionLockOnMark LockOnMark;
        public readonly ActionMessageTasks MessageTasks;
        public readonly ActionLevelUpInfo LevelUpInfo;
        public DarkCloud2ActiveItems ActiveItems;

        /// <summary>
        /// The time its ticks have not used yet: an event or a menu of one player leaves the other's alone.
        /// </summary>
        public double TickTimeLeft;
        public int LowLifeTicks;
        public int DeadTicks;

        /// <summary>
        /// npc_heal_cnt, the ticks toward the healer's next 5%, and the life it gave that does not make a whole point yet (the game's life gauge is a float,
        /// COMMON_GAGE::AddRate).
        /// </summary>
        public int AllyHealTicks;
        public float AllyHealFraction;

        /// <summary>
        /// How far the other player has helped the fallen character up, from 0 to 1.
        /// </summary>
        public float RescueRate;

        /// <summary>
        /// The character stands by something to use this update.
        /// </summary>
        public bool IsRedMarkShown;

        /// <summary>
        /// How dark the floor still is while it fades in after the partner menu (0 to 1).
        /// </summary>
        public float FloorShade;

        /// <summary>
        /// The way on's gate: which part of its event runs, the box the player is in, whether the player stood in an open gate's box last tick (its
        /// question asks again once the player left it), and the tick of its opening (-1 when it is not opening).
        /// </summary>
        public GateSteps GateStep;
        public GridPlacedEvent GateEvent;
        public bool IsGateTouched;
        public int GateTicks;

        /// <summary>
        /// The locked door the character used and the tick of its opening (-1 when it is not opening).
        /// </summary>
        public GridPlacedEvent DoorEvent;
        public int DoorTicks;

        /// <summary>
        /// The tick of the character's refusal of a wrong item (-1 when there is none), and the angles it turns from and to.
        /// </summary>
        public int RefusalTicks;
        public float RefusalStartAngle;
        public float RefusalTurn;

        public FloorEventSteps FloorEventStep;
        public int FloorEventTicks;

        /// <summary>
        /// Event 1200 for the monster form: the partner menu opened by _MENU_CHARA_CHENGE once the form fell.
        /// </summary>
        public bool IsFormDeathMenu;

        /// <summary>
        /// EventScene's CFadeInOut for _SET_CROSSFADE: the seconds the event's last picture still dissolves over the floor (FadeStep takes 128 / 15 off
        /// its alpha each 30th of a second, whatever the floor does) out of CrossfadeTime, and that picture (the screen drawn into it while the coin or
        /// a treasure box runs, as CaptureScreen stores the back buffer).
        /// </summary>
        public float CrossfadeTimeLeft;
        public float CrossfadeTime;
        public RenderTarget2D CrossfadeTarget;

        /// <summary>
        /// The target the scene is drawn into while the last picture dissolves over it.
        /// </summary>
        public RenderTarget2D DissolvedTarget;

        /// <summary>
        /// The member whose page the item menu shows; ActiveMember is the one on the floor.
        /// </summary>
        public ActionPartyMember MenuMember;
        public ItemMenuStage LensStage;
        public ItemUseEffects UseEffects;
        public ActionItemMenu ItemMenu;
        public WeaponSynthesisMenu SynthesisMenu;
        public DarkCloud2FishSteam FishSteam;

        /// <summary>
        /// The effects around the member of the lens, while the ones of the floor are stopped.
        /// </summary>
        public ActionEffects LensEffects;

        /// <summary>
        /// What the command window was opened on: a weapon of the member with its place in the bag, or an item pile with its slot of the bag. The
        /// places are -1 for what the member holds or for an active item.
        /// </summary>
        public ActionCommandWindow CommandWindow;
        public OwnedWeapon CommandWeapon;
        public PartyBagSlot CommandSlot;
        public int CommandWeaponIndex;
        public int CommandSlotIndex;

        /// <summary>
        /// The partner menu and the monster box (CMenuMosSelect) it opens.
        /// </summary>
        public ActionPartnerMenu PartnerMenu;
        public ActionMonsterBox MonsterBox;
        public ActionQuickChange QuickChange;

        /// <summary>
        /// The main menu (Triangle) and its pages.
        /// </summary>
        public DarkCloud2MainMenu MainMenu;
        public DarkCloud2OptionMenu OptionMenu;
        public DarkCloud2HelpMenu HelpMenu;
        public DarkCloud2WorldMap WorldMap;
        public InventionMenu Inventions;
        public DarkCloud2MonsterBook MonsterBook;

        /// <summary>
        /// The model loaded for a page of the Monster Notes alone, freed with the page.
        /// </summary>
        public string BookModelPath;

        /// <summary>
        /// The memos, and the one that is open or the last one that was.
        /// </summary>
        public ScoopMemo Memo;
        public QuestMemo Notebook;
        public MemoBoard OpenMemo;

        /// <summary>
        /// The board to type a name on: the weapon or part of the bag it is open for, or null, or the ridepod's.
        /// </summary>
        public DarkCloud2NameBoard NameBoard;
        public OwnedWeapon NamedWeapon;
        public bool IsRidepodNamed;

        /// <summary>
        /// The view from the character's eye, and Max's camera.
        /// </summary>
        public PhotoCamera MaxCamera;

        /// <summary>
        /// The door the player goes through, whose house its menu shows, the box of that house, and the door whose program runs before it opens.
        /// </summary>
        public readonly VillageHouseDoor HouseDoor;
        public int ShownResident;
        public GridPlacedEvent PendingHouseBox;
        public GridPlacedEvent PendingDoorBox;

        /// <summary>
        /// How dark the player's part of the screen still is as it comes through a door alone.
        /// </summary>
        public float ArrivalShade;

        /// <summary>
        /// The shop the player is in, and the box of the map its character stands in.
        /// </summary>
        public DarkCloud2ShopMenu ShopMenu;
        public GridPlacedEvent StoryBox;

        /// <summary>
        /// The floor the player left for what the other one shows on the whole screen, where its character stood and where the other's did.
        /// </summary>
        public GridFloor LeftFloor;
        public Vector3 LeftPosition;
        public float LeftFacing;
        public Vector3 LeadPosition;

        /// <summary>
        /// A menu or an event held the player at its last turn; in a town the other one goes on.
        /// </summary>
        public bool IsBusy;

        /// <summary>
        /// The story event of the player is only a talk, which its own part of the screen shows.
        /// </summary>
        public bool IsTalking;

        public PlayerSeat(bool IsFirst, PadVibration Vibration)
        {
            this.IsFirst = IsFirst;
            this.Vibration = Vibration;
            Pad = new PlayerPad(IsFirst, PadKeys.CreateDarkCloud2());
            Place = null;
            TickTimeLeft = 0;
            AllyHealTicks = 0;
            AllyHealFraction = 0f;
            PlayerInput = new ActionCharacterInput();
            IsConfirmLatched = false;
            IsSquareLatched = false;
            IsCancelLatched = false;
            ActiveMember = null;
            Player = null;
            MainWeapon = null;
            SubWeapon = null;
            MainWeaponModel = null;
            SubWeaponModel = null;
            Camera = null;
            ActiveFixedCamera = null;
            FixedCameraAge = 0;
            SavedCameraPosition = Vector3.Zero;
            SavedCameraTarget = Vector3.Zero;
            SavedCameraHeight = 0f;
            StatusBoard = null;
            MiniMap = null;
            LockOnMark = new ActionLockOnMark();
            MessageTasks = new ActionMessageTasks();
            LevelUpInfo = new ActionLevelUpInfo();
            ActiveItems = null;
            LowLifeTicks = 0;
            DeadTicks = 0;
            RescueRate = 0f;
            IsRedMarkShown = false;
            FloorShade = 0f;
            GateStep = GateSteps.None;
            GateEvent = null;
            IsGateTouched = false;
            GateTicks = -1;
            DoorEvent = null;
            DoorTicks = -1;
            RefusalTicks = -1;
            RefusalStartAngle = 0f;
            RefusalTurn = 0f;
            FloorEventStep = FloorEventSteps.None;
            FloorEventTicks = 0;
            IsFormDeathMenu = false;
            CrossfadeTimeLeft = 0f;
            CrossfadeTime = 0f;
            CrossfadeTarget = null;
            DissolvedTarget = null;
            MenuMember = null;
            LensStage = null;
            UseEffects = null;
            ItemMenu = null;
            SynthesisMenu = null;
            FishSteam = null;
            LensEffects = null;
            CommandWindow = null;
            CommandWeapon = null;
            CommandSlot = null;
            CommandWeaponIndex = -1;
            CommandSlotIndex = -1;
            PartnerMenu = null;
            MonsterBox = null;
            QuickChange = null;
            MainMenu = null;
            OptionMenu = null;
            HelpMenu = null;
            WorldMap = null;
            Inventions = null;
            MonsterBook = null;
            BookModelPath = string.Empty;
            Memo = null;
            Notebook = null;
            OpenMemo = null;
            NameBoard = null;
            NamedWeapon = null;
            IsRidepodNamed = false;
            MaxCamera = null;
            HouseDoor = new VillageHouseDoor();
            ShownResident = VillagePlacedPart.NoResident;
            PendingHouseBox = null;
            PendingDoorBox = null;
            ArrivalShade = 0f;
            ShopMenu = null;
            StoryBox = null;
            LeftFloor = null;
            LeftPosition = Vector3.Zero;
            LeftFacing = 0f;
            LeadPosition = Vector3.Zero;
            IsBusy = false;
            IsTalking = false;
        }
    }
}
