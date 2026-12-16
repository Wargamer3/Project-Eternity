using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelDiscardCardPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "DiscardCard";

        private int MaximumCardsAllowed;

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
                if (!ActivePlayer.IsPlayerControlled)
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
            List<TerrainSorcererStreet> ListVacantTerritory = new List<TerrainSorcererStreet>();
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet ActiveTerritory in ActiveLayer.ArrayTerrain)
                {
                    if (ActiveTerritory is ElementalTerrain && ActiveTerritory.TerrainTypeIndex != 0 && ActiveTerritory.PlayerOwner == null)
                    {
                        ListVacantTerritory.Add(ActiveTerritory);
                    }
                }
            }

            List<long> ListCardValue = new List<long>(ActivePlayer.ListCardInHand.Count);
            int BestDefenderIndex = -1;
            long BestDefenderValue = 0;
            int GoldReserve = PlayerAIParameter.GetGoldReserve();

            AISpellForecast Forecast = new AISpellForecast(Map, ActivePlayer, GoldReserve);

            for (int C = 0; C < ActivePlayer.ListCardInHand.Count; C++)
            {
                Card HandCard = ActivePlayer.ListCardInHand[C];
                CreatureCard Creature = ActivePlayer.GetCreatureInHand(C);
                long CardValue = 0;
                if (Creature != null)
                {
                    foreach (TerrainSorcererStreet Territory in ListVacantTerritory)
                    {
                        long ClaimValue = ActionPanelCreatureCardSelectionPhase.GetSummonValue(Map, ActivePlayer, Territory, Creature, GoldReserve, out _);
                        CardValue = Math.Max(CardValue, ClaimValue);
                    }

                    if (MaximumCardsAllowed > 0 && CardValue > BestDefenderValue)
                    {
                        BestDefenderValue = CardValue;
                        BestDefenderIndex = C;
                    }
                }
                else if (HandCard.CardType == ItemCard.ItemCardType)
                {
                    CardValue = GetEquipmentValue(HandCard);
                }
                else if (HandCard.CardType == SpellCard.SpellCardType)
                {
                    CardValue = Math.Max(0, Forecast.GetSpellValueForAI(HandCard, out _));
                }
                ListCardValue.Add(CardValue);
            }

            long LowestValue = long.MaxValue;
            PlayerAICardToUseIndex = 0;
            for (int C = 0; C < ListCardValue.Count; C++)
            {
                if (C != BestDefenderIndex && ListCardValue[C] <= LowestValue)
                {
                    LowestValue = ListCardValue[C];
                    PlayerAICardToUseIndex = C;
                }
            }
        }

        private long GetEquipmentValue(Card Item)
        {
            bool CanEquipItem = false;
            TerrainSorcererStreet DefendedTerritory = null;
            TerrainSorcererStreet InvaderTerritory = null;
            int DefendedLandValue = 0;
            foreach (TerrainSorcererStreet ActiveTerritory in ActivePlayer.ListSummonedCreature)
            {
                if (!ActivePlayer.CanEquipBattleItem(ActiveTerritory.DefendingCreature, Item, Map))
                {
                    continue;
                }

                CanEquipItem = true;
                int LandValue = ActiveTerritory.CalculateValue(Map.GetTerrainChainLevel(ActiveTerritory));
                if (LandValue <= DefendedLandValue)
                {
                    continue;
                }

                int StrongestInvader = -1;
                foreach (TerrainSorcererStreet EnemyTerritory in Map.ListSummonedCreature)
                {
                    if (ActiveTerritory.CanBeInvadedBy(EnemyTerritory.PlayerOwner))
                    {
                        CreatureCard Invader = EnemyTerritory.DefendingCreature;
                        int Strength = Invader.CurrentHP + Invader.CurrentST;
                        if (Strength > StrongestInvader)
                        {
                            StrongestInvader = Strength;
                            InvaderTerritory = EnemyTerritory;
                        }
                    }
                }

                if (StrongestInvader >= 0)
                {
                    DefendedTerritory = ActiveTerritory;
                    DefendedLandValue = LandValue;
                }
            }

            if (!CanEquipItem)
            {
                return 0;
            }
            if (DefendedTerritory == null)
            {
                return 1;
            }

            int InvaderIndex = Map.ListPlayer.IndexOf(InvaderTerritory.PlayerOwner);
            AIBattleForecast Trial = new AIBattleForecast(Map, DefendedTerritory, InvaderIndex, InvaderTerritory.DefendingCreature);
            List<Card> ListNoItem = new List<Card> { null };
            AIBattleForecast.ItemForecast WithoutItem = Trial.ChooseItem(ListNoItem, ListNoItem, false);
            AIBattleForecast.ItemForecast WithItem = Trial.ChooseItem(ListNoItem, new List<Card> { Item }, false);
            int DefenseGain = WithItem.Score - WithoutItem.Score;

            int Price = ActivePlayer.GetFinalCardCost(Item, Map);
            return Math.Max(0, Convert.ToInt64(DefendedLandValue) * DefenseGain / (3 * AIBattleForecast.ItemSampleCount) - Price);
        }

        public override void OnCardSelected(Card CardSelected)
        {
            ActivePlayer.ListCardInHand.Remove(CardSelected);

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

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int BoxWidth = (int)(353 * Ratio);
            int BoxHeight = (int)(40 * Ratio);
            int X = (int)(93 * Ratio);
            int Y = (int)(300 * Ratio);

            base.Draw(g);
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
            MenuHelper.DrawBox(g, new Vector2(X, Y), BoxWidth, BoxHeight);
            g.DrawStringCentered(Map.fntMenuText, "Discard a card", new Vector2(X + BoxWidth / 2, Y + BoxHeight / 2), Color.White);
        }
    }
}
