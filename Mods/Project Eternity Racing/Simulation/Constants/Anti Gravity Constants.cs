using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Hover curve, in gravities, by height above the ground plane. The ship settles where the curve crosses 0 (HeightDeviationC1).
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class AntiGravityConstants
    {
        private float _MaxHeightCorrection = 300f;
        private float _HeightDeviationAngleC1 = 1.1f;
        private float _HeightDeviationC1 = 300f;
        private float _HeightDeviationC2 = 400f;
        private float _HeightDeviationC3 = 250f;
        private float _HeightDeviationC4 = -0.004f;
        private float _HeightDeviationC5 = 11f;
        private float _HeightDeviationC6 = -0.001f;
        private float _HeightDeviationC7 = -0.003f;

        public AntiGravityConstants()
        {
        }

        public AntiGravityConstants(BinaryReader BR)
        {
            _MaxHeightCorrection = BR.ReadSingle();
            _HeightDeviationAngleC1 = BR.ReadSingle();
            _HeightDeviationC1 = BR.ReadSingle();
            _HeightDeviationC2 = BR.ReadSingle();
            _HeightDeviationC3 = BR.ReadSingle();
            _HeightDeviationC4 = BR.ReadSingle();
            _HeightDeviationC5 = BR.ReadSingle();
            _HeightDeviationC6 = BR.ReadSingle();
            _HeightDeviationC7 = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_MaxHeightCorrection);
            BW.Write(_HeightDeviationAngleC1);
            BW.Write(_HeightDeviationC1);
            BW.Write(_HeightDeviationC2);
            BW.Write(_HeightDeviationC3);
            BW.Write(_HeightDeviationC4);
            BW.Write(_HeightDeviationC5);
            BW.Write(_HeightDeviationC6);
            BW.Write(_HeightDeviationC7);
        }

        #region Properties

        [Category("Anti Gravity"),
        Description("Height the hover drops by while the ship rolls against the ground at speed."),
        DefaultValue(300f)]
        public float MaxHeightCorrection
        {
            get
            {
                return _MaxHeightCorrection;
            }
            set
            {
                _MaxHeightCorrection = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Ground angle from up, in radians, past which the hover weakens. It is gone on a wall."),
        DefaultValue(1.1f)]
        public float HeightDeviationAngleC1
        {
            get
            {
                return _HeightDeviationAngleC1;
            }
            set
            {
                _HeightDeviationAngleC1 = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Hover height: the push is 0 there."),
        DefaultValue(300f)]
        public float HeightDeviationC1
        {
            get
            {
                return _HeightDeviationC1;
            }
            set
            {
                _HeightDeviationC1 = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Height past which the pull down grows from HeightDeviationC6."),
        DefaultValue(400f)]
        public float HeightDeviationC2
        {
            get
            {
                return _HeightDeviationC2;
            }
            set
            {
                _HeightDeviationC2 = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Height under which the push curves up to HeightDeviationC5 at the ground."),
        DefaultValue(250f)]
        public float HeightDeviationC3
        {
            get
            {
                return _HeightDeviationC3;
            }
            set
            {
                _HeightDeviationC3 = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Slope of the push around the hover height, in gravities per unit of height."),
        DefaultValue(-0.004f)]
        public float HeightDeviationC4
        {
            get
            {
                return _HeightDeviationC4;
            }
            set
            {
                _HeightDeviationC4 = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Push at the ground, in gravities."),
        DefaultValue(11f)]
        public float HeightDeviationC5
        {
            get
            {
                return _HeightDeviationC5;
            }
            set
            {
                _HeightDeviationC5 = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Pull between the hover height and HeightDeviationC2, in gravities."),
        DefaultValue(-0.001f)]
        public float HeightDeviationC6
        {
            get
            {
                return _HeightDeviationC6;
            }
            set
            {
                _HeightDeviationC6 = value;
            }
        }

        [Category("Anti Gravity"),
        Description("Slope of the pull past HeightDeviationC2, down to -1.5 gravities."),
        DefaultValue(-0.003f)]
        public float HeightDeviationC7
        {
            get
            {
                return _HeightDeviationC7;
            }
            set
            {
                _HeightDeviationC7 = value;
            }
        }

        #endregion
    }
}
