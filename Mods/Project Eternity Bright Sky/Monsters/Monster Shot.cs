using System.IO;
using System.Collections.Generic;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A projectile a monster's script fires with _SET_SHOT (the monster's first shot) or _SET_SHOT2 (its second), as the game's BT_SHOT_EFFECT
    /// describes it. A shot passes through four phases, each with its own motion of the shot's model, speed and hit radius:
    /// it starts, flies, hits, or runs out of time.
    /// </summary>
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public class MonsterShot
    {
        public const int PhaseCount = 4;
        public const int StartPhase = 0;
        public const int FlightPhase = 1;
        public const int ImpactPhase = 2;
        public const int ExpiredPhase = 3;
        public const int NoMotion = -1;
        public const int NoSound = -1;

        private int _EffectNumber;
        private string _ModelPath;
        private bool _IsStationary;
        private bool _FacesFlight;
        private float[] _ArraySpeed;
        private float[] _ArrayRadius;
        private int[] _ArrayMotion;
        private int[] _ArraySound;
        private int _FlightTicks;
        private int _Damage;
        private int _HitFlags;
        private int _HitKind;
        private int _Target;
        private bool _ExplodesAtEnd;
        private float _BlastScale;
        private int _BlastDamage;
        private List<MonsterMotion> _ListMotion;

        public bool CanHitPlayer
        {
            get
            {
                return (_Target & 1) != 0;
            }
        }

        public MonsterShot()
        {
            _EffectNumber = 0;
            _ModelPath = string.Empty;
            _IsStationary = false;
            _FacesFlight = false;
            _ArraySpeed = new float[PhaseCount];
            _ArrayRadius = new float[PhaseCount];
            _ArrayMotion = new int[PhaseCount];
            _ArraySound = new int[PhaseCount];

            for (int P = 0; P < PhaseCount; ++P)
            {
                _ArrayMotion[P] = NoMotion;
                _ArraySound[P] = NoSound;
            }

            _FlightTicks = 0;
            _Damage = 0;
            _HitFlags = 0;
            _HitKind = 2;
            _Target = 1;
            _ExplodesAtEnd = false;
            _BlastScale = 0f;
            _BlastDamage = 0;
            _ListMotion = new List<MonsterMotion>();
        }

        public MonsterShot(BinaryReader BR)
        {
            _ArraySpeed = new float[PhaseCount];
            _ArrayRadius = new float[PhaseCount];
            _ArrayMotion = new int[PhaseCount];
            _ArraySound = new int[PhaseCount];
            _ListMotion = new List<MonsterMotion>();

            _EffectNumber = BR.ReadInt32();
            _ModelPath = BR.ReadString();
            _IsStationary = BR.ReadBoolean();
            _FacesFlight = BR.ReadBoolean();

            for (int P = 0; P < PhaseCount; ++P)
            {
                _ArraySpeed[P] = BR.ReadSingle();
                _ArrayRadius[P] = BR.ReadSingle();
                _ArrayMotion[P] = BR.ReadInt32();
                _ArraySound[P] = BR.ReadInt32();
            }

            _FlightTicks = BR.ReadInt32();
            _Damage = BR.ReadInt32();
            _HitFlags = BR.ReadInt32();
            _HitKind = BR.ReadInt32();
            _Target = BR.ReadInt32();
            _ExplodesAtEnd = BR.ReadBoolean();
            _BlastScale = BR.ReadSingle();
            _BlastDamage = BR.ReadInt32();

            int ListMotionCount = BR.ReadInt32();
            for (int M = 0; M < ListMotionCount; ++M)
            {
                _ListMotion.Add(new MonsterMotion(BR));
            }
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_EffectNumber);
            BW.Write(_ModelPath);
            BW.Write(_IsStationary);
            BW.Write(_FacesFlight);

            for (int P = 0; P < PhaseCount; ++P)
            {
                BW.Write(_ArraySpeed[P]);
                BW.Write(_ArrayRadius[P]);
                BW.Write(_ArrayMotion[P]);
                BW.Write(_ArraySound[P]);
            }

            BW.Write(_FlightTicks);
            BW.Write(_Damage);
            BW.Write(_HitFlags);
            BW.Write(_HitKind);
            BW.Write(_Target);
            BW.Write(_ExplodesAtEnd);
            BW.Write(_BlastScale);
            BW.Write(_BlastDamage);

            BW.Write(_ListMotion.Count);
            foreach (MonsterMotion ActiveMotion in _ListMotion)
            {
                ActiveMotion.Save(BW);
            }
        }

        /// <summary>
        /// The motion of the shot's model a phase plays, or null when the phase has none.
        /// </summary>
        public MonsterMotion GetPhaseMotion(int Phase)
        {
            int Motion = _ArrayMotion[Phase];
            if (Motion < 0 || Motion >= _ListMotion.Count)
            {
                return null;
            }

            return _ListMotion[Motion];
        }

        public override string ToString()
        {
            return _ModelPath;
        }

        #region Properties

        [Category("Shot"),
        Description("Number of the effect in the game's table. Monsters firing the same effect share its shots, two at a time."),
        DefaultValue(0)]
        public int EffectNumber
        {
            get
            {
                return _EffectNumber;
            }
            set
            {
                _EffectNumber = value;
            }
        }

        [Category("Shot"),
        Description("Character pack of the shot's model, relative to the game data, without the extension, such as dun/effect/gas_h."),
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

        [Category("Shot"),
        Description("A stationary shot stays where it starts instead of flying toward its target."),
        DefaultValue(false)]
        public bool IsStationary
        {
            get
            {
                return _IsStationary;
            }
            set
            {
                _IsStationary = value;
            }
        }

        [Category("Shot"),
        Description("The shot's model turns to face the way it flies."),
        DefaultValue(false)]
        public bool FacesFlight
        {
            get
            {
                return _FacesFlight;
            }
            set
            {
                _FacesFlight = value;
            }
        }

        [DisplayName("Speeds"),
        Category("Phases"),
        Description("Distance the shot moves each tick while starting, flying, hitting and after its flight ran out.")]
        public float[] ArraySpeed
        {
            get
            {
                return _ArraySpeed;
            }
            set
            {
                _ArraySpeed = value;
            }
        }

        [DisplayName("Radii"),
        Category("Phases"),
        Description("Radius of the shot's hit in each phase. A phase with no radius does not hurt.")]
        public float[] ArrayRadius
        {
            get
            {
                return _ArrayRadius;
            }
            set
            {
                _ArrayRadius = value;
            }
        }

        [DisplayName("Phase motions"),
        Category("Phases"),
        Description("Motion of the shot's model each phase plays, or -1. A shot without a starting motion starts flying; a shot without the next motion ends.")]
        public int[] ArrayMotion
        {
            get
            {
                return _ArrayMotion;
            }
            set
            {
                _ArrayMotion = value;
            }
        }

        [DisplayName("Phase sounds"),
        Category("Phases"),
        Description("Sound the shot plays when it moves to each phase, or -1: only the impact and the last phase play theirs, when they have a motion "
            + "(Ruby's forms: 101 to 105 on impact).")]
        public int[] ArraySound
        {
            get
            {
                return _ArraySound;
            }
            set
            {
                _ArraySound = value;
            }
        }

        [Category("Phases"),
        Description("Ticks the shot flies before it runs out and moves to its last phase."),
        DefaultValue(0)]
        public int FlightTicks
        {
            get
            {
                return _FlightTicks;
            }
            set
            {
                _FlightTicks = value;
            }
        }

        [Category("Hit"),
        Description("Damage of each hit, before the player's defense. A script can give its own damage when it fires."),
        DefaultValue(0)]
        public int Damage
        {
            get
            {
                return _Damage;
            }
            set
            {
                _Damage = value;
            }
        }

        [Category("Hit"),
        Description("What the hit does besides damage, as the game's hit flags: 0x200 poisons, 0x400 curses, 0x800 goos, 0x100 freezes."),
        DefaultValue(0)]
        public int HitFlags
        {
            get
            {
                return _HitFlags;
            }
            set
            {
                _HitFlags = value;
            }
        }

        [Category("Hit"),
        Description("2 makes the player flinch, 3 knocks them down along the shot's flight, 4 makes them flinch hard."),
        DefaultValue(2)]
        public int HitKind
        {
            get
            {
                return _HitKind;
            }
            set
            {
                _HitKind = value;
            }
        }

        [Category("Hit"),
        Description("Who the shot can hit: 1 the player, 2 monsters, 3 both."),
        DefaultValue(1)]
        public int Target
        {
            get
            {
                return _Target;
            }
            set
            {
                _Target = value;
            }
        }

        [Category("Blast"),
        Description("The shot explodes when it ends."),
        DefaultValue(false)]
        public bool ExplodesAtEnd
        {
            get
            {
                return _ExplodesAtEnd;
            }
            set
            {
                _ExplodesAtEnd = value;
            }
        }

        [Category("Blast"),
        Description("Size of the explosion: its radius is 20 times this and it lasts 45 times this in ticks."),
        DefaultValue(0f)]
        public float BlastScale
        {
            get
            {
                return _BlastScale;
            }
            set
            {
                _BlastScale = value;
            }
        }

        [Category("Blast"),
        Description("Damage of the explosion, before the player's defense."),
        DefaultValue(0)]
        public int BlastDamage
        {
            get
            {
                return _BlastDamage;
            }
            set
            {
                _BlastDamage = value;
            }
        }

        [DisplayName("Motions"),
        Category("Shot"),
        Description("Key frames of each motion of the shot's model, from its .cfg file.")]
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

        #endregion
    }
}
