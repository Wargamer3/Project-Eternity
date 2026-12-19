using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The smoke bomb's own settings, read from the SmokeScreen section of the racing weapons ini.
    /// Speeds are in simulation units and times in seconds. The smoke cloud's values come from the original game's particle system.
    /// </summary>
    public class SmokeScreenSettings
    {
        /// <summary>
        /// Speed of a bomb fired ahead, on top of its owner's velocity. The original weapon never sets it, so it is 0 there.
        /// </summary>
        public readonly float MuzzleVelocity;
        /// <summary>
        /// A fired bomb that touches nothing for this long goes away without smoke.
        /// </summary>
        public readonly float FlightTime;
        /// <summary>
        /// A bomb stays this long once it starts to smoke. The cloud it leaves lasts on its own.
        /// </summary>
        public readonly float SmokingTime;
        /// <summary>
        /// Combat points the owner earns for each other ship that comes near a smoking bomb, once per bomb.
        /// </summary>
        public readonly int CombatPoints;
        /// <summary>
        /// A ship whose center is within this squared distance of a smoking bomb, in simulation units, counts as caught in its smoke.
        /// </summary>
        public readonly float SmokingRadiusSquared;

        /// <summary>
        /// The smoke's look in the race effects file: the trail the bomb leaves in flight at the trail scale, and the smoke that plays where the cloud starts.
        /// </summary>
        public readonly string TrailEffect;
        public readonly float TrailEffectScale;
        public readonly string SmokeEffect;
        /// <summary>
        /// Played where a smoke bomb starts smoking. A cue of Content/Racing/Sounds named by its path without extension; empty plays nothing.
        /// </summary>
        public readonly string ActivateSound;

        public SmokeScreenSettings(Dictionary<string, string> DicValueByField)
        {
            MuzzleVelocity = ReadFloat(DicValueByField, "MuzzleVelocity");
            FlightTime = ReadFloat(DicValueByField, "FlightTime");
            SmokingTime = ReadFloat(DicValueByField, "SmokingTime");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            SmokingRadiusSquared = ReadFloat(DicValueByField, "SmokingRadiusSquared");
            TrailEffect = DicValueByField["TrailEffect"];
            TrailEffectScale = ReadFloat(DicValueByField, "TrailEffectScale");
            SmokeEffect = DicValueByField["SmokeEffect"];
            ActivateSound = DicValueByField["ActivateSound"];
        }

        private static float ReadFloat(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return float.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }

        private static int ReadInt(Dictionary<string, string> DicValueByField, string FieldName)
        {
            return int.Parse(DicValueByField[FieldName], CultureInfo.InvariantCulture);
        }
    }
}
