using System.Runtime.CompilerServices;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class PathfinderRangedCoverRule : RangedCoverRule
    {
        [ModuleInitializer]
        internal static void Register()
        {
            Active = new PathfinderRangedCoverRule();
        }

        public override int GetObjectArmorBonus(int OpenEdges)
        {
            if (OpenEdges == 1)
            {
                return 4;
            }
            return 2;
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
