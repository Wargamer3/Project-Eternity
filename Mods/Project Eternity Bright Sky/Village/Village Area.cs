using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the areas a village part is placed by (CEditCollision): its footprint, its floors, its volume. Areas are compared from above, triangle by
    /// triangle, as OverlapPoly3AreaXZ clips them: a triangle that faces down is never covered by another.
    /// </summary>
    public class VillageArea
    {
        /// <summary>
        /// A triangle whose normal rises less than this is a wall.
        /// </summary>
        private const float FloorNormal = 0.01f;

        /// <summary>
        /// PickupVerticalPoly: the triangles whose normals and planes are this near are of the same wall.
        /// </summary>
        private const float WallTolerance = 0.01f;

        /// <summary>
        /// OverlapPoly3XZ against a wall: what stands further than this out of the plane is another wall.
        /// </summary>
        private const float WallDepth = 0.1f;
        private const int MaximumCorner = 7;

        /// <summary>
        /// Three corners for each triangle, and the number of the wall each triangle is of.
        /// </summary>
        public readonly List<Vector3> ListCorner;
        public readonly List<Vector3> ListNormal;
        public readonly List<int> ListWall;
        public Vector3 Minimum;
        public Vector3 Maximum;
        public int WallCount;

        public VillageArea()
        {
            ListCorner = new List<Vector3>();
            ListNormal = new List<Vector3>();
            ListWall = new List<int>();
            Minimum = Vector3.Zero;
            Maximum = Vector3.Zero;
            WallCount = 0;
        }

        /// <summary>
        /// The triangles of a kind of area of a part's placing mesh, moved by Local with their heights rounded (CEditCollision::ApplyMatrix).
        /// </summary>
        public VillageArea(DungeonCollisionMesh Mesh, Matrix Local, int AreaKind)
            : this()
        {
            for (int T = 0; T < Mesh.TriangleCount; ++T)
            {
                if (Mesh.ListTriangleGroundKind[T] == AreaKind)
                {
                    AddTriangle(Vector3.Transform(Mesh.ListTrianglePosition[T * 3], Local), Vector3.Transform(Mesh.ListTrianglePosition[T * 3 + 1], Local),
                        Vector3.Transform(Mesh.ListTrianglePosition[T * 3 + 2], Local), true);
                }
            }

            UpdateBounds();
        }

        /// <summary>
        /// Every triangle of a mesh as it is, such as a piece of the river's bed.
        /// </summary>
        public VillageArea(DungeonCollisionMesh Mesh, Matrix Local)
            : this()
        {
            for (int T = 0; T < Mesh.TriangleCount; ++T)
            {
                AddTriangle(Vector3.Transform(Mesh.ListTrianglePosition[T * 3], Local), Vector3.Transform(Mesh.ListTrianglePosition[T * 3 + 1], Local),
                    Vector3.Transform(Mesh.ListTrianglePosition[T * 3 + 2], Local), false);
            }

            UpdateBounds();
        }

        public int TriangleCount
        {
            get
            {
                return ListNormal.Count;
            }
        }

        private void AddTriangle(Vector3 A, Vector3 B, Vector3 C, bool IsRounded)
        {
            if (IsRounded)
            {
                A.Y = RoundHeight(A.Y);
                B.Y = RoundHeight(B.Y);
                C.Y = RoundHeight(C.Y);
            }

            Vector3 Normal = Vector3.Cross(B - A, C - B);
            if (Normal != Vector3.Zero)
            {
                Normal.Normalize();
            }

            ListCorner.Add(A);
            ListCorner.Add(B);
            ListCorner.Add(C);
            ListNormal.Add(Normal);
            ListWall.Add(0);
        }

        /// <summary>
        /// CEditMap::GetEditAlt: the nearest whole height.
        /// </summary>
        public static float RoundHeight(float Height)
        {
            if (Height > 0f)
            {
                return (int)(Height + 0.5f);
            }

            return (int)(Height - 0.5f);
        }

        private void UpdateBounds()
        {
            Minimum = Vector3.Zero;
            Maximum = Vector3.Zero;
            for (int C = 0; C < ListCorner.Count; ++C)
            {
                if (C == 0)
                {
                    Minimum = ListCorner[C];
                    Maximum = ListCorner[C];
                }
                else
                {
                    Minimum = Vector3.Min(Minimum, ListCorner[C]);
                    Maximum = Vector3.Max(Maximum, ListCorner[C]);
                }
            }
        }

        private void RemoveTriangle(int Triangle)
        {
            ListCorner.RemoveRange(Triangle * 3, 3);
            ListNormal.RemoveAt(Triangle);
            ListWall.RemoveAt(Triangle);
        }

        /// <summary>
        /// DeleteVerticalPoly: only what parts can stand on is left.
        /// </summary>
        public void KeepFloors()
        {
            for (int T = TriangleCount - 1; T >= 0; --T)
            {
                if (Math.Abs(ListNormal[T].Y) < FloorNormal)
                {
                    RemoveTriangle(T);
                }
            }

            UpdateBounds();
        }

        /// <summary>
        /// PickupVerticalPoly: only the walls are left, each with a number.
        /// </summary>
        public void KeepWalls()
        {
            for (int T = TriangleCount - 1; T >= 0; --T)
            {
                if (Math.Abs(ListNormal[T].Y) > FloorNormal)
                {
                    RemoveTriangle(T);
                }
            }

            UpdateBounds();
            WallCount = 0;
            for (int T = 0; T < TriangleCount; ++T)
            {
                int SameWall = -1;
                for (int O = 0; O < T && SameWall < 0; ++O)
                {
                    float Depth = Vector3.Dot(ListNormal[T], ListCorner[T * 3]) - Vector3.Dot(ListNormal[O], ListCorner[O * 3]);
                    if (Vector3.Distance(ListNormal[T], ListNormal[O]) <= WallTolerance && Math.Abs(Depth) <= WallTolerance)
                    {
                        SameWall = ListWall[O];
                    }
                }

                if (SameWall < 0)
                {
                    SameWall = WallCount;
                    ++WallCount;
                }

                ListWall[T] = SameWall;
            }
        }

        /// <summary>
        /// CEditCollision::AreaXZ: how much ground the triangles cover, seen from above.
        /// </summary>
        public float GetSurface()
        {
            float Surface = 0f;
            for (int T = 0; T < TriangleCount; ++T)
            {
                Vector3 A = ListCorner[T * 3];
                Vector3 B = ListCorner[T * 3 + 1];
                Vector3 C = ListCorner[T * 3 + 2];
                Surface += Math.Abs(0.5f * (B.X * A.Z - A.X * B.Z + C.X * B.Z - B.X * C.Z + A.X * C.Z - C.X * A.Z));
            }

            return Surface;
        }

        /// <summary>
        /// CEditCollision::OverlapXZ: the ground this area shares with another moved by Move into its space, and the lowest and highest of this area there.
        /// </summary>
        public float GetOverlap(VillageArea Other, Matrix Move, out float Lowest, out float Highest)
        {
            float Surface = 0f;
            Lowest = 0f;
            Highest = 0f;
            bool HasHeight = false;
            for (int T = 0; T < Other.TriangleCount; ++T)
            {
                float TriangleLowest;
                float TriangleHighest;
                float TriangleSurface = GetTriangleOverlap(Vector3.Transform(Other.ListCorner[T * 3], Move), Vector3.Transform(Other.ListCorner[T * 3 + 1], Move),
                    Vector3.Transform(Other.ListCorner[T * 3 + 2], Move), out TriangleLowest, out TriangleHighest);
                if (TriangleSurface <= 0f)
                {
                    continue;
                }

                Surface += TriangleSurface;
                if (!HasHeight)
                {
                    HasHeight = true;
                    Lowest = TriangleLowest;
                    Highest = TriangleHighest;
                }
                else
                {
                    Lowest = Math.Min(Lowest, TriangleLowest);
                    Highest = Math.Max(Highest, TriangleHighest);
                }
            }

            return Surface;
        }

        public float GetOverlap(VillageArea Other, Matrix Move)
        {
            float Lowest;
            float Highest;
            return GetOverlap(Other, Move, out Lowest, out Highest);
        }

        /// <summary>
        /// CEditCollision::OverlapPoly3XZ: the ground this area shares with one triangle.
        /// </summary>
        public float GetTriangleOverlap(Vector3 A, Vector3 B, Vector3 C, out float Lowest, out float Highest)
        {
            Lowest = 0f;
            Highest = 0f;
            Vector3 TriangleMinimum = Vector3.Min(A, Vector3.Min(B, C));
            Vector3 TriangleMaximum = Vector3.Max(A, Vector3.Max(B, C));
            if (TriangleCount == 0 || !IsBoxTouching(TriangleMinimum, TriangleMaximum, Minimum, Maximum))
            {
                return 0f;
            }

            float Surface = 0f;
            bool HasHeight = false;
            for (int T = 0; T < TriangleCount; ++T)
            {
                Vector3 OwnA = ListCorner[T * 3];
                Vector3 OwnB = ListCorner[T * 3 + 1];
                Vector3 OwnC = ListCorner[T * 3 + 2];
                if (!IsBoxTouching(TriangleMinimum, TriangleMaximum, Vector3.Min(OwnA, Vector3.Min(OwnB, OwnC)), Vector3.Max(OwnA, Vector3.Max(OwnB, OwnC))))
                {
                    continue;
                }

                float ClipLowest;
                float ClipHighest;
                float ClipSurface = Math.Abs(GetClipSurface(A, B, C, OwnA, OwnB, OwnC, out ClipLowest, out ClipHighest));
                Surface += ClipSurface;
                if (ClipSurface <= 0f)
                {
                    continue;
                }

                if (!HasHeight)
                {
                    HasHeight = true;
                    Lowest = ClipLowest;
                    Highest = ClipHighest;
                }
                else
                {
                    Lowest = Math.Min(Lowest, ClipLowest);
                    Highest = Math.Max(Highest, ClipHighest);
                }
            }

            return Surface;
        }

        /// <summary>
        /// OverlapPoly3XZ with a matrix: the part of a triangle that lies on the walls once WallMove lays the wall down.
        /// </summary>
        public float GetWallOverlap(Vector3 A, Vector3 B, Vector3 C, Matrix WallMove)
        {
            float Surface = 0f;
            for (int T = 0; T < TriangleCount; ++T)
            {
                Vector3 WallA = Vector3.Transform(ListCorner[T * 3], WallMove);
                Vector3 WallB = Vector3.Transform(ListCorner[T * 3 + 1], WallMove);
                Vector3 WallC = Vector3.Transform(ListCorner[T * 3 + 2], WallMove);
                if (WallA.Y > WallDepth || WallB.Y > WallDepth || WallC.Y > WallDepth)
                {
                    continue;
                }

                float Lowest;
                float Highest;
                Surface += Math.Abs(GetClipSurface(A, B, C, WallA, WallB, WallC, out Lowest, out Highest));
            }

            return Surface;
        }

        private static bool IsBoxTouching(Vector3 MinimumA, Vector3 MaximumA, Vector3 MinimumB, Vector3 MaximumB)
        {
            return MaximumA.X >= MinimumB.X && MaximumB.X >= MinimumA.X && MaximumA.Z >= MinimumB.Z && MaximumB.Z >= MinimumA.Z;
        }

        /// <summary>
        /// OverlapPoly3AreaXZ: a triangle cut by the three sides of another, and the heights of the other over what is left.
        /// </summary>
        private static float GetClipSurface(Vector3 A, Vector3 B, Vector3 C, Vector3 ClipA, Vector3 ClipB, Vector3 ClipC, out float Lowest, out float Highest)
        {
            Lowest = 0f;
            Highest = 0f;
            Vector2[] ArrayPoint = new Vector2[MaximumCorner];
            Vector2[] ArrayNextPoint = new Vector2[MaximumCorner];
            int PointCount = 3;
            ArrayPoint[0] = new Vector2(A.X, A.Z);
            ArrayPoint[1] = new Vector2(B.X, B.Z);
            ArrayPoint[2] = new Vector2(C.X, C.Z);
            Vector2[] ArrayClip = new Vector2[] { new Vector2(ClipA.X, ClipA.Z), new Vector2(ClipB.X, ClipB.Z), new Vector2(ClipC.X, ClipC.Z) };
            for (int E = 0; E < 3; ++E)
            {
                Vector2 EdgeStart = ArrayClip[E];
                Vector2 Edge = ArrayClip[(E + 1) % 3] - EdgeStart;
                int NextCount = 0;
                for (int P = 0; P < PointCount; ++P)
                {
                    Vector2 First = ArrayPoint[P];
                    Vector2 Second = ArrayPoint[(P + 1) % PointCount];
                    bool IsFirstInside = GetSide(Edge, First - EdgeStart) >= 0f;
                    bool IsSecondInside = GetSide(Edge, Second - EdgeStart) >= 0f;
                    if (IsFirstInside)
                    {
                        ArrayNextPoint[NextCount] = First;
                        ++NextCount;
                    }

                    Vector2 Segment = Second - First;
                    float Divisor = Segment.X * Edge.Y - Segment.Y * Edge.X;
                    if (IsFirstInside != IsSecondInside && Divisor != 0f)
                    {
                        Vector2 Offset = First - EdgeStart;
                        ArrayNextPoint[NextCount] = First + Segment * ((Edge.X * Offset.Y - Edge.Y * Offset.X) / Divisor);
                        ++NextCount;
                    }
                }

                Vector2[] ArrayFree = ArrayPoint;
                ArrayPoint = ArrayNextPoint;
                ArrayNextPoint = ArrayFree;
                PointCount = NextCount;
            }

            if (PointCount < 3)
            {
                return 0f;
            }

            float Surface = 0f;
            Vector3 Normal = Vector3.Cross(ClipB - ClipA, ClipC - ClipB);
            float Distance = -Vector3.Dot(Normal, ClipA);
            for (int P = 0; P < PointCount; ++P)
            {
                Vector2 First = ArrayPoint[P];
                Vector2 Second = ArrayPoint[(P + 1) % PointCount];
                Surface += Second.X * First.Y - First.X * Second.Y;
                float Height = -(First.X * Normal.X + First.Y * Normal.Z + Distance) / Normal.Y;
                if (P == 0)
                {
                    Lowest = Height;
                    Highest = Height;
                }
                else
                {
                    Lowest = Math.Min(Lowest, Height);
                    Highest = Math.Max(Highest, Height);
                }
            }

            return Surface * 0.5f;
        }

        private static float GetSide(Vector2 Edge, Vector2 Offset)
        {
            return Edge.Y * Offset.X - Edge.X * Offset.Y;
        }
    }
}
