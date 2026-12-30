using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The rock wall of a cliff line at one level of detail, in columns along the line and rows down the wall: a strip of grass that leads from the
    // ground to the edge, a metre of rock with grass hanging over it, then bare rock down to the foot.
    internal sealed class CliffSurface
    {
        private const float Meter = PracticeMath.UnitsPerMeter;
        // The rock's picture repeats after this many metres, and its grassy border is this high.
        private const float RockSpan = 4f;
        private const float BorderHeight = 1f;
        private const float SlopeMargin = 5f;
        // This far over the ground, in units, the strip no longer looks like the ground under it.
        private const float SeamHeight = 1.6f;
        // How far the strip stands over the ground, and how much lower it may be than the edge for each metre from it, in units.
        private const float GrassClearance = 1.8f;
        private const float GrassFall = 2.2f;
        // The ground under the strip is read this often, in metres.
        private const float GrassStep = 0.15f;
        private const float ColumnWidth = 0.5f;
        // The strip fades into the ground over about twice this many columns.
        private const int EndColumns = 6;
        // The ground's grid leaves notches where a bank crosses it at a slant. The wall passes in front of them: it follows the furthest ground this many
        // columns on each side, smoothed over about twice EvenColumns, and stands at most LongestPush metres before its own ground.
        private const int OuterColumns = 14;
        private const float EvenColumns = 6f;
        private const float LongestPush = 1.5f;
        // The rows of the strip of grass, by how far they lie before the edge, in metres. It starts behind the last sample of the ground before the slope,
        // which can be a whole square away.
        private static readonly float[] ArrayGrassReach = new float[] { -3.8f, -3.1f, -2.45f, -1.85f, -1.25f, -0.62f, -0.03f };
        // The steps a column of the ground is read in, down the wall.
        private const int WallRows = 17;
        // The rows of the grassy border and of the bare rock, by level of detail.
        private static readonly int[] ArrayBorderRows = new int[] { 5, 3, 2 };
        private static readonly int[] ArrayRockRows = new int[] { 13, 7, 4 };

        internal readonly int Columns;
        internal readonly int Rows;
        // The row where the bare rock starts. The grassy border ends there, and starts at the last row of the grass.
        internal readonly int RockRow;
        internal const int BorderRow = 6;
        internal readonly Vector3[] ArrayPosition;
        internal readonly Vector3[] ArrayNormal;
        internal readonly Vector3[] ArrayColor;
        // How far along the line and down from the edge each point lies, in metres.
        internal readonly float[] ArrayAlong;
        internal readonly float[] ArrayDown;

        private readonly CliffLine Bank;
        private readonly CliffGround Ground;

        internal CliffSurface(CliffLine Bank, CliffGround Ground, List<BoundingBox> ListWalkway)
            : this(Bank, Ground, 0)
        {
            float[] ArrayRowShare = new float[WallRows];
            for (int R = 0; R < WallRows; R++)
            {
                ArrayRowShare[R] = MathF.Pow(R / Convert.ToSingle(WallRows - 1), 1.15f);
            }

            float[][] ArrayReach = GetReaches(ArrayRowShare);
            float[] ArrayEdgeHeight = RowFilter.Blur(Bank.ArrayCrestHeight, 2f, Bank.Closed);
            float[] ArrayLength = Bank.GetLengths();
            if (Bank.Closed)
            {
                CloseLengths(ArrayLength);
            }

            for (int C = 0; C < Columns; C++)
            {
                WriteColumn(C, ArrayRowShare, ArrayReach, ArrayEdgeHeight[C], ArrayLength[C], GetSink(C, ListWalkway));
            }

            WriteNormals();
        }

        // The same wall with fewer rows, for a model that takes one column out of ColumnStep. It stays in front of the whole wall, so the ground does not
        // come through it.
        internal CliffSurface(CliffSurface Whole, int Level, int ColumnStep)
            : this(Whole.Bank, Whole.Ground, Level)
        {
            int[] ArrayKeptRow = GetKeptRows(Whole);
            float[][] ArrayReach = GetOuterReaches(Whole, ArrayKeptRow, ColumnStep);
            for (int C = 0; C < Columns; C++)
            {
                for (int R = 0; R < Rows; R++)
                {
                    int Point = C * Rows + R;
                    int WholePoint = C * Whole.Rows + ArrayKeptRow[R];
                    ArrayPosition[Point] = Whole.ArrayPosition[WholePoint];
                    ArrayColor[Point] = Whole.ArrayColor[WholePoint];
                    ArrayAlong[Point] = Whole.ArrayAlong[WholePoint];
                    ArrayDown[Point] = Whole.ArrayDown[WholePoint];
                    if (R > BorderRow)
                    {
                        float Pushed = (ArrayReach[R][C] - GetReachOf(C, ArrayPosition[Point])) * Meter;
                        ArrayPosition[Point] += new Vector3(Bank.ArrayOutX[C], 0f, Bank.ArrayOutZ[C]) * Pushed;
                    }
                }
            }

            WriteNormals();
        }

        private CliffSurface(CliffLine Bank, CliffGround Ground, int Level)
        {
            this.Bank = Bank;
            this.Ground = Ground;
            Columns = Bank.Count;
            RockRow = BorderRow + ArrayBorderRows[Level];
            Rows = RockRow + ArrayRockRows[Level];
            ArrayPosition = new Vector3[Columns * Rows];
            ArrayNormal = new Vector3[Columns * Rows];
            ArrayColor = new Vector3[Columns * Rows];
            ArrayAlong = new float[Columns * Rows];
            ArrayDown = new float[Columns * Rows];
        }

        // The row of the whole wall each row stands on.
        private int[] GetKeptRows(CliffSurface Whole)
        {
            int[] ArrayKeptRow = new int[Rows];
            for (int R = 0; R < Rows; R++)
            {
                if (R <= BorderRow)
                {
                    ArrayKeptRow[R] = R;
                }
                else if (R <= RockRow)
                {
                    ArrayKeptRow[R] = BorderRow + Convert.ToInt32((R - BorderRow) * (Whole.RockRow - BorderRow) / Convert.ToSingle(RockRow - BorderRow));
                }
                else
                {
                    ArrayKeptRow[R] = Whole.RockRow + Convert.ToInt32((R - RockRow) * (Whole.Rows - 1 - Whole.RockRow) / Convert.ToSingle(Rows - 1 - RockRow));
                }
            }

            return ArrayKeptRow;
        }

        // How far out each row must stand, in metres, by row then by column, for the straight lines between the kept rows and columns to pass in front
        // of the whole wall. The edge stays in its place.
        private float[][] GetOuterReaches(CliffSurface Whole, int[] ArrayKeptRow, int ColumnStep)
        {
            float[][] ArrayWholeReach = new float[Whole.Rows][];
            for (int R = 0; R < Whole.Rows; R++)
            {
                ArrayWholeReach[R] = new float[Columns];
                for (int C = 0; C < Columns; C++)
                {
                    ArrayWholeReach[R][C] = GetReachOf(C, Whole.ArrayPosition[C * Whole.Rows + R]);
                }

                if (R > BorderRow)
                {
                    ArrayWholeReach[R] = RowFilter.Highest(ArrayWholeReach[R], ColumnStep, Bank.Closed);
                }
            }

            float[][] ArrayReach = new float[Rows][];
            for (int R = 0; R < Rows; R++)
            {
                ArrayReach[R] = (float[])ArrayWholeReach[ArrayKeptRow[R]].Clone();
            }

            for (int C = 0; C < Columns; C++)
            {
                for (int R = Rows - 2; R > BorderRow; R--)
                {
                    for (int W = ArrayKeptRow[R] + 1; W < ArrayKeptRow[R + 1]; W++)
                    {
                        float Share = Whole.GetHeightShare(C, W, ArrayKeptRow[R], ArrayKeptRow[R + 1]);
                        if (Share < 0.9f)
                        {
                            ArrayReach[R][C] = Math.Max(ArrayReach[R][C], (ArrayWholeReach[W][C] - Share * ArrayReach[R + 1][C]) / (1f - Share));
                        }
                    }
                }

                for (int W = BorderRow + 1; W < ArrayKeptRow[BorderRow + 1]; W++)
                {
                    float Share = Whole.GetHeightShare(C, W, BorderRow, ArrayKeptRow[BorderRow + 1]);
                    if (Share > 0.1f)
                    {
                        ArrayReach[BorderRow + 1][C] = Math.Max(ArrayReach[BorderRow + 1][C], (ArrayWholeReach[W][C] - (1f - Share) * ArrayReach[BorderRow][C]) / Share);
                    }
                }
            }

            return ArrayReach;
        }

        // How far down a row lies between two others, from 0 to 1.
        private float GetHeightShare(int Column, int Row, int HigherRow, int LowerRow)
        {
            float Higher = GetPoint(Column, HigherRow).Y;
            float Fall = Higher - GetPoint(Column, LowerRow).Y;
            if (Fall < 1f)
            {
                return 1f;
            }

            return Math.Clamp((Higher - GetPoint(Column, Row).Y) / Fall, 0f, 1f);
        }

        // The rock's picture meets itself where the line closes.
        private static void CloseLengths(float[] ArrayLength)
        {
            float Total = ArrayLength[ArrayLength.Length - 1];
            float Stretch = Math.Max(1f, MathF.Round(Total / RockSpan)) * RockSpan / Total;
            for (int C = 0; C < ArrayLength.Length; C++)
            {
                ArrayLength[C] *= Stretch;
            }
        }

        // The wall under a walkway stays below it: a few centimetres over a bridge's end are enough to stop a walker.
        private float GetSink(int Column, List<BoundingBox> ListWalkway)
        {
            float Sink = 0f;
            foreach (BoundingBox Walkway in ListWalkway)
            {
                float AwayX = Math.Max(Walkway.Min.X - Bank.ArrayX[Column], Bank.ArrayX[Column] - Walkway.Max.X);
                float AwayZ = Math.Max(Walkway.Min.Z - Bank.ArrayZ[Column], Bank.ArrayZ[Column] - Walkway.Max.Z);
                float Away = Math.Max(AwayX, AwayZ) / Meter;
                Sink = Math.Max(Sink, 14f * (1f - Math.Clamp((Away - 1.2f) / 1.2f, 0f, 1f)));
            }

            return Sink;
        }

        private float GetWallHeight(int Column, float RowShare)
        {
            float Fall = Bank.ArrayCrestHeight[Column] - Bank.ArrayFootHeight[Column];
            return Bank.ArrayCrestHeight[Column] - 3f - (Fall + 5f) * RowShare;
        }

        // How whole the rock is at a row: at the ends of the line, grass covers it at a slant, from the top down.
        private float GetPresence(int Column, float RowShare)
        {
            return RowFilter.Ease(Bank.ArrayPresence[Column] * 2.2f - (1f - RowShare) * 1.2f);
        }

        // How far out the wall stands at each row, in metres, by row then by column. It stays in front of every point of the ground without following
        // them, and sinks into the bank at the ends of the line.
        private float[][] GetReaches(float[] ArrayRowShare)
        {
            int WallRows = ArrayRowShare.Length;
            float[][] ArrayGroundReach = new float[WallRows][];
            for (int R = 0; R < WallRows; R++)
            {
                ArrayGroundReach[R] = new float[Columns];
            }

            for (int C = 0; C < Columns; C++)
            {
                WriteGroundReach(C, ArrayRowShare, ArrayGroundReach);
            }

            float[][] ArrayReach = new float[WallRows][];
            for (int R = 0; R < WallRows; R++)
            {
                ArrayReach[R] = RowFilter.Blur(RowFilter.Highest(ArrayGroundReach[R], OuterColumns, Bank.Closed), EvenColumns, Bank.Closed);
                float[] ArrayNearReach = RowFilter.Blur(RowFilter.Highest(ArrayGroundReach[R], 4, Bank.Closed), 2.2f, Bank.Closed);
                for (int C = 0; C < Columns; C++)
                {
                    ArrayReach[R][C] = Math.Clamp(ArrayReach[R][C], ArrayNearReach[C], ArrayNearReach[C] + LongestPush);
                }

                if (R > 0)
                {
                    for (int C = 0; C < Columns; C++)
                    {
                        ArrayReach[R][C] = Math.Max(ArrayReach[R][C], ArrayReach[R - 1][C]);
                    }
                }
            }

            for (int R = 0; R < WallRows; R++)
            {
                // The foot makes no spike.
                if (ArrayRowShare[R] > 0.45f)
                {
                    float[] ArrayEven = RowFilter.Blur(ArrayReach[R], 6f, Bank.Closed);
                    for (int C = 0; C < Columns; C++)
                    {
                        ArrayReach[R][C] = Math.Min(ArrayReach[R][C], ArrayEven[C] + 0.25f);
                    }
                }

                float[] ArraySunk = RowFilter.Blur(ArrayGroundReach[R], 1f, Bank.Closed);
                for (int C = 0; C < Columns; C++)
                {
                    ArrayReach[R][C] = MathHelper.Lerp(ArraySunk[C], ArrayReach[R][C], GetPresence(C, ArrayRowShare[R]));
                }
            }

            return ArrayReach;
        }

        // Where the ground of a column passes at the height of each row. A foot that slopes gently is grass: the wall goes straight down into it.
        private void WriteGroundReach(int Column, float[] ArrayRowShare, float[][] ArrayGroundReach)
        {
            float[] ArrayProfile = Bank.ArrayProfile[Column];
            int Last = ArrayProfile.Length - 1;
            // The highest ground from each step outward, as depths that go up, so a height is found at the furthest place that reaches it.
            float[] ArrayDepth = new float[Last + 1];
            float[] ArrayPlace = new float[Last + 1];
            float Highest = float.MinValue;
            for (int S = Last; S >= 0; S--)
            {
                Highest = Math.Max(Highest, ArrayProfile[S]);
                ArrayDepth[S] = S * 0.001f - Highest;
                ArrayPlace[S] = CliffLine.GetProfilePlace(S);
            }

            for (int R = 0; R < ArrayRowShare.Length; R++)
            {
                ArrayGroundReach[R][Column] = RowFilter.ReadBetween(ArrayDepth, ArrayPlace, -GetWallHeight(Column, ArrayRowShare[R]));
            }

            int FootRow = ArrayRowShare.Length - 1;
            while (FootRow > 0)
            {
                float Drop = (GetWallHeight(Column, ArrayRowShare[FootRow - 1]) - GetWallHeight(Column, ArrayRowShare[FootRow])) / Meter;
                if (Drop >= 0.95f * (ArrayGroundReach[FootRow][Column] - ArrayGroundReach[FootRow - 1][Column]))
                {
                    break;
                }

                FootRow--;
            }

            for (int R = FootRow + 1; R < ArrayRowShare.Length; R++)
            {
                ArrayGroundReach[R][Column] = ArrayGroundReach[FootRow][Column];
            }
        }

        private Vector3 GetPlace(int Column, float Reach, float Height)
        {
            return new Vector3(Bank.ArrayX[Column] + Bank.ArrayOutX[Column] * Reach * Meter, Height, Bank.ArrayZ[Column] + Bank.ArrayOutZ[Column] * Reach * Meter);
        }

        private void WriteColumn(int Column, float[] ArrayRowShare, float[][] ArrayReach, float EdgeHeight, float Along, float Sink)
        {
            int WallRows = ArrayRowShare.Length;
            int Count = ArrayGrassReach.Length + WallRows;
            Vector3[] ArrayPlace = new Vector3[Count];
            float[] ArrayShade = new float[Count];
            for (int R = 0; R < WallRows; R++)
            {
                WriteWallPoint(Column, ArrayRowShare[R], ArrayReach[R][Column], EdgeHeight, out ArrayPlace[ArrayGrassReach.Length + R], out float Bump);
                float Shade = Math.Clamp(0.9f + 0.2f * Bump - 0.1f * ArrayRowShare[R], 0.55f, 1f);
                ArrayShade[ArrayGrassReach.Length + R] = Shade * Math.Clamp(0.8f + 0.1f * R, 0f, 1f);
            }

            float EdgeReach = GetReachOf(Column, ArrayPlace[ArrayGrassReach.Length]);
            float GrassPresence = RowFilter.Ease(Bank.ArrayPresence[Column] * 2.2f - 1.2f);
            for (int G = 0; G < ArrayGrassReach.Length; G++)
            {
                float Reach = EdgeReach + ArrayGrassReach[G];
                Vector3 Flat = GetPlace(Column, Reach, 0f);
                float GroundHeight = Ground.GetHeight(Flat.X, Flat.Z);
                float Raised = GroundHeight - 1f;
                if (G > 0)
                {
                    float Next = EdgeReach + ArrayGrassReach[Math.Min(G + 1, ArrayGrassReach.Length - 1)];
                    Raised = GetHighestGround(Column, EdgeReach + ArrayGrassReach[G - 1], Next) + GrassClearance * GrassPresence;
                    Raised = Math.Max(Raised, EdgeHeight + ArrayGrassReach[G] * GrassFall);
                }

                ArrayPlace[G] = new Vector3(Flat.X, MathHelper.Lerp(GroundHeight - 6f, Raised, GrassPresence), Flat.Z);
                ArrayShade[G] = 1f;
            }

            for (int P = 0; P < Count; P++)
            {
                ArrayPlace[P].Y -= Sink;
            }

            SpreadRows(Column, ArrayPlace, ArrayShade, Along);
        }

        // The highest ground of a column between two reaches and up to the columns beside it. A row that stands over it on both sides of a point leaves the
        // point under the strip.
        private float GetHighestGround(int Column, float FirstReach, float LastReach)
        {
            float Highest = float.MinValue;
            Vector2 Along = new Vector2(-Bank.ArrayOutZ[Column], Bank.ArrayOutX[Column]) * ColumnWidth * Meter;
            for (float Reach = FirstReach; Reach <= LastReach + GrassStep; Reach += GrassStep)
            {
                Vector3 Place = GetPlace(Column, Math.Min(Reach, LastReach), 0f);
                Highest = Math.Max(Highest, Ground.GetHeight(Place.X, Place.Z));
                Highest = Math.Max(Highest, Ground.GetHeight(Place.X + Along.X, Place.Z + Along.Y));
                Highest = Math.Max(Highest, Ground.GetHeight(Place.X - Along.X, Place.Z - Along.Y));
            }

            return Highest;
        }

        private float GetReachOf(int Column, Vector3 Place)
        {
            return ((Place.X - Bank.ArrayX[Column]) * Bank.ArrayOutX[Column] + (Place.Z - Bank.ArrayZ[Column]) * Bank.ArrayOutZ[Column]) / Meter;
        }

        // Pushes the wall out into boulders and ledges.
        private void WriteWallPoint(int Column, float RowShare, float Reach, float EdgeHeight, out Vector3 Place, out float Bump)
        {
            float Height = GetWallHeight(Column, RowShare);
            float Presence = GetPresence(Column, RowShare);
            Vector3 Flat = GetPlace(Column, Reach, Height) / Meter;
            Bump = 0.6f * RockNoise.Get(Flat.X / 2.7f, Flat.Y / 2f, Flat.Z / 2.7f) + 0.34f * RockNoise.Get(Flat.X / 1.1f + 9f, Flat.Y / 0.8f, Flat.Z / 1.1f)
                + 0.12f * RockNoise.Get(Flat.X / 0.5f, Flat.Y / 0.4f + 5f, Flat.Z / 0.5f);
            float Ledge = MathF.Sin(Flat.Y * 2.2f + 2.6f * RockNoise.Get(Flat.X / 5f, Flat.Y / 9f, Flat.Z / 5f));
            float Roundness = RowFilter.Ease((RowShare - 0.02f) / 0.2f) * (1f - 0.75f * RowFilter.Ease((RowShare - 0.8f) / 0.2f));
            float Pushed = Reach + (0.1f + Roundness * (0.3f + 0.42f * Bump + 0.16f * Ledge * Ledge)) * Presence - 0.4f * (1f - Presence);
            Place = GetPlace(Column, Pushed, Math.Min(Height, EdgeHeight - 2f) - (1f - Presence) * 8f);
        }

        // Spreads the points of a column over the rows, so that the grassy border is exactly as high everywhere.
        private void SpreadRows(int Column, Vector3[] ArrayPlace, float[] ArrayShade, float Along)
        {
            float[] ArrayPlaceDown = new float[ArrayPlace.Length];
            float[] ArrayPlaceX = new float[ArrayPlace.Length];
            float[] ArrayPlaceY = new float[ArrayPlace.Length];
            float[] ArrayPlaceZ = new float[ArrayPlace.Length];
            for (int P = 0; P < ArrayPlace.Length; P++)
            {
                if (P > 0)
                {
                    ArrayPlaceDown[P] = ArrayPlaceDown[P - 1] + Vector3.Distance(ArrayPlace[P - 1], ArrayPlace[P]) / Meter;
                }

                ArrayPlaceX[P] = ArrayPlace[P].X;
                ArrayPlaceY[P] = ArrayPlace[P].Y;
                ArrayPlaceZ[P] = ArrayPlace[P].Z;
            }

            float EdgeDown = ArrayPlaceDown[BorderRow];
            float FootDown = ArrayPlaceDown[ArrayPlace.Length - 1] - EdgeDown;
            float BorderDown = Math.Min(BorderHeight, 0.8f * FootDown);
            for (int R = 0; R < Rows; R++)
            {
                float Down = ArrayPlaceDown[Math.Min(R, BorderRow)] - EdgeDown;
                if (R > RockRow)
                {
                    Down = BorderDown + (FootDown - BorderDown) * (R - RockRow) / (Rows - 1 - RockRow);
                }
                else if (R > BorderRow)
                {
                    Down = BorderDown * (R - BorderRow) / (RockRow - BorderRow);
                }

                int Point = Column * Rows + R;
                float PlaceDown = Down + EdgeDown;
                ArrayPosition[Point] = new Vector3(RowFilter.ReadBetween(ArrayPlaceDown, ArrayPlaceX, PlaceDown), RowFilter.ReadBetween(ArrayPlaceDown, ArrayPlaceY, PlaceDown),
                    RowFilter.ReadBetween(ArrayPlaceDown, ArrayPlaceZ, PlaceDown));
                ArrayAlong[Point] = Along;
                ArrayDown[Point] = Down;
                ArrayColor[Point] = new Vector3(RowFilter.ReadBetween(ArrayPlaceDown, ArrayShade, PlaceDown));
            }
        }

        private void WriteNormals()
        {
            float Upward = 0f;
            for (int C = 0; C < Columns; C++)
            {
                for (int R = 0; R < Rows; R++)
                {
                    Vector3 Along = GetPoint(GetNextColumn(C, 1), R) - GetPoint(GetNextColumn(C, -1), R);
                    Vector3 Down = GetPoint(C, Math.Min(Rows - 1, R + 1)) - GetPoint(C, Math.Max(0, R - 1));
                    Vector3 Normal = Vector3.Cross(Down, Along);
                    ArrayNormal[C * Rows + R] = Normal / Math.Max(Normal.Length(), 0.000001f);
                }

                Upward += ArrayNormal[C * Rows].Y;
            }

            for (int P = 0; P < ArrayNormal.Length; P++)
            {
                if (Upward < 0f)
                {
                    ArrayNormal[P] = -ArrayNormal[P];
                }

                // The grass takes the light of the ground where it starts.
                if (P % Rows < BorderRow)
                {
                    Vector3 Start = ArrayPosition[P / Rows * Rows];
                    ArrayNormal[P] = Ground.GetNormal(Start.X, Start.Z);
                }
            }
        }

        // The last column of a closed line stands on the first one.
        private int GetNextColumn(int Column, int Step)
        {
            int Next = Column + Step;
            if (!Bank.Closed)
            {
                return Math.Clamp(Next, 0, Columns - 1);
            }
            if (Next < 0)
            {
                return Columns - 2;
            }
            if (Next >= Columns)
            {
                return 1;
            }

            return Next;
        }

        private Vector3 GetPoint(int Column, int Row)
        {
            return ArrayPosition[Column * Rows + Row];
        }

        // The grass between two columns, in the frame of a chunk that starts at Corner.
        internal GroundStrip GetGrass(int FirstColumn, int LastColumn, Vector3 Corner)
        {
            int RowCount = BorderRow + 1;
            Vector3[] ArrayGrassPosition = new Vector3[(LastColumn - FirstColumn + 1) * RowCount];
            Vector3[] ArrayGrassNormal = new Vector3[ArrayGrassPosition.Length];
            Vector4[] ArrayGrassPaint = new Vector4[ArrayGrassPosition.Length];
            float[] ArrayEnd = GetGrassEnds();
            List<int> ListIndex = new List<int>();
            for (int P = 0; P < ArrayGrassPosition.Length; P++)
            {
                int Column = FirstColumn + P / RowCount;
                int Row = P % RowCount;
                ArrayGrassPosition[P] = ArrayPosition[Column * Rows + Row] - Corner;
                // Over the slope, the strip keeps the light and the paint of the ground where it starts. Where it meets the ground it has the ground's
                // own, so no line shows between them.
                Vector3 Start = ArrayPosition[Column * Rows];
                Vector3 Place = ArrayPosition[Column * Rows + Row];
                float StartShare = RowFilter.Ease((Place.Y - Ground.GetHeight(Place.X, Place.Z)) / SeamHeight) * (1f - ArrayEnd[Column]);
                ArrayGrassNormal[P] = Vector3.Normalize(Vector3.Lerp(Ground.GetNormal(Place.X, Place.Z), Ground.GetNormal(Start.X, Start.Z), StartShare));
                ArrayGrassPaint[P] = Vector4.Lerp(Ground.GetShownPaint(Place.X, Place.Z), Ground.GetShownPaint(Start.X, Start.Z), StartShare);
                if (Column < LastColumn && Row < BorderRow)
                {
                    AddUpwardFace(ListIndex, P, P + 1, P + RowCount, Column);
                    AddUpwardFace(ListIndex, P + 1, P + RowCount + 1, P + RowCount, Column);
                }
            }

            return new GroundStrip(ArrayGrassPosition, ArrayGrassNormal, ArrayGrassPaint, ListIndex.ToArray(), GetWallReach(FirstColumn, LastColumn));
        }

        // How close each column is to a place where the strip goes under the ground, from 0 to 1. It turns into the ground over a few metres.
        private float[] GetGrassEnds()
        {
            float[] ArrayBuried = new float[Columns];
            for (int C = 0; C < Columns; C++)
            {
                Vector3 Edge = GetPoint(C, BorderRow);
                if (Edge.Y - Ground.GetHeight(Edge.X, Edge.Z) < SeamHeight)
                {
                    ArrayBuried[C] = 1f;
                }
            }

            return RowFilter.Blur(RowFilter.Highest(ArrayBuried, EndColumns, Bank.Closed), EndColumns * 0.5f, Bank.Closed);
        }

        // How far the wall goes from its edge, with what is left of the slope past its foot and its ends.
        private float GetWallReach(int FirstColumn, int LastColumn)
        {
            float WallReach = 0f;
            for (int C = FirstColumn; C <= LastColumn; C++)
            {
                Vector3 Away = ArrayPosition[C * Rows + Rows - 1] - ArrayPosition[C * Rows + BorderRow];
                WallReach = Math.Max(WallReach, MathF.Sqrt(Away.X * Away.X + Away.Z * Away.Z));
            }

            return WallReach + SlopeMargin * Meter;
        }

        // Every triangle of the ground turns the same way, seen from above.
        private void AddUpwardFace(List<int> ListIndex, int First, int Second, int Third, int Column)
        {
            ListIndex.Add(First);
            if (IsTurnedOut(Column))
            {
                ListIndex.Add(Second);
                ListIndex.Add(Third);
            }
            else
            {
                ListIndex.Add(Third);
                ListIndex.Add(Second);
            }
        }

        // Whether going out from the wall, then along it, turns as the ground's columns then rows do.
        private bool IsTurnedOut(int Column)
        {
            int Next = Math.Min(Column + 1, Columns - 1);
            int Before = Math.Max(Next - 1, 0);
            float AlongX = Bank.ArrayX[Next] - Bank.ArrayX[Before];
            float AlongZ = Bank.ArrayZ[Next] - Bank.ArrayZ[Before];
            return Bank.ArrayOutX[Column] * AlongZ - Bank.ArrayOutZ[Column] * AlongX < 0f;
        }

        internal Vector2 GetRockTexcoord(int Point)
        {
            return new Vector2(ArrayAlong[Point] / RockSpan, ArrayDown[Point] / RockSpan);
        }

        internal Vector2 GetBorderTexcoord(int Point)
        {
            return new Vector2(ArrayAlong[Point] / RockSpan, Math.Max(0f, ArrayDown[Point]) / BorderHeight);
        }
    }
}
