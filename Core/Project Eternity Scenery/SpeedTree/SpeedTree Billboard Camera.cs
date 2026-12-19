using System;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// What SpeedTreeRT keeps from the camera for every tree's billboards (SetCamera, 8286C598, then 828848C0): the azimuth of the view direction in degrees,
    /// and a unit billboard turned by it about Z. Its corners span -0.5 to 0.5 across and 0 to 1 up, starting at the top of the side the turn leaves at +Y;
    /// its normal is X, its binormal Z and its tangent Y, all turned the same way.
    /// </summary>
    public sealed class SpeedTreeBillboardCamera
    {
        public const int CornerCount = 4;

        private const float DegreesPerRadian = 57.29578f;
        private const float HalfWidth = 0.5f;

        public readonly float Azimuth;
        public readonly Vector3[] ArrayCorner;
        public readonly Vector3[] ArrayNormal;
        public readonly Vector3[] ArrayBinormal;
        public readonly Vector3[] ArrayTangent;

        public SpeedTreeBillboardCamera(Vector3 Direction)
        {
            ArrayCorner = new Vector3[CornerCount];
            ArrayNormal = new Vector3[CornerCount];
            ArrayBinormal = new Vector3[CornerCount];
            ArrayTangent = new Vector3[CornerCount];
            Azimuth = Convert.ToSingle(Math.Atan2(Direction.Y, Direction.X)) * DegreesPerRadian;

            SpeedTreeMatrix3 Rotation = SpeedTreeMatrix3.Multiply(SpeedTreeMatrix3.CreateZRotation(Azimuth), SpeedTreeMatrix3.Identity);
            Vector3[] ArraySourceCorner = new Vector3[] { new Vector3(0f, HalfWidth, 1f), new Vector3(0f, -HalfWidth, 1f), new Vector3(0f, -HalfWidth, 0f), new Vector3(0f, HalfWidth, 0f) };
            for (int C = 0; C < CornerCount; ++C)
            {
                ArrayCorner[C] = Rotation.TransformRow(ArraySourceCorner[C]);
                ArrayNormal[C] = Rotation.TransformRow(Vector3.UnitX);
                ArrayBinormal[C] = Rotation.TransformRow(Vector3.UnitZ);
                ArrayTangent[C] = Rotation.TransformRow(Vector3.UnitY);
            }
        }
    }
}
