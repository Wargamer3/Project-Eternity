using System.Collections.Generic;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The time lapses slowing the race down. The world's time dilation is the product of their factors, and the race runs its frame time through it.
    /// </summary>
    public class RaceTimeDilators
    {
        private readonly TimeLapseSettings Settings;
        public readonly List<TimeDilator> ListTimeDilator;
        /// <summary>
        /// The share of real time the race advances by, 1 when no time lapse runs.
        /// </summary>
        public float WorldTimeDilation { get; private set; } = 1f;

        public RaceTimeDilators(TimeLapseSettings Settings)
        {
            this.Settings = Settings;

            ListTimeDilator = new List<TimeDilator>();
        }

        public void FireTimeDilator(Vehicule DilatorOwner)
        {
            ListTimeDilator.Add(new TimeDilator(Settings, DilatorOwner));
        }

        public void Update(float DeltaTime)
        {
            WorldTimeDilation = 1f;
            for (int T = ListTimeDilator.Count - 1; T >= 0; --T)
            {
                TimeDilator ActiveTimeDilator = ListTimeDilator[T];
                ActiveTimeDilator.Update(DeltaTime);
                if (ActiveTimeDilator.State == TimeDilator.TimeDilatorStates.Finished)
                {
                    ListTimeDilator.RemoveAt(T);
                    continue;
                }

                WorldTimeDilation *= ActiveTimeDilator.LocalTimeDilation;
            }
        }
    }
}
