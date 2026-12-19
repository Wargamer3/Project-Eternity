using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Sideways push of a barrel roll, toward the roll's side on the horizontal plane.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class BarrelRollForceConstants
    {
        private float _Force = 420000f;
        private float _Duration = 0.3f;

        public BarrelRollForceConstants()
        {
        }

        public BarrelRollForceConstants(BinaryReader BR)
        {
            _Force = BR.ReadSingle();
            _Duration = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Force);
            BW.Write(_Duration);
        }

        #region Properties

        [Category("Barrel Roll"),
        Description("Push at full forward speed with the velocity along the nose."),
        DefaultValue(420000f)]
        public float Force
        {
            get
            {
                return _Force;
            }
            set
            {
                _Force = value;
            }
        }

        [Category("Barrel Roll"),
        Description("Seconds the push lasts."),
        DefaultValue(0.3f)]
        public float Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        #endregion
    }
}
