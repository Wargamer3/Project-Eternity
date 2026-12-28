using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class TreeTrunkCollider
    {
        public readonly Vector3[] ArrayVertices;
        public readonly List<int> ListIndices;
        public readonly ConvexBrush Brush;
        public readonly BoundingBox Bounds;

        private TreeTrunkCollider(Vector3[] ArrayVertices, List<int> ListIndices)
        {
            this.ArrayVertices = ArrayVertices;
            this.ListIndices = ListIndices;
            Bounds = BoundingBox.CreateFromPoints(ArrayVertices);
            Brush = new ConvexBrush();
            Vector3 Center = Vector3.Zero;
            foreach (Vector3 Point in ArrayVertices)
            {
                Center += Point;
            }
            Center /= ArrayVertices.Length;

            for (int I = 0; I < ListIndices.Count; I += 3)
            {
                Vector3 A = ArrayVertices[ListIndices[I]];
                Vector3 B = ArrayVertices[ListIndices[I + 1]];
                Vector3 C = ArrayVertices[ListIndices[I + 2]];
                Vector3 Normal = Vector3.Cross(B - A, C - A);
                if (Normal.LengthSquared() <= 1e-18f)
                {
                    continue;
                }
                Normal.Normalize();
                if (Vector3.Dot(Normal, Center - A) > 0f)
                {
                    Normal = -Normal;
                }
                Brush.Planes.Add(new Vector4(Normal, Vector3.Dot(Normal, A)));
            }
        }

        internal static TreeTrunkCollider Load(ModelRoot Root)
        {
            foreach (Scene CollisionScene in Root.LogicalScenes)
            {
                if (CollisionScene == Root.DefaultScene || CollisionScene.Name != "Collision")
                {
                    continue;
                }

                foreach (Node CollisionNode in Node.Flatten(CollisionScene))
                {
                    if (CollisionNode.Mesh == null || CollisionNode.Mesh.Primitives.Count != 1)
                    {
                        continue;
                    }

                    GltfMeshData Data = new GltfMeshData(CollisionNode.Mesh.Primitives[0]);
                    if (Data.Positions == null || Data.Positions.Count < 4 || Data.ListVertexIndex.Count < 12)
                    {
                        continue;
                    }

                    Vector3[] ArrayVertices = new Vector3[Data.Positions.Count];
                    System.Numerics.Matrix4x4 World = CollisionNode.WorldMatrix;
                    for (int V = 0; V < ArrayVertices.Length; V++)
                    {
                        System.Numerics.Vector3 Point = System.Numerics.Vector3.Transform(Data.Positions[V], World);
                        ArrayVertices[V] = new Vector3(Point.X, Point.Y, Point.Z);
                    }
                    TreeTrunkCollider Collider = new TreeTrunkCollider(ArrayVertices, Data.ListVertexIndex);
                    if (Collider.Brush.Planes.Count >= 4)
                    {
                        return Collider;
                    }
                }
            }

            return null;
        }
    }

    internal readonly struct TreeTrunk
    {
        // Recast can move the path inward when it rasterizes and simplifies the outline.
        internal const float WalkingClearance = PhysicsManager.CharacterRadius + NavMeshLimits.CellSize;

        public readonly TreeTrunkCollider Collider;
        public readonly Vector3 Position;
        public readonly float Scale;

        public TreeTrunk(TreeTrunkCollider Collider, Vector3 Position, float Scale)
        {
            this.Collider = Collider;
            this.Position = Position;
            this.Scale = Scale;
        }

        public BoundingBox Bounds()
        {
            return new BoundingBox(Position + Collider.Bounds.Min * Scale, Position + Collider.Bounds.Max * Scale);
        }

        public bool RayHit(Ray Ray, ref float Best, out Vector3 Normal)
        {
            Ray Local = new Ray((Ray.Position - Position) / Scale, Ray.Direction / Scale);
            return ChunkSolidQuery.TestBrush(Collider.Brush, Local, ref Best, out Normal);
        }

        public Vector2[] WalkingFootprint()
        {
            // Project the part of the hull a standing character can hit. The rest can overhang a walkable path.
            // The ground is at the model's origin: its roots go on under it.
            float Height = Math.Max(Collider.Bounds.Min.Y, 0f) + NavMeshLimits.StandingHeight / Scale;
            List<Vector2> ListPoints = new List<Vector2>();
            foreach (Vector3 Vertex in Collider.ArrayVertices)
            {
                if (Vertex.Y <= Height)
                {
                    ListPoints.Add(new Vector2(Vertex.X, Vertex.Z));
                }
            }
            for (int I = 0; I < Collider.ListIndices.Count; I += 3)
            {
                AddOutlineEdge(ListPoints, Collider.ArrayVertices[Collider.ListIndices[I]], Collider.ArrayVertices[Collider.ListIndices[I + 1]], Height);
                AddOutlineEdge(ListPoints, Collider.ArrayVertices[Collider.ListIndices[I + 1]], Collider.ArrayVertices[Collider.ListIndices[I + 2]], Height);
                AddOutlineEdge(ListPoints, Collider.ArrayVertices[Collider.ListIndices[I + 2]], Collider.ArrayVertices[Collider.ListIndices[I]], Height);
            }

            ListPoints.Sort(ComparePoints);
            List<Vector2> ListHull = new List<Vector2>();
            foreach (Vector2 Point in ListPoints)
            {
                AddCorner(ListHull, Point, 0);
            }
            int Lower = ListHull.Count;
            for (int P = ListPoints.Count - 2; P >= 0; P--)
            {
                AddCorner(ListHull, ListPoints[P], Lower - 1);
            }
            if (ListHull.Count < 4)
            {
                return Array.Empty<Vector2>();
            }
            ListHull.RemoveAt(ListHull.Count - 1);

            Vector2 Position2D = new Vector2(Position.X, Position.Z);
            Vector2[] ArrayOutline = new Vector2[ListHull.Count];
            for (int P = 0; P < ListHull.Count; P++)
            {
                Vector2 Previous = ListHull[(P + ListHull.Count - 1) % ListHull.Count];
                Vector2 Current = ListHull[P];
                Vector2 Next = ListHull[(P + 1) % ListHull.Count];
                Vector2 Incoming = OutwardNormal(Current - Previous);
                Vector2 Outgoing = OutwardNormal(Next - Current);
                float Corner = Math.Max(0.1f, 1f + Vector2.Dot(Incoming, Outgoing));
                ArrayOutline[P] = Position2D + Current * Scale + (Incoming + Outgoing) * (WalkingClearance / Corner);
            }
            return ArrayOutline;
        }

        private static void AddOutlineEdge(List<Vector2> ListPoints, Vector3 A, Vector3 B, float Height)
        {
            if ((A.Y <= Height) != (B.Y <= Height))
            {
                Vector3 Point = Vector3.Lerp(A, B, (Height - A.Y) / (B.Y - A.Y));
                ListPoints.Add(new Vector2(Point.X, Point.Z));
            }
        }

        private static int ComparePoints(Vector2 A, Vector2 B)
        {
            int Order = A.X.CompareTo(B.X);
            if (Order != 0)
            {
                return Order;
            }
            return A.Y.CompareTo(B.Y);
        }

        private static void AddCorner(List<Vector2> ListHull, Vector2 Point, int First)
        {
            while (ListHull.Count >= First + 2)
            {
                Vector2 A = ListHull[ListHull.Count - 2];
                Vector2 B = ListHull[ListHull.Count - 1];
                if (Cross(B - A, Point - B) > 1e-9f)
                {
                    break;
                }
                ListHull.RemoveAt(ListHull.Count - 1);
            }
            ListHull.Add(Point);
        }

        internal static float Cross(Vector2 A, Vector2 B)
        {
            return A.X * B.Y - A.Y * B.X;
        }

        private static Vector2 OutwardNormal(Vector2 Edge)
        {
            return Vector2.Normalize(new Vector2(Edge.Y, -Edge.X));
        }
    }
}
