using System.Runtime.CompilerServices;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PathfinderRangedCoverRule : RangedCoverRule
    {
        // Up to so many hidden points only give lesser cover.
        private const int LesserCoverPoints = 2;

        [ModuleInitializer]
        internal static void Register()
        {
            Active = new PathfinderRangedCoverRule();
        }

        // Greater cover with a single point left in sight, standard cover with about half of the body, and lesser cover with less hidden than that, as the knees behind a
        // very low wall.
        public override int GetObjectArmorBonus(int OpenPoints)
        {
            int HiddenPoints = SightBody.PointCount - OpenPoints;
            if (HiddenPoints == 0)
            {
                return 0;
            }

            if (HiddenPoints <= LesserCoverPoints)
            {
                return RangedCover.LesserCoverBonus;
            }

            if (OpenPoints == 1)
            {
                return StealthRules.GreaterCoverBonus;
            }

            return StealthRules.StandardCoverBonus;
        }

        public override int GetCreatureArmorBonus(int SizeDifference)
        {
            if (SizeDifference >= 2)
            {
                return 2;
            }
            return 1;
        }
    }
}
