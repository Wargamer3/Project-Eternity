using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A box around some triangles of a model. It holds two smaller boxes, or the triangles themselves when they are few.
    public class SurfaceBranch
    {
        private readonly Vector3 Low;
        private readonly Vector3 High;
        public readonly int FirstTriangle;
        public readonly int TriangleCount;
        // The branches under it, or -1.
        public int FirstChild;
        public int SecondChild;

        public SurfaceBranch(Vector3 Low, Vector3 High, int FirstTriangle, int TriangleCount)
        {
            this.Low = Low;
            this.High = High;
            this.FirstTriangle = FirstTriangle;
            this.TriangleCount = TriangleCount;
            FirstChild = -1;
            SecondChild = -1;
        }

        public bool IsCrossed(Vector3 From, Vector3 Way, float Reach)
        {
            float Enter = 0f;
            float Leave = Reach;
            return IsCrossedAlong(From.X, Way.X, Low.X, High.X, ref Enter, ref Leave) && IsCrossedAlong(From.Y, Way.Y, Low.Y, High.Y, ref Enter, ref Leave)
                && IsCrossedAlong(From.Z, Way.Z, Low.Z, High.Z, ref Enter, ref Leave);
        }

        // Keeps the part of the line between the two sides of the box on one axis.
        private static bool IsCrossedAlong(float From, float Way, float LowSide, float HighSide, ref float Enter, ref float Leave)
        {
            if (Math.Abs(Way) < 0.0000001f)
            {
                return From >= LowSide && From <= HighSide;
            }

            float ToLow = (LowSide - From) / Way;
            float ToHigh = (HighSide - From) / Way;
            Enter = Math.Max(Enter, Math.Min(ToLow, ToHigh));
            Leave = Math.Min(Leave, Math.Max(ToLow, ToHigh));
            return Enter <= Leave;
        }
    }
}
