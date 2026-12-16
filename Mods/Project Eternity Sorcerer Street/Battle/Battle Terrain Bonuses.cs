using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>What a territory gives the creatures fighting on it: the defender's land HP and each side's ST support from neighbouring allies.</summary>
    public static class BattleTerrainBonuses
    {
        public static void InitializeTerrainBonuses(SorcererStreetBattleContext Battle)
        {
            TerrainSorcererStreet Territory = Battle.BattleTerritory;
            CardAbilities DefenderAbilities = Battle.DefenderCreature.Creature.GetCurrentAbilities(Battle.EffectActivationPhase);
            string TerrainType = Battle.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            Battle.DefenderCreature.LandHP = 0;
            // Universal land affinity is applied later, after the invader's modifiers.
            if (!DefenderAbilities.LandEffectLimit && HasMatchingElement(DefenderAbilities, TerrainType))
            {
                Battle.DefenderCreature.LandHP = Territory.LandLevel * 10;
            }
            Battle.InvaderCreature.BonusST = GetSupportBonus(Battle, Battle.InvaderCreature.Owner.TeamIndex);
            Battle.DefenderCreature.BonusST = GetSupportBonus(Battle, Battle.DefenderCreature.Owner.TeamIndex);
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

        private static int GetSupportBonus(SorcererStreetBattleContext Battle, int TeamIndex)
        {
            int BonusST = 0;
            foreach (TerrainSorcererStreet Territory in Battle.ListSummonedCreature)
            {
                if (Territory.PlayerOwner.TeamIndex == TeamIndex)
                {
                    Point Distance = Territory.GridPosition - Battle.BattleTerritory.GridPosition;
                    if (Territory.LayerIndex == Battle.BattleTerritory.LayerIndex && ((Math.Abs(Distance.X) == 1 && Distance.Y == 0) || (Math.Abs(Distance.Y) == 1 && Distance.X == 0)))
                    {
                        BonusST += 10;
                    }
                }
            }
            return BonusST;
        }
    }
}
