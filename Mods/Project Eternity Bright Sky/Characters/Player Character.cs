using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A character the player walks the dungeon with: its stats and body, the key frames of its model's motions, and its attack. The attack
    /// kind chooses how the attack plays; the rest of the file gives its numbers: the gauge it needs and spends, the hits of its swings, the
    /// charge the button held after the first swing builds, and the shots it fires.
    /// </summary>
    public class PlayerCharacter : IEffectOwner
    {
        /// <summary>
        /// Combo: swings follow one another while the gauge lasts (Toan, Ungaga). Smash: one swing that a held button charges (Goro).
        /// Slingshot: a throw held back while the button is (Xiao). Magic: a shot that a held button charges (Ruby). Gun: the equipped
        /// weapon's kind of gun fires (Osmond).
        /// </summary>
        public enum AttackKinds { Combo, Smash, Slingshot, Magic, Gun }

        /// <summary>
        /// Always: whenever the cooldown of the last swing is over. FullGauge: only with a full gauge, which empties. GaugeLeft: until the gauge
        /// runs out, then not before it is full again.
        /// </summary>
        public enum AttackStarts { Always, FullGauge, GaugeLeft }

        public const string ContentPath = "Content/Bright Sky/Characters/";
        public const string FileExtension = ".bsc";
        public const int NoMotion = -1;

        public readonly string RelativePath;

        private string _Name;
        private int _Number;
        private string _ModelPath;
        private string _StartingWeaponPath;
        private string _BrokenWeaponPath;
        private int _MaximumHP;
        private int _Defense;
        private float _MaximumWater;
        private float _Height;
        private float _LockOnReach;
        private string _Description;
        private int _VoiceSet;
        private string _FaceSheetPath;
        private int _FaceX;
        private int _FaceY;
        private float _BoxWeaponTurnX;
        private float _BoxWeaponTurnY;
        private float _BoxWeaponTurnZ;
        private float _BoxWeaponShift;
        private float _BoxWeaponScale;
        private bool _UsesRangeFactor;
        private bool _PlaysElementSounds;
        private bool _WearsWeaponOnHit;
        private bool _HalvesDefense;
        private int _IdleMotion;
        private int _RunMotion;
        private int _HurtMotion;
        private int _DownMotion;
        private int _DeathMotion;
        private int _LockedStanceMotion;
        private int _StrafeRightMotion;
        private int _StrafeLeftMotion;
        private int _StrafeFrontMotion;
        private int _StrafeBackMotion;
        private int _GuardRaiseMotion;
        private int _GuardHoldMotion;
        private int _GuardLowerMotion;
        private int _GuardWalkMotion;
        private int _ChargeWalkMotion;
        private int _JumpRiseMotion;
        private int _JumpHangMotion;
        private int _JumpFallMotion;
        private int _JumpLandMotion;
        private int _AimMotion;
        private int _ThrowMotion;
        private int _DrinkMotion;
        private int _AttackMotion;
        private int _AttackHoldMotion;
        private int _AttackReleaseMotion;
        private int _ChargeReleaseMotion;
        private int _ChargeHoldMotion;
        private int _ChargeEndMotion;
        private float _GuardRaiseKeyStart;
        private float _GuardRaiseKeyEnd;
        private float _GuardLowerKeyStart;
        private float _GuardLowerKeyEnd;
        private float _JumpKey;
        private float _DeathKeyStart;
        private float _KnockedOutSoundKey;
        private float _AttackEndKeys;
        private float _ChargeEndKeys;
        private float _ChargeFlashTicks;
        private int _ChargeFlashLead;
        private int _AttackStartSound;
        private int _ChargeHoldSound;
        private int _ChargeLoopSound;
        private int _ChargeLoopTicks;
        private string _ChargeOrbFrame;
        private PlayerShotStep.EffectChoices _ChargeOrbEffectChoice;
        private int _ChargeOrbLoopPhase;
        private int _MoveLoopSound;
        private int _MoveLoopInterval;
        private int _MoveLoopTicks;
        private int _MoveLoopVoiceCount;
        private float _RunSpeed;
        private bool _HasEyeCamera;
        private bool _AttacksFromEye;
        private float _EyeDrop;
        private int _CollisionMode;
        private bool _IsHovering;
        private string _SpinFrame;
        private float _SpinStep;
        private string _LookFrame;
        private string _HandModelName;
        private bool _IsHandSeen;
        private float _HandDrop;
        private string _HandWeaponFrame;
        private List<MonsterMotion> _ListHandMotion;
        private string _ShadowModelName;
        private float _ShadowDrop;
        private List<MonsterMotion> _ListMotion;
        private float _ThrowReleaseKey;
        private float _DrinkGulpKey;
        private AttackKinds _AttackKind;
        private AttackStarts _AttackStart;
        private float _GaugeRate;
        private List<int> _ListGaugeStopMotion;
        private float _NextHitGauge;
        private float _NextHitCost;
        private int _SwingCooldown;
        private List<PlayerHit> _ListComboHit;
        private int _ChargeMotion;
        private float _ChargeKey;
        private List<int> _ListChargeLevelTicks;
        private bool _LastChargeNeedsSkill;
        private float _ChargeRestartCost;
        private List<PlayerHit> _ListChargeHit;
        private List<PlayerShotStep> _ListShotStep;
        private List<MonsterShot> _ListShot;
        private List<PlayerFootStep> _ListFootStep;
        private List<PlayerDustKey> _ListDustKey;
        private string _ActionScriptPath;
        private string _StartingSubWeaponPath;
        private float _BodyWidth;
        private List<string> _ListMotionName;
        private List<ActionEntryObject> _ListEntryObject;
        private List<ActionHit> _ListHit;
        private string _SoundBank;
        private List<ActionSoundCue> _ListSoundCue;
        private List<MonsterEffect> _ListEffect;
        private string _MainWeaponFrame;
        private string _SubWeaponFrame;
        private string _PartName;
        private int _MoveType;
        private int _AttackType;
        private List<PlayerCharacterPart> _ListPart;
        private List<PlayerCharacterPart> _ListPartChoice;
        private float _MenuWeaponX;
        private float _MenuWeaponY;
        private float _MenuWeaponScale;
        private string _MenuFigurePath;
        private float _MenuFigureX;
        private float _MenuFigureY;
        private float _MenuFigureScale;
        private string _MenuShadowSheetPath;
        private int _MaximumHPLimit;
        private string _FavouriteFoodPath;

        public PlayerCharacter()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _SoundBank = string.Empty;
            _MainWeaponFrame = string.Empty;
            _SubWeaponFrame = string.Empty;
            _PartName = string.Empty;
            _MoveType = 0;
            _AttackType = 0;
            _Number = 0;
            _ModelPath = string.Empty;
            _StartingWeaponPath = string.Empty;
            _BrokenWeaponPath = string.Empty;
            _MaximumHP = 0;
            _Defense = 0;
            _MaximumWater = 0f;
            _Height = 0f;
            _LockOnReach = 1f;
            _Description = "";
            _VoiceSet = 0;
            _FaceSheetPath = "";
            _FaceX = 0;
            _FaceY = 0;
            _BoxWeaponTurnX = 0f;
            _BoxWeaponTurnY = 0f;
            _BoxWeaponTurnZ = 0f;
            _BoxWeaponShift = 0f;
            _BoxWeaponScale = 1f;
            _MenuWeaponX = 0f;
            _MenuWeaponY = 0f;
            _MenuWeaponScale = 1f;
            _MenuFigurePath = string.Empty;
            _MenuFigureX = 0f;
            _MenuFigureY = 0f;
            _MenuFigureScale = 1f;
            _MenuShadowSheetPath = string.Empty;
            _MaximumHPLimit = 0;
            _FavouriteFoodPath = string.Empty;
            _UsesRangeFactor = false;
            _PlaysElementSounds = false;
            _WearsWeaponOnHit = false;
            _HalvesDefense = false;
            _IdleMotion = 0;
            _RunMotion = 1;
            _HurtMotion = 4;
            _DownMotion = 6;
            _DeathMotion = 23;
            _LockedStanceMotion = 18;
            _StrafeRightMotion = 19;
            _StrafeLeftMotion = 20;
            _StrafeFrontMotion = 21;
            _StrafeBackMotion = 22;
            _GuardRaiseMotion = 8;
            _GuardHoldMotion = 9;
            _GuardLowerMotion = 10;
            _GuardWalkMotion = 33;
            _ChargeWalkMotion = 30;
            _JumpRiseMotion = 15;
            _JumpHangMotion = 16;
            _JumpFallMotion = 25;
            _JumpLandMotion = 17;
            _AimMotion = 26;
            _ThrowMotion = 27;
            _DrinkMotion = 28;
            _AttackMotion = 11;
            _AttackHoldMotion = 12;
            _AttackReleaseMotion = 13;
            _ChargeReleaseMotion = 16;
            _ChargeHoldMotion = 14;
            _ChargeEndMotion = 15;
            _GuardRaiseKeyStart = 210f;
            _GuardRaiseKeyEnd = 215f;
            _GuardLowerKeyStart = 224f;
            _GuardLowerKeyEnd = 230f;
            _JumpKey = 187f;
            _DeathKeyStart = 460f;
            _KnockedOutSoundKey = 462f;
            _AttackEndKeys = 1f;
            _ChargeEndKeys = 2f;
            _ChargeFlashTicks = 15f;
            _ChargeFlashLead = 2;
            _AttackStartSound = -1;
            _ChargeHoldSound = -1;
            _ChargeLoopSound = -1;
            _ChargeLoopTicks = 0;
            _ChargeOrbFrame = string.Empty;
            _ChargeOrbEffectChoice = PlayerShotStep.EffectChoices.First;
            _ChargeOrbLoopPhase = 1;
            _MoveLoopSound = -1;
            _MoveLoopInterval = 0;
            _MoveLoopTicks = 0;
            _MoveLoopVoiceCount = 0;
            _RunSpeed = 1.45f;
            _HasEyeCamera = true;
            _AttacksFromEye = false;
            _EyeDrop = 1.5f;
            _CollisionMode = DungeonCollision.PlayerMode;
            _IsHovering = false;
            _SpinFrame = string.Empty;
            _SpinStep = 0f;
            _LookFrame = string.Empty;
            _HandModelName = string.Empty;
            _IsHandSeen = false;
            _HandDrop = 0f;
            _HandWeaponFrame = string.Empty;
            _ShadowModelName = string.Empty;
            _ShadowDrop = 0f;
            _ActionScriptPath = string.Empty;
            _StartingSubWeaponPath = string.Empty;
            _BodyWidth = 0f;
            _ThrowReleaseKey = 0f;
            _DrinkGulpKey = 0f;
            _AttackKind = AttackKinds.Combo;
            _AttackStart = AttackStarts.Always;
            _GaugeRate = 1f;
            _NextHitGauge = 0f;
            _NextHitCost = 0f;
            _SwingCooldown = 0;
            _ChargeMotion = NoMotion;
            _ChargeKey = 0f;
            _LastChargeNeedsSkill = false;
            _ChargeRestartCost = 0f;
            CreateLists();
        }

        /// <summary>
        /// CharacterPath is relative to Content/Bright Sky/Characters, without the extension.
        /// </summary>
        public PlayerCharacter(string CharacterPath)
            : this(ContentPath, CharacterPath)
        {
        }

        /// <summary>
        /// CharacterPath is relative to CharacterFolder, without the extension: Content/Bright Sky/Characters/ for Dark Cloud's characters,
        /// Content/Bright Sky 2/Characters/ for Dark Cloud 2's.
        /// </summary>
        public PlayerCharacter(string CharacterFolder, string CharacterPath)
        {
            RelativePath = CharacterPath;

            FileStream FS = new FileStream(CharacterFolder + CharacterPath + FileExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            CreateLists();
            Load(BR);

            BR.Close();
            FS.Close();
        }

        public PlayerCharacter(BinaryReader BR)
        {
            RelativePath = string.Empty;
            CreateLists();
            Load(BR);
        }

        private void CreateLists()
        {
            _ListMotion = new List<MonsterMotion>();
            _ListHandMotion = new List<MonsterMotion>();
            _ListComboHit = new List<PlayerHit>();
            _ListChargeLevelTicks = new List<int>();
            _ListGaugeStopMotion = new List<int>();
            _ListChargeHit = new List<PlayerHit>();
            _ListShotStep = new List<PlayerShotStep>();
            _ListShot = new List<MonsterShot>();
            _ListFootStep = new List<PlayerFootStep>();
            _ListDustKey = new List<PlayerDustKey>();
            _ListMotionName = new List<string>();
            _ListEntryObject = new List<ActionEntryObject>();
            _ListHit = new List<ActionHit>();
            _ListSoundCue = new List<ActionSoundCue>();
            _ListEffect = new List<MonsterEffect>();
            _ListPart = new List<PlayerCharacterPart>();
            _ListPartChoice = new List<PlayerCharacterPart>();
        }

        private void Load(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Number = BR.ReadInt32();
            _ModelPath = BR.ReadString();
            _StartingWeaponPath = BR.ReadString();
            _BrokenWeaponPath = BR.ReadString();
            _MaximumHP = BR.ReadInt32();
            _Defense = BR.ReadInt32();
            _MaximumWater = BR.ReadSingle();
            _Height = BR.ReadSingle();
            _LockOnReach = BR.ReadSingle();
            _Description = BR.ReadString();
            _VoiceSet = BR.ReadInt32();
            _FaceSheetPath = BR.ReadString();
            _FaceX = BR.ReadInt32();
            _FaceY = BR.ReadInt32();
            _BoxWeaponTurnX = BR.ReadSingle();
            _BoxWeaponTurnY = BR.ReadSingle();
            _BoxWeaponTurnZ = BR.ReadSingle();
            _BoxWeaponShift = BR.ReadSingle();
            _BoxWeaponScale = BR.ReadSingle();
            _UsesRangeFactor = BR.ReadBoolean();
            _PlaysElementSounds = BR.ReadBoolean();
            _WearsWeaponOnHit = BR.ReadBoolean();
            _HalvesDefense = BR.ReadBoolean();
            _IdleMotion = BR.ReadInt32();
            _RunMotion = BR.ReadInt32();
            _HurtMotion = BR.ReadInt32();
            _DownMotion = BR.ReadInt32();
            _DeathMotion = BR.ReadInt32();
            _LockedStanceMotion = BR.ReadInt32();
            _StrafeRightMotion = BR.ReadInt32();
            _StrafeLeftMotion = BR.ReadInt32();
            _StrafeFrontMotion = BR.ReadInt32();
            _StrafeBackMotion = BR.ReadInt32();
            _GuardRaiseMotion = BR.ReadInt32();
            _GuardHoldMotion = BR.ReadInt32();
            _GuardLowerMotion = BR.ReadInt32();
            _GuardWalkMotion = BR.ReadInt32();
            _ChargeWalkMotion = BR.ReadInt32();
            _JumpRiseMotion = BR.ReadInt32();
            _JumpHangMotion = BR.ReadInt32();
            _JumpFallMotion = BR.ReadInt32();
            _JumpLandMotion = BR.ReadInt32();
            _AimMotion = BR.ReadInt32();
            _ThrowMotion = BR.ReadInt32();
            _DrinkMotion = BR.ReadInt32();
            _AttackMotion = BR.ReadInt32();
            _AttackHoldMotion = BR.ReadInt32();
            _AttackReleaseMotion = BR.ReadInt32();
            _ChargeReleaseMotion = BR.ReadInt32();
            _ChargeHoldMotion = BR.ReadInt32();
            _ChargeEndMotion = BR.ReadInt32();
            _GuardRaiseKeyStart = BR.ReadSingle();
            _GuardRaiseKeyEnd = BR.ReadSingle();
            _GuardLowerKeyStart = BR.ReadSingle();
            _GuardLowerKeyEnd = BR.ReadSingle();
            _JumpKey = BR.ReadSingle();
            _DeathKeyStart = BR.ReadSingle();
            _KnockedOutSoundKey = BR.ReadSingle();
            _AttackEndKeys = BR.ReadSingle();
            _ChargeEndKeys = BR.ReadSingle();
            _ChargeFlashTicks = BR.ReadSingle();
            _ChargeFlashLead = BR.ReadInt32();
            _AttackStartSound = BR.ReadInt32();
            _ChargeHoldSound = BR.ReadInt32();
            _ChargeLoopSound = BR.ReadInt32();
            _ChargeLoopTicks = BR.ReadInt32();
            _ChargeOrbFrame = BR.ReadString();
            _ChargeOrbEffectChoice = (PlayerShotStep.EffectChoices)BR.ReadByte();
            _ChargeOrbLoopPhase = BR.ReadInt32();
            _MoveLoopSound = BR.ReadInt32();
            _MoveLoopInterval = BR.ReadInt32();
            _MoveLoopTicks = BR.ReadInt32();
            _MoveLoopVoiceCount = BR.ReadInt32();
            _RunSpeed = BR.ReadSingle();
            _HasEyeCamera = BR.ReadBoolean();
            _AttacksFromEye = BR.ReadBoolean();
            _EyeDrop = BR.ReadSingle();
            _CollisionMode = BR.ReadInt32();
            _IsHovering = BR.ReadBoolean();
            _SpinFrame = BR.ReadString();
            _SpinStep = BR.ReadSingle();
            _LookFrame = BR.ReadString();
            _HandModelName = BR.ReadString();
            _IsHandSeen = BR.ReadBoolean();
            _HandDrop = BR.ReadSingle();
            _HandWeaponFrame = BR.ReadString();
            int ListHandMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListHandMotionCount; ++M)
            {
                _ListHandMotion.Add(new MonsterMotion(BR));
            }

            _ShadowModelName = BR.ReadString();
            _ShadowDrop = BR.ReadSingle();

            int ListMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionCount; ++M)
            {
                _ListMotion.Add(new MonsterMotion(BR));
            }

            _ThrowReleaseKey = BR.ReadSingle();
            _DrinkGulpKey = BR.ReadSingle();

            _AttackKind = (AttackKinds)BR.ReadByte();
            _AttackStart = (AttackStarts)BR.ReadByte();
            _GaugeRate = BR.ReadSingle();
            int ListGaugeStopMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListGaugeStopMotionCount; ++M)
            {
                _ListGaugeStopMotion.Add(BR.ReadInt32());
            }

            _NextHitGauge = BR.ReadSingle();
            _NextHitCost = BR.ReadSingle();
            _SwingCooldown = BR.ReadInt32();

            int ListComboHitCount = BR.ReadInt32();
            for (int H = 0; H < ListComboHitCount; ++H)
            {
                _ListComboHit.Add(new PlayerHit(BR));
            }

            _ChargeMotion = BR.ReadInt32();
            _ChargeKey = BR.ReadSingle();

            int ListChargeLevelTicksCount = BR.ReadInt32();
            for (int L = 0; L < ListChargeLevelTicksCount; ++L)
            {
                _ListChargeLevelTicks.Add(BR.ReadInt32());
            }

            _LastChargeNeedsSkill = BR.ReadBoolean();
            _ChargeRestartCost = BR.ReadSingle();

            int ListChargeHitCount = BR.ReadInt32();
            for (int H = 0; H < ListChargeHitCount; ++H)
            {
                _ListChargeHit.Add(new PlayerHit(BR));
            }

            int ListShotStepCount = BR.ReadInt32();
            for (int S = 0; S < ListShotStepCount; ++S)
            {
                _ListShotStep.Add(new PlayerShotStep(BR));
            }

            int ListShotCount = BR.ReadInt32();
            for (int S = 0; S < ListShotCount; ++S)
            {
                _ListShot.Add(new MonsterShot(BR));
            }

            int ListFootStepCount = BR.ReadInt32();
            for (int F = 0; F < ListFootStepCount; ++F)
            {
                _ListFootStep.Add(new PlayerFootStep(BR));
            }

            int ListDustKeyCount = BR.ReadInt32();
            for (int D = 0; D < ListDustKeyCount; ++D)
            {
                _ListDustKey.Add(new PlayerDustKey(BR));
            }

            _ActionScriptPath = BR.ReadString();
            _StartingSubWeaponPath = BR.ReadString();
            _BodyWidth = BR.ReadSingle();

            int ListMotionNameCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionNameCount; ++M)
            {
                _ListMotionName.Add(BR.ReadString());
            }

            int ListEntryObjectCount = BR.ReadInt32();
            for (int E = 0; E < ListEntryObjectCount; ++E)
            {
                _ListEntryObject.Add(new ActionEntryObject(BR));
            }

            int ListHitCount = BR.ReadInt32();
            for (int H = 0; H < ListHitCount; ++H)
            {
                _ListHit.Add(new ActionHit(BR));
            }

            _SoundBank = BR.ReadString();
            int ListSoundCueCount = BR.ReadInt32();
            for (int S = 0; S < ListSoundCueCount; ++S)
            {
                _ListSoundCue.Add(new ActionSoundCue(BR));
            }

            int ListEffectCount = BR.ReadInt32();
            for (int E = 0; E < ListEffectCount; ++E)
            {
                _ListEffect.Add(new MonsterEffect(BR));
            }

            _MainWeaponFrame = BR.ReadString();
            _SubWeaponFrame = BR.ReadString();
            _PartName = BR.ReadString();
            _MoveType = BR.ReadInt32();
            _AttackType = BR.ReadInt32();

            int ListPartCount = BR.ReadInt32();
            for (int P = 0; P < ListPartCount; ++P)
            {
                _ListPart.Add(new PlayerCharacterPart(BR));
            }

            int ListPartChoiceCount = BR.ReadInt32();
            for (int P = 0; P < ListPartChoiceCount; ++P)
            {
                _ListPartChoice.Add(new PlayerCharacterPart(BR));
            }

            _MenuWeaponX = BR.ReadSingle();
            _MenuWeaponY = BR.ReadSingle();
            _MenuWeaponScale = BR.ReadSingle();
            _MenuShadowSheetPath = BR.ReadString();
            _MaximumHPLimit = BR.ReadInt32();
            _FavouriteFoodPath = BR.ReadString();
            _MenuFigurePath = BR.ReadString();
            _MenuFigureX = BR.ReadSingle();
            _MenuFigureY = BR.ReadSingle();
            _MenuFigureScale = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Number);
            BW.Write(_ModelPath);
            BW.Write(_StartingWeaponPath);
            BW.Write(_BrokenWeaponPath);
            BW.Write(_MaximumHP);
            BW.Write(_Defense);
            BW.Write(_MaximumWater);
            BW.Write(_Height);
            BW.Write(_LockOnReach);
            BW.Write(_Description);
            BW.Write(_VoiceSet);
            BW.Write(_FaceSheetPath);
            BW.Write(_FaceX);
            BW.Write(_FaceY);
            BW.Write(_BoxWeaponTurnX);
            BW.Write(_BoxWeaponTurnY);
            BW.Write(_BoxWeaponTurnZ);
            BW.Write(_BoxWeaponShift);
            BW.Write(_BoxWeaponScale);
            BW.Write(_UsesRangeFactor);
            BW.Write(_PlaysElementSounds);
            BW.Write(_WearsWeaponOnHit);
            BW.Write(_HalvesDefense);
            BW.Write(_IdleMotion);
            BW.Write(_RunMotion);
            BW.Write(_HurtMotion);
            BW.Write(_DownMotion);
            BW.Write(_DeathMotion);
            BW.Write(_LockedStanceMotion);
            BW.Write(_StrafeRightMotion);
            BW.Write(_StrafeLeftMotion);
            BW.Write(_StrafeFrontMotion);
            BW.Write(_StrafeBackMotion);
            BW.Write(_GuardRaiseMotion);
            BW.Write(_GuardHoldMotion);
            BW.Write(_GuardLowerMotion);
            BW.Write(_GuardWalkMotion);
            BW.Write(_ChargeWalkMotion);
            BW.Write(_JumpRiseMotion);
            BW.Write(_JumpHangMotion);
            BW.Write(_JumpFallMotion);
            BW.Write(_JumpLandMotion);
            BW.Write(_AimMotion);
            BW.Write(_ThrowMotion);
            BW.Write(_DrinkMotion);
            BW.Write(_AttackMotion);
            BW.Write(_AttackHoldMotion);
            BW.Write(_AttackReleaseMotion);
            BW.Write(_ChargeReleaseMotion);
            BW.Write(_ChargeHoldMotion);
            BW.Write(_ChargeEndMotion);
            BW.Write(_GuardRaiseKeyStart);
            BW.Write(_GuardRaiseKeyEnd);
            BW.Write(_GuardLowerKeyStart);
            BW.Write(_GuardLowerKeyEnd);
            BW.Write(_JumpKey);
            BW.Write(_DeathKeyStart);
            BW.Write(_KnockedOutSoundKey);
            BW.Write(_AttackEndKeys);
            BW.Write(_ChargeEndKeys);
            BW.Write(_ChargeFlashTicks);
            BW.Write(_ChargeFlashLead);
            BW.Write(_AttackStartSound);
            BW.Write(_ChargeHoldSound);
            BW.Write(_ChargeLoopSound);
            BW.Write(_ChargeLoopTicks);
            BW.Write(_ChargeOrbFrame);
            BW.Write((byte)_ChargeOrbEffectChoice);
            BW.Write(_ChargeOrbLoopPhase);
            BW.Write(_MoveLoopSound);
            BW.Write(_MoveLoopInterval);
            BW.Write(_MoveLoopTicks);
            BW.Write(_MoveLoopVoiceCount);
            BW.Write(_RunSpeed);
            BW.Write(_HasEyeCamera);
            BW.Write(_AttacksFromEye);
            BW.Write(_EyeDrop);
            BW.Write(_CollisionMode);
            BW.Write(_IsHovering);
            BW.Write(_SpinFrame);
            BW.Write(_SpinStep);
            BW.Write(_LookFrame);
            BW.Write(_HandModelName);
            BW.Write(_IsHandSeen);
            BW.Write(_HandDrop);
            BW.Write(_HandWeaponFrame);
            BW.Write(_ListHandMotion.Count);
            foreach (MonsterMotion ActiveMotion in _ListHandMotion)
            {
                ActiveMotion.Save(BW);
            }

            BW.Write(_ShadowModelName);
            BW.Write(_ShadowDrop);

            BW.Write(_ListMotion.Count);
            foreach (MonsterMotion ActiveMotion in _ListMotion)
            {
                ActiveMotion.Save(BW);
            }

            BW.Write(_ThrowReleaseKey);
            BW.Write(_DrinkGulpKey);

            BW.Write((byte)_AttackKind);
            BW.Write((byte)_AttackStart);
            BW.Write(_GaugeRate);
            BW.Write(_ListGaugeStopMotion.Count);
            foreach (int GaugeStopMotion in _ListGaugeStopMotion)
            {
                BW.Write(GaugeStopMotion);
            }

            BW.Write(_NextHitGauge);
            BW.Write(_NextHitCost);
            BW.Write(_SwingCooldown);

            BW.Write(_ListComboHit.Count);
            foreach (PlayerHit ActiveHit in _ListComboHit)
            {
                ActiveHit.Save(BW);
            }

            BW.Write(_ChargeMotion);
            BW.Write(_ChargeKey);

            BW.Write(_ListChargeLevelTicks.Count);
            foreach (int ChargeLevelTicks in _ListChargeLevelTicks)
            {
                BW.Write(ChargeLevelTicks);
            }

            BW.Write(_LastChargeNeedsSkill);
            BW.Write(_ChargeRestartCost);

            BW.Write(_ListChargeHit.Count);
            foreach (PlayerHit ActiveHit in _ListChargeHit)
            {
                ActiveHit.Save(BW);
            }

            BW.Write(_ListShotStep.Count);
            foreach (PlayerShotStep ActiveStep in _ListShotStep)
            {
                ActiveStep.Save(BW);
            }

            BW.Write(_ListShot.Count);
            foreach (MonsterShot ActiveShot in _ListShot)
            {
                ActiveShot.Save(BW);
            }

            BW.Write(_ListFootStep.Count);
            foreach (PlayerFootStep ActiveStep in _ListFootStep)
            {
                ActiveStep.Save(BW);
            }

            BW.Write(_ListDustKey.Count);
            foreach (PlayerDustKey ActiveKey in _ListDustKey)
            {
                ActiveKey.Save(BW);
            }

            BW.Write(_ActionScriptPath);
            BW.Write(_StartingSubWeaponPath);
            BW.Write(_BodyWidth);

            BW.Write(_ListMotionName.Count);
            foreach (string ActiveMotionName in _ListMotionName)
            {
                BW.Write(ActiveMotionName);
            }

            BW.Write(_ListEntryObject.Count);
            foreach (ActionEntryObject ActiveEntryObject in _ListEntryObject)
            {
                ActiveEntryObject.Save(BW);
            }

            BW.Write(_ListHit.Count);
            foreach (ActionHit ActiveHit in _ListHit)
            {
                ActiveHit.Save(BW);
            }

            BW.Write(_SoundBank);
            BW.Write(_ListSoundCue.Count);
            foreach (ActionSoundCue ActiveCue in _ListSoundCue)
            {
                ActiveCue.Save(BW);
            }

            BW.Write(_ListEffect.Count);
            foreach (MonsterEffect ActiveEffect in _ListEffect)
            {
                ActiveEffect.Save(BW);
            }

            BW.Write(_MainWeaponFrame);
            BW.Write(_SubWeaponFrame);
            BW.Write(_PartName);
            BW.Write(_MoveType);
            BW.Write(_AttackType);

            BW.Write(_ListPart.Count);
            foreach (PlayerCharacterPart ActivePart in _ListPart)
            {
                ActivePart.Save(BW);
            }

            BW.Write(_ListPartChoice.Count);
            foreach (PlayerCharacterPart ActivePart in _ListPartChoice)
            {
                ActivePart.Save(BW);
            }

            BW.Write(_MenuWeaponX);
            BW.Write(_MenuWeaponY);
            BW.Write(_MenuWeaponScale);
            BW.Write(_MenuShadowSheetPath);
            BW.Write(_MaximumHPLimit);
            BW.Write(_FavouriteFoodPath);
            BW.Write(_MenuFigurePath);
            BW.Write(_MenuFigureX);
            BW.Write(_MenuFigureY);
            BW.Write(_MenuFigureScale);
        }

        /// <summary>
        /// The hit of that name, or null.
        /// </summary>
        public ActionHit GetHit(string HitName)
        {
            foreach (ActionHit ActiveHit in _ListHit)
            {
                if (ActiveHit.Name == HitName)
                {
                    return ActiveHit;
                }
            }

            return null;
        }

        /// <summary>
        /// The effect of that name (SearchBaseNo), or null.
        /// </summary>
        public MonsterEffect GetEffect(string EffectName)
        {
            foreach (MonsterEffect ActiveEffect in _ListEffect)
            {
                if (ActiveEffect.Name == EffectName)
                {
                    return ActiveEffect;
                }
            }

            return null;
        }

        /// <summary>
        /// The motion an action script names (CCharacter2::GetKeyListPtr: the first KEY line of that name), or NoMotion.
        /// </summary>
        public int GetMotionIndex(string MotionName)
        {
            for (int M = 0; M < _ListMotionName.Count && M < _ListMotion.Count; ++M)
            {
                if (_ListMotionName[M] == MotionName)
                {
                    return M;
                }
            }

            return NoMotion;
        }

        /// <summary>
        /// The model and the motions of another file of the same character, which keeps its own numbers.
        /// </summary>
        public void TakeMoves(PlayerCharacter Moves)
        {
            _ModelPath = Moves._ModelPath;
            _ListMotion = Moves._ListMotion;
            _ListMotionName = Moves._ListMotionName;
            _ListEntryObject = Moves._ListEntryObject;
            _ListSoundCue = Moves._ListSoundCue;
        }

        /// <summary>
        /// The key frames of a motion of the character's model, or null when its KEY lines do not reach it.
        /// </summary>
        public MonsterMotion GetMotion(int Motion)
        {
            if (Motion < 0 || Motion >= _ListMotion.Count)
            {
                return null;
            }

            return _ListMotion[Motion];
        }

        /// <summary>
        /// The key frames of a motion of the character's hand model, or null when its KEY lines do not reach it.
        /// </summary>
        public MonsterMotion GetHandMotion(int Motion)
        {
            if (Motion < 0 || Motion >= _ListHandMotion.Count)
            {
                return null;
            }

            return _ListHandMotion[Motion];
        }

        /// <summary>
        /// EnableWeaponElemNone: a weapon whose shot takes its element's shape can't strike without one. Those are the weapons of a character
        /// whose shots follow the element (Ruby) and the guns that are not machine guns (Osmond's flame and heavy guns), but for the Snail.
        /// </summary>
        public bool NeedsWeaponElement(Weapon CheckedWeapon)
        {
            if (WeaponRules.CanStrikeWithoutElement(CheckedWeapon))
            {
                return false;
            }

            if (CheckedWeapon.GunKind == Weapon.GunKinds.Heavy || CheckedWeapon.GunKind == Weapon.GunKinds.Flame)
            {
                return true;
            }

            foreach (PlayerShotStep ActiveStep in _ListShotStep)
            {
                if (ActiveStep.EffectChoice == PlayerShotStep.EffectChoices.Element && ActiveStep.FitsGun(CheckedWeapon.GunKind))
                {
                    return true;
                }
            }

            return false;
        }

        #region Properties

        [Category("General"),
        Description("Name the menus and messages give the character."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("General"),
        Description("Number the game knows the character by: the weapons it equips are its own (Weapon.Owner), monsters' body spheres keep a damage "
            + "rate for it, scripts read it as the character's id and its hits as number x 10 + attack. The party is in the order of the numbers; "
            + "the lowest starts. Dark Cloud: Toan 0, Xiao 1, Goro 2, Ruby 3, Ungaga 4, Osmond 5."),
        DefaultValue(0)]
        public int Number
        {
            get
            {
                return _Number;
            }
            set
            {
                _Number = value;
            }
        }

        [Category("General"),
        Description("Model of the character, relative to the game data, without the extension."),
        DefaultValue("")]
        public string ModelPath
        {
            get
            {
                return _ModelPath;
            }
            set
            {
                _ModelPath = value;
            }
        }

        [Category("General"),
        Description("Weapon the character starts with, relative to Content/Bright Sky/Weapons, without the extension."),
        DefaultValue("")]
        public string StartingWeaponPath
        {
            get
            {
                return _StartingWeaponPath;
            }
            set
            {
                _StartingWeaponPath = value;
            }
        }

        [Category("General"),
        Description("Weapon the character holds when its weapon breaks, relative to Content/Bright Sky/Weapons, without the extension."),
        DefaultValue("")]
        public string BrokenWeaponPath
        {
            get
            {
                return _BrokenWeaponPath;
            }
            set
            {
                _BrokenWeaponPath = value;
            }
        }

        [Category("Stats"),
        Description("HP the character starts with."),
        DefaultValue(0)]
        public int MaximumHP
        {
            get
            {
                return _MaximumHP;
            }
            set
            {
                _MaximumHP = value;
            }
        }

        [Category("Stats"),
        Description("Defense the character starts with."),
        DefaultValue(0)]
        public int Defense
        {
            get
            {
                return _Defense;
            }
            set
            {
                _Defense = value;
            }
        }

        [Category("Stats"),
        Description("Water the character starts with."),
        DefaultValue(0f)]
        public float MaximumWater
        {
            get
            {
                return _MaximumWater;
            }
            set
            {
                _MaximumWater = value;
            }
        }

        [Category("Body"),
        Description("Height a monster's hit must reach to touch the character."),
        DefaultValue(0f)]
        public float Height
        {
            get
            {
                return _Height;
            }
            set
            {
                _Height = value;
            }
        }

        [Category("Body"),
        Description("How far the character's lock-on reaches, as a rate of the usual reach."),
        DefaultValue(1f)]
        public float LockOnReach
        {
            get
            {
                return _LockOnReach;
            }
            set
            {
                _LockOnReach = value;
            }
        }

        [DisplayName("Motions"),
        Category("Motions"),
        Description("Key frames of each motion of the model, in the order of its KEY lines.")]
        public List<MonsterMotion> ListMotion
        {
            get
            {
                return _ListMotion;
            }
            set
            {
                _ListMotion = value;
            }
        }

        [Category("Motions"),
        Description("Key frame of the throwing motion at which the item leaves the hand."),
        DefaultValue(0f)]
        public float ThrowReleaseKey
        {
            get
            {
                return _ThrowReleaseKey;
            }
            set
            {
                _ThrowReleaseKey = value;
            }
        }

        [Category("Motions"),
        Description("Key frame of the drinking motion at which the character gulps. The chime follows 10 key frames later."),
        DefaultValue(0f)]
        public float DrinkGulpKey
        {
            get
            {
                return _DrinkGulpKey;
            }
            set
            {
                _DrinkGulpKey = value;
            }
        }

        [Category("Attack"),
        Description("How the attack plays."),
        DefaultValue(AttackKinds.Combo)]
        public AttackKinds AttackKind
        {
            get
            {
                return _AttackKind;
            }
            set
            {
                _AttackKind = value;
            }
        }

        [Category("Attack"),
        Description("When the attack button starts an attack."),
        DefaultValue(AttackStarts.Always)]
        public AttackStarts AttackStart
        {
            get
            {
                return _AttackStart;
            }
            set
            {
                _AttackStart = value;
            }
        }

        [Category("Gauge"),
        Description("Rate of the weapon's refill of the gauge."),
        DefaultValue(1f)]
        public float GaugeRate
        {
            get
            {
                return _GaugeRate;
            }
            set
            {
                _GaugeRate = value;
            }
        }

        [DisplayName("Gauge Stop Motions"),
        Category("Gauge"),
        Description("Motions whose key range stops the gauge: a tick the attack's key frame stands strictly inside one of them sets a flag, and "
            + "the next tick the gauge refills gives nothing and clears it (BtActStatus.swinging; Toan 37 to 40, Ungaga 37 to 39). "
            + "With any, the flag is cleared on each refill.")]
        public List<int> ListGaugeStopMotion
        {
            get
            {
                return _ListGaugeStopMotion;
            }
            set
            {
                _ListGaugeStopMotion = value;
            }
        }

        [Category("Combo"),
        Description("Gauge needed to queue the next hit of the combo."),
        DefaultValue(0f)]
        public float NextHitGauge
        {
            get
            {
                return _NextHitGauge;
            }
            set
            {
                _NextHitGauge = value;
            }
        }

        [Category("Combo"),
        Description("Gauge the next hit of the combo spends."),
        DefaultValue(0f)]
        public float NextHitCost
        {
            get
            {
                return _NextHitCost;
            }
            set
            {
                _NextHitCost = value;
            }
        }

        [Category("Combo"),
        Description("Ticks before a swing that ended alone can start again."),
        DefaultValue(0)]
        public int SwingCooldown
        {
            get
            {
                return _SwingCooldown;
            }
            set
            {
                _SwingCooldown = value;
            }
        }

        [DisplayName("Combo Hits"),
        Category("Combo"),
        Description("Hits of the swings, in the order the combo plays them.")]
        public List<PlayerHit> ListComboHit
        {
            get
            {
                return _ListComboHit;
            }
            set
            {
                _ListComboHit = value;
            }
        }

        [Category("Charge"),
        Description("Motion the character holds while it charges, or -1 when it does not charge."),
        DefaultValue(NoMotion)]
        public int ChargeMotion
        {
            get
            {
                return _ChargeMotion;
            }
            set
            {
                _ChargeMotion = value;
            }
        }

        [Category("Charge"),
        Description("Key frame of the first swing at which a held button starts the charge."),
        DefaultValue(0f)]
        public float ChargeKey
        {
            get
            {
                return _ChargeKey;
            }
            set
            {
                _ChargeKey = value;
            }
        }

        [DisplayName("Charge Level Ticks"),
        Category("Charge"),
        Description("Ticks of charge each charge level needs, counted from the start of the charge, from the first level.")]
        public List<int> ListChargeLevelTicks
        {
            get
            {
                return _ListChargeLevelTicks;
            }
            set
            {
                _ListChargeLevelTicks = value;
            }
        }

        [Category("Charge"),
        Description("The last charge level is only reached once the character has learned its skill."),
        DefaultValue(false)]
        public bool LastChargeNeedsSkill
        {
            get
            {
                return _LastChargeNeedsSkill;
            }
            set
            {
                _LastChargeNeedsSkill = value;
            }
        }

        [Category("Charge"),
        Description("Gauge spent when the button is let go before the first level and the swing starts again; 0 ends the attack."),
        DefaultValue(0f)]
        public float ChargeRestartCost
        {
            get
            {
                return _ChargeRestartCost;
            }
            set
            {
                _ChargeRestartCost = value;
            }
        }

        [DisplayName("Charge Hits"),
        Category("Charge"),
        Description("Hits a charge lets loose, each at its charge level.")]
        public List<PlayerHit> ListChargeHit
        {
            get
            {
                return _ListChargeHit;
            }
            set
            {
                _ListChargeHit = value;
            }
        }

        [DisplayName("Shot Steps"),
        Category("Shots"),
        Description("Shots the attack fires.")]
        public List<PlayerShotStep> ListShotStep
        {
            get
            {
                return _ListShotStep;
            }
            set
            {
                _ListShotStep = value;
            }
        }

        [DisplayName("Shots"),
        Category("Shots"),
        Description("Effects the character fires. A magic attack fires the one of the weapon's element, a gun the weapon's shot.")]
        public List<MonsterShot> ListShot
        {
            get
            {
                return _ListShot;
            }
            set
            {
                _ListShot = value;
            }
        }

        [Category("General"),
        Description("What the help window of the Allies page says of the character, after its quoted name."),
        DefaultValue("")]
        public string Description
        {
            get
            {
                return _Description;
            }
            set
            {
                _Description = value;
            }
        }

        [Category("General"),
        Description("Folder voiceN of Content/Bright Sky/Sounds its voice (sounds 400 to 499) plays from while it is the current character."),
        DefaultValue(0)]
        public int VoiceSet
        {
            get
            {
                return _VoiceSet;
            }
            set
            {
                _VoiceSet = value;
            }
        }

        [Category("Menu"),
        Description("Sheet of Content/Bright Sky/Interface, without the extension, holding the face the Allies page shows."),
        DefaultValue("")]
        public string FaceSheetPath
        {
            get
            {
                return _FaceSheetPath;
            }
            set
            {
                _FaceSheetPath = value;
            }
        }

        [Category("Menu"),
        Description("Left of the face in its sheet; the face is a cell of 106 x 106."),
        DefaultValue(0)]
        public int FaceX
        {
            get
            {
                return _FaceX;
            }
            set
            {
                _FaceX = value;
            }
        }

        [Category("Menu"),
        Description("Top of the face in its sheet."),
        DefaultValue(0)]
        public int FaceY
        {
            get
            {
                return _FaceY;
            }
            set
            {
                _FaceY = value;
            }
        }

        [Category("Weapon box"),
        Description("How its weapons rise from a treasure box: turn about X in degrees, before the turns about Y and Z."),
        DefaultValue(0f)]
        public float BoxWeaponTurnX
        {
            get
            {
                return _BoxWeaponTurnX;
            }
            set
            {
                _BoxWeaponTurnX = value;
            }
        }

        [Category("Weapon box"),
        Description("Turn of its weapons rising from a box about Y in degrees, after X."),
        DefaultValue(0f)]
        public float BoxWeaponTurnY
        {
            get
            {
                return _BoxWeaponTurnY;
            }
            set
            {
                _BoxWeaponTurnY = value;
            }
        }

        [Category("Weapon box"),
        Description("Turn of its weapons rising from a box about Z in degrees, after Y."),
        DefaultValue(0f)]
        public float BoxWeaponTurnZ
        {
            get
            {
                return _BoxWeaponTurnZ;
            }
            set
            {
                _BoxWeaponTurnZ = value;
            }
        }

        [Category("Weapon box"),
        Description("Shift of its weapons rising from a box along their own X, after the turns."),
        DefaultValue(0f)]
        public float BoxWeaponShift
        {
            get
            {
                return _BoxWeaponShift;
            }
            set
            {
                _BoxWeaponShift = value;
            }
        }

        [Category("Weapon box"),
        Description("Size of its weapons rising from a box."),
        DefaultValue(1f)]
        public float BoxWeaponScale
        {
            get
            {
                return _BoxWeaponScale;
            }
            set
            {
                _BoxWeaponScale = value;
            }
        }

        [Category("Item page"),
        Description("The 3D figure of the character on the item page (c0Nmodel.pak), its path in the models' folder without its extension, empty for none."),
        DefaultValue("")]
        public string MenuFigurePath
        {
            get
            {
                return _MenuFigurePath;
            }
            set
            {
                _MenuFigurePath = value;
            }
        }

        [Category("Item page"),
        Description("How far to the right of the screen's middle the figure stands on the item page (MenuCharaMDSBuild2)."),
        DefaultValue(0f)]
        public float MenuFigureX
        {
            get
            {
                return _MenuFigureX;
            }
            set
            {
                _MenuFigureX = value;
            }
        }

        [Category("Item page"),
        Description("How far above the screen's middle the figure's feet are on the item page (MenuCharaMDSBuild2)."),
        DefaultValue(0f)]
        public float MenuFigureY
        {
            get
            {
                return _MenuFigureY;
            }
            set
            {
                _MenuFigureY = value;
            }
        }

        [Category("Item page"),
        Description("Size of the figure on the item page (MenuCharaMDSBuild2)."),
        DefaultValue(1f)]
        public float MenuFigureScale
        {
            get
            {
                return _MenuFigureScale;
            }
            set
            {
                _MenuFigureScale = value;
            }
        }

        [Category("Weapon page"),
        Description("How far to the right of its place a weapon of the character stands on the weapon page (MenuWepPolyOffset)."),
        DefaultValue(0f)]
        public float MenuWeaponX
        {
            get
            {
                return _MenuWeaponX;
            }
            set
            {
                _MenuWeaponX = value;
            }
        }

        [Category("Weapon page"),
        Description("How far above its place a weapon of the character stands on the weapon page (MenuWepPolyOffset)."),
        DefaultValue(0f)]
        public float MenuWeaponY
        {
            get
            {
                return _MenuWeaponY;
            }
            set
            {
                _MenuWeaponY = value;
            }
        }

        [Category("Weapon page"),
        Description("Size of the character's weapons on the weapon page (MenuWepPolyOffset)."),
        DefaultValue(1f)]
        public float MenuWeaponScale
        {
            get
            {
                return _MenuWeaponScale;
            }
            set
            {
                _MenuWeaponScale = value;
            }
        }

        [Category("Weapon page"),
        Description("The sheet of the character's outline behind the weapon it holds on the weapon page (kagetoan to kageozu), empty for none."),
        DefaultValue("")]
        public string MenuShadowSheetPath
        {
            get
            {
                return _MenuShadowSheetPath;
            }
            set
            {
                _MenuShadowSheetPath = value;
            }
        }

        [Category("Stats"),
        Description("Maximum HP the items that raise it for good, such as Fruit of Eden, stop at."),
        DefaultValue(0)]
        public int MaximumHPLimit
        {
            get
            {
                return _MaximumHPLimit;
            }
            set
            {
                _MaximumHPLimit = value;
            }
        }

        [Category("Stats"),
        Description("Favourite food that raises this character's defense and no one else's, as a path in Content/Bright Sky/Items. Empty for none."),
        DefaultValue("")]
        public string FavouriteFoodPath
        {
            get
            {
                return _FavouriteFoodPath;
            }
            set
            {
                _FavouriteFoodPath = value;
            }
        }

        [Category("Damage"),
        Description("Its hits count their distance from the character's feet: x1.5 up to 20, less from 50 down to half (Xiao, Ruby, Osmond)."),
        DefaultValue(false)]
        public bool UsesRangeFactor
        {
            get
            {
                return _UsesRangeFactor;
            }
            set
            {
                _UsesRangeFactor = value;
            }
        }

        [Category("Damage"),
        Description("A hit with an element plays the element's sound (Toan, Goro, Ungaga)."),
        DefaultValue(false)]
        public bool PlaysElementSounds
        {
            get
            {
                return _PlaysElementSounds;
            }
            set
            {
                _PlaysElementSounds = value;
            }
        }

        [Category("Damage"),
        Description("Each hit wears the weapon, its shots' too (Toan, Goro, Ungaga); otherwise the attack wears it when it fires."),
        DefaultValue(false)]
        public bool WearsWeaponOnHit
        {
            get
            {
                return _WearsWeaponOnHit;
            }
            set
            {
                _WearsWeaponOnHit = value;
            }
        }

        [Category("Damage"),
        Description("Its hits count half of the monster's defense (Ruby's magic)."),
        DefaultValue(false)]
        public bool HalvesDefense
        {
            get
            {
                return _HalvesDefense;
            }
            set
            {
                _HalvesDefense = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character standing."),
        DefaultValue(0)]
        public int IdleMotion
        {
            get
            {
                return _IdleMotion;
            }
            set
            {
                _IdleMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character running."),
        DefaultValue(1)]
        public int RunMotion
        {
            get
            {
                return _RunMotion;
            }
            set
            {
                _RunMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of a hit that makes it flinch."),
        DefaultValue(4)]
        public int HurtMotion
        {
            get
            {
                return _HurtMotion;
            }
            set
            {
                _HurtMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of a blow that knocks it down."),
        DefaultValue(6)]
        public int DownMotion
        {
            get
            {
                return _DownMotion;
            }
            set
            {
                _DownMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character falling with no HP left."),
        DefaultValue(23)]
        public int DeathMotion
        {
            get
            {
                return _DeathMotion;
            }
            set
            {
                _DeathMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character standing locked on."),
        DefaultValue(18)]
        public int LockedStanceMotion
        {
            get
            {
                return _LockedStanceMotion;
            }
            set
            {
                _LockedStanceMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character walking right locked on."),
        DefaultValue(19)]
        public int StrafeRightMotion
        {
            get
            {
                return _StrafeRightMotion;
            }
            set
            {
                _StrafeRightMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character walking left locked on."),
        DefaultValue(20)]
        public int StrafeLeftMotion
        {
            get
            {
                return _StrafeLeftMotion;
            }
            set
            {
                _StrafeLeftMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character walking toward the monster locked on."),
        DefaultValue(21)]
        public int StrafeFrontMotion
        {
            get
            {
                return _StrafeFrontMotion;
            }
            set
            {
                _StrafeFrontMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character walking away from the monster locked on."),
        DefaultValue(22)]
        public int StrafeBackMotion
        {
            get
            {
                return _StrafeBackMotion;
            }
            set
            {
                _StrafeBackMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the guard raised."),
        DefaultValue(8)]
        public int GuardRaiseMotion
        {
            get
            {
                return _GuardRaiseMotion;
            }
            set
            {
                _GuardRaiseMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the guard held."),
        DefaultValue(9)]
        public int GuardHoldMotion
        {
            get
            {
                return _GuardHoldMotion;
            }
            set
            {
                _GuardHoldMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the guard lowered."),
        DefaultValue(10)]
        public int GuardLowerMotion
        {
            get
            {
                return _GuardLowerMotion;
            }
            set
            {
                _GuardLowerMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character walking while it guards."),
        DefaultValue(33)]
        public int GuardWalkMotion
        {
            get
            {
                return _GuardWalkMotion;
            }
            set
            {
                _GuardWalkMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character walking while it charges."),
        DefaultValue(30)]
        public int ChargeWalkMotion
        {
            get
            {
                return _ChargeWalkMotion;
            }
            set
            {
                _ChargeWalkMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the leap of the jumping cut."),
        DefaultValue(15)]
        public int JumpRiseMotion
        {
            get
            {
                return _JumpRiseMotion;
            }
            set
            {
                _JumpRiseMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the jumping cut hanging at the top."),
        DefaultValue(16)]
        public int JumpHangMotion
        {
            get
            {
                return _JumpHangMotion;
            }
            set
            {
                _JumpHangMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the jumping cut falling after its hit."),
        DefaultValue(25)]
        public int JumpFallMotion
        {
            get
            {
                return _JumpFallMotion;
            }
            set
            {
                _JumpFallMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the jumping cut landing."),
        DefaultValue(17)]
        public int JumpLandMotion
        {
            get
            {
                return _JumpLandMotion;
            }
            set
            {
                _JumpLandMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character aiming a throw."),
        DefaultValue(26)]
        public int AimMotion
        {
            get
            {
                return _AimMotion;
            }
            set
            {
                _AimMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character throwing an item."),
        DefaultValue(27)]
        public int ThrowMotion
        {
            get
            {
                return _ThrowMotion;
            }
            set
            {
                _ThrowMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of the character drinking."),
        DefaultValue(28)]
        public int DrinkMotion
        {
            get
            {
                return _DrinkMotion;
            }
            set
            {
                _DrinkMotion = value;
            }
        }

        [Category("Motions"),
        Description("First motion of a slingshot, magic or gun attack (the gun plays it while it fires)."),
        DefaultValue(11)]
        public int AttackMotion
        {
            get
            {
                return _AttackMotion;
            }
            set
            {
                _AttackMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of a slingshot held drawn."),
        DefaultValue(12)]
        public int AttackHoldMotion
        {
            get
            {
                return _AttackHoldMotion;
            }
            set
            {
                _AttackHoldMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of a slingshot letting go."),
        DefaultValue(13)]
        public int AttackReleaseMotion
        {
            get
            {
                return _AttackReleaseMotion;
            }
            set
            {
                _AttackReleaseMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of a magic charge let loose."),
        DefaultValue(16)]
        public int ChargeReleaseMotion
        {
            get
            {
                return _ChargeReleaseMotion;
            }
            set
            {
                _ChargeReleaseMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of a held charge that needs no level (Ungaga's), once its charging motion played."),
        DefaultValue(14)]
        public int ChargeHoldMotion
        {
            get
            {
                return _ChargeHoldMotion;
            }
            set
            {
                _ChargeHoldMotion = value;
            }
        }

        [Category("Motions"),
        Description("Motion of a held charge that needs no level let go."),
        DefaultValue(15)]
        public int ChargeEndMotion
        {
            get
            {
                return _ChargeEndMotion;
            }
            set
            {
                _ChargeEndMotion = value;
            }
        }

        [Category("Motion keys"),
        Description("First key of the guard raised."),
        DefaultValue(210f)]
        public float GuardRaiseKeyStart
        {
            get
            {
                return _GuardRaiseKeyStart;
            }
            set
            {
                _GuardRaiseKeyStart = value;
            }
        }

        [Category("Motion keys"),
        Description("Last key of the guard raised; the guard holds one key before it."),
        DefaultValue(215f)]
        public float GuardRaiseKeyEnd
        {
            get
            {
                return _GuardRaiseKeyEnd;
            }
            set
            {
                _GuardRaiseKeyEnd = value;
            }
        }

        [Category("Motion keys"),
        Description("First key of the guard lowered."),
        DefaultValue(224f)]
        public float GuardLowerKeyStart
        {
            get
            {
                return _GuardLowerKeyStart;
            }
            set
            {
                _GuardLowerKeyStart = value;
            }
        }

        [Category("Motion keys"),
        Description("Last key of the guard lowered; the character is free 1.5 keys before it."),
        DefaultValue(230f)]
        public float GuardLowerKeyEnd
        {
            get
            {
                return _GuardLowerKeyEnd;
            }
            set
            {
                _GuardLowerKeyEnd = value;
            }
        }

        [Category("Motion keys"),
        Description("Key of the leap where the jumping cut leaves the ground."),
        DefaultValue(187f)]
        public float JumpKey
        {
            get
            {
                return _JumpKey;
            }
            set
            {
                _JumpKey = value;
            }
        }

        [Category("Motion keys"),
        Description("First key of the fall with no HP left."),
        DefaultValue(460f)]
        public float DeathKeyStart
        {
            get
            {
                return _DeathKeyStart;
            }
            set
            {
                _DeathKeyStart = value;
            }
        }

        [Category("Motion keys"),
        Description("Key of that fall where the knocked out voice plays."),
        DefaultValue(462f)]
        public float KnockedOutSoundKey
        {
            get
            {
                return _KnockedOutSoundKey;
            }
            set
            {
                _KnockedOutSoundKey = value;
            }
        }

        [Category("Attack"),
        Description("Keys before the end of a slingshot's or magic's motion where the next phase starts or the character is free (Xiao 2, Ruby 1)."),
        DefaultValue(1f)]
        public float AttackEndKeys
        {
            get
            {
                return _AttackEndKeys;
            }
            set
            {
                _AttackEndKeys = value;
            }
        }

        [Category("Attack"),
        Description("Keys before the end of a held charge's motions (charging, letting go) where the next one starts (Ungaga 2)."),
        DefaultValue(2f)]
        public float ChargeEndKeys
        {
            get
            {
                return _ChargeEndKeys;
            }
            set
            {
                _ChargeEndKeys = value;
            }
        }

        [Category("Attack"),
        Description("Ticks of the blue flash of a charge level reached."),
        DefaultValue(15f)]
        public float ChargeFlashTicks
        {
            get
            {
                return _ChargeFlashTicks;
            }
            set
            {
                _ChargeFlashTicks = value;
            }
        }

        [Category("Attack"),
        Description("For a magic charge, ticks before the full charge when the flash starts."),
        DefaultValue(2)]
        public int ChargeFlashLead
        {
            get
            {
                return _ChargeFlashLead;
            }
            set
            {
                _ChargeFlashLead = value;
            }
        }

        [Category("Attack"),
        Description("Sound the attack plays as it starts, -1 for none (Xiao 400, Osmond 420)."),
        DefaultValue(-1)]
        public int AttackStartSound
        {
            get
            {
                return _AttackStartSound;
            }
            set
            {
                _AttackStartSound = value;
            }
        }

        [Category("Attack"),
        Description("Sound a held charge that needs no level plays as it starts holding, -1 for none (Ungaga 422)."),
        DefaultValue(-1)]
        public int ChargeHoldSound
        {
            get
            {
                return _ChargeHoldSound;
            }
            set
            {
                _ChargeHoldSound = value;
            }
        }

        [Category("Attack"),
        Description("Sound asked for as a kept sound every tick a charge holds, -1 for none (Ruby 403)."),
        DefaultValue(-1)]
        public int ChargeLoopSound
        {
            get
            {
                return _ChargeLoopSound;
            }
            set
            {
                _ChargeLoopSound = value;
            }
        }

        [Category("Attack"),
        Description("Ticks the charge's loop goes on after the last tick it was asked for (5)."),
        DefaultValue(0)]
        public int ChargeLoopTicks
        {
            get
            {
                return _ChargeLoopTicks;
            }
            set
            {
                _ChargeLoopTicks = value;
            }
        }

        [Category("Attack"),
        Description("Frame a charge holds a shot effect on, looping without moving or hitting until the charge's shot leaves or the charge ends; empty for none (Ruby: item)."),
        DefaultValue("")]
        public string ChargeOrbFrame
        {
            get
            {
                return _ChargeOrbFrame;
            }
            set
            {
                _ChargeOrbFrame = value;
            }
        }

        [Category("Attack"),
        Description("Which of the character's shot effects the charge holds: the first, the weapon's element (Ruby) or the weapon's shot."),
        DefaultValue(PlayerShotStep.EffectChoices.First)]
        public PlayerShotStep.EffectChoices ChargeOrbEffectChoice
        {
            get
            {
                return _ChargeOrbEffectChoice;
            }
            set
            {
                _ChargeOrbEffectChoice = value;
            }
        }

        [Category("Attack"),
        Description("Phase whose motion the held effect loops once it reaches it (CSHOT_EFFECT::SetLoop, 1)."),
        DefaultValue(1)]
        public int ChargeOrbLoopPhase
        {
            get
            {
                return _ChargeOrbLoopPhase;
            }
            set
            {
                _ChargeOrbLoopPhase = value;
            }
        }

        [Category("Sound"),
        Description("Sound asked for as a kept sound every few ticks while the character is played, each time on the next voice, -1 for none (Osmond's 460 in place of footsteps)."),
        DefaultValue(-1)]
        public int MoveLoopSound
        {
            get
            {
                return _MoveLoopSound;
            }
            set
            {
                _MoveLoopSound = value;
            }
        }

        [Category("Sound"),
        Description("Ticks between two requests of the moving loop (5)."),
        DefaultValue(0)]
        public int MoveLoopInterval
        {
            get
            {
                return _MoveLoopInterval;
            }
            set
            {
                _MoveLoopInterval = value;
            }
        }

        [Category("Sound"),
        Description("Ticks each request of the moving loop goes on (5)."),
        DefaultValue(0)]
        public int MoveLoopTicks
        {
            get
            {
                return _MoveLoopTicks;
            }
            set
            {
                _MoveLoopTicks = value;
            }
        }

        [Category("Sound"),
        Description("Voices the moving loop takes in turn (10)."),
        DefaultValue(0)]
        public int MoveLoopVoiceCount
        {
            get
            {
                return _MoveLoopVoiceCount;
            }
            set
            {
                _MoveLoopVoiceCount = value;
            }
        }

        [Category("Body"),
        Description("Distance the character runs in a tick with the stick pushed fully."),
        DefaultValue(1.45f)]
        public float RunSpeed
        {
            get
            {
                return _RunSpeed;
            }
            set
            {
                _RunSpeed = value;
            }
        }

        [Category("Eye camera"),
        Description("The character can look through its own eyes."),
        DefaultValue(true)]
        public bool HasEyeCamera
        {
            get
            {
                return _HasEyeCamera;
            }
            set
            {
                _HasEyeCamera = value;
            }
        }

        [Category("Eye camera"),
        Description("The character attacks along the view from the eye camera (hand_ok: Xiao, Ruby, Osmond); otherwise it only looks."),
        DefaultValue(false)]
        public bool AttacksFromEye
        {
            get
            {
                return _AttacksFromEye;
            }
            set
            {
                _AttacksFromEye = value;
            }
        }

        [Category("Eye camera"),
        Description("Distance of the eye below the top of the character's height."),
        DefaultValue(1.5f)]
        public float EyeDrop
        {
            get
            {
                return _EyeDrop;
            }
            set
            {
                _EyeDrop = value;
            }
        }

        [Category("Eye camera"),
        Description("The model of the character's arm in its pack (the MODEL line of hand_up.cfg: Xiao's c04bhand.mds, Ruby's c05arm.mds), which "
            + "plays the body's motion number by its own keys in the eye camera; the character's timing and its shot frames come from it there. "
            + "Empty for none."),
        DefaultValue("")]
        public string HandModelName
        {
            get
            {
                return _HandModelName;
            }
            set
            {
                _HandModelName = value;
            }
        }

        [Category("Eye camera"),
        Description("The hand model is drawn in the eye camera (CharaHand.Draw: Xiao's only; Ruby's arm only times her magic and places it)."),
        DefaultValue(false)]
        public bool IsHandSeen
        {
            get
            {
                return _IsHandSeen;
            }
            set
            {
                _IsHandSeen = value;
            }
        }

        [Category("Eye camera"),
        Description("Distance of the hand model below the top of the character's height (3): it stands there, turned by the view's pitch and yaw."),
        DefaultValue(0f)]
        public float HandDrop
        {
            get
            {
                return _HandDrop;
            }
            set
            {
                _HandDrop = value;
            }
        }

        [Category("Eye camera"),
        Description("Frame of the hand model holding the weapon in the eye camera (EquipWeaponFrame held out: Xiao's \"pati1\"); empty leaves "
            + "the weapon on the body."),
        DefaultValue("")]
        public string HandWeaponFrame
        {
            get
            {
                return _HandWeaponFrame;
            }
            set
            {
                _HandWeaponFrame = value;
            }
        }

        [DisplayName("Hand motions"),
        Category("Eye camera"),
        Description("Key frames of each motion of the hand model, in the order of the KEY lines of hand_up.cfg.")]
        public List<MonsterMotion> ListHandMotion
        {
            get
            {
                return _ListHandMotion;
            }
            set
            {
                _ListHandMotion = value;
            }
        }

        [Category("Shadow"),
        Description("The model in the character's pack its shadow is cast from (the SHADOW_MODEL line of base.cfg: Toan's c01s.mds, Xiao's "
            + "c04s.mds); it plays the body's motion. Empty for no shadow."),
        DefaultValue("")]
        public string ShadowModelName
        {
            get
            {
                return _ShadowModelName;
            }
            set
            {
                _ShadowModelName = value;
            }
        }

        [Category("Shadow"),
        Description("How far below the character's feet the plane its shadow volume drops to lies (CCharacter::DrawShadow: 12.8)."),
        DefaultValue(0f)]
        public float ShadowDrop
        {
            get
            {
                return _ShadowDrop;
            }
            set
            {
                _ShadowDrop = value;
            }
        }

        [Category("Body"),
        Description("The collision mode the character moves with: a map triangle whose ignore mask has a bit of it lets the character through (1, Osmond 8)."),
        DefaultValue(1)]
        public int CollisionMode
        {
            get
            {
                return _CollisionMode;
            }
            set
            {
                _CollisionMode = value;
            }
        }

        [Category("Body"),
        Description("Hovers (Osmond): over ground of kind 10, above a drop, OK only warns of a fall and the Allies page refuses a change."),
        DefaultValue(false)]
        public bool IsHovering
        {
            get
            {
                return _IsHovering;
            }
            set
            {
                _IsHovering = value;
            }
        }

        [Category("Body"),
        Description("A frame that keeps turning about its Y axis on top of the motions (the propeller atop Osmond's antenna, \"tukene1\"); empty for none."),
        DefaultValue("")]
        public string SpinFrame
        {
            get
            {
                return _SpinFrame;
            }
            set
            {
                _SpinFrame = value;
            }
        }

        [Category("Body"),
        Description("Radians the spinning frame turns a tick (Osmond 0.357); the angle goes back by a full turn once it reaches pi."),
        DefaultValue(0f)]
        public float SpinStep
        {
            get
            {
                return _SpinStep;
            }
            set
            {
                _SpinStep = value;
            }
        }

        [Category("Body"),
        Description("A frame that leans toward the locked-on monster outside the eye view (Xiao's upper body, \"jnt2_1\"): LookAt with FRAME_CONSTRAINT_X "
            + "tilts its X axis, by 45 degrees at most, until it stands across the way to the target; empty for none."),
        DefaultValue("")]
        public string LookFrame
        {
            get
            {
                return _LookFrame;
            }
            set
            {
                _LookFrame = value;
            }
        }

        [DisplayName("Foot steps"),
        Category("Body"),
        Description("Key frames of the model where a foot touches the ground (FOOT and EVENT lines of its base.cfg), in any motion.")]
        public List<PlayerFootStep> ListFootStep
        {
            get
            {
                return _ListFootStep;
            }
            set
            {
                _ListFootStep = value;
            }
        }

        [DisplayName("Dust keys"),
        Category("Body"),
        Description("Key frames of the model during which dust rises at the character's feet (movechara's CRunFx): its run steps and its falls.")]
        public List<PlayerDustKey> ListDustKey
        {
            get
            {
                return _ListDustKey;
            }
            set
            {
                _ListDustKey = value;
            }
        }

        [Category("Action script"),
        Description("The game's action script (.stb) the character runs, relative to Content/Bright Sky 2/Data, such as Max's mainchr/c01.stb. "
            + "Its programs 100 (init) and 200 (main) drive the character's moves, attacks, guard and gun as in Dark Cloud 2. "
            + "Empty for a character that follows Bright Sky's own rules."),
        DefaultValue("")]
        public string ActionScriptPath
        {
            get
            {
                return _ActionScriptPath;
            }
            set
            {
                _ActionScriptPath = value;
            }
        }

        [Category("Action script"),
        Description("Weapon the character starts with in the second hand (Dark Cloud 2's gun or Monica's armband), relative to the game's "
            + "Weapons folder, without the extension. Empty for none."),
        DefaultValue("")]
        public string StartingSubWeaponPath
        {
            get
            {
                return _StartingSubWeaponPath;
            }
            set
            {
                _StartingSubWeaponPath = value;
            }
        }

        [Category("Action script"),
        Description("Width of the body (second value of BODY_SIZE): an action character moves against walls with a radius of 4 + 2 x width "
            + "(CActionChara::RunScript's MoveCheck)."),
        DefaultValue(0f)]
        public float BodyWidth
        {
            get
            {
                return _BodyWidth;
            }
            set
            {
                _BodyWidth = value;
            }
        }

        [Editor("System.Windows.Forms.Design.StringCollectionEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing"),
        DesignerSerializationVisibility(DesignerSerializationVisibility.Content),
        DisplayName("Motion names"),
        Category("Action script"),
        Description("Name of each motion, in the order of Motions (the KEY lines' names): action scripts start motions by these names.")]
        public List<string> ListMotionName
        {
            get
            {
                return _ListMotionName;
            }
            set
            {
                _ListMotionName = value;
            }
        }

        [DisplayName("Entry objects"),
        Category("Action script"),
        Description("Frames of the model named by OBJECT_NAME2 lines: where lock-on aims and the spheres attacks hit (group 2).")]
        public List<ActionEntryObject> ListEntryObject
        {
            get
            {
                return _ListEntryObject;
            }
            set
            {
                _ListEntryObject = value;
            }
        }

        [DisplayName("Hits"),
        Category("Action script"),
        Description("The attacks the action script names (_SET_DMG2) and the gun's shot, as Damage_Param_Table gives them.")]
        public List<ActionHit> ListHit
        {
            get
            {
                return _ListHit;
            }
            set
            {
                _ListHit = value;
            }
        }

        [DisplayName("Sound bank"),
        Category("Action script"),
        Description("Dark Cloud 2's sound bank of the character (snd2/chara/CH_nnn.snd, which the second weapon picks for Max), whose sounds are WAV files in Sounds/<bank>. Empty for none."),
        DefaultValue("")]
        public string SoundBank
        {
            get
            {
                return _SoundBank;
            }
            set
            {
                _SoundBank = value;
            }
        }

        [DisplayName("Sound cues"),
        Category("Action script"),
        Description("The sounds the character's motions play at their key frames (SE and SELP lines of its pack's info.cfg).")]
        public List<ActionSoundCue> ListSoundCue
        {
            get
            {
                return _ListSoundCue;
            }
            set
            {
                _ListSoundCue = value;
            }
        }

        [DisplayName("Effects"),
        Category("Action script"),
        Description("The effects the action script and the game start for the character by name (_ESM_CREATE, the gun's flash, the guard), from the effect table (eff_spt_base_def).")]
        public List<MonsterEffect> ListEffect
        {
            get
            {
                return _ListEffect;
            }
            set
            {
                _ListEffect = value;
            }
        }

        [DisplayName("Main weapon frame"),
        Category("Action script"),
        Description("The frame of the body the main weapon hangs from (SetupMainUnit: Max's wrench from \"ef00\", Monica's sword from \"sword_hand\"). Empty for none."),
        DefaultValue("")]
        public string MainWeaponFrame
        {
            get
            {
                return _MainWeaponFrame;
            }
            set
            {
                _MainWeaponFrame = value;
            }
        }

        [DisplayName("Second weapon frame"),
        Category("Action script"),
        Description("The frame of the body the second weapon hangs from (SetupMainUnit: Max's gun from \"gun_hand\", Monica's armlet from \"wr\"). Empty for none."),
        DefaultValue("")]
        public string SubWeaponFrame
        {
            get
            {
                return _SubWeaponFrame;
            }
            set
            {
                _SubWeaponFrame = value;
            }
        }

        [DisplayName("Part name"),
        Category("Parts"),
        Description("The character's own name in its chain of parts, as action scripts name it (SetupMints: \"body\"; SetupRobo: the ridepod's legs, \"leg\")."),
        DefaultValue("")]
        public string PartName
        {
            get
            {
                return _PartName;
            }
            set
            {
                _PartName = value;
            }
        }

        [DisplayName("Move type"),
        Category("Parts"),
        Description("ACTION_MOVE_TYPE, what _GET_MOVE_TYPE reads and how _RUN_ROBO_MOVE moves: 0 on foot, 1 or 4 ridepod legs, 2 or 5 treads, 3 wheels, 6 or 7 flight (the legs' RB_PARTS type)."),
        DefaultValue(0)]
        public int MoveType
        {
            get
            {
                return _MoveType;
            }
            set
            {
                _MoveType = value;
            }
        }

        [DisplayName("Attack type"),
        Category("Parts"),
        Description("What _GET_ATTK_TYPE reads: the ridepod arm's RB_PARTS attack type (0 punches, 10 cannon, 20 sword, 30 machine gun, 40, 50, 60 hammer, 70 missiles, 80 drill, 90). 0 for the others."),
        DefaultValue(0)]
        public int AttackType
        {
            get
            {
                return _AttackType;
            }
            set
            {
                _AttackType = value;
            }
        }

        [DisplayName("Parts"),
        Category("Parts"),
        Description("The models hung from the character's frames in the order of its chain (SetupRobo: arm, body, mints, bpack, cap). Empty for a character of one model.")]
        public List<PlayerCharacterPart> ListPart
        {
            get
            {
                return _ListPart;
            }
            set
            {
                _ListPart = value;
            }
        }

        [DisplayName("Part choices"),
        Category("Parts"),
        Description("The models the player can fit in place of parts of the chain, found by the model of the piece fitted (the ridepod's legs "
            + "and arms, with their motions; the Max inside, by its body number in Offset). Empty for a character of one model.")]
        public List<PlayerCharacterPart> ListPartChoice
        {
            get
            {
                return _ListPartChoice;
            }
            set
            {
                _ListPartChoice = value;
            }
        }

        #endregion
    }
}
