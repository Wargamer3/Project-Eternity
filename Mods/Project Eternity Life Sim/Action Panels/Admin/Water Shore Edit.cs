using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Slopes the ground along the edge of a river or a lake that was just added, so the edge is a smooth line. The ground under something built stays as it is.
    internal sealed class WaterShoreEdit : WorldEdit
    {
        // How little a height can change to be worth it, in units.
        private const float SmallestChange = 0.05f;

        private readonly WorldSlot Slot;
        // The heights to put back at the next switch, for each chunk.
        private readonly Dictionary<Point, TerrainSampleEdit> DicSamplesByCell;

        private WaterShoreEdit(WorldSlot Slot)
            : base("Water shore")
        {
            this.Slot = Slot;
            DicSamplesByCell = new Dictionary<Point, TerrainSampleEdit>();
        }

        // The edit already applied for a water in the frame of the world, once its bed is dug and its chunks hold it. Empty when its edge has nothing to change.
        internal static List<WorldEdit> Follow(WorldSlot Slot, WaterVolume Water)
        {
            List<WorldEdit> ListEdit = new List<WorldEdit>();
            WaterShoreEdit Shore = new WaterShoreEdit(Slot);
            if (Shore.Slope(Water))
            {
                ListEdit.Add(Shore);
            }

            return ListEdit;
        }

        private bool Slope(WaterVolume Water)
        {
            HashSet<Point> SetCell = new HashSet<Point>(WaterEdit.Chunks(Slot, Water).Keys);
            List<Lake> ListLake = new List<Lake>();
            if (Water.Course != null)
            {
                foreach (Lake NearLake in Lake.GetLakes(Slot, new List<Point>(SetCell)))
                {
                    if (NearLake.IsJoinedBy(Water))
                    {
                        ListLake.Add(NearLake);
                    }
                }
            }
            else if (Water.Kind == WaterKind.Basin)
            {
                ListLake.Add(new Lake(Slot, Water));
            }

            foreach (Lake SlopedLake in ListLake)
            {
                SetCell.UnionWith(SlopedLake.SetCell);
            }

            CliffGround Ground = new CliffGround(Slot, SetCell);
            List<WaterEdgeLine> ListEdge = new List<WaterEdgeLine>();
            if (Water.Course != null)
            {
                ListEdge.AddRange(RiverEdges.GetEdges(Water, Vector2.Zero, Ground, ListLake));
            }

            foreach (Lake SlopedLake in ListLake)
            {
                if (!SlopedLake.IsInPit())
                {
                    ListEdge.AddRange(new LakeShoreTracer(Ground, SlopedLake).GetEdges());
                }
            }

            if (ListEdge.Count == 0)
            {
                return false;
            }

            ShoreSlope Slopes = new ShoreSlope(Slot, Ground);
            foreach (WaterEdgeLine Edge in ListEdge)
            {
                Slopes.Add(Edge);
            }

            Slopes.FitEdges();
            foreach (KeyValuePair<Point, float[]> HeightsEntry in Slopes.GetHeights())
            {
                SetHeights(HeightsEntry.Key, HeightsEntry.Value);
            }

            RefreshChunks();
            return DicSamplesByCell.Count > 0;
        }

        private void SetHeights(Point Cell, float[] ArrayHeight)
        {
            MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
            HeightField Field = Chunk.Heights;
            TerrainSampleEdit Samples = new TerrainSampleEdit();
            bool Changed = false;
            for (int Z = 0; Z < Field.SamplesZ; Z++)
            {
                for (int X = 0; X < Field.SamplesX; X++)
                {
                    int Sample = Field.Index(X, Z);
                    float LocalX = X * Field.Spacing;
                    float LocalZ = Z * Field.Spacing;
                    if (MathF.Abs(ArrayHeight[Sample] - Field.Heights[Sample]) < SmallestChange || StructureWorld.CoversGround(Chunk, LocalX, LocalZ, Field.Spacing))
                    {
                        continue;
                    }

                    Samples.Capture(Field, LocalX, LocalZ, 0f);
                    Field.Heights[Sample] = ArrayHeight[Sample];
                    Changed = true;
                }
            }

            if (Changed)
            {
                DicSamplesByCell.Add(Cell, Samples);
            }
        }

        internal override bool Switch()
        {
            if (Slot != WorldStream.Slot)
            {
                return false;
            }

            foreach (Point Cell in DicSamplesByCell.Keys)
            {
                if (WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights == null)
                {
                    return false;
                }
            }

            foreach (KeyValuePair<Point, TerrainSampleEdit> SamplesEntry in DicSamplesByCell)
            {
                SamplesEntry.Value.Switch(WorldStream.ChunkAt(SamplesEntry.Key.X, SamplesEntry.Key.Y, true).Heights);
            }

            RefreshChunks();
            return true;
        }

        private void RefreshChunks()
        {
            foreach (Point Cell in DicSamplesByCell.Keys)
            {
                RegionTerrainEdit.Refresh(WorldStream.ChunkAt(Cell.X, Cell.Y, true));
            }

            foreach (Point Cell in DicSamplesByCell.Keys)
            {
                WorldStream.WeldGround(WorldStream.ChunkAt(Cell.X, Cell.Y, true));
            }
        }
    }
}
