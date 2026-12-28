using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How far each point of a floor and of the land around it is from the nearest cell of some kind, in meters. It is 0 on those cells.
    public sealed class CellDistances
    {
        const float CellMeters = DungeonKit.CellSize / PracticeMath.UnitsPerMeter;
        // How many cells around the floor are measured one by one. Farther, the distance goes on from there.
        const int BorderCells = 16;

        readonly int Width;
        readonly int Height;
        readonly float[] ArrayDistance;

        public CellDistances(DungeonFloor Floor, HashSet<DungeonCell> SetNearCell)
        {
            Width = Floor.Width + BorderCells * 2;
            Height = Floor.Height + BorderCells * 2;
            ArrayDistance = new float[Width * Height];
            Array.Fill(ArrayDistance, float.MaxValue);
            foreach (DungeonCell NearCell in SetNearCell)
            {
                ArrayDistance[(NearCell.Y + BorderCells) * Width + NearCell.X + BorderCells] = 0f;
            }

            // Once from the top left corner and once from the bottom right one, each cell takes the shortest way through a cell already measured.
            for (int Y = 0; Y < Height; Y++)
            {
                for (int X = 0; X < Width; X++)
                {
                    Measure(X, Y, -1);
                }
            }

            for (int Y = Height - 1; Y >= 0; Y--)
            {
                for (int X = Width - 1; X >= 0; X--)
                {
                    Measure(X, Y, 1);
                }
            }
        }

        void Measure(int X, int Y, int Step)
        {
            const float DiagonalMeters = CellMeters * 1.4142f;
            Shorten(X, Y, X + Step, Y, CellMeters);
            Shorten(X, Y, X, Y + Step, CellMeters);
            Shorten(X, Y, X + Step, Y + Step, DiagonalMeters);
            Shorten(X, Y, X - Step, Y + Step, DiagonalMeters);
        }

        void Shorten(int X, int Y, int NextX, int NextY, float Meters)
        {
            if (NextX >= 0 && NextY >= 0 && NextX < Width && NextY < Height)
            {
                ArrayDistance[Y * Width + X] = MathF.Min(ArrayDistance[Y * Width + X], ArrayDistance[NextY * Width + NextX] + Meters);
            }
        }

        // The point is in the floor's units.
        public float Get(float X, float Y)
        {
            float Column = X / DungeonKit.CellSize + BorderCells - 0.5f;
            float Row = Y / DungeonKit.CellSize + BorderCells - 0.5f;
            float NearColumn = MathHelper.Clamp(Column, 0f, Width - 1.001f);
            float NearRow = MathHelper.Clamp(Row, 0f, Height - 1.001f);
            int FirstColumn = Convert.ToInt32(MathF.Floor(NearColumn));
            int FirstRow = Convert.ToInt32(MathF.Floor(NearRow));
            int Corner = FirstRow * Width + FirstColumn;
            float Top = MathHelper.Lerp(ArrayDistance[Corner], ArrayDistance[Corner + 1], NearColumn - FirstColumn);
            float Bottom = MathHelper.Lerp(ArrayDistance[Corner + Width], ArrayDistance[Corner + Width + 1], NearColumn - FirstColumn);
            return MathHelper.Lerp(Top, Bottom, NearRow - FirstRow) + new Vector2(Column - NearColumn, Row - NearRow).Length() * CellMeters;
        }
    }
}
