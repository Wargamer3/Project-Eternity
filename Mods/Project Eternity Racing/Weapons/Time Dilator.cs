namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// A time lapse's slowdown of the world. Its time dilation eases from 1 down to the target over the slowdown time, holds the target for the dilated time,
    /// then eases back up to 1 over the speedup time. The owner's ship takes the same dilation as its own, so it keeps its real-time pace.
    /// The phase timers run in the world's dilated time.
    /// </summary>
    public class TimeDilator
    {
        public enum TimeDilatorStates { Slowdown, Dilated, Speedup, Finished }

        public readonly Vehicule DilatorOwner;
        private readonly TimeLapseSettings Settings;
        public TimeDilatorStates State { get; private set; }
        /// <summary>
        /// The factor this dilator puts on the world's time dilation, 1 when it slows nothing.
        /// </summary>
        public float LocalTimeDilation { get; private set; } = 1f;
        private float StateTimer = 0f;

        public TimeDilator(TimeLapseSettings Settings, Vehicule DilatorOwner)
        {
            this.Settings = Settings;
            this.DilatorOwner = DilatorOwner;

            State = TimeDilatorStates.Slowdown;
        }

        public void Update(float DeltaTime)
        {
            StateTimer += DeltaTime;

            switch (State)
            {
                case TimeDilatorStates.Slowdown:
                    UpdateSlowdown();
                    break;

                case TimeDilatorStates.Dilated:
                    if (StateTimer > Settings.DilatedTime)
                    {
                        SetState(TimeDilatorStates.Speedup);
                    }
                    break;

                case TimeDilatorStates.Speedup:
                    UpdateSpeedup();
                    break;
            }
        }

        /// <summary>
        /// The opacity of the time dilator's screen material for every ship (82C34518 in the Xbox 360 executable): it rises from 0 to 1 over the slowdown,
        /// holds 1 while dilated and falls back to 0 over the speedup. The original scales the slowdown and speedup by its adjust dilation scale, 1.
        /// </summary>
        public float GetScreenOpacity()
        {
            switch (State)
            {
                case TimeDilatorStates.Slowdown:
                    return StateTimer / Settings.SlowdownTime;

                case TimeDilatorStates.Dilated:
                    return 1f;

                case TimeDilatorStates.Speedup:
                    return 1f - StateTimer / Settings.SpeedupTime;

                default:
                    return 0f;
            }
        }

        private void UpdateSlowdown()
        {
            float TargetTimeDilation = Settings.TargetTimeDilation;
            if (StateTimer <= Settings.SlowdownTime)
            {
                SetLocalTimeDilation(TargetTimeDilation + (1f - TargetTimeDilation) / Settings.SlowdownTime * (Settings.SlowdownTime - StateTimer), true);
                return;
            }

            SetState(TimeDilatorStates.Dilated);
            SetLocalTimeDilation(TargetTimeDilation, false);
        }

        private void UpdateSpeedup()
        {
            float TargetTimeDilation = Settings.TargetTimeDilation;
            if (StateTimer <= Settings.SpeedupTime)
            {
                SetLocalTimeDilation(TargetTimeDilation + (1f - TargetTimeDilation) / Settings.SpeedupTime * StateTimer, true);
                return;
            }

            SetLocalTimeDilation(1f, false);
            SetState(TimeDilatorStates.Finished);
        }

        private void SetLocalTimeDilation(float NewLocalTimeDilation, bool ScalesOwnerVelocity)
        {
            LocalTimeDilation = NewLocalTimeDilation;
            DilatorOwner.Simulation.SetTimeDilation(NewLocalTimeDilation, ScalesOwnerVelocity);
        }

        private void SetState(TimeDilatorStates NewState)
        {
            State = NewState;
            StateTimer = 0f;
        }
    }
}
