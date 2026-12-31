using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Toan on a dungeon floor: moving, the five-hit combo with its action gauge, its charge, getting hurt and thirst.
    /// Values follow movechara.cpp, charakey.cpp and dngstatusdata.cpp, one update per game tick (60 per second).
    /// </summary>
    public class DungeonPlayer
    {
        /// <summary>
        /// Charging is ToanKey_Play's action 14, JumpAttacking its actions 15 to 17 and 25, SpinAttacking its action 24.
        /// </summary>
        /// <summary>
        /// Shooting is Xiao's slingshot (BattleActionPlay_Jinn), Casting Ruby's magic (BattleActionPlay_Ruby), Firing Osmond's gun
        /// (BattleActionPlay_Ozumond and its _H and _F kinds).
        /// </summary>
        public enum PlayerStates
        {
            Free, Attacking, Charging, JumpAttacking, SpinAttacking, Shooting, Casting, Firing, Aiming, Throwing, Drinking, Guarding, Hurt, Down, Dead,
            InScene
        }

        /// <summary>
        /// The steps of a ranged attack: drawing or casting (motion 11), holding (Xiao's drawn slingshot, Ruby's charge), letting go.
        /// </summary>
        public enum AttackPhases { Starting, Holding, Releasing }

        /// <summary>
        /// The jumping cut: the leap (action 15), the hang at the top (action 16), the cut (action 3), the fall (action 25) and the landing (action 17).
        /// </summary>
        public enum JumpPhases { Rising, Hanging, Striking, Falling, Landing }

        /// <summary>
        /// The guard (action 6): raising it (action 8), holding it (action 9, guard_mode 5) and lowering it (action 10).
        /// </summary>
        public enum GuardPhases { Raising, Holding, Lowering }

        /// <summary>
        /// The status ailments, with the game's bits (StatusAilment). One timer counts down for freeze and stamina.
        /// </summary>
        [Flags]
        public enum Ailments { None = 0, Freeze = 0x04, Stamina = 0x08, Poison = 0x10, Curse = 0x20, Goo = 0x40 }

        /// <summary>
        /// What a hit does to Toan beside its damage: the game's bits of the hit's flags, which a monster's damage sphere takes from
        /// _SET_DMG_PARA and a shot from its effect table (BtCheckDamageProc). See ApplyHitEffects.
        /// </summary>
        [Flags]
        public enum HitEffects
        {
            None = 0,
            Freeze = 0x100,
            Poison = 0x200,
            Curse = 0x400,
            Goo = 0x800,
            Stamina = 0x1000,
            StealsMoney = 0x40000,
            HalvesHP = 0x80000,
            SureFreeze = 0x100000,
        }

        public const float TicksPerSecond = 60f;

        /// <summary>
        /// BtSetStatusErr: freeze lasts 300 ticks, stamina 1800.
        /// </summary>
        public const int FreezeTicks = 300;
        public const int StaminaTicks = 1800;

        /// <summary>
        /// BtStatusErrStep: poison takes 4% of the maximum HP once every 180 ticks.
        /// </summary>
        public const int PoisonCycleTicks = 180;
        public const double PoisonRate = 0.04;

        /// <summary>
        /// The dungeon messages a hit can bring (dunmsd00, messages 0xB5, 0xB9, 0xBA, 0xBB and 0xB7).
        /// </summary>
        public const string MoneyStolenMessage = "Money stolen. Stolen money may be returned once you defeat the enemy who mugged you.";
        public const string CursedMessage = "Cursed. Cannot exchange equipped weapon.";
        public const string GooeyMessage = "In Gooey State. Moving speed decreases.";
        public const string PoisonedMessage = "Poisoned. Health deteriorates gradually over time.";
        public const string AmuletRippedMessage = "\" ripped and lost its effect.";

        /// <summary>
        /// setUnitAmbientAnime's speeds: how many ticks a flash of colour takes to rise and fall back, after a blow, another hit, a fall off
        /// Dran's floor, and a drink, a meal or Revival Powder.
        /// </summary>
        public const float BlowFlashTicks = 160f;
        public const float HitFlashTicks = 80f;
        public const float FallFlashTicks = 120f;
        public const float RecoveryFlashTicks = 64f;

        /// <summary>
        /// BtCheckDamageProc's HUD shake: 15 ticks after a blow (hit kind 3), 25 after another hit, to a random -8 to 7 each tick.
        /// </summary>
        public const int BlowHudShakeTicks = 15;
        public const int HitHudShakeTicks = 25;
        private const int HudShakeRange = 16;
        private const int HudShakeLow = 8;

        /// <summary>
        /// The ground kind over a drop, where a hovering character is kept from changing and OK warns of a fall.
        /// </summary>
        public const int DropGroundKind = 10;

        /// <summary>
        /// GAME_TASK_CHARA_CHANGED: setUnitAmbientAnime(90, 1, 250, 250, 250) after a change from the menu; after a change from a fallen
        /// character, (160, 1, 255, 0, 0) and 0xA0 invincible frames.
        /// </summary>
        public const float ChangeFlashTicks = 90f;
        public const float StandInFlashTicks = 160f;
        public const int StandInInvincibleTicks = 0xA0;

        /// <summary>
        /// The colours of those flashes, added to the ambient light: red when Toan is hurt, blue when something does him good.
        /// </summary>
        public static readonly Vector3 HurtFlashColor = new Vector3(255f, 0f, 0f);
        public static readonly Vector3 RecoveryFlashColor = new Vector3(0f, 122f, 208f);
        public static readonly Vector3 ChangeFlashColor = new Vector3(250f, 250f, 250f);

        /// <summary>
        /// unitAmbientAnime adds a flash's colour to an ambient light of 64, whatever the floor's.
        /// </summary>
        public static readonly Vector3 FlashBaseAmbient = new Vector3(64f, 64f, 64f);

        public const int MaximumDefense = 99;

        private const float StanceKeySpeed = 0.5f;
        private const float StanceSpeed = 0.2f;
        private const float StrafeKeySpeed = 0.6f;
        private const float StrafeBaseSpeed = 0.2f;
        private const float StrafeFrontAngle = 1.2f;
        private const float StrafeBackAngle = 2.6f;
        private const float GuardTurnKeySpeed = 0.8f;
        private const float GuardRaiseEndMargin = 1f;
        private const float GuardLowerEndMargin = 1.5f;
        private const float GuardWalkKeySpeed = 0.3f;
        private const float GuardWalkBaseSpeed = 0.2f;
        private const float GuardWalkRate = 0.4f;
        private const float GuardWalkMinimumStick = 0.1f;
        private const float BlockedBlowPushRate = 0.1f;
        private const float BlockedHitPushRate = 0.5f;
        private const float JumpSpeed = 2f;
        private const float JumpStrikeFallSpeed = 0.4f;
        private const float JumpLandingGap = 2f;
        private const int HitPointMarkCount = 16;

        /// <summary>
        /// The eye camera (EyeCamera): the stick turns the view by 0.02 a tick; the pitch, which tilts the view down as it grows, rises with
        /// the stick pushed up only below 0.65 and falls only above -1, so it may pass them by one step. The eye is 1.5 below the top of the
        /// character's height.
        /// </summary>
        private const float EyeTurn = 0.02f;
        private const float EyeLowestLook = 0.65f;
        private const float EyeHighestLook = -1f;

        /// <summary>
        /// Osmond's gun kinds, named in full: the player's Weapon field hides the type here.
        /// </summary>
        private const Weapon.GunKinds HeavyGun = global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.GunKinds.Heavy;
        private const Weapon.GunKinds FlameGun = global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.GunKinds.Flame;

        /// <summary>
        /// A blended motion change (CCharacter::Step, SetMotionEX) adds 0.1 a tick (CommandMOTION_END) and holds the motion's time meanwhile.
        /// The run (1) and motion 2 then start as far through as the motion left was, two keys on (NextMotionTime_GET_EX).
        /// </summary>
        private const float MotionBlendStep = 0.1f;
        private const int FirstPhaseMatchedMotion = 1;
        private const int LastPhaseMatchedMotion = 2;
        private const float PhaseMatchedKeyShift = 2f;
        private const float DrinkChimeKeys = 10f;
        private const float DrinkKeyWindow = 0.3f;
        private const float DrinkEndMargin = 1f;
        private const float AimStartDistance = 30f;
        private const float AimMinimumDistance = 30f;
        private const float AimMaximumDistance = 120f;
        private const float SpeedBoostRunSpeed = 3f;
        private const float SpeedBoostAmbient = 96f;
        private const float SpeedPulseStep = 0.09817477f;
        private const float TurnSpeed = MathHelper.Pi / 12f;
        private const float Gravity = 0.1f;
        private const float MaximumFallSpeed = 10f;

        /// <summary>
        /// EdMoveChara: the steps of a town (1.6) and of its houses, the fastest fall there, the floor every house has at 0 and the depth below a town
        /// from which the player comes back above it.
        /// </summary>
        private const float TownRunSpeed = 1.6f;
        private const float HouseRunSpeed = 1f;

        /// <summary>
        /// EdMoveChara: a stick pushed no further than this walks (motion 2), at 0.8 times 0.2 plus the push, up to 0.85 keys a tick.
        /// </summary>
        private const float TownRunStick = 0.85f;
        private const int TownWalkMotion = 2;
        private const float TownWalkRate = 0.8f;
        private const float TownWalkBase = 0.2f;
        private const float MaximumTownWalkSpeed = 0.85f;
        private const float MaximumTownFallSpeed = 4f;
        private const float HouseFloorHeight = 0f;
        private const float TownDepth = -1000f;
        private const float TownReturnHeight = 1000f;
        private const float BlockedFallSpeed = 2f;
        private const float MaximumGauge = 100f;
        private const int HurtRecoilTicks = 80;
        private const int BlowRecoilTicks = 160;
        private const float DownPushDecay = 0.018f;
        private const float DownPushSpeed = 1.2f;
        private const float ThirstPerTick = 0.003f;
        private const float ThirstPerDungeon = 0.2f;
        private const int DryDamageTicks = 120;
        private const int HealWeaponTicks = 240;
        private const int AttackLongAgoTicks = 3600;
        private const int BlockedSoundTicks = 30;
        private const float DeathKeySpeed = 0.2f;
        private const float KnockedOutEndKeys = 2f;
        private const float WarningWHP = 10f;

        /// <summary>
        /// How much harder the monsters hit: more than 1 in hard mode.
        /// </summary>
        public static float MonsterStrength = 1f;
        private const int WarningTicksPerWHP = 10;
        private const int MinimumWarningTicks = 10;
        private const int FootStepWaitTicks = 5;
        private const float FootStepNear = 50f;
        private const float FootStepFar = 300f;
        private const int AilmentChance = 65;
        private const int TheftChance = 20;
        private const int TheftMinimumMoney = 10;
        private const int TheftShare = 5;
        private const float GooMoveRate = 0.5f;
        private const float GooGaugeRate = 0.5f;
        private const float StaminaGaugeRate = 2f;
        private const int StaminaDefenseRate = 2;

        private static readonly Vector3 FrozenColor = new Vector3(127.5f, 127.5f, 127.5f);
        private static readonly Vector3 GooeyColor = new Vector3(50f, 75f, 127.5f);
        private static readonly Vector3 PoisonedColor = new Vector3(47f, 0.5f, 63.75f);
        private static readonly Vector3 StrongColor = new Vector3(127.5f, 80f, 15f);


        public readonly PlayerCharacter Character;
        public Vector3 Position;
        public float Facing;
        public PlayerStates State;
        public int Motion;
        public float MotionTime;
        public int HP;
        public int MaximumHP;
        public int Defense;
        public float Water;
        public float MaximumWater;

        /// <summary>
        /// hud_shake_frames and hud_shake_y: a hit shakes the HUD's top 25 ticks, a blow 15, each tick to a random -8 to 7. The last offset stays
        /// once the shake ends, until the next floor starts (ResetStatusInfo).
        /// </summary>
        public int HudShakeTicks;
        public int HudShakeY;

        /// <summary>
        /// The angle the character's spinning frame stands at (motionDrive's static y for the propeller atop Osmond's antenna), kept by the character.
        /// </summary>
        public float SpinAngle;

        /// <summary>
        /// Set while the floor is a thirst zone (RES_LIMIT_ZONE_THIRST): water drains five times as fast.
        /// </summary>
        public bool IsInThirstZone;

        /// <summary>
        /// The dungeon's number in the game (selectMapNo), which makes the water drain faster in later dungeons.
        /// </summary>
        public int DungeonNumber;
        public float Gauge;
        public int Money;
        public Ailments ActiveAilments;
        public int AilmentTicks;
        public OwnedWeapon Weapon;
        public int RecoilTicks;
        public int SwingId;

        /// <summary>
        /// Ticks since the last swing started, up to 3600. Guarding monsters read it through _GUARD_SEARCH.
        /// </summary>
        public int TicksSinceAttack;

        /// <summary>
        /// The movement wanted this tick, already turned by the camera.
        /// </summary>
        public Vector3 InputDirection;

        /// <summary>
        /// Where a thrown item is aimed at, on Toan's height.
        /// </summary>
        public Vector3 AimPosition;

        /// <summary>
        /// True on the tick the thrown item leaves Toan's hand.
        /// </summary>
        public bool IsThrowReleased;

        /// <summary>
        /// True on the tick Toan finishes drinking: the drink takes effect then.
        /// </summary>
        public bool IsDrinkFinished;

        /// <summary>
        /// While Toan is locked on, he faces the monster standing at LockOnPosition, side-steps at the stick's speed instead of running,
        /// and monsters block him as if everyone stood on the ground. Set both before Update.
        /// </summary>
        public bool IsLockedOn;
        public Vector3 LockOnPosition;

        /// <summary>
        /// Set by the screen while the lock-on holds a monster outside the eye view (lockOnTargetFlag, CharaMainHandViewFlag 0): the look
        /// frame leans toward LookTarget, the target's lock-on point (BtActStatus.target_position).
        /// </summary>
        public bool IsLookingAtTarget;
        public Vector3 LookTarget;

        /// <summary>
        /// The guard button held this tick. Toan guards with it only while locked on. Set before Update.
        /// </summary>
        public bool IsGuardHeld;

        /// <summary>
        /// The attack button held this tick: held through the end of the first swing, it charges. Set before Update.
        /// </summary>
        public bool IsAttackHeld;

        /// <summary>
        /// Dran's Feather at work this tick (BtBySpeedFlag): Toan runs at 3 instead of 1.45 while free, and pulses blue. Set before Update.
        /// </summary>
        public bool IsSpeedBoosted;
        private float SpeedPulse;

        /// <summary>
        /// The skill that lets the last level of the charge build (skill_owned[0]). The game grants it only through its story script (_SSKILL_GET).
        /// </summary>
        public bool HasChargeSkill;

        /// <summary>
        /// The level the charge reached: 0 before its first, then one more for each of the character's charge times it held through.
        /// </summary>
        public int ChargeLevel;

        /// <summary>
        /// For the powers of the weapons (WeaponPowers): the ticks a full magic charge has been held, how many times its damage it does, the ticks spent
        /// on floors, and whether a monster just hurt the player.
        /// </summary>
        public int OverchargeTicks;
        public float ChargeDamageRate;
        public int PowerTicks;
        public bool WasHurt;

        /// <summary>
        /// The wear the weapon takes on the tick a charge is let loose, against no monster's hardness (SwordDmgCheck1), or 0.
        /// </summary>
        public float ReleaseWear;

        /// <summary>
        /// gauge_exhausted: Osmond's machine gun or flame emptied the gauge; they cannot fire again before it is full.
        /// </summary>
        public bool IsGaugeExhausted;

        /// <summary>
        /// True on the tick Osmond lets go of his flame (OzumondFire.Rset): the bar of fire hides at once. An empty gauge lets it fade instead.
        /// </summary>
        public bool IsFlameCut;

        /// <summary>
        /// True on the tick Osmond's flame lights (OzumondFire.Init), 8 ticks after he pulls the trigger.
        /// </summary>
        public bool IsFlameLighting;

        /// <summary>
        /// True on the tick Ungaga's charge ends (NowMainEffect->EndEffect): his spirits still flying burst.
        /// </summary>
        public bool AreShotsEnded;

        /// <summary>
        /// True on the tick a charge starts holding its effect on the character's frame (Ruby's, Set with SetLoop at key 126).
        /// </summary>
        public bool IsChargeOrbLighting;

        /// <summary>
        /// True once the charge's shot left: its held effect is put out (OffEffect at 216 or 216.5).
        /// </summary>
        private bool IsChargeOrbSpent;

        public AttackPhases AttackPhase;

        /// <summary>
        /// The eye camera (R2): the character, hidden, stands still while the view turns; Xiao, Ruby and Osmond shoot along it. EyeYaw is the
        /// way the view faces, as Facing; EyePitch tilts it down as it grows.
        /// </summary>
        public bool IsFirstPerson;
        public float EyeYaw;
        public float EyePitch;

        /// <summary>
        /// The character's shots whose key its attack reached this tick, for the screen to fire.
        /// </summary>
        public readonly List<PlayerShotStep> ListFiredShotStep;

        public JumpPhases JumpPhase;
        public GuardPhases GuardPhase;

        /// <summary>
        /// The game's action_no is 9: blows are blocked. Holding the guard sets it, and only another action (guarding again, lowering the
        /// guard, attacking) changes it. A blocked hit stops the guard without changing it, so blows keep being blocked afterwards until then.
        /// </summary>
        public bool IsBlowGuarded;

        /// <summary>
        /// The marks blinking where hits reached Toan (MyHitPointMark). A blocked hit always takes the first; the others go round all 16.
        /// </summary>
        public readonly DungeonHitPointMark[] ArrayHitPointMark;

        /// <summary>
        /// The sounds Toan asks for; the screen plays them with what the monsters and the screen add.
        /// </summary>
        public readonly DungeonSounds Sounds;

        /// <summary>
        /// The step sounds of the ground Toan last stood on (CCPolyInfo's foot_sound): his steps play sound 500 plus four times it.
        /// </summary>
        public int GroundFootSound;

        /// <summary>
        /// What the ground the character last landed on is made of (BtActStatus.ground_kind); it stays through a change of character.
        /// </summary>
        public int GroundKind;

        /// <summary>
        /// Whether the player walks in a town, where he moves with the town's collision mode instead of his character's.
        /// </summary>
        public bool IsInTown;

        /// <summary>
        /// Whether that is inside one of its houses (EdMoveCharaInfo's interior).
        /// </summary>
        public bool IsInHouse;

        /// <summary>
        /// The pack whose quick-use slots hold the amulets that ward off ailments. Without one, nothing is warded off.
        /// </summary>
        public ItemPack Pack;

        /// <summary>
        /// Messages a hit brought this tick, for the screen to show and clear.
        /// </summary>
        public readonly List<string> ListMessage;

        /// <summary>
        /// The game's rand() for the roll of each hit.
        /// </summary>
        public Random AilmentRandom;

        /// <summary>
        /// The numbers hits and poison raise over Toan and the monsters, and over the money he picks up; the screen draws them.
        /// </summary>
        public readonly DungeonHitValues HitValues;

        private int ComboStep;
        private bool IsNextHitQueued;
        private bool HasReleasedAttack;
        private int ChargeTicks;
        private int AttackTicks;

        /// <summary>
        /// The game's static counters of Ungaga's spirits and Osmond's bullets: they count every tick of those attacks and are never reset.
        /// </summary>
        private int RepeatCounter;
        private int FlameTicks;
        private bool HasJumped;
        private float GroundGap;
        private int AttackCooldown;
        private float FallSpeed;
        private Vector3 Push;

        /// <summary>
        /// What the last MoveCheck found, filled again every tick.
        /// </summary>
        private readonly DungeonMoveInfo MoveInfo;

        /// <summary>
        /// BtActStatus.move_power, move_power_decay and move_vector: the forward push a hit sets, added to the move every tick in any state,
        /// losing its decay each tick, until it wears off or an attack's end, a charge, the eye camera, a scene or a change of character stops
        /// it. Its direction is the character's facing while it swings (the character's Play recomputes it each tick).
        /// </summary>
        private float MovePower;
        private float MovePowerDecay;
        private Vector3 LungeDirection;

        /// <summary>
        /// BtActStatus.swinging: the attack's key frame stood inside one of the character's gauge stop motions. Only a tick the gauge refills
        /// clears it, so a swing seen with a full gauge still stops the next refill.
        /// </summary>
        private bool IsSwinging;

        /// <summary>
        /// Osmond's static snd_cnt and id_cnt: ticks since the moving loop was last asked for, and the voice it takes next. Never reset.
        /// </summary>
        private int MoveLoopWait;
        private int MoveLoopVoice;
        private int DryTicks;
        private int HealWeaponTicksPassed;
        private bool HasReleasedThrow;
        private float MotionRate;

        /// <summary>
        /// While a blended change runs, the pose goes from the motion left, held at a whole key, toward the time BlendMotion starts at.
        /// Setting Motion to another motion directly ends the blend, as a restart (flag 4) does in the game.
        /// </summary>
        private bool IsBlendingMotion;
        private float MotionBlend;
        private int BlendMotion;
        private int BlendFromMotion;
        private float BlendFromSeconds;
        private float NextMotionTime;

        /// <summary>
        /// Whether Toan's motion looped as the tick began, for the motion a blend leaves.
        /// </summary>
        private bool WasMotionLooping;
        private bool IsSceneMotionLooping;
        private Vector3 BlockPush;
        private int NextHitPointMark;
        private int BlockedSoundTicksLeft;
        private int NextSoundCue;
        private float ShotStepTime;
        private bool HasPlayedKnockedOutSound;
        private int WarningTicksLeft;
        private int FootStepWait;

        /// <summary>
        /// Whether a scene hangs the player from a frame (CFrame::SetReference), and the world the frame gives, which may lean.
        /// </summary>
        private bool IsHanging;
        private Matrix HangingWorld;

        /// <summary>
        /// The puffs of dust the character raised at its feet this tick (CRunFx Set): one for its steps and one for the other dust keys.
        /// </summary>
        public int DustPuffCount;
        private int PoisonCounter;
        private bool IsFlashing;
        private float FlashAngle;
        private float FlashTicks;
        private Vector3 FlashColor;

        /// <summary>
        /// True while the character's charge holds its effect: from the tick the charge starts until the charge's shot leaves, outside the eye
        /// camera, whose hand models are not drawn. Leaving the cast in any other way (a hit taken, a scene, a fall) puts it out too.
        /// </summary>
        public bool HasChargeOrb
        {
            get
            {
                if (Character.ChargeOrbFrame.Length == 0 || State != PlayerStates.Casting || IsFirstPerson)
                {
                    return false;
                }

                return AttackPhase == AttackPhases.Holding || (AttackPhase == AttackPhases.Releasing && !IsChargeOrbSpent);
            }
        }

        /// <summary>
        /// The forward push the character moves by this tick, before it loses its decay.
        /// </summary>
        public float LungePower
        {
            get
            {
                return MovePower;
            }
        }

        public Vector3 Forward
        {
            get
            {
                return new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing));
            }
        }

        public Matrix World
        {
            get
            {
                if (IsHanging)
                {
                    return HangingWorld;
                }

                return Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Position);
            }
        }

        /// <summary>
        /// The eye camera opens from a free stance, not while recoiling (recoil_frames and action_busy at 0).
        /// </summary>
        public bool CanEnterFirstPerson
        {
            get
            {
                return Character.HasEyeCamera && State == PlayerStates.Free && RecoilTicks == 0 && !IsFirstPerson;
            }
        }

        /// <summary>
        /// A character that attacks from the eye camera (hand_ok: Xiao, Ruby and Osmond); the others only look.
        /// </summary>
        public bool CanAttackInFirstPerson
        {
            get
            {
                return Character.AttacksFromEye;
            }
        }

        public Vector3 EyePosition
        {
            get
            {
                return Position + new Vector3(0f, Character.Height - Character.EyeDrop, 0f);
            }
        }

        /// <summary>
        /// The way the eye looks: RotY(H) RotX(V) of the game, a positive pitch tilting it down.
        /// </summary>
        /// <summary>
        /// In the eye camera a character with a hand model (CharaHand: Xiao, Ruby) acts by it: its motions run by the hand's keys, its shots
        /// leave from the hand's frames (BattleActionPlay_Jinn and _Ruby with CharaHand, aimed).
        /// </summary>
        public bool IsUsingHand
        {
            get
            {
                return IsFirstPerson && Character.ListHandMotion.Count > 0;
            }
        }

        /// <summary>
        /// Where the hand model stands (CharaHand.SetPosition, SetRotation): HandDrop below the top of the character's height, turned by the
        /// view's pitch, then its yaw.
        /// </summary>
        public Matrix HandWorld
        {
            get
            {
                Vector3 HandPosition = Position + new Vector3(0f, Character.Height - Character.HandDrop, 0f);
                return Matrix.CreateRotationX(EyePitch) * Matrix.CreateRotationY(EyeYaw) * Matrix.CreateTranslation(HandPosition);
            }
        }

        public Vector3 EyeDirection
        {
            get
            {
                float Level = (float)Math.Cos(EyePitch);
                return new Vector3((float)Math.Sin(EyeYaw) * Level, -(float)Math.Sin(EyePitch), (float)Math.Cos(EyeYaw) * Level);
            }
        }

        public bool IsLooping
        {
            get
            {
                if (State == PlayerStates.Firing || (State == PlayerStates.Casting && AttackPhase == AttackPhases.Holding))
                {
                    return true;
                }

                if (State == PlayerStates.InScene)
                {
                    return IsSceneMotionLooping;
                }

                return State == PlayerStates.Free || State == PlayerStates.Guarding || State == PlayerStates.Charging;
            }
        }

        /// <summary>
        /// Recoil keeps hits off, and so do the jumping and spinning cuts (invincible_frames).
        /// </summary>
        public bool CanBeHit
        {
            get
            {
                return RecoilTicks == 0 && State != PlayerStates.Dead && State != PlayerStates.JumpAttacking && State != PlayerStates.SpinAttacking;
            }
        }

        /// <summary>
        /// The character starts a dungeon with the HP, defense and water its file gives.
        /// </summary>
        public DungeonPlayer(Vector3 Position, float Facing, OwnedWeapon Weapon, PlayerCharacter Character)
            : this(Position, Facing, Weapon, Character, new DungeonSounds(), new DungeonHitValues())
        {
        }

        /// <summary>
        /// A party member: its sounds and the numbers it raises are the party's, kept whichever member the player controls.
        /// </summary>
        public DungeonPlayer(Vector3 Position, float Facing, OwnedWeapon Weapon, PlayerCharacter Character, DungeonSounds Sounds, DungeonHitValues HitValues)
        {
            this.Character = Character;
            this.Position = Position;
            this.Facing = Facing;
            MoveInfo = new DungeonMoveInfo();
            this.Weapon = Weapon;
            IsInTown = false;
            IsInHouse = false;
            State = PlayerStates.Free;
            Motion = Character.IdleMotion;
            MotionTime = 0f;
            MaximumHP = Character.MaximumHP;
            HP = MaximumHP;
            Defense = Character.Defense;
            MaximumWater = Character.MaximumWater;
            Water = MaximumWater;
            Gauge = MaximumGauge;
            Money = 0;
            RecoilTicks = 0;
            SwingId = 0;
            TicksSinceAttack = AttackLongAgoTicks;
            InputDirection = Vector3.Zero;
            AimPosition = Position;
            IsThrowReleased = false;
            IsDrinkFinished = false;
            HasReleasedThrow = false;
            IsLockedOn = false;
            LockOnPosition = Position;
            IsGuardHeld = false;
            IsAttackHeld = false;
            HasChargeSkill = false;
            ChargeLevel = 0;
            ReleaseWear = 0f;
            IsGaugeExhausted = false;
            IsFlameCut = false;
            AreShotsEnded = false;
            IsChargeOrbLighting = false;
            IsChargeOrbSpent = false;
            AttackPhase = AttackPhases.Starting;
            AttackTicks = 0;
            RepeatCounter = 0;
            FlameTicks = 0;
            JumpPhase = JumpPhases.Rising;
            GuardPhase = GuardPhases.Raising;
            IsBlowGuarded = false;
            MotionRate = 1f;
            IsBlendingMotion = false;
            MotionBlend = 0f;
            BlendMotion = Character.IdleMotion;
            BlendFromMotion = Character.IdleMotion;
            BlendFromSeconds = 0f;
            NextMotionTime = 0f;
            WasMotionLooping = true;
            IsSceneMotionLooping = false;
            BlockPush = Vector3.Zero;
            ArrayHitPointMark = new DungeonHitPointMark[HitPointMarkCount];
            for (int M = 0; M < HitPointMarkCount; ++M)
            {
                ArrayHitPointMark[M] = new DungeonHitPointMark();
            }

            NextHitPointMark = 0;
            this.Sounds = Sounds;
            GroundFootSound = 0;
            BlockedSoundTicksLeft = 0;
            NextSoundCue = 0;
            ShotStepTime = -1f;
            ListFiredShotStep = new List<PlayerShotStep>();
            HasPlayedKnockedOutSound = false;
            WarningTicksLeft = 0;
            FootStepWait = 0;
            IsHanging = false;
            HangingWorld = Matrix.Identity;
            ComboStep = 0;
            IsNextHitQueued = false;
            HasReleasedAttack = false;
            OverchargeTicks = 0;
            ChargeDamageRate = 1f;
            PowerTicks = 0;
            WasHurt = false;
            ChargeTicks = 0;
            HasJumped = false;
            GroundGap = 0f;
            AttackCooldown = 0;
            FallSpeed = 0f;
            Push = Vector3.Zero;
            MovePower = 0f;
            MovePowerDecay = 0f;
            LungeDirection = Vector3.Zero;
            IsSwinging = false;
            MoveLoopWait = 0;
            MoveLoopVoice = 0;
            DryTicks = 0;
            HealWeaponTicksPassed = 0;
            IsSpeedBoosted = false;
            SpeedPulse = 0f;
            Pack = null;
            ListMessage = new List<string>();
            AilmentRandom = new Random();
            this.HitValues = HitValues;
            PoisonCounter = 0;
            IsFlashing = false;
            FlashAngle = 0f;
            FlashTicks = 0f;
            FlashColor = Vector3.Zero;
        }

        /// <summary>
        /// The combo or charge hit whose damage sphere is live this tick, or null.
        /// </summary>
        public PlayerHit GetActiveHit()
        {
            PlayerHit ActiveHit = null;
            if (State == PlayerStates.Attacking)
            {
                ActiveHit = Character.ListComboHit[ComboStep];
            }

            if (State == PlayerStates.JumpAttacking || State == PlayerStates.SpinAttacking)
            {
                ActiveHit = GetChargeHit(ChargeLevel);
            }

            if (ActiveHit == null || ActiveHit.Motion != Motion)
            {
                return null;
            }

            if (MotionTime > GetKeySeconds(ActiveHit.Motion, ActiveHit.StartKey) && MotionTime < GetKeySeconds(ActiveHit.Motion, ActiveHit.EndKey))
            {
                return ActiveHit;
            }

            return null;
        }

        /// <summary>
        /// The combo or charge hit whose motion is playing, or null: the hit the character's Play reads its key windows from.
        /// </summary>
        public PlayerHit GetCurrentHit()
        {
            PlayerHit CurrentHit = null;
            if (State == PlayerStates.Attacking)
            {
                CurrentHit = Character.ListComboHit[ComboStep];
            }

            if (State == PlayerStates.JumpAttacking || State == PlayerStates.SpinAttacking)
            {
                CurrentHit = GetChargeHit(ChargeLevel);
            }

            if (CurrentHit == null || CurrentHit.Motion != Motion)
            {
                return null;
            }

            return CurrentHit;
        }

        /// <summary>
        /// ToanKey_Play and UngagaKey_Play, while the attack plays: its key frame stands strictly between the start and the end of one of the
        /// gauge stop motions, whichever motion plays (so not in the first swing, 36, nor the charge).
        /// </summary>
        private bool IsInGaugeStopMotion()
        {
            if (State != PlayerStates.Attacking && State != PlayerStates.Charging && State != PlayerStates.JumpAttacking
                && State != PlayerStates.SpinAttacking && State != PlayerStates.Shooting)
            {
                return false;
            }

            float KeyFrame = GetCurrentKeyFrame();
            foreach (int GaugeStopMotion in Character.ListGaugeStopMotion)
            {
                if (GaugeStopMotion < 0 || GaugeStopMotion >= Character.ListMotion.Count)
                {
                    continue;
                }

                MonsterMotion StopKeys = Character.ListMotion[GaugeStopMotion];
                if (StopKeys.Start < KeyFrame && KeyFrame < StopKeys.End)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// The key frame the playing motion stands on this tick, as the character's Play reads it.
        /// </summary>
        public float GetCurrentKeyFrame()
        {
            MonsterMotion Keys = GetMotionKeys(Motion);
            return GetKeyFrame(Keys.Start, Keys.Speed);
        }

        /// <summary>
        /// The combo or charge hit whose motion stands this tick in the key window where it starts the weapon trail over, or null.
        /// </summary>
        public PlayerHit GetTrailHit()
        {
            PlayerHit TrailHit = GetCurrentHit();
            if (TrailHit != null && TrailHit.StartsTrailAt(GetCurrentKeyFrame()))
            {
                return TrailHit;
            }

            return null;
        }

        /// <summary>
        /// The combo or charge hit whose motion stands this tick in the key window where it shakes the camera, or null.
        /// </summary>
        public PlayerHit GetShakeHit()
        {
            PlayerHit ShakeHit = GetCurrentHit();
            if (ShakeHit != null && ShakeHit.ShakesAt(GetCurrentKeyFrame()))
            {
                return ShakeHit;
            }

            return null;
        }

        /// <summary>
        /// ResetMovePower: the push stops.
        /// </summary>
        public void ResetMovePower()
        {
            MovePower = 0f;
            MovePowerDecay = 0f;
        }

        /// <summary>
        /// movechara in healing water (in_water): the action gauge is full and not exhausted, and the push stops.
        /// </summary>
        public void RestInWater()
        {
            Gauge = MaximumGauge;
            IsGaugeExhausted = false;
            ResetMovePower();
        }

        /// <summary>
        /// A hovering character over a drop (cur_chara Osmond and ground_kind 10).
        /// </summary>
        public bool IsOverDrop
        {
            get
            {
                return Character.IsHovering && GroundKind == DropGroundKind;
            }
        }

        /// <summary>
        /// GAME_TASK_DEAD: the knocked out motion has come to two keys before its end, when the fallen character's party moves on.
        /// </summary>
        public bool IsKnockedOutMotionDone
        {
            get
            {
                return State == PlayerStates.Dead && MotionTime >= GetKeySeconds(Motion, GetMotionKeys(Motion).End - KnockedOutEndKeys);
            }
        }

        /// <summary>
        /// ResetStatusInfo, as a floor starts: the HUD stops shaking and comes back to its place.
        /// </summary>
        public void ResetHudShake()
        {
            HudShakeTicks = 0;
            HudShakeY = 0;
        }

        /// <summary>
        /// motionDrive: while the shake lasts, each tick moves the HUD to a random offset from -8 to 7.
        /// </summary>
        private void UpdateHudShake()
        {
            if (HudShakeTicks <= 0)
            {
                return;
            }

            HudShakeY = (int)(HudShakeRange * AilmentRandom.NextDouble()) - HudShakeLow;
            --HudShakeTicks;
        }

        /// <summary>
        /// The playing hit sets the push in its key window, before the swing's own rules run (a charge started this tick stops it again).
        /// </summary>
        private void SetLungeFromHit()
        {
            PlayerHit LungeHit = GetCurrentHit();
            if (LungeHit != null && LungeHit.SetsLungeAt(GetCurrentKeyFrame()))
            {
                MovePower = LungeHit.LungePower;
                MovePowerDecay = LungeHit.LungeDecay;
            }
        }

        /// <summary>
        /// movechara: the push adds to the move, then loses its decay, never below 0.
        /// </summary>
        private Vector3 AddLunge(Vector3 Movement)
        {
            if (State == PlayerStates.Attacking)
            {
                LungeDirection = Forward;
            }

            if (MovePower <= 0f)
            {
                return Movement;
            }

            Vector3 PushedMovement = Movement + LungeDirection * MovePower;
            MovePower -= MovePowerDecay;
            if (MovePower <= 0f)
            {
                MovePower = 0f;
            }

            return PushedMovement;
        }

        /// <summary>
        /// One tick. Direction is the wanted movement on the ground (length 0 to 1), already turned by the camera.
        /// </summary>
        public void Update(Vector3 Direction, bool IsAttackPressed, DungeonCollision Collision, CharacterModel Model, List<DungeonMonster> ListMonster)
        {
            int OldMotion = Motion;
            float OldMotionTime = MotionTime;
            WasMotionLooping = IsLooping;
            UpdateFlash();

            // A frozen Toan holds still (movement_locked): his motion stops where it is, and the stick and the buttons do nothing.
            // Goo halves the stick's move before anything reads it.
            bool IsFrozen = HasAilment(Ailments.Freeze);
            if (IsFrozen)
            {
                Direction = Vector3.Zero;
                IsAttackPressed = false;
            }
            else
            {
                AdvanceMotion();
                if (HasAilment(Ailments.Goo))
                {
                    Direction *= GooMoveRate;
                }
            }

            InputDirection = Direction;
            IsThrowReleased = false;
            IsDrinkFinished = false;
            ReleaseWear = 0f;
            IsFlameCut = false;
            IsFlameLighting = false;
            AreShotsEnded = false;
            IsChargeOrbLighting = false;
            ListFiredShotStep.Clear();

            if (TicksSinceAttack < AttackLongAgoTicks)
            {
                ++TicksSinceAttack;
            }

            if (RecoilTicks > 0)
            {
                --RecoilTicks;
            }

            if (AttackCooldown > 0)
            {
                --AttackCooldown;
            }

            if (IsInGaugeStopMotion())
            {
                IsSwinging = true;
            }

            if ((int)Gauge < MaximumGauge)
            {
                float Gain = GetGaugeGain() * GetGaugeRate();
                if (Character.ListGaugeStopMotion.Count > 0)
                {
                    if (IsSwinging)
                    {
                        Gain = 0f;
                    }

                    IsSwinging = false;
                }

                Gauge = Math.Min(MaximumGauge, Gauge + Gain);
                if (Gauge >= MaximumGauge)
                {
                    IsGaugeExhausted = false;
                }
            }

            Vector3 Movement = Vector3.Zero;
            SetLungeFromHit();

            switch (State)
            {
                case PlayerStates.Free:
                    if (IsLockedOn)
                    {
                        Movement = UpdateLockedFree(Direction, IsAttackPressed);
                    }
                    else
                    {
                        Movement = UpdateFree(Direction, IsAttackPressed);
                    }
                    break;

                case PlayerStates.Attacking:
                    Movement = UpdateAttack(Direction, IsAttackPressed);
                    FaceLockOn(Direction);
                    break;

                case PlayerStates.Charging:
                    Movement = UpdateCharge(Direction);
                    break;

                case PlayerStates.Shooting:
                    UpdateShooting(Direction);
                    break;

                case PlayerStates.Casting:
                    UpdateCasting(Direction);
                    break;

                case PlayerStates.Firing:
                    Movement = UpdateFiring(Direction);
                    break;

                case PlayerStates.JumpAttacking:
                    UpdateJump();
                    break;

                case PlayerStates.SpinAttacking:
                    UpdateSpin();
                    break;

                case PlayerStates.Throwing:
                    UpdateThrow();
                    FaceLockOn(Direction);
                    break;

                case PlayerStates.Drinking:
                    UpdateDrink();
                    break;

                case PlayerStates.Guarding:
                    FaceLockOn(Direction);
                    Movement = UpdateGuard(Direction);
                    break;

                case PlayerStates.Hurt:
                    if (MotionTime >= Model.GetMotionDuration(Motion))
                    {
                        SetFree();
                    }
                    break;

                case PlayerStates.Down:
                    Movement = Push;
                    Push *= 1f - DownPushDecay;
                    if (MotionTime >= Model.GetMotionDuration(Motion))
                    {
                        SetFree();
                    }
                    break;

                case PlayerStates.Dead:
                    UpdateKnockedOutSound();
                    break;
            }

            UpdateHudShake();
            UpdateFrameSpin();
            if (State != PlayerStates.Dead)
            {
                UpdateSpeedPulse();
                UpdateHealWeapon();
                UpdateThirst();
                UpdateAilmentTimer();
                UpdatePoison();
            }

            Movement = AddLunge(Movement);
            if (BlockPush.LengthSquared() > 0f)
            {
                Movement = BlockPush;
                BlockPush = Vector3.Zero;
            }

            Movement = StopAgainstMonsters(Movement, ListMonster);
            Move(Movement, Collision);
            KeepMoveLoop();
            UpdateFootSteps(OldMotion, OldMotionTime);
            UpdateDust();
            UpdateWeaponWarning();

            if (BlockedSoundTicksLeft > 0)
            {
                --BlockedSoundTicksLeft;
            }
        }

        /// <summary>
        /// The character's steps whose key frame the motion crossed this tick (CCharacter::Step), in whatever motion, as heard from where it
        /// stands. A motion that started over or came round to its start this tick crosses nothing. A FOOT step needs the character to stand on
        /// ground with step sounds and waits for the last FOOT step's 5 ticks.
        /// </summary>
        private void UpdateFootSteps(int OldMotion, float OldMotionTime)
        {
            if (FootStepWait > 0)
            {
                --FootStepWait;
            }

            if (Motion != OldMotion || MotionTime < OldMotionTime)
            {
                return;
            }

            bool HasWaited = FootStepWait == 0;
            MonsterMotion Keys = GetMotionKeys(Motion);
            float OldKey = GetKeyFrame(Keys, OldMotionTime);
            float NewKey = GetKeyFrame(Keys, MotionTime);
            if (Math.Abs(NewKey - OldKey) >= 1f)
            {
                return;
            }

            foreach (PlayerFootStep ActiveStep in Character.ListFootStep)
            {
                if (ActiveStep.Frame < OldKey || ActiveStep.Frame >= NewKey)
                {
                    continue;
                }

                if (ActiveStep.IsFootLine)
                {
                    if (!HasWaited || GroundFootSound < 0)
                    {
                        continue;
                    }

                    FootStepWait = FootStepWaitTicks;
                }

                GetSounds().PlayAt(GetFootStepSound(GroundFootSound, ActiveStep.Foot), Position, FootStepNear, FootStepFar);
            }
        }

        /// <summary>
        /// movechara's run dust: the key the motion shows now against the character's dust keys, with the move of the tick (velo__2: the stick,
        /// halved by goo, times the run speed unless locked on). Steps raise nothing while frozen (movement_locked).
        /// </summary>
        private void UpdateDust()
        {
            DustPuffCount = 0;
            float Key = GetKeyFrame(GetMotionKeys(Motion), MotionTime);
            float Move = InputDirection.Length();
            if (!IsLockedOn)
            {
                if (IsSpeedBoosted)
                {
                    Move *= SpeedBoostRunSpeed;
                }
                else
                {
                    Move *= Character.RunSpeed;
                }
            }

            bool CanMove = !HasAilment(Ailments.Freeze);
            bool HasStepDust = false;
            bool HasOtherDust = false;
            foreach (PlayerDustKey ActiveKey in Character.ListDustKey)
            {
                if (!ActiveKey.IsMet(Motion, Key, Move))
                {
                    continue;
                }

                if (!ActiveKey.IsStep)
                {
                    HasOtherDust = true;
                }
                else if (CanMove)
                {
                    HasStepDust = true;
                }
            }

            if (HasOtherDust)
            {
                ++DustPuffCount;
            }

            if (HasStepDust)
            {
                ++DustPuffCount;
            }
        }

        /// <summary>
        /// The key frame a motion shows after MotionTime seconds at its own speed, coming round to its start when it loops.
        /// </summary>
        private static float GetKeyFrame(MonsterMotion Keys, float MotionTime)
        {
            float Elapsed = MotionTime * TicksPerSecond * Keys.Speed;
            float Length = Keys.End - Keys.Start;
            if (Length > 0f)
            {
                Elapsed %= Length;
            }

            return Keys.Start + Elapsed;
        }

        /// <summary>
        /// SndPlayFootSound: 500, plus four for each ground kind, plus one for the right foot.
        /// </summary>
        public static int GetFootStepSound(int FootSound, int Foot)
        {
            int SoundNumber = DungeonSoundNumbers.FirstFootStep + DungeonSoundNumbers.FootStepsPerGround * FootSound;
            if (Foot > 0)
            {
                ++SoundNumber;
            }

            return SoundNumber;
        }

        /// <summary>
        /// A weapon at 10 WHP or less beeps a warning, again after 10 ticks for each WHP it has left, never sooner than 10 ticks.
        /// The game does not warn for the character's default weapon, which for Bright Sky is the broken one.
        /// </summary>
        private void UpdateWeaponWarning()
        {
            if (Weapon == null || Weapon.IsBroken || Weapon.IsWornOut || Weapon.WHP > WarningWHP)
            {
                return;
            }

            if (WarningTicksLeft > 0)
            {
                --WarningTicksLeft;
                return;
            }

            WarningTicksLeft = Math.Max(MinimumWarningTicks, (int)Weapon.WHP * WarningTicksPerWHP);
            GetSounds().Play(DungeonSoundNumbers.Warning);
        }

        /// <summary>
        /// Toan cries out as he falls, two key frames into his fall (motion 23, KEY 460-480 at 0.2).
        /// </summary>
        private void UpdateKnockedOutSound()
        {
            if (!HasPlayedKnockedOutSound && Motion == Character.DeathMotion && GetKeyFrame(Character.DeathKeyStart, DeathKeySpeed) >= Character.KnockedOutSoundKey)
            {
                HasPlayedKnockedOutSound = true;
                GetSounds().Play(DungeonSoundNumbers.CharacterKnockedOut);
            }
        }

        /// <summary>
        /// CMonstorUnit::MoveCheck, before the walls: a move into a monster loses its flat part and falls 2 faster.
        /// On the ground the fall changes nothing, since landing stops it.
        /// </summary>
        private Vector3 StopAgainstMonsters(Vector3 Movement, List<DungeonMonster> ListMonster)
        {
            Vector3 Velocity = new Vector3(Movement.X, -FallSpeed, Movement.Z);

            foreach (DungeonMonster ActiveMonster in ListMonster)
            {
                if (ActiveMonster.IsBlockingPlayerMove(Position, Velocity, Character.Height, IsLockedOn))
                {
                    FallSpeed += BlockedFallSpeed;
                    return Vector3.Zero;
                }
            }

            return Movement;
        }

        private Vector3 UpdateFree(Vector3 Direction, bool IsAttackPressed)
        {
            if (IsAttackPressed && CanStartAttack())
            {
                StartAttack();
                return Vector3.Zero;
            }

            if (Direction.LengthSquared() > 0.0001f)
            {
                TurnToward(Direction);
                if (IsInTown)
                {
                    SetTownMotion(Direction.Length());
                    return Direction * GetTownRunSpeed();
                }

                SetMotion(Character.RunMotion);

                if (IsSpeedBoosted)
                {
                    return Direction * SpeedBoostRunSpeed;
                }

                return Direction * Character.RunSpeed;
            }

            SetMotion(Character.IdleMotion);
            return Vector3.Zero;
        }

        /// <summary>
        /// Standing free while locked on (movechara): Toan faces the monster at once while the stick moves him, turning toward it otherwise.
        /// Standing, he holds his battle stance (motion 18 at 0.2). Moving, he side-steps at the stick's speed with the motion of the angle between
        /// his facing and the stick: ahead within 1.2 radians (21), behind beyond 2.6 (22), right (19) or left (20) between.
        /// The step motions play at 0.2 plus the stick's strength, at most 1.
        /// </summary>
        private Vector3 UpdateLockedFree(Vector3 Direction, bool IsAttackPressed)
        {
            if (IsAttackPressed && CanStartAttack())
            {
                StartAttack();
                return Vector3.Zero;
            }

            float StickStrength = Direction.Length();
            FaceLockOn(Direction);

            if (IsGuardHeld && !HasAilment(Ailments.Freeze))
            {
                StartGuard();
                return Vector3.Zero;
            }

            if (StickStrength <= 0.0001f)
            {
                SetMotion(Character.LockedStanceMotion);
                MotionRate = StanceSpeed / StanceKeySpeed;
                return Vector3.Zero;
            }

            float Turn = MathHelper.WrapAngle(GetLockOnFacing() - (float)Math.Atan2(Direction.X, Direction.Z));
            int StepMotion = Character.LockedStanceMotion;
            float KeySpeed = StanceKeySpeed;

            if (Turn > -StrafeFrontAngle && Turn < StrafeFrontAngle)
            {
                StepMotion = Character.StrafeFrontMotion;
                KeySpeed = StrafeKeySpeed;
            }

            if (Turn < -StrafeBackAngle || Turn > StrafeBackAngle)
            {
                StepMotion = Character.StrafeBackMotion;
                KeySpeed = StrafeKeySpeed;
            }

            if (Turn > StrafeFrontAngle && Turn < StrafeBackAngle)
            {
                StepMotion = Character.StrafeRightMotion;
                KeySpeed = StrafeKeySpeed;
            }

            if (Turn < -StrafeFrontAngle && Turn > -StrafeBackAngle)
            {
                StepMotion = Character.StrafeLeftMotion;
                KeySpeed = StrafeKeySpeed;
            }

            SetMotion(StepMotion);
            MotionRate = Math.Min(StrafeBaseSpeed + StickStrength, 1f) / KeySpeed;
            return Direction;
        }

        /// <summary>
        /// The guard button held while locked on (movechara, R1): Toan raises his guard and stands still while he does.
        /// </summary>
        private void StartGuard()
        {
            State = PlayerStates.Guarding;
            GuardPhase = GuardPhases.Raising;
            IsBlowGuarded = false;
            SetMotionAtOnce(Character.GuardRaiseMotion);
        }

        /// <summary>
        /// The guard (action 6): motion 8 raises it, and one key frame before its end Toan holds it (motion 9). Holding it, he may walk at 0.4 of
        /// the stick's speed (motion 33 at 0.2 plus half the stick's strength) once the stick reaches 0.1. Letting go of the button lowers it
        /// (motion 10), and Toan is free 1.5 key frames before its end. Losing the lock ends the guard at once.
        /// </summary>
        private Vector3 UpdateGuard(Vector3 Direction)
        {
            if (!IsLockedOn)
            {
                IsBlowGuarded = false;
                SetFree();
                return Vector3.Zero;
            }

            if (GuardPhase == GuardPhases.Raising)
            {
                float RaiseKey = GetKeyFrame(Character.GuardRaiseKeyStart, GuardTurnKeySpeed);
                if (RaiseKey >= Character.GuardRaiseKeyEnd - GuardRaiseEndMargin && RaiseKey < Character.GuardRaiseKeyEnd)
                {
                    GuardPhase = GuardPhases.Holding;
                    IsBlowGuarded = true;
                    SetMotionAtOnce(Character.GuardHoldMotion);
                }
                else
                {
                    return Vector3.Zero;
                }
            }

            if (GuardPhase == GuardPhases.Holding)
            {
                float StickStrength = Direction.Length();
                Vector3 Walk = Direction;

                if (!IsGuardHeld)
                {
                    GuardPhase = GuardPhases.Lowering;
                    IsBlowGuarded = false;
                    SetMotionAtOnce(Character.GuardLowerMotion);
                }
                else if (StickStrength >= GuardWalkMinimumStick)
                {
                    SetMotion(Character.GuardWalkMotion);
                    MotionRate = (GuardWalkBaseSpeed + StickStrength / 2f) / GuardWalkKeySpeed;
                }
                else
                {
                    SetMotion(Character.GuardHoldMotion);
                }

                if (StickStrength >= GuardWalkMinimumStick)
                {
                    Walk *= GuardWalkRate;
                }

                return Walk;
            }

            float LowerKey = GetKeyFrame(Character.GuardLowerKeyStart, GuardTurnKeySpeed);
            if (LowerKey >= Character.GuardLowerKeyEnd - GuardLowerEndMargin && LowerKey < Character.GuardLowerKeyEnd)
            {
                SetFree();
            }

            return Vector3.Zero;
        }

        /// <summary>
        /// The key frame the current motion stands at, when it plays at its own KEY speed from its first key.
        /// </summary>
        private float GetKeyFrame(float KeyStart, float KeySpeed)
        {
            return KeyStart + (float)Math.Round(MotionTime * TicksPerSecond) * KeySpeed;
        }

        /// <summary>
        /// The key frames of one of the character's motions, its hand model's when it acts by its hand. A motion its KEY lines do not reach
        /// stays on frame 0.
        /// </summary>
        private MonsterMotion GetMotionKeys(int MotionIndex)
        {
            MonsterMotion Keys = Character.GetMotion(MotionIndex);
            if (IsUsingHand)
            {
                Keys = Character.GetHandMotion(MotionIndex);
            }

            if (Keys == null)
            {
                return new MonsterMotion(0, 0, 0f);
            }

            return Keys;
        }

        /// <summary>
        /// Seconds into a motion at one of its key frames.
        /// </summary>
        private float GetKeySeconds(int MotionIndex, float Key)
        {
            return GetMotionKeys(MotionIndex).GetSeconds(Key);
        }

        /// <summary>
        /// The next hit of a combo takes over one key frame before the end of the motion.
        /// </summary>
        private float GetNextHitSeconds(int MotionIndex)
        {
            MonsterMotion Keys = GetMotionKeys(MotionIndex);
            return Keys.GetSeconds(Keys.End - 1);
        }

        /// <summary>
        /// Toan turns to the monster he is locked on to: at once while the stick moves him, at his turning speed otherwise.
        /// </summary>
        private void FaceLockOn(Vector3 Direction)
        {
            if (!IsLockedOn)
            {
                return;
            }

            if (Direction.LengthSquared() > 0.0001f)
            {
                Facing = GetLockOnFacing();
                return;
            }

            Vector3 Toward = LockOnPosition - Position;
            Toward.Y = 0f;
            if (Toward.LengthSquared() > 0.0001f)
            {
                TurnToward(Toward);
            }
        }

        private float GetLockOnFacing()
        {
            return (float)Math.Atan2(LockOnPosition.X - Position.X, LockOnPosition.Z - Position.Z);
        }

        /// <summary>
        /// One tick of a combo swing: its sounds at their keys, the next hit queued while the gauge holds enough, taken over one key before
        /// the motion's end, and the swing's end at the last key of its motion. The button held from the first swing's start to its charge key
        /// (829 for Toan) starts the charge instead of anything queued.
        /// </summary>
        private Vector3 UpdateAttack(Vector3 Direction, bool IsAttackPressed)
        {
            PlayerHit ActiveHit = Character.ListComboHit[ComboStep];
            PlaySoundCues(ActiveHit);
            FireShotSteps(0);

            if (!IsAttackHeld)
            {
                HasReleasedAttack = true;
            }

            if (ComboStep == 0 && !HasReleasedAttack && Character.ChargeMotion != PlayerCharacter.NoMotion
                && MotionTime >= GetKeySeconds(ActiveHit.Motion, Character.ChargeKey))
            {
                StartCharge();
                return Vector3.Zero;
            }

            if (IsAttackPressed && ComboStep < Character.ListComboHit.Count - 1 && Gauge >= Character.NextHitGauge)
            {
                IsNextHitQueued = true;
            }

            if (MotionTime >= GetNextHitSeconds(ActiveHit.Motion) && IsNextHitQueued)
            {
                Gauge -= Character.NextHitCost;
                if (Direction.LengthSquared() > 0.0001f)
                {
                    TurnToward(Direction);
                }

                StartComboHit(ComboStep + 1);
                return Vector3.Zero;
            }

            if (MotionTime >= GetKeySeconds(ActiveHit.Motion, GetMotionKeys(ActiveHit.Motion).End))
            {
                if (ComboStep == 0)
                {
                    AttackCooldown = Character.SwingCooldown;
                }

                ResetMovePower();
                SetFree();
                return Vector3.Zero;
            }

            return Vector3.Zero;
        }

        /// <summary>
        /// The eye camera opens: the action stops, the character stands idle and the view starts level, the way the character faces.
        /// </summary>
        public void EnterFirstPerson()
        {
            ResetMovePower();
            SetFreeAtOnce();
            IsLockedOn = false;
            IsFirstPerson = true;
            EyeYaw = Facing;
            EyePitch = 0f;
        }

        /// <summary>
        /// The eye camera closes: the character faces the way the view did. A hit keeps the action it started.
        /// </summary>
        public void LeaveFirstPerson()
        {
            Facing = EyeYaw;
            IsFirstPerson = false;
        }

        /// <summary>
        /// One tick of the eye camera's stick: StickX right is positive, StickUp up is positive. The character turns with the view.
        /// </summary>
        public void TurnEye(float StickX, float StickUp)
        {
            EyeYaw = MathHelper.WrapAngle(EyeYaw - StickX * EyeTurn);
            if ((StickUp > 0f && EyePitch < EyeLowestLook) || (StickUp < 0f && EyePitch > EyeHighestLook))
            {
                EyePitch += StickUp * EyeTurn;
            }

            Facing = EyeYaw;
        }

        /// <summary>
        /// Whether the attack may start: Toan and Ungaga once the cooldown of a lone first swing is over; Goro, Xiao and Ruby at a full gauge;
        /// Osmond's machine gun and flame with any gauge left that did not run out, his heavy gun at a full gauge.
        /// </summary>
        private bool CanStartAttack()
        {
            if (AttackCooldown > 0)
            {
                return false;
            }

            PlayerShotStep GunStep = GetGunStep();
            if (GunStep != null && GunStep.NeedsFullGauge)
            {
                return (int)Gauge >= MaximumGauge;
            }

            switch (Character.AttackStart)
            {
                case PlayerCharacter.AttackStarts.FullGauge:
                    return (int)Gauge >= MaximumGauge;

                case PlayerCharacter.AttackStarts.GaugeLeft:
                    return !IsGaugeExhausted && Gauge > 0f;
            }

            return Character.AttackKind != PlayerCharacter.AttackKinds.Combo || Character.ListComboHit.Count > 0;
        }

        /// <summary>
        /// The attack button pressed while free: the first swing (Toan, Ungaga, and Goro, whose gauge empties), Xiao's draw, Ruby's cast, or
        /// Osmond's gun, each from its motion's first key without a blend, playing the character's attack sound (Xiao SE 400, Osmond SE 420).
        /// </summary>
        private void StartAttack()
        {
            if (Character.AttackStartSound >= 0)
            {
                GetSounds().Play(Character.AttackStartSound);
            }

            switch (Character.AttackKind)
            {
                case PlayerCharacter.AttackKinds.Smash:
                    Gauge = 0f;
                    StartComboHit(0);
                    break;

                case PlayerCharacter.AttackKinds.Slingshot:
                    Gauge = 0f;
                    StartRangedAttack(PlayerStates.Shooting);
                    break;

                case PlayerCharacter.AttackKinds.Magic:
                    Gauge = 0f;
                    StartRangedAttack(PlayerStates.Casting);
                    break;

                case PlayerCharacter.AttackKinds.Gun:
                    PlayerShotStep StartingGunStep = GetGunStep();
                    if (StartingGunStep != null && StartingGunStep.NeedsFullGauge)
                    {
                        Gauge = 0f;
                    }

                    StartRangedAttack(PlayerStates.Firing);
                    break;

                default:
                    StartComboHit(0);
                    break;
            }
        }

        private void StartRangedAttack(PlayerStates NewState)
        {
            State = NewState;
            AttackPhase = AttackPhases.Starting;
            HasReleasedAttack = false;
            ChargeTicks = 0;
            ChargeLevel = 0;
            AttackTicks = 0;
            NextSoundCue = 0;
            ++SwingId;
            TicksSinceAttack = 0;
            StartMotion(Character.AttackMotion);
        }

        /// <summary>
        /// Xiao's slingshot. She draws (motion 11); two keys before its end, the button still held from the start holds the drawn slingshot
        /// (motion 12, frozen) and she turns with the stick, else she shoots (motion 13). The stone leaves at its key (251), wearing the weapon
        /// by its step's wear, and she stands free two keys before the end (the character's attack end keys).
        /// </summary>
        private void UpdateShooting(Vector3 Direction)
        {
            if (!IsAttackHeld)
            {
                HasReleasedAttack = true;
            }

            switch (AttackPhase)
            {
                case AttackPhases.Starting:
                    FaceLockOn(Direction);
                    if (MotionTime >= GetKeySeconds(Character.AttackMotion, GetMotionKeys(Character.AttackMotion).End - Character.AttackEndKeys))
                    {
                        if (HasReleasedAttack)
                        {
                            AttackPhase = AttackPhases.Releasing;
                            SetMotion(Character.AttackReleaseMotion);
                        }
                        else
                        {
                            AttackPhase = AttackPhases.Holding;
                            StartMotion(Character.AttackHoldMotion);
                        }
                    }
                    break;

                case AttackPhases.Holding:
                    if (IsLockedOn)
                    {
                        FaceLockOn(Direction);
                    }
                    else if (Direction.LengthSquared() > 0.0001f)
                    {
                        TurnToward(Direction);
                    }

                    if (HasReleasedAttack)
                    {
                        AttackPhase = AttackPhases.Releasing;
                        StartMotion(Character.AttackReleaseMotion);
                    }
                    break;

                case AttackPhases.Releasing:
                    FaceLockOn(Direction);
                    FireShotStepsWithWear(0);
                    if (MotionTime >= GetKeySeconds(Character.AttackReleaseMotion, GetMotionKeys(Character.AttackReleaseMotion).End - Character.AttackEndKeys))
                    {
                        SetFree();
                    }
                    break;
            }
        }

        /// <summary>
        /// Ruby's magic. Still held at the charge key of her cast (126), she charges (motion 14) up to 60 ticks, flashing blue at 58; letting
        /// go casts the charge (motion 16, the gauge emptied again): two shots at a full charge, else one. Otherwise the cast's shot leaves at
        /// its key (128). Each step wears the weapon by its own wear (0.8, 1.2, 1.8). She stands free one key before the motion's end.
        /// </summary>
        private void UpdateCasting(Vector3 Direction)
        {
            if (!IsAttackHeld)
            {
                HasReleasedAttack = true;
            }

            FaceLockOn(Direction);
            switch (AttackPhase)
            {
                case AttackPhases.Starting:
                    if (!HasReleasedAttack && Character.ChargeMotion != PlayerCharacter.NoMotion && Character.ListChargeLevelTicks.Count > 0
                        && MotionTime >= GetKeySeconds(Character.AttackMotion, Character.ChargeKey))
                    {
                        AttackPhase = AttackPhases.Holding;
                        ChargeTicks = 0;
                        OverchargeTicks = 0;
                        ChargeDamageRate = 1f;
                        IsChargeOrbSpent = false;
                        IsChargeOrbLighting = !IsFirstPerson;
                        SetMotion(Character.ChargeMotion);
                        HoldCast();
                        return;
                    }

                    FireShotStepsWithWear(0);
                    if (MotionTime >= GetKeySeconds(Character.AttackMotion, GetMotionKeys(Character.AttackMotion).End - Character.AttackEndKeys))
                    {
                        SetFree();
                    }
                    break;

                case AttackPhases.Holding:
                    HoldCast();
                    if (HasReleasedAttack)
                    {
                        OverchargeTicks = 0;
                        ChargeLevel = 0;
                        if (ChargeTicks >= Character.ListChargeLevelTicks[0])
                        {
                            ChargeLevel = 1;
                        }

                        Gauge = 0f;
                        AttackPhase = AttackPhases.Releasing;
                        ShotStepTime = -1f;
                        SetMotion(Character.ChargeReleaseMotion);
                    }
                    break;

                case AttackPhases.Releasing:
                    FireShotStepsWithWear(ChargeLevel);
                    if (ListFiredShotStep.Count > 0)
                    {
                        IsChargeOrbSpent = true;
                    }

                    if (MotionTime >= GetKeySeconds(Character.ChargeReleaseMotion, GetMotionKeys(Character.ChargeReleaseMotion).End - Character.AttackEndKeys))
                    {
                        SetFree();
                    }
                    break;
            }
        }

        /// <summary>
        /// A tick Ruby's charge holds, the tick it starts included: its loop is kept alive and it counts up to full, flashing blue
        /// ChargeFlashLead ticks before.
        /// </summary>
        private void HoldCast()
        {
            KeepChargeLoop();
            int FullChargeTicks = Character.ListChargeLevelTicks[0];
            if (ChargeTicks < FullChargeTicks)
            {
                ++ChargeTicks;
                if (ChargeTicks == FullChargeTicks - Character.ChargeFlashLead)
                {
                    StartFlash(Character.ChargeFlashTicks, RecoveryFlashColor);
                }
            }
            else
            {
                ++OverchargeTicks;
            }
        }

        public void FlashCharge()
        {
            StartFlash(Character.ChargeFlashTicks, RecoveryFlashColor);
        }

        /// <summary>
        /// What the powers of the weapon make of the damage of a shot fired now: a charge released does more the longer it was held.
        /// </summary>
        public float GetChargeRate()
        {
            if (ChargeLevel == 0)
            {
                return 1f;
            }

            return ChargeDamageRate;
        }

        /// <summary>
        /// Osmond's gun, which he fires walking and turning freely (motion 11 in place of his walk). The machine gun drains the gauge each tick
        /// it is held and fires every 10 ticks of the never reset counter, each bullet wearing the weapon by its step's wear (0.5); an empty
        /// gauge stops it until it is full again. The heavy gun fires once, on letting go or on its step's hold ticks (10), wearing the weapon by
        /// 2. The flame lights after its step's start ticks (8, wear 1.5), then drains 0.5 a tick and wears the weapon by 2.2 every 30 ticks;
        /// letting go puts it out at once.
        /// </summary>
        private Vector3 UpdateFiring(Vector3 Direction)
        {
            if (!IsAttackHeld)
            {
                HasReleasedAttack = true;
            }

            ++AttackTicks;
            SetMotion(Character.AttackMotion);
            Vector3 Walk = Direction;
            if (IsLockedOn)
            {
                FaceLockOn(Direction);
            }
            else
            {
                Walk *= Character.RunSpeed;
                if (Direction.LengthSquared() > 0.0001f)
                {
                    TurnToward(Direction);
                }
            }

            PlayerShotStep GunStep = GetGunStep();
            switch (Weapon.Definition.GunKind)
            {
                case HeavyGun:
                    if (HasReleasedAttack || (GunStep != null && GunStep.HoldTicks > 0 && AttackTicks >= GunStep.HoldTicks))
                    {
                        FireGunSteps(0);
                        SetFree();
                    }
                    break;

                case FlameGun:
                    if (GunStep != null && AttackTicks >= GunStep.StartTicks)
                    {
                        KeepLoopSound(GunStep);
                    }

                    if (HasReleasedAttack)
                    {
                        IsFlameCut = true;
                        SetFree();
                        break;
                    }

                    if (GunStep == null || AttackTicks < GunStep.StartTicks)
                    {
                        break;
                    }

                    if (AttackTicks == GunStep.StartTicks)
                    {
                        IsFlameLighting = true;
                        ReleaseWear += GunStep.StartWear;
                        FlameTicks = 0;
                    }

                    if (DrainGauge())
                    {
                        break;
                    }

                    FireGunSteps(0);
                    ++FlameTicks;
                    if (GunStep.WearTicks > 0 && FlameTicks % GunStep.WearTicks == 0)
                    {
                        ReleaseWear += GunStep.Wear;
                        PlayShotSounds(GunStep);
                    }
                    break;

                default:
                    KeepLoopSound(GunStep);
                    if (HasReleasedAttack || DrainGauge())
                    {
                        SetFree();
                        break;
                    }

                    ++RepeatCounter;
                    FireGunSteps(RepeatCounter);
                    break;
            }

            return Walk;
        }

        /// <summary>
        /// The machine gun's or the flame's drain of the gauge for one tick. True when the gauge ran out: the attack ends and cannot start again
        /// before the gauge is full.
        /// </summary>
        private bool DrainGauge()
        {
            foreach (PlayerShotStep ShotStep in Character.ListShotStep)
            {
                if (ShotStep.GaugeDrain > 0f && ShotStep.FitsGun(Weapon.Definition.GunKind))
                {
                    Gauge -= ShotStep.GaugeDrain - ShotStep.GaugeDrainPerSpeed * Weapon.GetTotalSpeed();
                    break;
                }
            }

            if (Gauge > 0f)
            {
                return false;
            }

            Gauge = 0f;
            IsGaugeExhausted = true;
            SetFree();
            return true;
        }

        /// <summary>
        /// The gun's shots of motion 11 for this tick: the ones fired once (heavy shot, flame) when Counter is 0, else the ones fired every few
        /// ticks whose count Counter reached. Each shot but the flame (which wears as it burns) wears the weapon by its step's wear and plays its
        /// sounds.
        /// </summary>
        private void FireGunSteps(int Counter)
        {
            foreach (PlayerShotStep ShotStep in Character.ListShotStep)
            {
                if (ShotStep.Motion != Character.AttackMotion || !ShotStep.FitsGun(Weapon.Definition.GunKind))
                {
                    continue;
                }

                bool IsFired = (Counter == 0 && ShotStep.RepeatTicks == 0) || (Counter > 0 && ShotStep.RepeatTicks > 0 && Counter % ShotStep.RepeatTicks == 0);
                if (!IsFired)
                {
                    continue;
                }

                ListFiredShotStep.Add(ShotStep);
                if (ShotStep.ShotKind != PlayerShotStep.ShotKinds.Flame)
                {
                    ReleaseWear += ShotStep.Wear;
                    PlayShotSounds(ShotStep);
                }
            }
        }

        /// <summary>
        /// FireShotSteps, wearing the weapon by the wear of each shot step that fired this tick and sounding its cues.
        /// </summary>
        private void FireShotStepsWithWear(int Level)
        {
            int FiredCount = ListFiredShotStep.Count;
            FireShotSteps(Level);
            for (int S = FiredCount; S < ListFiredShotStep.Count; ++S)
            {
                ReleaseWear += ListFiredShotStep[S].Wear;
                PlayShotSounds(ListFiredShotStep[S]);
            }
        }

        private void PlayShotSounds(PlayerShotStep ShotStep)
        {
            foreach (PlayerSoundCue ShotSound in ShotStep.ListSound)
            {
                PlaySoundCue(ShotSound);
            }
        }

        /// <summary>
        /// A cue plays once (SndSePlay), or with kept ticks is asked for as a kept sound on its voice (SndSeSeqPlayStop).
        /// </summary>
        private void PlaySoundCue(PlayerSoundCue Cue)
        {
            if (Cue.KeptTicks > 0)
            {
                GetSounds().KeepAlive(Cue.Sound, Cue.KeptTicks, Cue.Voice);
                return;
            }

            GetSounds().Play(Cue.Sound);
        }

        /// <summary>
        /// A gun step's loop, asked for each tick its gun fires or its flame burns (SndSeSeqPlayStop on voice 0).
        /// </summary>
        private void KeepLoopSound(PlayerShotStep ShotStep)
        {
            if (ShotStep != null && ShotStep.LoopSound >= 0)
            {
                GetSounds().KeepAlive(ShotStep.LoopSound, ShotStep.LoopTicks, 0);
            }
        }

        /// <summary>
        /// The charge's loop, asked for each tick a charge holds, the tick it is let go included (Ruby's SE 403).
        /// </summary>
        private void KeepChargeLoop()
        {
            if (Character.ChargeLoopSound >= 0)
            {
                GetSounds().KeepAlive(Character.ChargeLoopSound, Character.ChargeLoopTicks, 0);
            }
        }

        /// <summary>
        /// Osmond's moving loop (movechara): every few ticks it is asked for again on the next of its voices, each request going on for its
        /// own ticks, so one instance follows another.
        /// </summary>
        private void KeepMoveLoop()
        {
            if (Character.MoveLoopSound < 0 || Character.MoveLoopInterval <= 0)
            {
                return;
            }

            ++MoveLoopWait;
            if (MoveLoopWait < Character.MoveLoopInterval)
            {
                return;
            }

            GetSounds().KeepAlive(Character.MoveLoopSound, Character.MoveLoopTicks, MoveLoopVoice);
            MoveLoopWait = 0;
            ++MoveLoopVoice;
            if (MoveLoopVoice >= Character.MoveLoopVoiceCount)
            {
                MoveLoopVoice = 0;
            }
        }

        /// <summary>
        /// The character's shot step of the equipped weapon's kind of gun, which gives the gun's timings, gauge and wear; null for a weapon that
        /// is no gun or a gun the character has no step for.
        /// </summary>
        private PlayerShotStep GetGunStep()
        {
            if (Weapon.Definition.GunKind == global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.GunKinds.None)
            {
                return null;
            }

            foreach (PlayerShotStep ShotStep in Character.ListShotStep)
            {
                if (ShotStep.GunKind == Weapon.Definition.GunKind)
                {
                    return ShotStep;
                }
            }

            return null;
        }

        /// <summary>
        /// Ungaga's charge, which needs no level: his charging motion (13) plays to two keys before its end, then he holds (motion 14, his
        /// charge hold sound, SE 422) and his spirit leaves every 30 ticks of the never reset counter (its step's sound SE 402 and wear 0.8). He
        /// neither walks nor turns. Letting go during
        /// motion 13 frees him at once; later he lowers his arms (motion 15) and his spirits still flying burst two keys before its end.
        /// </summary>
        private Vector3 UpdateHeldCharge(Vector3 Direction)
        {
            FaceLockOn(Direction);
            if (Motion != Character.ChargeEndMotion)
            {
                KeepChargeLoop();
            }

            if (Motion == Character.ChargeMotion)
            {
                if (!IsAttackHeld)
                {
                    SetFree();
                }
                else if (MotionTime >= GetKeySeconds(Motion, GetMotionKeys(Motion).End - Character.ChargeEndKeys))
                {
                    SetMotion(Character.ChargeHoldMotion);
                    if (Character.ChargeHoldSound >= 0)
                    {
                        GetSounds().Play(Character.ChargeHoldSound);
                    }
                }

                return Vector3.Zero;
            }

            if (Motion == Character.ChargeEndMotion)
            {
                if (MotionTime >= GetKeySeconds(Motion, GetMotionKeys(Motion).End - Character.ChargeEndKeys))
                {
                    AreShotsEnded = true;
                    SetFree();
                }

                return Vector3.Zero;
            }

            if (!IsAttackHeld)
            {
                SetMotion(Character.ChargeEndMotion);
                return Vector3.Zero;
            }

            ++RepeatCounter;
            foreach (PlayerShotStep ShotStep in Character.ListShotStep)
            {
                if (ShotStep.Motion == Character.ChargeHoldMotion && ShotStep.RepeatTicks > 0 && RepeatCounter % ShotStep.RepeatTicks == 0)
                {
                    ListFiredShotStep.Add(ShotStep);
                    ReleaseWear += ShotStep.Wear;
                    PlayShotSounds(ShotStep);
                }
            }

            return Vector3.Zero;
        }

        /// <summary>
        /// The throw starts (movechara's ACTIVE_ITEM_ACTION): Toan stops in his aiming pose and the landing point starts 30 units ahead of him.
        /// </summary>
        public void StartAiming()
        {
            State = PlayerStates.Aiming;
            AimPosition = Position + Forward * AimStartDistance;
            SetMotion(Character.AimMotion);
        }

        /// <summary>
        /// BattleActionThlow while the button is held: the stick walks the landing point, which stays 30 to 120 units from Toan, and Toan
        /// turns to face it. Letting go of the button starts the throwing motion. Call it before Update while Toan aims.
        /// </summary>
        public void UpdateAim(Vector3 Direction, bool IsHeld)
        {
            if (State != PlayerStates.Aiming)
            {
                return;
            }

            if (!IsHeld)
            {
                StartThrowing();
                return;
            }

            Vector3 NewAim = AimPosition + Direction;
            float Distance = Vector3.Distance(NewAim, Position);
            if (!(Distance < AimMinimumDistance) && Distance <= AimMaximumDistance)
            {
                AimPosition = NewAim;
            }

            Vector3 Toward = NewAim - Position;
            Toward.Y = 0f;
            if (Toward.LengthSquared() > 0.0001f)
            {
                TurnToward(Toward);
            }
        }

        /// <summary>
        /// The throwing motion starts: at once when Toan is locked on, since he throws straight at the monster without aiming.
        /// </summary>
        public void StartThrowing()
        {
            State = PlayerStates.Throwing;
            HasReleasedThrow = false;
            SetMotion(Character.ThrowMotion);
        }

        /// <summary>
        /// The throwing motion: the item leaves the hand at the character's release key (548 for Toan) and the character is free two frames
        /// before the motion's end.
        /// </summary>
        private void UpdateThrow()
        {
            MonsterMotion ThrowKeys = GetMotionKeys(Character.ThrowMotion);
            float KeyFrame = GetKeyFrame(ThrowKeys.Start, ThrowKeys.Speed);

            if (!HasReleasedThrow && KeyFrame >= Character.ThrowReleaseKey)
            {
                HasReleasedThrow = true;
                IsThrowReleased = true;
                GetSounds().Play(DungeonSoundNumbers.Throw);
            }

            if (KeyFrame >= ThrowKeys.End - 2)
            {
                SetFreeAtOnce();
            }
        }

        /// <summary>
        /// A scene takes Toan over, such as a treasure box opening: he stands where it puts him, in the motion it plays, and nothing of his own
        /// runs (no thirst, no ailment, no move) until EndScene.
        /// </summary>
        public void StartScene(Vector3 ScenePosition, float SceneFacing)
        {
            ResetMovePower();
            State = PlayerStates.InScene;
            Position = ScenePosition;
            Facing = SceneFacing;
            IsHanging = false;
        }

        /// <summary>
        /// The player hangs from a frame of a scene: it stands and faces as the frame does.
        /// </summary>
        public void Hang(Matrix FrameWorld)
        {
            IsHanging = true;
            HangingWorld = FrameWorld;
            Position = FrameWorld.Translation;
            Facing = (float)Math.Atan2(FrameWorld.M31, FrameWorld.M33);
        }

        public void Release()
        {
            IsHanging = false;
        }

        /// <summary>
        /// Seconds until a motion stands EndKeys keys before its end.
        /// </summary>
        public float GetSceneMotionSeconds(int SceneMotion, float EndKeys)
        {
            return GetKeySeconds(SceneMotion, GetMotionKeys(SceneMotion).End - EndKeys);
        }

        /// <summary>
        /// How much faster than its own speed a motion runs at MotionSpeed keys a tick (SetMotionSpeed); 1 when a scene gives none.
        /// </summary>
        public float GetSceneMotionRate(int SceneMotion, float MotionSpeed)
        {
            MonsterMotion Keys = GetMotionKeys(SceneMotion);
            if (MotionSpeed <= 0f || Keys.Speed <= 0f)
            {
                return 1f;
            }

            return MotionSpeed / Keys.Speed;
        }

        /// <summary>
        /// The pose of a scene in which the player's steps sound, on the ground the scene names (SetFootSoundID).
        /// </summary>
        public void StepScene(int SceneMotion, float SceneSeconds, bool IsLooped, int FootSound)
        {
            int OldMotion = Motion;
            float OldMotionTime = MotionTime;
            PoseScene(SceneMotion, SceneSeconds, IsLooped);
            GroundFootSound = FootSound;
            UpdateFootSteps(OldMotion, OldMotionTime);
        }

        /// <summary>
        /// The pose of a scene whose motions play once, but those of standing, walking and running.
        /// </summary>
        public void PoseScene(int SceneMotion, float SceneSeconds)
        {
            PoseScene(SceneMotion, SceneSeconds, SceneMotion <= LastPhaseMatchedMotion);
        }

        /// <summary>
        /// The pose of a script's scene. A motion comes round again at its last key (SetMotionEX) unless the script holds it there (motion flag 2).
        /// </summary>
        public void PoseScene(int SceneMotion, float SceneSeconds, bool IsLooped)
        {
            IsSceneMotionLooping = IsLooped;
            Motion = SceneMotion;
            MotionTime = SceneSeconds;
            IsBlendingMotion = false;
        }

        /// <summary>
        /// Toan stands free again where the scene left him, in his standing motion.
        /// </summary>
        public void EndScene(Vector3 EndPosition, float EndFacing)
        {
            State = PlayerStates.Free;
            Position = EndPosition;
            Facing = EndFacing;
            IsHanging = false;
            SetMotionAtOnce(Character.IdleMotion);
        }

        /// <summary>
        /// Toan drinks the water of his quick slot (BattleActionDrink): he stands still in his drinking motion until it ends. The game holds
        /// the monsters and the effects meanwhile (CMonUnitHold, CEffectHold).
        /// </summary>
        public void StartDrinking()
        {
            State = PlayerStates.Drinking;
            SetMotion(Character.DrinkMotion);
        }

        /// <summary>
        /// The drinking motion (KEY 620-655 at 0.25): Toan gulps at key 628 (his drink_frame) and the chime sounds 10 keys later. From one key
        /// before the motion's end the drink takes effect, he sighs and stands free.
        /// </summary>
        private void UpdateDrink()
        {
            MonsterMotion DrinkKeys = GetMotionKeys(Character.DrinkMotion);
            float KeyFrame = GetKeyFrame(DrinkKeys.Start, DrinkKeys.Speed);
            float GulpKey = Character.DrinkGulpKey;

            if (KeyFrame >= GulpKey && KeyFrame < GulpKey + DrinkKeyWindow)
            {
                GetSounds().Play(DungeonSoundNumbers.Drink);
            }

            if (KeyFrame >= GulpKey + DrinkChimeKeys && KeyFrame < GulpKey + DrinkChimeKeys + DrinkKeyWindow)
            {
                StartFlash(RecoveryFlashTicks, RecoveryFlashColor);
                GetSounds().Play(DungeonSoundNumbers.EffectChime);
            }

            if (KeyFrame >= DrinkKeys.End - DrinkEndMargin && KeyFrame <= DrinkKeys.End)
            {
                IsDrinkFinished = true;
                GetSounds().Play(DungeonSoundNumbers.CharacterRecover);
                SetFreeAtOnce();
            }
        }

        /// <summary>
        /// The sounds of a hit whose keys its motion has reached, in their order.
        /// </summary>
        private void PlaySoundCues(PlayerHit ActiveHit)
        {
            while (NextSoundCue < ActiveHit.ListSound.Count && MotionTime >= GetKeySeconds(ActiveHit.Motion, ActiveHit.ListSound[NextSoundCue].Key))
            {
                PlaySoundCue(ActiveHit.ListSound[NextSoundCue]);
                ++NextSoundCue;
            }
        }

        /// <summary>
        /// The character's shots for this motion and charge level (0 for the combo) whose key the motion reached since the last look, unless they
        /// need another kind of gun. Shots fired every few ticks are not fired yet.
        /// </summary>
        private void FireShotSteps(int Level)
        {
            foreach (PlayerShotStep ShotStep in Character.ListShotStep)
            {
                if (ShotStep.Motion != Motion || ShotStep.ChargeLevel != Level || ShotStep.RepeatTicks > 0)
                {
                    continue;
                }

                if (!ShotStep.FitsGun(Weapon.Definition.GunKind))
                {
                    continue;
                }

                float KeySeconds = GetKeySeconds(ShotStep.Motion, ShotStep.GetKey(IsUsingHand));
                if (ShotStepTime < KeySeconds && KeySeconds <= MotionTime)
                {
                    ListFiredShotStep.Add(ShotStep);
                }
            }

            ShotStepTime = MotionTime;
        }

        /// <summary>
        /// The damage a hit of the character carries, as the game records it. From the attack (ToanKey_Play): the weapon's attack, doubled under
        /// stamina, times Multiplier. From the attack and magic (BattleActionShotRuby): half of each, times Multiplier, doubled under stamina.
        /// </summary>
        public int GetHitDamage(PlayerShotStep.DamageSources Source, float Multiplier)
        {
            if (Weapon.IsWornOut)
            {
                return 1;
            }

            if (Source == PlayerShotStep.DamageSources.AttackAndMagic)
            {
                int MeanDamage = (int)((Weapon.GetTotalAttack() / 2 + Weapon.GetTotalMagic() / 2) * Multiplier);
                if (HasAilment(Ailments.Stamina))
                {
                    MeanDamage *= 2;
                }

                return MeanDamage;
            }

            int Damage = Weapon.GetTotalAttack();
            if (HasAilment(Ailments.Stamina))
            {
                Damage *= 2;
            }

            return (int)(Damage * Multiplier);
        }

        /// <summary>
        /// The first of the character's charge hits for a level, or null.
        /// </summary>
        private PlayerHit GetChargeHit(int Level)
        {
            foreach (PlayerHit ChargeHit in Character.ListChargeHit)
            {
                if (ChargeHit.ChargeLevel == Level)
                {
                    return ChargeHit;
                }
            }

            return null;
        }

        /// <summary>
        /// The charge starts (action 14): the character stops lunging and its gauge empties.
        /// </summary>
        private void StartCharge()
        {
            ResetMovePower();
            State = PlayerStates.Charging;
            ChargeTicks = 0;
            ChargeLevel = 0;
            if (Character.ListChargeLevelTicks.Count > 0)
            {
                Gauge = 0f;
            }

            ShotStepTime = -1f;
            SetMotion(Character.ChargeMotion);
        }

        /// <summary>
        /// One tick of the charge. Each of the character's charge times held through raises its level and flashes it blue for 15 ticks; the last
        /// may need the skill. Toan starts his charge 1 second in (charge_time) and reaches 1.5 and 2.5 seconds on the 31st and 91st tick.
        /// Held, the character turns and walks with the stick like guarding: at 0.4 of its speed, playing motion 30 at 0.2 plus half the stick's
        /// strength, once the stick reaches 0.1. Let go before the first level, the attack ends; after, the charge is let loose.
        /// </summary>
        private Vector3 UpdateCharge(Vector3 Direction)
        {
            if (Character.ListChargeLevelTicks.Count == 0)
            {
                return UpdateHeldCharge(Direction);
            }

            KeepChargeLoop();
            ++ChargeTicks;
            if (ChargeLevel < Character.ListChargeLevelTicks.Count && ChargeTicks >= Character.ListChargeLevelTicks[ChargeLevel])
            {
                bool IsLastLevel = ChargeLevel == Character.ListChargeLevelTicks.Count - 1;
                if (!IsLastLevel || !Character.LastChargeNeedsSkill || HasChargeSkill)
                {
                    ++ChargeLevel;
                    StartFlash(Character.ChargeFlashTicks, RecoveryFlashColor);
                }
            }

            if (!IsAttackHeld)
            {
                ReleaseCharge();
                return Vector3.Zero;
            }

            float StickStrength = Direction.Length();
            Vector3 Walk = Direction;
            if (IsLockedOn)
            {
                FaceLockOn(Direction);
            }
            else
            {
                Walk *= Character.RunSpeed;
                if (StickStrength > 0.0001f)
                {
                    TurnToward(Direction);
                }
            }

            if (StickStrength < GuardWalkMinimumStick)
            {
                SetMotion(Character.ChargeMotion);
                return Walk;
            }

            SetMotion(Character.ChargeWalkMotion);
            MotionRate = (GuardWalkBaseSpeed + StickStrength / 2f) / GetMotionKeys(Character.ChargeWalkMotion).Speed;
            return Walk * GuardWalkRate;
        }

        /// <summary>
        /// The charge let loose: the jumping cut at its first level, the spinning cut at a later one, each wearing the weapon by its charge
        /// hit's release wear (2 and 3).
        /// </summary>
        private void ReleaseCharge()
        {
            if (Character.AttackKind == PlayerCharacter.AttackKinds.Smash)
            {
                ReleaseSmash();
                return;
            }

            if (ChargeLevel == 0 || GetChargeHit(ChargeLevel) == null)
            {
                SetFree();
                return;
            }

            ++SwingId;
            TicksSinceAttack = 0;
            NextSoundCue = 0;
            if (ChargeLevel == 1)
            {
                State = PlayerStates.JumpAttacking;
                JumpPhase = JumpPhases.Rising;
                HasJumped = false;
                ReleaseWear = GetChargeHit(ChargeLevel).ReleaseWear;
                StartMotion(Character.JumpRiseMotion);
                return;
            }

            State = PlayerStates.SpinAttacking;
            ReleaseWear = GetChargeHit(ChargeLevel).ReleaseWear;
            StartMotion(GetChargeHit(ChargeLevel).Motion);
            UpdateSpin();
        }

        /// <summary>
        /// GoroKey_Play: let go before 45 ticks, Goro swings again for 15 of the gauge (which may go below 0); after, he smashes the ground
        /// (motion 14, invincible), wearing the weapon by its charge hit's release wear (2), the gauge emptied.
        /// </summary>
        private void ReleaseSmash()
        {
            if (ChargeLevel == 0 || GetChargeHit(ChargeLevel) == null)
            {
                Gauge -= Character.ChargeRestartCost;
                StartComboHit(0);
                HasReleasedAttack = true;
                return;
            }

            ++SwingId;
            TicksSinceAttack = 0;
            NextSoundCue = 0;
            Gauge = 0f;
            State = PlayerStates.SpinAttacking;
            ReleaseWear = GetChargeHit(ChargeLevel).ReleaseWear;
            StartMotion(GetChargeHit(ChargeLevel).Motion);
            UpdateSpin();
        }

        /// <summary>
        /// The jumping cut. At key 187 of the leap (motion 15) the character jumps straight up at 2 a tick, slowed by 0.1 each tick. One key
        /// before the leap's end it hangs (motion 16) until it falls at 0.4, then cuts with its first charge hit (motion 3), falls (motion 25)
        /// one key before the cut's end until it is less than 2 above the ground, and lands (motion 17), free one key before its end.
        /// </summary>
        private void UpdateJump()
        {
            if (JumpPhase == JumpPhases.Rising)
            {
                MonsterMotion RiseKeys = GetMotionKeys(Character.JumpRiseMotion);
                float RiseKey = GetKeyFrame(RiseKeys.Start, RiseKeys.Speed);
                if (!HasJumped && RiseKey >= Character.JumpKey)
                {
                    HasJumped = true;
                    FallSpeed = -JumpSpeed;
                }

                if (RiseKey >= RiseKeys.End - 1)
                {
                    JumpPhase = JumpPhases.Hanging;
                    StartMotion(Character.JumpHangMotion);
                }

                return;
            }

            if (JumpPhase == JumpPhases.Hanging)
            {
                if (FallSpeed >= JumpStrikeFallSpeed)
                {
                    JumpPhase = JumpPhases.Striking;
                    StartMotion(GetChargeHit(ChargeLevel).Motion);
                }
                else
                {
                    return;
                }
            }

            if (JumpPhase == JumpPhases.Striking)
            {
                PlayerHit JumpHit = GetChargeHit(ChargeLevel);
                PlaySoundCues(JumpHit);
                FireShotSteps(ChargeLevel);
                if (MotionTime >= GetNextHitSeconds(JumpHit.Motion))
                {
                    JumpPhase = JumpPhases.Falling;
                    StartMotion(Character.JumpFallMotion);
                }

                return;
            }

            if (JumpPhase == JumpPhases.Falling)
            {
                if (GroundGap < JumpLandingGap)
                {
                    JumpPhase = JumpPhases.Landing;
                    StartMotion(Character.JumpLandMotion);
                }

                return;
            }

            if (MotionTime >= GetNextHitSeconds(Character.JumpLandMotion))
            {
                SetFree();
            }
        }

        /// <summary>
        /// The spinning cut: the character's last charge hit, its sounds and shots at their keys, free one key before the motion's end. Toan's
        /// shot leaves as the cut starts.
        /// </summary>
        private void UpdateSpin()
        {
            PlayerHit SpinHit = GetChargeHit(ChargeLevel);
            PlaySoundCues(SpinHit);
            FireShotSteps(ChargeLevel);
            if (MotionTime >= GetNextHitSeconds(SpinHit.Motion))
            {
                SetFree();
            }
        }

        private void StartComboHit(int Step)
        {
            State = PlayerStates.Attacking;
            IsBlowGuarded = false;
            NextSoundCue = 0;
            ComboStep = Step;
            ShotStepTime = -1f;
            if (Step == 0)
            {
                HasReleasedAttack = false;
            }

            ++SwingId;
            TicksSinceAttack = 0;
            IsNextHitQueued = false;
            Motion = Character.ListComboHit[Step].Motion;
            MotionTime = 0f;
            MotionRate = 1f;
        }

        private void SetFree()
        {
            State = PlayerStates.Free;
            SetMotion(Character.IdleMotion);
        }

        /// <summary>
        /// Toan stands free in his standing motion at once, as the end of a throw or a drink leaves him (driveNoInterpolate).
        /// </summary>
        private void SetFreeAtOnce()
        {
            State = PlayerStates.Free;
            SetMotionAtOnce(Character.IdleMotion);
        }

        /// <summary>
        /// A motion played from its start, even when it is the one already playing.
        /// </summary>
        private void StartMotion(int NewMotion)
        {
            Motion = NewMotion;
            ShotStepTime = -1f;
            MotionTime = 0f;
            MotionRate = 1f;
            IsBlendingMotion = false;
        }

        /// <summary>
        /// A changed motion is blended into over ten ticks (motion flags 0): the pose leaves the motion playing where it stands, and a blend
        /// already running goes on toward the new motion. The same motion goes on.
        /// </summary>
        private void SetMotion(int NewMotion)
        {
            MotionRate = 1f;
            if (Motion == NewMotion)
            {
                return;
            }

            if (!IsBlendingMotion || Motion != BlendMotion)
            {
                BlendFromMotion = Motion;
                BlendFromSeconds = GetMotionKeys(Motion).GetSeconds((float)Math.Floor(GetLeftKey()));
                MotionBlend = MotionBlendStep;
            }

            NextMotionTime = GetNextMotionTime(NewMotion);
            Motion = NewMotion;
            MotionTime = 0f;
            BlendMotion = NewMotion;
            IsBlendingMotion = true;
        }

        /// <summary>
        /// A changed motion starts at its first key without a blend (driveNoInterpolate, flag 4). The same motion goes on.
        /// </summary>
        private void SetMotionAtOnce(int NewMotion)
        {
            MotionRate = 1f;
            if (Motion != NewMotion)
            {
                Motion = NewMotion;
                MotionTime = 0f;
                IsBlendingMotion = false;
            }
        }

        /// <summary>
        /// One tick of the motion (SetMotionEX): a blend adds its step while the time holds, and once whole the new motion starts at the time
        /// it was blended toward; otherwise the time moves on at the motion's rate.
        /// </summary>
        private void AdvanceMotion()
        {
            if (IsBlendingMotion && Motion != BlendMotion)
            {
                IsBlendingMotion = false;
            }

            if (!IsBlendingMotion)
            {
                MotionTime += MotionRate / TicksPerSecond;
                return;
            }

            MotionBlend += MotionBlendStep;
            if (MotionBlend >= 1f)
            {
                IsBlendingMotion = false;
                MotionTime = NextMotionTime;
            }
        }

        /// <summary>
        /// The key the motion playing stands at, brought back over its keys when it loops.
        /// </summary>
        private float GetLeftKey()
        {
            MonsterMotion Keys = GetMotionKeys(Motion);
            float Key = Keys.Start + MotionTime * TicksPerSecond * Keys.Speed;
            float Span = Keys.End - Keys.Start;
            if (WasMotionLooping && Span > 0f && Key >= Keys.End)
            {
                Key = Keys.Start + (Key - Keys.Start) % Span;
            }

            return Key;
        }

        /// <summary>
        /// The time a changed motion starts at once blended into: its first key, or for motions 1 and 2 the key as far through it as the
        /// motion left was, two keys on (NextMotionTime_GET_EX).
        /// </summary>
        private float GetNextMotionTime(int NewMotion)
        {
            if (NewMotion < FirstPhaseMatchedMotion || NewMotion > LastPhaseMatchedMotion)
            {
                return 0f;
            }

            MonsterMotion LeftKeys = GetMotionKeys(Motion);
            MonsterMotion NewKeys = GetMotionKeys(NewMotion);
            if (LeftKeys.End <= LeftKeys.Start || NewKeys.Speed <= 0f)
            {
                return 0f;
            }

            float Progress = (GetLeftKey() - LeftKeys.Start) / (LeftKeys.End - LeftKeys.Start);
            int PhaseKey = (int)(NewKeys.Start + Progress * (NewKeys.End - NewKeys.Start));
            PhaseKey = Math.Max(Math.Min(PhaseKey, NewKeys.End), NewKeys.Start);
            return NewKeys.GetSeconds(PhaseKey + PhaseMatchedKeyShift);
        }

        /// <summary>
        /// Poses Toan's model at his motion, or between the motion left and the new one while a blend runs.
        /// </summary>
        public void PoseModel(CharacterModel Model)
        {
            if (IsBlendingMotion && Motion == BlendMotion)
            {
                Model.PoseBlend(BlendFromMotion, BlendFromSeconds, Motion, NextMotionTime, MotionBlend);
                TurnSpinFrame(Model);
                return;
            }

            Model.Pose(Motion, MotionTime, IsLooping);
            TurnSpinFrame(Model);
        }

        /// <summary>
        /// ShadowStep: the shadow model plays the body's motion at the body's time and blend, without the turns put on the body's frames.
        /// </summary>
        public void PoseShadowModel(CharacterModel ShadowModel)
        {
            if (IsBlendingMotion && Motion == BlendMotion)
            {
                ShadowModel.PoseBlend(BlendFromMotion, BlendFromSeconds, Motion, NextMotionTime, MotionBlend);
                return;
            }

            ShadowModel.Pose(Motion, MotionTime, IsLooping);
        }

        /// <summary>
        /// SetRotType(2) and SetRotation(0, y, 0): the spinning frame turns about Y on top of whatever pose the motion gave it.
        /// </summary>
        private void TurnSpinFrame(CharacterModel Model)
        {
            if (Character.SpinFrame.Length > 0)
            {
                Model.SetNodeTurnY(Character.SpinFrame, SpinAngle);
            }

            TurnLookFrame(Model);
        }

        /// <summary>
        /// The play loop's look_at: the look frame leans toward LookTarget while IsLookingAtTarget, on top of the motion; it stands as the
        /// motion poses it otherwise.
        /// </summary>
        private void TurnLookFrame(CharacterModel Model)
        {
            if (Character.LookFrame.Length == 0)
            {
                return;
            }

            if (!IsLookingAtTarget)
            {
                Model.ClearNodeTurn(Character.LookFrame);
                return;
            }

            Model.SetNodeLook(Character.LookFrame, Vector3.Transform(LookTarget, Matrix.Invert(World)));
        }

        /// <summary>
        /// motionDrive: the spinning frame's angle gains its step each tick and goes back by a full turn once it reaches pi.
        /// </summary>
        public void UpdateFrameSpin()
        {
            if (Character.SpinStep == 0f)
            {
                return;
            }

            SpinAngle += Character.SpinStep;
            if (SpinAngle >= MathHelper.Pi)
            {
                SpinAngle -= MathHelper.TwoPi;
            }
        }

        private void TurnToward(Vector3 Direction)
        {
            float TargetFacing = (float)Math.Atan2(Direction.X, Direction.Z);
            float Difference = MathHelper.WrapAngle(TargetFacing - Facing);

            if (Math.Abs(Difference) <= TurnSpeed)
            {
                Facing = TargetFacing;
            }
            else
            {
                Facing = MathHelper.WrapAngle(Facing + Math.Sign(Difference) * TurnSpeed);
            }
        }

        /// <summary>
        /// The feather's blue pulse: its angle gains 1/32 of a turn a tick while the feather works and falls back by pi past pi.
        /// </summary>
        private void UpdateSpeedPulse()
        {
            if (!IsSpeedBoosted)
            {
                return;
            }

            if (SpeedPulse >= MathHelper.Pi)
            {
                SpeedPulse -= MathHelper.Pi;
            }
            else
            {
                SpeedPulse += SpeedPulseStep;
            }
        }

        /// <summary>
        /// The dungeon loop counts 240 ticks whatever the weapon; each time, a Heal weapon gives back 1 HP (gameloop, before CUserStatus::Step).
        /// </summary>
        private void UpdateHealWeapon()
        {
            ++HealWeaponTicksPassed;
            if (HealWeaponTicksPassed < HealWeaponTicks)
            {
                return;
            }

            HealWeaponTicksPassed = 0;
            if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.Heal) && HP > 0)
            {
                Heal(1);
            }
        }

        /// <summary>
        /// CUserStatus::Step's drain for a dungeon: 0.003 x (1 + 0.2 x its number).
        /// </summary>
        public static float GetThirstPerTick(int DungeonNumber)
        {
            return ThirstPerTick * (1f + ThirstPerDungeon * DungeonNumber);
        }

        /// <summary>
        /// CUserStatus::Step: water drains every tick, moving or not, by 0.003 x (1 + 0.2 x the dungeon's index); the first dungeon gives 0.003.
        /// A thirst zone makes it five times as fast, Quench slows it, Thirst doubles it. Without water, Toan loses 1 HP every 120 ticks.
        /// </summary>
        private void UpdateThirst()
        {
            // A character without a water gauge, as in Dark Cloud 2, never thirsts.
            if (MaximumWater <= 0f)
            {
                return;
            }

            float Drain = GetThirstPerTick(DungeonNumber);
            if (IsInThirstZone)
            {
                Drain *= DungeonLimitZone.ThirstMultiplier;
            }

            if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.Quench))
            {
                Drain *= 0.8f;
            }

            if (Weapon.HasAbility(global::ProjectEternity.GameScreens.BrightSkyScreen.Weapon.WeaponAbilities.Thirst))
            {
                Drain *= 2f;
            }

            Water = Math.Max(0f, Water - Drain);

            if (Water <= 0f)
            {
                ++DryTicks;
                if (DryTicks >= DryDamageTicks)
                {
                    DryTicks = 0;
                    TakeDamage(1);
                }
            }
            else
            {
                DryTicks = 0;
            }
        }

        /// <summary>
        /// The timer of freeze and stamina, counted while either holds. When it runs out the game clears every ailment, a curse too.
        /// </summary>
        private void UpdateAilmentTimer()
        {
            if (AilmentTicks <= 0 || !HasAilment(Ailments.Freeze | Ailments.Stamina))
            {
                return;
            }

            --AilmentTicks;
            if (AilmentTicks == 0)
            {
                ActiveAilments = Ailments.None;
            }
        }

        /// <summary>
        /// BtStatusErrStep: one counter goes round every 180 ticks, poisoned or not. Each time it comes round, poison takes 4% of the maximum HP,
        /// whose number rises over Toan.
        /// </summary>
        private void UpdatePoison()
        {
            ++PoisonCounter;
            if (PoisonCounter < PoisonCycleTicks)
            {
                return;
            }

            PoisonCounter = 0;
            if (HasAilment(Ailments.Poison))
            {
                int PoisonDamage = (int)(PoisonRate * MaximumHP);
                ShowDamage(PoisonDamage);
                TakeDamage(PoisonDamage);
            }
        }

        /// <summary>
        /// HitValueEntry for Toan: the number follows him, from his height (CharaHeight) over his feet.
        /// </summary>
        private void ShowDamage(int Damage)
        {
            HitValues.AddOnPlayer(this, new Vector3(0f, Character.Height, 0f), Damage);
        }

        /// <summary>
        /// setUnitAmbientAnime: Toan's light flashes toward the colour and back once, over that many ticks. A new flash replaces the last one.
        /// </summary>
        public void StartFlash(float Ticks, Vector3 Color)
        {
            IsFlashing = true;
            FlashAngle = 0f;
            FlashTicks = Ticks;
            FlashColor = Color;
        }

        /// <summary>
        /// unitAmbientAnime's count, once a tick: half a turn of a sine over the flash's ticks, then the flash is over.
        /// </summary>
        private void UpdateFlash()
        {
            if (!IsFlashing)
            {
                return;
            }

            FlashAngle += MathHelper.Pi / FlashTicks;
            if (FlashAngle > MathHelper.Pi)
            {
                IsFlashing = false;
            }
        }

        /// <summary>
        /// The character's refill rate, or with a gun the rate its step gives (Osmond: heavy gun 1.5; machine gun and flame 0 until the gauge
        /// ran out, then 0.5).
        /// </summary>
        private float GetGaugeRate()
        {
            PlayerShotStep GunStep = GetGunStep();
            if (Character.AttackKind != PlayerCharacter.AttackKinds.Gun || GunStep == null)
            {
                return Character.GaugeRate;
            }

            if (IsGaugeExhausted)
            {
                return GunStep.ExhaustedRefillRate;
            }

            return GunStep.RefillRate;
        }

        /// <summary>
        /// How fast the attack gauge fills (the weapon's speed over 30): half as fast in goo, twice as fast with stamina, never under 1.
        /// </summary>
        private float GetGaugeGain()
        {
            float Gain = Weapon.GetTotalSpeed() / 30f;
            if (HasAilment(Ailments.Goo))
            {
                Gain *= GooGaugeRate;
            }

            if (HasAilment(Ailments.Stamina))
            {
                Gain *= StaminaGaugeRate;
            }

            return Math.Max(Gain, 1f);
        }

        /// <summary>
        /// BtSetStatusErr. Freeze lasts 300 ticks and clears stamina, poison and goo. Stamina (1800 ticks) does not take a frozen Toan, poison
        /// neither a frozen nor a strong one and clears goo, goo none of these nor a poisoned one. A curse always takes. Every ailment but stamina
        /// sounds the ailment sound when it takes.
        /// </summary>
        public void SetAilment(Ailments Ailment)
        {
            switch (Ailment)
            {
                case Ailments.Freeze:
                    ActiveAilments |= Ailments.Freeze;
                    ActiveAilments &= ~(Ailments.Stamina | Ailments.Poison | Ailments.Goo);
                    AilmentTicks = FreezeTicks;
                    GetSounds().Play(DungeonSoundNumbers.StatusAilment);
                    break;

                case Ailments.Stamina:
                    if (!HasAilment(Ailments.Freeze))
                    {
                        ActiveAilments |= Ailments.Stamina;
                        AilmentTicks = StaminaTicks;
                    }
                    break;

                case Ailments.Poison:
                    if (!HasAilment(Ailments.Freeze | Ailments.Stamina))
                    {
                        ActiveAilments |= Ailments.Poison;
                        ActiveAilments &= ~Ailments.Goo;
                        GetSounds().Play(DungeonSoundNumbers.StatusAilment);
                    }
                    break;

                case Ailments.Curse:
                    ActiveAilments |= Ailments.Curse;
                    GetSounds().Play(DungeonSoundNumbers.StatusAilment);
                    break;

                case Ailments.Goo:
                    if (!HasAilment(Ailments.Freeze | Ailments.Stamina | Ailments.Poison))
                    {
                        ActiveAilments |= Ailments.Goo;
                        GetSounds().Play(DungeonSoundNumbers.StatusAilment);
                    }
                    break;
            }
        }

        /// <summary>
        /// The ambient light Toan and what he holds are drawn with (CharaMain's draw), on the PS2's scale; the floor's lights stay as they are.
        /// The floor's ambient, or the feather's pulse (96 grey with blue rising by 96 times the sine of its angle), unless an ailment replaces it
        /// (BtStatusErrColorSet: frozen grey, in goo blue, poisoned purple, strong orange; a later one in that order wins, a curse gives none),
        /// and a flash wins over all (unitAmbientAnime: 64 plus its colour times the sine of
        /// its count).
        /// </summary>
        public Vector3 GetAmbient(Vector3 FloorAmbient)
        {
            Vector3 Ambient = FloorAmbient;

            if (IsSpeedBoosted)
            {
                Ambient = new Vector3(SpeedBoostAmbient, SpeedBoostAmbient, SpeedBoostAmbient + SpeedBoostAmbient * (float)Math.Sin(SpeedPulse));
            }

            if (HasAilment(Ailments.Freeze))
            {
                Ambient = FrozenColor;
            }

            if (HasAilment(Ailments.Goo))
            {
                Ambient = GooeyColor;
            }

            if (HasAilment(Ailments.Poison))
            {
                Ambient = PoisonedColor;
            }

            if (HasAilment(Ailments.Stamina))
            {
                Ambient = StrongColor;
            }

            if (IsFlashing)
            {
                Ambient = FlashBaseAmbient + FlashColor * (float)Math.Sin(FlashAngle);
            }

            return Ambient;
        }

        public bool HasAilment(Ailments Ailment)
        {
            return (ActiveAilments & Ailment) != 0;
        }

        /// <summary>
        /// HP restored at once, up to the maximum.
        /// </summary>
        public void Heal(int Amount)
        {
            HP = Math.Min(MaximumHP, HP + Amount);
        }

        /// <summary>
        /// LoadChara2 and GAME_TASK_CHARA_CHANGED: the member the player changes to stands where the last one stood and faces the same way,
        /// with the action gauge, money, pack and ground the party shares (BtActStatus is not reset). It starts standing (action_on and
        /// motion_no 0) and not locked on; its own HP, water, ailments and weapon are those it was left with.
        /// </summary>
        public void TakeOver(DungeonPlayer Previous)
        {
            HitValues.FollowPlayer(Previous, this);
            Position = Previous.Position;
            Facing = Previous.Facing;
            Gauge = Previous.Gauge;
            Money = Previous.Money;
            Pack = Previous.Pack;
            AilmentRandom = Previous.AilmentRandom;
            GroundFootSound = Previous.GroundFootSound;
            GroundKind = Previous.GroundKind;
            TicksSinceAttack = Previous.TicksSinceAttack;
            IsSpeedBoosted = Previous.IsSpeedBoosted;
            SpeedPulse = Previous.SpeedPulse;
            HudShakeTicks = Previous.HudShakeTicks;
            HudShakeY = Previous.HudShakeY;
            AimPosition = Position;
            LockOnPosition = Position;
            IsLockedOn = false;
            IsGuardHeld = false;
            IsAttackHeld = false;
            IsBlowGuarded = false;
            IsThrowReleased = false;
            IsDrinkFinished = false;
            ReleaseWear = 0f;
            ChargeLevel = 0;
            IsFlameCut = false;
            AreShotsEnded = false;
            IsChargeOrbLighting = false;
            IsChargeOrbSpent = false;
            AttackPhase = AttackPhases.Starting;
            ListFiredShotStep.Clear();
            ListMessage.Clear();
            FallSpeed = 0f;
            Push = Vector3.Zero;
            ResetMovePower();
            BlockPush = Vector3.Zero;
            AttackCooldown = 0;
            IsNextHitQueued = false;
            ComboStep = 0;
            StartMotion(Character.IdleMotion);
            State = PlayerStates.Free;
        }

        /// <summary>
        /// GAME_TASK_CHARA_CHANGED: the member the player changed to flashes white. A change the event script makes does not (selectChrUnit).
        /// </summary>
        public void FlashChange()
        {
            StartFlash(ChangeFlashTicks, ChangeFlashColor);
        }

        /// <summary>
        /// The change after the controlled character fell (swapped_on_death): a red flash and 0xA0 frames no hit reaches.
        /// </summary>
        public void StandIn()
        {
            RecoilTicks = StandInInvincibleTicks;
            StartFlash(StandInFlashTicks, HurtFlashColor);
        }

        /// <summary>
        /// Revival Powder: a fallen character stands up with half their maximum HP and no ailment, flashing blue.
        /// </summary>
        public void Revive()
        {
            HP = MaximumHP / 2;
            ActiveAilments = Ailments.None;
            AilmentTicks = 0;
            State = PlayerStates.Free;
            Motion = Character.IdleMotion;
            MotionTime = 0f;
            RecoilTicks = HurtRecoilTicks;
            StartFlash(RecoveryFlashTicks, RecoveryFlashColor);
        }

        /// <summary>
        /// GameInit and the way out of a dungeon: the member is whole again, without an ailment, and a fallen one stands. Its water stays as it is.
        /// </summary>
        public void Recover()
        {
            HP = MaximumHP;
            ActiveAilments = Ailments.None;
            AilmentTicks = 0;
            if (State == PlayerStates.Dead)
            {
                State = PlayerStates.Free;
                Motion = Character.IdleMotion;
                MotionTime = 0f;
                RecoilTicks = 0;
                HasPlayedKnockedOutSound = false;
            }
        }

        /// <summary>
        /// The party's sounds, with this character's voice.
        /// </summary>
        private DungeonSounds GetSounds()
        {
            Sounds.VoiceSet = Character.VoiceSet;
            return Sounds;
        }

        /// <summary>
        /// The game's move of the controlled member (movechara.cpp): MoveCheck with the flat move and the fall, then the fall grows by 0.1 a tick
        /// up to 10, and stops on landing, which also takes the ground's step sounds and kind (the kind is 0 off the ground). With no ground found
        /// the gap to the ground keeps its last value, as ground_height does. With no ground ahead, as when Dran's floor falls away, the move
        /// goes on and Toan falls; a jump rises until its speed turns.
        /// </summary>
        private void Move(Vector3 Movement, DungeonCollision Collision)
        {
            int Mode = Character.CollisionMode;
            if (IsInTown)
            {
                Mode = DungeonCollision.TownMode;
            }

            Collision.MoveCheck(Position, new Vector3(Movement.X, -FallSpeed, Movement.Z), Mode, MoveInfo);
            Position = MoveInfo.Position;
            FallSpeed = Math.Min(FallSpeed + Gravity, GetMaximumFallSpeed());
            GroundKind = 0;
            if (MoveInfo.IsLanded)
            {
                FallSpeed = 0f;
                GroundFootSound = MoveInfo.FootSound;
                GroundKind = MoveInfo.GroundKind;
            }

            if (MoveInfo.IsGroundFound)
            {
                GroundGap = Position.Y - MoveInfo.GroundPoint.Y;
            }

            if (IsInTown)
            {
                KeepInTown();
            }
        }

        /// <summary>
        /// EdMoveChara after its MoveCheck: who falls out of a town comes back from above it, and nobody goes below 0 in a house, whose lower floor has
        /// often no polygon of its own.
        /// </summary>
        private void KeepInTown()
        {
            if (Position.Y < TownDepth)
            {
                Position.Y = TownReturnHeight;
            }

            if (IsInHouse && Position.Y < HouseFloorHeight)
            {
                Position.Y = HouseFloorHeight;
                MoveInfo.IsLanded = true;
                FallSpeed = 0f;
                GroundGap = 0f;
            }
        }

        /// <summary>
        /// EdMoveChara: he runs with the stick pushed far enough, else walks, the slower the less it is pushed.
        /// </summary>
        private void SetTownMotion(float StickStrength)
        {
            float WalkKeySpeed = GetMotionKeys(TownWalkMotion).Speed;
            if (StickStrength > TownRunStick || WalkKeySpeed <= 0f)
            {
                SetMotion(Character.RunMotion);
                return;
            }

            SetMotion(TownWalkMotion);
            MotionRate = Math.Min(TownWalkRate * (TownWalkBase + StickStrength), MaximumTownWalkSpeed) / WalkKeySpeed;
        }

        /// <summary>
        /// EdMoveChara: the step in a town or a house, shorter on a slope by how far its ground leans.
        /// </summary>
        private float GetTownRunSpeed()
        {
            float Speed = TownRunSpeed;
            if (IsInHouse)
            {
                Speed = HouseRunSpeed;
            }

            if (MoveInfo.IsLanded)
            {
                Speed *= MoveInfo.GroundLevel;
            }

            return Speed;
        }

        private float GetMaximumFallSpeed()
        {
            if (IsInTown)
            {
                return MaximumTownFallSpeed;
            }

            return MaximumFallSpeed;
        }

        /// <summary>
        /// One tick of the blinking hit marks. Call it once a tick, after everything that can hit Toan.
        /// </summary>
        public void UpdateHitPointMarks()
        {
            foreach (DungeonHitPointMark ActiveMark in ArrayHitPointMark)
            {
                ActiveMark.Update();
            }
        }

        /// <summary>
        /// Water drunk at once, such as the 10 a Thirst weapon gives back for each monster it defeats.
        /// </summary>
        public void Drink(float Amount)
        {
            Water = MathHelper.Clamp(Water + Amount, 0f, MaximumWater);
        }

        public void TakeDamage(int Damage)
        {
            HP = Math.Max(0, HP - Damage);
            if (HP == 0)
            {
                State = PlayerStates.Dead;
                Motion = Character.DeathMotion;
                MotionTime = 0f;
                HasPlayedKnockedOutSound = false;
            }
        }

        /// <summary>
        /// A hit reached Toan (BtCheckDamageProc). Any hit ends what he was doing and refills his attack gauge. A blow knocks him down;
        /// another hit makes him flinch. Both give recoil ticks he cannot be hit in. A blow is blocked while he holds his guard (action 9), another
        /// hit while he guards at all (action 6): he takes no damage, no recoil, and is pushed for a tick, by 0.1 along the blow (the game's
        /// blow speed is always 1, scaled by a tenth) or by half the way from where the hit comes from. PushOrigin is the point he is pushed away
        /// from. A hit that is not a blow leaves a blinking mark at HitCenter, the centre of the hit, blocked or not. A hit he takes flashes him
        /// red, over 160 ticks for a blow and 80 for another hit, and raises the damage over him.
        /// Toan's defense, doubled with stamina, comes off the damage. The hit's effects take hold before the guard is looked at, so a blocked hit
        /// can still poison or rob him (ApplyHitEffects); Attacker is the monster whose damage sphere it was, or null for a shot or a blast.
        /// Returns the damage after the defense, which the attacker keeps as its last hit (last_hit_damage), blocked or not.
        /// </summary>
        public int ReceiveHit(int Damage, HitEffects Effects, bool IsBlow, Vector3 PushOrigin, Vector3 HitCenter, DungeonMonster Attacker)
        {
            bool IsBlocked = State == PlayerStates.Guarding;
            if (IsBlow)
            {
                IsBlocked = IsBlowGuarded;
            }

            Gauge = MaximumGauge;

            int Guard = Defense;
            if (HasAilment(Ailments.Stamina))
            {
                Guard *= StaminaDefenseRate;
            }

            int GuardedDamage = Math.Max((int)(Damage * MonsterStrength) - Guard, 0);
            int TakenDamage = GuardedDamage;
            ApplyHitEffects(Effects, Attacker);
            if ((Effects & HitEffects.HalvesHP) != 0)
            {
                TakenDamage = MaximumHP >> 1;
            }

            if (IsBlocked)
            {
                if (BlockedSoundTicksLeft <= 0)
                {
                    GetSounds().Play(DungeonSoundNumbers.HitBlocked);
                    BlockedSoundTicksLeft = BlockedSoundTicks;
                }

                Vector3 Away = Position - PushOrigin;
                Away.Y = 0f;
                if (IsBlow)
                {
                    if (Away.LengthSquared() > 0.0001f)
                    {
                        Away.Normalize();
                    }

                    BlockPush = Away * BlockedBlowPushRate;
                }
                else
                {
                    BlockPush = Away * BlockedHitPushRate;
                    ArrayHitPointMark[0].Set(HitCenter);
                }

                SetFree();
                return GuardedDamage;
            }

            if (IsBlow)
            {
                GetSounds().Play(DungeonSoundNumbers.CharacterHurt);
            }
            else
            {
                GetSounds().Play(DungeonSoundNumbers.CharacterHurtHeavy);
            }

            GetSounds().Play(DungeonSoundNumbers.PlayerHit);
            if (IsBlow)
            {
                StartFlash(BlowFlashTicks, HurtFlashColor);
                HudShakeTicks = BlowHudShakeTicks;
            }
            else
            {
                StartFlash(HitFlashTicks, HurtFlashColor);
                HudShakeTicks = HitHudShakeTicks;
            }

            ShowDamage(TakenDamage);
            TakeDamage(TakenDamage);
            WasHurt = TakenDamage > 0;
            if (State == PlayerStates.Dead)
            {
                return GuardedDamage;
            }

            if (IsBlow)
            {
                State = PlayerStates.Down;
                Motion = Character.DownMotion;
                RecoilTicks = BlowRecoilTicks;
                Vector3 Away = Position - PushOrigin;
                Away.Y = 0f;
                if (Away.LengthSquared() > 0.0001f)
                {
                    Away.Normalize();
                }

                Push = Away * DownPushSpeed;
            }
            else
            {
                ArrayHitPointMark[NextHitPointMark].Set(HitCenter);
                if (NextHitPointMark >= HitPointMarkCount - 1)
                {
                    NextHitPointMark = 0;
                }
                else
                {
                    ++NextHitPointMark;
                }

                State = PlayerStates.Hurt;
                Motion = Character.HurtMotion;
                RecoilTicks = HurtRecoilTicks;
            }

            MotionTime = 0f;
            MotionRate = 1f;
            return GuardedDamage;
        }

        /// <summary>
        /// The effects of a hit's flags, all from one roll of 0 to 99 (BtCheckDamageProc):
        /// StealsMoney, under 20, takes a fifth of Toan's money when he has more than 10 and gives it to the attacker, which drops it when defeated.
        /// Stamina, under 65, makes him strong. SureFreeze always freezes him; Freeze does under 65.
        /// Poison, Curse and Goo take hold under 65 when he does not have that ailment yet, each with its message.
        /// An amulet of the ailment in a quick-use slot wards it off instead, freeze included, and loses a use; the message says when it rips.
        /// </summary>
        private void ApplyHitEffects(HitEffects Effects, DungeonMonster Attacker)
        {
            int Roll = AilmentRandom.Next(100);

            if ((Effects & HitEffects.StealsMoney) != 0 && Roll < TheftChance && Attacker != null && Money > TheftMinimumMoney)
            {
                int StolenMoney = Money / TheftShare;
                Money -= StolenMoney;
                Attacker.StolenMoney += StolenMoney;
                GetSounds().Play(DungeonSoundNumbers.ItemGet);
                ListMessage.Add(MoneyStolenMessage);
            }

            if ((Effects & HitEffects.Stamina) != 0 && Roll < AilmentChance)
            {
                SetAilment(Ailments.Stamina);
            }

            if ((Effects & HitEffects.SureFreeze) != 0)
            {
                SetAilment(Ailments.Freeze);
            }

            if ((Effects & HitEffects.Freeze) != 0 && Roll < AilmentChance && !WardOff(Item.SpecialEffects.FreezeAmulet))
            {
                SetAilment(Ailments.Freeze);
            }

            if ((Effects & HitEffects.Poison) != 0 && Roll < AilmentChance && !HasAilment(Ailments.Poison) && !WardOff(Item.SpecialEffects.PoisonAmulet))
            {
                SetAilment(Ailments.Poison);
                ListMessage.Add(PoisonedMessage);
            }

            if ((Effects & HitEffects.Curse) != 0 && Roll < AilmentChance && !HasAilment(Ailments.Curse) && !WardOff(Item.SpecialEffects.CurseAmulet))
            {
                SetAilment(Ailments.Curse);
                ListMessage.Add(CursedMessage);
            }

            if ((Effects & HitEffects.Goo) != 0 && Roll < AilmentChance && !HasAilment(Ailments.Goo) && !WardOff(Item.SpecialEffects.GooAmulet))
            {
                SetAilment(Ailments.Goo);
                ListMessage.Add(GooeyMessage);
            }
        }

        /// <summary>
        /// CheckActItemSlot and SpendQuickItem: true when an amulet with this ward sits in a quick-use slot, which then loses a use.
        /// </summary>
        private bool WardOff(Item.SpecialEffects Amulet)
        {
            if (Pack == null)
            {
                return false;
            }

            int Slot = Pack.FindQuickSlot(Amulet);
            if (Slot < 0)
            {
                return false;
            }

            string AmuletName = Pack.ArrayQuickSlot[Slot].Definition.Name;
            if (Pack.WearQuickSlot(Slot))
            {
                ListMessage.Add("\"" + AmuletName + AmuletRippedMessage);
            }

            return true;
        }
    }
}
