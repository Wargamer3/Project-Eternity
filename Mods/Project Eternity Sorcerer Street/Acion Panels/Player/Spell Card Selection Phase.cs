using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelSpellCardSelectionPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "SpellCard";
        private static readonly int[] ArrayUncertainSpellRoll = new int[] { 100, 80, 70, 60, 50, 40, 30, 20, 0 };

        private double ArrowAnimationTime;
        private SpellActivationContext AISelectedSpellContext;

        public ActionPanelSpellCardSelectionPhase(SorcererStreetMap Map)
            : base(PanelName, Map, SpellCard.SpellCardType)
        {
            DrawDrawInfo = true;
        }

        public ActionPanelSpellCardSelectionPhase(SorcererStreetMap Map, int ActivePlayerIndex)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, SpellCard.SpellCardType)
        {
            DrawDrawInfo = true;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ArrowAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;

            base.DoUpdate(gameTime);

            if (ActivePlayer.IsAIControlled())
            {
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                //Move menu downward and then open the dice menu
                PrepareToRollDice();
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                SwitchToMainMenu();
            }
        }

        protected override void ChooseCardForAI()
        {
            AISelectedSpellContext = null;
            PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.Count;
            if (!PlayerAIParameter.IsWillingToCastSpell(ActivePlayer.ListCardInHand.Count))
            {
                return;
            }

            long BestScore = 0;
            AISpellForecast Forecast = new AISpellForecast(Map, ActivePlayer, PlayerAIParameter.GetGoldReserve());
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                Card ActiveCard = ActivePlayer.ListCardInHand[C];
                if (ActiveCard.CardType != SpellCard.SpellCardType || IsRejectedCard(ActiveCard))
                {
                    continue;
                }

                long SpellScore = Forecast.GetSpellValueForAI(ActiveCard, out SpellActivationContext SpellContext);
                if (SpellContext != null && SpellScore > BestScore && IsEffectiveEnoughAI(SpellScore, ActivePlayer.GetFinalCardCost(ActiveCard, Map)))
                {
                    BestScore = SpellScore;
                    PlayerAICardToUseIndex = C;
                    AISelectedSpellContext = SpellContext;
                }
            }
        }

        private bool IsEffectiveEnoughAI(long SpellScore, int SpellCost)
        {
            if (SpellScore >= SpellCost)
            {
                return true;
            }

            int PreferenceIndex = Math.Clamp(Convert.ToInt32(PlayerAIParameter.SpellEffectiveness), 1, 9) - 1;
            return RandomHelper.Next(100) >= ArrayUncertainSpellRoll[PreferenceIndex];
        }

        public override void OnCardSelected(Card CardSelected)
        {
            Map.PendingAISpellContext = null;
            if (ActivePlayer.IsAIControlled() && AISelectedSpellContext != null && AISelectedSpellContext.HandSpell == CardSelected)
            {
                Map.PendingAISpellContext = AISelectedSpellContext;
            }

            if (HandCardDisplay.IsFaceDown(Map, CardSelected, ActivePlayer, ActivePlayer))
            {
                AddToPanelListAndSelect(new ActionPanelHiddenCardReveal(Map, this, ActivePlayer, CardSelected));
                return;
            }

            base.OnCardSelected(CardSelected);
        }

        public void UseRevealedCard(Card RevealedCard)
        {
            base.OnCardSelected(RevealedCard);
        }

        protected override void HandleCardSelectionAI(GameTime gameTime)
        {
            if (PlayerAICardToUseIndex == -1 || PlayerAICardToUseIndex >= ActivePlayer.ListCardInHand.Count)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;

                if (AITimer >= 1)
                {
                    PrepareToRollDice();
                }
            }
            else
            {
                base.HandleCardSelectionAI(gameTime);
            }
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            ArrowAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
            UpdateAnimationTimer();
        }

        public void SwitchToMainMenu()
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelMainMenuPhase(Map, ActivePlayerIndex));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);

            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Spell Selection");
        }

        public override void DrawArrows(CustomSpriteBatch g)
        {
            MenuHelper.DrawUpArrow(g);
            MenuHelper.DrawDownArrow(g);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCardSelectionPhase(Map);
        }
    }
}
