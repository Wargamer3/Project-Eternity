using System;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Bakes one tile of the shared mesh, by the same rules as the mesh of a single route.
    /// </summary>
    public static class PathTileBaker
    {
        // Null when nothing can be walked on in the tile.
        public static DtMeshData Bake(NavSourceGeometry Source, int TileX, int TileY)
        {
            if (Source.Triangles.Count == 0)
            {
                return null;
            }

            RcSampleInputGeomProvider Ground = ChunkNavMesh.CreateGround(Source, PhysicsManager.CharacterRadius);
            // The tiles count from the center of the world, and their heights from a whole cell, so that the edges of two tiles fall on the same cells.
            float Bottom = Convert.ToSingle(Math.Floor(Ground.GetMeshBoundsMin().Y / NavMeshLimits.CellHeight)) * NavMeshLimits.CellHeight;
            RcVec3f WorldMin = new RcVec3f(0f, Bottom, 0f);
            RcVec3f WorldMax = new RcVec3f(PathTile.Side, Ground.GetMeshBoundsMax().Y, PathTile.Side);
            RcBuilderResult Built = WalkableMeshBuilder.Build(Ground, ChunkNavMesh.CreateConfig(PathTile.SideCells), WorldMin, WorldMax, TileX, TileY);
            if (Built.Mesh.npolys == 0)
            {
                return null;
            }

            return ChunkNavMesh.BuildTile(Ground, Built, NavMeshLimits.CellSize, NavMeshLimits.CellHeight);
        }
    }
}
