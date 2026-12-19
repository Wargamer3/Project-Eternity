using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Engine, brake and brake boost.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ThrustConstants
    {
        private float _ThrustForce = 50000f;
        private float _BrakingForce = 208000f;
        private float _MaxBoostFactor = 3f;
        private float _BoostVelocityThreshold = 0.8f;
        private float _MaxThrustHeight = 5000f;
        private float _MaxPitch = 1f;
        private float _MaxRoll = 1f;
        private float _MaxHillAngle = 0.7f;
        private float _BrakeBoostMultiplier = 13f;
        private float _BrakeBoostMaxTime = 0.45f;
        private float _BrakeBoostTimeMultiplier = 0.16f;
        private float _ThrustUpgradeModifier = 2f;
        private float _BrakeUpgradeModifier = 0.5f;

        public ThrustConstants()
        {
        }

        public ThrustConstants(BinaryReader BR)
        {
            _ThrustForce = BR.ReadSingle();
            _BrakingForce = BR.ReadSingle();
            _MaxBoostFactor = BR.ReadSingle();
            _BoostVelocityThreshold = BR.ReadSingle();
            _MaxThrustHeight = BR.ReadSingle();
            _MaxPitch = BR.ReadSingle();
            _MaxRoll = BR.ReadSingle();
            _MaxHillAngle = BR.ReadSingle();
            _BrakeBoostMultiplier = BR.ReadSingle();
            _BrakeBoostMaxTime = BR.ReadSingle();
            _BrakeBoostTimeMultiplier = BR.ReadSingle();
            _ThrustUpgradeModifier = BR.ReadSingle();
            _BrakeUpgradeModifier = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_ThrustForce);
            BW.Write(_BrakingForce);
            BW.Write(_MaxBoostFactor);
            BW.Write(_BoostVelocityThreshold);
            BW.Write(_MaxThrustHeight);
            BW.Write(_MaxPitch);
            BW.Write(_MaxRoll);
            BW.Write(_MaxHillAngle);
            BW.Write(_BrakeBoostMultiplier);
            BW.Write(_BrakeBoostMaxTime);
            BW.Write(_BrakeBoostTimeMultiplier);
            BW.Write(_ThrustUpgradeModifier);
            BW.Write(_BrakeUpgradeModifier);
        }

        #region Properties

        [Category("Thrust"),
        Description("Engine force at full thrust. With the forward drag, it sets the top speed."),
        DefaultValue(50000f)]
        public float ThrustForce
        {
            get
            {
                return _ThrustForce;
            }
            set
            {
                _ThrustForce = value;
            }
        }

        [Category("Thrust"),
        Description("Force against the velocity at full brake. It also stops the ship under a fifth of the top speed."),
        DefaultValue(208000f)]
        public float BrakingForce
        {
            get
            {
                return _BrakingForce;
            }
            set
            {
                _BrakingForce = value;
            }
        }

        [Category("Thrust"),
        Description("Thrust factor at rest, squared on the force. It falls to 1 at BoostVelocityThreshold of the top speed."),
        DefaultValue(3f)]
        public float MaxBoostFactor
        {
            get
            {
                return _MaxBoostFactor;
            }
            set
            {
                _MaxBoostFactor = value;
            }
        }

        [Category("Thrust"),
        Description("Fraction of the top speed where the low-speed thrust boost ends."),
        DefaultValue(0.8f)]
        public float BoostVelocityThreshold
        {
            get
            {
                return _BoostVelocityThreshold;
            }
            set
            {
                _BoostVelocityThreshold = value;
            }
        }

        [Category("Thrust"),
        Description("Height above the ground past which the engine gives no thrust."),
        DefaultValue(5000f)]
        public float MaxThrustHeight
        {
            get
            {
                return _MaxThrustHeight;
            }
            set
            {
                _MaxThrustHeight = value;
            }
        }

        [Category("Thrust"),
        Description("Pitch, in radians, at which the thrust falls to a fifth."),
        DefaultValue(1f)]
        public float MaxPitch
        {
            get
            {
                return _MaxPitch;
            }
            set
            {
                _MaxPitch = value;
            }
        }

        [Category("Thrust"),
        Description("Roll, in radians, at which the thrust falls to a fifth."),
        DefaultValue(1f)]
        public float MaxRoll
        {
            get
            {
                return _MaxRoll;
            }
            set
            {
                _MaxRoll = value;
            }
        }

        [Category("Thrust"),
        Description("Steepest ground angle from up, in radians, the ship can thrust into."),
        DefaultValue(0.7f)]
        public float MaxHillAngle
        {
            get
            {
                return _MaxHillAngle;
            }
            set
            {
                _MaxHillAngle = value;
            }
        }

        [Category("Thrust"),
        Description("Thrust multiplier while a brake boost is spent."),
        DefaultValue(13f)]
        public float BrakeBoostMultiplier
        {
            get
            {
                return _BrakeBoostMultiplier;
            }
            set
            {
                _BrakeBoostMultiplier = value;
            }
        }

        [Category("Thrust"),
        Description("Brake boost charge past which the engine stalls."),
        DefaultValue(0.45f)]
        public float BrakeBoostMaxTime
        {
            get
            {
                return _BrakeBoostMaxTime;
            }
            set
            {
                _BrakeBoostMaxTime = value;
            }
        }

        [Category("Thrust"),
        Description("Brake boost charge gained per second of holding thrust and brake. The boost lasts as many seconds as its charge."),
        DefaultValue(0.16f)]
        public float BrakeBoostTimeMultiplier
        {
            get
            {
                return _BrakeBoostTimeMultiplier;
            }
            set
            {
                _BrakeBoostTimeMultiplier = value;
            }
        }

        [Category("Thrust"),
        Description("Share of an engine power upgrade that reaches the thrust force: the force is multiplied by 1 + (power - 1) times this."),
        DefaultValue(2f)]
        public float ThrustUpgradeModifier
        {
            get
            {
                return _ThrustUpgradeModifier;
            }
            set
            {
                _ThrustUpgradeModifier = value;
            }
        }

        [Category("Thrust"),
        Description("Share of a brake power upgrade that reaches the braking force: the force is multiplied by 1 + (power - 1) times this."),
        DefaultValue(0.5f)]
        public float BrakeUpgradeModifier
        {
            get
            {
                return _BrakeUpgradeModifier;
            }
            set
            {
                _BrakeUpgradeModifier = value;
            }
        }

        #endregion
    }
}
