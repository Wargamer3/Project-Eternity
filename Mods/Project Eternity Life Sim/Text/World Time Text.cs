using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A length of time of the world as the interface writes it: in days, hours or minutes, the largest that fits.
    public static class WorldTimeText
    {
        private const double HoursPerDay = 24d;
        private const double MinutesPerHour = 60d;

        // A part of a minute counts as a whole one, so that something about to end never shows 0.
        public static string GetText(double Hours)
        {
            int Minutes = Math.Max(1, Convert.ToInt32(Math.Ceiling(Hours * MinutesPerHour - .001d)));
            if (Minutes < MinutesPerHour * 2d && Minutes != MinutesPerHour)
            {
                return GetAmount(Minutes, "minute");
            }

            int WholeHours = Convert.ToInt32(Math.Round(Minutes / MinutesPerHour));
            if (WholeHours <= HoursPerDay * 2d)
            {
                return GetAmount(WholeHours, "hour");
            }

            return GetAmount(Convert.ToInt32(Math.Round(WholeHours / HoursPerDay)), "day");
        }

        private static string GetAmount(int Amount, string Unit)
        {
            if (Amount == 1)
            {
                return "1 " + Unit;
            }

            return Amount + " " + Unit + "s";
        }
    }
}
