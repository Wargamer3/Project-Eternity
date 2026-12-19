using System;
using System.Numerics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Tests on the horizontal plane. Heights are ignored.
    /// </summary>
    public static class PlanarGeometry
    {
        /// <summary>
        /// Inside or on the edges of the triangle. A triangle without area holds nothing.
        /// </summary>
        public static bool IsInTriangle(Vector3 Point, Vector3 Corner0, Vector3 Corner1, Vector3 Corner2)
        {
            float DoubleArea = (Corner1.X - Corner0.X) * (Corner2.Y - Corner0.Y) - (Corner1.Y - Corner0.Y) * (Corner2.X - Corner0.X);
            if (DoubleArea == 0f)
            {
                return false;
            }

            return IsOnSameSide(Point, Corner2, Corner0, Corner1) && IsOnSameSide(Point, Corner0, Corner1, Corner2) && IsOnSameSide(Point, Corner1, Corner2, Corner0);
        }

        /// <summary>
        /// Where the segment from FirstStart to FirstEnd crosses the segment from SecondStart to SecondEnd.
        /// Nearly parallel segments never cross.
        /// </summary>
        public static bool GetSegmentIntersection(Vector3 FirstStart, Vector3 FirstEnd, Vector3 SecondStart, Vector3 SecondEnd, out Vector3 Intersection)
        {
            Intersection = Vector3.Zero;

            Vector2 FirstSpan = new Vector2(FirstEnd.X - FirstStart.X, FirstEnd.Y - FirstStart.Y);
            Vector2 SecondSpan = new Vector2(SecondEnd.X - SecondStart.X, SecondEnd.Y - SecondStart.Y);
            float Cross = FirstSpan.X * SecondSpan.Y - FirstSpan.Y * SecondSpan.X;
            if (Cross * Cross <= 1e-4f)
            {
                return false;
            }

            Vector2 StartOffset = new Vector2(SecondStart.X - FirstStart.X, SecondStart.Y - FirstStart.Y);
            float FirstFraction = (StartOffset.X * SecondSpan.Y - StartOffset.Y * SecondSpan.X) / Cross;
            if (FirstFraction < 0f || FirstFraction > 1f)
            {
                return false;
            }

            Intersection = FirstStart + (FirstEnd - FirstStart) * FirstFraction;

            return Intersection.X >= MathF.Min(SecondStart.X, SecondEnd.X) && Intersection.X <= MathF.Max(SecondStart.X, SecondEnd.X)
                && Intersection.Y >= MathF.Min(SecondStart.Y, SecondEnd.Y) && Intersection.Y <= MathF.Max(SecondStart.Y, SecondEnd.Y);
        }

        public static float GetDistanceSquared(Vector3 First, Vector3 Second)
        {
            Vector2 Offset = new Vector2(Second.X - First.X, Second.Y - First.Y);

            return Offset.LengthSquared();
        }

        /// <summary>
        /// Squared distance between the closest points of the segment from FirstStart to FirstEnd and the segment from SecondStart to SecondEnd.
        /// </summary>
        public static float GetSegmentDistanceSquared(Vector3 FirstStart, Vector3 FirstEnd, Vector3 SecondStart, Vector3 SecondEnd)
        {
            Vector2 FirstSpan = new Vector2(FirstEnd.X - FirstStart.X, FirstEnd.Y - FirstStart.Y);
            Vector2 SecondSpan = new Vector2(SecondEnd.X - SecondStart.X, SecondEnd.Y - SecondStart.Y);
            Vector2 StartOffset = new Vector2(FirstStart.X - SecondStart.X, FirstStart.Y - SecondStart.Y);
            float FirstLengthSquared = Vector2.Dot(FirstSpan, FirstSpan);
            float SecondLengthSquared = Vector2.Dot(SecondSpan, SecondSpan);
            float SecondAlongOffset = Vector2.Dot(SecondSpan, StartOffset);
            float FirstFraction = 0f;
            float SecondFraction = 0f;

            if (FirstLengthSquared <= 1e-8f && SecondLengthSquared <= 1e-8f)
            {
                return StartOffset.LengthSquared();
            }

            if (FirstLengthSquared <= 1e-8f)
            {
                SecondFraction = Math.Clamp(SecondAlongOffset / SecondLengthSquared, 0f, 1f);
            }
            else
            {
                float FirstAlongOffset = Vector2.Dot(FirstSpan, StartOffset);
                if (SecondLengthSquared <= 1e-8f)
                {
                    FirstFraction = Math.Clamp(-FirstAlongOffset / FirstLengthSquared, 0f, 1f);
                }
                else
                {
                    float SpanDot = Vector2.Dot(FirstSpan, SecondSpan);
                    float Denominator = FirstLengthSquared * SecondLengthSquared - SpanDot * SpanDot;
                    if (Denominator > 1e-8f)
                    {
                        FirstFraction = Math.Clamp((SpanDot * SecondAlongOffset - FirstAlongOffset * SecondLengthSquared) / Denominator, 0f, 1f);
                    }

                    SecondFraction = (SpanDot * FirstFraction + SecondAlongOffset) / SecondLengthSquared;
                    if (SecondFraction < 0f)
                    {
                        SecondFraction = 0f;
                        FirstFraction = Math.Clamp(-FirstAlongOffset / FirstLengthSquared, 0f, 1f);
                    }
                    else if (SecondFraction > 1f)
                    {
                        SecondFraction = 1f;
                        FirstFraction = Math.Clamp((SpanDot - FirstAlongOffset) / FirstLengthSquared, 0f, 1f);
                    }
                }
            }

            Vector2 ClosestOffset = StartOffset + FirstSpan * FirstFraction - SecondSpan * SecondFraction;

            return ClosestOffset.LengthSquared();
        }

        private static bool IsOnSameSide(Vector3 Point, Vector3 Reference, Vector3 EdgeStart, Vector3 EdgeEnd)
        {
            Vector2 Edge = new Vector2(EdgeEnd.X - EdgeStart.X, EdgeEnd.Y - EdgeStart.Y);
            float PointCross = Edge.X * (Point.Y - EdgeStart.Y) - Edge.Y * (Point.X - EdgeStart.X);
            float ReferenceCross = Edge.X * (Reference.Y - EdgeStart.Y) - Edge.Y * (Reference.X - EdgeStart.X);

            return PointCross * ReferenceCross >= 0f;
        }
    }
}
