using System;
using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AITerritoryCommands
    {
        private const int ReserveHalvesKept = 3;
        private const int VulnerableHP = 20;
        private const int TwoPickSkipPercent = 30;
        private const int PickSkipPercent = 40;
        private const int EmptyLandChainLevel = 1;
        private static readonly string[] ArraySingleElement = new string[] { TerrainSorcererStreet.FireElement, TerrainSorcererStreet.WaterElement, TerrainSorcererStreet.EarthElement, TerrainSorcererStreet.AirElement };

        public readonly SorcererStreetMap Map;
        public readonly Player ActivePlayer;
        public readonly int ActivePlayerIndex;
        public readonly PlayerCharacterAIParameters Preferences;
        public readonly int GoldReserve;
        public readonly int SpendableGold;
        public readonly List<TerrainSorcererStreet> ListOwnedTerritory;

        public AITerritoryCommands(SorcererStreetMap Map, int ActivePlayerIndex, List<TerrainSorcererStreet> ListAccessibleTerritory)
        {
            ListOwnedTerritory = new List<TerrainSorcererStreet>();
            this.Map = Map;
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            Preferences = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            GoldReserve = Preferences.GetGoldReserve();
            SpendableGold = ActivePlayer.Gold - GoldReserve * ReserveHalvesKept / 2;
            foreach (TerrainSorcererStreet AccessibleTerritory in ListAccessibleTerritory)
            {
                if (AccessibleTerritory.PlayerOwner == ActivePlayer && AccessibleTerritory.DefendingCreature != null && AccessibleTerritory.TerrainTypeIndex != 0)
                {
                    ListOwnedTerritory.Add(AccessibleTerritory);
                }
            }
        }

        public string GetTerrainType(TerrainSorcererStreet Territory)
        {
            return Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
        }

        public int GetTeamLandCountAI(TerrainSorcererStreet Territory, string TerrainType)
        {
            int TeamLandCount = 0;
            foreach (TerrainSorcererStreet AreaTerritory in Map.GetTerrainArea(Territory).ListTerrainInArea)
            {
                if (AreaTerritory.DefendingCreature != null && AreaTerritory.PlayerOwner != null && AreaTerritory.PlayerOwner.TeamIndex == ActivePlayer.TeamIndex && GetTerrainType(AreaTerritory) == TerrainType)
                {
                    ++TeamLandCount;
                }
            }

            return TeamLandCount;
        }

        public static bool IsSingleElementLand(string TerrainType)
        {
            return Array.IndexOf(ArraySingleElement, TerrainType) >= 0;
        }

        public static bool IsVulnerableAI(TerrainSorcererStreet Territory)
        {
            return Territory.DefendingCreature.CurrentHP <= VulnerableHP && !MapSpellCast.IsProtectedFromSingleTargetSpells(Territory.DefendingCreature, Territory.PlayerOwner);
        }

        public static bool HasLandElementAI(CardAbilities Abilities, string TerrainType)
        {
            return Abilities.LandEffectNoLimit || BattleTerrainBonuses.HasMatchingElement(Abilities, TerrainType);
        }

        public static bool HasElementAI(CardAbilities Abilities)
        {
            foreach (string Element in ArraySingleElement)
            {
                if (BattleTerrainBonuses.HasMatchingElement(Abilities, Element))
                {
                    return true;
                }
            }

            return false;
        }

        public static List<string> GetCreatureElementsAI(CardAbilities Abilities)
        {
            List<string> ListCreatureElement = new List<string>();
            foreach (string Element in ArraySingleElement)
            {
                if (HasLandElementAI(Abilities, Element))
                {
                    ListCreatureElement.Add(Element);
                }
            }

            return ListCreatureElement;
        }

        public static long GetLandValueAI(TerrainSorcererStreet Territory)
        {
            if (Territory.DefendingCreature == null)
            {
                return Territory.CalculateValue(EmptyLandChainLevel);
            }

            return Territory.CurrentValue;
        }

        public static bool IsScoredTerritorySkippedAI(int ScoredIndex, int ScoredCount)
        {
            if (ScoredIndex == ScoredCount - 1)
            {
                return false;
            }

            int SkipPercent = PickSkipPercent;
            if (ScoredCount == 2)
            {
                SkipPercent = TwoPickSkipPercent;
            }

            return RandomHelper.Next(100) < SkipPercent;
        }
    }
}
