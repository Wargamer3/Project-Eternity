using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Sideways push of the roll input. It turns the velocity toward the ship's right or left without making it faster.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class LateralForceConstants
    {
        private float _LateralForce = 11000f;

        public LateralForceConstants()
        {
        }

        public LateralForceConstants(BinaryReader BR)
        {
            _LateralForce = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_LateralForce);
        }

        #region Properties

        [Category("Lateral Force"),
        Description("Sideways velocity change per second at full roll and top speed. It scales with the speed."),
        DefaultValue(11000f)]
        public float LateralForce
        {
            get
            {
                return _LateralForce;
            }
            set
            {
                _LateralForce = value;
            }
        }

        #endregion
    }
}
