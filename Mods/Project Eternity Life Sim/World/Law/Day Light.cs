namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // When the people of a town see well, and when they expect to be left alone in their homes.
    public static class DayLight
    {
        private const double FirstHour = 6d;
        private const double LastHour = 21d;

        public static bool IsDay(double Hour)
        {
            return Hour >= FirstHour && Hour < LastHour;
        }
    }
}
