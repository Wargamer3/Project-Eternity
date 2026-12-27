using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A Dark Cloud 2 monster on the floor (CActiveMonster): its .bsm's numbers, its model's motions and its .stb script, run by the monster
    /// functions of runscript_opcodes. ActionMonsters (CMonsterMan) thinks for it each tick: the script, the move (MoveUnit), its damage
    /// windows, the fades and its Step. A character may lift it (CatchHeld: it hangs from the hand and only runs its script and Step) and throw
    /// it (CatchThrown: it flies in a parabola, knocks out the monster it meets and asks for its landing). Drops and statuses are not ported.
    /// </summary>
    public class ActionMonster : IScriptFunctionHost
    {
        public const int StateNone = 0;
        public const int StateLive = 1;
        public const int StateDead = 3;

        /// <summary>
        /// ACTION_CATCH (catch_state): held up by a character, or flying after the throw. Lock-on passes over a held monster.
        /// </summary>
        public const int CatchNone = 0;
        public const int CatchHeld = 1;
        public const int CatchThrown = 2;

        public const int ViewInit = 0;
        public const int ViewOut = 1;
        public const int ViewIn = 2;
        public const int ViewFadeIn = 3;
        public const int ViewFadeOut = 4;

        /// <summary>
        /// MONSTER_ATTRIB: what _SET_ATTRIB turns on and off.
        /// </summary>
        public const int AttribNoLockOn = 0x1;
        public const int AttribNoDeadEffect = 0x2;
        public const int AttribSetVelocity = 0x4;
        public const int AttribNoMapHit = 0x8;
        public const int AttribNoBodyHit = 0x10;
        public const int AttribNoDamage = 0x20;
        public const int AttribQuickDead = 0x40;
        public const int AttribNoBlow = 0x80;
        public const int AttribAlwaysView = 0x200;

        /// <summary>
        /// _SET_INT_FLAG bits: no guard, and always dodge a murderous attack.
        /// </summary>
        public const int MaskNoGuard = 0x1;
        public const int MaskAlwaysEscape = 0x2;

        public const int ProgramRunning = -1;
        public const int ProgramInit = 100;
        public const int ProgramMain = 200;
        public const int ProgramStatus = 400;
        public const int ProgramDamage = 500;
        public const int ProgramKnock = 600;
        public const int ProgramGuard = 700;
        public const int ProgramEscape = 800;
        public const int ProgramMurderousEscape = 900;
        public const int ProgramDead = 1000;
        public const int ProgramCatch = 1100;
        public const int ProgramLand = 1200;
        public const int ProgramPiyori = 1400;

        /// <summary>
        /// A held monster hangs 2 below the frame it was caught with; a thrown one falls 0.6 a tick, walls keep it 5 + 2.5 times its width
        /// away, and it lands in dust (砂煙), or splashing four times (足水パシャ, within 20) on water and mud (foot sounds 11 and 18), with
        /// the battle bank's 30.
        /// </summary>
        private const float HeldDrop = -2f;
        private const float ThrownGravity = 0.6f;
        private const float CaughtRadiusBase = 5f;
        private const float CaughtRadiusScale = 2.5f;
        /// <summary>
        /// The rocket of _SHOT_ROCKET_LAUNCHER: its hit, and what the script may leave out.
        /// </summary>
        public const string RocketHitName = "ロボランチャ";
        private const float RocketRadius = 5f;
        private const float RocketAimDistance = 500f;
        private const float RocketLift = 0.1f;
        private const float MonsterRocketSpeed = 12f;
        private const int MonsterRocketHomingDelay = 6;
        private const int MonsterRocketHomingTime = 45;

        public const string LandDustEffectName = "砂煙";
        public const string LandSplashEffectName = "足水パシャ";
        private const int LandSplashCount = 4;
        private const float LandSplashSpread = 20f;
        private const int SoundLand = 30;
        private static readonly int[] ArraySplashGround = new int[] { 11, 18 };

        public const int VariableCount = 8;
        public const int SecondVariableCount = 32;
        public const int SharedVariableEnd = 0x88;

        /// <summary>
        /// MoveCheck's mask for monsters: a collision polygon whose ignore mask has bit 2 lets them through.
        /// </summary>
        public const int CollisionMode = 2;

        public const float DefaultClipDistance = 800f;
        public const int DeadAlphaFull = 128;
        private const int StatusExclamation = 1 << 5;

        /// <summary>
        /// The battle bank's sounds of a death (_SET_DEAD_START, _SET_DEAD_OFF) and the death clouds' numbers (_SET_DEAD_OFF): a cloud three body
        /// widths wide and twice the body high (60 at most) for 35 ticks, and one half its size.
        /// </summary>
        private const int SoundDeadStart = 1;
        private const int SoundDeadOff = 20;
        private const int SoundExperienceOrbs = 2;

        /// <summary>
        /// _SET_DEAD_START's drops: from the third pickup on (GetList(2)), seven tenths of the money in the large coin, five small ones, one roll
        /// in six for a drop item (the second under 20) and one in four for the third, thrown up at 4 (the third at 5).
        /// </summary>
        private const int DropStart = 2;
        private const float LargeCoinRate = 0.7f;
        private const int SmallCoinCount = 5;
        private const int DropItemRoll = 6;
        private const int SecondDropRoll = 20;
        private const int ThirdDropRoll = 4;
        private const float DropLift = 4f;
        private const float ThirdDropLift = 5f;

        /// <summary>
        /// The badge comes out from the pickup list's second place; the gate key is thrown 2 up from 20 above the monster.
        /// </summary>
        private const int BadgeStart = 1;
        private const float KeyLift = 20f;
        private const float KeyThrow = 2f;

        /// <summary>
        /// The share of the money the ally 17 adds.
        /// </summary>
        private const float AllyMoneyRate = 0.3f;
        private const float DeadRadiusRate = 3f;
        private const float DeadHeightRate = 2f;
        private const float DeadHeightLimit = 60f;
        private const float DeadSizeDivisor = 32f;
        private const int DeadDuration = 35;
        public const float StunTicksPiyori = 120f;

        private const float ClipDistanceScale = 20f;
        private const float DefaultArriveDistance = 20f;
        private const float Gravity = 0.6f;
        private const float MaximumFallSpeed = 3.5f;
        private const float LandBounce = -0.6f;
        private const float RotationStopAngle = 0.049087387f;
        private const float SearchAreaLift = 100f;
        private const float PointProbeLift = 1f;
        private const float PointProbeDepth = 300f;
        private const float HeightProbeLift = 5f;
        private const float HeightProbeDepth = 1000f;
        private const float ViewMargin = 30f;
        private const float ViewFadeStep = 0.05f;
        private const float CameraFadeStep = 1f / 12f;
        private const float CameraFadeWidths = 4f;
        private const int DeadFadeStep = 3;
        private const float ShakeSize = 2.5f;
        private const float GroundProbeLift = 10f;
        private const float GroundProbeDepth = 20f;
        private const float GroundMargin = 4f;

        /// <summary>
        /// CGiftMark::Step: the mark bobs 7.5 degrees a tick and goes after 240 ticks.
        /// </summary>
        public const int GiftMarkTicks = 240;
        private const float GiftMarkTurn = 7.5f;

        public readonly Monster Definition;
        public readonly int CharacterId;
        public readonly ActionMotion Motion;
        public readonly CharacterModel Model;
        private readonly ActionMonsters Manager;
        private readonly MonsterScriptMachine Machine;
        private readonly string[] ArrayObjectName;
        private readonly List<ActionDamage> ListDamage;
        private readonly Vector3[] ArrayEntryPosition;
        private readonly float[] ArrayEntrySize;

        /// <summary>
        /// The share it takes of each kind of attack now, the banks of its spare pictures (reserv_img) and the ones it wears by its model's
        /// materials, null for its own.
        /// </summary>
        public const int SparePictureCount = 2;
        public readonly int[] ArrayAttackKindRate;
        private readonly string[] ArraySparePictureBank;
        public Dictionary<int, Texture2D> DicSpareTexture;
        public string SpareBankPath;
        private readonly int[] ArrayVariable;
        private readonly int[] ArraySecondVariable;
        public readonly ActionPalette HitPalette;
        public readonly ActionPalette RagePalette;
        private readonly ActionSoundCues SoundCues;

        /// <summary>
        /// The weapon trails (sword_effect, as many as the table's sw_effect_num) and the motions that start them (_SW_EFFECT); their texture
        /// cell is the second row's first of sweff.
        /// </summary>
        public readonly List<SwordAfterEffect> ListTrail;
        private readonly List<ActionSwordCue> ListSwordCue;
        private const int TrailTextureV = 32;
        private const int TrailTextureWidth = 64;
        private const int TrailTextureHeight = 32;

        public Vector3 Position;
        public float Facing;

        /// <summary>
        /// _SET_ROT's turns about X and Z, for a monster that walks on a wall, and _SET_SCALE.
        /// </summary>
        private float RotationX;
        private float RotationZ;
        private Vector3 Scale;
        public Vector3 Velocity;

        /// <summary>
        /// The part of the map that follows the monster (_LINK_MAP_TO_OBJECT), such as the ship; or the piece of a part the monster rides on and turns
        /// (_LINK_OBJECT_TO_PIECE), such as a cannon of the ship.
        /// </summary>
        private GridRoomPart LinkedPart;
        private GridRoomPiece LinkedPiece;
        public Vector3 PlacePosition;
        private Vector3 FrontVector;
        private Vector3 NextPosition;
        private float MoveSpeed;
        private float ArriveDistance;
        private float NextRotation;
        private float RotationSpeed;
        private bool IsLanded;

        /// <summary>
        /// MoveUnit's height above the ground, looked for from 5 above the monster to 1000 below, 0 without ground.
        /// </summary>
        private float GroundHeight;

        /// <summary>
        /// _SET_MODEL_LIGHT_SWITCH turned the model's light off.
        /// </summary>
        public bool IsModelUnlit;
        public Vector3 ModelColor;

        public int State;
        public int Life;
        public int MaximumLife;
        public int Attack;
        public int Defense;
        public float Gekirin;

        /// <summary>
        /// life_gage: the gauge over the monster's head.
        /// </summary>
        public readonly ActionLifeGauge LifeGauge;
        private int GekirinTime;
        public int GuardRate;
        public int EscapeRate;
        public int MurderousEscapeRate;
        public int RequestedProgram;
        private int NowProgram;
        public int TargetNumber;

        /// <summary>
        /// With two players: the ticks before it may turn to the other one, and the character that lifts it.
        /// </summary>
        public int TargetKeepTicks;
        public ActionCharacter Holder;
        public float TargetDistance;
        public float CameraDistance;
        public float ClipDistance;
        public int Priority;
        public int CatchState;

        /// <summary>
        /// no_hit_time: ticks a dropped or thrown monster does not push the player; CatchWorld: the world of the frame holding it.
        /// </summary>
        public int NoHitTime;
        public Matrix CatchWorld;
        public int ViewState;
        public float ViewAlpha;
        public float CameraAlpha;
        public float Alpha;

        /// <summary>
        /// What Max's camera can take of the monster (MONSTER_SCOOP): the scoop's number, and the part of a motion it shows in, any time without one.
        /// </summary>
        private int ScoopNumber;
        private string ScoopMotionName;
        private float ScoopStart;
        private float ScoopEnd;
        private const int NoScoop = -1;
        private const int ScoopMotionArgumentCount = 4;

        /// <summary>
        /// SCENE_CHARA_EXCLAMATION: the red mark floats over the monster.
        /// </summary>
        public bool IsMarked;
        public int DeadAlpha;
        public int Attrib;
        public int MaskFlag;
        public int GuardFlag;
        public int NowStatus;
        public int AttackType;
        public int DamageTime;
        public int MutekiTime;
        public int Stagger;
        public int StaggerTime;
        public int PiyoriTime;
        private int PiyoriMark;
        public int NoDamageCount;

        /// <summary>
        /// last_hit_chara and last_hit_source: who dealt the killing hit and its kind (DamageSource), for the experience orbs.
        /// </summary>
        public int LastHitCharacter;
        public int LastHitSource;

        /// <summary>
        /// What the powers of the weapon that beat it change of its rewards: a share of its money added or taken away, and the rate of its ABS.
        /// </summary>
        public float AddedMoneyRate;
        public float AbsRate;

        /// <summary>
        /// The conditions hits leave on it.
        /// </summary>
        public readonly ActionMonsterStatus Status;

        /// <summary>
        /// drop_badge: the killing hit was fit to leave the monster's transformation badge.
        /// </summary>
        public bool IsBadgeDropped;

        /// <summary>
        /// gift_mark: the ticks the Gift Capsule's mark has floated above the monster (0 for none; it lasts 240) and its bob angle.
        /// </summary>
        public int GiftMarkTime;
        public float GiftMarkAngle;

        /// <summary>
        /// gate_key: the floor's gate key the monster carries (the first one placed), 0 for none, dropped once it has faded away.
        /// </summary>
        public int GateKey;

        /// <summary>
        /// locate_param: the parameter of the monster's FL pair (the line of the dungeon's talk file it says to Monica in its form), -1 for none.
        /// </summary>
        public int LocateParam;

        /// <summary>
        /// The monster's drop_item, emptied of its first two once an item was stolen from it.
        /// </summary>
        public readonly int[] ArrayDropItem;
        public Vector3 BlowVector;
        public float BlowSpeed;
        public float BlowDecel;
        public int BlowTime;
        public float BlowRate;
        public int ShakeTime;
        public float ShakeOffset;

        /// <summary>
        /// sound_info.se_positional: whether the motion's sounds are heard from where the monster stands (_MONS_VOL_CTRL).
        /// </summary>
        public bool IsSoundPositional;

        public Matrix World
        {
            get
            {
                Matrix Turn = Matrix.CreateScale(Scale) * Matrix.CreateRotationX(RotationX) * Matrix.CreateRotationY(Facing) * Matrix.CreateRotationZ(RotationZ);
                if (CatchState == CatchHeld)
                {
                    return Turn * Matrix.CreateTranslation(0f, HeldDrop, 0f) * CatchWorld;
                }

                return Turn * Matrix.CreateTranslation(Position + new Vector3(ShakeOffset, 0f, 0f));
            }
        }

        public float BodyWidth
        {
            get
            {
                return (int)Definition.BodyWidth;
            }
        }

        public float BodyHeight
        {
            get
            {
                return (int)Definition.BodyHeight;
            }
        }

        public float DrawAlpha
        {
            get
            {
                return Math.Min(1f, Alpha) * ViewAlpha * CameraAlpha;
            }
        }

        /// <summary>
        /// CMonsterMan::SetActiveMonster: the monster stands where it is placed with its table's numbers, runs program 100 and asks for 200.
        /// </summary>
        public ActionMonster(Monster Definition, MonsterScript Script, CharacterModel Model, ActionMonsters Manager, int CharacterId, Vector3 Position,
            float Facing)
        {
            this.Definition = Definition;
            this.Model = Model;
            this.Manager = Manager;
            this.CharacterId = CharacterId;
            this.Position = Position;
            this.Facing = Facing;
            RotationX = 0f;
            RotationZ = 0f;
            Scale = Vector3.One;

            Motion = new ActionMotion(Definition.ListMotion, Definition.ListMotionName);
            Machine = new MonsterScriptMachine(Script);
            ArrayObjectName = new string[ActionCharacter.ObjectCount];
            ListDamage = new List<ActionDamage>();
            ScoopNumber = NoScoop;
            ScoopMotionName = string.Empty;
            ArrayEntryPosition = new Vector3[Definition.ListEntryObject.Count];
            ArrayEntrySize = new float[Definition.ListEntryObject.Count];
            ArrayAttackKindRate = new int[Definition.ArrayAttackKindRate.Length];
            Array.Copy(Definition.ArrayAttackKindRate, ArrayAttackKindRate, ArrayAttackKindRate.Length);
            ArraySparePictureBank = new string[SparePictureCount];
            DicSpareTexture = null;
            SpareBankPath = string.Empty;
            ArrayVariable = new int[VariableCount];
            ArraySecondVariable = new int[SecondVariableCount];
            HitPalette = new ActionPalette();
            Status = new ActionMonsterStatus();
            RagePalette = new ActionPalette();
            SoundCues = new ActionSoundCues(Definition.ListSoundCue);
            IsSoundPositional = true;
            ArrayDropItem = new int[Monster.DropItemCount];
            for (int D = 0; D < ArrayDropItem.Length && D < Definition.ArrayDropItem.Length; ++D)
            {
                ArrayDropItem[D] = Definition.ArrayDropItem[D];
            }

            for (int E = 0; E < ArrayEntryPosition.Length; ++E)
            {
                ArrayEntryPosition[E] = Position;
                ArrayEntrySize[E] = Definition.ListEntryObject[E].Size;
            }

            ListSwordCue = new List<ActionSwordCue>();
            ListTrail = new List<SwordAfterEffect>();
            for (int S = 0; S < Definition.SwordEffectCount; ++S)
            {
                SwordAfterEffect NewTrail = new SwordAfterEffect();
                NewTrail.TextureU = 0;
                NewTrail.TextureV = TrailTextureV;
                NewTrail.TextureWidth = TrailTextureWidth;
                NewTrail.TextureHeight = TrailTextureHeight;
                ListTrail.Add(NewTrail);
            }

            Velocity = Vector3.Zero;
            PlacePosition = Position;
            FrontVector = new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing));
            NextPosition = Vector3.Zero;
            MoveSpeed = 0f;
            ArriveDistance = DefaultArriveDistance;
            NextRotation = 0f;
            RotationSpeed = 0f;
            IsLanded = false;
            GroundHeight = 0f;
            IsModelUnlit = false;
            ModelColor = new Vector3(CharacterModel.FullIntensity);

            State = StateLive;
            MaximumLife = Definition.MaximumHP;
            Life = MaximumLife;
            Attack = Definition.Attack;
            Defense = Definition.Defense;
            Gekirin = Definition.RageHits;
            if (Definition.IsBoss)
            {
                Gekirin = -1f;
            }

            GekirinTime = 0;
            LifeGauge = new ActionLifeGauge(Math.Max(0, (int)Gekirin));
            GuardRate = Definition.GuardRate;
            EscapeRate = Definition.EscapeRate;
            MurderousEscapeRate = Definition.MurderousEscapeRate;
            TargetNumber = ActionCollisionPrimitive.PlayerCharacterId;
            TargetKeepTicks = 0;
            Holder = null;
            TargetDistance = 0f;
            CameraDistance = 999999f;
            ClipDistance = DefaultClipDistance;
            Priority = -1;
            CatchState = CatchNone;
            NoHitTime = 0;
            CatchWorld = Matrix.Identity;
            ViewState = ViewInit;
            ViewAlpha = 0f;
            CameraAlpha = 1f;
            Alpha = 1f;
            IsMarked = false;
            DeadAlpha = 0;
            Attrib = 0;
            MaskFlag = 0;
            GuardFlag = 0;
            NowStatus = 0;
            AttackType = 0;
            DamageTime = 0;
            MutekiTime = 0;
            Stagger = 0;
            StaggerTime = 0;
            PiyoriTime = 0;
            PiyoriMark = 0;
            NoDamageCount = 0;
            LastHitCharacter = -1;
            LastHitSource = ActionHit.SourceNone;
            AddedMoneyRate = 0f;
            AbsRate = 1f;
            Status.Clear();
            IsBadgeDropped = false;
            GiftMarkTime = 0;
            GiftMarkAngle = 0f;
            GateKey = 0;
            LocateParam = -1;
            BlowVector = Vector3.Zero;
            BlowSpeed = 0f;
            BlowDecel = 0f;
            BlowTime = 0;
            BlowRate = 1f;
            ShakeTime = 0;
            ShakeOffset = 0f;

            RequestedProgram = ProgramInit;
            NowProgram = ProgramInit;
            RunScript();
            RequestedProgram = ProgramMain;
        }

        /// <summary>
        /// CMonsterMan::RunScript: a program asked for starts, else the running one goes on; one that ends asks for 200 again.
        /// </summary>
        public void RunScript()
        {
            if (RequestedProgram != ProgramRunning)
            {
                if (Machine.HasProgram(RequestedProgram))
                {
                    Machine.Run(RequestedProgram, this, null);
                    NowProgram = RequestedProgram;
                    RequestedProgram = ProgramRunning;
                }
            }
            else
            {
                Machine.Resume(this, null);
                if (Machine.IsEnd)
                {
                    RequestedProgram = ProgramMain;
                }
            }
        }

        /// <summary>
        /// CActiveMonster::CheckView: in sight while nearer its target than its clip distance and among the five nearest monsters; it fades
        /// out 30 past it.
        /// </summary>
        public int CheckView(int RankLimit)
        {
            int Rank = Priority;
            if (Rank < 0)
            {
                Rank = 99;
            }

            if ((Attrib & AttribAlwaysView) != 0)
            {
                ViewState = ViewIn;
                ViewAlpha = 1f;
                return ViewState;
            }

            if (ViewState == ViewInit)
            {
                ViewState = ViewOut;
                if (TargetDistance < ClipDistance)
                {
                    ViewState = ViewIn;
                }

                ViewAlpha = 1f;
                return ViewState;
            }

            if (ViewState == ViewIn && (!(TargetDistance <= ViewMargin + ClipDistance) || Rank >= RankLimit))
            {
                ViewState = ViewFadeOut;
            }

            if (ViewState == ViewOut && TargetDistance < ClipDistance && Rank < RankLimit)
            {
                ViewState = ViewFadeIn;
            }

            return ViewState;
        }

        /// <summary>
        /// CMonsterMan::MoveUnit: the push of the last Step plus the walk toward the next position, pushed off the others (CollisionCheck), moved
        /// against the floor with the monster's mask, gravity (a hard landing bounces), the stop on arrival and the turn toward the next rotation.
        /// </summary>
        public void MoveUnit(DungeonCollision Collision)
        {
            Vector3 Toward = NextPosition - Position;
            if (Toward.LengthSquared() > 0f)
            {
                Toward.Normalize();
            }

            Toward *= MoveSpeed;
            Vector3 Wanted = Velocity + Toward;
            if ((Attrib & AttribSetVelocity) != 0)
            {
                Wanted = Toward;
            }

            Vector3 Move = Wanted;
            if (State == StateLive && (Attrib & AttribNoBodyHit) == 0)
            {
                Move = Manager.CollisionCheck(this, Position, Wanted);
            }

            GroundHeight = 0f;
            Vector3 GroundPoint;
            CollisionTriangle GroundTriangle;
            if (Collision.GetSegmentHit(Position + new Vector3(0f, HeightProbeLift, 0f), Position - new Vector3(0f, HeightProbeDepth, 0f), CollisionMode, out GroundPoint,
                out GroundTriangle))
            {
                GroundHeight = Position.Y - GroundPoint.Y;
            }

            Vector3 NewPosition;
            if ((Attrib & AttribNoMapHit) == 0)
            {
                float Radius = BodyWidth;
                if (CatchState != CatchNone)
                {
                    Radius = CaughtRadiusBase + CaughtRadiusScale * Radius;
                }

                NewPosition = MoveCheck(Position, Move, Radius, BodyHeight, CollisionMode, Collision, out IsLanded);
            }
            else
            {
                NewPosition = Position + Move;
                IsLanded = false;
            }

            if ((Attrib & AttribSetVelocity) == 0)
            {
                if (IsLanded)
                {
                    if (CatchState == CatchThrown)
                    {
                        Land(NewPosition, Collision);
                    }

                    if (Move.Y < -Gravity)
                    {
                        Move.Y *= LandBounce;
                    }
                }
                else
                {
                    Move.Y -= Gravity;
                    if (Move.Y <= -MaximumFallSpeed)
                    {
                        Move.Y = -MaximumFallSpeed;
                    }
                }
            }

            if (MoveSpeed != 0f && Vector3.Distance(NextPosition, NewPosition) < ArriveDistance)
            {
                MoveSpeed = 0f;
            }

            if (RotationSpeed != 0f)
            {
                Facing = InterpolateAngle(Facing, NextRotation, RotationSpeed);
                if (Math.Abs(MathHelper.WrapAngle(NextRotation - Facing)) < RotationStopAngle)
                {
                    RotationSpeed = 0f;
                }
            }

            Position = NewPosition;
            Velocity = Move;
            MoveLinkedMap();
        }

        /// <summary>
        /// The end of MoveUnit: the ship goes with its monster, a cannon turns with its own and carries it.
        /// </summary>
        private void MoveLinkedMap()
        {
            Vector3 Rotation = new Vector3(RotationX, Facing, RotationZ);
            if (LinkedPiece != null)
            {
                Position = Vector3.Transform(LinkedPiece.Position, LinkedPiece.Part.GetWorld());
                LinkedPiece.Rotation = Rotation;
                Manager.Floor.PlaceRoomPiece(LinkedPiece);
            }

            if (LinkedPart != null)
            {
                LinkedPart.Position = Position;
                LinkedPart.Rotation = Rotation;
                Manager.Floor.PlaceRoomPart(LinkedPart);
            }
        }

        /// <summary>
        /// _GET_MAPOBJ_POS: where a frame of the piece the monster rides on stands.
        /// </summary>
        private bool GetPieceFramePosition(string FrameName, out Vector3 FramePosition)
        {
            FramePosition = Position;
            if (LinkedPiece == null)
            {
                return false;
            }

            Vector3 OwnPosition;
            PlacedPartModel PieceModel = Manager.Floor.GetFrameModel(LinkedPiece, FrameName, out OwnPosition);
            Matrix FrameWorld;
            if (PieceModel == null || !PieceModel.GetObjectWorld(FrameName, out FrameWorld))
            {
                return false;
            }

            FramePosition = FrameWorld.Translation;
            return true;
        }

        /// <summary>
        /// _SHOT_ROCKET_LAUNCHER(position, direction [, speed, homing delay, homing time, damage]): a rocket that homes on the player.
        /// </summary>
        private void ShootRocket(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            Vector3 Start = GetVector(Machine, A);
            Vector3 Direction = Vector3.Normalize(GetVector(Machine, A + 3));
            Vector3 Aim = Start + Direction * RocketAimDistance;
            Direction.Y += RocketLift;
            ActionGunShots.TrailShot Rocket = Manager.GunShots.GetRocket(Start, Aim, Direction);
            if (Rocket == null)
            {
                return;
            }

            Rocket.IsAimedAtPlayer = true;
            Rocket.AimedPlayerNumber = TargetNumber;
            Rocket.Speed = MonsterRocketSpeed;
            Rocket.HomingDelay = MonsterRocketHomingDelay;
            Rocket.HomingTime = MonsterRocketHomingTime;
            int Damage = Attack;
            if (ArgumentCount > 6)
            {
                Rocket.Speed = Machine.GetFloat(A + 6);
                Rocket.HomingDelay = Machine.GetInteger(A + 7);
                Rocket.HomingTime = Machine.GetInteger(A + 8);
                Damage = Machine.GetInteger(A + 9);
            }

            Rocket.Primitive = Manager.Primitives.Create(Definition.GetHit(RocketHitName), CharacterId);
            if (Rocket.Primitive != null)
            {
                Rocket.Primitive.SetCoord(Start, RocketRadius);
                Rocket.Primitive.Damage = Damage;
            }
        }

        /// <summary>
        /// CMonsterMan::MoveUnit's landing of a thrown monster: it asks for program 1200, in dust or in splashes by the ground's foot sound (the
        /// map's when the ground has none).
        /// </summary>
        private void Land(Vector3 GroundPoint, DungeonCollision Collision)
        {
            RequestedProgram = ProgramLand;
            int Ground = Collision.GetGroundFootSound(GroundPoint + new Vector3(0f, GroundProbeLift, 0f), 0f, CollisionMode);
            if (Ground == 0 && Manager.Player != null)
            {
                Ground = Manager.Player.DefaultFootSound;
            }

            bool IsSplash = Array.IndexOf(ArraySplashGround, Ground) >= 0;
            if (Manager.Effects != null && Manager.Player != null)
            {
                if (!IsSplash)
                {
                    ActionEffect Dust = Manager.Effects.Create(LandDustEffectName, Manager.Player.Character, -1, false);
                    if (Dust != null)
                    {
                        Dust.WorkVector1 = GroundPoint;
                    }
                }
                else
                {
                    for (int S = 0; S < LandSplashCount; ++S)
                    {
                        ActionEffect Splash = Manager.Effects.Create(LandSplashEffectName, Manager.Player.Character, -1, false);
                        if (Splash != null)
                        {
                            Splash.WorkVector1 = GroundPoint + new Vector3(LandSplashSpread * (2f * (float)Manager.MonsterRandom.NextDouble() - 1f), 0f,
                                LandSplashSpread * (2f * (float)Manager.MonsterRandom.NextDouble() - 1f));
                        }
                    }
                }
            }

            if (Manager.Sounds != null)
            {
                Manager.Sounds.Play(Manager.BattleSoundBank, SoundLand);
            }
        }

        /// <summary>
        /// MoveCheck: the step pushed out of the walls, then the ground under it looked for from 10 above the move down 20. The character lands
        /// when the ground is above where the move goes less 10 and a margin of 4 (none while rising), else it goes where the move goes.
        /// </summary>
        public static Vector3 MoveCheck(Vector3 Position, Vector3 Movement, float Radius, float Height, int Mode, DungeonCollision Collision, out bool IsLanded)
        {
            Vector3 NewPosition = Position + new Vector3(Movement.X, 0f, Movement.Z);
            NewPosition = Collision.PushOutOfWalls(NewPosition, Radius, Height, Mode);

            float ProbeTop = Position.Y + GroundProbeLift + Movement.Y;
            float Margin = GroundMargin;
            if (Movement.Y > 0.1f)
            {
                Margin = 0f;
            }

            float GroundHeight;
            IsLanded = false;
            if (Collision.GetGroundHeight(new Vector3(NewPosition.X, ProbeTop, NewPosition.Z), 0f, Mode, out GroundHeight)
                && GroundHeight >= ProbeTop - GroundProbeDepth && GroundHeight > ProbeTop + Movement.Y - GroundProbeLift - Margin)
            {
                IsLanded = true;
                NewPosition.Y = GroundHeight;
            }
            else
            {
                NewPosition.Y = Position.Y + Movement.Y;
            }

            return NewPosition;
        }

        /// <summary>
        /// mgAngleInterpolate's step mode: toward the target the short way by Speed a tick, onto it once within Speed.
        /// </summary>
        private static float InterpolateAngle(float Angle, float Target, float Speed)
        {
            float Difference = MathHelper.WrapAngle(Target - Angle);
            if (Math.Abs(Difference) <= Speed)
            {
                return MathHelper.WrapAngle(Target);
            }

            if (Difference > 0f)
            {
                return MathHelper.WrapAngle(Angle + Speed);
            }

            return MathHelper.WrapAngle(Angle - Speed);
        }

        /// <summary>
        /// The damage windows of ThinkHost: a hit opens while the motion's frame is inside its window, with the monster's attack, and is
        /// deleted outside it.
        /// </summary>
        public void UpdateDamageWindows(ActionCollisionPrimitives Primitives)
        {
            foreach (ActionDamage ActiveDamage in ListDamage)
            {
                if (ActiveDamage.Primitive == null)
                {
                    if (!(Motion.Frame < ActiveDamage.StartFrame) && Motion.Frame < ActiveDamage.EndFrame)
                    {
                        ActionHit Hit = Definition.GetHit(ActiveDamage.HitName);
                        if (Hit == null)
                        {
                            continue;
                        }

                        ActiveDamage.Primitive = Primitives.Create(Hit, CharacterId);
                        if (ActiveDamage.Primitive != null)
                        {
                            ActiveDamage.Primitive.SetFrameCoord(GetEntryPosition(ActiveDamage.FrameA), ActiveDamage.Radius);
                            ActiveDamage.Primitive.Damage = Attack;
                        }
                    }
                }
                else if (Motion.Frame < ActiveDamage.StartFrame || !(Motion.Frame <= ActiveDamage.EndFrame))
                {
                    Primitives.Delete(ActiveDamage.Primitive);
                    ActiveDamage.Primitive = null;
                }
            }
        }

        /// <summary>
        /// The frame half of CColPrimMan::Step for the monster's open hits: where their frames stand after this tick's Step.
        /// </summary>
        public void UpdateDamagePositions()
        {
            foreach (ActionDamage ActiveDamage in ListDamage)
            {
                if (ActiveDamage.Primitive != null)
                {
                    Vector3 PositionA = GetEntryPosition(ActiveDamage.FrameA);
                    Vector3 PositionB = PositionA;
                    if (ActiveDamage.FrameB != null)
                    {
                        PositionB = GetEntryPosition(ActiveDamage.FrameB);
                    }

                    ActiveDamage.Primitive.SetFramePositions(PositionA, PositionB);
                }
            }
        }

        public void DeleteDamage(ActionCollisionPrimitives Primitives)
        {
            foreach (ActionDamage ActiveDamage in ListDamage)
            {
                Primitives.Delete(ActiveDamage.Primitive);
                ActiveDamage.Primitive = null;
            }
        }

        /// <summary>
        /// The ends of ThinkHost: the death fade (3 of 128 a tick; the monster is gone at 0), the stun mark and the rage running out, the fade
        /// near the camera and the fades in and out of sight.
        /// </summary>
        public void StepFades()
        {
            if (State == StateDead && DeadAlpha > 0)
            {
                DeadAlpha -= DeadFadeStep;
                Alpha = (float)DeadAlpha / DeadAlphaFull;
                DamageTime = 0;
                if ((Attrib & AttribQuickDead) != 0)
                {
                    Alpha = 0f;
                    DeadAlpha = 0;
                }

                if (DeadAlpha <= 0)
                {
                    DeadAlpha = 0;
                    State = StateNone;
                    Manager.CountKill(Definition.Number);
                    DropGateKey();
                }
            }

            if (PiyoriMark > 0)
            {
                --PiyoriMark;
                if (PiyoriMark <= 0)
                {
                    PiyoriTime = 0;
                }
            }

            if (GekirinTime > 0)
            {
                --GekirinTime;
                if (GekirinTime <= 0)
                {
                    Gekirin = Definition.RageHits;
                    LifeGauge.ResetRage(Definition.RageHits);
                    RagePalette.Stop();
                    if (!Definition.IsBoss)
                    {
                        Attack = Definition.Attack;
                    }
                }
            }

            if (CameraDistance < CameraFadeWidths * BodyWidth)
            {
                if (!(CameraAlpha <= 0f))
                {
                    CameraAlpha -= CameraFadeStep;
                    if (CameraAlpha <= 0f)
                    {
                        CameraAlpha = 0f;
                    }
                }
            }
            else if (CameraAlpha < 1f)
            {
                CameraAlpha += CameraFadeStep;
                if (!(CameraAlpha < 1f))
                {
                    CameraAlpha = 1f;
                }
            }

            if (ViewState == ViewFadeOut)
            {
                ViewAlpha -= ViewFadeStep;
                if (ViewAlpha <= 0f)
                {
                    ViewAlpha = 0f;
                    ViewState = ViewOut;
                }
            }

            if (ViewState == ViewFadeIn)
            {
                ViewAlpha += ViewFadeStep;
                if (!(ViewAlpha < 1f))
                {
                    ViewAlpha = 1f;
                    ViewState = ViewIn;
                }
            }
        }

        /// <summary>
        /// The gekirin count of CMonsterMan::CheckDamage: a hit that hurts takes 1 / hit count off; at 0 the monster rages for 900 ticks,
        /// flashing, with 1.3 times its attack unless it is a boss.
        /// </summary>
        public void CountRage(int HitCount)
        {
            if (Gekirin <= 0f)
            {
                return;
            }

            Gekirin -= 1f / HitCount;
            if (Gekirin <= 0f)
            {
                Gekirin = 0f;
                GekirinTime = 900;
                RagePalette.Set(0xC8, 0xC8, 0x80, 1, 0x1E, ActionPalette.RepeatForever);
                if (!Definition.IsBoss)
                {
                    Attack = (int)(1.3f * Definition.Attack);
                }
            }
        }

        private void PlayBattleSound(int SoundNumber)
        {
            if (Manager.Sounds != null)
            {
                Manager.Sounds.Play(Manager.BattleSoundBank, SoundNumber);
            }
        }

        /// <summary>
        /// CMonsterMan::Step once a monster has faded away: the gate key it carried, thrown up from 20 above its first entry object.
        /// </summary>
        private void DropGateKey()
        {
            if (GateKey <= 0)
            {
                return;
            }

            ActionPullItem Key = Manager.PullItems.SetItem(0, GetFirstEntryPosition() + new Vector3(0f, KeyLift, 0f), new Vector3(0f, KeyThrow, 0f),
                ActionPullItem.Kinds.GateKey);
            if (Key != null)
            {
                Key.ItemNumber = GateKey;
            }

            GateKey = 0;
        }

        /// <summary>
        /// _SET_DEAD_START's drops at the first entry object: the money (30% more with the ally 17, then what the powers of the weapon change),
        /// seven tenths of it in a large coin (with what five coins cannot share) thrown straight up, the rest in five coins
        /// scattered; the transformation badge the killing hit freed; one roll in six the first drop item (the second when the roll is under 20
        /// and there is one, or when there is no first); one in four the third, every time with the ally 2.
        /// </summary>
        private void SetDeadDrops()
        {
            ActionPullItems PullItems = Manager.PullItems;
            Vector3 DropPosition = GetFirstEntryPosition();
            float MoneyRate = 1f;
            if (Manager.Bag != null && Manager.Bag.AllyNumber == PartyBag.AllyMoney)
            {
                MoneyRate += AllyMoneyRate;
            }

            MoneyRate += AddedMoneyRate;
            int Total = (int)(Definition.Money * MoneyRate);
            int LargeCoin = (int)(LargeCoinRate * Total);
            LargeCoin += (Total - LargeCoin) % SmallCoinCount;
            if (LargeCoin > 0)
            {
                ActionPullItem LargeItem = PullItems.SetItem(DropStart, DropPosition, new Vector3(0f, DropLift, 0f), ActionPullItem.Kinds.MoneyLarge);
                if (LargeItem != null)
                {
                    LargeItem.ItemNumber = LargeCoin;
                }
            }

            for (int C = 0; C < SmallCoinCount; ++C)
            {
                ActionPullItem Coin = PullItems.SetItem(DropStart, DropPosition, PullItems.GetScatterVelocity(), ActionPullItem.Kinds.Money);
                if (Coin != null)
                {
                    Coin.ItemNumber = (Total - LargeCoin) / SmallCoinCount;
                }
            }

            if (IsBadgeDropped)
            {
                Vector3 BadgeVelocity = new Vector3(PullItems.GetRandom(0.5f) - 0.25f, DropLift, 0f);
                BadgeVelocity.Z = PullItems.GetRandom(0.5f) - 0.25f;
                ActionPullItem Badge = PullItems.SetItem(BadgeStart, DropPosition, BadgeVelocity, ActionPullItem.Kinds.Badge);
                if (Badge != null)
                {
                    Badge.ItemNumber = Definition.BadgeNumber;
                }
            }

            int Roll = PullItems.GetRandomInteger(100);
            if (Roll % DropItemRoll == 0 && (ArrayDropItem[0] > 0 || ArrayDropItem[1] > 0))
            {
                int DropIndex = 0;
                if (Roll < SecondDropRoll && ArrayDropItem[1] > 0)
                {
                    DropIndex = 1;
                }

                if (ArrayDropItem[0] <= 0)
                {
                    DropIndex = 1;
                }

                Vector3 ItemVelocity = new Vector3(PullItems.GetRandom(0.5f) - 0.25f, DropLift, 0f);
                ItemVelocity.Z = PullItems.GetRandom(0.5f) - 0.25f;
                ActionPullItem DroppedItem = PullItems.SetItem(DropStart, DropPosition, ItemVelocity, ActionPullItem.Kinds.Item);
                if (DroppedItem != null)
                {
                    DroppedItem.ItemNumber = ArrayDropItem[DropIndex];
                }
            }

            bool IsThirdDropped = PullItems.GetRandomInteger(100) % ThirdDropRoll == 0;
            if (Manager.Bag != null && Manager.Bag.AllyNumber == PartyBag.AllyThirdDrop)
            {
                IsThirdDropped = true;
            }

            if (IsThirdDropped && ArrayDropItem[2] > 0)
            {
                Vector3 ItemVelocity = new Vector3(PullItems.GetRandom(1f) - 0.5f, ThirdDropLift, 0f);
                ItemVelocity.Z = PullItems.GetRandom(1f) - 0.5f;
                ActionPullItem DroppedItem = PullItems.SetItem(DropStart, DropPosition, ItemVelocity, ActionPullItem.Kinds.Item2);
                if (DroppedItem != null)
                {
                    DroppedItem.ItemNumber = ArrayDropItem[2];
                }
            }
        }

        /// <summary>
        /// _SET_DEAD_OFF's orbs: the monster's reward_exp (its ABS) shared between 6 orbs under 6, 8 from 6, 10 from 50, 12 from 200 and 16 from
        /// 500, scattered like the coins, each knowing who dealt the killing hit and how. Returns how many were thrown.
        /// </summary>
        private int SetExperienceOrbs()
        {
            int Experience = (int)(Definition.Abs * AbsRate);

            int OrbCount = 0;
            if (Experience > 0 && Experience < 6)
            {
                OrbCount = 6;
            }

            if (Experience >= 6)
            {
                OrbCount = 8;
            }

            if (Experience >= 50)
            {
                OrbCount = 10;
            }

            if (Experience >= 200)
            {
                OrbCount = 12;
            }

            if (Experience >= 500)
            {
                OrbCount = 16;
            }

            if (OrbCount == 0)
            {
                return 0;
            }

            ActionPullItems PullItems = Manager.PullItems;
            Vector3 DropPosition = GetFirstEntryPosition();
            float Growth = Experience / (float)OrbCount;
            for (int O = 0; O < OrbCount; ++O)
            {
                ActionPullItem Orb = PullItems.SetItem(DropStart, DropPosition, PullItems.GetScatterVelocity(), ActionPullItem.Kinds.WeaponExp);
                if (Orb != null)
                {
                    Orb.Exp = Growth;
                    Orb.ExpOwner = LastHitCharacter;
                    Orb.ItemNumber = LastHitSource;
                }
            }

            return OrbCount;
        }

        /// <summary>
        /// _SET_DEAD_OFF's two death clouds at the monster's first entry object, unless its attributes say it leaves none.
        /// </summary>
        private void SetDeadEffects()
        {
            if (Manager.BattleEffects == null || (Attrib & AttribNoDeadEffect) != 0)
            {
                return;
            }

            float Radius = DeadRadiusRate * BodyWidth;
            float Height = Math.Min(DeadHeightRate * BodyHeight, DeadHeightLimit);
            float Size = Height / DeadSizeDivisor;
            Vector3 DeadPosition = GetTargetPosition();
            Manager.BattleEffects.SetDead(DeadPosition, Radius, Height, Size, DeadDuration);
            Manager.BattleEffects.SetDead(DeadPosition, 0.5f * Radius, 0.5f * Height, Size, DeadDuration);
        }

        public void ResetPiyori()
        {
            PiyoriMark = 0;
        }

        /// <summary>
        /// CheckStatusAttr: a tick of its conditions; the poison's bite shows over it.
        /// </summary>
        public void StepStatus()
        {
            int NewLife = Status.Step(Life, MaximumLife, HitPalette);
            if (NewLife < Life && Manager.DamageScores != null)
            {
                Manager.DamageScores.SetMonsterDamage(GetFirstEntryPosition() + new Vector3(0f, BodyHeight, 0f), Life - NewLife);
            }

            Life = NewLife;
        }

        /// <summary>
        /// CActiveMonster::Step: StepParam, then the motion on the KEY's own step, posed, and where its entry objects now stand.
        /// </summary>
        public void Step(Random MonsterRandom)
        {
            StepParam(MonsterRandom);
            Motion.SetDefaultStep();
            if (Status.IsSlow)
            {
                Motion.StepRate *= ActionMonsterStatus.SlowRate;
            }

            SoundCues.Step(Motion, IsSoundPositional, GetTargetPosition(), Manager.Sounds, Definition.SoundBank, string.Empty, Manager.BaseSoundBank, -1);
            Motion.NormalDrive();
            Motion.Pose(Model);

            Matrix CurrentWorld = World;
            for (int E = 0; E < ArrayEntryPosition.Length; ++E)
            {
                string FrameName = Definition.ListEntryObject[E].FrameName;
                if (Model.HasNode(FrameName))
                {
                    ArrayEntryPosition[E] = (Model.GetNodeMatrix(FrameName) * CurrentWorld).Translation;
                }
                else
                {
                    ArrayEntryPosition[E] = Position;
                }
            }

            StepTrails();
        }

        /// <summary>
        /// CActionChara::StepEffect then CCharacter2::StepEffect: a cue whose motion plays with its frame ratio in its window starts its trail
        /// between its frames and waits 5 ticks; every trail then lays where its frames stand and fades.
        /// </summary>
        private void StepTrails()
        {
            foreach (ActionSwordCue ActiveCue in ListSwordCue)
            {
                if (ActiveCue.Wait > 0)
                {
                    --ActiveCue.Wait;
                }
                else if (Motion.NowMotionName == ActiveCue.MotionName && !(Motion.FrameRatio < ActiveCue.Start) && Motion.FrameRatio < ActiveCue.End
                    && Model.HasNode(ActiveCue.Frame0) && Model.HasNode(ActiveCue.Frame1))
                {
                    ListTrail[ActiveCue.SwordNumber].Start(ActiveCue.Frame0, ActiveCue.Frame1, ActiveCue.Length, ActiveCue.FadeTicks, ActiveCue.HoldTicks);
                    ActiveCue.Wait = ActionCharacter.SwordCueWait;
                }
            }

            foreach (SwordAfterEffect ActiveTrail in ListTrail)
            {
                if (ActiveTrail.IsActive)
                {
                    ActiveTrail.Step(GetFramePosition(ActiveTrail.Frame0), GetFramePosition(ActiveTrail.Frame1));
                }
            }
        }

        /// <summary>
        /// _SW_EFFECT(trail, motion, start, end, frame 0, frame 1, length, hold, fade): a cue for one of the trails the monster has (sw_effect_num).
        /// </summary>
        private void AddSwordCue(MonsterScriptMachine Machine, int A)
        {
            int SwordNumber = Machine.GetInteger(A);
            if (SwordNumber < 0 || SwordNumber >= ListTrail.Count || ListSwordCue.Count >= ActionCharacter.SwordCueCount)
            {
                return;
            }

            ListSwordCue.Add(new ActionSwordCue(SwordNumber, Machine.GetString(A + 1), Machine.GetFloat(A + 2), Machine.GetFloat(A + 3),
                Machine.GetString(A + 4), Machine.GetString(A + 5), Machine.GetInteger(A + 6), Machine.GetInteger(A + 7), Machine.GetInteger(A + 8)));
        }

        /// <summary>
        /// CActionChara::StepParam for a monster: the move starts each tick from nothing sideways and gains the knock-back, slowing by its
        /// decay until its time runs out; then the timers count down, the shake jitters and the flashes step.
        /// </summary>
        private void StepParam(Random MonsterRandom)
        {
            Velocity.X = 0f;
            Velocity.Z = 0f;
            FrontVector = new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing));

            if (!(BlowSpeed <= 0f) && BlowTime != 0)
            {
                Velocity += BlowVector * BlowSpeed;
                if (BlowTime > 0)
                {
                    if (!(BlowSpeed <= 0f))
                    {
                        BlowSpeed -= BlowDecel;
                    }

                    --BlowTime;
                    if (BlowTime <= 0)
                    {
                        BlowSpeed = 0f;
                    }
                }
            }

            if (CatchState == CatchThrown)
            {
                Velocity = BlowVector;
                BlowVector.Y -= ThrownGravity;
            }

            if (StaggerTime > 0)
            {
                --StaggerTime;
                if (StaggerTime <= 0 && Stagger > 0)
                {
                    Stagger = 0;
                }
            }

            if (DamageTime > 0)
            {
                --DamageTime;
            }

            if (GiftMarkTime > 0)
            {
                GiftMarkAngle += MathHelper.ToRadians(GiftMarkTurn);
                if (GiftMarkAngle > MathHelper.Pi)
                {
                    GiftMarkAngle -= MathHelper.Pi;
                }

                ++GiftMarkTime;
                if (GiftMarkTime > GiftMarkTicks)
                {
                    GiftMarkTime = 0;
                }
            }

            if (MutekiTime > 0)
            {
                --MutekiTime;
            }

            if (NoHitTime > 0)
            {
                --NoHitTime;
            }

            ShakeOffset = 0f;
            if (ShakeTime > 0)
            {
                ShakeOffset = ShakeSize * (float)MonsterRandom.NextDouble();
                --ShakeTime;
            }

            HitPalette.Step();
            RagePalette.Step();
        }

        public Vector3 GetAmbient(Vector3 Ambient)
        {
            if (HitPalette.IsActive)
            {
                return HitPalette.GetAmbient(Ambient);
            }

            return RagePalette.GetAmbient(Ambient);
        }

        /// <summary>
        /// CCharacter2::GetEntryObjectPos(group, nth): where the nth entry object of a group stood after the last Step, or false.
        /// </summary>
        public bool GetEntryObjectPosition(int Group, int Nth, out Vector3 EntryPosition, out float Size)
        {
            int Count = 0;
            for (int E = 0; E < Definition.ListEntryObject.Count; ++E)
            {
                if (Definition.ListEntryObject[E].Group != Group)
                {
                    continue;
                }

                if (Count == Nth)
                {
                    EntryPosition = ArrayEntryPosition[E];
                    Size = ArrayEntrySize[E];
                    return true;
                }

                ++Count;
            }

            EntryPosition = Position;
            Size = 0f;
            return false;
        }

        /// <summary>
        /// The hit spheres (group 2) that CColPrim::IsHit tests.
        /// </summary>
        public void GetHitSpheres(List<Vector3> ListSpherePosition, List<float> ListSphereSize)
        {
            ListSpherePosition.Clear();
            ListSphereSize.Clear();
            for (int E = 0; E < Definition.ListEntryObject.Count; ++E)
            {
                if (Definition.ListEntryObject[E].Group == ActionEntryObject.GroupHit)
                {
                    ListSpherePosition.Add(ArrayEntryPosition[E]);
                    ListSphereSize.Add(ArrayEntrySize[E]);
                }
            }
        }

        /// <summary>
        /// CCharacter2::GetEntryObjectPos(0): the first frame the script named (the first entry object), else the monster's position.
        /// </summary>
        public Vector3 GetFirstEntryPosition()
        {
            if (ArrayEntryPosition.Length == 0)
            {
                return Position;
            }

            return ArrayEntryPosition[0];
        }

        /// <summary>
        /// The target entry (group 0) that lock-on and the player's turn look at.
        /// </summary>
        public int GetScoop()
        {
            if (ScoopMotionName != string.Empty && (Motion.NowMotionName != ScoopMotionName || Motion.FrameRatio < ScoopStart || Motion.FrameRatio >= ScoopEnd))
            {
                return NoScoop;
            }

            return ScoopNumber;
        }

        public Vector3 GetTargetPosition()
        {
            Vector3 TargetPosition;
            float Size;
            GetEntryObjectPosition(ActionEntryObject.GroupTarget, 0, out TargetPosition, out Size);
            return TargetPosition;
        }

        private Vector3 GetEntryPosition(string FrameName)
        {
            for (int E = 0; E < Definition.ListEntryObject.Count; ++E)
            {
                if (Definition.ListEntryObject[E].FrameName == FrameName)
                {
                    return ArrayEntryPosition[E];
                }
            }

            return GetFramePosition(FrameName);
        }

        /// <summary>
        /// A frame's world position for the monster's current pose (the model is shared, so it is posed again first).
        /// </summary>
        public Vector3 GetFramePosition(string FrameName)
        {
            if (FrameName == null || !Model.HasNode(FrameName))
            {
                return Position;
            }

            return GetFrameWorld(FrameName).Translation;
        }

        /// <summary>
        /// The world of a frame the model has, for the current pose.
        /// </summary>
        public Matrix GetFrameWorld(string FrameName)
        {
            Motion.Pose(Model);
            return Model.GetNodeMatrix(FrameName) * World;
        }

        /// <summary>
        /// The monster script functions (runscript_opcodes.cpp's ext_func_info), by number. Results go back through the arguments that are
        /// references.
        /// </summary>
        public void CallScriptFunction(MonsterScriptMachine Machine, int Function, int FirstArgument, int ArgumentCount, MonsterScriptContext Context)
        {
            int A = FirstArgument;
            ActionCharacter Target = Manager.GetTarget(TargetNumber);

            switch (Function)
            {
                case 0: // _NORMAL_VECTOR
                    SetVector(Machine, A, GetReferencedVector(Machine, A), true);
                    break;

                case 1: // _COPY_VECTOR
                    SetVector(Machine, A, GetVector(Machine, A + 3), false);
                    break;

                case 2: // _ADD_VECTOR
                    SetVector(Machine, A, GetReferencedVector(Machine, A) + GetVector(Machine, A + 3), false);
                    break;

                case 3: // _SUB_VECTOR
                    SetVector(Machine, A, GetReferencedVector(Machine, A) - GetVector(Machine, A + 3), false);
                    break;

                case 4: // _SCALE_VECTOR
                    SetVector(Machine, A, GetReferencedVector(Machine, A) * Machine.GetFloat(A + 3), false);
                    break;

                case 7: // _ANGLE_LIMIT
                    Machine.SetFloat(A, MathHelper.WrapAngle(Machine.GetReferencedFloat(A)));
                    break;

                case 9: // _ATAN2F
                    Machine.SetFloat(A + 2, (float)Math.Atan2(Machine.GetFloat(A), Machine.GetFloat(A + 1)));
                    break;

                case 11: // _GET_DIST_VECTOR
                    Machine.SetFloat(A + 3, GetVector(Machine, A).Length());
                    break;

                case 12: // _GET_DIST_VECTOR2
                    Machine.SetFloat(A + 6, Vector3.Distance(GetVector(Machine, A), GetVector(Machine, A + 3)));
                    break;

                case 20: // Not one of the game's functions either: a call the butterflies' scripts kept
                    break;

                case 21: // _MY_SE_PLAY: heard from where the monster stands
                    if (Manager.Sounds != null)
                    {
                        Manager.Sounds.Play(Definition.SoundBank, Machine.GetInteger(A), Position);
                    }

                    break;

                case 22: // _MY_SE_STOP
                    if (Manager.Sounds != null)
                    {
                        Manager.Sounds.Stop(Definition.SoundBank, Machine.GetInteger(A));
                    }

                    break;

                case 23: // _MONS_SE_PLAY: a monster's sound, at full volume
                    ActionMonster PlayMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (ArgumentCount == 2 && PlayMonster != null && Manager.Sounds != null)
                    {
                        Manager.Sounds.Play(PlayMonster.Definition.SoundBank, Machine.GetInteger(A + 1));
                    }

                    break;

                case 24: // _MONS_SE_STOP
                    ActionMonster StopMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (ArgumentCount == 2 && StopMonster != null && Manager.Sounds != null)
                    {
                        Manager.Sounds.Stop(StopMonster.Definition.SoundBank, Machine.GetInteger(A + 1));
                    }

                    break;

                case 25: // _SET_CAMERA_NEXT_REF: the script leads the camera until _SET_CAMERA_FOLLOW
                    Manager.IsCameraLed = true;
                    Manager.LedCameraTarget = GetVector(Machine, A);
                    break;

                case 26: // _SET_CAMERA_FOLLOW: back behind the player's character, or left where it is
                    Manager.IsCameraLed = Machine.GetInteger(A) == 0;
                    break;

                case 27: // _SET_CAMERA_NEXT_POS
                    Manager.IsCameraLed = true;
                    Manager.LedCameraPosition = GetVector(Machine, A);
                    break;

                case 28: // _SET_CAMERA_MODE: the battle area's, until the next floor
                    Manager.CameraMode = Machine.GetInteger(A);
                    break;

                case 33: // _RESET_CAMERA_CTRL_PARAM
                    Manager.IsCameraResetAsked = true;
                    break;

                case 30: // _CAMERA_QUAKE(power, ticks)
                    Manager.Quake.Start(Machine.GetFloat(A), Machine.GetInteger(A + 1));
                    break;

                case 65: // _MONS_SE_LOOP: the loop keeps playing for the ticks asked for each time it is asked again (SeLoopPlayStop)
                    ActionMonster LoopMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (ArgumentCount == 3 && LoopMonster != null && Manager.Sounds != null)
                    {
                        Manager.Sounds.KeepLoop(LoopMonster.Definition.SoundBank, Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), ActionSounds.LoopVoice);
                    }

                    break;

                case 66: // _MONS_VOL_CTRL
                    if (ArgumentCount == 1)
                    {
                        IsSoundPositional = Machine.GetInteger(A) == 1;
                    }

                    break;

                case 192: // _ESM_FINISH: the effect in that slot starts its program 300
                    Manager.Effects.SetProgram(CharacterId, Machine.GetInteger(A), ActionEffect.ProgramFinish);
                    break;

                case 193: // _ESM_DELETE
                    Manager.Effects.DeleteSlot(CharacterId, Machine.GetInteger(A));
                    break;

                case 194: // _ESM_SET_VECT1(slot, x, y, z): -1 is the last effect started
                    Manager.Effects.SetWorkVector1(CharacterId, Machine.GetInteger(A), GetVector(Machine, A + 1));
                    break;

                case 196: // _ESM_SET_VECT2
                    if (ArgumentCount == 4)
                    {
                        Manager.Effects.SetWorkVector2(CharacterId, Machine.GetInteger(A), GetVector(Machine, A + 1));
                    }

                    break;

                case 198: // _ESM_SET_TARGET_ID
                    Manager.Effects.SetTargetId(CharacterId, Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    break;

                case 200: // _ESM_SET_USER_ID
                    Manager.Effects.SetUserId(CharacterId, Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    break;

                case 202: // _ESM_SET_VALUE(slot, index, value): an integer, or a float kept as its bits
                    SetEffectValue(Machine, A);
                    break;

                case 205: // _ESM_ADD_TEXB: textures are loaded with the models

                case 35: // _GET_RND
                    Machine.SetInteger(A + 1, (int)(Machine.GetInteger(A) * Manager.MonsterRandom.NextDouble()));
                    break;

                case 36: // _GET_RNDF
                    Machine.SetFloat(A + 1, (int)(Machine.GetFloat(A) * Manager.MonsterRandom.NextDouble()));
                    break;

                case 37: // _V_PUSH
                    PushVariable(Machine, A);
                    break;

                case 38: // _V_POP
                    PopVariable(Machine, A);
                    break;

                case 42: // _GET_USERID
                    Machine.SetInteger(A, CharacterId);
                    break;

                case 44: // _RESET_TIMER
                    Manager.BattleTimer = 0;
                    break;

                case 45: // _GET_TIMER
                    Machine.SetInteger(A, Manager.BattleTimer);
                    break;

                case 53: // _GET_BIT_FLAG
                    int BitFlag = 0;
                    if (Manager.ListBitFlag.Contains(Machine.GetInteger(A)))
                    {
                        BitFlag = 1;
                    }

                    Machine.SetInteger(A + 1, BitFlag);
                    break;

                case 54: // _SET_BIT_FLAG
                    Manager.ListBitFlag.Remove(Machine.GetInteger(A));
                    if (Machine.GetInteger(A + 1) != 0)
                    {
                        Manager.ListBitFlag.Add(Machine.GetInteger(A));
                    }

                    break;

                case 39: // _GET_MONSTER_NUM
                    Machine.SetInteger(A, Manager.ActiveCount);
                    break;

                case 46: // _CREATE_MONSTER(monster[, position[, rotation]])
                    CreateMonster(Machine, A, ArgumentCount);
                    break;

                case 40: // _GET_MONSTER_INDEX
                    Machine.SetInteger(A, Definition.Number);
                    break;

                case 43: // _GET_USER_MONS_ID: Monica's form's user_mons_id when it is this monster's, else -1
                    int UserMonsterId = -1;
                    if (Target != null && Target.FormBadge != null && Target.FormUserMonsterId == Definition.BadgeNumber)
                    {
                        UserMonsterId = Definition.BadgeNumber;
                    }

                    Machine.SetInteger(A, UserMonsterId);
                    break;

                case 47: // _RUN_EVENT_SCRIPT(program): the event starts once the character can take part (IsEventRun)
                    Manager.RequestedEvent = Machine.GetInteger(A);
                    break;

                case 63: // _SET_MAPOBJ_SHOW(part[, piece], shown)
                    if (ArgumentCount == 2)
                    {
                        Manager.Floor.ShowRoomPart(Machine.GetString(A), Machine.GetInteger(A + 1) != 0);
                    }
                    else
                    {
                        Manager.Floor.ShowRoomPiece(Machine.GetString(A), Machine.GetString(A + 1), Machine.GetInteger(A + 2) != 0);
                    }

                    break;

                case 14: // _GET_ANGLE_INNER(angle, other angle, &cosine): 1 when both face the same way
                    Machine.SetFloat(A + 2, (float)Math.Cos(Machine.GetFloat(A) - Machine.GetFloat(A + 1)));
                    break;

                case 50: // _GET_MAPOBJ_POS(frame, &x, &y, &z)
                    Vector3 PieceFramePosition;
                    if (GetPieceFramePosition(Machine.GetString(A), out PieceFramePosition))
                    {
                        SetVector(Machine, A + 1, PieceFramePosition, false);
                    }

                    break;

                case 114: // _LINK_MAP_TO_OBJECT(part)
                    LinkedPart = Manager.Floor.GetRoomPart(Machine.GetString(A));
                    break;

                case 115: // _LINK_OBJECT_TO_PIECE(part, piece)
                    GridRoomPart CarryingPart = Manager.Floor.GetRoomPart(Machine.GetString(A));
                    if (CarryingPart != null)
                    {
                        LinkedPiece = CarryingPart.GetPiece(Machine.GetString(A + 1));
                    }

                    break;

                case 206: // _SHOT_ROCKET_LAUNCHER
                    ShootRocket(Machine, A, ArgumentCount);
                    break;

                case 48: // _GET_FRAME_POS
                    SetVector(Machine, A + 1, GetFramePosition(Machine.GetString(A)), false);
                    break;

                case 55: // _GET_ATT_TYPE
                    Machine.SetInteger(A, AttackType);
                    break;

                case 56: // _GET_USER_ATTR: the conditions of the character in play
                    Machine.SetInteger(A, Target.Status.Flags);
                    break;

                case 57: // _TRANS_RESERV_IMG(set): the model wears that set until the next
                    SpareBankPath = ArraySparePictureBank[Machine.GetInteger(A)];
                    DicSpareTexture = Manager.SparePictures.GetMaterialTextures(SpareBankPath, Model);
                    break;

                case 118: // _LOAD_RESERV_IMG(set, bank)
                    ArraySparePictureBank[Machine.GetInteger(A)] = Machine.GetString(A + 1);
                    break;

                case 58: // _GET_STS_ATTR(bits, &those the monster has)
                    Machine.SetInteger(A + 1, Status.GetFlags(Machine.GetInteger(A)));
                    break;

                case 64: // _GET_EVENT_INFO(0, &time): what is left on the event's clock
                    Machine.SetInteger(A + 1, Manager.EventClock.GetTimeLeft());
                    break;

                case 59: // _V_PUSH2
                    PushSecondVariable(Machine, A);
                    break;

                case 60: // _V_POP2
                    PopSecondVariable(Machine, A);
                    break;

                case 61: // _SET_LOCKON_MODE: the battle area's, until the next floor
                    if (ArgumentCount == 1)
                    {
                        Manager.LockOnMode = (short)Machine.GetInteger(A);
                    }

                    break;

                case 49: // _GET_OBJ_POS(frame, out position)
                    SetVector(Machine, A + 1, GetFramePosition(Machine.GetString(A)), false);
                    break;

                case 51: // _SET_PAUSE(bits, paused)
                    Manager.SetPause(Machine.GetInteger(A), Machine.GetInteger(A + 1) != 0);
                    break;

                case 70: // _GET_DIST(position, out distance)
                    Machine.SetFloat(A + 3, Vector3.Distance(GetVector(Machine, A), Position));
                    break;

                case 71: // _SEARCH_AREA
                    Machine.SetFloat(A + 2, SearchArea(Machine.GetFloat(A), Machine.GetFloat(A + 1)));
                    break;

                case 72: // _GET_PLACE_POS
                    SetVector(Machine, A, PlacePosition, false);
                    break;

                case 73: // _SET_PLACE_POS
                    PlacePosition = GetVector(Machine, A);
                    break;

                case 74: // _GET_INDEX_POS(monster number, out position)
                    ActionMonster PlacedMonster = Manager.GetNumberedMonster(Machine.GetInteger(A));
                    if (PlacedMonster != null)
                    {
                        SetVector(Machine, A + 1, PlacedMonster.Position, false);
                    }

                    break;

                case 75: // _GET_POS
                    SetVector(Machine, A, Position, false);
                    break;

                case 76: // _SET_POS
                    Position = GetVector(Machine, A);
                    break;

                case 77: // _GET_ROT
                    GetRotation(Machine, A, ArgumentCount);
                    break;

                case 78: // _SET_ROT
                    RotationX = MathHelper.WrapAngle(Machine.GetFloat(A));
                    Facing = MathHelper.WrapAngle(Machine.GetFloat(A + 1));
                    RotationZ = MathHelper.WrapAngle(Machine.GetFloat(A + 2));
                    RotationSpeed = 0f;
                    break;

                case 79: // _SET_NEXT_ROT
                    NextRotation = Machine.GetFloat(A);
                    RotationSpeed = Machine.GetFloat(A + 1);
                    break;

                case 80: // _SET_NEXT_POS
                    SetNextPosition(Machine, A, ArgumentCount);
                    break;

                case 81: // _CHK_MOVE_END
                    Machine.SetInteger(A, BoolToInteger(Vector3.Distance(Position, NextPosition) < ArriveDistance));
                    break;

                case 82: // _RESET_MOVE
                    MoveSpeed = 0f;
                    break;

                case 83: // _GET_TARGET_POS
                    if (Target != null)
                    {
                        SetVector(Machine, A, Target.Position, false);
                        if (ArgumentCount == 4)
                        {
                            Machine.SetFloat(A + 3, Vector3.Distance(Position, Target.Position));
                        }
                    }

                    break;

                case 84: // _GET_TARGET_DIST
                    if (Target != null)
                    {
                        Machine.SetFloat(A, Vector3.Distance(Target.Position, Position));
                    }

                    break;

                case 85: // _GET_TARGET_ANGLE
                    if (Target != null)
                    {
                        Machine.SetFloat(A, (float)Math.Atan2(Target.Position.X - Position.X, Target.Position.Z - Position.Z));
                    }

                    break;

                case 86: // _GET_TARGET_REF_POS
                    if (Target != null)
                    {
                        SetVector(Machine, A + 2, Target.Position + GetDirection(Machine.GetFloat(A)) * Machine.GetFloat(A + 1), false);
                    }

                    break;

                case 88: // _GET_REFANGLE_POS
                    SetVector(Machine, A + 2, Position + GetDirection(Facing + Machine.GetFloat(A)) * Machine.GetFloat(A + 1), false);
                    break;

                case 89: // _GET_TARGET_ROT
                    if (Target != null)
                    {
                        SetVector(Machine, A, new Vector3(0f, Target.Facing, 0f), false);
                    }

                    break;

                case 91: // _GET_HIGH
                    float Height = 0f;
                    if (!IsLanded)
                    {
                        Height = GroundHeight;
                    }

                    Machine.SetFloat(A, Height);
                    break;

                case 101: // _GET_REF_ROT(x, y, z, out x, out y, out z): the turn from the monster to a point
                    Vector3 Toward = GetVector(Machine, A) - Position;
                    SetVector(Machine, A + 3, new Vector3(-(float)Math.Atan2(Toward.Y, Math.Sqrt(Toward.X * Toward.X + Toward.Z * Toward.Z)),
                        (float)Math.Atan2(Toward.X, Toward.Z), 0f), false);
                    break;

                case 103: // _FLYING_SEARCH_AREA(distance, angle, out): from the monster itself, along an angle of the world
                    Machine.SetFloat(A + 2, Manager.Collision.GetWallDistance(Position, GetDirection(MathHelper.WrapAngle(Machine.GetFloat(A + 1))),
                        Machine.GetFloat(A), CollisionMode));
                    break;

                case 104: // _GET_HIGH2(x, y, z, out): how far under a point the ground is
                    Machine.SetFloat(A + 3, GetHeightAt(GetVector(Machine, A)));
                    break;

                case 108: // _SEARCH_AREA2(from, to, out): how far from a point toward another until a wall
                    Machine.SetFloat(A + 6, GetClearDistance(GetVector(Machine, A), GetVector(Machine, A + 3)));
                    break;

                case 90: // _GET_REF_ANGLE
                    Vector3 Reference = GetVector(Machine, A) - Position;
                    Machine.SetFloat(A + 3, (float)Math.Atan2(Reference.X, Reference.Z));
                    break;

                case 95: // _CALC_MOVE_NEXT_POS(from, to, distance, out next, out arrived)
                    CalculateNextPosition(Machine, A);
                    break;

                case 96: // _GET_POSREF_ANGLE(from, to, out angle) or (from, to, out x, out y, out z)
                    Vector3 Way = GetVector(Machine, A + 3) - GetVector(Machine, A);
                    float WayAngle = (float)Math.Atan2(Way.X, Way.Z);
                    if (ArgumentCount == 7)
                    {
                        Machine.SetFloat(A + 6, WayAngle);
                    }
                    else
                    {
                        SetVector(Machine, A + 6, new Vector3(-(float)Math.Atan2(Way.Y, Math.Sqrt(Way.X * Way.X + Way.Z * Way.Z)), WayAngle, 0f), false);
                    }

                    break;

                case 92: // _GET_NEAR_MONS_POS(out x, out y, out z, out distance): the nearest other monster, distance -1 without one
                    GetNearestMonster(Machine, A);
                    break;

                case 93: // _GET_TARGET_OLD_POS
                    if (Target != null)
                    {
                        SetVector(Machine, A, Target.OldPosition, false);
                    }

                    break;

                case 97: // _GET_ACTIVE_MONS_POS(monster, out x, out y, out z [, out distance])
                    ActionMonster OtherMonster = Manager.GetMonster(Machine.GetInteger(A));
                    if (OtherMonster != null)
                    {
                        SetVector(Machine, A + 1, OtherMonster.Position, false);
                        if (ArgumentCount == 5)
                        {
                            Machine.SetFloat(A + 4, Vector3.Distance(OtherMonster.Position, Position));
                        }
                    }

                    break;

                case 100: // _GET_ACTIVE_MONS_ANGLE(monster, out angle)
                    ActionMonster FacingMonster = Manager.GetMonster(Machine.GetInteger(A));
                    if (FacingMonster != null)
                    {
                        Machine.SetFloat(A + 1, FacingMonster.Facing);
                    }

                    break;

                case 105: // _GET_RANGE_MONS_ID(range, rank, out monster)
                    Machine.SetInteger(A + 2, Manager.GetMonsterInRange(this, Machine.GetFloat(A), Machine.GetInteger(A + 1)));
                    break;

                case 94: // _GET_TARGET_SPEED
                    if (Target != null)
                    {
                        Machine.SetFloat(A, Vector3.Distance(Target.Position, Target.OldPosition));
                    }

                    break;

                case 110: // _SET_OBJ
                    SetObject(Machine.GetInteger(A), Machine.GetString(A + 1));
                    break;

                case 111: // _SET_BODY: does nothing in the game either
                    break;

                case 117: // _SET_SCOOP(scoop) or (motion, start, end, scoop)
                    ScoopMotionName = string.Empty;
                    if (ArgumentCount >= ScoopMotionArgumentCount)
                    {
                        ScoopMotionName = Machine.GetString(A);
                        ScoopStart = Machine.GetFloat(A + 1);
                        ScoopEnd = Machine.GetFloat(A + 2);
                        ScoopNumber = Machine.GetInteger(A + 3);
                    }
                    else
                    {
                        ScoopNumber = Machine.GetInteger(A);
                    }

                    break;

                case 113: // _SET_DMG2
                    AddDamage(Machine, A, ArgumentCount);
                    break;

                case 116: // _LOAD_EFFECT_SCRIPT: the effects are loaded with the monster, so this only tells whether the effect is known
                    if (ArgumentCount >= 3)
                    {
                        Machine.SetInteger(A + 2, BoolToInteger(Machine.GetKind(A) == MonsterScriptValue.ValueKinds.String
                            && Definition.GetEffect(Machine.GetString(A)) != null));
                    }

                    break;

                case 119: // _SET_PRIORITY_LIMMIT
                    Manager.SetPriorityLimit(Machine.GetInteger(A));
                    break;

                case 122: // _SET_ALPHA
                    Alpha = Machine.GetFloat(A);
                    break;

                case 120: // _SET_MODEL_LIGHT_SWITCH: the whole model, or a named frame of it
                    if (ArgumentCount == 1)
                    {
                        IsModelUnlit = Machine.GetInteger(A) == 0;
                    }
                    else
                    {
                        Manager.AddUnknownFunction(Function);
                    }

                    break;

                case 121: // _SET_MODEL_LIGHT_COLOR(red, green, blue, alpha [, frame]): one value alone does nothing in the game either
                    if (ArgumentCount == 4)
                    {
                        IsModelUnlit = true;
                        ModelColor = GetVector(Machine, A);
                        Alpha = Machine.GetFloat(A + 3) / 128f;
                    }
                    else if (ArgumentCount == 5)
                    {
                        Manager.AddUnknownFunction(Function);
                    }

                    break;

                case 123: // _SET_SCALE
                    Scale = GetVector(Machine, A);
                    break;

                case 139: // _GET_SCALE(&x, &y, &z)
                    SetVector(Machine, A, Scale, false);
                    break;

                case 125: // _SET_PALLET_ANIM and _RESET_PALLET_ANIM: a colour the game keeps for the monster but never draws
                case 126:
                    break;

                case 127: // _SET_ATTRIB
                    Attrib = SetBits(Attrib, Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    break;

                case 128: // _SET_STATUS(scene status[, set]): the exclamation mark over the monster
                    if (Machine.GetInteger(A) == StatusExclamation)
                    {
                        IsMarked = ArgumentCount < 2 || Machine.GetInteger(A + 1) != 0;
                    }
                    else
                    {
                        Manager.AddUnknownFunction(Function);
                    }

                    break;

                case 129: // _SET_INT_FLAG
                    MaskFlag = SetBits(MaskFlag, Machine.GetInteger(A), Machine.GetInteger(A + 1));
                    break;

                case 130: // _SET_ACT_STATUS
                    NowStatus = Machine.GetInteger(A);
                    break;

                case 131: // _SET_MUTEKI
                    MutekiTime = Machine.GetInteger(A);
                    break;

                case 134: // _GET_GEKIRIN
                    Machine.SetFloat(A, Gekirin);
                    break;

                case 135: // _GET_PRIORITY
                    Machine.SetInteger(A, Priority);
                    break;

                case 136: // _SET_CLIP_DIST
                    ClipDistance = ClipDistanceScale * Machine.GetFloat(A);
                    break;

                case 137: // _SET_PIYORI_MARK
                    PiyoriMark = PiyoriTime;
                    break;

                case 138: // _CHECK_PIYORI
                    Machine.SetInteger(A, PiyoriMark);
                    break;

                case 150: // _BLOW_START
                    BlowSpeed = Machine.GetFloat(A) * BlowRate;
                    BlowDecel = Machine.GetFloat(A + 1);
                    BlowTime = Machine.GetInteger(A + 2);
                    break;

                case 151: // _SET_DEAD_START: dead, the money and the items dropped
                    State = StateDead;
                    if (Definition.Money > 0)
                    {
                        SetDeadDrops();
                        PlayBattleSound(SoundDeadStart);
                    }

                    break;

                case 152: // _SET_DEAD_OFF: the death clouds and the weapon's experience orbs
                    DeadAlpha = DeadAlphaFull;
                    SetDeadEffects();
                    if (SetExperienceOrbs() > 0)
                    {
                        PlayBattleSound(SoundExperienceOrbs);
                    }

                    PlayBattleSound(SoundDeadOff);
                    break;

                case 153: // _SET_SHROW_END: the throw is over
                    CatchState = CatchNone;
                    break;

                case 160: // _GET_BASE_ATTACK
                    Machine.SetInteger(A, Attack);
                    break;

                case 162: // _SET_MONSTER_LIFE: a number, or a part of its whole life
                    int NewLife = Machine.GetInteger(A);
                    if (Machine.GetKind(A) == MonsterScriptValue.ValueKinds.Float)
                    {
                        NewLife = (int)(MaximumLife * Machine.GetFloat(A));
                    }

                    Life = Math.Max(0, Math.Min(MaximumLife, NewLife));
                    if (Life > 0)
                    {
                        State = StateLive;
                    }

                    break;

                case 161: // _SET_DEF_RATE
                    Defense = (int)(Definition.Defense * Machine.GetFloat(A));
                    break;

                case 163: // _GET_MONSTER_LIFE
                    GetMonsterLife(Machine, A, this);
                    break;

                case 164: // _GET_NO_DAMAGE_CNT
                    Machine.SetInteger(A, NoDamageCount);
                    break;

                case 165: // _GET_ACTIVE_MONS_LIFEI
                    ActionMonster LifeMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (LifeMonster != null)
                    {
                        Machine.SetInteger(A + 1, LifeMonster.Life);
                    }

                    break;

                case 166: // _GET_ACTIVE_MONS_LIFEF: the share of its life left
                    ActionMonster ShareMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (ShareMonster != null)
                    {
                        Machine.SetFloat(A + 1, (float)ShareMonster.Life / ShareMonster.MaximumLife);
                    }

                    break;

                case 167: // _SET_ACTIVE_MONS_LIFEI: adds to its life, or takes from it
                    ActionMonster HealedMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (HealedMonster != null)
                    {
                        HealedMonster.Life = Math.Clamp(HealedMonster.Life + Machine.GetInteger(A + 1), 0, HealedMonster.MaximumLife);
                    }

                    break;

                case 168: // _SET_ACTIVE_MONS_LIFEF: adds a share of its whole life
                    ActionMonster RefilledMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (RefilledMonster != null)
                    {
                        int AddedLife = Math.Max(0, (int)(RefilledMonster.MaximumLife * Machine.GetFloat(A + 1)));
                        RefilledMonster.Life = Math.Min(RefilledMonster.MaximumLife, RefilledMonster.Life + AddedLife);
                    }

                    break;

                case 170: // _SET_DAMAGE_SCORE(monster, value [, 1 for the green of a heal])
                    ActionMonster ScoredMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (ScoredMonster != null && Manager.DamageScores != null)
                    {
                        bool IsHeal = ArgumentCount == 3 && Machine.GetInteger(A + 2) == 1;
                        Manager.DamageScores.SetMonsterScore(ScoredMonster.Position + new Vector3(0f, ScoredMonster.BodyHeight, 0f), Machine.GetInteger(A + 1), IsHeal);
                    }

                    break;

                case 169: // _GET_ACTIVE_MONS_MAX_LIFE
                    ActionMonster WholeLifeMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (WholeLifeMonster != null)
                    {
                        Machine.SetInteger(A + 1, WholeLifeMonster.MaximumLife);
                    }

                    break;

                case 171: // _GET_MONS_GRADE
                    ActionMonster GradeMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (GradeMonster != null)
                    {
                        Machine.SetInteger(A + 1, GradeMonster.Definition.Grade);
                    }

                    break;

                case 172: // _SET_GUARD_RATE
                    ActionMonster GuardMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (GuardMonster != null)
                    {
                        GuardMonster.GuardRate = Math.Min(100, (int)(GuardMonster.Definition.GuardRate * Machine.GetFloat(A + 1)));
                    }

                    break;

                case 173: // _SET_ESCAPE_RATE
                    ActionMonster EscapeMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (EscapeMonster != null)
                    {
                        EscapeMonster.EscapeRate = Math.Min(100, (int)(EscapeMonster.Definition.EscapeRate * Machine.GetFloat(A + 1)));
                        EscapeMonster.MurderousEscapeRate = Math.Min(100, (int)(EscapeMonster.Definition.MurderousEscapeRate * Machine.GetFloat(A + 1)));
                    }

                    break;

                case 174: // _SET_EXT_PARAM_RATE(monster, kinds, rate): how much of each kind of attack the monster takes, out of its table's share
                    ActionMonster TakingMonster = GetMonsterFromScript(Machine.GetInteger(A));
                    if (TakingMonster != null)
                    {
                        TakingMonster.SetAttackKindRates(Machine.GetInteger(A + 1), Machine.GetFloat(A + 2));
                    }

                    break;

                case 176: // _SET_INDEXOBJ_SIZE(entry object, size), -1 for the first
                    ArrayEntrySize[Math.Max(0, Machine.GetInteger(A))] = Machine.GetFloat(A + 1);
                    break;

                case 177: // _GET_INDEXOBJ_SIZE(entry object, &size)
                    Machine.SetFloat(A + 1, ArrayEntrySize[Math.Max(0, Machine.GetInteger(A))]);
                    break;

                case 175: // _GET_BOSS_FLAG
                    Machine.SetInteger(A, BoolToInteger(Definition.IsBoss));
                    break;

                case 180: // _RESET_MOTION
                    Motion.ResetMotion();
                    break;

                case 182: // _SET_MOS
                    SetMotionFromScript(Machine, A, ArgumentCount);
                    break;

                case 183: // _CHECK_MOS_END: a chain part's name finds nothing
                    if (ArgumentCount == 1)
                    {
                        Machine.SetInteger(A, BoolToInteger(Motion.CheckMotionEnd()));
                    }
                    else
                    {
                        Machine.SetInteger(A, 0);
                    }

                    break;

                case 184: // _NOW_MOS_WAIT
                    if (ArgumentCount == 1)
                    {
                        Machine.SetFloat(A, Motion.FrameRatio);
                    }
                    else
                    {
                        Machine.SetFloat(A, 0f);
                    }

                    break;

                case 185: // _GET_MOS_STATUS
                    Machine.SetInteger(A, Motion.Status);
                    break;

                case 191: // _ESM_CREATE(name[, slot]): with a slot argument the effect takes one of the monster's slots and gives its number
                    CreateEffect(Machine, A, ArgumentCount);
                    break;

                case 207: // _ESM_ALL_CLEAR(character)
                    Manager.Effects.DeleteOwned(Machine.GetInteger(A));
                    break;

                case 203: // _SW_EFFECT
                    AddSwordCue(Machine, A);
                    break;

                case 204: // _ESM_GET_NOTUESD_TEXB: a texture buffer is always free
                    Machine.SetInteger(A, 0);
                    break;

                default:
                    Manager.AddUnknownFunction(Function);
                    break;
            }
        }

        /// <summary>
        /// _CREATE_MONSTER: another monster comes out at a place, turned about Y alone or about the three axes.
        /// </summary>
        private void CreateMonster(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            Vector3 NewPosition = Vector3.Zero;
            Vector3 NewRotation = Vector3.Zero;
            if (ArgumentCount >= 4)
            {
                NewPosition = GetVector(Machine, A + 1);
            }

            if (ArgumentCount == 5)
            {
                NewRotation.Y = Machine.GetFloat(A + 4);
            }
            else if (ArgumentCount == 7)
            {
                NewRotation = GetVector(Machine, A + 4);
            }

            ActionMonster NewMonster = Manager.Create(Machine.GetInteger(A), NewPosition, NewRotation.Y);
            if (NewMonster != null)
            {
                NewMonster.RotationX = NewRotation.X;
                NewMonster.RotationZ = NewRotation.Z;
            }
        }

        private void CreateEffect(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            string EffectName = Machine.GetString(A);
            if (ArgumentCount == 1)
            {
                Manager.Effects.Create(EffectName, Definition, CharacterId, false);
            }
            else if (ArgumentCount == 2)
            {
                ActionEffect NewEffect = Manager.Effects.Create(EffectName, Definition, CharacterId, true);
                if (NewEffect != null)
                {
                    Machine.SetInteger(A + 1, NewEffect.Slot);
                }
            }
        }

        private void SetEffectValue(MonsterScriptMachine Machine, int A)
        {
            int Slot = Machine.GetInteger(A);
            int Index = Machine.GetInteger(A + 1);
            MonsterScriptValue.ValueKinds Kind = Machine.GetKind(A + 2);
            if (Kind == MonsterScriptValue.ValueKinds.Integer)
            {
                Manager.Effects.SetValue(CharacterId, Slot, Index, Machine.GetInteger(A + 2));
            }
            else if (Kind == MonsterScriptValue.ValueKinds.Float)
            {
                Manager.Effects.SetValue(CharacterId, Slot, Index, BitConverter.SingleToInt32Bits(Machine.GetFloat(A + 2)));
            }
        }

        private static int BoolToInteger(bool Value)
        {
            if (Value)
            {
                return 1;
            }

            return 0;
        }

        private static int SetBits(int Bits, int Mask, int IsSet)
        {
            if (IsSet != 0)
            {
                return Bits | Mask;
            }

            return Bits & ~Mask;
        }

        private static Vector3 GetDirection(float Angle)
        {
            return new Vector3((float)Math.Sin(Angle), 0f, (float)Math.Cos(Angle));
        }

        private static Vector3 GetVector(MonsterScriptMachine Machine, int A)
        {
            return new Vector3(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2));
        }

        /// <summary>
        /// stack[n].val.p->val.f: the floats the three reference arguments point at.
        /// </summary>
        private static Vector3 GetReferencedVector(MonsterScriptMachine Machine, int A)
        {
            return new Vector3(Machine.GetReferencedFloat(A), Machine.GetReferencedFloat(A + 1), Machine.GetReferencedFloat(A + 2));
        }

        private static void SetVector(MonsterScriptMachine Machine, int A, Vector3 Value, bool IsNormalized)
        {
            if (IsNormalized && Value.LengthSquared() > 0f)
            {
                Value.Normalize();
            }

            Machine.SetFloat(A, Value.X);
            Machine.SetFloat(A + 1, Value.Y);
            Machine.SetFloat(A + 2, Value.Z);
        }

        /// <summary>
        /// _GET_ROT([character,] x, y, z): the monster's rotation, or that of the character 24 slots past the one given.
        /// </summary>
        private void GetRotation(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            ActionMonster Turned = this;
            int Output = A;
            if (ArgumentCount == 4)
            {
                Turned = Manager.GetMonster(Machine.GetInteger(A) + ActionCollisionPrimitive.FirstMonsterCharacterId);
                if (Turned == null)
                {
                    return;
                }

                Output = A + 1;
            }

            Machine.SetFloat(Output, Turned.RotationX);
            Machine.SetFloat(Output + 1, Turned.Facing);
            Machine.SetFloat(Output + 2, Turned.RotationZ);
        }

        /// <summary>
        /// _SET_NEXT_POS(x, y, z, speed [, arrive]): where to walk and how fast, stopping within the arrive distance (20 unless given).
        /// </summary>
        private void SetNextPosition(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            NextPosition = GetVector(Machine, A);
            MoveSpeed = Machine.GetFloat(A + 3);
            ArriveDistance = DefaultArriveDistance;
            if (ArgumentCount >= 5)
            {
                ArriveDistance = Machine.GetFloat(A + 4);
            }

            if (Vector3.Distance(NextPosition, Position) < ArriveDistance)
            {
                MoveSpeed = 0f;
            }
        }

        /// <summary>
        /// SearchArea: from 100 above the monster along its facing turned by the angle, how far until a wall, up to the distance.
        /// </summary>
        private float SearchArea(float Distance, float Angle)
        {
            Vector3 Start = Position + new Vector3(0f, SearchAreaLift, 0f);
            return Manager.Collision.GetWallDistance(Start, GetDirection(MathHelper.WrapAngle(Facing + Angle)), Distance, CollisionMode);
        }

        /// <summary>
        /// How far under a point the ground is, looked for from 1 above it to 300 below, or the lowest number when there is none.
        /// </summary>
        private float GetHeightAt(Vector3 Point)
        {
            Vector3 GroundPoint;
            CollisionTriangle GroundTriangle;
            if (Manager.Collision.GetSegmentHit(Point + new Vector3(0f, PointProbeLift, 0f), Point - new Vector3(0f, PointProbeDepth, 0f), CollisionMode, out GroundPoint,
                out GroundTriangle))
            {
                return Point.Y - GroundPoint.Y;
            }

            return float.MinValue;
        }

        private float GetClearDistance(Vector3 From, Vector3 To)
        {
            float Distance = Vector3.Distance(From, To);
            if (Distance <= 0f)
            {
                return 0f;
            }

            return Manager.Collision.GetWallDistance(From, (To - From) / Distance, Distance, CollisionMode);
        }

        /// <summary>
        /// _V_POP(index, out): the variable _V_PUSH kept, as an integer or a float by what it goes into.
        /// </summary>
        private void PopVariable(MonsterScriptMachine Machine, int A)
        {
            int Index = Machine.GetInteger(A);
            if (Index < 0 || Index >= SharedVariableEnd)
            {
                return;
            }

            int Bits;
            if (Index < VariableCount)
            {
                Bits = ArrayVariable[Index];
            }
            else
            {
                Bits = Manager.ArraySharedVariable[Index - VariableCount];
            }

            if (Machine.GetReferencedKind(A + 1) == MonsterScriptValue.ValueKinds.Float)
            {
                Machine.SetFloat(A + 1, BitConverter.Int32BitsToSingle(Bits));
            }
            else
            {
                Machine.SetInteger(A + 1, Bits);
            }
        }

        /// <summary>
        /// _V_PUSH(index, value): the monster's own 8 variables, then the 128 the monsters share (indices 8 to 0x87).
        /// </summary>
        private void PushVariable(MonsterScriptMachine Machine, int A)
        {
            int Index = Machine.GetInteger(A);
            if (Index < 0)
            {
                return;
            }

            int Bits = GetValueBits(Machine, A + 1);
            if (Index < VariableCount)
            {
                ArrayVariable[Index] = Bits;
            }
            else if (Index < SharedVariableEnd)
            {
                Manager.ArraySharedVariable[Index - VariableCount] = Bits;
            }
        }

        private void PushSecondVariable(MonsterScriptMachine Machine, int A)
        {
            int Index = Machine.GetInteger(A);
            if (Index >= 0 && Index < SecondVariableCount)
            {
                ArraySecondVariable[Index] = GetValueBits(Machine, A + 1);
            }
        }

        /// <summary>
        /// _V_POP2(index, out): the variable read as the kind of the variable it goes to (the game's variables are unions).
        /// </summary>
        private void PopSecondVariable(MonsterScriptMachine Machine, int A)
        {
            int Index = Machine.GetInteger(A);
            if (Index < 0 || Index >= SecondVariableCount)
            {
                return;
            }

            if (Machine.GetReferencedKind(A + 1) == MonsterScriptValue.ValueKinds.Float)
            {
                Machine.SetFloat(A + 1, BitConverter.Int32BitsToSingle(ArraySecondVariable[Index]));
            }
            else
            {
                Machine.SetInteger(A + 1, ArraySecondVariable[Index]);
            }
        }

        private static int GetValueBits(MonsterScriptMachine Machine, int Index)
        {
            if (Machine.GetKind(Index) == MonsterScriptValue.ValueKinds.Float)
            {
                return BitConverter.SingleToInt32Bits(Machine.GetFloat(Index));
            }

            return Machine.GetInteger(Index);
        }

        /// <summary>
        /// _GET_MONSTER_LIFE(out): the life, or its share of the maximum into a float.
        /// </summary>
        private static void GetMonsterLife(MonsterScriptMachine Machine, int A, ActionMonster LifeMonster)
        {
            if (Machine.GetKind(A) != MonsterScriptValue.ValueKinds.Reference)
            {
                return;
            }

            if (Machine.GetReferencedKind(A) == MonsterScriptValue.ValueKinds.Float)
            {
                Machine.SetFloat(A, (float)LifeMonster.Life / LifeMonster.MaximumLife);
            }
            else
            {
                Machine.SetInteger(A, LifeMonster.Life);
            }
        }

        private void GetNearestMonster(MonsterScriptMachine Machine, int FirstArgument)
        {
            ActionMonster NearestMonster = Manager.GetNearestMonster(this);
            if (NearestMonster == null)
            {
                SetVector(Machine, FirstArgument, Vector3.Zero, false);
                Machine.SetFloat(FirstArgument + 3, -1f);
                return;
            }

            SetVector(Machine, FirstArgument, NearestMonster.Position, false);
            Machine.SetFloat(FirstArgument + 3, Vector3.Distance(Position, NearestMonster.Position));
        }

        /// <summary>
        /// A script's monster number: -1 for this one, else the character number (24 on).
        /// </summary>
        private ActionMonster GetMonsterFromScript(int Number)
        {
            if (Number == -1)
            {
                return this;
            }

            return Manager.GetMonster(Number);
        }

        /// <summary>
        /// CalcMoveNextPos: a step of that distance from a point toward another, which it stops at.
        /// </summary>
        private void CalculateNextPosition(MonsterScriptMachine Machine, int FirstArgument)
        {
            Vector3 From = GetVector(Machine, FirstArgument);
            Vector3 To = GetVector(Machine, FirstArgument + 3);
            float Distance = Machine.GetFloat(FirstArgument + 6);
            Vector3 Next = To;
            int Arrived = 1;
            if (Vector3.Distance(From, To) > Distance)
            {
                Next = From + Vector3.Normalize(To - From) * Distance;
                Arrived = 0;
            }

            SetVector(Machine, FirstArgument + 7, Next, false);
            Machine.SetInteger(FirstArgument + 10, Arrived);
        }

        /// <summary>
        /// _SET_OBJ(number, frame): names a frame of the model by number; a frame the model does not have changes nothing.
        /// </summary>
        private void SetObject(int ObjectNumber, string FrameName)
        {
            if (ObjectNumber < 0 || ObjectNumber >= ActionCharacter.ObjectCount || FrameName == null || !Model.HasNode(FrameName))
            {
                return;
            }

            ArrayObjectName[ObjectNumber] = FrameName;
        }

        /// <summary>
        /// _SET_DMG2(hit, power, motion, start ratio, end ratio, damage entry A [, damage entry B]): a hit between the nth damage entry objects
        /// (group 3), its radius twice the power or, at 0, the entry's size. A motion the model does not have enters nothing.
        /// </summary>
        private void AddDamage(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ListDamage.Count >= ActionCharacter.DamageCount)
            {
                return;
            }

            string HitName = Machine.GetString(A);
            float Power = 2f * Machine.GetFloat(A + 1);
            string MotionName = Machine.GetString(A + 2);
            float StartFrame = Motion.GetWaitToFrame(MotionName, Machine.GetFloat(A + 3));
            float EndFrame = Motion.GetWaitToFrame(MotionName, Machine.GetFloat(A + 4));
            int IndexA = Machine.GetInteger(A + 5);
            int IndexB = -1;
            if (ArgumentCount == 7)
            {
                IndexB = Machine.GetInteger(A + 6);
            }

            string FrameA = GetDamageEntryFrame(IndexA);
            if (FrameA == null || (StartFrame == 0f && EndFrame == 0f))
            {
                return;
            }

            if (Power <= 0f)
            {
                Power = GetDamageEntrySize(IndexA);
            }

            string FrameB = null;
            if (IndexB >= 0)
            {
                FrameB = GetDamageEntryFrame(IndexB);
            }

            ListDamage.Add(new ActionDamage(FrameA, FrameB, HitName, Power, StartFrame, EndFrame));
        }

        private string GetDamageEntryFrame(int Nth)
        {
            int Count = 0;
            foreach (ActionEntryObject ActiveEntry in Definition.ListEntryObject)
            {
                if (ActiveEntry.Group == ActionEntryObject.GroupDamage)
                {
                    if (Count == Nth)
                    {
                        return ActiveEntry.FrameName;
                    }

                    ++Count;
                }
            }

            return null;
        }

        private void SetAttackKindRates(int Kinds, float Rate)
        {
            for (int K = 0; K < ArrayAttackKindRate.Length; ++K)
            {
                if ((Kinds & (1 << K)) != 0)
                {
                    ArrayAttackKindRate[K] = Math.Min(100, (int)(Definition.ArrayAttackKindRate[K] * Rate));
                }
            }
        }

        private float GetDamageEntrySize(int Nth)
        {
            Vector3 EntryPosition;
            float Size;
            GetEntryObjectPosition(ActionEntryObject.GroupDamage, Nth, out EntryPosition, out Size);
            return Size;
        }

        /// <summary>
        /// _SET_MOS(motion [, step [, flags]]): the next motion; a step above 0 replaces the motion's own until the next tick's Step.
        /// </summary>
        private void SetMotionFromScript(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ArgumentCount <= 0 || ArgumentCount > 3)
            {
                return;
            }

            float Speed = -1f;
            int Flags = 0;
            if (ArgumentCount >= 2)
            {
                Speed = Machine.GetFloat(A + 1);
            }

            if (ArgumentCount == 3)
            {
                Flags = Machine.GetInteger(A + 2);
            }

            Motion.SetMotion(Machine.GetString(A), Flags);
            if (Speed > 0f)
            {
                Motion.StepRate = Speed;
            }
        }
    }
}
