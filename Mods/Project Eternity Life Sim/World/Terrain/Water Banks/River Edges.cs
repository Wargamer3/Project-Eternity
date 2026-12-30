using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The two edges of a river, half its width away from its course on each side.
    internal static class RiverEdges
    {
        // How many columns the banks take to start again out of a lake.
        private const float LakeColumns = 1.5f;

        // Corner is where the chunk that holds the river starts. Inside the lakes the river joins, their own edges stand for its banks.
        internal static List<WaterEdgeLine> GetEdges(WaterVolume River, Vector2 Corner, CliffGround Ground, List<Lake> ListLake)
        {
            List<Vector3> ListMiddle = GetMiddlePoints(River.Course, Corner, Ground);
            List<WaterEdgeLine> ListEdge = new List<WaterEdgeLine>();
            float HalfWidth = River.Width * 0.5f;
            for (int S = 0; S < 2; S++)
            {
                WaterEdgeLine Edge = new WaterEdgeLine(false, 1f - S * 2f, River.Width);
                Vector2[] ArrayOutward = new Vector2[ListMiddle.Count];
                Vector2[] ArrayPlace = new Vector2[ListMiddle.Count];
                for (int M = 0; M < ListMiddle.Count; M++)
                {
                    ArrayOutward[M] = GetRightward(ListMiddle, M) * Edge.Side;
                    ArrayPlace[M] = new Vector2(ListMiddle[M].X, ListMiddle[M].Y) + ArrayOutward[M] * HalfWidth;
                }

                float[] ArrayLakeShare = GetLakeShares(River, ArrayPlace, ListLake);
                for (int M = 0; M < ListMiddle.Count; M++)
                {
                    Edge.Add(ArrayPlace[M], ArrayOutward[M], ListMiddle[M].Z, 1f - ArrayLakeShare[M]);
                }

                ListEdge.Add(Edge);
            }

            return ListEdge;
        }

        // 1 for the places inside a lake the river joins, down to 0 a few columns out of it.
        private static float[] GetLakeShares(WaterVolume River, Vector2[] ArrayPlace, List<Lake> ListLake)
        {
            float[] ArrayInLake = new float[ArrayPlace.Length];
            foreach (Lake JoinedLake in ListLake)
            {
                if (!JoinedLake.IsJoinedBy(River))
                {
                    continue;
                }

                for (int P = 0; P < ArrayPlace.Length; P++)
                {
                    if (JoinedLake.GetInside(ArrayPlace[P]) > 0f)
                    {
                        ArrayInLake[P] = 1f;
                    }
                }
            }

            return RowFilter.Blur(ArrayInLake, LakeColumns, false);
        }

        // Points along the middle of the river, with its level in Z.
        private static List<Vector3> GetMiddlePoints(RiverCourse Course, Vector2 Corner, CliffGround Ground)
        {
            List<Vector3> ListMiddle = new List<Vector3>();
            Vector3 Shift = new Vector3(Corner, 0f);
            float Ahead = 0f;
            for (int S = 1; S < Course.ListSamples.Count; S++)
            {
                Vector3 Start = Course.ListSamples[S - 1] + Shift;
                Vector3 End = Course.ListSamples[S] + Shift;
                float Length = Vector2.Distance(new Vector2(Start.X, Start.Y), new Vector2(End.X, End.Y));
                while (Ahead < Length)
                {
                    Vector3 Middle = Vector3.Lerp(Start, End, Ahead / Length);
                    ListMiddle.Add(Middle);
                    Ahead += Ground.GetSpacing(Middle.X, Middle.Y) * WaterEdgeLine.ColumnStep;
                }

                Ahead -= Length;
            }

            return ListMiddle;
        }

        // Points to the right of the way the river flows, evenly along its bends.
        private static Vector2 GetRightward(List<Vector3> ListMiddle, int Column)
        {
            Vector3 Along = ListMiddle[Math.Min(ListMiddle.Count - 1, Column + 2)] - ListMiddle[Math.Max(0, Column - 2)];
            return Vector2.Normalize(new Vector2(-Along.Y, Along.X));
        }
    }
}
