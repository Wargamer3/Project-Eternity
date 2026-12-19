using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Holds the world clock at an hour chosen in the Environment tab so the sky, lamps and bake can be judged by day or night, then
    // gives the world its own hour and day back.
    sealed class DayPreview
    {
        WorldClock Clock;
        double KeptHour;
        int KeptDay;
        public bool Active;
        public float Hour;

        static float GetHoursInDay()
        {
            if (WorldStream.Slot != null && WorldStream.Slot.HoursInDay > 0f)
            {
                return WorldStream.Slot.HoursInDay;
            }
            return 24f;
        }

        public void Show(WorldClock Clock, float Hour)
        {
            if (!Active)
            {
                this.Clock = Clock;
                KeptHour = Clock.Hour;
                KeptDay = Clock.Day;
                Active = true;
            }
            float Day = GetHoursInDay();
            this.Hour = (Hour % Day + Day) % Day;
            Clock.Hour = this.Hour;
            SkyFade.Reset();
        }

        // Moves the previewed hour by whole hours, starting from the live hour when no preview is shown.
        public void Step(WorldClock Clock, int Step)
        {
            float Start = Hour;
            if (!Active)
            {
                Start = MathF.Round(Convert.ToSingle(Clock.Hour));
            }
            Show(Clock, Start + Step);
        }

        // Keeps the clock on the previewed hour while the world clock runs.
        public void Hold()
        {
            if (Active)
            {
                Clock.Hour = Hour;
            }
        }

        public void Release()
        {
            if (!Active)
            {
                return;
            }
            Clock.Hour = KeptHour;
            Clock.Day = KeptDay;
            SkyFade.Reset();
            Active = false;
        }

        public string GetLabel(WorldClock Clock)
        {
            if (Active)
            {
                return "Preview " + TownPerson.GetHourLabel(Hour);
            }
            return "Live " + TownPerson.GetHourLabel(Convert.ToSingle(Clock.Hour));
        }
    }
}
