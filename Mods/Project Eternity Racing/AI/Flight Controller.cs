using System;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// PID controller. The integral sums error times timestep over the last MemoryLength recorded errors,
    /// the derivative compares the last two errors.
    /// </summary>
    public class FlightController
    {
        public const int MaximumMemoryLength = 16;

        private readonly float ProportionalGain;
        private readonly float IntegralGain;
        private readonly float DerivativeGain;
        private readonly float[] ArrayError;
        private readonly float[] ArrayTimestep;
        private int MemoryLength;
        private int CurrentIndex;
        private int PreviousIndex;
        private int ErrorsRecorded;
        private float CurrentIntegral;

        public FlightController(float ProportionalGain, float IntegralGain, float DerivativeGain, int MemoryLength)
        {
            this.ProportionalGain = ProportionalGain;
            this.IntegralGain = IntegralGain;
            this.DerivativeGain = DerivativeGain;

            ArrayError = new float[MaximumMemoryLength];
            ArrayTimestep = new float[MaximumMemoryLength];

            SetMemoryLength(MemoryLength);
        }

        public void SetMemoryLength(int NewMemoryLength)
        {
            MemoryLength = Math.Clamp(NewMemoryLength, 1, MaximumMemoryLength);
            Clear();
        }

        public void Clear()
        {
            CurrentIndex = -1;
            PreviousIndex = -1;
            ErrorsRecorded = 0;
            CurrentIntegral = 0f;

            Array.Clear(ArrayError);
            Array.Clear(ArrayTimestep);
        }

        /// <summary>
        /// Once the memory is full, the oldest error leaves the integral before the new one takes its place.
        /// </summary>
        public void Record(float Error, float Timestep)
        {
            PreviousIndex = CurrentIndex;
            CurrentIndex = (CurrentIndex + 1) % MemoryLength;

            if (ErrorsRecorded >= MemoryLength)
            {
                CurrentIntegral -= ArrayError[CurrentIndex] * ArrayTimestep[CurrentIndex];
            }

            ArrayError[CurrentIndex] = Error;
            ArrayTimestep[CurrentIndex] = Timestep;
            CurrentIntegral += Error * Timestep;
            ErrorsRecorded = Math.Min(ErrorsRecorded + 1, MemoryLength);
        }

        public float GetError()
        {
            if (ErrorsRecorded == 0)
            {
                return 0f;
            }

            return ArrayError[CurrentIndex];
        }

        public float GetErrorIntegral()
        {
            return CurrentIntegral;
        }

        public float GetErrorDerivative()
        {
            if (ErrorsRecorded < 2)
            {
                return 0f;
            }

            if (ArrayTimestep[CurrentIndex] > 0.001f)
            {
                return (ArrayError[CurrentIndex] - ArrayError[PreviousIndex]) / ArrayTimestep[CurrentIndex];
            }

            return 999999f;
        }

        public float GetOutput()
        {
            return ProportionalGain * GetError() + IntegralGain * GetErrorIntegral() + DerivativeGain * GetErrorDerivative();
        }
    }
}
