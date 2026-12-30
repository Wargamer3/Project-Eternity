using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How long people really talk for the minutes the rules ask for.
    public static class ConversationTime
    {
        // The world goes on by a minute each second.
        private const double SecondsPerMinute = 1d;
        private const double ShortestSeconds = .4d;
        private const double WholePercent = 100d;

        public static double GetSeconds(double Minutes, int TimePercent)
        {
            return Math.Max(ShortestSeconds, Minutes * TimePercent / WholePercent * SecondsPerMinute);
        }
    }
}
