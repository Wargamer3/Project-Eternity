using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Torques that align the ship with the ground plane. Full strength up to C1, none past C2, C3 is the slope at C1.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class GroundCompensationTorqueConstants
    {
        private float _RollGroundOrientationCompensationTorque = 150000f;
        private float _PitchGroundOrientationCompensationTorque = 60000f;
        private float _RollCompensationHeightC1 = 400f;
        private float _RollCompensationHeightC2 = 4000f;
        private float _RollCompensationHeightC3 = -0.0004f;
        private float _PitchCompensationHeightC1 = 400f;
        private float _PitchCompensationHeightC2 = 4000f;
        private float _PitchCompensationHeightC3 = -0.0004f;

        public GroundCompensationTorqueConstants()
        {
        }

        public GroundCompensationTorqueConstants(BinaryReader BR)
        {
            _RollGroundOrientationCompensationTorque = BR.ReadSingle();
            _PitchGroundOrientationCompensationTorque = BR.ReadSingle();
            _RollCompensationHeightC1 = BR.ReadSingle();
            _RollCompensationHeightC2 = BR.ReadSingle();
            _RollCompensationHeightC3 = BR.ReadSingle();
            _PitchCompensationHeightC1 = BR.ReadSingle();
            _PitchCompensationHeightC2 = BR.ReadSingle();
            _PitchCompensationHeightC3 = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_RollGroundOrientationCompensationTorque);
            BW.Write(_PitchGroundOrientationCompensationTorque);
            BW.Write(_RollCompensationHeightC1);
            BW.Write(_RollCompensationHeightC2);
            BW.Write(_RollCompensationHeightC3);
            BW.Write(_PitchCompensationHeightC1);
            BW.Write(_PitchCompensationHeightC2);
            BW.Write(_PitchCompensationHeightC3);
        }

        #region Properties

        [Category("Ground Compensation Torque"),
        Description("Torque that rolls the ship flat on the ground."),
        DefaultValue(150000f)]
        public float RollGroundOrientationCompensationTorque
        {
            get
            {
                return _RollGroundOrientationCompensationTorque;
            }
            set
            {
                _RollGroundOrientationCompensationTorque = value;
            }
        }

        [Category("Ground Compensation Torque"),
        Description("Torque that pitches the ship flat on the ground."),
        DefaultValue(60000f)]
        public float PitchGroundOrientationCompensationTorque
        {
            get
            {
                return _PitchGroundOrientationCompensationTorque;
            }
            set
            {
                _PitchGroundOrientationCompensationTorque = value;
            }
        }

        [Category("Ground Compensation Torque"),
        Description("Height up to which the roll torque is full."),
        DefaultValue(400f)]
        public float RollCompensationHeightC1
        {
            get
            {
                return _RollCompensationHeightC1;
            }
            set
            {
                _RollCompensationHeightC1 = value;
            }
        }

        [Category("Ground Compensation Torque"),
        Description("Height past which there is no roll torque."),
        DefaultValue(4000f)]
        public float RollCompensationHeightC2
        {
            get
            {
                return _RollCompensationHeightC2;
            }
            set
            {
                _RollCompensationHeightC2 = value;
            }
        }

        [Category("Ground Compensation Torque"),
        Description("Slope of the roll torque factor just past RollCompensationHeightC1."),
        DefaultValue(-0.0004f)]
        public float RollCompensationHeightC3
        {
            get
            {
                return _RollCompensationHeightC3;
            }
            set
            {
                _RollCompensationHeightC3 = value;
            }
        }

        [Category("Ground Compensation Torque"),
        Description("Height up to which the pitch torque is full."),
        DefaultValue(400f)]
        public float PitchCompensationHeightC1
        {
            get
            {
                return _PitchCompensationHeightC1;
            }
            set
            {
                _PitchCompensationHeightC1 = value;
            }
        }

        [Category("Ground Compensation Torque"),
        Description("Height past which there is no pitch torque."),
        DefaultValue(4000f)]
        public float PitchCompensationHeightC2
        {
            get
            {
                return _PitchCompensationHeightC2;
            }
            set
            {
                _PitchCompensationHeightC2 = value;
            }
        }

        [Category("Ground Compensation Torque"),
        Description("Slope of the pitch torque factor just past PitchCompensationHeightC1."),
        DefaultValue(-0.0004f)]
        public float PitchCompensationHeightC3
        {
            get
            {
                return _PitchCompensationHeightC3;
            }
            set
            {
                _PitchCompensationHeightC3 = value;
            }
        }

        #endregion
    }
}
