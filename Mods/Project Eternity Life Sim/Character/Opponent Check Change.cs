using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What becomes of the checks others make against a character for some actions, as a failure to Grapple it that is always a critical one.
    public sealed class OpponentCheckChange
    {
        private const int DayRounds = 14400;
        private const double DayHours = 24d;

        private readonly List<string> ListActionName;
        private readonly List<string> ListRolledDegree;
        private readonly StrikeDegree FinalDegree;
        // The ability it spends, once a day. Empty for one that changes every check.
        private readonly string DailyUseName;

        // ActionNames and RolledDegrees: separated by |.
        public OpponentCheckChange(string ActionNames, string RolledDegrees, StrikeDegree FinalDegree, string DailyUseName)
        {
            ListActionName = new List<string>(ActionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            ListRolledDegree = new List<string>(RolledDegrees.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            this.FinalDegree = FinalDegree;
            this.DailyUseName = DailyUseName;
        }

        // The degree of the check against the character, which spends the ability of the day when it changes.
        public StrikeDegree GetDegree(PlayerCharacter Defender, string ActionName, StrikeDegree RolledDegree)
        {
            if (!ListActionName.Contains(ActionName) || !ListRolledDegree.Contains(RolledDegree.ToString()))
            {
                return RolledDegree;
            }

            if (DailyUseName.Length > 0)
            {
                if (Defender.Combat.HasAbilityCooldown(DailyUseName))
                {
                    return RolledDegree;
                }

                Defender.Combat.StartAbilityCooldown(DailyUseName, DayRounds, DayHours);
            }

            return FinalDegree;
        }
    }
}
