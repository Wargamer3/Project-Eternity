using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelDiscardCardPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "DiscardCard";
        private const int ImportanceBase = 10;
        private const int StatKeepScoreDivisor = 9;
        private const int NoDiscardKeepScore = 10000;
        private const int SacrificeKeepScore = -10;
        private const int NeutralKeepScore = -30;
        private const int MultiElementKeepScore = 10;
        private const int GlobalAbilityKeepScore = 20;
        private const int EnchantedKeepScore = 20;
        private const int TerritoryAbilityKeepScore = 20;
        private const int CrowdedElementCount = 2;
        private const int CrowdedElementKeepScore = -30;
        private const int DuplicateKeepScore = -20;
        private const int DefenseItemKeepScore = 25;
        private const int ArmorKeepScore = 5;
        private const int ToolKeepScore = 15;
        private const int ScrollKeepScore = -15;
        private const int ItemTypeKeepScore = 30;
        private const double DiscardAnimationSeconds = 0.6;
        private const float DiscardAnimationRise = 0.2f;
        private static readonly string[] ArrayCardElement = new string[] { TerrainSorcererStreet.FireElement, TerrainSorcererStreet.WaterElement, TerrainSorcererStreet.EarthElement, TerrainSorcererStreet.AirElement };

        private int MaximumCardsAllowed;
        private Card PendingDiscard;
        private int ConfirmCursor;
        private Card DiscardedCard;
        private int DiscardedCardIndex;
        private double DiscardSeconds;

        public ActionPanelDiscardCardPhase(SorcererStreetMap Map)
            : base(PanelName, Map, null)
        {
            DrawDrawInfo = true;
        }

        public ActionPanelDiscardCardPhase(SorcererStreetMap Map, int ActivePlayerIndex, int MaximumCardsAllowed)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, null)
        {
            DrawDrawInfo = true;

            this.MaximumCardsAllowed = MaximumCardsAllowed;
        }

        public override void OnSelect()
        {
            AnimationPhase = AnimationPhases.CardSelection;
            if (ActivePlayer.ListCardInHand.Count <= MaximumCardsAllowed)
            {
                RemoveFromPanelList(this);
            }
            else
            {
                SorcererStreetAudio.PlayDiscard(Map);
                if (ActivePlayer.IsAIControlled())
                {
                    ChooseCardForAI();
                }
            }
        }

        protected override bool CanSelectCard(Card HandCard, out bool InsufficientGold)
        {
            InsufficientGold = false;
            return true;
        }

        protected override void ChooseCardForAI()
        {
            string DiscardedCardType = GetDiscardedCardTypeAI();
            AISpellForecast Forecast = new AISpellForecast(Map, ActivePlayer, PlayerAIParameter.GetGoldReserve());
            PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.Count - 1;
            long LowestKeepScore = NoDiscardKeepScore;
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                if (ActivePlayer.ListCardInHand[C].CardType != DiscardedCardType)
                {
                    continue;
                }

                long KeepScore = GetKeepScoreAI(C, Forecast) + DuplicateKeepScore * GetDuplicateCountAI(C);
                if (KeepScore < LowestKeepScore)
                {
                    LowestKeepScore = KeepScore;
                    PlayerAICardToUseIndex = C;
                }
            }
        }

        private string GetDiscardedCardTypeAI()
        {
            int CreatureCount = 0;
            int ItemCount = 0;
            int SpellCount = 0;
            foreach (Card HandCard in ActivePlayer.ListCardInHand)
            {
                if (HandCard.CardType == CreatureCard.CreatureCardType)
                {
                    ++CreatureCount;
                }
                else if (HandCard.CardType == ItemCard.ItemCardType)
                {
                    ++ItemCount;
                }
                else if (HandCard.CardType == SpellCard.SpellCardType)
                {
                    ++SpellCount;
                }
            }

            int CreatureWeight = (ImportanceBase - PlayerAIParameter.CreatureCardsImportance) * CreatureCount;
            int ItemWeight = (ImportanceBase - PlayerAIParameter.ItemCardsImportance) * ItemCount;
            int SpellWeight = (ImportanceBase - PlayerAIParameter.SpellCardsImportance) * SpellCount;
            if (SpellWeight < CreatureWeight && ItemWeight <= CreatureWeight)
            {
                return CreatureCard.CreatureCardType;
            }

            if (ItemWeight < CreatureWeight || ItemWeight < SpellWeight)
            {
                return SpellCard.SpellCardType;
            }

            return ItemCard.ItemCardType;
        }

        private long GetKeepScoreAI(int HandIndex, AISpellForecast Forecast)
        {
            CreatureCard HandCreature = ActivePlayer.GetCreatureInHand(HandIndex);
            if (HandCreature != null)
            {
                return GetCreatureKeepScoreAI(HandCreature);
            }

            ItemCard HandItem = ActivePlayer.GetItemInHand(HandIndex);
            if (HandItem != null)
            {
                return GetItemKeepScoreAI(HandItem);
            }

            return Forecast.GetSpellValueForAI(ActivePlayer.ListCardInHand[HandIndex], out _);
        }

        private long GetCreatureKeepScoreAI(CreatureCard HandCreature)
        {
            long KeepScore = (ImportanceBase - PlayerAIParameter.InvasionAggressiveness) * HandCreature.CurrentST / StatKeepScoreDivisor
                + PlayerAIParameter.CreatureSummonCost * HandCreature.CurrentHP / StatKeepScoreDivisor + HandCreature.CurrentHP + HandCreature.CurrentST;
            foreach (KeyValuePair<CreatureCard.ElementalAffinity, int> LandRequirement in HandCreature.DicTerrainRequiement)
            {
                int OwnedLandCount = GetOwnedLandCountAI(LandRequirement.Key.ToString());
                if (LandRequirement.Value == 1 && OwnedLandCount == 0)
                {
                    KeepScore /= 2;
                }
                else if (LandRequirement.Value >= 2 && OwnedLandCount < 2)
                {
                    KeepScore /= 4;
                }
            }

            if (ActionPanelCreatureSummon.GetSummonDiscardCount(Map, HandCreature) > 0)
            {
                KeepScore += SacrificeKeepScore;
            }

            List<string> ListCreatureElement = GetCardElementsAI(HandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None));
            if (ListCreatureElement.Count == 0)
            {
                KeepScore += NeutralKeepScore;
            }
            else if (ListCreatureElement.Count > 1)
            {
                KeepScore += MultiElementKeepScore;
            }

            KeepScore += GetCreatureAbilityKeepScoreAI(HandCreature);
            foreach (string CreatureElement in ListCreatureElement)
            {
                int ElementCreatureCount = GetHandCreatureCountAI(CreatureElement);
                if (ElementCreatureCount > CrowdedElementCount)
                {
                    KeepScore += CrowdedElementKeepScore * ElementCreatureCount;
                }
            }

            return KeepScore;
        }

        private int GetCreatureAbilityKeepScoreAI(CreatureCard HandCreature)
        {
            TerrainSorcererStreet PlayerTerritory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            AIEffectPreview CreaturePreview = new AIEffectPreview(new AIExpectedCreatureState(PlayerTerritory, ActivePlayer, HandCreature));
            CreaturePreview.PreviewCardEffects(Map.SorcererStreetParams, HandCreature);
            int KeepScore = CreaturePreview.ExpectedCreatureState.HandKeepScore;
            if (HandCreature.GlobalAbilities.HasAnyAbility())
            {
                KeepScore += GlobalAbilityKeepScore;
            }

            if (HandCreature.HasActivationForRequirement(SorcererStreetMap.OnSummonedRequirementName))
            {
                KeepScore += EnchantedKeepScore;
            }

            if (HandCreature.TerritoryAbility != null)
            {
                KeepScore += TerritoryAbilityKeepScore;
            }

            return KeepScore;
        }

        private long GetItemKeepScoreAI(ItemCard HandItem)
        {
            long KeepScore = 0;
            AIExpectedCreatureState ExpectedHolder = GetExpectedItemHolderAI(HandItem);
            if (ExpectedHolder != null)
            {
                KeepScore = (ImportanceBase - PlayerAIParameter.InvasionAggressiveness) * ExpectedHolder.BonusST + PlayerAIParameter.CreatureSummonCost * ExpectedHolder.BonusHP
                    + DefenseItemKeepScore * PlayerAIParameter.CreatureSummonCost * ExpectedHolder.DefenseAbilityCount;
            }

            switch (HandItem.ItemType)
            {
                case ItemCard.ItemTypes.Armor:
                    KeepScore += ArmorKeepScore;
                    break;

                case ItemCard.ItemTypes.Tools:
                    KeepScore += ToolKeepScore;
                    break;

                case ItemCard.ItemTypes.Scrolls:
                    KeepScore += ScrollKeepScore;
                    break;
            }

            return KeepScore + ItemTypeKeepScore - ItemTypeKeepScore * GetHandItemCountAI(HandItem.ItemType);
        }

        private AIExpectedCreatureState GetExpectedItemHolderAI(ItemCard HandItem)
        {
            TerrainSorcererStreet HolderTerritory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            CreatureCard Holder = null;
            if (ActivePlayer.ListSummonedCreature.Count > 0)
            {
                HolderTerritory = ActivePlayer.ListSummonedCreature[0];
                Holder = HolderTerritory.DefendingCreature;
            }

            for (int C = 0; C < ActivePlayer.ListCardInHand.Count && Holder == null; C++)
            {
                Holder = ActivePlayer.GetCreatureInHand(C);
            }

            if (Holder == null)
            {
                return null;
            }

            AIEffectPreview ItemPreview = new AIEffectPreview(new AIExpectedCreatureState(HolderTerritory, ActivePlayer, Holder));
            ItemPreview.PreviewCardEffects(Map.SorcererStreetParams, HandItem);
            return ItemPreview.ExpectedCreatureState;
        }

        private int GetDuplicateCountAI(int HandIndex)
        {
            string HandCardPath = ActivePlayer.ListCardInHand[HandIndex].Path;
            int DuplicateCount = 0;
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                if (C != HandIndex && ActivePlayer.ListCardInHand[C].Path == HandCardPath)
                {
                    ++DuplicateCount;
                }
            }

            return DuplicateCount;
        }

        private int GetOwnedLandCountAI(string Element)
        {
            int OwnedLandCount = 0;
            foreach (TerrainSorcererStreet OwnedTerritory in ActivePlayer.ListSummonedCreature)
            {
                if (OwnedTerritory.DefendingCreature != null && Map.TerrainHolder.ListTerrainType[OwnedTerritory.TerrainTypeIndex] == Element)
                {
                    ++OwnedLandCount;
                }
            }

            return OwnedLandCount;
        }

        private int GetHandCreatureCountAI(string Element)
        {
            int ElementCreatureCount = 0;
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                CreatureCard HandCreature = ActivePlayer.GetCreatureInHand(C);
                if (HandCreature != null && BattleTerrainBonuses.HasMatchingElement(HandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), Element))
                {
                    ++ElementCreatureCount;
                }
            }

            return ElementCreatureCount;
        }

        private int GetHandItemCountAI(ItemCard.ItemTypes ItemType)
        {
            int ItemTypeCount = 0;
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                ItemCard HandItem = ActivePlayer.GetItemInHand(C);
                if (HandItem != null && HandItem.ItemType == ItemType)
                {
                    ++ItemTypeCount;
                }
            }

            return ItemTypeCount;
        }

        private static List<string> GetCardElementsAI(CardAbilities Abilities)
        {
            List<string> ListCardElement = new List<string>();
            foreach (string Element in ArrayCardElement)
            {
                if (BattleTerrainBonuses.HasMatchingElement(Abilities, Element))
                {
                    ListCardElement.Add(Element);
                }
            }

            return ListCardElement;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (DiscardedCard != null)
            {
                DiscardSeconds += gameTime.ElapsedGameTime.TotalSeconds;
                if (DiscardSeconds >= DiscardAnimationSeconds)
                {
                    FinishDiscard();
                }
                return;
            }

            if (PendingDiscard == null)
            {
                base.DoUpdate(gameTime);
                return;
            }

            if (InputHelper.InputUpPressed() || InputHelper.InputDownPressed())
            {
                ConfirmCursor = 1 - ConfirmCursor;
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed() && ConfirmCursor == 0)
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                Card ConfirmedDiscard = PendingDiscard;
                PendingDiscard = null;
                DiscardCard(ConfirmedDiscard);
            }
            else if (InputHelper.InputConfirmPressed() || InputHelper.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                PendingDiscard = null;
            }
        }

        public override void OnCardSelected(Card CardSelected)
        {
            if (!ActivePlayer.IsAIControlled())
            {
                PendingDiscard = CardSelected;
                ConfirmCursor = 0;
                return;
            }

            DiscardCard(CardSelected);
        }

        private void DiscardCard(Card CardSelected)
        {
            DiscardedCard = CardSelected;
            DiscardedCardIndex = ActivePlayer.ListCardInHand.IndexOf(CardSelected);
            DiscardSeconds = 0;
            ActivePlayer.ListCardInHand.Remove(CardSelected);
            SorcererStreetAudio.PlayCardDiscarded(Map);
        }

        private void FinishDiscard()
        {
            DiscardedCard = null;
            if (ActivePlayer.ListCardInHand.Count <= MaximumCardsAllowed)
            {
                RemoveFromPanelList(this);
            }
            else
            {
                ActionMenuCursor = Math.Min(ActionMenuCursor, ActivePlayer.ListCardInHand.Count - 1);
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDiscardCardPhase(Map);
        }

        private void DrawDiscardAnimation(CustomSpriteBatch g)
        {
            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                int HandPosition = C;
                if (C >= DiscardedCardIndex)
                {
                    HandPosition = C + 1;
                }

                Texture2D sprHandCard = HandCardDisplay.GetImage(Map, ActivePlayer.ListCardInHand[C], ActivePlayer, ActivePlayer);
                DrawCardMiniature(g, sprHandCard, Color.White, false, GetHandCardCenter(HandPosition).X, HandCardScale, 0f, 0f);
            }

            float Progress = Convert.ToSingle(DiscardSeconds / DiscardAnimationSeconds);
            float Scale = HandCardScale * (1 - Progress / 2);
            Vector2 DiscardPosition = GetHandCardCenter(DiscardedCardIndex) - new Vector2(0, Progress * DiscardAnimationRise * Constants.Height);
            Texture2D sprDiscardedCard = HandCardDisplay.GetImage(Map, DiscardedCard, ActivePlayer, ActivePlayer);
            Card.DrawCardMiniatureCentered(g, sprDiscardedCard, GameScreen.sprPixel, Color.White * (1 - Progress), DiscardPosition.X, DiscardPosition.Y, -Scale, Scale, false);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (DiscardedCard != null)
            {
                DrawDiscardAnimation(g);
                ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
                return;
            }

            float Ratio = Constants.Height / 720f;
            int BoxWidth = (int)(353 * Ratio);
            int BoxHeight = (int)(40 * Ratio);
            int X = (int)(93 * Ratio);
            int Y = (int)(300 * Ratio);

            if (PendingDiscard != null)
            {
                PendingDiscard.DrawCard(g);
                PendingDiscard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, ActivePlayer, 0, 0, Map);
                MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Discard this card?", ConfirmCursor);
                return;
            }

            base.Draw(g);
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            MenuHelper.DrawBox(g, new Vector2(X, Y), BoxWidth, BoxHeight);
            g.DrawStringCentered(Map.fntMenuText, "Discard a card", new Vector2(X + BoxWidth / 2, Y + BoxHeight / 2), Color.White);
        }
    }
}
