using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.SorcererStreetScreen.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class BattleTesterBattleScreen : GameScreen
    {
        public enum BattleStops { Introduction, TerrainBonuses, DefenderCreature, DefenderEnchant, DefenderItem, BoardBoosts, BattleEnd }

        private enum BattlePhases { Introduction, Preparation, Attack, Result, Finished }

        private readonly BattleTesterSetup Setup;
        private readonly SorcererStreetBattleContext Context;
        private readonly BattleBackground Arena;
        private readonly BattleStops BattleStop;
        private readonly List<CreatureCardAnimation> ListAttackAnimation;
        private readonly List<BattleCreatureInfo> ListAttackAnimationCreature;

        private SpriteFont fntMenuText;
        private SpriteFont fntHint;
        private ActionPanelBattle.BattleContent BattleAssets;
        private BattlePhases BattlePhase;
        private BattleIntroduction Introduction;
        private SimulatedBattlePreparation Preparation;
        private BattleAttackSequence AttackSequence;
        private SimulatedBattleAttack ActiveAttack;
        private SimulatedBattleResult ResultSequence;

        public BattleTesterBattleScreen(BattleTesterSetup Setup, BattleBackground Arena, BattleStops BattleStop)
        {
            RequireFocus = true;
            RequireDrawFocus = true;
            this.Setup = Setup;
            this.Arena = Arena;
            this.BattleStop = BattleStop;
            Context = Setup.Context;
            ListAttackAnimation = new List<CreatureCardAnimation>();
            ListAttackAnimationCreature = new List<BattleCreatureInfo>();
        }

        public override void Load()
        {
            fntMenuText = Content.Load<SpriteFont>("Fonts/Arial30");
            fntHint = Content.Load<SpriteFont>("Fonts/Arial18");
            BattleAssets = new ActionPanelBattle.BattleContent(Content);

            Setup.PrepareBattle();
            Context.Background = Arena;
            Introduction = new BattleIntroduction(null, Context, BattleAssets, Content);
            BattlePhase = BattlePhases.Introduction;
        }

        public override void Unload()
        {
            Context.AbilityPlayback.ClearAnimations();
            foreach (CreatureCardAnimation AttackAnimation in ListAttackAnimation)
            {
                AttackAnimation.ActiveAnimation.Unload();
            }

            Setup.Invader.Combatant.EffectAnimation = null;
            Setup.Defender.Combatant.EffectAnimation = null;
            Context.Background = null;
        }

        public override void Update(GameTime gameTime)
        {
            Context.AbilityPlayback.UpdateCompletingAbilitySounds();
            Context.DrawMessage.Update();
            Arena.Update(gameTime);

            if (InputHelper.InputCancelPressed())
            {
                RemoveScreen(this);
                return;
            }

            if (!ActionPanelBattle.HasFinishedUpdatingBars(gameTime, Context) && ListAttackAnimation.Count == 0)
            {
                return;
            }

            switch (BattlePhase)
            {
                case BattlePhases.Introduction:
                    UpdateIntroduction(gameTime);
                    break;

                case BattlePhases.Preparation:
                    UpdatePreparation(gameTime);
                    break;

                case BattlePhases.Attack:
                    UpdateAttack(gameTime);
                    break;

                case BattlePhases.Result:
                    UpdateResult(gameTime);
                    break;

                case BattlePhases.Finished:
                    ActionPanelBattle.UpdateCards(gameTime, Context);
                    if (InputHelper.InputConfirmPressed())
                    {
                        RemoveScreen(this);
                    }
                    break;
            }
        }

        private void UpdateIntroduction(GameTime gameTime)
        {
            Introduction.Update(gameTime);
            if (!Introduction.HasEnded && !InputHelper.InputConfirmPressed())
            {
                return;
            }

            Context.AbilityPlayback.ClearAnimations();
            if (BattleStop == BattleStops.Introduction)
            {
                BattlePhase = BattlePhases.Finished;
                return;
            }

            Setup.AddBoardBonuses();
            Preparation = new SimulatedBattlePreparation(Context);
            Context.DrawMessage.ShowSuppression(Context.BattleSuppression, Context.CanUseEndBattleEffects);
            BattlePhase = BattlePhases.Preparation;
        }

        private void UpdatePreparation(GameTime gameTime)
        {
            if (Context.DrawMessage.HoldsBattleEntry || Context.AbilitySequence.Update(gameTime, Content))
            {
                return;
            }

            if (HasReachedStop())
            {
                BattlePhase = BattlePhases.Finished;
            }
            else if (!Preparation.IsComplete)
            {
                Preparation.StartNextPhase();
            }
            else if (BattleStop == BattleStops.BoardBoosts)
            {
                BattlePhase = BattlePhases.Finished;
            }
            else
            {
                AttackSequence = new BattleAttackSequence(Context);
                BattlePhase = BattlePhases.Attack;
                StartNextAttackPhase();
            }
        }

        private bool HasReachedStop()
        {
            switch (BattleStop)
            {
                case BattleStops.TerrainBonuses:
                    return true;

                case BattleStops.DefenderCreature:
                    return HasDefenderStarted(SimulatedBattlePreparation.PreparationSteps.CreatureModifier);

                case BattleStops.DefenderEnchant:
                    return HasDefenderStarted(SimulatedBattlePreparation.PreparationSteps.CreatureEnchantModifier);

                case BattleStops.DefenderItem:
                    return HasDefenderStarted(SimulatedBattlePreparation.PreparationSteps.ItemModifier);

                default:
                    return false;
            }
        }

        private bool HasDefenderStarted(SimulatedBattlePreparation.PreparationSteps ModifierStep)
        {
            return Preparation.HasStartedStep && Preparation.StartedStep == ModifierStep && !Preparation.StartedStepIsInvaderTurn;
        }

        private void StartNextAttackPhase()
        {
            if (ActiveAttack == null || ActiveAttack.IsComplete)
            {
                ActiveAttack = AttackSequence.GetNextAttack();
            }

            if (ActiveAttack == null)
            {
                ResultSequence = new SimulatedBattleResult(Context, Setup.Params.Map);
                BattlePhase = BattlePhases.Result;
                return;
            }

            ActiveAttack.StartNextPhase();
            if (ActiveAttack.HitLandedThisStep)
            {
                AddAttackAnimations(BattleAttackAnimation.GetAttackAnimations(ActiveAttack.Attacker, ActiveAttack.Defender, Context));
            }
            else if (ActiveAttack.DamageAppliedThisStep)
            {
                BattleAttackAnimation.MarkDefenderDeath(ActiveAttack.Attacker, ActiveAttack.Defender, Context);
                AddAttackAnimations(BattleAttackAnimation.GetDamageAnimations(ActiveAttack.Attacker, ActiveAttack.Defender, Context));
            }
        }

        private void AddAttackAnimations(List<BattleAttackAnimation> ListAnimationToPlay)
        {
            foreach (BattleAttackAnimation AnimationToPlay in ListAnimationToPlay)
            {
                BattleCreatureInfo TargetCreature = AnimationToPlay.TargetCreature;
                bool TargetDefends = TargetCreature == Context.DefenderCreature;
                CreatureCardAnimation AttackAnimation = new CreatureCardAnimation(AnimationToPlay.AnimationPath, TargetCreature, TargetDefends, false, false, Content);
                AttackAnimation.LoadOnBattleCard();
                if (TargetCreature.FinalHP <= 0 && AnimationToPlay.DeathAnimationPath != null)
                {
                    TargetCreature.PendingCardDeathAnimationPath = AnimationToPlay.DeathAnimationPath;
                }

                ListAttackAnimation.Add(AttackAnimation);
                ListAttackAnimationCreature.Add(TargetCreature);
            }

            ShowFirstAttackAnimation();
        }

        private void ShowFirstAttackAnimation()
        {
            if (ListAttackAnimation.Count > 0)
            {
                ListAttackAnimationCreature[0].EffectAnimation = ListAttackAnimation[0];
            }
        }

        private void UpdateAttack(GameTime gameTime)
        {
            if (ListAttackAnimation.Count > 0)
            {
                ActionPanelBattle.UpdateCards(gameTime, Context);
                if (!ListAttackAnimation[0].HasEnded)
                {
                    return;
                }

                Context.AbilityPlayback.EndAnimation(ListAttackAnimation[0].Animation);
                ListAttackAnimationCreature[0].EffectAnimation = null;
                ListAttackAnimation.RemoveAt(0);
                ListAttackAnimationCreature.RemoveAt(0);
                ShowFirstAttackAnimation();
            }

            if (ListAttackAnimation.Count == 0 && !Context.AbilitySequence.Update(gameTime, Content))
            {
                StartNextAttackPhase();
            }
        }

        private void UpdateResult(GameTime gameTime)
        {
            if (Context.AbilitySequence.Update(gameTime, Content))
            {
                return;
            }

            if (!ResultSequence.IsComplete)
            {
                ResultSequence.AdvanceBattleSequence();
                if (ResultSequence.VictoryCompletedThisStep && ResultSequence.HasWinner)
                {
                    Context.TotalCreaturesDestroyed++;
                }

                return;
            }

            BattleCreatureRelocation.ReturnDisplacedCreatureToHand(Context, Context.InvaderCreature, Setup.Params);
            BattleCreatureRelocation.ReturnDisplacedCreatureToHand(Context, Context.DefenderCreature, Setup.Params);
            Setup.KeepBattleResults();
            BattlePhase = BattlePhases.Finished;
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            Arena.Prepare(GraphicsDevice.PresentationParameters.BackBufferWidth, GraphicsDevice.PresentationParameters.BackBufferHeight);
            ActionPanelBattle.BeginDrawBattle(g, Context);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (BattlePhase == BattlePhases.Introduction)
            {
                ActionPanelBattle.DrawBattleBackground(g, Context);
                Introduction.Draw(g);
                return;
            }

            ActionPanelBattle.DrawBattle(g, BattleAssets, Context, fntMenuText);
            Context.DrawMessage.Draw(g, fntMenuText, Content);

            if (BattlePhase == BattlePhases.Finished)
            {
                SorcererStreetInventoryScreen.DrawConfirmCancelHints(g, fntHint, "Confirm", "Return", Color.White);
            }
        }
    }
}
