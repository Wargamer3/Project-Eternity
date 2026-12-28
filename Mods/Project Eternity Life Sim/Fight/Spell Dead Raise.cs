using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a spell brings the dead it reaches back to life: the Hit Points they come back with, how much more wounded they are, and a condition that stays on them for a time.
    public sealed class SpellDeadRaise
    {
        private readonly int HitPoints;
        private readonly int AddedWounds;
        // Empty for none.
        private readonly string ConditionName;
        private readonly int ConditionValue;
        private readonly int ConditionRounds;

        public SpellDeadRaise(int HitPoints, int AddedWounds, string ConditionName, int ConditionValue, int ConditionRounds)
        {
            this.HitPoints = HitPoints;
            this.AddedWounds = AddedWounds;
            this.ConditionName = ConditionName;
            this.ConditionValue = ConditionValue;
            this.ConditionRounds = ConditionRounds;
        }

        // The creature takes the condition while it has no Hit Points to lose to it. It is unconscious without any Hit Points.
        public void Raise(PlayerCharacter RaisedCreature, PlayerCharacter SpellUser)
        {
            CharacterCombat Combat = RaisedCreature.Combat;
            Combat.Dead = false;
            Combat.DyingValue = 0;
            Combat.DyingRecoveryRemaining = 0;
            Combat.Wounded += AddedWounds;
            if (ConditionName.Length > 0)
            {
                RollCondition LeftCondition = new RollCondition();
                LeftCondition.Name = ConditionName;
                LeftCondition.Value = ConditionValue;
                LeftCondition.Clock = "Rounds";
                LeftCondition.Rounds = ConditionRounds;
                Combat.TakeCondition(LeftCondition, SpellUser);
                ConditionRules.RefreshDrainedHitPoints(RaisedCreature);
            }

            RaisedCreature.CurrentHP = Math.Min(HitPoints, RaisedCreature.MaxHP);
            Combat.KnockedOut = RaisedCreature.CurrentHP <= 0;
            RaisedCreature.Orders.RecoverFromIncapacitation();
        }
    }
}
