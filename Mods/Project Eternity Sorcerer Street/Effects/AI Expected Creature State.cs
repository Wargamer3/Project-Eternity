using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIExpectedCreatureState
    {
        public readonly TerrainSorcererStreet Territory;
        public int HP;
        public int MaxHP;
        public int ST;
        public int LandLevel;
        public string LandElement;
        public IReadOnlyList<string> ListPossibleLandElement;
        public string EnchantmentName;
        public long EnchantmentGoldEstimate;
        public long SpellUserGoldEstimate;

        public bool ReturnsToHand;
        public CreatureCard Creature => Territory.DefendingCreature;

        // Start the preview with the defending creature's current HP, maximum HP, and ST, and the territory's current level.
        public AIExpectedCreatureState(TerrainSorcererStreet Territory)
        {
            this.Territory = Territory;
            HP = Creature.CurrentHP;
            MaxHP = Creature.MaxHP;
            ST = Creature.CurrentST;
            LandLevel = Territory.LandLevel;
        }

        // Estimate the gold value of HP and ST changes using the territory's value and nearby invasion threats.
        // Each enemy player can contribute once for a creature in hand and once for a creature on adjacent land.
        public long EstimateBattleStatChangeInGold(SorcererStreetMap Map, int HPChange, int STChange)
        {
            int EnemiesInReach = 0;
            Player Owner = Territory.PlayerOwner;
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

        // Estimate toll income from enemies within their maximum roll distance.
        // Count one roll in each enemy's current dice range as a paid landing.
        public long GetTollValue(SorcererStreetMap Map)
        {
            long Toll = 0;
            foreach (Player OpposingPlayer in Map.ListPlayer)
            {
                if (OpposingPlayer.Inventory == null || OpposingPlayer.TeamIndex == Territory.PlayerOwner.TeamIndex)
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
                    Toll += ActionPanelPayTollPhase.GetToll(OpposingPlayer, Territory) / Math.Max(1, Maximum - Minimum + 1);
                }
            }

            return Toll;
        }

        // Record the projected enchantment and its gold estimate for spell scoring.
        // An empty name and a zero estimate record enchantment removal.
        public void SetEnchantmentGoldEstimate(string EnchantmentName, long EnchantmentGoldEstimate)
        {
            this.EnchantmentName = EnchantmentName;
            this.EnchantmentGoldEstimate = EnchantmentGoldEstimate;
        }

        // Estimate the benefit to the territory owner of replacing the defender.
        // Compare HP, ST, and land bonus HP, then scale the difference by the territory's value.
        public static long GetDefenderChangeValue(SorcererStreetMap Map, TerrainSorcererStreet Territory, CreatureCard Replacement)
        {
            CreatureCard Defender = Territory.DefendingCreature;
            string Element = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            int PreviousLandHP = BattleTerrainBonuses.GetLandBonus(Defender.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant), Element, Territory.LandLevel);
            int NewLandHP = BattleTerrainBonuses.GetLandBonus(Replacement.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None), Element, Territory.LandLevel);
            long LandValue = Territory.CalculateValue(Map.GetTerrainChainLevel(Territory));
            return (NewLandHP - PreviousLandHP + Replacement.CurrentHP - Defender.CurrentHP + Replacement.CurrentST - Defender.CurrentST) * LandValue / 100;
        }

        // Score the spell's changes from the caster's perspective.
        // Value defeat and return to hand separately from changes to a creature that stays on the territory.
        public long GetValue(SorcererStreetMap Map, Player SpellUser)
        {
            bool FriendlyTerritory = SpellUser.TeamIndex == Territory.PlayerOwner.TeamIndex;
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
                long VacatedLandValue = Math.Max(Territory.BaseValue, Territory.CurrentValue);
                long ReturnedCardValue = 25 + Creature.MagicCost / 2;
                long VacatingValue = Math.Max(0, VacatedLandValue - ReturnedCardValue);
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
