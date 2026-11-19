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
        private static readonly int[] ArrayMinimumCapturePercent;

        private readonly TerrainSorcererStreet ActiveTerrain;
        private Card _ForecastedCard;
        private BattleForecast.ItemForecast _InvasionForecast;

        public ActionPanelPayTollPhase(SorcererStreetMap Map)
            : base(PanelName, Map, CreatureCard.CreatureCardType)
        {
        }

        public ActionPanelPayTollPhase(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, CreatureCard.CreatureCardType, "Pay")
        {
            this.ActiveTerrain = ActiveTerrain;
        }

        static ActionPanelPayTollPhase()
        {
            ArrayMinimumCapturePercent = new int[]
            { 30, 35, 40, 45, 51, 60, 70, 85, 100 };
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
            List<Card> ListSacrifice = ActionPanelSummonSacrifices.GetCheapestCreatureSacrifices(ActivePlayer, InvadingCreature, Map.GetSummonDiscardCount(InvadingCreature));
            BattleForecast Forecast = new BattleForecast(Map, ActiveTerrain, ActivePlayerIndex);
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
            return Map.CanSummonCreature(ActivePlayer, HandCreature, ActiveTerrain, out InsufficientGold);
        }

        protected override void ChooseCardForAI()
        {
            PlayerAICardToUseIndex = GetBestInvasionForAI(Map, ActivePlayerIndex, ActiveTerrain, ListRejectedCard, out _);
        }

        internal static int GetBestInvasionForAI(SorcererStreetMap Map, int InvaderIndex, TerrainSorcererStreet Territory, List<Card> ListRejectedCard, out long BestInvasionGain)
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
                if (Creature != null && (ListRejectedCard == null || !ListRejectedCard.Contains(Creature)) && Map.CanSummonCreature(Invader, Creature, Territory))
                {
                    ListInvadingHandIndex.Add(C);
                }
            }
            if (ListInvadingHandIndex.Count == 0)
            {
                return BestHandIndex;
            }

            int Toll = GetToll(Invader, Territory);
            BattleForecast Trial = new BattleForecast(Map, Territory, InvaderIndex);
            int MinimumCapturePercent = GetMinimumCapturePercent(Invader);
            long BestValue = 0;
            int BestSummonCost = 0;
            foreach (int HandIndex in ListInvadingHandIndex)
            {
                CreatureCard Creature = Invader.GetCreatureInHand(HandIndex);
                int SummonCost = Invader.GetFinalCardCost(Creature, Map);
                long Value = GetInvasionValue(Map, Invader, Territory, Trial, Creature, SummonCost, Toll, MinimumCapturePercent);
                if (Value > BestValue || (Value > 0 && Value == BestValue && SummonCost < BestSummonCost))
                {
                    BestValue = Value;
                    BestSummonCost = SummonCost;
                    BestHandIndex = HandIndex;
                }
            }

            BestInvasionGain = BestValue / BattleForecast.ItemSampleCount;
            return BestHandIndex;
        }

        internal static int GetMinimumCapturePercent(Player Invader)
        {
            int Aggressiveness = Invader.Inventory.Character.Character.PlayerCharacterAIParameter.InvasionAggressiveness;
            return ArrayMinimumCapturePercent[Math.Clamp(Aggressiveness, 1, 9) - 1];
        }

        private static long GetInvasionValue(SorcererStreetMap Map, Player Invader, TerrainSorcererStreet Territory, BattleForecast Trial, CreatureCard Creature, int SummonCost, int Toll,
            int MinimumCapturePercent)
        {
            List<Card> ListSacrifice = ActionPanelSummonSacrifices.GetCheapestCreatureSacrifices(Invader, Creature, Map.GetSummonDiscardCount(Creature));
            BattleForecast.ItemForecast Equipment = Trial.ChooseInvasionItem(Creature, SummonCost, ListSacrifice);
            if (Equipment.Captures * 100 < BattleForecast.ItemSampleCount * MinimumCapturePercent)
            {
                return 0;
            }

            long TotalCost = Convert.ToInt64(SummonCost) + Equipment.Cost;
            foreach (Card Sacrifice in ListSacrifice)
            {
                TotalCost += Sacrifice.MagicCost;
            }

            int TerritoryValue = Math.Max(Territory.BaseValue, Territory.CurrentValue);
            return Convert.ToInt64(Equipment.Captures) * TerritoryValue + Convert.ToInt64(Equipment.DefenderLosesLand) * Toll - TotalCost * BattleForecast.ItemSampleCount;
        }

        public override void OnCardSelected(Card CardSelected)
        {
            AddToPanelListAndSelect(new ActionPanelConfirmCreatureSummonBattle(Map, ActivePlayerIndex, (CreatureCard)CardSelected));
        }

        public override void OnEndCardSelected()
        {
            PayToll(Map, ActivePlayer, ActiveTerrain);

            Map.EndPlayerPhase();
        }

        public static int PayToll(SorcererStreetMap Map, Player PayingPlayer, TerrainSorcererStreet ActiveTerrain)
        {
            int Toll = GetToll(PayingPlayer, ActiveTerrain);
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

            return Toll;
        }

        internal static int GetToll(Player PayingPlayer, TerrainSorcererStreet Territory)
        {
            if (PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Enchant).TollProtection || PayingPlayer.GetCurrentAbilities(EffectActivationPhases.Battle).TollProtection
                || Territory.PlayerOwner.GetCurrentAbilities(EffectActivationPhases.Enchant).TollLimit || Territory.PlayerOwner.GetCurrentAbilities(EffectActivationPhases.Battle).TollLimit)
            {
                return 0;
            }

            return ApplyTollModifiers(Territory, Territory.CurrentToll);
        }

        internal static int ApplyTollModifiers(TerrainSorcererStreet Territory, int Toll)
        {
            CardAbilities DefenderAbilities = Territory.DefendingCreature.GetCurrentAbilities(EffectActivationPhases.Enchant);
            if (DefenderAbilities.TollOverride >= 0)
            {
                Toll = DefenderAbilities.TollOverride;
            }

            foreach (ValueModifier Modifier in DefenderAbilities.ListTollModifier)
            {
                Toll = Modifier.ApplyModifier(Toll);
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
            int PredictedVictoryPercent = Convert.ToInt32(_InvasionForecast.Captures * 100d / BattleForecast.ItemSampleCount);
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
