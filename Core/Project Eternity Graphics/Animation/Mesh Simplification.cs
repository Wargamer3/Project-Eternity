using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    public static class MeshSimplification
    {
        private readonly struct GridCellCoordinates : IEquatable<GridCellCoordinates>
        {
            public readonly int X;
            public readonly int Y;
            public readonly int Z;

            public GridCellCoordinates(int X, int Y, int Z)
            {
                this.X = X;
                this.Y = Y;
                this.Z = Z;
            }

            public bool Equals(GridCellCoordinates OtherCell)
            {
                return X == OtherCell.X && Y == OtherCell.Y && Z == OtherCell.Z;
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return ((X * 397) ^ Y) * 397 ^ Z;
                }
            }
        }

        public static int[] Simplify(Vector3[] ArrayPositions, int[] ArrayIndices, int CellCount)
        {
            if (ArrayPositions == null || ArrayPositions.Length == 0 || ArrayIndices == null || ArrayIndices.Length % 3 != 0)
            {
                return Array.Empty<int>();
            }

            CellCount = Math.Max(2, CellCount);
            Vector3 Minimum = ArrayPositions[0];
            Vector3 Maximum = ArrayPositions[0];
            foreach (Vector3 VertexPosition in ArrayPositions)
            {
                Minimum = Vector3.Min(Minimum, VertexPosition);
                Maximum = Vector3.Max(Maximum, VertexPosition);
            }

            float Step = Math.Max((Maximum - Minimum).X, Math.Max((Maximum - Minimum).Y, (Maximum - Minimum).Z)) / CellCount;
            if (Step <= 0.000001f)
            {
                int[] ArrayCopy = new int[ArrayIndices.Length];
                Array.Copy(ArrayIndices, ArrayCopy, ArrayIndices.Length);
                return ArrayCopy;
            }

            Dictionary<GridCellCoordinates, int> DicRepresentatives = new Dictionary<GridCellCoordinates, int>();
            int[] ArrayRemap = new int[ArrayPositions.Length];
            for (int P = 0; P < ArrayPositions.Length; P++)
            {
                Vector3 Local = (ArrayPositions[P] - Minimum) / Step;
                GridCellCoordinates Cell = new GridCellCoordinates(Convert.ToInt32(Math.Floor(Local.X)), Convert.ToInt32(Math.Floor(Local.Y)), Convert.ToInt32(Math.Floor(Local.Z)));
                Vector3 Center = Minimum + new Vector3(Cell.X + 0.5f, Cell.Y + 0.5f, Cell.Z + 0.5f) * Step;
                if (!DicRepresentatives.TryGetValue(Cell, out int NearestVertexIndex)
                    || Vector3.DistanceSquared(ArrayPositions[P], Center) < Vector3.DistanceSquared(ArrayPositions[NearestVertexIndex], Center))
                {
                    DicRepresentatives[Cell] = P;
                }
            }

            for (int P = 0; P < ArrayPositions.Length; P++)
            {
                Vector3 Local = (ArrayPositions[P] - Minimum) / Step;
                ArrayRemap[P] = DicRepresentatives[new GridCellCoordinates(Convert.ToInt32(Math.Floor(Local.X)), Convert.ToInt32(Math.Floor(Local.Y)), Convert.ToInt32(Math.Floor(Local.Z)))];
            }

            List<int> ListResult = new List<int>(ArrayIndices.Length);
            HashSet<ModelTriangle> RetainedTriangles = new HashSet<ModelTriangle>();
            HashSet<GridCellCoordinates> OccupiedCells = new HashSet<GridCellCoordinates>();
            Dictionary<GridCellCoordinates, int> DicSmallTriangleByCell = new Dictionary<GridCellCoordinates, int>();
            for (int I = 0; I < ArrayIndices.Length; I += 3)
            {
                Vector3 Center = (ArrayPositions[ArrayIndices[I]] + ArrayPositions[ArrayIndices[I + 1]] + ArrayPositions[ArrayIndices[I + 2]]) / 3f;
                Vector3 Local = (Center - Minimum) / Step;
                GridCellCoordinates Cell = new GridCellCoordinates(Convert.ToInt32(Math.Floor(Local.X)), Convert.ToInt32(Math.Floor(Local.Y)), Convert.ToInt32(Math.Floor(Local.Z)));
                int FirstVertexIndex = ArrayRemap[ArrayIndices[I]];
                int SecondVertexIndex = ArrayRemap[ArrayIndices[I + 1]];
                int ThirdVertexIndex = ArrayRemap[ArrayIndices[I + 2]];
                if (FirstVertexIndex == SecondVertexIndex || SecondVertexIndex == ThirdVertexIndex || ThirdVertexIndex == FirstVertexIndex)
                {
                    // Retain thin surfaces and narrow trim instead of dropping an entire occupied region.
                    DicSmallTriangleByCell[Cell] = I;
                    continue;
                }

                Vector3 FirstEdge = ArrayPositions[SecondVertexIndex] - ArrayPositions[FirstVertexIndex];
                Vector3 SecondEdge = ArrayPositions[ThirdVertexIndex] - ArrayPositions[FirstVertexIndex];
                if (Vector3.Cross(FirstEdge, SecondEdge).LengthSquared() < 0.000000001f)
                {
                    continue;
                }

                // Rotate the key without changing winding; retain authored back faces.
                ModelTriangle TriangleKey;
                if (FirstVertexIndex < SecondVertexIndex && FirstVertexIndex < ThirdVertexIndex)
                {
                    TriangleKey = new ModelTriangle(FirstVertexIndex, SecondVertexIndex, ThirdVertexIndex);
                }
                else if (SecondVertexIndex < ThirdVertexIndex)
                {
                    TriangleKey = new ModelTriangle(SecondVertexIndex, ThirdVertexIndex, FirstVertexIndex);
                }
                else
                {
                    TriangleKey = new ModelTriangle(ThirdVertexIndex, FirstVertexIndex, SecondVertexIndex);
                }

                if (!RetainedTriangles.Add(TriangleKey))
                {
                    continue;
                }

                ListResult.Add(FirstVertexIndex);
                ListResult.Add(SecondVertexIndex);
                ListResult.Add(ThirdVertexIndex);
                OccupiedCells.Add(Cell);
            }

            foreach (KeyValuePair<GridCellCoordinates, int> CellTriangle in DicSmallTriangleByCell)
            {
                if (!OccupiedCells.Contains(CellTriangle.Key))
                {
                    int FirstIndex = CellTriangle.Value;
                    ListResult.Add(ArrayIndices[FirstIndex]);
                    ListResult.Add(ArrayIndices[FirstIndex + 1]);
                    ListResult.Add(ArrayIndices[FirstIndex + 2]);
                }
            }

            return ListResult.ToArray();
        }
    }
}
