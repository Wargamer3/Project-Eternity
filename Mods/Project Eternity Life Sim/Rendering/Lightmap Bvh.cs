using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A node of LightmapBvh, as LightmapTrace.hlsl reads it. A leaf has a Count of triangles from First.
    // An inner node has a Count of 0, and its children at First and First + 1.
    [StructLayout(LayoutKind.Sequential)]
    public struct LightmapBvhNode
    {
        public Vector3 Min;
        public int First;
        public Vector3 Max;
        public int Count;
    }

    // A triangle of LightmapBvh, as LightmapTrace.hlsl reads it: its first corner and the edges to the two others,
    // and its lightmap chart, so a ray that hits it finds the albedo of the texel it hit. OffsetV holds the chart's last value in x
    // and, in y, the share of rays the triangle stops: 1 for a solid surface, less for a leaf card that lets the light through its gaps.
    // OffsetV.z is 1 for a fixture's triangle, which lets the rays toward the lamps through, and 0 for the others.
    [StructLayout(LayoutKind.Sequential)]
    public struct LightmapBvhTriangle
    {
        public Vector4 CornerAndAxis;
        public Vector4 EdgeBAndScale;
        public Vector4 EdgeCAndOffsetU;
        public Vector4 OffsetV;
    }

    // A node of LightmapBvh still to split: it gets the triangles of the build order from First to Last, excluded.
    public struct LightmapBvhSpan
    {
        public int Node;
        public int First;
        public int Last;
    }

    // The bounding volume hierarchy the lightmap path tracer walks on the GPU. It is built once per bake on the CPU, as the preparation
    // of the GPU work: binned surface area splits, a few triangles per leaf. Build splits nodes for a given time and is called again until
    // the hierarchy is done, so a large bake never stalls a frame.
    public class LightmapBvh
    {
        const int BinCount = 12;
        const int LeafSize = 4;
        const float TraversalCost = 1f;
        const float IntersectionCost = 1f;

        public readonly List<LightmapBvhNode> ListNode;
        public readonly List<LightmapBvhTriangle> ListTriangle;

        readonly Vector3[] ArrayCenter;
        readonly Vector3[] ArrayLow;
        readonly Vector3[] ArrayHigh;
        readonly int[] ArrayOrder;
        readonly Vector3[] ArrayBinLow;
        readonly Vector3[] ArrayBinHigh;
        readonly int[] ArrayBinCount;
        readonly float[] ArrayLeftArea;
        readonly int[] ArrayLeftCount;
        readonly List<LightmapBvhSpan> ListPendingSpan;
        readonly List<Vector3> ListCorner;
        readonly List<Vector4> ListChart;
        readonly List<float> ListCover;
        readonly List<bool> ListFixture;
        int NextTriangle;

        // ListCorner holds three corners per triangle. ListChart holds each triangle's chart, in atlas texels, and ListCover the share
        // of rays it stops, and ListFixture whether it belongs to a candle or a lamp. The lists are read until Build is done.
        public LightmapBvh(List<Vector3> ListCorner, List<Vector4> ListChart, List<float> ListCover, List<bool> ListFixture)
        {
            this.ListCorner = ListCorner;
            this.ListChart = ListChart;
            this.ListCover = ListCover;
            this.ListFixture = ListFixture;
            int TriangleCount = ListChart.Count;
            ListNode = new List<LightmapBvhNode>();
            ListTriangle = new List<LightmapBvhTriangle>();
            ListPendingSpan = new List<LightmapBvhSpan>();
            ArrayLeftArea = new float[BinCount - 1];
            ArrayLeftCount = new int[BinCount - 1];
            ArrayCenter = new Vector3[TriangleCount];
            ArrayLow = new Vector3[TriangleCount];
            ArrayHigh = new Vector3[TriangleCount];
            ArrayOrder = new int[TriangleCount];
            ArrayBinLow = new Vector3[BinCount];
            ArrayBinHigh = new Vector3[BinCount];
            ArrayBinCount = new int[BinCount];
            for (int T = 0; T < TriangleCount; T++)
            {
                Vector3 A = ListCorner[T * 3];
                Vector3 B = ListCorner[T * 3 + 1];
                Vector3 C = ListCorner[T * 3 + 2];
                ArrayLow[T] = Vector3.Min(A, Vector3.Min(B, C));
                ArrayHigh[T] = Vector3.Max(A, Vector3.Max(B, C));
                ArrayCenter[T] = (ArrayLow[T] + ArrayHigh[T]) * 0.5f;
                ArrayOrder[T] = T;
            }

            ListNode.Add(new LightmapBvhNode());
            NextTriangle = 0;
            if (TriangleCount > 0)
            {
                AddPendingSpan(0, 0, TriangleCount);
            }
        }

        // Splits nodes, then lays out the triangles in leaf order, for about Milliseconds. True once the hierarchy is done.
        public bool Build(double Milliseconds)
        {
            Stopwatch BuildTime = Stopwatch.StartNew();
            while (ListPendingSpan.Count > 0)
            {
                if (BuildTime.Elapsed.TotalMilliseconds >= Milliseconds)
                {
                    return false;
                }

                LightmapBvhSpan Span = ListPendingSpan[ListPendingSpan.Count - 1];
                ListPendingSpan.RemoveAt(ListPendingSpan.Count - 1);
                Split(Span.Node, Span.First, Span.Last);
            }

            while (NextTriangle < ArrayOrder.Length)
            {
                if ((NextTriangle & 4095) == 0 && BuildTime.Elapsed.TotalMilliseconds >= Milliseconds)
                {
                    return false;
                }

                int Triangle = ArrayOrder[NextTriangle];
                Vector3 A = ListCorner[Triangle * 3];
                Vector4 Chart = ListChart[Triangle];
                LightmapBvhTriangle Placed = new LightmapBvhTriangle();
                Placed.CornerAndAxis = new Vector4(A, Chart.X);
                Placed.EdgeBAndScale = new Vector4(ListCorner[Triangle * 3 + 1] - A, Chart.Y);
                Placed.EdgeCAndOffsetU = new Vector4(ListCorner[Triangle * 3 + 2] - A, Chart.Z);
                Placed.OffsetV = new Vector4(Chart.W, ListCover[Triangle], Convert.ToSingle(ListFixture[Triangle]), 0f);
                ListTriangle.Add(Placed);
                NextTriangle++;
            }

            return true;
        }

        void AddPendingSpan(int NodeIndex, int First, int Last)
        {
            LightmapBvhSpan Span = new LightmapBvhSpan();
            Span.Node = NodeIndex;
            Span.First = First;
            Span.Last = Last;
            ListPendingSpan.Add(Span);
        }

        // Fills the node at NodeIndex with the triangles of ArrayOrder from First to Last, excluded, and leaves its children to split.
        void Split(int NodeIndex, int First, int Last)
        {
            Vector3 Low = new Vector3(float.MaxValue);
            Vector3 High = new Vector3(float.MinValue);
            Vector3 CenterLow = new Vector3(float.MaxValue);
            Vector3 CenterHigh = new Vector3(float.MinValue);
            for (int O = First; O < Last; O++)
            {
                int Triangle = ArrayOrder[O];
                Low = Vector3.Min(Low, ArrayLow[Triangle]);
                High = Vector3.Max(High, ArrayHigh[Triangle]);
                CenterLow = Vector3.Min(CenterLow, ArrayCenter[Triangle]);
                CenterHigh = Vector3.Max(CenterHigh, ArrayCenter[Triangle]);
            }

            LightmapBvhNode Node = new LightmapBvhNode();
            Node.Min = Low;
            Node.Max = High;
            Node.First = First;
            Node.Count = Last - First;
            int Count = Last - First;
            Vector3 Spread = CenterHigh - CenterLow;
            int Axis = 0;
            if (Spread.Y > Spread.X && Spread.Y >= Spread.Z)
            {
                Axis = 1;
            }
            else if (Spread.Z > Spread.X && Spread.Z > Spread.Y)
            {
                Axis = 2;
            }

            float AxisSpread = Component(Spread, Axis);
            if (Count <= LeafSize || AxisSpread <= 0f)
            {
                ListNode[NodeIndex] = Node;
                return;
            }

            for (int B = 0; B < BinCount; B++)
            {
                ArrayBinLow[B] = new Vector3(float.MaxValue);
                ArrayBinHigh[B] = new Vector3(float.MinValue);
                ArrayBinCount[B] = 0;
            }

            float AxisLow = Component(CenterLow, Axis);
            float BinScale = BinCount / AxisSpread * 0.9999f;
            for (int O = First; O < Last; O++)
            {
                int Triangle = ArrayOrder[O];
                int Bin = Math.Min(BinCount - 1, Convert.ToInt32(MathF.Floor((Component(ArrayCenter[Triangle], Axis) - AxisLow) * BinScale)));
                ArrayBinLow[Bin] = Vector3.Min(ArrayBinLow[Bin], ArrayLow[Triangle]);
                ArrayBinHigh[Bin] = Vector3.Max(ArrayBinHigh[Bin], ArrayHigh[Triangle]);
                ArrayBinCount[Bin]++;
            }

            Vector3 SweepLow = new Vector3(float.MaxValue);
            Vector3 SweepHigh = new Vector3(float.MinValue);
            int SweepCount = 0;
            for (int B = 0; B < BinCount - 1; B++)
            {
                SweepCount += ArrayBinCount[B];
                if (ArrayBinCount[B] > 0)
                {
                    SweepLow = Vector3.Min(SweepLow, ArrayBinLow[B]);
                    SweepHigh = Vector3.Max(SweepHigh, ArrayBinHigh[B]);
                }

                ArrayLeftCount[B] = SweepCount;
                ArrayLeftArea[B] = HalfArea(SweepLow, SweepHigh, SweepCount);
            }

            float BestCost = float.MaxValue;
            int BestSplit = -1;
            SweepLow = new Vector3(float.MaxValue);
            SweepHigh = new Vector3(float.MinValue);
            SweepCount = 0;
            for (int B = BinCount - 1; B > 0; B--)
            {
                SweepCount += ArrayBinCount[B];
                if (ArrayBinCount[B] > 0)
                {
                    SweepLow = Vector3.Min(SweepLow, ArrayBinLow[B]);
                    SweepHigh = Vector3.Max(SweepHigh, ArrayBinHigh[B]);
                }

                if (SweepCount == 0 || ArrayLeftCount[B - 1] == 0)
                {
                    continue;
                }

                float Cost = ArrayLeftArea[B - 1] * ArrayLeftCount[B - 1] + HalfArea(SweepLow, SweepHigh, SweepCount) * SweepCount;
                if (Cost < BestCost)
                {
                    BestCost = Cost;
                    BestSplit = B;
                }
            }

            float LeafCost = HalfArea(Low, High, Count) * Count * IntersectionCost;
            float SplitCost = HalfArea(Low, High, Count) * TraversalCost + BestCost * IntersectionCost;
            if (BestSplit < 0 || (SplitCost >= LeafCost && Count <= LeafSize * 4))
            {
                ListNode[NodeIndex] = Node;
                return;
            }

            // Triangles in bins below BestSplit go first.
            int Middle = First;
            for (int O = First; O < Last; O++)
            {
                int Triangle = ArrayOrder[O];
                int Bin = Math.Min(BinCount - 1, Convert.ToInt32(MathF.Floor((Component(ArrayCenter[Triangle], Axis) - AxisLow) * BinScale)));
                if (Bin < BestSplit)
                {
                    ArrayOrder[O] = ArrayOrder[Middle];
                    ArrayOrder[Middle] = Triangle;
                    Middle++;
                }
            }

            if (Middle == First || Middle == Last)
            {
                ListNode[NodeIndex] = Node;
                return;
            }

            int LeftIndex = ListNode.Count;
            ListNode.Add(new LightmapBvhNode());
            ListNode.Add(new LightmapBvhNode());
            Node.First = LeftIndex;
            Node.Count = 0;
            ListNode[NodeIndex] = Node;
            AddPendingSpan(LeftIndex, First, Middle);
            AddPendingSpan(LeftIndex + 1, Middle, Last);
        }

        static float HalfArea(Vector3 Low, Vector3 High, int Count)
        {
            if (Count == 0)
            {
                return 0f;
            }

            Vector3 Size = High - Low;
            return Size.X * Size.Y + Size.Y * Size.Z + Size.Z * Size.X;
        }

        static float Component(Vector3 Value, int Axis)
        {
            if (Axis == 0)
            {
                return Value.X;
            }

            if (Axis == 1)
            {
                return Value.Y;
            }

            return Value.Z;
        }
    }
}
