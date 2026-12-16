namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>One attack of a battle. The game plays its steps with the attack panels; the battle tester and the AI's battle forecast, which have no panels, play the same steps here in the order those panels open each other.</summary>
    public sealed class SimulatedBattleAttack
    {
        public enum AttackSteps { BeforeAttack, BeforeDefense, AttackDamage, BeforeDamage, ApplyDamage, AfterDefense, AttackBonus, AfterEnemySurvived }

        public readonly SorcererStreetBattleContext Battle;
        public readonly BattleCreatureInfo Attacker;
        public readonly BattleCreatureInfo Defender;
        // The step the next advance will play. Read it only while IsComplete is false.
        public AttackSteps NextStep;
        public bool IsComplete;
        // True for the step in which the hit landed: the host shows the attack then.
        public bool HitLandedThisStep;
        // True for the step in which the damage was taken: the host shows the reflection and the confusion then.
        public bool DamageAppliedThisStep;
        private int DamageDealt;

        public SimulatedBattleAttack(SorcererStreetBattleContext Battle, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            this.Battle = Battle;
            this.Attacker = Attacker;
            this.Defender = Defender;

            NextStep = AttackSteps.BeforeAttack;
        }

        // The host advances only after its bars, its attack animations and the abilities of the previous step have finished.
        public void StartNextPhase()
        {
            HitLandedThisStep = false;
            DamageAppliedThisStep = false;

            switch (NextStep)
            {
                case AttackSteps.BeforeAttack:
                    Battle.SetBattleAbilityOwner(Attacker, Defender);
                    Battle.AbilitySequence.StartAbilities(ActionPanelBattleBeforeAttackPhase.RequirementName);
                    NextStep = AttackSteps.BeforeDefense;
                    return;

                case AttackSteps.BeforeDefense:
                    Battle.SetBattleAbilityOwner(Defender, Attacker);
                    Battle.AbilitySequence.StartAbilities(ActionPanelBattleBeforeDefensePhase.RequirementName);
                    NextStep = AttackSteps.AttackDamage;
                    return;

                case AttackSteps.AttackDamage:
                    HitLandedThisStep = true;
                    ActionPanelBattleAttackDamagePhase.StartHit(Attacker, Defender, out bool HitFollows);
                    NextStep = AttackSteps.BeforeDamage;
                    IsComplete = !HitFollows;
                    return;

                case AttackSteps.BeforeDamage:
                    Battle.SetBattleAbilityOwner(Defender, Attacker);
                    Battle.AbilitySequence.StartAbilities(ActionPanelBattleBeforeDamagePhase.RequirementName);
                    NextStep = AttackSteps.ApplyDamage;
                    return;

                case AttackSteps.ApplyDamage:
                    DamageAppliedThisStep = true;
                    ActionPanelBattleAttackDamagePhase.ApplyHitDamage(Attacker, Defender, out bool AbilitiesFollow, out DamageDealt);
                    NextStep = AttackSteps.AfterDefense;
                    IsComplete = !AbilitiesFollow;
                    return;

                case AttackSteps.AfterDefense:
                    Battle.SetBattleAbilityOwner(Defender, Attacker);
                    Battle.AbilitySequence.StartAbilities(ActionPanelBattleAfterDefensePhase.RequirementName);
                    NextStep = AttackSteps.AfterEnemySurvived;
                    if (DamageDealt > 0)
                    {
                        NextStep = AttackSteps.AttackBonus;
                    }

                    return;

                case AttackSteps.AttackBonus:
                    Battle.SetBattleAbilityOwner(Attacker, Defender);
                    Battle.AbilitySequence.StartAbilities(ActionPanelBattleAttackBonusPhase.RequirementName);
                    NextStep = AttackSteps.AfterEnemySurvived;
                    return;

                case AttackSteps.AfterEnemySurvived:
                    ActionPanelBattleAfterEnemySurvivedPhase.StartAfterEnemySurvivedAbilities(Battle, Attacker, Defender);
                    IsComplete = true;
                    return;
            }
        }
    }
}
