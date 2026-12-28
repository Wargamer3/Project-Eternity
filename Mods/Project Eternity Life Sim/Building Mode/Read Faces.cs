using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The triangles a model draws, and a tree to find the ones a ray meets.
    public sealed class ReadFaces
    {
        public struct RayVisitor : IBoundsRayVisitor
        {
            private readonly PieceTriangle[] ArrayFace;
            private readonly Ray Local;
            public bool HasHit;
            public Vector3 Normal;

            public RayVisitor(PieceTriangle[] ArrayFace, Ray Local)
            {
                this.ArrayFace = ArrayFace;
                this.Local = Local;
                HasHit = false;
                Normal = Vector3.Zero;
            }

            public void Visit(int Item, ref float Best)
            {
                Vector3 FaceNormal;
                PieceTriangle Face = ArrayFace[Item];
                if (ChunkSurfaceQuery.HitTriangle(Local, Face.A, Face.B, Face.C, ref Best, out FaceNormal))
                {
                    HasHit = true;
                    Normal = FaceNormal;
                }
            }
        }

        public readonly PieceTriangle[] ArrayFace;
        private readonly BoundsTree Tree;

        public ReadFaces(PieceTriangle[] ArrayFace)
        {
            this.ArrayFace = ArrayFace;
            BoundingBox[] ArrayBounds = new BoundingBox[ArrayFace.Length];
            for (int F = 0; F < ArrayFace.Length; F++)
            {
                PieceTriangle Face = ArrayFace[F];
                ArrayBounds[F] = new BoundingBox(Vector3.Min(Face.A, Vector3.Min(Face.B, Face.C)), Vector3.Max(Face.A, Vector3.Max(Face.B, Face.C)));
            }

            Tree = new BoundsTree(ArrayBounds);
        }

        // Shortens Distance to where the ray first meets the model, in lengths of its direction.
        public bool GetHit(Ray Local, ref float Distance, out Vector3 Normal)
        {
            RayVisitor Visitor = new RayVisitor(ArrayFace, Local);
            Tree.Raycast(Local, ref Distance, ref Visitor);
            Normal = Visitor.Normal;
            return Visitor.HasHit;
        }
    }
}
