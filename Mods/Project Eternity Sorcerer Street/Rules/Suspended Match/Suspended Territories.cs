using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Lands of a suspended match and the creatures standing on them.
    /// </summary>
    public static class SuspendedTerritories
    {
        public static void Save(BinaryWriter BW, SorcererStreetMap Map)
        {
            foreach (TerrainSorcererStreet Square in Map.GetBoardSquares())
            {
                Square.SaveMatchState(BW);
            }

            foreach (TerrainSorcererStreet Territory in GetTerritories(Map))
            {
                BW.Write(Territory.TerrainTypeIndex);
                BW.Write(Territory.LandLevel);
                BW.Write(Territory.TollMultiplier);
                BW.Write(Territory.ValueModifier);
                BW.Write(Territory.CurrentToll);
                BW.Write(Territory.CurrentValue);
            }

            BW.Write(Map.ListSummonedCreature.Count);
            foreach (TerrainSorcererStreet OccupiedTerritory in Map.ListSummonedCreature)
            {
                Vector3 TerritoryCenter = Map.GetTerritoryCenter(OccupiedTerritory);
                BW.Write(TerritoryCenter.X);
                BW.Write(TerritoryCenter.Y);
                BW.Write(TerritoryCenter.Z);
                BW.Write(Map.ListPlayer.IndexOf(OccupiedTerritory.PlayerOwner));
                SaveCreature(BW, Map, OccupiedTerritory.DefendingCreature);
            }

            List<TerrainSorcererStreet> ListEnchantedLand = EnchantHelper.GetEnchantedLands(Map);
            BW.Write(ListEnchantedLand.Count);
            foreach (TerrainSorcererStreet EnchantedLand in ListEnchantedLand)
            {
                Vector3 LandCenter = Map.GetTerritoryCenter(EnchantedLand);
                BW.Write(LandCenter.X);
                BW.Write(LandCenter.Y);
                BW.Write(LandCenter.Z);
                EnchantedLand.Enchant.Save(BW, Map);
            }
        }

        public static void Load(BinaryReader BR, SorcererStreetMap Map)
        {
            foreach (TerrainSorcererStreet Square in Map.GetBoardSquares())
            {
                Square.LoadMatchState(BR);
            }

            foreach (TerrainSorcererStreet Territory in GetTerritories(Map))
            {
                Territory.TerrainTypeIndex = BR.ReadByte();
                Territory.LandLevel = BR.ReadInt32();
                Territory.TollMultiplier = BR.ReadSingle();
                Territory.ValueModifier = BR.ReadInt32();
                Territory.CurrentToll = BR.ReadInt32();
                Territory.CurrentValue = BR.ReadInt32();
            }

            int CreatureCount = BR.ReadInt32();
            for (int C = 0; C < CreatureCount; ++C)
            {
                TerrainSorcererStreet OccupiedTerritory = Map.GetTerrain(new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle()));
                Player CreatureOwner = Map.ListPlayer[BR.ReadInt32()];
                Map.StationCreature(OccupiedTerritory, CreatureOwner, LoadCreature(BR, Map));
            }

            int EnchantedLandCount = BR.ReadInt32();
            for (int L = 0; L < EnchantedLandCount; ++L)
            {
                TerrainSorcererStreet EnchantedLand = Map.GetTerrain(new Vector3(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle()));
                EnchantedLand.Enchant = new Enchant(BR, Map);
            }
        }

        private static List<TerrainSorcererStreet> GetTerritories(SorcererStreetMap Map)
        {
            List<TerrainSorcererStreet> ListTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet Square in Map.GetBoardSquares())
            {
                if (TerrainSorcererStreet.IsCreatureLand(Map.TerrainHolder.ListTerrainType[Square.TerrainTypeIndex]))
                {
                    ListTerritory.Add(Square);
                }
            }

            return ListTerritory;
        }

        private static void SaveCreature(BinaryWriter BW, SorcererStreetMap Map, CreatureCard StationedCreature)
        {
            BW.Write(StationedCreature.Path);
            BW.Write(StationedCreature.MaxHP);
            BW.Write(StationedCreature.CurrentHP);
            BW.Write(StationedCreature.CurrentST);
            BW.Write(StationedCreature.BattleCount);
            BW.Write(StationedCreature.IsFatigued);
            BW.Write(StationedCreature.TollMultiplier);
            BW.Write(StationedCreature.Enchant != null);
            if (StationedCreature.Enchant != null)
            {
                StationedCreature.Enchant.Save(BW, Map);
            }
        }

        private static CreatureCard LoadCreature(BinaryReader BR, SorcererStreetMap Map)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            string CreaturePath = BR.ReadString();
            CreatureCard StationedCreature = (CreatureCard)Card.FromType(CreatureCard.CreatureCardType, CreaturePath, Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            StationedCreature.MaxHP = BR.ReadInt32();
            StationedCreature.CurrentHP = BR.ReadInt32();
            StationedCreature.CurrentST = BR.ReadInt32();
            StationedCreature.BattleCount = BR.ReadInt32();
            StationedCreature.IsFatigued = BR.ReadBoolean();
            StationedCreature.TollMultiplier = BR.ReadSingle();
            if (BR.ReadBoolean())
            {
                StationedCreature.Enchant = new Enchant(BR, Map);
            }

            return StationedCreature;
        }
    }
}
