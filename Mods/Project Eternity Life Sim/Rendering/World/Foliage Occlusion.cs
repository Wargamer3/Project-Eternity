using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Loading-time, alpha-aware visibility bake. Both sides of a leaf see the
    // same environment, so use a sphere rather than a surface-normal hemisphere.
    public sealed class FoliageOcclusion
    {
        sealed class Branch
        {
            public Vector3 Minimum;
            public Vector3 Maximum;
            public int Start;
            public int Count;
            public Branch Left;
            public Branch Right;
        }

        readonly Vector3[] ArrayPositions;
        readonly Vector2[] ArrayUv;
        readonly int[] ArrayIndices;
        readonly int[] ArrayTriangles;
        readonly Color[] ArrayPixels;
        readonly int Width;
        readonly int Height;
        readonly Branch Root;
        readonly float Bias;

        public FoliageOcclusion(Vector3[] ArrayPositions, Vector2[] ArrayUv, int[] ArrayIndices, Color[] ArrayPixels, int Width, int Height)
        {
            this.ArrayPositions = ArrayPositions;
            this.ArrayUv = ArrayUv;
            this.ArrayIndices = ArrayIndices;
            this.ArrayPixels = ArrayPixels;
            this.Width = Width;
            this.Height = Height;
            ArrayTriangles = new int[ArrayIndices.Length / 3];
            for (int T = 0; T < ArrayTriangles.Length; T++)
            {
                ArrayTriangles[T] = T;
            }
            Root = BuildBranch(0, ArrayTriangles.Length);
            Bias = Math.Max(0.00001f, (Root.Maximum - Root.Minimum).Length() * 0.0002f);
        }

        Branch BuildBranch(int Start, int Count)
        {
            Branch Node = new Branch();
            Node.Start = Start;
            Node.Count = Count;
            Node.Minimum = new Vector3(float.MaxValue);
            Node.Maximum = new Vector3(float.MinValue);
            for (int T = Start; T < Start + Count; T++)
            {
                for (int C = 0; C < 3; C++)
                {
                    Vector3 Position = ArrayPositions[ArrayIndices[ArrayTriangles[T] * 3 + C]];
                    Node.Minimum = Vector3.Min(Node.Minimum, Position);
                    Node.Maximum = Vector3.Max(Node.Maximum, Position);
                }
            }
            if (Count <= 8)
            {
                return Node;
            }
            Vector3 Span = Node.Maximum - Node.Minimum;
            Vector3 Axis = Vector3.UnitX;
            if (Span.Y > Span.X && Span.Y >= Span.Z)
            {
                Axis = Vector3.UnitY;
            }
            else if (Span.Z > Span.X)
            {
                Axis = Vector3.UnitZ;
            }
            float Middle = Vector3.Dot((Node.Minimum + Node.Maximum) * 0.5f, Axis);
            int Split = Start;
            for (int T = Start; T < Start + Count; T++)
            {
                int Index = ArrayTriangles[T] * 3;
                Vector3 Center = (ArrayPositions[ArrayIndices[Index]] + ArrayPositions[ArrayIndices[Index + 1]] + ArrayPositions[ArrayIndices[Index + 2]]) / 3f;
                if (Vector3.Dot(Center, Axis) < Middle)
                {
                    int Swap = ArrayTriangles[Split];
                    ArrayTriangles[Split] = ArrayTriangles[T];
                    ArrayTriangles[T] = Swap;
                    Split++;
                }
            }
            if (Split == Start || Split == Start + Count)
            {
                Split = Start + Count / 2;
            }
            Node.Left = BuildBranch(Start, Split - Start);
            Node.Right = BuildBranch(Split, Start + Count - Split);
            return Node;
        }

        public float GetExposure(Vector3 Position)
        {
            const int Samples = 128;
            int Visible = 0;
            for (int S = 0; S < Samples; S++)
            {
                float Y = 1f - 2f * (S + 0.5f) / Samples;
                float Radius = MathF.Sqrt(1f - Y * Y);
                float Angle = S * 2.39996323f;
                Vector3 Direction = new Vector3(MathF.Cos(Angle) * Radius, Y, MathF.Sin(Angle) * Radius);
                if (!Blocked(Root, Position + Direction * Bias, Direction))
                {
                    Visible++;
                }
            }
            // Retain indirect bounce and leaf transmission, even inside dense clusters.
            return 0.45f + 0.55f * Visible / Samples;
        }

        bool Blocked(Branch Node, Vector3 Origin, Vector3 Direction)
        {
            float Near = 0;
            float Far = float.MaxValue;
            if (!IntersectsSlab(Node.Minimum.X, Node.Maximum.X, Origin.X, Direction.X, ref Near, ref Far) || !IntersectsSlab(Node.Minimum.Y, Node.Maximum.Y, Origin.Y, Direction.Y, ref Near, ref Far)
                || !IntersectsSlab(Node.Minimum.Z, Node.Maximum.Z, Origin.Z, Direction.Z, ref Near, ref Far))
            {
                return false;
            }
            if (Node.Left != null)
            {
                return Blocked(Node.Left, Origin, Direction) || Blocked(Node.Right, Origin, Direction);
            }
            for (int N = Node.Start; N < Node.Start + Node.Count; N++)
            {
                int Index = ArrayTriangles[N] * 3;
                int A = ArrayIndices[Index];
                int B = ArrayIndices[Index + 1];
                int C = ArrayIndices[Index + 2];
                Vector3 Edge1 = ArrayPositions[B] - ArrayPositions[A];
                Vector3 Edge2 = ArrayPositions[C] - ArrayPositions[A];
                Vector3 Cross = Vector3.Cross(Direction, Edge2);
                float Determinant = Vector3.Dot(Edge1, Cross);
                if (Math.Abs(Determinant) < 0.00000001f)
                {
                    continue;
                }
                Vector3 Offset = Origin - ArrayPositions[A];
                float U = Vector3.Dot(Offset, Cross) / Determinant;
                Vector3 SecondCross = Vector3.Cross(Offset, Edge1);
                float V = Vector3.Dot(Direction, SecondCross) / Determinant;
                float Distance = Vector3.Dot(Edge2, SecondCross) / Determinant;
                if (U < 0 || V < 0 || U + V > 1 || Distance <= Bias)
                {
                    continue;
                }
                Vector2 Uv = ArrayUv[A] * (1 - U - V) + ArrayUv[B] * U + ArrayUv[C] * V;
                if (GetAlpha(Uv) >= 102f)
                {
                    return true;
                }
            }
            return false;
        }

        float GetAlpha(Vector2 Uv)
        {
            float X = (Uv.X - MathF.Floor(Uv.X)) * Width - 0.5f;
            float Y = (Uv.Y - MathF.Floor(Uv.Y)) * Height - 0.5f;
            int Left = Convert.ToInt32(MathF.Floor(X));
            int Top = Convert.ToInt32(MathF.Floor(Y));
            float BlendX = X - Left;
            float BlendY = Y - Top;
            int Right = (Left + 1 + Width) % Width;
            int Bottom = (Top + 1 + Height) % Height;
            Left = (Left + Width) % Width;
            Top = (Top + Height) % Height;
            return MathHelper.Lerp(MathHelper.Lerp(ArrayPixels[Top * Width + Left].A, ArrayPixels[Top * Width + Right].A, BlendX), MathHelper.Lerp(ArrayPixels[Bottom * Width + Left].A, ArrayPixels[Bottom * Width + Right].A, BlendX), BlendY);
        }

        static bool IntersectsSlab(float Minimum, float Maximum, float Origin, float Direction, ref float Near, ref float Far)
        {
            if (Math.Abs(Direction) < 0.0000001f)
            {
                return Origin >= Minimum && Origin <= Maximum;
            }
            float A = (Minimum - Origin) / Direction;
            float B = (Maximum - Origin) / Direction;
            Near = Math.Max(Near, Math.Min(A, B));
            Far = Math.Min(Far, Math.Max(A, B));
            return Far >= Near;
        }
    }
}
