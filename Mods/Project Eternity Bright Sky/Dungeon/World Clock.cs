using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The time of the world (CScene::TimeStep): it goes on while the party walks, and the scenes of the story may set it.
    /// </summary>
    public class WorldClock
    {
        private const double HoursPerTick = 0.00088;
        private const int HoursPerDay = 24;
        private const int StartHour = 12;

        /// <summary>
        /// GetNowVillagerTime: the hours the people of the maps are in their places of the night.
        /// </summary>
        private const int NightHour = 21;
        private const int NightEndHour = 6;

        /// <summary>
        /// The hours since the first day began.
        /// </summary>
        private double Hours;

        /// <summary>
        /// The Options' fast time.
        /// </summary>
        public bool IsFast;
        private const double FastRate = 1.5;

        public WorldClock()
        {
            Hours = StartHour;
            IsFast = false;
        }

        public void Step()
        {
            if (IsFast)
            {
                Hours += HoursPerTick * FastRate;
            }
            else
            {
                Hours += HoursPerTick;
            }
        }

        public int GetDay()
        {
            return (int)(Hours / HoursPerDay);
        }

        public float GetHour()
        {
            return (float)(Hours % HoursPerDay);
        }

        /// <summary>
        /// The hour of a scene, in the same day.
        /// </summary>
        public void SetHour(float Hour)
        {
            Hours = GetDay() * HoursPerDay + Hour % HoursPerDay;
        }

        public bool IsNight()
        {
            return GetHour() >= NightHour || GetHour() < NightEndHour;
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(Hours);
        }

        public void Load(BinaryReader BR)
        {
            Hours = BR.ReadDouble();
        }
    }
}
