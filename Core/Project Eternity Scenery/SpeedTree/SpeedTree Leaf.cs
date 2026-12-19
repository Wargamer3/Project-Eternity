using System;
using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A leaf card placed on a branch of the tree's last levels (SpeedTreeRT's 0xc4-byte leaf): its rocking group and dimming,
    /// a color, normal, tangent and binormal for each of its four corners, its position and texture, and how the wind moves it.
    /// </summary>
    public sealed class SpeedTreeLeaf
    {
        public const int CornerCount = 4;

        private const float ColorScale = 255f;
        private const int ColorChannelMask = 0xff;
        private const int GreenShift = 8;
        private const int BlueShift = 16;

        public int RockingGroup;
        public int Dimming;
        public readonly uint[] ArrayCornerColor;
        public readonly Vector3[] ArrayCornerNormal;
        public readonly Vector3[] ArrayCornerTangent;
        public readonly Vector3[] ArrayCornerBinormal;
        public Vector3 Position;
        public int TextureIndex;
        public float PrimaryWindWeight;
        public float SecondaryWindWeight;
        public int PrimaryWindIndex;
        public int SecondaryWindIndex;

        public SpeedTreeLeaf()
        {
            ArrayCornerColor = new uint[CornerCount];
            ArrayCornerNormal = new Vector3[CornerCount];
            ArrayCornerTangent = new Vector3[CornerCount];
            ArrayCornerBinormal = new Vector3[CornerCount];
        }

        /// <summary>
        /// A copy of the leaf with its own corner arrays, as the game copies the 0xc4 bytes of a leaf.
        /// </summary>
        public SpeedTreeLeaf Copy()
        {
            SpeedTreeLeaf NewLeaf = new SpeedTreeLeaf();
            NewLeaf.RockingGroup = RockingGroup;
            NewLeaf.Dimming = Dimming;
            for (int C = 0; C < CornerCount; ++C)
            {
                NewLeaf.ArrayCornerColor[C] = ArrayCornerColor[C];
                NewLeaf.ArrayCornerNormal[C] = ArrayCornerNormal[C];
                NewLeaf.ArrayCornerTangent[C] = ArrayCornerTangent[C];
                NewLeaf.ArrayCornerBinormal[C] = ArrayCornerBinormal[C];
            }

            NewLeaf.Position = Position;
            NewLeaf.TextureIndex = TextureIndex;
            NewLeaf.PrimaryWindWeight = PrimaryWindWeight;
            NewLeaf.SecondaryWindWeight = SecondaryWindWeight;
            NewLeaf.PrimaryWindIndex = PrimaryWindIndex;
            NewLeaf.SecondaryWindIndex = SecondaryWindIndex;
            return NewLeaf;
        }

        /// <summary>
        /// A corner's color in [0, 1] (82897168): red from the low byte, then green and blue.
        /// </summary>
        public Vector3 GetCornerColor(int Corner)
        {
            uint PackedColor = ArrayCornerColor[Corner];
            float Red = Convert.ToSingle(PackedColor & ColorChannelMask) / ColorScale;
            float Green = Convert.ToSingle((PackedColor >> GreenShift) & ColorChannelMask) / ColorScale;
            float Blue = Convert.ToSingle((PackedColor >> BlueShift) & ColorChannelMask) / ColorScale;
            return new Vector3(Red, Green, Blue);
        }

        /// <summary>
        /// A corner color as the leaf stores it (828971D0): scaled by the leaf's dimming, clamped to [0, 1], packed as 0xAABBGGRR with full alpha.
        /// </summary>
        public static uint GetPackedColor(Vector3 Color, int Dimming)
        {
            float DimmingScale = Convert.ToSingle(Dimming) / ColorScale;
            float Red = GetClampedColor(Color.X * DimmingScale);
            float Green = GetClampedColor(Color.Y * DimmingScale);
            float Blue = GetClampedColor(DimmingScale * Color.Z);
            int NegativeRed = Convert.ToInt32(Math.Truncate(Red * -ColorScale));
            int NegativeGreen = Convert.ToInt32(Math.Truncate(Green * -ColorScale));
            int NegativeBlue = Convert.ToInt32(Math.Truncate(Blue * -ColorScale));
            int Packed = 0xff00 - NegativeBlue;
            Packed = (Packed << 8) - NegativeGreen;
            Packed = (Packed << 8) - NegativeRed;
            return Convert.ToUInt32(Packed & 0xFFFFFFFFL);
        }

        private static float GetClampedColor(float Value)
        {
            if (Value > 1f)
            {
                return 1f;
            }

            if (Value < 0f)
            {
                return 0f;
            }

            return Value;
        }
    }
}
