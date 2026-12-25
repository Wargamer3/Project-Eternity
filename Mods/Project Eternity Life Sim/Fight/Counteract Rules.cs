using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The counteract rules: what a counteract check of a degree counteracts, and the rank and DC of an effect known only by the level of the creature it came from.
    public static class CounteractRules
    {
        // The table grows by as much for each of its last levels.
        private const int DifficultyPerLevelPastTable = 2;
        private static readonly int[] ArrayDifficultyByLevel = new int[] { 14, 15, 16, 18, 19, 20, 22, 23, 24, 26, 27, 28, 30, 31, 32, 34, 35, 36, 38, 39, 40, 42, 44, 46, 48, 50 };

        // A critical success counteracts an effect up to 3 ranks higher, a success up to 1 rank higher, a failure a lower rank, and a critical failure nothing.
        public static bool Counteracts(StrikeDegree Degree, int CounteractRank, int TargetRank)
        {
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    return TargetRank <= CounteractRank + 3;

                case StrikeDegree.Success:
                    return TargetRank <= CounteractRank + 1;

                case StrikeDegree.Failure:
                    return TargetRank < CounteractRank;

                default:
                    return false;
            }
        }

        // An effect that is not a spell counteracts and is counteracted at half its level, rounded up.
        public static int GetCreatureCounteractRank(int Level)
        {
            return Math.Max(0, (Level + 1) / 2);
        }

        // The DC of an effect by its level, for an effect without its own DC.
        public static int GetLevelDifficulty(int Level)
        {
            int LastLevel = ArrayDifficultyByLevel.Length - 1;
            if (Level > LastLevel)
            {
                return ArrayDifficultyByLevel[LastLevel] + (Level - LastLevel) * DifficultyPerLevelPastTable;
            }

            return ArrayDifficultyByLevel[Math.Max(0, Level)];
        }
    }
}
