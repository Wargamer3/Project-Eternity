using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.Core.Graphics
{
    // The collider of a tree's trunk: the outline of its bark between two heights near the foot, raised into a prism from the ground.
    public sealed class TreeTrunkHull
    {
        // In heights of the tree: the slice of bark the outline is taken from, and the top of the prism.
        const float SliceBottom = 0.03f;
        const float SliceTop = 0.12f;

        public readonly List<Vector3> ListPositions;
        public readonly List<int> ListIndices;

        public TreeTrunkHull(List<Vector3> ListTrunkPoints, float TreeHeight)
        {
            ListPositions = new List<Vector3>();
            ListIndices = new List<int>();
            List<Vector2> ListSlice = new List<Vector2>();
            foreach (Vector3 Point in ListTrunkPoints)
            {
                if (Point.Y >= SliceBottom * TreeHeight && Point.Y <= SliceTop * TreeHeight)
                {
                    ListSlice.Add(new Vector2(Point.X, Point.Z));
                }
            }

            List<Vector2> ListOutline = GetConvexHull(ListSlice);
            if (ListOutline.Count < 3)
            {
                return;
            }

            float Top = SliceTop * TreeHeight;
            foreach (Vector2 Corner in ListOutline)
            {
                ListPositions.Add(new Vector3(Corner.X, 0f, Corner.Y));
            }
            foreach (Vector2 Corner in ListOutline)
            {
                ListPositions.Add(new Vector3(Corner.X, Top, Corner.Y));
            }

            int Count = ListOutline.Count;
            Vector3 Middle = Vector3.Zero;
            foreach (Vector3 Position in ListPositions)
            {
                Middle += Position;
            }
            Middle /= ListPositions.Count;

            for (int C = 0; C < Count; C++)
            {
                int Next = (C + 1) % Count;
                AddOutwardTriangle(C, Next, Count + Next, Middle);
                AddOutwardTriangle(C, Count + Next, Count + C, Middle);
            }
            for (int C = 1; C < Count - 1; C++)
            {
                AddOutwardTriangle(0, C, C + 1, Middle);
                AddOutwardTriangle(Count, Count + C, Count + C + 1, Middle);
            }
        }

        // Adds the triangle wound counterclockwise when seen from outside, the front face of glTF.
        void AddOutwardTriangle(int First, int Second, int Third, Vector3 Middle)
        {
            Vector3 Normal = Vector3.Cross(ListPositions[Second] - ListPositions[First], ListPositions[Third] - ListPositions[First]);
            ListIndices.Add(First);
            if (Vector3.Dot(Normal, ListPositions[First] - Middle) >= 0f)
            {
                ListIndices.Add(Second);
                ListIndices.Add(Third);
            }
            else
            {
                ListIndices.Add(Third);
                ListIndices.Add(Second);
            }
        }

        // Andrew's monotone chain.
        static List<Vector2> GetConvexHull(List<Vector2> ListPoints)
        {
            List<Vector2> ListHull = new List<Vector2>();
            if (ListPoints.Count < 3)
            {
                return ListHull;
            }

            Vector2[] ArraySorted = ListPoints.ToArray();
            float[] ArrayKeys = new float[ArraySorted.Length];
            for (int P = 0; P < ArraySorted.Length; P++)
            {
                ArrayKeys[P] = ArraySorted[P].X;
            }
            Array.Sort(ArrayKeys, ArraySorted);

            for (int P = 0; P < ArraySorted.Length; P++)
            {
                while (ListHull.Count >= 2 && GetTurn(ListHull[ListHull.Count - 2], ListHull[ListHull.Count - 1], ArraySorted[P]) <= 0f)
                {
                    ListHull.RemoveAt(ListHull.Count - 1);
                }
                ListHull.Add(ArraySorted[P]);
            }
            int LowerCount = ListHull.Count + 1;
            for (int P = ArraySorted.Length - 2; P >= 0; P--)
            {
                while (ListHull.Count >= LowerCount && GetTurn(ListHull[ListHull.Count - 2], ListHull[ListHull.Count - 1], ArraySorted[P]) <= 0f)
                {
                    ListHull.RemoveAt(ListHull.Count - 1);
                }
                ListHull.Add(ArraySorted[P]);
            }
            ListHull.RemoveAt(ListHull.Count - 1);
            return ListHull;
        }

        static float GetTurn(Vector2 First, Vector2 Second, Vector2 Third)
        {
            return (Second.X - First.X) * (Third.Y - First.Y) - (Second.Y - First.Y) * (Third.X - First.X);
        }
    }
}
