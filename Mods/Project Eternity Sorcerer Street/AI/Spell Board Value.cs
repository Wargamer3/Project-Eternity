using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class SpellBoardValue
    {
        private const int WorldEnchantRoundValue = 25;
        public const int UnknownCardCost = 60;//Average cost of a card
        private const int UnknownCardValue = 25 + UnknownCardCost / 2;

        public static int GetCardValueForAI(Card Card)
        {
            return 25 + Card.MagicCost / 2;
        }

        /// <summary>
        /// The computer cannot read the hidden cards of the other players.
        /// </summary>
        public static bool IsUnknownToAI(Card HandCard, Player HandOwner, Player SpellUser)
        {
            return HandCard.IsHidden && HandOwner != SpellUser;
        }

        public static int GetHandCardValueForAI(Card HandCard, Player HandOwner, Player SpellUser)
        {
            if (IsUnknownToAI(HandCard, HandOwner, SpellUser))
            {
                return UnknownCardValue;
            }

            return GetCardValueForAI(HandCard);
        }

        public static long GetExpectedHandCardValueForAI(Player HandOwner, Player SpellUser)
        {
            if (HandOwner.ListCardInHand.Count == 0)
            {
                return 0;
            }

            long HandValue = 0;
            foreach (Card HandCard in HandOwner.ListCardInHand)
            {
                HandValue += GetHandCardValueForAI(HandCard, HandOwner, SpellUser);
            }

            return HandValue / HandOwner.ListCardInHand.Count;
        }

        public static int GetSelectedCardValueForAI(SpellActivationContext SpellContext)
        {
            if (SpellContext.Location == SpellActivationContext.CardLocations.Hand)
            {
                return GetHandCardValueForAI(SpellContext.SelectedCard, SpellContext.Target, SpellContext.SpellUser);
            }

            return GetCardValueForAI(SpellContext.SelectedCard);
        }

        /// <summary>
        /// Average cost of the spells that the hand owner can cast, without the hidden ones that the spell user cannot read.
        /// </summary>
        public static long GetSpellHandCostForAI(Player HandOwner, Player SpellUser, Card CastingCard)
        {
            long TotalCost = 0;
            int SpellCount = 0;
            foreach (Card HandCard in HandOwner.ListCardInHand)
            {
                if (HandCard == CastingCard || HandCard.CardType != SpellCard.SpellCardType || IsUnknownToAI(HandCard, HandOwner, SpellUser) || HandCard.MagicCost > HandOwner.Gold)
                {
                    continue;
                }

                TotalCost += HandCard.MagicCost;
                SpellCount++;
            }

            if (SpellCount == 0)
            {
                return 0;
            }

            return TotalCost / SpellCount;
        }

        public static long GetTargetGoldEstimateForSpellUser(SpellActivationContext SpellContext, long TargetGoldEstimate)
        {
            if (SpellContext.Target.TeamIndex != SpellContext.SpellUser.TeamIndex)
            {
                return -TargetGoldEstimate;
            }
            return TargetGoldEstimate;
        }

        /// <summary>
        /// Value of placing an enchantment on the board, which removes the one it already has.
        /// </summary>
        public static long GetWorldEnchantValueForAI(SorcererStreetMap Map, SpellActivationContext SpellContext, long EnchantValue)
        {
            if (Map.ActiveWorldEnchant == null)
            {
                return EnchantValue;
            }

            if (Map.ActiveWorldEnchant.SourceName == SpellContext.CastingCard.Name)
            {
                return 0;
            }

            return EnchantValue + GetWorldEnchantRemovalValueForAI(Map, SpellContext.SpellUser);
        }

        /// <summary>
        /// A team keeps its own enchantment on the board and removes the one of an opponent.
        /// </summary>
        public static long GetWorldEnchantRemovalValueForAI(SorcererStreetMap Map, Player SpellUser)
        {
            long RemainingValue = Map.ActiveWorldEnchant.RemainingRounds * WorldEnchantRoundValue;
            if (Map.ListPlayer[Map.ActiveWorldEnchant.SourcePlayerIndex].TeamIndex == SpellUser.TeamIndex)
            {
                return -RemainingValue;
            }

            return RemainingValue;
        }

        public static long GetPlayerEnchantValue(SorcererStreetMap Map, SpellActivationContext SpellContext)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            Enchant Enchant = SpellContext.Target.Enchant;
            if (Enchant == null || Enchant.Skill == null || !Params.DicEffect.TryGetValue(Enchant.Skill.Name, out BaseEffect Effect) || Effect.EffectTypeName == EnchantHelper.RemoveEnchantEffectName)
            {
                return 0;
            }

            AIEffectPreview Preview = new AIEffectPreview(SpellContext)
            {
                ExpectedPlayerState = new AIExpectedPlayerState(SpellContext.Target),
                ResourceEstimates = new AISpellResourcesEstimates(Params, SpellContext),
            };
            if (!Preview.PreviewEffects(Params, new List<BaseEffect> { Effect }))
            {
                return 0;
            }

            long EstimatedEnchantGoldValue = Preview.ResourceEstimates.EstimatedGoldValue;
            if (Preview.ExpectedPlayerState.HasChangedAbilities)
            {
                AIMovementForecast TargetMovementForecast = Preview.GetMovementForecastForAI(Map, SpellContext.Target);
                long RollGoldValue = decimal.ToInt64(decimal.Truncate(Preview.ExpectedPlayerState.GetCurrentEnchantRollGoldValue(TargetMovementForecast)));
                EstimatedEnchantGoldValue += GetTargetGoldEstimateForSpellUser(SpellContext, RollGoldValue);
            }
            return EstimatedEnchantGoldValue;
        }

        public static long GetLandEnchantValueForAI(SorcererStreetMap Map, Player StoppingPlayer, Enchant LandEnchant)
        {
            long EnchantValue = 0;
            foreach (BaseSkillActivation LandActivation in LandEnchant.Skill.CurrentSkillLevel.ListActivation)
            {
                foreach (BaseEffect LandEffect in LandActivation.ListEffect)
                {
                    EnchantValue += GetStopEffectValueForAI(Map, StoppingPlayer, LandEffect);
                }
            }

            return EnchantValue;
        }

        private static long GetStopEffectValueForAI(SorcererStreetMap Map, Player StoppingPlayer, BaseEffect StopEffect)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            AIEffectPreview OuterPreview = Params.AIEffectPreview;
            SpellActivationContext OuterSpellContext = Params.GlobalContext.SpellContext;
            SpellActivationContext StopContext = new SpellActivationContext(StoppingPlayer);
            AISpellResourcesEstimates StopEstimates = new AISpellResourcesEstimates(Params, StopContext);
            Params.AIEffectPreview = new AIEffectPreview(StopContext)
            {
                ResourceEstimates = StopEstimates,
            };
            Params.GlobalContext.SpellContext = StopContext;
            StopEffect.PreviewForAI();
            Params.AIEffectPreview = OuterPreview;
            Params.GlobalContext.SpellContext = OuterSpellContext;
            return StopEstimates.EstimatedGoldValue;
        }

        /// <summary>
        /// Value for the spell user of an effect that waits on a land for the first player who stops there.
        /// </summary>
        public static long GetWaitingEffectValueForAI(SorcererStreetMap Map, AIEffectPreview Preview, TerrainSorcererStreet EnchantedLand, BaseEffect StopEffect)
        {
            decimal ExpectedGoldValue = 0;
            foreach (Player StoppingPlayer in Map.ListPlayer)
            {
                SpellActivationContext StoppingPlayerContext = new SpellActivationContext(Preview.SpellContext);
                StoppingPlayerContext.Target = StoppingPlayer;
                long GoldEstimate = GetTargetGoldEstimateForSpellUser(StoppingPlayerContext, GetStopEffectValueForAI(Map, StoppingPlayer, StopEffect));
                ExpectedGoldValue += GoldEstimate * Preview.GetMovementForecastForAI(Map, StoppingPlayer).GetStopChance(EnchantedLand);
            }

            return decimal.ToInt64(decimal.Truncate(ExpectedGoldValue));
        }

        public static long GetNextLapBonus(SorcererStreetMap Map, Player Owner)
        {
            return ActionPanelCastlePhase.GetLapBonus(Map, Owner, Owner.CompletedLaps + 1, out _, out _, out _);
        }

        public static long GetCheckpointValue(SorcererStreetMap Map, Player Owner)
        {
            int Missing = 0;
            foreach (SorcererStreetMap.Checkpoints Checkpoint in Map.ListCheckpoint)
            {
                if (!Owner.ListPassedCheckpoint.Contains(Checkpoint))
                {
                    Missing++;
                }
            }

            //Without a castle, the lap still ends on one more fort.
            if (!Map.HasCastle)
            {
                Missing--;
            }

            if (Missing <= 0)
            {
                return 0;
            }

            return GetNextLapBonus(Map, Owner) * Missing / Map.GetLapStopCount();
        }

        public static long GetExpectedDrawValue(List<Card> ListCardToValue)
        {
            long TotalValue = 0;
            foreach (Card CardToValue in ListCardToValue)
            {
                TotalValue += GetCardValueForAI(CardToValue);
            }
            if (ListCardToValue.Count == 0)
            {
                return 0;
            }
            return TotalValue / ListCardToValue.Count;
        }

        public static long GetHandCost(Player Owner, Card CastingCard, string CardType)
        {
            long Cost = 0;
            int Count = 0;
            foreach (Card HandCard in Owner.ListCardInHand)
            {
                if (HandCard != CastingCard && HandCard.CardType == CardType && HandCard.MagicCost <= Owner.Gold)
                {
                    Cost += HandCard.MagicCost;
                    Count++;
                }
            }
            if (Count == 0)
            {
                return 0;
            }
            return Cost / Count;
        }

        public static long GetTollExposure(SorcererStreetMap Map, Player Payer)
        {
            TerrainSorcererStreet Position = Map.GetTerrain(Payer.GamePiece.Position);
            if (Position == null)
            {
                return 0;
            }

            Player.PlayerAbilities Abilities = Payer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            ActionPanelRollDicePhase.GetDiceRange(Map, Abilities, out int Minimum, out int Maximum);
            long TotalToll = 0;
            foreach (TerrainSorcererStreet Land in Map.ListSummonedCreature)
            {
                if (Land.PlayerOwner.TeamIndex != Payer.TeamIndex && GetDistance(Position, Land) <= Maximum)
                {
                    TotalToll += Math.Max(0, Land.CurrentToll);
                }
            }
            return TotalToll / Math.Max(1, Maximum - Minimum + 1);
        }

        public static int GetDistance(TerrainSorcererStreet First, TerrainSorcererStreet Second)
        {
            return Math.Abs(First.GridPosition.X - Second.GridPosition.X) + Math.Abs(First.GridPosition.Y - Second.GridPosition.Y) + Math.Abs(First.LayerIndex - Second.LayerIndex);
        }

        public static long GetHighestAffordableEnemySpellCardValue(SorcererStreetMap Map, Player Owner)
        {
            long HighestAffordableEnemySpellValue = 0;
            foreach (Player OpposingPlayer in Map.ListPlayer)
            {
                if (OpposingPlayer.Inventory == null || OpposingPlayer.TeamIndex == Owner.TeamIndex)
                {
                    continue;
                }
                foreach (Card EnemyHandCard in OpposingPlayer.ListCardInHand)
                {
                    if (IsUnknownToAI(EnemyHandCard, OpposingPlayer, Owner))
                    {
                        HighestAffordableEnemySpellValue = Math.Max(HighestAffordableEnemySpellValue, UnknownCardValue);
                    }
                    else if (EnemyHandCard.CardType == SpellCard.SpellCardType && EnemyHandCard.MagicCost <= OpposingPlayer.Gold)
                    {
                        HighestAffordableEnemySpellValue = Math.Max(HighestAffordableEnemySpellValue, GetCardValueForAI(EnemyHandCard));
                    }
                }
            }
            return HighestAffordableEnemySpellValue;
        }

        public static long GetReceivableToll(SorcererStreetMap Map, Player Owner)
        {
            long TotalTollGoldEstimate = 0;
            foreach (TerrainSorcererStreet Territory in Owner.ListSummonedCreature)
            {
                TotalTollGoldEstimate += new AIExpectedCreatureState(Territory).GetTollValue(Map);
            }
            return TotalTollGoldEstimate;
        }

        public static long EstimatePlayerBattleStatChangeInGold(SorcererStreetMap Map, Player Owner, int HPChange, int STChange)
        {
            long BattleStatChangeGoldEstimate = 0;
            foreach (TerrainSorcererStreet Territory in Owner.ListSummonedCreature)
            {
                BattleStatChangeGoldEstimate += new AIExpectedCreatureState(Territory).EstimateBattleStatChangeInGold(Map, HPChange, STChange);
            }
            return BattleStatChangeGoldEstimate;
        }

        public static long GetTerritoryCommandValue(SorcererStreetMap Map, Player Owner)
        {
            long TerritoryCommandGoldEstimate = GetLandUpgradeValue(Owner);
            foreach (TerrainSorcererStreet Territory in Owner.ListSummonedCreature)
            {
                if (Territory.DefendingCreature.TerritoryAbility != null)
                {
                    TerritoryCommandGoldEstimate = Math.Max(TerritoryCommandGoldEstimate, Territory.CurrentValue / 4L);
                }
            }
            return TerritoryCommandGoldEstimate;
        }

        public static long GetPlayerSpellThreat(SorcererStreetMap Map, Player Owner)
        {
            long HighestAffordableEnemySpellValue = GetHighestAffordableEnemySpellCardValue(Map, Owner);
            return Math.Min(HighestAffordableEnemySpellValue * 2, 30 + Owner.ListSummonedCreature.Count * 50L);
        }

        public static long GetLandUpgradeValue(Player Owner)
        {
            if (Owner.Gold < 100)
            {
                return 0;
            }

            long BestValue = 0;
            foreach (TerrainSorcererStreet Territory in Owner.ListSummonedCreature)
            {
                if (Territory.LandLevel < 5)
                {
                    BestValue = Math.Max(BestValue, Territory.CurrentValue / 3L);
                }
            }
            return BestValue;
        }
    }
}
