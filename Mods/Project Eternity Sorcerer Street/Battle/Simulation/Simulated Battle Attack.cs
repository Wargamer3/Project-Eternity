namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SimulatedBattleAttack
    {
        public enum AttackSteps { BeforeAttack, BeforeDefense, AttackDamage, ApplyDamage, AfterDefense, AttackBonus, AfterEnemySurvived }

        public readonly SorcererStreetBattleContext Battle;
        public readonly BattleCreatureInfo Attacker;
        public readonly BattleCreatureInfo Defender;
        public AttackSteps NextStep;
        public bool IsComplete;
        public bool HitLandedThisStep;
        public bool DamageAppliedThisStep;
        private int DamageDealt;

        public SimulatedBattleAttack(SorcererStreetBattleContext Battle, BattleCreatureInfo Attacker, BattleCreatureInfo Defender)
        {
            this.Battle = Battle;
            this.Attacker = Attacker;
            this.Defender = Defender;

            NextStep = AttackSteps.BeforeAttack;
        }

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
                    NextStep = AttackSteps.ApplyDamage;
                    IsComplete = !HitFollows;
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
