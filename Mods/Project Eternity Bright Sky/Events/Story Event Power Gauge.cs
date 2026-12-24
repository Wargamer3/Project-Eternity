namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// CPowGage: the gauge of a shot of Spheda. It fills then empties until the player sets the power, then its cursor runs back to the impact zone,
    /// where a second press strikes the ball.
    /// </summary>
    public class StoryEventPowerGauge
    {
        public enum States { Idle, Start, Charge, ChargeSet, Impact, Judge }

        /// <summary>
        /// What the script reads of a shot: none yet, how far of the zone's middle the ball was struck (0 in the middle, 1 to 3 after it and -1 to -3
        /// before it), too late, or no power at all.
        /// </summary>
        public const int CodeNone = -10;
        private const int CodeLate = 4;
        private const int CodeNoPower = 5;
        private const int FullCount = 40;
        private const int LateCount = -7;
        private const int FirstSafeLevel = 2;
        private const int MinimumSafeLevel = 1;
        private const int MaximumSafeLevel = 6;
        private const float OuterZone = 1.5f;
        private const float InnerZone = 0.5f;

        private bool IsEmptying;
        public States State;
        public int Count;
        public float Power;
        public int SafeLevel;
        public int Code;

        public StoryEventPowerGauge()
        {
            Clear();
        }

        public void Clear()
        {
            Reset();
            SafeLevel = FirstSafeLevel;
        }

        /// <summary>
        /// _SPHIDA_RESET_POWGAGE.
        /// </summary>
        public void Reset()
        {
            IsEmptying = false;
            State = States.Idle;
            Count = 0;
            Power = 0f;
            Code = CodeNone;
        }

        public void Start()
        {
            State = States.Start;
        }

        /// <summary>
        /// The button: it sets the power, then strikes the ball.
        /// </summary>
        public void Trigger()
        {
            if (State == States.Charge)
            {
                State = States.ChargeSet;
            }
            else if (State == States.Impact)
            {
                State = States.Judge;
            }
        }

        public void SetSafeLevel(int NewSafeLevel)
        {
            SafeLevel = NewSafeLevel;
            if (SafeLevel < MinimumSafeLevel)
            {
                SafeLevel = MinimumSafeLevel;
            }

            if (SafeLevel > MaximumSafeLevel)
            {
                SafeLevel = MaximumSafeLevel;
            }
        }

        public void Step()
        {
            switch (State)
            {
                case States.Start:
                    Reset();
                    State = States.Charge;
                    StepCharge();
                    break;

                case States.Charge:
                    StepCharge();
                    break;

                case States.ChargeSet:
                    if (IsEmptying)
                    {
                        State = States.Impact;
                        StepImpact();
                    }
                    else
                    {
                        ++Count;
                        IsEmptying = Count >= FullCount;
                    }

                    break;

                case States.Impact:
                    StepImpact();
                    break;

                case States.Judge:
                    Code = GetStruckCode();
                    State = States.Idle;
                    break;
            }
        }

        private void StepCharge()
        {
            if (IsEmptying)
            {
                --Count;
            }
            else
            {
                ++Count;
            }

            Power = Count / (float)FullCount;
            if (Count >= FullCount)
            {
                IsEmptying = true;
            }

            if (IsEmptying && Count <= 0)
            {
                Code = CodeNoPower;
                State = States.Idle;
            }
        }

        private void StepImpact()
        {
            --Count;
            if (Count < LateCount)
            {
                Code = CodeLate;
                State = States.Idle;
            }
        }

        private int GetStruckCode()
        {
            if (Count == 0)
            {
                return 0;
            }

            int Side = -1;
            int Distance = Count;
            if (Count < 0)
            {
                Side = 1;
                Distance = -Count;
            }

            if (Distance <= InnerZone * SafeLevel)
            {
                return Side;
            }

            if (Distance <= OuterZone * SafeLevel)
            {
                return Side * 2;
            }

            return Side * 3;
        }
    }
}
