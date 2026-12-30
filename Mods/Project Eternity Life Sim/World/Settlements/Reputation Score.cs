using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a town or another group thinks of the household. All its characters share the same points.
    public sealed class ReputationScore
    {
        public int Points;

        public ReputationScore()
        {
            Points = 0;
        }

        public ReputationTier.Tiers GetTier()
        {
            return ReputationTable.GetTier(Points).Tier;
        }

        public void SetPoints(int NewPoints)
        {
            Points = Math.Clamp(NewPoints, ReputationTable.LowestPoints, ReputationTable.HighestPoints);
        }

        public void ReceiveDeed(ReputationDeeds Deed)
        {
            int DeedPoints = ReputationTable.GetDeedPoints(Deed);
            if (ReputationTable.GetTier(Points).IsChangedBy(DeedPoints))
            {
                SetPoints(Points + DeedPoints);
            }
        }

        public string GetLabel()
        {
            return GetTier() + " (" + Points + ")";
        }
    }
}
