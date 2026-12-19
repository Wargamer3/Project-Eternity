using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A SpeedTree curve, as SpeedTreeRT's stBezierSpline reads it from text such as "BezierSpline min max variance { count x y tx ty length ... }".
    /// Each point has a unit tangent and a length; between two points the curve is the cubic Bezier through
    /// P0, P0 + T0 * L0, P1 - T1 * L1 and P1. The curve is sampled into 500 evenly spaced values over x in [0, 1],
    /// which the evaluation interpolates, scales from [0, 1] to [Minimum, Maximum] and moves by a random amount up to Variance.
    /// </summary>
    public sealed class SpeedTreeBezierSpline
    {
        private const int TableSize = 500;
        private const float TableLastIndex = 499f;
        private const float TableStep = 0.002004008f;

        public float Variance;
        public float Minimum;
        public float Maximum;
        private readonly List<Vector2> ListPosition;
        private readonly List<Vector2> ListTangent;
        private readonly List<float> ListLength;
        private readonly List<Vector2> ListControlPoint;
        private readonly float[] ArrayTableValue;

        public int PointCount
        {
            get { return ListPosition.Count; }
        }

        public SpeedTreeBezierSpline()
        {
            ListPosition = new List<Vector2>();
            ListTangent = new List<Vector2>();
            ListLength = new List<float>();
            ListControlPoint = new List<Vector2>();
            ArrayTableValue = new float[TableSize];
        }

        public static SpeedTreeBezierSpline Parse(string Text)
        {
            SpeedTreeBezierSpline Spline = new SpeedTreeBezierSpline();
            List<string> ListWord = SplitWords(Text);
            int WordIndex = 0;
            if (ListWord.Count == 0 || ListWord[0] != "BezierSpline")
            {
                Spline.CreateEvenlySpacedPoints();
                return Spline;
            }

            Spline.Minimum = ParseNumber(GetWord(ListWord, 1));
            Spline.Maximum = ParseNumber(GetWord(ListWord, 2));
            Spline.Variance = ParseNumber(GetWord(ListWord, 3));
            WordIndex = 4;
            if (GetWord(ListWord, WordIndex) == "{")
            {
                int PointCount = ParseInteger(GetWord(ListWord, WordIndex + 1));
                WordIndex += 2;
                for (int P = 0; P < PointCount; ++P)
                {
                    Vector2 Position = new Vector2(ParseNumber(GetWord(ListWord, WordIndex)), ParseNumber(GetWord(ListWord, WordIndex + 1)));
                    Vector2 Tangent = new Vector2(ParseNumber(GetWord(ListWord, WordIndex + 2)), ParseNumber(GetWord(ListWord, WordIndex + 3)));
                    float Length = ParseNumber(GetWord(ListWord, WordIndex + 4));
                    WordIndex += 5;
                    Spline.AddPoint(Position, Tangent, Length);
                }
            }

            Spline.CreateEvenlySpacedPoints();
            return Spline;
        }

        /// <summary>
        /// The curve's value at Position in [0, 1] plus a random amount between -Variance and Variance,
        /// scaled by the curve's own value in [0, 1] when ScaleVarianceByValue is set. A draw is made even when Variance is 0.
        /// </summary>
        public float Evaluate(float Position, bool ScaleVarianceByValue, SpeedTreeRandom Random)
        {
            float TableValue = GetTableValue(Position);
            float Range = Maximum - Minimum;
            float Scaled = Range * TableValue;
            float Value = Scaled + Minimum;
            float Offset = Random.GetUniform(-Variance, Variance);
            if (ScaleVarianceByValue)
            {
                float ScaledOffset = Offset * TableValue;
                return ScaledOffset + Value;
            }

            return Offset + Value;
        }

        /// <summary>
        /// The curve's value at Position in [0, 1], scaled from [0, 1] to [Minimum, Maximum], without drawing a variance.
        /// </summary>
        public float GetValue(float Position)
        {
            float TableValue = GetTableValue(Position);
            float Range = Maximum - Minimum;
            float Scaled = Range * TableValue;
            return Scaled + Minimum;
        }

        /// <summary>
        /// A random amount up to Variance times the curve's sample nearest to Position, without the curve's value itself.
        /// </summary>
        public float GetVarianceOffset(float Position, SpeedTreeRandom Random)
        {
            float TablePosition = Position * TableLastIndex;
            int Index = Convert.ToInt32(Math.Truncate(TablePosition + 0.5f));
            float Reach = Variance * ArrayTableValue[Index];
            return Random.GetUniform(-Reach, Reach);
        }

        /// <summary>
        /// The curve's sampled value in [0, 1] at Position, interpolated between the two nearest of its 500 samples.
        /// </summary>
        public float GetTableValue(float Position)
        {
            float TablePosition = Position * TableLastIndex;
            int Index = Convert.ToInt32(Math.Truncate(TablePosition));
            if (Index == TableSize - 1)
            {
                return ArrayTableValue[TableSize - 1];
            }

            float Low = ArrayTableValue[Index];
            float High = ArrayTableValue[Index + 1];
            float Difference = High - Low;
            float IndexStart = Convert.ToSingle(Index) * TableStep;
            float Offset = Position - IndexStart;
            float Fraction = Offset / TableStep;
            float Interpolated = Difference * Fraction;
            return Interpolated + Low;
        }

        private void AddPoint(Vector2 Position, Vector2 Tangent, float Length)
        {
            Vector2 UnitTangent = NormalizeAsGame(Tangent);
            if (ListPosition.Count > 0)
            {
                int Last = ListPosition.Count - 1;
                Vector2 PreviousReach = MultiplyAsGame(ListTangent[Last], ListLength[Last]);
                ListControlPoint.Add(AddAsGame(ListPosition[Last], PreviousReach));
                Vector2 Reach = MultiplyAsGame(UnitTangent, Length);
                ListControlPoint.Add(SubtractAsGame(Position, Reach));
            }

            ListPosition.Add(Position);
            ListControlPoint.Add(Position);
            ListTangent.Add(UnitTangent);
            ListLength.Add(Length);
        }

        /// <summary>
        /// Samples the curve's segments at an even step in their own parameter, then for each of the 500 table positions x = index / 500
        /// interpolates the value between the two samples around x. The first and last entries are the end points.
        /// </summary>
        private void CreateEvenlySpacedPoints()
        {
            int PointCount = ListPosition.Count;
            if (PointCount <= 1)
            {
                return;
            }

            List<Vector2> ListSample = new List<Vector2>();
            float Step = Convert.ToSingle(PointCount - 1) / Convert.ToSingle(TableSize - 1);
            float Parameter = 0f;
            bool IsFull = false;
            for (int S = 0; S < PointCount - 1; ++S)
            {
                if (ListSample.Count >= TableSize)
                {
                    IsFull = true;
                    break;
                }

                while (Parameter < 1f)
                {
                    ListSample.Add(EvaluateSegment(S, Parameter));
                    Parameter = Parameter + Step;
                }

                Parameter = Parameter - 1f;
            }

            if (!IsFull && ListSample.Count < TableSize)
            {
                ListSample.Add(ListPosition[PointCount - 1]);
            }

            while (ListSample.Count < TableSize + 1)
            {
                ListSample.Add(Vector2.Zero);
            }

            ArrayTableValue[0] = ListControlPoint[0].Y;
            int SearchStart = 0;
            int SampleIndex = 0;
            for (int T = 1; T < TableSize - 1; ++T)
            {
                float X = Convert.ToSingle(T) / Convert.ToSingle(TableSize);
                int SearchIndex = SearchStart;
                if (SearchIndex < TableSize - 1)
                {
                    while (true)
                    {
                        Vector2 SampleLow = GetSample(ListSample, SampleIndex);
                        Vector2 SampleHigh = GetSample(ListSample, SampleIndex + 1);
                        if (!(X < SampleLow.X) && !float.IsNaN(X) && !float.IsNaN(SampleLow.X) && X < SampleHigh.X)
                        {
                            SearchStart = SearchIndex;
                            break;
                        }

                        ++SearchIndex;
                        ++SampleIndex;
                        if (SearchIndex >= TableSize - 1)
                        {
                            break;
                        }
                    }
                }

                Vector2 Low = GetSample(ListSample, SampleIndex);
                Vector2 High = GetSample(ListSample, SampleIndex + 1);
                float Fraction = (X - Low.X) / (High.X - Low.X);
                float Difference = High.Y - Low.Y;
                float Interpolated = Difference * Fraction;
                ArrayTableValue[T] = Interpolated + Low.Y;
            }

            ArrayTableValue[TableSize - 1] = ListPosition[PointCount - 1].Y;
        }

        private static Vector2 GetSample(List<Vector2> ListSample, int Index)
        {
            if (Index < ListSample.Count)
            {
                return ListSample[Index];
            }

            return Vector2.Zero;
        }

        /// <summary>
        /// De Casteljau on the segment's four control points, in the game's order of single precision operations.
        /// </summary>
        private Vector2 EvaluateSegment(int Segment, float Parameter)
        {
            Vector2 P0 = ListControlPoint[Segment * 3];
            Vector2 P1 = ListControlPoint[Segment * 3 + 1];
            Vector2 P2 = ListControlPoint[Segment * 3 + 2];
            Vector2 P3 = ListControlPoint[Segment * 3 + 3];
            float AX = Lerp(P0.X, P1.X, Parameter);
            float AY = Lerp(P0.Y, P1.Y, Parameter);
            float CX = Lerp(P2.X, P3.X, Parameter);
            float CY = Lerp(P2.Y, P3.Y, Parameter);
            float BX = Lerp(P1.X, P2.X, Parameter);
            float BY = Lerp(P1.Y, P2.Y, Parameter);
            float EX = Lerp(BX, CX, Parameter);
            float DX = Lerp(AX, BX, Parameter);
            float EY = Lerp(BY, CY, Parameter);
            float DY = Lerp(AY, BY, Parameter);
            return new Vector2(Lerp(DX, EX, Parameter), Lerp(DY, EY, Parameter));
        }

        private static float Lerp(float From, float To, float Parameter)
        {
            float Difference = To - From;
            float Scaled = Difference * Parameter;
            return Scaled + From;
        }

        private static Vector2 NormalizeAsGame(Vector2 Value)
        {
            float SquareX = Value.X * Value.X;
            float Sum = SquareX + 0f;
            float SquareY = Value.Y * Value.Y;
            Sum = SquareY + Sum;
            float Length = MathF.Sqrt(Sum);
            if (Length == 0f)
            {
                return Value;
            }

            return new Vector2(Value.X / Length, Value.Y / Length);
        }

        private static Vector2 MultiplyAsGame(Vector2 Value, float Scale)
        {
            return new Vector2(Value.X * Scale, Value.Y * Scale);
        }

        private static Vector2 AddAsGame(Vector2 Left, Vector2 Right)
        {
            return new Vector2(Right.X + Left.X, Right.Y + Left.Y);
        }

        private static Vector2 SubtractAsGame(Vector2 Left, Vector2 Right)
        {
            return new Vector2(Left.X - Right.X, Left.Y - Right.Y);
        }

        private static string GetWord(List<string> ListWord, int Index)
        {
            if (Index < ListWord.Count)
            {
                return ListWord[Index];
            }

            return string.Empty;
        }

        private static List<string> SplitWords(string Text)
        {
            List<string> ListWord = new List<string>();
            int Start = -1;
            for (int C = 0; C < Text.Length; ++C)
            {
                bool IsSpace = Text[C] == ' ' || Text[C] == '\t' || Text[C] == '\n' || Text[C] == '\r';
                if (IsSpace)
                {
                    if (Start >= 0)
                    {
                        ListWord.Add(Text.Substring(Start, C - Start));
                        Start = -1;
                    }
                }
                else if (Start < 0)
                {
                    Start = C;
                }
            }

            if (Start >= 0)
            {
                ListWord.Add(Text.Substring(Start));
            }

            return ListWord;
        }

        private static int ParseInteger(string Word)
        {
            int Index = 0;
            bool IsNegative = false;
            if (Index < Word.Length && (Word[Index] == '-' || Word[Index] == '+'))
            {
                IsNegative = Word[Index] == '-';
                ++Index;
            }

            int Value = 0;
            while (Index < Word.Length && Word[Index] >= '0' && Word[Index] <= '9')
            {
                Value = Value * 10 + (Word[Index] - '0');
                ++Index;
            }

            if (IsNegative)
            {
                return -Value;
            }

            return Value;
        }

        /// <summary>
        /// SpeedTreeRT's own decimal reader, digit by digit in single precision, so the curves get the game's exact values.
        /// </summary>
        public static float ParseNumber(string Word)
        {
            int Length = Word.Length;
            int Index = 0;
            float Value = 0f;
            bool IsNegative = false;
            if (Length == 0)
            {
                return Value;
            }

            while (Index != Length && (Word[Index] == ' ' || Word[Index] == '\t' || Word[Index] == '\n' || Word[Index] == '\r'))
            {
                ++Index;
            }

            if (Index != Length && Word[Index] == '-')
            {
                IsNegative = true;
                ++Index;
            }
            else if (Index != Length && Word[Index] == '+')
            {
                ++Index;
            }

            if (Index != Length)
            {
                while (Index != Length && Word[Index] >= '0' && Word[Index] <= '9')
                {
                    float Shifted = Value * 10f;
                    float Digit = Word[Index] - '0';
                    Value = Digit + Shifted;
                    ++Index;
                }

                if (Index != Length && Word[Index] == '.')
                {
                    ++Index;
                    float Scale = 0.1f;
                    while (Index != Length && Word[Index] >= '0' && Word[Index] <= '9')
                    {
                        float Digit = Word[Index] - '0';
                        float Fraction = Digit * Scale;
                        Scale = Scale * 0.1f;
                        Value = Fraction + Value;
                        ++Index;
                    }
                }

                if (Index != Length && (Word[Index] == 'e' || Word[Index] == 'E'))
                {
                    int Exponent = ParseInteger(Word.Substring(Index + 1));
                    float Power = Convert.ToSingle(Math.Pow(10.0, Convert.ToSingle(Exponent)));
                    Value = Power * Value;
                }
            }

            if (IsNegative)
            {
                return -Value;
            }

            return Value;
        }
    }
}
