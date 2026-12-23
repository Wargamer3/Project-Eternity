using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Counts the rounds of 6 seconds that go by with the time of the world.
    public sealed class WorldRoundCounter
    {
        public const double HoursPerRound = 6d / 3600d;

        // The hour of the world the rounds were counted up to.
        private double CountedHour;

        public WorldRoundCounter(double WorldHour)
        {
            CountedHour = WorldHour;
        }

        // The time up to that hour isn't counted, as in a fight, where turns count instead.
        public void SkipTo(double WorldHour)
        {
            CountedHour = WorldHour;
        }

        // The rounds that went by since the last count, up to a limit. The rest of a round is kept for the next count.
        public int CountRounds(double WorldHour, int MaxRounds)
        {
            double PassedRounds = Math.Floor((WorldHour - CountedHour) / HoursPerRound);
            if (PassedRounds <= 0d)
            {
                return 0;
            }

            CountedHour += PassedRounds * HoursPerRound;
            return Convert.ToInt32(Math.Min(PassedRounds, MaxRounds));
        }
    }
}
