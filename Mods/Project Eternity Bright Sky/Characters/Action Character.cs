using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A Dark Cloud 2 character driven by its own action script (CActionChara): Max runs mainchr/c01.stb, Monica mainchr/c02.stb. Each tick
    /// RunScript reads the pad, runs or resumes the script's program (200 by default, restarted when it ends) and moves the character; Step
    /// then applies the pushes the script asked for, plays the motion as CCharacter2::NormalDrive does, starts the sword trails the motions
    /// call for and moves the bullets. Ticks are the game's: 30 a second. Motions are named as in the model's KEY lines
    /// (PlayerCharacter.ListMotionName). The rules the game ties to the character (chr_no: Max's gun, Monica's magic, her magic sword and
    /// hiding the gun while holding a monster) follow PlayerCharacter.Number. Monica lifts monsters (_CHECK_CATCH) and throws them
    /// (_RELEASE_OBJ). The ridepod runs dungeon/act_script/robo.stb on its chain of parts (SetupRobo): its legs are the character, its arm,
    /// body, driver, pack and cap hang from frames of the chain (ActionCharacterPart); a motion started on the chain plays on each part that
    /// has it, a script may name a part to start, read or time a motion of it alone, and _RUN_ROBO_MOVE walks it on its legs.
    /// Not ported yet: items, stones, and the game's own MoveCheck (Bright Sky's wall push and ground search stand in for it).
    /// </summary>
    public class ActionCharacter : IScriptFunctionHost
    {
        public const int TicksPerSecond = 30;
        private const int GuardVibration = 96;
        private const int GuardVibrationTime = 6;
        private const int KnockdownVibration = 180;
        private const int KnockdownVibrationTime = 30;
        private const int HurtVibration = 128;
        private const int HurtVibrationTime = 20;

        public const int ProgramRunning = -1;
        public const int ProgramInit = 100;
        public const int ProgramReset = 150;
        public const int ProgramMain = 200;
        public const int ProgramDamageSmall = 500;
        public const int ProgramHold = 550;
        public const int ProgramDamageLarge = 600;
        public const int ProgramMeleeHit = 700;
        public const int ProgramDead = 1400;
        public const int ProgramLand = 1500;

        /// <summary>
        /// ACTION_DAMAGE_REQ: the reaction a hit asks RunScript for.
        /// </summary>
        public const int DamageRequestNone = 0;
        public const int DamageRequestSmall = 1;
        public const int DamageRequestLarge = 2;
        public const int DamageRequestDead = 4;
        public const int DamageRequestHold = 7;

        /// <summary>
        /// The hit _SET_SHOT fires with a gun that fires one bullet (ShotNormalGun), and how far it hurts.
        /// </summary>
        public const string NormalGunHitName = "ユリス銃攻撃";
        public const float NormalGunRange = 300f;

        public const int ObjectCount = 8;
        public const int SwordCueCount = 9;
        public const int DamageCount = 11;
        public const int SwordTrailCount = 1;

        /// <summary>
        /// USER_CHARA (chr_no): the character's number (PlayerCharacter.Number).
        /// </summary>
        public const int CharacterMax = 0;
        public const int CharacterMonica = 1;
        public const int CharacterRidepod = 2;
        public const int CharacterMonster = 3;

        /// <summary>
        /// WEAPON_SPECIAL bits the character's own rules read, and SetDamageParam's odds of keeping poison and stop on a hit.
        /// </summary>
        private const int SpecialPoison = 0x4;
        private const int SpecialStop = 0x8;
        private const int SpecialIncreaseWear = 0x20;
        private const int SpecialReduceWear = 0x40;
        private const int PoisonChance = 10;
        private const int StopChance = 20;
        private const float IncreaseWearRate = 1.3f;
        private const float ReduceWearRate = 0.8f;

        /// <summary>
        /// UsedItemAction's glow of an item eaten or drunk.
        /// </summary>
        private const string ItemGlowEffectName = "通常回復";

        /// <summary>
        /// EntryThrowItem's effect (手投げ爆弾) and ThrowItemObject's aim, 120 ahead of the character.
        /// </summary>
        private const string ThrowItemEffectName = "手投げ爆弾";
        private const float ThrowItemDistance = 120f;
        private const int ItemGiftCapsule = 0x130;
        private const int ItemGlowTicks = 0x2D;

        /// <summary>
        /// The hit bits (WEAPON_SPECIAL) of CheckDamage's conditions, their odds out of 100, the timers they set, the amulets that ward them
        /// off and the battle bank's sound of each.
        /// </summary>
        private const int HitPoison = 0x4;
        private const int HitStop = 0x8;
        private const int HitStone = 0x8000;
        private const int HitSlow = 0x10000;
        private const int HitCurse = 0x20000;
        private const int HitDry = 0x100000;
        private const int AmuletAntiPetrify = 0xFD;
        private const int AmuletNonStop = 0xFE;
        private const int AmuletAntiCurse = 0xFF;
        private const int AmuletAntiGoo = 0x100;
        private const int AmuletAntidote = 0x101;
        private const int SoundPoisoned = 0x18;
        private const int SoundSlowed = 0x52;
        private const int SoundPetrified = 0x53;
        private const int SoundStopped = 0x54;
        private const int SoundCursed = 0x55;

        /// <summary>
        /// The power condition's attack rate (RefreshParamater's weapon_rate).
        /// </summary>
        private const float PowerAttackRate = 1.5f;

        /// <summary>
        /// The Resurrection Powder held in an active slot: half the life back with a glow (pallet SetAnim(96, 180, 255, 1, 45)) and the
        /// 通常回復 effect, SYSTEM_SE_RECOVER.
        /// </summary>
        private const int ItemResurrectionPowder = 0x111;
        private const int SystemSoundRecover = 0xA;

        /// <summary>
        /// ACTION_MOVE_TYPE, the ridepod legs' move type: legs (RoboWalkMoveIF), treads (RoboTankMoveIF, the second faster with turning
        /// tires), wheels (RoboBikeMoveIF) and flight (RoboAirMoveIF, the second faster and turning quicker).
        /// </summary>
        public const int MoveRidepodWalk = 1;
        public const int MoveRidepodTank = 2;
        public const int MoveRidepodBike = 3;
        public const int MoveRidepodWalk2 = 4;
        public const int MoveRidepodTank2 = 5;
        public const int MoveRidepodAir = 6;
        public const int MoveRidepodAir2 = 7;

        /// <summary>
        /// ACTION_MOVE_MONSTER: Monica's monster forms (MonsterMoveIF); the same number as the ridepod's wheels, which _RUN_ROBO_MOVE reads.
        /// </summary>
        public const int MoveMonster = 3;

        /// <summary>
        /// WEAPON_ATTACK of the ridepod's arm (_GET_ATTK_TYPE): the ones _SHOT fires, a cannon (LAUNCHER), a machine gun, four lasers
        /// (RIDEPOD_LASER), missiles and a beam.
        /// </summary>
        public const int AttackRidepodCannon = 10;
        public const int AttackRidepodMachineGun = 30;
        public const int AttackRidepodLaser = 40;
        public const int AttackRidepodMissile = 70;
        public const int AttackRidepodBeam = 90;

        /// <summary>
        /// RoboTankMoveIF: treads move like legs, with the loop sound 14 (kept 3 ticks on voice 12) and dust every tick while moving (the
        /// foot effect kept 6 ticks); the second treads go 1.3 times faster and turn their four tires about Z by 2 degrees a tick for each
        /// unit of speed, backward.
        /// </summary>
        private const int RidepodTankLoopSound = 14;
        private const int RidepodTankFootEffectTicks = 6;
        private const float RidepodTank2Rate = 1.3f;
        private const float RidepodTireStep = 0.034906585f;
        private static readonly string[] ArrayRidepodTankTire = new string[] { "rf_tire", "rb_tire", "lf_tire", "lb_tire" };

        /// <summary>
        /// RoboBikeMoveIF: the stick forward speeds the wheels up by 0.2 a tick for its length, backward slows them by 0.15, from -3 to 12; a
        /// wall slows them by 0.1 toward 0. The legs turn by 2 degrees for each unit of speed and of the stick sideways, times 0.8 with L1
        /// held, else 0.2. Over 0.2 of speed they kick up dust and play the loop sound 16; the arm comes back by divisor 8. The front and back
        /// wheels turn with the speed and "katamuki" pitches with the slope between the ground under them (looked for from 50 above them down
        /// 100, else 10 under the ridepod, and at most 20 under it).
        /// </summary>
        private const float RidepodBikeForwardAcceleration = 0.2f;
        private const float RidepodBikeBackAcceleration = 0.15f;
        private const float RidepodBikeWallBrake = 0.1f;
        private const float RidepodBikeMaximumSpeed = 12f;
        private const float RidepodBikeMinimumSpeed = -3f;
        private const float RidepodBikeDustSpeed = 0.2f;
        private const int RidepodBikeLoopSound = 16;
        private const float RidepodBikeQuickTurnRate = 0.8f;
        private const float RidepodBikeTurnRate = 0.2f;
        private const float RidepodBikeTurnStick = 0.5f;
        private const float RidepodBikeArmReturnDivisor = 8f;
        private const float RidepodBikeProbeLift = 50f;
        private const float RidepodBikeProbeDepth = 100f;
        private const float RidepodBikeMissedGround = 10f;
        private const float RidepodBikeLowestGround = 20f;

        /// <summary>
        /// RoboAirMoveIF: the stick adds to a drift kept within 7 (the second flyer 8) on each axis and lost by 4% a tick; the flyer turns
        /// toward it by divisor 8 (the second 4). The first plays the loop sound 20 and spins its propellers about Y (prop1 back by 0.5067,
        /// prop2 forward by 0.4909 a tick), the second the loop sound 21; both kick up dust each tick.
        /// </summary>
        private const float RidepodAirLimit = 7f;
        private const float RidepodAir2Limit = 8f;
        private const float RidepodAirTurnDivisor = 8f;
        private const float RidepodAir2TurnDivisor = 4f;
        private const float RidepodAirDrag = 0.96f;
        private const int RidepodAirLoopSound = 20;
        private const int RidepodAir2LoopSound = 21;
        private const float RidepodPropeller1Step = -0.5067085f;
        private const float RidepodPropeller2Step = 0.49087387f;
        private const int RidepodMoveFootEffectTicks = 2;
        private const int RidepodLoopKeepTicks = 3;
        private const int RidepodLoopVoice = 12;

        /// <summary>
        /// _SHOT: two ticks between shots (four after a laser or beam). The arm fires from dcol00 and dcol01 in turn (the beam from the side
        /// the script names), the four lasers from the cannon of each corner in turn toward its barrel. A cannon shell flies 20 a tick toward
        /// 500 ahead, homing after 2 ticks for 30; missiles leave in a random spread. The machine gun keeps the loop sound 6 (10 ticks, voice
        /// 13) every third shot. Shells, missiles and lasers play the sound 7; lasers flash cyan, the beam orange from 20 ahead.
        /// </summary>
        private const int RidepodShotWait = 2;
        private const int RidepodLaserShotWait = 4;
        private const float RidepodShotDistance = 500f;
        private const float RidepodCannonSpeed = 20f;
        private const int RidepodCannonHomingDelay = 2;
        private const int RidepodCannonHomingTime = 30;
        private const float RidepodCannonRadius = 10f;
        private const float RidepodShotRadius = 5f;
        private const float RidepodBeamMuzzleDistance = 20f;
        private const int RidepodShotSound = 7;
        private const int RidepodMachineGunLoopSound = 6;
        private const int RidepodMachineGunLoopKeepTicks = 10;
        private const int RidepodMachineGunLoopEvery = 3;
        private const string RidepodCannonHitName = "ロボキャノン";
        private const string RidepodMachineGunHitName = "ロボマシンガン";
        private const string RidepodMissileHitName = "ロボランチャ";
        private const string RidepodLaserHitName = "ロボレーザー";
        private static readonly string[] ArrayRidepodCannonMuzzle = new string[] { "dcol_rf00", "dcol_lf00", "dcol_rb00", "dcol_lb00" };
        private static readonly string[] ArrayRidepodCannonBarrel = new string[] { "dcol_rf01", "dcol_lf01", "dcol_rb01", "dcol_lb01" };
        private static readonly Vector4 RidepodLaserFlashColor = new Vector4(0f, 128f, 128f, 160f);
        private static readonly Vector4 RidepodBeamFlashColor = new Vector4(128f, 64f, 0f, 160f);

        /// <summary>
        /// calcWeaponParam2 and calcWeaponParamWhp for the ridepod's arm: each shot wears 1 - 0.002 x durability over the hit's hit count, each
        /// punch or sword hit half the monster's wear (its whp) less 0.5% of it for each point of durability.
        /// </summary>
        private const float ShotWearDurabilityRate = 0.002f;
        private const float MeleeWearRate = 0.5f;

        /// <summary>
        /// AddAbsRate(slot, -0.1): a weapon (not the ridepod's) whose WHP runs out loses a tenth of its ABS gauge, none under 1 kept.
        /// </summary>
        private const float BrokenAbsRate = -0.1f;
        private const float MeleeWearDurabilityRate = 0.005f;

        /// <summary>
        /// RoboWalkMoveIF: the legs move at twice the stick a tick (mgFrameRate) and run from 0.8 of max_speed (4, its default); they turn
        /// toward the move by divisor 5 while locked on and 10 otherwise, while the arm turns toward the locked target by divisor 3, or back
        /// by divisor 16. The ridepod falls 3 a tick faster each tick, at most 5 (MoveCheck), and has no hard landing.
        /// </summary>
        private const float RidepodMaximumSpeed = 4f;
        private const float RidepodRunRate = 0.8f;
        private const float RidepodLockedTurnDivisor = 5f;
        private const float RidepodTurnDivisor = 10f;
        private const float RidepodArmAimDivisor = 3f;
        private const float RidepodArmReturnDivisor = 16f;
        private const float RidepodGravity = 3f;
        private const float RidepodMaximumFallSpeed = 5f;

        /// <summary>
        /// How far a wall must push a move back for it to count as hitting the wall (width_result &amp; 8).
        /// </summary>
        private const float WallHitDistance = 0.01f;
        private const string RidepodStandMotion = "立ち-足";
        private const string RidepodWalkMotion = "歩き-足";
        private const string RidepodRunMotion = "走り-足";
        private const string RidepodTreadStandMotion = "立ち-キャタピラ";
        private const string RidepodTreadWalkMotion = "歩き-キャタピラ";
        private const string RidepodTreadRunMotion = "走り-キャタピラ";
        private const string RidepodTurnRightMotion = "右旋回";
        private const string RidepodTurnLeftMotion = "左旋回";
        public const string RidepodArmPartName = "arm";

        /// <summary>
        /// ACTION_HOLD (hold_type, _CHECK_HAND_OBJ): nothing, an item about to be thrown, a monster lifted by _CHECK_CATCH, a random stone.
        /// </summary>
        public const int HoldNone = 0;
        public const int HoldItem = 1;
        public const int HoldEnemy = 3;
        public const int HoldStone = 4;

        /// <summary>
        /// _CHECK_CATCH costs a twentieth of the life left (AddHp_Rate(-0.05, HP_RATE_OF_NOW_KEEP_ONE)); _RELEASE_OBJ throws the monster 100
        /// ahead, or toward the locked monster's first target entry up to 120, in a parabola of 10 ticks falling 0.6 a tick.
        /// </summary>
        private const float CatchLifeRate = 0.05f;
        private const float ThrowDistance = 100f;
        private const float ThrowLockedLimit = 120f;
        private const float ThrowGravity = 0.6f;
        private const float ThrowTicks = 10f;
        private const int ReleaseNoHitTicks = 5;

        /// <summary>
        /// ShotMonicaMagic: the armlet's magic by its strongest element of the first four (GetActiveElem: fire, ice, thunder, wind), tinted by
        /// that element's value over 255 times 1.5, with the hit モニカ魔法 hurting up to 500 away; its shot sound is 13 of her bank.
        /// _GET_RING_COLOR gives the element's colour.
        /// </summary>
        public const string MagicHitName = "モニカ魔法";
        private const float MagicRange = 500f;
        private const float MagicTintRate = 1.5f;
        private const int SoundMagic = 13;
        private const int MagicElementCount = 4;
        private static readonly string[] ArrayMagicEffectName = new string[] { "モニカ魔法－火", "モニカ魔法－氷", "モニカ魔法－雷", "モニカ魔法－風" };
        private static readonly int[] ArrayRingColor = new int[] { 255, 64, 64, 128, 255, 255, 128, 64, 255, 96, 255, 160 };

        /// <summary>
        /// The magic sword (CBattleCharaInfo's magic_sword): Monica guarding an elemental hit with a sword above 30 of durability keeps its
        /// damage, up to (durability - 32) / 16 + 3 charges (at most 7, none below 32); _SET_SPECIAL_SHOT throws them all, 5 ticks apart.
        /// </summary>
        private const int MagicSwordGuardDurability = 30;
        private const int MagicSwordLowestDurability = 32;
        private const int MagicSwordDurabilityStep = 16;
        private const int MagicSwordFirstCharges = 3;
        public const int MagicSwordMaximumCharges = 7;
        private const int MagicSwordShotWait = 5;

        /// <summary>
        /// _SET_SHOT for Max aims from the gun's grip along its barrel to the muzzle.
        /// </summary>
        public const string GunGripFrame = "gcol00";
        public const string GunMuzzleFrame = "sp";

        /// <summary>
        /// The frame CActionChara::Step pitches toward the locked monster while the script aims the gun (_SET_DIR_GUN).
        /// </summary>
        public const string GunArmFrame = "L_arm";

        public const int MoveCollisionMode = 1;
        public const int ShotCollisionMode = 4;

        /// <summary>
        /// WEAPON_ATTACK_GUN and WEAPON_ATTACK_GUN_2: guns that fire one bullet, waiting the script's ticks between two.
        /// </summary>
        public const int ShotTypeGun = 0;
        public const int ShotTypeGunSecond = 11;

        /// <summary>
        /// WEAPON_ATTACK_LAUNCHER, WEAPON_ATTACK_LASER and WEAPON_ATTACK_MACHINE_GUN, with the hits ShotGrenadGun, ShotLaserGun and _SET_SHOT's
        /// ShotMachineGun give their shots and how far those hurt.
        /// </summary>
        public const int ShotTypeLauncher = 10;
        public const int ShotTypeLaser = 20;
        public const int ShotTypeMachineGun = 30;
        public const string MachineGunHitName = "Ｙマシンガン";
        public const float MachineGunRange = 300f;
        public const string GrenadeHitName = "グレネードG";
        public const string LaserHitName = "レーザーG";
        public const float GrenadeRange = 500f;

        /// <summary>
        /// ShotGrenadGun aims 500 ahead and lifts the grenade by 0.1; its grenade flies at 20 and homes on Max's target from its 4th tick to its
        /// 30th.
        /// </summary>
        private const float GrenadeAimDistance = 500f;
        private const float GrenadeLift = 0.1f;
        private const float GrenadeSpeed = 20f;
        private const int GrenadeHomingDelay = 4;
        private const int GrenadeHomingTime = 30;

        /// <summary>
        /// ShotLaserGun: the beam starts 20 ahead of the grip at 30 a tick and does not home.
        /// </summary>
        private const float LaserMuzzleDistance = 20f;
        private const float LaserSpeed = 30f;
        private const int LaserHomingDelay = 99999;

        /// <summary>
        /// ShotMachineGun keeps the shot sound looping 5 ticks after the last shot, on voice 13.
        /// </summary>
        private const int MachineGunLoopKeepTicks = 5;
        private const int MachineGunLoopVoice = 13;

        private const string StandMotion = "立ち";
        private const string BattleStandMotion = "バトル立ち";
        private const string RunMotion = "走り";
        private const string WalkMotion = "歩き";
        private const string FallMotion = "落下中";
        private const string LandMotion = "着地";
        private const string LiftStandMotion = "持ち上げ停止";
        private const string LiftWalkMotion = "持ち上げ歩き";
        private const string ChargeLoopMotion = "ためループ";
        private const string ChargeMoveMotion = "ため移動";
        private const string BattleWalkFrontMotion = "バトル歩き（前）";
        private const string BattleWalkBackMotion = "バトル歩き（後）";
        private const string BattleWalkRightMotion = "バトル歩き（右）";
        private const string BattleWalkLeftMotion = "バトル歩き（左）";

        /// <summary>
        /// Lock-on (RockOn, HumanMoveIF, the end of Step in DNG_LOCK_ON_NEAREST): locked, the character walks at 1.8 instead of 3 facing
        /// the target, at up to 0.6 of the stick and half the step; the lock holds within 300 of the target and otherwise jumps to the
        /// nearest within 400. The cancel button locks, steps to the next monster by distance, or lets go when the character moves away
        /// from the target (the cosine under -0.2). Its sounds are the system bank's SYSTEM_SE_LOCK_ON and SYSTEM_SE_LOCK_OFF.
        /// </summary>
        private const float LockedMoveSpeed = 1.8f;
        private const float LockedWalkLimit = 0.6f;
        private const float LockKeepRange = 300f;
        private const float LockReleaseDot = -0.2f;
        private const float BattleWalkFrontAngle = 1f;
        private const float BattleWalkBackAngle = 2.4f;
        private const string SystemSoundBank = "SY_000";
        private const int SystemSoundLockOn = 0x1A;
        private const int SystemSoundLockOff = 0x1B;

        /// <summary>
        /// _CHECK_BACK_KEY: the stick counts as pulled back within 0.4 PI of the character's back.
        /// </summary>
        private const float BackKeyTolerance = 1.2566371f;

        /// <summary>
        /// mgFrameRate: the game moves twice as far each tick as its 60 Hz speeds say, since a tick lasts two frames.
        /// </summary>
        private const float FrameRate = 2f;
        private const float MoveSpeed = 3f;

        /// <summary>
        /// MonsterMoveIF: locked on, the form moves at 0.6 of its speed, and walks no slower than 0.45 of its walk.
        /// </summary>
        private const float MonsterLockedSpeedRate = 0.6f;
        private const float MonsterLowestStep = 0.45f;

        /// <summary>
        /// _SET_BOMB: SetHpRate(0.05), the life left after the form blows itself up.
        /// </summary>
        private const float BombLifeRate = 0.05f;
        private const float RunStickLength = 0.65f;
        private const float TurnDivisor = 5f;
        private const float Gravity = 0.5f;
        private const float MaximumFallSpeed = 3.5f;
        private const float LowestHeight = -500f;
        private const float RespawnHeight = 500f;
        private const float GroundProbeLift = 10f;
        private const float GroundProbeDepth = 20f;
        private const float GroundMargin = 4f;
        public const int SwordCueWait = 5;

        /// <summary>
        /// Sounds of CActionChara::CheckDamage (the battle bank: guarded 0x21, hit 0x16; Max's bank: guarded 0x1D, hit 0x24) and of
        /// ShotNormalGun (Max's bank 5).
        /// </summary>
        private const int SoundGuardBattle = 0x21;
        private const int SoundGuardCharacter = 0x1D;
        private const int SoundHurtCharacter = 0x24;
        private const int SoundHurtBattle = 0x16;
        private const int SoundShot = 5;
        private const int SoundEmptyGun = 4;

        /// <summary>
        /// The effects of ShotNormalGun and GuardEffectSet, from Max's effect list; the bullet's effect flies along 20 times the barrel.
        /// </summary>
        public const string BulletEffectName = "銃弾";
        public const string MuzzleFlashEffectName = "マズルフラッシュ";
        public const string GuardEffectName = "ガードエフェクトＡ";

        /// <summary>
        /// DngStep's step effects, by the ground's step sounds (0 to 34): sand dust (足砂煙) on 7, 8, 14 and 16, dust and grass (足芝生) on 1,
        /// a water splash (足水パシャ) on 11 and 18.
        /// </summary>
        public const string FootDustEffectName = "足砂煙";
        public const string FootGrassEffectName = "足芝生";
        public const string FootSplashEffectName = "足水パシャ";
        private const int FootGroundGrass = 1;
        private static readonly int[] ArrayFootDustGround = new int[] { 7, 8, 14, 16 };

        /// <summary>
        /// ShotLaserGun's muzzle flash values 1 to 4 for the green, blue and purple beams (the flash's value 0 is 1).
        /// </summary>
        private static readonly Vector4[] ArrayLaserFlashColor = new Vector4[] { new Vector4(64f, 128f, 64f, 128f), new Vector4(64f, 64f, 128f, 128f),
            new Vector4(128f, 32f, 128f, 180f) };
        private static readonly int[] ArrayFootSplashGround = new int[] { 11, 18 };
        private const float BulletEffectSpeed = 20f;


        public readonly PlayerCharacter Character;
        public Weapon MainWeapon;
        public Weapon SubWeapon;
        private readonly MonsterScriptMachine Machine;
        public ActionMotion Motion;
        private readonly CharacterModel BodyModel;
        private CharacterModel MainWeaponModel;
        private CharacterModel SubWeaponModel;
        private readonly string[] ArrayObjectName;
        private readonly List<ActionSwordCue> ListSwordCue;
        public readonly List<ActionDamage> ListDamage;
        public readonly SwordAfterEffect Trail;
        public readonly List<ActionBullet> ListBullet;
        public readonly ActionMonsters Monsters;
        public readonly ActionPalette Palette;
        private readonly List<Vector3> ListSpherePosition;
        private readonly List<float> ListSphereSize;
        private ActionSoundCues SoundCues;

        /// <summary>
        /// The parts hung from the character's chain, in its order (none for Max and Monica, whose weapons are hung apart).
        /// </summary>
        public readonly List<ActionCharacterPart> ListPart;

        /// <summary>
        /// default_motion (_SET_DEFAULT_MOS): the motion events put the character back in, 立ち unless its script says otherwise.
        /// </summary>
        public string DefaultMotionName;

        /// <summary>
        /// sound_info.foot_sound_id: the step sounds of the ground Max landed on, -1 in the air. A ground without its own takes the map's
        /// (DefaultFootSound, the map's DEF_FOOT).
        /// </summary>
        public int FootSound;
        public int DefaultFootSound;

        /// <summary>
        /// Script functions the character met and does not know, by number, once each.
        /// </summary>
        public readonly List<int> ListUnknownFunction;

        public Vector3 Position;
        public float Facing;
        public Vector3 Velocity;
        public Vector3 OldPosition;
        private Vector3 FrontVector;
        private ActionCharacterInput Input;

        private int Program;
        private int ProgramNumber;


        private int PadHistory;
        private int AccumulatedPad;

        private float MoveAcceleration;
        private float OldAngle;
        private float StickAngle;
        private int StickTime;
        private bool IsStanding;
        private bool IsMenuAllowed;
        private bool IsLanded;

        private Vector3 AddVector;
        private float AddSpeed;
        private float AddDecel;
        private int AddTime;
        private Vector3 BlowVector;
        private float BlowSpeed;
        private float BlowDecel;
        private int BlowTime;
        private float BlowRate;

        private int ShotWait;

        /// <summary>
        /// The weapons as the player owns them, worn by their hits (calcWeaponParamWhp, slot 0) and shots (calcWeaponParam2, slot 1): the first
        /// hand (the ridepod's arm, which also wears for its shots), and the second hand (Max's gun, Monica's armlet; null for the ridepod).
        /// </summary>
        public OwnedWeapon WornWeapon;
        public OwnedWeapon WornSubWeapon;

        /// <summary>
        /// accele.speed of the ridepod's wheels and accele.accele of its flight (RoboBikeMoveIF, RoboAirMoveIF), and the turns of its
        /// tires and propellers.
        /// </summary>
        private float RidepodSpeed;
        private Vector3 RidepodDrift;
        private float RidepodWheelTurn;
        private float RidepodPropeller1Turn;
        private float RidepodPropeller2Turn;

        /// <summary>
        /// _SHOT's static sw, canon_slot and machine gun count.
        /// </summary>
        private bool IsRidepodRightMuzzle;
        private int RidepodCannonSlot;
        private int RidepodMachineGunCount;
        private readonly Random ShotRandom;

        /// <summary>
        /// sound_info.foot_effect_wait set by the ridepod's moves: the ground's step effect each tick while it lasts.
        /// </summary>
        private int FootEffectWait;

        /// <summary>
        /// move_check.width_result &amp; 8: the last move was pushed back by a wall.
        /// </summary>
        private bool IsWallHit;
        private DungeonCollision ScriptCollision;

        public int Murderous;
        public int MurderousTime;
        private int MutekiTime;
        private int DamageTime;
        private int Stagger;
        private int StaggerTime;
        private bool IsMeleeHit;
        private int DamageRequest;
        private bool IsDeathRequested;

        /// <summary>
        /// Life, as CBattleCharaInfo keeps it, and the monster aimed at (its character number, -1 for none).
        /// </summary>
        public int HP;
        public int TargetNumber;

        /// <summary>
        /// The highest life of the character's party member (with its Fruits of Eden).
        /// </summary>
        public int MaximumHP;

        /// <summary>
        /// The defence the character's member gained from food (the Potato Pie, the Witch Parfait), added to its own.
        /// </summary>
        public int DefenseBonus;

        /// <summary>
        /// The party's active items, used by _SET_ITEM_USED; null for none.
        /// </summary>
        public DarkCloud2ActiveItems ActiveItems;

        /// <summary>
        /// The conditions of the character's party member.
        /// </summary>
        public ActionCharacterStatus Status;

        /// <summary>
        /// The badge of Monica's monster form, null for another character: its ABS takes the experience (AddAbs for BATTLE_CHARA_MONSTER).
        /// </summary>
        public MonsterBadge FormBadge;

        /// <summary>
        /// The form's monster number (_GET_MONS_ID, -1 for another character), its attack (RefreshParamater's first weapon slot, which every
        /// hit of the form deals) and the user_mons_id of its monster (_GET_USER_MONS_ID of the floor's monsters).
        /// </summary>
        public int FormMonsterNumber;
        public int FormAttack;
        public int FormUserMonsterId;

        /// <summary>
        /// IsRunDeadEvent for the form: its badge's WHP is gone.
        /// </summary>
        public bool IsFormSpent;

        /// <summary>
        /// accele.move_speed, set by _SET_MOVE_SPEED for MonsterMoveIF (3 at first).
        /// </summary>
        private float FormMoveSpeed;

        /// <summary>
        /// lock_on: the character holds TargetNumber; target_dot: the cosine between where it moves and the target, as RockOn last found it.
        /// </summary>
        public bool IsLockedOn;
        private float TargetDot;
        private int GuardFlag;
        private int HoldType;
        private bool IsGunDirected;

        /// <summary>
        /// The monster _CHECK_CATCH lifted, hanging from the frame it was caught with, until _RELEASE_OBJ drops or throws it.
        /// </summary>
        private ActionMonster HeldMonster;
        private string CatchFrameName;

        /// <summary>
        /// throw_effect: the effect holding the item in the character's hand until it is thrown.
        /// </summary>
        private ActionEffect ThrowEffect;
        private PartyBagSlot ThrownSlot;

        /// <summary>
        /// hold_parts and hold_frame of a lifted random stone: it hangs 1 under the frame, turned as the character, until _RELEASE_OBJ.
        /// </summary>
        private ActionRandomStone HeldStone;
        private string StoneFrameName;

        /// <summary>
        /// Show(0, 0) on the "sword" and "shot" chains: the weapons are hidden while a monster is held.
        /// </summary>
        public bool IsMainWeaponShown;
        public bool IsSubWeaponShown;

        /// <summary>
        /// magic_sword_elem, magic_sword_num and magic_sword_pow: the element and the damages Monica's sword keeps from guarded hits.
        /// </summary>
        private int MagicSwordElement;
        private int MagicSwordCount;
        private readonly int[] ArrayMagicSwordPower;


        public Matrix World
        {
            get
            {
                return Matrix.CreateRotationY(Facing) * Matrix.CreateTranslation(Position);
            }
        }

        /// <summary>
        /// Whether the guard is up (_SET_GUARD_FLAG), for hits once monsters come.
        /// </summary>
        public bool IsGuarding
        {
            get
            {
                return GuardFlag != 0;
            }
        }

        public bool IsInvincible
        {
            get
            {
                return MutekiTime > 0;
            }
        }

        public float BodyWidth
        {
            get
            {
                return Character.BodyWidth;
            }
        }

        /// <summary>
        /// CheckRunEvent: Max stands free to act, the time the HUD's cursor shows and the menu may open.
        /// </summary>
        public bool CanOpenMenu
        {
            get
            {
                return IsMenuAllowed;
            }
        }

        /// <summary>
        /// move_check.landed.
        /// </summary>
        public bool IsOnGround
        {
            get
            {
                return IsLanded;
            }
        }

        public float BodyHeight
        {
            get
            {
                return Character.Height;
            }
        }

        public string NowMotionName
        {
            get
            {
                return Motion.NowMotionName;
            }
        }

        public int CurrentProgram
        {
            get
            {
                return Program;
            }
        }

        /// <summary>
        /// GetMagicSwordCounterNow, GetMagicSwordCounterMax and GetMagicSwordElem for the HUD: nothing for any character but Monica.
        /// </summary>
        public int MagicSwordCharges
        {
            get
            {
                if (Character.Number != CharacterMonica)
                {
                    return 0;
                }

                return MagicSwordCount;
            }
        }

        public int MagicSwordElementShown
        {
            get
            {
                if (Character.Number != CharacterMonica)
                {
                    return -1;
                }

                return MagicSwordElement;
            }
        }

        /// <summary>
        /// The character starts as CActionChara::InitScript leaves it: its script reset, program 100 run, program 200 next.
        /// </summary>
        /// <summary>
        /// ListPartModel holds the model of each part of the character's file, in its order.
        /// </summary>
        public ActionCharacter(PlayerCharacter Character, MonsterScript Script, Weapon MainWeapon, Weapon SubWeapon, CharacterModel BodyModel,
            List<CharacterModel> ListPartModel, CharacterModel MainWeaponModel, CharacterModel SubWeaponModel, ActionMonsters Monsters, Vector3 Position,
            float Facing)
        {
            this.Character = Character;
            this.MainWeapon = MainWeapon;
            this.SubWeapon = SubWeapon;
            this.BodyModel = BodyModel;
            this.MainWeaponModel = MainWeaponModel;
            this.SubWeaponModel = SubWeaponModel;
            this.Monsters = Monsters;
            this.Position = Position;
            this.Facing = Facing;
            OldPosition = Position;

            Machine = null;
            if (Script != null)
            {
                Machine = new MonsterScriptMachine(Script);
            }

            ArrayObjectName = new string[ObjectCount];
            ListSwordCue = new List<ActionSwordCue>();
            ListDamage = new List<ActionDamage>();
            Trail = new SwordAfterEffect();
            ListBullet = new List<ActionBullet>();
            ListUnknownFunction = new List<int>();
            Palette = new ActionPalette();
            ListSpherePosition = new List<Vector3>();
            ListSphereSize = new List<float>();
            ArrayMagicSwordPower = new int[MagicSwordMaximumCharges];
            SoundCues = new ActionSoundCues(Character.ListSoundCue);
            FootSound = -1;
            DefaultFootSound = 0;

            Velocity = Vector3.Zero;
            FrontVector = new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing));
            Input = new ActionCharacterInput();
            Program = 0;
            ProgramNumber = ProgramMain;

            Motion = new ActionMotion(Character.ListMotion, Character.ListMotionName);
            DefaultMotionName = StandMotion;
            ListPart = new List<ActionCharacterPart>();
            for (int P = 0; P < Character.ListPart.Count && P < ListPartModel.Count; ++P)
            {
                ActionCharacterPart NewPart = new ActionCharacterPart(Character.ListPart[P], ListPartModel[P]);
                Vector3 ParentRest = GetFrameRestTranslation(NewPart.Definition.ParentFrame);
                if (Character.Number == CharacterRidepod && NewPart.Definition.Name == RidepodArmPartName)
                {
                    // Every arm keeps at its first chain joint a copy of a legs' body joint (arm01's chn189 is leg01's body1, arm10's chn4
                    // stands 18.2 high): without it taken out, the arm and all hung from it float that high over any legs.
                    NewPart.RootOffset = NewPart.Model.GetTopChainRestTranslation();
                }
                else if (ParentRest != Vector3.Zero && NewPart.Model.HasTopRestTranslation(ParentRest))
                {
                    NewPart.RootOffset = ParentRest;
                }

                ListPart.Add(NewPart);
            }

            WornWeapon = null;
            WornSubWeapon = null;
            RidepodSpeed = 0f;
            RidepodDrift = Vector3.Zero;
            RidepodWheelTurn = 0f;
            RidepodPropeller1Turn = 0f;
            RidepodPropeller2Turn = 0f;
            IsRidepodRightMuzzle = true;
            RidepodCannonSlot = 0;
            RidepodMachineGunCount = 0;
            ShotRandom = new Random();
            FootEffectWait = 0;
            IsWallHit = false;
            ScriptCollision = null;

            PadHistory = 0;
            AccumulatedPad = 0;
            MoveAcceleration = 0f;
            OldAngle = 0f;
            StickAngle = 0f;
            StickTime = 0;
            IsStanding = true;
            IsMenuAllowed = false;
            IsLanded = true;

            AddVector = Vector3.Zero;
            BlowVector = Vector3.Zero;
            BlowRate = 1f;
            ShotWait = 0;
            Murderous = 0;
            MurderousTime = 0;
            MutekiTime = 0;
            GuardFlag = 0;
            IsGunDirected = false;
            HeldMonster = null;
            CatchFrameName = null;
            ThrowEffect = null;
            ThrownSlot = null;
            IsMainWeaponShown = true;
            HeldStone = null;
            StoneFrameName = null;
            IsSubWeaponShown = true;
            MagicSwordElement = -1;
            MagicSwordCount = 0;
            DamageTime = 0;
            Stagger = 0;
            StaggerTime = 0;
            IsMeleeHit = false;
            DamageRequest = DamageRequestNone;
            IsDeathRequested = false;
            FormBadge = null;
            FormMonsterNumber = -1;
            FormAttack = 0;
            FormUserMonsterId = -1;
            IsFormSpent = false;
            FormMoveSpeed = MoveSpeed;
            HP = Character.MaximumHP;
            MaximumHP = Character.MaximumHP;
            Status = new ActionCharacterStatus();
            TargetNumber = -1;
            IsLockedOn = false;
            TargetDot = 0f;

            ResetScript();
            if (Machine != null && Machine.HasProgram(ProgramInit))
            {
                Machine.Run(ProgramInit, this, null);
            }

            ProgramNumber = ProgramMain;
        }

        /// <summary>
        /// CActionChara::ResetScript: no frame named, no damage, the trail cleared, nothing held, no push.
        /// </summary>
        private void ResetScript()
        {
            for (int O = 0; O < ObjectCount; ++O)
            {
                ArrayObjectName[O] = null;
            }

            DeleteDamage();
            ListDamage.Clear();
            Trail.Clear();
            HoldType = HoldNone;
            AddSpeed = 0f;
            AddTime = 0;
            BlowSpeed = 0f;
            BlowTime = 0;
        }

        /// <summary>
        /// CActionChara::RunScript for the player: the pad history and the held count, the script's program, then the move against the floor,
        /// gravity, the hard landing and the damage windows of the frame the motion stands on.
        /// </summary>
        public void RunScript(ActionCharacterInput Input, DungeonCollision Collision)
        {
            this.Input = Input;
            ScriptCollision = Collision;
            IsMenuAllowed = false;
            IsGunDirected = false;
            OldPosition = Position;

            PadHistory |= Input.GetButton(50);
            if (Input.GetButton(56) != 0)
            {
                ++AccumulatedPad;
            }
            else
            {
                AccumulatedPad = 0;
            }

            RequestReaction();

            if (Machine != null)
            {
                if (ProgramNumber != ProgramRunning)
                {
                    if (Machine.HasProgram(ProgramNumber))
                    {
                        Machine.Run(ProgramNumber, this, null);
                        ProgramNumber = ProgramRunning;
                    }
                }
                else
                {
                    Machine.Resume(this, null);
                    if (Machine.IsEnd)
                    {
                        ProgramNumber = ProgramMain;
                    }
                }
            }

            Vector3 OldVelocity = Velocity;
            Vector3 AdjustedVelocity = Monsters.PushPlayer(Position, Velocity, BodyWidth, BodyHeight);
            Vector3 NewPosition = MoveCheck(AdjustedVelocity, Collision);
            AdjustedVelocity.X = NewPosition.X - Position.X;
            AdjustedVelocity.Z = NewPosition.Z - Position.Z;

            if (IsLanded)
            {
                AdjustedVelocity.Y = 0f;
            }
            else if (Character.Number == CharacterRidepod)
            {
                AdjustedVelocity.Y -= RidepodGravity;
                if (AdjustedVelocity.Y <= -RidepodMaximumFallSpeed)
                {
                    AdjustedVelocity.Y = -RidepodMaximumFallSpeed;
                }
            }
            else
            {
                AdjustedVelocity.Y -= Gravity;
                if (AdjustedVelocity.Y <= -MaximumFallSpeed)
                {
                    AdjustedVelocity.Y = -MaximumFallSpeed;
                }
            }

            if (NewPosition.Y < LowestHeight)
            {
                NewPosition.Y = RespawnHeight;
            }

            Position = NewPosition;
            Velocity = AdjustedVelocity;

            if (HoldType == 0 && Character.Number != CharacterRidepod && IsLanded && OldVelocity.Y <= -MaximumFallSpeed)
            {
                Motion.SetMotion(LandMotion, ActionMotion.Hold | ActionMotion.Restart);
                ProgramNumber = ProgramLand;
            }

            if (!IsLanded)
            {
                IsMenuAllowed = false;
            }

            UpdateDamageWindows();

            if (MainWeapon != null)
            {
                Trail.TextureU = MainWeapon.TrailPalette % 2 * 64;
                Trail.TextureV = MainWeapon.TrailPalette / 2 * 32;
                Trail.TextureWidth = 64;
                Trail.TextureHeight = 32;
            }

            UpdateTarget();
        }

        /// <summary>
        /// The end of CActionChara::Step. In DNG_LOCK_ON_SELECT the target stays on its slot while it can be locked on, else moves to the next
        /// that can (RockOn_TargetSel). In DNG_LOCK_ON_NEAREST, free, the target is the nearest monster within 400 (DistCheck_Action2);
        /// locked, the lock holds while Check_LockOn passes within 300, else it moves to the nearest within 400, or ends without one.
        /// </summary>
        private void UpdateTarget()
        {
            if (Monsters.LockOnMode == ActionMonsters.LockOnSelect)
            {
                TargetNumber = Monsters.GetSelectedTarget(TargetNumber);
            }

            if (Monsters.LockOnMode != ActionMonsters.LockOnNearest)
            {
                return;
            }

            if (!IsLockedOn)
            {
                TargetNumber = Monsters.GetNearestTarget();
                return;
            }

            IsLockedOn = Monsters.CheckLockOn(TargetNumber, LockKeepRange);
            if (!IsLockedOn)
            {
                TargetNumber = Monsters.GetNearestTarget();
                IsLockedOn = TargetNumber != -1;
            }
        }

        /// <summary>
        /// CActionChara::RockOn, at the end of each move: target_dot from where the character moves, then the cancel button. Locked, it lets
        /// go when moving away from the target, or steps to the monster ranked next by distance (GetPriorityLevelIndex), else back to the
        /// first monster slot (in DNG_LOCK_ON_SELECT, to the next slot that can be locked on, silently); free, it locks on the target it has.
        /// </summary>
        private void RockOn()
        {
            TargetDot = 0f;
            if (IsLockedOn)
            {
                ActionMonster Target = Monsters.GetMonster(TargetNumber);
                if (Target != null)
                {
                    TargetDot = Vector3.Dot(GetUnitVector(Target.GetTargetPosition() - Position), GetUnitVector(Velocity));
                }
            }

            if (!Input.IsCancelPressed)
            {
                return;
            }

            if (IsLockedOn)
            {
                if (TargetDot < LockReleaseDot)
                {
                    PlaySystemSound(SystemSoundLockOff);
                    IsLockedOn = false;
                    return;
                }

                if (Monsters.LockOnMode == ActionMonsters.LockOnSelect)
                {
                    SelectNextTarget();
                    return;
                }

                ActionMonster Current = Monsters.GetMonster(TargetNumber);
                if (Current != null)
                {
                    int Next = Monsters.GetPriorityLevelIndex(Current.Priority + 1);
                    if (Next != -1)
                    {
                        PlaySystemSound(SystemSoundLockOn);
                        TargetNumber = Next;
                        return;
                    }

                    TargetNumber = ActionCollisionPrimitive.FirstMonsterCharacterId;
                }
            }
            else if (TargetNumber != -1)
            {
                PlaySystemSound(SystemSoundLockOn);
                IsLockedOn = true;
            }
        }

        /// <summary>
        /// RockOn in DNG_LOCK_ON_SELECT: the next monster slot after the target (the first with none, wrapping round), then the first that
        /// can be locked on from there.
        /// </summary>
        private void SelectNextTarget()
        {
            int FirstId = ActionCollisionPrimitive.FirstMonsterCharacterId;
            if (TargetNumber < 0)
            {
                TargetNumber = FirstId;
            }
            else
            {
                TargetNumber = TargetNumber + 1;
            }

            if (TargetNumber >= FirstId + ActionMonsters.MonsterCount)
            {
                TargetNumber = FirstId;
            }

            TargetNumber = Monsters.GetSelectedTarget(TargetNumber);
        }

        /// <summary>
        /// sceVu0Normalize: a zero vector stays zero.
        /// </summary>
        private static Vector3 GetUnitVector(Vector3 Vector)
        {
            if (Vector.LengthSquared() == 0f)
            {
                return Vector3.Zero;
            }

            return Vector3.Normalize(Vector);
        }

        private void PlaySystemSound(int SoundNumber)
        {
            if (Monsters.Sounds != null)
            {
                Monsters.Sounds.Play(SystemSoundBank, SoundNumber);
            }
        }

        /// <summary>
        /// The ground angle from the character to the monster's target entry.
        /// </summary>
        private float GetTargetAngle(ActionMonster Target)
        {
            Vector3 TargetPosition = Target.GetTargetPosition();
            return (float)Math.Atan2(TargetPosition.X - Position.X, TargetPosition.Z - Position.Z);
        }

        /// <summary>
        /// The end of CActionChara::Step: while locked on and aiming (_SET_DIR_GUN this tick), L_arm pitches by the angle from the arm up or
        /// down to the monster's first entry frame, -atan2(entry height - arm height, the ground distance between them); 0 otherwise.
        /// </summary>
        private float GetGunPitch()
        {
            if (!IsGunDirected)
            {
                return 0f;
            }

            ActionMonster Target = GetLockedTarget();
            if (Target == null)
            {
                return 0f;
            }

            Vector3 ArmPosition;
            GetObjectPosition(GunArmFrame, out ArmPosition);
            Vector3 Difference = Target.GetFirstEntryPosition() - ArmPosition;
            float GroundDistance = new Vector2(Difference.X, Difference.Z).Length();
            return -(float)Math.Atan2(Difference.Y, GroundDistance);
        }

        /// <summary>
        /// The locked monster, or null when the character holds none.
        /// </summary>
        private ActionMonster GetLockedTarget()
        {
            if (!IsLockedOn)
            {
                return null;
            }

            return Monsters.GetMonster(TargetNumber);
        }

        /// <summary>
        /// The start of CActionChara::RunScript: a melee hit that did nothing runs program 700; a hit's reaction asks for its program (500 small,
        /// 600 large, 1400 dead), deleting the open damage first. Life at 0 asks for death once (IsRunDeadEvent).
        /// </summary>
        private void RequestReaction()
        {
            if (IsMeleeHit)
            {
                ProgramNumber = ProgramMeleeHit;
                IsMeleeHit = false;
            }

            if ((HP <= 0 || IsFormSpent) && !IsDeathRequested)
            {
                IsDeathRequested = true;
                DamageRequest = DamageRequestDead;
            }

            if (DamageRequest == DamageRequestDead)
            {
                DeleteDamage();
                ProgramNumber = ProgramDead;
            }
            else if (DamageRequest == DamageRequestHold)
            {
                DeleteDamage();
                ProgramNumber = ProgramHold;
            }
            else if (DamageRequest == DamageRequestSmall)
            {
                DeleteDamage();
                ProgramNumber = ProgramDamageSmall;
            }
            else if (DamageRequest == DamageRequestLarge)
            {
                DeleteDamage();
                ProgramNumber = ProgramDamageLarge;
            }

            DamageRequest = DamageRequestNone;
        }

        /// <summary>
        /// The damage windows of RunScript: a hit opens while the motion's frame is inside its window, dealing the main weapon's attack (none
        /// once the weapon is broken) and elements times the entry's power rate, and is deleted outside it.
        /// </summary>
        private void UpdateDamageWindows()
        {
            foreach (ActionDamage ActiveDamage in ListDamage)
            {
                ActionMotion DamageMotion = GetChainMotion(ActiveDamage.PartName);
                if (DamageMotion == null)
                {
                    continue;
                }

                if (ActiveDamage.Primitive == null)
                {
                    if (DamageMotion.Frame >= ActiveDamage.StartFrame && DamageMotion.Frame < ActiveDamage.EndFrame)
                    {
                        ActionHit Hit = Character.GetHit(ActiveDamage.HitName);
                        if (Hit == null)
                        {
                            continue;
                        }

                        ActiveDamage.Primitive = Monsters.Primitives.Create(Hit, ActionCollisionPrimitive.PlayerCharacterId);
                        if (ActiveDamage.Primitive != null)
                        {
                            Vector3 Start;
                            GetObjectPosition(ActiveDamage.FrameA, out Start);
                            ActiveDamage.Primitive.SetFrameCoord(Start, ActiveDamage.Radius);
                            SetDamageParam(ActiveDamage.Primitive, MainWeapon);
                            ActiveDamage.Primitive.Damage = (int)(ActiveDamage.Primitive.Damage * ActiveDamage.PowerRate);
                        }
                    }
                }
                else if (DamageMotion.Frame < ActiveDamage.StartFrame || DamageMotion.Frame > ActiveDamage.EndFrame)
                {
                    Monsters.Primitives.Delete(ActiveDamage.Primitive);
                    ActiveDamage.Primitive = null;
                }
                else
                {
                    Monsters.Primitives.SendBack(ActiveDamage.Primitive);
                }
            }
        }

        /// <summary>
        /// SetDamageParam: a weapon's attack (0 once its WHP is gone) and its eight element values.
        /// </summary>
        private void SetDamageParam(ActionCollisionPrimitive Primitive, Weapon DamageWeapon)
        {
            Primitive.Attacker = Character.Number;
            Primitive.Status = 0;

            // SetDamageParam for chr_no 3: the form's attack alone; RefreshParamater leaves its elements at 0.
            if (FormBadge != null)
            {
                Primitive.Damage = FormAttack;
                for (int E = 0; E < ActionHit.ElementCount; ++E)
                {
                    Primitive.ArrayElement[E] = 0;
                }

                return;
            }
            if (DamageWeapon == null)
            {
                Primitive.Damage = 0;
                return;
            }

            OwnedWeapon HeldWeapon = GetOwnedWeapon(DamageWeapon);

            // GetSpecialStatus: the special bits of Max's and Monica's weapons go with their hits, poison one hit in ten, stop one in twenty.
            if (Character.Number == CharacterMax || Character.Number == CharacterMonica)
            {
                int Special = DamageWeapon.Special;
                if (HeldWeapon != null)
                {
                    Special = HeldWeapon.Special;
                }

                if ((Special & SpecialPoison) != 0 && ShotRandom.Next(PoisonChance) != 1)
                {
                    Special &= ~SpecialPoison;
                }

                if ((Special & SpecialStop) != 0 && ShotRandom.Next(StopChance) != 1)
                {
                    Special &= ~SpecialStop;
                }

                Primitive.Status = Special;
            }

            Primitive.Damage = DamageWeapon.Attack;
            float AttackRate = 1f;
            if (Status.Has(ActionCharacterStatus.Power))
            {
                AttackRate = PowerAttackRate;
            }

            float DamageWHP = DamageWeapon.WHP;
            int[] ArrayElement = DamageWeapon.ArrayElement;
            if (HeldWeapon != null)
            {
                DamageWHP = HeldWeapon.WHP;
                Primitive.Damage = HeldWeapon.Attack;
                ArrayElement = HeldWeapon.ArrayElement;
            }

            Primitive.Damage = (int)(Primitive.Damage * AttackRate);
            if (DamageWHP <= 0)
            {
                Primitive.Damage = 0;
            }

            for (int E = 0; E < ActionHit.ElementCount; ++E)
            {
                Primitive.ArrayElement[E] = ArrayElement[E];
            }
        }

        /// <summary>
        /// The owned weapon in hand whose file is HitWeapon, or null for a weapon the character does not own.
        /// </summary>
        private OwnedWeapon GetOwnedWeapon(Weapon HitWeapon)
        {
            if (WornWeapon != null && WornWeapon.Definition == HitWeapon)
            {
                return WornWeapon;
            }

            if (WornSubWeapon != null && WornSubWeapon.Definition == HitWeapon)
            {
                return WornSubWeapon;
            }

            return null;
        }

        /// <summary>
        /// The elements of the second hand's weapon, as the player owns it or as defined.
        /// </summary>
        private int[] GetSubWeaponElements()
        {
            OwnedWeapon HeldWeapon = GetOwnedWeapon(SubWeapon);
            if (HeldWeapon != null)
            {
                return HeldWeapon.ArrayElement;
            }

            return SubWeapon.ArrayElement;
        }

        /// <summary>
        /// The frame half of CColPrimMan::Step for the player's open hits: where their frames stand after this tick's Step.
        /// </summary>
        public void UpdateDamagePositions()
        {
            foreach (ActionDamage ActiveDamage in ListDamage)
            {
                if (ActiveDamage.Primitive != null)
                {
                    Vector3 PositionA;
                    Vector3 PositionB;
                    GetObjectPosition(ActiveDamage.FrameA, out PositionA);
                    if (!GetObjectPosition(ActiveDamage.FrameB, out PositionB))
                    {
                        PositionB = PositionA;
                    }

                    ActiveDamage.Primitive.SetFramePositions(PositionA, PositionB);
                }
            }
        }

        /// <summary>
        /// AllDeleteDamage: every open hit deleted. The entries stay, and keep their deleted hit until their window closes.
        /// </summary>
        private void DeleteDamage()
        {
            foreach (ActionDamage ActiveDamage in ListDamage)
            {
                Monsters.Primitives.Delete(ActiveDamage.Primitive);
            }
        }

        /// <summary>
        /// The character leaves the floor for its partner: a held monster drops, and its hits and bullets go with it.
        /// </summary>
        public void Leave()
        {
            ReleaseObject(false);
            DeleteDamage();
            ListDamage.Clear();
            foreach (ActionBullet ActiveBullet in ListBullet)
            {
                Monsters.Primitives.Delete(ActiveBullet.Primitive);
                if (ActiveBullet.Effect != null && Monsters.Effects != null)
                {
                    Monsters.Effects.Delete(ActiveBullet.Effect);
                }
            }

            ListBullet.Clear();
        }

        /// <summary>
        /// _ACTCHR_SET_DEF_MOTION: after an event the character stands, its action and what it held over (ResetAction).
        /// </summary>
        public void ResetAction()
        {
            Leave();
            RemoveThrowItem();
            ResetScript();
            if (Machine != null && Machine.HasProgram(ProgramReset))
            {
                Machine.Run(ProgramReset, this, null);
            }

            ProgramNumber = ProgramMain;
            Motion.SetMotion(DefaultMotionName, ActionMotion.Restart);
        }

        /// <summary>
        /// _SET_MOTION on the leader of the party: a step of its own also starts the motion at once, from its first frame.
        /// </summary>
        public void SetEventMotion(string MotionName, int Flags, float StepRate)
        {
            Motion.SetMotion(MotionName, Flags);
            if (StepRate == StoryEventObject.OwnStep)
            {
                return;
            }

            Motion.NormalDrive();
            Motion.StepRate = StepRate;
            int MotionIndex = Motion.GetMotionIndex(Motion.NowMotionName);
            if (MotionIndex != ActionMotion.NoMotion)
            {
                Motion.Frame = Motion.GetMotion(MotionIndex).Start;
            }
        }

        /// <summary>
        /// player->melee_hit: a melee hit landed without hurting; the next RunScript runs program 700.
        /// </summary>
        public void SetMeleeHit()
        {
            IsMeleeHit = true;
        }

        /// <summary>
        /// CActionChara::CheckDamage: the first hit touching Max's hit spheres (group 2), unless he cannot be hurt yet. Its damage, 0 to 15 %
        /// more, less his defence, split over the hit count, plus 1 to 3, cut to the hit's guard rate when he guards, rounded up, off his life.
        /// He is pushed along the hit for 5 ticks and cannot be hurt again for twice (guarded), three (hit) or seven (knocked down) times its
        /// stun time; the stagger counts toward a small reaction at 2, a knock-down asks for the large one.
        /// </summary>
        public bool CheckDamage(Random DamageRandom)
        {
            if (DamageTime > 0 || MutekiTime > 0)
            {
                return false;
            }

            GetHitSpheres();
            ActionCollisionPrimitive Hit = Monsters.Primitives.CheckHit(ActionCollisionPrimitive.PlayerCharacterId, ListSpherePosition, ListSphereSize);
            if (Hit == null)
            {
                return false;
            }

            bool IsImmobile = Status.Has(ActionCharacterStatus.Immobile);
            float Damage = Hit.Damage * (1f + 0.15f * (float)DamageRandom.NextDouble());
            Damage -= Character.Defense + DefenseBonus;
            if (Damage <= 0f)
            {
                Damage = 0f;
            }

            if (Hit.Hit.HitCount > 1)
            {
                Damage /= Hit.Hit.HitCount;
            }

            Damage += 1f + 2f * (float)DamageRandom.NextDouble();
            if ((int)Damage <= 0)
            {
                Damage = 0f;
            }

            bool IsGuarded = GuardFlag != 0;
            if (IsGuarded)
            {
                Damage *= 0.01f * Hit.Hit.GuardRate;
            }

            if ((Hit.Hit.HitFlags & ActionHit.HitIgnoreGuard) != 0)
            {
                GuardFlag = 0;
                IsGuarded = false;
            }

            if (Damage >= 0f)
            {
                Damage = ActionMonsters.RoundUp(Damage);
            }

            HP = Math.Max(0, HP - (int)Damage);
            if ((int)Damage > 0 && AddHitStatus(Hit.Status, DamageRandom))
            {
                IsImmobile = true;
            }

            if (HP <= 0 && ActiveItems != null && ActiveItems.CheckEquipSetItem(ItemResurrectionPowder))
            {
                HP = Math.Max(1, (int)(0.5f * MaximumHP));
                Palette.Set(96, 180, 255, 1, 45, 0);
                ActionEffect Glow = CreateEffectAt(ItemGlowEffectName, Position);
                if (Glow != null)
                {
                    Glow.TargetId = ActionCollisionPrimitive.PlayerCharacterId;
                }

                PlaySystemSound(SystemSoundRecover);
            }

            BlowVector = Hit.HitVector;
            BlowSpeed = 4f;
            BlowRate = 1f;
            BlowDecel = 0f;
            BlowTime = 5;

            bool IsKnockedDown = (Hit.Hit.HitFlags & ActionHit.HitKnockdown) != 0;
            bool IsStaggered = !IsKnockedDown && (Hit.Hit.HitFlags & ActionHit.HitNoStagger) == 0;
            if (IsGuarded)
            {
                IsKnockedDown = false;
                IsStaggered = false;
                KeepGuardedElement(Hit);
                Monsters.Vibration.Set(PadVibration.Motors.Small, GuardVibration, GuardVibrationTime);
                if (Damage > 0f)
                {
                    Palette.Set(255, 128, 128, 1, 45, 0);
                    DamageTime = Hit.Hit.StunTime * 2;
                }
            }
            else if (IsKnockedDown)
            {
                DamageTime = Hit.Hit.StunTime * 7;
                Palette.Set(255, 128, 128, 1, 90, 0);
                Monsters.Vibration.Set(PadVibration.Motors.Large, KnockdownVibration, KnockdownVibrationTime);
            }
            else
            {
                DamageTime = Hit.Hit.StunTime * 3;
                Palette.Set(255, 128, 128, 1, 30, 0);
                Monsters.Vibration.Set(PadVibration.Motors.Large, HurtVibration, HurtVibrationTime);
            }

            PlayDamageEffects(Hit, IsGuarded, Damage);
            if (Monsters.DamageScores != null)
            {
                if (!IsGuarded)
                {
                    Monsters.DamageScores.SetPlayerDamage((int)Damage, BodyHeight);
                }
                else if (Damage > 0f)
                {
                    Monsters.DamageScores.SetPlayerDamage((int)Damage, 0f);
                }
            }

            if (HP <= 0)
            {
                IsMenuAllowed = false;
                return true;
            }

            if (IsImmobile)
            {
                DamageRequest = DamageRequestHold;
                IsMenuAllowed = false;
                return true;
            }

            if (IsStaggered)
            {
                Stagger += Hit.Hit.Stagger;
                StaggerTime = 60;
                if (Stagger >= 2 || (IsMenuAllowed && IsStanding))
                {
                    DamageRequest = DamageRequestSmall;
                }
            }
            else if (IsKnockedDown)
            {
                DamageRequest = DamageRequestLarge;
            }

            if (IsStaggered || IsKnockedDown)
            {
                IsMenuAllowed = false;
                return true;
            }

            return false;
        }

        /// <summary>
        /// CheckDamage's conditions from a hurting hit, each unless the character has it or an active amulet wards it off: poison 30 in 100,
        /// goo (slow, 3600 ticks) 30 in 100, petrification (900 ticks), stop (300 ticks), curse and thirst 50 in 100. True when the hit
        /// petrified or stopped the character.
        /// </summary>
        private bool AddHitStatus(int HitStatus, Random StatusRandom)
        {
            bool IsHeld = false;
            if ((HitStatus & HitPoison) != 0 && StatusRandom.Next(100) < 30 && !Status.Has(ActionCharacterStatus.Poison) && !CheckAmulet(AmuletAntidote))
            {
                Status.Add(ActionCharacterStatus.Poison);
                PlaySound(Monsters.BattleSoundBank, SoundPoisoned);
            }

            if ((HitStatus & HitSlow) != 0 && StatusRandom.Next(100) < 30 && !Status.Has(ActionCharacterStatus.Slow) && !CheckAmulet(AmuletAntiGoo))
            {
                Status.Add(ActionCharacterStatus.Slow, ActionCharacterStatus.HitSlowTicks);
                PlaySound(Monsters.BattleSoundBank, SoundSlowed);
            }

            if ((HitStatus & HitStone) != 0 && StatusRandom.Next(100) < 50 && !Status.Has(ActionCharacterStatus.Stone) && !CheckAmulet(AmuletAntiPetrify))
            {
                Status.Add(ActionCharacterStatus.Stone, ActionCharacterStatus.HitStoneTicks);
                IsHeld = true;
                PlaySound(Monsters.BattleSoundBank, SoundPetrified);
            }

            if ((HitStatus & HitStop) != 0 && StatusRandom.Next(100) < 50 && !Status.Has(ActionCharacterStatus.Stop) && !CheckAmulet(AmuletNonStop))
            {
                Status.Add(ActionCharacterStatus.Stop, ActionCharacterStatus.HitStopTicks);
                IsHeld = true;
                PlaySound(Monsters.BattleSoundBank, SoundStopped);
            }

            if ((HitStatus & HitCurse) != 0 && StatusRandom.Next(100) < 50 && !Status.Has(ActionCharacterStatus.Curse) && !CheckAmulet(AmuletAntiCurse))
            {
                Status.Add(ActionCharacterStatus.Curse);
                PlaySound(Monsters.BattleSoundBank, SoundCursed);
            }

            if ((HitStatus & HitDry) != 0 && StatusRandom.Next(100) < 50)
            {
                Status.Add(ActionCharacterStatus.Dry);
                PlaySound(Monsters.BattleSoundBank, SoundSlowed);
            }

            return IsHeld;
        }

        private bool CheckAmulet(int ItemNumber)
        {
            return ActiveItems != null && ActiveItems.CheckAmuletAvoid(ItemNumber);
        }

        /// <summary>
        /// CheckStatusError, each tick on the floor: the conditions' timers and poison (its bite shown as damage with a purple flash), and
        /// every 45 ticks a pulse of the timed conditions' colours (power, slow, stop, petrification, the last one over the others).
        /// </summary>
        public void StepStatus()
        {
            int Life = HP;
            int PoisonDamage = Status.Step(ref Life, MaximumHP);
            HP = Life;
            if (HP <= 0)
            {
                return;
            }

            if (PoisonDamage > 0)
            {
                if (Monsters.DamageScores != null)
                {
                    Monsters.DamageScores.SetPlayerDamage(PoisonDamage, BodyHeight);
                }

                Palette.Set(0x60, 0x20, 0x60, 1, 30, 0);
            }

            ++Status.PulseCount;
            if (Status.PulseCount < ActionCharacterStatus.PulseTicks)
            {
                return;
            }

            Status.PulseCount = 0;
            if (Status.Has(ActionCharacterStatus.Power))
            {
                Palette.Set(0x100, 0xDC, 0x40, 1, 45, 0);
            }

            if (Status.Has(ActionCharacterStatus.Slow))
            {
                Palette.Set(0xA0, 0x40, 0xA0, 1, 45, 0);
            }

            if (Status.Has(ActionCharacterStatus.Stop))
            {
                Palette.Set(0x80, 0x40, 0, 1, 45, 0);
            }

            if (Status.Has(ActionCharacterStatus.Stone))
            {
                Palette.Set(0x20, 0x20, 0x20, 1, 45, 0);
            }
        }

        /// <summary>
        /// The sounds and sparks of CActionChara::CheckDamage: a guard rings (both banks) with its sparks, and a hurting guard flashes as a hit
        /// too; a hit cries out (Max's bank), thuds (the battle bank) and flashes.
        /// </summary>
        private void PlayDamageEffects(ActionCollisionPrimitive Hit, bool IsGuarded, float Damage)
        {
            ActionSounds Sounds = Monsters.Sounds;
            ActionBattleEffects BattleEffects = Monsters.BattleEffects;
            if (IsGuarded)
            {
                PlaySound(Monsters.BattleSoundBank, SoundGuardBattle);
                PlaySound(Character.SoundBank, SoundGuardCharacter);
                if (BattleEffects != null)
                {
                    Vector3 GuardPosition = BattleEffects.SetMaxGuard(Hit.HitPosition, Monsters.CameraPosition);
                    CreateEffectAt(GuardEffectName, GuardPosition);
                    if (Damage > 0f)
                    {
                        BattleEffects.SetMaxHit(Hit.HitPosition, Monsters.CameraPosition);
                    }
                }

                return;
            }

            PlaySound(Character.SoundBank, SoundHurtCharacter);
            PlaySound(Monsters.BattleSoundBank, SoundHurtBattle);
            if (BattleEffects != null)
            {
                BattleEffects.SetMaxHit(Hit.HitPosition, Monsters.CameraPosition);
            }
        }

        private void PlaySound(string Bank, int SoundNumber)
        {
            if (Monsters.Sounds != null)
            {
                Monsters.Sounds.Play(Bank, SoundNumber);
            }
        }

        /// <summary>
        /// CActionChara::UsedItemAction: the active item under the status board's cursor used on the character; food and drink make it glow
        /// (pallet[0].SetAnim, blue, or yellow for the Stamina Drink, for 45 ticks) with the 通常回復 effect aimed at the character
        /// (SetScriptTargetId 0).
        /// </summary>
        private int UseActiveItem()
        {
            if (ActiveItems == null || ActiveItems.Member == null || ActiveItems.Member.Character.Number != Character.Number)
            {
                return DarkCloud2ActiveItems.ResultNone;
            }

            int NewHP = HP;
            int Result = ActiveItems.Use(ref NewHP);
            HP = NewHP;
            if (Result == DarkCloud2ActiveItems.ResultThrow)
            {
                EntryThrowItem();
                return Result;
            }

            if (ActiveItems.GlowKind < 0)
            {
                return Result;
            }

            if (ActiveItems.GlowKind == 1)
            {
                Palette.Set(0xFF, 0xDC, 0x40, 1, ItemGlowTicks, 0);
            }
            else
            {
                Palette.Set(0x60, 0xB4, 0xFF, 1, ItemGlowTicks, 0);
            }

            if (Monsters.Effects != null)
            {
                ActionEffect Glow = Monsters.Effects.Create(ItemGlowEffectName, Character, ActionCollisionPrimitive.PlayerCharacterId, false);
                if (Glow != null)
                {
                    Glow.TargetId = ActionCollisionPrimitive.PlayerCharacterId;
                    Glow.SetValue(0, ActiveItems.GlowKind);
                }
            }

            return Result;
        }

        /// <summary>
        /// EntryThrowItem: the 手投げ爆弾 effect in a slot of the character, told it is held (value 0) and which item it is (value 1), with the
        /// item's model and, for a Gift Capsule, its three items (values 2 to 4); the character holds it.
        /// </summary>
        private void EntryThrowItem()
        {
            PartyBagSlot Slot = ActiveItems.GetSlot();
            if (Slot == null || Monsters.Effects == null)
            {
                return;
            }

            ThrowEffect = Monsters.Effects.Create(ThrowItemEffectName, Character, ActionCollisionPrimitive.PlayerCharacterId, true,
                ActiveItems.GetThrowModel(Slot.ItemNumber));
            if (ThrowEffect == null)
            {
                return;
            }

            ThrowEffect.SetValue(0, 1);
            ThrowEffect.SetValue(1, Slot.ItemNumber);
            if (Slot.ItemNumber == ItemGiftCapsule)
            {
                for (int G = 0; G < PartyBagSlot.GiftItemCount; ++G)
                {
                    ThrowEffect.SetValue(G + 2, Slot.ArrayGiftItem[G]);
                }
            }

            ThrownSlot = Slot;
            HoldType = HoldItem;
        }

        /// <summary>
        /// ThrowItemObject: the held item's effect finishes (program 300, its flight) toward 120 ahead of the character, and one of the
        /// item leaves its active slot.
        /// </summary>
        private void ThrowItemObject()
        {
            if (HoldType == HoldNone || ThrowEffect == null)
            {
                return;
            }

            ThrowEffect.ProgramNumber = ActionEffect.ProgramFinish;
            ThrowEffect.WorkVector1 = Position + FrontVector * ThrowItemDistance;
            ThrowEffect = null;
            HoldType = HoldNone;
            if (ThrownSlot != null)
            {
                ThrownSlot.Remove(1);
                ThrownSlot = null;
            }
        }

        /// <summary>
        /// RemoveThrowItem: the held item's effect is gone, the item stays in its slot.
        /// </summary>
        public void RemoveThrowItem()
        {
            if (HoldType != HoldItem)
            {
                return;
            }

            if (ThrowEffect != null && Monsters.Effects != null)
            {
                Monsters.Effects.Delete(ThrowEffect);
            }

            ThrowEffect = null;
            ThrownSlot = null;
            HoldType = HoldNone;
        }

        /// <summary>
        /// CreateEffSpt for Max (user 0, no slot) with its first work vector at a position; null when the effect is not in his list.
        /// </summary>
        private ActionEffect CreateEffectAt(string EffectName, Vector3 EffectPosition)
        {
            if (Monsters.Effects == null)
            {
                return null;
            }

            ActionEffect NewEffect = Monsters.Effects.Create(EffectName, Character, ActionCollisionPrimitive.PlayerCharacterId, false);
            if (NewEffect != null)
            {
                NewEffect.WorkVector1 = EffectPosition;
            }

            return NewEffect;
        }

        /// <summary>
        /// DngStep after the player's Step: on the tick of a step on the ground, the ground's step effect where Max stands.
        /// </summary>
        private void StepFootEffect()
        {
            int FootGround = SoundCues.GetFootEffect(FootSound);
            if (FootEffectWait > 0)
            {
                --FootEffectWait;
                FootGround = FootSound;
            }

            if (!IsLanded || FootGround < 0)
            {
                return;
            }

            if (Array.IndexOf(ArrayFootDustGround, FootGround) >= 0)
            {
                CreateEffectAt(FootDustEffectName, Position);
            }
            else if (FootGround == FootGroundGrass)
            {
                CreateEffectAt(FootDustEffectName, Position);
                CreateEffectAt(FootGrassEffectName, Position);
            }
            else if (Array.IndexOf(ArrayFootSplashGround, FootGround) >= 0)
            {
                CreateEffectAt(FootSplashEffectName, Position);
            }
        }

        /// <summary>
        /// GetEntryObjectPos(0): the first target entry object (group 0), where the character's sounds are heard from, or where it stands.
        /// </summary>
        private Vector3 GetHeadPosition()
        {
            return GetEntryPosition(ActionEntryObject.GroupTarget);
        }

        /// <summary>
        /// CCharacter2::GetEntryObjectPos(index): the first entry object of a group (0 to 2), or where the character stands.
        /// </summary>
        public Vector3 GetEntryPosition(int Group)
        {
            if (Group < ActionEntryObject.GroupTarget || Group > ActionEntryObject.GroupHit)
            {
                return Position;
            }

            foreach (ActionEntryObject ActiveEntry in Character.ListEntryObject)
            {
                Vector3 EntryPosition;
                if (ActiveEntry.Group == Group && GetObjectPosition(ActiveEntry.FrameName, out EntryPosition))
                {
                    return EntryPosition;
                }
            }

            return Position;
        }

        private void GetHitSpheres()
        {
            ListSpherePosition.Clear();
            ListSphereSize.Clear();
            foreach (ActionEntryObject ActiveEntry in Character.ListEntryObject)
            {
                Vector3 SpherePosition;
                if (ActiveEntry.Group == ActionEntryObject.GroupHit && GetObjectPosition(ActiveEntry.FrameName, out SpherePosition))
                {
                    ListSpherePosition.Add(SpherePosition);
                    ListSphereSize.Add(ActiveEntry.Size);
                }
            }
        }

        /// <summary>
        /// Once a story event is over: a character it left in the thickness of a wall comes out on the side that has ground under it.
        /// </summary>
        public void LeaveWalls(DungeonCollision Collision)
        {
            Vector3 PushedPosition = Collision.PushOutOfWalls(Position, 4f + 2f * Character.BodyWidth, Character.Height, MoveCollisionMode);
            float GroundHeight;
            if (!Collision.GetGroundHeight(PushedPosition, GroundProbeLift, MoveCollisionMode, out GroundHeight) || GroundHeight < Position.Y - GroundProbeDepth)
            {
                Vector3 OtherPosition = Position + Position - PushedPosition;
                if (Collision.GetGroundHeight(OtherPosition, GroundProbeLift, MoveCollisionMode, out GroundHeight) && GroundHeight >= Position.Y - GroundProbeDepth)
                {
                    PushedPosition = OtherPosition;
                }
                else
                {
                    PushedPosition = Position;
                }
            }

            Position = PushedPosition;
        }

        /// <summary>
        /// The move of RunScript (MoveCheck with a radius of 4 + 2 x the body's width): the step pushed out of the walls, then the ground under
        /// it looked for from 10 above the move down 20. The character lands when the ground is above where the move goes less 10 and a margin
        /// of 4 (none while rising), else it goes where the move goes.
        /// </summary>
        private Vector3 MoveCheck(Vector3 Movement, DungeonCollision Collision)
        {
            float Radius = 4f + 2f * Character.BodyWidth;
            Vector3 WantedPosition = Position + new Vector3(Movement.X, 0f, Movement.Z);
            Vector3 NewPosition = Collision.PushOutOfWalls(WantedPosition, Radius, Character.Height, MoveCollisionMode);
            IsWallHit = new Vector2(NewPosition.X - WantedPosition.X, NewPosition.Z - WantedPosition.Z).LengthSquared() > WallHitDistance * WallHitDistance;

            float ProbeTop = Position.Y + GroundProbeLift + Movement.Y;
            float Margin = GroundMargin;
            if (Movement.Y > 0.1f)
            {
                Margin = 0f;
            }

            float GroundHeight;
            IsLanded = false;
            if (Collision.GetGroundHeight(new Vector3(NewPosition.X, ProbeTop, NewPosition.Z), 0f, MoveCollisionMode, out GroundHeight)
                && GroundHeight >= ProbeTop - GroundProbeDepth && GroundHeight > ProbeTop + Movement.Y - GroundProbeLift - Margin)
            {
                IsLanded = true;
                NewPosition.Y = GroundHeight;
                FootSound = Collision.GetGroundFootSound(new Vector3(NewPosition.X, ProbeTop, NewPosition.Z), 0f, MoveCollisionMode);
                if (FootSound == 0)
                {
                    FootSound = DefaultFootSound;
                }
            }
            else
            {
                NewPosition.Y = Position.Y + Movement.Y;
                FootSound = -1;
            }

            return NewPosition;
        }

        /// <summary>
        /// CActionChara::Step: StepParam, then the motion (CCharacter2::Step: its sounds, then its move), then the step effects (dust,
        /// splash), the sword trails (StepEffect) and the bullets. Max's sounds come from his bank, the battle bank and, for his steps, the base bank.
        /// </summary>
        public void Step(DungeonCollision Collision)
        {
            StepParam();
            StepMotion();
            StepFootEffect();
            StepEffect();
            StepHeldStone();

            for (int B = ListBullet.Count - 1; B >= 0; --B)
            {
                ListBullet[B].Step(Collision);
                if (!ListBullet[B].IsAlive)
                {
                    Monsters.Primitives.Delete(ListBullet[B].Primitive);
                    if (ListBullet[B].Effect != null && Monsters.Effects != null)
                    {
                        Monsters.Effects.Delete(ListBullet[B].Effect);
                    }

                    ListBullet.RemoveAt(B);
                }
            }
        }

        /// <summary>
        /// CCharacter2::Step: the sounds of the motions of the character and of its parts, then the motions; a story event only steps these.
        /// </summary>
        public void StepMotion()
        {
            SoundCues.Step(Motion, true, GetHeadPosition(), Monsters.Sounds, Character.SoundBank, Monsters.BattleSoundBank, Monsters.BaseSoundBank, FootSound);
            Motion.NormalDrive();
            Motion.Pose(BodyModel);
            BodyModel.SetNodeTurnZ(GunArmFrame, GetGunPitch());
            foreach (ActionCharacterPart ActivePart in ListPart)
            {
                if (ActivePart.Motion != null)
                {
                    ActivePart.SoundCues.Step(ActivePart.Motion, true, GetHeadPosition(), Monsters.Sounds, Character.SoundBank, Monsters.BattleSoundBank,
                        Monsters.BaseSoundBank, FootSound);
                    ActivePart.Motion.NormalDrive();
                }
            }

            PoseParts();
        }

        /// <summary>
        /// LoadExMotion: the motions of another pack after the character's own.
        /// </summary>
        public void AddMotions(StoryEventPack Pack)
        {
            List<MonsterMotion> ListMotion = new List<MonsterMotion>(Character.ListMotion);
            ListMotion.AddRange(Pack.ListMotion);
            List<string> ListMotionName = new List<string>(Character.ListMotionName);
            ListMotionName.AddRange(Pack.ListMotionName);
            List<ActionSoundCue> ListSoundCue = new List<ActionSoundCue>(Character.ListSoundCue);
            ListSoundCue.AddRange(Pack.ListSoundCue);
            Motion = new ActionMotion(ListMotion, ListMotionName);
            SoundCues = new ActionSoundCues(ListSoundCue);
        }

        /// <summary>
        /// EditMoveChara for Max with a rod: one move, its fall kept from tick to tick.
        /// </summary>
        public void MoveAngler(Vector3 Movement, float NewFacing, DungeonCollision Collision)
        {
            OldPosition = Position;
            Facing = NewFacing;
            Velocity = Movement;
            Position = MoveCheck(Movement, Collision);
            if (IsLanded)
            {
                Velocity.Y = 0f;
            }
        }

        /// <summary>
        /// CCharacter2::Step for Max with a rod: his motion with its sounds and the dust of his steps.
        /// </summary>
        public void StepAnglerMotion()
        {
            StepMotion();
            StepFootEffect();
        }

        /// <summary>
        /// DrawHamon and DrawSplash: a ripple or a splash on the water, of a size.
        /// </summary>
        public void ShowWaterEffect(string EffectName, Vector3 EffectPosition, float Scale)
        {
            ActionEffect WaterEffect = CreateEffectAt(EffectName, EffectPosition);
            if (WaterEffect != null)
            {
                WaterEffect.WorkVector2 = new Vector3(Scale);
            }
        }

        /// <summary>
        /// CActionChara::StepParam: the move starts each tick from nothing sideways, then gains the script's push (_SET_BLOW_MOVE) and
        /// knock-back (_BLOW_START), each slowing by its decay until its time runs out; then the timers count down and the palette flash steps.
        /// </summary>
        private void StepParam()
        {
            Velocity.X = 0f;
            Velocity.Z = 0f;
            float FrontAngle = Facing;
            ActionCharacterPart Arm = FindPart(RidepodArmPartName);
            if (Character.Number == CharacterRidepod && Arm != null)
            {
                FrontAngle = MathHelper.WrapAngle(Facing + Arm.Turn);
            }

            FrontVector = new Vector3((float)Math.Sin(FrontAngle), 0f, (float)Math.Cos(FrontAngle));

            AddVector.Y = 0f;
            if (!(AddSpeed <= 0f) && AddTime != 0)
            {
                Velocity += AddVector * AddSpeed;
                if (AddTime > 0)
                {
                    if (!(AddSpeed <= 0f))
                    {
                        AddSpeed -= AddDecel;
                    }

                    --AddTime;
                    if (AddTime <= 0)
                    {
                        AddSpeed = 0f;
                    }
                }
            }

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

            if (StaggerTime > 0)
            {
                --StaggerTime;
                if (StaggerTime <= 0 && Stagger > 0)
                {
                    Stagger = 0;
                }
            }

            if (ShotWait > 0)
            {
                --ShotWait;
            }

            if (DamageTime > 0)
            {
                --DamageTime;
            }

            if (MurderousTime > 0)
            {
                --MurderousTime;
            }

            if (MutekiTime > 0)
            {
                --MutekiTime;
            }

            Palette.Step();
        }

        /// <summary>
        /// Poses the model as the motion stands: blending (ChangeMotion) from the last motion's frame into the new one's first, or on its frame.
        /// </summary>
        public void PoseModel(CharacterModel Model)
        {
            Motion.Pose(Model);
            PoseParts();
        }

        /// <summary>
        /// Poses each part as its motion stands, then sets its world in the chain's order: the world of its parent frame turned by its own turn.
        /// </summary>
        private void PoseParts()
        {
            foreach (ActionCharacterPart ActivePart in ListPart)
            {
                if (ActivePart.Motion != null)
                {
                    ActivePart.Motion.Pose(ActivePart.Model);
                }
            }

            foreach (ActionCharacterPart ActivePart in ListPart)
            {
                Matrix ParentWorld;
                GetObjectWorld(ActivePart.Definition.ParentFrame, out ParentWorld);
                ActivePart.World = Matrix.CreateTranslation(-ActivePart.RootOffset) * Matrix.CreateRotationY(ActivePart.Turn) * ParentWorld;
            }
        }

        /// <summary>
        /// The own offset in its file of a frame of the legs or of a part already hung, or zero.
        /// </summary>
        private Vector3 GetFrameRestTranslation(string FrameName)
        {
            if (BodyModel.HasNode(FrameName))
            {
                return BodyModel.GetRestTranslation(FrameName);
            }

            foreach (ActionCharacterPart ActivePart in ListPart)
            {
                if (ActivePart.Model.HasNode(FrameName))
                {
                    return ActivePart.Model.GetRestTranslation(FrameName);
                }
            }

            return Vector3.Zero;
        }

        /// <summary>
        /// CActionChara::SearchChara: the part of that name, or null (the character's own name included, which has no part).
        /// </summary>
        private ActionCharacterPart FindPart(string PartName)
        {
            foreach (ActionCharacterPart ActivePart in ListPart)
            {
                if (ActivePart.Name == PartName)
                {
                    return ActivePart;
                }
            }

            return null;
        }

        /// <summary>
        /// The motion of the chain's member of that name: the character's own for its own name, a part's, or null for a part without motions
        /// or a name the chain does not have.
        /// </summary>
        private ActionMotion GetChainMotion(string PartName)
        {
            if (PartName == null || PartName == Character.PartName)
            {
                return Motion;
            }

            ActionCharacterPart FoundPart = FindPart(PartName);
            if (FoundPart == null)
            {
                return null;
            }

            return FoundPart.Motion;
        }

        /// <summary>
        /// CActionChara::SetMotion on the chain from a member on (the character itself for null or its own name): each member that has a
        /// motion of that name takes it. IsChained false sets the first member's alone.
        /// </summary>
        private void SetChainMotion(string MotionName, int Flags, string FirstPartName, bool IsChained)
        {
            int FirstPart = 0;
            if (FirstPartName == null || FirstPartName == Character.PartName)
            {
                Motion.SetMotion(MotionName, Flags);
                if (!IsChained)
                {
                    return;
                }
            }
            else
            {
                FirstPart = ListPart.IndexOf(FindPart(FirstPartName));
                if (FirstPart < 0)
                {
                    return;
                }
            }

            for (int P = FirstPart; P < ListPart.Count; ++P)
            {
                if (ListPart[P].Motion != null)
                {
                    ListPart[P].Motion.SetMotion(MotionName, Flags);
                }

                if (!IsChained)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// The weapons the item menu equipped (CUserDataManager::SetEquip), held from the next tick on.
        /// </summary>
        public void SetWeapons(Weapon MainWeapon, Weapon SubWeapon, CharacterModel MainWeaponModel, CharacterModel SubWeaponModel)
        {
            this.MainWeapon = MainWeapon;
            this.SubWeapon = SubWeapon;
            this.MainWeaponModel = MainWeaponModel;
            this.SubWeaponModel = SubWeaponModel;
        }

        /// <summary>
        /// The weapons' worlds, hung from the character's frames (SetupMainUnit: Max's ef00 and gun_hand, Monica's sword_hand and wr). Pose the
        /// body first.
        /// </summary>
        public Matrix GetMainWeaponWorld()
        {
            return BodyModel.GetNodeMatrix(Character.MainWeaponFrame) * World;
        }

        public Matrix GetSubWeaponWorld()
        {
            return BodyModel.GetNodeMatrix(Character.SubWeaponFrame) * World;
        }

        /// <summary>
        /// Where a held monster hangs: the world of the frame it was caught with.
        /// </summary>
        public Matrix GetCatchWorld()
        {
            Matrix CatchWorld;
            if (!GetObjectWorld(CatchFrameName, out CatchWorld))
            {
                return World;
            }

            return CatchWorld;
        }

        public int GetMagicSwordCounterMax()
        {
            if (MainWeapon == null || Character.Number != CharacterMonica || MainWeapon.Endurance < MagicSwordLowestDurability)
            {
                return 0;
            }

            return Math.Min(MagicSwordMaximumCharges, (MainWeapon.Endurance - MagicSwordLowestDurability) / MagicSwordDurabilityStep + MagicSwordFirstCharges);
        }

        /// <summary>
        /// CActionChara::SearchObject over the character's chain: its body, then its parts, then the main weapon, then the second one.
        /// </summary>
        private bool HasObject(string FrameName)
        {
            Matrix FrameWorld;
            return GetObjectWorld(FrameName, out FrameWorld);
        }

        /// <summary>
        /// Where a frame of the chain stands in the world for the current pose (GetWorldPosition0).
        /// </summary>
        /// <summary>
        /// Where a frame of Max's model stood at his last pose, or false.
        /// </summary>
        public bool GetFramePosition(string FrameName, out Vector3 WorldPosition)
        {
            return GetObjectPosition(FrameName, out WorldPosition);
        }

        /// <summary>
        /// The world of a frame of the chain for the current pose, or false.
        /// </summary>
        public bool GetObjectWorld(string FrameName, out Matrix FrameWorld)
        {
            FrameWorld = World;
            if (FrameName == null)
            {
                return false;
            }

            if (BodyModel.HasNode(FrameName))
            {
                FrameWorld = BodyModel.GetNodeMatrix(FrameName) * World;
                return true;
            }

            foreach (ActionCharacterPart ActivePart in ListPart)
            {
                if (ActivePart.Model.HasNode(FrameName))
                {
                    FrameWorld = ActivePart.Model.GetNodeMatrix(FrameName) * ActivePart.World;
                    return true;
                }
            }

            if (MainWeaponModel != null && MainWeaponModel.HasNode(FrameName))
            {
                FrameWorld = MainWeaponModel.GetNodeMatrix(FrameName) * GetMainWeaponWorld();
                return true;
            }

            if (SubWeaponModel != null && SubWeaponModel.HasNode(FrameName))
            {
                FrameWorld = SubWeaponModel.GetNodeMatrix(FrameName) * GetSubWeaponWorld();
                return true;
            }

            return false;
        }

        private bool GetObjectPosition(string FrameName, out Vector3 WorldPosition)
        {
            Matrix FrameWorld;
            bool IsFound = GetObjectWorld(FrameName, out FrameWorld);
            WorldPosition = Position;
            if (IsFound)
            {
                WorldPosition = FrameWorld.Translation;
            }

            return IsFound;
        }

        /// <summary>
        /// CActionChara::StepEffect then CCharacter2::StepEffect: a cue whose motion plays with its frame ratio in its window starts the trail
        /// between its frames and waits 5 ticks; the trail then lays where its frames stand and fades.
        /// </summary>
        private void StepEffect()
        {
            foreach (ActionSwordCue ActiveCue in ListSwordCue)
            {
                if (ActiveCue.Wait > 0)
                {
                    --ActiveCue.Wait;
                    continue;
                }

                ActionMotion CueMotion = GetChainMotion(ActiveCue.PartName);
                if (CueMotion == null)
                {
                    continue;
                }

                string MotionName = CueMotion.NowMotionName;
                if (ActiveCue.PartName == null)
                {
                    MotionName = NowMotionName;
                }

                if (MotionName == ActiveCue.MotionName && !(CueMotion.FrameRatio < ActiveCue.Start) && CueMotion.FrameRatio < ActiveCue.End
                    && HasObject(ActiveCue.Frame0) && HasObject(ActiveCue.Frame1))
                {
                    Trail.Start(ActiveCue.Frame0, ActiveCue.Frame1, ActiveCue.Length, ActiveCue.FadeTicks, ActiveCue.HoldTicks);
                    ActiveCue.Wait = SwordCueWait;
                }
            }

            if (Trail.IsActive)
            {
                Vector3 Position0;
                Vector3 Position1;
                GetObjectPosition(Trail.Frame0, out Position0);
                GetObjectPosition(Trail.Frame1, out Position1);
                Trail.Step(Position0, Position1);
            }
        }

        /// <summary>
        /// unitRotation: turns the facing toward Target by pi / (2 x Divisor) a tick, or by pi / Divisor when the short way is past pi, and
        /// snaps onto it once within pi / Divisor.
        /// </summary>
        private float UnitRotation(float Target, float Divisor)
        {
            return GetUnitRotation(Facing, Target, Divisor);
        }

        /// <summary>
        /// unitRotation of any frame: from its rotation toward the target by PI over twice the divisor a tick (PI over the divisor the
        /// other way round), landing on it within PI over the divisor.
        /// </summary>
        private static float GetUnitRotation(float Rotation, float Target, float Divisor)
        {
            float Difference = Target - Rotation;
            float AbsoluteDifference = Difference;
            if (Difference <= 0f)
            {
                AbsoluteDifference = -Difference;
            }

            if (AbsoluteDifference <= MathHelper.Pi)
            {
                if (AbsoluteDifference <= MathHelper.Pi / Divisor)
                {
                    Difference = 0f;
                }
            }
            else if (MathHelper.TwoPi - AbsoluteDifference <= MathHelper.Pi / Divisor)
            {
                Difference = 0f;
            }

            if (!(Difference <= 0f))
            {
                if (Difference <= MathHelper.Pi)
                {
                    Rotation += MathHelper.Pi / (2f * Divisor);
                }
                else
                {
                    Rotation -= MathHelper.Pi / Divisor;
                }
            }

            if (Difference < 0f)
            {
                if (!(Difference < -MathHelper.Pi))
                {
                    Rotation -= MathHelper.Pi / (2f * Divisor);
                }
                else
                {
                    Rotation += MathHelper.Pi / Divisor;
                }
            }

            if (Difference == 0f)
            {
                Rotation = Target;
            }

            if (Rotation <= -MathHelper.Pi)
            {
                Rotation += MathHelper.TwoPi;
            }

            if (!(Rotation < MathHelper.Pi))
            {
                Rotation -= MathHelper.TwoPi;
            }

            return Rotation;
        }

        private static float WrapOnce(float Angle)
        {
            if (Angle > MathHelper.Pi)
            {
                Angle -= MathHelper.TwoPi;
            }

            if (Angle < -MathHelper.Pi)
            {
                Angle += MathHelper.TwoPi;
            }

            return Angle;
        }

        /// <summary>
        /// MonsterMoveIF: the speed builds by speed / 8 a tick (the form's own speed, 0.6 of it locked on) and a sharp turn of the stick takes it
        /// back. Pushed, the form turns toward the stick and runs from 0.65 of the stick, else walks at the stick's length (0.45 at least);
        /// left alone it stands, facing its target when locked on. RockOn ends it.
        /// </summary>
        private void MonsterMove()
        {
            Vector3 MoveVelocity = Velocity;
            float MoveX = Input.MoveX;
            float MoveZ = Input.MoveZ;
            float Speed = FormMoveSpeed;
            if (IsLockedOn)
            {
                Speed *= MonsterLockedSpeedRate;
            }

            float Acceleration = MoveAcceleration + Math.Min(0.5f, Speed / 8f);
            if (Acceleration > 1f)
            {
                Acceleration = 1f;
            }

            float StickDirection = (float)Math.Atan2(MoveX, MoveZ);
            float AngleChange = Math.Abs(WrapOnce(OldAngle - StickDirection));
            OldAngle = StickDirection;
            float TurnPenalty = Math.Min(1f, 1.5f * (AngleChange / MathHelper.Pi));
            Acceleration = Math.Max(0f, Acceleration - TurnPenalty);
            MoveAcceleration = Acceleration;
            MoveVelocity.X = Acceleration * (FrameRate * (MoveX * Speed));
            MoveVelocity.Z = Acceleration * (FrameRate * (MoveZ * Speed));

            float RelativeAngle = WrapOnce(StickDirection - Facing);
            float StickChange = Math.Abs(WrapOnce(StickAngle - RelativeAngle));
            if (StickChange / MathHelper.Pi < 0.3f)
            {
                ++StickTime;
            }
            else
            {
                StickTime = 0;
                StickAngle = RelativeAngle;
            }

            IsStanding = false;
            if (MoveX != 0f || MoveZ != 0f)
            {
                Facing = UnitRotation(StickDirection, TurnDivisor);
                float StickLength = (float)Math.Sqrt(MoveX * MoveX + MoveZ * MoveZ);
                StickLength = Math.Max(MonsterLowestStep, Math.Min(1f, StickLength));
                if (StickLength >= RunStickLength)
                {
                    Motion.SetMotion(RunMotion, 0);
                }
                else
                {
                    Motion.SetMotion(WalkMotion, 0);
                    Motion.StepRate = StickLength;
                }
            }
            else
            {
                Motion.SetMotion(StandMotion, 0);
                ActionMonster LockTarget = GetLockedTarget();
                if (IsLockedOn && LockTarget != null)
                {
                    Facing = UnitRotation(GetTargetAngle(LockTarget), TurnDivisor);
                }
            }

            Velocity = MoveVelocity;
            IsMenuAllowed = true;
            RockOn();
        }

        /// <summary>
        /// weapon_param[slot].status[WEAPON_STAT_ATTACK]: the form's attack in the first slot, else the worn weapon of that hand.
        /// </summary>
        private int GetSlotAttack(int Slot)
        {
            if (FormBadge != null)
            {
                if (Slot == 0)
                {
                    return FormAttack;
                }

                return 0;
            }

            if (Slot == 0 && WornWeapon != null)
            {
                return WornWeapon.Attack;
            }

            if (Slot == 1 && WornSubWeapon != null)
            {
                return WornSubWeapon.Attack;
            }

            return 0;
        }

        /// <summary>
        /// HumanMoveIF: the speed builds by speed / 8 a tick and a sharp turn of the stick takes it back. Free, the character turns toward the
        /// stick and runs, or walks at the stick's length when pushed under 0.65; standing, it stands. Locked on a monster that is no boss,
        /// it faces it and walks front, back or sideways by where the stick points from that facing; locked on a boss, it only faces it while
        /// standing. Off the ground it falls. RockOn ends it.
        /// </summary>
        private void HumanMove()
        {
            Vector3 MoveVelocity = Velocity;
            float MoveX = Input.MoveX;
            float MoveZ = Input.MoveZ;
            float Speed = MoveSpeed;
            if (IsLockedOn)
            {
                Speed = LockedMoveSpeed;
            }

            float AccelerationStep = Speed / 8f;
            if (AccelerationStep > 0.5f)
            {
                AccelerationStep = 0.5f;
            }

            float Acceleration = MoveAcceleration + AccelerationStep;
            if (Acceleration > 1f)
            {
                Acceleration = 1f;
            }

            float StickDirection = (float)Math.Atan2(MoveX, MoveZ);
            float AngleChange = Math.Abs(WrapOnce(OldAngle - StickDirection));
            OldAngle = StickDirection;
            float TurnPenalty = 1.5f * (AngleChange / MathHelper.Pi);
            if (TurnPenalty > 1f)
            {
                TurnPenalty = 1f;
            }

            Acceleration -= TurnPenalty;
            if (Acceleration < 0f)
            {
                Acceleration = 0f;
            }

            MoveAcceleration = Acceleration;
            MoveVelocity.X = Acceleration * (FrameRate * (MoveX * Speed));
            MoveVelocity.Z = Acceleration * (FrameRate * (MoveZ * Speed));

            float RelativeAngle = WrapOnce((float)Math.Atan2(MoveX, MoveZ) - Facing);
            float StickChange = Math.Abs(WrapOnce(StickAngle - RelativeAngle));
            if (StickChange / MathHelper.Pi < 0.3f)
            {
                ++StickTime;
            }
            else
            {
                StickTime = 0;
                StickAngle = RelativeAngle;
            }

            ActionMonster LockTarget = GetLockedTarget();
            bool IsBossTarget = LockTarget != null && LockTarget.Definition.IsBoss;

            IsStanding = MoveX == 0f && MoveZ == 0f;
            if (IsLockedOn && !IsBossTarget)
            {
                Motion.SetMotion(StandMotion, 0);
                if (LockTarget != null)
                {
                    Facing = UnitRotation(GetTargetAngle(LockTarget), TurnDivisor);
                    if (!IsStanding)
                    {
                        SetBattleWalk(MoveX, MoveZ);
                    }
                }
            }
            else if (!IsStanding)
            {
                Facing = UnitRotation((float)Math.Atan2(MoveX, MoveZ), TurnDivisor);
                float StickLength = (float)Math.Sqrt(MoveX * MoveX + MoveZ * MoveZ);
                if (StickLength > 1f)
                {
                    StickLength = 1f;
                }

                if (StickLength >= RunStickLength)
                {
                    Motion.SetMotion(RunMotion, 0);
                }
                else
                {
                    Motion.SetMotion(WalkMotion, 0);
                    Motion.StepRate = StickLength;
                }
            }
            else
            {
                if (IsBossTarget)
                {
                    Motion.SetMotion(BattleStandMotion, 0);
                    Facing = UnitRotation(GetTargetAngle(LockTarget), TurnDivisor);
                }
                else
                {
                    Motion.SetMotion(StandMotion, 0);
                }
            }

            IsMenuAllowed = true;
            if (!IsLanded)
            {
                IsMenuAllowed = false;
                if (MoveVelocity.Y <= -MaximumFallSpeed)
                {
                    Motion.SetMotion(FallMotion, 0);
                }
            }

            Velocity = MoveVelocity;
            RockOn();
        }

        /// <summary>
        /// _RUN_ROBO_MOVE: the move of the ridepod's legs by their move type (RunRoboMove's switch).
        /// </summary>
        private void RunRidepodMove(bool IsChained)
        {
            switch (Character.MoveType)
            {
                case MoveRidepodWalk:
                case MoveRidepodWalk2:
                case MoveRidepodTank:
                case MoveRidepodTank2:
                    RidepodLegMove(IsChained);
                    break;

                case MoveRidepodBike:
                    RidepodBikeMove(IsChained);
                    break;

                case MoveRidepodAir:
                case MoveRidepodAir2:
                    RidepodAirMove(IsChained);
                    break;
            }
        }

        /// <summary>
        /// RoboWalkMoveIF and RoboTankMoveIF: the stick moves the ridepod at twice its length a tick (treads with their loop sound and dust, the
        /// second treads 1.3 times faster with their tires turning), the legs turning toward the move (divisor 5 locked on, 10 otherwise) and
        /// running from 0.8 of the top speed, walking below, standing still. IsChained puts the legs' motion on the whole chain (the arm too),
        /// else on the legs alone while the arm attacks.
        /// </summary>
        private void RidepodLegMove(bool IsChained)
        {
            Vector3 MoveVelocity = Velocity;
            float MoveX = 2f * Input.MoveX * FrameRate;
            float MoveZ = 2f * Input.MoveZ * FrameRate;
            bool IsTreads = Character.MoveType == MoveRidepodTank || Character.MoveType == MoveRidepodTank2;
            if (Character.MoveType == MoveRidepodTank)
            {
                KeepRidepodLoop(RidepodTankLoopSound);
                if (MoveX != 0f || MoveZ != 0f)
                {
                    FootEffectWait = RidepodTankFootEffectTicks;
                }
            }

            if (Character.MoveType == MoveRidepodTank2)
            {
                MoveX *= RidepodTank2Rate;
                MoveZ *= RidepodTank2Rate;
            }

            MoveVelocity.X = MoveX;
            MoveVelocity.Z = MoveZ;
            IsStanding = false;

            float Divisor = RidepodTurnDivisor;
            if (IsLockedOn)
            {
                Divisor = RidepodLockedTurnDivisor;
            }

            if (IsTreads)
            {
                SetRidepodMove(MoveX, MoveZ, Divisor, RidepodTreadStandMotion, RidepodTreadWalkMotion, RidepodTreadRunMotion, IsChained);
            }
            else
            {
                SetRidepodMove(MoveX, MoveZ, Divisor, RidepodStandMotion, RidepodWalkMotion, RidepodRunMotion, IsChained);
            }

            TurnRidepodArm(RidepodArmReturnDivisor);

            if (Character.MoveType == MoveRidepodTank2)
            {
                RidepodWheelTurn = MathHelper.WrapAngle(RidepodWheelTurn + RidepodTireStep * -MoveVelocity.Length());
                foreach (string TireName in ArrayRidepodTankTire)
                {
                    TurnChainNode(TireName, 'Z', RidepodWheelTurn);
                }
            }

            Velocity = MoveVelocity;
            IsMenuAllowed = true;
            RockOn();
        }

        /// <summary>
        /// RoboBikeMoveIF: the wheels speed up and slow down with the stick forward and back and steer with it sideways (see the constants);
        /// the ridepod goes its speed a tick along its facing, keeping its fall. Moving, it plays the tread walk, or the turn right or left
        /// with the stick past 0.5 sideways; still, the tread stand.
        /// </summary>
        private void RidepodBikeMove(bool IsChained)
        {
            float StickX = Input.StickX;
            float StickY = Input.StickY;
            IsStanding = false;

            if (IsWallHit && RidepodSpeed != 0f)
            {
                if (RidepodSpeed < 0f)
                {
                    RidepodSpeed = Math.Min(0f, RidepodSpeed + RidepodBikeWallBrake);
                }
                else
                {
                    RidepodSpeed = Math.Max(0f, RidepodSpeed - RidepodBikeWallBrake);
                }
            }

            if (StickY < 0f)
            {
                RidepodSpeed += -RidepodBikeForwardAcceleration * StickY;
            }

            if (StickY > 0f)
            {
                RidepodSpeed += -RidepodBikeBackAcceleration * StickY;
            }

            RidepodSpeed = MathHelper.Clamp(RidepodSpeed, RidepodBikeMinimumSpeed, RidepodBikeMaximumSpeed);
            if (RidepodSpeed > RidepodBikeDustSpeed)
            {
                FootEffectWait = RidepodMoveFootEffectTicks;
                KeepRidepodLoop(RidepodBikeLoopSound);
            }

            float TurnRate = RidepodBikeTurnRate;
            if (Input.IsL1Held)
            {
                TurnRate = RidepodBikeQuickTurnRate;
            }

            Facing = MathHelper.WrapAngle(Facing + TurnRate * (RidepodTireStep * -StickX * RidepodSpeed));
            Vector3 Movement = new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing)) * RidepodSpeed;

            if (RidepodSpeed != 0f)
            {
                SetChainMotion(RidepodTreadWalkMotion, 0, null, IsChained);
                if (StickX > RidepodBikeTurnStick)
                {
                    SetChainMotion(RidepodTurnRightMotion, 0, null, IsChained);
                }

                if (StickX < -RidepodBikeTurnStick)
                {
                    SetChainMotion(RidepodTurnLeftMotion, 0, null, IsChained);
                }
            }
            else
            {
                SetChainMotion(RidepodTreadStandMotion, 0, null, IsChained);
            }

            TurnRidepodArm(RidepodBikeArmReturnDivisor);

            RidepodWheelTurn = MathHelper.WrapAngle(RidepodWheelTurn + RidepodTireStep * -RidepodSpeed);
            TurnChainNode("f_tire", 'Z', RidepodWheelTurn);
            TurnChainNode("b_tire", 'Z', RidepodWheelTurn);
            Vector3 FrontWheel;
            Vector3 BackWheel;
            if (GetObjectPosition("f_tire", out FrontWheel) && GetObjectPosition("b_tire", out BackWheel))
            {
                float FrontGround = GetBikeWheelGround(FrontWheel);
                float BackGround = GetBikeWheelGround(BackWheel);
                float Between = new Vector2(BackWheel.X - FrontWheel.X, BackWheel.Z - FrontWheel.Z).Length();
                TurnChainNode("katamuki", 'X', (float)Math.Atan2(BackGround - FrontGround, Between));
            }

            Movement.Y = Velocity.Y;
            Velocity = Movement;
            IsMenuAllowed = true;
            RockOn();
        }

        /// <summary>
        /// RoboBikeMoveIF's CheckHitVertical under a wheel: the ground from 50 above it down 100, else 10 under the ridepod, at most 20 under it.
        /// </summary>
        private float GetBikeWheelGround(Vector3 Wheel)
        {
            float Ground = Position.Y - RidepodBikeMissedGround;
            float ProbeTop = Position.Y + RidepodBikeProbeLift;
            float GroundHeight;
            if (ScriptCollision != null && ScriptCollision.GetGroundHeight(new Vector3(Wheel.X, ProbeTop, Wheel.Z), 0f, MoveCollisionMode, out GroundHeight)
                && GroundHeight >= ProbeTop - RidepodBikeProbeDepth)
            {
                Ground = GroundHeight;
            }

            if (Position.Y - Ground > RidepodBikeLowestGround)
            {
                Ground = Position.Y - RidepodBikeLowestGround;
            }

            return Ground;
        }

        /// <summary>
        /// RoboAirMoveIF: the stick pushes a drift that the flyer keeps a while (see the constants), the flyer turning toward its move and
        /// playing the tread motions like the legs (running from 0.8 of the top speed).
        /// </summary>
        private void RidepodAirMove(bool IsChained)
        {
            Vector3 MoveVelocity = Velocity;
            float Limit = RidepodAirLimit;
            float Divisor = RidepodAirTurnDivisor;
            if (Character.MoveType == MoveRidepodAir2)
            {
                Limit = RidepodAir2Limit;
                Divisor = RidepodAir2TurnDivisor;
            }

            RidepodDrift.X = MathHelper.Clamp(RidepodDrift.X + Input.MoveX, -Limit, Limit);
            RidepodDrift.Z = MathHelper.Clamp(RidepodDrift.Z + Input.MoveZ, -Limit, Limit);
            float MoveX = RidepodDrift.X;
            float MoveZ = RidepodDrift.Z;
            MoveVelocity.X = MoveX;
            MoveVelocity.Z = MoveZ;
            RidepodDrift.X *= RidepodAirDrag;
            RidepodDrift.Z *= RidepodAirDrag;
            IsStanding = false;

            FootEffectWait = RidepodMoveFootEffectTicks;
            if (Character.MoveType == MoveRidepodAir)
            {
                KeepRidepodLoop(RidepodAirLoopSound);
                RidepodPropeller1Turn = MathHelper.WrapAngle(RidepodPropeller1Turn + RidepodPropeller1Step);
                RidepodPropeller2Turn = MathHelper.WrapAngle(RidepodPropeller2Turn + RidepodPropeller2Step);
                TurnChainNode("prop1", 'Y', RidepodPropeller1Turn);
                TurnChainNode("prop2", 'Y', RidepodPropeller2Turn);
            }
            else
            {
                KeepRidepodLoop(RidepodAir2LoopSound);
            }

            SetRidepodMove(MoveX, MoveZ, Divisor, RidepodTreadStandMotion, RidepodTreadWalkMotion, RidepodTreadRunMotion, IsChained);
            TurnRidepodArm(RidepodArmReturnDivisor);

            Velocity = MoveVelocity;
            IsMenuAllowed = true;
            RockOn();
        }

        /// <summary>
        /// The facing and motion of the ridepod's moves: moving, it turns toward the move by Divisor and runs from 0.8 of the top speed (4),
        /// else walks; still, it stands.
        /// </summary>
        private void SetRidepodMove(float MoveX, float MoveZ, float Divisor, string StandName, string WalkName, string RunName, bool IsChained)
        {
            if (MoveX != 0f || MoveZ != 0f)
            {
                Facing = UnitRotation((float)Math.Atan2(MoveX, MoveZ), Divisor);
                float MotionSpeed = Math.Min(1f, (float)Math.Sqrt(MoveX * MoveX + MoveZ * MoveZ) / RidepodMaximumSpeed);
                if (MotionSpeed >= RidepodRunRate)
                {
                    SetChainMotion(RunName, 0, null, IsChained);
                }
                else
                {
                    SetChainMotion(WalkName, 0, null, IsChained);
                }
            }
            else
            {
                SetChainMotion(StandName, 0, null, IsChained);
            }
        }

        /// <summary>
        /// The arm of the ridepod's moves: locked on, it turns toward the target by divisor 3, from the legs' facing; free, it turns back by
        /// ReturnDivisor.
        /// </summary>
        private void TurnRidepodArm(float ReturnDivisor)
        {
            ActionCharacterPart Arm = FindPart(RidepodArmPartName);
            if (Arm == null)
            {
                return;
            }

            if (IsLockedOn)
            {
                ActionMonster LockTarget = GetLockedTarget();
                if (LockTarget != null)
                {
                    float TargetAngle = (float)Math.Atan2(LockTarget.Position.X - Position.X, LockTarget.Position.Z - Position.Z);
                    TargetAngle = WrapOnce(TargetAngle - Facing);
                    Arm.Turn = GetUnitRotation(Arm.Turn, TargetAngle, RidepodArmAimDivisor);
                }
            }
            else
            {
                Arm.Turn = GetUnitRotation(Arm.Turn, 0f, ReturnDivisor);
            }
        }

        /// <summary>
        /// SeLoopPlayStop of the ridepod's moves on its bank: the loop starts, or keeps playing 3 more ticks, on voice 12.
        /// </summary>
        private void KeepRidepodLoop(int SoundNumber)
        {
            if (Monsters.Sounds != null)
            {
                Monsters.Sounds.KeepLoop(Character.SoundBank, SoundNumber, RidepodLoopKeepTicks, RidepodLoopVoice);
            }
        }

        /// <summary>
        /// SearchObject then SetRotation for a frame of the chain (the ridepod's tires, propellers and "katamuki"): the first model of the
        /// chain that has it turns it about its own Axis by Angle, on top of its motion.
        /// </summary>
        private void TurnChainNode(string NodeName, char Axis, float Angle)
        {
            CharacterModel NodeModel = null;
            if (BodyModel.HasNode(NodeName))
            {
                NodeModel = BodyModel;
            }
            else
            {
                foreach (ActionCharacterPart ActivePart in ListPart)
                {
                    if (ActivePart.Model.HasNode(NodeName))
                    {
                        NodeModel = ActivePart.Model;
                        break;
                    }
                }
            }

            if (NodeModel == null)
            {
                return;
            }

            if (Axis == 'X')
            {
                NodeModel.SetNodeTurnX(NodeName, Angle);
            }
            else if (Axis == 'Y')
            {
                NodeModel.SetNodeTurnY(NodeName, Angle);
            }
            else
            {
                NodeModel.SetNodeTurnZ(NodeName, Angle);
            }
        }

        /// <summary>
        /// _SHOT for the ridepod (see the constants): once the wait is over, the arm's gun by its attack type fires from its muzzle along the
        /// ridepod's front (the lasers toward their barrels), while the arm has WHP; each shot wears the arm.
        /// </summary>
        private void ShootRidepod(bool IsLeft)
        {
            if (ShotWait > 0)
            {
                return;
            }

            ShotWait = RidepodShotWait;
            int AttackType = Character.AttackType;
            Vector3 Start;
            Vector3 Barrel = Vector3.Zero;
            if (AttackType != AttackRidepodLaser)
            {
                string MuzzleName = "dcol00";
                if (AttackType == AttackRidepodBeam)
                {
                    if (IsLeft)
                    {
                        MuzzleName = "dcol01";
                    }
                }
                else if (IsRidepodRightMuzzle)
                {
                    IsRidepodRightMuzzle = false;
                }
                else
                {
                    MuzzleName = "dcol01";
                    IsRidepodRightMuzzle = true;
                }

                if (!GetObjectPosition(MuzzleName, out Start))
                {
                    return;
                }
            }
            else
            {
                string MuzzleName = ArrayRidepodCannonMuzzle[RidepodCannonSlot];
                string BarrelName = ArrayRidepodCannonBarrel[RidepodCannonSlot];
                RidepodCannonSlot = (RidepodCannonSlot + 1) % ArrayRidepodCannonMuzzle.Length;
                if (!GetObjectPosition(MuzzleName, out Start) || !GetObjectPosition(BarrelName, out Barrel))
                {
                    return;
                }
            }

            Vector3 Direction = FrontVector;
            float ArmWHP = 0f;
            if (WornWeapon != null)
            {
                ArmWHP = WornWeapon.WHP;
            }
            else if (MainWeapon != null)
            {
                ArmWHP = MainWeapon.WHP;
            }

            if (ArmWHP <= 0f)
            {
                return;
            }

            Vector3 Target = Start + Direction * RidepodShotDistance;
            switch (AttackType)
            {
                case AttackRidepodCannon:
                    ShootRidepodShell(Start, Target, Direction, RidepodCannonHitName, RidepodCannonRadius, true);
                    break;

                case AttackRidepodMachineGun:
                    ShootMachineGun(Start, Direction, RidepodMachineGunHitName, RidepodShotDistance);
                    ++RidepodMachineGunCount;
                    if (RidepodMachineGunCount >= RidepodMachineGunLoopEvery)
                    {
                        RidepodMachineGunCount = 0;
                        if (Monsters.Sounds != null)
                        {
                            Monsters.Sounds.KeepLoop(Character.SoundBank, RidepodMachineGunLoopSound, RidepodMachineGunLoopKeepTicks, MachineGunLoopVoice);
                        }
                    }

                    break;

                case AttackRidepodMissile:
                    Direction.X += Direction.Z * ((float)ShotRandom.NextDouble() - 0.5f);
                    Direction.Z += Direction.X * ((float)ShotRandom.NextDouble() - 0.5f);
                    Direction.Y += (float)ShotRandom.NextDouble();
                    ShootRidepodShell(Start, Target, Direction, RidepodMissileHitName, RidepodShotRadius, false);
                    break;

                case AttackRidepodLaser:
                    Direction = Barrel - Start;
                    if (Direction.LengthSquared() > 0f)
                    {
                        Direction.Normalize();
                    }

                    ShootRidepodLaser(Start, Target, Direction, Weapon.LaserLooks.Cyan, RidepodLaserFlashColor, true);
                    break;

                case AttackRidepodBeam:
                    Start += Direction * RidepodBeamMuzzleDistance;
                    ShootRidepodLaser(Start, Target, Direction, Weapon.LaserLooks.Orange, RidepodBeamFlashColor, false);
                    break;
            }
        }

        /// <summary>
        /// _SHOT's cannon shell (IsCannon: 20 a tick, homing after 2 ticks for 30) or missile (the launcher's own speed and homing), homing on
        /// the target, with its hit and the shot sound.
        /// </summary>
        private void ShootRidepodShell(Vector3 Start, Vector3 Target, Vector3 Direction, string HitName, float Radius, bool IsCannon)
        {
            ActionGunShots.TrailShot Shell = Monsters.GunShots.GetRocket(Start, Target, Direction);
            if (Shell == null)
            {
                return;
            }

            Shell.TargetNumber = TargetNumber;
            if (IsCannon)
            {
                Shell.Speed = RidepodCannonSpeed;
                Shell.HomingDelay = RidepodCannonHomingDelay;
                Shell.HomingTime = RidepodCannonHomingTime;
            }

            Shell.Primitive = CreateShotPrimitive(HitName, GrenadeRange);
            if (Shell.Primitive != null)
            {
                Shell.Primitive.SetCoord(Start, Radius);
                WearArmOnShot(Shell.Primitive);
                PlaySound(Character.SoundBank, RidepodShotSound);
            }
        }

        /// <summary>
        /// _SHOT's lasers (cyan, with the shot sound) and beam (orange): a laser of that look homing on the target, its hit, the muzzle flash in
        /// its colours and four ticks before the next shot.
        /// </summary>
        private void ShootRidepodLaser(Vector3 Start, Vector3 Target, Vector3 Direction, Weapon.LaserLooks Look, Vector4 FlashColor, bool HasSound)
        {
            ActionGunShots.TrailShot Laser = Monsters.GunShots.GetLaser(Start, Target, Direction);
            if (Laser == null)
            {
                return;
            }

            Laser.TargetNumber = TargetNumber;
            ActionGunShots.SetLaserLook(Laser, Look);
            Laser.Primitive = CreateShotPrimitive(RidepodLaserHitName, GrenadeRange);
            if (Laser.Primitive != null)
            {
                Laser.Primitive.SetCoord(Start, RidepodShotRadius);
                WearArmOnShot(Laser.Primitive);
                if (HasSound)
                {
                    PlaySound(Character.SoundBank, RidepodShotSound);
                }
            }

            ActionEffect Flash = CreateEffectAt(MuzzleFlashEffectName, Start);
            if (Flash != null)
            {
                Flash.SetValue(0, 1);
                Flash.SetValue(1, BitConverter.SingleToInt32Bits(FlashColor.X));
                Flash.SetValue(2, BitConverter.SingleToInt32Bits(FlashColor.Y));
                Flash.SetValue(3, BitConverter.SingleToInt32Bits(FlashColor.Z));
                Flash.SetValue(4, BitConverter.SingleToInt32Bits(FlashColor.W));
            }

            ShotWait = RidepodLaserShotWait;
        }

        /// <summary>
        /// calcWeaponParam2 for a shot (Max's guns, Monica's magic, the ridepod's arm): the shooting weapon's WHP wears 1 - 0.002 x its
        /// durability, shared among the hit's hits.
        /// </summary>
        private void WearArmOnShot(ActionCollisionPrimitive Primitive)
        {
            OwnedWeapon ShootingWeapon = WornSubWeapon;
            if (Character.Number == CharacterRidepod)
            {
                ShootingWeapon = WornWeapon;
            }

            if (ShootingWeapon == null || Primitive == null)
            {
                return;
            }

            float Wear = 1f - ShotWearDurabilityRate * ShootingWeapon.Endurance;
            if (Character.Number != CharacterRidepod)
            {
                Wear = GetSpecialWear(Wear, ShootingWeapon.Special);
            }

            Wear /= Math.Max(1, Primitive.Hit.HitCount);
            WearWeapon(ShootingWeapon, Wear);
        }

        /// <summary>
        /// AddWhp(slot, -Wear): the WHP goes down to 0 at most; a weapon of Max or Monica that runs out now loses a tenth of its ABS gauge
        /// (AddAbsRate), never kept under 1.
        /// </summary>
        private void WearWeapon(OwnedWeapon WornOne, float Amount)
        {
            float OldWHP = WornOne.WHP;
            WornOne.WHP = Math.Max(0f, WornOne.WHP - Amount);
            if (Character.Number == CharacterRidepod || OldWHP <= 0f || WornOne.WHP > 0f)
            {
                return;
            }

            WeaponGrowth.AddAbsRate(WornOne, BrokenAbsRate, GetAllyNumber(), ShotRandom);
        }

        /// <summary>
        /// AddExpWeaponParam: an orb's experience for the weapons of the character played now. A kill by another character splits it between
        /// Max's or Monica's two weapons (all of it to the ridepod's arm); a kill of its own goes by the kind of hit: the main weapon, the second
        /// hand, both halves for an item, the ridepod's arm, the main weapon for a generic attack. Returns the slot that rose a level, or -1.
        /// </summary>
        public int AddWeaponExp(float Amount, int Owner, int Source)
        {
            int Slot = -1;
            if (FormBadge != null)
            {
                if (Character.Number != Owner || Source == ActionHit.SourceMainWeapon || Source == ActionHit.SourceSubWeapon || Source == ActionHit.SourceItem
                    || Source == ActionHit.SourceRidepod || Source == ActionHit.SourceGeneric)
                {
                    // CBattleCharaInfo::AddAbs for BATTLE_CHARA_MONSTER: a badge that levels up shows the level up of the first slot.
                    if (FormBadge.AddABS(Amount))
                    {
                        Slot = 0;
                    }
                }

                return Slot;
            }

            bool IsRidepod = Character.Number == CharacterRidepod;
            if (Character.Number != Owner)
            {
                if (IsRidepod)
                {
                    WeaponGrowth.AddAbs(WornWeapon, Amount, true, GetAllyNumber(), ShotRandom);
                }
                else
                {
                    Slot = AddWeaponExpHalves(Amount, IsRidepod);
                }

                return Slot;
            }

            switch (Source)
            {
                case ActionHit.SourceMainWeapon:
                case ActionHit.SourceGeneric:
                    if (WeaponGrowth.AddAbs(WornWeapon, Amount, IsRidepod, GetAllyNumber(), ShotRandom))
                    {
                        Slot = 0;
                    }

                    break;

                case ActionHit.SourceSubWeapon:
                    if (WeaponGrowth.AddAbs(WornSubWeapon, Amount, IsRidepod, GetAllyNumber(), ShotRandom))
                    {
                        Slot = 1;
                    }

                    break;

                case ActionHit.SourceItem:
                    Slot = AddWeaponExpHalves(Amount, IsRidepod);
                    break;

                case ActionHit.SourceRidepod:
                    WeaponGrowth.AddAbs(WornWeapon, Amount, IsRidepod, GetAllyNumber(), ShotRandom);
                    break;
            }

            return Slot;
        }

        /// <summary>
        /// The ally chosen, who may favour a weapon that rises, or 0 without a party.
        /// </summary>
        private int GetAllyNumber()
        {
            if (Monsters.Bag == null)
            {
                return 0;
            }

            return Monsters.Bag.AllyNumber;
        }

        /// <summary>
        /// Half the experience to each weapon; the slot of the last that rose, or -1.
        /// </summary>
        private int AddWeaponExpHalves(float Amount, bool IsRidepod)
        {
            int Slot = -1;
            float Half = Amount / 2f;
            if (WeaponGrowth.AddAbs(WornWeapon, Half, IsRidepod, GetAllyNumber(), ShotRandom))
            {
                Slot = 0;
            }

            if (WeaponGrowth.AddAbs(WornSubWeapon, Half, IsRidepod, GetAllyNumber(), ShotRandom))
            {
                Slot = 1;
            }

            return Slot;
        }

        /// <summary>
        /// The second hand's WHP as the player owns it, or as defined when nothing is worn.
        /// </summary>
        private float GetSubWeaponWHP()
        {
            if (WornSubWeapon != null)
            {
                return WornSubWeapon.WHP;
            }

            if (SubWeapon == null)
            {
                return 0f;
            }

            return SubWeapon.WHP;
        }

        /// <summary>
        /// calcWeaponParamWhp: a melee hit on a monster wears the first hand (sword, wrench, ridepod arm) by half the monster's wear (its whp),
        /// less 0.5% of that for each point of the weapon's durability, then by the hit's wear specials. Nothing for a character without a
        /// worn weapon.
        /// </summary>
        public void WearOnMeleeHit(int MonsterWear, int HitStatus)
        {
            if (WornWeapon == null || FormBadge != null)
            {
                return;
            }

            float Amount = MonsterWear * MeleeWearRate;
            Amount -= Amount * MeleeWearDurabilityRate * WornWeapon.Endurance;
            WearWeapon(WornWeapon, GetSpecialWear(Amount, HitStatus));
        }

        /// <summary>
        /// WEAPON_SPECIAL_INCREASE_WEAR wears 1.3 times, WEAPON_SPECIAL_REDUCE_WEAR 0.8 times.
        /// </summary>
        private static float GetSpecialWear(float Amount, int Special)
        {
            if ((Special & SpecialIncreaseWear) != 0)
            {
                Amount *= IncreaseWearRate;
            }

            if ((Special & SpecialReduceWear) != 0)
            {
                Amount *= ReduceWearRate;
            }

            return Amount;
        }

        /// <summary>
        /// HumanMoveIF's locked walk: the stick's angle from the facing picks the front (within 1), back (beyond 2.4), right or left walk,
        /// stepped at half the stick's larger axis, that axis taken to 0.6 at most.
        /// </summary>
        private void SetBattleWalk(float MoveX, float MoveZ)
        {
            float RelativeAngle = Facing - (float)Math.Atan2(MoveX, MoveZ);
            if (RelativeAngle < -MathHelper.Pi)
            {
                RelativeAngle += MathHelper.TwoPi;
            }

            if (RelativeAngle > MathHelper.Pi)
            {
                RelativeAngle -= MathHelper.TwoPi;
            }

            float MotionSpeed = Math.Max(Math.Abs(MoveX), Math.Abs(MoveZ));
            if (RelativeAngle > -BattleWalkFrontAngle && RelativeAngle < BattleWalkFrontAngle)
            {
                Motion.SetMotion(BattleWalkFrontMotion, 0);
            }

            if (RelativeAngle < -BattleWalkBackAngle || RelativeAngle > BattleWalkBackAngle)
            {
                Motion.SetMotion(BattleWalkBackMotion, 0);
            }

            if (RelativeAngle > BattleWalkFrontAngle && RelativeAngle < BattleWalkBackAngle)
            {
                Motion.SetMotion(BattleWalkRightMotion, 0);
            }

            if (RelativeAngle < -BattleWalkFrontAngle && RelativeAngle > -BattleWalkBackAngle)
            {
                Motion.SetMotion(BattleWalkLeftMotion, 0);
            }

            if (MotionSpeed > LockedWalkLimit)
            {
                MotionSpeed = LockedWalkLimit;
            }

            Motion.StepRate = 0.5f * MotionSpeed;
        }

        /// <summary>
        /// HumanShrowMoveIF: carrying something overhead, at 0.8 of the stick and 2 a tick, walking at up to half its step; standing locked on,
        /// it faces the target.
        /// </summary>
        private void HumanLiftMove()
        {
            float MoveX = Input.MoveX * 0.8f;
            float MoveZ = Input.MoveZ * 0.8f;
            Velocity.X = 2f * MoveX * FrameRate;
            Velocity.Z = 2f * MoveZ * FrameRate;
            IsStanding = MoveX == 0f && MoveZ == 0f;

            Motion.SetMotion(LiftStandMotion, 0);
            if (!IsStanding)
            {
                Facing = UnitRotation((float)Math.Atan2(MoveX, MoveZ), TurnDivisor);
                float Speed = Math.Max(Math.Abs(MoveX), Math.Abs(MoveZ));
                if (Speed > 0.5f)
                {
                    Speed = 0.5f;
                }

                Motion.SetMotion(LiftWalkMotion, 0);
                Motion.StepRate = 0.5f * Speed;
            }
            else if (IsLockedOn)
            {
                ActionMonster Target = Monsters.GetMonster(TargetNumber);
                if (Target != null)
                {
                    Facing = UnitRotation(GetTargetAngle(Target), TurnDivisor);
                }
            }

            RockOn();
        }

        /// <summary>
        /// HumanTameMoveIF: charging, at 0.4 of the stick and 2 a tick, without turning.
        /// </summary>
        private void HumanChargeMove()
        {
            float MoveX = Input.MoveX * 0.4f;
            float MoveZ = Input.MoveZ * 0.4f;
            Velocity.X = 2f * MoveX * FrameRate;
            Velocity.Z = 2f * MoveZ * FrameRate;
            IsStanding = MoveX == 0f && MoveZ == 0f;

            Motion.SetMotion(ChargeLoopMotion, 0);
            if (!IsStanding)
            {
                Motion.SetMotion(ChargeMoveMotion, 0);
            }

            RockOn();
        }

        /// <summary>
        /// HumanGunMoveIF: aiming or guarding, at 0.2 of the stick and 2 a tick, turning toward the stick (locked on, toward the target) and
        /// playing the moving motion.
        /// </summary>
        private void HumanHoldMove(string StandMotionName, string MoveMotionName)
        {
            float MoveX = Input.MoveX * 0.2f;
            float MoveZ = Input.MoveZ * 0.2f;
            Velocity.X = 2f * MoveX * FrameRate;
            Velocity.Z = 2f * MoveZ * FrameRate;

            Motion.SetMotion(StandMotionName, 0);
            IsStanding = MoveX == 0f && MoveZ == 0f;
            if (IsLockedOn)
            {
                ActionMonster Target = Monsters.GetMonster(TargetNumber);
                if (Target != null)
                {
                    Facing = UnitRotation(GetTargetAngle(Target), TurnDivisor);
                    if (!IsStanding)
                    {
                        Motion.SetMotion(MoveMotionName, 0);
                    }
                }
            }
            else if (!IsStanding)
            {
                Facing = UnitRotation((float)Math.Atan2(MoveX, MoveZ), TurnDivisor);
                Motion.SetMotion(MoveMotionName, 0);
            }

            RockOn();
        }

        /// <summary>
        /// _SET_SHOT for a gun: from the grip along the barrel (Max's gcol00 to sp, else the object slot along the facing). A gun firing one
        /// bullet waits the given ticks before the next (shot_wait). Other guns are not ported.
        /// </summary>
        private void Shoot(int ObjectNumber, int WaitTicks)
        {
            Vector3 Direction = FrontVector;
            Vector3 Start;
            GetObjectPosition(ArrayObjectName[ObjectNumber], out Start);

            Vector3 Grip;
            Vector3 Muzzle;
            if (GetObjectPosition(GunMuzzleFrame, out Muzzle) && GetObjectPosition(GunGripFrame, out Grip))
            {
                Direction = Muzzle - Grip;
                Start = Grip;
                if (Direction.LengthSquared() > 0f)
                {
                    Direction.Normalize();
                }
            }

            if (SubWeapon == null)
            {
                return;
            }

            if (GetSubWeaponWHP() <= 0f)
            {
                PlaySound(Character.SoundBank, SoundEmptyGun);
                return;
            }

            switch (SubWeapon.ShotType)
            {
                case ShotTypeGun:
                case ShotTypeGunSecond:
                    ShootNormalGun(Start, Direction, WaitTicks);
                    break;

                case ShotTypeMachineGun:
                    ShootMachineGun(Start, Direction, MachineGunHitName, MachineGunRange);
                    break;

                case ShotTypeLauncher:
                    ShootGrenade(Start, Direction);
                    break;

                case ShotTypeLaser:
                    ShootLaser(Start, Direction);
                    break;
            }
        }

        /// <summary>
        /// ShotNormalGun, once the script's wait between two shots is over: a bullet (銃弾) along the barrel, the muzzle flash and the shot sound.
        /// </summary>
        private void ShootNormalGun(Vector3 Start, Vector3 Direction, int WaitTicks)
        {
            if (ShotWait > 0)
            {
                return;
            }

            ShotWait = WaitTicks;
            ActionCollisionPrimitive Primitive = CreateShotPrimitive(NormalGunHitName, NormalGunRange);
            WearArmOnShot(Primitive);
            ActionBullet NewBullet = new ActionBullet(Start, Direction, Primitive);
            NewBullet.Effect = CreateEffectAt(BulletEffectName, Start);
            if (NewBullet.Effect != null)
            {
                NewBullet.Effect.WorkVector2 = Direction * BulletEffectSpeed;
            }

            ListBullet.Add(NewBullet);
            CreateEffectAt(MuzzleFlashEffectName, Start);
            PlaySound(Character.SoundBank, SoundShot);
        }

        /// <summary>
        /// ShotMachineGun: a bullet each time the script shoots, the muzzle flash and the shot sound kept looping.
        /// </summary>
        private void ShootMachineGun(Vector3 Start, Vector3 Direction, string HitName, float Range)
        {
            ActionCollisionPrimitive Primitive = CreateShotPrimitive(HitName, Range);
            if (Primitive != null)
            {
                Primitive.SetCoord(Start, Start, ActionGunShots.ShotRadius);
                WearArmOnShot(Primitive);
            }

            Monsters.GunShots.SetMachineGun(Start, Direction, Primitive);
            CreateEffectAt(MuzzleFlashEffectName, Start);
            if (Monsters.Sounds != null)
            {
                Monsters.Sounds.KeepLoop(Character.SoundBank, SoundShot, MachineGunLoopKeepTicks, MachineGunLoopVoice);
            }
        }

        /// <summary>
        /// ShotGrenadGun: a grenade toward a point 500 ahead, lifted a little, homing on Max's target; the muzzle flash and the shot sound.
        /// </summary>
        private void ShootGrenade(Vector3 Start, Vector3 Direction)
        {
            Vector3 Target = Start + Direction * GrenadeAimDistance;
            Direction.Y += GrenadeLift;
            ActionGunShots.TrailShot Grenade = Monsters.GunShots.GetRocket(Start, Target, Direction);
            if (Grenade != null)
            {
                Grenade.TargetNumber = TargetNumber;
                Grenade.Speed = GrenadeSpeed;
                Grenade.HomingDelay = GrenadeHomingDelay;
                Grenade.HomingTime = GrenadeHomingTime;
                Grenade.Primitive = CreateShotPrimitive(GrenadeHitName, GrenadeRange);
                WearArmOnShot(Grenade.Primitive);
                if (Grenade.Primitive != null)
                {
                    Grenade.Primitive.SetCoord(Start, ActionGunShots.ShotRadius);
                }
            }

            CreateEffectAt(MuzzleFlashEffectName, Start);
            PlaySound(Character.SoundBank, SoundShot);
        }

        /// <summary>
        /// ShotLaserGun: a beam of the gun's look from 20 ahead of the grip, the muzzle flash in its colours and the shot sound.
        /// </summary>
        private void ShootLaser(Vector3 Start, Vector3 Direction)
        {
            Vector3 Muzzle = Start + Direction * LaserMuzzleDistance;
            ActionGunShots.TrailShot Laser = Monsters.GunShots.GetLaser(Muzzle, Muzzle + Direction * GrenadeAimDistance, Direction);
            if (Laser != null)
            {
                Laser.TargetNumber = TargetNumber;
                Laser.Speed = LaserSpeed;
                Laser.HomingDelay = LaserHomingDelay;
                Laser.HomingTime = 0;
                ActionGunShots.SetLaserLook(Laser, SubWeapon.LaserLook);
                Laser.Primitive = CreateShotPrimitive(LaserHitName, GrenadeRange);
                WearArmOnShot(Laser.Primitive);
                if (Laser.Primitive != null)
                {
                    Laser.Primitive.SetCoord(Muzzle, ActionGunShots.ShotRadius);
                }
            }

            ActionEffect Flash = CreateEffectAt(MuzzleFlashEffectName, Start);
            int Look = (int)SubWeapon.LaserLook;
            if (Flash != null && Look < ArrayLaserFlashColor.Length)
            {
                Vector4 FlashColor = ArrayLaserFlashColor[Look];
                Flash.SetValue(0, 1);
                Flash.SetValue(1, BitConverter.SingleToInt32Bits(FlashColor.X));
                Flash.SetValue(2, BitConverter.SingleToInt32Bits(FlashColor.Y));
                Flash.SetValue(3, BitConverter.SingleToInt32Bits(FlashColor.Z));
                Flash.SetValue(4, BitConverter.SingleToInt32Bits(FlashColor.W));
            }

            PlaySound(Character.SoundBank, SoundShot);
        }

        /// <summary>
        /// _SET_SHOT for Monica, once the script's wait is over: ShotMonicaMagic from the object slot along her facing while the armlet has WHP.
        /// </summary>
        private void ShootMagic(int ObjectNumber, int WaitTicks, float Scale)
        {
            if (ShotWait > 0)
            {
                return;
            }

            ShotWait = WaitTicks;
            if (SubWeapon == null || GetSubWeaponWHP() <= 0f || ObjectNumber < 0 || ObjectNumber >= ObjectCount)
            {
                return;
            }

            Vector3 Start;
            GetObjectPosition(ArrayObjectName[ObjectNumber], out Start);
            int Element = GetArmletElement();
            ActionEffect Magic = CreateEffectAt(ArrayMagicEffectName[Element], Start);
            ActionCollisionPrimitive Primitive = CreateShotPrimitive(MagicHitName, MagicRange);
            WearArmOnShot(Primitive);
            if (Primitive != null)
            {
                Primitive.Damage = (int)(Primitive.Damage * Scale);
            }

            if (Magic != null)
            {
                Magic.WorkVector2 = FrontVector;
                Magic.SetValue(0, BitConverter.SingleToInt32Bits(GetSubWeaponElements()[Element] / 255f * MagicTintRate));
                Magic.TargetId = TargetNumber;
                Magic.Primitive = Primitive;
            }
            else if (Primitive != null)
            {
                Monsters.Primitives.Delete(Primitive);
            }

            PlaySound(Character.SoundBank, SoundMagic);
        }

        /// <summary>
        /// GetActiveElem of the armlet: the strongest of its first four elements, the first on a tie (fire without an armlet).
        /// </summary>
        private int GetArmletElement()
        {
            if (SubWeapon == null)
            {
                return 0;
            }

            int[] ArrayElement = GetSubWeaponElements();
            int Best = 0;
            for (int E = 1; E < MagicElementCount; ++E)
            {
                if (ArrayElement[Best] < ArrayElement[E])
                {
                    Best = E;
                }
            }

            return Best;
        }

        /// <summary>
        /// _SET_SPECIAL_SHOT: with charges kept and no wait, the magic of their element from the frame along Monica's facing, hurting with all
        /// their damages and fully of their element; then the sword is empty again.
        /// </summary>
        private void ShootMagicSword(string FrameName)
        {
            if (MagicSwordCharges <= 0 || ShotWait > 0)
            {
                return;
            }

            ShotWait = MagicSwordShotWait;
            Vector3 Start;
            if (!GetObjectPosition(FrameName, out Start))
            {
                return;
            }

            ActionEffect Magic = CreateEffectAt(ArrayMagicEffectName[MagicSwordElement], Start);
            ActionHit Hit = Character.GetHit(MagicHitName);
            ActionCollisionPrimitive Primitive = null;
            if (Hit != null)
            {
                Primitive = Monsters.Primitives.Create(Hit, ActionCollisionPrimitive.PlayerCharacterId);
            }

            if (Primitive != null)
            {
                int Total = 0;
                for (int C = 0; C < MagicSwordCount; ++C)
                {
                    Total += ArrayMagicSwordPower[C];
                }

                Primitive.Damage = Total;
                Primitive.ArrayElement[MagicSwordElement] = 100;
            }

            if (Magic != null)
            {
                Magic.WorkVector2 = FrontVector;
                Magic.SetValue(0, BitConverter.SingleToInt32Bits(0f));
                Magic.TargetId = TargetNumber;
                Magic.Primitive = Primitive;
            }
            else if (Primitive != null)
            {
                Monsters.Primitives.Delete(Primitive);
            }

            ClearMagicSword();
        }

        /// <summary>
        /// CheckDamage's guard for Monica: with her sword above 30 of durability, the strongest of the hit's first four elements keeps its
        /// damage (SetMagicSwordPow), clearing the charges of another element, up to the sword's counter.
        /// </summary>
        private void KeepGuardedElement(ActionCollisionPrimitive Hit)
        {
            if (Character.Number != CharacterMonica || MainWeapon == null || MainWeapon.Endurance <= MagicSwordGuardDurability)
            {
                return;
            }

            int Element = -1;
            int Strongest = 0;
            for (int E = 0; E < MagicElementCount; ++E)
            {
                if (Strongest < Hit.Hit.ArrayElement[E])
                {
                    Strongest = Hit.Hit.ArrayElement[E];
                    Element = E;
                }
            }

            if (Element < 0)
            {
                return;
            }

            if (MagicSwordElement != Element)
            {
                ClearMagicSword();
            }

            if (MagicSwordCount < GetMagicSwordCounterMax() && Hit.Damage > 0)
            {
                MagicSwordElement = Element;
                ArrayMagicSwordPower[MagicSwordCount] = (int)Hit.Damage;
                ++MagicSwordCount;
            }
        }

        private void ClearMagicSword()
        {
            MagicSwordElement = -1;
            MagicSwordCount = 0;
            for (int C = 0; C < MagicSwordMaximumCharges; ++C)
            {
                ArrayMagicSwordPower[C] = 0;
            }
        }

        /// <summary>
        /// CActionChara::CheckEnemyCatch with empty hands: the first monster ActionMonsters finds within 30 of the frame is lifted; the sword
        /// hides (Max's gun too) and the lift costs a twentieth of the life left, rounded up and never the last point.
        /// </summary>
        private void CheckEnemyCatch(string FrameName)
        {
            Vector3 FramePosition;
            if (HoldType != HoldNone || !GetObjectPosition(FrameName, out FramePosition))
            {
                return;
            }

            ActionMonster Caught = Monsters.CheckThrowTarget(FramePosition);
            if (Caught == null)
            {
                CheckStoneCatch(FrameName, FramePosition);
                return;
            }

            HeldMonster = Caught;
            CatchFrameName = FrameName;
            HoldType = HoldEnemy;
            IsMainWeaponShown = false;
            if (Character.Number == CharacterMax)
            {
                IsSubWeaponShown = false;
            }

            HP = Math.Max(1, (int)ActionMonsters.RoundUp(HP * (1f - CatchLifeRate)));
        }

        /// <summary>
        /// CheckEnemyCatch without a monster: a random stone within 30 of the frame is lifted (its collision goes) and the weapons hide; no life
        /// is lost for it.
        /// </summary>
        private void CheckStoneCatch(string FrameName, Vector3 FramePosition)
        {
            ActionRandomStone Stone = Monsters.RandomStones.Search(FramePosition, ActionRandomStones.LiftRadius);
            if (Stone == null)
            {
                return;
            }

            Monsters.RandomStones.TakeUp(Stone);
            Monsters.RandomStones.Hold(Stone);
            HeldStone = Stone;
            StoneFrameName = FrameName;
            HoldType = HoldStone;
            IsMainWeaponShown = false;
            if (Character.Number == CharacterMax)
            {
                IsSubWeaponShown = false;
            }
        }

        /// <summary>
        /// CActionChara::CheckKeri: whether a random stone stands within 30 of the frame (40 for a kick); kicked, its collision goes and it flies
        /// ahead (DngMain on ACTION_RELEASE_KICK).
        /// </summary>
        private bool CheckKick(string FrameName, bool IsKick)
        {
            Vector3 FramePosition;
            if (!GetObjectPosition(FrameName, out FramePosition))
            {
                return false;
            }

            float Radius = ActionRandomStones.LiftRadius;
            if (IsKick)
            {
                Radius = ActionRandomStones.KickRadius;
            }

            ActionRandomStone Stone = Monsters.RandomStones.Search(FramePosition, Radius);
            if (Stone == null)
            {
                return false;
            }

            if (IsKick)
            {
                Monsters.RandomStones.TakeUp(Stone);
                Monsters.RandomStones.Hold(Stone);
                ThrowStone();
            }

            return true;
        }

        /// <summary>
        /// CPot::Throw with the hit 壷: the stone flies along the character's facing.
        /// </summary>
        private void ThrowStone()
        {
            Monsters.RandomStones.Throw(Facing, Character.GetHit(ActionRandomStones.StoneHitName), Monsters.Primitives);
        }

        /// <summary>
        /// CActionChara::Step for a held stone: 1 under its frame, turned as the character.
        /// </summary>
        private void StepHeldStone()
        {
            Vector3 FramePosition;
            if (HoldType != HoldStone || HeldStone == null || !GetObjectPosition(StoneFrameName, out FramePosition))
            {
                return;
            }

            HeldStone.Position = new Vector3(FramePosition.X, FramePosition.Y - 1f, FramePosition.Z);
            HeldStone.Facing = Facing;
        }

        /// <summary>
        /// _RELEASE_OBJ: the weapons show again and the held monster drops where the hand is (asking for its landing), or is thrown 100 ahead
        /// (toward the locked monster up to 120) in a parabola, flying until it lands.
        /// </summary>
        private void ReleaseObject(bool IsThrown)
        {
            IsMainWeaponShown = true;
            IsSubWeaponShown = true;
            if (HoldType == HoldItem && !IsThrown)
            {
                RemoveThrowItem();
            }

            if (HoldType == HoldEnemy && HeldMonster != null && HeldMonster.CatchState == ActionMonster.CatchHeld)
            {
                Vector3 HandPosition = GetCatchWorld().Translation;
                HeldMonster.Position = HandPosition;
                HeldMonster.NoHitTime = ReleaseNoHitTicks;
                if (!IsThrown)
                {
                    HeldMonster.CatchState = ActionMonster.CatchNone;
                    HeldMonster.RequestedProgram = ActionMonster.ProgramLand;
                }
                else
                {
                    float Distance = ThrowDistance;
                    ActionMonster Target = Monsters.GetMonster(TargetNumber);
                    if (IsLockedOn && Target != null)
                    {
                        Vector3 TargetPosition;
                        float TargetSize;
                        Target.GetEntryObjectPosition(ActionEntryObject.GroupTarget, 0, out TargetPosition, out TargetSize);
                        Distance = Math.Min(ThrowLockedLimit, Vector3.Distance(Position, TargetPosition));
                    }

                    Vector3 Direction = FrontVector;
                    if (Direction.LengthSquared() > 0f)
                    {
                        Direction.Normalize();
                    }

                    HeldMonster.BlowVector = GetParabolicVelocity(Position, Position + Direction * Distance, ThrowGravity, ThrowTicks);
                    HeldMonster.CatchState = ActionMonster.CatchThrown;
                    HeldMonster.Velocity = Vector3.Zero;
                }
            }

            if (HoldType == HoldStone)
            {
                ThrowStone();
            }

            HeldMonster = null;
            CatchFrameName = null;
            HeldStone = null;
            StoneFrameName = null;
            HoldType = HoldNone;
        }

        /// <summary>
        /// ParabolicInitialVector: the start velocity that reaches To from From in the given ticks, falling by Gravity a tick.
        /// </summary>
        public static Vector3 GetParabolicVelocity(Vector3 From, Vector3 To, float Gravity, float Ticks)
        {
            float Fall = Gravity * Ticks;
            return new Vector3((To.X - From.X) / Ticks, -((2f * (To.Y - From.Y) - Ticks * Fall) / (2f * Ticks)), (To.Z - From.Z) / Ticks);
        }

        /// <summary>
        /// A shot's hit (SetDamage, range, SetDamageParam of the second hand), or null when the character has no such hit.
        /// </summary>
        private ActionCollisionPrimitive CreateShotPrimitive(string HitName, float Range)
        {
            ActionHit Hit = Character.GetHit(HitName);
            if (Hit == null)
            {
                return null;
            }

            ActionCollisionPrimitive Primitive = Monsters.Primitives.Create(Hit, ActionCollisionPrimitive.PlayerCharacterId);
            if (Primitive != null)
            {
                Primitive.Range = Range;
                if (Character.Number == CharacterRidepod)
                {
                    SetDamageParam(Primitive, MainWeapon);
                }
                else
                {
                    SetDamageParam(Primitive, SubWeapon);
                }
            }

            return Primitive;
        }

        /// <summary>
        /// CActionChara::DrawDirect's ambient light: the flash's colour over the ambient.
        /// </summary>
        public Vector3 GetAmbient(Vector3 Ambient)
        {
            return Palette.GetAmbient(Ambient);
        }

        /// <summary>
        /// The action script functions (actscript.cpp's ext_func_info), by number. Results go back through the arguments that are references.
        /// </summary>
        public void CallScriptFunction(MonsterScriptMachine Machine, int Function, int FirstArgument, int ArgumentCount, MonsterScriptContext Context)
        {
            int A = FirstArgument;

            switch (Function)
            {
                case 0: // _INIT_SCRIPT
                    ResetScript();
                    break;

                case 1: // _PROG_SET
                    Program = Machine.GetInteger(A);
                    break;

                case 2: // _PROG_GET
                    Machine.SetInteger(A, Program);
                    break;

                case 3: // _GET_ATTK_TYPE
                    Machine.SetInteger(A, Character.AttackType);
                    break;

                case 4: // _GET_MOVE_TYPE
                    Machine.SetInteger(A, Character.MoveType);
                    break;

                case 30: // _SET_PALLET
                    int Repeats = 0;
                    if (ArgumentCount == 6)
                    {
                        Repeats = Machine.GetInteger(A + 5);
                    }

                    Palette.Set(Machine.GetInteger(A), Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), Machine.GetInteger(A + 3), Machine.GetInteger(A + 4),
                        Repeats);
                    break;

                case 31: // _CHECK_EQUIP: the item number of the slot; any equipped weapon counts as 1
                    Machine.SetInteger(A + 1, GetEquippedItem(Machine.GetInteger(A)));
                    break;

                case 32: // _CAMERA_QUAKE(power, ticks): the floor's quake
                    Monsters.Quake.Start(Machine.GetFloat(A), Machine.GetInteger(A + 1));
                    break;

                case 33: // _CHECK_PAUSE: nothing pauses the dungeon yet
                    Machine.SetInteger(A + 1, 0);
                    break;

                case 34: // _GET_STATUS_ATTR
                    Machine.SetInteger(A, Status.Flags);
                    break;

                case 35: // _SE_PLAY(bank, sound): only bank -1, Max's own
                    if (ArgumentCount == 2 && Machine.GetInteger(A) == -1)
                    {
                        PlaySound(Character.SoundBank, Machine.GetInteger(A + 1));
                    }

                    break;

                case 36: // _SE_LOOP_PLAY(bank, sound, keep): the loop goes on for the ticks asked for each time it is asked again
                    if (ArgumentCount == 3 && Machine.GetInteger(A) == -1 && Monsters.Sounds != null)
                    {
                        Monsters.Sounds.KeepLoop(Character.SoundBank, Machine.GetInteger(A + 1), Machine.GetInteger(A + 2), ActionSounds.LoopVoice);
                    }

                    break;

                case 37: // _GET_SHOT_TYPE
                    Machine.SetInteger(A, GetShotType());
                    break;

                case 39: // _GET_FRONT_VEC
                    Machine.SetFloat(A, FrontVector.X);
                    Machine.SetFloat(A + 1, FrontVector.Y);
                    Machine.SetFloat(A + 2, FrontVector.Z);
                    break;

                case 43: // _GET_BTN
                    Machine.SetInteger(A + 1, Input.GetButton(Machine.GetInteger(A)));
                    break;

                case 45: // _GET_PAD_HISTORY
                    Machine.SetInteger(A, PadHistory);
                    break;

                case 46: // _RESET_PAD_HISTORY
                    PadHistory = 0;
                    break;

                case 47: // _GET_ACUMU_PAD
                    Machine.SetInteger(A, AccumulatedPad);
                    break;

                case 48: // _RESET_ACUMU_PAD
                    AccumulatedPad = 0;
                    break;

                case 49: // _RUN_MAIN_MOVE: by the move type
                    if (Character.MoveType == MoveMonster)
                    {
                        MonsterMove();
                    }
                    else
                    {
                        HumanMove();
                    }

                    break;

                case 50: // _RUN_SHROW_MOVE
                    HumanLiftMove();
                    break;

                case 51: // _RUN_TAME_MOVE
                    HumanChargeMove();
                    break;

                case 52: // _RUN_HOLD_MOVE
                    HumanHoldMove(Machine.GetString(A), Machine.GetString(A + 1));
                    break;

                case 53: // _GET_POS
                    Machine.SetFloat(A, Position.X);
                    Machine.SetFloat(A + 1, Position.Y);
                    Machine.SetFloat(A + 2, Position.Z);
                    break;

                case 54: // _CHECK_FRONT_KEY
                    Machine.SetFloat(A, GetFrontKey());
                    break;

                case 55: // _CHECK_BACK_KEY
                    Machine.SetInteger(A, GetBackKey());
                    break;

                case 56: // _SET_BLOW_ANGLE
                    Facing = (float)Math.Atan2(-BlowVector.X, -BlowVector.Z);
                    break;

                case 57: // _SET_BLOW_MOVE
                    SetBlowMove(Machine, A, ArgumentCount);
                    break;

                case 58: // _BLOW_START
                    BlowSpeed = Machine.GetFloat(A) * BlowRate;
                    BlowDecel = Machine.GetFloat(A + 1);
                    BlowTime = Machine.GetInteger(A + 2);
                    break;

                case 60: // _RUN_ROBO_MOVE(chained): the move of the ridepod's legs
                    RunRidepodMove(Machine.GetInteger(A) != 0);
                    break;

                case 102: // _SHOT(left): the ridepod arm's guns
                    if (Character.Number == CharacterRidepod && ArgumentCount == 1)
                    {
                        ShootRidepod(Machine.GetInteger(A) != 0);
                    }

                    break;

                case 59: // _SET_MENU_FLAG
                    IsMenuAllowed = Machine.GetInteger(A) != 0;
                    break;

                case 61: // _GET_ROT
                    Machine.SetFloat(A, 0f);
                    Machine.SetFloat(A + 1, Facing);
                    Machine.SetFloat(A + 2, 0f);
                    break;

                case 71: // _SET_DMG2
                    AddDamage(Machine, A, ArgumentCount);
                    break;

                case 72: // _SET_OBJ
                    SetObject(Machine.GetInteger(A), Machine.GetString(A + 1));
                    break;

                case 75: // _SW_EFFECT
                    AddSwordCue(Machine, A, ArgumentCount);
                    break;

                case 76: // _SET_SND: the game keeps these sounds and never plays them
                case 77: // _SET_ACCUME_FX: the charge effect needs the effect scripts
                case 78: // _SET_ACCUME_FLAG
                    break;

                case 90: // _GET_MONSTER_NOWSTS
                    ActionMonster StatusTarget = Monsters.GetMonster(TargetNumber);
                    if (StatusTarget != null)
                    {
                        Machine.SetInteger(A, StatusTarget.NowStatus);
                    }
                    else
                    {
                        Machine.SetInteger(A, 0);
                    }

                    break;

                case 91: // _SET_MURDEROUS
                    Murderous = Machine.GetInteger(A);
                    MurderousTime = Machine.GetInteger(A + 1);
                    break;

                case 92: // _GET_TRG_DISTANCE: -1 without a target
                    Machine.SetFloat(A, GetTargetDistance());
                    break;

                case 93: // _SET_TRG_ANGLE
                    TurnToTarget(Machine.GetFloat(A), Machine.GetFloat(A + 1));
                    break;

                case 94: // _SET_GUARD_FLAG
                    GuardFlag = Machine.GetInteger(A);
                    break;

                case 95: // _SET_MUTEKI
                    MutekiTime = Machine.GetInteger(A);
                    break;

                case 96: // _CHECK_HAND_OBJ
                    Machine.SetInteger(A, HoldType);
                    break;

                case 97: // _SET_ITEM_USED: the active item used, or put in the hand to throw
                    Machine.SetInteger(A, UseActiveItem());
                    break;

                case 98: // _THROW_HAND_OBJECT
                    ThrowItemObject();
                    break;

                case 99: // _CHECK_CATCH(frame): lifts a monster or a stone; (frame, kick, found) finds a stone to kick, or kicks it
                    if (ArgumentCount == 1)
                    {
                        CheckEnemyCatch(Machine.GetString(A));
                    }
                    else if (ArgumentCount == 3)
                    {
                        if (CheckKick(Machine.GetString(A), Machine.GetInteger(A + 1) != 0))
                        {
                            Machine.SetInteger(A + 2, 1);
                        }
                        else
                        {
                            Machine.SetInteger(A + 2, 0);
                        }
                    }

                    break;

                case 100: // _RELEASE_OBJ([throw])
                    if (ArgumentCount == 1)
                    {
                        ReleaseObject(Machine.GetInteger(A) != 0);
                    }
                    else
                    {
                        ReleaseObject(false);
                    }

                    break;

                case 101: // _SET_SHOT(object, name, type, wait[, scale]): Max's gun, Monica's magic
                    if (ArgumentCount == 4 || ArgumentCount == 5)
                    {
                        float ShotScale = 1f;
                        if (ArgumentCount == 5)
                        {
                            ShotScale = Machine.GetFloat(A + 4);
                        }

                        if (Character.Number == CharacterMax)
                        {
                            Shoot(Machine.GetInteger(A), Machine.GetInteger(A + 3));
                        }
                        else if (Character.Number == CharacterMonica)
                        {
                            ShootMagic(Machine.GetInteger(A), Machine.GetInteger(A + 3), ShotScale);
                        }
                    }

                    break;

                case 103: // _GET_OBJECT_POS(frame, out)
                    Vector3 ObjectPosition;
                    if (ArgumentCount == 4 && GetObjectPosition(Machine.GetString(A), out ObjectPosition))
                    {
                        Machine.SetFloat(A + 1, ObjectPosition.X);
                        Machine.SetFloat(A + 2, ObjectPosition.Y);
                        Machine.SetFloat(A + 3, ObjectPosition.Z);
                    }

                    break;

                case 105: // _SET_SPECIAL_SHOT(frame): the magic sword's charges
                    if (ArgumentCount == 1)
                    {
                        ShootMagicSword(Machine.GetString(A));
                    }

                    break;

                case 110: // _GET_RING_COLOR(out r, g, b): the colour of the armlet's element
                    if (ArgumentCount == 3)
                    {
                        int RingElement = GetArmletElement();
                        Machine.SetInteger(A, ArrayRingColor[RingElement * 3]);
                        Machine.SetInteger(A + 1, ArrayRingColor[RingElement * 3 + 1]);
                        Machine.SetInteger(A + 2, ArrayRingColor[RingElement * 3 + 2]);
                    }

                    break;

                case 104: // _SET_DIR_GUN
                    IsGunDirected = true;
                    break;

                case 108: // _GET_ACTION_CODE
                    Machine.SetInteger(A, GetActionCode());
                    break;

                case 5: // _SET_MOVE_SPEED(speed): 3 for none
                    if (ArgumentCount == 1)
                    {
                        FormMoveSpeed = Machine.GetFloat(A);
                        if (FormMoveSpeed <= 0f)
                        {
                            FormMoveSpeed = MoveSpeed;
                        }
                    }

                    break;

                case 38: // _GET_MONS_ID: the form's monster, -1 for another character
                    Machine.SetInteger(A, FormMonsterNumber);
                    break;

                case 73: // _SET_BODY(object, radius): EntryBodyCol keeps a body sphere the game never reads back
                    break;

                case 106: // _GET_NOW_HP_RATE: the life over its top as a whole number (1 when full, else 0)
                    if (ArgumentCount == 1)
                    {
                        int LifeRate = 0;
                        if (MaximumHP > 0)
                        {
                            LifeRate = HP / MaximumHP;
                        }

                        Machine.SetFloat(A, LifeRate);
                    }

                    break;

                case 107: // _SET_BOMB: the life falls to 5% of its top
                    HP = (int)(MaximumHP * BombLifeRate);
                    break;

                case 109: // _GET_ATTK_POINT(slot, out): the attack of a weapon slot
                    if (ArgumentCount == 2)
                    {
                        Machine.SetInteger(A + 1, GetSlotAttack(Machine.GetInteger(A)));
                    }

                    break;

                case 130: // _SET_MOS
                    SetMotionFromScript(Machine, A, ArgumentCount);
                    break;

                case 131: // _CHECK_MOS_END([part])
                    ActionMotion EndMotion = GetScriptMotion(Machine, A, ArgumentCount);
                    if (EndMotion != null)
                    {
                        Machine.SetFloat(A, GetTruth(EndMotion.CheckMotionEnd()));
                    }

                    break;

                case 132: // _NOW_MOS_WAIT([part])
                    ActionMotion WaitMotion = GetScriptMotion(Machine, A, ArgumentCount);
                    if (WaitMotion != null)
                    {
                        Machine.SetFloat(A, WaitMotion.FrameRatio);
                    }

                    break;

                case 133: // _GET_MOS_STATUS([part])
                    ActionMotion StatusMotion = GetScriptMotion(Machine, A, ArgumentCount);
                    if (StatusMotion != null)
                    {
                        Machine.SetInteger(A, StatusMotion.Status);
                    }

                    break;

                case 137: // _RESET_MOS: no motion now or next, on the whole chain
                    Motion.ResetMotion();
                    foreach (ActionCharacterPart ActivePart in ListPart)
                    {
                        if (ActivePart.Motion != null)
                        {
                            ActivePart.Motion.ResetMotion();
                        }
                    }

                    break;

                case 138: // _SET_DEFAULT_MOS
                    DefaultMotionName = Machine.GetString(A);
                    break;

                case 140: // _SET_NEBA2: slows motions only under the slow ailment
                case 150: // _ESM_CREATE(name[, slot]): with a slot argument the effect takes one of Max's slots and gives its number
                    CreateScriptEffect(Machine, A, ArgumentCount);
                    break;

                case 151: // _ESM_SET_VECT1(slot, x, y, z): a negative slot is the last effect started
                    if (Monsters.Effects != null)
                    {
                        Monsters.Effects.SetWorkVector1(ActionCollisionPrimitive.PlayerCharacterId, Math.Max(-1, Machine.GetInteger(A)), GetScriptVector(Machine, A + 1));
                    }

                    break;

                case 152: // _ESM_SET_VECT2
                    if (Monsters.Effects != null)
                    {
                        Monsters.Effects.SetWorkVector2(ActionCollisionPrimitive.PlayerCharacterId, Math.Max(-1, Machine.GetInteger(A)), GetScriptVector(Machine, A + 1));
                    }

                    break;

                case 153: // _ESM_FINISH: the effect in that slot starts its program 300
                    if (Monsters.Effects != null && Machine.GetInteger(A) >= 0)
                    {
                        Monsters.Effects.SetProgram(ActionCollisionPrimitive.PlayerCharacterId, Machine.GetInteger(A), ActionEffect.ProgramFinish);
                    }

                    break;

                case 154: // _ESM_DELETE
                    if (Monsters.Effects != null && Machine.GetInteger(A) >= 0)
                    {
                        Monsters.Effects.DeleteSlot(ActionCollisionPrimitive.PlayerCharacterId, Machine.GetInteger(A));
                    }

                    break;

                case 155: // _ESM_SET_VALUE(slot, index, value): an integer, or a float kept as its bits
                    if (Monsters.Effects != null && ArgumentCount == 3)
                    {
                        SetScriptEffectValue(Machine, A);
                    }

                    break;

                default:
                    if (!ListUnknownFunction.Contains(Function))
                    {
                        ListUnknownFunction.Add(Function);
                    }

                    break;
            }
        }

        private static float GetTruth(bool Value)
        {
            if (Value)
            {
                return 1f;
            }

            return 0f;
        }

        private int GetEquippedItem(int Slot)
        {
            if (Slot == 0 && MainWeapon != null)
            {
                return 1;
            }

            if (Slot == 1 && SubWeapon != null)
            {
                return 1;
            }

            return 0;
        }

        private int GetShotType()
        {
            if (SubWeapon == null)
            {
                return -1;
            }

            return SubWeapon.ShotType;
        }

        private int GetActionCode()
        {
            if (MainWeapon == null)
            {
                return 0;
            }

            return MainWeapon.ActionCode;
        }

        /// <summary>
        /// _CHECK_FRONT_KEY: how much the stick points where the character faces (the cosine between them), 0 with the stick at rest.
        /// </summary>
        private float GetFrontKey()
        {
            Vector3 Stick = new Vector3(Input.MoveX, 0f, Input.MoveZ);
            if (Stick.LengthSquared() == 0f)
            {
                return 0f;
            }

            Stick.Normalize();
            Vector3 Front = FrontVector;
            Front.Normalize();
            return Vector3.Dot(Front, Stick);
        }

        /// <summary>
        /// _CHECK_BACK_KEY: 1 when locked on with the stick pulled toward the character's back (within 0.4 PI); both stick axes must move,
        /// as the game asks.
        /// </summary>
        private int GetBackKey()
        {
            if (!IsLockedOn)
            {
                return 0;
            }

            float Back = Facing - MathHelper.Pi;
            if (Back < -MathHelper.Pi)
            {
                Back += MathHelper.TwoPi;
            }

            if (Input.MoveX != 0f && Input.MoveZ != 0f && ActionEffect.CompareAngles(Back, (float)Math.Atan2(Input.MoveX, Input.MoveZ), BackKeyTolerance) == 0)
            {
                return 1;
            }

            return 0;
        }

        /// <summary>
        /// CActionChara::GetTargetDist: how far the target stands, -1 without one.
        /// </summary>
        private float GetTargetDistance()
        {
            ActionMonster Target = Monsters.GetMonster(TargetNumber);
            if (Target == null)
            {
                return -1f;
            }

            return Vector3.Distance(Position, Target.Position);
        }

        /// <summary>
        /// _SET_TRG_ANGLE(radius, divisor): turns toward the target's centre (unitRotation) when it is nearer than twice the radius plus its
        /// body's width.
        /// </summary>
        private void TurnToTarget(float Radius, float Divisor)
        {
            ActionMonster Target = Monsters.GetMonster(TargetNumber);
            if (Target == null || !(Target.TargetDistance < Radius + Radius + Target.BodyWidth))
            {
                return;
            }

            Vector3 TargetPosition = Target.GetTargetPosition() - Position;
            Facing = UnitRotation((float)Math.Atan2(TargetPosition.X, TargetPosition.Z), Divisor);
        }

        /// <summary>
        /// _SET_BLOW_MOVE(speed, decay, ticks [, degrees]): a push along the facing, turned by the degrees.
        /// </summary>
        private void CreateScriptEffect(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (Monsters.Effects == null)
            {
                return;
            }

            string EffectName = Machine.GetString(A);
            if (ArgumentCount == 1)
            {
                Monsters.Effects.Create(EffectName, Character, ActionCollisionPrimitive.PlayerCharacterId, false);
            }
            else if (ArgumentCount == 2)
            {
                ActionEffect NewEffect = Monsters.Effects.Create(EffectName, Character, ActionCollisionPrimitive.PlayerCharacterId, true);
                if (NewEffect != null)
                {
                    Machine.SetInteger(A + 1, NewEffect.Slot);
                }
            }
        }

        private void SetScriptEffectValue(MonsterScriptMachine Machine, int A)
        {
            int Slot = Machine.GetInteger(A);
            int Index = Machine.GetInteger(A + 1);
            MonsterScriptValue.ValueKinds Kind = Machine.GetKind(A + 2);
            if (Kind == MonsterScriptValue.ValueKinds.Integer)
            {
                Monsters.Effects.SetValue(ActionCollisionPrimitive.PlayerCharacterId, Slot, Index, Machine.GetInteger(A + 2));
            }
            else if (Kind == MonsterScriptValue.ValueKinds.Float)
            {
                Monsters.Effects.SetValue(ActionCollisionPrimitive.PlayerCharacterId, Slot, Index, BitConverter.SingleToInt32Bits(Machine.GetFloat(A + 2)));
            }
        }

        private static Vector3 GetScriptVector(MonsterScriptMachine Machine, int A)
        {
            return new Vector3(Machine.GetFloat(A), Machine.GetFloat(A + 1), Machine.GetFloat(A + 2));
        }

        private void SetBlowMove(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            AddSpeed = Machine.GetFloat(A);
            AddDecel = Machine.GetFloat(A + 1);
            AddTime = Machine.GetInteger(A + 2);
            float Yaw = 0f;
            if (ArgumentCount == 4)
            {
                Yaw = MathHelper.ToRadians(Machine.GetFloat(A + 3));
            }

            Yaw = WrapOnce(Yaw + Facing);
            AddVector = new Vector3((float)Math.Sin(Yaw), 0f, (float)Math.Cos(Yaw));
        }

        /// <summary>
        /// _SET_DMG2(frame A, frame B, hit, radius, power rate, motion, start ratio, end ratio): EntryDamage2 turns the ratios into the
        /// motion's frames; a motion the model does not have enters nothing.
        /// </summary>
        private void AddDamage(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ListDamage.Count >= DamageCount)
            {
                return;
            }

            string FrameA = Machine.GetString(A);
            string FrameB = Machine.GetString(A + 1);
            string HitName = Machine.GetString(A + 2);
            float Radius = 2f * Machine.GetFloat(A + 3);
            float PowerRate = Machine.GetFloat(A + 4);
            string MotionName = Machine.GetString(A + 5);
            string PartName = null;
            if (ArgumentCount == 9)
            {
                PartName = Machine.GetString(A + 8);
            }

            ActionMotion DamageMotion = GetChainMotion(PartName);
            if (DamageMotion == null)
            {
                return;
            }

            float StartFrame = DamageMotion.GetWaitToFrame(MotionName, Machine.GetFloat(A + 6));
            float EndFrame = DamageMotion.GetWaitToFrame(MotionName, Machine.GetFloat(A + 7));
            if (StartFrame == 0f && EndFrame == 0f)
            {
                return;
            }

            if (!HasObject(FrameA))
            {
                FrameA = null;
            }

            if (!HasObject(FrameB))
            {
                FrameB = null;
            }

            ActionDamage NewDamage = new ActionDamage(FrameA, FrameB, HitName, Radius, StartFrame, EndFrame);
            NewDamage.PowerRate = PowerRate;
            NewDamage.PartName = PartName;
            ListDamage.Add(NewDamage);
        }

        /// <summary>
        /// _SET_OBJ(number, frame): names a frame of the chain by number; a frame the chain does not have changes nothing.
        /// </summary>
        private void SetObject(int ObjectNumber, string FrameName)
        {
            if (ObjectNumber < 0 || ObjectNumber >= ObjectCount || !HasObject(FrameName))
            {
                return;
            }

            ArrayObjectName[ObjectNumber] = FrameName;
        }

        /// <summary>
        /// _SW_EFFECT(trail, motion, start, end, frame 0, frame 1, length, hold, fade): a cue for a trail the character has (Max has one).
        /// </summary>
        private void AddSwordCue(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            int SwordNumber = Machine.GetInteger(A);
            if (SwordNumber < 0 || SwordNumber >= SwordTrailCount || ListSwordCue.Count >= SwordCueCount)
            {
                return;
            }

            ActionSwordCue NewCue = new ActionSwordCue(SwordNumber, Machine.GetString(A + 1), Machine.GetFloat(A + 2), Machine.GetFloat(A + 3),
                Machine.GetString(A + 4), Machine.GetString(A + 5), Machine.GetInteger(A + 6), Machine.GetInteger(A + 7), Machine.GetInteger(A + 8));
            if (ArgumentCount == 10)
            {
                NewCue.PartName = Machine.GetString(A + 9);
            }

            ListSwordCue.Add(NewCue);
        }

        /// <summary>
        /// The motion a script function reads: the character's own with one argument, the named member's of the chain with two (the name in
        /// the second), or null when the chain has no such member with motions.
        /// </summary>
        private ActionMotion GetScriptMotion(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ArgumentCount == 2)
            {
                return GetChainMotion(Machine.GetString(A + 1));
            }

            return Motion;
        }

        /// <summary>
        /// _SET_MOS(motion [, speed [, flags [, chain part]]]): the next motion of the chain from the named part on (the whole chain without
        /// a name; each member without that motion keeps its own); a speed above 0 becomes the first member's step (which the motion's own
        /// step replaces again if the motion changes on this tick, as in the game).
        /// </summary>
        private void SetMotionFromScript(MonsterScriptMachine Machine, int A, int ArgumentCount)
        {
            if (ArgumentCount <= 0 || ArgumentCount > 4)
            {
                return;
            }

            float Speed = -1f;
            int Flags = 0;
            if (ArgumentCount >= 2)
            {
                Speed = Machine.GetFloat(A + 1);
            }

            if (ArgumentCount >= 3)
            {
                Flags = Machine.GetInteger(A + 2);
            }

            string PartName = null;
            if (ArgumentCount == 4)
            {
                PartName = Machine.GetString(A + 3);
            }

            ActionMotion FirstMotion = GetChainMotion(PartName);
            if (FirstMotion == null)
            {
                return;
            }

            SetChainMotion(Machine.GetString(A), Flags, PartName, true);
            if (Speed > 0f)
            {
                FirstMotion.StepRate = Speed;
            }
        }
    }
}
