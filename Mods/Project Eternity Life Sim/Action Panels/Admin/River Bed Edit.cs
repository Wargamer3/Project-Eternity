using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bed a drawn river digs under its course: the ground goes down to the river's depth below the water, flat across the middle and
    // sloping up to the banks, and turns to dirt under the water. Ground already lower than the bed stays as it is.
    // Each chunk is dug with the same piece of the course its water uses, so the bed and the water line up.
    internal sealed class RiverBedEdit : WorldEdit
    {
        // The share of the half width, from the middle, where the bed lies at the river's full depth.
        const float FlatShare = .55f;

        readonly WorldSlot Slot;
        readonly Dictionary<Point, WaterVolume> DicRiverByCell;
        // The heights and paint the bed replaced, swapped back and forth by undo and redo.
        readonly Dictionary<Point, TerrainSampleEdit> DicSamplesByCell;
        bool Dug;

        internal RiverBedEdit(WorldSlot Slot, WaterVolume River)
            : base("River bed")
        {
            this.Slot = Slot;
            DicRiverByCell = WaterEdit.Chunks(Slot, River);
            DicSamplesByCell = new Dictionary<Point, TerrainSampleEdit>();
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }

            List<MapInfo> ListChanged = new List<MapInfo>();
            if (!Dug)
            {
                foreach (KeyValuePair<Point, WaterVolume> RiverEntry in DicRiverByCell)
                {
                    MapInfo Chunk = WorldStream.ChunkAt(RiverEntry.Key.X, RiverEntry.Key.Y, true);
                    if (Chunk.Heights != null && Chunk.Kind == GroundKind.Heightmap)
                    {
                        DicSamplesByCell.Add(RiverEntry.Key, Dig(Chunk.Heights, RiverEntry.Value));
                        ListChanged.Add(Chunk);
                    }
                }

                Dug = true;
            }
            else
            {
                foreach (Point Cell in DicSamplesByCell.Keys)
                {
                    if (WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights == null)
                    {
                        return false;
                    }
                }

                foreach (KeyValuePair<Point, TerrainSampleEdit> SamplesEntry in DicSamplesByCell)
                {
                    MapInfo Chunk = WorldStream.ChunkAt(SamplesEntry.Key.X, SamplesEntry.Key.Y, true);
                    SamplesEntry.Value.Switch(Chunk.Heights);
                    ListChanged.Add(Chunk);
                }
            }

            foreach (MapInfo Chunk in ListChanged)
            {
                Chunk.Heights.Rebuild();
                WorldStream.Submit(Chunk);
                WorldStream.QueueChunkSave(Chunk);
            }
            foreach (MapInfo Chunk in ListChanged)
            {
                WorldStream.WeldGround(Chunk);
            }

            return true;
        }

        // Lowers the samples under the river's piece of course in this chunk and returns what they held.
        static TerrainSampleEdit Dig(HeightField Field, WaterVolume River)
        {
            TerrainSampleEdit Samples = new TerrainSampleEdit();
            RiverCourse Course = River.Course;
            Vector2 Center = (Course.Minimum + Course.Maximum) * .5f;
            float Reach = Math.Max(Course.Maximum.X - Course.Minimum.X, Course.Maximum.Y - Course.Minimum.Y) * .5f;
            Samples.Capture(Field, Center.X, Center.Y, Reach);
            Field.Window(Center.X, Center.Y, Reach, out int MinX, out int MaxX, out int MinZ, out int MaxZ);
            float HalfWidth = River.Width * .5f;
            Vector4 Dirt = new Vector4(0f, 1f, 0f, 0f);
            for (int R = MinZ; R <= MaxZ; R++)
            {
                for (int C = MinX; C <= MaxX; C++)
                {
                    float Distance = Course.Distance(new Vector2(C * Field.Spacing, R * Field.Spacing), out float Level, out _);
                    if (Distance >= HalfWidth)
                    {
                        continue;
                    }

                    float Share = 1f - MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Distance / HalfWidth - FlatShare) / (1f - FlatShare), 0f, 1f));
                    float Bed = Level - River.Depth * Share;
                    int Index = Field.Index(C, R);
                    if (Field.Heights[Index] > Bed)
                    {
                        Field.Heights[Index] = Bed;
                    }
                    if (Field.Heights[Index] < Level)
                    {
                        Field.Blends[Index] = Vector4.Lerp(Field.Blends[Index], Dirt, Share);
                    }
                }
            }

            return Samples;
        }
    }
}
