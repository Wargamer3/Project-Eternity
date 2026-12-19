using System.IO;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Tumbles after hard impacts, the engine stall after an overcharged brake boost, and the stutter that follows both.
    /// A tumble lasts MinCrashTime at the threshold impulse, longer in proportion to the impulse, up to MaxCrashTime, which also caps the stall.
    /// </summary>
    [TypeConverter(typeof(SummaryObjectConverter))]
    public class CrashConstants
    {
        private float _MinCrashTime = 0.25f;
        private float _MaxCrashTime = 0.75f;
        private float _TumbleForceThreshold = 625000f;
        private float _StallTime = 0.5f;
        private float _StutterTime = 0f;

        public CrashConstants()
        {
        }

        public CrashConstants(BinaryReader BR)
        {
            _MinCrashTime = BR.ReadSingle();
            _MaxCrashTime = BR.ReadSingle();
            _TumbleForceThreshold = BR.ReadSingle();
            _StallTime = BR.ReadSingle();
            _StutterTime = BR.ReadSingle();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_MinCrashTime);
            BW.Write(_MaxCrashTime);
            BW.Write(_TumbleForceThreshold);
            BW.Write(_StallTime);
            BW.Write(_StutterTime);
        }

        #region Properties

        [Category("Crash"),
        Description("Seconds a tumble lasts at the threshold impulse."),
        DefaultValue(0.25f)]
        public float MinCrashTime
        {
            get
            {
                return _MinCrashTime;
            }
            set
            {
                _MinCrashTime = value;
            }
        }

        [Category("Crash"),
        Description("Longest tumble or stall, in seconds."),
        DefaultValue(0.75f)]
        public float MaxCrashTime
        {
            get
            {
                return _MaxCrashTime;
            }
            set
            {
                _MaxCrashTime = value;
            }
        }

        [Category("Crash"),
        Description("Impact impulse beyond which the ship tumbles."),
        DefaultValue(625000f)]
        public float TumbleForceThreshold
        {
            get
            {
                return _TumbleForceThreshold;
            }
            set
            {
                _TumbleForceThreshold = value;
            }
        }

        [Category("Crash"),
        Description("Seconds the engine stays off after an overcharged brake boost."),
        DefaultValue(0.5f)]
        public float StallTime
        {
            get
            {
                return _StallTime;
            }
            set
            {
                _StallTime = value;
            }
        }

        [Category("Crash"),
        Description("Seconds the hover and thrust cut in and out after a tumble or a stall."),
        DefaultValue(0f)]
        public float StutterTime
        {
            get
            {
                return _StutterTime;
            }
            set
            {
                _StutterTime = value;
            }
        }

        #endregion
    }
}
