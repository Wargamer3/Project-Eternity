using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Gives the ground one slope on both sides of the edge of a water. The edge then goes straight between two samples of the ground instead of jumping from
    // one to the next, up close and from afar.
    internal sealed class ShoreSlope
    {
        // From the edge, in samples of the ground: how far the ground takes the slope whole, then how far it goes back to its own height.
        private const float EvenReach = 1.42f;
        private const float FarthestReach = 2.5f;
        // How far on each side of the edge the slope of the ground is read, in samples.
        private const float SlopeReach = 1.5f;
        private const float GentlestSlope = 0.02f;
        private const float SteepestSlope = 0.8f;
        // Land that climbs to this many samples over the water beside it is a cliff, and stays one.
        private const float CliffHeight = 2.2f;
        private const float RockPaint = 0.3f;
        private const int EvenColumns = 3;
        // How many times the samples are moved toward the edges, and how much of the way each time.
        private const int FitPasses = 40;
        private const float FitShare = 0.7f;
        // Between what shares of its rise over the water, or of its depth under it, each sample stays, whatever the faces around it ask for. One right on the
        // edge can still move by a share of the space between the samples.
        private const float LeastRise = 0.4f;
        private const float MostRise = 1.8f;
        private const float EdgeRise = 0.004f;

        private readonly WorldSlot Slot;
        private readonly CliffGround Ground;
        // For each chunk near an edge, how far each of its samples lies from the one that counts the most, and the height it should have.
        private readonly Dictionary<Point, float[]> DicDistanceByCell;
        private readonly Dictionary<Point, float[]> DicHeightByCell;
        // Between which heights each of them can move to fit the edges.
        private readonly Dictionary<Point, float[]> DicLowestByCell;
        private readonly Dictionary<Point, float[]> DicHighestByCell;
        private readonly List<WaterEdgeLine> ListEdge;
        // How much of the slope each column of an edge gives the ground, for each edge.
        private readonly List<float[]> ListShareByEdge;

        internal ShoreSlope(WorldSlot Slot, CliffGround Ground)
        {
            this.Slot = Slot;
            this.Ground = Ground;
            DicDistanceByCell = new Dictionary<Point, float[]>();
            DicHeightByCell = new Dictionary<Point, float[]>();
            DicLowestByCell = new Dictionary<Point, float[]>();
            DicHighestByCell = new Dictionary<Point, float[]>();
            ListEdge = new List<WaterEdgeLine>();
            ListShareByEdge = new List<float[]>();
        }

        // The heights for all the samples of the chunks the edges come near.
        internal Dictionary<Point, float[]> GetHeights()
        {
            return DicHeightByCell;
        }

        internal void Add(WaterEdgeLine Edge)
        {
            int Count = Edge.GetColumnCount();
            float[] ArraySlope = new float[Count];
            float[] ArraySteep = new float[Count];
            for (int C = 0; C < Count; C++)
            {
                ReadLand(Edge, C, out ArraySlope[C], out ArraySteep[C]);
            }

            ArraySlope = RowFilter.Blur(ArraySlope, EvenColumns, Edge.IsClosed);
            ArraySteep = RowFilter.Blur(RowFilter.Highest(ArraySteep, EvenColumns, Edge.IsClosed), EvenColumns * 0.5f, Edge.IsClosed);
            float[] ArrayShare = new float[Count];
            for (int C = 0; C < Count; C++)
            {
                ArrayShare[C] = Edge.GetShare(C) * (1f - ArraySteep[C]);
            }

            ListEdge.Add(Edge);
            ListShareByEdge.Add(ArrayShare);
            int Last = Count - 1;
            if (Edge.IsClosed)
            {
                Last = Count;
            }

            for (int C = 0; C < Last; C++)
            {
                int Next = (C + 1) % Count;
                Vector2 Slopes = new Vector2(ArraySlope[C], ArraySlope[Next]);
                Vector2 Shares = new Vector2(ArrayShare[C], ArrayShare[Next]);
                AddStep(Edge, C, Slopes, Shares);
            }
        }

        // The slope of the ground across the edge, and 1 in Steep where the land beside it must stay as it is.
        private void ReadLand(WaterEdgeLine Edge, int Column, out float Slope, out float Steep)
        {
            Vector2 Place = Edge.GetPlace(Column);
            Vector2 Outward = Edge.GetOutward(Column);
            float Spacing = Ground.GetSpacing(Place.X, Place.Y);
            Vector2 Bed = Place - Outward * Spacing * SlopeReach;
            Vector2 Land = Place + Outward * Spacing * SlopeReach;
            float LandHeight = Ground.GetHeight(Land.X, Land.Y);
            float AcrossSlope = (LandHeight - Ground.GetHeight(Bed.X, Bed.Y)) / (Spacing * SlopeReach * 2f);
            float LandSlope = (LandHeight - Edge.GetLevel(Column)) / (Spacing * SlopeReach);
            // A deep bed beside a gentle bank would raise the bank. The bed takes the slope of the bank instead.
            Slope = Math.Clamp(Math.Min(AcrossSlope, LandSlope), GentlestSlope, SteepestSlope);
            Steep = 0f;
            bool IsNarrow = Edge.WaterWidth < Spacing * SlopeReach * 2f;
            bool IsCliff = LandHeight - Edge.GetLevel(Column) > Spacing * CliffHeight || Ground.GetRock(Land.X, Land.Y) > RockPaint;
            // A river goes on under the sea past the coast, without banks.
            bool IsSea = LandHeight < Ocean.Level && Edge.GetLevel(Column) >= Ocean.Level;
            if (IsNarrow || IsCliff || IsSea)
            {
                Steep = 1f;
            }
        }

        // The samples beside the edge between a column and the next one. Slopes and Shares hold a value for each of the two.
        private void AddStep(WaterEdgeLine Edge, int Column, Vector2 Slopes, Vector2 Shares)
        {
            Vector2 Start = Edge.GetPlace(Column);
            Vector2 End = Edge.GetPlace(Column + 1);
            float Reach = Math.Max(Ground.GetSpacing(Start.X, Start.Y), Ground.GetSpacing(End.X, End.Y)) * FarthestReach;
            Vector2 Low = Vector2.Min(Start, End) - new Vector2(Reach);
            Vector2 High = Vector2.Max(Start, End) + new Vector2(Reach);
            for (int CellZ = GetCell(Low.Y); CellZ <= GetCell(High.Y); CellZ++)
            {
                for (int CellX = GetCell(Low.X); CellX <= GetCell(High.X); CellX++)
                {
                    Point Cell = new Point(CellX, CellZ);
                    if (!HoldCell(Cell))
                    {
                        continue;
                    }

                    HeightField Field = WorldStream.ChunkAt(CellX, CellZ, true).Heights;
                    Vector2 Corner = new Vector2(CellX, CellZ) * Slot.ChunkSize;
                    Vector2 Middle = (Low + High) * 0.5f - Corner;
                    Field.Window(Middle.X, Middle.Y, Math.Max(High.X - Low.X, High.Y - Low.Y) * 0.5f, out int MinX, out int MaxX, out int MinZ, out int MaxZ);
                    for (int Z = MinZ; Z <= MaxZ; Z++)
                    {
                        for (int X = MinX; X <= MaxX; X++)
                        {
                            Vector2 Place = Corner + new Vector2(X, Z) * Field.Spacing;
                            AddSample(Edge, Column, Slopes, Shares, Place, Cell, Field, Field.Index(X, Z));
                        }
                    }
                }
            }
        }

        private int GetCell(float Place)
        {
            return Convert.ToInt32(MathF.Floor(Place / Slot.ChunkSize));
        }

        private bool HoldCell(Point Cell)
        {
            if (DicHeightByCell.ContainsKey(Cell))
            {
                return true;
            }

            if (!Slot.Holds(Cell.X, Cell.Y))
            {
                return false;
            }

            MapInfo Chunk = WorldStream.ChunkAt(Cell.X, Cell.Y, true);
            if (Chunk.Heights == null || Chunk.Kind != GroundKind.Heightmap)
            {
                return false;
            }

            float[] ArrayDistance = new float[Chunk.Heights.Heights.Length];
            Array.Fill(ArrayDistance, float.MaxValue);
            float[] ArrayHeight = new float[ArrayDistance.Length];
            Array.Copy(Chunk.Heights.Heights, ArrayHeight, ArrayHeight.Length);
            DicDistanceByCell.Add(Cell, ArrayDistance);
            DicHeightByCell.Add(Cell, ArrayHeight);
            float[] ArrayLowest = new float[ArrayDistance.Length];
            Array.Fill(ArrayLowest, float.MinValue);
            DicLowestByCell.Add(Cell, ArrayLowest);
            float[] ArrayHighest = new float[ArrayDistance.Length];
            Array.Fill(ArrayHighest, float.MaxValue);
            DicHighestByCell.Add(Cell, ArrayHighest);
            return true;
        }

        private void AddSample(WaterEdgeLine Edge, int Column, Vector2 Slopes, Vector2 Shares, Vector2 Place, Point Cell, HeightField Field, int Sample)
        {
            Vector2 Start = Edge.GetPlace(Column);
            Vector2 Step = Edge.GetPlace(Column + 1) - Start;
            float Along = Math.Clamp(Vector2.Dot(Place - Start, Step) / Math.Max(Step.LengthSquared(), 0.001f), 0f, 1f);
            Vector2 Away = Place - Start - Step * Along;
            float Distance = Away.Length() / Field.Spacing;
            float EdgeShare = MathHelper.Lerp(Shares.X, Shares.Y, Along);
            // An edge that gives way to another one, as the side of a river does to a lake, counts as farther than it is.
            float WeighedDistance = Distance + (1f - EdgeShare) * EvenReach;
            float[] ArrayDistance = DicDistanceByCell[Cell];
            if (EdgeShare <= 0f || Distance > FarthestReach || WeighedDistance >= ArrayDistance[Sample])
            {
                return;
            }

            ArrayDistance[Sample] = WeighedDistance;
            float Rise = Distance * Field.Spacing * MathHelper.Lerp(Slopes.X, Slopes.Y, Along);
            if (Vector2.Dot(Away, Vector2.Lerp(Edge.GetOutward(Column), Edge.GetOutward(Column + 1), Along)) < 0f)
            {
                Rise = -Rise;
            }

            float Level = MathHelper.Lerp(Edge.GetLevel(Column), Edge.GetLevel(Column + 1), Along);
            float Share = EdgeShare * (1f - Math.Clamp((Distance - EvenReach) / (FarthestReach - EvenReach), 0f, 1f));
            float Height = MathHelper.Lerp(Field.Heights[Sample], Level + Rise, Share);
            DicHeightByCell[Cell][Sample] = Height;
            float NearLimit = Level + Rise * LeastRise;
            float FarLimit = Level + Rise * MostRise;
            float Slack = Field.Spacing * EdgeRise;
            if (Rise < 0f)
            {
                DicLowestByCell[Cell][Sample] = Math.Min(Height, FarLimit - Slack);
                DicHighestByCell[Cell][Sample] = Math.Max(Height, NearLimit);
            }
            else
            {
                DicLowestByCell[Cell][Sample] = Math.Min(Height, NearLimit);
                DicHighestByCell[Cell][Sample] = Math.Max(Height, FarLimit + Slack);
            }
        }

        // The faces between the samples cut across a round edge, and the ground would meet the water beside it. Moves the samples a little more, once all the
        // edges are added, until the ground is at the level of the water right on them.
        internal void FitEdges()
        {
            for (int P = 0; P < FitPasses; P++)
            {
                for (int E = 0; E < ListEdge.Count; E++)
                {
                    for (int C = 0; C < ListEdge[E].GetColumnCount(); C++)
                    {
                        FitPlace(ListEdge[E].GetPlace(C), ListEdge[E].GetLevel(C), ListShareByEdge[E][C] * FitShare);
                    }
                }
            }
        }

        // Shares what the ground is missing at a place between the three corners of its face.
        private void FitPlace(Vector2 Place, float Level, float Share)
        {
            Point Cell = new Point(GetCell(Place.X), GetCell(Place.Y));
            if (Share <= 0f || !HoldCell(Cell))
            {
                return;
            }

            HeightField Field = WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights;
            Vector2 Local = (Place - new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize) / Field.Spacing;
            int Column = Math.Clamp(Convert.ToInt32(MathF.Floor(Local.X)), 0, Field.SamplesX - 2);
            int Row = Math.Clamp(Convert.ToInt32(MathF.Floor(Local.Y)), 0, Field.SamplesZ - 2);
            float Across = Local.X - Column;
            float Down = Local.Y - Row;
            Point Corner = new Point(Column, Row);
            float CornerWeight = 1f - Across - Down;
            float RightWeight = Across;
            float DownWeight = Down;
            if (CornerWeight < 0f)
            {
                Corner = new Point(Column + 1, Row + 1);
                CornerWeight = -CornerWeight;
                RightWeight = 1f - Down;
                DownWeight = 1f - Across;
            }

            Point Right = new Point(Column + 1, Row);
            Point Under = new Point(Column, Row + 1);
            float[] ArrayHeight = DicHeightByCell[Cell];
            float Height = ArrayHeight[Field.Index(Corner.X, Corner.Y)] * CornerWeight + ArrayHeight[Field.Index(Right.X, Right.Y)] * RightWeight
                + ArrayHeight[Field.Index(Under.X, Under.Y)] * DownWeight;
            float Missing = (Level - Height) * Share / (CornerWeight * CornerWeight + RightWeight * RightWeight + DownWeight * DownWeight);
            RaiseSample(Cell, Field, Corner, Missing * CornerWeight);
            RaiseSample(Cell, Field, Right, Missing * RightWeight);
            RaiseSample(Cell, Field, Under, Missing * DownWeight);
        }

        // Raises a sample of a chunk, and the same one in the chunks beside it when it lies on their border.
        private void RaiseSample(Point Cell, HeightField Field, Point Sample, float Rise)
        {
            MoveSample(Cell, Field.Index(Sample.X, Sample.Y), Rise);
            int StepX = GetBorderStep(Sample.X, Field.SamplesX);
            int StepZ = GetBorderStep(Sample.Y, Field.SamplesZ);
            Vector2 Place = new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize + new Vector2(Sample.X, Sample.Y) * Field.Spacing;
            if (StepX != 0)
            {
                RaiseTwin(new Point(Cell.X + StepX, Cell.Y), Place, Rise);
            }

            if (StepZ != 0)
            {
                RaiseTwin(new Point(Cell.X, Cell.Y + StepZ), Place, Rise);
            }

            if (StepX != 0 && StepZ != 0)
            {
                RaiseTwin(new Point(Cell.X + StepX, Cell.Y + StepZ), Place, Rise);
            }
        }

        private void MoveSample(Point Cell, int Sample, float Rise)
        {
            float Height = DicHeightByCell[Cell][Sample] + Rise;
            DicHeightByCell[Cell][Sample] = Math.Clamp(Height, DicLowestByCell[Cell][Sample], DicHighestByCell[Cell][Sample]);
        }

        // Which way the chunk that has the same sample lies, or 0 away from the borders.
        private static int GetBorderStep(int Sample, int Samples)
        {
            if (Sample == 0)
            {
                return -1;
            }

            if (Sample == Samples - 1)
            {
                return 1;
            }

            return 0;
        }

        private void RaiseTwin(Point Cell, Vector2 Place, float Rise)
        {
            if (!HoldCell(Cell))
            {
                return;
            }

            // A coarser chunk doesn't have all the samples of a finer one.
            HeightField Field = WorldStream.ChunkAt(Cell.X, Cell.Y, true).Heights;
            Vector2 Local = (Place - new Vector2(Cell.X, Cell.Y) * Slot.ChunkSize) / Field.Spacing;
            Point Sample = new Point(Convert.ToInt32(Local.X), Convert.ToInt32(Local.Y));
            if (Vector2.Distance(Local, new Vector2(Sample.X, Sample.Y)) < 0.01f)
            {
                MoveSample(Cell, Field.Index(Sample.X, Sample.Y), Rise);
            }
        }
    }
}
