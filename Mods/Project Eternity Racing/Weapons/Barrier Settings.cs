using System.Globalization;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The barrier's force shield settings, read from the Barrier section of the racing weapons ini. Speeds are in simulation units and times in seconds.
    /// </summary>
    public class BarrierSettings
    {
        /// <summary>
        /// The shield fades in over this time.
        /// </summary>
        public readonly float BuildTime;
        /// <summary>
        /// Once built, the shield holds for this time.
        /// </summary>
        public readonly float BarrierLife;
        /// <summary>
        /// The shield fades out over this time.
        /// </summary>
        public readonly float DebuildTime;
        /// <summary>
        /// Extra speed a ship in the shield is pushed out with when it lies straight ahead of the shield owner's motion.
        /// </summary>
        public readonly float MaxPushOutSpeed;
        /// <summary>
        /// Combat points the owner earns when a ship touches the shield, at most once per hit credit interval for each ship.
        /// </summary>
        public readonly int CombatPoints;
        /// <summary>
        /// In seconds, read from milliseconds.
        /// </summary>
        public readonly float HitCreditInterval;

        /// <summary>
        /// The shield's look in the race effects file: the system that plays around its owner while it is built or up.
        /// </summary>
        public readonly string ShieldEffect;

        public BarrierSettings(Dictionary<string, string> DicValueByField)
        {
            BuildTime = ReadFloat(DicValueByField, "BuildTime");
            BarrierLife = ReadFloat(DicValueByField, "BarrierLife");
            DebuildTime = ReadFloat(DicValueByField, "DebuildTime");
            MaxPushOutSpeed = ReadFloat(DicValueByField, "MaxPushOutSpeed");
            CombatPoints = ReadInt(DicValueByField, "CombatPoints");
            HitCreditInterval = ReadFloat(DicValueByField, "HitCreditIntervalMS") / 1000f;
            ShieldEffect = DicValueByField["ShieldEffect"];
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
