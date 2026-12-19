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
        // How far the bore reaches sideways from its axis.
        public float Radius;
        // How far the bore reaches above and below its axis, as a share of Radius: 1 for a round bore, less for a cavern wider than tall.
        public float HeightShare = 1f;
        // How deep under the axis the flat floor lies, as a share of the bore's height. 1 keeps the round bottom.
        public float FloorShare = 1f;

        public float GetHeight()
        {
            return Radius * HeightShare;
        }

        public float GetFloorDepth()
        {
            return GetHeight() * FloorShare;
        }

        public float Distance(Vector3 Position)
        {
            float Fraction = GetAxisFraction(Position);
            float BoreDistance = GetRoundOffset(Position, Fraction).Length() - Radius;
            return Math.Max(BoreDistance, GetFloorHeight(Fraction) - Position.Y);
        }

        // The direction from the bore into the rock around it.
        public Vector3 GetNormal(Vector3 Position)
        {
            float Fraction = GetAxisFraction(Position);
            Vector3 Offset = GetRoundOffset(Position, Fraction);
            if (GetFloorHeight(Fraction) - Position.Y > Offset.Length() - Radius)
            {
                return Vector3.Down;
            }

            // Back from the round space, the slope grows upright by the same stretch.
            Vector3 Direction = new Vector3(Offset.X, Offset.Y / HeightShare, Offset.Z);
            if (Direction.LengthSquared() < 0.0000001f)
            {
                return Vector3.Up;
            }
            return Vector3.Normalize(Direction);
        }

        // Where along the axis the place lies, measured where the bore is stretched upright until it is round.
        float GetAxisFraction(Vector3 Position)
        {
            Vector3 Along = GetRound(End - Start);
            if (Along.LengthSquared() <= 0.0001f)
            {
                return 0f;
            }
            return MathHelper.Clamp(Vector3.Dot(GetRound(Position - Start), Along) / Along.LengthSquared(), 0f, 1f);
        }

        Vector3 GetRoundOffset(Vector3 Position, float Fraction)
        {
            return GetRound(Position - Start - (End - Start) * Fraction);
        }

        Vector3 GetRound(Vector3 Offset)
        {
            return new Vector3(Offset.X, Offset.Y / HeightShare, Offset.Z);
        }

        float GetFloorHeight(float Fraction)
        {
            return MathHelper.Lerp(Start.Y, End.Y, Fraction) - GetFloorDepth();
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
        // The walls each dug cell had at the last rebuild, kept for a brush stroke's rebuilds.
        readonly Dictionary<int, TerrainDugCell> DicDugCellByIndex;
        // The share of the sky the rock hides, a value every grid spacing from GridBottom up through the dug range, for what stands in
        // the cuts. Layer by layer, each a row of the field's samples.
        float[] ArrayHiddenSky;
        float GridBottom;
        int GridLayers;
        // Where the cuts open the surface, in the field's frame, a little over the ground: what a cave's inside can see out through.
        public readonly List<Vector3> ListMouth;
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
            DicDugCellByIndex = new Dictionary<int, TerrainDugCell>();
            ArrayHiddenSky = new float[0];
            ListMouth = new List<Vector3>();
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
                if (Reaches(Cut, MinX, MinZ, MaxX, MaxZ))
                {
                    return true;
                }
            }
            return false;
        }

        static bool Reaches(TerrainCut Cut, float MinX, float MinZ, float MaxX, float MaxZ)
        {
            return Math.Min(Cut.Start.X, Cut.End.X) - Cut.Radius <= MaxX && Math.Max(Cut.Start.X, Cut.End.X) + Cut.Radius >= MinX && Math.Min(Cut.Start.Z, Cut.End.Z) - Cut.Radius <= MaxZ
                && Math.Max(Cut.Start.Z, Cut.End.Z) + Cut.Radius >= MinZ;
        }

        // Meshes the dug walls of every cell the cuts reach. With KeepsUnstampedCells, a cell whose corners did not change keeps the walls
        // and the sky shading it had, so a brush stroke only remeshes the cells under it.
        public void Rebuild(HeightField Field, bool KeepsUnstampedCells)
        {
            DicCells.Clear();
            if (!KeepsUnstampedCells)
            {
                DicDugCellByIndex.Clear();
            }

            List<HeightVertex> ListVertices = new List<HeightVertex>(Field.DrawVertices);
            List<int> ListIndices = new List<int>();
            List<TerrainDugCell> ListBuiltCell = new List<TerrainDugCell>();
            for (int Z = 0; Z < Field.SamplesZ - 1; Z++)
            {
                for (int X = 0; X < Field.SamplesX - 1; X++)
                {
                    int CellIndex = Z * (Field.SamplesX - 1) + X;
                    if (!Affects(X * Field.Spacing, Z * Field.Spacing, (X + 1) * Field.Spacing, (Z + 1) * Field.Spacing))
                    {
                        AddSurface(Field, X, Z, ListIndices);
                        continue;
                    }

                    CellRange Range = new CellRange();
                    Range.Start = ListIndices.Count;
                    TerrainDugCell DugCell;
                    if (DicDugCellByIndex.TryGetValue(CellIndex, out DugCell) && DugCell.HasCorners(Field, X, Z))
                    {
                        DugCell.VertexStart = ListVertices.Count;
                        ListVertices.AddRange(DugCell.ArrayVertices);
                        for (int V = 0; V < DugCell.ArrayVertices.Length; V++)
                        {
                            ListIndices.Add(DugCell.VertexStart + V);
                        }
                    }
                    else
                    {
                        int VertexStart = ListVertices.Count;
                        bool KeepsSurface = BuildCell(Field, X, Z, ListVertices, ListIndices);
                        DugCell = new TerrainDugCell(Field, X, Z, KeepsSurface, VertexStart, ListVertices.Count - VertexStart);
                        DicDugCellByIndex[CellIndex] = DugCell;
                        ListBuiltCell.Add(DugCell);
                    }

                    if (DugCell.KeepsSurface)
                    {
                        AddSurface(Field, X, Z, ListIndices);
                    }
                    Range.Count = ListIndices.Count - Range.Start;
                    DicCells.Add(CellIndex, Range);
                }
            }
            ShadeDugVertices(Field, ListVertices, ListBuiltCell);
            BuildHiddenSkyGrid(Field);
            FindMouths(Field);
            Field.DrawVertices = ListVertices.ToArray();
            Field.DrawIndices = ListIndices.ToArray();
            Field.PhysicsIndices = Field.DrawIndices;
            Field.PhysicsVertices = new Vector3[ListVertices.Count];
            for (int V = 0; V < ListVertices.Count; V++)
            {
                Field.PhysicsVertices[V] = ListVertices[V].Position;
            }
        }

        // The walls of the cells built in this rebuild, shaded by the sky the rock hides from them, kept with their cells. Each corner is
        // shared by several triangles, so a place is traced once. A cavern's walls hold tens of thousands of places, traced on every core.
        static void ShadeDugVertices(HeightField Field, List<HeightVertex> ListVertices, List<TerrainDugCell> ListBuiltCell)
        {
            Dictionary<Vector3, int> DicTraceIndexByPosition = new Dictionary<Vector3, int>();
            List<Vector3> ListTracedPosition = new List<Vector3>();
            foreach (TerrainDugCell BuiltCell in ListBuiltCell)
            {
                for (int V = 0; V < BuiltCell.ArrayVertices.Length; V++)
                {
                    Vector3 Position = ListVertices[BuiltCell.VertexStart + V].Position;
                    if (!DicTraceIndexByPosition.ContainsKey(Position))
                    {
                        DicTraceIndexByPosition.Add(Position, ListTracedPosition.Count);
                        ListTracedPosition.Add(Position);
                    }
                }
            }

            float[] ArrayTracedHiddenSky = new float[ListTracedPosition.Count];
            const int BatchSize = 64;
            System.Threading.Tasks.Parallel.For(0, (ArrayTracedHiddenSky.Length + BatchSize - 1) / BatchSize, B =>
            {
                int End = Math.Min((B + 1) * BatchSize, ArrayTracedHiddenSky.Length);
                for (int T = B * BatchSize; T < End; T++)
                {
                    ArrayTracedHiddenSky[T] = RockCover.TraceHiddenSky(Field, ListTracedPosition[T]);
                }
            });

            foreach (TerrainDugCell BuiltCell in ListBuiltCell)
            {
                for (int V = 0; V < BuiltCell.ArrayVertices.Length; V++)
                {
                    HeightVertex DugVertex = ListVertices[BuiltCell.VertexStart + V];
                    DugVertex.UnderRock = ArrayTracedHiddenSky[DicTraceIndexByPosition[DugVertex.Position]];
                    ListVertices[BuiltCell.VertexStart + V] = DugVertex;
                    BuiltCell.ArrayVertices[V] = DugVertex;
                }
            }
        }

        // The field's samples whose ground a cut takes away.
        void FindMouths(HeightField Field)
        {
            ListMouth.Clear();
            for (int Z = 0; Z < Field.SamplesZ; Z++)
            {
                for (int X = 0; X < Field.SamplesX; X++)
                {
                    Vector3 Ground = new Vector3(X * Field.Spacing, Field.At(X, Z), Z * Field.Spacing);
                    if (GetDensity(Field, Ground) > 0f)
                    {
                        ListMouth.Add(Ground + Vector3.Up * Field.Spacing * .5f);
                    }
                }
            }
        }

        // Before the cuts add their walls, the field's highest point is its surface's.
        void BuildHiddenSkyGrid(HeightField Field)
        {
            float Lowest = Field.MaximumHeight;
            foreach (TerrainCut Cut in ListCuts)
            {
                Lowest = Math.Min(Lowest, Math.Min(Cut.Start.Y, Cut.End.Y) - Cut.GetHeight());
            }

            GridBottom = MathF.Floor(Lowest / Field.Spacing) * Field.Spacing;
            GridLayers = Convert.ToInt32(MathF.Ceiling((Field.MaximumHeight - GridBottom) / Field.Spacing)) + 1;
            ArrayHiddenSky = new float[GridLayers * Field.SamplesZ * Field.SamplesX];
            // Each layer fills its own part of the grid, so the layers are traced on every core.
            System.Threading.Tasks.Parallel.For(0, GridLayers, L =>
            {
                for (int Z = 0; Z < Field.SamplesZ; Z++)
                {
                    for (int X = 0; X < Field.SamplesX; X++)
                    {
                        Vector3 Point = new Vector3(X * Field.Spacing, GridBottom + L * Field.Spacing, Z * Field.Spacing);
                        float HiddenSky = 0f;
                        if (Point.Y < Field.At(X, Z))
                        {
                            HiddenSky = 1f;
                            if (GetDensity(Field, Point) > 0f)
                            {
                                HiddenSky = RockCover.TraceHiddenSky(Field, Point);
                            }
                        }

                        ArrayHiddenSky[(L * Field.SamplesZ + Z) * Field.SamplesX + X] = HiddenSky;
                    }
                }
            });
        }

        // The share of the sky the rock hides from a place in the field's frame, blended from the grid: 0 above it, 1 under it.
        public float SampleHiddenSky(HeightField Field, Vector3 Position)
        {
            if (GridLayers == 0)
            {
                return 0f;
            }

            float LayerAt = (Position.Y - GridBottom) / Field.Spacing;
            if (LayerAt >= GridLayers - 1)
            {
                return 0f;
            }
            if (LayerAt < 0f)
            {
                return 1f;
            }

            float ColumnX = MathHelper.Clamp(Position.X / Field.Spacing, 0f, Field.SamplesX - 1.001f);
            float ColumnZ = MathHelper.Clamp(Position.Z / Field.Spacing, 0f, Field.SamplesZ - 1.001f);
            int X = Convert.ToInt32(MathF.Floor(ColumnX));
            int Z = Convert.ToInt32(MathF.Floor(ColumnZ));
            int L = Convert.ToInt32(MathF.Floor(LayerAt));
            float ShareX = ColumnX - X;
            float ShareZ = ColumnZ - Z;
            float ShareL = LayerAt - L;
            return MathHelper.Lerp(SampleLayer(Field, L, X, Z, ShareX, ShareZ), SampleLayer(Field, L + 1, X, Z, ShareX, ShareZ), ShareL);
        }

        float SampleLayer(HeightField Field, int L, int X, int Z, float ShareX, float ShareZ)
        {
            int Row = (L * Field.SamplesZ + Z) * Field.SamplesX + X;
            float Near = MathHelper.Lerp(ArrayHiddenSky[Row], ArrayHiddenSky[Row + 1], ShareX);
            float Far = MathHelper.Lerp(ArrayHiddenSky[Row + Field.SamplesX], ArrayHiddenSky[Row + Field.SamplesX + 1], ShareX);
            return MathHelper.Lerp(Near, Far, ShareZ);
        }

        public void GetTriangleRange(HeightField Field, float X, float Z, out int Start, out int Count)
        {
            int CellX = Math.Clamp(Convert.ToInt32(MathF.Floor(X / Field.Spacing)), 0, Field.SamplesX - 2);
            int CellZ = Math.Clamp(Convert.ToInt32(MathF.Floor(Z / Field.Spacing)), 0, Field.SamplesZ - 2);
            CellRange Range = DicCells[CellZ * (Field.SamplesX - 1) + CellX];
            Start = Range.Start;
            Count = Range.Count;
        }

        // The cell's own two surface triangles, as an undug cell draws them.
        static void AddSurface(HeightField Field, int CellX, int CellZ, List<int> ListIndices)
        {
            int Offset = (CellZ * (Field.SamplesX - 1) + CellX) * 6;
            for (int I = 0; I < 6; I++)
            {
                ListIndices.Add(Field.DrawIndices[Offset + I]);
            }
        }

        // Meshes the dug walls in the cell. Returns true when the cuts stay under solid rock there, so the cell keeps its own surface:
        // the marched box then ends in the rock above the cuts instead of reaching the ground.
        bool BuildCell(HeightField Field, int CellX, int CellZ, List<HeightVertex> ListVertices, List<int> ListIndices)
        {
            int Divisions = Math.Max(2, Convert.ToInt32(Math.Ceiling(Field.Spacing / 4f)));
            float Step = Field.Spacing / Divisions;
            float Bottom = Math.Min(Math.Min(Field.At(CellX, CellZ), Field.At(CellX + 1, CellZ)), Math.Min(Field.At(CellX, CellZ + 1), Field.At(CellX + 1, CellZ + 1)));
            float LowestGround = Bottom;
            float Top = Math.Max(Math.Max(Field.At(CellX, CellZ), Field.At(CellX + 1, CellZ)), Math.Max(Field.At(CellX, CellZ + 1), Field.At(CellX + 1, CellZ + 1)));
            float CutTop = float.MinValue;
            float CellMinX = CellX * Field.Spacing;
            float CellMinZ = CellZ * Field.Spacing;
            foreach (TerrainCut Cut in ListCuts)
            {
                if (Reaches(Cut, CellMinX, CellMinZ, CellMinX + Field.Spacing, CellMinZ + Field.Spacing))
                {
                    Bottom = Math.Min(Bottom, Math.Min(Cut.Start.Y, Cut.End.Y) - Cut.GetHeight());
                    CutTop = Math.Max(CutTop, Math.Max(Cut.Start.Y, Cut.End.Y) + Cut.GetHeight());
                }
            }
            bool KeepsSurface = CutTop + Step * 2f < LowestGround;
            if (KeepsSurface)
            {
                Top = CutTop + Step;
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

            return KeepsSurface;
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
            ListIndices.Add(ListVertices.Count);
            ListVertices.Add(new HeightVertex(Position, GetNormal(Field, Position), GetGroundBlend(Field, Position)));
        }

        // The paint of the ground at Position, in the field's frame: the surface's paint, turning to bare rock and dirt within a meter
        // under the surface, as the dug ground shows it.
        public static Vector4 GetGroundBlend(HeightField Field, Vector3 Position)
        {
            float Height;
            float SlopeX;
            float SlopeZ;
            Field.Sample(Position.X, Position.Z, out Height, out SlopeX, out SlopeZ);
            Vector4 Blend = Field.ReadBlend(Position.X, Position.Z);
            float Exposed = MathHelper.Clamp((Height - Position.Y) / 3f, 0f, 1f);
            return Vector4.Lerp(Blend, new Vector4(0, 0.25f, 0.75f, 0), Exposed);
        }

        public void Write(BinaryWriter Writer)
        {
            Writer.Write(ListCuts.Count);
            foreach (TerrainCut Cut in ListCuts)
            {
                Writer.Write(Cut.Start.X); Writer.Write(Cut.Start.Y); Writer.Write(Cut.Start.Z);
                Writer.Write(Cut.End.X); Writer.Write(Cut.End.Y); Writer.Write(Cut.End.Z);
                Writer.Write(Cut.Radius);
                Writer.Write(Cut.HeightShare);
                Writer.Write(Cut.FloorShare);
            }
        }

        // Chunks saved before the cut shapes hold round bores only.
        public static TerrainExcavation Read(BinaryReader Reader, bool HasCutShape)
        {
            TerrainExcavation Result = new TerrainExcavation();
            int Count = Reader.ReadInt32();
            for (int I = 0; I < Count; I++)
            {
                TerrainCut Cut = new TerrainCut();
                Cut.Start = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                Cut.End = new Vector3(Reader.ReadSingle(), Reader.ReadSingle(), Reader.ReadSingle());
                Cut.Radius = Reader.ReadSingle();
                if (HasCutShape)
                {
                    Cut.HeightShare = Reader.ReadSingle();
                    Cut.FloorShare = Reader.ReadSingle();
                }
                Result.ListCuts.Add(Cut);
            }
            return Result;
        }
    }
}
