using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(AdvanceMealRecovery), nameof(AdvanceHealthRecovery))]
    public sealed class CharacterHealthRecovery
    {
        // A creature at 0 HP that is not dying wakes with 1 HP after at least 10 minutes.
        const double WakingHours = 10d / 60d;

        private readonly PlayerCharacter Character;
        private double UnconsciousHours;
        private double RecoveryRemainder;
        private double MealRecoveryRemaining;
        internal double SleepingSeconds;

        private bool CanRecoverHealth => !Character.Combat.Incapacitated && Character.MaxHP > 0 && Character.DungeonMind == null && !Character.Movement.DungeonPose && !Character.Combat.IsInCombat;

        internal CharacterHealthRecovery(PlayerCharacter Character)
        {
            this.Character = Character;
        }

        internal void AdvanceHealthRecovery(double GameHours, bool Sleeping)
        {
            if (!CanRecoverHealth || Character.CurrentHP >= Character.MaxHP)
            {
                if (Character.CurrentHP >= Character.MaxHP)
                {
                    RecoveryRemainder = 0d;
                }

                return;
            }

            double Happiness = Motives.Happiness(Character) / 100d;
            double Rate;
            if (Sleeping)
            {
                Rate = 0.05d + 0.10d * Happiness;
            }
            else
            {
                Rate = 0.01d + 0.02d * Happiness;
            }
            RestoreHealth(Character.MaxHP * Rate * GameHours);
        }

        // Out of a fight, an unconscious creature that is neither dying nor dead wakes up with 1 HP once the time has passed.
        internal void AdvanceWaking(double GameHours)
        {
            if (Character.CurrentHP > 0 || Character.MaxHP <= 0 || Character.Combat.Dead || Character.Combat.Dying || Character.Combat.IsInCombat || Character.DungeonMind != null)
            {
                UnconsciousHours = 0d;
                return;
            }

            UnconsciousHours += GameHours;
            if (UnconsciousHours < WakingHours)
            {
                return;
            }

            UnconsciousHours = 0d;
            Character.Combat.KnockedOut = false;
            Character.Combat.HasBeenDying = false;
            Character.CurrentHP = 1;
            Character.Orders.RecoverFromIncapacitation();
            Character.Logs.AddLog(Character.Name + " wakes up with 1 HP.");
        }

        internal void AdvanceMealRecovery(double GameHours)
        {
            MealRecoveryRemaining = Math.Max(0d, MealRecoveryRemaining - GameHours);
            if (MealRecoveryRemaining < 0.000000001d)
            {
                MealRecoveryRemaining = 0d;
            }
        }

        internal double SecondsUntilHealed()
        {
            if (Character.CurrentHP >= Character.MaxHP)
            {
                return 0d;
            }

            double Rate = (0.05d + 0.10d * Motives.Happiness(Character) / 100d) * Character.MaxHP * RecoveryHours(1d);
            if (CanRecoverHealth && Rate > 0d)
            {
                return (Character.MaxHP - Character.CurrentHP - RecoveryRemainder) / Rate;
            }
            else
            {
                return double.PositiveInfinity;
            }
        }

        internal void RecoverFromMeal()
        {
            if (!CanRecoverHealth || Character.CurrentHP >= Character.MaxHP || MealRecoveryRemaining > 0d)
            {
                return;
            }

            RestoreHealth(Character.MaxHP * 0.05d);
            MealRecoveryRemaining = 1d;
        }

        void RestoreHealth(double Amount)
        {
            RecoveryRemainder += Amount;
            double Whole = Math.Floor(RecoveryRemainder + 0.000000001d);
            int Restored = Convert.ToInt32(Math.Min(Character.MaxHP - Character.CurrentHP, Whole));
            Character.CurrentHP += Restored;
            RecoveryRemainder -= Restored;
            if (Character.CurrentHP >= Character.MaxHP)
            {
                RecoveryRemainder = 0d;
            }
        }

        internal double RecoveryHours(double Seconds)
        {
            NavMapGameManager MapManager = Character.SharedMapContex.RootMapContainer;
            if (MapManager == null || MapManager.Clock == null)
            {
                return Seconds / 60d;
            }

            return MapManager.Clock.HoursElapsed(Seconds);
        }
    }
}
