using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// What an effect on the whole board brings to each team.
    /// </summary>
    public sealed class AITeamValues
    {
        private readonly Dictionary<int, long> DicValueByTeamIndex;

        public AITeamValues(SorcererStreetMap Map)
        {
            DicValueByTeamIndex = new Dictionary<int, long>();
            foreach (int TeamIndex in Map.DicTeam.Keys)
            {
                DicValueByTeamIndex.Add(TeamIndex, 0);
            }
        }

        public void AddValueAI(Player TeamMember, long Value)
        {
            DicValueByTeamIndex[TeamMember.TeamIndex] += Value;
        }

        /// <summary>
        /// What the team of the player gains over the opposing team that gains the most.
        /// </summary>
        public long GetLeadAI(Player TeamMember)
        {
            if (DicValueByTeamIndex.Count == 1)
            {
                return DicValueByTeamIndex[TeamMember.TeamIndex];
            }

            long BestOpposingValue = long.MinValue;
            foreach (KeyValuePair<int, long> ValueByTeamIndex in DicValueByTeamIndex)
            {
                if (ValueByTeamIndex.Key != TeamMember.TeamIndex)
                {
                    BestOpposingValue = Math.Max(BestOpposingValue, ValueByTeamIndex.Value);
                }
            }

            return DicValueByTeamIndex[TeamMember.TeamIndex] - BestOpposingValue;
        }
    }
}
