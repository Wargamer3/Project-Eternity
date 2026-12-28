using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What runs on its own in real-time combat: persistent damage and dying recovery every 6 seconds, and the recovery after an action.
    // A turn-based encounter counts persistent damage and dying recovery in its turns instead.
    [FirstUpdateMethods(nameof(Tick))]
    public static class RealTimeCombat
    {
        public static void Tick(PlayerCharacter Who, double Seconds)
        {
            if (Who == null || Seconds <= 0)
            {
                return;
            }

            OverworldEncounter Encounter = Who.Combat.CombatEncounter;
            if (Encounter != null && !Encounter.RealTime)
            {
                Who.RealTimeAction.AdvanceRecovery(Seconds);
                return;
            }

            if (!Who.Combat.Dead && Who.Combat.Persistent.Count > 0 && !Who.Combat.HasFlag(ConditionRules.OutOfTimeFlag))
            {
                if (Who.Combat.PersistentDamageRemaining <= 0)
                {
                    Who.Combat.PersistentDamageRemaining = 6;
                }

                Who.Combat.PersistentDamageRemaining -= Seconds;
                while (Who.Combat.PersistentDamageRemaining <= 0 && Who.Combat.Persistent.Count > 0 && !Who.Combat.Dead)
                {
                    Skirmish Field = new Skirmish();
                    Field.Add(Who);
                    Field.TickPersistent(Who, 0, 0);
                    if (Who.Combat.Persistent.Count > 0)
                    {
                        Who.Combat.PersistentDamageRemaining += 6;
                    }
                }
            }

            if (Who.CurrentHP <= 0 && !Who.Combat.Dead && Who.Combat.DyingValue > 0)
            {
                if (Who.Combat.DyingRecoveryRemaining <= 0)
                {
                    Who.Combat.DyingRecoveryRemaining = 6;
                }

                Who.Combat.DyingRecoveryRemaining -= Seconds;
                while (Who.Combat.DyingRecoveryRemaining <= 0 && Who.Combat.DyingValue > 0 && Who.Combat.DyingValue < FightRoll.GetMaximumDying(Who) && !Who.Combat.Dead)
                {
                    if (Encounter != null && Encounter.Fight.WakesBeforeRecoveryCheck(Who))
                    {
                        break;
                    }

                    int DyingValueBeforeCheck = Who.Combat.DyingValue;
                    FightRoll.RollRecoveryCheck(Who, RandomHelper.Next(20) + 1);
                    if (Who.Combat.DyingValue >= FightRoll.GetMaximumDying(Who))
                    {
                        StartRecoveryDeath(Who, Encounter, DyingValueBeforeCheck);
                    }
                    else if (Who.Combat.DyingValue > 0)
                    {
                        Who.Combat.DyingRecoveryRemaining += 6;
                    }
                }
            }

            Who.RealTimeAction.AdvanceRecovery(Seconds);
        }

        // A recovery check brought the dying value to the one the creature dies at: in an encounter, its death is held for the reactions to it.
        private static void StartRecoveryDeath(PlayerCharacter Who, OverworldEncounter Encounter, int DyingValueBeforeCheck)
        {
            if (Encounter != null)
            {
                Encounter.Fight.StartRecoveryDeath(Who, DyingValueBeforeCheck);
                return;
            }

            FightRoll.Kill(Who);
        }
    }
}
