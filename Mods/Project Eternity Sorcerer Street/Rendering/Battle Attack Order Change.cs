namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Remembers both combatants' attack order when created, then queues the Attack First or Attack Last animation on each combatant whose order has changed since.</summary>
    public sealed class BattleAttackOrderChange
    {
        private const string AttackFirstAnimationPath = "Sorcerer Street/Attack First Ability 3D";
        private const string AttackLastAnimationPath = "Sorcerer Street/Attack Last Ability 3D";
        private readonly SorcererStreetBattleContext Context;
        private readonly string PreviousInvaderAnimationPath;
        private readonly string PreviousDefenderAnimationPath;

        public BattleAttackOrderChange(SorcererStreetBattleContext Context)
        {
            this.Context = Context;
            PreviousInvaderAnimationPath = GetAttackOrderAnimationPath(Context.InvaderCreature);
            PreviousDefenderAnimationPath = GetAttackOrderAnimationPath(Context.DefenderCreature);
        }

        public void QueueChangedOrderAnimations()
        {
            QueueChangedOrderAnimation(Context.InvaderCreature, PreviousInvaderAnimationPath);
            QueueChangedOrderAnimation(Context.DefenderCreature, PreviousDefenderAnimationPath);
        }

        private void QueueChangedOrderAnimation(BattleCreatureInfo Combatant, string PreviousAnimationPath)
        {
            string CurrentAnimationPath = GetAttackOrderAnimationPath(Combatant);
            if (CurrentAnimationPath != null && CurrentAnimationPath != PreviousAnimationPath)
            {
                Context.AbilityPlayback.QueueAnimation(new BattleAbilityAnimation(Combatant, CurrentAnimationPath));
            }
        }

        private static string GetAttackOrderAnimationPath(BattleCreatureInfo Combatant)
        {
            CardAbilities CombatantAbilities = Combatant.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle);
            if (CombatantAbilities.AttackLast)
            {
                return AttackLastAnimationPath;
            }

            if (CombatantAbilities.AttackFirst)
            {
                return AttackFirstAnimationPath;
            }

            return null;
        }
    }
}
