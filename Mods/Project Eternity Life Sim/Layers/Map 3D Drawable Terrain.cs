using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Vehicle;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class Map3DDrawable
    {
        private void FilterTerrainObscuringUnits()
        {
            ListIgnoredTerrain.Clear();

            foreach (PlayerCharacter ActivePlayer in Map.ListCharacter)
            {
            }

            CreateMap(Map, Map.LayerManager);
        }

        private void FloodFill(Vector3 StartingPosition, byte TargetTerrainIndex)
        {
            int Z = (int)StartingPosition.Z;

            Stack<Vector3> ListTerrainPositionToHide = new Stack<Vector3>();

            ListTerrainPositionToHide.Push(StartingPosition);
            while (ListTerrainPositionToHide.Count != 0)
            {
                Vector3 ActivePosition = ListTerrainPositionToHide.Pop();
                int PosX = (int)ActivePosition.X;
                int PosY = (int)ActivePosition.Y;
                int ActiveY = PosY;

                MapLayer ActiveLayer = Map.LayerManager.ListLayer[Z];
                Terrain ActiveTerrain = ActiveLayer.ArrayTerrain[PosX, PosY];
                DrawableTile ActiveTile = ActiveLayer.ArrayTile[PosX, PosY];

                while (ActiveY >= 0 && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                {
                    if (--ActiveY >= 0)
                    {
                        ActiveTerrain = Map.GetTerrain(new Vector3(PosX, ActiveY, Z));
                    }
                }

                ActiveY++;
                bool spanLeft = false;
                bool spanRight = false;

                while (ActiveY < Map.MapSize.Y && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex)
                {
                    ActiveTile = ActiveLayer.ArrayTile[PosX, ActiveY];
                    ListIgnoredTerrain.Add(ActiveTile);

                    if (PosX - 1 >= 0)
                    {
                        ActiveTerrain = ActiveLayer.ArrayTerrain[PosX - 1, PosY];
                        ActiveTile = ActiveLayer.ArrayTile[PosX - 1, PosY];

                        if (!spanLeft && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            ListTerrainPositionToHide.Push(new Vector3(PosX - 1, ActiveY, Z));
                            spanLeft = true;
                        }
                        else if (spanLeft && PosX - 1 == 0 && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            spanLeft = false;

                        }
                    }

                    if (PosX + 1 < Map.MapSize.X)
                    {
                        ActiveTerrain = ActiveLayer.ArrayTerrain[PosX + 1, PosY];
                        ActiveTile = ActiveLayer.ArrayTile[PosX + 1, PosY];

                        if (!spanRight && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            ListTerrainPositionToHide.Push(new Vector3(PosX + 1, ActiveY, Z));
                            spanRight = true;
                        }
                        else if (spanRight && ActiveTerrain.TerrainTypeIndex == TargetTerrainIndex && !ListIgnoredTerrain.Contains(ActiveTile))
                        {
                            spanRight = false;
                        }
                    }

                    ActiveY++;
                }
            }
        }

        public void SetChunkShift(Vector3 RenderOffset)
        {
            if (PolygonEffect != null)
            {
                PolygonEffect.World = Matrix.CreateTranslation(RenderOffset);
            }
        }

        public void SubmitChunkPhysics()
        {
            Vector3 Shift = SimOrigin.Shift(Map.Chunk);
            if (Map.Chunk == null)
            {
                Map.Physics.ClearMapMeshes();
            }
            else
            {
                Map.Physics.ClearChunkMeshes(Map.Chunk);
            }

            foreach (KeyValuePair<int, Tile3DHolder> ActiveTileSet in DicTile3DByTileset)
            {
                if (Map.Chunk == null)
                {
                    Map.Physics.AddMapMesh(ActiveTileSet.Value.ArrayTriangle, ActiveTileSet.Value.ArrayIndices);
                }
                else
                {
                    Map.Physics.AddChunkMesh(Map.Chunk, ActiveTileSet.Value.ArrayTriangle, ActiveTileSet.Value.ArrayIndices, Shift);
                }
            }

            if (Map.Chunk != null && Map.Chunk.Heights != null && Map.Chunk.Heights.PhysicsIndices != null && Map.Chunk.Heights.PhysicsIndices.Length >= 3)
            {
                Map.Physics.AddChunkMesh(Map.Chunk, Map.Chunk.Heights.PhysicsVertices, Map.Chunk.Heights.PhysicsIndices, Shift);
            }

            if (Map.Chunk != null && Map.Chunk.MeshIndices != null && Map.Chunk.MeshIndices.Length >= 3)
            {
                Map.Physics.AddChunkMesh(Map.Chunk, Map.Chunk.MeshVertices, Map.Chunk.MeshIndices, Shift);
            }
        }

    }
}
