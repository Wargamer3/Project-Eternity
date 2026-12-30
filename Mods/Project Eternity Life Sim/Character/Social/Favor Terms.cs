using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How hard the favor someone wants is to get, and how long the person who does it goes along with it.
    public sealed class FavorTerms
    {
        public int Difficulty;
        public double Hours;

        public void Clear()
        {
            Difficulty = 0;
            Hours = 0d;
        }

        // The hardest and the longest part of a favor made of several counts.
        public void Raise(int PartDifficulty, double PartHours)
        {
            if (Hours == 0d)
            {
                Difficulty = PartDifficulty;
            }

            Difficulty = Math.Max(Difficulty, PartDifficulty);
            Hours = Math.Max(Hours, PartHours);
        }
    }
}
