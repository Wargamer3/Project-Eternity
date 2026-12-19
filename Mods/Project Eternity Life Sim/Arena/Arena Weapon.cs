using System.IO;
using System.Text;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A weapon of the arena. A swing deals its fixed damage to every hostile body its arc reaches at the impact; nothing here is Pathfinder.
    public sealed class ArenaWeapon
    {
        public const string ContentFolder = "Content/Life Sim/Arena Weapons/";
        public const string FileExtension = ".peaw";

        public readonly string RelativePath;
        public WeaponVisual Visual;

        private string _Name;
        private string _Description;
        private int _Damage;
        private float _ReachMeters;
        private float _ArcDegrees;
        private float _SwingSeconds;
        private Weapon.HandTypes _HandType;

        public ArenaWeapon()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _Description = string.Empty;
            _Damage = 10;
            _ReachMeters = 2f;
            _ArcDegrees = 120f;
            _SwingSeconds = 0.6f;
            _HandType = Weapon.HandTypes.OneHand;
        }

        public ArenaWeapon(string RelativePath)
        {
            this.RelativePath = RelativePath;
            using FileStream FS = new FileStream(ContentFolder + RelativePath + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Damage = BR.ReadInt32();
            _ReachMeters = BR.ReadSingle();
            _ArcDegrees = BR.ReadSingle();
            _SwingSeconds = BR.ReadSingle();
            _HandType = (Weapon.HandTypes)BR.ReadByte();
            Visual = WeaponVisual.Read(BR);
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write(_Damage);
            BW.Write(_ReachMeters);
            BW.Write(_ArcDegrees);
            BW.Write(_SwingSeconds);
            BW.Write((byte)_HandType);
            BW.Write(Visual != null);
            if (Visual != null)
            {
                Visual.Write(BW);
            }
        }

        // The weapon the body holds in the arena, so its model, its grip and its carry clips show.
        public Weapon CreateHeldWeapon()
        {
            Weapon HeldWeapon = new Weapon();
            HeldWeapon.Name = _Name;
            HeldWeapon.Description = _Description;
            HeldWeapon.HandType = _HandType;
            HeldWeapon.WeaponType = Weapon.WeaponTypes.Melee;
            HeldWeapon.NearRange = _ReachMeters;
            HeldWeapon.FarRange = _ReachMeters;
            if (Visual != null)
            {
                HeldWeapon.Visual = Visual.Copy();
            }

            return HeldWeapon;
        }

        public float GetReachUnits()
        {
            return _ReachMeters * PracticeMath.UnitsPerMeter;
        }

        public override string ToString()
        {
            return _Name;
        }

        #region Properties

        [Category("Arena weapon")]
        [Description("The name shown for the weapon.")]
        [DefaultValue("")]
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

        [Category("Arena weapon")]
        [Description("The text that describes the weapon.")]
        [DefaultValue("")]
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

        [Category("Swing")]
        [Description("The hit points a swing removes from each hostile body it reaches.")]
        [DefaultValue(10)]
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

        [Category("Swing")]
        [Description("How far in front of the body a swing reaches, in meters, measured to the edge of the body hit.")]
        [DefaultValue(2f)]
        public float ReachMeters
        {
            get
            {
                return _ReachMeters;
            }
            set
            {
                _ReachMeters = value;
            }
        }

        [Category("Swing")]
        [Description("The width of the swing around the facing of the body, in degrees. 360 hits all around.")]
        [DefaultValue(120f)]
        public float ArcDegrees
        {
            get
            {
                return _ArcDegrees;
            }
            set
            {
                _ArcDegrees = value;
            }
        }

        [Category("Swing")]
        [Description("How long a swing lasts, in seconds, when the body has no strike animation to time it.")]
        [DefaultValue(0.6f)]
        public float SwingSeconds
        {
            get
            {
                return _SwingSeconds;
            }
            set
            {
                _SwingSeconds = value;
            }
        }

        [Category("Presentation")]
        [Description("Whether the body holds the weapon in one hand or in both, which picks its carry clips.")]
        [DefaultValue(Weapon.HandTypes.OneHand)]
        public Weapon.HandTypes HandType
        {
            get
            {
                return _HandType;
            }
            set
            {
                _HandType = value;
            }
        }

        #endregion
    }
}
