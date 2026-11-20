using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class TerrainCut
    {
        // Render/physics coordinates: X/Z horizontal, Y up. A sphere is a zero-length capsule.
        public Vector3 Start;
        public Vector3 End;
        public float Radius;

        public float Distance(Vector3 Position)
        {
            Vector3 Along = End - Start;
            float Fraction = 0f;
            if (Along.LengthSquared() > 0.0001f)
            {
                Fraction = MathHelper.Clamp(Vector3.Dot(Position - Start, Along) / Along.LengthSquared(), 0f, 1f);
            }
            return Vector3.Distance(Position, Start + Along * Fraction) - Radius;
        }

        public Vector3 GetNormal(Vector3 Position)
        {
            Vector3 Along = End - Start;
            float Fraction = 0f;
            if (Along.LengthSquared() > 0.0001f)
            {
                Fraction = MathHelper.Clamp(Vector3.Dot(Position - Start, Along) / Along.LengthSquared(), 0f, 1f);
            }
            Vector3 Direction = Position - Start - Along * Fraction;
            if (Direction.LengthSquared() < 0.0000001f)
            {
                return Vector3.Up;
            }
            return Vector3.Normalize(Direction);
        }
    }

    public sealed class TerrainExcavation
    {
        public readonly List<TerrainCut> ListCuts;
        sealed class CellRange
        {
            public int Start;
            public int Count;
        }
        readonly Dictionary<int, CellRange> DicCells;
        // A consistent tetrahedral decomposition avoids ambiguous cube faces.
        static readonly int[] ArrayTetrahedra;

        static TerrainExcavation()
        {
            ArrayTetrahedra = new int[]
            {
                0,
                1,
                3,
                7,
                0,
                3,
                2,
                7,
                0,
                2,
                6,
                7,
                0,
                6,
                4,
                7,
                0,
                4,
                5,
                7,
                0,
                5,
                1,
                7
            };
        }


        public TerrainExcavation()
        {
            ListCuts = new List<TerrainCut>();
            DicCells = new Dictionary<int, CellRange>();
        }


        public float GetDensity(HeightField Field, Vector3 Position)
        {
            float Height;
            float SlopeX;
            float SlopeZ;
            Field.Sample(MathHelper.Clamp(Position.X, 0, (Field.SamplesX - 1) * Field.Spacing), MathHelper.Clamp(Position.Z, 0, (Field.SamplesZ - 1) * Field.Spacing), out Height, out SlopeX, out SlopeZ);
            float Density = Position.Y - Height;
            foreach (TerrainCut Cut in ListCuts)
            {
                Density = Math.Max(Density, -Cut.Distance(Position));
            }
            return Density;
        }

        public bool Affects(float MinX, float MinZ, float MaxX, float MaxZ)
        {
            foreach (TerrainCut Cut in ListCuts)
            {
                if (Math.Min(Cut.Start.X, Cut.End.X) - Cut.Radius <= MaxX && Math.Max(Cut.Start.X, Cut.End.X) + Cut.Radius >= MinX && Math.Min(Cut.Start.Z, Cut.End.Z) - Cut.Radius <= MaxZ
                    && Math.Max(Cut.Start.Z, Cut.End.Z) + Cut.Radius >= MinZ)
                {
                    return true;
                }
            }
            return false;
        }

        public void Rebuild(HeightField Field)
        {
            DicCells.Clear();
            List<HeightVertex> ListVertices = new List<HeightVertex>(Field.DrawVertices);
            List<int> ListIndices = new List<int>();
            for (int Z = 0; Z < Field.SamplesZ - 1; Z++)
            {
                for (int X = 0; X < Field.SamplesX - 1; X++)
                {
                    if (Affects(X * Field.Spacing, Z * Field.Spacing, (X + 1) * Field.Spacing, (Z + 1) * Field.Spacing))
                    {
                        CellRange Range = new CellRange();
                        Range.Start = ListIndices.Count;
                        BuildCell(Field, X, Z, ListVertices, ListIndices);
                        Range.Count = ListIndices.Count - Range.Start;
                        DicCells.Add(Z * (Field.SamplesX - 1) + X, Range);
                    }
                    else
                    {
                        int Offset = (Z * (Field.SamplesX - 1) + X) * 6;
                        for (int I = 0; I < 6; I++)
                        {
                            ListIndices.Add(Field.DrawIndices[Offset + I]);
                        }
                    }
                }
            }
            Field.DrawVertices = ListVertices.ToArray();
            Field.DrawIndices = ListIndices.ToArray();
            Field.PhysicsIndices = Field.DrawIndices;
            Field.PhysicsVertices = new Vector3[ListVertices.Count];
            for (int V = 0; V < ListVertices.Count; V++)
            {
                Field.PhysicsVertices[V] = ListVertices[V].Position;
            }
        }

        public void GetTriangleRange(HeightField Field, float X, float Z, out int Start, out int Count)
        {
            int CellX = Math.Clamp(Convert.ToInt32(MathF.Floor(X / Field.Spacing)), 0, Field.SamplesX - 2);
            int CellZ = Math.Clamp(Convert.ToInt32(MathF.Floor(Z / Field.Spacing)), 0, Field.SamplesZ - 2);
            CellRange Range = DicCells[CellZ * (Field.SamplesX - 1) + CellX];
            Start = Range.Start;
            Count = Range.Count;
        }

        void BuildCell(HeightField Field, int CellX, int CellZ, List<HeightVertex> ListVertices, List<int> ListIndices)
        {
            int Divisions = Math.Max(2, Convert.ToInt32(Math.Ceiling(Field.Spacing / 2f)));
            float Step = Field.Spacing / Divisions;
            float Bottom = Math.Min(Math.Min(Field.At(CellX, CellZ), Field.At(CellX + 1, CellZ)), Math.Min(Field.At(CellX, CellZ + 1), Field.At(CellX + 1, CellZ + 1)));
            float Top = Math.Max(Math.Max(Field.At(CellX, CellZ), Field.At(CellX + 1, CellZ)), Math.Max(Field.At(CellX, CellZ + 1), Field.At(CellX + 1, CellZ + 1)));
            foreach (TerrainCut Cut in ListCuts)
            {
                Bottom = Math.Min(Bottom, Math.Min(Cut.Start.Y, Cut.End.Y) - Cut.Radius);
            }
            Bottom = MathF.Floor(Bottom / Step) * Step - Step;
            int Layers = Convert.ToInt32(Math.Ceiling((Top - Bottom) / Step)) + 1;
            int Width = Divisions + 1;
            float[] ArrayDensity = new float[Width * Width * (Layers + 1)];
            for (int Y = 0; Y <= Layers; Y++)
            {
                for (int Z = 0; Z <= Divisions; Z++)
                {
                    for (int X = 0; X <= Divisions; X++)
                    {
                        Vector3 Position = new Vector3(CellX * Field.Spacing + X * Step, Bottom + Y * Step, CellZ * Field.Spacing + Z * Step);
                        ArrayDensity[(Y * Width + Z) * Width + X] = GetDensity(Field, Position);
                    }
                }
            }
            Vector3[] ArrayCorners = new Vector3[8];
            float[] ArrayValues = new float[8];
            int[] ArrayInside = new int[4];
            int[] ArrayOutside = new int[4];
            for (int Y = 0; Y < Layers; Y++)
            {
                for (int Z = 0; Z < Divisions; Z++)
                {
                    for (int X = 0; X < Divisions; X++)
                    {
                        for (int C = 0; C < 8; C++)
                        {
                            int DX = C & 1;
                            int DZ = (C >> 1) & 1;
                            int DY = (C >> 2) & 1;
                            ArrayCorners[C] = new Vector3(CellX * Field.Spacing + (X + DX) * Step, Bottom + (Y + DY) * Step, CellZ * Field.Spacing + (Z + DZ) * Step);
                            ArrayValues[C] = ArrayDensity[((Y + DY) * Width + Z + DZ) * Width + X + DX];
                        }
                        for (int T = 0; T < 6; T++)
                        {
                            int Inside = 0;
                            int Outside = 0;
                            for (int C = 0; C < 4; C++)
                            {
                                int Index = ArrayTetrahedra[T * 4 + C];
                                if (ArrayValues[Index] < 0)
                                {
                                    ArrayInside[Inside++] = Index;
                                }
                                else
                                {
                                    ArrayOutside[Outside++] = Index;
                                }
                            }
                            if (Inside == 1 || Inside == 3)
                            {
                                int Single = ArrayInside[0];
                                int[] ArrayOther = ArrayOutside;
                                if (Inside == 3)
                                {
                                    Single = ArrayOutside[0];
                                    ArrayOther = ArrayInside;
                                }
                                AddTriangle(Field, Interpolate(ArrayCorners, ArrayValues, Single, ArrayOther[0]), Interpolate(ArrayCorners, ArrayValues, Single, ArrayOther[1]), Interpolate(ArrayCorners, ArrayValues, Single, ArrayOther[2]), ListVertices, ListIndices);
                            }
                            else if (Inside == 2)
                            {
                                Vector3 A = Interpolate(ArrayCorners, ArrayValues, ArrayInside[0], ArrayOutside[0]);
                                Vector3 B = Interpolate(ArrayCorners, ArrayValues, ArrayInside[0], ArrayOutside[1]);
                                Vector3 C = Interpolate(ArrayCorners, ArrayValues, ArrayInside[1], ArrayOutside[0]);
                                Vector3 D = Interpolate(ArrayCorners, ArrayValues, ArrayInside[1], ArrayOutside[1]);
                                AddTriangle(Field, A, B, C, ListVertices, ListIndices);
                                AddTriangle(Field, B, D, C, ListVertices, ListIndices);
                            }
                        }
                    }
                }
            }
        }

        static Vector3 Interpolate(Vector3[] ArrayCorners, float[] ArrayValues, int A, int B)
        {
            if (A > B)
            {
                int Swap = A;
                A = B;
                B = Swap;
            }
            return Vector3.Lerp(ArrayCorners[A], ArrayCorners[B], ArrayValues[A] / (ArrayValues[A] - ArrayValues[B]));
        }

        Vector3 GetNormal(HeightField Field, Vector3 Position)
        {
            // Analytic gradients do not sample a clamped height beyond a chunk
            // boundary, which used to halve the terrain slope along that edge.
            float Height;
            float SlopeX;
            float SlopeZ;
            Field.Sample(Position.X, Position.Z, out Height, out SlopeX, out SlopeZ);
            float Density = Position.Y - Height;
            Vector3 Normal = Vector3.Normalize(new Vector3(-SlopeX, 1f, -SlopeZ));
            foreach (TerrainCut Cut in ListCuts)
            {
                float CutDensity = -Cut.Distance(Position);
                if (CutDensity > Density)
                {
                    Density = CutDensity;
                    Normal = -Cut.GetNormal(Position);
                }
            }
            return Normal;
        }

        void AddTriangle(HeightField Field, Vector3 A, Vector3 B, Vector3 C, List<HeightVertex> ListVertices, List<int> ListIndices)
        {
            Vector3 Cross = Vector3.Cross(B - A, C - A);
            if (Cross.LengthSquared() < 0.0000001f)
            {
                return;
            }
            if (Vector3.Dot(Cross, GetNormal(Field, (A + B + C) / 3f)) < 0)
            {
                Vector3 Swap = B;
                B = C;
                C = Swap;
            }
            AddVertex(Field, A, ListVertices, ListIndices);
            AddVertex(Field, B, ListVertices, ListIndices);
            AddVertex(Field, C, ListVertices, ListIndices);
        }

        void AddVertex(HeightField Field, Vector3 Position, List<HeightVertex> ListVertices, List<int> ListIndices)
        {
            float Height;
            float SlopeX;
            float SlopeZ;
            Field.Sample(Position.X, Position.Z, out Height, out SlopeX, out SlopeZ);
            Vector4 Blend = Field.ReadBlend(Position.X, Position.Z);
            float Exposed = MathHelper.Clamp((Height - Position.Y) / 3f, 0f, 1f);
            Blend = Vector4.Lerp(Blend, new Vector4(0, 0.25f, 0.75f, 0), Exposed);
            ListIndices.Add(ListVertices.Count);
            ListVertices.Add(new HeightVertex(Position, GetNormal(Field, Position), Blend));
        }

        public void Write(BinaryWriter Writer)
        {
            Writer.Write(ListCuts.Count);
            foreach (TerrainCut Cut in ListCuts)
            {
                Writer.Write(Cut.Start.X); Writer.Write(Cut.Start.Y); Writer.Write(Cut.Start.Z);
                Writer.Write(Cut.End.X); Writer.Write(Cut.End.Y); Writer.Write(Cut.End.Z);
                Writer.Write(Cut.Radius);
            }
        }

        public static TerrainExcavation Read(BinaryReader Reader)
        {
            TerrainExcavation Result = new TerrainExcavation();
            int Count = Reader.ReadInt32();
            for (int I = 0; I < Count; I++)
            {
                TerrainCut Cut = new TerrainCut();
                Cut.Start = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                Cut.End = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                Cut.Radius = Reader.ReadSingle();
                Result.ListCuts.Add(Cut);
            }
            return Result;
        }
    }
}
