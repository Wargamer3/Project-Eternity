using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.Core.Rendering
{
    /// <summary>
    /// The morph targets of a geometry, ready to be sent to the GPU: the positions of every target, then their normals, as 16-bit fractions of the geometry's range.
    /// </summary>
    public sealed class MorphTargetData
    {
        // 64 MiB of texture.
        public const int MaximumPositionCount = 4 * 1024 * 1024;
        private const int MaximumWidth = 4096;

        public readonly int Width;
        public readonly int Height;
        public readonly string Digest;
        public readonly ushort[] ArrayFraction;
        public readonly int NormalOffset;
        public readonly Vector3 PositionMinimum;
        public readonly Vector3 PositionScale;
        public readonly Vector3 NormalMinimum;
        public readonly Vector3 NormalScale;

        public MorphTargetData(GltfPrimitiveGeometry Geometry)
        {
            int VertexCount = Geometry.ArrayPosition.Length;
            NormalOffset = Geometry.ArrayPositionDelta.Length;
            int Texels = NormalOffset * 2;
            Width = Math.Min(MaximumWidth, Texels);
            Height = (Texels + Width - 1) / Width;
            ArrayFraction = new ushort[Width * Height * 4];
            WriteFractions(Geometry.ArrayPositionDelta, VertexCount, Geometry.MorphTargetCount, 0, out PositionMinimum, out PositionScale);
            WriteFractions(Geometry.ArrayNormalDelta, VertexCount, Geometry.MorphTargetCount, NormalOffset, out NormalMinimum, out NormalScale);
            Digest = GetDigest();
        }

        // The geometry has the targets of the first vertex, then those of the next one. The texture has the vertices of the first target, then those of the next one.
        private void WriteFractions(System.Numerics.Vector3[] ArrayDelta, int VertexCount, int TargetCount, int FirstTexel, out Vector3 Minimum, out Vector3 Scale)
        {
            Minimum = new Vector3(float.MaxValue);
            Vector3 Maximum = new Vector3(float.MinValue);
            foreach (System.Numerics.Vector3 SourceDelta in ArrayDelta)
            {
                Vector3 Delta = new Vector3(SourceDelta.X, SourceDelta.Y, SourceDelta.Z);
                Minimum = Vector3.Min(Minimum, Delta);
                Maximum = Vector3.Max(Maximum, Delta);
            }

            Scale = Maximum - Minimum;
            for (int V = 0; V < VertexCount; V++)
            {
                for (int T = 0; T < TargetCount; T++)
                {
                    System.Numerics.Vector3 Delta = ArrayDelta[V * TargetCount + T];
                    int FractionIndex = (FirstTexel + T * VertexCount + V) * 4;
                    ArrayFraction[FractionIndex] = ToFraction(Delta.X, Minimum.X, Scale.X);
                    ArrayFraction[FractionIndex + 1] = ToFraction(Delta.Y, Minimum.Y, Scale.Y);
                    ArrayFraction[FractionIndex + 2] = ToFraction(Delta.Z, Minimum.Z, Scale.Z);
                }
            }
        }

        private static ushort ToFraction(float Value, float Minimum, float Scale)
        {
            if (Scale == 0)
            {
                return 0;
            }

            return Convert.ToUInt16((Value - Minimum) / Scale * ushort.MaxValue);
        }

        private string GetDigest()
        {
            using (IncrementalHash Hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
#if WINDOWS_UAP
                Hash.AppendData(MemoryMarshal.AsBytes(ArrayFraction.AsSpan()).ToArray());
#else
                Hash.AppendData(MemoryMarshal.AsBytes(ArrayFraction.AsSpan()));
#endif
                return BitConverter.ToString(Hash.GetHashAndReset()).Replace("-", string.Empty);
            }
        }

        /// <summary>
        /// The fractions of the positions only, three per vertex, in the order of the texture.
        /// </summary>
        public ushort[] GetPositionFractions()
        {
            ushort[] ArrayPositionFraction = new ushort[NormalOffset * 3];
            for (int P = 0; P < NormalOffset; P++)
            {
                ArrayPositionFraction[P * 3] = ArrayFraction[P * 4];
                ArrayPositionFraction[P * 3 + 1] = ArrayFraction[P * 4 + 1];
                ArrayPositionFraction[P * 3 + 2] = ArrayFraction[P * 4 + 2];
            }

            return ArrayPositionFraction;
        }
    }
}
