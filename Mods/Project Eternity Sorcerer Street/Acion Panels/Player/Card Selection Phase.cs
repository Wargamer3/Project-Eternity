using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.BattleMapScreen.Online;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class ActionPanelCardSelectionPhase : BattleMapActionPanel
    {

        protected readonly SorcererStreetMap Map;
        protected int ActivePlayerIndex;
        protected Player ActivePlayer;
        protected PlayerCharacterAIParameters PlayerAIParameter;
        protected int PlayerAICardToUseIndex;
        protected double AITimer;
        private readonly string CardType;
        protected AnimationPhases AnimationPhase;
        private float AnimationTimer;
        private string EndCardText;//Card on the far right used to close the pannel.
        public bool DrawDrawInfo;
        private bool CardSelected;
        private readonly List<Card> ListAvailableSpell;
        protected readonly List<Card> ListRejectedCard;
        protected override PlayerInput ActiveInputManager => throw new NotImplementedException();

        protected enum AnimationPhases { IntroAnimation, CardSelection }

        public ActionPanelCardSelectionPhase(string Name, SorcererStreetMap Map, string CardType, string EndCardText = "")
            : base(Name, Map.ListActionMenuChoice, false)
        {
            ListAvailableSpell = new List<Card>();
            ListRejectedCard = new List<Card>();
            this.Map = Map;
            this.CardType = CardType;
            this.EndCardText = EndCardText;
        }

        public ActionPanelCardSelectionPhase(string Name, ActionPanelHolder ListActionMenuChoice, SorcererStreetMap Map, int ActivePlayerIndex, string CardType, string EndCardText = "")
            : base(Name, ListActionMenuChoice, false)
        {
            ListAvailableSpell = new List<Card>();
            ListRejectedCard = new List<Card>();
            this.Map = Map;
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.CardType = CardType;
            this.EndCardText = EndCardText;

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            PlayerAIParameter = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
        }

        public override void OnSelect()
        {
            AnimationPhase = AnimationPhases.IntroAnimation;
            AnimationTimer = 0;
            RefreshAvailableSpells();

            if (!ActivePlayer.IsPlayerControlled)
            {
                ChooseCardForAI();
            }
        }

        protected virtual void ChooseCardForAI()
        {
            PlayerAICardToUseIndex = -1;
            List<Card> ListCardToUseInHand = GetAICardChoices();
            FinaliseCardSelection(ListCardToUseInHand);
        }

        protected virtual void FinaliseCardSelection(List<Card> ListCardToUseInHand)
        {
            if (ListCardToUseInHand.Count > 0)
            {
                PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.IndexOf(ListCardToUseInHand[RandomHelper.Next(ListCardToUseInHand.Count)]);
            }
            else
            {
                PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.Count;
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (AnimationPhase == AnimationPhases.IntroAnimation)
            {
                AnimationPhase = AnimationPhases.CardSelection;

                if (Map.OnlineClient != null)
                {
                    Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                }
            }
            else if (AnimationPhase == AnimationPhases.CardSelection)
            {
                HandleCardSelection(gameTime);
            }
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            UpdateAnimationTimer();
        }

        public void UpdateAnimationTimer()
        {
            ++AnimationTimer;
            if (AnimationTimer > 300)
            {
                AnimationTimer -= 300;
            }
        }

        private void HandleCardSelection(GameTime gameTime)
        {
            UpdateAnimationTimer();

            if (!ActivePlayer.IsPlayerControlled)
            {
                HandleCardSelectionAI(gameTime);
                return;
            }

            if (InputHelper.InputLeftPressed())
            {
                ActionMenuCursor--;
                if (ActionMenuCursor < 0)
                {
                    if (EndCardText != string.Empty)
                    {
                        ActionMenuCursor = ActivePlayer.ListCardInHand.Count;
                    }
                    else
                    {
                        ActionMenuCursor = ActivePlayer.ListCardInHand.Count - 1;
                    }

                    if (Map.OnlineClient != null)
                    {
                        Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                    }
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputRightPressed())
            {
                ActionMenuCursor++;
                if (ActionMenuCursor >= ActivePlayer.ListCardInHand.Count)
                {
                    if (EndCardText != string.Empty && ActionMenuCursor == ActivePlayer.ListCardInHand.Count)
                    {
                        ActionMenuCursor = ActivePlayer.ListCardInHand.Count;
                    }
                    else
                    {
                        ActionMenuCursor = 0;
                    }

                    if (Map.OnlineClient != null)
                    {
                        Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                    }
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (CanUseCard(ActionMenuCursor, out bool InsufficientGold))
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    OnCardSelected(ActivePlayer.ListCardInHand[ActionMenuCursor]);
                }
                else if (ActionMenuCursor == ActivePlayer.ListCardInHand.Count)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    OnEndCardSelected();
                }
                else if (InsufficientGold)
                {
                    SorcererStreetAudio.PlayInsufficientMagic(Map);
                }
            }
        }

        protected virtual void HandleCardSelectionAI(GameTime gameTime)
        {
            AITimer += gameTime.ElapsedGameTime.TotalSeconds;

            if (AITimer >= 0.5)
            {
                AITimer -= 0.5;

                if (CardSelected)
                {
                    ChooseCardForAI();//In case the card return to this menu
                    CardSelected = false;
                }

                if (PlayerAICardToUseIndex < ActionMenuCursor)
                {
                    --ActionMenuCursor;

                    if (Map.OnlineClient != null)
                    {
                        Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                    }
                }
                if (PlayerAICardToUseIndex > ActionMenuCursor)
                {
                    ++ActionMenuCursor;

                    if (Map.OnlineClient != null)
                    {
                        Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                    }
                }
                else if (PlayerAICardToUseIndex == ActionMenuCursor)
                {
                    if (CanUseCard(ActionMenuCursor))
                    {
                        CardSelected = true;
                        OnCardSelected(ActivePlayer.ListCardInHand[ActionMenuCursor]);
                    }
                    else if (ActionMenuCursor == ActivePlayer.ListCardInHand.Count)
                    {
                        OnEndCardSelected();
                    }
                }
            }
        }

        protected List<Card> GetAICardChoices(List<Card> ListEvaluatedCard = null)
        {
            List<Card> ListCardToUseInHand = new List<Card>();
            bool AIWantToUseCard = false;
            if (CardType == SpellCard.SpellCardType)
            {
                AIWantToUseCard = PlayerAIParameter.SpellCardsImportance >= RandomHelper.Next(10);
            }
            else if (CardType == CreatureCard.CreatureCardType)
            {
                AIWantToUseCard = PlayerAIParameter.CreatureCardsImportance >= RandomHelper.Next(10);
            }

            if (AIWantToUseCard)
            {
                for (int C = 0; C < ActivePlayer.ListCardInHand.Count; ++C)
                {
                    Card HandCard = ActivePlayer.ListCardInHand[C];
                    if (IsRejectedCard(HandCard) || (ListEvaluatedCard != null && ListEvaluatedCard.Contains(HandCard)))
                    {
                        continue;
                    }

                    if (HandCard.CardType == CardType && CanUseCard(C))
                    {
                        int Price = HandCard.MagicCost;
                        if (CardType == SpellCard.SpellCardType)
                        {
                            Price = ActivePlayer.GetFinalCardCost(HandCard, Map);
                        }
                        if (PlayerAIParameter.IsWillingToPurchase(ActivePlayer.Gold, Price))
                        {
                            ListCardToUseInHand.Add(HandCard);
                        }
                    }
                }
            }
            return ListCardToUseInHand;
        }

        private bool CanUseCard(int CardIndex)
        {
            return CanUseCard(CardIndex, out _);
        }

        private bool CanUseCard(int CardIndex, out bool InsufficientGold)
        {
            InsufficientGold = false;
            if (CardIndex >= ActivePlayer.ListCardInHand.Count)
            {
                return false;
            }

            Card HandCard = ActivePlayer.ListCardInHand[CardIndex];
            if (CardType == null || HandCard.CardType == CardType)
            {
                return CanSelectCard(HandCard, out InsufficientGold);
            }
            else if (CardType == "Support Creature")
            {
                if (HandCard.CardType != CreatureCard.CreatureCardType && HandCard.CardType != ItemCard.ItemCardType)
                {
                    return false;
                }

                bool CanUseSupportCreature;
                if (ActivePlayerIndex == Map.ActivePlayerIndex)
                {
                    CanUseSupportCreature = Map.GlobalSorcererStreetBattleContext.SelfCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).SupportCreature;
                }
                else
                {
                    CanUseSupportCreature = Map.GlobalSorcererStreetBattleContext.OpponentCreature.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).SupportCreature;
                }

                CreatureCard HandCreature = ActivePlayer.GetCreatureInHand(CardIndex);
                if (HandCreature != null && !CanUseSupportCreature && !HandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Battle).ItemCreature)
                {
                    return false;
                }
                return CanSelectCard(HandCard, out InsufficientGold);
            }
            return false;
        }

        protected virtual bool CanSelectCard(Card HandCard, out bool InsufficientGold)
        {
            if (CardType == CreatureCard.CreatureCardType)
            {
                CreatureCard HandCreature = ActivePlayer.GetCreatureInHand(ActivePlayer.ListCardInHand.IndexOf(HandCard));
                return Map.CanSummonCreature(ActivePlayer, HandCreature, Map.GetTerrain(ActivePlayer.GamePiece.Position), out InsufficientGold);
            }
            return ActivePlayer.CanUseCard(HandCard, Map, null, out InsufficientGold);
        }

        protected bool IsRejectedCard(Card HandCard)
        {
            return ListRejectedCard.Contains(HandCard);
        }

        public void RejectCard(Card Card)
        {
            if (Card != null && !ListRejectedCard.Contains(Card))
            {
                ListRejectedCard.Add(Card);
            }
        }

        public static void AbandonCard(SorcererStreetMap Map, Card CastingCard)
        {
            if (Map.PendingTerritoryAbility != null && Map.PendingTerritoryAbility.Source == CastingCard)
            {
                Map.CancelTerritoryAbility();
                return;
            }
            foreach (ActionPanel Panel in Map.ListActionMenuChoice.GetActionPanels())
            {
                if (Panel is ActionPanelCardSelectionPhase Selection)
                {
                    Selection.RejectCard(CastingCard);
                }
            }
        }

        public void PrepareToRollDice()
        {
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelRollDicePhase(Map, ActivePlayerIndex));
        }

        public void ResumeAfterCast()
        {
            ActionMenuCursor = Math.Min(ActionMenuCursor, ActivePlayer.ListCardInHand.Count);
            CardSelected = false;
            RefreshAvailableSpells();
            if (!ActivePlayer.IsPlayerControlled)
            {
                ChooseCardForAI();
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public virtual void OnCardSelected(Card CardSelected)
        {
            ActionPanelSorcererStreet NextPanel = CardSelected.ActivateOnMap(Map, ActivePlayerIndex);
            if (NextPanel != null)
            {
                //Spin card to card view screen
                AddToPanelListAndSelect(NextPanel);
            }
        }

        public virtual void OnEndCardSelected()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            RefreshAvailableSpells();
        }

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
            AnimationPhase = (AnimationPhases)ArrayUpdateData[0];
            ActionMenuCursor = ArrayUpdateData[1];
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
        }

        public override byte[] DoWriteUpdate()
        {
            return new byte[] { (byte)AnimationPhase, (byte)ActionMenuCursor };
        }

        private void RefreshAvailableSpells()
        {
            if (CardType != SpellCard.SpellCardType)
            {
                return;
            }

            ListAvailableSpell.Clear();
            foreach (Card HandCard in ActivePlayer.ListCardInHand)
            {
                if (HandCard.CardType == CardType && ActivePlayer.CanUseCard(HandCard, Map))
                {
                    ListAvailableSpell.Add(HandCard);
                }
            }
        }

        private bool IsCardDimmed(Card HandCard, bool DuringTransition)
        {
            if (CardType == null)
            {
                return false;
            }
            if (CardType == SpellCard.SpellCardType)
            {
                return !ListAvailableSpell.Contains(HandCard);
            }
            if (HandCard.CardType != CardType)
            {
                return true;
            }

            return CanSelectCard(HandCard, out _) == DuringTransition;
        }

        public void DrawIntro(CustomSpriteBatch g)
        {
            //Have every cards flips to reveal themselves
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                Color CardColor = Color.White;
                if (IsCardDimmed(ActivePlayer.ListCardInHand[C], true))
                {
                    CardColor = Color.FromNonPremultiplied(100, 100, 100, 255);
                }

                DrawCardMiniature(g, GameScreen.sprPixel, CardColor, C * 80 + 10, 0.26f);
            }

            if (EndCardText != string.Empty)
            {
                DrawCardMiniature(g, GameScreen.sprPixel, Color.Green, Constants.Width - 140, 0.26f);
            }
        }

        public void DrawOutro(CustomSpriteBatch g)
        {
            //Have every cards flips to reveal themselves
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                Color CardColor = Color.White;
                if (IsCardDimmed(ActivePlayer.ListCardInHand[C], true))
                {
                    CardColor = Color.FromNonPremultiplied(100, 100, 100, 255);
                }

                DrawCardMiniature(g, GameScreen.sprPixel, CardColor, C * 80 + 10, 0.26f);
            }

            if (EndCardText != string.Empty)
            {
                DrawCardMiniature(g, GameScreen.sprPixel, Color.Green, Constants.Width - 140, 0.26f);
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (AnimationPhase == AnimationPhases.IntroAnimation)
            {
                DrawIntro(g);
            }
            else if (AnimationPhase == AnimationPhases.CardSelection)
            {
                DrawArrows(g);
                //Display END at the right of the cards in the hand to end your turn
                //Display Start at the right of the cards in the hand for a battle

                float Scale = 0.545f;
                int DistanceBetweenCard = 234;
                for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
                {
                    Color CardColor = Color.White;
                    if (IsCardDimmed(ActivePlayer.ListCardInHand[C], false))
                    {
                        CardColor = Color.FromNonPremultiplied(100, 100, 100, 255);
                    }

                    DrawCardMiniature(g, ActivePlayer.ListCardInHand[C].sprCard, CardColor, C == ActionMenuCursor, C * DistanceBetweenCard + DistanceBetweenCard + 27, Scale, AnimationTimer, 0.02f);
                }

                if (DrawDrawInfo && ActionMenuCursor < ActivePlayer.ListCardInHand.Count)
                {
                    ActivePlayer.ListCardInHand[ActionMenuCursor].DrawCardInfo(g, Map.Symbols, Map.fntMenuText, ActivePlayer, 0, 0, Map);
                }

                if (EndCardText != string.Empty)
                {
                    DrawCardMiniature(g, Map.sprEndTurn, Color.White, ActionMenuCursor == ActivePlayer.ListCardInHand.Count, 6 * DistanceBetweenCard + DistanceBetweenCard, Scale, AnimationTimer, 0.05f);
                }

                int CursorPositionX = DistanceBetweenCard / 2 + DistanceBetweenCard * ActionMenuCursor;
                if (ActionMenuCursor == ActivePlayer.ListCardInHand.Count)
                {
                    CursorPositionX = DistanceBetweenCard / 2 + DistanceBetweenCard * 6;
                }

                MenuHelper.DrawFingerIcon(g, new Vector2(CursorPositionX, Constants.Height - Constants.Height / 6));
            }
        }

        public virtual void DrawArrows(CustomSpriteBatch g)
        {
        }

        private void DrawCardMiniature(CustomSpriteBatch g, Texture2D sprCard, Color CardFrontColor, float X, float MaxScale)
        {
            float RealRotationTimer = AnimationTimer % MathHelper.TwoPi;
            float Y = Constants.Width - 140;

            float FinalScale = (float)Math.Sin(RealRotationTimer) * MaxScale;

            Card.DrawCardMiniature(g, sprCard, GameScreen.sprPixel, CardFrontColor, X, Y, FinalScale, MaxScale, RealRotationTimer < MathHelper.Pi);
        }

        private static void DrawCardMiniature(CustomSpriteBatch g, Texture2D sprCard, Color CardFrontColor, bool Selected, float X, float MaxScale, float AnimationTimer, float ExtraAnimationScale)
        {
            float Y = 870;

            float Scale = ExtraAnimationScale;
            if (Selected)
            {
                if (AnimationTimer < 150)
                {
                    Scale = AnimationTimer / 150f * ExtraAnimationScale;
                }
                else
                {
                    Scale = (300 - AnimationTimer) / 150f * ExtraAnimationScale;
                }
            }

            float FinalScale = MaxScale + Scale;
            Card.DrawCardMiniatureCentered(g, sprCard, GameScreen.sprPixel, CardFrontColor, X, Y, -FinalScale, FinalScale, false);
        }
    }
}
