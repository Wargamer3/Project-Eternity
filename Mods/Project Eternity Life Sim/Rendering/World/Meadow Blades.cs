using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class MeadowBlades : IDisposable
    {
        internal struct Clump
        {
            public Vector4 RootHeight;
            public Vector4 BasisSlope;
            public Color GroundColor;

            public static readonly VertexDeclaration Declaration;

            static Clump()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 1),
                    new VertexElement(16, VertexElementFormat.Vector4, VertexElementUsage.TextureCoordinate, 2), new VertexElement(32, VertexElementFormat.Color, VertexElementUsage.Color, 1));
            }

            public Clump(Vector3 Feet, float Height, float Span, float Yaw, Vector2 Slope, Color GroundColor)
            {
                RootHeight = new Vector4(Feet, Height);
                BasisSlope = new Vector4(MathF.Cos(Yaw) * Span, MathF.Sin(Yaw) * Span, Slope.X, Slope.Y);
                this.GroundColor = GroundColor;
            }
        }

        private readonly VertexBuffer Blades;
        private readonly IndexBuffer Indices;
        private readonly int Triangles;
        private readonly int DistantTriangles;
        private readonly VertexBufferBinding[] ArrayBindings;

        public MeadowBlades(GraphicsDevice Device)
        {
            const int Rows = 9;
            Random Layout = new Random(4157);
            List<VertexPositionColorTexture> ListVertices = new List<VertexPositionColorTexture>();
            List<short> ListIndices = new List<short>();
            List<short> ListDistantIndices = new List<short>();
            for (int Z = 0; Z < Rows; Z++)
            {
                for (int X = 0; X < Rows; X++)
                {
                    float Across = (X + Layout.NextSingle()) / Rows - 0.5f;
                    float Along = (Z + Layout.NextSingle()) / Rows - 0.5f;
                    float Heading = Layout.NextSingle() * MathHelper.TwoPi;
                    float Width = 0.014f + Layout.NextSingle() * 0.023f;
                    float Height = 0.52f + Layout.NextSingle() * 0.48f;
                    Vector3 Edge = new Vector3(MathF.Cos(Heading) * Width, 0f, MathF.Sin(Heading) * Width);
                    Vector3 Lean = new Vector3(-Edge.Z, 0f, Edge.X) * (2.1f + Layout.NextSingle() * 3.3f);
                    Vector3 Root = new Vector3(Across, 0f, Along);
                    Vector3 Shoulder = Root + Lean * 0.28f + Vector3.Up * (Height * 0.56f);
                    float Hue = Layout.NextSingle();
                    Color Base = Color.Lerp(new Color(53, 72, 32), new Color(75, 91, 41), Hue);
                    Color Middle = Color.Lerp(new Color(83, 118, 47), new Color(115, 139, 55), Hue);
                    Color Tip = Color.Lerp(new Color(111, 151, 66), new Color(146, 161, 73), Hue);
                    int Start = ListVertices.Count;
                    ListVertices.Add(new VertexPositionColorTexture(Root - Edge, Base, Vector2.Zero));
                    ListVertices.Add(new VertexPositionColorTexture(Root + Edge, Base, Vector2.Zero));
                    ListVertices.Add(new VertexPositionColorTexture(Shoulder - Edge * 0.58f, Middle, new Vector2(0.56f, 0f)));
                    ListVertices.Add(new VertexPositionColorTexture(Shoulder + Edge * 0.58f, Middle, new Vector2(0.56f, 0f)));
                    ListVertices.Add(new VertexPositionColorTexture(Root + Lean + Vector3.Up * Height, Tip, Vector2.UnitX));
                    ListIndices.Add(Convert.ToInt16(Start));
                    ListIndices.Add(Convert.ToInt16(Start + 1));
                    ListIndices.Add(Convert.ToInt16(Start + 2));
                    ListIndices.Add(Convert.ToInt16(Start + 2));
                    ListIndices.Add(Convert.ToInt16(Start + 1));
                    ListIndices.Add(Convert.ToInt16(Start + 3));
                    ListIndices.Add(Convert.ToInt16(Start + 2));
                    ListIndices.Add(Convert.ToInt16(Start + 3));
                    ListIndices.Add(Convert.ToInt16(Start + 4));
                    ListDistantIndices.Add(Convert.ToInt16(Start));
                    ListDistantIndices.Add(Convert.ToInt16(Start + 1));
                    ListDistantIndices.Add(Convert.ToInt16(Start + 4));
                }
            }

            Blades = new VertexBuffer(Device, VertexPositionColorTexture.VertexDeclaration, ListVertices.Count, BufferUsage.WriteOnly);
            Blades.SetData(ListVertices.ToArray());
            Triangles = ListIndices.Count / 3;
            DistantTriangles = ListDistantIndices.Count / 3;
            ListIndices.AddRange(ListDistantIndices);
            Indices = new IndexBuffer(Device, IndexElementSize.SixteenBits, ListIndices.Count, BufferUsage.WriteOnly);
            Indices.SetData(ListIndices.ToArray());
            ArrayBindings = new VertexBufferBinding[2];
            ArrayBindings[0] = new VertexBufferBinding(Blades, 0, 0);
        }

        public void Draw(GraphicsDevice Device, VertexBuffer Instances, bool Distant)
        {
            ArrayBindings[1] = new VertexBufferBinding(Instances, 0, 1);
            Device.SetVertexBuffers(ArrayBindings);
            Device.Indices = Indices;
            if (Distant)
            {
                Device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, Triangles * 3, DistantTriangles, Instances.VertexCount);
            }
            else
            {
                Device.DrawInstancedPrimitives(PrimitiveType.TriangleList, 0, 0, Triangles, Instances.VertexCount);
            }
        }

        public void Dispose()
        {
            Blades.Dispose();
            Indices.Dispose();
        }
    }
}
