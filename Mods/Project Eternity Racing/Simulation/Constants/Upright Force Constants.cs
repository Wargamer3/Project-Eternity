using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Upward push given by steering while the ship is upside down.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class UprightForceConstants
    {
        private float _UprightForce = 150000f;

        public UprightForceConstants()
        {
        }

        public UprightForceConstants(BinaryReader BR)
        {
            _UprightForce = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_UprightForce);
        }

        #region Properties

        [Category("Upright Force"),
        Description("Upward force at full steering while upside down."),
        DefaultValue(150000f)]
        public float UprightForce
        {
            get
            {
                return _UprightForce;
            }
            set
            {
                _UprightForce = value;
            }
        }

        #endregion
    }
}
