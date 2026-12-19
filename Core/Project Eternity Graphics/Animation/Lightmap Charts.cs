using System;
using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // A lightmap layout made in memory for triangles that have none. Triangles that touch and face the same way along one of the six axes
    // form a chart, which is projected flat along that axis and packed with the others in a square of texels. Every triangle keeps its
    // chart's projection, so a point's lightmap texel is a linear function of its position: a shader rebuilds it from the position and the
    // triangle's number, and the vertices stay untouched.
    // Each triangle's chart is (axis, scale, offset U, offset V): the axis numbers +X, -X, +Y, -Y, +Z, -Z from 0 to 5, and the texel is
    // (dot(Position, AxisU), dot(Position, AxisV)) * scale + offset, with AxisU and AxisV from ProjectionAxes. Texel centers sit at half texels.
    // Group finds the charts a few milliseconds at a time, so a large scene never stalls a frame; Place then packs them at a density.
    public class LightmapCharts
    {
        enum Passes { Corners, Charts, Done, }

        // Texels between charts, so filtering and dilation at a chart's edge stay inside it.
        const int Padding = 2;
        // Triangles grouped between two looks at the clock.
        const int TrianglesPerCheck = 4096;

        public readonly Vector4[] ArrayTriangleChart;
        // The side of the square, in texels, once Place has run.
        public int Resolution;

        readonly Vector3[] ArrayPosition;
        readonly int[] ArrayIndex;
        readonly int[] ArrayAxis;
        readonly int[] ArrayParent;
        readonly int[] ArrayChartOfTriangle;
        readonly Dictionary<long, int> DicTriangleByCorner;
        readonly Dictionary<int, int> DicChartByRoot;
        // Each chart's flattened bounds, in world units.
        readonly List<Vector2> ListLow;
        readonly List<Vector2> ListHigh;

        Passes Pass;
        int NextTriangle;

        public LightmapCharts(Vector3[] ArrayPosition, int[] ArrayIndex)
        {
            this.ArrayPosition = ArrayPosition;
            this.ArrayIndex = ArrayIndex;
            int TriangleCount = ArrayIndex.Length / 3;
            ArrayTriangleChart = new Vector4[TriangleCount];
            ArrayAxis = new int[TriangleCount];
            ArrayParent = new int[TriangleCount];
            ArrayChartOfTriangle = new int[TriangleCount];
            for (int T = 0; T < TriangleCount; T++)
            {
                ArrayParent[T] = T;
            }

            DicTriangleByCorner = new Dictionary<long, int>();
            DicChartByRoot = new Dictionary<int, int>();
            ListLow = new List<Vector2>();
            ListHigh = new List<Vector2>();
            Pass = Passes.Corners;
            NextTriangle = 0;
        }

        // Groups the next triangles into charts for about Milliseconds. Returns true once every triangle has its chart.
        public bool Group(double Milliseconds)
        {
            Stopwatch GroupTime = Stopwatch.StartNew();
            int TriangleCount = ArrayAxis.Length;
            if (Pass == Passes.Corners)
            {
                for (; NextTriangle < TriangleCount; NextTriangle++)
                {
                    if (NextTriangle % TrianglesPerCheck == 0 && GroupTime.Elapsed.TotalMilliseconds >= Milliseconds)
                    {
                        return false;
                    }

                    JoinCorners(NextTriangle);
                }

                DicTriangleByCorner.Clear();
                NextTriangle = 0;
                Pass = Passes.Charts;
            }

            if (Pass == Passes.Charts)
            {
                for (; NextTriangle < TriangleCount; NextTriangle++)
                {
                    if (NextTriangle % TrianglesPerCheck == 0 && GroupTime.Elapsed.TotalMilliseconds >= Milliseconds)
                    {
                        return false;
                    }

                    AddToChart(NextTriangle);
                }

                DicChartByRoot.Clear();
                Pass = Passes.Done;
            }

            return true;
        }

        // Packs the grouped charts at TexelsPerUnit and gives every triangle its chart. A second call packs them again at another density.
        public void Place(float TexelsPerUnit)
        {
            int ChartCount = ListLow.Count;
            int[] ArrayWidth = new int[ChartCount];
            int[] ArrayHeight = new int[ChartCount];
            for (int C = 0; C < ChartCount; C++)
            {
                Vector2 Size = (ListHigh[C] - ListLow[C]) * TexelsPerUnit;
                ArrayWidth[C] = Convert.ToInt32(MathF.Ceiling(Size.X)) + 1;
                ArrayHeight[C] = Convert.ToInt32(MathF.Ceiling(Size.Y)) + 1;
            }

            Point[] ArrayPlace = new Point[ChartCount];
            Resolution = Pack(ArrayWidth, ArrayHeight, ArrayPlace);
            for (int T = 0; T < ArrayTriangleChart.Length; T++)
            {
                int Chart = ArrayChartOfTriangle[T];
                Vector2 Offset = new Vector2(ArrayPlace[Chart].X + 0.5f, ArrayPlace[Chart].Y + 0.5f) - ListLow[Chart] * TexelsPerUnit;
                ArrayTriangleChart[T] = new Vector4(ArrayAxis[T], TexelsPerUnit, Offset.X, Offset.Y);
            }
        }

        // The two directions a chart facing along Axis is flattened onto.
        public static void ProjectionAxes(int Axis, out Vector3 AxisU, out Vector3 AxisV)
        {
            if (Axis < 2)
            {
                AxisU = Vector3.UnitZ;
                AxisV = Vector3.UnitY;
            }
            else if (Axis < 4)
            {
                AxisU = Vector3.UnitX;
                AxisV = Vector3.UnitZ;
            }
            else
            {
                AxisU = Vector3.UnitX;
                AxisV = Vector3.UnitY;
            }
        }

        public static Vector2 Project(Vector3 Position, int Axis)
        {
            Vector3 AxisU;
            Vector3 AxisV;
            ProjectionAxes(Axis, out AxisU, out AxisV);
            return new Vector2(Vector3.Dot(Position, AxisU), Vector3.Dot(Position, AxisV));
        }

        // The texel a point of a triangle falls on, from the triangle's chart.
        public static Vector2 TexelAt(Vector3 Position, Vector4 Chart)
        {
            return Project(Position, Convert.ToInt32(Chart.X)) * Chart.Y + new Vector2(Chart.Z, Chart.W);
        }

        static int DominantAxis(Vector3 Normal)
        {
            Vector3 Size = new Vector3(Math.Abs(Normal.X), Math.Abs(Normal.Y), Math.Abs(Normal.Z));
            float Along = Normal.Z;
            int Axis = 4;
            if (Size.X >= Size.Y && Size.X >= Size.Z)
            {
                Along = Normal.X;
                Axis = 0;
            }
            else if (Size.Y >= Size.Z)
            {
                Along = Normal.Y;
                Axis = 2;
            }

            if (Along < 0f)
            {
                Axis++;
            }

            return Axis;
        }

        // Triangles facing the same axis that share a corner position join the same chart.
        void JoinCorners(int Triangle)
        {
            Vector3 A = ArrayPosition[ArrayIndex[Triangle * 3]];
            Vector3 Normal = Vector3.Cross(ArrayPosition[ArrayIndex[Triangle * 3 + 1]] - A, ArrayPosition[ArrayIndex[Triangle * 3 + 2]] - A);
            ArrayAxis[Triangle] = DominantAxis(Normal);
            for (int V = 0; V < 3; V++)
            {
                long Key = CornerKey(ArrayPosition[ArrayIndex[Triangle * 3 + V]], ArrayAxis[Triangle]);
                int Other;
                if (DicTriangleByCorner.TryGetValue(Key, out Other))
                {
                    Join(Triangle, Other);
                }
                else
                {
                    DicTriangleByCorner.Add(Key, Triangle);
                }
            }
        }

        // Numbers the triangle's chart in the order charts first appear and widens the chart's bounds to hold the triangle.
        void AddToChart(int Triangle)
        {
            int Root = Find(Triangle);
            int Chart;
            if (!DicChartByRoot.TryGetValue(Root, out Chart))
            {
                Chart = DicChartByRoot.Count;
                DicChartByRoot.Add(Root, Chart);
                ListLow.Add(new Vector2(float.MaxValue));
                ListHigh.Add(new Vector2(float.MinValue));
            }

            ArrayChartOfTriangle[Triangle] = Chart;
            for (int V = 0; V < 3; V++)
            {
                Vector2 Flat = Project(ArrayPosition[ArrayIndex[Triangle * 3 + V]], ArrayAxis[Triangle]);
                ListLow[Chart] = Vector2.Min(ListLow[Chart], Flat);
                ListHigh[Chart] = Vector2.Max(ListHigh[Chart], Flat);
            }
        }

        // Positions are welded at a hundredth of a unit, so corners split in the file, or shared by two pieces, still join.
        static long CornerKey(Vector3 Position, int Axis)
        {
            long X = Convert.ToInt64(MathF.Round(Position.X * 100f)) & 0xFFFFF;
            long Y = Convert.ToInt64(MathF.Round(Position.Y * 100f)) & 0xFFFFF;
            long Z = Convert.ToInt64(MathF.Round(Position.Z * 100f)) & 0xFFFFF;
            return (((X * 0x100000L + Y) * 0x100000L + Z) * 8L) + Axis;
        }

        int Find(int Triangle)
        {
            while (ArrayParent[Triangle] != Triangle)
            {
                ArrayParent[Triangle] = ArrayParent[ArrayParent[Triangle]];
                Triangle = ArrayParent[Triangle];
            }

            return Triangle;
        }

        void Join(int First, int Second)
        {
            int FirstRoot = Find(First);
            int SecondRoot = Find(Second);
            if (FirstRoot != SecondRoot)
            {
                ArrayParent[SecondRoot] = FirstRoot;
            }
        }

        // Shelf packing, tallest charts first. Returns the side of the square that holds every chart and its padding.
        static int Pack(int[] ArrayWidth, int[] ArrayHeight, Point[] ArrayPlace)
        {
            int ChartCount = ArrayWidth.Length;
            long PaddedArea = 0;
            int Widest = 0;
            List<int> ListOrder = new List<int>();
            for (int C = 0; C < ChartCount; C++)
            {
                PaddedArea += Convert.ToInt64(ArrayWidth[C] + Padding) * (ArrayHeight[C] + Padding);
                Widest = Math.Max(Widest, ArrayWidth[C]);
                ListOrder.Add(C);
            }

            ListOrder.Sort(new ChartHeightOrder(ArrayHeight));
            int Width = Math.Max(Convert.ToInt32(MathF.Ceiling(MathF.Sqrt(PaddedArea) * 1.08f)), Widest + Padding * 2);
            int CursorX = Padding;
            int CursorY = Padding;
            int ShelfHeight = 0;
            foreach (int Chart in ListOrder)
            {
                if (CursorX + ArrayWidth[Chart] + Padding > Width)
                {
                    CursorX = Padding;
                    CursorY += ShelfHeight + Padding;
                    ShelfHeight = 0;
                }

                ArrayPlace[Chart] = new Point(CursorX, CursorY);
                CursorX += ArrayWidth[Chart] + Padding;
                ShelfHeight = Math.Max(ShelfHeight, ArrayHeight[Chart]);
            }

            return Math.Max(Width, CursorY + ShelfHeight + Padding);
        }

        class ChartHeightOrder : IComparer<int>
        {
            readonly int[] ArrayHeight;

            public ChartHeightOrder(int[] ArrayHeight)
            {
                this.ArrayHeight = ArrayHeight;
            }

            public int Compare(int First, int Second)
            {
                return ArrayHeight[Second].CompareTo(ArrayHeight[First]);
            }
        }
    }
}
