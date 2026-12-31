using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rim of an island in the open sky and the rock under it, as a mountain hung upside down: grass that curls over the edge, then ledges and ridges down to a few points.
    // Columns go around the island, rows from the ground inside the rim down to the lowest point. Points are in the floor's units, with the height in Y.
    public sealed class IslandRock
    {
        const float Meter = PracticeMath.UnitsPerMeter;
        const float CellMeters = DungeonKit.CellSize / Meter;
        // How far apart the columns are at the rim, in meters.
        const float ColumnMeters = 0.55f;
        public const int LevelCount = 3;
        // The rows of the ground, by how far they lie inside the rim, and how far over it, in meters. The first one is under the ground, which goes on from there.
        static readonly float[] ArrayGroundInside = new float[] { 1.9f, 1.25f, 0.7f, 0.25f, 0f };
        static readonly float[] ArrayGroundLift = new float[] { -0.05f, 0.012f, 0.02f, 0.01f, -0.05f };
        // The grass that hangs over the edge, by how far out and how far down it goes.
        static readonly float[] ArrayFringeOut = new float[] { 0.13f, 0.16f, 0.08f };
        static readonly float[] ArrayFringeDrop = new float[] { 0.16f, 0.4f, 0.72f };
        const int RockRows = 34;
        // How deep the rock goes under an island, as a share of its reach, at least and at most.
        const float LeastDepth = 0.7f;
        const float MostDepth = 1.05f;

        // Row by row.
        public readonly HeightVertex[] ArrayVertex;
        // For each level of detail.
        public readonly List<int[]> ListIndex;
        public readonly BoundingBox Bounds;
        readonly SkyLand Ground;
        readonly SkyIsland Island;
        readonly float Seed;
        readonly int Columns;
        readonly int Rows;

        public IslandRock(SkyLand Ground, SkyIsland Island, int Hash)
        {
            this.Ground = Ground;
            this.Island = Island;
            Seed = Hash % 1024;
            // Every level takes a whole number of columns.
            Columns = Math.Max(24, Convert.ToInt32(Island.Reach * CellMeters * MathHelper.TwoPi / ColumnMeters / 12f)) * 12;
            Rows = ArrayGroundInside.Length + ArrayFringeOut.Length + RockRows;
            Vector3[] ArrayPosition = new Vector3[Columns * Rows];
            Parallel.For(0, Columns, delegate (int Column)
            {
                PlaceColumn(ArrayPosition, Column);
            });
            Vector3[] ArrayNormal = GetNormals(ArrayPosition);
            ArrayVertex = new HeightVertex[ArrayPosition.Length];
            Parallel.For(0, Rows, delegate (int Row)
            {
                for (int C = 0; C < Columns; C++)
                {
                    int Point = Row * Columns + C;
                    ArrayVertex[Point] = CreateVertex(ArrayPosition[Point], ArrayNormal[Point], Row);
                }
            });
            ListIndex = new List<int[]>();
            for (int L = 0; L < LevelCount; L++)
            {
                ListIndex.Add(GetTriangles(1 << L));
            }

            Bounds = BoundingBox.CreateFromPoints(ArrayPosition);
        }

        void PlaceColumn(Vector3[] ArrayPosition, int Column)
        {
            float Angle = MathHelper.TwoPi * Column / Columns;
            Vector2 Outward = new Vector2(MathF.Cos(Angle), MathF.Sin(Angle));
            Vector2 Center = Island.Center * CellMeters;
            float Rim = Island.GetRim(Outward) * CellMeters;
            float RimHeight = Ground.GetHeight((Center.X + Outward.X * Rim) * Meter, (Center.Y + Outward.Y * Rim) * Meter) / Meter;
            int Row = 0;
            for (int G = 0; G < ArrayGroundInside.Length; G++)
            {
                Vector2 Point = Center + Outward * (Rim - ArrayGroundInside[G]);
                float Height = Ground.GetHeight(Point.X * Meter, Point.Y * Meter) / Meter + ArrayGroundLift[G];
                ArrayPosition[Row * Columns + Column] = new Vector3(Point.X, Height, Point.Y) * Meter;
                Row++;
            }

            // The fringe hangs lower here and there.
            float Hang = 1f + GetNoise(Center + Outward * Rim, 0f, 1.7f) * 0.45f;
            for (int F = 0; F < ArrayFringeOut.Length; F++)
            {
                Vector2 Point = Center + Outward * (Rim + ArrayFringeOut[F]);
                ArrayPosition[Row * Columns + Column] = new Vector3(Point.X, RimHeight - ArrayFringeDrop[F] * Hang, Point.Y) * Meter;
                Row++;
            }

            float Top = RimHeight - ArrayFringeDrop[ArrayFringeDrop.Length - 1] * Hang;
            for (int R = 0; R < RockRows; R++)
            {
                ArrayPosition[Row * Columns + Column] = GetRockPoint(Center, Outward, Rim, Top, (R + 1f) / RockRows) * Meter;
                Row++;
            }
        }

        // A point of the rock, from 0 at its top to 1 under the middle of the island, in meters.
        Vector3 GetRockPoint(Vector2 Center, Vector2 Outward, float Rim, float Top, float Share)
        {
            // Most rows are on the cliff under the rim, which falls nearly straight.
            float Inward = MathF.Pow(Share, 1.7f);
            Vector2 Across = Center + Outward * Rim * (1f - Inward);
            float Depth = GetDepth(Across, Inward, Rim);
            Vector3 Point = new Vector3(Across.X, Top - Depth, Across.Y);
            // Boulders and cracks push it out and in, less near the grass and where the columns meet.
            float Rough = Fade(Share, 0f, 0.09f) * MathF.Min(1f, Rim * (1f - Inward) / 5f);
            float Push = GetRockNoise(Point, 9.5f) * 2.3f + GetRockNoise(Point, 4.3f) * 1.35f + GetRockNoise(Point, 1.9f) * 0.6f + GetRockNoise(Point, 0.9f) * 0.24f;
            // Ledges on the cliff, that rise and fall and stop here and there.
            float Layer = (Depth + GetNoise(Across, 40f, 11f) * 2.2f) / 2.7f;
            float Ledge = Fade(Layer - MathF.Floor(Layer), 0.1f, 0.6f) - 0.5f;
            Push += Ledge * 1.25f * (1f - Fade(Inward, 0.25f, 0.6f)) * Fade(GetNoise(Across, 90f, 14f), -0.45f, 0.25f);
            Vector3 PushDirection = Vector3.Normalize(new Vector3(Outward.X, -MathHelper.Lerp(0.25f, 1.6f, Fade(Inward, 0.1f, 0.6f)), Outward.Y));
            return Point + PushDirection * Push * Rough;
        }

        // How far under its top the rock goes there, in meters: a cliff, then a mountain upside down whose peaks and valleys have nothing to do with its middle.
        float GetDepth(Vector2 Across, float Inward, float Rim)
        {
            float Reach = Island.Reach * CellMeters;
            float Deepest = Reach * MathHelper.Lerp(LeastDepth, MostDepth, 0.5f + 0.5f * LandNoise.Get(Seed + 0.5f, 3.5f));
            float Cliff = MathHelper.Lerp(1.6f, 5.6f, 0.5f + 0.5f * GetNoise(Across, 20f, 10f)) * Fade(Inward, -0.03f, 0.055f) * 1.05f;
            float Wide = 1f - MathF.Abs(GetNoise(Across, 60f, 15f));
            float Narrow = 1f - MathF.Abs(GetNoise(Across, 120f, 6.3f));
            float Peaks = 0.3f + Wide * Wide * 0.75f + Narrow * Narrow * 0.26f * Wide;
            float Slope = MathF.Pow(MathHelper.Clamp((Inward - 0.03f) / 0.97f, 0f, 1f), 0.86f);
            return Cliff + (Deepest - 4.5f) * Slope * MathHelper.Lerp(Peaks, 1f, Fade(Inward, 0.86f, 1f) * 0.35f);
        }

        float GetNoise(Vector2 Point, float Shift, float Length)
        {
            return LandNoise.Get(Point.X / Length + Seed + Shift, Point.Y / Length);
        }

        float GetRockNoise(Vector3 Point, float Length)
        {
            return RockNoise.Get(Point.X / Length + Seed, Point.Y / Length, Point.Z / Length);
        }

        Vector3[] GetNormals(Vector3[] ArrayPosition)
        {
            Vector3[] ArrayNormal = new Vector3[ArrayPosition.Length];
            Parallel.For(0, Rows, delegate (int Row)
            {
                int Above = Math.Max(0, Row - 1) * Columns;
                int Below = Math.Min(Rows - 1, Row + 1) * Columns;
                for (int C = 0; C < Columns; C++)
                {
                    Vector3 Along = ArrayPosition[Row * Columns + (C + 1) % Columns] - ArrayPosition[Row * Columns + (C + Columns - 1) % Columns];
                    Vector3 Down = ArrayPosition[Below + C] - ArrayPosition[Above + C];
                    Vector3 Normal = Vector3.Cross(Along, Down);
                    if (Normal.LengthSquared() < 0.0001f)
                    {
                        Normal = Vector3.Down;
                    }

                    ArrayNormal[Row * Columns + C] = Vector3.Normalize(Normal);
                }
            });
            return ArrayNormal;
        }

        HeightVertex CreateVertex(Vector3 Position, Vector3 Normal, int Row)
        {
            Vector4 Paint = Ground.GetPaint(Position.X, Position.Z, Position.Y, 0f);
            if (Row >= ArrayGroundInside.Length)
            {
                // The grass gives way to the rock over the fringe, and comes back on the ledges near the top.
                int Fringe = Row - ArrayGroundInside.Length;
                float Grass = 1f - Fade(Fringe, -0.5f, ArrayFringeOut.Length - 0.2f);
                float Depth = Convert.ToSingle(Fringe - ArrayFringeOut.Length) / RockRows;
                Grass = MathF.Max(Grass, Fade(Normal.Y, 0.22f, 0.55f) * (1f - Fade(Depth, 0.25f, 0.6f)) * 0.9f);
                Paint = new Vector4(Grass, 0f, 1f - Grass, 0f);
            }

            return new HeightVertex(Position, Normal, Paint);
        }

        // One column out of ColumnStep, and as many rows of the rock.
        int[] GetTriangles(int ColumnStep)
        {
            List<int> ListRow = new List<int>();
            int FirstRock = ArrayGroundInside.Length + ArrayFringeOut.Length;
            for (int R = 0; R < Rows; R++)
            {
                if (R < FirstRock || (R - FirstRock) % ColumnStep == ColumnStep - 1 || R == Rows - 1)
                {
                    ListRow.Add(R);
                }
            }

            List<int> ListCorner = new List<int>();
            for (int R = 0; R + 1 < ListRow.Count; R++)
            {
                for (int C = 0; C < Columns; C += ColumnStep)
                {
                    int NextColumn = (C + ColumnStep) % Columns;
                    int A = ListRow[R] * Columns + C;
                    int B = ListRow[R] * Columns + NextColumn;
                    int D = ListRow[R + 1] * Columns + C;
                    int E = ListRow[R + 1] * Columns + NextColumn;
                    ListCorner.Add(A);
                    ListCorner.Add(B);
                    ListCorner.Add(D);
                    ListCorner.Add(B);
                    ListCorner.Add(E);
                    ListCorner.Add(D);
                }
            }

            return ListCorner.ToArray();
        }

        static float Fade(float Value, float Start, float End)
        {
            return MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((Value - Start) / (End - Start), 0f, 1f));
        }
    }
}
