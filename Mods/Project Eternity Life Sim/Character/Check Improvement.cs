using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a character makes of its checks for some actions, as an Escape whose success is always a critical one.
    public sealed class CheckImprovement
    {
        private readonly List<string> ListActionName;
        private readonly List<string> ListRolledDegree;
        public readonly StrikeDegree FinalDegree;
        // The rank it must have with the skill it rolls. None for any check, an attack roll included.
        private readonly Proficiency.ProficiencyRanks MinimumRank;

        // ActionNames and RolledDegrees: separated by |.
        public CheckImprovement(string ActionNames, string RolledDegrees, StrikeDegree FinalDegree, Proficiency.ProficiencyRanks MinimumRank)
        {
            ListActionName = new List<string>(ActionNames.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            ListRolledDegree = new List<string>(RolledDegrees.Split('|', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
            this.FinalDegree = FinalDegree;
            this.MinimumRank = MinimumRank;
        }

        public bool Improves(string ActionName, Proficiency.ProficiencyRanks SkillRank, StrikeDegree RolledDegree)
        {
            return FinalDegree > RolledDegree && SkillRank >= MinimumRank && ListActionName.Contains(ActionName) && ListRolledDegree.Contains(RolledDegree.ToString());
        }
    }
}
