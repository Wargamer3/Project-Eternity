using System;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A vertex of a tree as the game's SpeedTree resources keep it (825F0438, 825F0A28): its position with the tree's sink taken off Z,
    /// its tangent basis packed in bytes (824B95E8), its texture coordinates, and the wind matrices it follows with their weights, the matrices as floats.
    /// Branches and fronds use it as it is; leaf cards and leaf meshes add their own data.
    /// </summary>
    public class SpeedTreeVertex
    {
        private const float PackedNormalOffset = 1f;
        private const float PackedNormalScale = 127.5f;
        private const int PackedNormalMaximum = 0xff;
        private const int PackedYShift = 8;
        private const int PackedZShift = 16;

        public Vector3 Position;
        public uint TangentX;
        public uint TangentY;
        public uint TangentZ;
        public Vector2 Texcoord;
        public float PrimaryWindMatrix;
        public float PrimaryWindWeight;
        public float SecondaryWindMatrix;
        public float SecondaryWindWeight;

        /// <summary>
        /// A unit vector packed as the game packs normals (824B95E8): each component plus one times 127.5, truncated and kept in [0, 255],
        /// X in the lowest byte, then Y and Z, and zero in the highest.
        /// </summary>
        public static uint GetPackedNormal(Vector3 Value)
        {
            uint PackedX = GetPackedComponent(Value.X);
            uint PackedY = GetPackedComponent(Value.Y);
            uint PackedZ = GetPackedComponent(Value.Z);
            return PackedX | (PackedY << PackedYShift) | (PackedZ << PackedZShift);
        }

        /// <summary>
        /// A packed normal turned back into a vector, each byte over 127.5 minus one.
        /// </summary>
        public static Vector3 GetUnpackedNormal(uint Packed)
        {
            float X = Convert.ToSingle(Packed & PackedNormalMaximum) / PackedNormalScale - PackedNormalOffset;
            float Y = Convert.ToSingle((Packed >> PackedYShift) & PackedNormalMaximum) / PackedNormalScale - PackedNormalOffset;
            float Z = Convert.ToSingle((Packed >> PackedZShift) & PackedNormalMaximum) / PackedNormalScale - PackedNormalOffset;
            return new Vector3(X, Y, Z);
        }

        private static uint GetPackedComponent(float Component)
        {
            int Packed = Convert.ToInt32(Math.Truncate((Component + PackedNormalOffset) * PackedNormalScale));
            if (Packed < 0)
            {
                return 0;
            }

            if (Packed >= PackedNormalMaximum)
            {
                return PackedNormalMaximum;
            }

            return Convert.ToUInt32(Packed);
        }
    }
}
