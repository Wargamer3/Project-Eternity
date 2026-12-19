using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A shot a character fires during its attack (BattleActionPlay_Jinn, _Ruby, _Ozumond and the effects of the charged swings): at Key of
    /// its motion, or every RepeatTicks while the motion plays, it fires ShotCount shots from SourceFrame. A pellet is the game's plain
    /// shot (Xiao's stones, Osmond's bullets) at Speed; an effect is one of the character's shots, passed EffectMode as the game passes it
    /// to NowMainEffect->Set, at its own speed unless Speed is set; a flame is the bar of fire a flame gun keeps lit while held. The damage
    /// is the weapon's attack, or the mean of its attack and magic, times DamageMultiplier. A step of a gun kind only fires with a weapon of
    /// that kind; a held gun drains the gauge each tick.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class PlayerShotStep
    {
        public enum ShotKinds { Pellet, Effect, Flame }

        public enum DamageSources { Attack, AttackAndMagic }

        /// <summary>
        /// Which of the character's effects an effect shot fires: the first, the one of the weapon's best element (fire without one), or the
        /// weapon's own (Weapon.ShotIndex).
        /// </summary>
        public enum EffectChoices { First, Element, WeaponShot }

        /// <summary>
        /// EyeKey of a step that fires at Key from the eye camera too.
        /// </summary>
        public const float NoEyeKey = -1f;

        private int _Motion;
        private int _ChargeLevel;
        private Weapon.GunKinds _GunKind;
        private float _Key;
        private int _RepeatTicks;
        private ShotKinds _ShotKind;
        private int _EffectMode;
        private int _ShotCount;
        private float _Speed;
        private float _DamageMultiplier;
        private DamageSources _DamageSource;
        private string _SourceFrame;
        private float _GaugeDrain;
        private float _GaugeDrainPerSpeed;
        private int _HitInterval;
        private EffectChoices _EffectChoice;
        private int _AttackNumber;
        private bool _AttackNumberIsElement;
        private bool _Flinches;
        private bool _IsAimedAtLockOn;
        private bool _StartsInFlight;
        private int _PelletLifeTicks;
        private float _PelletHitRadius;
        private int _PelletHitTicks;
        private bool _PelletHitsMap;
        private bool _IsPelletSeen;
        private int _PelletCellFromWeaponIcon;
        private float _EyeSpeed;
        private bool _EyeStartsAtFeet;
        private float _EyeLift;
        private float _EyeKey;
        private float _Wear;
        private int _WearTicks;
        private int _StartTicks;
        private float _StartWear;
        private int _HoldTicks;
        private bool _NeedsFullGauge;
        private float _RefillRate;
        private float _ExhaustedRefillRate;
        private int _LoopSound;
        private int _LoopTicks;
        private float _RepeatJitter;
        private int _MapSparkTicks;
        private int _MapSparkCellTicks;
        private int _MapSparkV;
        private int _MapSparkTexels;
        private float _MapSparkSize;
        private List<PlayerSoundCue> _ListSound;

        public PlayerShotStep()
        {
            _Motion = 0;
            _ChargeLevel = 0;
            _GunKind = Weapon.GunKinds.None;
            _Key = 0f;
            _RepeatTicks = 0;
            _ShotKind = ShotKinds.Pellet;
            _EffectMode = 0;
            _ShotCount = 1;
            _Speed = 0f;
            _DamageMultiplier = 1f;
            _DamageSource = DamageSources.Attack;
            _SourceFrame = string.Empty;
            _GaugeDrain = 0f;
            _GaugeDrainPerSpeed = 0f;
            _HitInterval = 0;
            _EffectChoice = EffectChoices.First;
            _AttackNumber = 0;
            _AttackNumberIsElement = false;
            _Flinches = true;
            _IsAimedAtLockOn = false;
            _StartsInFlight = false;
            _PelletLifeTicks = 0;
            _PelletHitRadius = 0f;
            _PelletHitTicks = 0;
            _PelletHitsMap = false;
            _IsPelletSeen = false;
            _PelletCellFromWeaponIcon = 0;
            _EyeSpeed = 0f;
            _EyeStartsAtFeet = false;
            _EyeLift = 0f;
            _EyeKey = NoEyeKey;
            _Wear = 0f;
            _WearTicks = 0;
            _StartTicks = 0;
            _StartWear = 0f;
            _HoldTicks = 0;
            _NeedsFullGauge = false;
            _RefillRate = 0f;
            _ExhaustedRefillRate = 0f;
            _LoopSound = -1;
            _LoopTicks = 0;
            _RepeatJitter = -1f;
            _MapSparkTicks = 0;
            _MapSparkCellTicks = 0;
            _MapSparkV = 0;
            _MapSparkTexels = 0;
            _MapSparkSize = 0f;
            _ListSound = new List<PlayerSoundCue>();
        }

        public PlayerShotStep(BinaryReader BR)
        {
            _Motion = BR.ReadInt32();
            _ChargeLevel = BR.ReadInt32();
            _GunKind = (Weapon.GunKinds)BR.ReadByte();
            _Key = BR.ReadSingle();
            _RepeatTicks = BR.ReadInt32();
            _ShotKind = (ShotKinds)BR.ReadByte();
            _EffectMode = BR.ReadInt32();
            _ShotCount = BR.ReadInt32();
            _Speed = BR.ReadSingle();
            _DamageMultiplier = BR.ReadSingle();
            _DamageSource = (DamageSources)BR.ReadByte();
            _SourceFrame = BR.ReadString();
            _GaugeDrain = BR.ReadSingle();
            _GaugeDrainPerSpeed = BR.ReadSingle();
            _HitInterval = BR.ReadInt32();
            _EffectChoice = (EffectChoices)BR.ReadByte();
            _AttackNumber = BR.ReadInt32();
            _AttackNumberIsElement = BR.ReadBoolean();
            _Flinches = BR.ReadBoolean();
            _IsAimedAtLockOn = BR.ReadBoolean();
            _StartsInFlight = BR.ReadBoolean();
            _PelletLifeTicks = BR.ReadInt32();
            _PelletHitRadius = BR.ReadSingle();
            _PelletHitTicks = BR.ReadInt32();
            _PelletHitsMap = BR.ReadBoolean();
            _IsPelletSeen = BR.ReadBoolean();
            _PelletCellFromWeaponIcon = BR.ReadInt32();
            _EyeSpeed = BR.ReadSingle();
            _EyeStartsAtFeet = BR.ReadBoolean();
            _EyeLift = BR.ReadSingle();
            _EyeKey = BR.ReadSingle();
            _Wear = BR.ReadSingle();
            _WearTicks = BR.ReadInt32();
            _StartTicks = BR.ReadInt32();
            _StartWear = BR.ReadSingle();
            _HoldTicks = BR.ReadInt32();
            _NeedsFullGauge = BR.ReadBoolean();
            _RefillRate = BR.ReadSingle();
            _ExhaustedRefillRate = BR.ReadSingle();
            _LoopSound = BR.ReadInt32();
            _LoopTicks = BR.ReadInt32();
            _RepeatJitter = BR.ReadSingle();
            _MapSparkTicks = BR.ReadInt32();
            _MapSparkCellTicks = BR.ReadInt32();
            _MapSparkV = BR.ReadInt32();
            _MapSparkTexels = BR.ReadInt32();
            _MapSparkSize = BR.ReadSingle();

            _ListSound = new List<PlayerSoundCue>();
            int ListSoundCount = BR.ReadInt32();
            for (int S = 0; S < ListSoundCount; ++S)
            {
                _ListSound.Add(new PlayerSoundCue(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Motion);
            BW.Write(_ChargeLevel);
            BW.Write((byte)_GunKind);
            BW.Write(_Key);
            BW.Write(_RepeatTicks);
            BW.Write((byte)_ShotKind);
            BW.Write(_EffectMode);
            BW.Write(_ShotCount);
            BW.Write(_Speed);
            BW.Write(_DamageMultiplier);
            BW.Write((byte)_DamageSource);
            BW.Write(_SourceFrame);
            BW.Write(_GaugeDrain);
            BW.Write(_GaugeDrainPerSpeed);
            BW.Write(_HitInterval);
            BW.Write((byte)_EffectChoice);
            BW.Write(_AttackNumber);
            BW.Write(_AttackNumberIsElement);
            BW.Write(_Flinches);
            BW.Write(_IsAimedAtLockOn);
            BW.Write(_StartsInFlight);
            BW.Write(_PelletLifeTicks);
            BW.Write(_PelletHitRadius);
            BW.Write(_PelletHitTicks);
            BW.Write(_PelletHitsMap);
            BW.Write(_IsPelletSeen);
            BW.Write(_PelletCellFromWeaponIcon);
            BW.Write(_EyeSpeed);
            BW.Write(_EyeStartsAtFeet);
            BW.Write(_EyeLift);
            BW.Write(_EyeKey);
            BW.Write(_Wear);
            BW.Write(_WearTicks);
            BW.Write(_StartTicks);
            BW.Write(_StartWear);
            BW.Write(_HoldTicks);
            BW.Write(_NeedsFullGauge);
            BW.Write(_RefillRate);
            BW.Write(_ExhaustedRefillRate);
            BW.Write(_LoopSound);
            BW.Write(_LoopTicks);
            BW.Write(_RepeatJitter);
            BW.Write(_MapSparkTicks);
            BW.Write(_MapSparkCellTicks);
            BW.Write(_MapSparkV);
            BW.Write(_MapSparkTexels);
            BW.Write(_MapSparkSize);

            BW.Write(_ListSound.Count);
            foreach (PlayerSoundCue ActiveSound in _ListSound)
            {
                ActiveSound.Save(BW);
            }
        }

        /// <summary>
        /// True when a weapon of this kind of gun fires the shot: any weapon fires a shot that needs no gun.
        /// </summary>
        public bool FitsGun(Weapon.GunKinds WeaponGunKind)
        {
            return _GunKind == Weapon.GunKinds.None || _GunKind == WeaponGunKind;
        }

        /// <summary>
        /// The key frame the step fires at: EyeKey on the hand model's motion from the eye camera when it has one, Key otherwise.
        /// </summary>
        public float GetKey(bool IsFromHand)
        {
            if (IsFromHand && _EyeKey >= 0f)
            {
                return _EyeKey;
            }

            return _Key;
        }

        public override string ToString()
        {
            if (_RepeatTicks > 0)
            {
                return _ShotKind + " every " + _RepeatTicks + " ticks of motion " + _Motion;
            }

            return _ShotKind + " at key " + _Key + " of motion " + _Motion;
        }

        #region Properties

        [Category("Timing"),
        Description("Motion of the character's model the shot belongs to, by its KEY line."),
        DefaultValue(0)]
        public int Motion
        {
            get
            {
                return _Motion;
            }
            set
            {
                _Motion = value;
            }
        }

        [Category("Timing"),
        Description("0 for a shot of the plain attack; otherwise the charge level the button must be held to for this shot."),
        DefaultValue(0)]
        public int ChargeLevel
        {
            get
            {
                return _ChargeLevel;
            }
            set
            {
                _ChargeLevel = value;
            }
        }

        [Category("Timing"),
        Description("Kind of gun the weapon must be for the shot to fire. None fires with any weapon."),
        DefaultValue(Weapon.GunKinds.None)]
        public Weapon.GunKinds GunKind
        {
            get
            {
                return _GunKind;
            }
            set
            {
                _GunKind = value;
            }
        }

        [Category("Timing"),
        Description("Key frame at which the shot fires. Unused when the shot repeats."),
        DefaultValue(0f)]
        public float Key
        {
            get
            {
                return _Key;
            }
            set
            {
                _Key = value;
            }
        }

        [Category("Timing"),
        Description("Ticks between two shots while the motion plays, or 0 to fire once at Key."),
        DefaultValue(0)]
        public int RepeatTicks
        {
            get
            {
                return _RepeatTicks;
            }
            set
            {
                _RepeatTicks = value;
            }
        }

        [Category("Shot"),
        Description("A pellet is the game's plain shot, an effect one of the character's shots, a flame the bar of fire of a flame gun."),
        DefaultValue(ShotKinds.Pellet)]
        public ShotKinds ShotKind
        {
            get
            {
                return _ShotKind;
            }
            set
            {
                _ShotKind = value;
            }
        }

        [Category("Shot"),
        Description("Number the game passes to the effect when it fires it, which chooses how it moves."),
        DefaultValue(0)]
        public int EffectMode
        {
            get
            {
                return _EffectMode;
            }
            set
            {
                _EffectMode = value;
            }
        }

        [Category("Shot"),
        Description("Shots fired at once."),
        DefaultValue(1)]
        public int ShotCount
        {
            get
            {
                return _ShotCount;
            }
            set
            {
                _ShotCount = value;
            }
        }

        [Category("Shot"),
        Description("Distance the shot flies each tick. 0 keeps the speed of the effect."),
        DefaultValue(0f)]
        public float Speed
        {
            get
            {
                return _Speed;
            }
            set
            {
                _Speed = value;
            }
        }

        [Category("Damage"),
        Description("Multiplier of the shot's damage."),
        DefaultValue(1f)]
        public float DamageMultiplier
        {
            get
            {
                return _DamageMultiplier;
            }
            set
            {
                _DamageMultiplier = value;
            }
        }

        [Category("Damage"),
        Description("The weapon's attack, or the mean of its attack and magic."),
        DefaultValue(DamageSources.Attack)]
        public DamageSources DamageSource
        {
            get
            {
                return _DamageSource;
            }
            set
            {
                _DamageSource = value;
            }
        }

        [Category("Shot"),
        Description("Frame of the character or weapon model the shot leaves from, such as eff30 or dcol0."),
        DefaultValue("")]
        public string SourceFrame
        {
            get
            {
                return _SourceFrame;
            }
            set
            {
                _SourceFrame = value;
            }
        }

        [Category("Gauge"),
        Description("Gauge lost each tick the shot is held."),
        DefaultValue(0f)]
        public float GaugeDrain
        {
            get
            {
                return _GaugeDrain;
            }
            set
            {
                _GaugeDrain = value;
            }
        }

        [Category("Gauge"),
        Description("Gauge the weapon's speed takes off the drain, per point of speed."),
        DefaultValue(0f)]
        public float GaugeDrainPerSpeed
        {
            get
            {
                return _GaugeDrainPerSpeed;
            }
            set
            {
                _GaugeDrainPerSpeed = value;
            }
        }

        [Category("Damage"),
        Description("Ticks an effect waits after each hit before it can hit again (the game's SetWait), or 0 to hit every tick."),
        DefaultValue(0)]
        public int HitInterval
        {
            get
            {
                return _HitInterval;
            }
            set
            {
                _HitInterval = value;
            }
        }

        [Category("Effect"),
        Description("Which of the character's effects an effect shot fires: the first, the one of the weapon's best element (fire without "
            + "one), or the weapon's own shot."),
        DefaultValue(EffectChoices.First)]
        public EffectChoices EffectChoice
        {
            get
            {
                return _EffectChoice;
            }
            set
            {
                _EffectChoice = value;
            }
        }

        [DisplayName("Sounds"),
        Category("Sound"),
        Description("Sounds the shot plays, at the key frames of its motion.")]
        public List<PlayerSoundCue> ListSound
        {
            get
            {
                return _ListSound;
            }
            set
            {
                _ListSound = value;
            }
        }

        [Category("Hit"),
        Description("Attack number of the hit id the scripts read (character number x 10 + attack number)."),
        DefaultValue(0)]
        public int AttackNumber
        {
            get
            {
                return _AttackNumber;
            }
            set
            {
                _AttackNumber = value;
            }
        }

        [Category("Hit"),
        Description("The attack number is the weapon's best element instead (fire without one), as Ruby's magic and Osmond's guns."),
        DefaultValue(false)]
        public bool AttackNumberIsElement
        {
            get
            {
                return _AttackNumberIsElement;
            }
            set
            {
                _AttackNumberIsElement = value;
            }
        }

        [Category("Hit"),
        Description("Its hits make monsters flinch (run their hurt program). Xiao's stones and Osmond's bullets and flame do not."),
        DefaultValue(true)]
        public bool Flinches
        {
            get
            {
                return _Flinches;
            }
            set
            {
                _Flinches = value;
            }
        }

        [Category("Aim"),
        Description("Locked on, the shot flies at the monster's lock-on point; otherwise along the way the character faces. A flame never aims."),
        DefaultValue(false)]
        public bool IsAimedAtLockOn
        {
            get
            {
                return _IsAimedAtLockOn;
            }
            set
            {
                _IsAimedAtLockOn = value;
            }
        }

        [Category("Effect"),
        Description("An effect shot starts already flying, so it does not stop on a monster it starts in (Ruby's magic)."),
        DefaultValue(false)]
        public bool StartsInFlight
        {
            get
            {
                return _StartsInFlight;
            }
            set
            {
                _StartsInFlight = value;
            }
        }

        [Category("Pellet"),
        Description("Ticks a pellet flies before it vanishes."),
        DefaultValue(0)]
        public int PelletLifeTicks
        {
            get
            {
                return _PelletLifeTicks;
            }
            set
            {
                _PelletLifeTicks = value;
            }
        }

        [Category("Pellet"),
        Description("Radius of the hit a pellet records along its way."),
        DefaultValue(0f)]
        public float PelletHitRadius
        {
            get
            {
                return _PelletHitRadius;
            }
            set
            {
                _PelletHitRadius = value;
            }
        }

        [Category("Pellet"),
        Description("Ticks each hit a pellet records stays live."),
        DefaultValue(0)]
        public int PelletHitTicks
        {
            get
            {
                return _PelletHitTicks;
            }
            set
            {
                _PelletHitTicks = value;
            }
        }

        [Category("Pellet"),
        Description("The pellet stops on the map's walls and leaves its hit there too (Xiao's stones)."),
        DefaultValue(false)]
        public bool PelletHitsMap
        {
            get
            {
                return _PelletHitsMap;
            }
            set
            {
                _PelletHitsMap = value;
            }
        }

        [Category("Pellet"),
        Description("The pellet is drawn, as a cell of the stone sheet basefx01 (Osmond's bullets are never drawn)."),
        DefaultValue(false)]
        public bool IsPelletSeen
        {
            get
            {
                return _IsPelletSeen;
            }
            set
            {
                _IsPelletSeen = value;
            }
        }

        [Category("Pellet"),
        Description("The cell drawn is the weapon's icon index plus this (Xiao's stones: icon + 257 - 300)."),
        DefaultValue(0)]
        public int PelletCellFromWeaponIcon
        {
            get
            {
                return _PelletCellFromWeaponIcon;
            }
            set
            {
                _PelletCellFromWeaponIcon = value;
            }
        }

        [Category("Eye camera"),
        Description("Speed of the shot fired from the eye camera, 0 to keep Speed (Xiao's stone flies at 3.5)."),
        DefaultValue(0f)]
        public float EyeSpeed
        {
            get
            {
                return _EyeSpeed;
            }
            set
            {
                _EyeSpeed = value;
            }
        }

        [Category("Eye camera"),
        Description("From the eye camera, the shot leaves from the character's feet raised by EyeLift instead of SourceFrame (Osmond's guns)."),
        DefaultValue(false)]
        public bool EyeStartsAtFeet
        {
            get
            {
                return _EyeStartsAtFeet;
            }
            set
            {
                _EyeStartsAtFeet = value;
            }
        }

        [Category("Eye camera"),
        Description("Height above the feet the shot leaves from in the eye camera when EyeStartsAtFeet is set."),
        DefaultValue(0f)]
        public float EyeLift
        {
            get
            {
                return _EyeLift;
            }
            set
            {
                _EyeLift = value;
            }
        }

        [Category("Eye camera"),
        Description("Key frame at which the shot fires from the eye camera, on the motion of the character's hand model (Xiao's aimed stone leaves "
            + "at 21 of her hand's shot, against 251 of her body's); below 0 keeps Key."),
        DefaultValue(-1f)]
        public float EyeKey
        {
            get
            {
                return _EyeKey;
            }
            set
            {
                _EyeKey = value;
            }
        }

        [Category("Wear"),
        Description("Wear of the weapon each time the step fires (Xiao 1 a stone, Ruby 0.8, 1.2, 1.8, Ungaga 0.8 a spirit, Osmond 0.5 a bullet, 2 the "
            + "heavy shot); for a flame, every WearTicks it burns."),
        DefaultValue(0f)]
        public float Wear
        {
            get
            {
                return _Wear;
            }
            set
            {
                _Wear = value;
            }
        }

        [Category("Wear"),
        Description("For a flame, ticks between two wears and sounds (30)."),
        DefaultValue(0)]
        public int WearTicks
        {
            get
            {
                return _WearTicks;
            }
            set
            {
                _WearTicks = value;
            }
        }

        [Category("Gun"),
        Description("For a flame, ticks held before it lights (8)."),
        DefaultValue(0)]
        public int StartTicks
        {
            get
            {
                return _StartTicks;
            }
            set
            {
                _StartTicks = value;
            }
        }

        [Category("Wear"),
        Description("For a flame, wear of the weapon as it lights (1.5)."),
        DefaultValue(0f)]
        public float StartWear
        {
            get
            {
                return _StartWear;
            }
            set
            {
                _StartWear = value;
            }
        }

        [Category("Gun"),
        Description("For a gun step fired once, ticks held after which it fires anyway; it fires on letting go before (heavy gun 10); 0 to wait for the "
            + "release."),
        DefaultValue(0)]
        public int HoldTicks
        {
            get
            {
                return _HoldTicks;
            }
            set
            {
                _HoldTicks = value;
            }
        }

        [Category("Gun"),
        Description("A weapon of this step's gun starts the attack only with a full gauge, which empties (heavy gun)."),
        DefaultValue(false)]
        public bool NeedsFullGauge
        {
            get
            {
                return _NeedsFullGauge;
            }
            set
            {
                _NeedsFullGauge = value;
            }
        }

        [Category("Gun"),
        Description("While a weapon of this step's gun kind is equipped, the gauge refills at this rate instead of the character's (heavy gun 1.5, "
            + "machine gun and flame 0)."),
        DefaultValue(0f)]
        public float RefillRate
        {
            get
            {
                return _RefillRate;
            }
            set
            {
                _RefillRate = value;
            }
        }

        [Category("Gun"),
        Description("With a weapon of this step's gun kind, the refill rate once the gauge ran out, until it is full (0.5)."),
        DefaultValue(0f)]
        public float ExhaustedRefillRate
        {
            get
            {
                return _ExhaustedRefillRate;
            }
            set
            {
                _ExhaustedRefillRate = value;
            }
        }

        [Category("Sound"),
        Description("Sound asked for as a kept sound every tick the gun fires or the flame burns, -1 for none (Osmond: machine gun 400, flame 404)."),
        DefaultValue(-1)]
        public int LoopSound
        {
            get
            {
                return _LoopSound;
            }
            set
            {
                _LoopSound = value;
            }
        }

        [Category("Sound"),
        Description("Ticks the loop goes on after the last tick it was asked for (5)."),
        DefaultValue(0)]
        public int LoopTicks
        {
            get
            {
                return _LoopTicks;
            }
            set
            {
                _LoopTicks = value;
            }
        }

        [Category("Shot"),
        Description("Shots after the first of the step are drawn up to this far off on each axis, anew each draw, and play no sound (Ruby's twin shot, 2); -1 for none."),
        DefaultValue(-1f)]
        public float RepeatJitter
        {
            get
            {
                return _RepeatJitter;
            }
            set
            {
                _RepeatJitter = value;
            }
        }

        [Category("Spark"),
        Description("Ticks a spark lasts where a pellet of the step meets the map, 0 for none (Osmond's bullets: 17). A pellet meeting a monster leaves none."),
        DefaultValue(0)]
        public int MapSparkTicks
        {
            get
            {
                return _MapSparkTicks;
            }
            set
            {
                _MapSparkTicks = value;
            }
        }

        [Category("Spark"),
        Description("Ticks each cell of the spark shows, counted from its end: cell = ticks / this - ticks left / this (6)."),
        DefaultValue(0)]
        public int MapSparkCellTicks
        {
            get
            {
                return _MapSparkCellTicks;
            }
            set
            {
                _MapSparkCellTicks = value;
            }
        }

        [Category("Spark"),
        Description("Texel row of basefx00 the spark's cells lie along from its left edge (0x70 = 112)."),
        DefaultValue(0)]
        public int MapSparkV
        {
            get
            {
                return _MapSparkV;
            }
            set
            {
                _MapSparkV = value;
            }
        }

        [Category("Spark"),
        Description("Width and height of each cell of the spark in texels (16)."),
        DefaultValue(0)]
        public int MapSparkTexels
        {
            get
            {
                return _MapSparkTexels;
            }
            set
            {
                _MapSparkTexels = value;
            }
        }

        [Category("Spark"),
        Description("Size the spark is drawn at in the world (5)."),
        DefaultValue(0f)]
        public float MapSparkSize
        {
            get
            {
                return _MapSparkSize;
            }
            set
            {
                _MapSparkSize = value;
            }
        }

        #endregion
    }
}
