using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIExpectedCreatureState
    {
        private const long ReturnedCardBaseValue = 25;

        public readonly TerrainSorcererStreet Territory;
        public readonly Player Owner;
        public readonly CreatureCard Creature;
        public int HP;
        public int MaxHP;
        public int ST;
        public int LandLevel;
        public string LandElement;
        public IReadOnlyList<string> ListPossibleLandElement;
        public string EnchantmentName;
        public long EnchantmentGoldEstimate;
        public long SpellUserGoldEstimate;
        public int SummonScore;
        public int TerrainChangeScore;
        public int ExchangeScore;
        public int HandKeepScore;
        public int BonusST;
        public int BonusHP;
        public int DefenseAbilityCount;

        public bool ReturnsToHand;
        public bool TargetProtection;

        public AIExpectedCreatureState(TerrainSorcererStreet Territory)
            : this(Territory, Territory.PlayerOwner, Territory.DefendingCreature)
        {
        }

        public AIExpectedCreatureState(TerrainSorcererStreet Territory, Player Owner, CreatureCard Creature)
        {
            this.Territory = Territory;
            this.Owner = Owner;
            this.Creature = Creature;
            HP = Creature.CurrentHP;
            MaxHP = Creature.MaxHP;
            ST = Creature.CurrentST;
            LandLevel = Territory.LandLevel;
        }

        public long EstimateBattleStatChangeInGold(SorcererStreetMap Map, int HPChange, int STChange)
        {
            int EnemiesInReach = 0;
            foreach (Player OpposingPlayer in Map.ListPlayer)
            {
                if (OpposingPlayer.Inventory == null || OpposingPlayer.TeamIndex == Owner.TeamIndex)
                {
                    continue;
                }

                TerrainSorcererStreet Position = Map.GetTerrain(OpposingPlayer.GamePiece.Position);
                if (Position != null && SpellBoardValue.GetDistance(Position, Territory) <= 7 && SpellBoardValue.GetHandCost(OpposingPlayer, null, CreatureCard.CreatureCardType) > 0)
                {
                    EnemiesInReach++;
                }
                foreach (TerrainSorcererStreet EnemyLand in OpposingPlayer.ListSummonedCreature)
                {
                    if (SpellBoardValue.GetDistance(EnemyLand,
                        Territory) == 1 && !EnemyLand.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).IsDefensive)
                    {
                        EnemiesInReach++;
                        break;
                    }
                }
            }

            long LandValue = Territory.CalculateValue(Map.GetTerrainChainLevel(Territory));
            return (HPChange + STChange) * (200 + LandValue) * EnemiesInReach / (100 * (EnemiesInReach + 2));
        }

        public long GetTollValue(SorcererStreetMap Map)
        {
            long Toll = 0;
            foreach (Player OpposingPlayer in Map.ListPlayer)
            {
                if (OpposingPlayer.Inventory == null || OpposingPlayer.TeamIndex == Owner.TeamIndex)
                {
                    continue;
                }

                TerrainSorcererStreet Position = Map.GetTerrain(OpposingPlayer.GamePiece.Position);
                if (Position == null)
                {
                    continue;
                }
                Player.PlayerAbilities Abilities = OpposingPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                ActionPanelRollDicePhase.GetDiceRange(Map, Abilities, out int Minimum, out int Maximum);
                if (SpellBoardValue.GetDistance(Position, Territory) <= Maximum)
                {
                    Toll += ActionPanelPayTollPhase.GetToll(OpposingPlayer, Territory, Owner, Creature) / Math.Max(1, Maximum - Minimum + 1);
                }
            }

            return Toll;
        }

        public void SetEnchantmentGoldEstimate(string EnchantmentName, long EnchantmentGoldEstimate)
        {
            this.EnchantmentName = EnchantmentName;
            this.EnchantmentGoldEstimate = EnchantmentGoldEstimate;
        }

        public long GetCurrentEnchantmentGoldEstimate(SorcererStreetMap Map, SpellActivationContext SpellContext)
        {
            Enchant CurrentEnchant = Creature.Enchant;
            if (CurrentEnchant == null || CurrentEnchant.Skill == null || !Map.SorcererStreetParams.DicEffect.TryGetValue(CurrentEnchant.Skill.Name, out BaseEffect EnchantEffect))
            {
                return 0;
            }

            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            AIEffectPreview OuterPreview = Params.AIEffectPreview;
            AIExpectedCreatureState CurrentCreatureState = new AIExpectedCreatureState(Territory, Owner, Creature);
            AIEffectPreview EnchantPreview = new AIEffectPreview(SpellContext)
            {
                ExpectedCreatureState = CurrentCreatureState,
                ResourceEstimates = new AISpellResourcesEstimates(Params, SpellContext),
                SpellDamageReduction = Map.GetGlobalCreatureAbilities().SpellDamageReduction,
            };

            long EnchantmentGoldEstimate = 0;
            if (EnchantPreview.PreviewEffects(Params, new List<BaseEffect> { EnchantEffect }))
            {
                EnchantmentGoldEstimate = CurrentCreatureState.EnchantmentGoldEstimate + SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, EnchantPreview.ResourceEstimates.EstimatedGoldValue);
            }

            Params.AIEffectPreview = OuterPreview;
            return EnchantmentGoldEstimate;
        }

        public static long GetVacatingValue(TerrainSorcererStreet Territory, CreatureCard ReturnedCreature)
        {
            long VacatedLandValue = Math.Max(Territory.BaseValue, Territory.CurrentValue);
            long ReturnedCardValue = ReturnedCardBaseValue + ReturnedCreature.MagicCost / 2;
            return Math.Max(0, VacatedLandValue - ReturnedCardValue);
        }

        public static long GetDefenderChangeValue(SorcererStreetMap Map, TerrainSorcererStreet Territory, CreatureCard Replacement)
        {
            CreatureCard Defender = Territory.DefendingCreature;
            string Element = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            int PreviousLandHP = BattleTerrainBonuses.GetLandBonus(Defender.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant), Element, Territory.LandLevel);
            int NewLandHP = BattleTerrainBonuses.GetLandBonus(Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), Element, Territory.LandLevel);
            long LandValue = Territory.CalculateValue(Map.GetTerrainChainLevel(Territory));
            return (NewLandHP - PreviousLandHP + Replacement.CurrentHP - Defender.CurrentHP + Replacement.CurrentST - Defender.CurrentST) * LandValue / 100;
        }

        public long GetValue(SorcererStreetMap Map, Player SpellUser)
        {
            bool FriendlyTerritory = SpellUser.TeamIndex == Owner.TeamIndex;
            long CreatureHPChangeGoldEstimate = (HP - Convert.ToInt64(Creature.CurrentHP)) * 2;
            if (HP == 0)
            {
                CreatureHPChangeGoldEstimate -= Math.Max(Territory.BaseValue, Territory.CurrentValue);
            }
            if (!FriendlyTerritory)
            {
                CreatureHPChangeGoldEstimate = -CreatureHPChangeGoldEstimate;
            }
            if (ReturnsToHand)
            {
                long VacatingValue = GetVacatingValue(Territory, Creature);
                if (FriendlyTerritory)
                {
                    return -VacatingValue;
                }
                return VacatingValue;
            }

            if (HP == 0)
            {
                return CreatureHPChangeGoldEstimate;
            }

            long TerritoryValueChange = 0;
            if (LandLevel != Territory.LandLevel)
            {
                int ChainLevel = Map.GetTerrainChainLevel(Territory);
                TerritoryValueChange = Territory.CalculateValue(ChainLevel, LandLevel) - Convert.ToInt64(Territory.CalculateValue(ChainLevel));
            }
            if (LandElement != null)
            {
                TerritoryValueChange += ActionPanelTerrainChange.GetElementChangeValue(Map, Territory, LandElement, LandLevel);
            }
            if (ListPossibleLandElement != null && ListPossibleLandElement.Count > 0)
            {
                long TotalElementValue = 0;
                foreach (string Element in ListPossibleLandElement)
                {
                    TotalElementValue += ActionPanelTerrainChange.GetElementChangeValue(Map, Territory, Element, LandLevel);
                }
                TerritoryValueChange += TotalElementValue / ListPossibleLandElement.Count;
            }
            long CreatureValueChange = 2L * (ST - Creature.CurrentST) + MaxHP - Creature.MaxHP + EnchantmentGoldEstimate;
            if (FriendlyTerritory)
            {
                return CreatureHPChangeGoldEstimate + TerritoryValueChange + CreatureValueChange + SpellUserGoldEstimate;
            }
            return CreatureHPChangeGoldEstimate - TerritoryValueChange - CreatureValueChange + SpellUserGoldEstimate;
        }
    }
}
