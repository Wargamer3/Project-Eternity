using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// How the ship behaves in a water volume: how strongly the water lifts its body, and how strongly the ship turns its up toward the world's up while it flies through the water.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class WaterConstants
    {
        private float _Buoyancy = 3f;
        private float _UprightTorque = 50000f;

        public WaterConstants()
        {
        }

        public WaterConstants(BinaryReader BR)
        {
            _Buoyancy = BR.ReadSingle();
            _UprightTorque = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Buoyancy);
            BW.Write(_UprightTorque);
        }

        #region Properties

        [Category("Water"),
        Description("Upward push on the body while its center is in a water volume, in gravities. Gravity still pulls the body down by one."),
        DefaultValue(3f)]
        public float Buoyancy
        {
            get
            {
                return _Buoyancy;
            }
            set
            {
                _Buoyancy = value;
            }
        }

        [Category("Water"),
        Description("Torque that turns the ship's up toward the world's up while it flies through a water volume, at full tilt."),
        DefaultValue(50000f)]
        public float UprightTorque
        {
            get
            {
                return _UprightTorque;
            }
            set
            {
                _UprightTorque = value;
            }
        }

        #endregion
    }
}
