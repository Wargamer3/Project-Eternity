using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelPayTollPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "PayToll";
        private const int ForcedInvasionToll = 400;
        private const int ChainedLandCount = 2;
        private static readonly int[] ArrayMinimumCapturePercent = new int[]
        { 30, 35, 40, 45, 51, 60, 70, 85, 100 };
        private static readonly int[] ArrayOffElementInvasionPercent = new int[]
        { 100, 80, 70, 60, 50, 40, 30, 20, 0 };

        private readonly TerrainSorcererStreet ActiveTerrain;
        private Card _ForecastedCard;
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
            base.DoUpdate(gameTime);
            if (ActivePlayer.IsAIControlled() || AnimationPhase != AnimationPhases.CardSelection)
            {
                return;
            }

            UpdateInvasionForecast();
            if (InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelLandInfoPhase(Map, ActivePlayerIndex, false));
            }
            else if (InputHelper.InputDownPressed())
            {
                SorcererStreetAudio.PlayMenuCursor(Map);
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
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
            AISummonPayment Payment = new AISummonPayment(Map, ActivePlayer, InvadingCreature);
            AIBattleForecast Forecast = new AIBattleForecast(Map, ActiveTerrain, ActivePlayerIndex);
            _InvasionForecast = Forecast.ChooseInvasionItem(Payment.SummonedCreature, SummonCost, Payment.ListCardLeavingHand);
        }

        protected override bool CanSelectCard(Card HandCard, out bool InsufficientGold)
        {
            InsufficientGold = false;
            if (!ActiveTerrain.CanBeInvadedBy(Map, ActivePlayer))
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
            if (!Territory.CanBeInvadedBy(Map, Invader))
            {
                BestInvasionGain = 0;
                return Invader.ListCardInHand.Count;
            }

            return GetBestInvasionForAI(Map, InvaderIndex, Territory, GetToll(Invader, Territory), ListRejectedCard, out BestInvasionGain);
        }

        public static int GetBestInvasionForAI(SorcererStreetMap Map, int InvaderIndex, TerrainSorcererStreet Territory, int Toll, List<Card> ListRejectedCard, out long BestInvasionGain)
        {
            Player Invader = Map.ListPlayer[InvaderIndex];
            int NoInvasionHandIndex = Invader.ListCardInHand.Count;
            BestInvasionGain = 0;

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
                return NoInvasionHandIndex;
            }

            AIBattleForecast Trial = new AIBattleForecast(Map, Territory, InvaderIndex);
            List<AIInvasionTrials> ListTrials = new List<AIInvasionTrials>(ListInvadingHandIndex.Count);
            foreach (int HandIndex in ListInvadingHandIndex)
            {
                CreatureCard Creature = Invader.GetCreatureInHand(HandIndex);
                AISummonPayment Payment = new AISummonPayment(Map, Invader, Creature);
                ListTrials.Add(Trial.RunInvasionTrialsAI(Payment.SummonedCreature, HandIndex, Invader.GetFinalCardCost(Creature, Map), Payment.ListCardLeavingHand));
            }

            int ChosenHandIndex;
            if (Invader.Gold < Toll || Toll >= ForcedInvasionToll)
            {
                ChosenHandIndex = ChooseForcedInvasionAI(Invader, Toll, ListTrials);
            }
            else
            {
                ChosenHandIndex = ChooseInvasionAI(Map, Invader, Territory, ListTrials);
            }

            if (ChosenHandIndex < Invader.ListCardInHand.Count)
            {
                CreatureCard ChosenCreature = Invader.GetCreatureInHand(ChosenHandIndex);
                BestInvasionGain = GetInvasionValue(Map, Invader, Territory, Trial, ChosenCreature, Invader.GetFinalCardCost(ChosenCreature, Map), Toll) / AIBattleForecast.ItemSampleCount;
            }

            return ChosenHandIndex;
        }

        private static int ChooseForcedInvasionAI(Player Invader, int Toll, List<AIInvasionTrials> ListTrials)
        {
            int ChosenHandIndex = Invader.ListCardInHand.Count;
            int MostWins = 0;
            foreach (AIInvasionTrials CreatureTrials in ListTrials)
            {
                foreach (AIInvasionTrialColumn ItemColumn in CreatureTrials.ListColumn)
                {
                    if (ItemColumn.Wins > 0 && ItemColumn.Wins >= MostWins && CreatureTrials.SummonCost + ItemColumn.ItemCost <= Invader.Gold)
                    {
                        MostWins = ItemColumn.Wins;
                        ChosenHandIndex = CreatureTrials.HandIndex;
                    }
                }
            }

            if (MostWins == 0 && Invader.Gold < Toll)
            {
                return ListTrials[0].HandIndex;
            }

            return ChosenHandIndex;
        }

        private static int ChooseInvasionAI(SorcererStreetMap Map, Player Invader, TerrainSorcererStreet Territory, List<AIInvasionTrials> ListTrials)
        {
            PlayerCharacterAIParameters Preferences = Invader.Inventory.Character.Character.PlayerCharacterAIParameter;
            if (Preferences.InvasionAggressiveness <= 1)
            {
                return GetCheapestGoodInvasionAI(Invader, ListTrials);
            }

            string TerrainType = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            int DefenderHandSlot = Territory.PlayerOwner.ListCardInHand.Count;
            int ChainCount = Map.GetTerrainChainLevel(Territory);
            int HandCreatureCount = Invader.GetHandCardCount(CreatureCard.CreatureCardType);
            List<AIInvasionTrials> ListAcceptedTrials = new List<AIInvasionTrials>();
            bool HasElementMatch = false;
            foreach (AIInvasionTrials CreatureTrials in ListTrials)
            {
                if (CreatureTrials.GoodOutcomes == 0 || !IsAcceptedByAggressivenessAI(Preferences.InvasionAggressiveness, CreatureTrials, CreatureTrials.GetHandSlotColumn(Invader, DefenderHandSlot)))
                {
                    continue;
                }

                if (Preferences.InvasionElement < 2 && Territory.LandLevel > 2 && ChainCount >= ChainedLandCount && CreatureTrials.Stalemates == 0 && CreatureTrials.Deaths == 0 && HandCreatureCount > 1)
                {
                    ListAcceptedTrials.Add(CreatureTrials);
                }
                else if (IsSingleElement(TerrainType) && BattleTerrainBonuses.HasMatchingElement(CreatureTrials.Creature.GetCurrentAbilities(EffectActivationPhases.None), TerrainType))
                {
                    ListAcceptedTrials.Add(CreatureTrials);
                    HasElementMatch = true;
                }
                else if (!IsSingleElement(TerrainType) && TerrainType != TerrainSorcererStreet.NeutralElement)
                {
                    ListAcceptedTrials.Add(CreatureTrials);
                }
                else if (RandomHelper.Next(100) < ArrayOffElementInvasionPercent[Math.Clamp(Convert.ToInt32(Preferences.InvasionElement), 1, 9) - 1] || ChainCount >= ChainedLandCount)
                {
                    ListAcceptedTrials.Add(CreatureTrials);
                }
            }

            int ChosenHandIndex = Invader.ListCardInHand.Count;
            int LowestCost = int.MaxValue;
            foreach (AIInvasionTrials AcceptedTrials in ListAcceptedTrials)
            {
                bool MatchesElement = BattleTerrainBonuses.HasMatchingElement(AcceptedTrials.Creature.GetCurrentAbilities(EffectActivationPhases.None), TerrainType);
                if ((!HasElementMatch || MatchesElement) && AcceptedTrials.Creature.MagicCost < LowestCost)
                {
                    LowestCost = AcceptedTrials.Creature.MagicCost;
                    ChosenHandIndex = AcceptedTrials.HandIndex;
                }
            }

            return ChosenHandIndex;
        }

        private static int GetCheapestGoodInvasionAI(Player Invader, List<AIInvasionTrials> ListTrials)
        {
            int ChosenHandIndex = Invader.ListCardInHand.Count;
            int LowestCost = int.MaxValue;
            foreach (AIInvasionTrials CreatureTrials in ListTrials)
            {
                if (CreatureTrials.GoodOutcomes > 0 && CreatureTrials.SummonCost < LowestCost)
                {
                    LowestCost = CreatureTrials.SummonCost;
                    ChosenHandIndex = CreatureTrials.HandIndex;
                }
            }

            return ChosenHandIndex;
        }

        private static bool IsAcceptedByAggressivenessAI(byte Aggressiveness, AIInvasionTrials CreatureTrials, AIInvasionTrialColumn DefenderSlotColumn)
        {
            bool Dies = CreatureTrials.Deaths > 0;
            bool SlotDies = DefenderSlotColumn.Deaths > 0;
            bool SlotStalemates = DefenderSlotColumn.Stalemates > 0;
            switch (Aggressiveness)
            {
                case 2:
                    if (!Dies || (!SlotDies && !SlotStalemates))
                    {
                        return true;
                    }

                    if (CreatureTrials.Wins == 0 && !SlotStalemates)
                    {
                        return false;
                    }

                    return RandomHelper.Next(100) < 50;

                case 3:
                    return true;

                case 4:
                    return !Dies || !SlotDies || !SlotStalemates;

                case 5:
                    if (!Dies)
                    {
                        return true;
                    }

                    if (SlotDies || SlotStalemates)
                    {
                        return false;
                    }

                    return RandomHelper.Next(100) < 50;

                case 6:
                case 7:
                    return !Dies;

                case 8:
                    return !Dies && SlotStalemates && RandomHelper.Next(100) < 10;

                default:
                    return CreatureTrials.Stalemates == 0 && !Dies && SlotStalemates && RandomHelper.Next(100) < 10;
            }
        }

        public static bool IsSingleElement(string TerrainType)
        {
            return TerrainType == TerrainSorcererStreet.FireElement || TerrainType == TerrainSorcererStreet.WaterElement || TerrainType == TerrainSorcererStreet.EarthElement
                || TerrainType == TerrainSorcererStreet.AirElement;
        }

        public static int GetMinimumCapturePercent(Player Invader)
        {
            int Aggressiveness = Invader.Inventory.Character.Character.PlayerCharacterAIParameter.InvasionAggressiveness;
            return ArrayMinimumCapturePercent[Math.Clamp(Aggressiveness, 1, 9) - 1];
        }

        private static long GetInvasionValue(SorcererStreetMap Map, Player Invader, TerrainSorcererStreet Territory, AIBattleForecast Trial, CreatureCard Creature, int SummonCost, int Toll)
        {
            AISummonPayment Payment = new AISummonPayment(Map, Invader, Creature);
            AIBattleForecast.ItemForecast Equipment = Trial.ChooseInvasionItem(Payment.SummonedCreature, SummonCost, Payment.ListCardLeavingHand);

            long TotalCost = Convert.ToInt64(SummonCost) + Equipment.Cost;
            foreach (Card CardToSacrifice in Payment.ListSacrifice)
            {
                TotalCost += CardToSacrifice.MagicCost;
            }

            int TerritoryValue = Math.Max(Territory.BaseValue, Territory.CurrentValue);
            return Convert.ToInt64(Equipment.Captures) * TerritoryValue + Convert.ToInt64(Equipment.DefenderLosesLand) * Toll - TotalCost * AIBattleForecast.ItemSampleCount;
        }

        public override void OnCardSelected(Card CardSelected)
        {
            AddToPanelListAndSelect(new ActionPanelConfirmCreatureSummonBattle(Map, ActivePlayerIndex, (CreatureCard)CardSelected, ActiveTerrain));
        }

        public override void OnEndCardSelected()
        {
            Map.PayTollAndEndPlayerPhase();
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
                if (TollSharePlayer.TeamIndex < 0 || TollSharePlayer == ActiveTerrain.PlayerOwner)
                {
                    continue;
                }

                if (TollSharePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TollGainShareMultiplier > 0)
                {
                    TollSharePlayer.Gold += (int)(Toll * TollSharePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TollGainShareMultiplier);
                }
            }

            Map.UpdateTotalMagic();
        }

        public static int GetToll(Player PayingPlayer, TerrainSorcererStreet Territory)
        {
            return GetToll(PayingPlayer, Territory, Territory.PlayerOwner, Territory.DefendingCreature);
        }

        public static int GetToll(Player PayingPlayer, TerrainSorcererStreet Territory, Player TerritoryOwner, CreatureCard Defender)
        {
            if (PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Enchant).TollProtection || PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Battle).TollProtection)
            {
                return 0;
            }

            return GetToll(PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Enchant).PaidTollMultiplier, Territory, TerritoryOwner, Defender);
        }

        public static int GetToll(float PaidTollMultiplier, TerrainSorcererStreet Territory, Player TerritoryOwner, CreatureCard Defender)
        {
            if (TerritoryOwner.GetCurrentAbilities(EffectActivationPhases.Enchant).TollLimit || TerritoryOwner.GetCurrentAbilities(EffectActivationPhases.Battle).TollLimit)
            {
                return 0;
            }

            int Toll = ApplyTollModifiers(Defender, Territory.CurrentToll);
            Player.PlayerAbilities OwnerAbilities = TerritoryOwner.GetCurrentAbilities(EffectActivationPhases.Enchant);
            if (OwnerAbilities.FixedToll >= 0)
            {
                Toll = OwnerAbilities.FixedToll;
            }

            return Convert.ToInt32(Math.Truncate(Toll * PaidTollMultiplier * OwnerAbilities.CollectedTollMultiplier));
        }

        public static int ApplyTollModifiers(CreatureCard Defender, int Toll)
        {
            CardAbilities DefenderAbilities = Defender.GetCurrentAbilities(EffectActivationPhases.Enchant);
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
            MenuHelper.DrawUpArrow(g);
            MenuHelper.DrawDownArrow(g);
            if (AnimationPhase == AnimationPhases.CardSelection && ActionMenuCursor < ActivePlayer.ListCardInHand.Count)
            {
                Card SelectedCard = ActivePlayer.ListCardInHand[ActionMenuCursor];
                HandCardDisplay.DrawInfo(g, Map, SelectedCard, ActivePlayer, ActivePlayer);
                if (_InvasionForecast != null && _ForecastedCard == SelectedCard)
                {
                    DrawInvasionForecast(g);
                }
            }
        }

        private void DrawInvasionForecast(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float TextX = (Card.InfoWindowX + 40) * Ratio;
            float DescriptionY = (Card.InfoWindowY + Card.InfoDescriptionY) * Ratio;
            float TextY = DescriptionY + _ForecastedCard.DescriptionText.SizeBox.Y + 10 * Ratio;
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
            float EquipmentScale = Math.Min(TextScale, Card.InfoTextWidth * Ratio / Map.fntMenuText.MeasureString(EquipmentText).X);
            g.DrawString(Map.fntMenuText, EquipmentText, TextPosition, SorcererStreetMap.TextColor, 0, Vector2.Zero, EquipmentScale, SpriteEffects.None, 0);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPayTollPhase(Map);
        }
    }
}
