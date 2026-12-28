using System;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What a sorcerer learns from what they do, in the world and on the boards. Every level asks for as much.
    /// </summary>
    public static class Experience
    {
        public const int HighestLevel = 20;
        public const int LevelEXP = 100;
        private const int WonMatchEXP = 40;
        private const int LostMatchEXP = 15;
        // A duel is a short match.
        private const int WonDuelEXP = 25;
        private const int LostDuelEXP = 10;
        // For a creature of the level of the sorcerer, then for each level above it or below it.
        private const int CreatureEXP = 10;
        private const int StrongerCreatureEXP = 5;
        private const int WeakerCreatureEXP = 3;
        private const int LeastCreatureEXP = 1;
        private const int MostCreatureEXP = 40;

        public static int GetMatchEXP(bool IsDuel, bool IsWon)
        {
            if (IsDuel && IsWon)
            {
                return WonDuelEXP;
            }

            if (IsDuel)
            {
                return LostDuelEXP;
            }

            if (IsWon)
            {
                return WonMatchEXP;
            }

            return LostMatchEXP;
        }

        // For one that was beaten or captured.
        public static int GetCreatureEXP(int CreatureLevel, int SorcererLevel)
        {
            int LevelDifference = CreatureLevel - SorcererLevel;
            int Gain = CreatureEXP + LevelDifference * StrongerCreatureEXP;
            if (LevelDifference < 0)
            {
                Gain = CreatureEXP + LevelDifference * WeakerCreatureEXP;
            }

            return Math.Clamp(Gain, LeastCreatureEXP, MostCreatureEXP);
        }
    }
}
