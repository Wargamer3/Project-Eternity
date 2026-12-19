using System;
using System.Collections.Generic;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The billboards the game draws for a tree from one camera (825F2108, every draw): SpeedTreeRT picks the composite map's billboard images on each side
    /// of the camera's azimuth and fades them by how far the azimuth is from each (828656A8); the game fetches them at the first level of detail, so no
    /// distance fade is added. Each image is the camera-facing unit billboard grown to the box's billboard width and top, its foot lowered by the sink.
    /// A tree with one image draws it alone at full strength; a tree without images draws none. No tree of the game has a horizontal billboard.
    /// </summary>
    public sealed class SpeedTreeBillboard
    {
        /// <summary>
        /// The alpha test value of a fully drawn image, SpeedTreeRT's default (tree +0x4C).
        /// </summary>
        private const float DrawnAlphaTest = 84f;

        /// <summary>
        /// The alpha test value of a hidden image (0x8204BA14).
        /// </summary>
        private const float HiddenAlphaTest = 255f;

        private const float HalfTurn = 180f;
        private const float FullTurn = 360f;

        public readonly List<SpeedTreeBillboardImage> ListImage;

        public SpeedTreeBillboard()
        {
            ListImage = new List<SpeedTreeBillboardImage>();
        }

        public void Update(SpeedTreeDefinition Definition, SpeedTreeBoundingBox BoundingBox, float Sink, SpeedTreeBillboardCamera Camera)
        {
            ListImage.Clear();
            int ImageCount = Definition.CompositeMap.ListBillboardRegion.Count;
            if (ImageCount == 0)
            {
                return;
            }

            if (ImageCount == 1)
            {
                AddImage(Definition, BoundingBox, Sink, Camera, 0, DrawnAlphaTest);
                return;
            }

            float Azimuth = Camera.Azimuth + HalfTurn;
            if (Azimuth < 0f)
            {
                Azimuth = Azimuth + FullTurn;
            }

            if (Azimuth > FullTurn)
            {
                Azimuth = Azimuth - FullTurn;
            }

            float ImageAngle = FullTurn / Convert.ToSingle(ImageCount);
            int PreviousImage = Convert.ToInt32(Math.Truncate(Azimuth / ImageAngle));
            int NextImage = PreviousImage + 1;
            float NextAlphaTest = GetFadedAlphaTest(Definition, GetAngleShare(Azimuth, NextImage, ImageAngle));
            float PreviousAlphaTest = GetFadedAlphaTest(Definition, GetAngleShare(Azimuth, PreviousImage, ImageAngle));
            if (NextImage > ImageCount - 1)
            {
                NextImage = 0;
            }

            if (PreviousImage > ImageCount - 1)
            {
                PreviousImage = 0;
            }

            AddImage(Definition, BoundingBox, Sink, Camera, NextImage, NextAlphaTest);
            AddImage(Definition, BoundingBox, Sink, Camera, PreviousImage, PreviousAlphaTest);
        }

        /// <summary>
        /// How far the azimuth is from an image's angle, as a share of the angle between images.
        /// </summary>
        private static float GetAngleShare(float Azimuth, int Image, float ImageAngle)
        {
            float ImageAzimuth = Convert.ToSingle(Image) * ImageAngle;
            float Offset = Azimuth - ImageAzimuth;
            return Math.Abs(Offset / ImageAngle);
        }

        /// <summary>
        /// The alpha test value of an image at an angle share (82863DD8): drawn fully up to the billboard transition, then faded toward hidden
        /// along the share past the offset, raised to the fade exponent.
        /// </summary>
        private static float GetFadedAlphaTest(SpeedTreeDefinition Definition, float AngleShare)
        {
            float Share = AngleShare;
            if (!(Share > Definition.BillboardTransition))
            {
                Share = Definition.BillboardTransition;
            }

            float Fade = (Share - Definition.BillboardFadeOffset) / (1f - Definition.BillboardTransition);
            float Curve = Convert.ToSingle(Math.Pow(Fade, Definition.BillboardFadeExponent));
            return Curve * (HiddenAlphaTest - DrawnAlphaTest) + DrawnAlphaTest;
        }

        /// <summary>
        /// The image's four vertices as the game writes them (825F2108): the camera's unit corners grown to the box, the sink taken off Z,
        /// the camera's tangent as TangentX, binormal as TangentY and the normal turned toward the camera as TangentZ, and the region's corners.
        /// </summary>
        private void AddImage(SpeedTreeDefinition Definition, SpeedTreeBoundingBox BoundingBox, float Sink, SpeedTreeBillboardCamera Camera, int RegionIndex, float AlphaTest)
        {
            SpeedTreeBillboardImage NewImage = new SpeedTreeBillboardImage(RegionIndex, AlphaTest);
            Vector2[] ArrayRegionCorner = Definition.CompositeMap.ListBillboardRegion[RegionIndex];
            for (int C = 0; C < SpeedTreeBillboardCamera.CornerCount; ++C)
            {
                Vector3 UnitCorner = Camera.ArrayCorner[C];
                SpeedTreeVertex NewVertex = new SpeedTreeVertex();
                float Top = UnitCorner.Z * BoundingBox.Maximum.Z;
                NewVertex.Position = new Vector3(UnitCorner.X * BoundingBox.BillboardWidth, UnitCorner.Y * BoundingBox.BillboardWidth, Top - Sink);
                NewVertex.TangentX = SpeedTreeVertex.GetPackedNormal(Camera.ArrayTangent[C]);
                NewVertex.TangentY = SpeedTreeVertex.GetPackedNormal(Camera.ArrayBinormal[C]);
                NewVertex.TangentZ = SpeedTreeVertex.GetPackedNormal(SpeedTreeVector.Negate(Camera.ArrayNormal[C]));
                NewVertex.Texcoord = ArrayRegionCorner[C];
                NewImage.ArrayVertex[C] = NewVertex;
            }

            ListImage.Add(NewImage);
        }
    }
}
