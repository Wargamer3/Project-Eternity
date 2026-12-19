using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The lit triangles of a unit shape for the weapon effects, wound clockwise as seen from outside with normals pointing outward.
    /// A world matrix places, sizes and turns it when it is drawn.
    /// On the cylinder's and the cone's sides, U goes around the X axis from underneath, with the top at 0.5, and V goes from the front at 0 to the back at 1.
    /// Their caps are mapped flat from the side and the top, a box's faces each cover the whole texture, and a sphere goes around in U and from pole to pole in V.
    /// </summary>
    public class ShapeMesh
    {
        private const int SphereRingCount = 12;
        /// <summary>
        /// The number of sides around the round shapes.
        /// </summary>
        private const int RoundSegmentCount = 24;
        /// <summary>
        /// Distance in world units within which a corner of a convex piece lies on one of its faces.
        /// </summary>
        private const float ConvexFaceTolerance = 0.01f;

        private readonly VertexPositionNormalTexture[] ArrayShapeVertex;
        private readonly short[] ArrayShapeIndex;

        private ShapeMesh(List<VertexPositionNormalTexture> ListShapeVertex, List<short> ListShapeIndex)
        {
            ArrayShapeVertex = ListShapeVertex.ToArray();
            ArrayShapeIndex = ListShapeIndex.ToArray();
        }

        /// <summary>
        /// A sphere of radius 1 around the origin.
        /// </summary>
        public static ShapeMesh CreateUnitSphere()
        {
            List<VertexPositionNormalTexture> ListSphereVertex = new List<VertexPositionNormalTexture>();
            for (int R = 0; R <= SphereRingCount; ++R)
            {
                float Latitude = MathHelper.Pi * R / SphereRingCount;
                for (int S = 0; S <= RoundSegmentCount; ++S)
                {
                    float Longitude = MathHelper.TwoPi * S / RoundSegmentCount;
                    Vector3 SpherePoint = new Vector3(MathF.Sin(Latitude) * MathF.Cos(Longitude), MathF.Cos(Latitude), MathF.Sin(Latitude) * MathF.Sin(Longitude));
                    ListSphereVertex.Add(new VertexPositionNormalTexture(SpherePoint, SpherePoint, new Vector2((float)S / RoundSegmentCount, (float)R / SphereRingCount)));
                }
            }

            List<short> ListSphereIndex = new List<short>();
            for (int R = 0; R < SphereRingCount; ++R)
            {
                for (int S = 0; S < RoundSegmentCount; ++S)
                {
                    short TopLeft = (short)(R * (RoundSegmentCount + 1) + S);
                    short BottomLeft = (short)(TopLeft + RoundSegmentCount + 1);
                    AddOuterQuad(ListSphereVertex, ListSphereIndex, TopLeft, BottomLeft, (short)(BottomLeft + 1), (short)(TopLeft + 1));
                }
            }

            return new ShapeMesh(ListSphereVertex, ListSphereIndex);
        }

        /// <summary>
        /// A box from -1 to 1 on every axis.
        /// </summary>
        public static ShapeMesh CreateUnitBox()
        {
            List<Vector3> ListFaceNormal = new List<Vector3>();
            ListFaceNormal.Add(Vector3.UnitX);
            ListFaceNormal.Add(-Vector3.UnitX);
            ListFaceNormal.Add(Vector3.UnitY);
            ListFaceNormal.Add(-Vector3.UnitY);
            ListFaceNormal.Add(Vector3.UnitZ);
            ListFaceNormal.Add(-Vector3.UnitZ);

            List<VertexPositionNormalTexture> ListBoxVertex = new List<VertexPositionNormalTexture>();
            List<short> ListBoxIndex = new List<short>();
            foreach (Vector3 FaceNormal in ListFaceNormal)
            {
                Vector3 FirstSide = new Vector3(FaceNormal.Y, FaceNormal.Z, FaceNormal.X);
                Vector3 SecondSide = Vector3.Cross(FaceNormal, FirstSide);
                short FirstCorner = (short)ListBoxVertex.Count;
                ListBoxVertex.Add(new VertexPositionNormalTexture(FaceNormal - FirstSide - SecondSide, FaceNormal, new Vector2(0f, 0f)));
                ListBoxVertex.Add(new VertexPositionNormalTexture(FaceNormal + FirstSide - SecondSide, FaceNormal, new Vector2(1f, 0f)));
                ListBoxVertex.Add(new VertexPositionNormalTexture(FaceNormal + FirstSide + SecondSide, FaceNormal, new Vector2(1f, 1f)));
                ListBoxVertex.Add(new VertexPositionNormalTexture(FaceNormal - FirstSide + SecondSide, FaceNormal, new Vector2(0f, 1f)));
                AddOuterQuad(ListBoxVertex, ListBoxIndex, FirstCorner, (short)(FirstCorner + 1), (short)(FirstCorner + 2), (short)(FirstCorner + 3));
            }

            return new ShapeMesh(ListBoxVertex, ListBoxIndex);
        }

        /// <summary>
        /// A closed cylinder of radius 1 along the X axis, from -1 to 1.
        /// </summary>
        public static ShapeMesh CreateUnitCylinder()
        {
            List<VertexPositionNormalTexture> ListCylinderVertex = new List<VertexPositionNormalTexture>();
            List<short> ListCylinderIndex = new List<short>();
            for (int S = 0; S <= RoundSegmentCount; ++S)
            {
                Vector3 Radial = GetRadial(S);
                float AroundU = (float)S / RoundSegmentCount;
                ListCylinderVertex.Add(new VertexPositionNormalTexture(Radial - Vector3.UnitX, Radial, new Vector2(AroundU, 1f)));
                ListCylinderVertex.Add(new VertexPositionNormalTexture(Radial + Vector3.UnitX, Radial, new Vector2(AroundU, 0f)));
            }

            for (int S = 0; S < RoundSegmentCount; ++S)
            {
                short BackCorner = (short)(S * 2);
                AddOuterQuad(ListCylinderVertex, ListCylinderIndex, BackCorner, (short)(BackCorner + 1), (short)(BackCorner + 3), (short)(BackCorner + 2));
            }

            AddCap(ListCylinderVertex, ListCylinderIndex, -1f);
            AddCap(ListCylinderVertex, ListCylinderIndex, 1f);

            return new ShapeMesh(ListCylinderVertex, ListCylinderIndex);
        }

        /// <summary>
        /// A closed cone along the X axis, with its base of radius 1 at -1 and its tip at 1.
        /// </summary>
        public static ShapeMesh CreateUnitCone()
        {
            List<VertexPositionNormalTexture> ListConeVertex = new List<VertexPositionNormalTexture>();
            List<short> ListConeIndex = new List<short>();
            for (int S = 0; S < RoundSegmentCount; ++S)
            {
                Vector3 FirstRadial = GetRadial(S);
                Vector3 SecondRadial = GetRadial(S + 1);
                short FirstBaseIndex = (short)ListConeVertex.Count;
                float FirstU = (float)S / RoundSegmentCount;
                float SecondU = (float)(S + 1) / RoundSegmentCount;
                ListConeVertex.Add(new VertexPositionNormalTexture(FirstRadial - Vector3.UnitX, GetConeNormal(FirstRadial), new Vector2(FirstU, 1f)));
                ListConeVertex.Add(new VertexPositionNormalTexture(SecondRadial - Vector3.UnitX, GetConeNormal(SecondRadial), new Vector2(SecondU, 1f)));
                ListConeVertex.Add(new VertexPositionNormalTexture(Vector3.UnitX, GetConeNormal(Vector3.Normalize(FirstRadial + SecondRadial)), new Vector2((FirstU + SecondU) * 0.5f, 0f)));
                AddOuterTriangle(ListConeVertex, ListConeIndex, FirstBaseIndex, (short)(FirstBaseIndex + 1), (short)(FirstBaseIndex + 2));
            }

            AddCap(ListConeVertex, ListConeIndex, -1f);

            return new ShapeMesh(ListConeVertex, ListConeIndex);
        }

        /// <summary>
        /// The direction from the X axis to a point around it, at a side's start. The first side starts underneath and they go up the left side,
        /// so that the top is halfway around, where a texture's U is 0.5.
        /// </summary>
        private static Vector3 GetRadial(int SegmentIndex)
        {
            float Angle = MathHelper.TwoPi * SegmentIndex / RoundSegmentCount - MathHelper.PiOver2;

            return new Vector3(0f, MathF.Cos(Angle), MathF.Sin(Angle));
        }

        /// <summary>
        /// The cone's side rises 2 along X for each 1 it narrows, so its normal leans 1 toward the tip for each 2 outward.
        /// </summary>
        private static Vector3 GetConeNormal(Vector3 Radial)
        {
            return Vector3.Normalize(Radial * 2f + Vector3.UnitX);
        }

        /// <summary>
        /// A disc of radius 1 across the X axis at the position along it, facing away from the origin.
        /// </summary>
        private static void AddCap(List<VertexPositionNormalTexture> ListShapeVertex, List<short> ListShapeIndex, float CapX)
        {
            Vector3 CapNormal = Vector3.UnitX * CapX;
            short CenterIndex = (short)ListShapeVertex.Count;
            ListShapeVertex.Add(new VertexPositionNormalTexture(CapNormal, CapNormal, new Vector2(0.5f, 0.5f)));
            for (int S = 0; S <= RoundSegmentCount; ++S)
            {
                Vector3 Radial = GetRadial(S);
                ListShapeVertex.Add(new VertexPositionNormalTexture(Radial + CapNormal, CapNormal, new Vector2(0.5f - Radial.Y * 0.5f, 0.5f - Radial.Z * 0.5f)));
            }

            for (int S = 0; S < RoundSegmentCount; ++S)
            {
                AddOuterTriangle(ListShapeVertex, ListShapeIndex, CenterIndex, (short)(CenterIndex + 1 + S), (short)(CenterIndex + 2 + S));
            }
        }

        /// <summary>
        /// The four corners go around the quad's edge in either direction.
        /// </summary>
        /// <summary>
        /// A convex piece placed as it is, from its corners and the planes of its faces with their normals pointing out of it.
        /// Each face is a fan of the corners on its plane, in order around it.
        /// </summary>
        public static ShapeMesh CreateConvexPiece(List<Vector3> ListCorner, List<Vector3> ListFaceNormal, List<float> ListFaceDistance)
        {
            List<VertexPositionNormalTexture> ListPieceVertex = new List<VertexPositionNormalTexture>();
            List<short> ListPieceIndex = new List<short>();

            for (int F = 0; F < ListFaceNormal.Count; ++F)
            {
                Vector3 FaceNormal = ListFaceNormal[F];
                List<Vector3> ListFaceCorner = new List<Vector3>();
                Vector3 FaceCenter = Vector3.Zero;
                foreach (Vector3 PieceCorner in ListCorner)
                {
                    if (Math.Abs(Vector3.Dot(FaceNormal, PieceCorner) - ListFaceDistance[F]) < ConvexFaceTolerance)
                    {
                        ListFaceCorner.Add(PieceCorner);
                        FaceCenter += PieceCorner;
                    }
                }

                FaceCenter /= ListFaceCorner.Count;
                List<Vector3> ListOrderedCorner = GetCornersAroundCenter(ListFaceCorner, FaceCenter, FaceNormal);
                short FirstCorner = (short)ListPieceVertex.Count;
                foreach (Vector3 OrderedCorner in ListOrderedCorner)
                {
                    ListPieceVertex.Add(new VertexPositionNormalTexture(OrderedCorner, FaceNormal, Vector2.Zero));
                }

                for (int C = 1; C < ListOrderedCorner.Count - 1; ++C)
                {
                    AddOuterTriangle(ListPieceVertex, ListPieceIndex, FirstCorner, (short)(FirstCorner + C), (short)(FirstCorner + C + 1));
                }
            }

            return new ShapeMesh(ListPieceVertex, ListPieceIndex);
        }

        /// <summary>
        /// The corners of a face sorted by their angle around its center.
        /// </summary>
        private static List<Vector3> GetCornersAroundCenter(List<Vector3> ListFaceCorner, Vector3 FaceCenter, Vector3 FaceNormal)
        {
            Vector3 FirstSide = Vector3.Normalize(ListFaceCorner[0] - FaceCenter);
            Vector3 SecondSide = Vector3.Cross(FaceNormal, FirstSide);
            List<Vector3> ListOrderedCorner = new List<Vector3>();
            List<float> ListOrderedAngle = new List<float>();

            foreach (Vector3 FaceCorner in ListFaceCorner)
            {
                Vector3 CornerOffset = FaceCorner - FaceCenter;
                float CornerAngle = (float)Math.Atan2(Vector3.Dot(CornerOffset, SecondSide), Vector3.Dot(CornerOffset, FirstSide));
                int InsertIndex = 0;
                while (InsertIndex < ListOrderedAngle.Count && ListOrderedAngle[InsertIndex] < CornerAngle)
                {
                    ++InsertIndex;
                }

                ListOrderedCorner.Insert(InsertIndex, FaceCorner);
                ListOrderedAngle.Insert(InsertIndex, CornerAngle);
            }

            return ListOrderedCorner;
        }

        private static void AddOuterQuad(List<VertexPositionNormalTexture> ListShapeVertex, List<short> ListShapeIndex, short FirstIndex, short SecondIndex, short ThirdIndex, short FourthIndex)
        {
            AddOuterTriangle(ListShapeVertex, ListShapeIndex, FirstIndex, SecondIndex, ThirdIndex);
            AddOuterTriangle(ListShapeVertex, ListShapeIndex, FirstIndex, ThirdIndex, FourthIndex);
        }

        /// <summary>
        /// Adds the triangle wound clockwise as seen from the side its vertex normals point to.
        /// A triangle that narrows to a point, at a sphere's pole, adds nothing.
        /// </summary>
        private static void AddOuterTriangle(List<VertexPositionNormalTexture> ListShapeVertex, List<short> ListShapeIndex, short FirstIndex, short SecondIndex, short ThirdIndex)
        {
            Vector3 FirstPoint = ListShapeVertex[FirstIndex].Position;
            Vector3 TriangleCross = Vector3.Cross(ListShapeVertex[SecondIndex].Position - FirstPoint, ListShapeVertex[ThirdIndex].Position - FirstPoint);
            if (TriangleCross.LengthSquared() == 0f)
            {
                return;
            }

            Vector3 Outward = ListShapeVertex[FirstIndex].Normal + ListShapeVertex[SecondIndex].Normal + ListShapeVertex[ThirdIndex].Normal;

            ListShapeIndex.Add(FirstIndex);
            if (Vector3.Dot(TriangleCross, Outward) > 0f)
            {
                ListShapeIndex.Add(ThirdIndex);
                ListShapeIndex.Add(SecondIndex);
            }
            else
            {
                ListShapeIndex.Add(SecondIndex);
                ListShapeIndex.Add(ThirdIndex);
            }
        }

        /// <summary>
        /// The same triangles with each texture coordinate scaled then offset, as the original's paint material places a decal.
        /// </summary>
        public ShapeMesh CreateDecalMesh(Vector2 DecalScale, Vector2 DecalOffset)
        {
            List<VertexPositionNormalTexture> ListDecalVertex = new List<VertexPositionNormalTexture>(ArrayShapeVertex.Length);
            foreach (VertexPositionNormalTexture ShapeVertex in ArrayShapeVertex)
            {
                ListDecalVertex.Add(new VertexPositionNormalTexture(ShapeVertex.Position, ShapeVertex.Normal, ShapeVertex.TextureCoordinate * DecalScale + DecalOffset));
            }

            return new ShapeMesh(ListDecalVertex, new List<short>(ArrayShapeIndex));
        }

        /// <summary>
        /// Draws the triangles with the effect pass already applied and the device's states already set.
        /// </summary>
        public void DrawFaces(GraphicsDevice ShapeGraphicsDevice)
        {
            ShapeGraphicsDevice.DrawUserIndexedPrimitives(PrimitiveType.TriangleList, ArrayShapeVertex, 0, ArrayShapeVertex.Length, ArrayShapeIndex, 0, ArrayShapeIndex.Length / 3);
        }
    }
}
