using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The bank along a part of the edge of a river or a lake: the ground from under the water up to dry land, evened out along the edge. The ground's own
    // samples cross the edge of the water in steps. On the bank, that edge is a smooth line.
    internal sealed class WaterBankSurface
    {
        // Where the rows of the bank lie from the edge of the water, in samples of the ground. The first is under the water.
        private static readonly float[] ArrayRowPlace = new float[] { -1.6f, -1.1f, -0.7f, -0.4f, -0.2f, 0f, 0.2f, 0.4f, 0.7f, 1.1f, 1.6f, FarthestRow };
        // How far from the edge of the water the last row lies, in samples of the ground.
        internal const float FarthestRow = 2f;
        // How far over the ground the bank lies, and how far under it its first and last rows go.
        private const float Lift = 4f;
        // At the edge of the water itself, the bank keeps this much of its lift and lies as high as the ground is on average, not over its highest points.
        // Both come back up to LiftReach samples away. Higher there, it would push the water back, and the edge would jump where the far ground takes over
        // without the bank.
        private const float LowestLiftShare = 0.02f;
        private const float LiftReach = 0.7f;
        // How far the bank moves up or down at the most to meet the water right on the edge, in units.
        private const float MostEdgeShift = 2f;
        // How fast the bank goes down under the water at the least. Lifted over a gentle bed, it would come out in front of the edge.
        private const float GentlestBed = 0.02f;
        private const float BuriedDepth = 6f;
        // Lift, BuriedDepth and the highest points a bank lies over are for a ground with samples this far apart or farther. The steps of a finer ground go down
        // with the square of its spacing, so its banks lie closer to it.
        private const float SteppedSpacing = 64f;
        // How many columns the bank takes to go under the ground beside a wall.
        private const int EndColumns = 8;
        private const float SpacingSigma = 10f;
        // Across a narrow tongue of land, or in a sharp bend, the bank stops halfway to the other side. How far along the edge the other side is looked for,
        // in columns.
        private const int OtherSideColumns = 100;
        private const float ShortestReach = 0.1f;
        private const float ReachSigma = 1.5f;
        // How many columns a step of the ground can run along.
        private const int StepColumns = 2;
        // Between two rows, only a ground steeper than this could come out over the bank.
        private const float GentleSlope = 0.6f;

        private readonly CliffGround Ground;
        private readonly WaterBankWalls Walls;
        private readonly WaterEdgeLine Edge;
        private readonly int FirstColumn;
        private readonly int Columns;
        private readonly int Rows;
        private readonly float[] ArraySpacing;
        // How much of its rows the bank keeps at each column, over the land and under the water.
        private readonly float[] ArrayLandReach;
        private readonly float[] ArrayWaterReach;
        // How much of the bank stands at each column, from 0 beside a wall to 1.
        private readonly float[] ArrayStanding;
        // What the bank is missing at each column to be at the level of the water on the edge.
        private readonly float[] ArrayEdgeShift;
        private readonly Vector3[] ArrayPosition;
        private readonly Vector3[] ArrayNormal;
        private readonly Vector4[] ArrayPaint;

        internal WaterBankSurface(CliffGround Ground, WaterBankWalls Walls, WaterEdgeLine Edge, int FirstColumn, int Columns)
        {
            this.Ground = Ground;
            this.Walls = Walls;
            this.Edge = Edge;
            this.FirstColumn = FirstColumn;
            this.Columns = Columns;
            Rows = ArrayRowPlace.Length;
            ArrayPosition = new Vector3[Columns * Rows];
            ArrayNormal = new Vector3[Columns * Rows];
            ArrayPaint = new Vector4[Columns * Rows];
            ArraySpacing = GetSpacings();
            ArrayLandReach = GetReaches(FarthestRow);
            ArrayWaterReach = GetReaches(ArrayRowPlace[0]);
            ArrayStanding = GetStandingShares();
            ArrayEdgeShift = GetEdgeShifts();
            for (int R = 0; R < Rows; R++)
            {
                WriteRow(R);
            }

            WriteNormals();
        }

        private float[] GetSpacings()
        {
            float[] ArrayGroundSpacing = new float[Columns];
            for (int C = 0; C < Columns; C++)
            {
                Vector2 Place = Edge.GetPlace(FirstColumn + C);
                ArrayGroundSpacing[C] = Ground.GetSpacing(Place.X, Place.Y);
            }

            return RowFilter.Blur(ArrayGroundSpacing, SpacingSigma, false);
        }

        // The share of the way to a row, on either side of the edge, that is closer to each column than to the rest of the edge.
        private float[] GetReaches(float RowPlace)
        {
            float[] ArrayMissing = new float[Columns];
            for (int C = 0; C < Columns; C++)
            {
                ArrayMissing[C] = 1f - GetReach(FirstColumn + C, RowPlace * ArraySpacing[C]);
            }

            ArrayMissing = RowFilter.Blur(RowFilter.Highest(ArrayMissing, StepColumns, false), ReachSigma, false);
            for (int C = 0; C < Columns; C++)
            {
                ArrayMissing[C] = Math.Max(ShortestReach, 1f - ArrayMissing[C]);
            }

            return ArrayMissing;
        }

        private float GetReach(int Column, float Distance)
        {
            Vector2 Start = Edge.GetPlace(Column);
            Vector2 Way = Edge.GetOutward(Column) * Distance;
            float Reach = 1f;
            for (int O = Column - OtherSideColumns; O <= Column + OtherSideColumns; O++)
            {
                if (!Edge.HasColumn(O))
                {
                    continue;
                }

                // Past this share of the way, the other column is the closest one.
                Vector2 Across = Edge.GetPlace(O) - Start;
                float Ahead = Vector2.Dot(Across, Way);
                if (Ahead > 0f)
                {
                    Reach = Math.Min(Reach, Across.LengthSquared() / (2f * Ahead));
                }
            }

            return Reach;
        }

        private float[] GetStandingShares()
        {
            float[] ArrayWall = new float[Columns];
            for (int C = 0; C < Columns; C++)
            {
                for (int R = 0; R < Rows; R++)
                {
                    if (Walls.StandAt(GetPlace(C, R)))
                    {
                        ArrayWall[C] = 1f;
                    }
                }
            }

            float[] ArrayNearWall = RowFilter.Blur(RowFilter.Highest(ArrayWall, EndColumns, false), EndColumns * 0.5f, false);
            for (int C = 0; C < Columns; C++)
            {
                ArrayNearWall[C] = (1f - ArrayNearWall[C]) * Edge.GetShare(FirstColumn + C);
            }

            return ArrayNearWall;
        }

        private float[] GetEdgeShifts()
        {
            float[] ArrayGroundHeight = new float[Columns];
            for (int C = 0; C < Columns; C++)
            {
                Vector2 Place = GetPlace(C, 0f);
                ArrayGroundHeight[C] = Ground.GetHeight(Place.X, Place.Y);
            }

            float[] ArrayShift = RowFilter.Blur(ArrayGroundHeight, StepColumns, false);
            for (int C = 0; C < Columns; C++)
            {
                ArrayShift[C] = Math.Clamp(Edge.GetLevel(FirstColumn + C) - ArrayShift[C], -MostEdgeShift, MostEdgeShift);
            }

            return ArrayShift;
        }

        private Vector2 GetPlace(int Column, int Row)
        {
            return GetPlace(Column, ArrayRowPlace[Row]);
        }

        // RowPlace is in samples of the ground from the edge of the water.
        private Vector2 GetPlace(int Column, float RowPlace)
        {
            float Reach = ArrayLandReach[Column];
            if (RowPlace < 0f)
            {
                Reach = ArrayWaterReach[Column];
            }

            return Edge.GetPlace(FirstColumn + Column) + Edge.GetOutward(FirstColumn + Column) * RowPlace * Reach * ArraySpacing[Column];
        }

        // The ground at a row, or halfway to one of the rows beside it when the steps there are higher.
        private float GetHighestGround(int Column, int Row)
        {
            Vector2 Place = GetPlace(Column, Row);
            float Highest = Ground.GetHeight(Place.X, Place.Y);
            for (int R = Math.Max(0, Row - 1); R <= Math.Min(Rows - 1, Row + 1); R++)
            {
                float HalfwayPlace = (ArrayRowPlace[Row] + ArrayRowPlace[R]) * 0.5f;
                Vector2 Halfway = GetPlace(Column, HalfwayPlace);
                float Away = MathF.Abs(HalfwayPlace - ArrayRowPlace[Row]) * ArraySpacing[Column];
                Highest = Math.Max(Highest, Ground.GetHeight(Halfway.X, Halfway.Y) - Away * GentleSlope);
            }

            return Highest;
        }

        // The ground along the row, over its highest points and without its steps. The same goes for its paint.
        private void WriteRow(int Row)
        {
            float[] ArrayGroundHeight = new float[Columns];
            float[] ArrayHighestHeight = new float[Columns];
            float[][] ArrayGroundPaint = new float[4][];
            for (int P = 0; P < ArrayGroundPaint.Length; P++)
            {
                ArrayGroundPaint[P] = new float[Columns];
            }

            for (int C = 0; C < Columns; C++)
            {
                Vector2 Place = GetPlace(C, Row);
                Vector4 Paint = Ground.GetShownPaint(Place.X, Place.Y);
                ArrayGroundHeight[C] = Ground.GetHeight(Place.X, Place.Y);
                ArrayHighestHeight[C] = GetHighestGround(C, Row);
                ArrayGroundPaint[0][C] = Paint.X;
                ArrayGroundPaint[1][C] = Paint.Y;
                ArrayGroundPaint[2][C] = Paint.Z;
                ArrayGroundPaint[3][C] = Paint.W;
            }

            // The steps of the ground are as long as the space between its samples.
            float[] ArrayEven = RowFilter.Blur(RowFilter.Highest(ArrayHighestHeight, StepColumns, false), StepColumns, false);
            float[] ArrayAverage = RowFilter.Blur(ArrayGroundHeight, StepColumns, false);
            for (int P = 0; P < ArrayGroundPaint.Length; P++)
            {
                ArrayGroundPaint[P] = RowFilter.Blur(ArrayGroundPaint[P], StepColumns, false);
            }

            bool IsEdge = Row == 0 || Row == Rows - 1;
            float RaisedShare = Math.Min(1f, MathF.Abs(ArrayRowPlace[Row]) / LiftReach);
            float RowLift = Lift * MathHelper.Lerp(LowestLiftShare, 1f, RaisedShare);
            for (int C = 0; C < Columns; C++)
            {
                Vector2 Place = GetPlace(C, Row);
                float SpacingShare = Math.Min(1f, ArraySpacing[C] / SteppedSpacing);
                float StepShare = SpacingShare * SpacingShare;
                float Buried = ArrayGroundHeight[C] - BuriedDepth * StepShare;
                float Height = Buried;
                if (!IsEdge)
                {
                    float High = MathHelper.Lerp(ArrayAverage[C], ArrayEven[C], StepShare);
                    float Even = MathHelper.Lerp(ArrayAverage[C] + ArrayEdgeShift[C], High, RaisedShare);
                    Even += RowLift * StepShare;
                    if (ArrayRowPlace[Row] < 0f)
                    {
                        Even = Math.Min(Even, Edge.GetLevel(FirstColumn + C) + ArrayRowPlace[Row] * ArrayWaterReach[C] * ArraySpacing[C] * GentlestBed);
                    }

                    Height = MathHelper.Lerp(Buried, Even, ArrayStanding[C]);
                }

                ArrayPosition[C * Rows + Row] = new Vector3(Place.X, Height, Place.Y);
                ArrayPaint[C * Rows + Row] = new Vector4(ArrayGroundPaint[0][C], ArrayGroundPaint[1][C], ArrayGroundPaint[2][C], ArrayGroundPaint[3][C]);
            }
        }

        private void WriteNormals()
        {
            for (int C = 0; C < Columns; C++)
            {
                for (int R = 0; R < Rows; R++)
                {
                    Vector3 Along = ArrayPosition[Math.Min(Columns - 1, C + 1) * Rows + R] - ArrayPosition[Math.Max(0, C - 1) * Rows + R];
                    Vector3 Across = ArrayPosition[C * Rows + Math.Clamp(R + 1, 2, Rows - 2)] - ArrayPosition[C * Rows + Math.Clamp(R - 1, 1, Rows - 3)];
                    Vector3 Normal = Vector3.Cross(Along, Across);
                    if (Normal.Y < 0f)
                    {
                        Normal = -Normal;
                    }

                    // Where the bank meets dry land, it takes the light of the ground, so no line shows between them.
                    Vector3 Position = ArrayPosition[C * Rows + R];
                    float GroundShare = Math.Max(1f - ArrayStanding[C], RowFilter.Ease((ArrayRowPlace[R] - 0.7f) / 0.9f));
                    ArrayNormal[C * Rows + R] = Vector3.Normalize(Vector3.Lerp(Vector3.Normalize(Normal), Ground.GetNormal(Position.X, Position.Z), GroundShare));
                }
            }
        }

        internal bool IsStanding(int Column)
        {
            return ArrayStanding[Column] > 0.01f;
        }

        // The bank between two columns, over the chunk that starts at Corner.
        internal GroundStrip GetStrip(int StripFirstColumn, int StripLastColumn, Vector3 Corner, float ChunkSize)
        {
            GroundStripCut Cut = new GroundStripCut(Corner, ChunkSize);
            for (int C = StripFirstColumn; C < StripLastColumn; C++)
            {
                for (int R = 0; R < Rows - 1; R++)
                {
                    AddFace(Cut, C * Rows + R, C * Rows + R + 1, (C + 1) * Rows + R);
                    AddFace(Cut, C * Rows + R + 1, (C + 1) * Rows + R + 1, (C + 1) * Rows + R);
                }
            }

            return Cut.GetStrip();
        }

        // Every bank faces up: with the land on the left, the rows go the other way.
        private void AddFace(GroundStripCut Cut, int First, int Second, int Third)
        {
            if (Edge.Side > 0f)
            {
                Cut.AddFace(GetVertex(First), GetVertex(Third), GetVertex(Second));
            }
            else
            {
                Cut.AddFace(GetVertex(First), GetVertex(Second), GetVertex(Third));
            }
        }

        private HeightVertex GetVertex(int Point)
        {
            return new HeightVertex(ArrayPosition[Point], ArrayNormal[Point], ArrayPaint[Point]);
        }
    }
}
