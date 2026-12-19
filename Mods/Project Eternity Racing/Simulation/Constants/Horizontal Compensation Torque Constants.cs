using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Torque that turns the ship's up toward the world's up when it is far from the ground.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class HorizontalCompensationTorqueConstants
    {
        private float _OrientationCompensationHeight = 1000f;
        private float _OrientationCompensationWeight = 0.5f;

        public HorizontalCompensationTorqueConstants()
        {
        }

        public HorizontalCompensationTorqueConstants(BinaryReader BR)
        {
            _OrientationCompensationHeight = BR.ReadSingle();
            _OrientationCompensationWeight = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_OrientationCompensationHeight);
            BW.Write(_OrientationCompensationWeight);
        }

        #region Properties

        [Category("Horizontal Compensation Torque"),
        Description("Height above the ground past which the ship levels with the world."),
        DefaultValue(1000f)]
        public float OrientationCompensationHeight
        {
            get
            {
                return _OrientationCompensationHeight;
            }
            set
            {
                _OrientationCompensationHeight = value;
            }
        }

        [Category("Horizontal Compensation Torque"),
        Description("Share of the pitching and rolling torques used to level the ship."),
        DefaultValue(0.5f)]
        public float OrientationCompensationWeight
        {
            get
            {
                return _OrientationCompensationWeight;
            }
            set
            {
                _OrientationCompensationWeight = value;
            }
        }

        #endregion
    }
}
