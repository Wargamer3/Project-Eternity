using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A pair of wings a vehicle offers, which a craft can pick by name: the model part drawn for them and how they fly, as the original's wing profiles. Their thrust scale sets the thrust force by the thrust upgrade modifier per unit away from 1.
    /// Their maneuverability scales the turning weight, the steering torque and the sideways push of the roll,
    /// and their air resistance scales the forward drag, which moves the top speed. A bot's ship ignores its wings.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class WingPerformance
    {
        private string _Name = "";
        private string _ModelPart = "";
        private float _ThrustScale = 1f;
        private float _ManeuverabilityScale = 1f;
        private float _AirResistanceScale = 1f;

        public WingPerformance()
        {
        }

        public WingPerformance(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _ModelPart = BR.ReadString();
            _ThrustScale = BR.ReadSingle();
            _ManeuverabilityScale = BR.ReadSingle();
            _AirResistanceScale = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_ModelPart);
            BW.Write(_ThrustScale);
            BW.Write(_ManeuverabilityScale);
            BW.Write(_AirResistanceScale);
        }

        #region Properties

        [Category("Wings"),
        Description("The name the garage shows for these wings."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("Wings"),
        Description("The model part drawn for these wings, from the vehicle's part folder, as its category and file name without extension, such as Wings/A_wings_12. Empty draws none."),
        DefaultValue("")]
        public string ModelPart
        {
            get
            {
                return _ModelPart;
            }
            set
            {
                _ModelPart = value;
            }
        }

        [Category("Wings"),
        Description("Thrust force scale. Each unit away from 1 moves the thrust by the thrust upgrade modifier."),
        DefaultValue(1f)]
        public float ThrustScale
        {
            get
            {
                return _ThrustScale;
            }
            set
            {
                _ThrustScale = value;
            }
        }

        [Category("Wings"),
        Description("Scale of the turning weight, the steering torque and the sideways push of the roll."),
        DefaultValue(1f)]
        public float ManeuverabilityScale
        {
            get
            {
                return _ManeuverabilityScale;
            }
            set
            {
                _ManeuverabilityScale = value;
            }
        }

        [Category("Wings"),
        Description("Scale of the forward drag. Below 1, the ship keeps more speed and has a higher top speed."),
        DefaultValue(1f)]
        public float AirResistanceScale
        {
            get
            {
                return _AirResistanceScale;
            }
            set
            {
                _AirResistanceScale = value;
            }
        }

        #endregion
    }
}
