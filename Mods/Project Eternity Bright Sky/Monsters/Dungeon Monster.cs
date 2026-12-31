using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One monster on a dungeon floor, driven by its own script as CMonstorUnit drives it. The script runs program 1 when the monster appears,
    /// then program 100 whenever it has nothing running, 110 when it is hurt and 120 when it is defeated. Through its external functions
    /// the script asks for motions, moves, turns and spheres; each tick the monster then moves, falls, turns and plays its motion the game's way.
    /// The monster is gone once its script calls _STATUS_SET_DEAD.
    /// </summary>
    public class DungeonMonster : IScriptFunctionHost
    {
        public enum HitReactions { None, Hurt, Defeated }

        /// <summary>
        /// The ailments a weapon's power gives.
        /// </summary>
        public enum WeaponAilments { Freeze, Poison, Rage, Goo }

        public const int WeaponAilmentCount = 4;

        public const int NoEvent = -1;
        public const int NoEventProgram = -1;

        private const int AppearProgram = 1;
        private const int RevealProgram = 50;
        private const int FreeProgram = 100;
        private const int HurtProgram = 110;
        private const int DefeatedProgram = 120;

        private const int StandMotion = 0;
        private const int WalkMotion = 1;
        private const int RunMotion = 2;

        private const int SelfTarget = -1;
        private const int PlayerTarget = -2;
        private const int MaximumBodySphereCount = 16;
        private const int MaximumDamageSphereCount = 16;
        private const int MaximumMoveSphereCount = 12;
        private const int MaximumGuardCount = 3;
        private const int IntegerGlobalCount = 8;
        private const int KnockDownKind = 3;
        private const int AttackLongAgoTicks = 3600;
        private const int ShotCount = 2;
        private const int ShotIdle = 0;
        private const int ShotFramePending = 1;
        private const int ShotReady = 2;
        private const int ShotArgumentCountWithDamage = 5;
        private const int FreezeDuration = 300;
        private const int PoisonInterval = 180;
        private const int SlowDuration = 180;
        private const int WeaponRageTicks = 300;
        private const int MonsterHitAngerDuration = 1800;
        private const float WeaponPoisonChance = 10f;
        private const float WeaponStopChance = 4f;
        private const int FullRate = 100;

        private const float GroundProbeHeight = 10f;
        private const float GroundProbeDepth = 130f;
        private const float WallProbeHeight = 5f;
        private const float WallProbeLength = 10f;
        private const float WallCheckHeight = 10f;
        private const float FallStep = 0.2f;

        /// <summary>
        /// How much of a new motion each frame of a blend adds, until a script sets its own (CommandMOTION_END sets 0.1 for every cfg character).
        /// </summary>
        private const float DefaultMotionBlendStep = 0.1f;
        private const float MinimumBounceSpeed = 0.2f;
        private const float PlayerBlockDistance = 6f;
        private const float PlayerBlockHeight = 18f;
        private const float PlayerMoveBlockFacing = 0.33333334f;
        private const float FlatHeight = 1f;
        private const float TurnTolerance = 0.052359879f;
        private const float MaximumAlpha = 128f;

        /// <summary>
        /// CMonstorUnit's start: the shadow's plane lies this far below the monster until its script sets another (_STATUS_SET_SHADOW_LEN).
        /// </summary>
        public const float DefaultShadowLength = 1f;

        /// <summary>
        /// PalletSet: a monster faded to this alpha or below casts no shadow.
        /// </summary>
        public const float ShadowAlphaLimit = 32f;
        private const float NearMonsterDistance = 240f;
        private const float GuardKnockbackMultiplier = 1.5f;
        private const float GuardFacingDot = 0.35f;
        private const float DegreesToRadians = MathHelper.Pi / 180f;
        private const float PoisonDamageRate = 0.1f;
        private const float SlowSpeedRate = 0.5f;
        private const int ChampionAngerTicks = 60;
        private const float DefaultLockOnRange = 120f;
        private const float DefaultClipDistance = 300f;
        private const float LockOnLift = 8f;
        private const int LockOnScaleArgumentCount = 3;
        private const int SoundWindowCount = 16;

        /// <summary>
        /// CMonstorUnit's monsters: a script naming a monster past them changes nothing.
        /// </summary>
        private const int MonsterSlotCount = 16;

        /// <summary>
        /// _LOOKAT's axis that points at the place: 2, the Z axis (the only one the scripts use).
        /// </summary>
        private const int LookAtZAxis = 2;
        private const int NoSound = -1;
        private const int SoundCooldownTicks = 10;
        private const int VoicesPerMonster = 2;
        private const float SoundNear = 50f;
        private const float SoundFar = 500f;
        private const float NoLockOnSoundNear = 350f;
        private const float NoLockOnSoundFar = 1000f;
        private const int PaletteArgumentCountWithColor = 5;
        private const float HitPaletteStep = 0.08f;
        private const int NoElement = 5;

        /// <summary>
        /// CCharacter's body_height when the model's file does not set one: the monster's poison numbers rise from that high above its feet.
        /// </summary>

        /// <summary>
        /// elmColor: the colour _STATUS_SET_PALLET without a colour tints the monster with, by the element of the hit (fire, ice, thunder, wind,
        /// holy, none).
        /// </summary>
        private static readonly Vector3[] ArrayElementColor = new Vector3[]
        {
            new Vector3(230f, 90f, 0f), new Vector3(0f, 200f, 255f), new Vector3(255f, 255f, 0f), new Vector3(0f, 255f, 0f),
            new Vector3(255f, 200f, 255f), new Vector3(255f, 0f, 0f),
        };

        private static readonly Vector3 HurtColor = new Vector3(255f, 0f, 0f);
        private static readonly Vector3 UnhurtColor = new Vector3(255f, 255f, 255f);
        private static readonly Vector3 FrozenColor = new Vector3(160f, 160f, 160f);
        private static readonly Vector3 SlowedColor = new Vector3(25f, 37.5f, 63.75f);
        private static readonly Vector3 AngryColor = new Vector3(127.5f, 80f, 15f);
        private static readonly Vector3 PoisonedColor = new Vector3(47f, 0.5f, 63.75f);

        public readonly Monster Definition;
        public readonly CharacterModel Model;

        /// <summary>
        /// The model of its kind's SHADOW_MODEL and its triangles, shared by the monsters of that kind; null without one.
        /// </summary>
        public CharacterModel ShadowModel;
        public ShadowMesh ShadowMesh;

        /// <summary>
        /// Its own state of its kind's TEX_ANIME groups, the records they applied on its last drawn tick, and what they drew on its pictures
        /// (null when its kind has no group or its model wears none of their pictures).
        /// </summary>
        public readonly MonsterTextureAnimator TextureAnimator;
        public readonly List<MonsterTextureStroke> ListTextureStroke;
        public DungeonMonsterTextures Textures;
        public readonly MonsterScriptMachine ScriptMachine;

        /// <summary>
        /// External functions the script called that Bright Sky does not run, such as projectiles. Clip distances and events are accepted silently.
        /// </summary>
        public readonly List<int> ListUnknownScriptFunction;

        private readonly List<MonsterSphere> ListBodySphere;
        private readonly List<MonsterSphere> ListDamageSphere;
        private readonly List<MonsterSphere> ListMoveSphere;
        private readonly List<float> ListGuardStartFrame;
        private readonly List<float> ListGuardEndFrame;
        private readonly int[] ArrayIntegerGlobal;

        /// <summary>
        /// The game's event and event2 for the first and the second shot: a shot asked for by the script waits for the monster to be drawn,
        /// which places its frame, then fires on the next update.
        /// </summary>
        private readonly int[] ArrayShotState;
        private readonly string[] ArrayShotFrame;
        private readonly Vector3[] ArrayShotStart;
        private readonly Vector3[] ArrayShotTarget;
        private readonly int[] ArrayShotDamage;
        private readonly int[] ArraySoundNumber;
        private readonly float[] ArraySoundStart;
        private readonly float[] ArraySoundEnd;
        private readonly int[] ArraySoundCooldown;
        private readonly List<int> ListHitSound;

        public Vector3 Position;
        public float Facing;

        /// <summary>
        /// The turn about X a script gives (_SET_ROTATION_X, _LOOKAT), as the Dark Genie's beams aim; 0 for every other monster.
        /// </summary>
        public float Pitch;

        /// <summary>
        /// _SET_REFERENCE: the monster whose model frame this one hangs from (the Black Knight on his horse's g_center_1_2_1), and the frame's
        /// world as the last tick left it; null once _DEL_REFERENCE lets it go.
        /// </summary>
        private DungeonMonster ReferenceMonster;
        private string ReferenceFrameName;
        private Matrix ReferenceWorld;
        public int HP;
        public int MaximumHP;

        /// <summary>
        /// How big the monster is, 1 as its file has it: a champion is bigger, and a Tall Hammer shrinks what it hits.
        /// </summary>
        public float Size;

        /// <summary>
        /// What makes the monster a champion, or null.
        /// </summary>
        public DungeonChampion Champion;

        /// <summary>
        /// attachment_weight: the share, in hundredths, of a hit's elemental damage the monster takes, fire, ice, thunder, wind and holy, its
        /// definition's to start with; _SET_STATUS_CHANGE changes it, as the Dark Genie's hands do each attack cycle.
        /// </summary>
        public readonly int[] ArrayElementRate;
        public const int ElementRateCount = 5;
        /// <summary>
        /// The gate key the monster drops when defeated (CMonstorUnit::SetKey's drop_item), empty when it holds none.
        /// </summary>
        public string HeldKeyName;
        public bool IsKilledByWeapon;

        /// <summary>
        /// The hit that felled it: the character times 10 plus the attack.
        /// </summary>
        public int KillerHitId;
        public bool IsDead;

        /// <summary>
        /// A mimic waiting disguised as a treasure box (revealed 0): it sleeps, is not drawn, does not block and cannot be hit or locked on to
        /// until Toan opens its box.
        /// </summary>
        public bool IsHiddenInBox;

        /// <summary>
        /// CheckViewLevel's state 2: an awake monster runs its script, is drawn, blocks and can be hit or locked on to. A monster sleeps
        /// (state 1) until Toan comes nearer than its clip distance, and falls asleep again past the clip distance and 10 more.
        /// </summary>
        public bool IsAwake;

        /// <summary>
        /// Asleep but drawn: its script waits, and it stands where it would walk.
        /// </summary>
        public bool IsDistant;

        /// <summary>
        /// SetupViewMonstor's event_flag (event_flag2): the program a script's monster starts when its HP runs out, or NoEventProgram. It waits
        /// (event_flag2_pending) until CheckEventFlag2 finds the monster awake with Toan alive and free.
        /// </summary>
        public int EventProgram;
        public bool IsEventProgramPending;

        /// <summary>
        /// Distance at which the monster wakes (clip_distance, 300 unless its script sets it with _STATUS_SET_CLIPLEVEL).
        /// </summary>
        public float ClipDistance;

        /// <summary>
        /// Straight distance from Toan to the monster at the last CheckViewLevel (player_distance).
        /// </summary>
        public float PlayerDistance;

        /// <summary>
        /// Near enough to wake but held asleep because four nearer monsters are already awake (view_held).
        /// </summary>
        public bool IsViewHeld;

        /// <summary>
        /// Money the monster's hits took from Toan (stolen_money). Defeated, it drops all of it.
        /// </summary>
        public int StolenMoney;

        /// <summary>
        /// The dungeon script's program a monster asks for with _RUN_SCRIPT, such as Dran's floor ending when he is defeated, or NoEvent.
        /// </summary>
        public int RequestedEvent;

        /// <summary>
        /// Height above the ground under the monster at its last move. Drops fall that far to land on the ground.
        /// </summary>
        public float GroundDistance;

        /// <summary>
        /// How far Toan may lock on to the monster before his own reach (lock_range, 120 unless its script sets it).
        /// </summary>
        public float LockOnRange;

        /// <summary>
        /// Whether Toan may lock on to the monster at all (_SET_LOCKON_SW).
        /// </summary>
        public bool CanBeLockedOn;

        /// <summary>
        /// Frame the lock-on cursor sits on (_STATUS_SET_LOCKON_TRG), or empty for 8 above the monster's feet, and the cursor's scale.
        /// </summary>
        public string LockOnFrameName;
        public float LockOnScaleX;
        public float LockOnScaleY;

        /// <summary>
        /// Where the numbers of the monster's hits and poison go, or null to show none.
        /// </summary>
        public DungeonHitValues HitValues;

        /// <summary>
        /// The models the monster carries, each stepping through its own KEY lines with the monster's motion requests.
        /// </summary>
        public readonly List<DungeonMonsterAttachment> ListAttachment;

        /// <summary>
        /// The swarm drawn in place of the model (InitBee), or null.
        /// </summary>
        public DungeonBeeSwarm BeeSwarm;

        private int Motion;
        private readonly MonsterMotionPlayer BodyMotion;
        private float MotionSpeed;
        private int MotionFlags;
        private float MotionBlendStep;

        private Vector3 Movement;
        private float MovementSpeed;
        private Vector3 TurnTarget;
        private float TurnSpeed;
        private bool Falls;
        private bool HasFreeFall;
        private float CollisionRadius;
        private Vector3 KnockbackDirection;
        private float KnockbackSpeed;
        private float KnockbackDecay;

        private int InvincibleTicks;
        private int CollisionOffTicks;
        private int AngerTicks;
        private int FreezeTicks;
        private int PoisonTicks;
        private int SlowTicks;
        private bool IsStealItemLeft;
        private float Alpha;
        private float AlphaStep;
        private float _ShadowLength;
        private bool IsShadowEnabled;
        private int LastHitDamage;
        private int LastHitId;

        /// <summary>
        /// The player it is after, when there are two.
        /// </summary>
        public DungeonPlayer TargetPlayer;
        private Vector3 PaletteTarget;
        private float PaletteBlend;
        private float PaletteStep;
        private int PaletteCycles;
        private int HitElement;
        private Vector3 HitPosition;
        private int HitBodySphere;
        private int LastBodySphere;
        private int LastDamageSphere;
        private int LastSwingId;
        private HitReactions PendingReaction;
        private bool IsScriptRunning;
        private bool IsRevealPending;
        private int LoopSoundNumber;
        private float LoopSoundStart;
        private float LoopSoundEnd;
        private int LoopSoundLength;
        private int LoopSoundVoice;

        public bool IsAlive
        {
            get
            {
                return HP > 0;
            }
        }

        /// <summary>
        /// _SET_BIN2 makes a monster angry: it deals twice the damage and takes half.
        /// </summary>
        public bool IsAngry
        {
            get
            {
                return AngerTicks > 0;
            }
        }

        /// <summary>
        /// A frozen monster (stop_timer) neither acts, moves nor hurts with its damage spheres; its motion holds.
        /// </summary>
        public bool IsFrozen
        {
            get
            {
                return FreezeTicks > 0;
            }
        }

        /// <summary>
        /// A poisoned monster loses a tenth of its maximum HP every 180 ticks until another ailment replaces the poison.
        /// </summary>
        public bool IsPoisoned
        {
            get
            {
                return PoisonTicks > 0;
            }
        }

        /// <summary>
        /// A gooey monster plays the motions and takes the moves its own script sets at half speed. The game never counts its slow_timer down,
        /// so the goo stays until poison or freezing replaces it.
        /// </summary>
        public bool IsSlowed
        {
            get
            {
                return SlowTicks > 0;
            }
        }

        /// <summary>
        /// The item a Steal weapon can still take from the monster (steal_item), or empty once it was taken or when the monster has none.
        /// </summary>
        public string StealItem
        {
            get
            {
                if (IsStealItemLeft)
                {
                    return Definition.StealItem;
                }

                return string.Empty;
            }
        }

        public float BodyRadius
        {
            get
            {
                return CollisionRadius;
            }
        }

        /// <summary>
        /// How far below the monster its shadow's plane lies (shadow_length).
        /// </summary>
        public float ShadowLength
        {
            get
            {
                return _ShadowLength;
            }
        }

        /// <summary>
        /// PalletSet's shadow_visible: its script leaves its shadow on (_SET_SHADOW_FLAG) and it has not faded past ShadowAlphaLimit.
        /// </summary>
        public bool IsShadowSeen
        {
            get
            {
                return IsShadowEnabled && Alpha > ShadowAlphaLimit;
            }
        }

        public float Opacity
        {
            get
            {
                return Alpha / MaximumAlpha;
            }
        }

        public Matrix World
        {
            get
            {
                if (ReferenceMonster != null)
                {
                    return ReferenceWorld;
                }

                return Matrix.CreateScale(Size) * Matrix.CreateRotationX(Pitch) * Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Position);
            }
        }

        private Vector3 Forward
        {
            get
            {
                return new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing));
            }
        }

        public DungeonMonster(Monster Definition, CharacterModel Model, MonsterScript Script, Vector3 Position, float Facing)
        {
            this.Definition = Definition;
            this.Model = Model;
            this.Position = Position;
            this.Facing = Facing;
            Pitch = 0f;
            ReferenceMonster = null;
            ReferenceFrameName = string.Empty;
            ReferenceWorld = Matrix.Identity;
            ArrayElementRate = new int[] { Definition.FireRate, Definition.IceRate, Definition.ThunderRate, Definition.WindRate, Definition.HolyRate };
            RequestedEvent = NoEvent;
            EventProgram = NoEventProgram;
            IsEventProgramPending = false;
            ScriptMachine = new MonsterScriptMachine(Script);
            ListUnknownScriptFunction = new List<int>();
            ListBodySphere = new List<MonsterSphere>();
            ListDamageSphere = new List<MonsterSphere>();
            ListMoveSphere = new List<MonsterSphere>();
            ListGuardStartFrame = new List<float>();
            ListGuardEndFrame = new List<float>();
            ArrayIntegerGlobal = new int[IntegerGlobalCount];
            ArrayShotState = new int[ShotCount];
            ArrayShotFrame = new string[ShotCount];
            ArrayShotStart = new Vector3[ShotCount];
            ArrayShotTarget = new Vector3[ShotCount];
            ArrayShotDamage = new int[ShotCount];
            ArraySoundNumber = new int[SoundWindowCount];
            ArraySoundStart = new float[SoundWindowCount];
            ArraySoundEnd = new float[SoundWindowCount];
            ArraySoundCooldown = new int[SoundWindowCount];
            ListHitSound = new List<int>();

            for (int S = 0; S < SoundWindowCount; ++S)
            {
                ArraySoundNumber[S] = NoSound;
            }

            for (int S = 0; S < ShotCount; ++S)
            {
                ArrayShotState[S] = ShotIdle;
                ArrayShotFrame[S] = string.Empty;
                ArrayShotStart[S] = Vector3.Zero;
                ArrayShotTarget[S] = Vector3.Zero;
                ArrayShotDamage[S] = -1;
            }

            MaximumHP = Definition.MaximumHP;
            HP = MaximumHP;
            Size = 1f;
            Champion = null;
            HeldKeyName = string.Empty;
            IsKilledByWeapon = false;
            KillerHitId = -1;
            IsDead = false;
            StolenMoney = 0;
            GroundDistance = 0f;
            LockOnRange = DefaultLockOnRange;
            CanBeLockedOn = true;
            ClipDistance = DefaultClipDistance;
            LockOnFrameName = string.Empty;
            LockOnScaleX = 1f;
            LockOnScaleY = 1f;

            ListAttachment = new List<DungeonMonsterAttachment>();
            BeeSwarm = null;
            Motion = 0;
            BodyMotion = new MonsterMotionPlayer(Definition.ListMotion);
            MotionSpeed = -1f;
            MotionFlags = 0;
            MotionBlendStep = DefaultMotionBlendStep;

            Movement = Vector3.Zero;
            MovementSpeed = 0f;
            TurnTarget = Vector3.Zero;
            TurnSpeed = 0f;
            Falls = true;
            HasFreeFall = false;
            CollisionRadius = Definition.CollisionRadius;
            KnockbackDirection = Vector3.Zero;
            KnockbackSpeed = 0f;
            KnockbackDecay = 0f;

            InvincibleTicks = 0;
            CollisionOffTicks = 0;
            AngerTicks = 0;
            FreezeTicks = 0;
            PoisonTicks = 0;
            SlowTicks = 0;
            IsStealItemLeft = Definition.StealItem.Length > 0;
            Alpha = MaximumAlpha;
            AlphaStep = 0f;
            _ShadowLength = DefaultShadowLength;
            IsShadowEnabled = true;
            ShadowModel = null;
            ShadowMesh = null;
            TextureAnimator = new MonsterTextureAnimator(Definition.ListTextureGroup);
            ListTextureStroke = new List<MonsterTextureStroke>();
            Textures = null;
            LastHitDamage = -1;
            TargetPlayer = null;
            LastHitId = -1;
            PaletteTarget = Vector3.Zero;
            PaletteBlend = 0f;
            PaletteStep = 0f;
            PaletteCycles = 0;
            HitElement = NoElement;
            HitPosition = Position;
            HitValues = null;
            HitBodySphere = -1;
            LastBodySphere = -1;
            LastDamageSphere = -1;
            LastSwingId = -1;
            PendingReaction = HitReactions.None;
            IsScriptRunning = false;
            LoopSoundNumber = NoSound;
            LoopSoundStart = 0f;
            LoopSoundEnd = 0f;
            LoopSoundLength = 0;
            LoopSoundVoice = 0;
        }

        /// <summary>
        /// Toan opened the mimic's box (revealed 1): the next time its script is free, it runs program 50, then program 100 as usual.
        /// </summary>
        public void Reveal()
        {
            IsHiddenInBox = false;
            IsRevealPending = true;
        }

        /// <summary>
        /// SetupViewMonstor: the monster appears and its script sets it up with program 1.
        /// </summary>
        public void Appear(MonsterScriptContext Context)
        {
            if (ScriptMachine.HasProgram(AppearProgram))
            {
                ScriptMachine.Run(AppearProgram, this, Context);
            }

            IsScriptRunning = false;
        }

        public void PoseModel()
        {
            BodyMotion.Pose(Model, GetShownMotion());
        }

        /// <summary>
        /// TextureAnime before CMonstorUnit draws the monster: its groups apply their records and step, and what they drew goes on its pictures.
        /// </summary>
        /// <summary>
        /// AllBin2 (a trap circle): the monster is angry for that many ticks, whatever it was.
        /// </summary>
        public void BecomeChampion(DungeonChampion NewChampion)
        {
            Champion = NewChampion;
            Size = DungeonChampion.Size;
            MaximumHP *= DungeonChampion.LifeRate;
            HP = MaximumHP;
        }

        public void Strengthen(float LifeRate)
        {
            MaximumHP = (int)(MaximumHP * LifeRate);
            HP = MaximumHP;
        }

        private int GetShownMotion()
        {
            if (IsDistant && (Motion == WalkMotion || Motion == RunMotion) && BodyMotion.HasMotion(StandMotion))
            {
                return StandMotion;
            }

            return Motion;
        }

        /// <summary>
        /// A tick of a monster drawn asleep.
        /// </summary>
        public void StepDistantMotion()
        {
            int ShownMotion = GetShownMotion();
            if (!BodyMotion.HasMotion(ShownMotion))
            {
                return;
            }

            float ShownSpeed = MotionSpeed;
            if (ShownMotion != Motion)
            {
                ShownSpeed = 0f;
            }

            int ShownFlags = MotionFlags & ~MonsterMotionPlayer.MotionFlagRestart;
            BodyMotion.Advance(ShownMotion, ShownSpeed, ShownFlags, MotionBlendStep);
            foreach (DungeonMonsterAttachment ActiveAttachment in ListAttachment)
            {
                ActiveAttachment.MotionPlayer.Advance(ShownMotion, ShownSpeed, ShownFlags, MotionBlendStep);
            }
        }

        public void MakeAngry(int Ticks)
        {
            AngerTicks = Ticks;
        }

        public void StepTextureAnimation()
        {
            TextureAnimator.Step(ListTextureStroke);
            if (Textures != null)
            {
                Textures.Paint(ListTextureStroke);
            }
        }

        /// <summary>
        /// ShadowStep: the shadow model plays the body's motion at the same time and blend.
        /// </summary>
        public void PoseShadowModel()
        {
            BodyMotion.Pose(ShadowModel, GetShownMotion());
        }

        /// <summary>
        /// Poses one model the monster carries on the motion number the monster plays, where the carried model stands in it.
        /// </summary>
        public void PoseAttachment(DungeonMonsterAttachment ActiveAttachment)
        {
            ActiveAttachment.MotionPlayer.Pose(ActiveAttachment.Model, GetShownMotion());
        }

        /// <summary>
        /// Where a frame of the model is in the world for the current pose. Pose the model first. Without such a frame, the monster's position.
        /// </summary>
        private Vector3 GetFramePosition(string FrameName)
        {
            if (!Model.HasNode(FrameName))
            {
                return Position;
            }

            return Vector3.Transform(Vector3.Zero, Model.GetNodeMatrix(FrameName) * World);
        }

        /// <summary>
        /// DeleteReference: the monster stands on its own again, where and as turned as the frame left it.
        /// </summary>
        public void ReleaseReference()
        {
            ReferenceMonster = null;
            ReferenceFrameName = string.Empty;
        }

        /// <summary>
        /// A monster hung from another's frame (SetReference) stands where the frame is, turned as its monster: its own move does not count.
        /// </summary>
        private void FollowReference()
        {
            if (ReferenceMonster == null)
            {
                return;
            }

            if (!ReferenceMonster.Model.HasNode(ReferenceFrameName))
            {
                ReferenceWorld = ReferenceMonster.World;
            }
            else
            {
                ReferenceMonster.PoseModel();
                ReferenceWorld = ReferenceMonster.Model.GetNodeMatrix(ReferenceFrameName) * ReferenceMonster.World;
            }

            Position = ReferenceWorld.Translation;
            Facing = ReferenceMonster.Facing;
        }

        /// <summary>
        /// One tick of CMonstorUnit::Step for this monster: its damage spheres, its reaction to a hit, its script, then its move, fall and turn.
        /// </summary>
        public void Update(MonsterScriptContext Context)
        {
            foreach (int HitSound in ListHitSound)
            {
                Context.Sounds.Play(HitSound);
            }

            ListHitSound.Clear();

            if (IsDead)
            {
                return;
            }

            if (HP <= 0)
            {
                FreezeTicks = 0;
            }

            if (FreezeTicks <= 0)
            {
                foreach (DungeonPlayer FloorPlayer in Context.ListPlayer)
                {
                    UpdateDamageSpheres(FloorPlayer);
                }
            }
            else
            {
                --FreezeTicks;
            }

            if (Champion != null)
            {
                AngerTicks = ChampionAngerTicks;
            }

            if (AngerTicks > 0)
            {
                --AngerTicks;
            }

            UpdatePoison();

            if (FreezeTicks > 0)
            {
                UpdatePalette();
                if (InvincibleTicks > 0)
                {
                    --InvincibleTicks;
                }

                return;
            }

            switch (PendingReaction)
            {
                case HitReactions.Hurt:
                    ScriptMachine.Run(HurtProgram, this, Context);
                    IsScriptRunning = true;
                    break;

                case HitReactions.Defeated:
                    ScriptMachine.Run(DefeatedProgram, this, Context);
                    IsScriptRunning = true;
                    break;
            }

            PendingReaction = HitReactions.None;

            if (!IsScriptRunning)
            {
                int Program = FreeProgram;
                if (IsRevealPending)
                {
                    IsRevealPending = false;
                    if (ScriptMachine.HasProgram(RevealProgram))
                    {
                        Program = RevealProgram;
                    }
                }

                ScriptMachine.Run(Program, this, Context);
                IsScriptRunning = true;
            }
            else
            {
                ScriptMachine.Resume(this, Context);
                if (ScriptMachine.IsEnd)
                {
                    IsScriptRunning = false;
                }
            }

            if (KnockbackSpeed > 0f)
            {
                Movement = KnockbackDirection;
                MovementSpeed = KnockbackSpeed;
                KnockbackSpeed -= KnockbackDecay;

                if (KnockbackSpeed <= 0f)
                {
                    KnockbackSpeed = 0f;
                    MovementSpeed = 0f;
                }
            }

            if (CollisionOffTicks <= 0)
            {
                foreach (DungeonPlayer FloorPlayer in Context.ListPlayer)
                {
                    StopBeforePlayer(FloorPlayer);
                }

                StopBeforeMonsters(Context.ListMonster);
            }

            Move(Context.Collision);
            UpdateGround(Context.Collision);
            UpdateTurn();
            FollowReference();

            if (InvincibleTicks > 0)
            {
                --InvincibleTicks;
            }

            if (CollisionOffTicks > 0)
            {
                --CollisionOffTicks;
            }

            FireShots(Context);
            UpdatePalette();
            UpdateSounds(Context);

            Alpha = MathHelper.Clamp(Alpha - AlphaStep, 0f, MaximumAlpha);
            AdvanceMotion();
            PlaceShots();
        }

        /// <summary>
        /// CMonstorUnit::SoundCheck, as heard from where the monster stands (50 to 500 away, 350 to 1000 for a monster that cannot be locked on).
        /// Inside its window of motion frames, the loop sound is kept alive with the monster's own voice. Each of the 16 windows of _SET_SND_FRM
        /// first waits out its cooldown, then plays its sound if the frame is inside it and waits 10 ticks.
        /// </summary>
        private void UpdateSounds(MonsterScriptContext Context)
        {
            float Near = SoundNear;
            float Far = SoundFar;
            if (Definition.Kind == Monster.MonsterKinds.NoLockOn)
            {
                Near = NoLockOnSoundNear;
                Far = NoLockOnSoundFar;
            }

            if (LoopSoundNumber != NoSound && LoopSoundStart <= BodyMotion.MotionFrame && !(LoopSoundEnd <= BodyMotion.MotionFrame))
            {
                LoopSoundVoice = Math.Max(0, Context.ListMonster.IndexOf(this)) * VoicesPerMonster;
                Context.Sounds.KeepAlive(LoopSoundNumber, LoopSoundLength, LoopSoundVoice);
                Context.Sounds.Place(LoopSoundNumber, LoopSoundVoice, Position, Near, Far);
            }

            for (int S = 0; S < SoundWindowCount; ++S)
            {
                if (ArraySoundCooldown[S] > 0)
                {
                    --ArraySoundCooldown[S];
                }
                else if (ArraySoundNumber[S] != NoSound && ArraySoundStart[S] <= BodyMotion.MotionFrame && !(ArraySoundEnd[S] <= BodyMotion.MotionFrame))
                {
                    Context.Sounds.PlayAt(ArraySoundNumber[S], Position, Near, Far);
                    ArraySoundCooldown[S] = SoundCooldownTicks;
                }
            }
        }

        /// <summary>
        /// _SET_SND_FRM: the first window without a sound takes this one if its cooldown is over; otherwise the sound is not set.
        /// </summary>
        private void SetSoundWindow(float Start, float End, int SoundNumber)
        {
            for (int S = 0; S < SoundWindowCount; ++S)
            {
                if (ArraySoundNumber[S] != NoSound)
                {
                    continue;
                }

                if (ArraySoundCooldown[S] == 0)
                {
                    ArraySoundStart[S] = Start;
                    ArraySoundEnd[S] = End;
                    ArraySoundNumber[S] = SoundNumber;
                }

                return;
            }
        }

        /// <summary>
        /// The sound a hit makes on the monster (CMonstorUnit::CheckDmg): the monster hit when it lost HP, the dull one when it took nothing.
        /// It plays on the monster's next tick.
        /// </summary>
        private void AddHitSound(int Damage)
        {
            if (Damage > 0)
            {
                ListHitSound.Add(DungeonSoundNumbers.MonsterHit);
            }
            else
            {
                ListHitSound.Add(DungeonSoundNumbers.HitNoDamage);
            }
        }

        /// <summary>
        /// What CMonstorUnit::CheckDmg shows of a hit where it reached the body: hurt, the monster flashes red once and the damage rises
        /// over it; unhurt, it flashes white and the mark of a hit that did nothing rises instead.
        /// </summary>
        private void ShowHit(int Damage)
        {
            PaletteTarget = UnhurtColor;
            if (Damage > 0)
            {
                PaletteTarget = HurtColor;
            }

            PaletteCycles = 1;
            PaletteStep = HitPaletteStep;
            PaletteBlend = 0f;

            if (HitValues == null)
            {
                return;
            }

            if (Damage > 0)
            {
                HitValues.Add(HitPosition, Damage, DungeonHitValue.HitValueKinds.Monster, false);
            }
            else
            {
                HitValues.Add(HitPosition, 0, DungeonHitValue.HitValueKinds.Zero, false);
            }
        }

        /// <summary>
        /// PalletStep: while the script's or the hit's flash has cycles left, its share of the colour rises by its step to all of it, falls
        /// back to none, and the cycle is done.
        /// </summary>
        private void UpdatePalette()
        {
            if (PaletteCycles <= 0)
            {
                return;
            }

            PaletteBlend += PaletteStep;
            if (PaletteStep > 0f)
            {
                if (PaletteBlend >= 1f)
                {
                    PaletteBlend = 1f;
                    PaletteStep = -PaletteStep;
                }
            }
            else if (PaletteBlend <= 0f)
            {
                PaletteBlend = 0f;
                PaletteStep = -PaletteStep;
                --PaletteCycles;
            }
        }

        /// <summary>
        /// PalletSet: the ambient light the monster is drawn with, on the PS2's scale; the floor's lights stay as they are. A flash blends the
        /// floor's ambient toward its colour; while the monster has HP, an ailment replaces it, the later of frozen grey, gooey blue, angry
        /// orange and poisoned purple winning.
        /// </summary>
        public Vector3 GetAmbient(Vector3 FloorAmbient)
        {
            Vector3 Ambient = FloorAmbient;

            if (PaletteCycles > 0)
            {
                Ambient += PaletteBlend * (PaletteTarget - Ambient);
            }

            if (HP > 0)
            {
                if (FreezeTicks > 0)
                {
                    Ambient = FrozenColor;
                }

                if (SlowTicks > 0)
                {
                    Ambient = SlowedColor;
                }

                if (AngerTicks > 0)
                {
                    Ambient = AngryColor;
                }

                if (PoisonTicks > 0)
                {
                    Ambient = PoisonedColor;
                }
            }

            return Ambient;
        }

        /// <summary>
        /// A shot whose frame was placed when the monster was drawn fires toward the point the script gave.
        /// </summary>
        private void FireShots(MonsterScriptContext Context)
        {
            for (int S = 0; S < ShotCount; ++S)
            {
                if (ArrayShotState[S] != ShotReady)
                {
                    continue;
                }

                DungeonShotEffect ShotEffect;
                if (S < Definition.ListShot.Count && Context.DicShotEffectByNumber.TryGetValue(Definition.ListShot[S].EffectNumber, out ShotEffect))
                {
                    DungeonShot FiredShot = ShotEffect.Fire(ArrayShotStart[S], ArrayShotTarget[S], ArrayShotDamage[S]);
                    if (FiredShot != null)
                    {
                        FiredShot.Shooter = this;
                    }
                }

                ArrayShotState[S] = ShotIdle;
            }
        }

        /// <summary>
        /// DrawMonstor's part for shots: the frame of a shot just asked for is placed in the world from the pose the monster is drawn in.
        /// </summary>
        private void PlaceShots()
        {
            bool IsPosed = false;

            for (int S = 0; S < ShotCount; ++S)
            {
                if (ArrayShotState[S] != ShotFramePending)
                {
                    continue;
                }

                if (!IsPosed)
                {
                    PoseModel();
                    IsPosed = true;
                }

                ArrayShotStart[S] = GetFramePosition(ArrayShotFrame[S]);
                ArrayShotState[S] = ShotReady;
            }
        }

        /// <summary>
        /// _SET_SHOT and _SET_SHOT2: the frame the shot leaves from, the point it flies toward, and a damage of its own when a fifth argument gives one.
        /// A monster without that shot, or a frame its model lacks, fires nothing. A shot already waiting keeps its frame but takes the new point.
        /// </summary>
        private void RequestShot(MonsterScriptMachine Machine, int Shot, int A, int ArgumentCount)
        {
            if (Shot >= Definition.ListShot.Count)
            {
                return;
            }

            string FrameName = Machine.GetString(A);
            ArrayShotTarget[Shot] = new Vector3(Machine.GetFloat(A + 1), Machine.GetFloat(A + 2), Machine.GetFloat(A + 3));

            if (ArrayShotState[Shot] == ShotIdle)
            {
                if (!Model.HasNode(FrameName))
                {
                    return;
                }

                ArrayShotFrame[Shot] = FrameName;
                ArrayShotState[Shot] = ShotFramePending;
            }

            ArrayShotDamage[Shot] = -1;
            if (ArgumentCount == ShotArgumentCountWithDamage)
            {
                ArrayShotDamage[Shot] = Machine.GetInteger(A + 4);
            }
        }

        /// <summary>
        /// CheckDmg's first half: each damage sphere live at this key frame hurts the player when it reaches their standing column.
        /// </summary>
        private void UpdateDamageSpheres(DungeonPlayer Player)
        {
            bool IsPosed = false;

            foreach (MonsterSphere ActiveSphere in ListDamageSphere)
            {
                if (!ActiveSphere.IsDamageLive(BodyMotion.MotionFrame) || !Player.CanBeHit)
                {
                    continue;
                }

                if (!IsPosed)
                {
                    PoseModel();
                    IsPosed = true;
                }

                Vector3 SphereCenter = GetFramePosition(ActiveSphere.FrameName);
                if (!IsTouchingPlayer(Player, SphereCenter, ActiveSphere.Radius))
                {
                    continue;
                }

                int Damage = ActiveSphere.Damage;
                if (AngerTicks > 0)
                {
                    Damage *= 2;
                }

                LastHitDamage = Player.ReceiveHit(Damage, (DungeonPlayer.HitEffects)ActiveSphere.Flags, ActiveSphere.Kind == KnockDownKind, GetPushOrigin(Player, ActiveSphere),
                    SphereCenter, this);
            }
        }

        /// <summary>
        /// A knock-down sphere pushes the player away from the monster, or along the sphere's angle from the monster's facing.
        /// The player is pushed away from the returned point.
        /// </summary>
        private Vector3 GetPushOrigin(DungeonPlayer Player, MonsterSphere ActiveSphere)
        {
            if (ActiveSphere.Kind != KnockDownKind || ActiveSphere.PushAngle == 0f)
            {
                return Position;
            }

            Vector3 Push = RotateY(Vector3.UnitZ, GetSignedRadians(ActiveSphere.PushAngle) + Facing);
            return Player.Position - Push;
        }

        /// <summary>
        /// CCollisionData::CheckHitUser: the sphere's centre within its radius of the player's axis, and the sphere overlapping their height,
        /// which is CharaHeight (16 for Toan, read in BtCheckDamageProc). The game also tests a sphere reaching above the player from below
        /// their feet, which the second test already covers.
        /// </summary>
        public static bool IsTouchingPlayer(DungeonPlayer Player, Vector3 SphereCenter, float SphereRadius)
        {
            Vector2 Away = new Vector2(SphereCenter.X - Player.Position.X, SphereCenter.Z - Player.Position.Z);
            if (Away.Length() > SphereRadius)
            {
                return false;
            }

            float PlayerBottom = Player.Position.Y;
            float PlayerTop = PlayerBottom + Player.Character.Height;
            float SphereTop = SphereCenter.Y + SphereRadius;
            float SphereBottom = SphereCenter.Y - SphereRadius;

            return (SphereTop >= PlayerTop && SphereBottom < PlayerTop) || (SphereTop >= PlayerBottom && SphereBottom < PlayerBottom)
                || (SphereTop <= PlayerTop && SphereBottom > PlayerBottom);
        }

        /// <summary>
        /// The game's checkCollision against a monster for a shot: the centre of the first body sphere the shot's sphere overlaps, in the pose
        /// the monster was last drawn in, whatever key frames the sphere is limited to. A monster removed by _STATUS_SET_DEAD is passed through.
        /// </summary>
        public bool GetTouchedBodySphereCenter(Vector3 ShotCenter, float ShotRadius, out Vector3 SphereCenter)
        {
            SphereCenter = ShotCenter;
            if (IsDead || ListBodySphere.Count == 0)
            {
                return false;
            }

            PoseModel();

            foreach (MonsterSphere BodySphere in ListBodySphere)
            {
                Vector3 Center = GetFramePosition(BodySphere.FrameName);
                if (Vector3.Distance(Center, ShotCenter) <= ShotRadius + BodySphere.Radius)
                {
                    SphereCenter = Center;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// CMonstorUnit::MoveCheck for this monster: true when the player's move from Start by Movement ends within 6 units (flat) of the monster
        /// and overlapping it in height, while more than a third of the move heads toward it. A monster without move spheres (_SET_MOV_COL) is a
        /// column from its feet up to twice its collision radius, reached at 6 plus that radius; otherwise each move sphere is reached at 6 plus its
        /// radius. Spheres are read from the pose the monster was drawn in, as the game reads them. A monster removed by _STATUS_SET_DEAD no longer blocks.
        /// </summary>
        public bool IsBlockingPlayerMove(Vector3 Start, Vector3 Movement, float PlayerHeight, bool IsFlat)
        {
            if (IsDead)
            {
                return false;
            }

            Vector3 End = Start + Movement;
            float Lower = End.Y;
            float Upper = End.Y + PlayerHeight;
            Vector3 Direction = Normalize(Movement);

            if (ListMoveSphere.Count == 0)
            {
                if (GetFlatDistance(Position, End) >= PlayerBlockDistance + CollisionRadius)
                {
                    return false;
                }

                float Bottom = Position.Y;
                if (IsFlat)
                {
                    Bottom = FlatHeight;
                    Lower = FlatHeight;
                }

                // The game also tests a column reaching above the player from below their feet, which the second test already covers.
                float Ceiling = Bottom + 2f * CollisionRadius;
                bool IsOverlapping = (Ceiling >= Upper && Bottom < Upper) || (Ceiling >= Lower && Bottom < Lower) || (Ceiling <= Upper && Bottom > Lower);

                return IsOverlapping && IsMoveHeadingToward(Start, Direction, Position);
            }

            PoseModel();

            foreach (MonsterSphere MoveSphere in ListMoveSphere)
            {
                Vector3 Center = GetFramePosition(MoveSphere.FrameName);
                if (GetFlatDistance(Center, End) > PlayerBlockDistance + MoveSphere.Radius)
                {
                    continue;
                }

                if (IsFlat)
                {
                    Center.Y = FlatHeight;
                    Lower = FlatHeight;
                }

                // Of the game's four height tests only this one can be true: the sphere's bottom below the player's top and its top above their feet.
                if (Center.Y - MoveSphere.Radius < Upper && Center.Y + MoveSphere.Radius > Lower && IsMoveHeadingToward(Start, Direction, Center))
                {
                    return true;
                }
            }

            return false;
        }

        private static float GetFlatDistance(Vector3 First, Vector3 Second)
        {
            return new Vector2(First.X - Second.X, First.Z - Second.Z).Length();
        }

        /// <summary>
        /// MoveCheck's facing test: the move's direction (its height included) against the flat direction from the start to the obstacle.
        /// </summary>
        private static bool IsMoveHeadingToward(Vector3 Start, Vector3 Direction, Vector3 Obstacle)
        {
            Vector3 Toward = GetFlatDirection(Obstacle - Start);
            return Direction.X * Toward.X + Direction.Z * Toward.Z > PlayerMoveBlockFacing;
        }

        /// <summary>
        /// True when the monster can be hurt by this swing: it is alive, not made invincible by its script, and a swing hurts it once.
        /// </summary>
        public bool CanBeHit(int SwingId)
        {
            return HP > 0 && !IsDead && InvincibleTicks == 0 && SwingId != LastSwingId;
        }

        /// <summary>
        /// The first body sphere live at this key frame that a hit sphere reaches, or null. Pose the model first.
        /// </summary>
        public MonsterSphere GetHitBodySphere(Vector3 HitCenter, float HitRadius)
        {
            for (int S = 0; S < ListBodySphere.Count; ++S)
            {
                MonsterSphere ActiveSphere = ListBodySphere[S];
                if (!ActiveSphere.IsBodyLive(BodyMotion.MotionFrame))
                {
                    continue;
                }

                Vector3 SpherePosition = GetFramePosition(ActiveSphere.FrameName);
                if (Vector3.Distance(SpherePosition, HitCenter) <= HitRadius + ActiveSphere.Radius)
                {
                    HitBodySphere = S;
                    HitPosition = SpherePosition;
                    return ActiveSphere;
                }
            }

            return null;
        }

        /// <summary>
        /// True while one of the guard windows its script set covers the key frame playing: hits are blocked.
        /// </summary>
        public bool IsGuarding()
        {
            for (int G = 0; G < ListGuardStartFrame.Count; ++G)
            {
                if (ListGuardStartFrame[G] <= BodyMotion.MotionFrame && BodyMotion.MotionFrame <= ListGuardEndFrame[G])
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// A blocked hit pushes the monster back half again as far and hurts nothing.
        /// </summary>
        public void ReceiveGuardedHit(int SwingId, Vector3 FromPosition, float HitKnockbackSpeed, float HitKnockbackDecay)
        {
            LastSwingId = SwingId;
            StartKnockback(FromPosition, HitKnockbackSpeed * GuardKnockbackMultiplier, HitKnockbackDecay * GuardKnockbackMultiplier);
        }

        /// <summary>
        /// The player's weapon hurt the monster where GetHitBodySphere found it. Its script reacts with program 110, or 120 once it has no HP
        /// left. Element is the weapon's (0 to 4 for fire, ice, thunder, wind and holy), or -1 without any: a _STATUS_SET_PALLET without colour
        /// flashes the monster with its colour. HitId is the last_hit_id its scripts read: the character times 10 plus the attack.
        /// </summary>
        public void ReceiveHit(int Damage, int Element, int SwingId, int HitId, Vector3 FromPosition, float HitKnockbackSpeed, float HitKnockbackDecay)
        {
            LastSwingId = SwingId;
            StartKnockback(FromPosition, HitKnockbackSpeed, HitKnockbackDecay);
            TakeWeaponHit(Damage, Element, HitId, true);
        }

        /// <summary>
        /// The player's shot hurt the monster where GetHitBodySphere found it, as a weapon hit that pushes nothing and belongs to no swing.
        /// A hit that does not make it flinch (MONSTER_DMG_NONE) leaves its hurt program unrun; a kill still runs program 120.
        /// </summary>
        public void ReceiveShotHit(int Damage, int Element, int HitId, bool Flinches)
        {
            TakeWeaponHit(Damage, Element, HitId, Flinches);
        }

        private void TakeWeaponHit(int Damage, int Element, int HitId, bool Flinches)
        {
            LastHitId = HitId;
            HitElement = GetElementIndex(Element);
            AddHitSound(Damage);
            ShowHit(Damage);
            LoseHP(Damage, Flinches);

            if (HP == 0)
            {
                IsKilledByWeapon = true;
                KillerHitId = HitId;
            }
        }

        /// <summary>
        /// Where the lock-on cursor and a locked-on throw aim (BtActStatus.target_position): the frame its script named, posed as drawn,
        /// or 8 above the monster's feet.
        /// </summary>
        public Vector3 GetLockOnPosition()
        {
            if (LockOnFrameName.Length > 0 && Model != null && Model.HasNode(LockOnFrameName))
            {
                PoseModel();
                return GetFramePosition(LockOnFrameName);
            }

            return Position + new Vector3(0f, LockOnLift * Size, 0f);
        }

        /// <summary>
        /// True when a hit no character dealt can reach the monster: alive and not invincible. Thrown items and explosions hit this way.
        /// </summary>
        public bool CanBeHitByItem()
        {
            return HP > 0 && !IsDead && InvincibleTicks == 0;
        }

        /// <summary>
        /// CheckDmg for a hit another monster's shot left (its monster_no set): it never hurts, but one with the anger flag (Heart's) makes the
        /// monster angry for 1800 ticks when the roll (0 to 100) is under its status chance and it is not angry yet, which ends poison and slowness.
        /// True when the monster flew into a rage, as the game then plays SE_POWER_UP.
        /// </summary>
        public bool ReceiveMonsterShotHit(int HitFlags, float Roll)
        {
            if ((HitFlags & DungeonShotHit.AngerFlag) == 0 || Roll >= Definition.StatusChance || AngerTicks != 0)
            {
                return false;
            }

            AngerTicks = MonsterHitAngerDuration;
            PoisonTicks = 0;
            SlowTicks = 0;
            return true;
        }

        /// <summary>
        /// The weapon's hit flags in CheckDmg, for a hit of the player's weapon, swing or shot, before its damage: StatusRoll (0 to 100) is drawn
        /// once for both and must stay under the monster's status chance; a Poison weapon then poisons on a further roll of 10 or less, whatever
        /// ailment the monster has, and a Stop weapon freezes on a roll of 4 or less, or thaws a frozen monster.
        /// </summary>
        public void ReceiveWeaponAilments(Weapon.WeaponAbilities HitAbilities, float StatusRoll, float PoisonRoll, float StopRoll)
        {
            bool IsStatusRolled = StatusRoll < Definition.StatusChance;

            if ((HitAbilities & Weapon.WeaponAbilities.Poison) != 0 && PoisonRoll <= WeaponPoisonChance && IsStatusRolled)
            {
                Poison();
            }

            if ((HitAbilities & Weapon.WeaponAbilities.Stop) != 0 && StopRoll <= WeaponStopChance && IsStatusRolled)
            {
                ToggleFreeze();
            }
        }

        /// <summary>
        /// An ailment from a weapon's power, which takes hold at once, but for a monster no ailment can touch.
        /// </summary>
        public void TakeAilment(WeaponAilments Ailment)
        {
            if (Definition.StatusChance <= 0 || HP <= 0)
            {
                return;
            }

            switch (Ailment)
            {
                case WeaponAilments.Freeze:
                    FreezeTicks = 0;
                    ToggleFreeze();
                    break;

                case WeaponAilments.Poison:
                    Poison();
                    break;

                case WeaponAilments.Rage:
                    MakeAngry(WeaponRageTicks);
                    break;

                case WeaponAilments.Goo:
                    SlowTicks = SlowDuration;
                    break;
            }
        }

        /// <summary>
        /// A Steal weapon took the monster's item: it has nothing left to steal.
        /// </summary>
        public void LoseStealItem()
        {
            IsStealItemLeft = false;
        }

        private void Poison()
        {
            PoisonTicks = PoisonInterval;
            SlowTicks = 0;
        }

        /// <summary>
        /// Freezing ends every other ailment and stops the monster's move; a frozen monster thaws instead.
        /// </summary>
        private void ToggleFreeze()
        {
            if (FreezeTicks <= 0)
            {
                FreezeTicks = FreezeDuration;
                PoisonTicks = 0;
                SlowTicks = 0;
                AngerTicks = 0;
                MovementSpeed = 0f;
            }
            else
            {
                FreezeTicks = 0;
            }
        }

        /// <summary>
        /// A hit no character dealt (CMonstorUnit::CheckDmg with owner -1): a thrown item, a gem or an explosion. It throws nothing back.
        /// Poison, freezing or goo take hold unless the monster's status chance is 0; freezing a frozen monster thaws it instead.
        /// The damage loses the monster's defense (at least 1 is left), is scaled by the monster's rate for the hit's element, falls to 0 on a
        /// monster that is not Undead when only Undead are hurt, is halved on an angry monster and is scaled by the monster's item damage rate.
        /// A hit carrying an ailment is scaled like an element too: the game then reads the rate past the five elements, which is the low half
        /// of the monster's money. Nobody is credited with a kill, so the monster is not killed by a weapon.
        /// </summary>
        public void ReceiveItemHit(int Damage, Item.ItemUses HitFlags, bool HurtsOnlyUndead)
        {
            bool HasStatusChance = Definition.StatusChance > 0;

            if ((HitFlags & Item.ItemUses.Poison) != 0 && HasStatusChance && FreezeTicks == 0 && AngerTicks == 0)
            {
                Poison();
            }

            if ((HitFlags & Item.ItemUses.Freeze) != 0 && HasStatusChance)
            {
                ToggleFreeze();
            }

            if ((HitFlags & Item.ItemUses.Goo) != 0 && HasStatusChance && FreezeTicks == 0 && PoisonTicks == 0 && AngerTicks == 0)
            {
                SlowTicks = SlowDuration;
            }

            float HitDamage = Math.Max(Damage - Definition.Defense, 1);

            if (HitFlags != Item.ItemUses.None)
            {
                HitDamage *= GetHitFlagRate(HitFlags) / 100f;
            }

            if (HurtsOnlyUndead && Definition.Family != Monster.MonsterFamilies.Undead)
            {
                HitDamage = 0f;
            }

            if (IsAngry)
            {
                HitDamage /= 2f;
            }

            HitDamage *= Definition.ItemDamageRate / (float)FullRate;
            if (Champion != null)
            {
                HitDamage *= DungeonChampion.ItemDamageRate;
            }

            HitDamage = Math.Max(HitDamage, 0f);

            LastHitId = -1;
            HitElement = GetHitFlagElement(HitFlags);
            AddHitSound((int)Math.Ceiling(HitDamage));
            ShowHit((int)Math.Ceiling(HitDamage));
            LoseHP((int)Math.Ceiling(HitDamage));
        }

        /// <summary>
        /// The game's hit_element: the element of the weapon, or none (5) without one.
        /// </summary>
        private static int GetElementIndex(int Element)
        {
            if (Element < 0 || Element >= NoElement)
            {
                return NoElement;
            }

            return Element;
        }

        private static int GetHitFlagElement(Item.ItemUses HitFlags)
        {
            switch (HitFlags)
            {
                case Item.ItemUses.Fire:
                    return 0;

                case Item.ItemUses.Ice:
                    return 1;

                case Item.ItemUses.Thunder:
                    return 2;

                case Item.ItemUses.Wind:
                    return 3;

                case Item.ItemUses.Holy:
                    return 4;
            }

            return NoElement;
        }

        private int GetHitFlagRate(Item.ItemUses HitFlags)
        {
            switch (HitFlags)
            {
                case Item.ItemUses.Fire:
                    return Definition.FireRate;

                case Item.ItemUses.Ice:
                    return Definition.IceRate;

                case Item.ItemUses.Thunder:
                    return Definition.ThunderRate;

                case Item.ItemUses.Wind:
                    return Definition.WindRate;

                case Item.ItemUses.Holy:
                    return Definition.HolyRate;
            }

            return (short)(Definition.Money & 0xFFFF);
        }

        /// <summary>
        /// The poison's count: every 180 ticks the monster loses a tenth of its maximum HP and reacts as if hit.
        /// </summary>
        private void UpdatePoison()
        {
            if (PoisonTicks <= 0)
            {
                return;
            }

            --PoisonTicks;
            if (PoisonTicks == 0)
            {
                PoisonTicks = PoisonInterval;
                int PoisonDamage = (int)(PoisonDamageRate * MaximumHP);
                LoseHP(PoisonDamage);
                if (HitValues != null)
                {
                    HitValues.Add(Position + new Vector3(0f, Definition.BodyHeight, 0f), PoisonDamage, DungeonHitValue.HitValueKinds.Monster, false);
                }
            }
        }

        private void LoseHP(int Damage)
        {
            LoseHP(Damage, true);
        }

        private void LoseHP(int Damage, bool Flinches)
        {
            bool WasAlive = HP > 0;
            HP -= Damage;

            if (HP <= 0)
            {
                if (WasAlive && EventProgram != NoEventProgram)
                {
                    IsEventProgramPending = true;
                }

                HP = 0;
                PendingReaction = HitReactions.Defeated;
            }
            else if (Flinches && PendingReaction != HitReactions.Defeated)
            {
                PendingReaction = HitReactions.Hurt;
            }
        }

        private void StartKnockback(Vector3 FromPosition, float HitKnockbackSpeed, float HitKnockbackDecay)
        {
            KnockbackDirection = GetFlatDirection(Position - FromPosition);
            KnockbackSpeed = HitKnockbackSpeed * Definition.KnockbackScale;
            KnockbackDecay = HitKnockbackDecay * Definition.KnockbackScale;
        }

        /// <summary>
        /// MoveCheck2: a monster moving into the player stops in front of them.
        /// </summary>
        private void StopBeforePlayer(DungeonPlayer Player)
        {
            Vector3 NextPosition = Position + Movement * MovementSpeed;
            Vector2 FlatDistance = new Vector2(Player.Position.X - NextPosition.X, Player.Position.Z - NextPosition.Z);

            if (FlatDistance.Length() <= PlayerBlockDistance + CollisionRadius && NextPosition.Y < PlayerBlockHeight + Player.Position.Y
                && IsMovingToward(NextPosition, Player.Position))
            {
                Movement = Vector3.Zero;
                MovementSpeed = 0f;
            }
        }

        /// <summary>
        /// MoveChecMonster: a monster moving into another one stops against it.
        /// </summary>
        private void StopBeforeMonsters(List<DungeonMonster> ListMonster)
        {
            Vector3 NextPosition = Position + Movement * MovementSpeed;

            foreach (DungeonMonster OtherMonster in ListMonster)
            {
                if (OtherMonster == this || OtherMonster.IsDead || !OtherMonster.IsAwake)
                {
                    continue;
                }

                Vector2 FlatDistance = new Vector2(OtherMonster.Position.X - NextPosition.X, OtherMonster.Position.Z - NextPosition.Z);
                if (FlatDistance.Length() <= OtherMonster.CollisionRadius + CollisionRadius && NextPosition.Y < OtherMonster.Position.Y + 2f * OtherMonster.CollisionRadius
                    && IsMovingToward(NextPosition, OtherMonster.Position))
                {
                    Movement = Vector3.Zero;
                    MovementSpeed = 0f;
                    return;
                }
            }
        }

        private bool IsMovingToward(Vector3 NextPosition, Vector3 OtherPosition)
        {
            Vector3 Displacement = GetFlatDirection(NextPosition - Position);
            Vector3 Toward = GetFlatDirection(OtherPosition - Position);
            return Vector3.Dot(Displacement, Toward) > 0f;
        }

        /// <summary>
        /// The move of CMonstorUnit::Step: a wall within 10 units ahead stops the monster, otherwise it moves along its movement at its speed.
        /// A falling monster above the ground also drops 0.2 each tick, and its movement becomes the way it really went. Walls then push it out.
        /// </summary>
        private void Move(DungeonCollision Collision)
        {
            if (MovementSpeed == 0f && !Falls)
            {
                return;
            }

            Vector3 Start = Position;
            bool IsFalling = Falls && GroundDistance > 0.0001f;
            bool IsWallAhead = false;

            if (Movement.LengthSquared() > 0.000001f)
            {
                Vector3 ProbeStart = Start + new Vector3(0f, WallProbeHeight, 0f);
                float ProbeLength = WallProbeLength * Movement.Length();
                IsWallAhead = Collision.GetWallDistance(ProbeStart, Vector3.Normalize(Movement), ProbeLength, DungeonCollision.MonsterMode) < ProbeLength;
            }

            if (IsWallAhead && CollisionOffTicks <= 0)
            {
                MovementSpeed = 0f;
            }
            else
            {
                Vector3 Destination = Start + Movement * MovementSpeed;
                if (IsFalling)
                {
                    Destination.Y -= FallStep;
                }

                Position = Destination;

                if (IsFalling)
                {
                    Vector3 Moved = Destination - Start;
                    MovementSpeed = Moved.Length();
                    if (MovementSpeed > 0.000001f)
                    {
                        Movement = Moved / MovementSpeed;
                    }
                }
            }

            Position = Collision.PushOutOfWalls(Position, CollisionRadius, WallCheckHeight, DungeonCollision.MonsterMode);
        }

        /// <summary>
        /// The ground under the monster: it cannot sink below it, a falling monster bounces off it, and one that falls without free fall stands on it.
        /// </summary>
        private void UpdateGround(DungeonCollision Collision)
        {
            GroundDistance = 0f;

            float GroundHeight;
            if (!Collision.GetGroundHeight(Position, GroundProbeHeight, DungeonCollision.MonsterMode, out GroundHeight) || GroundHeight < Position.Y + GroundProbeHeight - GroundProbeDepth)
            {
                return;
            }

            if (Position.Y < GroundHeight)
            {
                Position.Y = GroundHeight;

                if (Falls)
                {
                    Movement.Y = -Movement.Y;
                    if (Movement.Y > 0f)
                    {
                        MovementSpeed *= 0.5f * (2f - Movement.Y);
                        if (MovementSpeed < MinimumBounceSpeed)
                        {
                            MovementSpeed = 0f;
                        }
                    }
                }
            }

            GroundDistance = Position.Y - GroundHeight;

            if (Falls && !HasFreeFall)
            {
                Position.Y = GroundHeight;
            }
        }

        /// <summary>
        /// _SET_ROTATION's turn: the monster turns toward its turn target by its turn speed each tick and stops turning within 3 degrees.
        /// </summary>
        private void UpdateTurn()
        {
            if (TurnSpeed == 0f)
            {
                return;
            }

            float TargetFacing = (float)Math.Atan2(TurnTarget.X - Position.X, TurnTarget.Z - Position.Z);
            float Difference = MathHelper.WrapAngle(TargetFacing - Facing);

            if (Math.Abs(Difference) < TurnSpeed)
            {
                Facing = TargetFacing;
            }
            else
            {
                Facing = MathHelper.WrapAngle(Facing + Math.Sign(Difference) * TurnSpeed);
            }

            if (Math.Abs(MathHelper.WrapAngle(Facing - TargetFacing)) <= TurnTolerance)
            {
                TurnSpeed = 0f;
            }
        }

        /// <summary>
        /// One tick of the monster's motion, then of each model it carries on the same request (CMonstorUnit sets the same motion, speed and
        /// flags on chara[monster][1 to 3] and steps them with the monster). A restart is done once taken.
        /// </summary>
        private void AdvanceMotion()
        {
            if (!BodyMotion.HasMotion(Motion))
            {
                return;
            }

            BodyMotion.Advance(Motion, MotionSpeed, MotionFlags, MotionBlendStep);
            foreach (DungeonMonsterAttachment ActiveAttachment in ListAttachment)
            {
                ActiveAttachment.MotionPlayer.Advance(Motion, MotionSpeed, MotionFlags, MotionBlendStep);
            }

            MotionFlags &= ~MonsterMotionPlayer.MotionFlagRestart;
        }

        private void SetMotion(int NewMotion, float Speed, int Flags)
        {
            LastHitDamage = -1;
            Motion = NewMotion;
            MotionSpeed = Speed;
            MotionFlags = Flags;
        }

        private float GetMotionSpeed(int MotionIndex)
        {
            if (MotionIndex < 0 || MotionIndex >= Definition.ListMotion.Count)
            {
                return -1f;
            }

            return Definition.ListMotion[MotionIndex].Speed;
        }

        private float GetMotionEnd(int MotionIndex)
        {
            if (MotionIndex < 0 || MotionIndex >= Definition.ListMotion.Count)
            {
                return 0f;
            }

            return Definition.ListMotion[MotionIndex].End;
        }

        private static void SwitchTextureGroup(MonsterScriptContext Context, int Group, bool IsEnabled, int MonsterIndex)
        {
            if (MonsterIndex < 0 || MonsterIndex >= MonsterSlotCount || MonsterIndex >= Context.ListMonster.Count)
            {
                return;
            }

            MonsterTextureAnimator TargetAnimator = Context.ListMonster[MonsterIndex].TextureAnimator;
            if (IsEnabled)
            {
                TargetAnimator.Enable(Group);
            }
            else
            {
                TargetAnimator.Disable(Group);
            }
        }

        private DungeonMonster GetListedMonster(MonsterScriptContext Context, int MonsterIndex)
        {
            if (MonsterIndex < 0 || MonsterIndex >= Context.ListMonster.Count)
            {
                return this;
            }

            return Context.ListMonster[MonsterIndex];
        }

        /// <summary>
        /// The external functions of runscript_opcodes.cpp, by the number the script calls them with. Arguments start at FirstArgument on the
        /// machine's stack; results are written through the arguments that refer to the script's variables.
        /// </summary>
        public void CallScriptFunction(MonsterScriptMachine Machine, int Function, int FirstArgument, int ArgumentCount, MonsterScriptContext Context)
        {
            int A = FirstArgument;
            DungeonPlayer Player = Context.Player;
            DungeonMonster OtherMonster;
            Vector3 Target;
            Vector3 Direction;
            int Integer;
            float Single;

            switch (Function)
            {
                case 10: // _GET_DISTANCE
                    Target = Player.Position;
                    if (ArgumentCount != 1)
                    {
                        Target = GetVector(Machine, A);
                        A += 3;
                    }

                    Machine.SetFloat(A, Vector3.Distance(Position, Target));
                    break;

                case 11: // _GET_POSITION
                    Integer = (int)Machine.GetFloat(A);
                    Target = Vector3.Zero;
                    if (Integer == SelfTarget)
                    {
                        Target = Position;
                    }
                    else if (Integer == PlayerTarget)
                    {
                        Target = Player.Position;
                    }

                    SetVector(Machine, A + 1, Target);
                    break;

                case 12: // _SET_ROTATION
                    TurnTarget = GetVector(Machine, A);
                    TurnSpeed = Machine.GetFloat(A + 3);
                    if (TurnSpeed < 0f)
                    {
                        Facing = (float)Math.Atan2(TurnTarget.X - Position.X, TurnTarget.Z - Position.Z);
                        TurnSpeed = 0f;
                    }
                    break;

                case 13: // _CHK_ROTATION
                    Machine.SetInteger(A, BoolToInteger(TurnSpeed == 0f));
                    break;

                case 14: // _CHK_MOVE
                    Machine.SetInteger(A, BoolToInteger(MovementSpeed == 0f));
                    if (ArgumentCount == 2)
                    {
                        Machine.SetFloat(A + 1, Vector3.Distance(Movement, Position));
                    }
                    break;

                case 15: // _CHK_USER_INNER_PRODUCT
                    float MinimumCosine = 1f - Machine.GetInteger(A) / 90f;
                    float MaximumDistance = 100000f;
                    ++A;
                    if (ArgumentCount == 3)
                    {
                        MaximumDistance = Machine.GetFloat(A);
                        ++A;
                    }

                    Direction = GetFlatDirection(Position - Player.Position);
                    Machine.SetInteger(A, BoolToInteger(Vector3.Dot(Forward, Direction) >= MinimumCosine && Vector3.Distance(Position, Player.Position) < MaximumDistance));
                    break;

                case 30: // _GET_VECTOR
                    Direction = Normalize(GetVector(Machine, A) - Position);
                    A += 3;
                    if (ArgumentCount == 7)
                    {
                        Direction = RotateY(Direction, GetSignedRadians(Machine.GetFloat(A)));
                        ++A;
                    }

                    SetVector(Machine, A, Direction);
                    break;

                case 31: // _GET_DIRECTION
                    Single = Facing;
                    if (ArgumentCount == 4)
                    {
                        Single = MathHelper.WrapAngle(Facing + Machine.GetFloat(A) * DegreesToRadians);
                        ++A;
                    }

                    SetVector(Machine, A, RotateY(Vector3.UnitZ, Single));
                    break;

                case 32: // _SET_MOVE
                    Movement = Normalize(GetVector(Machine, A) - Position);
                    MovementSpeed = Machine.GetFloat(A + 3);
                    if (IsSlowed)
                    {
                        MovementSpeed *= SlowSpeedRate;
                    }
                    break;

                case 33: // _CHK_MOVE_INFO
                    Machine.SetInteger(A + 3, BoolToInteger(!IsWallBetween(Context.Collision, Position, GetVector(Machine, A))));
                    break;

                case 34: // _SET_MOVE_CANSEL
                    MovementSpeed = 0f;
                    break;

                case 35: // _SET_ROT_CANSEL
                    TurnSpeed = 0f;
                    break;

                case 36: // _SET_POSITION
                    Position = GetVector(Machine, A);
                    break;

                case 100: // _STATUS_SET_FALL
                    Falls = Machine.GetInteger(A) != 0;
                    break;

                case 101: // _STATUS_SET_MUTEKI
                    InvincibleTicks = Machine.GetInteger(A);
                    break;

                case 102: // _STATUS_SET_ALPHA
                    AlphaStep = Machine.GetFloat(A);
                    break;

                case 103: // _STATUS_CHK_ALPHA
                    bool IsFadingIn = false;
                    if (ArgumentCount == 2)
                    {
                        IsFadingIn = Machine.GetInteger(A) != 0;
                        ++A;
                    }

                    if (IsFadingIn)
                    {
                        Machine.SetInteger(A, BoolToInteger(Alpha >= MaximumAlpha));
                    }
                    else
                    {
                        Machine.SetInteger(A, BoolToInteger(Alpha <= 0f));
                    }
                    break;

                case 104: // _STATUS_SET_DEAD
                    IsDead = true;
                    break;

                case 108: // _STATUS_SET_COL_OFF
                    CollisionOffTicks = Machine.GetInteger(A);
                    break;

                case 109: // _STATUS_GET_LIFE_RATE
                    Machine.SetFloat(A, 100f * HP / MaximumHP);
                    break;

                case 110: // _STATUS_GET_USER_VECTOR
                    bool IsNormalized = false;
                    if (ArgumentCount == 4)
                    {
                        IsNormalized = Machine.GetInteger(A) != 0;
                        ++A;
                    }

                    Single = MathHelper.WrapAngle(Machine.GetFloat(A) * DegreesToRadians);
                    Direction = RotateY(new Vector3(0f, -(float)Math.Sin(Single), (float)Math.Cos(Single)), Player.Facing);
                    if (IsNormalized)
                    {
                        Direction = Normalize(Direction);
                    }

                    SetVector(Machine, A + 1, Direction);
                    break;

                case 112: // _STATUS_GET_HEIGHT
                    Machine.SetFloat(A, GroundDistance);
                    break;

                case 113: // _STATUS_GET_HITDMG_VOL
                    Machine.SetInteger(A, LastHitDamage);
                    break;

                case 114: // _STATUS_GET_MOTION_ID
                    Machine.SetInteger(A, Motion);
                    break;

                case 115: // _STATUS_GET_DMG_ID
                    Machine.SetInteger(A, LastHitId);
                    break;

                case 130: // _SET_BODY_COL
                    AddBodySphere(Machine, A, ArgumentCount);
                    break;

                case 131: // _SET_DMG_COL
                    AddDamageSphere(Machine, A);
                    break;

                case 132: // _SET_DMG_PARA
                    SetDamageParameters(Machine, A, ArgumentCount);
                    break;

                case 134: // _SET_BODY_COL_PARA
                    Integer = Machine.GetInteger(A);
                    if (LastBodySphere != -1 && Integer >= 10)
                    {
                        ListBodySphere[LastBodySphere].SetDamageRate(Integer - 10, Machine.GetInteger(A + 1));
                    }
                    break;

                case 136: // _SET_MOV_COL
                    string MoveFrame = Machine.GetString(A);
                    if (ListMoveSphere.Count < MaximumMoveSphereCount && Model.HasNode(MoveFrame))
                    {
                        ListMoveSphere.Add(new MonsterSphere(MoveFrame, Machine.GetFloat(A + 1), 0f, 0f));
                    }
                    break;

                case 180: // _GET_RAND
                    Machine.SetInteger(A + 1, (int)(Machine.GetInteger(A) * Context.MonsterRandom.NextDouble()));
                    break;

                case 181: // _GET_RANDF
                    Machine.SetFloat(A + 1, (int)(Machine.GetFloat(A) * Context.MonsterRandom.NextDouble()));
                    break;

                case 182: // _SIN_DEG
                    Machine.SetFloat(A + 1, (float)Math.Sin(Machine.GetFloat(A) * DegreesToRadians));
                    break;

                case 183: // _COS_DEG
                    Machine.SetFloat(A + 1, (float)Math.Cos(Machine.GetFloat(A) * DegreesToRadians));
                    break;

                case 200: // _SET_MOTION
                    SetScriptMotion(this, Machine, A, ArgumentCount);
                    if (IsSlowed)
                    {
                        MotionSpeed *= SlowSpeedRate;
                    }
                    break;

                case 201: // _CHK_MOTION_FRM
                    float MotionEnd = GetMotionEnd(Motion);
                    Machine.SetInteger(A, BoolToInteger(!(BodyMotion.MotionFrame < MotionEnd - 1f) && BodyMotion.MotionFrame < MotionEnd));
                    if (ArgumentCount == 2)
                    {
                        Machine.SetFloat(A + 1, BodyMotion.MotionFrame);
                    }
                    break;

                case 202: // _GET_MOTION_FRM
                    Machine.SetFloat(A, BodyMotion.MotionFrame);
                    break;

                case 203: // _SET_MOTION_FRM
                    BodyMotion.MotionFrame = Machine.GetFloat(A);
                    break;

                case 206: // _SET_COLLISION_WIDTH
                    CollisionRadius = Machine.GetFloat(A);
                    break;

                case 207: // _GET_NEAR_MONSTER
                    SetNearMonster(Machine, A, Context.ListMonster);
                    break;

                case 208: // _GET_STATUS_BIN2
                    Machine.SetInteger(A, AngerTicks);
                    break;

                case 209: // _SET_BIN2
                    AngerTicks = Machine.GetInteger(A);
                    break;

                case 210: // _GET_CHR_ID
                    Machine.SetInteger(A, Player.Character.Number);
                    break;

                case 211: // _GET_COL_HIT_ID
                    Machine.SetInteger(A, HitBodySphere);
                    break;

                case 212: // _GET_SCRIPT_ID
                    Machine.SetInteger(A, Context.ListMonster.IndexOf(this));
                    break;

                case 213: // _GET_MONSTOR_POS
                    SetVector(Machine, A + 1, GetListedMonster(Context, Machine.GetInteger(A)).Position);
                    break;

                case 214: // _GET_MONSTOR_FRM
                    Machine.SetFloat(A + 1, GetListedMonster(Context, Machine.GetInteger(A)).BodyMotion.MotionFrame);
                    break;

                case 215: // _SET_MONSTOR_POS
                    GetListedMonster(Context, Machine.GetInteger(A)).Position = GetVector(Machine, A + 1);
                    break;

                case 216: // _SET_MONSTOR_MOVE
                    OtherMonster = GetListedMonster(Context, Machine.GetInteger(A));
                    OtherMonster.Movement = Normalize(GetVector(Machine, A + 1) - OtherMonster.Position);
                    OtherMonster.MovementSpeed = Machine.GetFloat(A + 4);
                    break;

                case 217: // _SET_MONSTOR_LINK_MOVE
                    OtherMonster = GetListedMonster(Context, Machine.GetInteger(A));
                    DungeonMonster LeaderMonster = GetListedMonster(Context, Machine.GetInteger(A + 1));
                    OtherMonster.Movement = LeaderMonster.Movement;
                    OtherMonster.MovementSpeed = LeaderMonster.MovementSpeed;
                    break;

                case 218: // _SET_MONSTOR_MOVE_CANSEL
                    GetListedMonster(Context, Machine.GetInteger(A)).MovementSpeed = 0f;
                    break;

                case 219: // _SET_MONSTOR_MOTION
                    OtherMonster = GetListedMonster(Context, Machine.GetInteger(A));
                    SetScriptMotion(OtherMonster, Machine, A + 1, ArgumentCount - 1);
                    break;

                case 220: // _SET_GLOBAL_INT
                    Context.ArrayGlobalInteger[Machine.GetInteger(A)] = Machine.GetInteger(A + 1);
                    break;

                case 221: // _GET_GLOBAL_INT
                    Machine.SetInteger(A + 1, Context.ArrayGlobalInteger[Machine.GetInteger(A)]);
                    break;

                case 204: // _SET_STATUS_CHANGE (kind, weight, monster): that monster's share of an element's damage, kinds past 0 to 4 taken as 0.
                    int RatedMonster = Machine.GetInteger(A + 2);
                    if (RatedMonster >= 0 && RatedMonster < MonsterSlotCount && RatedMonster < Context.ListMonster.Count)
                    {
                        int ElementKind = Machine.GetInteger(A);
                        if (ElementKind < 0 || ElementKind >= ElementRateCount)
                        {
                            ElementKind = 0;
                        }

                        Context.ListMonster[RatedMonster].ArrayElementRate[ElementKind] = Machine.GetInteger(A + 1);
                    }
                    break;

                case 223: // _SET_ROTATION_X: the turn target, then the turn about X toward it, -atan2(dy, dz) from the monster.
                    TurnTarget = GetVector(Machine, A);
                    Pitch = -(float)Math.Atan2(TurnTarget.Y - Position.Y, TurnTarget.Z - Position.Z);
                    break;

                case 250: // _SET_REFERENCE (monster, frame): this monster hangs from that monster's frame and follows it.
                    int ReferencedSlot = Machine.GetInteger(A);
                    if (ReferencedSlot >= 0 && ReferencedSlot < Context.ListMonster.Count && Context.ListMonster[ReferencedSlot] != this)
                    {
                        ReferenceMonster = Context.ListMonster[ReferencedSlot];
                        ReferenceFrameName = Machine.GetString(A + 1);
                        FollowReference();
                    }
                    break;

                case 251: // _DEL_REFERENCE (monster): that monster lets go of the frame it hung from, standing where it was.
                    int ReleasedSlot = Machine.GetInteger(A);
                    if (ReleasedSlot >= 0 && ReleasedSlot < Context.ListMonster.Count)
                    {
                        Context.ListMonster[ReleasedSlot].ReleaseReference();
                    }
                    break;

                case 252: // _LOOKAT: one of the monster's axes at the point; the beams aim their Z (axis 2), turned about Y then X.
                    TurnTarget = GetVector(Machine, A);
                    if (Machine.GetInteger(A + 3) == LookAtZAxis)
                    {
                        Vector3 LookDirection = TurnTarget - Position;
                        Facing = (float)Math.Atan2(LookDirection.X, LookDirection.Z);
                        Pitch = -(float)Math.Atan2(LookDirection.Y, Math.Sqrt(LookDirection.X * LookDirection.X + LookDirection.Z * LookDirection.Z));
                    }
                    else if (!ListUnknownScriptFunction.Contains(Function))
                    {
                        ListUnknownScriptFunction.Add(Function);
                    }
                    break;

                case 222: // _GET_OBJ_POS
                    PoseModel();
                    SetVector(Machine, A + 1, GetFramePosition(Machine.GetString(A)));
                    break;

                case 224: // _SET_MOTION_CHANGE_STEP
                    MotionBlendStep = Machine.GetFloat(A);
                    break;

                case 225: // _GET_MONSTOR_VECTOR
                    OtherMonster = GetListedMonster(Context, Machine.GetInteger(A));
                    Direction = Normalize(GetVector(Machine, A + 1) - OtherMonster.Position);
                    A += 4;
                    if (ArgumentCount == 8)
                    {
                        Direction = RotateY(Direction, GetSignedRadians(Machine.GetFloat(A)));
                        ++A;
                    }

                    SetVector(Machine, A, Direction);
                    break;

                case 228: // _STATUS_SET_LIFE
                    HP = (int)(MaximumHP * Machine.GetFloat(A));
                    break;

                case 242: // _SET_GRAVITY
                    HasFreeFall = Machine.GetInteger(A) != 0;
                    break;

                case 244: // _SET_GUARD_FRAME
                    if (ListGuardStartFrame.Count < MaximumGuardCount)
                    {
                        ListGuardStartFrame.Add((int)Machine.GetFloat(A));
                        ListGuardEndFrame.Add((int)Machine.GetFloat(A + 1));
                    }
                    break;

                case 245: // _GUARD_SEARCH
                    Direction = GetFlatDirection(Position - Player.Position);
                    if (Vector3.Dot(Player.InputDirection, Direction) >= GuardFacingDot)
                    {
                        Player.TicksSinceAttack = AttackLongAgoTicks;
                    }

                    Machine.SetInteger(A, Player.TicksSinceAttack);
                    Machine.SetFloat(A + 1, Vector3.Distance(Player.Position, Position));
                    Machine.SetInteger(A + 2, Player.Character.Number);
                    break;

                case 246: // _GET_MOVE_VEC
                    SetVector(Machine, A, Vector3.Zero);
                    break;

                case 247: // _PUSH_IGLOBAL
                    Integer = Machine.GetInteger(A);
                    if (Integer >= 0 && Integer < IntegerGlobalCount)
                    {
                        ArrayIntegerGlobal[Integer] = Machine.GetInteger(A + 1);
                    }
                    break;

                case 248: // _POP_IGLOBAL
                    Integer = Machine.GetInteger(A);
                    if (Integer >= 0 && Integer < IntegerGlobalCount)
                    {
                        Machine.SetInteger(A + 1, ArrayIntegerGlobal[Integer]);
                    }
                    break;

                case 249: // _GET_USER_STATUS
                    Machine.SetInteger(A + 1, 0);
                    break;

                case 111: // _RUN_SCRIPT
                    RequestedEvent = Machine.GetInteger(A);
                    break;

                case 133: // _SET_SHOT
                    RequestShot(Machine, 0, A, ArgumentCount);
                    break;

                case 229: // _SET_SHOT2
                    RequestShot(Machine, 1, A, ArgumentCount);
                    break;

                case 116: // _STATUS_SET_LOCKON_DIST
                case 226: // _SET_LOCKON_DIST
                    LockOnRange = Machine.GetFloat(A);
                    break;

                case 118: // _STATUS_SET_LOCKON_TRG
                    SetLockOnFrame(Machine, A, ArgumentCount);
                    break;

                case 227: // _SET_LOCKON_SW
                    CanBeLockedOn = Machine.GetInteger(A) != 0;
                    break;

                case 140: // _SET_SND_FRM
                    SetSoundWindow(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetInteger(A + 2));
                    break;

                case 141: // _SET_SND_NOW
                    Context.Sounds.Play(Machine.GetInteger(A));
                    break;

                case 142: // _STOP_SND_NOW
                    Context.Sounds.Stop(Machine.GetInteger(A), 0);
                    break;

                case 230: // _SET_LOOP_SND
                    LoopSoundStart = Machine.GetFloat(A);
                    LoopSoundEnd = Machine.GetFloat(A + 1);
                    LoopSoundLength = Machine.GetInteger(A + 2);
                    LoopSoundNumber = Machine.GetInteger(A + 3);
                    break;

                case 231: // _STOP_LOOP_SND
                    if (LoopSoundNumber != NoSound)
                    {
                        Context.Sounds.Stop(LoopSoundNumber, LoopSoundVoice);
                        LoopSoundNumber = NoSound;
                    }
                    break;

                case 232: // _DEL_LOOP_SND, the sound goes on without the monster
                    LoopSoundNumber = NoSound;
                    break;

                case 105: // _STATUS_SET_PALLET
                    SetPalette(Machine, A, ArgumentCount);
                    break;

                case 106: // _STATUS_SET_CLIPLEVEL
                    ClipDistance = Machine.GetFloat(A);
                    break;

                case 117: // _STATUS_SET_SHADOW_LEN
                    _ShadowLength = Machine.GetFloat(A);
                    break;

                case 253: // _SET_SHADOW_FLAG
                    IsShadowEnabled = Machine.GetInteger(A) != 0;
                    break;

                case 107: // _STATUS_SET_EVENT
                    break;

                case 205: // _SET_TEX_ANIME_SW (anime_no, enable, monster_no): TexAnimeOn or TexAnimeOff on that monster, nothing past the 16th.
                    SwitchTextureGroup(Context, Machine.GetInteger(A), Machine.GetInteger(A + 1) != 0, Machine.GetInteger(A + 2));
                    break;

                default:
                    if (!ListUnknownScriptFunction.Contains(Function))
                    {
                        ListUnknownScriptFunction.Add(Function);
                    }
                    break;
            }
        }

        /// <summary>
        /// _SET_MOTION and _SET_MONSTOR_MOTION: a motion at its normal speed, at a speed of its own, or with a speed and flags.
        /// A speed of 0 or less keeps the normal speed.
        /// </summary>
        private static void SetScriptMotion(DungeonMonster TargetMonster, MonsterScriptMachine Machine, int FirstArgument, int ArgumentCount)
        {
            int NewMotion = Machine.GetInteger(FirstArgument);

            switch (ArgumentCount)
            {
                case 1:
                    TargetMonster.SetMotion(NewMotion, TargetMonster.GetMotionSpeed(NewMotion), 0);
                    break;

                case 2:
                    TargetMonster.SetMotion(NewMotion, Machine.GetFloat(FirstArgument + 1), 0);
                    break;

                case 3:
                    TargetMonster.SetMotion(NewMotion, Machine.GetFloat(FirstArgument + 1), Machine.GetInteger(FirstArgument + 2));
                    break;
            }
        }

        /// <summary>
        /// _STATUS_SET_PALLET: a flash toward the colour given, or without one toward the colour of the last hit's element, for a number of
        /// cycles at a step per tick, starting from none of it.
        /// </summary>
        private void SetPalette(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ArgumentCount == PaletteArgumentCountWithColor)
            {
                PaletteTarget = GetVector(Machine, A);
                A += 3;
            }
            else
            {
                PaletteTarget = ArrayElementColor[HitElement];
            }

            PaletteCycles = Machine.GetInteger(A);
            PaletteStep = Machine.GetFloat(A + 1);
            PaletteBlend = 0f;
        }

        /// <summary>
        /// _STATUS_SET_LOCKON_TRG: the cursor moves to a frame of the model, with its own scale when given; a frame the model lacks changes nothing.
        /// </summary>
        private void SetLockOnFrame(MonsterScriptMachine Machine, int FirstArgument, int ArgumentCount)
        {
            string FrameName = Machine.GetString(FirstArgument);
            float ScaleX = 1f;
            float ScaleY = 1f;

            if (ArgumentCount == LockOnScaleArgumentCount)
            {
                ScaleX = Machine.GetFloat(FirstArgument + 1);
                ScaleY = Machine.GetFloat(FirstArgument + 2);
            }

            if (Model == null || !Model.HasNode(FrameName))
            {
                return;
            }

            LockOnFrameName = FrameName;
            LockOnScaleX = ScaleX;
            LockOnScaleY = ScaleY;
        }

        private void AddBodySphere(MonsterScriptMachine Machine, int FirstArgument, int ArgumentCount)
        {
            string FrameName = Machine.GetString(FirstArgument);
            float Radius = Machine.GetFloat(FirstArgument + 1);
            float StartFrame = 0f;
            float EndFrame = 0f;

            if (ArgumentCount == 4)
            {
                StartFrame = Machine.GetFloat(FirstArgument + 2);
                EndFrame = Machine.GetFloat(FirstArgument + 3);
            }

            LastBodySphere = -1;
            if (ListBodySphere.Count < MaximumBodySphereCount && Model.HasNode(FrameName))
            {
                LastBodySphere = ListBodySphere.Count;
                ListBodySphere.Add(new MonsterSphere(FrameName, Radius, StartFrame, EndFrame));
            }
        }

        private void AddDamageSphere(MonsterScriptMachine Machine, int FirstArgument)
        {
            string FrameName = Machine.GetString(FirstArgument);

            LastDamageSphere = -1;
            if (ListDamageSphere.Count < MaximumDamageSphereCount && Model.HasNode(FrameName))
            {
                LastDamageSphere = ListDamageSphere.Count;
                ListDamageSphere.Add(new MonsterSphere(FrameName, Machine.GetFloat(FirstArgument + 1), Machine.GetFloat(FirstArgument + 2), Machine.GetFloat(FirstArgument + 3)));
            }
        }

        private void SetDamageParameters(MonsterScriptMachine Machine, int FirstArgument, int ArgumentCount)
        {
            if (LastDamageSphere == -1)
            {
                return;
            }

            MonsterSphere ActiveSphere = ListDamageSphere[LastDamageSphere];
            ActiveSphere.Damage = Machine.GetInteger(FirstArgument);
            ActiveSphere.Flags = Machine.GetInteger(FirstArgument + 1);
            ActiveSphere.Kind = Machine.GetInteger(FirstArgument + 2);
            ActiveSphere.PushAngle = 0f;

            if (ActiveSphere.Kind == KnockDownKind && ArgumentCount == 4)
            {
                ActiveSphere.PushAngle = Machine.GetFloat(FirstArgument + 3);
            }
        }

        private void SetNearMonster(MonsterScriptMachine Machine, int FirstArgument, List<DungeonMonster> ListMonster)
        {
            float NearestDistance = NearMonsterDistance;
            Vector3 NearestPosition = Vector3.Zero;
            int NearestIndex = -1;

            for (int M = 0; M < ListMonster.Count; ++M)
            {
                DungeonMonster OtherMonster = ListMonster[M];
                if (OtherMonster == this || OtherMonster.IsDead || !OtherMonster.IsAwake)
                {
                    continue;
                }

                float Distance = Vector3.Distance(Position, OtherMonster.Position);
                if (Distance < NearestDistance)
                {
                    NearestDistance = Distance;
                    NearestPosition = OtherMonster.Position;
                    NearestIndex = M;
                }
            }

            SetVector(Machine, FirstArgument, NearestPosition);
            Machine.SetInteger(FirstArgument + 3, NearestIndex);
        }

        /// <summary>
        /// CheckHit along a straight line 5 units above the ground, as _CHK_MOVE_INFO looks for a wall between the monster and a point.
        /// </summary>
        private static bool IsWallBetween(DungeonCollision Collision, Vector3 From, Vector3 To)
        {
            Vector3 Line = To - From;
            float Length = Line.Length();
            if (Length < 0.000001f)
            {
                return false;
            }

            Vector3 Start = From + new Vector3(0f, WallProbeHeight, 0f);
            return Collision.GetWallDistance(Start, Line / Length, Length, DungeonCollision.MonsterMode) < Length;
        }

        private static Vector3 GetVector(MonsterScriptMachine Machine, int FirstArgument)
        {
            return new Vector3(Machine.GetFloat(FirstArgument), Machine.GetFloat(FirstArgument + 1), Machine.GetFloat(FirstArgument + 2));
        }

        private static void SetVector(MonsterScriptMachine Machine, int FirstArgument, Vector3 Value)
        {
            Machine.SetFloat(FirstArgument, Value.X);
            Machine.SetFloat(FirstArgument + 1, Value.Y);
            Machine.SetFloat(FirstArgument + 2, Value.Z);
        }

        private static Vector3 RotateY(Vector3 Direction, float Angle)
        {
            return Vector3.Transform(Direction, Matrix.CreateRotationY(Angle));
        }

        private static Vector3 Normalize(Vector3 Direction)
        {
            if (Direction.LengthSquared() > 0.000001f)
            {
                Direction.Normalize();
            }

            return Direction;
        }

        private static Vector3 GetFlatDirection(Vector3 Direction)
        {
            Direction.Y = 0f;
            return Normalize(Direction);
        }

        /// <summary>
        /// A degree angle as the game reads it for _GET_VECTOR: 180 and above count down from 360.
        /// </summary>
        private static float GetSignedRadians(float Degrees)
        {
            if (Degrees >= 180f)
            {
                Degrees -= 360f;
            }

            return Degrees * DegreesToRadians;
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
