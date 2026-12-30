using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Makes a road gentle enough to walk on and to pull a cart along.
    /// </summary>
    public static class RoadGrade
    {
        // The most the road climbs for each unit of its length.
        private const float SteepestSlope = 0.18f;
        // A road up a mountain stays steep rather than run at the bottom of a trench.
        private const float DeepestCut = 1.5f * PracticeMath.UnitsPerMeter;

        /// <summary>
        /// Cuts the road into the hills it goes over. When it goes on past its ends, they keep their height, and the road is raised next to an end that stays higher than it.
        /// </summary>
        public static void Soften(List<Vector2> ListPoint, float[] ArrayHeight, bool KeepsEnds)
        {
            int Last = ListPoint.Count - 1;
            float FirstHeight = ArrayHeight[0];
            float LastHeight = ArrayHeight[Last];
            float[] ArrayGround = new float[ArrayHeight.Length];
            Array.Copy(ArrayHeight, ArrayGround, ArrayHeight.Length);
            for (int P = 1; P <= Last; P++)
            {
                ArrayHeight[P] = Math.Min(ArrayHeight[P], ArrayHeight[P - 1] + GetLongestClimb(ListPoint, P));
            }

            for (int P = Last; P > 0; P--)
            {
                ArrayHeight[P - 1] = Math.Min(ArrayHeight[P - 1], ArrayHeight[P] + GetLongestClimb(ListPoint, P));
            }

            if (KeepsEnds)
            {
                RaiseTowardEnds(ListPoint, ArrayHeight, FirstHeight, LastHeight);
            }

            for (int P = 0; P <= Last; P++)
            {
                ArrayHeight[P] = MathHelper.Clamp(ArrayHeight[P], ArrayGround[P] - DeepestCut, ArrayGround[P] + DeepestCut);
            }
        }

        private static void RaiseTowardEnds(List<Vector2> ListPoint, float[] ArrayHeight, float FirstHeight, float LastHeight)
        {
            int Last = ListPoint.Count - 1;
            ArrayHeight[0] = FirstHeight;
            for (int P = 1; P < Last; P++)
            {
                ArrayHeight[P] = Math.Max(ArrayHeight[P], ArrayHeight[P - 1] - GetLongestClimb(ListPoint, P));
            }

            ArrayHeight[Last] = LastHeight;
            for (int P = Last; P > 1; P--)
            {
                ArrayHeight[P - 1] = Math.Max(ArrayHeight[P - 1], ArrayHeight[P] - GetLongestClimb(ListPoint, P));
            }
        }

        // How much the road can climb between this point and the one before.
        private static float GetLongestClimb(List<Vector2> ListPoint, int PointIndex)
        {
            return Vector2.Distance(ListPoint[PointIndex - 1], ListPoint[PointIndex]) * SteepestSlope;
        }
    }
}
