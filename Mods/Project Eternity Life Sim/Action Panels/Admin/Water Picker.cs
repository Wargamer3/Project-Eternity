using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class WaterPicker
    {
        sealed class Surface
        {
            internal HeightField Ground;
            internal int Revision;
            internal Vector3[] Vertices;
            internal int[] Indices;
        }

        readonly ConditionalWeakTable<WaterVolume, Surface> Surfaces;
        internal WaterVolume Selected;

        internal WaterPicker()
        {
            Surfaces = new ConditionalWeakTable<WaterVolume, Surface>();
        }

        internal bool Pick(IList<MapInfo> ListMaps, Ray Ray, float Reach, bool RiversOnly, out ChunkSurfaceHit Hit)
        {
            Selected = null;
            Hit = new ChunkSurfaceHit();
            foreach (MapInfo Chunk in ListMaps)
            {
                if (Chunk.Heights == null || Chunk.Water.Count == 0)
                {
                    continue;
                }
                Ray Local = new Ray(Ray.Position - ChunkOrigin.Shift(Chunk), Ray.Direction);
                foreach (WaterVolume Volume in Chunk.Water)
                {
                    if (RiversOnly && Volume.Course == null)
                    {
                        continue;
                    }
                    float Low = Math.Min(Volume.Start.Z, Volume.End.Z);
                    float High = Math.Max(Volume.Start.Z, Volume.End.Z);
                    if (Volume.Course != null)
                    {
                        Low = Volume.Course.LowLevel;
                        High = Volume.Course.HighLevel;
                    }
                    BoundingBox Bounds = new BoundingBox(new Vector3(0f, Low - 1f, 0f), new Vector3((Chunk.Heights.SamplesX - 1) * Chunk.Heights.Spacing, High + 1f, (Chunk.Heights.SamplesZ - 1) * Chunk.Heights.Spacing));
                    float? Distance = Local.Intersects(Bounds);
                    if (!Distance.HasValue || Distance.Value > Reach)
                    {
                        continue;
                    }
                    Surface Mesh = GetSurface(Chunk, Volume);
                    bool Found = false;
                    ChunkSurfaceQuery.TestMesh(Chunk, Local, Mesh.Vertices, Mesh.Indices, ref Reach, ref Found, ref Hit);
                    if (Found)
                    {
                        Selected = Volume;
                    }
                }
            }
            return Selected != null;
        }

        Surface GetSurface(MapInfo Chunk, WaterVolume Volume)
        {
            if (Surfaces.TryGetValue(Volume, out Surface Cached) && Cached.Ground == Chunk.Heights && Cached.Revision == Chunk.Heights.SurfaceRevision)
            {
                return Cached;
            }
            Surfaces.Remove(Volume);
            List<WaterSheet> ListSheets = WaterMesh.Build(new WaterVolume[] { Volume }, Chunk.Heights);
            Surface Mesh = new Surface();
            Mesh.Ground = Chunk.Heights;
            Mesh.Revision = Chunk.Heights.SurfaceRevision;
            Mesh.Vertices = Array.Empty<Vector3>();
            Mesh.Indices = Array.Empty<int>();
            if (ListSheets.Count > 0)
            {
                WaterSheet Sheet = ListSheets[0];
                Mesh.Vertices = new Vector3[Sheet.Vertices.Length];
                for (int V = 0; V < Mesh.Vertices.Length; V++)
                {
                    Mesh.Vertices[V] = Sheet.Vertices[V].Position;
                }
                Mesh.Indices = Sheet.Indices;
            }
            Surfaces.Add(Volume, Mesh);
            return Mesh;
        }
    }
}
