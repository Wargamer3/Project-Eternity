using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Finds the steep banks painted as rock, follows the middle of each one, and measures the ground across it.
    internal sealed class CliffLineFinder
    {
        private const float Meter = PracticeMath.UnitsPerMeter;
        // The ground is searched every 2 metres, whatever its own detail.
        private const float SearchStep = 64f;
        private const int SearchMargin = 4;
        // How much the ground falls, in units, over the 8 metres around a sample beside a bank.
        private const float LeastFall = 26f;
        // The columns of a line, in metres, and the shortest line that is faced.
        private const float ColumnStep = 0.5f;
        private const float ShortestLine = 4f;
        private const int FewestColumns = 30;
        // The columns over which the ends of a line give way to grass.
        private const float EndColumns = 14f;
        // The slope where the top and the foot of a bank start, and the one a bank needs somewhere to be a wall.
        private const float BankSlope = 0.34f;
        private const float WallSlope = 1.05f;
        // How high a bank stands over the ground, or over water, before it is faced, in metres.
        private const float LeastHeight = 0.95f;
        private const float LeastHeightOverWater = 1.45f;
        private const float LeastMeanHeight = 1.2f;
        private const float LeastRock = 0.5f;
        // The samples across a bank between the two heights a slope is read from.
        private const int SlopeSteps = 4;

        private readonly CliffGround Ground;

        internal CliffLineFinder(CliffGround Ground)
        {
            this.Ground = Ground;
        }

        internal List<CliffLine> Find()
        {
            Vector2 First = Ground.Low - new Vector2(SearchStep * SearchMargin);
            int Columns = Convert.ToInt32((Ground.High.X - Ground.Low.X) / SearchStep) + 1 + SearchMargin * 2;
            int Rows = Convert.ToInt32((Ground.High.Y - Ground.Low.Y) / SearchStep) + 1 + SearchMargin * 2;
            float[] ArrayRise = GetRises(First, Columns, Rows);
            List<CliffLine> ListLine = new List<CliffLine>();
            foreach (List<Vector2> ListPlace in new ContourTracer(ArrayRise, Columns, Rows, 0.5f).Trace())
            {
                List<Vector2> ListWorldPlace = new List<Vector2>();
                foreach (Vector2 GridPlace in ListPlace)
                {
                    ListWorldPlace.Add(First + GridPlace * SearchStep);
                }

                AddLines(ListWorldPlace, ListLine);
            }

            return ListLine;
        }

        // Where each sample stands between the lowest and the highest ground around it, from 0 at the foot of a bank to 1 at its top. Flat ground is 1.
        private float[] GetRises(Vector2 First, int Columns, int Rows)
        {
            float[] ArrayHeight = new float[Columns * Rows];
            for (int H = 0; H < ArrayHeight.Length; H++)
            {
                ArrayHeight[H] = Ground.GetHeight(First.X + H % Columns * SearchStep, First.Y + H / Columns * SearchStep);
            }

            float[] ArrayRise = new float[ArrayHeight.Length];
            for (int R = 0; R < Rows; R++)
            {
                for (int C = 0; C < Columns; C++)
                {
                    float Lowest = float.MaxValue;
                    float Highest = float.MinValue;
                    for (int Z = Math.Max(0, R - 2); Z <= Math.Min(Rows - 1, R + 2); Z++)
                    {
                        for (int X = Math.Max(0, C - 2); X <= Math.Min(Columns - 1, C + 2); X++)
                        {
                            float Height = ArrayHeight[Z * Columns + X];
                            Lowest = Math.Min(Lowest, Height);
                            Highest = Math.Max(Highest, Height);
                        }
                    }

                    int Sample = R * Columns + C;
                    ArrayRise[Sample] = 1f;
                    if (Highest - Lowest > LeastFall)
                    {
                        ArrayRise[Sample] = (ArrayHeight[Sample] - Lowest) / (Highest - Lowest);
                    }
                }
            }

            return BlurGrid(ArrayRise, Columns, Rows);
        }

        private static float[] BlurGrid(float[] ArrayValue, int Columns, int Rows)
        {
            float[] ArrayBlurred = new float[ArrayValue.Length];
            float[] ArrayRow = new float[Columns];
            for (int R = 0; R < Rows; R++)
            {
                Array.Copy(ArrayValue, R * Columns, ArrayRow, 0, Columns);
                Array.Copy(RowFilter.Blur(ArrayRow, 0.5f, false), 0, ArrayBlurred, R * Columns, Columns);
            }

            float[] ArrayColumn = new float[Rows];
            for (int C = 0; C < Columns; C++)
            {
                for (int R = 0; R < Rows; R++)
                {
                    ArrayColumn[R] = ArrayBlurred[R * Columns + C];
                }

                float[] ArrayBlurredColumn = RowFilter.Blur(ArrayColumn, 0.5f, false);
                for (int R = 0; R < Rows; R++)
                {
                    ArrayBlurred[R * Columns + C] = ArrayBlurredColumn[R];
                }
            }

            return ArrayBlurred;
        }

        // Cuts the contour into the stretches that are walls.
        private void AddLines(List<Vector2> ListPlace, List<CliffLine> ListLine)
        {
            float[] ArrayPlaceLength = new float[ListPlace.Count];
            float[] ArrayPlaceX = new float[ListPlace.Count];
            float[] ArrayPlaceZ = new float[ListPlace.Count];
            for (int P = 0; P < ListPlace.Count; P++)
            {
                ArrayPlaceX[P] = ListPlace[P].X;
                ArrayPlaceZ[P] = ListPlace[P].Y;
                if (P > 0)
                {
                    ArrayPlaceLength[P] = ArrayPlaceLength[P - 1] + Vector2.Distance(ListPlace[P - 1], ListPlace[P]) / Meter;
                }
            }

            float Length = ArrayPlaceLength[ListPlace.Count - 1];
            if (Length < ShortestLine)
            {
                return;
            }

            bool Closed = Vector2.Distance(ListPlace[0], ListPlace[ListPlace.Count - 1]) < 40f;
            int Count = Convert.ToInt32(MathF.Floor(Length / ColumnStep)) + 1;
            CliffLine Bank = new CliffLine(Count, Closed);
            float[] ArrayX = new float[Count];
            float[] ArrayZ = new float[Count];
            for (int C = 0; C < Count; C++)
            {
                float Along = Length * C / (Count - 1);
                ArrayX[C] = RowFilter.ReadBetween(ArrayPlaceLength, ArrayPlaceX, Along);
                ArrayZ[C] = RowFilter.ReadBetween(ArrayPlaceLength, ArrayPlaceZ, Along);
            }

            RowFilter.Blur(ArrayX, 3.2f, Closed).CopyTo(Bank.ArrayX, 0);
            RowFilter.Blur(ArrayZ, 3.2f, Closed).CopyTo(Bank.ArrayZ, 0);
            Face(Bank);
            bool[] ArrayWall = Measure(Bank);
            AddStretches(Bank, ArrayWall, ListLine);
        }

        // Turns every column toward the open air. In a tight corner the columns would cross, so the turn is spread along the line there.
        private void Face(CliffLine Bank)
        {
            int Count = Bank.Count;
            float[] ArrayAlongX = RowFilter.GetSlopes(Bank.ArrayX);
            float[] ArrayAlongZ = RowFilter.GetSlopes(Bank.ArrayZ);
            float[] ArrayOutX = new float[Count];
            float[] ArrayOutZ = new float[Count];
            float Fall = 0f;
            for (int C = 0; C < Count; C++)
            {
                float Span = Math.Max(MathF.Sqrt(ArrayAlongX[C] * ArrayAlongX[C] + ArrayAlongZ[C] * ArrayAlongZ[C]), 0.000001f);
                ArrayOutX[C] = -ArrayAlongZ[C] / Span;
                ArrayOutZ[C] = ArrayAlongX[C] / Span;
                Fall += Ground.GetHeight(Bank.ArrayX[C] - ArrayOutX[C] * 70f, Bank.ArrayZ[C] - ArrayOutZ[C] * 70f)
                    - Ground.GetHeight(Bank.ArrayX[C] + ArrayOutX[C] * 70f, Bank.ArrayZ[C] + ArrayOutZ[C] * 70f);
            }

            if (Fall < 0f)
            {
                for (int C = 0; C < Count; C++)
                {
                    ArrayOutX[C] = -ArrayOutX[C];
                    ArrayOutZ[C] = -ArrayOutZ[C];
                }
            }

            ArrayOutX = RowFilter.Blur(ArrayOutX, 2.5f, Bank.Closed);
            ArrayOutZ = RowFilter.Blur(ArrayOutZ, 2.5f, Bank.Closed);
            Straighten(ArrayOutX, ArrayOutZ);
            for (int T = 0; T < 60; T++)
            {
                float[] ArrayTight = GetTightTurns(Bank, ArrayOutX, ArrayOutZ, ArrayAlongX, ArrayAlongZ, out bool HasTightTurn);
                if (!HasTightTurn)
                {
                    break;
                }

                ArrayTight = RowFilter.Blur(RowFilter.Highest(ArrayTight, 5, Bank.Closed), 2f, Bank.Closed);
                float[] ArraySpreadX = RowFilter.Blur(ArrayOutX, 2.5f, Bank.Closed);
                float[] ArraySpreadZ = RowFilter.Blur(ArrayOutZ, 2.5f, Bank.Closed);
                for (int C = 0; C < Count; C++)
                {
                    ArrayOutX[C] = MathHelper.Lerp(ArrayOutX[C], ArraySpreadX[C], ArrayTight[C]);
                    ArrayOutZ[C] = MathHelper.Lerp(ArrayOutZ[C], ArraySpreadZ[C], ArrayTight[C]);
                }

                Straighten(ArrayOutX, ArrayOutZ);
            }

            ArrayOutX.CopyTo(Bank.ArrayOutX, 0);
            ArrayOutZ.CopyTo(Bank.ArrayOutZ, 0);
        }

        private static void Straighten(float[] ArrayOutX, float[] ArrayOutZ)
        {
            for (int C = 0; C < ArrayOutX.Length; C++)
            {
                float Span = Math.Max(MathF.Sqrt(ArrayOutX[C] * ArrayOutX[C] + ArrayOutZ[C] * ArrayOutZ[C]), 0.000001f);
                ArrayOutX[C] /= Span;
                ArrayOutZ[C] /= Span;
            }
        }

        // 1 where the columns come too close together at the top or at the foot of the wall.
        private static float[] GetTightTurns(CliffLine Bank, float[] ArrayOutX, float[] ArrayOutZ, float[] ArrayAlongX, float[] ArrayAlongZ, out bool HasTightTurn)
        {
            HasTightTurn = false;
            float[] ArrayTight = new float[Bank.Count];
            for (int S = 0; S < 2; S++)
            {
                float Reach = -1.5f * Meter;
                if (S == 1)
                {
                    Reach = 2.6f * Meter;
                }

                float[] ArraySideX = new float[Bank.Count];
                float[] ArraySideZ = new float[Bank.Count];
                for (int C = 0; C < Bank.Count; C++)
                {
                    ArraySideX[C] = Bank.ArrayX[C] + ArrayOutX[C] * Reach;
                    ArraySideZ[C] = Bank.ArrayZ[C] + ArrayOutZ[C] * Reach;
                }

                float[] ArrayStepX = RowFilter.GetSlopes(ArraySideX);
                float[] ArrayStepZ = RowFilter.GetSlopes(ArraySideZ);
                for (int C = 0; C < Bank.Count; C++)
                {
                    float Span = Math.Max(ArrayAlongX[C] * ArrayAlongX[C] + ArrayAlongZ[C] * ArrayAlongZ[C], 0.000001f);
                    if ((ArrayStepX[C] * ArrayAlongX[C] + ArrayStepZ[C] * ArrayAlongZ[C]) / Span < 0.6f)
                    {
                        ArrayTight[C] = 1f;
                        HasTightTurn = true;
                    }
                }
            }

            return ArrayTight;
        }

        // Measures the ground across each column, and tells which columns stand on a wall.
        private bool[] Measure(CliffLine Bank)
        {
            float[] ArrayPlace = new float[CliffLine.ProfileCount];
            for (int S = 0; S < ArrayPlace.Length; S++)
            {
                ArrayPlace[S] = CliffLine.GetProfilePlace(S);
            }

            float[] ArrayRock = new float[Bank.Count];
            for (int C = 0; C < Bank.Count; C++)
            {
                Bank.ArrayProfile[C] = new float[ArrayPlace.Length];
                for (int S = 0; S < ArrayPlace.Length; S++)
                {
                    float X = Bank.ArrayX[C] + Bank.ArrayOutX[C] * ArrayPlace[S] * Meter;
                    float Z = Bank.ArrayZ[C] + Bank.ArrayOutZ[C] * ArrayPlace[S] * Meter;
                    Bank.ArrayProfile[C][S] = Ground.GetHeight(X, Z);
                    ArrayRock[C] = Math.Max(ArrayRock[C], Ground.GetRock(X, Z));
                }
            }

            float[][] ArrayEvenProfile = GetEvenProfiles(Bank);
            float[] ArrayCrestReach = new float[Bank.Count];
            float[] ArrayFootReach = new float[Bank.Count];
            float[] ArraySteepest = new float[Bank.Count];
            for (int C = 0; C < Bank.Count; C++)
            {
                FindBank(ArrayEvenProfile[C], ArrayPlace, out ArrayCrestReach[C], out ArrayFootReach[C], out ArraySteepest[C]);
            }

            ArrayCrestReach = RowFilter.Blur(ArrayCrestReach, 2.2f, Bank.Closed);
            RowFilter.Blur(ArrayFootReach, 2.2f, Bank.Closed).CopyTo(Bank.ArrayFootReach, 0);
            bool[] ArrayWall = new bool[Bank.Count];
            for (int C = 0; C < Bank.Count; C++)
            {
                Bank.ArrayCrestHeight[C] = RowFilter.ReadBetween(ArrayPlace, ArrayEvenProfile[C], ArrayCrestReach[C] - 0.25f);
                Bank.ArrayFootHeight[C] = RowFilter.ReadBetween(ArrayPlace, ArrayEvenProfile[C], Bank.ArrayFootReach[C] + 0.25f);
                float WaterLevel = Ground.GetWaterLevel(Bank.ArrayX[C], Bank.ArrayZ[C]);
                float Least = LeastHeight;
                if (WaterLevel > Bank.ArrayFootHeight[C])
                {
                    Least = LeastHeightOverWater;
                }

                float Rise = Bank.ArrayCrestHeight[C] - Math.Max(Bank.ArrayFootHeight[C], WaterLevel);
                ArrayWall[C] = Rise > Least * Meter && ArraySteepest[C] > WallSlope && ArrayRock[C] >= LeastRock;
            }

            return JoinWalls(ArrayWall, Bank.Closed);
        }

        // The profiles without the notches the ground's grid leaves from one column to the next.
        private static float[][] GetEvenProfiles(CliffLine Bank)
        {
            float[][] ArrayEvenProfile = new float[Bank.Count][];
            for (int C = 0; C < Bank.Count; C++)
            {
                ArrayEvenProfile[C] = new float[CliffLine.ProfileCount];
            }

            float[] ArrayAlong = new float[Bank.Count];
            for (int S = 0; S < CliffLine.ProfileCount; S++)
            {
                for (int C = 0; C < Bank.Count; C++)
                {
                    ArrayAlong[C] = Bank.ArrayProfile[C][S];
                }

                float[] ArrayEven = RowFilter.Blur(ArrayAlong, 1.6f, Bank.Closed);
                for (int C = 0; C < Bank.Count; C++)
                {
                    ArrayEvenProfile[C][S] = ArrayEven[C];
                }
            }

            return ArrayEvenProfile;
        }

        // Goes up and down from the middle of the bank to where its slope ends.
        private static void FindBank(float[] ArrayHeight, float[] ArrayPlace, out float CrestReach, out float FootReach, out float Steepest)
        {
            int Last = ArrayHeight.Length - SlopeSteps - 1;
            float[] ArraySlope = new float[Last + 1];
            Steepest = 0f;
            for (int S = 0; S <= Last; S++)
            {
                ArraySlope[S] = (ArrayHeight[S] - ArrayHeight[S + SlopeSteps]) / (SlopeSteps * CliffLine.ProfileStep * Meter);
                Steepest = Math.Max(Steepest, ArraySlope[S]);
            }

            int Middle = CliffLine.ProfileCount / 2 - 2;
            int Crest = Middle;
            while (Crest > 0 && ArraySlope[Crest] > BankSlope)
            {
                Crest--;
            }

            int Foot = Middle;
            while (Foot < Last && ArraySlope[Foot] > BankSlope)
            {
                Foot++;
            }

            CrestReach = ArrayPlace[Math.Min(Crest + 3, ArrayPlace.Length - 1)];
            FootReach = ArrayPlace[Math.Min(Foot + 1, ArrayPlace.Length - 1)];
        }

        // Fills the short gaps in the walls, then drops the walls too short to stand alone.
        private static bool[] JoinWalls(bool[] ArrayWall, bool Closed)
        {
            bool[] ArrayJoined = Grow(ArrayWall, true, 5, Closed);
            ArrayJoined = Grow(ArrayJoined, false, 8, Closed);
            return Grow(ArrayJoined, true, 3, Closed);
        }

        // Spreads the columns that hold Value over their neighbors, Steps times.
        private static bool[] Grow(bool[] ArrayWall, bool Value, int Steps, bool Closed)
        {
            int Count = ArrayWall.Length;
            bool[] ArrayGrown = new bool[Count];
            for (int C = 0; C < Count; C++)
            {
                ArrayGrown[C] = ArrayWall[C];
                for (int S = -Steps; S <= Steps; S++)
                {
                    int Beside = C + S;
                    bool BesideWall = false;
                    if (Closed)
                    {
                        BesideWall = ArrayWall[((Beside % Count) + Count) % Count];
                    }
                    else if (Beside >= 0 && Beside < Count)
                    {
                        BesideWall = ArrayWall[Beside];
                    }

                    if (BesideWall == Value)
                    {
                        ArrayGrown[C] = Value;
                    }
                }
            }

            return ArrayGrown;
        }

        private static void AddStretches(CliffLine Bank, bool[] ArrayWall, List<CliffLine> ListLine)
        {
            int Count = Bank.Count;
            int Start = 0;
            if (Bank.Closed)
            {
                while (Start < Count && ArrayWall[Start])
                {
                    Start++;
                }

                if (Start == Count)
                {
                    AddStretch(Bank, 0, Count, true, ListLine);
                    return;
                }
            }

            // The last column of a closed line is the first one again.
            int Steps = Count;
            if (Bank.Closed)
            {
                Steps = Count - 1;
            }

            int First = -1;
            for (int S = 0; S <= Steps; S++)
            {
                bool IsWall = S < Steps && ArrayWall[(Start + S) % Steps];
                if (IsWall && First < 0)
                {
                    First = S;
                }
                else if (!IsWall && First >= 0)
                {
                    AddStretch(Bank, Start + First, S - First, false, ListLine);
                    First = -1;
                }
            }
        }

        private static void AddStretch(CliffLine Bank, int First, int Count, bool Closed, List<CliffLine> ListLine)
        {
            if (Count < FewestColumns)
            {
                return;
            }

            int Turn = Bank.Count;
            if (Bank.Closed && !Closed)
            {
                Turn = Bank.Count - 1;
            }

            CliffLine Stretch = new CliffLine(Count, Closed);
            float TotalHeight = 0f;
            for (int C = 0; C < Count; C++)
            {
                int From = (First + C) % Turn;
                Stretch.ArrayX[C] = Bank.ArrayX[From];
                Stretch.ArrayZ[C] = Bank.ArrayZ[From];
                Stretch.ArrayOutX[C] = Bank.ArrayOutX[From];
                Stretch.ArrayOutZ[C] = Bank.ArrayOutZ[From];
                Stretch.ArrayCrestHeight[C] = Bank.ArrayCrestHeight[From];
                Stretch.ArrayFootReach[C] = Bank.ArrayFootReach[From];
                Stretch.ArrayFootHeight[C] = Bank.ArrayFootHeight[From];
                Stretch.ArrayProfile[C] = Bank.ArrayProfile[From];
                Stretch.ArrayPresence[C] = 1f;
                if (!Closed)
                {
                    Stretch.ArrayPresence[C] = Math.Clamp(Math.Min(C, Count - 1 - C) / EndColumns, 0f, 1f);
                }

                TotalHeight += Bank.ArrayCrestHeight[From] - Bank.ArrayFootHeight[From];
            }

            if (TotalHeight / Count > LeastMeanHeight * Meter)
            {
                ListLine.Add(Stretch);
            }
        }
    }
}
