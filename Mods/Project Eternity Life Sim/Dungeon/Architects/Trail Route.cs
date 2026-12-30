using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the way people beat from one place in the open to another: it winds a little, goes around what stands there, and follows the trails already beaten where it can.
    public sealed class TrailRoute
    {
        const int EdgeCells = 2;
        // How many cells apart the ground goes from easy to hard, and how much harder it gets.
        const float GrainCells = 9f;
        const float GrainCost = 5f;
        const float BeatenCost = 0.35f;
        const float RockCost = 16f;
        const float BesideRockCost = 1.5f;

        static readonly Point[] ArrayStep = new Point[]
        {
            new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0), new Point(1, -1), new Point(1, 1), new Point(-1, 1), new Point(-1, -1),
        };

        readonly DungeonFloor Floor;
        // Moves the easy ground around.
        readonly Vector2 Drift;
        readonly List<Point> ListCell;

        public TrailRoute(DungeonFloor Floor, Point Start, Point End, int Seed)
        {
            this.Floor = Floor;
            Drift = new Vector2(Seed % 4096, Seed / 4096 % 4096);
            ListCell = FindCells(Start, End);
        }

        // Every cell from one end to the other.
        public List<Point> GetCells()
        {
            return ListCell;
        }

        List<Point> FindCells(Point Start, Point End)
        {
            float[] ArrayCost = new float[Floor.Cells.Length];
            int[] ArrayPrevious = new int[Floor.Cells.Length];
            Array.Fill(ArrayCost, float.MaxValue);
            Array.Fill(ArrayPrevious, -1);
            PriorityQueue<Point, float> ListReached = new PriorityQueue<Point, float>();
            ArrayCost[GetIndex(Start)] = 0f;
            ListReached.Enqueue(Start, 0f);
            while (ListReached.TryDequeue(out Point Reached, out float Cost) && Reached != End)
            {
                foreach (Point Step in ArrayStep)
                {
                    Point NextCell = Reached + Step;
                    if (!IsFree(NextCell) || !IsStraight(Reached, Step))
                    {
                        continue;
                    }

                    float NextCost = ArrayCost[GetIndex(Reached)] + GetCellCost(NextCell) * Step.ToVector2().Length();
                    if (NextCost < ArrayCost[GetIndex(NextCell)])
                    {
                        ArrayCost[GetIndex(NextCell)] = NextCost;
                        ArrayPrevious[GetIndex(NextCell)] = GetIndex(Reached);
                        ListReached.Enqueue(NextCell, NextCost);
                    }
                }
            }

            List<Point> ListTrailCell = new List<Point>();
            for (int C = GetIndex(End); C >= 0; C = ArrayPrevious[C])
            {
                Point TrailCell = new Point(C % Floor.Width, C / Floor.Width);
                // Across a corner, one of the two cells beside the step joins its ends.
                if (ListTrailCell.Count > 0 && ListTrailCell[ListTrailCell.Count - 1].X != TrailCell.X && ListTrailCell[ListTrailCell.Count - 1].Y != TrailCell.Y)
                {
                    ListTrailCell.Add(new Point(TrailCell.X, ListTrailCell[ListTrailCell.Count - 1].Y));
                }

                ListTrailCell.Add(TrailCell);
            }

            return ListTrailCell;
        }

        // A step across a corner needs open ground on both sides: people don't squeeze between two rocks.
        bool IsStraight(Point Cell, Point Step)
        {
            if (Step.X == 0 || Step.Y == 0)
            {
                return true;
            }

            return !Floor.IsSolid(Cell.X + Step.X, Cell.Y) && !Floor.IsSolid(Cell.X, Cell.Y + Step.Y) && !Floor.IsSolid(Cell.X + Step.X, Cell.Y + Step.Y);
        }

        float GetCellCost(Point Cell)
        {
            DungeonCell TrailCell = Floor.At(Cell.X, Cell.Y);
            if (!TrailCell.Walkable())
            {
                return RockCost;
            }

            if (TrailCell.Reserved)
            {
                return BeatenCost;
            }

            float Cost = 1f + (LandNoise.Get(Cell.X / GrainCells + Drift.X, Cell.Y / GrainCells + Drift.Y) + 1f) * 0.5f * GrainCost;
            foreach (Point Step in ArrayStep)
            {
                if (Floor.IsSolid(Cell.X + Step.X, Cell.Y + Step.Y))
                {
                    return Cost + BesideRockCost;
                }
            }

            return Cost;
        }

        bool IsFree(Point Cell)
        {
            bool IsInFloor = Cell.X >= EdgeCells && Cell.Y >= EdgeCells && Cell.X < Floor.Width - EdgeCells && Cell.Y < Floor.Height - EdgeCells;
            return IsInFloor && !Floor.SetKeptCell.Contains(Floor.At(Cell.X, Cell.Y)) && Floor.At(Cell.X, Cell.Y).Role != DungeonRole.Sea;
        }

        int GetIndex(Point Cell)
        {
            return Cell.Y * Floor.Width + Cell.X;
        }
    }
}
