using System;
using System.IO;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public static class TerrainDigging
    {
        sealed class DigChunk
        {
            public MapInfo Target;
            public HeightField Source;
            public HeightField Result;
            public int Revision;
        }

        sealed class DigJob
        {
            public readonly List<DigChunk> ListChunks;
            public Task<bool> Task;

            public DigJob()
            {
                ListChunks = new List<DigChunk>();
            }


            public bool Build()
            {
                foreach (DigChunk Chunk in ListChunks)
                {
                    Chunk.Result.Rebuild();
                }
                return true;
            }
        }

        static DigJob Pending;
        public static string Status = "Choose a point to excavate";
        public static bool Busy
        {
            get
            {
                return Pending != null;
            }
        }

        public static void Reset()
        {
            Pending = null;
            Status = "Choose a point to excavate";
        }

        public static bool TryDig(MapInfo Target, Vector3 Start, Vector3 End, float Radius)
        {
            if (Pending != null || Target == null || Target.Heights == null)
            {
                return false;
            }
            HeightField Source = Target.Heights;
            if (Vector3.DistanceSquared(Start, End) > 128f * 128f)
            {
                Status = "Keep each prototype tunnel segment within 128 units";
                return false;
            }
            float SizeX = (Source.SamplesX - 1) * Source.Spacing;
            float SizeZ = (Source.SamplesZ - 1) * Source.Spacing;
            if (!float.IsFinite(Radius) || Radius < 4f || Radius > 64f || !float.IsFinite(Start.LengthSquared()) || !float.IsFinite(End.LengthSquared()))
            {
                Status = "Choose a digging radius between 4 and 64";
                return false;
            }
            int MinX = Convert.ToInt32(Math.Floor((Math.Min(Start.X, End.X) - Radius) / SizeX));
            int MaxX = Convert.ToInt32(Math.Floor((Math.Max(Start.X, End.X) + Radius) / SizeX));
            int MinZ = Convert.ToInt32(Math.Floor((Math.Min(Start.Z, End.Z) - Radius) / SizeZ));
            int MaxZ = Convert.ToInt32(Math.Floor((Math.Max(Start.Z, End.Z) + Radius) / SizeZ));
            List<MapInfo> ListTargets = new List<MapInfo>();
            // Open all bodies before taking snapshots: opening a neighbor can weld
            // normals on an already loaded chunk and change its revision.
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    MapInfo Neighbor = Target;
                    if (X != 0 || Z != 0)
                    {
                        if (WorldStream.Slot == null)
                        {
                            Status = "Open a world before digging across chunks";
                            return false;
                        }
                        Neighbor = WorldStream.ChunkAt(Target.ChunkX + X, Target.ChunkZ + Z, true);
                    }
                    if (Neighbor.Heights == null || Neighbor.Heights.Spacing != Source.Spacing || Neighbor.Heights.SamplesX != Source.SamplesX || Neighbor.Heights.SamplesZ != Source.SamplesZ)
                    {
                        Status = "All affected chunks must have matching terrain grids";
                        return false;
                    }
                    ListTargets.Add(Neighbor);
                }
            }
            DigJob Job = new DigJob();
            foreach (MapInfo Neighbor in ListTargets)
            {
                DigChunk Chunk = new DigChunk();
                Chunk.Target = Neighbor;
                Source = Neighbor.Heights;
                Vector3 Shift = new Vector3((Target.ChunkX - Neighbor.ChunkX) * SizeX, 0, (Target.ChunkZ - Neighbor.ChunkZ) * SizeZ);
                Chunk.Source = Source;
                Chunk.Revision = Source.Revision;
                Chunk.Result = new HeightField();
                Chunk.Result.SamplesX = Source.SamplesX;
                Chunk.Result.SamplesZ = Source.SamplesZ;
                Chunk.Result.Spacing = Source.Spacing;
                Chunk.Result.Revision = Source.Revision;
                Chunk.Result.Heights = new float[Source.Heights.Length];
                Chunk.Result.Blends = new Vector4[Source.Blends.Length];
                Array.Copy(Source.Heights, Chunk.Result.Heights, Source.Heights.Length);
                Array.Copy(Source.Blends, Chunk.Result.Blends, Source.Blends.Length);
                Chunk.Result.Excavation = new TerrainExcavation();
                if (Source.Excavation != null)
                {
                    foreach (TerrainCut Existing in Source.Excavation.ListCuts)
                    {
                        TerrainCut Copy = new TerrainCut();
                        Copy.Start = Existing.Start;
                        Copy.End = Existing.End;
                        Copy.Radius = Existing.Radius;
                        Chunk.Result.Excavation.ListCuts.Add(Copy);
                    }
                }
                TerrainCut Cut = new TerrainCut();
                Cut.Start = Start + Shift;
                Cut.End = End + Shift;
                Cut.Radius = Radius;
                Chunk.Result.Excavation.ListCuts.Add(Cut);
                Job.ListChunks.Add(Chunk);
            }
            Pending = Job;
            Status = "Excavating...";
            Job.Task = Task.Run(Job.Build);
            return true;
        }

        public static void Update()
        {
            if (Pending == null || !Pending.Task.IsCompleted)
            {
                return;
            }
            DigJob Job = Pending;
            Pending = null;
            if (Job.Task.IsFaulted)
            {
                Status = "Excavation failed: " + Job.Task.Exception.GetBaseException().Message;
                return;
            }
            foreach (DigChunk Chunk in Job.ListChunks)
            {
                if (Chunk.Target.Heights != Chunk.Source || Chunk.Source.Revision != Chunk.Revision)
                {
                    Status = "Terrain changed while digging; apply the cut again";
                    return;
                }
            }
            // Publish every field before refreshing any collider or saving. Update
            // runs on the game thread, so drawing cannot observe half of a cut.
            foreach (DigChunk Chunk in Job.ListChunks)
            {
                Chunk.Target.Heights = Chunk.Result;
            }
            foreach (DigChunk Chunk in Job.ListChunks)
            {
                if (Chunk.Target.Scatter != null)
                {
                    for (int S = Chunk.Target.Scatter.Count - 1; S >= 0; S--)
                    {
                        ScatterSpot Spot = Chunk.Target.Scatter[S];
                        Vector3 Root = new Vector3(Spot.Position.X, Spot.Position.Z, Spot.Position.Y);
                        if (Chunk.Result.Excavation.GetDensity(Chunk.Result, Root) > 0.1f)
                        {
                            Chunk.Target.Scatter.RemoveAt(S);
                        }
                    }
                }
                WorldStream.Submit(Chunk.Target);
                WorldStream.Save(Chunk.Target);
            }
            Status = "Excavation complete";
        }

        public static bool Retains(MapInfo Target)
        {
            if (Pending != null)
            {
                foreach (DigChunk Chunk in Pending.ListChunks)
                {
                    if (Chunk.Target == Target)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static void Save(string ChunkPath, HeightField Field)
        {
            if (Field == null || Field.Excavation == null)
            {
                return;
            }
        
            string PathName = ChunkPath + ".excavation";
            string TemporaryPath = PathName + ".tmp";
            using (FileStream Stream = File.Create(TemporaryPath))
            {
                using (BinaryWriter Writer = new BinaryWriter(Stream))
                {
                    Field.Excavation.Write(Writer);
                }
            }
        
            File.Move(TemporaryPath, PathName, true);
        }

        public static void Load(string ChunkPath, HeightField Field)
        {
            string PathName = ChunkPath + ".excavation";
            if (Field == null || !File.Exists(PathName))
            {
                return;
            }
        
            using (FileStream Stream = File.OpenRead(PathName))
            {
                using (BinaryReader Reader = new BinaryReader(Stream))
                {
                    Field.Excavation = TerrainExcavation.Read(Reader);
                }
            }
        
            Field.Rebuild();
        }
    }
}
