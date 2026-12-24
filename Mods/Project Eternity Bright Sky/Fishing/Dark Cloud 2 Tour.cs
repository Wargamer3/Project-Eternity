using System;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What is held in the tent of Palm Brinks' square (SAVE_TOUR_INFO): three days out of ten, by turns the fishing contest and the fish races of the
    /// Finny Frenzy once the party knows both.
    /// </summary>
    public class DarkCloud2Tour
    {
        public enum Tours { None, Contest, Race }

        /// <summary>
        /// The scenes after which the contest and the races are held (s45's programs 510 and 520).
        /// </summary>
        public const int ContestFlag = 0x158;
        public const int RaceFlag = 0x1A8;

        private const int NoDay = -1;
        private const int PeriodDays = 10;
        private const int TourDays = 3;
        private const int CountLimit = 100;
        private const int HoursPerDay = 24;

        /// <summary>
        /// The day the tours are counted from, and the days, counted from it, the last one started and ended.
        /// </summary>
        private int BaseDay;
        private int StartDay;
        private int FinishDay;
        private bool IsRunning;
        private Tours Tour;

        /// <summary>
        /// The races the party took part in during this Finny Frenzy.
        /// </summary>
        public int RaceCount;

        public DarkCloud2Tour()
        {
            BaseDay = NoDay;
            StartDay = 0;
            FinishDay = 0;
            IsRunning = false;
            Tour = Tours.None;
            RaceCount = 0;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(BaseDay);
            BW.Write(StartDay);
            BW.Write(FinishDay);
            BW.Write(IsRunning);
            BW.Write((int)Tour);
            BW.Write(RaceCount);
        }

        public void Load(BinaryReader BR)
        {
            BaseDay = BR.ReadInt32();
            StartDay = BR.ReadInt32();
            FinishDay = BR.ReadInt32();
            IsRunning = BR.ReadBoolean();
            Tour = (Tours)BR.ReadInt32();
            RaceCount = BR.ReadInt32();
        }

        /// <summary>
        /// ForceBootTour: the scene that shows a tour to the party starts it.
        /// </summary>
        public void Start(int Day, Tours NewTour)
        {
            BaseDay = Day;
            StartDay = Day;
            FinishDay = Day - PeriodDays;
            IsRunning = true;
            Tour = NewTour;
            RaceCount = 0;
        }

        /// <summary>
        /// The tours of a party that knew the contest before they were counted start with its next days.
        /// </summary>
        public void StartCount(int Day)
        {
            if (BaseDay == NoDay)
            {
                BaseDay = Day;
                StartDay = 0;
                FinishDay = 0;
            }
        }

        /// <summary>
        /// CheckTourBoot, as the days pass. True when a new tour starts, whose entries and fish start anew.
        /// </summary>
        public bool Step(int Day, bool IsRaceKnown, bool IsContestKnown)
        {
            if (BaseDay == NoDay)
            {
                return false;
            }

            int Elapsed = Day - BaseDay;
            bool IsTourTime = Elapsed % PeriodDays < TourDays;
            if (IsRunning)
            {
                if (!IsTourTime)
                {
                    IsRunning = false;
                    FinishDay = Elapsed;
                }

                return false;
            }

            if (!IsTourTime || (StartDay <= FinishDay && FinishDay < StartDay + TourDays && Elapsed < StartDay + TourDays))
            {
                return false;
            }

            StartDay = Elapsed;
            IsRunning = true;
            RaceCount = 0;
            if (IsRaceKnown && Tour == Tours.Contest)
            {
                Tour = Tours.Race;
            }
            else if (IsRaceKnown || IsContestKnown)
            {
                Tour = Tours.Contest;
            }
            else
            {
                Tour = Tours.None;
            }

            return true;
        }

        /// <summary>
        /// FinishTour: the party leaves, the next one is held in some days.
        /// </summary>
        public void Finish(int Day)
        {
            FinishDay = Day - BaseDay;
            IsRunning = false;
            RaceCount = 0;
        }

        public void AddRace()
        {
            RaceCount = Math.Min(RaceCount + 1, CountLimit);
        }

        public Tours GetTour()
        {
            return Tour;
        }

        /// <summary>
        /// MakeMenuTopic: the hours until what is held now ends.
        /// </summary>
        public int GetHoursLeft(int Day, float Hour)
        {
            return (TourDays - (Day - BaseDay) % PeriodDays) * HoursPerDay - (int)Hour;
        }

        /// <summary>
        /// GetSquareEvent: what is held now.
        /// </summary>
        public Tours GetRunningTour()
        {
            if (!IsRunning)
            {
                return Tours.None;
            }

            return Tour;
        }
    }
}
