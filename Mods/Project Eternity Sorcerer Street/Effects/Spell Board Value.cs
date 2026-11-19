using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class SpellBoardValue
    {
        public static int GetCardValueForAI(Card Card)
        {
            return 25 + Card.MagicCost / 2;
        }

        public static long GetTargetGoldEstimateForSpellUser(SpellActivationContext SpellContext, long TargetGoldEstimate)
        {
            if (SpellContext.Target.TeamIndex != SpellContext.SpellUser.TeamIndex)
            {
                return -TargetGoldEstimate;
            }
            return TargetGoldEstimate;
        }

        public static long GetPlayerEnchantValue(SorcererStreetMap Map, SpellActivationContext SpellContext)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            Enchant Enchant = SpellContext.Target.Enchant;
            if (Enchant == null || Enchant.Skill == null || !Params.DicEffect.TryGetValue(Enchant.Skill.Name, out BaseEffect Effect) || Effect.EffectTypeName == EnchantHelper.RemoveEnchantEffectName)
            {
                return 0;
            }

            Player.PlayerAbilities BaseAbilities = SpellContext.Target.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            AISpellPreview Preview = new AISpellPreview(SpellContext)
            {
                BaseDiceAbilities = BaseAbilities,
                ResourceEstimates = new AISpellResourcesEstimates(Params, SpellContext),
            };
            if (!Preview.PreviewEffects(Params, new List<BaseEffect> { Effect }))
            {
                return 0;
            }

            long EstimatedEnchantGoldValue = Preview.ResourceEstimates.EstimatedGoldValue;
            if (Preview.DiceAbilities != null)
            {
                AIMovementForecast Forecast = new AIMovementForecast(Map, Map.ListPlayer.IndexOf(SpellContext.Target));
                decimal CurrentRoll = Forecast.GetExpectedRollValue(SpellContext.Target.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant));
                long RollValue = decimal.ToInt64(decimal.Truncate(CurrentRoll - Forecast.GetExpectedRollValue(BaseAbilities)));
                EstimatedEnchantGoldValue += GetTargetGoldEstimateForSpellUser(SpellContext, RollValue);
            }
            return EstimatedEnchantGoldValue;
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
            return GetNextLapBonus(Map, Owner) * Missing / (Map.ListCheckpoint.Count + 1);
        }

        public static long GetExpectedDrawValue(List<Card> ListCard)
        {
            long TotalValue = 0;
            foreach (Card Card in ListCard)
            {
                TotalValue += GetCardValueForAI(Card);
            }
            if (ListCard.Count == 0)
            {
                return 0;
            }
            return TotalValue / ListCard.Count;
        }

        public static long GetHandCost(Player Owner, Card CastingCard, string CardType)
        {
            long Cost = 0;
            int Count = 0;
            foreach (Card Card in Owner.ListCardInHand)
            {
                if (Card != CastingCard && Card.CardType == CardType && Card.MagicCost <= Owner.Gold)
                {
                    Cost += Card.MagicCost;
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
            foreach (Player Enemy in Map.ListPlayer)
            {
                if (Enemy.Inventory == null || Enemy.TeamIndex == Owner.TeamIndex)
                {
                    continue;
                }
                foreach (Card Card in Enemy.ListCardInHand)
                {
                    if (Card.CardType == SpellCard.SpellCardType && Card.MagicCost <= Enemy.Gold)
                    {
                        HighestAffordableEnemySpellValue = Math.Max(HighestAffordableEnemySpellValue, GetCardValueForAI(Card));
                    }
                }
            }
            return HighestAffordableEnemySpellValue;
        }

        public static long GetReceivableToll(SorcererStreetMap Map, Player Owner)
        {
            long Value = 0;
            foreach (TerrainSorcererStreet Territory in Owner.ListSummonedCreature)
            {
                Value += new AIExpectedCreatureState(Territory).GetTollValue(Map);
            }
            return Value;
        }

        public static long EstimatePlayerBattleStatChangeInGold(SorcererStreetMap Map, Player Owner, int HPChange, int STChange)
        {
            long Value = 0;
            foreach (TerrainSorcererStreet Territory in Owner.ListSummonedCreature)
            {
                Value += new AIExpectedCreatureState(Territory).EstimateBattleStatChangeInGold(Map, HPChange, STChange);
            }
            return Value;
        }

        public static long GetTerritoryCommandValue(SorcererStreetMap Map, Player Owner)
        {
            long Value = GetLandUpgradeValue(Owner);
            foreach (TerrainSorcererStreet Territory in Owner.ListSummonedCreature)
            {
                if (Territory.DefendingCreature.TerritoryAbility != null)
                {
                    Value = Math.Max(Value, Territory.CurrentValue / 4L);
                }
            }
            return Value;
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
