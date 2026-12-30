using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The ground a model stands over, seen from above in its own meters, as a few rectangles. A cliff or a winding road leaves much of the box around it free.
    internal sealed class ModelGround
    {
        private const int CellsAlongLongestSide = 64;
        // The box around a model that fills this much of it is close enough.
        private const float FullShare = 0.85f;

        // Empty when the box around the model is close enough.
        public readonly List<LotRect> ListArea;
        private readonly Vector2 Corner;
        private readonly float CellSize;
        private readonly int CellCountX;
        private readonly int CellCountY;
        private readonly bool[] ArrayCovered;

        public ModelGround(List<PieceTriangle> ListTriangle, Vector2 ModelSize)
        {
            ListArea = new List<LotRect>();
            if (ListTriangle.Count == 0)
            {
                return;
            }

            Corner = new Vector2(float.MaxValue);
            Vector2 FarCorner = new Vector2(float.MinValue);
            foreach (PieceTriangle Face in ListTriangle)
            {
                Corner = Vector2.Min(Corner, GetLowCorner(Face));
                FarCorner = Vector2.Max(FarCorner, GetHighCorner(Face));
            }

            Vector2 Span = FarCorner - Corner;
            CellSize = MathF.Max(Span.X, Span.Y) / CellsAlongLongestSide;
            CellCountX = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Span.X / CellSize)));
            CellCountY = Math.Max(1, Convert.ToInt32(MathF.Ceiling(Span.Y / CellSize)));
            ArrayCovered = new bool[CellCountX * CellCountY];
            foreach (PieceTriangle Face in ListTriangle)
            {
                CoverCells(Face);
            }

            if (GetCoveredCellCount() * CellSize * CellSize < ModelSize.X * ModelSize.Y * FullShare)
            {
                GatherAreas();
            }
        }

        private static Vector2 GetLowCorner(PieceTriangle Face)
        {
            return new Vector2(MathF.Min(Face.A.X, MathF.Min(Face.B.X, Face.C.X)), MathF.Min(Face.A.Y, MathF.Min(Face.B.Y, Face.C.Y)));
        }

        private static Vector2 GetHighCorner(PieceTriangle Face)
        {
            return new Vector2(MathF.Max(Face.A.X, MathF.Max(Face.B.X, Face.C.X)), MathF.Max(Face.A.Y, MathF.Max(Face.B.Y, Face.C.Y)));
        }

        private void CoverCells(PieceTriangle Face)
        {
            Vector2 First = (GetLowCorner(Face) - Corner) / CellSize;
            Vector2 Last = (GetHighCorner(Face) - Corner) / CellSize;
            int LastX = GetCell(Last.X, CellCountX);
            int LastY = GetCell(Last.Y, CellCountY);
            for (int Y = GetCell(First.Y, CellCountY); Y <= LastY; Y++)
            {
                for (int X = GetCell(First.X, CellCountX); X <= LastX; X++)
                {
                    if (!ArrayCovered[Y * CellCountX + X])
                    {
                        ArrayCovered[Y * CellCountX + X] = IsOverCell(Face, Corner + new Vector2(X + 0.5f, Y + 0.5f) * CellSize);
                    }
                }
            }
        }

        // The far side of the model belongs to the last cell.
        private static int GetCell(float DistanceInCells, int CellCount)
        {
            return Math.Min(CellCount - 1, Convert.ToInt32(MathF.Floor(DistanceInCells)));
        }

        // The cell already touches the box around the triangle: only the lines along the sides of the triangle can still part them.
        private bool IsOverCell(PieceTriangle Face, Vector2 Middle)
        {
            Vector2 A = new Vector2(Face.A.X, Face.A.Y) - Middle;
            Vector2 B = new Vector2(Face.B.X, Face.B.Y) - Middle;
            Vector2 C = new Vector2(Face.C.X, Face.C.Y) - Middle;
            return !IsPartedAlong(B - A, A, B, C) && !IsPartedAlong(C - B, A, B, C) && !IsPartedAlong(A - C, A, B, C);
        }

        private bool IsPartedAlong(Vector2 Side, Vector2 A, Vector2 B, Vector2 C)
        {
            Vector2 Across = new Vector2(-Side.Y, Side.X);
            float OnA = Vector2.Dot(Across, A);
            float OnB = Vector2.Dot(Across, B);
            float OnC = Vector2.Dot(Across, C);
            float CellReach = (MathF.Abs(Across.X) + MathF.Abs(Across.Y)) * CellSize * 0.5f;
            return MathF.Min(OnA, MathF.Min(OnB, OnC)) > CellReach || MathF.Max(OnA, MathF.Max(OnB, OnC)) < -CellReach;
        }

        private int GetCoveredCellCount()
        {
            int CoveredCellCount = 0;
            foreach (bool IsCovered in ArrayCovered)
            {
                if (IsCovered)
                {
                    CoveredCellCount++;
                }
            }

            return CoveredCellCount;
        }

        // Each rectangle takes all it can along a row, then all the rows it can. Its cells are then left out of the next ones.
        private void GatherAreas()
        {
            for (int Y = 0; Y < CellCountY; Y++)
            {
                for (int X = 0; X < CellCountX; X++)
                {
                    if (!ArrayCovered[Y * CellCountX + X])
                    {
                        continue;
                    }

                    int Width = 1;
                    while (X + Width < CellCountX && ArrayCovered[Y * CellCountX + X + Width])
                    {
                        Width++;
                    }

                    int Length = 1;
                    while (Y + Length < CellCountY && IsRowCovered(X, Y + Length, Width))
                    {
                        Length++;
                    }

                    for (int R = 0; R < Length; R++)
                    {
                        Array.Clear(ArrayCovered, (Y + R) * CellCountX + X, Width);
                    }

                    Vector2 Half = new Vector2(Width, Length) * CellSize * 0.5f;
                    ListArea.Add(new LotRect(Corner + new Vector2(X, Y) * CellSize + Half, Half, 0f));
                }
            }
        }

        private bool IsRowCovered(int FirstX, int Y, int Width)
        {
            for (int X = FirstX; X < FirstX + Width; X++)
            {
                if (!ArrayCovered[Y * CellCountX + X])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
