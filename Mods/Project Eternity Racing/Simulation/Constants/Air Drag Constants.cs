using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Quadratic drag on the simulation axes: forward, right, up.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class AirDragConstants
    {
        private float _ForwardDragCoefficient = 0.00085f;
        private float _RightDragCoefficient = 0.00483021f;
        private float _UpDragCoefficient = 0.00487377f;

        public AirDragConstants()
        {
        }

        public AirDragConstants(BinaryReader BR)
        {
            _ForwardDragCoefficient = BR.ReadSingle();
            _RightDragCoefficient = BR.ReadSingle();
            _UpDragCoefficient = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_ForwardDragCoefficient);
            BW.Write(_RightDragCoefficient);
            BW.Write(_UpDragCoefficient);
        }

        #region Properties

        [Category("Air Drag"),
        Description("Drag along the nose. With the thrust force, it sets the top speed."),
        DefaultValue(0.00085f)]
        public float ForwardDragCoefficient
        {
            get
            {
                return _ForwardDragCoefficient;
            }
            set
            {
                _ForwardDragCoefficient = value;
            }
        }

        [Category("Air Drag"),
        Description("Drag across the ship. Higher values slide less sideways."),
        DefaultValue(0.00483021f)]
        public float RightDragCoefficient
        {
            get
            {
                return _RightDragCoefficient;
            }
            set
            {
                _RightDragCoefficient = value;
            }
        }

        [Category("Air Drag"),
        Description("Drag along the ship's up axis."),
        DefaultValue(0.00487377f)]
        public float UpDragCoefficient
        {
            get
            {
                return _UpDragCoefficient;
            }
            set
            {
                _UpDragCoefficient = value;
            }
        }

        #endregion
    }
}
