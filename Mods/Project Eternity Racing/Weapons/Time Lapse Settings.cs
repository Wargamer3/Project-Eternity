using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The time lapse's own settings, read from the TimeLapse section of the racing weapons ini. Times are in seconds of the world's dilated time.
    /// </summary>
    public class TimeLapseSettings
    {
        /// <summary>
        /// The world's time dilation the slowdown reaches and holds.
        /// </summary>
        public readonly float TargetTimeDilation;
        /// <summary>
        /// The world's time dilation eases from 1 down to the target over this time.
        /// </summary>
        public readonly float SlowdownTime;
        /// <summary>
        /// The world's time dilation stays at the target for this time.
        /// </summary>
        public readonly float DilatedTime;
        /// <summary>
        /// The world's time dilation eases from the target back up to 1 over this time.
        /// </summary>
        public readonly float SpeedupTime;

        public TimeLapseSettings(Dictionary<string, string> DicValueByField)
        {
            TargetTimeDilation = ReadFloat(DicValueByField, "TargetTimeDilation");
            SlowdownTime = ReadFloat(DicValueByField, "SlowdownTime");
            DilatedTime = ReadFloat(DicValueByField, "DilatedTime");
            SpeedupTime = ReadFloat(DicValueByField, "SpeedupTime");
        }

        private static float ReadFloat(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }
    }
}
