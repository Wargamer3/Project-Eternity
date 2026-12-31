using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Rendering-only microrelief stays below the standing clearance. Saved heights,
    // grading, collision and distant silhouettes retain their authored positions.
    public static class TerrainDetail
    {
        public const float Reach = 2048f;
        public const float Step = 64f; // two metres, regardless of the world's macro grid
        public const float Amplitude = 1.5f;
        public const int MaximumCells = 64;
        public static void Build(HeightField Field, HeightVertex[] Source, Vector2 Eye, Vector2 Origin, out HeightVertex[] Vertices, out int[] Indices)
        {
            Build(Field, Source, Eye, Origin, GroundFootprints.NewestOnGround(Origin, (Field.SamplesX - 1) * Field.Spacing, (Field.SamplesZ - 1) * Field.Spacing), out Vertices, out Indices);
        }

        internal static void Build(HeightField Field, HeightVertex[] Source, Vector2 Eye, Vector2 Origin, List<GroundFootprints.Impression> ListFootprints, out HeightVertex[] Vertices,
            out int[] Indices)
        {
            if (Field.Excavation != null && Field.Excavation.ListCuts.Count > 0)
            {
                List<HeightVertex> ListSurface = new List<HeightVertex>(Source);
                List<int> ListTriangles = new List<int>(Field.DrawIndices);
                GroundFootprints.Refine(ListSurface, ListTriangles, Origin, ListFootprints);
                Vertices = ListSurface.ToArray();
                Indices = ListTriangles.ToArray();
                return;
            }
            int Refined = 0;
            int Parts = Math.Min(8, Math.Max(1, Convert.ToInt32(Math.Ceiling(Field.Spacing / Step))));
            int CellCount = (Field.SamplesX - 1) * (Field.SamplesZ - 1);
            int RefinedLimit = Math.Min(MaximumCells, CellCount);
            int RowSize = Parts + 1;
            float ShoreScale = TerrainMaterials.GetShoreScale(Field);
            List<HeightVertex> ListPoints = new List<HeightVertex>(Source.Length + RefinedLimit * RowSize * RowSize);
            ListPoints.AddRange(Source);
            List<int> ListFaces = new List<int>(Field.DrawIndices.Length + RefinedLimit * (Parts * Parts - 1) * 6);
            float[] ArrayLift = new float[RowSize * RowSize];
            // Visit cells nearest the camera first, so the hard budget favours walking detail.
            List<int> ListCells = new List<int>(CellCount);
            for (int Z = 0; Z < Field.SamplesZ - 1; Z++)
            {
                for (int X = 0; X < Field.SamplesX - 1; X++)
                {
                    ListCells.Add(Z * (Field.SamplesX - 1) + X);
                }
            }
            ListCells.Sort(delegate (int First, int Second)
            {
                return CellDistance(First, Field, Eye).CompareTo(CellDistance(Second, Field, Eye));
            });
            foreach (int Cell in ListCells)
            {
                int X = Cell % (Field.SamplesX - 1), Z = Cell / (Field.SamplesX - 1);
                if (Field.GetCover(X, Z) != HeightField.Covers.Soil)
                {
                    continue;
                }

                int A = Field.Index(X, Z), B = Field.Index(X + 1, Z), C = Field.Index(X, Z + 1), D = Field.Index(X + 1, Z + 1);
                if (Parts == 1 || Refined >= MaximumCells || CellDistance(Cell, Field, Eye) > Reach * Reach)
                {
                    ListFaces.Add(A); ListFaces.Add(C); ListFaces.Add(B);
                    ListFaces.Add(B); ListFaces.Add(C); ListFaces.Add(D);
                    continue;
                }
                Refined++;
                int First = ListPoints.Count;
                for (int V = 0; V <= Parts; V++)
                {
                    for (int U = 0; U <= Parts; U++)
                    {
                        float Fx = U * (1f / Parts), Fz = V * (1f / Parts);
                        HeightVertex Point = Interpolate(Source[A], Source[B], Source[C], Source[D], Fx, Fz);
                        Vector2 At = new Vector2(Point.Position.X, Point.Position.Z) + Origin;
                        // The relief fades out over the last bit of dry ground beside water.
                        float Soak = Math.Max(Point.Wet, MathHelper.Clamp(1f + Point.WaterDepth * 8f, 0f, 1f));
                        float Mask = (1f - MathHelper.Clamp(Soak * 2f, 0f, 1f)) * (1f - Point.Blend.W);
                        float Lift = Relief(At, Fx, Fz, Mask, Point, ShoreScale);
                        Point.Position.Y += Lift;
                        ArrayLift[V * RowSize + U] = Lift;
                        ListPoints.Add(Point);
                    }
                }
                // Geometry normals follow the displacement we actually draw, rather
                // than four extra sub-texel height lookups at each vertex. Fine
                // surface variation belongs to the pixel shader's normal map.
                // Keep border normals unchanged so coarse/refined cells still meet.
                float GradientScale = Parts / (2f * Field.Spacing);
                for (int V = 1; V < Parts; V++)
                {
                    for (int U = 1; U < Parts; U++)
                    {
                        int Local = V * RowSize + U;
                        float SlopeX = (ArrayLift[Local + 1] - ArrayLift[Local - 1]) * GradientScale;
                        float SlopeZ = (ArrayLift[Local + RowSize] - ArrayLift[Local - RowSize]) * GradientScale;
                        HeightVertex Point = ListPoints[First + Local];
                        Point.Normal = Vector3.Normalize(new Vector3(Point.Normal.X / Point.Normal.Y - SlopeX, 1f, Point.Normal.Z / Point.Normal.Y - SlopeZ));
                        ListPoints[First + Local] = Point;
                    }
                }
                for (int V = 0; V < Parts; V++)
                {
                    for (int U = 0; U < Parts; U++)
                    {
                        int I = First + V * (Parts + 1) + U;
                        ListFaces.Add(I); ListFaces.Add(I + Parts + 1); ListFaces.Add(I + 1);
                        ListFaces.Add(I + 1); ListFaces.Add(I + Parts + 1); ListFaces.Add(I + Parts + 2);
                    }
                }
            }
            // The strips drawn beside the samples keep their own triangles.
            for (int I = CellCount * 6; I < Field.DrawIndices.Length; I++)
            {
                ListFaces.Add(Field.DrawIndices[I]);
            }

            GroundFootprints.Refine(ListPoints, ListFaces, Origin, ListFootprints);
            Vertices = ListPoints.ToArray(); Indices = ListFaces.ToArray();
        }
        static float CellDistance(int Cell, HeightField Field, Vector2 Eye)
        {
            Vector2 Center = new Vector2((Cell % (Field.SamplesX - 1) + 0.5f) * Field.Spacing, (Cell / (Field.SamplesX - 1) + 0.5f) * Field.Spacing);
            return Vector2.DistanceSquared(Center, Eye);
        }
        static float Relief(Vector2 World, float U, float V, float Mask, HeightVertex Vertex, float ShoreScale)
        {
            if (U <= 0 || U >= 1 || V <= 0 || V >= 1 || Mask <= 0f)
            {
                return 0;
            }
            double Envelope = Math.Sin(U * Math.PI) * Math.Sin(V * Math.PI);
            return Convert.ToSingle(Amplitude * Mask * Envelope * Envelope * TerrainMaterials.Relief(World, Vertex, ShoreScale));
        }
        static HeightVertex Interpolate(HeightVertex A, HeightVertex B, HeightVertex C, HeightVertex D, float U, float V)
        {
            HeightVertex P, Q, R;
            float X, Y;
            if (U + V <= 1)
            {
                P = A;
                Q = B;
                R = C;
                X = U;
                Y = V;
            }
            else
            {
                P = D;
                Q = C;
                R = B;
                X = 1 - U;
                Y = 1 - V;
            }
        
            float W = 1 - X - Y;
            HeightVertex Result = new HeightVertex(P.Position * W + Q.Position * X + R.Position * Y, Vector3.Normalize(P.Normal * W + Q.Normal * X + R.Normal * Y), P.Blend * W + Q.Blend * X + R.Blend * Y);
            Result.Wet = P.Wet * W + Q.Wet * X + R.Wet * Y;
            Result.WaterDepth = P.WaterDepth * W + Q.WaterDepth * X + R.WaterDepth * Y;
            Result.Gravel = P.Gravel * W + Q.Gravel * X + R.Gravel * Y;
            Result.WaterLook = P.WaterLook;
            Result.Shade = P.Shade * W + Q.Shade * X + R.Shade * Y;
            Result.Open = P.Open * W + Q.Open * X + R.Open * Y;
            return Result;
        }
    }
}
