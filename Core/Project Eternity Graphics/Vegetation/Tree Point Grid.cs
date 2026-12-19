using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // Points of a tree sorted into cells, each with the number of the part it belongs to, to find the part nearest to a place.
    public sealed class TreePointGrid
    {
        const int CellsPerSide = 32;

        readonly List<Vector3> ListPoints;
        readonly List<int> ListOwners;
        readonly List<int>[] ArrayCells;
        readonly Vector3 Minimum;
        readonly Vector3 CellSize;

        public TreePointGrid(List<Vector3> ListPoints, List<int> ListOwners)
        {
            this.ListPoints = ListPoints;
            this.ListOwners = ListOwners;
            ArrayCells = new List<int>[CellsPerSide * CellsPerSide * CellsPerSide];
            Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (Vector3 Point in ListPoints)
            {
                Minimum = Vector3.Min(Minimum, Point);
                Maximum = Vector3.Max(Maximum, Point);
            }
            CellSize = Vector3.Max((Maximum - Minimum) / CellsPerSide, new Vector3(0.0001f));
            for (int P = 0; P < ListPoints.Count; P++)
            {
                int Cell = GetCellIndex(GetCell(ListPoints[P]));
                if (ArrayCells[Cell] == null)
                {
                    ArrayCells[Cell] = new List<int>();
                }
                ArrayCells[Cell].Add(P);
            }
        }

        // The owner of the point nearest to Place, searched ring by ring until no closer cell remains.
        public int GetNearestOwner(Vector3 Place)
        {
            TreeGridCell Center = GetCell(Place);
            float BestDistance = float.MaxValue;
            int BestOwner = -1;
            float SmallestCell = Math.Min(CellSize.X, Math.Min(CellSize.Y, CellSize.Z));
            for (int R = 0; R < CellsPerSide; R++)
            {
                if (BestOwner >= 0 && (R - 1) * SmallestCell > MathF.Sqrt(BestDistance))
                {
                    break;
                }

                for (int X = Center.X - R; X <= Center.X + R; X++)
                {
                    for (int Y = Center.Y - R; Y <= Center.Y + R; Y++)
                    {
                        // Inside the ring's faces only its two Z ends are new.
                        int ZStep = 1;
                        if (R > 0 && Math.Abs(X - Center.X) != R && Math.Abs(Y - Center.Y) != R)
                        {
                            ZStep = R * 2;
                        }

                        for (int Z = Center.Z - R; Z <= Center.Z + R; Z += ZStep)
                        {
                            if (X < 0 || Y < 0 || Z < 0 || X >= CellsPerSide || Y >= CellsPerSide || Z >= CellsPerSide)
                            {
                                continue;
                            }

                            List<int> ListCellPoints = ArrayCells[GetCellIndex(new TreeGridCell(X, Y, Z))];
                            if (ListCellPoints == null)
                            {
                                continue;
                            }

                            foreach (int PointIndex in ListCellPoints)
                            {
                                float Distance = Vector3.DistanceSquared(ListPoints[PointIndex], Place);
                                if (Distance < BestDistance)
                                {
                                    BestDistance = Distance;
                                    BestOwner = ListOwners[PointIndex];
                                }
                            }
                        }
                    }
                }
            }
            return BestOwner;
        }

        TreeGridCell GetCell(Vector3 Place)
        {
            Vector3 Local = (Place - Minimum) / CellSize;
            return new TreeGridCell(GetAxisCell(Local.X), GetAxisCell(Local.Y), GetAxisCell(Local.Z));
        }

        static int GetAxisCell(float Local)
        {
            return Math.Clamp(Convert.ToInt32(MathF.Floor(Local)), 0, CellsPerSide - 1);
        }

        static int GetCellIndex(TreeGridCell Cell)
        {
            return (Cell.X * CellsPerSide + Cell.Y) * CellsPerSide + Cell.Z;
        }
    }
}
