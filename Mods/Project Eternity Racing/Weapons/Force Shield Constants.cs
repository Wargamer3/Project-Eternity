using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The size of this ship's barrier force shield. The shield is a box on the ship's axes, centered on its body. Its half length and half width
    /// are twice the collision cylinder's radius, its half height twice the cylinder's half height, each times its scale here.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class ForceShieldConstants
    {
        private float _ForwardScale = 1f;
        private float _RightScale = 1f;
        private float _UpScale = 1f;

        public ForceShieldConstants()
        {
        }

        public ForceShieldConstants(BinaryReader BR)
        {
            _ForwardScale = BR.ReadSingle();
            _RightScale = BR.ReadSingle();
            _UpScale = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_ForwardScale);
            BW.Write(_RightScale);
            BW.Write(_UpScale);
        }

        #region Properties

        [Category("Force Shield"),
        Description("Scale of the shield's half length along the ship's forward axis, against twice the collision cylinder's radius."),
        DefaultValue(1f)]
        public float ForwardScale
        {
            get
            {
                return _ForwardScale;
            }
            set
            {
                _ForwardScale = value;
            }
        }

        [Category("Force Shield"),
        Description("Scale of the shield's half width along the ship's right axis, against twice the collision cylinder's radius."),
        DefaultValue(1f)]
        public float RightScale
        {
            get
            {
                return _RightScale;
            }
            set
            {
                _RightScale = value;
            }
        }

        [Category("Force Shield"),
        Description("Scale of the shield's half height along the ship's up axis, against twice the collision cylinder's half height."),
        DefaultValue(1f)]
        public float UpScale
        {
            get
            {
                return _UpScale;
            }
            set
            {
                _UpScale = value;
            }
        }

        #endregion
    }
}
