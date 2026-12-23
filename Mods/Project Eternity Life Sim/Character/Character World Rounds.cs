using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Outside an encounter the rounds of the world go by for the creature: every 6 seconds of the world's time is a round, in which its conditions count a turn's
    // start and end, as frightened losing 1 or a spell's "for 1 minute" losing a round, and so does what spells gave it for some turns, a stunned creature recovers its
    // actions, it attempts the saves that end its conditions, and its persistent damage hurts it before the flat check that ends it. In an encounter its turns count
    // instead.
    public sealed class CharacterWorldRounds
    {
        private readonly PlayerCharacter Owner;
        private double HoursTowardRound;

        public CharacterWorldRounds(PlayerCharacter Owner)
        {
            this.Owner = Owner;
        }

        public void AdvanceWorldTime(double Hours)
        {
            CharacterCombat Combat = Owner.Combat;
            if (Combat.IsInCombat || Combat.Dead || !HasRoundsToCount())
            {
                HoursTowardRound = 0d;
                return;
            }

            HoursTowardRound += Hours;
            while (HoursTowardRound >= WorldRoundCounter.HoursPerRound && HasRoundsToCount())
            {
                HoursTowardRound -= WorldRoundCounter.HoursPerRound;
                PassRound();
            }
        }

        private bool HasRoundsToCount()
        {
            return Owner.Combat.Conditions.Count > 0 || Owner.Combat.Persistent.Count > 0 || Owner.ActiveSpells.HasTimedEffects();
        }

        private void PassRound()
        {
            CharacterCombat Combat = Owner.Combat;
            BattleCondition.TickTurnStart(Combat);
            Owner.ActiveSpells.EndTimedEffects(Owner, true);
            Combat.ConsumeActionLoss(3);
            if (Combat.Persistent.Count > 0)
            {
                int Damage = FightRoll.TakePersistentDamage(Owner, RandomHelper.Next(20) + 1, 0);
                if (Damage > 0)
                {
                    Owner.Logs.AddLog(Owner.Name + " takes " + Damage + " persistent damage.");
                }

                if (Combat.Persistent.Count == 0)
                {
                    Owner.Logs.AddLog(Owner.Name + "'s persistent damage ends.");
                }
            }

            ConditionRules.AttemptRecoverySaves(Owner, null);
            Combat.TickEndConditions();
            Owner.ActiveSpells.EndTimedEffects(Owner, false);
        }
    }
}
