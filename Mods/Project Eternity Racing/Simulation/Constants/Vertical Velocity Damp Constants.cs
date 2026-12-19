using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Damping of the velocity across the ship's hover plane. Full up to C2, fades out at C3.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class VerticalVelocityDampConstants
    {
        private float _MaxVerticalVelocityDamp = 700f;
        private float _VerticalVelocityDampC1 = -0.002f;
        private float _VerticalVelocityDampC2 = 350f;
        private float _VerticalVelocityDampC3 = 600f;
        private float _VerticalVelocityDampC4 = 0f;
        private float _VerticalVelocityDampC5 = -0.002f;

        public VerticalVelocityDampConstants()
        {
        }

        public VerticalVelocityDampConstants(BinaryReader BR)
        {
            _MaxVerticalVelocityDamp = BR.ReadSingle();
            _VerticalVelocityDampC1 = BR.ReadSingle();
            _VerticalVelocityDampC2 = BR.ReadSingle();
            _VerticalVelocityDampC3 = BR.ReadSingle();
            _VerticalVelocityDampC4 = BR.ReadSingle();
            _VerticalVelocityDampC5 = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_MaxVerticalVelocityDamp);
            BW.Write(_VerticalVelocityDampC1);
            BW.Write(_VerticalVelocityDampC2);
            BW.Write(_VerticalVelocityDampC3);
            BW.Write(_VerticalVelocityDampC4);
            BW.Write(_VerticalVelocityDampC5);
        }

        #region Properties

        [Category("Vertical Velocity Damp"),
        Description("Scale of every vertical damping term."),
        DefaultValue(700f)]
        public float MaxVerticalVelocityDamp
        {
            get
            {
                return _MaxVerticalVelocityDamp;
            }
            set
            {
                _MaxVerticalVelocityDamp = value;
            }
        }

        [Category("Vertical Velocity Damp"),
        Description("Damping of the speed across the hover plane. It grows with the speed."),
        DefaultValue(-0.002f)]
        public float VerticalVelocityDampC1
        {
            get
            {
                return _VerticalVelocityDampC1;
            }
            set
            {
                _VerticalVelocityDampC1 = value;
            }
        }

        [Category("Vertical Velocity Damp"),
        Description("Height up to which the hover plane damping is full."),
        DefaultValue(350f)]
        public float VerticalVelocityDampC2
        {
            get
            {
                return _VerticalVelocityDampC2;
            }
            set
            {
                _VerticalVelocityDampC2 = value;
            }
        }

        [Category("Vertical Velocity Damp"),
        Description("Height past which there is no hover plane damping."),
        DefaultValue(600f)]
        public float VerticalVelocityDampC3
        {
            get
            {
                return _VerticalVelocityDampC3;
            }
            set
            {
                _VerticalVelocityDampC3 = value;
            }
        }

        [Category("Vertical Velocity Damp"),
        Description("Damping of the vertical speed at any height."),
        DefaultValue(0f)]
        public float VerticalVelocityDampC4
        {
            get
            {
                return _VerticalVelocityDampC4;
            }
            set
            {
                _VerticalVelocityDampC4 = value;
            }
        }

        [Category("Vertical Velocity Damp"),
        Description("Damping of the climb speed high above the ground."),
        DefaultValue(-0.002f)]
        public float VerticalVelocityDampC5
        {
            get
            {
                return _VerticalVelocityDampC5;
            }
            set
            {
                _VerticalVelocityDampC5 = value;
            }
        }

        #endregion
    }
}
