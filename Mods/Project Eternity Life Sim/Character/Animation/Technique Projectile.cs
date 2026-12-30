using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a weapon shoots: its model and how it goes through the air.
    [TypeConverter(typeof(ExpandableObjectConverter))]
    public sealed class TechniqueProjectile
    {
        private StrikeProjectile ShownProjectile;
        private string _ModelPath;
        private float _LengthMeters;
        private float _SpeedMeters;
        private float _ArcRise;
        private float _TurnsPerSecond;
        private bool _StaysInTarget;

        public TechniqueProjectile()
        {
            _ModelPath = string.Empty;
        }

        public TechniqueProjectile(BinaryReader BR)
        {
            _ModelPath = BR.ReadString();
            _LengthMeters = BR.ReadSingle();
            _SpeedMeters = BR.ReadSingle();
            _ArcRise = BR.ReadSingle();
            _TurnsPerSecond = BR.ReadSingle();
            _StaysInTarget = BR.ReadBoolean();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_ModelPath);
            BW.Write(_LengthMeters);
            BW.Write(_SpeedMeters);
            BW.Write(_ArcRise);
            BW.Write(_TurnsPerSecond);
            BW.Write(_StaysInTarget);
        }

        // Null for a shot that sends nothing to be seen.
        public StrikeProjectile GetProjectile()
        {
            if (ShownProjectile == null && _ModelPath.Length > 0)
            {
                ShownProjectile = new StrikeProjectile(_ModelPath, _LengthMeters, _SpeedMeters, _ArcRise, _TurnsPerSecond, _StaysInTarget);
            }

            return ShownProjectile;
        }

        public override string ToString()
        {
            return _ModelPath;
        }

        #region Properties

        [Category("Projectile"),
        DisplayName("Model"),
        Description("Its model, among those of the weapons. Leave it empty for a shot that sends nothing to be seen."),
        DefaultValue(""),
        TypeConverter(typeof(WeaponModelConverter))]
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

        [Category("Projectile"),
        DisplayName("Length"),
        Description("Its length, in metres."),
        DefaultValue(0f)]
        public float LengthMeters
        {
            get
            {
                return _LengthMeters;
            }
            set
            {
                _LengthMeters = value;
            }
        }

        [Category("Projectile"),
        DisplayName("Speed"),
        Description("How fast it goes, in metres a second."),
        DefaultValue(0f)]
        public float SpeedMeters
        {
            get
            {
                return _SpeedMeters;
            }
            set
            {
                _SpeedMeters = value;
            }
        }

        [Category("Projectile"),
        DisplayName("Arc"),
        Description("How high it rises on its way, as a share of the distance."),
        DefaultValue(0f)]
        public float ArcRise
        {
            get
            {
                return _ArcRise;
            }
            set
            {
                _ArcRise = value;
            }
        }

        [Category("Projectile"),
        DisplayName("Turns"),
        Description("How many turns it makes on itself each second."),
        DefaultValue(0f)]
        public float TurnsPerSecond
        {
            get
            {
                return _TurnsPerSecond;
            }
            set
            {
                _TurnsPerSecond = value;
            }
        }

        [Category("Projectile"),
        DisplayName("Stays in the target"),
        Description("It stays in what it hits, as an arrow."),
        DefaultValue(false)]
        public bool StaysInTarget
        {
            get
            {
                return _StaysInTarget;
            }
            set
            {
                _StaysInTarget = value;
            }
        }

        #endregion
    }
}
