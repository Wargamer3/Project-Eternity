using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class SurfaceTriangle
    {
        private readonly Vector3 First;
        private readonly Vector3 ToSecond;
        private readonly Vector3 ToThird;
        private readonly bool HasTwoSides;
        public readonly Vector3 Middle;

        public SurfaceTriangle(Vector3 First, Vector3 Second, Vector3 Third, bool HasTwoSides)
        {
            this.First = First;
            ToSecond = Second - First;
            ToThird = Third - First;
            this.HasTwoSides = HasTwoSides;
            Middle = (First + Second + Third) / 3f;
        }

        public void Widen(ref Vector3 Low, ref Vector3 High)
        {
            Low = Vector3.Min(Low, Vector3.Min(First, Vector3.Min(First + ToSecond, First + ToThird)));
            High = Vector3.Max(High, Vector3.Max(First, Vector3.Max(First + ToSecond, First + ToThird)));
        }

        // Whether the line from From to From + Way * Reach meets the side that is drawn.
        public bool Hides(Vector3 From, Vector3 Way, float Reach)
        {
            Vector3 Across = Vector3.Cross(Way, ToThird);
            // Above 0 when the line meets the front of the triangle.
            float Facing = Vector3.Dot(ToSecond, Across);
            if (Math.Abs(Facing) < 0.0000001f || (Facing < 0f && !HasTwoSides))
            {
                return false;
            }

            Vector3 Offset = From - First;
            float AlongSecond = Vector3.Dot(Offset, Across) / Facing;
            if (AlongSecond < 0f || AlongSecond > 1f)
            {
                return false;
            }

            Vector3 Turned = Vector3.Cross(Offset, ToSecond);
            float AlongThird = Vector3.Dot(Way, Turned) / Facing;
            if (AlongThird < 0f || AlongSecond + AlongThird > 1f)
            {
                return false;
            }

            float Distance = Vector3.Dot(ToThird, Turned) / Facing;
            return Distance > 0f && Distance < Reach;
        }
    }
}
