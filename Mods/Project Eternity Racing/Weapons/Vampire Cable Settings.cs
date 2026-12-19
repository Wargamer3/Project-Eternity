using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The vampire cable's own settings, read from the CableVampire section of the racing weapons ini. Its spears and rope use the cable's settings.
    /// The full retract pulls with a far stronger spring and ends the cable after its time. A hooked ship is drained for the drain time,
    /// then turns over the drain time divided by the transition rate before it becomes a vampire.
    /// </summary>
    public class VampireCableSettings
    {
        public readonly float FullRetractForceGoal;
        public readonly float FullRetractSpeed;
        public readonly float FullRetractTime;
        public readonly float ConversionDrainTime;
        public readonly float ConversionTransitionRate;
        /// <summary>
        /// Played at the spear as a second press starts the full retract. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string RetractSound;

        public VampireCableSettings(Dictionary<string, string> DicValueByField)
        {
            FullRetractForceGoal = ReadFloat(DicValueByField, "FullRetractForceGoal");
            FullRetractSpeed = ReadFloat(DicValueByField, "FullRetractSpeed");
            FullRetractTime = ReadFloat(DicValueByField, "FullRetractTime");
            ConversionDrainTime = ReadFloat(DicValueByField, "ConversionDrainTime");
            ConversionTransitionRate = ReadFloat(DicValueByField, "ConversionTransitionRate");
            RetractSound = DicValueByField["RetractSound"];
        }

        private static float ReadFloat(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }
    }
}
