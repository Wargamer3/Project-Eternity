using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How thick a weapon model is along the line that goes through the hand, its Y axis, in its own units.
    public sealed class WeaponHandle
    {
        private const int SliceCount = 96;
        // The thickness of a slice is measured that many ways around the line.
        private const int WayCount = 8;
        private const int FewestWays = 5;

        public readonly float Lowest;
        public readonly float Highest;
        // From the lowest to the highest, 0 where the line isn't in the model.
        private readonly List<float> ListRadius;

        // ListTriangle: three points each.
        public WeaponHandle(List<Vector3> ListTriangle)
        {
            BoundingBox Bounds = BoundingBox.CreateFromPoints(ListTriangle);
            Lowest = Bounds.Min.Y;
            Highest = Bounds.Max.Y;
            ListRadius = new List<float>();
            float[] ArrayDistance = new float[SliceCount * WayCount];
            Array.Fill(ArrayDistance, float.MaxValue);
            List<Vector2> ListCut = new List<Vector2>();
            for (int T = 0; T + 2 < ListTriangle.Count; T += 3)
            {
                CutTriangle(ArrayDistance, ListCut, ListTriangle[T], ListTriangle[T + 1], ListTriangle[T + 2]);
            }

            for (int S = 0; S < SliceCount; S++)
            {
                ListRadius.Add(GetAverage(ArrayDistance, S * WayCount));
            }
        }

        // The average around a height, 0 when there is nothing to hold there.
        public float GetRadius(float Height, float HalfWidth)
        {
            float Total = 0f;
            int Count = 0;
            for (int S = 0; S < SliceCount; S++)
            {
                if (ListRadius[S] > 0f && MathF.Abs(GetHeight(S) - Height) <= HalfWidth)
                {
                    Total += ListRadius[S];
                    Count++;
                }
            }

            if (Count == 0)
            {
                return 0f;
            }

            return Total / Count;
        }

        private float GetHeight(int Slice)
        {
            return Lowest + (Highest - Lowest) * (Slice + .5f) / SliceCount;
        }

        private void CutTriangle(float[] ArrayDistance, List<Vector2> ListCut, Vector3 First, Vector3 Second, Vector3 Third)
        {
            float Bottom = MathF.Min(First.Y, MathF.Min(Second.Y, Third.Y));
            float Top = MathF.Max(First.Y, MathF.Max(Second.Y, Third.Y));
            int FirstSlice = Math.Max(0, Convert.ToInt32(MathF.Ceiling((Bottom - Lowest) / (Highest - Lowest) * SliceCount - .5f)));
            for (int S = FirstSlice; S < SliceCount && GetHeight(S) <= Top; S++)
            {
                float Height = GetHeight(S);
                ListCut.Clear();
                CutEdge(ListCut, First, Second, Height);
                CutEdge(ListCut, Second, Third, Height);
                CutEdge(ListCut, Third, First, Height);
                if (ListCut.Count >= 2)
                {
                    MeasureCut(ArrayDistance, S * WayCount, ListCut[0], ListCut[1]);
                }
            }
        }

        private static void CutEdge(List<Vector2> ListCut, Vector3 Start, Vector3 End, float Height)
        {
            if ((Start.Y < Height) == (End.Y < Height))
            {
                return;
            }

            Vector3 Cut = Vector3.Lerp(Start, End, (Height - Start.Y) / (End.Y - Start.Y));
            ListCut.Add(new Vector2(Cut.X, Cut.Z));
        }

        // What is closest to the line counts: a guard goes around the fingers, not through them.
        private static void MeasureCut(float[] ArrayDistance, int FirstWay, Vector2 Start, Vector2 End)
        {
            Vector2 Side = End - Start;
            for (int W = 0; W < WayCount; W++)
            {
                Vector2 Way = new Vector2(MathF.Cos(MathHelper.TwoPi * W / WayCount), MathF.Sin(MathHelper.TwoPi * W / WayCount));
                float Facing = Way.X * Side.Y - Way.Y * Side.X;
                if (MathF.Abs(Facing) < 1e-9f)
                {
                    continue;
                }

                float Distance = (Start.X * Side.Y - Start.Y * Side.X) / Facing;
                float Share = (Start.X * Way.Y - Start.Y * Way.X) / Facing;
                if (Distance > 0f && Share >= 0f && Share <= 1f)
                {
                    ArrayDistance[FirstWay + W] = MathF.Min(ArrayDistance[FirstWay + W], Distance);
                }
            }
        }

        private static float GetAverage(float[] ArrayDistance, int FirstWay)
        {
            float Total = 0f;
            int Count = 0;
            for (int W = 0; W < WayCount; W++)
            {
                if (ArrayDistance[FirstWay + W] < float.MaxValue)
                {
                    Total += ArrayDistance[FirstWay + W];
                    Count++;
                }
            }

            if (Count < FewestWays)
            {
                return 0f;
            }

            return Total / Count;
        }
    }
}
