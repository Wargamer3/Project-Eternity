using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // People of the world who share an opinion of the household apart from their towns', such as a guild, a temple or a band of outlaws.
    public sealed class ReputationGroup
    {
        public string Name;
        public readonly ReputationScore Score;
        // The ids of its members in the town book.
        public readonly List<string> ListMemberId;

        public ReputationGroup(string Name)
        {
            this.Name = Name;
            Score = new ReputationScore();
            ListMemberId = new List<string>();
        }
    }
}
