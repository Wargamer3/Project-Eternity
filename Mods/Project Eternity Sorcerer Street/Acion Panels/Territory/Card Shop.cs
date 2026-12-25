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
    public sealed class ActionPanelCardShop : ActionPanelSorcererStreet
    {
        private const string PanelName = "Card Shop";
        private const int MaximumHandSize = 6;
        private const double AIStepSeconds = 0.5;
        private static readonly string[] ArrayBookElement = new string[] { TerrainSorcererStreet.FireElement, TerrainSorcererStreet.WaterElement, TerrainSorcererStreet.EarthElement, TerrainSorcererStreet.AirElement };

        private readonly int ActivePlayerIndex;
        private readonly Player ActivePlayer;
        private readonly CardShopTerrain Shop;
        private bool IsConfirmingPurchase;
        private int ConfirmationCursor;
        private bool HasBoughtCard;
        private int AIChoiceIndex;
        private double AITimer;
        private float AnimationTimer;

        public ActionPanelCardShop(SorcererStreetMap Map, int ActivePlayerIndex, CardShopTerrain Shop)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.Shop = Shop;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            _ActiveInputManager = ActivePlayer.InputManager;
        }

        public override void OnSelect()
        {
            if (ActivePlayer.IsAIControlled())
            {
                ChooseCardForAI();
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (HasBoughtCard)
            {
                FinishPurchase();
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
            else if (IsConfirmingPurchase)
            {
                UpdateConfirmation();
            }
            else
            {
                UpdateCardSelection();
            }
        }

        private void UpdateCardSelection()
        {
            int ChoiceCount = Shop.ListSoldCard.Count + 1;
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
                if (ActionMenuCursor == Shop.ListSoldCard.Count)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    Leave();
                }
                else if (CanAffordCard(Shop.ListSoldCard[ActionMenuCursor]))
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    ConfirmationCursor = 0;
                    IsConfirmingPurchase = true;
                }
                else
                {
                    SorcererStreetAudio.PlayInsufficientMagic(Map);
                }
            }
        }

        private void UpdateConfirmation()
        {
            if (ActiveInputManager.InputUpPressed() || ActiveInputManager.InputDownPressed())
            {
                ConfirmationCursor = 1 - ConfirmationCursor;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (ActiveInputManager.InputConfirmPressed() && ConfirmationCursor == 0)
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                BuyCard(Shop.ListSoldCard[ActionMenuCursor]);
            }
            else if (ActiveInputManager.InputConfirmPressed() || ActiveInputManager.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                IsConfirmingPurchase = false;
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
            if (AIChoiceIndex == Shop.ListSoldCard.Count)
            {
                Leave();
            }
            else
            {
                BuyCard(Shop.ListSoldCard[AIChoiceIndex]);
            }
        }

        private void ChooseCardForAI()
        {
            AIChoiceIndex = Shop.ListSoldCard.Count;
            if (ActivePlayer.ListCardInHand.Count >= MaximumHandSize)
            {
                return;
            }

            PlayerCharacterAIParameters Preferences = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            List<string> ListMainElement = GetMainBookElementsForAI();
            for (int C = 0; C < Shop.ListSoldCard.Count; C++)
            {
                CreatureCard SoldCreature = Shop.GetSoldCreature(C);
                if (SoldCreature != null && !HasOneOfElements(SoldCreature, ListMainElement))
                {
                    continue;
                }

                if (Preferences.IsWillingToBuyCard(Shop.ListSoldCard[C], Shop.GetPrice(Shop.ListSoldCard[C]), ActivePlayer.Gold))
                {
                    AIChoiceIndex = C;
                    return;
                }
            }
        }

        /// <summary>
        /// The two elements with the most creatures in the book, or more when they have as many creatures as the second one.
        /// </summary>
        private List<string> GetMainBookElementsForAI()
        {
            List<int> ListCreatureCount = new List<int>();
            foreach (string BookElement in ArrayBookElement)
            {
                ListCreatureCount.Add(GetBookCreatureCountForAI(BookElement));
            }

            List<int> ListSortedCreatureCount = new List<int>(ListCreatureCount);
            ListSortedCreatureCount.Sort();
            int SecondHighestCount = ListSortedCreatureCount[ListSortedCreatureCount.Count - 2];

            List<string> ListMainElement = new List<string>();
            for (int E = 0; E < ArrayBookElement.Length; E++)
            {
                if (ListCreatureCount[E] > 0 && ListCreatureCount[E] >= SecondHighestCount)
                {
                    ListMainElement.Add(ArrayBookElement[E]);
                }
            }

            return ListMainElement;
        }

        private int GetBookCreatureCountForAI(string BookElement)
        {
            int CreatureCount = 0;
            for (int C = 0; C < ActivePlayer.ListCardInDeck.Count; C++)
            {
                CreatureCard BookCreature = ActivePlayer.GetCreatureInDeck(C);
                if (BookCreature != null && BattleTerrainBonuses.HasMatchingElement(BookCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), BookElement))
                {
                    ++CreatureCount;
                }
            }

            return CreatureCount;
        }

        private static bool HasOneOfElements(CreatureCard SoldCreature, List<string> ListElement)
        {
            foreach (string CreatureElement in ListElement)
            {
                if (BattleTerrainBonuses.HasMatchingElement(SoldCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), CreatureElement))
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanAffordCard(Card SoldCard)
        {
            return Shop.GetPrice(SoldCard) <= ActivePlayer.Gold;
        }

        private void BuyCard(Card SoldCard)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            int Price = Shop.GetPrice(SoldCard);
            ActivePlayer.Gold -= Price;
            ActivePlayer.ListCardInHand.Add(SoldCard.Copy(Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            Map.UpdateTotalMagic();
            HasBoughtCard = true;

            string PurchaseText = ActivePlayer.Name + " has bought\n" + SoldCard.Name + " for " + Price + "G.";
            AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, ActivePlayerIndex, PurchaseText, null));
        }

        private void FinishPurchase()
        {
            if (ActivePlayer.ListCardInHand.Count > MaximumHandSize)
            {
                AddToPanelListAndSelect(new ActionPanelDiscardCardPhase(Map, ActivePlayerIndex, MaximumHandSize));
            }
            else
            {
                Leave();
            }
        }

        private void Leave()
        {
            RemoveFromPanelList(this);
            if (!ListActionMenuChoice.HasMainPanel)
            {
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCardShop(Map, ActivePlayerIndex, Shop);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (HasBoughtCard)
            {
                return;
            }

            if (IsConfirmingPurchase)
            {
                Card ChosenCard = Shop.ListSoldCard[ActionMenuCursor];
                ChosenCard.DrawCard(g);
                ChosenCard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, ActivePlayer, 0, 0, Map);
                MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Buy this card for " + Shop.GetPrice(ChosenCard) + "G?", ConfirmationCursor);
                return;
            }

            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            DrawPrompt(g);
            DrawSoldCards(g);
        }

        private void DrawPrompt(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            Vector2 BoxPosition = new Vector2(95, 297) * Ratio;
            float BoxWidth = 430 * Ratio;
            string ChoiceText = "Leave the card shop.";
            if (ActionMenuCursor < Shop.ListSoldCard.Count)
            {
                ChoiceText = "Buy this card for " + Shop.GetPrice(Shop.ListSoldCard[ActionMenuCursor]) + "G.";
            }

            MenuHelper.DrawBorderlessBox(g, BoxPosition, Convert.ToInt32(BoxWidth), Convert.ToInt32(96 * Ratio));
            g.DrawStringCentered(Map.fntMenuText, "Stopped at a card shop.", BoxPosition + new Vector2(BoxWidth / 2, 34 * Ratio), Color.White);
            g.DrawStringCentered(Map.fntMenuText, ChoiceText, BoxPosition + new Vector2(BoxWidth / 2, 70 * Ratio), Color.White);
        }

        private void DrawSoldCards(CustomSpriteBatch g)
        {
            for (int C = 0; C < Shop.ListSoldCard.Count; C++)
            {
                Color CardColor = Color.White;
                if (!CanAffordCard(Shop.ListSoldCard[C]))
                {
                    CardColor = Color.FromNonPremultiplied(100, 100, 100, 255);
                }

                DrawCardInSlot(g, Shop.ListSoldCard[C].sprCard, CardColor, C, C == ActionMenuCursor);
            }

            bool IsLeaving = ActionMenuCursor == Shop.ListSoldCard.Count;
            DrawCardInSlot(g, Map.sprEndTurn, Color.White, CardShopStock.MaximumCardCount, IsLeaving);
            if (IsLeaving)
            {
                ActionPanelCardSelectionPhase.DrawHandCardCursor(g, CardShopStock.MaximumCardCount);
            }
            else
            {
                Shop.ListSoldCard[ActionMenuCursor].DrawCardInfo(g, Map.Symbols, Map.fntMenuText, ActivePlayer, 0, 0, Map);
                ActionPanelCardSelectionPhase.DrawHandCardCursor(g, ActionMenuCursor);
            }
        }

        private void DrawCardInSlot(CustomSpriteBatch g, Texture2D sprCard, Color CardColor, int CardSlot, bool Selected)
        {
            float CardX = ActionPanelCardSelectionPhase.GetHandCardCenter(CardSlot).X;
            ActionPanelCardSelectionPhase.DrawCardMiniature(g, sprCard, CardColor, Selected, CardX, ActionPanelCardSelectionPhase.HandCardScale, AnimationTimer, 0.02f);
        }
    }
}
