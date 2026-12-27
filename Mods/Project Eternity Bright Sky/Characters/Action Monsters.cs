using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The monsters of a Dark Cloud 2 floor (CMonsterMan): up to 24, characters 24 to 47, with the hits they and the player deal. ThinkHost moves
    /// them a tick, CheckDamage hurts them with the hits that touch them, and AutoSetMonster places a floor's monsters from its mos_place table.
    /// </summary>
    public class ActionMonsters
    {
        /// <summary>
        /// How far the battle is without a monster (IsBattleStyleDist).
        /// </summary>
        private const float NoBattleDistance = 999999f;

        public const int MonsterCount = 24;

        /// <summary>
        /// CheckMonsterTolk: a monster talks to the form within 90.
        /// </summary>
        public const float TalkDistance = 90f;

        /// <summary>
        /// DNG_LOCK_ON (battle_area.lock_on_mode): the nearest monster, or the cancel button stepping through the monster slots.
        /// </summary>
        public const int LockOnNearest = 0;
        public const int LockOnSelect = 2;

        /// <summary>
        /// The priority_limit of each floor: how many monsters nearest their target are in sight.
        /// </summary>
        private const int FloorPriorityLimit = 5;

        /// <summary>
        /// The bits of the battle area's pause_flag that monsters' scripts set (DNG_PAUSE_PLAYER_STEP and DNG_PAUSE_PLAYER_CONTROL).
        /// </summary>
        private const int PausePlayer = 0x2 | 0x4;

        public const int SharedVariableCount = ActionMonster.SharedVariableEnd - ActionMonster.VariableCount;

        /// <summary>
        /// DAMAGE_KIND rows the damage reacts to without a knock-back (react_tbl): the guns and magic.
        /// </summary>
        private const int KindLaserGun = 2;
        private const int KindGrenade = 3;
        private const int KindMonicaMagic = 5;
        private const int KindRidepodPunch = 11;
        private const int KindRidepodSword = 12;
        private const int KindMonsterOther = 21;
        private const int KindItem = 25;

        /// <summary>
        /// The battle bank's sounds of a hurt monster (CMonsterMan::CheckDamage): no damage, then by the hit's kind; the monster's own bank's
        /// sound when it staggers.
        /// </summary>
        private const int SoundNoDamage = 0x26;
        private const int SoundHitBlunt = 0x1C;
        private const int SoundHitGun = 0x1A;
        private const int SoundHitSlash = 0x1B;
        private const int SoundHitPunch = 0x19;
        private const int SoundOwnDamage = 0xB;

        /// <summary>
        /// vs_attk_index: which of the 12 attack kind rates (ext_param) a hit kind uses.
        /// </summary>
        private static readonly int[] ArrayAttackKindIndex = new int[] { 0, 1, 2, 3, 4, 5, 0, 0, 0, 0, 0, 6, 7, 8, 9, 0, 0, 0, 0, 0, 10, 10, 0, 0, 0, 11 };

        private const float ElementScale = 0.007843138f;
        private const float RoundingThreshold = 0.00005f;
        private const int StaggerTicks = 60;
        private const int PiyoriTicks = 120;
        private const float BlowSpeed = 2f;
        private const int BlowTicks = 3;
        private const int ShakeTicks = 4;

        /// <summary>
        /// With two players a monster turns to the other one once it is clearly nearer, then keeps it for two seconds at least.
        /// </summary>
        private const float NearerPlayerRate = 0.7f;
        private const int TargetKeepTicks = 60;

        /// <summary>
        /// DistCheck_Action2 and SearchMapFlatPosition's numbers.
        /// </summary>
        private const float LockOnRange = 400f;
        private const float PlaceSpread = 320f;
        private const float PlaceRayHeight = 4200f;
        private const float PlaceBoxHalfWidth = 100f;
        private const float PlaceBoxHalfHeight = 4160f;
        private const float PlaceRecheckHeight = 10f;
        private const int PlaceRayCount = 16;
        private const int PlacePartTries = 999;
        private const float PlaceStartDistance = 520f;
        private const int AreaKindFlat = 5;
        private const int AreaKindNoPlace = 11;
        private const int CellAttributeHide = 0x1;
        private const int PlaceGroundMode = 1;

        /// <summary>
        /// CheckThrowTarget: a live monster within 30 of the hand is lifted, but never monster 0x25A. A thrown monster that meets another stuns
        /// it for 120 ticks, knocking it 2 a tick for 3 ticks, with the battle bank's 0x1C, and is stunned itself for 30.
        /// </summary>
        private const float CatchDistance = 30f;
        private const int UncatchableMonster = 0x25A;
        private const int ThrownHitPiyoriTicks = 120;
        private const int ThrowerPiyoriTicks = 30;
        private const float ThrownHeightScale = 2f;
        private const float ThrownPushRate = -0.8f;

        /// <summary>
        /// The steal: 12 split by the hit's count, the second drop item under 20 in 100, the stolen item thrown 2 up from 20 above the monster
        /// and set from the pickup list's third place.
        /// </summary>
        private const float StolenLift = 20f;
        private const float StolenThrow = 2f;
        private const int StolenStart = 2;

        /// <summary>
        /// The kinds whose badge the holy water frees, and the one a badge drop weapon frees.
        /// </summary>
        private const int HolyWaterFirstMonster = 0xB0;
        private const int HolyWaterLastMonster = 0xB4;
        private const int BadgeDropMonster = 0xDC;

        /// <summary>
        /// gift_item_tbl: a monster's gift type and the item a Gift Capsule must hold three of; the mark's lift and bob (CGiftMark::Draw).
        /// </summary>
        private static readonly int[] ArrayGiftType = { 0, 34, 2, 37, 11, 59, 18, 38, 41, 31, 29, 30, 28, 32 };
        private static readonly int[] ArrayGiftItem = { 269, 270, 318, 314, 289, 189, 225, 192, 211, 234, 232, 233, 235, 229 };
        private const float GiftMarkLift = 10f;

        /// <summary>
        /// CMonsterMan::CheckDamage: the townspeople 3 and 19 hit the user_mons_id 4 and 9 monsters 1.2 times harder.
        /// </summary>
        private const int FirstHuntedKind = 4;
        private const int SecondHuntedKind = 9;

        /// <summary>
        /// The kind of monsters (user_mons_id) holy water hurts.
        /// </summary>
        private const int GhostKind = 9;
        private const float AllyDamageRate = 1.2f;
        private const float GiftMarkBob = 5f;

        private readonly ActionMonster[] ArrayMonster;
        public readonly int[] ArraySharedVariable;

        /// <summary>
        /// battle_area.timer: the ticks since the floor was entered or a monster's script put it back to 0.
        /// </summary>
        public int BattleTimer;

        /// <summary>
        /// The bit flags of the save the monsters' scripts set (SetBitFlag).
        /// </summary>
        public readonly List<int> ListBitFlag;

        /// <summary>
        /// nowMonster->event_no: the program of the floor's story script a monster asked for, or NoEvent.
        /// </summary>
        public const int NoEvent = -1;
        public int RequestedEvent;
        public readonly ActionCollisionPrimitives Primitives;
        public readonly ActionRandomStones RandomStones;
        public readonly ActionPullItems PullItems;
        public readonly Random MonsterRandom;
        public readonly List<int> ListUnknownFunction;
        private readonly List<Vector3> ListSpherePosition;
        private readonly List<float> ListSphereSize;
        private readonly List<CollisionTriangle> ListPlaceTriangle;
        public DungeonCollision Collision;

        /// <summary>
        /// The character whose turn it is, and the second one with it when two play together.
        /// </summary>
        public ActionCharacter Player;
        public readonly List<ActionCharacter> ListPlayer;

        /// <summary>
        /// The eyes of the players' cameras, for the monsters too close to one of them.
        /// </summary>
        public readonly List<Vector3> ListCameraPosition;
        public ActionEffects Effects;
        public ActionSounds Sounds;
        public ActionBattleEffects BattleEffects;

        /// <summary>
        /// The HUD's damage numbers (HitScoreSet and DamageScore2), when the scene shows them.
        /// </summary>
        public ActionDamageScores DamageScores;

        /// <summary>
        /// The pad shakes when the player is hurt.
        /// </summary>
        public PadVibration Vibration;

        /// <summary>
        /// The pictures bosses change to, and the event's clock, at whose end the moon falls.
        /// </summary>
        public MonsterSparePictures SparePictures;
        public StoryEventStopwatch EventClock;

        /// <summary>
        /// The floor's camera quake, which Max's and the monsters' scripts start.
        /// </summary>
        public readonly ActionQuake Quake;

        /// <summary>
        /// The shots of Max's machine guns, launchers and laser guns.
        /// </summary>
        public readonly ActionGunShots GunShots;

        /// <summary>
        /// The scene's battle bank (se_battle_id) and base bank (se_base_id).
        /// </summary>
        public string BattleSoundBank;
        public string BaseSoundBank;

        /// <summary>
        /// The party's belongings and the item tables, which the steals, the badges and the allies' abilities read.
        /// </summary>
        public PartyBag Bag;
        public DarkCloud2ItemTable ItemTable;

        /// <summary>
        /// The special powers of the weapons.
        /// </summary>
        public WeaponEffects WeaponEffects;

        /// <summary>
        /// Where the camera was when the monsters last thought, which the hit effects turn toward.
        /// </summary>
        public Vector3 CameraPosition;

        /// <summary>
        /// How the player picks a target (_SET_LOCKON_MODE), LockOnNearest on each floor.
        /// </summary>
        public int LockOnMode;

        /// <summary>
        /// How the camera looks at the fight (_SET_CAMERA_MODE), GridFloorCamera.ModeFollow on each floor, and whether a script asked for the camera's
        /// first numbers back (_RESET_CAMERA_CTRL_PARAM).
        /// </summary>
        public int CameraMode;
        public bool IsCameraResetAsked;

        /// <summary>
        /// Whether a script leads the camera (_SET_CAMERA_NEXT_POS and _SET_CAMERA_NEXT_REF, until _SET_CAMERA_FOLLOW), and where to: where the
        /// camera was going before the script took it.
        /// </summary>
        public bool IsCameraLed;
        public Vector3 LedCameraPosition;
        public Vector3 LedCameraTarget;

        /// <summary>
        /// How many monsters nearest their target are in sight (_SET_PRIORITY_LIMMIT) and the battle area's pause_flag (_SET_PAUSE).
        /// </summary>
        public int PriorityLimit;
        private int PauseBits;

        /// <summary>
        /// The monsters read for the scripts to bring out.
        /// </summary>
        public readonly List<ActionMonsterBase> ListBase;

        /// <summary>
        /// The floor the monsters are on, set by the screen: the last boss of the cave shows and hides parts of its room.
        /// </summary>
        public GridFloor Floor;

        /// <summary>
        /// The floor's task, set by the screen: the kind of each hit on a monster counts toward it.
        /// </summary>
        public ActionFloorTask FloorTask;

        /// <summary>
        /// The monsters the party defeated, for its Monster Notes.
        /// </summary>
        public readonly MonsterKillCounts KillCounts;

        /// <summary>
        /// A defeated monster has faded away: the Monster Notes and the floor count it.
        /// </summary>
        public void CountKill(int MonsterNumber)
        {
            KillCounts.Add(MonsterNumber);
            ++FloorTask.Record.KillCount;
        }

        /// <summary>
        /// GetMonsterNum(-1): the monsters on the floor, the ones still fading away among them.
        /// </summary>
        public int ActiveCount
        {
            get
            {
                int Count = 0;
                for (int M = 0; M < MonsterCount; ++M)
                {
                    if (ArrayMonster[M] != null && ArrayMonster[M].State != ActionMonster.StateNone)
                    {
                        ++Count;
                    }
                }

                return Count;
            }
        }

        public int LiveCount
        {
            get
            {
                int Count = 0;
                for (int M = 0; M < MonsterCount; ++M)
                {
                    if (ArrayMonster[M] != null && ArrayMonster[M].State == ActionMonster.StateLive)
                    {
                        ++Count;
                    }
                }

                return Count;
            }
        }

        public ActionMonsters(Random MonsterRandom)
        {
            this.MonsterRandom = MonsterRandom;
            ArrayMonster = new ActionMonster[MonsterCount];
            ArraySharedVariable = new int[SharedVariableCount];
            BattleTimer = 0;
            ListBitFlag = new List<int>();
            RequestedEvent = NoEvent;
            Primitives = new ActionCollisionPrimitives();
            Vibration = new PadVibration();
            RandomStones = new ActionRandomStones();
            PullItems = new ActionPullItems();
            KillCounts = new MonsterKillCounts();
            ListUnknownFunction = new List<int>();
            ListSpherePosition = new List<Vector3>();
            ListSphereSize = new List<float>();
            ListPlaceTriangle = new List<CollisionTriangle>();
            Quake = new ActionQuake();
            GunShots = new ActionGunShots(this);
            Collision = null;
            Player = null;
            ListPlayer = new List<ActionCharacter>();
            ListCameraPosition = new List<Vector3>();
            Sounds = null;
            BattleEffects = null;
            DamageScores = null;
            SparePictures = null;
            EventClock = null;
            WeaponEffects = null;
            BattleSoundBank = string.Empty;
            BaseSoundBank = string.Empty;
            CameraPosition = Vector3.Zero;
            LockOnMode = LockOnNearest;
            CameraMode = GridFloorCamera.ModeFollow;
            IsCameraResetAsked = false;
            IsCameraLed = false;
            LedCameraPosition = Vector3.Zero;
            LedCameraTarget = Vector3.Zero;
            PriorityLimit = FloorPriorityLimit;
            PauseBits = 0;
            ListBase = new List<ActionMonsterBase>();
        }

        /// <summary>
        /// The player's character neither moves nor obeys while a script holds it.
        /// </summary>
        public bool IsPlayerPaused
        {
            get
            {
                return (PauseBits & PausePlayer) != 0;
            }
        }

        public void SetPause(int Bits, bool IsPaused)
        {
            PauseBits &= ~Bits;
            if (IsPaused)
            {
                PauseBits |= Bits;
            }
        }

        public bool SetPriorityLimit(int NewLimit)
        {
            if (NewLimit < 0 || NewLimit >= MonsterCount)
            {
                return false;
            }

            PriorityLimit = NewLimit;
            return true;
        }

        /// <summary>
        /// CMonsterMan::CheckMonsterTolk for the monster form (user_mons_id FormKind): the nearest monster within 90 that is drawn, of the same
        /// kind, not a boss, placed with a talk line and calm (gekirin above 0), or null.
        /// </summary>
        public ActionMonster GetTalkingMonster(int FormKind)
        {
            if (FormKind == -1)
            {
                return null;
            }

            ActionMonster Talker = null;
            float Nearest = TalkDistance;
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster ActiveMonster = ArrayMonster[M];
                if (ActiveMonster == null || ActiveMonster.State == ActionMonster.StateNone || ActiveMonster.ViewState == ActionMonster.ViewOut)
                {
                    continue;
                }

                if (ActiveMonster.Definition.BadgeNumber == FormKind && !ActiveMonster.Definition.IsBoss && ActiveMonster.LocateParam != -1
                    && ActiveMonster.Gekirin > 0f && Nearest > GetPlayerDistance(ActiveMonster))
                {
                    Nearest = GetPlayerDistance(ActiveMonster);
                    Talker = ActiveMonster;
                }
            }

            return Talker;
        }

        /// <summary>
        /// CMonsterMan::IsBattleStyleDist: how far the first monster of the priorities is, or for the monster form the nearest one drawn that is
        /// not of its kind (user_mons_id FormKind); NoBattleDistance without one.
        /// </summary>
        public float GetBattleDistance(int FormKind)
        {
            if (FormKind == -1)
            {
                ActionMonster FirstMonster = GetMonster(GetPriorityLevelIndex(0));
                if (FirstMonster != null)
                {
                    return FirstMonster.TargetDistance;
                }

                return NoBattleDistance;
            }

            float Nearest = NoBattleDistance;
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster ActiveMonster = ArrayMonster[M];
                if (ActiveMonster != null && ActiveMonster.State != ActionMonster.StateNone && ActiveMonster.ViewState != ActionMonster.ViewOut
                    && ActiveMonster.Definition.BadgeNumber != FormKind && Nearest > ActiveMonster.TargetDistance)
                {
                    Nearest = ActiveMonster.TargetDistance;
                }
            }

            return Nearest;
        }

        /// <summary>
        /// Every monster on the floor, live or fading out.
        /// </summary>
        public List<ActionMonster> GetMonsters()
        {
            List<ActionMonster> ListActiveMonster = new List<ActionMonster>();
            for (int M = 0; M < MonsterCount; ++M)
            {
                if (ArrayMonster[M] != null)
                {
                    ListActiveMonster.Add(ArrayMonster[M]);
                }
            }

            return ListActiveMonster;
        }

        public void Clear()
        {
            for (int M = 0; M < MonsterCount; ++M)
            {
                ArrayMonster[M] = null;
            }

            for (int V = 0; V < SharedVariableCount; ++V)
            {
                ArraySharedVariable[V] = 0;
            }

            BattleTimer = 0;
            Primitives.Clear();
            LockOnMode = LockOnNearest;
            CameraMode = GridFloorCamera.ModeFollow;
            IsCameraResetAsked = false;
            IsCameraLed = false;
            PriorityLimit = FloorPriorityLimit;
            PauseBits = 0;
        }

        public void AddUnknownFunction(int Function)
        {
            if (!ListUnknownFunction.Contains(Function))
            {
                ListUnknownFunction.Add(Function);
            }
        }

        /// <summary>
        /// SetActiveMonster in the first free slot, or null when 24 are out.
        /// </summary>
        public ActionMonster Place(Monster Definition, MonsterScript Script, CharacterModel Model, Vector3 Position, float Facing)
        {
            for (int M = 0; M < MonsterCount; ++M)
            {
                if (ArrayMonster[M] == null)
                {
                    ArrayMonster[M] = new ActionMonster(Definition, Script, Model, this, M + ActionCollisionPrimitive.FirstMonsterCharacterId, Position, Facing);
                    return ArrayMonster[M];
                }
            }

            return null;
        }

        /// <summary>
        /// A monster read before comes out, or null when none has this number or 24 are out.
        /// </summary>
        public ActionMonster Create(int MonsterNumber, Vector3 Position, float Facing)
        {
            foreach (ActionMonsterBase ActiveBase in ListBase)
            {
                if (ActiveBase.Definition.Number == MonsterNumber)
                {
                    return Place(ActiveBase.Definition, ActiveBase.Script, ActiveBase.Model, Position, Facing);
                }
            }

            return null;
        }

        /// <summary>
        /// The monster of a character number (24 to 47), or null.
        /// </summary>
        public ActionMonster GetMonster(int CharacterId)
        {
            int Slot = CharacterId - ActionCollisionPrimitive.FirstMonsterCharacterId;
            if (Slot < 0 || Slot >= MonsterCount)
            {
                return null;
            }

            return ArrayMonster[Slot];
        }

        /// <summary>
        /// The monster nearest to another one, or null.
        /// </summary>
        public ActionMonster GetNearestMonster(ActionMonster Center)
        {
            return GetMonster(GetMonsterInRange(Center, float.MaxValue, 0));
        }

        /// <summary>
        /// The character number of the monster of that rank among those within Range of another one, the nearest first, or -1.
        /// </summary>
        public int GetMonsterInRange(ActionMonster Center, float Range, int Rank)
        {
            List<ActionMonster> ListNearMonster = new List<ActionMonster>();
            List<float> ListDistance = new List<float>();
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster Other = ArrayMonster[M];
                if (Other == null || Other == Center)
                {
                    continue;
                }

                float Distance = Vector3.Distance(Center.Position, Other.Position);
                if (Distance > Range)
                {
                    continue;
                }

                int Place = 0;
                while (Place < ListDistance.Count && ListDistance[Place] <= Distance)
                {
                    ++Place;
                }

                ListDistance.Insert(Place, Distance);
                ListNearMonster.Insert(Place, Other);
            }

            if (Rank < 0 || Rank >= ListNearMonster.Count)
            {
                return -1;
            }

            return ListNearMonster[Rank].CharacterId;
        }

        /// <summary>
        /// The first monster of that number (monster_id), or null.
        /// </summary>
        public ActionMonster GetNumberedMonster(int MonsterNumber)
        {
            for (int M = 0; M < MonsterCount; ++M)
            {
                if (ArrayMonster[M] != null && ArrayMonster[M].Definition.Number == MonsterNumber)
                {
                    return ArrayMonster[M];
                }
            }

            return null;
        }

        /// <summary>
        /// The player's character a monster aims at, or the one of the two with that number, or null.
        /// </summary>
        public ActionCharacter GetTarget(int TargetNumber)
        {
            if (Player != null && Player.CharacterId == TargetNumber)
            {
                return Player;
            }

            foreach (ActionCharacter ActivePlayer in ListPlayer)
            {
                if (ActivePlayer.CharacterId == TargetNumber)
                {
                    return ActivePlayer;
                }
            }

            return null;
        }

        /// <summary>
        /// How far a monster is from the player whose turn it is; the monster itself only measures its own target.
        /// </summary>
        public float GetPlayerDistance(ActionMonster ActiveMonster)
        {
            if (Player == null || Player.CharacterId == ActiveMonster.TargetNumber)
            {
                return ActiveMonster.TargetDistance;
            }

            return Vector3.Distance(Player.Position, ActiveMonster.Position);
        }

        /// <summary>
        /// Which of the players a monster goes after: the one it has while it stands, unless the other is clearly nearer.
        /// </summary>
        private void ChooseTarget(ActionMonster ActiveMonster)
        {
            if (ActiveMonster.TargetKeepTicks > 0)
            {
                --ActiveMonster.TargetKeepTicks;
            }

            ActionCharacter Target = GetTarget(ActiveMonster.TargetNumber);
            if (ListPlayer.Count < 2 && Target != null)
            {
                return;
            }

            float BestDistance = float.MaxValue;
            if (Target != null && Target.HP > 0)
            {
                BestDistance = Vector3.Distance(Target.Position, ActiveMonster.Position) * NearerPlayerRate;
                if (ActiveMonster.TargetKeepTicks > 0)
                {
                    return;
                }
            }

            foreach (ActionCharacter ActivePlayer in ListPlayer)
            {
                float Distance = Vector3.Distance(ActivePlayer.Position, ActiveMonster.Position);
                if (ActivePlayer.CharacterId != ActiveMonster.TargetNumber && ActivePlayer.HP > 0 && Distance < BestDistance)
                {
                    BestDistance = Distance;
                    ActiveMonster.TargetNumber = ActivePlayer.CharacterId;
                    ActiveMonster.TargetKeepTicks = TargetKeepTicks;
                }
            }
        }

        /// <summary>
        /// CMonsterMan::ThinkHost: for each monster, its conditions, how far its target and the camera are, the view check (a monster out of sight does
        /// nothing), the dodge of a murderous attack aimed at it, its script, its move, its damage windows, its fades and its Step. Then the
        /// monsters are ranked by distance (PriorityLevelCheck).
        /// </summary>
        public void ThinkHost(Vector3 CameraPosition)
        {
            this.CameraPosition = CameraPosition;
            int RankLimit = PriorityLimit * Math.Max(1, ListPlayer.Count);
            ++BattleTimer;
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster ActiveMonster = ArrayMonster[M];
                if (ActiveMonster == null)
                {
                    continue;
                }

                if (ActiveMonster.CatchState == ActionMonster.CatchHeld)
                {
                    ThinkHeld(ActiveMonster);
                    continue;
                }

                ActiveMonster.StepStatus();
                ChooseTarget(ActiveMonster);
                ActionCharacter Target = GetTarget(ActiveMonster.TargetNumber);
                if (Target != null)
                {
                    ActiveMonster.TargetDistance = Vector3.Distance(Target.Position, ActiveMonster.Position);
                    ActiveMonster.CameraDistance = Vector3.Distance(CameraPosition, ActiveMonster.Position);
                    foreach (Vector3 OtherCameraPosition in ListCameraPosition)
                    {
                        ActiveMonster.CameraDistance = Math.Min(ActiveMonster.CameraDistance, Vector3.Distance(OtherCameraPosition, ActiveMonster.Position));
                    }

                    if (ActiveMonster.State != ActionMonster.StateDead && ActiveMonster.CheckView(RankLimit) == ActionMonster.ViewOut)
                    {
                        continue;
                    }
                }

                if (Target != null && ActiveMonster.State == ActionMonster.StateLive && Target.MurderousTime > 0 && Target.TargetNumber == ActiveMonster.CharacterId)
                {
                    int Chance = (int)(100 * MonsterRandom.NextDouble());
                    if ((ActiveMonster.MaskFlag & ActionMonster.MaskAlwaysEscape) != 0)
                    {
                        Chance = 100;
                    }

                    if (Target.Murderous == 0 && Chance < ActiveMonster.EscapeRate)
                    {
                        ActiveMonster.RequestedProgram = ActionMonster.ProgramEscape;
                    }

                    if (Target.Murderous == 1 && Chance < ActiveMonster.MurderousEscapeRate)
                    {
                        ActiveMonster.RequestedProgram = ActionMonster.ProgramMurderousEscape;
                    }

                    Target.MurderousTime = 0;
                }

                ActiveMonster.RunScript();
                ActiveMonster.MoveUnit(Collision);
                ActiveMonster.UpdateDamageWindows(Primitives);
                ActiveMonster.StepFades();
                if (ActiveMonster.State == ActionMonster.StateNone)
                {
                    ActiveMonster.DeleteDamage(Primitives);
                    ArrayMonster[M] = null;
                    continue;
                }

                ActiveMonster.Step(MonsterRandom);
            }

            PriorityLevelCheck();
        }

        /// <summary>
        /// ThinkHost for a held monster: only its script and its Step, hanging from the hand, its hits taken away.
        /// </summary>
        private void ThinkHeld(ActionMonster HeldMonster)
        {
            if (HeldMonster.Holder != null)
            {
                HeldMonster.CatchWorld = HeldMonster.Holder.GetCatchWorld();
            }

            HeldMonster.RunScript();
            HeldMonster.Position = HeldMonster.World.Translation;
            HeldMonster.Step(MonsterRandom);
            HeldMonster.DeleteDamage(Primitives);
        }

        /// <summary>
        /// CMonsterMan::CheckThrowTarget: the first live monster within 30 of the frame is lifted (it asks for program 1100), or none. A monster
        /// that cannot be lifted (MONSTER_LIFT_FORBIDDEN) stops the search; the game's message saying so is not ported.
        /// </summary>
        public ActionMonster CheckThrowTarget(Vector3 FramePosition)
        {
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster ActiveMonster = ArrayMonster[M];
                if (ActiveMonster == null || ActiveMonster.State == ActionMonster.StateNone || ActiveMonster.Life <= 0
                    || ActiveMonster.Definition.Number == UncatchableMonster)
                {
                    continue;
                }

                if (Vector3.Distance(ActiveMonster.Position, FramePosition) > CatchDistance)
                {
                    continue;
                }

                if (ActiveMonster.Definition.CannotBeLifted)
                {
                    return null;
                }

                ActiveMonster.CatchState = ActionMonster.CatchHeld;
                ActiveMonster.NoHitTime = 0;
                ActiveMonster.RequestedProgram = ActionMonster.ProgramCatch;
                ActiveMonster.Holder = Player;
                if (Player != null)
                {
                    ActiveMonster.CatchWorld = Player.GetCatchWorld();
                }

                return ActiveMonster;
            }

            return null;
        }

        /// <summary>
        /// CMonsterMan::PriorityLevelCheck: the monsters ranked from the nearest to their target, 0 first.
        /// </summary>
        private void PriorityLevelCheck()
        {
            List<ActionMonster> ListRanked = new List<ActionMonster>();
            for (int M = 0; M < MonsterCount; ++M)
            {
                if (ArrayMonster[M] != null)
                {
                    ArrayMonster[M].Priority = -1;
                    if (ArrayMonster[M].State != ActionMonster.StateNone)
                    {
                        ListRanked.Add(ArrayMonster[M]);
                    }
                }
            }

            for (int R = 0; R < ListRanked.Count - 1; ++R)
            {
                for (int N = R + 1; N < ListRanked.Count; ++N)
                {
                    if (!(ListRanked[R].TargetDistance <= ListRanked[N].TargetDistance))
                    {
                        ActionMonster Swapped = ListRanked[R];
                        ListRanked[R] = ListRanked[N];
                        ListRanked[N] = Swapped;
                    }
                }
            }

            for (int R = 0; R < ListRanked.Count; ++R)
            {
                ListRanked[R].Priority = R;
            }
        }

        /// <summary>
        /// The frame half of CColPrimMan::Step, then the step itself: each open hit follows its owner's frames as they stand after this tick.
        /// </summary>
        public void StepPrimitives()
        {
            if (Player != null)
            {
                Player.UpdateDamagePositions();
            }

            foreach (ActionCharacter ActivePlayer in ListPlayer)
            {
                if (ActivePlayer != Player)
                {
                    ActivePlayer.UpdateDamagePositions();
                }
            }

            for (int M = 0; M < MonsterCount; ++M)
            {
                if (ArrayMonster[M] != null)
                {
                    ArrayMonster[M].UpdateDamagePositions();
                }
            }

            Primitives.Step();
        }

        /// <summary>
        /// CMonsterMan::CollisionCheck: a live monster's move is pushed off every other monster's body it would overlap, halved and made half
        /// again as long; against the player it stops. A held monster moves freely; a thrown one passes the player, meets the others by their
        /// first target entry with twice its size, and stuns the first it meets (and itself).
        /// </summary>
        public Vector3 CollisionCheck(ActionMonster MovingMonster, Vector3 Position, Vector3 Move)
        {
            Vector3 Push = Move;
            Vector3 Next = Position + Push;
            Vector3 Center = new Vector3(Next.X, 0f, Next.Z);
            if (MovingMonster.CatchState == ActionMonster.CatchHeld)
            {
                return Push;
            }

            if (Player != null && MovingMonster.CatchState != ActionMonster.CatchThrown
                && IsBodyOverlapping(Next, Center, MovingMonster.BodyHeight, MovingMonster.BodyWidth, Player.Position, Player.BodyHeight, Player.BodyWidth))
            {
                Push = Vector3.Zero;
            }

            foreach (ActionCharacter ActivePlayer in ListPlayer)
            {
                if (ActivePlayer != Player && MovingMonster.CatchState != ActionMonster.CatchThrown
                    && IsBodyOverlapping(Next, Center, MovingMonster.BodyHeight, MovingMonster.BodyWidth, ActivePlayer.Position, ActivePlayer.BodyHeight,
                        ActivePlayer.BodyWidth))
                {
                    Push = Vector3.Zero;
                }
            }

            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster Other = ArrayMonster[M];
                if (Other == null || Other == MovingMonster)
                {
                    continue;
                }

                bool IsThrown = MovingMonster.CatchState == ActionMonster.CatchThrown;
                float HeightScale = 1f;
                Vector3 OtherPosition = Other.Position;
                if (IsThrown)
                {
                    HeightScale = ThrownHeightScale;
                    float EntrySize;
                    Other.GetEntryObjectPosition(ActionEntryObject.GroupTarget, 0, out OtherPosition, out EntrySize);
                }

                if (Next.Y + MovingMonster.BodyHeight * HeightScale < OtherPosition.Y || !(Next.Y <= OtherPosition.Y + Other.BodyHeight * HeightScale))
                {
                    continue;
                }

                Vector3 OtherCenter = new Vector3(OtherPosition.X, 0f, OtherPosition.Z);
                float Reach = 2f * Other.BodyWidth + 2f * MovingMonster.BodyWidth * HeightScale;
                if (!(Vector3.Distance(OtherCenter, Center) < Reach))
                {
                    continue;
                }

                if (IsThrown)
                {
                    Push *= ThrownPushRate;
                    HitByThrownMonster(MovingMonster, Other, Position, Push);
                }

                float Overlap = Reach - Vector3.Distance(OtherCenter, Center);
                Vector3 Away = Center - OtherCenter;
                if (Away.LengthSquared() > 0f)
                {
                    Away.Normalize();
                }

                Push = (Push + Away * Overlap) / 2f * 1.5f;
            }

            return Push;
        }

        /// <summary>
        /// A thrown monster meets another: that one is stunned for 120 ticks and knocked along the throw (the move, already turned back by
        /// -0.8), a hit flashes where the thrown one stands with the battle bank's 0x1C, and the thrown one is stunned for 30 and no longer flies.
        /// </summary>
        private void HitByThrownMonster(ActionMonster ThrownMonster, ActionMonster Other, Vector3 Position, Vector3 Push)
        {
            Other.RequestedProgram = ActionMonster.ProgramPiyori;
            Other.PiyoriTime = ThrownHitPiyoriTicks;
            Vector3 Knock = Push;
            Knock.Y = 0f;
            if (Knock.LengthSquared() > 0f)
            {
                Knock.Normalize();
            }

            Other.BlowVector = -Knock;
            Other.BlowSpeed = BlowSpeed;
            Other.BlowRate = 1f;
            Other.BlowDecel = 0f;
            Other.BlowTime = BlowTicks;
            if (BattleEffects != null)
            {
                BattleEffects.SetMonsterHit(Position, CameraPosition, 0);
            }

            if (Sounds != null)
            {
                Sounds.Play(BattleSoundBank, SoundHitBlunt);
            }

            ThrownMonster.RequestedProgram = ActionMonster.ProgramPiyori;
            ThrownMonster.PiyoriTime = ThrowerPiyoriTicks;
            ThrownMonster.CatchState = ActionMonster.CatchNone;
        }

        private static bool IsBodyOverlapping(Vector3 Next, Vector3 Center, float BodyHeight, float BodyWidth, Vector3 OtherPosition, float OtherHeight,
            float OtherWidth)
        {
            if (Next.Y + BodyHeight < OtherPosition.Y || !(Next.Y <= OtherPosition.Y + OtherHeight))
            {
                return false;
            }

            Vector3 OtherCenter = new Vector3(OtherPosition.X, 0f, OtherPosition.Z);
            return Vector3.Distance(OtherCenter, Center) < 2f * OtherWidth + 2f * BodyWidth;
        }

        /// <summary>
        /// CActionChara::CollisionCheck: the player's move pushed off the body spheres (group 4) of the monsters it would overlap, from 20 above
        /// the move; dead monsters still push until they are mostly faded.
        /// </summary>
        public Vector3 PushPlayer(Vector3 Position, Vector3 Velocity, float BodyWidth, float BodyHeight)
        {
            Vector3 Push = Velocity;
            Vector3 Next = Position + Push;
            Next.Y += 20f;
            Vector3 Flat = new Vector3(Next.X, 0f, Next.Z);

            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster Other = ArrayMonster[M];
                if (Other == null || Other.State == ActionMonster.StateNone || (Other.State == ActionMonster.StateDead && Other.Alpha < 0.6f)
                    || Other.CatchState == ActionMonster.CatchHeld || Other.NoHitTime > 0 || (Other.Attrib & ActionMonster.AttribNoBodyHit) != 0)
                {
                    continue;
                }

                Vector3 BodyPosition;
                float BodySize;
                for (int B = 0; Other.GetEntryObjectPosition(ActionEntryObject.GroupBody, B, out BodyPosition, out BodySize); ++B)
                {
                    if (Next.Y + BodySize < BodyPosition.Y - BodyHeight || !(Next.Y - BodySize <= BodyPosition.Y + BodyHeight))
                    {
                        continue;
                    }

                    BodyPosition.Y = 0f;
                    float Separation = 2f * BodySize + 2f * BodyWidth;
                    float Distance = Vector3.Distance(BodyPosition, Flat);
                    if (Distance < Separation)
                    {
                        Vector3 Direction = Flat - BodyPosition;
                        if (Direction.LengthSquared() > 0f)
                        {
                            Direction.Normalize();
                        }

                        Push = (Push + Direction * (Separation - Distance)) / 2f * 1.5f;
                    }
                }
            }

            return Push;
        }

        /// <summary>
        /// DistCheck_Action2: the nearest live monster within 400 of its target (a boss always counts), or -1.
        /// </summary>
        public int GetNearestTarget()
        {
            int Best = -1;
            float BestDistance = LockOnRange;
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster ActiveMonster = ArrayMonster[M];
                if (!CanLockOn(ActiveMonster))
                {
                    continue;
                }

                float Distance = GetPlayerDistance(ActiveMonster);
                if (Distance < LockOnRange || ActiveMonster.Definition.IsBoss)
                {
                    if (!(BestDistance <= Distance) || ActiveMonster.Definition.IsBoss)
                    {
                        Best = ActiveMonster.CharacterId;
                        BestDistance = Distance;
                    }
                }
            }

            return Best;
        }

        /// <summary>
        /// Check_LockOn: the locked monster is still alive and can be locked on, and a boss always, any other within Range of its target.
        /// </summary>
        public bool CheckLockOn(int CharacterId, float Range)
        {
            ActionMonster Target = GetMonster(CharacterId);
            if (!CanLockOn(Target))
            {
                return false;
            }

            if (Target.Definition.IsBoss)
            {
                return true;
            }

            return GetPlayerDistance(Target) <= Range;
        }

        /// <summary>
        /// RockOn_TargetSel: from CharacterId on, the first monster slot that can be locked on, wrapping round the slots once; with -1, the
        /// first from the start. -1 when there is none.
        /// </summary>
        public int GetSelectedTarget(int CharacterId)
        {
            int FirstId = ActionCollisionPrimitive.FirstMonsterCharacterId;
            if (CharacterId != -1)
            {
                int Index = CharacterId - 1;
                for (int T = 0; T < MonsterCount; ++T)
                {
                    ++Index;
                    if (Index >= FirstId + MonsterCount)
                    {
                        Index = FirstId;
                    }

                    if (CanLockOn(GetMonster(Index)))
                    {
                        return Index;
                    }
                }

                return -1;
            }

            for (int T = 0; T < MonsterCount; ++T)
            {
                if (CanLockOn(GetMonster(T + FirstId)))
                {
                    return T + FirstId;
                }
            }

            return -1;
        }

        /// <summary>
        /// What every lock-on search asks of a monster: alive, not held up (catch_state) and not barred from lock-on (MONSTER_ATTRIB_NO_LOCK_ON).
        /// </summary>
        private static bool CanLockOn(ActionMonster Target)
        {
            if (Target == null || Target.State != ActionMonster.StateLive || Target.CatchState == ActionMonster.CatchHeld)
            {
                return false;
            }

            return (Target.Attrib & ActionMonster.AttribNoLockOn) == 0;
        }

        /// <summary>
        /// CMonsterMan::GetPriorityLevelIndex: the character number of the first monster ranked at Level by PriorityLevelCheck, -1 for none.
        /// </summary>
        public int GetPriorityLevelIndex(int Level)
        {
            for (int M = 0; M < MonsterCount; ++M)
            {
                if (ArrayMonster[M] != null && ArrayMonster[M].Priority == Level)
                {
                    return ArrayMonster[M].CharacterId;
                }
            }

            return -1;
        }

        /// <summary>
        /// CMonsterMan::CheckDamage: each live monster that can be hurt takes the first hit that touches it. The hit's damage less the defence,
        /// times the monster's rate for the hit's kind, plus each element's share against its resistance, split over the hit count and falling
        /// to nothing between half the hit's range and its range, rounded up; a guard (by chance, by flag) cuts it to the hit's guard rate.
        /// A hit that hurts knocks the monster back, stops it being hurt for the hit's stun time, flashes it and counts toward its rage; then
        /// it staggers (once its stagger reaches its limit), is knocked down, dies or is stunned as the hit says.
        /// </summary>
        public void CheckDamage()
        {
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster ActiveMonster = ArrayMonster[M];
                if (ActiveMonster == null || ActiveMonster.State != ActionMonster.StateLive || ActiveMonster.DamageTime > 0
                    || (ActiveMonster.Attrib & ActionMonster.AttribNoDamage) != 0 || ActiveMonster.CatchState != ActionMonster.CatchNone)
                {
                    continue;
                }

                ActiveMonster.GetHitSpheres(ListSpherePosition, ListSphereSize);
                ActionCollisionPrimitive Hit = Primitives.CheckHit(ActiveMonster.CharacterId, ListSpherePosition, ListSphereSize);
                if (Hit != null && Hit.HasGift)
                {
                    if (CheckGiftPack(ActiveMonster, Hit) && Bag != null && Bag.GetCount(DarkCloud2ItemTable.ItemBadgeBox) > 0)
                    {
                        ActiveMonster.GiftMarkTime = 1;
                        ActiveMonster.GiftMarkAngle = 0f;
                        ActiveMonster.IsBadgeDropped = true;
                    }
                    else
                    {
                        BattleEffects.SetMonsterGuard(Hit.HitPosition, CameraPosition);
                    }

                    continue;
                }

                if (Hit == null || Hit.Hit.Kind == ActionHit.KindCheck)
                {
                    continue;
                }

                FloorTask.AddHit(Hit.Hit.Kind);
                ActionCharacter TurnPlayer = Player;
                if (GetTarget(Hit.Owner) != null)
                {
                    Player = GetTarget(Hit.Owner);
                }

                TakeHit(ActiveMonster, Hit);
                Player = TurnPlayer;

                if ((ActiveMonster.RequestedProgram == ActionMonster.ProgramDamage || ActiveMonster.RequestedProgram == ActionMonster.ProgramKnock)
                    && (Hit.Hit.HitFlags & ActionHit.HitStun) != 0)
                {
                    ActiveMonster.RequestedProgram = ActionMonster.ProgramPiyori;
                    ActiveMonster.PiyoriTime = PiyoriTicks;
                }
            }
        }

        /// <summary>
        /// CMonsterMan::CheckDamage's steal: a hit of a stealing weapon that hurts takes an item with a chance of 12 / its hit count in 100
        /// (at least 1, against the mean of two rolls), the second drop item one time in five when the monster has one (or always when it has
        /// no first); the item flies to the player from 20 above the monster, and the monster has no first two drop items left.
        /// </summary>
        public void StealItem(ActionMonster ActiveMonster, int SecondItemChance)
        {
            int[] ArrayDropItem = ActiveMonster.ArrayDropItem;
            if (ArrayDropItem[0] <= 0 && ArrayDropItem[1] <= 0)
            {
                return;
            }

            int Slot = 0;
            if (MonsterRandom.Next(100) < SecondItemChance && ArrayDropItem[1] > 0)
            {
                Slot = 1;
            }

            if (ArrayDropItem[0] <= 0)
            {
                Slot = 1;
            }

            if (Bag == null || ItemTable == null || Bag.GetRoom(ArrayDropItem[Slot], 1, ItemTable) <= 0)
            {
                return;
            }

            Vector3 StolenPosition = ActiveMonster.GetFirstEntryPosition() + new Vector3(0f, StolenLift, 0f);
            ActionPullItem Stolen = PullItems.SetItem(StolenStart, StolenPosition, new Vector3(0f, StolenThrow, 0f), ActionPullItem.Kinds.Stolen);
            if (Stolen != null)
            {
                Stolen.ItemNumber = ArrayDropItem[Slot];
                ArrayDropItem[0] = 0;
                ArrayDropItem[1] = 0;
            }
        }

        /// <summary>
        /// CheckGiftPack: the Gift Capsule holds three of the item of the monster's row of the gift table.
        /// </summary>
        private static bool CheckGiftPack(ActionMonster ActiveMonster, ActionCollisionPrimitive Hit)
        {
            int Row = Array.IndexOf(ArrayGiftType, ActiveMonster.Definition.GiftType);
            if (Row < 0)
            {
                return false;
            }

            for (int G = 0; G < PartyBagSlot.GiftItemCount; ++G)
            {
                if (Hit.ArrayGift[G] != ArrayGiftItem[Row])
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Where the Gift Capsule's marks float: 10 plus twice the monster's height above its first entry object, bobbing 5 up and down.
        /// </summary>
        public void GetGiftMarkPositions(List<Vector3> ListPosition)
        {
            ListPosition.Clear();
            for (int M = 0; M < MonsterCount; ++M)
            {
                ActionMonster ActiveMonster = ArrayMonster[M];
                if (ActiveMonster == null || ActiveMonster.GiftMarkTime <= 0)
                {
                    continue;
                }

                Vector3 MarkPosition;
                float Size;
                ActiveMonster.GetEntryObjectPosition(ActionEntryObject.GroupTarget, 0, out MarkPosition, out Size);
                MarkPosition.Y += GiftMarkLift + 2f * ActiveMonster.BodyHeight + GiftMarkBob * (float)Math.Sin(ActiveMonster.GiftMarkAngle);
                ListPosition.Add(MarkPosition);
            }
        }

        /// <summary>
        /// CMonsterMan::CheckDamage's drop_badge, while the party holds the Badge Box: the holy water kills the 0xB0 to 0xB4 kinds, an explosion
        /// the 0xDC kind, with their badge. The Gift Capsule's way is CheckGiftPack.
        /// </summary>
        private void CheckBadgeDrop(ActionMonster ActiveMonster, int HitStatus)
        {
            if (Bag == null || Bag.GetCount(DarkCloud2ItemTable.ItemBadgeBox) <= 0 || ActiveMonster.Definition.BadgeNumber < 0)
            {
                return;
            }

            int Number = ActiveMonster.Definition.Number;
            if (Number >= HolyWaterFirstMonster && Number <= HolyWaterLastMonster && (HitStatus & ActionHit.StatusHolyWater) != 0)
            {
                ActiveMonster.IsBadgeDropped = true;
            }

            if (Number == BadgeDropMonster && (HitStatus & ActionHit.StatusBadgeDrop) != 0)
            {
                ActiveMonster.IsBadgeDropped = true;
            }
        }

        private void TakeHit(ActionMonster ActiveMonster, ActionCollisionPrimitive Hit)
        {
            Monster Definition = ActiveMonster.Definition;
            ActiveMonster.AttackType = Hit.Hit.Kind;
            bool IsMelee = Hit.Hit.Kind == ActionHit.KindMaxMelee || Hit.Hit.Kind == ActionHit.KindMonicaMelee;
            int HitCount = Math.Max(1, Hit.Hit.HitCount);

            float Damage = Hit.Damage - ActiveMonster.Defense;
            if ((Hit.Status & ActionHit.StatusLifeShare) != 0)
            {
                Damage = ActiveMonster.MaximumLife * (0.01f * Hit.Hit.Damage);
                Damage *= 0.01f * Definition.LifeShareRate;
            }

            if ((Hit.Status & ActionHit.StatusHolyWater) != 0 && Definition.BadgeNumber != GhostKind)
            {
                Damage = 0f;
            }

            Damage *= 0.01f * ActiveMonster.ArrayAttackKindRate[GetAttackKindIndex(Hit.Hit.Kind)];

            float ElementDamage = 0f;
            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                float Power = ElementScale * Hit.ArrayElement[E];
                float Resist = 0.01f * Definition.ArrayElementResist[E];
                ElementDamage += Resist * (Damage * Power);
            }

            Damage += ElementDamage;
            if (Bag != null && ((Definition.BadgeNumber == FirstHuntedKind && Bag.AllyNumber == PartyBag.AllyFirstHunter)
                || (Definition.BadgeNumber == SecondHuntedKind && Bag.AllyNumber == PartyBag.AllySecondHunter)))
            {
                Damage *= AllyDamageRate;
            }

            if (Hit.Hit.HitCount > 1)
            {
                Damage /= Hit.Hit.HitCount;
            }

            float Distance = Vector3.Distance(Hit.Position, Hit.Origin);
            float HalfRange = Hit.Range / 2f;
            if (!(Distance <= HalfRange))
            {
                float Rate = 0f;
                if (Distance <= Hit.Range)
                {
                    Rate = 1f - (Distance - HalfRange) / HalfRange;
                }

                Damage *= Rate;
            }

            if (!(Damage < 0f))
            {
                Damage = RoundUp(Damage);
            }

            if ((int)Damage <= 0)
            {
                Damage = 0f;
                ++ActiveMonster.NoDamageCount;
            }

            if (ActiveMonster.MutekiTime > 0)
            {
                Damage = 0f;
            }

            ActiveMonster.Status.ShortenHold();
            if ((int)Damage > 0)
            {
                ActiveMonster.Status.AddFromHit(Hit.Status, Definition.ConditionResists, Definition.StatusChance / HitCount, MonsterRandom);
                Damage = WeaponEffects.HurtMonster(this, ActiveMonster, Hit, Damage);
            }

            bool IsGuarded = ActiveMonster.GuardRate > MonsterRandom.Next(100);
            if ((ActiveMonster.MaskFlag & ActionMonster.MaskNoGuard) != 0)
            {
                IsGuarded = false;
            }

            if (ActiveMonster.GuardFlag != 0)
            {
                IsGuarded = true;
            }

            if (ActiveMonster.PiyoriTime > 0 || (Hit.Hit.HitFlags & ActionHit.HitIgnoreGuard) != 0)
            {
                IsGuarded = false;
            }

            if (IsGuarded)
            {
                Damage *= 0.01f * Hit.Hit.GuardRate;
            }

            // calcWeaponParamWhp: a melee hit wears the weapon that dealt it by the monster's wear.
            int HitKind = Hit.Hit.Kind;
            if (Player != null && (HitKind == ActionHit.KindMaxMelee || HitKind == ActionHit.KindMonicaMelee || HitKind == ActionHit.KindRidepodPunch
                || HitKind == ActionHit.KindRidepodSword))
            {
                Player.WearOnMeleeHit(Definition.Hardness, Hit.ListEffectName);
            }

            ActiveMonster.Life -= (int)Damage;
            if (ActiveMonster.Life <= 0)
            {
                ActiveMonster.Life = 0;
                ActiveMonster.LastHitCharacter = Hit.Attacker;
                ActiveMonster.LastHitSource = Hit.Hit.Source;
                WeaponEffects.DefeatMonster(this, ActiveMonster, Hit);
                CheckBadgeDrop(ActiveMonster, Hit.Status);
            }

            if ((int)Damage <= 0)
            {
                ++ActiveMonster.NoDamageCount;
                if (BattleEffects != null)
                {
                    BattleEffects.SetMonsterGuard(Hit.HitPosition, CameraPosition);
                }

                PlaySound(BattleSoundBank, SoundNoDamage);
                if (DamageScores != null)
                {
                    DamageScores.SetMonsterNoDamage(Hit.HitPosition, IsGuarded);
                }

                if (IsGuarded)
                {
                    ActiveMonster.RequestedProgram = ActionMonster.ProgramGuard;
                }

                if (IsMelee && Player != null)
                {
                    Player.SetMeleeHit();
                }

                return;
            }

            if ((ActiveMonster.Attrib & ActionMonster.AttribNoBlow) == 0 && IsBlowKind(Hit.Hit.Kind))
            {
                Vector3 Blow = ActiveMonster.Position - Hit.HitPosition;
                Blow.Y = 0f;
                if (Blow.LengthSquared() > 0f)
                {
                    Blow.Normalize();
                }

                ActiveMonster.BlowVector = Blow;
                ActiveMonster.BlowSpeed = BlowSpeed;
                ActiveMonster.BlowRate = 1f;
                ActiveMonster.BlowDecel = 0f;
                ActiveMonster.BlowTime = BlowTicks;
            }

            ActiveMonster.DamageTime = Hit.Hit.StunTime;
            ActiveMonster.HitPalette.Set(0xFF, 0xB4, 0x80, 2, 0xA, 0);
            ActiveMonster.ShakeTime = ShakeTicks;
            PlaySound(BattleSoundBank, GetHitSound(Hit.Hit.Kind));
            if (BattleEffects != null)
            {
                BattleEffects.SetMonsterHit(Hit.HitPosition, CameraPosition, Hit.Hit.HitFlags);
            }

            int Reaction = ActionMonster.ProgramDamage;
            if ((Hit.Hit.HitFlags & ActionHit.HitKnockdown) != 0)
            {
                Reaction = ActionMonster.ProgramKnock;
            }

            if ((Hit.Hit.HitFlags & ActionHit.HitNoStagger) != 0)
            {
                Reaction = ActionMonster.ProgramRunning;
            }

            if (ActiveMonster.Status.IsHeld)
            {
                Reaction = ActionMonster.ProgramStatus;
            }

            if (ActiveMonster.Life <= 0)
            {
                Reaction = ActionMonster.ProgramDead;
            }

            if (DamageScores != null)
            {
                DamageScores.SetMonsterDamage(Hit.HitPosition, (int)Damage);
            }

            ActiveMonster.CountRage(HitCount);
            React(ActiveMonster, Hit, Reaction, IsGuarded);
        }

        /// <summary>
        /// The reaction of CMonsterMan::CheckDamage: a guard; a stagger counted up to the monster's limit (none with the no-stagger flag or
        /// while stunned); a knock-down unless the monster cannot be knocked down; the hold of a stop or a petrification; death.
        /// </summary>
        private void React(ActionMonster ActiveMonster, ActionCollisionPrimitive Hit, int Reaction, bool IsGuarded)
        {
            Monster Definition = ActiveMonster.Definition;
            switch (Reaction)
            {
                case ActionMonster.ProgramStatus:
                    ActiveMonster.RequestedProgram = ActionMonster.ProgramStatus;
                    PlaySound(Definition.SoundBank, SoundOwnDamage);
                    break;

                case ActionMonster.ProgramDamage:
                    if (IsGuarded)
                    {
                        ActiveMonster.RequestedProgram = ActionMonster.ProgramGuard;
                        break;
                    }

                    if ((Definition.ReactionFlags & Monster.ReactionNoStagger) != 0 || ActiveMonster.PiyoriTime > 0)
                    {
                        break;
                    }

                    if (Definition.StaggerLimit > 0)
                    {
                        ActiveMonster.Stagger += Hit.Hit.Stagger;
                        ActiveMonster.StaggerTime = StaggerTicks;
                        if (ActiveMonster.Stagger >= Definition.StaggerLimit)
                        {
                            ActiveMonster.RequestedProgram = ActionMonster.ProgramDamage;
                            PlaySound(Definition.SoundBank, SoundOwnDamage);
                        }
                    }
                    else
                    {
                        ActiveMonster.RequestedProgram = ActionMonster.ProgramDamage;
                        PlaySound(Definition.SoundBank, SoundOwnDamage);
                    }

                    break;

                case ActionMonster.ProgramKnock:
                    if ((Definition.ReactionFlags & Monster.ReactionNoKnock) != 0)
                    {
                        break;
                    }

                    ActiveMonster.RequestedProgram = ActionMonster.ProgramKnock;
                    ActiveMonster.ResetPiyori();
                    ActiveMonster.Stagger = 0;
                    ActiveMonster.StaggerTime = 0;
                    break;

                case ActionMonster.ProgramDead:
                    ActiveMonster.RequestedProgram = ActionMonster.ProgramDead;
                    ActiveMonster.ResetPiyori();
                    break;
            }
        }

        private void PlaySound(string Bank, int SoundNumber)
        {
            if (Sounds != null)
            {
                Sounds.Play(Bank, SoundNumber);
            }
        }

        /// <summary>
        /// The battle bank's sound of a hit that hurts, by its kind, or -1 for the kinds that play none (lasers, grenades, magic).
        /// </summary>
        private static int GetHitSound(int Kind)
        {
            switch (Kind)
            {
                case ActionHit.KindMonster:
                case KindMonsterOther:
                case KindItem:
                case ActionHit.KindMaxMelee:
                    return SoundHitBlunt;

                case ActionHit.KindMaxGun:
                    return SoundHitGun;

                case ActionHit.KindMonicaMelee:
                case KindRidepodSword:
                    return SoundHitSlash;

                case KindRidepodPunch:
                    return SoundHitPunch;
            }

            return -1;
        }

        private static int GetAttackKindIndex(int Kind)
        {
            if (Kind < 0 || Kind >= ArrayAttackKindIndex.Length)
            {
                return 0;
            }

            return ArrayAttackKindIndex[Kind];
        }

        /// <summary>
        /// react_tbl's blow: every kind knocks back but the guns and magic (a kind not in the table reacts as Max's melee).
        /// </summary>
        private static bool IsBlowKind(int Kind)
        {
            return Kind != ActionHit.KindMaxGun && Kind != KindLaserGun && Kind != KindGrenade && Kind != KindMonicaMagic;
        }

        /// <summary>
        /// GetDispVolumeForFloat: a damage with any fraction past 0.00005 rounds up.
        /// </summary>
        public static float RoundUp(float Value)
        {
            float Whole = (float)Math.Floor(Value);
            if (Value - Whole >= RoundingThreshold)
            {
                return Whole + 1f;
            }

            return Whole;
        }

        /// <summary>
        /// SearchMapFlatPosition: a random part of the floor not hidden; up to 16 rays straight down within 160 of its centre; the first polygon
        /// that forbids placing ends a ray, the first flat one gives the ground beneath it. Gives up after 999 parts.
        /// </summary>
        public bool SearchFlatPosition(GridFloor Floor, out Vector3 FoundPosition)
        {
            FoundPosition = Vector3.Zero;
            List<Vector3> ListPartCenter = new List<Vector3>();
            for (int R = 0; R < Floor.Generator.GridHeight; ++R)
            {
                for (int C = 0; C < Floor.Generator.GridWidth; ++C)
                {
                    GridFloorCell ActiveCell = Floor.Generator.GetCell(C, R);
                    if (ActiveCell.Part >= 0 && (ActiveCell.Attribute & CellAttributeHide) == 0)
                    {
                        ListPartCenter.Add(Floor.GetCellCenter(C, R));
                    }
                }
            }

            if (ListPartCenter.Count == 0)
            {
                return false;
            }

            for (int T = 0; T < PlacePartTries; ++T)
            {
                Vector3 Center = ListPartCenter[MonsterRandom.Next(ListPartCenter.Count)];
                BoundingBox Box = new BoundingBox(Center - new Vector3(PlaceBoxHalfWidth, PlaceBoxHalfHeight, PlaceBoxHalfWidth),
                    Center + new Vector3(PlaceBoxHalfWidth, PlaceBoxHalfHeight, PlaceBoxHalfWidth));
                Floor.Collision.GetTrianglesInBox(Box, ListPlaceTriangle);

                for (int A = 0; A < PlaceRayCount; ++A)
                {
                    float X = Center.X + (float)(PlaceSpread * MonsterRandom.NextDouble()) - PlaceSpread / 2f;
                    float Z = Center.Z + (float)(PlaceSpread * MonsterRandom.NextDouble()) - PlaceSpread / 2f;
                    if (GetFlatGround(X, Z, Center.Y + PlaceRayHeight, Center.Y - PlaceRayHeight, out FoundPosition))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// The polygons a vertical ray crosses from the top: one that forbids placing stops it; on a flat one, the ground (mask 1) within 10
        /// of it.
        /// </summary>
        private bool GetFlatGround(float X, float Z, float Top, float Bottom, out Vector3 FoundPosition)
        {
            FoundPosition = Vector3.Zero;
            List<float> ListHeight = new List<float>();
            List<CollisionTriangle> ListHitTriangle = new List<CollisionTriangle>();
            foreach (CollisionTriangle ActiveTriangle in ListPlaceTriangle)
            {
                float Height;
                if (ActiveTriangle.GetHeightAt(X, Z, out Height) && Height <= Top && Height >= Bottom)
                {
                    int Index = 0;
                    while (Index < ListHeight.Count && ListHeight[Index] >= Height)
                    {
                        ++Index;
                    }

                    ListHeight.Insert(Index, Height);
                    ListHitTriangle.Insert(Index, ActiveTriangle);
                }
            }

            for (int H = 0; H < ListHitTriangle.Count; ++H)
            {
                if (ListHitTriangle[H].GroundKind == AreaKindNoPlace)
                {
                    return false;
                }

                if (ListHitTriangle[H].GroundKind == AreaKindFlat)
                {
                    float GroundHeight;
                    if (GetGroundUnder(X, Z, ListHeight[H] + PlaceRecheckHeight, ListHeight[H] - PlaceRecheckHeight, out GroundHeight))
                    {
                        FoundPosition = new Vector3(X, GroundHeight, Z);
                        return true;
                    }
                }
            }

            return false;
        }

        private bool GetGroundUnder(float X, float Z, float Top, float Bottom, out float GroundHeight)
        {
            GroundHeight = float.MinValue;
            bool IsFound = false;
            foreach (CollisionTriangle ActiveTriangle in ListPlaceTriangle)
            {
                float Height;
                if ((ActiveTriangle.IgnoreMask & PlaceGroundMode) == 0 && ActiveTriangle.GetHeightAt(X, Z, out Height) && Height <= Top && Height >= Bottom
                    && Height > GroundHeight)
                {
                    GroundHeight = Height;
                    IsFound = true;
                }
            }

            return IsFound;
        }

        /// <summary>
        /// AutoSetMonster: each monster of the floor's table (at most 24) at a flat place more than 520 from the way in.
        /// </summary>
        public bool IsFarFromStart(Vector3 PlacePosition, Vector3 StartPosition)
        {
            return !(Vector3.Distance(StartPosition, PlacePosition) <= PlaceStartDistance);
        }
    }
}
