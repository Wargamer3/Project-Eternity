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
        // How many times the usual Hit Points the character regains while it sleeps.
        public int SleepMultiplier;
        // The Hit Points a night adds for each of its levels.
        public int SleepHitPointsPerLevel;
        private const double NightHours = 8d;

        private bool CanRecoverHealth => !Character.LivesByMaster() && !Character.Combat.Incapacitated && Character.MaxHP > 0 && Character.DungeonMind == null && !Character.Movement.DungeonPose && !Character.Combat.IsInCombat;

        internal CharacterHealthRecovery(PlayerCharacter Character)
        {
            this.Character = Character;
            SleepMultiplier = 1;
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
                Rate = (0.05d + 0.10d * Happiness) * SleepMultiplier + GetLevelRate();
            }
            else
            {
                Rate = 0.01d + 0.02d * Happiness;
            }
            RestoreHealth(Character.MaxHP * Rate * GameHours);
        }

        // The share of its Hit Points its level gives it back in an hour of sleep.
        private double GetLevelRate()
        {
            return SleepHitPointsPerLevel * Character.Level / (NightHours * Character.MaxHP);
        }

        // Out of a fight, an unconscious creature that is neither dying nor dead wakes up with 1 HP once the time has passed.
        internal void AdvanceWaking(double GameHours)
        {
            if (Character.LivesByMaster() || Character.CurrentHP > 0 || Character.MaxHP <= 0 || Character.Combat.Dead || Character.Combat.Dying || Character.Combat.IsInCombat || Character.DungeonMind != null)
            {
                UnconsciousHours = 0d;
                return;
            }

            UnconsciousHours += GameHours;
            if (UnconsciousHours < WakingHours)
            {
                return;
            }

            WakeUp(1);
            Character.Logs.AddLog(Character.Name + " wakes up with 1 HP.");
        }

        // All its Hit Points come back and its wounds close, and it gets up again if it was down. Nothing helps the dead.
        public void RecoverFully()
        {
            if (Character.LivesByMaster() || Character.Combat.Dead)
            {
                return;
            }

            Character.Combat.DyingValue = 0;
            Character.Combat.Wounded = 0;
            RecoveryRemainder = 0d;
            if (Character.CurrentHP <= 0)
            {
                WakeUp(Character.MaxHP);
            }
            else
            {
                Character.CurrentHP = Character.MaxHP;
            }
        }

        void WakeUp(int HitPoints)
        {
            UnconsciousHours = 0d;
            Character.Combat.KnockedOut = false;
            Character.Combat.HasBeenDying = false;
            Character.CurrentHP = HitPoints;
            Character.Orders.RecoverFromIncapacitation();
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

            double Rate = ((0.05d + 0.10d * Motives.Happiness(Character) / 100d) * SleepMultiplier + GetLevelRate()) * Character.MaxHP * RecoveryHours(1d);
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
