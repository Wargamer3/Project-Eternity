using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground the sea covers: what lies below its level and joins water deep enough to be the open sea, across the chunks drawn.
    // A hollow behind the beach that dips under the level stays dry instead of holding a film of sea and its foam.
    public static class OceanReach
    {
        // How far below the level the ground must sit to start the sea on its own: deeper than a hollow behind a beach.
        const float OpenSeaDepth = 6f;
        // How far over the sea a river still runs on its own water. Closer to the level, at its mouth, the two mix.
        const float MouthRise = 0.3f;

        static readonly Dictionary<MapInfo, OceanReachChunk> DicReachByChunk = new Dictionary<MapInfo, OceanReachChunk>();

        // Floods the sea again when the coastal chunks or their heights changed since the last flood.
        public static void Update(GraphicsDevice Device, IList<MapInfo> Terrain)
        {
            List<MapInfo> ListCoastalChunk = new List<MapInfo>();
            bool Changed = false;
            foreach (MapInfo ActiveChunk in Terrain)
            {
                HeightField Ground = ActiveChunk.Heights;
                if (Ground == null || Ground.MinimumHeight >= Ocean.Level || Ground.DrawIndices == null || Ground.DrawIndices.Length == 0)
                {
                    continue;
                }

                ListCoastalChunk.Add(ActiveChunk);
                OceanReachChunk Reach;
                if (!DicReachByChunk.TryGetValue(ActiveChunk, out Reach) || Reach.Field != Ground || Reach.Revision != Ground.Revision || !Reach.IsReady(Device))
                {
                    Changed = true;
                }
            }

            if (ListCoastalChunk.Count != DicReachByChunk.Count)
            {
                Changed = true;
            }

            if (Changed)
            {
                Flood(Device, ListCoastalChunk);
            }
        }

        // The triangles of Chunk's ground under the sea, or null when the sea covers none of it.
        public static IndexBuffer GetSeaIndices(MapInfo Chunk)
        {
            OceanReachChunk Reach;
            if (!DicReachByChunk.TryGetValue(Chunk, out Reach))
            {
                return null;
            }

            return Reach.SeaIndices;
        }

        static void Flood(GraphicsDevice Device, List<MapInfo> ListCoastalChunk)
        {
            Dictionary<Point, int> DicChunkIndexByCoord = new Dictionary<Point, int>();
            List<bool[]> ListSea = new List<bool[]>();
            Queue<Point> QueueReached = new Queue<Point>();
            for (int C = 0; C < ListCoastalChunk.Count; C++)
            {
                MapInfo CoastalChunk = ListCoastalChunk[C];
                DicChunkIndexByCoord[new Point(CoastalChunk.ChunkX, CoastalChunk.ChunkZ)] = C;
                float[] ArrayHeight = CoastalChunk.Heights.Heights;
                bool[] ArraySea = new bool[ArrayHeight.Length];
                for (int S = 0; S < ArrayHeight.Length; S++)
                {
                    if (Ocean.Level - ArrayHeight[S] >= OpenSeaDepth && !IsUnderInlandWater(CoastalChunk, S))
                    {
                        ArraySea[S] = true;
                        QueueReached.Enqueue(new Point(C, S));
                    }
                }

                ListSea.Add(ArraySea);
            }

            while (QueueReached.Count > 0)
            {
                Point Reached = QueueReached.Dequeue();
                MapInfo ReachedChunk = ListCoastalChunk[Reached.X];
                HeightField Ground = ReachedChunk.Heights;
                int X = Reached.Y % Ground.SamplesX;
                int Z = Reached.Y / Ground.SamplesX;
                SpreadSea(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, Reached.X, ReachedChunk, X - 1, Z);
                SpreadSea(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, Reached.X, ReachedChunk, X + 1, Z);
                SpreadSea(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, Reached.X, ReachedChunk, X, Z - 1);
                SpreadSea(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, Reached.X, ReachedChunk, X, Z + 1);
            }

            List<MapInfo> ListGoneChunk = new List<MapInfo>();
            foreach (MapInfo KnownChunk in DicReachByChunk.Keys)
            {
                if (!ListCoastalChunk.Contains(KnownChunk))
                {
                    ListGoneChunk.Add(KnownChunk);
                }
            }

            foreach (MapInfo GoneChunk in ListGoneChunk)
            {
                DicReachByChunk[GoneChunk].Dispose();
                DicReachByChunk.Remove(GoneChunk);
            }

            for (int C = 0; C < ListCoastalChunk.Count; C++)
            {
                MapInfo CoastalChunk = ListCoastalChunk[C];
                OceanReachChunk Reach;
                if (!DicReachByChunk.TryGetValue(CoastalChunk, out Reach))
                {
                    Reach = new OceanReachChunk();
                    DicReachByChunk.Add(CoastalChunk, Reach);
                }

                Reach.Place(Device, CoastalChunk.Heights, ListSea[C]);
            }
        }

        // The bed of a river can lie lower than the sea a long way inland. The water over it is the river's: the sea's waves would come out of it.
        static bool IsUnderInlandWater(MapInfo Chunk, int Sample)
        {
            HeightField Ground = Chunk.Heights;
            float X = Sample % Ground.SamplesX * Ground.Spacing;
            float Z = Sample / Ground.SamplesX * Ground.Spacing;
            foreach (WaterVolume InlandWater in Chunk.Water)
            {
                if (InlandWater.Kind != WaterKind.Waterfall && InlandWater.Footprint(X, Z, out float Surface, out _) && Surface > Ocean.Level + MouthRise)
                {
                    return true;
                }
            }

            return false;
        }

        // Marks the sample at X, Z of the chunk at ChunkIndex as sea when it lies below the level.
        static void SpreadSea(List<MapInfo> ListCoastalChunk, List<bool[]> ListSea, Queue<Point> QueueReached, Dictionary<Point, int> DicChunkIndexByCoord,
            int ChunkIndex, MapInfo ReachedChunk, int X, int Z)
        {
            HeightField Ground = ReachedChunk.Heights;
            if (!Ground.Inside(X, Z))
            {
                return;
            }

            int Sample = Ground.Index(X, Z);
            bool[] ArraySea = ListSea[ChunkIndex];
            if (ArraySea[Sample] || Ground.Heights[Sample] >= Ocean.Level || IsUnderInlandWater(ReachedChunk, Sample))
            {
                return;
            }

            ArraySea[Sample] = true;
            QueueReached.Enqueue(new Point(ChunkIndex, Sample));
            MarkSharedEdge(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, ChunkIndex, X, Z);
        }

        // A sample on a chunk's edge is also the first sample of the chunk beside it: mark it there so the flood carries on across.
        static void MarkSharedEdge(List<MapInfo> ListCoastalChunk, List<bool[]> ListSea, Queue<Point> QueueReached, Dictionary<Point, int> DicChunkIndexByCoord,
            int ChunkIndex, int X, int Z)
        {
            MapInfo EdgeChunk = ListCoastalChunk[ChunkIndex];
            HeightField Ground = EdgeChunk.Heights;
            if (X == 0)
            {
                MarkBeside(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, EdgeChunk, -1, 0, Z);
            }
            if (X == Ground.SamplesX - 1)
            {
                MarkBeside(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, EdgeChunk, 1, 0, Z);
            }
            if (Z == 0)
            {
                MarkBeside(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, EdgeChunk, 0, -1, X);
            }
            if (Z == Ground.SamplesZ - 1)
            {
                MarkBeside(ListCoastalChunk, ListSea, QueueReached, DicChunkIndexByCoord, EdgeChunk, 0, 1, X);
            }
        }

        static void MarkBeside(List<MapInfo> ListCoastalChunk, List<bool[]> ListSea, Queue<Point> QueueReached, Dictionary<Point, int> DicChunkIndexByCoord,
            MapInfo EdgeChunk, int StepX, int StepZ, int EdgeSample)
        {
            int BesideIndex;
            if (!DicChunkIndexByCoord.TryGetValue(new Point(EdgeChunk.ChunkX + StepX, EdgeChunk.ChunkZ + StepZ), out BesideIndex))
            {
                return;
            }

            // The two grounds can have their samples at different distances.
            HeightField BesideGround = ListCoastalChunk[BesideIndex].Heights;
            int BesideSample = Convert.ToInt32(EdgeSample * EdgeChunk.Heights.Spacing / BesideGround.Spacing);
            int X = BesideSample;
            int Z = BesideSample;
            if (StepX != 0)
            {
                X = GetFacingEdge(StepX, BesideGround.SamplesX);
            }
            else
            {
                Z = GetFacingEdge(StepZ, BesideGround.SamplesZ);
            }

            if (!BesideGround.Inside(X, Z))
            {
                return;
            }

            int Sample = BesideGround.Index(X, Z);
            bool[] ArraySea = ListSea[BesideIndex];
            if (ArraySea[Sample] || BesideGround.Heights[Sample] >= Ocean.Level || IsUnderInlandWater(ListCoastalChunk[BesideIndex], Sample))
            {
                return;
            }

            ArraySea[Sample] = true;
            QueueReached.Enqueue(new Point(BesideIndex, Sample));
        }

        // The row or column of the chunk one step away that touches this one.
        static int GetFacingEdge(int Step, int SampleCount)
        {
            if (Step < 0)
            {
                return SampleCount - 1;
            }

            return 0;
        }
    }
}
