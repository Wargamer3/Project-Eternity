using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Dark Cloud 2's fishing (fishing.cpp), while Max holds a rod: he walks, aims at the water, casts, waits for a bite, fights the fish and
    /// lands it or loses it. Ticks are the game's, 30 a second.
    /// </summary>
    public class DarkCloud2FishingGame
    {
        /// <summary>
        /// FISHING_CHARA_MODE.
        /// </summary>
        public enum Modes { Closed, Walk, Aim, Cast, Wait, Battle, Lost, Caught }

        /// <summary>
        /// FISHING_UKI_MODE: the steps of a bite, for a bait then for a lure.
        /// </summary>
        private enum BiteSteps { Start, WaitBite, Nibble, Pull, ReeledIn, Charge, Bite }

        /// <summary>
        /// RodStatus: a push of the rod tires the fish and strains the line, letting go eases it.
        /// </summary>
        private enum RodPushes { None, Pushed, Released }

        private enum EndSteps { Motion, Held, Note, Done }

        /// <summary>
        /// The keys the game shows at the bottom (help1.mes 101 to 107).
        /// </summary>
        public enum Helps { None, Start, Cast, NoCast, WaitBait, WaitLure, Battle }

        public const string StandMotion = "つり竿持ち立ち";
        private const string WalkMotion = "つり竿持ち歩き";
        private const string RunMotion = "つり竿持ち走り";
        private const string ReadyMotion = "exつり竿持ち立ち";
        private const string ThrowMotion = "竿投げ";
        private const string WaitMotion = "竿たらし立ち";
        private const string JerkUpMotion = "しゃくり上";
        private const string JerkRightMotion = "しゃくり右";
        private const string JerkLeftMotion = "しゃくり左";
        private const string BattleMotion = "ヒット時立ち";
        private const string BattleUpMotion = "ヒット時竿上";
        private const string BattleRightMotion = "ヒット時竿右";
        private const string BattleLeftMotion = "ヒット時竿左";
        private const string LostMotion = "釣れないがっかり";
        private const string LostHoldMotion = "釣れないがっかりL";
        private const string CaughtMotion = "釣り上げ喜び";
        private const string CaughtHoldMotion = "釣り上げ喜びL";
        private const string CatchFrame = "item";
        public const string RodFrame = "gun_hand";

        private const string RippleEffect = "足波紋";
        private const string SplashEffect = "足水パシャ";

        /// <summary>
        /// The sounds of the fishing bank and the system's ones.
        /// </summary>
        private const int SoundThrow = 0;
        private const int SoundWater = 4;
        private const int SoundReel = 7;
        private const int SoundFastReel = 8;
        private const int SoundJerk = 9;
        private const int SoundLure = 10;
        private const int SoundSplash = 11;
        private const int SoundTension = 0x10;
        private const int SoundPull = 0x11;
        private const int SoundHooked = 0x12;
        private const int SoundLost = 0x13;
        private const int SoundCaught = 0x14;
        private const int ReelLoopTicks = 2;
        private const int BattleReelVoice = 100;
        private const int SystemMessageSound = 3;
        private const int SystemMedalSound = 0x12;

        private const int MusicNumber = 193;
        private const int MusicCalm = 0;
        private const int MusicBattle = 1;
        private const int BattleMusicTick = 20;

        private const float StickPush = 0.8f;
        private const float WalkSpeed = 3.5f;
        private const float WalkGravity = 0.6f;
        private const float WalkTurn = 0.3f;
        private const float AimTurn = 0.05f;
        private const float AimTurnStart = 0.01f;

        /// <summary>
        /// How far the hook can be thrown: from 160, by up to 240 more.
        /// </summary>
        private const float ShortestCast = 160f;
        private const float CastRange = 240f;
        private const float CastStep = 5f;
        private const float CastTickLimit = 60;
        private const int ThrowTick = 0x23;
        private const float AimCameraDistance = 120f;
        private const float AimCameraHeight = 12f;
        private const float AimCameraAngle = 0.4f;
        private const float AimCameraTurn = 0.2f;
        private const float NearCameraDistance = 30f;

        /// <summary>
        /// CheckFishing and CheckCasting: water under a point 40 higher, down 140, every 10 from 80 away.
        /// </summary>
        private const float CastProbeRise = 40f;
        private const float CastProbeDepth = 140f;
        private const float CastProbeStart = 80f;
        private const float CastProbeStep = 10f;

        private const float BattleCameraDistance = 80f;
        private const float BattleCameraAngle = 0.2f;
        private const float ZoomDistance = 80f;
        private const float ZoomHeight = 100f;
        private const float ZoomDepth = 20f;

        private const int ReeledInTicks = 15;
        private const float ReelSpeed = 1f;
        private const float FastReelSpeed = 2.5f;
        private const float HookLowest = 3f;
        private const int LongestWait = 0x258;
        private const int PullTicks = 30;
        private const float PullStrength = 10f;
        private const int LureBiteTicks = 0x23;
        private const int LureHookTicks = 0x20;
        private const int LureQuickTicks = 3;

        private const int HitTicks = 60;
        private const int ShortestBattle = 100;
        private const float LandDistance = 90f;
        private const int PushTicks = 20;
        private const int ActionTicks = 10;
        private const float HighTension = 0.7f;
        private const int TensionSoundTicks = 20;
        private const int JerkSoundTicks = 10;

        private const float LineReset = 20f;
        private const float LineEmpty = -1000f;
        private const float CatchReach = 50f;
        private const float CatchSlow = 0.2f;
        private const int CongratulationTicks = 100;
        private const int LostHoldTicks = 40;
        private const int CaughtHoldTicks = 60;
        private const float BaitLossChance = 0.3f;

        /// <summary>
        /// The pond of the swamp where the poison apple brings the Emperor's meal, and the scene that follows.
        /// </summary>
        private const int SwampMap = 0x41;
        private const int SwampAskedFlag = 0xEB;
        private const int SwampDoneFlag = 0xF0;
        private const int PoisonApple = 4;
        private const float SwampPondX = 1000f;
        private const float SwampPondZ = -300f;
        private const int SwampEvent = 0x1F9;
        private const int SwampFadeTicks = 20;
        public const int NoEvent = -1;

        /// <summary>
        /// The first catch explains the points.
        /// </summary>
        private const int FirstCatchFlag = 0x3C;
        private const int CaughtMessage = 13;
        private const int PointsMessage = 2001;
        private const int GoalMessage = 2002;

        /// <summary>
        /// How hard and how long the pad shakes for the fish at the bait, the bite, and the fight by what the rod does; the small motor when the
        /// line's tension rises faster than StrainRate.
        /// </summary>
        private const int NibbleVibration = 0x50;
        private const int NibbleVibrationTime = 10;
        private const int BiteVibration = 0x96;
        private const int LineVibrationTime = 4;
        private const int HookVibrationTime = 5;
        private const int PushedVibration = 0xDC;
        private const int ReleasedVibration = 0x64;
        private const float StrainRate = 0.001f;
        private static readonly Vector2 NoticeAnchor = new Vector2(0.5f, 0.83f);

        public readonly DarkCloud2FishingLine Line;
        public readonly DarkCloud2HookedFish Fish;
        public readonly ActionCommandWindow Notice;
        private readonly DarkCloud2FishingPlaces Places;
        private GridFloorCamera Camera;
        private readonly ActionSounds Sounds;
        private readonly ActionMusic Music;
        private readonly PartyBag Bag;
        private readonly DarkCloud2ItemTable ItemTable;
        private readonly MenuMessageBank Messages;
        private readonly ActionFloorTask FloorTask;
        private readonly Random FishingRandom;
        private PadVibration Vibration;
        public readonly DarkCloud2FishingPad Pad;

        public ActionCharacter Player;
        public DungeonCollision Collision;
        private DungeonCollision CameraCollision;
        public StoryEventPlayer StoryEvents;
        private OwnedWeapon RodWeapon;
        private DarkCloud2FishingRod Rod;
        private int MapNumber;
        private float Hour;
        private bool IsDungeon;
        private string SystemBank;

        public Modes Mode;
        public Helps Help;

        /// <summary>
        /// Where the hook would go, and whether it can (CastOKFlag).
        /// </summary>
        public Vector3 CastPoint;
        public bool IsCastAllowed;
        private float CastDistance;
        private float CastSizeRate;
        private int CastTicks;
        private int CastTime;
        private bool IsThrown;

        private BiteSteps BiteStep;
        private int BiteTicks;
        private int IdleTicks;
        private int RippleTicks;
        private int NibbleTicks;
        private int LureNeed;
        private int LureCharge;
        private int LureTicks;
        private int LureInterval;
        private float OldStickX;
        private float OldStickY;

        /// <summary>
        /// The mark over Max while the fish pulls.
        /// </summary>
        public bool IsBiteShown;
        private bool IsZoomed;
        private float ZoomAngle;

        private RodPushes RodPush;
        private int RodPushTicks;
        private int BattleTicks;
        private int ActionCount;
        private int ActionDelay;
        private bool IsReeling;
        private int JerkSoundWait;
        private int TensionSoundWait;
        private float LowestTension;
        private float FirstFishDistance;

        /// <summary>
        /// The line's strain, from 0 to 1 where it breaks.
        /// </summary>
        public float Tension;

        /// <summary>
        /// The ticks left of the pictures that tell of a bite and of a catch.
        /// </summary>
        public int HitShown;
        public int CaughtShown;

        private EndSteps EndStep;
        private int EndTicks;
        private int NoteMessage;

        /// <summary>
        /// The fish in Max's hand, drawn instead of what hung from the line.
        /// </summary>
        public DarkCloud2FishKind CaughtKind;

        /// <summary>
        /// The bag was full: the menu is to open on what went over.
        /// </summary>
        public bool IsMenuAsked;

        /// <summary>
        /// The scene the pond of the swamp starts, or NoEvent.
        /// </summary>
        public int RequestedEvent;

        /// <summary>
        /// The dark that comes before it, from 0 to 1.
        /// </summary>
        public float EventShade;
        private bool IsSwampFish;

        public DarkCloud2FishingGame(GridFloorCamera Camera, ActionSounds Sounds, ActionMusic Music, PartyBag Bag, DarkCloud2ItemTable ItemTable,
            MenuMessageBank Messages, ActionFloorTask FloorTask, ActionCommandWindow Notice, PadVibration Vibration, List<string> ListLoadError)
        {
            this.Vibration = Vibration;
            this.Camera = Camera;
            this.Sounds = Sounds;
            this.Music = Music;
            this.Bag = Bag;
            this.ItemTable = ItemTable;
            this.Messages = Messages;
            this.FloorTask = FloorTask;
            this.Notice = Notice;
            FishingRandom = new Random();
            Line = new DarkCloud2FishingLine(FishingRandom);
            Fish = new DarkCloud2HookedFish();
            Places = new DarkCloud2FishingPlaces(ListLoadError);
            Pad = new DarkCloud2FishingPad();
            Player = null;
            Collision = null;
            CameraCollision = null;
            StoryEvents = null;
            RodWeapon = null;
            Rod = null;
            MapNumber = 0;
            Hour = 0f;
            IsDungeon = false;
            SystemBank = string.Empty;
            Mode = Modes.Closed;
            Help = Helps.None;
            CaughtKind = null;
            IsMenuAsked = false;
            RequestedEvent = NoEvent;
            EventShade = 0f;
        }

        /// <summary>
        /// The camera and the pad of the player who fishes.
        /// </summary>
        public void SetSeat(GridFloorCamera NewCamera, PadVibration NewVibration)
        {
            Camera = NewCamera;
            Vibration = NewVibration;
        }

        public bool IsOpen
        {
            get
            {
                return Mode != Modes.Closed;
            }
        }

        public bool IsLureRod
        {
            get
            {
                return Rod != null && Rod.IsLureRod;
            }
        }

        /// <summary>
        /// The bait or the lure on the rod (GetActiveEsa).
        /// </summary>
        public PartyBagSlot Bait
        {
            get
            {
                if (IsLureRod)
                {
                    return Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodLure];
                }

                return Bag.Fishing.ArrayBait[DarkCloud2PartyFishing.RodBait];
            }
        }

        private int BaitNumber
        {
            get
            {
                if (Bait.IsEmpty)
                {
                    return -1;
                }

                return DarkCloud2FishTable.GetBait(Bait.ItemNumber);
            }
        }

        /// <summary>
        /// How near the fish came, from 0 to 1 where it is landed.
        /// </summary>
        public float LandRate
        {
            get
            {
                if (FirstFishDistance <= LandDistance)
                {
                    return 1f;
                }

                return MathHelper.Clamp((FirstFishDistance - GetFishDistance()) / (FirstFishDistance - LandDistance), 0f, 1f);
            }
        }

        /// <summary>
        /// sgInitFishing: Max holds a rod. Its line starts straight, from the rod's first frame to its tip.
        /// </summary>
        public void Start(ActionCharacter Player, OwnedWeapon RodWeapon, int MapNumber, float Hour, bool IsDungeon, string SystemBank, float LureLength,
            Vector3 RodStart, Vector3 RodEnd)
        {
            this.Player = Player;
            this.RodWeapon = RodWeapon;
            this.MapNumber = MapNumber;
            this.Hour = Hour;
            this.IsDungeon = IsDungeon;
            this.SystemBank = SystemBank;
            if (Mode == Modes.Closed)
            {
                Music.StartMenuMusic(MusicNumber);
            }

            Rod = new DarkCloud2FishingRod(RodWeapon);
            Line.Reset(RodStart, RodEnd);
            if (IsLureRod)
            {
                Line.SetLureTackle(!Bait.IsEmpty, LureLength);
            }
            else
            {
                Line.SetBaitTackle();
            }

            Line.WaterLevel = DarkCloud2FishingLine.NoWater;
            Player.Motion.SetMotion(StandMotion, ActionMotion.Restart);
            CastDistance = ShortestCast;
            CastSizeRate = 1f;
            IsCastAllowed = false;
            IsBiteShown = false;
            IsZoomed = false;
            HitShown = 0;
            CaughtShown = 0;
            CaughtKind = null;
            IsMenuAsked = false;
            RequestedEvent = NoEvent;
            EventShade = 0f;
            IsSwampFish = false;
            OldStickX = 0f;
            OldStickY = 0f;
            JerkSoundWait = 0;
            TensionSoundWait = 0;
            Help = Helps.None;
            Mode = Modes.Walk;
        }

        /// <summary>
        /// sgExitFishing.
        /// </summary>
        public void Close()
        {
            if (Mode == Modes.Closed)
            {
                return;
            }

            Mode = Modes.Closed;
            Help = Helps.None;
            CaughtKind = null;
            IsBiteShown = false;
            Notice.Close();
            Line.EndBattle();
            Camera.ResetView();
            Music.EndMenuMusic();
        }

        /// <summary>
        /// sgLoopFishing then sgLoopFishing2: one tick.
        /// </summary>
        public void Step(DungeonCollision Collision, DungeonCollision CameraCollision)
        {
            this.Collision = Collision;
            this.CameraCollision = CameraCollision;
            Help = Helps.None;
            switch (Mode)
            {
                case Modes.Walk:
                    StepWalk();
                    break;

                case Modes.Aim:
                    StepAim();
                    break;

                case Modes.Cast:
                    StepCast();
                    break;

                case Modes.Wait:
                    StepWait();
                    break;

                case Modes.Battle:
                    StepBattle();
                    break;

                case Modes.Lost:
                    StepLost();
                    break;

                case Modes.Caught:
                    StepCaught();
                    break;
            }

            OldStickX = Pad.StickX;
            OldStickY = Pad.StickY;
            HitShown = Math.Max(0, HitShown - 1);
            CaughtShown = Math.Max(0, CaughtShown - 1);
            Player.StepAnglerMotion();
        }

        /// <summary>
        /// RodStep, once the rod's first frames stand where the hand holds them.
        /// </summary>
        public void StepLine(Vector3 RodStart, Vector3 RodSecond)
        {
            Line.Step(RodStart, RodSecond, Collision);
            Vector3 HandPosition;
            if ((Mode == Modes.Lost || Mode == Modes.Caught) && Player.GetFramePosition(CatchFrame, out HandPosition)
                && !Line.BringHook(HandPosition, CatchReach))
            {
                Line.SlowLine(CatchSlow);
            }
        }

        private void UpdateCamera(float Turn)
        {
            Camera.Update(Player.Position, Player.Facing, Turn, 0f, 0f, false, Vector3.Zero, CameraCollision);
        }

        private float GetGroundDistance(Vector3 Position)
        {
            return new Vector2(Position.X - Player.Position.X, Position.Z - Player.Position.Z).Length();
        }

        /// <summary>
        /// CharaControl: Max walks with his rod; facing water he may cast.
        /// </summary>
        private void StepWalk()
        {
            Vector3 Movement = new Vector3(Pad.MoveX * WalkSpeed, Player.Velocity.Y - WalkGravity, Pad.MoveZ * WalkSpeed);
            float NewFacing = Player.Facing;
            if (Pad.MoveX != 0f || Pad.MoveZ != 0f)
            {
                float TargetAngle = (float)Math.Atan2(Pad.MoveX, Pad.MoveZ);
                float Turn = MathHelper.WrapAngle(TargetAngle - NewFacing);
                NewFacing = MathHelper.WrapAngle(NewFacing + MathHelper.Clamp(Turn, -WalkTurn, WalkTurn));
                if ((int)Math.Abs(TargetAngle - NewFacing) > 1)
                {
                    Movement.X *= 0.5f;
                    Movement.Z *= 0.5f;
                }

                float StickLength = new Vector2(Pad.MoveX, Pad.MoveZ).Length();
                if (StickLength < StickPush)
                {
                    Player.Motion.SetMotion(WalkMotion, 0);
                    Player.Motion.StepRate = 0.1f + StickLength / StickPush;
                }
                else
                {
                    Player.Motion.SetMotion(RunMotion, 0);
                }
            }
            else
            {
                Player.Motion.SetMotion(StandMotion, 0);
            }

            Player.MoveAngler(Movement, NewFacing, Collision);
            UpdateCamera(Pad.CameraTurn);
            float WaterHeight;
            if (Player.IsOnGround && (!IsLureRod || !Bait.IsEmpty) && CanCast(GetCastTarget(ShortestCast), out WaterHeight))
            {
                Help = Helps.Start;
                if (Pad.IsActionPressed)
                {
                    Camera.SetView(AimCameraDistance, AimCameraHeight);
                    Mode = Modes.Aim;
                }
            }
        }

        private Vector3 GetCastTarget(float Distance)
        {
            return Player.Position + new Vector3((float)Math.Sin(Player.Facing) * Distance, 0f, (float)Math.Cos(Player.Facing) * Distance);
        }

        private bool IsFishingWater(Vector3 Position, out float WaterHeight)
        {
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            WaterHeight = Position.Y;
            Vector3 Top = Position + new Vector3(0f, CastProbeRise, 0f);
            if (!Collision.GetSegmentHit(Top, Top - new Vector3(0f, CastProbeDepth, 0f), 0, out HitPoint, out HitTriangle))
            {
                return false;
            }

            WaterHeight = HitPoint.Y;
            return HitTriangle.GroundKind == DarkCloud2FishingLine.FishingWaterKind;
        }

        /// <summary>
        /// CheckCasting: water all the way from 80 to the target, and nothing between Max and there.
        /// </summary>
        private bool CanCast(Vector3 Target, out float WaterHeight)
        {
            Target.Y = Player.Position.Y;
            if (!IsFishingWater(Target, out WaterHeight))
            {
                return false;
            }

            Vector3 Direction = Vector3.Normalize(Target - Player.Position);
            float Distance = Vector3.Distance(Target, Player.Position);
            float ProbedHeight;
            for (float Reach = CastProbeStart; Reach < Distance; Reach += CastProbeStep)
            {
                if (!IsFishingWater(Player.Position + Direction * Reach, out ProbedHeight))
                {
                    return false;
                }
            }

            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            Vector3 Rise = new Vector3(0f, CastProbeRise, 0f);
            return !Collision.GetSegmentHit(Player.Position + Rise, Target + Rise, DarkCloud2FishingLine.LineCollisionMode, out HitPoint, out HitTriangle);
        }

        /// <summary>
        /// SelectCastingPoint.
        /// </summary>
        private void StepAim()
        {
            float AngleDifference = MathHelper.WrapAngle(Player.Facing - MathHelper.WrapAngle(Camera.GetAngle() - MathHelper.Pi));
            if (Math.Abs(AngleDifference) > AimCameraAngle)
            {
                Camera.TurnBy(AimCameraTurn * (AngleDifference - Math.Sign(AngleDifference) * AimCameraAngle));
            }

            float LongestCast = ShortestCast + CastRange * 0.5f * (1f + Rod.FlightAbility / (float)DarkCloud2FishingRod.AbilityLimit);
            CastDistance = MathHelper.Clamp(CastDistance - CastStep * Pad.StickY, ShortestCast, LongestCast);
            SetCastSizeRate(CastDistance);
            Camera.IsAutoMoveCancelled = true;
            UpdateCamera(Pad.CameraTurn);
            Camera.IsAutoMoveCancelled = false;

            CastPoint = GetCastTarget(CastDistance);
            float WaterHeight;
            IsCastAllowed = CanCast(CastPoint, out WaterHeight) && GetGroundDistance(Camera.Position) >= NearCameraDistance;
            if (IsCastAllowed)
            {
                CastPoint.Y = WaterHeight;
                Line.WaterLevel = WaterHeight;
                Help = Helps.Cast;
            }
            else
            {
                CastPoint.Y = Math.Min(WaterHeight, Player.Position.Y);
                Line.WaterLevel = DarkCloud2FishingLine.NoWater;
                Help = Helps.NoCast;
            }

            float Turn = -AimTurn * Pad.StickX;
            if (Math.Abs(Turn) > AimTurnStart)
            {
                Player.Facing = MathHelper.WrapAngle(Player.Facing + Turn);
                Player.Motion.SetMotion(WalkMotion, 0);
            }
            else
            {
                Player.Motion.SetMotion(StandMotion, 0);
            }

            if (IsCastAllowed && Pad.IsActionPressed)
            {
                Player.Motion.SetMotion(ReadyMotion, ActionMotion.Restart);
                Player.Motion.NormalDrive();
                Player.Motion.SetMotion(ThrowMotion, ActionMotion.Hold);
                CastTicks = 0;
                CastTime = (int)CastTickLimit;
                IsThrown = false;
                Mode = Modes.Cast;
            }
            else if (Pad.IsCancelPressed)
            {
                EndCasting();
            }
        }

        private void SetCastSizeRate(float Distance)
        {
            float Reach = MathHelper.Clamp(Distance, ShortestCast, ShortestCast + CastRange);
            CastSizeRate = 0.8f + 0.4f * (Reach - ShortestCast) / CastRange;
        }

        /// <summary>
        /// EndSelectCastingPoint: back to walking.
        /// </summary>
        private void EndCasting()
        {
            Camera.ResetView();
            Player.Motion.SetMotion(StandMotion, ActionMotion.Restart);
            Line.WaterLevel = DarkCloud2FishingLine.NoWater;
            IsCastAllowed = false;
            Mode = Modes.Walk;
        }

        private void ShowRipple(Vector3 Position, float Scale)
        {
            Player.ShowWaterEffect(RippleEffect, new Vector3(Position.X, Line.WaterLevel + 0.5f, Position.Z), Scale);
        }

        private void ShowSplash(Vector3 Position, float Scale)
        {
            Player.ShowWaterEffect(SplashEffect, new Vector3(Position.X, Line.WaterLevel + 0.5f, Position.Z), Scale);
        }

        private void PlaySound(int SoundNumber)
        {
            Sounds.Play(DarkCloud2FishingContent.FishingSoundBank, SoundNumber);
        }

        /// <summary>
        /// CastingLoop.
        /// </summary>
        private void StepCast()
        {
            UpdateCamera(Pad.CameraTurn);
            if (Line.HookPosition.Y <= Line.WaterLevel && Line.OldHookPosition.Y > Line.WaterLevel)
            {
                ShowRipple(Line.HookPosition, 0.8f);
                PlaySound(SoundWater);
            }

            ++CastTicks;
            if (!IsThrown)
            {
                if (CastTicks == ThrowTick)
                {
                    PlaySound(SoundThrow);
                    CastTime = Line.Cast(CastPoint);
                }

                if (CastTicks > ThrowTick && Player.Motion.CheckMotionEnd())
                {
                    CastTicks = 0;
                    IsThrown = true;
                    Player.Motion.SetMotion(WaitMotion, 0);
                }

                return;
            }

            if (CastTicks >= CastTime)
            {
                Line.EndCast();
                BiteStep = BiteSteps.Start;
                BiteTicks = 0;
                IsZoomed = false;
                Mode = Modes.Wait;
            }
        }

        private bool IsPushed(float Stick, float OldStick)
        {
            return Stick > StickPush && OldStick <= StickPush;
        }

        /// <summary>
        /// The stick just pushed toward the player or to a side: the rod jerks.
        /// </summary>
        private bool IsRodPushed()
        {
            return IsPushed(Pad.StickY, OldStickY) || IsPushed(Pad.StickX, OldStickX) || IsPushed(-Pad.StickX, -OldStickX);
        }

        private bool IsRodReleased()
        {
            return IsPushed(OldStickY, Pad.StickY) || IsPushed(OldStickX, Pad.StickX) || IsPushed(-OldStickX, -Pad.StickX);
        }

        private bool SetRodMotion(string UpMotion, string RightMotion, string LeftMotion, string RestMotion, int Flags)
        {
            if (Pad.StickY > StickPush)
            {
                Player.Motion.SetMotion(UpMotion, Flags);
                return true;
            }

            if (Pad.StickX > StickPush)
            {
                Player.Motion.SetMotion(RightMotion, Flags);
                return true;
            }

            if (Pad.StickX < -StickPush)
            {
                Player.Motion.SetMotion(LeftMotion, Flags);
                return true;
            }

            Player.Motion.SetMotion(RestMotion, 0);
            return false;
        }

        /// <summary>
        /// UkiWaitLoop.
        /// </summary>
        private void StepWait()
        {
            if (BiteStep == BiteSteps.ReeledIn)
            {
                UpdateCamera(Pad.CameraTurn);
                ++BiteTicks;
                if (BiteTicks > ReeledInTicks)
                {
                    EndCasting();
                }

                return;
            }

            bool IsMoved = SetRodMotion(JerkUpMotion, JerkRightMotion, JerkLeftMotion, WaitMotion, ActionMotion.Hold);
            bool IsLineLeft = true;
            if (Pad.IsReelHeld)
            {
                IsMoved = true;
                IsLineLeft = Line.Extend(-ReelSpeed);
                Sounds.KeepLoop(DarkCloud2FishingContent.FishingSoundBank, SoundReel, ReelLoopTicks, ActionSounds.LoopVoice);
            }
            else if (Pad.IsFastReelHeld)
            {
                IsMoved = true;
                IsLineLeft = Line.Extend(-FastReelSpeed);
                Sounds.KeepLoop(DarkCloud2FishingContent.FishingSoundBank, SoundFastReel, ReelLoopTicks, ActionSounds.LoopVoice);
            }

            if (!IsLineLeft)
            {
                EndZoom();
                IsBiteShown = false;
                BiteStep = BiteSteps.ReeledIn;
                BiteTicks = 0;
                Player.Motion.SetMotion(ReadyMotion, 0);
                return;
            }

            float HookDistance = GetGroundDistance(Line.HookPosition);
            if ((!IsLureRod && Line.HookPosition.Y > Line.WaterLevel - HookLowest) || HookDistance < ShortestCast)
            {
                Fish.KindNumber = -1;
            }

            SetCastSizeRate(HookDistance);
            bool IsHooked;
            if (IsLureRod)
            {
                Help = Helps.WaitLure;
                IsHooked = StepLureBite();
            }
            else
            {
                Help = Helps.WaitBait;
                IsHooked = StepBaitBite(IsMoved);
            }

            BiteTicks = Math.Max(0, BiteTicks - 1);
            if (IsHooked)
            {
                EndZoom();
                IsBiteShown = false;
                Vibration.Set(PadVibration.Motors.Small, 1, HookVibrationTime);
                StartBattle();
                return;
            }

            StepWaitCamera(IsMoved);
        }

        private void StepWaitCamera(bool IsMoved)
        {
            if (IsZoomed && (IsMoved || Line.FloatPosition.Y > Line.WaterLevel + 1f))
            {
                EndZoom();
            }

            Camera.IsAutoMoveCancelled = true;
            if (IsZoomed)
            {
                Camera.StepEvent(new Vector3(Line.FloatPosition.X, Line.WaterLevel - ZoomDepth, Line.FloatPosition.Z), CameraCollision);
            }
            else
            {
                UpdateCamera(Pad.CameraTurn);
            }

            Camera.IsAutoMoveCancelled = false;
            if (IsLureRod || !Pad.IsZoomPressed)
            {
                return;
            }

            if (IsZoomed)
            {
                EndZoom();
            }
            else
            {
                IsZoomed = true;
                ZoomAngle = Camera.GetAngle();
                Camera.SetFixedView(ZoomDistance, ZoomHeight);
            }
        }

        private void EndZoom()
        {
            if (!IsZoomed)
            {
                return;
            }

            IsZoomed = false;
            Camera.ResetView();
            Camera.SetView(AimCameraDistance, AimCameraHeight);
            Camera.RotateBack(ZoomAngle);
        }

        /// <summary>
        /// GetUkiWaitTime.
        /// </summary>
        private void ChooseFish()
        {
            IsBiteShown = false;
            Vector3 HookPosition = Line.HookPosition;
            if (MapNumber == SwampMap && !IsLureRod && BaitNumber == PoisonApple && StoryEvents.GetFlag(SwampAskedFlag) != 0
                && StoryEvents.GetFlag(SwampDoneFlag) == 0 && HookPosition.X < SwampPondX && HookPosition.Z < SwampPondZ)
            {
                IsSwampFish = true;
                Fish.SetEventFish(Rod);
                return;
            }

            Fish.Choose(Places.GetFish(MapNumber, HookPosition), BaitNumber, DarkCloud2FishTable.GetTimeBand(Hour), CastSizeRate, Rod, FishingRandom);
        }

        /// <summary>
        /// The bite of a bait: the fish touches it a while, then pulls the float under. Moving anything makes it leave.
        /// </summary>
        private bool StepBaitBite(bool IsMoved)
        {
            if (BiteStep == BiteSteps.Start)
            {
                ChooseFish();
                BiteTicks = Fish.WaitTime;
                IdleTicks = 0;
                RippleTicks = 10;
                BiteStep = BiteSteps.WaitBite;
            }

            switch (BiteStep)
            {
                case BiteSteps.WaitBite:
                    if (IsMoved || IdleTicks > LongestWait)
                    {
                        BiteStep = BiteSteps.Start;
                        break;
                    }

                    if (RippleTicks <= 0)
                    {
                        ShowRipple(Line.FloatPosition, 0.4f);
                        RippleTicks = (int)(50.0 * FishingRandom.NextDouble()) + 30;
                    }

                    --RippleTicks;
                    if (Fish.KindNumber < 0)
                    {
                        ++IdleTicks;
                    }
                    else if (BiteTicks <= 0)
                    {
                        BiteStep = BiteSteps.Nibble;
                        BiteTicks = Fish.GetNibbleTime(FishingRandom);
                        NibbleTicks = 0;
                    }

                    break;

                case BiteSteps.Nibble:
                    if (IsMoved || (BiteTicks <= 0 && Fish.KindNumber <= DarkCloud2FishTable.KindNothing))
                    {
                        BiteStep = BiteSteps.Start;
                        break;
                    }

                    if (BiteTicks <= 0)
                    {
                        BiteStep = BiteSteps.Pull;
                        BiteTicks = PullTicks;
                    }

                    if (NibbleTicks <= 0)
                    {
                        Line.PullHook(2f + 5f * (float)FishingRandom.NextDouble());
                        Vibration.Set(PadVibration.Motors.Large, NibbleVibration, NibbleVibrationTime);
                        NibbleTicks = FishingRandom.Next(10) + 5;
                        ShowRipple(Line.FloatPosition, 0.6f);
                    }

                    --NibbleTicks;
                    break;

                case BiteSteps.Pull:
                    if (Fish.KindNumber <= DarkCloud2FishTable.KindNothing)
                    {
                        BiteStep = BiteSteps.Start;
                        break;
                    }

                    return StepHook(IsRodPushed());
            }

            return false;
        }

        private bool StepHook(bool IsHookPulled)
        {
            IsBiteShown = true;
            Vibration.Set(PadVibration.Motors.Large, BiteVibration, LineVibrationTime);
            if (IsHookPulled)
            {
                return true;
            }

            if (BiteTicks <= 0)
            {
                BiteStep = BiteSteps.Start;
            }
            else
            {
                Line.PullHook(PullStrength);
            }

            return false;
        }

        /// <summary>
        /// The bite of a lure: jerks with some time between them bring the fish.
        /// </summary>
        private bool StepLureBite()
        {
            bool IsJerked = IsRodPushed();
            if (BiteStep == BiteSteps.Start)
            {
                ChooseFish();
                LureNeed = Fish.WaitTime;
                LureTicks = 0;
                LureCharge = 0;
                LureInterval = 0;
                BiteStep = BiteSteps.Charge;
            }

            if (BiteStep == BiteSteps.Bite)
            {
                return StepHook(BiteTicks < LureHookTicks && IsJerked);
            }

            if (LureTicks <= 0 && IsJerked)
            {
                LureNeed -= LureCharge;
                LureTicks = 0;
                LureCharge = 0;
            }

            if (IsJerked || Pad.IsActionPressed)
            {
                if (LureInterval < LureQuickTicks)
                {
                    LureNeed += (int)(3.0 * FishingRandom.NextDouble());
                }
                else
                {
                    LureCharge += (int)(10.0 * FishingRandom.NextDouble()) + 2;
                    LureNeed -= (int)(3.0 * FishingRandom.NextDouble());
                }

                LureInterval = 0;
                LureTicks = (int)(30.0 * FishingRandom.NextDouble()) + 10;
                ShowRipple(Line.HookPosition, 0.5f);
                PlaySound(SoundLure);
            }

            ++LureInterval;
            --LureTicks;
            if (Fish.KindNumber >= 0 && LureNeed < 0)
            {
                BiteStep = BiteSteps.Bite;
                BiteTicks = LureBiteTicks;
                ShowRipple(Line.HookPosition, 0.8f);
                ShowSplash(Line.HookPosition, 0.5f);
                PlaySound(SoundSplash);
            }

            return false;
        }

        /// <summary>
        /// InitBattle.
        /// </summary>
        private void StartBattle()
        {
            Camera.SetView(BattleCameraDistance, AimCameraHeight);
            Camera.RotateBack(MathHelper.WrapAngle(MathHelper.Pi + Player.Facing - BattleCameraAngle));
            Line.StartBattle();
            Tension = 0f;
            LowestTension = 0f;
            FirstFishDistance = GetFishDistance();
            HitShown = HitTicks;
            RodPush = RodPushes.None;
            RodPushTicks = 0;
            ActionCount = 0;
            ActionDelay = 0;
            IsReeling = false;
            BattleTicks = 0;
            Music.StopMusic();
            PlaySound(SoundHooked);
            Mode = Modes.Battle;
        }

        private float GetFishDistance()
        {
            return GetGroundDistance(Line.FishPosition);
        }

        /// <summary>
        /// BattleLoop.
        /// </summary>
        private void StepBattle()
        {
            UpdateCamera(Pad.CameraTurn);
            Help = Helps.Battle;
            ++BattleTicks;
            if (IsSwampFish)
            {
                EventShade = Math.Min(1f, BattleTicks / (float)SwampFadeTicks);
                if (BattleTicks > SwampFadeTicks)
                {
                    Bait.Remove(1);
                    EndCasting();
                    RequestedEvent = SwampEvent;
                    return;
                }
            }

            if (BattleTicks == BattleMusicTick)
            {
                Music.PlayMusic(MusicNumber, MusicBattle);
            }

            bool IsJerked = IsRodPushed();
            int RodSide = 0;
            if (Pad.StickX > StickPush)
            {
                RodSide = 1;
            }
            else if (Pad.StickX < -StickPush)
            {
                RodSide = -1;
            }

            bool IsPullSoundAsked;
            int Chance = Line.CheckPull(RodSide, out IsPullSoundAsked);
            if (IsPullSoundAsked)
            {
                PlaySound(SoundPull);
            }

            JerkSoundWait = Math.Max(0, JerkSoundWait - 1);
            if (IsJerked)
            {
                PlaySound(SoundSplash);
                ShowSplash(Line.HookPosition, 0.5f);
                if (JerkSoundWait == 0)
                {
                    PlaySound(SoundJerk);
                    JerkSoundWait = JerkSoundTicks;
                }
            }

            StepRodPush(IsJerked, IsRodReleased());
            SetRodMotion(BattleUpMotion, BattleRightMotion, BattleLeftMotion, BattleMotion, 0);
            bool IsLineLeft = true;
            IsReeling = Pad.IsReelHeld;
            if (IsReeling)
            {
                Sounds.KeepLoop(DarkCloud2FishingContent.FishingSoundBank, SoundReel, ReelLoopTicks, BattleReelVoice);
                IsLineLeft = Line.Extend(-ReelSpeed);
            }

            if (IsJerked || Pad.IsActionPressed)
            {
                ++ActionCount;
                ActionDelay = ActionTicks;
            }

            --ActionDelay;
            if (ActionDelay <= 0)
            {
                ActionCount = Math.Max(0, ActionCount - 1);
            }

            Line.StepFish(Player.Facing, Collision);
            StepTension(Chance);
            bool IsLanded = (GetFishDistance() < LandDistance || !IsLineLeft) && BattleTicks >= ShortestBattle && !IsSwampFish;
            if (Tension >= 1f)
            {
                PlaySound(SoundLost);
                StartLost();
            }
            else if (IsLanded)
            {
                PlaySound(SoundCaught);
                StartCaught();
            }
        }

        private void StepRodPush(bool IsJerked, bool IsReleased)
        {
            switch (RodPush)
            {
                case RodPushes.None:
                    if (IsJerked)
                    {
                        RodPush = RodPushes.Pushed;
                        RodPushTicks = PushTicks;
                    }
                    else if (IsReleased)
                    {
                        RodPush = RodPushes.Released;
                        RodPushTicks = PushTicks;
                    }

                    break;

                case RodPushes.Pushed:
                    if (RodPushTicks == 0)
                    {
                        RodPush = RodPushes.None;
                    }
                    else if (IsReleased)
                    {
                        RodPush = RodPushes.Released;
                    }

                    break;

                case RodPushes.Released:
                    if (RodPushTicks == 0)
                    {
                        RodPush = RodPushes.None;
                    }
                    else if (IsJerked)
                    {
                        RodPush = RodPushes.Pushed;
                    }

                    break;
            }

            --RodPushTicks;
        }

        /// <summary>
        /// LineTensionStep: Chance is 1 while the rod is held against the fish's pull, -1 while it is held with it.
        /// </summary>
        private void StepTension(int Chance)
        {
            float Pull = Fish.Pull * (1f + 0.5f * Fish.Vigour);
            float Rate = -0.004f;
            if (ActionCount > 5)
            {
                Rate += 0.01f * (ActionCount - 5) / 15f;
            }

            if (ActionCount > 20)
            {
                Rate = 0.2f;
            }

            if (Rate > 0f)
            {
                Rate *= Pull;
            }

            if (Chance > 0)
            {
                Tension *= 0.9f;
            }

            if (Chance < 0)
            {
                Pull *= 2f;
                Fish.Vigour -= 0.15f * Rod.StrengthAbility / DarkCloud2FishingRod.AbilityLimit;
            }

            int LineVibration = BiteVibration;
            switch (RodPush)
            {
                case RodPushes.None:
                    Fish.Vigour += Fish.VigourRecovery;
                    if (Rate < 0f)
                    {
                        LineVibration = 0;
                    }

                    break;

                case RodPushes.Pushed:
                    LineVibration = PushedVibration;
                    Rate += 0.03f * Pull;
                    Fish.Vigour -= 0.02f;
                    break;

                case RodPushes.Released:
                    LineVibration = ReleasedVibration;
                    Rate -= 0.008f;
                    break;
            }

            if (IsReeling)
            {
                Rate += 0.03f * Pull;
            }

            Fish.Vigour = MathHelper.Clamp(Fish.Vigour, -1f, 1f);
            LowestTension = Math.Min(1f, LowestTension + 0.0001f);
            Tension = MathHelper.Clamp(Tension + Rate, LowestTension, 1f);
            Vibration.Set(PadVibration.Motors.Large, LineVibration, LineVibrationTime);
            int StrainVibration = 0;
            if (Rate > StrainRate)
            {
                StrainVibration = 1;
            }

            Vibration.Set(PadVibration.Motors.Small, StrainVibration, LineVibrationTime);
            if (Tension > HighTension && TensionSoundWait == 0)
            {
                PlaySound(SoundTension);
                TensionSoundWait = TensionSoundTicks;
            }

            TensionSoundWait = Math.Max(0, TensionSoundWait - 1);
        }

        private void EndLine(string EndMotion)
        {
            Line.EndBattle();
            Music.StopMusic();
            Line.Extend(LineEmpty);
            Line.Extend(LineReset);
            Line.StraightenLine();
            EndStep = EndSteps.Motion;
            EndTicks = 0;
            Player.Motion.SetMotion(EndMotion, ActionMotion.Hold | ActionMotion.Restart);
        }

        /// <summary>
        /// InitFalse: the line broke; the bait may be gone with the fish.
        /// </summary>
        private void StartLost()
        {
            EndLine(LostMotion);
            float Chance = BaitLossChance * (1f - 0.5f * Rod.LuckRate);
            if (IsLureRod)
            {
                Chance *= 0.5f;
            }

            if (FishingRandom.NextDouble() < Chance)
            {
                RemoveBait();
            }

            Mode = Modes.Lost;
        }

        private void RemoveBait()
        {
            Bait.Remove(1);
            if (IsLureRod && Bait.IsEmpty)
            {
                Line.SetLureTackle(false, 0f);
            }
        }

        /// <summary>
        /// The motion then its held end, seen from the front. True once the hold lasted HoldTicks.
        /// </summary>
        private bool StepEnd(string HoldMotion, int HoldTicks)
        {
            Camera.ShowFront(Player.Position, MathHelper.WrapAngle(Player.Facing - BattleCameraAngle));
            ++EndTicks;
            if (EndStep == EndSteps.Motion && EndTicks > 1 && Player.Motion.CheckMotionEnd())
            {
                Player.Motion.SetMotion(HoldMotion, ActionMotion.Restart);
                EndStep = EndSteps.Held;
                EndTicks = 0;
            }

            return EndStep == EndSteps.Held && EndTicks >= HoldTicks;
        }

        private void EndScene()
        {
            Line.Extend(LineEmpty);
            Line.StraightenLine();
            Line.IsHookShown = true;
            CaughtKind = null;
            EndCasting();
            Camera.RotateBack(MathHelper.WrapAngle(MathHelper.Pi + Player.Facing));
            Music.PlayMusic(MusicNumber, MusicCalm);
        }

        private void StepLost()
        {
            if (StepEnd(LostHoldMotion, LostHoldTicks) && Pad.IsActionPressed)
            {
                EndScene();
            }
        }

        /// <summary>
        /// InitSuccess: the fish goes to the bag, or to the aquarium when it is full, and the rod earns its points.
        /// </summary>
        private void StartCaught()
        {
            EndLine(CaughtMotion);
            if (!IsLureRod)
            {
                RemoveBait();
            }

            CaughtKind = DarkCloud2FishTable.GetKind(Fish.KindNumber);
            Line.IsHookShown = false;
            CaughtShown = CongratulationTicks;
            DarkCloud2Fish NewFish = new DarkCloud2Fish();
            NewFish.CreateCaught(CaughtKind, Fish.Size, Fish.Weight, FishingRandom);
            IsMenuAsked = Bag.StoreFish(CaughtKind.ItemNumber, NewFish);
            RodWeapon.SynthPoints = Math.Min(DarkCloud2FishingRod.PointLimit, RodWeapon.SynthPoints + Fish.Points);
            Bag.Fishing.GetRecord(CaughtKind.ItemNumber).Add(Fish.Size, Fish.Weight);
            Notice.OpenNotice(ActionCommandWindow.Fill(Messages.GetText(CaughtMessage), ItemTable.GetName(CaughtKind.ItemNumber), string.Empty,
                (int)Fish.Size, Fish.Points), NoticeAnchor);
            Sounds.Play(DarkCloud2FishingContent.FanfareSoundBank, 0);
            Mode = Modes.Caught;
        }

        /// <summary>
        /// SuccessLoop.
        /// </summary>
        private void StepCaught()
        {
            bool IsHeld = StepEnd(CaughtHoldMotion, CaughtHoldTicks);
            if (EndStep == EndSteps.Held && IsHeld && Pad.IsActionPressed)
            {
                Notice.Close();
                Sounds.Play(SystemBank, SystemMessageSound);
                EndStep = EndSteps.Done;
                NoteMessage = 0;
                if (StoryEvents.GetFlag(FirstCatchFlag) == 0)
                {
                    NoteMessage = PointsMessage;
                }

                if (IsDungeon && FloorTask.CheckFishingRecord((int)Fish.Size, Bag))
                {
                    NoteMessage = GoalMessage;
                    Sounds.Play(SystemBank, SystemMedalSound);
                }

                if (NoteMessage != 0)
                {
                    StoryEvents.SetFlag(FirstCatchFlag, 1);
                    Notice.OpenNotice(Messages.GetText(NoteMessage), NoticeAnchor);
                    EndStep = EndSteps.Note;
                }
            }
            else if (EndStep == EndSteps.Note && Pad.IsActionPressed)
            {
                Notice.Close();
                Sounds.Play(SystemBank, SystemMessageSound);
                EndStep = EndSteps.Done;
            }

            if (EndStep == EndSteps.Done)
            {
                EndScene();
            }
        }
    }
}
