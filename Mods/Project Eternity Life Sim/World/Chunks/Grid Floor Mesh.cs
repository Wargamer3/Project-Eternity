using System;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The floors of a grid map as a mesh to cast rays at. It is kept from one ray to the next, and built again once a tile of the map changed.
    public sealed class GridFloorMesh
    {
        private const long FirstSignature = 1469598103934665603;
        private const long SignatureFactor = 1099511628211;
        private static readonly ConditionalWeakTable<LifeSimMap, GridFloorMesh> DicMeshByMap = new ConditionalWeakTable<LifeSimMap, GridFloorMesh>();

        // In the model space of the map, three corners for each triangle.
        public readonly Vector3[] ArrayVertex;
        public readonly int[] ArrayIndex;
        private readonly long Signature;

        private GridFloorMesh(LifeSimMap Map, long Signature)
        {
            this.Signature = Signature;
            NavSourceGeometry Floors = GridNavGeometry.Build(Map);
            ArrayVertex = new Vector3[Floors.Triangles.Count * 3];
            ArrayIndex = new int[ArrayVertex.Length];
            int VertexCount = 0;
            foreach (NavTriangle FloorTriangle in Floors.Triangles)
            {
                ArrayVertex[VertexCount] = GetModelPoint(FloorTriangle.A);
                ArrayVertex[VertexCount + 1] = GetModelPoint(FloorTriangle.B);
                ArrayVertex[VertexCount + 2] = GetModelPoint(FloorTriangle.C);
                VertexCount += 3;
            }

            for (int V = 0; V < ArrayIndex.Length; V++)
            {
                ArrayIndex[V] = V;
            }
        }

        public static GridFloorMesh GetMesh(LifeSimMap Map)
        {
            long CurrentSignature = GetSignature(Map);
            GridFloorMesh KnownMesh;
            if (DicMeshByMap.TryGetValue(Map, out KnownMesh) && KnownMesh.Signature == CurrentSignature)
            {
                return KnownMesh;
            }

            GridFloorMesh CurrentMesh = new GridFloorMesh(Map, CurrentSignature);
            DicMeshByMap.AddOrUpdate(Map, CurrentMesh);
            return CurrentMesh;
        }

        private static Vector3 GetModelPoint(Vector3 MapPoint)
        {
            return new Vector3(MapPoint.X, MapPoint.Z, MapPoint.Y);
        }

        // All that makes the floors of the map (GridNavGeometry): the size of the map and of its tiles, and what each tile is, where it is and whether one can walk on it.
        private static long GetSignature(LifeSimMap Map)
        {
            long MapSignature = FirstSignature;
            if (Map.LayerManager == null)
            {
                return MapSignature;
            }

            MapSignature = Add(MapSignature, Map.MapSize.X);
            MapSignature = Add(MapSignature, Map.MapSize.Y);
            MapSignature = Add(MapSignature, Map.TileSize.X);
            MapSignature = Add(MapSignature, Map.TileSize.Y);
            foreach (MapLayer FloorLayer in Map.LayerManager.ListLayer)
            {
                foreach (Terrain FloorTile in FloorLayer.ArrayTerrain)
                {
                    if (FloorTile == null)
                    {
                        MapSignature = Add(MapSignature, -1);
                        continue;
                    }

                    MapSignature = Add(MapSignature, FloorTile.TerrainTypeIndex);
                    MapSignature = Add(MapSignature, BitConverter.SingleToInt32Bits(FloorTile.WorldPosition.X));
                    MapSignature = Add(MapSignature, BitConverter.SingleToInt32Bits(FloorTile.WorldPosition.Y));
                    MapSignature = Add(MapSignature, BitConverter.SingleToInt32Bits(FloorTile.WorldPosition.Z));
                    MapSignature = Add(MapSignature, BitConverter.SingleToInt32Bits(FloorTile.MovementCost));
                }
            }

            return MapSignature;
        }

        private static long Add(long PreviousSignature, int Value)
        {
            return unchecked((PreviousSignature ^ Value) * SignatureFactor);
        }
    }
}
