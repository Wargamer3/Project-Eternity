using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    [FirstUpdateMethods(nameof(Update))]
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
            public readonly List<DigChunk> ListDigChunk;
            public Task<bool> Task;
            public ExcavationEdit Edit;

            public DigJob()
            {
                ListDigChunk = new List<DigChunk>();
            }


            // Each chunk rebuilds its own copy of the ground, so a cut reaching several chunks rebuilds them together.
            public bool Build()
            {
                Parallel.For(0, ListDigChunk.Count, D =>
                {
                    ListDigChunk[D].Result.Rebuild();
                });
                return true;
            }
        }

        internal const float MaxLength = 128f;
        // The widest cavern. Tunnels and craters stay narrower, see ExcavationBrush.
        internal const float MaxRadius = 256f;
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
            TerrainCut Shape = new TerrainCut();
            Shape.Start = Start;
            Shape.End = End;
            Shape.Radius = Radius;
            List<TerrainCut> ListShape = new List<TerrainCut>();
            ListShape.Add(Shape);
            return Begin(Target, ListShape, null);
        }

        // The shapes are in the target chunk's frame and are dug, or undone, together as one edit.
        internal static bool Begin(MapInfo Target, List<TerrainCut> ListShape, ExcavationEdit Edit)
        {
            if (Pending != null || Target == null || Target.Heights == null)
            {
                return false;
            }
            HeightField Source = Target.Heights;
            float SizeX = (Source.SamplesX - 1) * Source.Spacing;
            float SizeZ = (Source.SamplesZ - 1) * Source.Spacing;
            float LowestX = float.MaxValue;
            float HighestX = float.MinValue;
            float LowestZ = float.MaxValue;
            float HighestZ = float.MinValue;
            foreach (TerrainCut Shape in ListShape)
            {
                Vector3 Start = Shape.Start;
                Vector3 End = Shape.End;
                float Radius = Shape.Radius;
                if (Vector3.DistanceSquared(Start, End) > MaxLength * MaxLength)
                {
                    Status = "Keep each tunnel segment within 128 units.";
                    return false;
                }
                if (!float.IsFinite(Radius) || Radius < 4f || Radius > MaxRadius || !float.IsFinite(Start.LengthSquared()) || !float.IsFinite(End.LengthSquared()))
                {
                    Status = "Choose a digging radius between 4 and 256";
                    return false;
                }
                LowestX = Math.Min(LowestX, Math.Min(Start.X, End.X) - Radius);
                HighestX = Math.Max(HighestX, Math.Max(Start.X, End.X) + Radius);
                LowestZ = Math.Min(LowestZ, Math.Min(Start.Z, End.Z) - Radius);
                HighestZ = Math.Max(HighestZ, Math.Max(Start.Z, End.Z) + Radius);
            }
            int MinX = Convert.ToInt32(Math.Floor(LowestX / SizeX));
            int MaxX = Convert.ToInt32(Math.Floor(HighestX / SizeX));
            int MinZ = Convert.ToInt32(Math.Floor(LowestZ / SizeZ));
            int MaxZ = Convert.ToInt32(Math.Floor(HighestZ / SizeZ));
            List<MapInfo> ListAffectedChunk = new List<MapInfo>();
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
                        if (!WorldStream.Slot.Holds(Target.ChunkX + X, Target.ChunkZ + Z))
                        {
                            Status = "The brush extends beyond the world edge.";
                            return false;
                        }
                        Neighbor = WorldStream.ChunkAt(Target.ChunkX + X, Target.ChunkZ + Z, true);
                    }
                    if (Neighbor.Heights == null || Neighbor.Heights.Spacing != Source.Spacing || Neighbor.Heights.SamplesX != Source.SamplesX || Neighbor.Heights.SamplesZ != Source.SamplesZ)
                    {
                        Status = "All affected chunks must have matching terrain grids";
                        return false;
                    }
                    ListAffectedChunk.Add(Neighbor);
                }
            }
            DigJob Job = new DigJob();
            Job.Edit = Edit;
            foreach (MapInfo AffectedChunk in ListAffectedChunk)
            {
                DigChunk Chunk = new DigChunk();
                Chunk.Target = AffectedChunk;
                Source = AffectedChunk.Heights;
                Vector3 Shift = new Vector3((Target.ChunkX - AffectedChunk.ChunkX) * SizeX, 0, (Target.ChunkZ - AffectedChunk.ChunkZ) * SizeZ);
                Chunk.Source = Source;
                Chunk.Revision = Source.Revision;
                Chunk.Result = Source.CopySamples();
                Chunk.Result.Excavation = new TerrainExcavation();
                if (Source.Excavation != null)
                {
                    Chunk.Result.Excavation.ListCuts.AddRange(Source.Excavation.ListCuts);
                }
                List<TerrainCut> ListCuts = Chunk.Result.Excavation.ListCuts;
                if (Edit != null && Edit.Applied)
                {
                    // Undo takes back the edit's cuts, the last ones the chunk holds.
                    int FirstCut = ListCuts.Count - ListShape.Count;
                    if (FirstCut < 0)
                    {
                        return false;
                    }
                    for (int C = 0; C < ListShape.Count; C++)
                    {
                        TerrainCut Dug = ListCuts[FirstCut + C];
                        TerrainCut Shape = ListShape[C];
                        bool SameBore = Dug.Radius == Shape.Radius && Dug.HeightShare == Shape.HeightShare && Dug.FloorShare == Shape.FloorShare;
                        if (!SameBore || Dug.Start != Shape.Start + Shift || Dug.End != Shape.End + Shift)
                        {
                            return false;
                        }
                    }
                    ListCuts.RemoveRange(FirstCut, ListShape.Count);
                    if (ListCuts.Count == 0)
                    {
                        Chunk.Result.Excavation = null;
                    }
                }
                else
                {
                    foreach (TerrainCut Shape in ListShape)
                    {
                        TerrainCut Cut = new TerrainCut();
                        Cut.Start = Shape.Start + Shift;
                        Cut.End = Shape.End + Shift;
                        Cut.Radius = Shape.Radius;
                        Cut.HeightShare = Shape.HeightShare;
                        Cut.FloorShare = Shape.FloorShare;
                        ListCuts.Add(Cut);
                    }
                }
                Job.ListDigChunk.Add(Chunk);
            }
            Pending = Job;
            Status = "Rebuilding the excavation...";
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
            foreach (DigChunk ChunkToValidate in Job.ListDigChunk)
            {
                if (ChunkToValidate.Target.Heights != ChunkToValidate.Source || ChunkToValidate.Source.Revision != ChunkToValidate.Revision)
                {
                    Status = "Terrain changed while digging; apply the cut again";
                    return;
                }
            }
            // Publish every field before refreshing any collider or queuing a save. Update
            // runs on the game thread, so drawing cannot observe half of a cut.
            foreach (DigChunk ChunkToUpdate in Job.ListDigChunk)
            {
                ChunkToUpdate.Target.Heights = ChunkToUpdate.Result;
            }
            foreach (DigChunk UpdatedChunk in Job.ListDigChunk)
            {
                if (UpdatedChunk.Target.Scatter != null)
                {
                    ForestScatter.Fill(UpdatedChunk.Target);
                }
                WorldStream.WeldGround(UpdatedChunk.Target);
                WorldStream.Submit(UpdatedChunk.Target);
                WorldStream.QueueChunkSave(UpdatedChunk.Target);
            }
            Status = "Excavation complete";
            if (Job.Edit != null)
            {
                Job.Edit.Published();
                Status = Job.Edit.Label + " carved.";
                if (!Job.Edit.Applied)
                {
                    Status = "Undid " + Job.Edit.Label;
                }
            }
        }

        public static bool Retains(MapInfo Target)
        {
            if (Pending != null)
            {
                foreach (DigChunk PendingChunk in Pending.ListDigChunk)
                {
                    if (PendingChunk.Target == Target)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
