using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Torque against the angular velocity, per horizontal axis.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class AngularDampTorqueConstants
    {
        private float _AngularVelocityRollDampFactor = 10000f;
        private float _AngularVelocityPitchDampFactor = 20000f;
        private float _AngularVelocityYawDampFactor = 17000f;

        public AngularDampTorqueConstants()
        {
        }

        public AngularDampTorqueConstants(BinaryReader BR)
        {
            _AngularVelocityRollDampFactor = BR.ReadSingle();
            _AngularVelocityPitchDampFactor = BR.ReadSingle();
            _AngularVelocityYawDampFactor = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_AngularVelocityRollDampFactor);
            BW.Write(_AngularVelocityPitchDampFactor);
            BW.Write(_AngularVelocityYawDampFactor);
        }

        #region Properties

        [Category("Angular Damp Torque"),
        Description("Torque against the roll speed while upright."),
        DefaultValue(10000f)]
        public float AngularVelocityRollDampFactor
        {
            get
            {
                return _AngularVelocityRollDampFactor;
            }
            set
            {
                _AngularVelocityRollDampFactor = value;
            }
        }

        [Category("Angular Damp Torque"),
        Description("Torque against the pitch speed while upright."),
        DefaultValue(20000f)]
        public float AngularVelocityPitchDampFactor
        {
            get
            {
                return _AngularVelocityPitchDampFactor;
            }
            set
            {
                _AngularVelocityPitchDampFactor = value;
            }
        }

        [Category("Angular Damp Torque"),
        Description("Torque against the yaw speed. With the turning torque, it sets the turn rate."),
        DefaultValue(17000f)]
        public float AngularVelocityYawDampFactor
        {
            get
            {
                return _AngularVelocityYawDampFactor;
            }
            set
            {
                _AngularVelocityYawDampFactor = value;
            }
        }

        #endregion
    }
}
