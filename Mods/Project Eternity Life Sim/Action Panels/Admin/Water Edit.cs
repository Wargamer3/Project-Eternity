using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class WaterEdit : WorldEdit
    {
        readonly WorldSlot Slot;
        readonly Dictionary<Point, WaterVolume> DicBefore;
        readonly Dictionary<Point, WaterVolume> DicAfter;
        readonly Dictionary<Point, int> DicBeforeIndices;
        bool Applied;

        internal WaterEdit(WorldSlot Slot, WaterVolume Before, WaterVolume After, string Name)
            : base(Name)
        {
            this.Slot = Slot;
            DicBeforeIndices = new Dictionary<Point, int>();
            DicBefore = Chunks(Slot, Before);
            DicAfter = Chunks(Slot, After);
        }

        internal WaterEdit(WorldSlot Slot, MapInfo Chunk, WaterVolume Existing)
            : base("Drain")
        {
            this.Slot = Slot;
            DicBeforeIndices = new Dictionary<Point, int>();
            DicAfter = new Dictionary<Point, WaterVolume>();
            if (Existing.Course != null || Existing.Kind == WaterKind.Basin)
            {
                Vector3 Shift = CursorGround.From(ChunkOrigin.Shift(Chunk));
                DicBefore = Chunks(Slot, Offset(Existing, Shift, 0f));
            }
            else
            {
                // Generated lakes and rivers already represent one chunk of a larger body.
                DicBefore = new Dictionary<Point, WaterVolume>();
                DicBefore.Add(new Point(Chunk.ChunkX, Chunk.ChunkZ), Existing);
            }
        }

        // The chunks whose water it changes.
        internal List<Point> GetCells()
        {
            HashSet<Point> SetCell = new HashSet<Point>(DicBefore.Keys);
            SetCell.UnionWith(DicAfter.Keys);
            return new List<Point>(SetCell);
        }

        internal static WaterVolume Offset(WaterVolume Source, Vector3 Shift, float Size)
        {
            WaterVolume Volume = new WaterVolume();
            Volume.Kind = Source.Kind;
            Volume.Start = Source.Start + Shift;
            Volume.End = Source.End + Shift;
            Volume.Width = Source.Width;
            Volume.Radius = Source.Radius;
            Volume.Depth = Source.Depth;
            Volume.Speed = Source.Speed;
            Volume.Look = Source.Look;
            if (Source.Course != null)
            {
                Volume.Course = new RiverCourse(Source.Course.Id, Source.Course.OffsetPoints(Shift), Size, Volume.Width * .5f);
            }
            return Volume;
        }

        // The source split into the chunks it reaches, each piece in its chunk's own coordinates.
        internal static Dictionary<Point, WaterVolume> Chunks(WorldSlot Slot, WaterVolume Source)
        {
            Dictionary<Point, WaterVolume> DicChunks = new Dictionary<Point, WaterVolume>();
            if (Source == null)
            {
                return DicChunks;
            }
            float Size = Slot.ChunkSize;
            HashSet<Point> SetChunks = new HashSet<Point>();
            if (Source.Course == null)
            {
                Bounds(Slot, SetChunks, Source.Start, Source.End, Source.Radius);
            }
            else
            {
                List<Vector3> ListSamples = Source.Course.ListSamples;
                for (int S = 1; S < ListSamples.Count; S++)
                {
                    Bounds(Slot, SetChunks, ListSamples[S - 1], ListSamples[S], Math.Max(Source.Width * .5f, Source.Course.FarthestBank));
                }
            }
            foreach (Point Cell in SetChunks)
            {
                DicChunks.Add(Cell, Offset(Source, new Vector3(-Cell.X * Size, -Cell.Y * Size, 0f), Size));
            }
            return DicChunks;
        }

        static void Bounds(WorldSlot Slot, HashSet<Point> SetChunks, Vector3 A, Vector3 B, float Padding)
        {
            int West = Math.Max(Slot.ChunkMinX, Convert.ToInt32(MathF.Floor((Math.Min(A.X, B.X) - Padding) / Slot.ChunkSize)));
            int East = Math.Min(Slot.ChunkMaxX, Convert.ToInt32(MathF.Floor((Math.Max(A.X, B.X) + Padding) / Slot.ChunkSize)));
            int North = Math.Max(Slot.ChunkMinZ, Convert.ToInt32(MathF.Floor((Math.Min(A.Y, B.Y) - Padding) / Slot.ChunkSize)));
            int South = Math.Min(Slot.ChunkMaxZ, Convert.ToInt32(MathF.Floor((Math.Max(A.Y, B.Y) + Padding) / Slot.ChunkSize)));
            for (int Z = North; Z <= South; Z++)
            {
                for (int X = West; X <= East; X++)
                {
                    SetChunks.Add(new Point(X, Z));
                }
            }
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }
            Dictionary<Point, WaterVolume> DicRemove = DicBefore;
            Dictionary<Point, WaterVolume> DicAdd = DicAfter;
            if (Applied)
            {
                DicRemove = DicAfter;
                DicAdd = DicBefore;
            }
            Dictionary<Point, MapInfo> DicLoaded = new Dictionary<Point, MapInfo>();
            Dictionary<Point, int> DicIndices = new Dictionary<Point, int>();
            HashSet<Point> SetCells = new HashSet<Point>(DicRemove.Keys);
            SetCells.UnionWith(DicAdd.Keys);
            foreach (Point Cell in SetCells)
            {
                MapInfo Chunk = WorldStream.Survey(Cell.X, Cell.Y);
                if (Chunk == null || Chunk.Heights == null)
                {
                    return false;
                }
                DicLoaded.Add(Cell, Chunk);
                if (DicRemove.TryGetValue(Cell, out WaterVolume Old))
                {
                    int Index = Find(Chunk.Water, Old);
                    if (Index < 0)
                    {
                        return false;
                    }
                    DicIndices.Add(Cell, Index);
                }
            }
            foreach (Point Cell in SetCells)
            {
                MapInfo Chunk = DicLoaded[Cell];
                int Index = Chunk.Water.Count;
                if (DicIndices.TryGetValue(Cell, out int Previous))
                {
                    Index = Previous;
                    if (!Applied)
                    {
                        DicBeforeIndices[Cell] = Index;
                    }
                    Chunk.Water.RemoveAt(Index);
                }
                if (DicAdd.TryGetValue(Cell, out WaterVolume Next))
                {
                    if (Applied && DicBeforeIndices.TryGetValue(Cell, out int SavedIndex))
                    {
                        Index = Math.Min(SavedIndex, Chunk.Water.Count);
                    }
                    Chunk.Water.Insert(Index, Next);
                }
                WorldStream.QueueChunkSave(Chunk);
            }
            foreach (MapInfo Changed in DicLoaded.Values)
            {
                WaterDraw.Forget(Changed.Water);
                GrassDraw.Forget(Changed);
                if (Changed.Forest != null && Changed.Scatter != null)
                {
                    ForestScatter.Fill(Changed);
                }
            }
            Applied = !Applied;
            return SetCells.Count > 0;
        }

        static bool SameCells(int[] First, int[] Second)
        {
            if (First == Second)
            {
                return true;
            }
            if (First == null || Second == null || First.Length != Second.Length)
            {
                return false;
            }
            for (int C = 0; C < First.Length; C++)
            {
                if (First[C] != Second[C])
                {
                    return false;
                }
            }
            return true;
        }

        static int Find(List<WaterVolume> ListWater, WaterVolume Old)
        {
            for (int W = ListWater.Count - 1; W >= 0; W--)
            {
                WaterVolume Stored = ListWater[W];
                if (Stored.Kind != Old.Kind)
                {
                    continue;
                }
                if (Old.Course != null && Stored.Course.Id == Old.Course.Id)
                {
                    return W;
                }
                if (Old.Course == null && Stored.Start == Old.Start && Stored.End == Old.End && Stored.Look == Old.Look
                    && Stored.Radius == Old.Radius && Stored.Width == Old.Width && Stored.Depth == Old.Depth && Stored.Speed == Old.Speed && Stored.Cell == Old.Cell
                    && SameCells(Stored.LakeCells, Old.LakeCells))
                {
                    return W;
                }
            }
            return -1;
        }
    }
}
