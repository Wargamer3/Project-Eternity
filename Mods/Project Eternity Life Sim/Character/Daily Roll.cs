using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a day decides at random, the same each time it is asked until the next day, so nothing has to be kept.
    public static class DailyRoll
    {
        private const double DayHours = 24d;
        private const uint FirstHash = 2166136261;
        private const uint HashFactor = 16777619;
        private const uint FirstMixFactor = 2246822507;
        private const uint SecondMixFactor = 3266489909;

        // The result of the day the hour of the world is in, from 1 to the number of results. RollName: what is decided, and for whom.
        public static int GetResult(string RollName, double WorldHour, int ResultCount)
        {
            uint Hash = FirstHash;
            string DayText = RollName + "/" + Convert.ToInt64(Math.Floor(WorldHour / DayHours));
            foreach (char DayCharacter in DayText)
            {
                Hash = (Hash ^ DayCharacter) * HashFactor;
            }

            // Without this, two names that differ by one letter never give the same result.
            Hash = (Hash ^ (Hash >> 16)) * FirstMixFactor;
            Hash = (Hash ^ (Hash >> 13)) * SecondMixFactor;
            Hash ^= Hash >> 16;
            return Convert.ToInt32(Hash % Convert.ToUInt32(ResultCount)) + 1;
        }
    }
}
