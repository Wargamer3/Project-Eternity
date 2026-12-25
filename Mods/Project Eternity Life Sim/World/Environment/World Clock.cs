using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Advance))]
    public class WorldClock
    {
        internal WorldWeather Weather;
        // The weather a replayed playtest was recorded in. It wins over every zone while set and is never saved.
        public TimePeriod PlaytestWeather;
        public double Hour = 12;
        public int Day;
        // The hours of the world gone by since it opened. Unlike the day and the hour, which start over with the calendar, they only go forward: what lasts some hours counts on them.
        public double HoursPassed;
        public float HoursInDay = 24;
        public float Multiplier = 1;
        public EnvironmentManager.TimeLoopTypes Loop = EnvironmentManager.TimeLoopTypes.FirstDay;
        public bool Stopped;
        public bool SpeedUp;
        public static bool Rushing;
        // Off is one game minute per real second. On is the map multiplier, one game hour per real second at 1x.
        const float NormalPace = 1f / 60f;
        public float Pace = NormalPace;
        bool Ready;
        double FinalFramePace;

        public double HoursElapsed(double Seconds)
        {
            if (!double.IsFinite(Seconds) || Seconds < 0d)
            {
                throw new System.ArgumentOutOfRangeException(nameof(Seconds));
            }
        
            if (!float.IsFinite(Multiplier) || Multiplier < 0f || !float.IsFinite(Pace) || Pace < 0f)
            {
                throw new System.InvalidOperationException("Clock pace and multiplier must be finite and non-negative.");
            }
        
            if (Stopped)
            {
                return Seconds * FinalFramePace;
            }
            else
            {
                return Seconds * Multiplier * Pace;
            }
        }

        // Opens the world at StartHour instead of the hour its map begins at.
        public void StartAt(double StartHour)
        {
            Hour = StartHour;
            Ready = true;
        }

        public void Read(EnvironmentManager Source)
        {
            if (Source == null)
            {
                return;
            }

            if (!Ready)
            {
                Hour = Source.TimeStart;
                Ready = true;
            }

            if (Source.HoursInDay > 0f)
            {
                HoursInDay = Source.HoursInDay;
            }

            Multiplier = Source.TimeMultiplier;
            Loop = Source.TimeLoopType;
        }

        public void Advance(double Seconds, int LastDay)
        {
            FinalFramePace = 0d;
            SpeedUp = PictureOptions.FastTime;
            Rushing = SpeedUp || Multiplier > 1f;
            if (SpeedUp)
            {
                Pace = 1f;
            }
            else
            {
                Pace = NormalPace;
            }
            if (Stopped)
            {
                return;
            }

            if (HoursInDay <= 0f)
            {
                HoursInDay = 24f;
            }

            double Hours = Seconds * Multiplier * Pace;
            Hour += Hours;
            HoursPassed += Hours;
            int Guard = 0;
            while (Hour >= HoursInDay && Guard < 10000)
            {
                Guard++;
                Hour -= HoursInDay;
                if (!NextDay(LastDay))
                {
                    // This frame can reach the calendar limit partway through its elapsed time.
                    if (Seconds > 0d)
                    {
                        FinalFramePace = System.Math.Max(0d, Seconds * Multiplier * Pace - Hour) / Seconds;
                    }
                    else
                    {
                        FinalFramePace = 0d;
                    }
                    HoursPassed -= Hour;
                    Stopped = true;
                    Hour = HoursInDay;
                    return;
                }
            }
        }

        public int LastDayIndex(IList<TimePeriod> Periods)
        {
            int Last = 0;
            if (Periods == null)
            {
                return Last;
            }

            for (int P = 0; P < Periods.Count; P++)
            {
                if (Periods[P] == null)
                {
                    continue;
                }

                int Start = (int)Periods[P].DayStart;
                if (Start > Last)
                {
                    Last = Start;
                }
            }

            return Last;
        }

        public bool NextDay(int Last)
        {
            if (Loop == EnvironmentManager.TimeLoopTypes.Stop)
            {
                if (Day >= Last)
                {
                    return false;
                }

                Day++;
                return true;
            }

            if (Loop == EnvironmentManager.TimeLoopTypes.LastDay)
            {
                if (Day < Last)
                {
                    Day++;
                }

                return true;
            }

            Day++;
            if (Day > Last)
            {
                Day = 0;
            }

            return true;
        }
    }
}
