using System.IO;
using System.Text;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something a team buys with its points and puts on the arena ground. The file gives its size, its model and its numbers;
    // what each kind does with them is the arena's rule for that kind.
    public sealed class ArenaDeployable
    {
        public enum Kinds { Turret, Wall, Mine, SpikeTrap, Radar, SupplyDepot, SpeedStrip, JumpPad, FireWall }

        public const string ContentFolder = "Content/Life Sim/Arena Deployables/";
        public const string FileExtension = ".peadp";

        public readonly string RelativePath;

        private string _Name;
        private string _Description;
        private Kinds _Kind;
        private int _Cost;
        private string _ModelPath;
        private float _ModelHeight;
        private float _WidthMeters;
        private float _LengthMeters;
        private float _HeightMeters;
        private int _HitPoints;
        private int _Damage;
        private int _Healing;
        private float _RangeMeters;
        private float _PulseSeconds;
        private float _LifetimeSeconds;
        private float _SpeedMultiplier;
        private float _LaunchMetersPerSecond;

        public ArenaDeployable()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _Description = string.Empty;
            _Kind = Kinds.Turret;
            _Cost = 50;
            _ModelPath = string.Empty;
            _ModelHeight = 1f;
            _WidthMeters = 1f;
            _LengthMeters = 1f;
            _HeightMeters = 1f;
            _HitPoints = 0;
            _Damage = 0;
            _Healing = 0;
            _RangeMeters = 0f;
            _PulseSeconds = 1f;
            _LifetimeSeconds = 0f;
            _SpeedMultiplier = 1f;
            _LaunchMetersPerSecond = 0f;
        }

        public ArenaDeployable(string RelativePath)
        {
            this.RelativePath = RelativePath;
            using FileStream FS = new FileStream(ContentFolder + RelativePath + FileExtension, FileMode.Open, FileAccess.Read);
            using BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Kind = (Kinds)BR.ReadByte();
            _Cost = BR.ReadInt32();
            _ModelPath = BR.ReadString();
            _ModelHeight = BR.ReadSingle();
            _WidthMeters = BR.ReadSingle();
            _LengthMeters = BR.ReadSingle();
            _HeightMeters = BR.ReadSingle();
            _HitPoints = BR.ReadInt32();
            _Damage = BR.ReadInt32();
            _Healing = BR.ReadInt32();
            _RangeMeters = BR.ReadSingle();
            _PulseSeconds = BR.ReadSingle();
            _LifetimeSeconds = BR.ReadSingle();
            _SpeedMultiplier = BR.ReadSingle();
            _LaunchMetersPerSecond = BR.ReadSingle();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write((byte)_Kind);
            BW.Write(_Cost);
            BW.Write(_ModelPath);
            BW.Write(_ModelHeight);
            BW.Write(_WidthMeters);
            BW.Write(_LengthMeters);
            BW.Write(_HeightMeters);
            BW.Write(_HitPoints);
            BW.Write(_Damage);
            BW.Write(_Healing);
            BW.Write(_RangeMeters);
            BW.Write(_PulseSeconds);
            BW.Write(_LifetimeSeconds);
            BW.Write(_SpeedMultiplier);
            BW.Write(_LaunchMetersPerSecond);
        }

        // The deployables in Content/Life Sim/Arena Deployables, relative to it without their extension, in name order.
        public static List<string> GetNames()
        {
            List<string> ListDeployableName = new List<string>();
            if (!Directory.Exists(ContentFolder))
            {
                return ListDeployableName;
            }

            foreach (string DeployablePath in Directory.GetFiles(ContentFolder, "*" + FileExtension, SearchOption.AllDirectories))
            {
                string RelativeName = Path.GetRelativePath(ContentFolder, DeployablePath);
                ListDeployableName.Add(RelativeName.Substring(0, RelativeName.Length - FileExtension.Length).Replace('\\', '/'));
            }

            ListDeployableName.Sort();
            return ListDeployableName;
        }

        public float GetRangeUnits()
        {
            return _RangeMeters * PracticeMath.UnitsPerMeter;
        }

        // Whether bodies walk into it, or over and through it.
        public bool IsSolid()
        {
            return _Kind == Kinds.Turret || _Kind == Kinds.Wall || _Kind == Kinds.Radar || _Kind == Kinds.SupplyDepot;
        }

        public override string ToString()
        {
            return _Name;
        }

        #region Properties

        [Category("Arena deployable")]
        [Description("The name shown for the deployable.")]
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

        [Category("Arena deployable")]
        [Description("The text that describes the deployable.")]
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

        [Category("Arena deployable")]
        [Description("What the deployable does. Turret: strikes the nearest enemy in range every pulse. Wall: blocks bodies and paths. "
            + "Mine: blasts the enemies in range when one comes near, then is gone. Spike trap and fire wall: hurt the enemies on them every pulse. "
            + "Radar: shows its team the enemies in range. Supply depot: heals the allies in range every pulse. Speed strip: speeds up the allies on it. "
            + "Jump pad: throws up the bodies that step on it.")]
        [DefaultValue(Kinds.Turret)]
        public Kinds Kind
        {
            get
            {
                return _Kind;
            }
            set
            {
                _Kind = value;
            }
        }

        [Category("Arena deployable")]
        [Description("The team points it costs to place.")]
        [DefaultValue(50)]
        public int Cost
        {
            get
            {
                return _Cost;
            }
            set
            {
                _Cost = value;
            }
        }

        [Category("Presentation")]
        [Description("The model drawn for the deployable, a .glb path from the game folder. Empty draws a plain box.")]
        [DefaultValue("")]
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

        [Category("Presentation")]
        [Description("The height of the model in its own units. The model is scaled so this height fills the deployable's height.")]
        [DefaultValue(1f)]
        public float ModelHeight
        {
            get
            {
                return _ModelHeight;
            }
            set
            {
                _ModelHeight = value;
            }
        }

        [Category("Size")]
        [Description("The width of the deployable across its facing, in meters. Bodies collide with this box when the kind is solid, and stand on it otherwise.")]
        [DefaultValue(1f)]
        public float WidthMeters
        {
            get
            {
                return _WidthMeters;
            }
            set
            {
                _WidthMeters = value;
            }
        }

        [Category("Size")]
        [Description("The length of the deployable along its facing, in meters.")]
        [DefaultValue(1f)]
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

        [Category("Size")]
        [Description("The height of the deployable, in meters.")]
        [DefaultValue(1f)]
        public float HeightMeters
        {
            get
            {
                return _HeightMeters;
            }
            set
            {
                _HeightMeters = value;
            }
        }

        [Category("Numbers")]
        [Description("The hit points enemy swings must remove to destroy it. 0 cannot be struck.")]
        [DefaultValue(0)]
        public int HitPoints
        {
            get
            {
                return _HitPoints;
            }
            set
            {
                _HitPoints = value;
            }
        }

        [Category("Numbers")]
        [Description("The hit points it removes from each enemy it hurts: a turret's strike, a mine's blast, a spike trap's or a fire wall's pulse.")]
        [DefaultValue(0)]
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

        [Category("Numbers")]
        [Description("The hit points a supply depot gives back to each ally in range every pulse.")]
        [DefaultValue(0)]
        public int Healing
        {
            get
            {
                return _Healing;
            }
            set
            {
                _Healing = value;
            }
        }

        [Category("Numbers")]
        [Description("How far it reaches, in meters: a turret's strikes, a mine's trigger and blast, a radar's sight, a supply depot's care.")]
        [DefaultValue(0f)]
        public float RangeMeters
        {
            get
            {
                return _RangeMeters;
            }
            set
            {
                _RangeMeters = value;
            }
        }

        [Category("Numbers")]
        [Description("The seconds between a turret's strikes, a spike trap's or a fire wall's hurts and a supply depot's healing.")]
        [DefaultValue(1f)]
        public float PulseSeconds
        {
            get
            {
                return _PulseSeconds;
            }
            set
            {
                _PulseSeconds = value;
            }
        }

        [Category("Numbers")]
        [Description("How many seconds it stays before it is gone. 0 stays until it is destroyed or the match ends.")]
        [DefaultValue(0f)]
        public float LifetimeSeconds
        {
            get
            {
                return _LifetimeSeconds;
            }
            set
            {
                _LifetimeSeconds = value;
            }
        }

        [Category("Numbers")]
        [Description("How much faster the allies on a speed strip move. 1 leaves them as they are.")]
        [DefaultValue(1f)]
        public float SpeedMultiplier
        {
            get
            {
                return _SpeedMultiplier;
            }
            set
            {
                _SpeedMultiplier = value;
            }
        }

        [Category("Numbers")]
        [Description("The upward speed, in meters per second, a jump pad gives the bodies that step on it.")]
        [DefaultValue(0f)]
        public float LaunchMetersPerSecond
        {
            get
            {
                return _LaunchMetersPerSecond;
            }
            set
            {
                _LaunchMetersPerSecond = value;
            }
        }

        #endregion
    }
}
