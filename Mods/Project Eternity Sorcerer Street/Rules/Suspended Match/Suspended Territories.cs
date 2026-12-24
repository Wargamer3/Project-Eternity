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

            List<TerrainSorcererStreet> ListEnchantedLand = GetEnchantedLands(Map);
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

        private static List<TerrainSorcererStreet> GetEnchantedLands(SorcererStreetMap Map)
        {
            List<TerrainSorcererStreet> ListEnchantedLand = new List<TerrainSorcererStreet>();
            foreach (MapLayer LandLayer in Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet Land in LandLayer.ArrayTerrain)
                {
                    if (Land.Enchant != null)
                    {
                        ListEnchantedLand.Add(Land);
                    }
                }
            }

            return ListEnchantedLand;
        }

        private static List<TerrainSorcererStreet> GetTerritories(SorcererStreetMap Map)
        {
            List<TerrainSorcererStreet> ListTerritory = new List<TerrainSorcererStreet>();
            AddTerritories(ListTerritory, Map, Map);
            foreach (BoardPlatform ActivePlatform in Map.ListBoardPlatform)
            {
                AddTerritories(ListTerritory, Map, ActivePlatform.PlatformMap);
            }

            return ListTerritory;
        }

        private static void AddTerritories(List<TerrainSorcererStreet> ListTerritory, SorcererStreetMap Map, SorcererStreetMap SquareMap)
        {
            foreach (MapLayer SquareLayer in SquareMap.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet Square in SquareLayer.ArrayTerrain)
                {
                    if (TerrainSorcererStreet.IsCreatureLand(Map.TerrainHolder.ListTerrainType[Square.TerrainTypeIndex]))
                    {
                        ListTerritory.Add(Square);
                    }
                }
            }
        }

        private static void SaveCreature(BinaryWriter BW, SorcererStreetMap Map, CreatureCard StationedCreature)
        {
            BW.Write(StationedCreature.Path);
            BW.Write(StationedCreature.MaxHP);
            BW.Write(StationedCreature.CurrentHP);
            BW.Write(StationedCreature.CurrentST);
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
            CreatureCard StationedCreature = new CreatureCard(CreaturePath, Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            StationedCreature.MaxHP = BR.ReadInt32();
            StationedCreature.CurrentHP = BR.ReadInt32();
            StationedCreature.CurrentST = BR.ReadInt32();
            StationedCreature.TollMultiplier = BR.ReadSingle();
            if (BR.ReadBoolean())
            {
                StationedCreature.Enchant = new Enchant(BR, Map);
            }

            return StationedCreature;
        }
    }
}
