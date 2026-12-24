using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BattleTerrainBonuses
    {
        public static void InitializeTerrainBonuses(SorcererStreetBattleContext Battle)
        {
            TerrainSorcererStreet Territory = Battle.BattleTerritory;
            CardAbilities DefenderAbilities = Battle.DefenderCreature.Creature.GetCurrentAbilities(Battle.EffectActivationPhase);
            string TerrainType = Battle.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            Battle.DefenderCreature.LandHP = 0;
            if (!DefenderAbilities.LandEffectLimit && HasMatchingElement(DefenderAbilities, TerrainType))
            {
                Battle.DefenderCreature.LandHP = Territory.LandLevel * 10;
            }
            Battle.InvaderCreature.BonusST = 0;
            Battle.DefenderCreature.BonusST = 0;
            if (!DefenderAbilities.AdjacentSupportLimit)
            {
                Battle.InvaderCreature.BonusST = GetSupportBonus(Battle.ListSummonedCreature, Territory, Battle.InvaderCreature.Owner.TeamIndex);
                Battle.DefenderCreature.BonusST = GetSupportBonus(Battle.ListSummonedCreature, Territory, Battle.DefenderCreature.Owner.TeamIndex);
            }
        }

        public static int GetLandBonus(CardAbilities Abilities, string TerrainType, int LandLevel)
        {
            if (!Abilities.LandEffectLimit && (Abilities.LandEffectNoLimit || HasMatchingElement(Abilities, TerrainType)))
            {
                return LandLevel * 10;
            }
            return 0;
        }

        public static bool HasMatchingElement(CardAbilities Abilities, string TerrainType)
        {
            switch (TerrainType)
            {
                case TerrainSorcererStreet.MultiElement:
                    return Abilities.ArrayElementAffinity.Length != 1 || Abilities.ArrayElementAffinity[0] != CreatureCard.ElementalAffinity.Neutral;

                case TerrainSorcererStreet.FireElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Fire) >= 0;

                case TerrainSorcererStreet.WaterElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Water) >= 0;

                case TerrainSorcererStreet.EarthElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Earth) >= 0;

                case TerrainSorcererStreet.AirElement:
                    return Array.IndexOf(Abilities.ArrayElementAffinity, CreatureCard.ElementalAffinity.Air) >= 0;

                default:
                    return false;
            }
        }

        public static int GetSupportBonus(List<TerrainSorcererStreet> ListSummonedCreature, TerrainSorcererStreet BattleTerritory, int TeamIndex)
        {
            int BonusST = 0;
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                if (Territory.PlayerOwner.TeamIndex == TeamIndex)
                {
                    if (IsAdjacent(Territory, BattleTerritory))
                    {
                        BonusST += 10;
                    }
                }
            }

            return BonusST;
        }

        public static int CountAdjacentTerritories(List<TerrainSorcererStreet> ListSummonedCreature, TerrainSorcererStreet CenterTerritory, Player TerritoryOwner)
        {
            int AdjacentTerritoryCount = 0;
            foreach (TerrainSorcererStreet Territory in ListSummonedCreature)
            {
                if (Territory.PlayerOwner == TerritoryOwner && IsAdjacent(Territory, CenterTerritory))
                {
                    AdjacentTerritoryCount++;
                }
            }

            return AdjacentTerritoryCount;
        }

        /// <summary>
        /// Number of lands of the player's team that share the element and the area of the battle territory.
        /// </summary>
        public static int GetBattleChainLength(SorcererStreetBattleContext Battle, Player ChainOwner)
        {
            int ChainLength = 0;
            foreach (TerrainSorcererStreet Territory in Battle.ListSummonedCreature)
            {
                if (Territory.PlayerOwner.TeamIndex == ChainOwner.TeamIndex && Territory.TerrainTypeIndex == Battle.BattleTerritory.TerrainTypeIndex
                    && (Battle.BattleArea == null || Battle.BattleArea.ListTerrainInArea.Contains(Territory)))
                {
                    ChainLength++;
                }
            }

            return ChainLength;
        }

        public static bool IsAdjacent(TerrainSorcererStreet Territory, TerrainSorcererStreet OtherTerritory)
        {
            Point Distance = Territory.GridPosition - OtherTerritory.GridPosition;
            return Territory.LayerIndex == OtherTerritory.LayerIndex && Math.Abs(Distance.X) + Math.Abs(Distance.Y) == 1;
        }
    }
}
