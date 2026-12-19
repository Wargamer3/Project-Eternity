using System.Collections.Generic;
using System.Globalization;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// One pilot of a bot roster, the original's FIAIProfile: its callsign, the craft it drives, relative to Content/Racing/Crafts and without
    /// the extension, and its driver skill, aim and combativeness.
    /// </summary>
    public class RacingBotRosterPilot
    {
        public readonly string Callsign;
        public readonly string CraftPath;
        public readonly float DriverSkill;
        public readonly float AimingSkill;
        public readonly float Combativeness;

        public RacingBotRosterPilot(Dictionary<string, string> DicPilotValueByField)
        {
            Callsign = DicPilotValueByField["Callsign"];
            CraftPath = DicPilotValueByField["Craft"];
            DriverSkill = float.Parse(DicPilotValueByField["DriverSkill"], CultureInfo.InvariantCulture);
            AimingSkill = float.Parse(DicPilotValueByField["AimingSkill"], CultureInfo.InvariantCulture);
            Combativeness = float.Parse(DicPilotValueByField["Combativeness"], CultureInfo.InvariantCulture);
        }
    }
}
