using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class SleepInBedAction : LifeSimStep
    {
        bool EnteredBed;
        double FatigueRemaining = 0.4d;
        public int Comfort { get; }
        public bool UntilHealed { get; }

        public SleepInBedAction(PlayerCharacter Owner)
            : this(Owner, 0)
        {
        }

        public SleepInBedAction(PlayerCharacter Owner, int Comfort)
            : this(Owner, Comfort, false)
        {
        }

        public SleepInBedAction(PlayerCharacter Owner, int Comfort, bool UntilHealed)
            : base("Sleep", Owner, 0.4)
        {
            this.Comfort = Comfort;
            this.UntilHealed = UntilHealed;
        }

        internal override void PrepareClips()
        {
            Owner.Movement.BedRest.PrepareClips(Owner.Animation.BodyModel);
        }

        internal override string HeldClip()
        {
            if (EnteredBed && Owner.Movement.BedRest.Progress < 1f)
            {
                return "Idle";
            }
            return "Laying Sleeping";
        }

        protected override bool AdvanceUse(GameTime Time)
        {
            if (!EnteredBed && FurnitureTarget != null && FurnitureTarget.Interaction != "Tent" && Owner.Animation.BodyModel != null)
            {
                Owner.Movement.BedRest.Begin(Owner, this, FurnitureTarget, FurnitureTargetChunk);
                EnteredBed = true;
                return true;
            }
            if (EnteredBed)
            {
                if (!Owner.Movement.BedRest.Active)
                {
                    return false;
                }
                if (Owner.Movement.BedRest.Waking || Owner.Movement.BedRest.Progress < 1f)
                {
                    return true;
                }
            }
            double AvailableSeconds = Time.ElapsedGameTime.TotalSeconds;
            if (EnteredBed)
            {
                AvailableSeconds = Owner.Movement.BedRest.RestSeconds;
            }
            double Seconds = System.Math.Max(0d, AvailableSeconds - Owner.HealthRecovery.SleepingSeconds);
            double Cycles;
            if (Owner.Sleep <= 0)
            {
                Cycles = 0d;
            }
            else
            {
                Cycles = System.Math.Ceiling(Owner.Sleep / 30d);
            }
            double FatigueSeconds;
            if (Cycles == 0d)
            {
                FatigueSeconds = 0d;
            }
            else
            {
                FatigueSeconds = FatigueRemaining + (Cycles - 1d) * 0.4d;
            }
            double HealingSeconds;
            if (UntilHealed)
            {
                HealingSeconds = Owner.HealthRecovery.SecondsUntilHealed();
            }
            else
            {
                HealingSeconds = 0d;
            }
            Seconds = System.Math.Min(Seconds, System.Math.Max(FatigueSeconds, HealingSeconds));
            Owner.HealthRecovery.SleepingSeconds += Seconds;
            Owner.HealthRecovery.AdvanceHealthRecovery(Owner.HealthRecovery.RecoveryHours(Seconds), true);
            FatigueRemaining -= Seconds;
            if (FatigueRemaining <= 0.000000001d)
            {
                double Completed = System.Math.Floor((-FatigueRemaining + 0.000000001d) / 0.4d) + 1d;
                Owner.Sleep = (int)System.Math.Max(0d, Owner.Sleep - Completed * 30d);
                FatigueRemaining += Completed * 0.4d;
            }
            bool Continue = Owner.Sleep > 0 || UntilHealed && Owner.CurrentHP < Owner.MaxHP;
            if (!Continue && EnteredBed)
            {
                Owner.Movement.BedRest.Wake(false);
                return true;
            }
            return Continue;
        }

        public override void OnCancel()
        {
            base.OnCancel();
            if (EnteredBed)
            {
                Owner.Movement.BedRest.Wake(true);
            }
        }

        protected override void OnFinished()
        {
            if (EnteredBed && Owner.Movement.BedRest.Interrupted)
            {
                return;
            }
            Resting.Sleep(Owner.Life, Comfort + Owner.ActiveSpells.GetSleepComfort(), Owner.SimHour, null);
            ConditionRules.RecoverFromNightRest(Owner);
            Owner.Combat.PrepareSpellSlots();
            Owner.DayAttackBonus = Owner.Life.AttackNow(Owner.SimHour);
            Owner.DayCraftBonus = Owner.Life.CraftNow(Owner.SimHour);
        }

        protected override AutomatedAction Copy()
        {
            return new SleepInBedAction(Owner, Comfort, UntilHealed);
        }
    }
}
