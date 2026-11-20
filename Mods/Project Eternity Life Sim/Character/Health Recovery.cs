using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class PlayerCharacter
    {
        double RecoveryRemainder;
        double MealRecoveryRemaining;
        internal double SleepingSeconds;

        internal bool CanRecoverHealth => !Incapacitated && MaxHP > 0 && DungeonMind == null && !DungeonPose && !IsInCombat;

        internal void AdvanceHealthRecovery(double GameHours, bool Sleeping)
        {
            if (!double.IsFinite(GameHours) || GameHours < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(GameHours));
            }
        
            if (!CanRecoverHealth || CurrentHP >= MaxHP)
            {
                if (CurrentHP >= MaxHP)
                {
                    RecoveryRemainder = 0d;
                }
        
                return;
            }
        
            double Happiness = Motives.Happiness(this) / 100d;
            double Rate;
            if (Sleeping)
            {
                Rate = 0.05d + 0.10d * Happiness;
            }
            else
            {
                Rate = 0.01d + 0.02d * Happiness;
            }
            RestoreHealth(MaxHP * Rate * GameHours);
        }

        internal void AdvanceMealRecovery(double GameHours)
        {
            if (!double.IsFinite(GameHours) || GameHours < 0d)
            {
                throw new ArgumentOutOfRangeException(nameof(GameHours));
            }
        
            MealRecoveryRemaining = Math.Max(0d, MealRecoveryRemaining - GameHours);
            if (MealRecoveryRemaining < 0.000000001d)
            {
                MealRecoveryRemaining = 0d;
            }
        }

        internal double SecondsUntilHealed()
        {
            if (CurrentHP >= MaxHP)
            {
                return 0d;
            }
        
            double Rate = (0.05d + 0.10d * Motives.Happiness(this) / 100d) * MaxHP * RecoveryHours(1d);
            if (CanRecoverHealth && Rate > 0d)
            {
                return (MaxHP - CurrentHP - RecoveryRemainder) / Rate;
            }
            else
            {
                return double.PositiveInfinity;
            }
        }

        internal void RecoverFromMeal()
        {
            if (!CanRecoverHealth || CurrentHP >= MaxHP || MealRecoveryRemaining > 0d)
            {
                return;
            }
        
            RestoreHealth(MaxHP * 0.05d);
            MealRecoveryRemaining = 1d;
        }

        void RestoreHealth(double Amount)
        {
            RecoveryRemainder += Amount;
            double Whole = Math.Floor(RecoveryRemainder + 0.000000001d);
            int Restored = (int)Math.Min(MaxHP - CurrentHP, Whole);
            CurrentHP += Restored;
            RecoveryRemainder -= Restored;
            if (CurrentHP >= MaxHP)
            {
                RecoveryRemainder = 0d;
            }
        }

        internal double RecoveryHours(double Seconds)
        {
            WorldClock Clock;

            if (SharedMapContex != null)
            {
                if (SharedMapContex.RootMapContainer != null)
                {
                    Clock = SharedMapContex.RootMapContainer.Clock;
                }
                else
                {
                    Clock = null;
                }
            }
            else
            {
                Clock = null;
            }
            if (Clock == null)
            {
                return Seconds / 60d;
            }
            else
            {
                return Clock.HoursElapsed(Seconds);
            }
        }
    }
}
