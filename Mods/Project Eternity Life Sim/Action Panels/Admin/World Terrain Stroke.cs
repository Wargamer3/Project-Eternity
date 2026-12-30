using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class TerrainSampleEdit
    {
        readonly Dictionary<int, float> DicHeight;
        readonly Dictionary<int, Vector4> DicBlend;

        internal TerrainSampleEdit()
        {
            DicHeight = new Dictionary<int, float>();
            DicBlend = new Dictionary<int, Vector4>();
        }

        internal void Capture(HeightField Field, float X, float Z, float Radius)
        {
            Field.Window(X, Z, Radius, out int MinX, out int MaxX, out int MinZ, out int MaxZ);
            for (int R = MinZ; R <= MaxZ; R++)
            {
                for (int C = MinX; C <= MaxX; C++)
                {
                    int Index = Field.Index(C, R);
                    if (!DicHeight.ContainsKey(Index))
                    {
                        DicHeight.Add(Index, Field.Heights[Index]);
                        DicBlend.Add(Index, Field.Blends[Index]);
                    }
                }
            }
        }

        internal void Switch(HeightField Field)
        {
            List<int> ListIndices = new List<int>(DicHeight.Keys);
            foreach (int Index in ListIndices)
            {
                float Height = Field.Heights[Index];
                Vector4 Blend = Field.Blends[Index];
                Field.Heights[Index] = DicHeight[Index];
                Field.Blends[Index] = DicBlend[Index];
                DicHeight[Index] = Height;
                DicBlend[Index] = Blend;
            }
        }
    }

    internal sealed class WorldTerrainStroke : WorldEdit
    {
        readonly TerrainStroke Brush;
        // The falloff, strength, masks and paint of the brush when the stroke started.
        readonly TerrainBrushStamp BrushStamp;
        readonly WorldSlot Slot;
        readonly Dictionary<Point, TerrainSampleEdit> DicSamples;
        readonly Dictionary<Point, MapInfo> DicStamp;
        readonly Dictionary<Point, GroundKind> DicPadKinds;
        bool Started;
        float Level;

        // A stroke that only grades pads with CapturePad.
        internal WorldTerrainStroke(TerrainStroke Brush)
            : this(Brush, new TerrainBrushStamp(new TerrainBrushSettings()))
        {
        }

        internal WorldTerrainStroke(TerrainStroke Brush, TerrainBrushStamp BrushStamp)
            : base(Brush.ToString())
        {
            this.Brush = Brush;
            this.BrushStamp = BrushStamp;
            Slot = WorldStream.Slot;
            DicSamples = new Dictionary<Point, TerrainSampleEdit>();
            DicStamp = new Dictionary<Point, MapInfo>();
            DicPadKinds = new Dictionary<Point, GroundKind>();
        }

        internal void CapturePad(MapInfo Chunk, float MinX, float MinY, float MaxX, float MaxY, float Blend)
        {
            TerrainSampleEdit Samples = new TerrainSampleEdit();
            float X = (MinX + MaxX) * .5f - Chunk.MapMapContainer.OffsetX;
            float Y = (MinY + MaxY) * .5f - Chunk.MapMapContainer.OffsetY;
            Samples.Capture(Chunk.Heights, X, Y, Math.Max(MaxX - MinX, MaxY - MinY) * .5f + Blend);
            Point Cell = new Point(Chunk.ChunkX, Chunk.ChunkZ);
            DicSamples.Add(Cell, Samples);
            DicPadKinds.Add(Cell, Chunk.Kind);
        }

        internal bool Stamp(MapInfo Center, Vector3 Ground, float Radius, float Amount)
        {
            if (Slot == null || Slot != WorldStream.Slot || Center == null || Center.Heights == null)
            {
                return false;
            }
            if (!Started)
            {
                Level = Ground.Z;
                if (BrushStamp.HasSampledLevel)
                {
                    Level = BrushStamp.SampledLevel;
                }
                Started = true;
            }
            BrushStamp.GatherLots(Center.MapMapContainer.OffsetX + Ground.X, Center.MapMapContainer.OffsetY + Ground.Y, Radius);

            // Load every touched body before changing any shared edge.
            float Size = Slot.ChunkSize;
            DicStamp.Clear();
            int MinX = Convert.ToInt32(MathF.Ceiling((Ground.X - Radius) / Size)) - 1;
            int MaxX = Convert.ToInt32(MathF.Floor((Ground.X + Radius) / Size));
            int MinZ = Convert.ToInt32(MathF.Ceiling((Ground.Y - Radius) / Size)) - 1;
            int MaxZ = Convert.ToInt32(MathF.Floor((Ground.Y + Radius) / Size));
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    Point Cell = new Point(Center.ChunkX + X, Center.ChunkZ + Z);
                    if (Slot.Holds(Cell.X, Cell.Y))
                    {
                        MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                        if (Chunk.Heights != null && Chunk.Kind == GroundKind.Heightmap)
                        {
                            DicStamp.Add(Cell, Chunk);
                        }
                    }
                }
            }
            foreach (KeyValuePair<Point, MapInfo> Entry in DicStamp)
            {
                float X = Ground.X - (Entry.Key.X - Center.ChunkX) * Size;
                float Z = Ground.Y - (Entry.Key.Y - Center.ChunkZ) * Size;
                HeightField Field = Entry.Value.Heights;
                if (!DicSamples.TryGetValue(Entry.Key, out TerrainSampleEdit Samples))
                {
                    Samples = new TerrainSampleEdit();
                    DicSamples.Add(Entry.Key, Samples);
                }
                Samples.Capture(Field, X, Z, Radius);
                BrushStamp.Apply(Brush, Entry.Value, X, Z, Radius, Amount, Level);
            }
            // Smoothing uses a local kernel. Share its new border samples, including the four-way corner.
            if (Brush == TerrainStroke.Smooth)
            {
                ShareBorders(Center, Ground, Radius, true);
                ShareBorders(Center, Ground, Radius, false);
            }
            // The grass, water and roads on the ground, and the shading of its dug walls, follow it when the stroke ends, in SettleSurfaces.
            foreach (MapInfo Chunk in DicStamp.Values)
            {
                Chunk.Heights.RebuildStamped();
                WorldStream.Submit(Chunk);
                WorldStream.QueueChunkSave(Chunk);
            }
            foreach (MapInfo Chunk in DicStamp.Values)
            {
                WorldStream.WeldGround(Chunk);
            }
            return DicStamp.Count > 0;
        }

        // Once the stroke ends, rebuilds the stamped ground whole, so its dug walls see the sky the new ground leaves them and what
        // stands on it follows.
        internal void SettleSurfaces()
        {
            foreach (Point Cell in DicSamples.Keys)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
                if (Chunk.Heights != null)
                {
                    Chunk.Heights.Rebuild();
                }
            }
        }

        // The chunks the stroke has changed so far.
        internal void AddTouchedCells(List<Point> ListCells)
        {
            ListCells.AddRange(DicSamples.Keys);
        }

        void ShareBorders(MapInfo Center, Vector3 Ground, float Radius, bool East)
        {
            foreach (KeyValuePair<Point, MapInfo> Entry in DicStamp)
            {
                Point Next = Entry.Key;
                if (East)
                {
                    Next.X++;
                }
                else
                {
                    Next.Y++;
                }
                if (!DicStamp.TryGetValue(Next, out MapInfo Neighbor))
                {
                    continue;
                }
                HeightField Field = Entry.Value.Heights;
                // Grounds with a different detail meet when they are welded.
                if (Field.Spacing != Neighbor.Heights.Spacing)
                {
                    continue;
                }
                float X = Ground.X - (Entry.Key.X - Center.ChunkX) * Slot.ChunkSize;
                float Z = Ground.Y - (Entry.Key.Y - Center.ChunkZ) * Slot.ChunkSize;
                Field.Window(X, Z, Radius, out int MinX, out int MaxX, out int MinZ, out int MaxZ);
                if (East)
                {
                    for (int R = MinZ; R <= MaxZ; R++)
                    {
                        Neighbor.Heights.Heights[Neighbor.Heights.Index(0, R)] = Field.At(Field.SamplesX - 1, R);
                    }
                }
                else
                {
                    for (int C = MinX; C <= MaxX; C++)
                    {
                        Neighbor.Heights.Heights[Neighbor.Heights.Index(C, 0)] = Field.At(C, Field.SamplesZ - 1);
                    }
                }
            }
        }

        static void Refresh(MapInfo Chunk)
        {
            Chunk.Heights.Rebuild();
            WorldStream.Submit(Chunk);
            WorldStream.QueueChunkSave(Chunk);
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }
            foreach (Point Cell in DicSamples.Keys)
            {
                if (WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights == null)
                {
                    return false;
                }
            }
            foreach (KeyValuePair<Point, TerrainSampleEdit> Entry in DicSamples)
            {
                MapInfo Chunk = WorldStream.ChunkAt(Entry.Key.X, Entry.Key.Y, true);
                Entry.Value.Switch(Chunk.Heights);
                if (DicPadKinds.TryGetValue(Entry.Key, out GroundKind Kind))
                {
                    DicPadKinds[Entry.Key] = Chunk.Kind;
                    Chunk.Kind = Kind;
                    if (Chunk.Forest != null && Chunk.Forest.HasTrees)
                    {
                        ForestScatter.Fill(Chunk);
                    }
                }
                Refresh(Chunk);
            }
            foreach (Point Cell in DicSamples.Keys)
            {
                WorldStream.WeldGround(WorldStream.ChunkAt(Cell.X, Cell.Y, true));
            }
            return true;
        }
    }
}
