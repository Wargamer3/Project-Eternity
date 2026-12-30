using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Everything of one of the players of Dark Cloud: the pad they hold, the character they control, its camera, its menus and what it does.
    /// </summary>
    public class DungeonSeat
    {
        public const int NoMember = -1;

        public readonly bool IsFirst;
        public readonly PlayerPad Pad;

        /// <summary>
        /// Where the player is: the floor or the town of both, or a house of its own.
        /// </summary>
        public DungeonPlace Place;

        /// <summary>
        /// OK pressed since the last tick.
        /// </summary>
        public bool IsAttackPressed;

        /// <summary>
        /// How much of the help a fallen player needs was given, from 0 to 1.
        /// </summary>
        public float RescueRate;

        /// <summary>
        /// The character the player had while both played, which it takes again after a scene, or NoMember.
        /// </summary>
        public int KeptMember;

        /// <summary>
        /// Where the player stood as the other one went on alone, and where that one was.
        /// </summary>
        public DungeonFloor LeftFloor;
        public Vector3 LeftPosition;
        public float LeftFacing;
        public Vector3 LeadPosition;

        /// <summary>
        /// What the character steals flies to it (CStealItem).
        /// </summary>
        public readonly DungeonStolenItems StolenItems;

        public int TownPadBits;
        public int ShopPadBits;

        /// <summary>
        /// The pad bits pressed since the last event tick, which the next one reads.
        /// </summary>
        public int EventPadDownBits;
        public int CurrentMember;
        public DungeonPlayer Player;
        public PlayerCharacter Character;
        public CharacterModel PlayerModel;
        public CharacterModel PlayerHandModel;
        public CharacterModel PlayerShadowModel;
        public ShadowMesh PlayerShadowMesh;
        public Weapon StartingWeapon;
        public Weapon BrokenWeapon;
        public List<DungeonShotEffect> ListPlayerShotEffect;
        public string HeldWeaponModelName;
        public CharacterModel HeldWeaponModel;

        /// <summary>
        /// The map the player's cloths last stepped on: they start over from rest on another.
        /// </summary>
        public DungeonFloor ClothFloor;
        public DungeonCamera Camera;
        public readonly DungeonLockOn LockOn;
        public readonly DungeonHealingWater HealingWater;
        public readonly DungeonFlameBar FlameBar;
        public readonly DungeonWeaponTrail WeaponTrail;

        /// <summary>
        /// The effect the character's charge holds on its frame (ruby_effect_id), or null.
        /// </summary>
        public DungeonShot ChargeOrb;
        public DungeonHud Hud;
        public ItemMenu Menu;
        public DungeonMenu MenuBar;
        public WeaponMenu WeaponPage;
        public QuickChangeRing ChangeRing;
        public OptionMenu OptionPage;
        public DungeonDrop RefusedDrop;
        public Item ThrowingItem;
        public int ThrowingSlot;
        public Item DrinkingItem;
        public int DrinkingSlot;
        public double CancelHeldSeconds;
        public int SelectedQuickSlot;
        public int FallenWaitTicks;

        /// <summary>
        /// The frames left before the fallen leader's wait ends by itself (DeadKeyWait).
        /// </summary>
        public int FallenKeyTicks;
        public string Message;
        public int MessageTicksLeft;
        public bool IsMessageKeyed;
        public float ChangeEffectFrame;
        public bool IsChangeEffectShown;

        /// <summary>
        /// The box whose event Toan stands in and can open, shown by the "!" marker; null when there is none.
        /// </summary>
        public DungeonTreasureBox EventBox;

        /// <summary>
        /// The Atla ball whose event Toan stands in, shown by the "!" marker; null when there is none.
        /// </summary>
        public DungeonAtlaBall EventAtla;

        /// <summary>
        /// The event place of a fixed map Toan stands at (SearchDataSlotPos2), shown by the "!" marker, and the hit place a weapon set off
        /// this tick (CheckCollisionDataHit), whose program starts on the next one.
        /// </summary>
        public DungeonMapMarker EventMarker;
        public DungeonMapMarker HitMarker;
        public bool HasTrapHit;
        public float EventPlayerSeconds;
        public int ShownPlayerMotionSerial;
        public DungeonLensFlare LensFlare;
        public bool IsLensFlareShown;
        public Vector2 LensFlarePlace;

        /// <summary>
        /// How long the player has walked in the town or the house, and the mark a program shows over it (_SHOW_EXCLAMATION_MARK).
        /// </summary>
        public int TownWalkTicks;
        public bool IsTownMarkShown;

        /// <summary>
        /// A town's doors (edit_in): where the player stood; the door gone through (EdEventInfo.door_open_cnt counting down, 160 going in, 140 going
        /// out) with the motion it plays and its sound kind, the interior, plot and start event it leads to, and the program the town runs once back
        /// outside (_GOTO_OUTSIDE).
        /// </summary>
        public Vector3 TownPlayerPosition;
        public float TownPlayerFacing;
        public bool IsDoorRunning;
        public bool IsDoorEntering;
        public bool IsDoorFromScript;
        public GeoramaDoor OpenedDoor;

        /// <summary>
        /// The story goes through the door: both players do.
        /// </summary>
        public bool IsDoorForBoth;
        public int DoorTicksLeft;

        /// <summary>
        /// The towns' own Toan, who knows how to open a door, in the player's place while the door runs; null otherwise.
        /// </summary>
        public DungeonEventCharacter DoorCharacter;
        public int DoorSoundKind;
        public string DoorInterior;
        public int DoorPlot;
        public int DoorStartEvent;
        public int OutsideProgram;

        /// <summary>
        /// The dark over the player's half alone, from 0 to full, as it goes through a door while the other one stays, and its change a tick.
        /// </summary>
        public float DoorShade;
        public float DoorShadeStep;

        /// <summary>
        /// The event scripts' speech bubble.
        /// </summary>
        public readonly MessageBubble EventBubble;
        public readonly GeoramaTalk Talk;
        public int TalkSlot;

        /// <summary>
        /// The villager slot EdSearchNearNPC found last (talk_target), or none.
        /// </summary>
        public int TalkTargetSlot;

        /// <summary>
        /// The town's item shop (ShopNoInput below 100) and storage (from 100), the one open, its keys gathered between ticks, and their
        /// messages; the store the storage shops share.
        /// </summary>
        public ItemShop TownShop;
        public StorageShop TownStorage;
        public ShopBoardMenu ActiveShop;
        public int VillagerNameMessage;
        public string VillagerName;

        public DungeonSeat(bool IsFirst)
        {
            this.IsFirst = IsFirst;
            Pad = new PlayerPad(IsFirst, PadKeys.CreateDarkCloud());
            Place = null;
            IsAttackPressed = false;
            RescueRate = 0f;
            KeptMember = NoMember;
            LeftFloor = null;
            LeftPosition = Vector3.Zero;
            LeftFacing = 0f;
            LeadPosition = Vector3.Zero;
            StolenItems = new DungeonStolenItems();
            TownPadBits = 0;
            ShopPadBits = 0;
            EventPadDownBits = 0;
            CurrentMember = 0;
            Player = null;
            Character = null;
            PlayerModel = null;
            PlayerHandModel = null;
            PlayerShadowModel = null;
            PlayerShadowMesh = null;
            StartingWeapon = null;
            BrokenWeapon = null;
            ListPlayerShotEffect = new List<DungeonShotEffect>();
            HeldWeaponModelName = string.Empty;
            HeldWeaponModel = null;
            ClothFloor = null;
            Camera = null;
            LockOn = new DungeonLockOn();
            HealingWater = new DungeonHealingWater();
            FlameBar = new DungeonFlameBar();
            WeaponTrail = new DungeonWeaponTrail();
            ChargeOrb = null;
            Hud = null;
            Menu = null;
            MenuBar = null;
            WeaponPage = null;
            ChangeRing = null;
            OptionPage = null;
            RefusedDrop = null;
            ThrowingItem = null;
            ThrowingSlot = 0;
            DrinkingItem = null;
            DrinkingSlot = 0;
            CancelHeldSeconds = 0;
            SelectedQuickSlot = 0;
            FallenWaitTicks = 0;
            FallenKeyTicks = 0;
            Message = string.Empty;
            MessageTicksLeft = 0;
            IsMessageKeyed = false;
            ChangeEffectFrame = 0f;
            IsChangeEffectShown = false;
            EventBox = null;
            EventAtla = null;
            EventMarker = null;
            HitMarker = null;
            HasTrapHit = false;
            EventPlayerSeconds = 0f;
            ShownPlayerMotionSerial = 0;
            LensFlare = null;
            IsLensFlareShown = false;
            LensFlarePlace = Vector2.Zero;
            TownWalkTicks = 0;
            IsTownMarkShown = false;
            TownPlayerPosition = Vector3.Zero;
            TownPlayerFacing = 0f;
            IsDoorRunning = false;
            IsDoorEntering = false;
            IsDoorFromScript = false;
            OpenedDoor = null;
            IsDoorForBoth = false;
            DoorTicksLeft = 0;
            DoorCharacter = null;
            DoorSoundKind = GeoramaDoor.NoSound;
            DoorInterior = string.Empty;
            DoorPlot = 0;
            DoorStartEvent = DungeonEventScript.NoMapEvent;
            OutsideProgram = DungeonEventScript.NoMapEvent;
            DoorShade = 0f;
            DoorShadeStep = 0f;
            EventBubble = new MessageBubble(new Random());
            Talk = new GeoramaTalk(new Random());
            TalkSlot = GeoramaVillagers.NoSlot;
            TalkTargetSlot = GeoramaVillagers.NoSlot;
            TownShop = null;
            TownStorage = null;
            ActiveShop = null;
            VillagerNameMessage = -1;
            VillagerName = string.Empty;
        }
    }
}
