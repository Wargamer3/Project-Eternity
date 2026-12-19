using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Sets the clock, the weather and the random rolls a saved playtest replays with, so each run starts from the same conditions,
    // then gives the world its own hour, day, weather and rolls back. The hour can also be moved while a run plays.
    sealed class PlaytestPeriod
    {
        WorldClock Clock;
        double KeptHour;
        int KeptDay;
        Random KeptRandom;
        bool Applied;
        bool Seeded;

        public void Apply(WorldClock Clock, SavedNpcPlaytest Test)
        {
            Keep(Clock);
            if (Seeded)
            {
                RandomHelper.SetThreadRandom(new Random(Test.GetRandomSeed()));
            }
            else
            {
                KeptRandom = RandomHelper.SetThreadRandom(new Random(Test.GetRandomSeed()));
                Seeded = true;
            }
            Clock.Hour = Test.StartHour;
            Clock.Day = Test.StartDay;
            Clock.PlaytestWeather = null;
            if (Test.WeatherPreset >= 0)
            {
                Clock.PlaytestWeather = WorldWeather.PeriodFor(Test.WeatherPreset);
            }
            SkyFade.Reset();
        }

        // Moves the clock by whole hours around the day during a run. Release puts the world's own hour back.
        public void ShiftHour(WorldClock Clock, int Hours)
        {
            Keep(Clock);
            double Day = Clock.HoursInDay;
            Clock.Hour = ((Clock.Hour + Hours) % Day + Day) % Day;
            SkyFade.Reset();
        }

        void Keep(WorldClock Clock)
        {
            if (!Applied)
            {
                this.Clock = Clock;
                KeptHour = Clock.Hour;
                KeptDay = Clock.Day;
                Applied = true;
            }
        }

        public void Release()
        {
            if (Seeded)
            {
                RandomHelper.SetThreadRandom(KeptRandom);
                KeptRandom = null;
                Seeded = false;
            }
            if (!Applied)
            {
                return;
            }
            Clock.Hour = KeptHour;
            Clock.Day = KeptDay;
            Clock.PlaytestWeather = null;
            SkyFade.Reset();
            Applied = false;
        }
    }
}
