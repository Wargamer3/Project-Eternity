namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Orders battle-end activations, recovery, defeat rewards, victory and revival.</summary>
    public sealed class BattleResultSequence
    {

        public const string AfterBattleRecoveryRequirement = "Sorcerer Street After Battle Recovery";

        private readonly SorcererStreetBattleContext Context;
        private readonly SorcererStreetMap Map;
        private bool InvaderRegenerationFinished;
        private bool PostRegenerationResolved;

        public Stages Stage;
        public bool VictoryStarted;
        public bool Started;
        public bool VictoryCompletedThisStep;
        public bool HasWinner;
        public enum Stages
        {
            BattleEndFirstCreature, BattleEndSecondCreature, EarlyEffects, ItemDefeatDamage, Regeneration, PostRegenerationDeath,
            PostRecoveryDefeatDamage, PostRecoveryInvaderEnchants, PostRecoveryDefenderEnchants, DefeatRewards, ItemDefeatRewards, Victory,
            AfterBattleRewards, LateDefeat, RestoreInvader, RestoreDefender, Complete
        }
        public bool IsComplete
        {
            get
            {
                return Stage == Stages.Complete;
            }
        }

        public BattleResultSequence(SorcererStreetBattleContext Context, SorcererStreetMap Map)
        {
            this.Context = Context;
            this.Map = Map;
        }

        // The host advances only after its bars and queued presentation have finished.
        public void AdvanceBattleSequence()
        {
            Started = true;
            VictoryCompletedThisStep = false;
            switch (Stage)
            {
                case Stages.BattleEndFirstCreature:
                    StartCreatureAbilities(Context.GetCreatureInInitialAttackOrder(0), BattleAttackRules.BattleEndRequirement);
                    ChangeStage(Stages.BattleEndSecondCreature);
                    break;

                case Stages.BattleEndSecondCreature:
                    StartCreatureAbilities(Context.GetCreatureInInitialAttackOrder(1), BattleAttackRules.BattleEndRequirement);
                    ChangeStage(Stages.EarlyEffects);
                    break;

                case Stages.EarlyEffects:
                    AdvanceEarlyEffects();
                    break;

                case Stages.ItemDefeatDamage:
                    AdvanceItemDefeatDamage();
                    break;

                case Stages.Regeneration:
                    AdvanceRegeneration();
                    break;

                case Stages.PostRegenerationDeath:
                    AdvancePostRegenerationDeath();
                    break;

                case Stages.PostRecoveryDefeatDamage:
                    AdvancePostRecoveryDefeatDamage();
                    break;

                case Stages.PostRecoveryInvaderEnchants:
                    StartCreatureAbilities(Context.InvaderCreature, AfterBattleRecoveryRequirement);
                    ChangeStage(Stages.PostRecoveryDefenderEnchants);
                    break;

                case Stages.PostRecoveryDefenderEnchants:
                    StartCreatureAbilities(Context.DefenderCreature, AfterBattleRecoveryRequirement);
                    ChangeStage(Stages.DefeatRewards);
                    break;

                case Stages.DefeatRewards:
                    AdvanceDefeatRewards();
                    break;

                case Stages.ItemDefeatRewards:
                    AdvanceItemDefeatRewards();
                    break;

                case Stages.Victory:
                    AdvanceVictory();
                    break;

                case Stages.AfterBattleRewards:
                    AdvanceAfterBattleRewards();
                    break;

                case Stages.LateDefeat:
                    AdvanceLateDefeat();
                    break;

                case Stages.RestoreInvader:
                    if (Context.InvaderCreatureTemporaryTransformation)
                    {
                        RestoreTemporaryCreature(Context.InvaderCreature, Context.OriginalInvaderCreature);
                    }
                    Context.InvaderCreatureTemporaryTransformation = false;
                    Context.OriginalInvaderCreature = null;
                    ChangeStage(Stages.RestoreDefender);
                    break;

                case Stages.RestoreDefender:
                    if (Context.DefenderCreatureTemporaryTransformation)
                    {
                        RestoreTemporaryCreature(Context.DefenderCreature, Context.OriginalDefenderCreature);
                    }
                    Context.DefenderCreatureTemporaryTransformation = false;
                    Context.OriginalDefenderCreature = null;
                    ChangeStage(Stages.Complete);
                    break;
            }
        }

        private void RestoreTemporaryCreature(BattleCreatureInfo Creature, CreatureCard OriginalCreature)
        {
            if (Creature.FinalHP <= 0 || Creature.DisplacedFromBattle || Creature.DefeatReturnSucceeded || Creature.PendingReturnToHand)
            {
                return;
            }
            OriginalCreature.Enchant = Creature.Creature.Enchant;
            OriginalCreature.MaxHP = OriginalCreature.OriginalMaxHP;
            OriginalCreature.CurrentHP = OriginalCreature.OriginalMaxHP;
            OriginalCreature.CurrentST = OriginalCreature.OriginalST;
            Creature.Creature = OriginalCreature;
            Creature.BonusHP = 0;
            Creature.BonusST = 0;
            Creature.LandHP = 0;
            EnchantHelper.ReapplyCreatureAbilities(Context, Creature);
            OriginalCreature.InitBattleBonuses();
            Context.BattleSuppression.SuppressMaterializedAbilities(OriginalCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle), Context.EndBattleAbilitiesAllowed);
        }

        private void StartCreatureAbilities(BattleCreatureInfo SelfCreature, string Requirement)
        {
            BattleCreatureInfo OpponentCreature = Context.InvaderCreature;
            if (SelfCreature == Context.InvaderCreature)
            {
                OpponentCreature = Context.DefenderCreature;
            }
            Context.SetCreatures(SelfCreature, OpponentCreature);
            Context.AbilityPlayback.StartAbilities(Requirement);
        }

        private void ChangeStage(Stages Following)
        {
            Stage = Following;
        }

        private void AdvanceEarlyEffects()
        {
            BattleCreatureInfo Invader = Context.InvaderCreature;
            BattleCreatureInfo Defender = Context.DefenderCreature;
            if (!Invader.DisplacedFromBattle && Context.ResolveEarlyBattleResult(Invader))
            {
                return;
            }
            if (!Defender.DisplacedFromBattle && Context.ResolveEarlyBattleResult(Defender))
            {
                return;
            }
            ChangeStage(Stages.ItemDefeatDamage);
        }

        private void AdvanceItemDefeatDamage()
        {
            BattleCreatureInfo Invader = Context.InvaderCreature;
            BattleCreatureInfo Defender = Context.DefenderCreature;
            if (!Invader.DisplacedFromBattle && Context.ResolveItemDefeatDamageEffects(Invader))
            {
                return;
            }
            if (!Defender.DisplacedFromBattle && Context.ResolveItemDefeatDamageEffects(Defender))
            {
                return;
            }
            ChangeStage(Stages.Regeneration);
        }

        private void AdvanceRegeneration()
        {
            BattleCreatureInfo Regenerator = Context.InvaderCreature;
            if (InvaderRegenerationFinished)
            {
                Regenerator = Context.DefenderCreature;
            }
            if (!Regenerator.DisplacedFromBattle)
            {
                Context.ResolveBattleRegeneration(Regenerator);
            }
            PostRegenerationResolved = false;
            Stage = Stages.PostRegenerationDeath;
        }

        private void AdvancePostRegenerationDeath()
        {
            BattleCreatureInfo Regenerator = Context.InvaderCreature;
            if (InvaderRegenerationFinished)
            {
                Regenerator = Context.DefenderCreature;
            }
            if (!PostRegenerationResolved)
            {
                PostRegenerationResolved = true;
                if (!Regenerator.DisplacedFromBattle && Context.ResolvePostRegenerationDeaths(Regenerator))
                {
                    ActionPanelBattleDefenderDefeatedPhase.DestroyDeadCreatures(Map);
                    return;
                }
            }
            if (!InvaderRegenerationFinished)
            {
                InvaderRegenerationFinished = true;
                Stage = Stages.Regeneration;
            }
            else
            {
                ChangeStage(Stages.PostRecoveryDefeatDamage);
            }
        }

        private void AdvancePostRecoveryDefeatDamage()
        {
            BattleCreatureInfo Invader = Context.InvaderCreature;
            BattleCreatureInfo Defender = Context.DefenderCreature;
            if (!Invader.DisplacedFromBattle && Context.ResolveItemDefeatDamageEffects(Invader))
            {
                return;
            }
            if (!Defender.DisplacedFromBattle && Context.ResolveItemDefeatDamageEffects(Defender))
            {
                return;
            }
            ChangeStage(Stages.PostRecoveryInvaderEnchants);
        }

        private void AdvanceDefeatRewards()
        {
            BattleCreatureInfo Invader = Context.InvaderCreature;
            BattleCreatureInfo Defender = Context.DefenderCreature;
            if (!Invader.DisplacedFromBattle && Context.ResolveDefeatRewards(Invader))
            {
                return;
            }
            if (!Defender.DisplacedFromBattle && Context.ResolveDefeatRewards(Defender))
            {
                return;
            }
            ChangeStage(Stages.ItemDefeatRewards);
        }

        private void AdvanceItemDefeatRewards()
        {
            BattleCreatureInfo Invader = Context.InvaderCreature;
            BattleCreatureInfo Defender = Context.DefenderCreature;
            if (!Invader.DisplacedFromBattle && Context.ResolveItemDefeatRewards(Invader))
            {
                return;
            }
            if (!Defender.DisplacedFromBattle && Context.ResolveItemDefeatRewards(Defender))
            {
                return;
            }
            ChangeStage(Stages.Victory);
        }

        private void AdvanceVictory()
        {
            if (!VictoryStarted)
            {
                VictoryStarted = true;
                bool InvaderAlive = Context.InvaderCreature.FinalHP > 0;
                bool DefenderAlive = Context.DefenderCreature.FinalHP > 0;

                HasWinner = !Context.InvaderCreature.DisplacedFromBattle && !Context.DefenderCreature.DisplacedFromBattle && InvaderAlive != DefenderAlive;

                if (HasWinner)
                {
                    BattleCreatureInfo Winner = Context.InvaderCreature;
                    if (DefenderAlive)
                    {
                        Winner = Context.DefenderCreature;
                    }
                    StartCreatureAbilities(Winner, BattleAttackRules.UponVictoryRequirement);
                }
                return;
            }
            VictoryCompletedThisStep = true;
            ChangeStage(Stages.AfterBattleRewards);
        }

        private void AdvanceAfterBattleRewards()
        {
            BattleCreatureInfo FirstAttacker = Context.GetCreatureInInitialAttackOrder(0);
            BattleCreatureInfo SecondAttacker = Context.GetCreatureInInitialAttackOrder(1);
            if (!FirstAttacker.DisplacedFromBattle && Context.ResolveAfterBattleRewardsEffects(FirstAttacker))
            {
                return;
            }
            if (!SecondAttacker.DisplacedFromBattle && Context.ResolveAfterBattleRewardsEffects(SecondAttacker))
            {
                return;
            }
            ChangeStage(Stages.LateDefeat);
        }

        private void AdvanceLateDefeat()
        {
            BattleCreatureInfo Invader = Context.InvaderCreature;
            BattleCreatureInfo Defender = Context.DefenderCreature;
            if (!Invader.DisplacedFromBattle && Context.ResolveLateDefeatEffects(Invader))
            {
                return;
            }
            if (!Defender.DisplacedFromBattle && Context.ResolveLateDefeatEffects(Defender))
            {
                return;
            }
            ChangeStage(Stages.RestoreInvader);
        }
    }
}
