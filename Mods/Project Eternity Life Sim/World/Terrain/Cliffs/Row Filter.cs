using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Smooths values measured one after another along a line, which can close on itself.
    internal static class RowFilter
    {
        internal static float[] Blur(float[] ArrayValue, float Sigma, bool Closed)
        {
            int Reach = Convert.ToInt32(MathF.Floor(Sigma * 4f + 0.5f));
            float[] ArrayWeight = new float[Reach + 1];
            float Total = 1f;
            ArrayWeight[0] = 1f;
            for (int W = 1; W <= Reach; W++)
            {
                ArrayWeight[W] = MathF.Exp(-0.5f * W * W / (Sigma * Sigma));
                Total += ArrayWeight[W] * 2f;
            }

            float[] ArrayBlurred = new float[ArrayValue.Length];
            for (int V = 0; V < ArrayValue.Length; V++)
            {
                float Sum = ArrayValue[V];
                for (int W = 1; W <= Reach; W++)
                {
                    Sum += (ReadAt(ArrayValue, V - W, Closed) + ReadAt(ArrayValue, V + W, Closed)) * ArrayWeight[W];
                }

                ArrayBlurred[V] = Sum / Total;
            }

            return ArrayBlurred;
        }

        // The highest value within Reach places on each side.
        internal static float[] Highest(float[] ArrayValue, int Reach, bool Closed)
        {
            float[] ArrayHighest = new float[ArrayValue.Length];
            for (int V = 0; V < ArrayValue.Length; V++)
            {
                float Best = ArrayValue[V];
                for (int R = -Reach; R <= Reach; R++)
                {
                    Best = Math.Max(Best, ReadAt(ArrayValue, V + R, Closed));
                }

                ArrayHighest[V] = Best;
            }

            return ArrayHighest;
        }

        // How much the values change from one place to the next, around each of them.
        internal static float[] GetSlopes(float[] ArrayValue)
        {
            int Last = ArrayValue.Length - 1;
            float[] ArraySlope = new float[ArrayValue.Length];
            for (int V = 0; V <= Last; V++)
            {
                int Before = Math.Max(0, V - 1);
                int After = Math.Min(Last, V + 1);
                ArraySlope[V] = (ArrayValue[After] - ArrayValue[Before]) / Math.Max(1, After - Before);
            }

            return ArraySlope;
        }

        // The value at a place between those of ArrayPlace, which go up.
        internal static float ReadBetween(float[] ArrayPlace, float[] ArrayValue, float Place)
        {
            int Last = ArrayPlace.Length - 1;
            if (Place <= ArrayPlace[0])
            {
                return ArrayValue[0];
            }
            if (Place >= ArrayPlace[Last])
            {
                return ArrayValue[Last];
            }

            int Next = 1;
            while (ArrayPlace[Next] < Place)
            {
                Next++;
            }

            float Span = ArrayPlace[Next] - ArrayPlace[Next - 1];
            if (Span <= 0f)
            {
                return ArrayValue[Next];
            }

            return ArrayValue[Next - 1] + (ArrayValue[Next] - ArrayValue[Next - 1]) * (Place - ArrayPlace[Next - 1]) / Span;
        }

        // From 0 to 1 with an even start and end.
        internal static float Ease(float Share)
        {
            float Held = Math.Clamp(Share, 0f, 1f);
            return Held * Held * (3f - 2f * Held);
        }

        private static float ReadAt(float[] ArrayValue, int Place, bool Closed)
        {
            int Count = ArrayValue.Length;
            if (Closed)
            {
                return ArrayValue[((Place % Count) + Count) % Count];
            }

            return ArrayValue[Math.Clamp(Place, 0, Count - 1)];
        }
    }
}
