using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The points a deed is worth and the opinion a number of points stands for.
    public static class ReputationTable
    {
        public const int LowestPoints = -50;
        public const int HighestPoints = 50;

        private const int MinorPoints = 1;
        private const int ModeratePoints = 2;
        private const int MajorPoints = 5;

        // From the best to the worst.
        private static readonly List<ReputationTier> ListTier = new List<ReputationTier>()
        {
            new ReputationTier(ReputationTier.Tiers.Revered, 30, MajorPoints, ModeratePoints, 2),
            new ReputationTier(ReputationTier.Tiers.Admired, 15, MajorPoints, MinorPoints, 1),
            new ReputationTier(ReputationTier.Tiers.Liked, 5, ModeratePoints, MinorPoints, 1),
            new ReputationTier(ReputationTier.Tiers.Ignored, -4, MinorPoints, MinorPoints, 0),
            new ReputationTier(ReputationTier.Tiers.Disliked, -14, MinorPoints, ModeratePoints, -1),
            new ReputationTier(ReputationTier.Tiers.Hated, -29, MinorPoints, MajorPoints, -1),
            new ReputationTier(ReputationTier.Tiers.Hunted, LowestPoints, ModeratePoints, MajorPoints, -2),
        };

        public static ReputationTier GetTier(int Points)
        {
            foreach (ReputationTier ActiveTier in ListTier)
            {
                if (Points >= ActiveTier.LowestPoints)
                {
                    return ActiveTier;
                }
            }

            return ListTier[ListTier.Count - 1];
        }

        public static int GetDeedPoints(ReputationDeeds Deed)
        {
            switch (Deed)
            {
                case ReputationDeeds.MinorFavor:
                    return MinorPoints;

                case ReputationDeeds.ModerateFavor:
                    return ModeratePoints;

                case ReputationDeeds.MajorFavor:
                    return MajorPoints;

                case ReputationDeeds.MinorDisservice:
                    return -MinorPoints;

                case ReputationDeeds.ModerateDisservice:
                    return -ModeratePoints;

                default:
                    return -MajorPoints;
            }
        }
    }
}
