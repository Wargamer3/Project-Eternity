using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellCircle : ActionPanelSorcererStreet
    {
        private const string PanelName = "Spell Circle";
        private const double AIStepSeconds = 0.5;

        private readonly int ActivePlayerIndex;
        private readonly Player ActivePlayer;
        private readonly List<SpellCard> ListOfferedSpell;
        private bool IsSpellChoiceOver;
        private SpellActivationContext AISelectedSpellContext;
        private int AIChoiceIndex;
        private double AITimer;
        private float AnimationTimer;

        public ActionPanelSpellCircle(SorcererStreetMap Map, int ActivePlayerIndex, List<SpellCard> ListOfferedSpell)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ListOfferedSpell = ListOfferedSpell;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            _ActiveInputManager = ActivePlayer.InputManager;
        }

        public override void OnSelect()
        {
            if (ActivePlayer.IsAIControlled())
            {
                ChooseSpellForAI();
            }
        }

        private void ChooseSpellForAI()
        {
            AIChoiceIndex = ListOfferedSpell.Count;
            if (!CanCastSpell())
            {
                return;
            }

            long BestSpellValue = 0;
            AISpellForecast Forecast = new AISpellForecast(Map, ActivePlayer, 0);
            for (int S = 0; S < ListOfferedSpell.Count; S++)
            {
                long SpellValue = Forecast.GetHandSpellValueForAI(ListOfferedSpell[S], CreateSpellContext(ListOfferedSpell[S]), 0, out SpellActivationContext SpellContext);
                if (SpellContext != null && SpellValue > BestSpellValue)
                {
                    BestSpellValue = SpellValue;
                    AIChoiceIndex = S;
                    AISelectedSpellContext = SpellContext;
                }
            }
        }

        private SpellActivationContext CreateSpellContext(SpellCard OfferedSpell)
        {
            SpellActivationContext SpellContext = new SpellActivationContext(ActivePlayer, OfferedSpell);
            SpellContext.Source = new SpellCircleSource(ActivePlayer, OfferedSpell, this);
            return SpellContext;
        }

        private bool CanCastSpell()
        {
            return !ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).SpellLimit;
        }

        public void EndSpellChoice()
        {
            IsSpellChoiceOver = true;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (IsSpellChoiceOver)
            {
                Leave();
                return;
            }

            ++AnimationTimer;
            if (AnimationTimer > 300)
            {
                AnimationTimer -= 300;
            }

            if (ActivePlayer.IsAIControlled())
            {
                AdvanceAI(gameTime);
            }
            else
            {
                UpdateSpellSelection();
            }
        }

        private void UpdateSpellSelection()
        {
            int ChoiceCount = ListOfferedSpell.Count + 1;
            if (ActiveInputManager.InputLeftPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + ChoiceCount - 1) % ChoiceCount;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (ActiveInputManager.InputRightPressed())
            {
                ActionMenuCursor = (ActionMenuCursor + 1) % ChoiceCount;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                Leave();
            }
            else if (ActiveInputManager.InputConfirmPressed())
            {
                if (ActionMenuCursor < ListOfferedSpell.Count && !CanCastSpell())
                {
                    SorcererStreetAudio.PlayMenuCancel(Map);
                    return;
                }

                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmChoice(ActionMenuCursor);
            }
        }

        private void AdvanceAI(GameTime gameTime)
        {
            AITimer += gameTime.ElapsedGameTime.TotalSeconds;
            if (AITimer < AIStepSeconds)
            {
                return;
            }

            AITimer = 0;
            if (ActionMenuCursor < AIChoiceIndex)
            {
                ++ActionMenuCursor;
                SorcererStreetAudio.PlayMenuCursor(Map);
                return;
            }

            SorcererStreetAudio.PlayMenuConfirm(Map);
            int ChoiceIndex = AIChoiceIndex;
            AIChoiceIndex = ListOfferedSpell.Count;
            ConfirmChoice(ChoiceIndex);
        }

        private void ConfirmChoice(int ChoiceIndex)
        {
            if (ChoiceIndex == ListOfferedSpell.Count)
            {
                Leave();
                return;
            }

            Map.PendingAISpellContext = AISelectedSpellContext;
            ListOfferedSpell[ChoiceIndex].OpenSpell(Map, CreateSpellContext(ListOfferedSpell[ChoiceIndex]));
        }

        private void Leave()
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCircle(Map, ActivePlayerIndex, ListOfferedSpell);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (IsSpellChoiceOver)
            {
                return;
            }

            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            DrawPrompt(g);
            DrawOfferedSpells(g);
        }

        private void DrawPrompt(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            Vector2 BoxPosition = new Vector2(95, 297) * Ratio;
            float BoxWidth = 430 * Ratio;
            string ChoiceText = "Cast a spell for free.";
            if (ActionMenuCursor == ListOfferedSpell.Count)
            {
                ChoiceText = "Leave the spell circle.";
            }

            MenuHelper.DrawBorderlessBox(g, BoxPosition, Convert.ToInt32(BoxWidth), Convert.ToInt32(96 * Ratio));
            g.DrawStringCentered(Map.fntMenuText, "Stopped at a spell circle.", BoxPosition + new Vector2(BoxWidth / 2, 34 * Ratio), Color.White);
            g.DrawStringCentered(Map.fntMenuText, ChoiceText, BoxPosition + new Vector2(BoxWidth / 2, 70 * Ratio), Color.White);
        }

        private void DrawOfferedSpells(CustomSpriteBatch g)
        {
            Color SpellColor = Color.White;
            if (!CanCastSpell())
            {
                SpellColor = Color.FromNonPremultiplied(100, 100, 100, 255);
            }

            for (int S = 0; S < ListOfferedSpell.Count; S++)
            {
                DrawCardInSlot(g, ListOfferedSpell[S].sprCard, SpellColor, S, S == ActionMenuCursor);
            }

            DrawCardInSlot(g, Map.sprEndTurn, Color.White, ListOfferedSpell.Count, ActionMenuCursor == ListOfferedSpell.Count);
            ActionPanelCardSelectionPhase.DrawHandCardCursor(g, ActionMenuCursor);
            if (ActionMenuCursor < ListOfferedSpell.Count)
            {
                ListOfferedSpell[ActionMenuCursor].DrawCardInfo(g, Map.Symbols, Map.fntMenuText, ActivePlayer, 0, 0, Map);
            }
        }

        private void DrawCardInSlot(CustomSpriteBatch g, Texture2D sprCard, Color CardColor, int CardSlot, bool Selected)
        {
            float CardX = ActionPanelCardSelectionPhase.GetHandCardCenter(CardSlot).X;
            ActionPanelCardSelectionPhase.DrawCardMiniature(g, sprCard, CardColor, Selected, CardX, ActionPanelCardSelectionPhase.HandCardScale, AnimationTimer, 0.02f);
        }
    }
}
