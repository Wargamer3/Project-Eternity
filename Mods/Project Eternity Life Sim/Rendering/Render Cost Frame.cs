using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Counts draw calls and triangles by render category and by group (building, prop batch, foliage set) from the device metrics.
    // The draw code brackets its passes and groups; the editor reads the last finished frame. Nothing is counted while disabled.
    public sealed class RenderCostFrame
    {
        public enum Categories { Shadows, Horizon, Ground, Trees, Canopy, Grass, Landmarks, Structures, People, Pieces, Water, Effects, Weather, EditorPreview }

        public const int CategoryCount = 14;

        public bool Enabled;
        readonly long[] ArrayDraws;
        readonly long[] ArrayTriangles;
        readonly long[] ArrayShownDraws;
        readonly long[] ArrayShownTriangles;
        readonly long[] ArrayCategoryStartDraws;
        readonly long[] ArrayCategoryStartTriangles;
        readonly bool[] ArrayOpenCategory;
        readonly List<RenderCostGroup> ListGroups;
        // The groups of the last finished frame.
        public readonly List<RenderCostGroup> ListShownGroups;
        // The models and boxes the open group of pieces drew, by detail level. BeginGroup clears it.
        public readonly PieceLodCounts PieceLods;
        // The open group, kept as values until it ends so a group that drew nothing allocates nothing.
        bool HasOpenGroup;
        string OpenLabel;
        Categories OpenCategory;
        string OpenRepresentation;
        Structure OpenHouse;
        Vector3 OpenWorldPoint;
        long GroupStartDraws;
        long GroupStartTriangles;
        // The sum of the categories of the last finished frame. The device metrics reset at Present, so the frame is the categories.
        public long ShownFrameDraws;
        public long ShownFrameTriangles;

        public RenderCostFrame()
        {
            ArrayDraws = new long[CategoryCount];
            ArrayTriangles = new long[CategoryCount];
            ArrayShownDraws = new long[CategoryCount];
            ArrayShownTriangles = new long[CategoryCount];
            ArrayCategoryStartDraws = new long[CategoryCount];
            ArrayCategoryStartTriangles = new long[CategoryCount];
            ArrayOpenCategory = new bool[CategoryCount];
            ListGroups = new List<RenderCostGroup>();
            ListShownGroups = new List<RenderCostGroup>();
            PieceLods = new PieceLodCounts();
        }

        // Ends the previous frame, keeping its counts for the editor, and starts counting a new one.
        public void BeginFrame()
        {
            ShownFrameDraws = 0;
            ShownFrameTriangles = 0;
            for (int C = 0; C < CategoryCount; C++)
            {
                ShownFrameDraws += ArrayDraws[C];
                ShownFrameTriangles += ArrayTriangles[C];
                ArrayShownDraws[C] = ArrayDraws[C];
                ArrayShownTriangles[C] = ArrayTriangles[C];
                ArrayDraws[C] = 0;
                ArrayTriangles[C] = 0;
                ArrayOpenCategory[C] = false;
            }
            ListShownGroups.Clear();
            ListShownGroups.AddRange(ListGroups);
            ListGroups.Clear();
            HasOpenGroup = false;
            PieceLods.Drawn.EndFrame();
        }

        public void BeginCategory(GraphicsDevice Device, Categories Category)
        {
            if (!Enabled)
            {
                return;
            }
            int Index = Convert.ToInt32(Category);
            GraphicsMetrics Metrics = Device.Metrics;
            ArrayCategoryStartDraws[Index] = Metrics.DrawCount;
            ArrayCategoryStartTriangles[Index] = Metrics.PrimitiveCount;
            ArrayOpenCategory[Index] = true;
        }

        public void EndCategory(GraphicsDevice Device, Categories Category)
        {
            int Index = Convert.ToInt32(Category);
            if (!Enabled || !ArrayOpenCategory[Index])
            {
                return;
            }
            GraphicsMetrics Metrics = Device.Metrics;
            ArrayDraws[Index] += Metrics.DrawCount - ArrayCategoryStartDraws[Index];
            ArrayTriangles[Index] += Metrics.PrimitiveCount - ArrayCategoryStartTriangles[Index];
            ArrayOpenCategory[Index] = false;
        }

        // Starts counting one group. Groups do not nest; a group inside a category adds to both.
        public void BeginGroup(GraphicsDevice Device, string Label, Categories Category, string Representation, Structure House, Vector3 WorldPoint)
        {
            if (!Enabled)
            {
                return;
            }
            HasOpenGroup = true;
            OpenLabel = Label;
            OpenCategory = Category;
            OpenRepresentation = Representation;
            OpenHouse = House;
            OpenWorldPoint = WorldPoint;
            PieceLods.Clear();
            GraphicsMetrics Metrics = Device.Metrics;
            GroupStartDraws = Metrics.DrawCount;
            GroupStartTriangles = Metrics.PrimitiveCount;
        }

        // Starts a group for one building, named after it and placed at the centre of its bounds.
        public void BeginStructureGroup(GraphicsDevice Device, Structure House, Categories Category, string Representation)
        {
            if (!Enabled)
            {
                return;
            }
            BoundingBox Bounds = House.Bounds;
            BeginGroup(Device, House.DisplayName, Category, Representation, House, (Bounds.Min + Bounds.Max) * 0.5f);
        }

        // Starts a group for something drawn per chunk, named Prefix followed by the chunk's coordinates and placed at its centre.
        public void BeginChunkGroup(GraphicsDevice Device, string Prefix, MapInfo Chunk, Categories Category, string Representation)
        {
            if (!Enabled)
            {
                return;
            }
            Vector3 Center = Vector3.Zero;
            if (Chunk.MapMapContainer != null)
            {
                float SpanX = 256f;
                if (Chunk.MapMapContainer.SpanX > 1f)
                {
                    SpanX = Chunk.MapMapContainer.SpanX;
                }
                float SpanY = 256f;
                if (Chunk.MapMapContainer.SpanY > 1f)
                {
                    SpanY = Chunk.MapMapContainer.SpanY;
                }
                Center = new Vector3(Chunk.MapMapContainer.OffsetX + SpanX * 0.5f, Chunk.MapMapContainer.OffsetY + SpanY * 0.5f, 0f);
            }
            if (Chunk.Heights != null)
            {
                Center.Z = (Chunk.Heights.MinimumHeight + Chunk.Heights.MaximumHeight) * 0.5f;
            }
            BeginGroup(Device, Prefix + Chunk.ChunkX + "," + Chunk.ChunkZ, Category, Representation, null, Center);
        }

        // Ends the open group. Instances is how many objects it holds, or 0; Uncounted tells that indirect draws hid its triangles.
        public void EndGroup(GraphicsDevice Device, int Instances, bool Uncounted)
        {
            if (!Enabled || !HasOpenGroup)
            {
                return;
            }
            AddOpenGroup(Device, Instances, Uncounted, string.Empty);
        }

        // Ends a group of pieces. Its detail tells how many models drew at each detail level and how many fell back to boxes, and
        // that total is its instances.
        public void EndPieceGroup(GraphicsDevice Device)
        {
            if (!Enabled || !HasOpenGroup)
            {
                return;
            }
            AddOpenGroup(Device, PieceLods.Total, false, PieceLods.Describe());
        }

        // Keeps the open group when it drew something and closes it.
        void AddOpenGroup(GraphicsDevice Device, int Instances, bool Uncounted, string Detail)
        {
            HasOpenGroup = false;
            GraphicsMetrics Metrics = Device.Metrics;
            long Draws = Metrics.DrawCount - GroupStartDraws;
            if (Draws <= 0)
            {
                return;
            }
            RenderCostGroup Group = new RenderCostGroup(OpenLabel, OpenCategory, OpenRepresentation, OpenHouse, OpenWorldPoint);
            Group.Draws = Draws;
            Group.Triangles = Metrics.PrimitiveCount - GroupStartTriangles;
            Group.Instances = Instances;
            Group.HasUncountedTriangles = Uncounted;
            Group.Detail = Detail;
            ListGroups.Add(Group);
        }

        // The world point of a position in render space: X and Y on the ground and the height in Z.
        public static Vector3 GetWorldPoint(Vector3 RenderPosition)
        {
            Vector3 Absolute = WorldAnchor.Absolute(RenderPosition);
            return new Vector3(Absolute.X, Absolute.Z, Absolute.Y);
        }

        // Adds a group whose cost the draw code measured itself, such as triangles drawn by the GPU from a known instance count.
        public void AddGroup(RenderCostGroup Group)
        {
            if (Enabled)
            {
                ListGroups.Add(Group);
            }
        }

        public long GetDraws(Categories Category)
        {
            return ArrayShownDraws[Convert.ToInt32(Category)];
        }

        public long GetTriangles(Categories Category)
        {
            return ArrayShownTriangles[Convert.ToInt32(Category)];
        }
    }
}
