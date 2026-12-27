using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Units;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class MovementAlgorithmDeathmatch : MovementAlgorithm
    {
        private readonly DeathmatchMap Map;
        private const bool AllowGoThroughGround = false;

        public MovementAlgorithmDeathmatch(DeathmatchMap Map)
        {
            this.Map = Map;
        }

        protected override List<MovementAlgorithmTile> AddSuccessor(MovementAlgorithmTile StartingNode, float GridOffsetX, float GridOffsetY,
            UnitMapComponent MapComponent, UnitStats UnitStat, bool IgnoreObstacles)
        {
            List<MovementAlgorithmTile> ListTerrainSuccessor = new List<MovementAlgorithmTile>();
            List<MovementAlgorithmTile> ListLayerPossibility;

            Terrain ExitTerrain = Map.GetTeleporterExit(StartingNode);
            if (ExitTerrain != null && (IgnoreObstacles || !Map.CheckForObstacleAtPosition(ExitTerrain.WorldPosition, Vector3.Zero)))
            {
                ListTerrainSuccessor.Add(ExitTerrain);
            }

            MovementAlgorithmTile NextRegularMovementDestination = Map.GetTerrain(Map.GetNextLayerTile(StartingNode, (int)GridOffsetX, (int)GridOffsetY, 1f, 1, out ListLayerPossibility));

            if (NextRegularMovementDestination == StartingNode)
            {
                return ListTerrainSuccessor;
            }

            int NextRegularMovementLayerIndex = NextRegularMovementDestination.LayerIndex;

            foreach (MovementAlgorithmTile ActiveTile in ListLayerPossibility)
            {
                //Wall
                if (ActiveTile == null || !Map.TerrainRestrictions.CanMove(MapComponent, UnitStat, ActiveTile.TerrainTypeIndex) || ActiveTile.MovementCost == -1
                    || ActiveTile.TerrainTypeIndex == UnitStats.TerrainWallIndex || ActiveTile.TerrainTypeIndex == UnitStats.TerrainVoidIndex)
                {
                    continue;
                }

                if (!AllowGoThroughGround && ActiveTile.LayerIndex < NextRegularMovementLayerIndex && ActiveTile.LayerIndex != NextRegularMovementLayerIndex && ListLayerPossibility.Contains(StartingNode))
                {
                    continue;
                }

                if (IgnoreObstacles
                    || StartingNode == Map.GetTerrain(MapComponent.Position)
                    || !Map.CheckForObstacleAtPosition(ActiveTile.WorldPosition, Vector3.Zero))
                {
                    ListTerrainSuccessor.Add(ActiveTile);
                }
            }

            return ListTerrainSuccessor;
        }

        public override float GetMVCost(UnitMapComponent MapComponent, UnitStats UnitStat, MovementAlgorithmTile CurrentNode, MovementAlgorithmTile TerrainToGo)
        {
            return Map.TerrainRestrictions.GetMVCost(MapComponent, UnitStat, CurrentNode.TerrainTypeIndex, TerrainToGo.TerrainTypeIndex);
        }

        public override MovementAlgorithmTile GetTile(int PosX, int PosY, int LayerIndex)
        {
            if (PosX < 0 || PosY < 0 || PosX >= Map.MapSize.X || PosY >= Map.MapSize.Y)
            {
                return null;
            }

            return Map.LayerManager.ListLayer[LayerIndex].ArrayTerrain[PosX, PosY];
        }

        public override bool IsBlocked(MovementAlgorithmTile CurrentNode)
        {
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                int SquadIndex = Map.CheckForSquadAtPosition(P, CurrentNode.WorldPosition, Vector3.Zero);
                if (SquadIndex >= 0)
                    return true;
            }

            return false;
        }
    }
}