using System.Linq;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class CastleTerrain : TerrainSorcererStreet
    {
        public const string CastleReachedLifetimeType = "Sorcerer Street Castle Reached";

        public CastleTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {

        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            Player Player = Map.ListPlayer[ActivePlayerIndex];
            if (Map.ListCheckpoint.All(Checkpoint => Player.ListPassedCheckpoint.Contains(Checkpoint)))
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCastlePhase(Map, ActivePlayerIndex, MovementRemaining));
            }
            else
            {
                Map.UpdateTotalMagic();
                bool GoalReached = Map.DicTeam[Player.TeamIndex].TotalMagic > Map.MagicGoal;
                SorcererStreetAudio.PlayCastlePass(Map, false, GoalReached);
                if (GoalReached)
                {
                    Map.RemoveScreen(Map);
                }
                else if (MovementRemaining <= 0)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
                }
            }

            EnchantHelper.UpdateLifetime(Player, CastleReachedLifetimeType);
            EnchantHelper.ReapplyPlayerEnchant(Map, Player);
        }

        public static TerrainSorcererStreet FindCastle(SorcererStreetMap Map)
        {
            for (int L = 0; L < Map.LayerManager.ListLayer.Count; ++L)
            {
                for (int X = 0; X < Map.MapSize.X; ++X)
                {
                    for (int Y = 0; Y < Map.MapSize.Y; ++Y)
                    {
                        TerrainSorcererStreet Terrain = Map.LayerManager.ListLayer[L].ArrayTerrain[X, Y];
                        if (Map.TerrainHolder.ListTerrainType[Terrain.TerrainTypeIndex] == TerrainSorcererStreet.Castle)
                        {
                            return Terrain;
                        }
                    }
                }
            }

            return null;
        }
    }
}
