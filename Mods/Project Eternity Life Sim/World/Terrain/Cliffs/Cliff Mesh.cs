using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The triangles of one material of a cliff model, at one level of detail, in metres around the model's origin.
    internal sealed class CliffMesh
    {
        internal enum Materials { Rock, Border }

        internal readonly Materials Material;
        internal readonly List<Vector3> ListPosition;
        internal readonly List<Vector3> ListNormal;
        internal readonly List<Vector2> ListTexcoord;
        internal readonly List<Vector3> ListColor;
        internal readonly List<int> ListIndex;

        internal CliffMesh(Materials Material)
        {
            this.Material = Material;
            ListPosition = new List<Vector3>();
            ListNormal = new List<Vector3>();
            ListTexcoord = new List<Vector2>();
            ListColor = new List<Vector3>();
            ListIndex = new List<int>();
        }

        // Adds the rows of this material between two columns of a wall. ColumnStep leaves columns out where fewer are enough.
        internal void AddWall(CliffSurface Surface, int FirstColumn, int LastColumn, int ColumnStep, Vector3 Origin)
        {
            int FirstRow = Surface.RockRow;
            int LastRow = Surface.Rows - 1;
            if (Material == Materials.Border)
            {
                FirstRow = CliffSurface.BorderRow;
                LastRow = Surface.RockRow;
            }

            int RowCount = LastRow - FirstRow + 1;
            int FirstVertex = ListPosition.Count;
            int FirstIndex = ListIndex.Count;
            int Added = 0;
            int Column = FirstColumn;
            bool Ended = false;
            while (!Ended)
            {
                for (int R = FirstRow; R <= LastRow; R++)
                {
                    AddWallPoint(Surface, Column * Surface.Rows + R, Origin);
                }

                if (Added > 0)
                {
                    AddStrip(FirstVertex + (Added - 1) * RowCount, RowCount);
                }

                Added++;
                Ended = Column == LastColumn;
                Column = Math.Min(Column + ColumnStep, LastColumn);
            }

            FaceOutward(FirstIndex);
        }

        private void AddWallPoint(CliffSurface Surface, int Point, Vector3 Origin)
        {
            ListPosition.Add((Surface.ArrayPosition[Point] - Origin) / PracticeMath.UnitsPerMeter);
            ListNormal.Add(Surface.ArrayNormal[Point]);
            ListColor.Add(Surface.ArrayColor[Point]);
            if (Material == Materials.Border)
            {
                ListTexcoord.Add(Surface.GetBorderTexcoord(Point));
            }
            else
            {
                ListTexcoord.Add(Surface.GetRockTexcoord(Point));
            }
        }

        // Joins two neighboring columns.
        private void AddStrip(int FirstVertex, int RowCount)
        {
            for (int R = 0; R + 1 < RowCount; R++)
            {
                int Here = FirstVertex + R;
                int Beside = Here + RowCount;
                ListIndex.Add(Here);
                ListIndex.Add(Beside);
                ListIndex.Add(Here + 1);
                ListIndex.Add(Here + 1);
                ListIndex.Add(Beside);
                ListIndex.Add(Beside + 1);
            }
        }

        // The triangles added since FirstIndex turn the side their normals show.
        private void FaceOutward(int FirstIndex)
        {
            float Agreement = 0f;
            for (int I = FirstIndex; I < ListIndex.Count; I += 3)
            {
                Vector3 First = ListPosition[ListIndex[I]];
                Vector3 Face = Vector3.Cross(ListPosition[ListIndex[I + 1]] - First, ListPosition[ListIndex[I + 2]] - First);
                Agreement += Vector3.Dot(Face, ListNormal[ListIndex[I]]);
            }

            if (Agreement >= 0f)
            {
                return;
            }

            for (int I = FirstIndex; I < ListIndex.Count; I += 3)
            {
                int Second = ListIndex[I + 1];
                ListIndex[I + 1] = ListIndex[I + 2];
                ListIndex[I + 2] = Second;
            }
        }

        // Adds a fallen stone: an uneven ball, flatter than it is wide.
        internal void AddStone(Vector3 Center, float Radius, int Seed, bool Fine)
        {
            Random Dice = new Random(Seed);
            int Sides = 6;
            int Bands = 4;
            if (Fine)
            {
                Sides = 10;
                Bands = 7;
            }

            float Shift = Dice.NextSingle() * 50f;
            float Turn = Dice.NextSingle() * MathHelper.TwoPi;
            float Shade = 0.8f + Dice.NextSingle() * 0.25f;
            Vector2 PictureShift = new Vector2(Dice.NextSingle(), Dice.NextSingle());
            Vector3 Size = new Vector3(0.8f + Dice.NextSingle() * 0.5f, 0.55f + Dice.NextSingle() * 0.3f, 0.8f + Dice.NextSingle() * 0.45f) * Radius;
            int FirstVertex = ListPosition.Count;
            int FirstIndex = ListIndex.Count;
            for (int B = 0; B <= Bands; B++)
            {
                float Drop = MathF.PI * B / Bands;
                for (int S = 0; S <= Sides; S++)
                {
                    float Around = MathHelper.TwoPi * (S % Sides) / Sides;
                    Vector3 Direction = new Vector3(MathF.Sin(Drop) * MathF.Cos(Around), MathF.Cos(Drop), MathF.Sin(Drop) * MathF.Sin(Around));
                    float Swell = 1f + 0.3f * RockNoise.Get(Direction.X * 1.3f + Shift, Direction.Y * 1.3f + Shift, Direction.Z * 1.3f)
                        + 0.14f * RockNoise.Get(Direction.X * 3f + Shift, Direction.Y * 3f, Direction.Z * 3f + Shift);
                    Vector3 Point = Vector3.Transform(Direction * Swell * Size, Matrix.CreateRotationY(Turn));
                    ListPosition.Add(Center + Point);
                    ListNormal.Add(Vector3.Normalize(Vector3.Transform(Direction / Size, Matrix.CreateRotationY(Turn))));
                    ListTexcoord.Add(new Vector2(S * 2.2f * Radius / Sides, B * 1.3f * Radius / Bands) / 1.6f + PictureShift);
                    ListColor.Add(new Vector3(1f, 0.98f, 0.94f) * Math.Clamp(Shade * (0.72f + 0.3f * Direction.Y), 0f, 1f));
                }
            }

            for (int B = 0; B < Bands; B++)
            {
                for (int S = 0; S < Sides; S++)
                {
                    int Here = FirstVertex + B * (Sides + 1) + S;
                    int Below = Here + Sides + 1;
                    if (B > 0)
                    {
                        ListIndex.Add(Here);
                        ListIndex.Add(Here + 1);
                        ListIndex.Add(Below);
                    }
                    if (B + 1 < Bands)
                    {
                        ListIndex.Add(Here + 1);
                        ListIndex.Add(Below + 1);
                        ListIndex.Add(Below);
                    }
                }
            }

            FaceOutward(FirstIndex);
        }
    }
}
