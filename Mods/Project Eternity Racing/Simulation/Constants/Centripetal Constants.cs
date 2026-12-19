using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// How fast the horizontal velocity turns toward the nose, and how much the ship rolls from that turn.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class CentripetalConstants
    {
        private float _TurningWeight = 1.4f;
        private float _CentripetalRollWeight = -0.00005f;

        public CentripetalConstants()
        {
        }

        public CentripetalConstants(BinaryReader BR)
        {
            _TurningWeight = BR.ReadSingle();
            _CentripetalRollWeight = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_TurningWeight);
            BW.Write(_CentripetalRollWeight);
        }

        #region Properties

        [Category("Centripetal"),
        Description("How fast the horizontal velocity turns toward the nose. Higher values slide less in turns."),
        DefaultValue(1.4f)]
        public float TurningWeight
        {
            get
            {
                return _TurningWeight;
            }
            set
            {
                _TurningWeight = value;
            }
        }

        [Category("Centripetal"),
        Description("Roll from the sideways change of the velocity, scaled by the rolling torque."),
        DefaultValue(-0.00005f)]
        public float CentripetalRollWeight
        {
            get
            {
                return _CentripetalRollWeight;
            }
            set
            {
                _CentripetalRollWeight = value;
            }
        }

        #endregion
    }
}
