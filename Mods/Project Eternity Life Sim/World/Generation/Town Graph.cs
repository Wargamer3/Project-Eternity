using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    struct Edge
    {
        public int A;
        public int B;
        public float Length;
    }

    static class Delaunay
    {
        public static List<Edge> Edges(List<Vector2> Sites)
        {
            List<Edge> ListResult = new List<Edge>();
            if (Sites == null || Sites.Count < 2)
            {
                return ListResult;
            }

            if (Sites.Count == 2)
            {
                Edge Only = new Edge();
                Only.A = 0;
                Only.B = 1;
                Only.Length = Vector2.Distance(Sites[0], Sites[1]);
                ListResult.Add(Only);
                return ListResult;
            }

            List<Vector2> ListPoints = new List<Vector2>(Sites);
            ListPoints.Add(new Vector2(-100000f, -100000f));
            ListPoints.Add(new Vector2(100000f, -100000f));
            ListPoints.Add(new Vector2(0f, 100000f));
            List<int[]> ListTriangles = new List<int[]>();
            ListTriangles.Add(new int[] { ListPoints.Count - 3, ListPoints.Count - 2, ListPoints.Count - 1 });
            for (int S = 0; S < Sites.Count; S++)
            {
                List<int[]> ListBad = new List<int[]>();
                for (int T = 0; T < ListTriangles.Count; T++)
                {
                    if (Inside(ListPoints[S], ListPoints[ListTriangles[T][0]], ListPoints[ListTriangles[T][1]], ListPoints[ListTriangles[T][2]]))
                    {
                        ListBad.Add(ListTriangles[T]);
                    }
                }

                List<Edge> ListBoundary = new List<Edge>();
                for (int B = 0; B < ListBad.Count; B++)
                {
                    AddBoundary(ListBoundary, ListBad[B][0], ListBad[B][1]);
                    AddBoundary(ListBoundary, ListBad[B][1], ListBad[B][2]);
                    AddBoundary(ListBoundary, ListBad[B][2], ListBad[B][0]);
                    ListTriangles.Remove(ListBad[B]);
                }

                for (int B = 0; B < ListBoundary.Count; B++)
                {
                    ListTriangles.Add(new int[] { ListBoundary[B].A, ListBoundary[B].B, S });
                }
            }

            int Super = Sites.Count;
            for (int T = 0; T < ListTriangles.Count; T++)
            {
                int A = ListTriangles[T][0];
                int B = ListTriangles[T][1];
                int C = ListTriangles[T][2];
                if (A >= Super || B >= Super || C >= Super)
                {
                    continue;
                }

                AddUnique(ListResult, Sites, A, B);
                AddUnique(ListResult, Sites, B, C);
                AddUnique(ListResult, Sites, C, A);
            }

            return ListResult;
        }

        static void AddBoundary(List<Edge> Boundary, int A, int B)
        {
            for (int I = 0; I < Boundary.Count; I++)
            {
                if ((Boundary[I].A == A && Boundary[I].B == B) || (Boundary[I].A == B && Boundary[I].B == A))
                {
                    Boundary.RemoveAt(I);
                    return;
                }
            }

            Edge Edge = new Edge();
            Edge.A = A;
            Edge.B = B;
            Boundary.Add(Edge);
        }

        static void AddUnique(List<Edge> Result, List<Vector2> Sites, int A, int B)
        {
            for (int R = 0; R < Result.Count; R++)
            {
                if ((Result[R].A == A && Result[R].B == B) || (Result[R].A == B && Result[R].B == A))
                {
                    return;
                }
            }

            Edge Edge = new Edge();
            Edge.A = A;
            Edge.B = B;
            Edge.Length = Vector2.Distance(Sites[A], Sites[B]);
            Result.Add(Edge);
        }

        static bool Inside(Vector2 P, Vector2 A, Vector2 B, Vector2 C)
        {
            float AX = A.X - P.X;
            float AY = A.Y - P.Y;
            float BX = B.X - P.X;
            float BY = B.Y - P.Y;
            float CX = C.X - P.X;
            float CY = C.Y - P.Y;
            float Det = AX * (BY * (CX * CX + CY * CY) - CY * (BX * BX + BY * BY)) - AY * (BX * (CX * CX + CY * CY) - CX * (BX * BX + BY * BY)) + (AX * AX + AY * AY) * (BX * CY - CX * BY);
            return Det > 0f;
        }
    }

    static class Spanning
    {
        public static List<Edge> Keep(List<Edge> Edges, int Count)
        {
            List<Edge> ListSorted = new List<Edge>(Edges);
            ListSorted.Sort(delegate (Edge A, Edge B)
            {
                return A.Length.CompareTo(B.Length);
            });
            int[] ArrayParent = new int[Math.Max(1, Count)];
            for (int P = 0; P < ArrayParent.Length; P++)
            {
                ArrayParent[P] = P;
            }
        
        
            List<Edge> ListTree = new List<Edge>();
            List<Edge> ListExtra = new List<Edge>();
            for (int S = 0; S < ListSorted.Count; S++)
            {
                int A = Find(ArrayParent, ListSorted[S].A);
                int B = Find(ArrayParent, ListSorted[S].B);
                if (A != B)
                {
                    ArrayParent[B] = A;
                    ListTree.Add(ListSorted[S]);
                }
                else if (ListExtra.Count < 2)
                {
                    ListExtra.Add(ListSorted[S]);
                }
            }
        
        
            ListTree.AddRange(ListExtra);
            return ListTree;
        }

        static int Find(int[] Parent, int Index)
        {
            while (Parent[Index] != Index)
            {
                Parent[Index] = Parent[Parent[Index]];
                Index = Parent[Index];
            }

            return Index;
        }
    }

}
