using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The leaf exposure the full level of a tree baked, looked up by place: a lighter level's cards that picture the full level's leaves
    // take the mean exposure of the leaves around each of their corners, so the tree keeps its shading when it changes level.
    sealed class FoliageExposureTransfer
    {
        readonly float CellSize;
        readonly Dictionary<long, List<int>> DicLeafVerticesByCell;
        readonly List<Vector3> ListPositions;
        readonly List<float> ListExposure;
        readonly float MeanExposure;

        public FoliageExposureTransfer(List<Vector3> ListPositions, List<float> ListExposure, float CellSize)
        {
            this.ListPositions = ListPositions;
            this.ListExposure = ListExposure;
            this.CellSize = Math.Max(CellSize, 0.0001f);
            DicLeafVerticesByCell = new Dictionary<long, List<int>>();
            float ExposureSum = 0f;
            for (int V = 0; V < ListPositions.Count; V++)
            {
                long Cell = GetCell(ListPositions[V], 0, 0, 0);
                List<int> ListCellVertices;
                if (!DicLeafVerticesByCell.TryGetValue(Cell, out ListCellVertices))
                {
                    ListCellVertices = new List<int>();
                    DicLeafVerticesByCell.Add(Cell, ListCellVertices);
                }
                ListCellVertices.Add(V);
                ExposureSum += ListExposure[V];
            }
            MeanExposure = 1f;
            if (ListPositions.Count > 0)
            {
                MeanExposure = ExposureSum / ListPositions.Count;
            }
        }

        // The mean exposure of the leaves within a cell of Position, nearer ones weighing more, or of the whole tree when none are.
        public float GetExposure(Vector3 Position)
        {
            float WeightSum = 0f;
            float ExposureSum = 0f;
            for (int X = -1; X <= 1; X++)
            {
                for (int Y = -1; Y <= 1; Y++)
                {
                    for (int Z = -1; Z <= 1; Z++)
                    {
                        List<int> ListCellVertices;
                        if (!DicLeafVerticesByCell.TryGetValue(GetCell(Position, X, Y, Z), out ListCellVertices))
                        {
                            continue;
                        }

                        foreach (int LeafVertex in ListCellVertices)
                        {
                            float Distance = Vector3.Distance(ListPositions[LeafVertex], Position);
                            if (Distance >= CellSize)
                            {
                                continue;
                            }

                            float Weight = 1f - Distance / CellSize;
                            WeightSum += Weight;
                            ExposureSum += ListExposure[LeafVertex] * Weight;
                        }
                    }
                }
            }

            if (WeightSum <= 0f)
            {
                return MeanExposure;
            }
            return ExposureSum / WeightSum;
        }

        long GetCell(Vector3 Position, int OffsetX, int OffsetY, int OffsetZ)
        {
            long X = Convert.ToInt64(Math.Floor(Position.X / CellSize)) + OffsetX + 1048576;
            long Y = Convert.ToInt64(Math.Floor(Position.Y / CellSize)) + OffsetY + 1048576;
            long Z = Convert.ToInt64(Math.Floor(Position.Z / CellSize)) + OffsetZ + 1048576;
            return (X << 42) | (Y << 21) | Z;
        }
    }
}
