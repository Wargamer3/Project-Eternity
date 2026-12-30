using System;
using System.Collections.Generic;
using System.Numerics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The panes of one window: the vertices of a glass surface that are joined by its triangles, or close to each other.
    public sealed class WindowPaneGroup
    {
        public int Number;
        private readonly List<int> ListVertex;
        private Vector3 Low;
        private Vector3 High;

        private WindowPaneGroup()
        {
            ListVertex = new List<int>();
            Low = new Vector3(float.MaxValue);
            High = new Vector3(float.MinValue);
        }

        public Vector3 GetCenter()
        {
            return (Low + High) * 0.5f;
        }

        public static List<WindowPaneGroup> Read(MeshPrimitive Glass, Matrix4x4 Placement, float SameWindowGap)
        {
            IList<Vector3> ListPosition = Glass.GetVertexAccessor("POSITION").AsVector3Array();
            int[] ArrayLeader = new int[ListPosition.Count];
            Dictionary<Vector3, int> DicVertexByPosition = new Dictionary<Vector3, int>();
            for (int V = 0; V < ArrayLeader.Length; V++)
            {
                ArrayLeader[V] = V;
                if (DicVertexByPosition.TryGetValue(ListPosition[V], out int Twin))
                {
                    ArrayLeader[V] = Twin;
                }
                else
                {
                    DicVertexByPosition.Add(ListPosition[V], V);
                }
            }

            foreach ((int A, int B, int C) Triangle in Glass.GetTriangleIndices())
            {
                int Leader = GetLeader(ArrayLeader, Triangle.A);
                ArrayLeader[GetLeader(ArrayLeader, Triangle.B)] = Leader;
                ArrayLeader[GetLeader(ArrayLeader, Triangle.C)] = Leader;
            }

            List<WindowPaneGroup> ListPane = new List<WindowPaneGroup>();
            Dictionary<int, WindowPaneGroup> DicPaneByLeader = new Dictionary<int, WindowPaneGroup>();
            for (int V = 0; V < ArrayLeader.Length; V++)
            {
                int Leader = GetLeader(ArrayLeader, V);
                if (!DicPaneByLeader.TryGetValue(Leader, out WindowPaneGroup Pane))
                {
                    Pane = new WindowPaneGroup();
                    DicPaneByLeader.Add(Leader, Pane);
                    ListPane.Add(Pane);
                }

                Vector3 Place = Vector3.Transform(ListPosition[V], Placement);
                Pane.ListVertex.Add(V);
                Pane.Low = Vector3.Min(Pane.Low, Place);
                Pane.High = Vector3.Max(Pane.High, Place);
            }

            JoinPanes(ListPane, SameWindowGap);
            return ListPane;
        }

        private static int GetLeader(int[] ArrayLeader, int Vertex)
        {
            int Leader = Vertex;
            while (ArrayLeader[Leader] != Leader)
            {
                Leader = ArrayLeader[Leader];
            }

            ArrayLeader[Vertex] = Leader;
            return Leader;
        }

        // Only thin wood stands between the panes of a window.
        private static void JoinPanes(List<WindowPaneGroup> ListPane, float SameWindowGap)
        {
            // A window that grew can reach the panes already passed.
            bool HasJoined = true;
            while (HasJoined)
            {
                HasJoined = false;
                for (int P = 0; P < ListPane.Count; P++)
                {
                    for (int N = ListPane.Count - 1; N > P; N--)
                    {
                        if (ListPane[P].IsBeside(ListPane[N], SameWindowGap))
                        {
                            ListPane[P].Join(ListPane[N]);
                            ListPane.RemoveAt(N);
                            HasJoined = true;
                        }
                    }
                }
            }
        }

        private void Join(WindowPaneGroup Other)
        {
            ListVertex.AddRange(Other.ListVertex);
            Low = Vector3.Min(Low, Other.Low);
            High = Vector3.Max(High, Other.High);
        }

        private bool IsBeside(WindowPaneGroup Other, float SameWindowGap)
        {
            Vector3 Gap = Vector3.Max(Low - Other.High, Other.Low - High);
            return Math.Max(Gap.X, Math.Max(Gap.Y, Gap.Z)) < SameWindowGap;
        }

        // Writes the numbers of the windows of a glass surface in the alpha of its vertex colors, which keep their tint.
        public static void WriteNumbers(MeshPrimitive Glass, List<WindowPaneGroup> ListWindow)
        {
            Vector4[] ArrayColor = new Vector4[Glass.GetVertexAccessor("POSITION").Count];
            Array.Fill(ArrayColor, Vector4.One);
            Accessor OldColors = Glass.GetVertexAccessor("COLOR_0");
            if (OldColors != null)
            {
                OldColors.AsColorArray().CopyTo(ArrayColor, 0);
            }

            foreach (WindowPaneGroup Window in ListWindow)
            {
                foreach (int Vertex in Window.ListVertex)
                {
                    ArrayColor[Vertex].W = Window.Number / 255f;
                }
            }

            byte[] ArrayByte = new byte[ArrayColor.Length * 16];
            System.Runtime.InteropServices.MemoryMarshal.AsBytes(ArrayColor.AsSpan()).CopyTo(ArrayByte);
            ModelRoot Root = Glass.LogicalParent.LogicalParent;
            Accessor NewColors = Root.CreateAccessor();
            NewColors.SetVertexData(Root.UseBufferView(new ArraySegment<byte>(ArrayByte), 0, BufferMode.ARRAY_BUFFER), 0, ArrayColor.Length, DimensionType.VEC4, EncodingType.FLOAT, false);
            Glass.SetVertexAccessor("COLOR_0", NewColors);
        }
    }
}
