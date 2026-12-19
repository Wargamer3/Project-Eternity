using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class ForestRoof : IDisposable
    {
        // One sample beyond each edge makes adjacent tiles agree on their shared rim.
        const int Cells = 64;
        const int Stride = Cells + 2;
        internal struct Sample
        {
            public float Top;
            public float Height;
            public float Ground;
            public Vector3 Normal;
            public Vector2 Center;
            public int Model;
        }

        private readonly Vector2 Origin;
        private readonly float Step;
        private VertexBuffer Vertices;
        private IndexBuffer Indices;
        private int Triangles;
        private VertexPositionColorTexture[] ArraySurface;
        private ushort[] ArrayIndices;

        public ForestRoof(Vector2 Origin, float Size)
        {
            this.Origin = Origin;
            Step = Size / Cells;
        }

        // The serial mesh worker reuses its sampling grid and scratch lists across tiles.
        internal sealed class Builder
        {
            internal readonly Sample[] ArraySamples;
            internal readonly short[] ArrayCorners;
            internal readonly List<VertexPositionNormalTexture> ListVertices;
            internal readonly List<VertexPositionColorTexture> ListSurface;
            internal readonly List<ushort> ListIndices;

            public Builder()
            {
                ArraySamples = new Sample[Stride * Stride];
                ArrayCorners = new short[(Cells + 1) * (Cells + 1)];
                ListVertices = new List<VertexPositionNormalTexture>();
                ListSurface = new List<VertexPositionColorTexture>();
                ListIndices = new List<ushort>();
            }

            public void Clear()
            {
                Array.Clear(ArraySamples, 0, ArraySamples.Length);
                Array.Fill(ArrayCorners, Convert.ToInt16(-1));
                ListVertices.Clear();
                ListSurface.Clear();
                ListIndices.Clear();
            }
        }

        // Raises the roof over a tree to its crown's upper surface: at each distance from the trunk, the highest height at which
        // ArrayProfile, the crown's radius over its height in bands of equal height from the feet up, still reaches that far. The crown
        // stands CrownCenter times the height away from the feet across the ground.
        public void AddCrown(Builder Build, Vector3 Feet, float Height, float[] ArrayProfile, Vector2 CrownCenter, int Model)
        {
            float Widest = 0f;
            foreach (float BandRadius in ArrayProfile)
            {
                Widest = Math.Max(Widest, BandRadius);
            }

            float Radius = Widest * Height;
            if (Radius <= 0f)
            {
                return;
            }

            // The distance over which the crown's slope is measured, a quarter of a cell.
            float Reach = Step * 0.25f / Height;
            Vector2 Center = new Vector2(Feet.X, Feet.Z) + CrownCenter * Height - Origin;
            int FirstX = Math.Max(0, Convert.ToInt32(MathF.Ceiling((Center.X - Radius) / Step + 0.5f)));
            int LastX = Math.Min(Stride - 1, Convert.ToInt32(MathF.Floor((Center.X + Radius) / Step + 0.5f)));
            int FirstZ = Math.Max(0, Convert.ToInt32(MathF.Ceiling((Center.Y - Radius) / Step + 0.5f)));
            int LastZ = Math.Min(Stride - 1, Convert.ToInt32(MathF.Floor((Center.Y + Radius) / Step + 0.5f)));
            for (int Z = FirstZ; Z <= LastZ; Z++)
            {
                float AcrossZ = ((Z - 0.5f) * Step - Center.Y) / Radius;
                for (int X = FirstX; X <= LastX; X++)
                {
                    float AcrossX = ((X - 0.5f) * Step - Center.X) / Radius;
                    float Across = MathF.Sqrt(AcrossX * AcrossX + AcrossZ * AcrossZ);
                    // The distance from the trunk over the tree's height, as the profile measures it.
                    float Distance = Across * Widest;
                    float Rise = GetCrownRise(ArrayProfile, Distance);
                    if (Rise < 0f)
                    {
                        continue;
                    }
                    float Top = Feet.Y + Height * Rise;
                    int Index = Z * Stride + X;
                    if (Build.ArraySamples[Index].Height > 0f && Build.ArraySamples[Index].Top >= Top)
                    {
                        continue;
                    }
                    Build.ArraySamples[Index].Top = Top;
                    Build.ArraySamples[Index].Height = Height;
                    Build.ArraySamples[Index].Ground = Feet.Y;
                    // The crown's surface falls by Slope over the tree's height for each unit of distance away from the trunk, steepest at its
                    // rim, where the surface beyond is gone.
                    float Outer = GetCrownRise(ArrayProfile, Distance + Reach);
                    if (Outer < 0f)
                    {
                        Outer = Rise - Reach * 6f;
                    }
                    float Inner = GetCrownRise(ArrayProfile, Math.Max(0f, Distance - Reach));
                    float Slope = Math.Clamp((Inner - Outer) / (Distance + Reach - Math.Max(0f, Distance - Reach)), 0f, 6f);
                    Vector2 Outward = Vector2.Zero;
                    if (Across > 0f)
                    {
                        Outward = new Vector2(AcrossX, AcrossZ) / Across;
                    }
                    Build.ArraySamples[Index].Normal = Vector3.Normalize(new Vector3(Outward.X * Slope, 1f, Outward.Y * Slope));
                    Build.ArraySamples[Index].Center = new Vector2(Feet.X, Feet.Z);
                    Build.ArraySamples[Index].Model = Model;
                }
            }
        }

        // The highest height, over the tree's height, at which the crown reaches Distance from the trunk, or -1 beyond its widest band.
        // The radius runs straight between the bands' middles, and from the top band's middle to nothing at the top.
        static float GetCrownRise(float[] ArrayProfile, float Distance)
        {
            int Bands = ArrayProfile.Length;
            float UpperRadius = 0f;
            float UpperRise = 1f;
            for (int B = Bands - 1; B >= 0; B--)
            {
                float LowerRadius = ArrayProfile[B];
                float LowerRise = (B + 0.5f) / Bands;
                if (UpperRadius >= Distance)
                {
                    return UpperRise;
                }
                if (LowerRadius >= Distance)
                {
                    return LowerRise + (UpperRise - LowerRise) * (LowerRadius - Distance) / (LowerRadius - UpperRadius);
                }
                UpperRadius = LowerRadius;
                UpperRise = LowerRise;
            }

            return -1f;
        }

        private short Corner(Builder Build, int X, int Z)
        {
            int Index = Z * (Cells + 1) + X;
            if (Build.ArrayCorners[Index] >= 0)
            {
                return Build.ArrayCorners[Index];
            }
            Vector3 Normal = Vector3.Zero;
            float Top = 0f;
            float Height = 0f;
            Vector2 Inset = Vector2.Zero;
            int Count = 0;
            for (int R = 0; R <= 1; R++)
            {
                for (int C = 0; C <= 1; C++)
                {
                    Sample Crown = Build.ArraySamples[(Z + R) * Stride + X + C];
                    if (Crown.Height <= 0f)
                    {
                        continue;
                    }
                    Count++;
                    Top += Crown.Top;
                    Height += Crown.Height;
                    Normal += Crown.Normal;
                    Inset += new Vector2(C - 0.5f, R - 0.5f);
                }
            }
            Vector2 Point = Origin + (new Vector2(X, Z) + Inset * (0.65f / Count)) * Step;
            float Rim = (4 - Count) / 3f;
            Normal += new Vector3(-Inset.X, 0f, -Inset.Y);
            Vector3 Position = new Vector3(Point.X, (Top - Height * Rim * 0.12f) / Count, Point.Y);
            short Vertex = Convert.ToInt16(Build.ListVertices.Count);
            Build.ListVertices.Add(new VertexPositionNormalTexture(Position, Vector3.Normalize(Normal), new Vector2(0f, Rim)));
            Build.ArrayCorners[Index] = Vertex;
            return Vertex;
        }

        // The crown's top view, framed as the model's impostor framed it.
        private ushort SurfaceVertex(Builder Build, short Index, Sample Crown, ForestCrownFrame[] ArrayFrames)
        {
            VertexPositionNormalTexture CornerVertex = Build.ListVertices[Index];
            Vector3 Position = CornerVertex.Position;
            ForestCrownFrame Frame = ArrayFrames[Crown.Model];
            float Scale = Crown.Height / Frame.ModelHeight;
            Vector2 ViewCenter = Crown.Center + new Vector2(Frame.ViewCenter.X, Frame.ViewCenter.Z) * Scale;
            Vector2 Uv = (new Vector2(Position.X, Position.Z) - ViewCenter) / (2f * Frame.ViewRadius * Scale) + new Vector2(0.5f);
            Color NormalRim = new Color(new Vector4(CornerVertex.Normal * 0.5f + new Vector3(0.5f), CornerVertex.TextureCoordinate.Y));
            ushort SurfaceIndex = Convert.ToUInt16(Build.ListSurface.Count);
            Build.ListSurface.Add(new VertexPositionColorTexture(Position, NormalRim, GetAtlasUv(Uv, Crown.Model, 2, ArrayFrames.Length)));
            return SurfaceIndex;
        }

        // Where Uv across one view lands in the canopy's crown atlas: a column per model, and the front, side and top views in rows.
        static Vector2 GetAtlasUv(Vector2 Uv, int Model, int Row, int Models)
        {
            const float Usable = FoliageImpostor.TileSize - FoliageImpostor.Padding * 2;
            Vector2 Within = (new Vector2(FoliageImpostor.Padding) + Vector2.Clamp(Uv, new Vector2(0.004f), new Vector2(0.996f)) * Usable) / FoliageImpostor.TileSize;
            return new Vector2((Model + Within.X) / Models, (Row + Within.Y) / 3f);
        }

        // Continue the edge down to the ground using the matching tree's side view.
        private void AddEdge(Builder Build, ushort A, ushort B, Sample Crown, ForestCrownFrame[] ArrayFrames, bool AlongX)
        {
            ForestCrownFrame Frame = ArrayFrames[Crown.Model];
            float Scale = Crown.Height / Frame.ModelHeight;
            Vector2 ViewCenter = Crown.Center + new Vector2(Frame.ViewCenter.X, Frame.ViewCenter.Z) * Scale;
            float ViewHeight = Crown.Ground + Frame.ViewCenter.Y * Scale;
            float ViewSize = 2f * Frame.ViewRadius * Scale;
            int First = Build.ListSurface.Count;
            for (int V = 0; V < 4; V++)
            {
                Vector3 Position = Build.ListSurface[A].Position;
                if ((V & 1) != 0)
                {
                    Position = Build.ListSurface[B].Position;
                }
                if (V >= 2)
                {
                    Position.X = MathHelper.Lerp(Crown.Center.X, Position.X, 0.74f);
                    Position.Z = MathHelper.Lerp(Crown.Center.Y, Position.Z, 0.74f);
                    Position.Y = Crown.Ground - Crown.Height * 0.04f;
                }
                // The front view looks along -Z with +X to its right, and the side view looks along -X with -Z to its right.
                float Across = ViewCenter.Y - Position.Z;
                int Row = 1;
                if (AlongX)
                {
                    Across = Position.X - ViewCenter.X;
                    Row = 0;
                }
                Vector2 Uv = new Vector2(0.5f + Across / ViewSize, 0.5f + (ViewHeight - Position.Y) / ViewSize);
                Vector3 Normal = Vector3.Normalize(new Vector3(Position.X - Crown.Center.X, Crown.Height * 0.08f, Position.Z - Crown.Center.Y));
                Color Encoded = new Color(new Vector4(Normal * 0.5f + new Vector3(0.5f), 1f));
                Build.ListSurface.Add(new VertexPositionColorTexture(Position, Encoded, GetAtlasUv(Uv, Crown.Model, Row, ArrayFrames.Length)));
            }
            Build.ListIndices.Add(Convert.ToUInt16(First));
            Build.ListIndices.Add(Convert.ToUInt16(First + 1));
            Build.ListIndices.Add(Convert.ToUInt16(First + 2));
            Build.ListIndices.Add(Convert.ToUInt16(First + 2));
            Build.ListIndices.Add(Convert.ToUInt16(First + 1));
            Build.ListIndices.Add(Convert.ToUInt16(First + 3));
        }

        public void BuildSurface(Builder Build, ForestCrownFrame[] ArrayFrames)
        {
            for (int Z = 0; Z < Cells; Z++)
            {
                for (int X = 0; X < Cells; X++)
                {
                    Sample Crown = Build.ArraySamples[(Z + 1) * Stride + X + 1];
                    if (Crown.Height <= 0f)
                    {
                        continue;
                    }
                    ushort A = SurfaceVertex(Build, Corner(Build, X, Z), Crown, ArrayFrames);
                    ushort B = SurfaceVertex(Build, Corner(Build, X + 1, Z), Crown, ArrayFrames);
                    ushort C = SurfaceVertex(Build, Corner(Build, X, Z + 1), Crown, ArrayFrames);
                    ushort D = SurfaceVertex(Build, Corner(Build, X + 1, Z + 1), Crown, ArrayFrames);
                    Build.ListIndices.Add(A);
                    Build.ListIndices.Add(C);
                    Build.ListIndices.Add(B);
                    Build.ListIndices.Add(B);
                    Build.ListIndices.Add(C);
                    Build.ListIndices.Add(D);
                    int Center = (Z + 1) * Stride + X + 1;
                    if (Build.ArraySamples[Center - Stride].Height <= 0f)
                    {
                        AddEdge(Build, A, B, Crown, ArrayFrames, true);
                    }
                    if (Build.ArraySamples[Center + Stride].Height <= 0f)
                    {
                        AddEdge(Build, C, D, Crown, ArrayFrames, true);
                    }
                    if (Build.ArraySamples[Center - 1].Height <= 0f)
                    {
                        AddEdge(Build, A, C, Crown, ArrayFrames, false);
                    }
                    if (Build.ArraySamples[Center + 1].Height <= 0f)
                    {
                        AddEdge(Build, B, D, Crown, ArrayFrames, false);
                    }
                }
            }
            Triangles = Build.ListIndices.Count / 3;
            if (Triangles > 0)
            {
                ArraySurface = Build.ListSurface.ToArray();
                ArrayIndices = Build.ListIndices.ToArray();
            }
        }

        public void Upload(GraphicsDevice Device)
        {
            if (Triangles > 0)
            {
                Vertices = new VertexBuffer(Device, VertexPositionColorTexture.VertexDeclaration, ArraySurface.Length, BufferUsage.WriteOnly);
                Vertices.SetData(ArraySurface);
                Indices = new IndexBuffer(Device, IndexElementSize.SixteenBits, ArrayIndices.Length, BufferUsage.WriteOnly);
                Indices.SetData(ArrayIndices);
                ArraySurface = null;
                ArrayIndices = null;
            }
        }

        public void Draw(GraphicsDevice Device)
        {
            if (Triangles > 0)
            {
                Device.SetVertexBuffer(Vertices);
                Device.Indices = Indices;
                Device.DrawIndexedPrimitives(PrimitiveType.TriangleList, 0, 0, Triangles);
            }
        }

        public void Dispose()
        {
            if (Vertices != null)
            {
                Vertices.Dispose();
                Indices.Dispose();
            }
        }
    }
}
