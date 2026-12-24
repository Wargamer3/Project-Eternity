using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cells of a cave: a round one whose edge swells and draws in all around, without any nook too narrow to stand in, all in one piece.
    public sealed class CavernRoomShape
    {
        // How far the edge stands from the middle, for a place that reaches 1, and how much each wave moves it. A wave turns this many times around the cave.
        const float EdgeReach = 0.85f;
        const float SmallestReach = 0.45f;
        const int FirstWave = 2;
        const int WaveCount = 4;
        const float WaveReach = 0.24f;
        const int SmoothingCount = 2;

        static readonly Point[] ArraySide = new Point[] { new Point(0, -1), new Point(1, 0), new Point(0, 1), new Point(-1, 0) };

        readonly Rectangle Place;
        readonly float[] ArrayWaveStart;
        readonly HashSet<Point> SetCell;

        public CavernRoomShape(Rectangle Place, Random Dice)
        {
            this.Place = Place;
            ArrayWaveStart = new float[WaveCount];
            SetCell = new HashSet<Point>();
            for (int W = 0; W < WaveCount; W++)
            {
                ArrayWaveStart[W] = Convert.ToSingle(Dice.NextDouble()) * MathHelper.TwoPi;
            }

            for (int Y = Place.Top; Y < Place.Bottom; Y++)
            {
                for (int X = Place.Left; X < Place.Right; X++)
                {
                    if (IsInside(X, Y))
                    {
                        SetCell.Add(new Point(X, Y));
                    }
                }
            }

            for (int S = 0; S < SmoothingCount; S++)
            {
                Smooth();
            }
        }

        // The cells that hold together with the middle one.
        public List<Point> GetCells()
        {
            List<Point> ListCell = new List<Point>();
            HashSet<Point> SetReached = new HashSet<Point>();
            SetReached.Add(Place.Center);
            ListCell.Add(Place.Center);
            for (int C = 0; C < ListCell.Count; C++)
            {
                foreach (Point Side in ArraySide)
                {
                    Point NextCell = ListCell[C] + Side;
                    if (SetCell.Contains(NextCell) && SetReached.Add(NextCell))
                    {
                        ListCell.Add(NextCell);
                    }
                }
            }

            return ListCell;
        }

        bool IsInside(int X, int Y)
        {
            // Always clear around the middle, where the stairs go.
            if (Math.Abs(X - Place.Center.X) <= 1 && Math.Abs(Y - Place.Center.Y) <= 1)
            {
                return true;
            }

            Vector2 HalfSize = new Vector2(Place.Width, Place.Height) * 0.5f;
            Vector2 Offset = (new Vector2(X + 0.5f - Place.Left, Y + 0.5f - Place.Top) - HalfSize) / HalfSize;
            float Turn = MathF.Atan2(Offset.Y, Offset.X);
            float Reach = EdgeReach;
            for (int W = 0; W < WaveCount; W++)
            {
                Reach += MathF.Sin(Turn * (FirstWave + W) + ArrayWaveStart[W]) * WaveReach / (W + 1);
            }

            return Offset.Length() < MathF.Max(SmallestReach, Reach);
        }

        // Takes away the cells that only hold by one side, and digs the ones closed in on three.
        void Smooth()
        {
            List<Point> ListDug = new List<Point>();
            List<Point> ListFilled = new List<Point>();
            for (int Y = Place.Top; Y < Place.Bottom; Y++)
            {
                for (int X = Place.Left; X < Place.Right; X++)
                {
                    Point Cell = new Point(X, Y);
                    int OpenSideCount = 0;
                    foreach (Point Side in ArraySide)
                    {
                        if (SetCell.Contains(Cell + Side))
                        {
                            OpenSideCount++;
                        }
                    }

                    if (OpenSideCount >= 3)
                    {
                        ListDug.Add(Cell);
                    }
                    else if (OpenSideCount <= 1 && Cell != Place.Center)
                    {
                        ListFilled.Add(Cell);
                    }
                }
            }

            SetCell.UnionWith(ListDug);
            SetCell.ExceptWith(ListFilled);
        }
    }
}
