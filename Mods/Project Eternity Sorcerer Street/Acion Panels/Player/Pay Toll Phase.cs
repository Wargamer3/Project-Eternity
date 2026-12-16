using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelPayTollPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "PayToll";
        private static readonly int[] ArrayMinimumCapturePercent = new int[]
        { 30, 35, 40, 45, 51, 60, 70, 85, 100 };

        private readonly TerrainSorcererStreet ActiveTerrain;
        private Card _ForecastedCard;
        private bool WaitingForTollQuotes;
        private int PendingToll;
        private AIBattleForecast.ItemForecast _InvasionForecast;

        public ActionPanelPayTollPhase(SorcererStreetMap Map)
            : base(PanelName, Map, CreatureCard.CreatureCardType)
        {
        }

        public ActionPanelPayTollPhase(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, CreatureCard.CreatureCardType, "Pay")
        {
            this.ActiveTerrain = ActiveTerrain;
        }

        public override void OnSelect()
        {
            _ForecastedCard = null;
            _InvasionForecast = null;
            base.OnSelect();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (WaitingForTollQuotes)
            {
                FinishPayment();
                return;
            }

            base.DoUpdate(gameTime);
            if (ActivePlayer.IsPlayerControlled && AnimationPhase == AnimationPhases.CardSelection)
            {
                UpdateInvasionForecast();
            }
        }

        private void UpdateInvasionForecast()
        {
            Card SelectedCard = null;
            if (ActionMenuCursor < ActivePlayer.ListCardInHand.Count)
            {
                SelectedCard = ActivePlayer.ListCardInHand[ActionMenuCursor];
            }
            if (_ForecastedCard == SelectedCard)
            {
                return;
            }

            _ForecastedCard = SelectedCard;
            _InvasionForecast = null;
            if (SelectedCard == null || SelectedCard.CardType != CreatureCard.CreatureCardType || !CanSelectCard(SelectedCard, out _))
            {
                return;
            }

            CreatureCard InvadingCreature = ActivePlayer.GetCreatureInHand(ActionMenuCursor);
            int SummonCost = ActivePlayer.GetFinalCardCost(InvadingCreature, Map);
            List<Card> ListSacrifice = ActionPanelSummonSacrifices.GetCheapestCreatureSacrifices(ActivePlayer, InvadingCreature, ActionPanelCreatureSummon.GetSummonDiscardCount(Map, InvadingCreature));
            AIBattleForecast Forecast = new AIBattleForecast(Map, ActiveTerrain, ActivePlayerIndex);
            _InvasionForecast = Forecast.ChooseInvasionItem(InvadingCreature, SummonCost, ListSacrifice);
        }

        protected override bool CanSelectCard(Card HandCard, out bool InsufficientGold)
        {
            InsufficientGold = false;
            if (!ActiveTerrain.CanBeInvadedBy(ActivePlayer))
            {
                return false;
            }
            CreatureCard HandCreature = ActivePlayer.GetCreatureInHand(ActivePlayer.ListCardInHand.IndexOf(HandCard));
            return ActionPanelCreatureSummon.CanSummonCreature(Map, ActivePlayer, HandCreature, ActiveTerrain, out InsufficientGold);
        }

        protected override void ChooseCardForAI()
        {
            PlayerAICardToUseIndex = GetBestInvasionForAI(Map, ActivePlayerIndex, ActiveTerrain, ListRejectedCard, out _);
        }

        public static int GetBestInvasionForAI(SorcererStreetMap Map, int InvaderIndex, TerrainSorcererStreet Territory, List<Card> ListRejectedCard, out long BestInvasionGain)
        {
            Player Invader = Map.ListPlayer[InvaderIndex];
            int BestHandIndex = Invader.ListCardInHand.Count;
            BestInvasionGain = 0;
            if (!Territory.CanBeInvadedBy(Invader))
            {
                return BestHandIndex;
            }

            List<int> ListInvadingHandIndex = new List<int>();
            for (int C = 0; C < Invader.ListCardInHand.Count; C++)
            {
                CreatureCard Creature = Invader.GetCreatureInHand(C);
                if (Creature != null && (ListRejectedCard == null || !ListRejectedCard.Contains(Creature)) && ActionPanelCreatureSummon.CanSummonCreature(Map, Invader, Creature, Territory))
                {
                    ListInvadingHandIndex.Add(C);
                }
            }
            if (ListInvadingHandIndex.Count == 0)
            {
                return BestHandIndex;
            }

            int Toll = GetToll(Invader, Territory);
            AIBattleForecast Trial = new AIBattleForecast(Map, Territory, InvaderIndex);
            int MinimumCapturePercent = GetMinimumCapturePercent(Invader);
            long BestValue = 0;
            int BestSummonCost = 0;
            foreach (int HandIndex in ListInvadingHandIndex)
            {
                CreatureCard Creature = Invader.GetCreatureInHand(HandIndex);
                int SummonCost = Invader.GetFinalCardCost(Creature, Map);
                long InvasionGoldEstimate = GetInvasionValue(Map, Invader, Territory, Trial, Creature, SummonCost, Toll, MinimumCapturePercent);
                if (InvasionGoldEstimate > BestValue || (InvasionGoldEstimate > 0 && InvasionGoldEstimate == BestValue && SummonCost < BestSummonCost))
                {
                    BestValue = InvasionGoldEstimate;
                    BestSummonCost = SummonCost;
                    BestHandIndex = HandIndex;
                }
            }

            BestInvasionGain = BestValue / AIBattleForecast.ItemSampleCount;
            return BestHandIndex;
        }

        public static int GetMinimumCapturePercent(Player Invader)
        {
            int Aggressiveness = Invader.Inventory.Character.Character.PlayerCharacterAIParameter.InvasionAggressiveness;
            return ArrayMinimumCapturePercent[Math.Clamp(Aggressiveness, 1, 9) - 1];
        }

        private static long GetInvasionValue(SorcererStreetMap Map, Player Invader, TerrainSorcererStreet Territory, AIBattleForecast Trial, CreatureCard Creature, int SummonCost, int Toll,
            int MinimumCapturePercent)
        {
            List<Card> ListSacrifice = ActionPanelSummonSacrifices.GetCheapestCreatureSacrifices(Invader, Creature, ActionPanelCreatureSummon.GetSummonDiscardCount(Map, Creature));
            AIBattleForecast.ItemForecast Equipment = Trial.ChooseInvasionItem(Creature, SummonCost, ListSacrifice);
            if (Equipment.Captures * 100 < AIBattleForecast.ItemSampleCount * MinimumCapturePercent)
            {
                return 0;
            }

            long TotalCost = Convert.ToInt64(SummonCost) + Equipment.Cost;
            foreach (Card CardToSacrifice in ListSacrifice)
            {
                TotalCost += CardToSacrifice.MagicCost;
            }

            int TerritoryValue = Math.Max(Territory.BaseValue, Territory.CurrentValue);
            return Convert.ToInt64(Equipment.Captures) * TerritoryValue + Convert.ToInt64(Equipment.DefenderLosesLand) * Toll - TotalCost * AIBattleForecast.ItemSampleCount;
        }

        public override void OnCardSelected(Card CardSelected)
        {
            AddToPanelListAndSelect(new ActionPanelConfirmCreatureSummonBattle(Map, ActivePlayerIndex, (CreatureCard)CardSelected));
        }

        public override void OnEndCardSelected()
        {
            PendingToll = GetToll(ActivePlayer, ActiveTerrain);
            WaitingForTollQuotes = ShowTollQuotes(Map, ActivePlayer, ActiveTerrain.PlayerOwner, PendingToll);
            if (!WaitingForTollQuotes)
            {
                FinishPayment();
            }
        }

        private void FinishPayment()
        {
            WaitingForTollQuotes = false;
            PayToll(Map, ActivePlayer, ActiveTerrain, PendingToll);
            Map.EndPlayerPhase();
        }

        public static bool ShowTollQuotes(SorcererStreetMap Map, Player PayingPlayer, Player TollRecipient, int Toll)
        {
            if (Toll <= 0 || !ActionPanelDialogPhase.CanShowQuotes(Map))
            {
                return false;
            }

            int QuoteChance = 40;
            if (Toll >= 1000)
            {
                QuoteChance = 90;
            }
            else if (Toll >= 200)
            {
                QuoteChance = 75;
            }

            ActionPanelDialogPhase PayerDialog = null;
            if (ActionPanelDialogPhase.CanSpeak(PayingPlayer))
            {
                PlayerCharacter Character = PayingPlayer.Inventory.Character.Character;
                QuoteSet TollLossQuotes = Character.SmallMoneyLoss;
                if (Toll >= 1000)
                {
                    TollLossQuotes = Character.LargeMoneyLoss;
                }
                else if (Toll >= 200)
                {
                    TollLossQuotes = Character.MediumMoneyLoss;
                }

                PayerDialog = ActionPanelDialogPhase.GetQuotePanel(Map, PayingPlayer, TollLossQuotes, TollRecipient);
                if (PayerDialog != null && RandomHelper.Next(100) >= QuoteChance)
                {
                    return false;
                }
            }

            bool RecipientSpeaking = false;
            if (!TollRecipient.IsPlayerControlled && ActionPanelDialogPhase.CanSpeak(TollRecipient) && RandomHelper.Next(100) < QuoteChance)
            {
                PlayerCharacter Character = TollRecipient.Inventory.Character.Character;
                QuoteSet TollGainQuotes = Character.SmallMoneyGains;
                if (Toll >= 1000)
                {
                    TollGainQuotes = Character.BigMoneyGains;
                }
                else if (Toll >= 200)
                {
                    TollGainQuotes = Character.MediumMoneyGains;
                }

                RecipientSpeaking = ActionPanelDialogPhase.ShowQuote(Map, TollRecipient, TollGainQuotes, PayingPlayer);
            }

            if (PayerDialog != null)
            {
                // The last panel added takes input first.
                Map.ListActionMenuChoice.AddToPanelListAndSelect(PayerDialog);
                return true;
            }

            return RecipientSpeaking;
        }

        public static int PayToll(SorcererStreetMap Map, Player PayingPlayer, TerrainSorcererStreet ActiveTerrain)
        {
            int Toll = GetToll(PayingPlayer, ActiveTerrain);
            PayToll(Map, PayingPlayer, ActiveTerrain, Toll);
            return Toll;
        }

        public static void PayToll(SorcererStreetMap Map, Player PayingPlayer, TerrainSorcererStreet ActiveTerrain, int Toll)
        {
            PayingPlayer.Gold -= Toll;
            ActiveTerrain.PlayerOwner.Gold += Toll;

            foreach (Player TollSharePlayer in Map.ListPlayer)
            {
                if (TollSharePlayer.TeamIndex < 0)
                {
                    continue;
                }

                if (TollSharePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TollGainShareMultiplier > 0)
                {
                    TollSharePlayer.Gold += (int)(ActiveTerrain.CurrentToll * TollSharePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TollGainShareMultiplier);
                }
            }

            Map.UpdateTotalMagic();
        }

        public static int GetToll(Player PayingPlayer, TerrainSorcererStreet Territory)
        {
            if (PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Enchant).TollProtection || PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Battle).TollProtection
                || Territory.PlayerOwner.GetCurrentAbilities(EffectActivationPhases.Enchant).TollLimit || Territory.PlayerOwner.GetCurrentAbilities(EffectActivationPhases.Battle).TollLimit)
            {
                return 0;
            }

            int Toll = ApplyTollModifiers(Territory, Territory.CurrentToll);
            float PayerMultiplier = PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Enchant).PaidTollMultiplier;
            float OwnerMultiplier = Territory.PlayerOwner.GetCurrentAbilities(EffectActivationPhases.Enchant).CollectedTollMultiplier;
            return Convert.ToInt32(Math.Truncate(Toll * PayerMultiplier * OwnerMultiplier));
        }

        public static int ApplyTollModifiers(TerrainSorcererStreet Territory, int Toll)
        {
            CardAbilities DefenderAbilities = Territory.DefendingCreature.GetCurrentAbilities(EffectActivationPhases.Enchant);
            if (DefenderAbilities.TollOverride >= 0)
            {
                Toll = DefenderAbilities.TollOverride;
            }

            foreach (ValueModifier TollModifier in DefenderAbilities.ListTollModifier)
            {
                Toll = TollModifier.ApplyModifier(Toll);
            }
            return Toll;
        }

        public override void Draw(CustomSpriteBatch g)
        {
            base.Draw(g);
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Creature Selection");
            if (AnimationPhase == AnimationPhases.CardSelection && ActionMenuCursor < ActivePlayer.ListCardInHand.Count)
            {
                Card SelectedCard = ActivePlayer.ListCardInHand[ActionMenuCursor];
                SelectedCard.DrawCardInfo(g, Map.Symbols, Map.fntMenuText, ActivePlayer, 0, 0, Map);
                if (_InvasionForecast != null && _ForecastedCard == SelectedCard)
                {
                    DrawInvasionForecast(g);
                }
            }
        }

        private void DrawInvasionForecast(CustomSpriteBatch g)
        {
            float TextX = Constants.Width - Card.BoxWidth;
            float DescriptionY = 106 + 10 + 40 + Constants.Height / 24 + 40 + Constants.Height / 24;
            float TextY = DescriptionY + _ForecastedCard.DescriptionText.SizeBox.Y + 16;
            float TextScale = 0.8f;
            float LineHeight = Map.fntMenuText.LineSpacing * TextScale;
            int PredictedVictoryPercent = Convert.ToInt32(_InvasionForecast.Captures * 100d / AIBattleForecast.ItemSampleCount);
            string EquipmentText = "Without equipment";
            if (_InvasionForecast.Item != null)
            {
                EquipmentText = "With " + _InvasionForecast.Item.Name;
            }

            Vector2 TextPosition = new Vector2(TextX, TextY);
            g.DrawString(Map.fntMenuText, "Predicted victory: " + PredictedVictoryPercent + "%", TextPosition, SorcererStreetMap.TextColor, 0, Vector2.Zero, TextScale, SpriteEffects.None, 0);
            TextPosition.Y += LineHeight;
            float EquipmentScale = Math.Min(TextScale, (Card.BoxWidth - 100) / Map.fntMenuText.MeasureString(EquipmentText).X);
            g.DrawString(Map.fntMenuText, EquipmentText, TextPosition, SorcererStreetMap.TextColor, 0, Vector2.Zero, EquipmentScale, SpriteEffects.None, 0);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPayTollPhase(Map);
        }
    }
}
