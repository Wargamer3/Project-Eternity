using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Torques from the steering input: yaw around the world's up, and the matching roll.
    /// The pitching torque has no input in the mod; it also sets the strength of the horizontal orientation torque.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class UserTorqueConstants
    {
        private float _PitchingTorque = 20000f;
        private float _RollingTorque = 30000f;
        private float _TurningTorque = 43000f;
        private float _MaxRollAngle = 1.4f;
        private float _UserRollAngleC1 = 5f;
        private float _TurningSpeedFraction = 0.5f;

        public UserTorqueConstants()
        {
        }

        public UserTorqueConstants(BinaryReader BR)
        {
            _PitchingTorque = BR.ReadSingle();
            _RollingTorque = BR.ReadSingle();
            _TurningTorque = BR.ReadSingle();
            _MaxRollAngle = BR.ReadSingle();
            _UserRollAngleC1 = BR.ReadSingle();
            _TurningSpeedFraction = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_PitchingTorque);
            BW.Write(_RollingTorque);
            BW.Write(_TurningTorque);
            BW.Write(_MaxRollAngle);
            BW.Write(_UserRollAngleC1);
            BW.Write(_TurningSpeedFraction);
        }

        #region Properties

        [Category("User Torque"),
        Description("Pitch torque. Only used to level the ship in the air."),
        DefaultValue(20000f)]
        public float PitchingTorque
        {
            get
            {
                return _PitchingTorque;
            }
            set
            {
                _PitchingTorque = value;
            }
        }

        [Category("User Torque"),
        Description("Torque that rolls the ship into a turn."),
        DefaultValue(30000f)]
        public float RollingTorque
        {
            get
            {
                return _RollingTorque;
            }
            set
            {
                _RollingTorque = value;
            }
        }

        [Category("User Torque"),
        Description("Yaw torque at full steering."),
        DefaultValue(43000f)]
        public float TurningTorque
        {
            get
            {
                return _TurningTorque;
            }
            set
            {
                _TurningTorque = value;
            }
        }

        [Category("User Torque"),
        Description("Roll, in radians, past which steering barely rolls the ship further."),
        DefaultValue(1.4f)]
        public float MaxRollAngle
        {
            get
            {
                return _MaxRollAngle;
            }
            set
            {
                _MaxRollAngle = value;
            }
        }

        [Category("User Torque"),
        Description("Rolling torque multiplier when the ship is on its side."),
        DefaultValue(5f)]
        public float UserRollAngleC1
        {
            get
            {
                return _UserRollAngleC1;
            }
            set
            {
                _UserRollAngleC1 = value;
            }
        }

        [Category("User Torque"),
        Description("Share of the turning torque lost at top speed."),
        DefaultValue(0.5f)]
        public float TurningSpeedFraction
        {
            get
            {
                return _TurningSpeedFraction;
            }
            set
            {
                _TurningSpeedFraction = value;
            }
        }

        #endregion
    }
}
