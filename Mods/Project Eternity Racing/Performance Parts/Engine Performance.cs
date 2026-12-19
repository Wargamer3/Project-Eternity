using System.IO;
using System.ComponentModel;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// An engine package a vehicle offers, which a craft can pick by name. Its thrust multiplier raises the thrust force by the thrust upgrade modifier per unit above 1,
    /// on top of the wings' thrust scale, and its anti-gravity multiplier scales the hover near the ground. A bot's ship keeps only the hover.
    /// The thruster color is the original's ThrusterColour, the GlowColour its thrusters, nozzle glows and thruster particles take: a linear color
    /// whose alpha multiplies it, so it can go above 1. Every default ship profile has EngineUpgrade_Level0.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class EnginePerformance
    {
        private string _Name = "";
        private float _ThrustMultiplier = 1f;
        private float _AntiGravityMultiplier = 1f;
        private float _ThrusterColorRed = 2f;
        private float _ThrusterColorGreen = 0.3f;
        private float _ThrusterColorBlue = 0.1f;
        private float _ThrusterColorAlpha = 1f;

        public EnginePerformance()
        {
        }

        public EnginePerformance(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _ThrustMultiplier = BR.ReadSingle();
            _AntiGravityMultiplier = BR.ReadSingle();
            _ThrusterColorRed = BR.ReadSingle();
            _ThrusterColorGreen = BR.ReadSingle();
            _ThrusterColorBlue = BR.ReadSingle();
            _ThrusterColorAlpha = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_ThrustMultiplier);
            BW.Write(_AntiGravityMultiplier);
            BW.Write(_ThrusterColorRed);
            BW.Write(_ThrusterColorGreen);
            BW.Write(_ThrusterColorBlue);
            BW.Write(_ThrusterColorAlpha);
        }

        /// <summary>
        /// The thruster color times its alpha, linear, as the original's materials multiply GlowColour by its alpha.
        /// </summary>
        public Vector3 GetThrusterGlow()
        {
            return new Vector3(_ThrusterColorRed, _ThrusterColorGreen, _ThrusterColorBlue) * _ThrusterColorAlpha;
        }

        #region Properties

        [Category("Engine"),
        Description("The name the garage shows for this engine."),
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

        [Category("Engine"),
        Description("Thrust force scale. Each unit above 1 adds the thrust upgrade modifier to the thrust, which raises the top speed with it."),
        DefaultValue(1f)]
        public float ThrustMultiplier
        {
            get
            {
                return _ThrustMultiplier;
            }
            set
            {
                _ThrustMultiplier = value;
            }
        }

        [Category("Engine"),
        Description("Scale of the hover push at and near the ground. Bots keep it too."),
        DefaultValue(1f)]
        public float AntiGravityMultiplier
        {
            get
            {
                return _AntiGravityMultiplier;
            }
            set
            {
                _AntiGravityMultiplier = value;
            }
        }

        [Category("Engine"),
        Description("Red of the thruster color, linear; it can go above 1."),
        DefaultValue(2f)]
        public float ThrusterColorRed
        {
            get
            {
                return _ThrusterColorRed;
            }
            set
            {
                _ThrusterColorRed = value;
            }
        }

        [Category("Engine"),
        Description("Green of the thruster color, linear; it can go above 1."),
        DefaultValue(0.3f)]
        public float ThrusterColorGreen
        {
            get
            {
                return _ThrusterColorGreen;
            }
            set
            {
                _ThrusterColorGreen = value;
            }
        }

        [Category("Engine"),
        Description("Blue of the thruster color, linear; it can go above 1."),
        DefaultValue(0.1f)]
        public float ThrusterColorBlue
        {
            get
            {
                return _ThrusterColorBlue;
            }
            set
            {
                _ThrusterColorBlue = value;
            }
        }

        [Category("Engine"),
        Description("Strength of the thruster color, which multiplies it."),
        DefaultValue(1f)]
        public float ThrusterColorAlpha
        {
            get
            {
                return _ThrusterColorAlpha;
            }
            set
            {
                _ThrusterColorAlpha = value;
            }
        }

        #endregion
    }
}
