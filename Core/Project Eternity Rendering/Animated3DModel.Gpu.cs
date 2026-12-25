using ProjectEternity.Core.Graphics;
using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Graphics.PackedVector;
using SharpGLTF.Transforms;

namespace ProjectEternity.Core.Rendering
{
    public partial class Animated3DModel
    {
        internal readonly struct MorphTextureKey : IEquatable<MorphTextureKey>
        {
            public readonly GraphicsDevice Device;
            public readonly int Width;
            public readonly int Height;
            public readonly string Digest;

            public MorphTextureKey(GraphicsDevice Device, int Width, int Height, string Digest)
            {
                this.Device = Device;
                this.Width = Width;
                this.Height = Height;
                this.Digest = Digest;
            }

            public bool Equals(MorphTextureKey OtherKey)
            {
                return Device == OtherKey.Device && Width == OtherKey.Width && Height == OtherKey.Height && string.Equals(Digest, OtherKey.Digest, StringComparison.Ordinal);
            }

            public override int GetHashCode()
            {
                unchecked
                {
                    return (((Device.GetHashCode() * 397) ^ Width) * 397 ^ Height) * 397 ^ Digest.GetHashCode();
                }
            }
        }

        private const int MaxGpuPointLights = 4;
        private readonly bool EnableGpu = true;
        private Effect GpuEffect;
        // The same shader with room for one bone, for the parts without a skin.
        private Effect RigidGpuEffect;
        private Matrix GpuWorldViewProjection;
        private Vector4 GpuFogVector;
        private int GpuLightCount;
        // They grow at each change of the camera or of the lights, so a part knows whether its shader still has the last ones.
        private int GpuViewVersion = 1;
        private int GpuLightingVersion = 1;
        private readonly Vector4[] LightDirections;
        private readonly Vector3[] LightColors;
        private readonly Vector4[] ArrayPointLightPositionRadius;
        private readonly Vector3[] ArrayPointLightColor;
        private readonly float[] ArrayPointLightFullDistance;
        private static readonly Dictionary<MorphTextureKey, MorphTargetTexture> MorphTextureCache;
        public bool UsesGpuMesh { get; private set; }
        public string GpuFallbackReason { get; private set; }


        internal sealed class GpuShaderParameters
        {
            public readonly EffectParameter MorphIndices;
            public readonly EffectParameter MorphWeights;
            public readonly EffectParameter MorphEnabled;
            public readonly EffectParameter MorphPositionEnabled;
            public readonly EffectParameter MorphNormalEnabled;
            public readonly EffectParameter MorphTargets;
            public readonly EffectParameter MorphSize;
            public readonly EffectParameter MorphNormalOffset;
            public readonly EffectParameter MorphPositionMinimum;
            public readonly EffectParameter MorphPositionScale;
            public readonly EffectParameter MorphNormalMinimum;
            public readonly EffectParameter MorphNormalScale;
            public readonly EffectParameter Bones;
            public readonly EffectParameter WorldViewProjection;
            public readonly EffectParameter FogVector;
            public readonly ShaderVector FogColor;
            public readonly ShaderVector UvOffset;
            public readonly EffectParameter MaterialAlphaMode;
            public readonly EffectParameter AlphaCutoff;
            public readonly ShaderNumber WriteOpaqueDepth;
            public readonly ShaderNumber GlobalOpacity;
            public readonly ShaderNumber TexturePremultiplied;
            public readonly ShaderVector MaterialColor;
            public readonly ShaderNumber IsTranslucent;
            public readonly EffectParameter TwoSidedLight;
            public readonly EffectParameter HasNormals;
            public readonly EffectParameter TransformNormals;
            public readonly EffectParameter SelfIllumination;
            public readonly ShaderNumber LightingEnabled;
            public readonly ShaderNumber BrightestLight;
            public readonly ShaderVector Ambient;
            public readonly EffectParameter LightCount;
            public readonly EffectParameter LightDirections;
            public readonly EffectParameter LightColors;
            public readonly ShaderNumber PointLightCount;
            public readonly EffectParameter PointLightPositionRadius;
            public readonly EffectParameter PointLightColor;
            public readonly EffectParameter PointLightFullDistance;
            public readonly EffectParameter PointLightWorld;
            public readonly EffectParameter PointLightNormalTransform;
            public readonly ShaderNumber AlphaPass;
            public readonly EffectParameter ModelTexture;

            public GpuShaderParameters(EffectParameterCollection Parameters)
            {
                MorphIndices = Parameters["MorphIndices"];
                MorphWeights = Parameters["MorphWeights"];
                MorphEnabled = Parameters["MorphEnabled"];
                MorphPositionEnabled = Parameters["MorphPositionEnabled"];
                MorphNormalEnabled = Parameters["MorphNormalEnabled"];
                MorphTargets = Parameters["MorphTargets"];
                MorphSize = Parameters["MorphSize"];
                MorphNormalOffset = Parameters["MorphNormalOffset"];
                MorphPositionMinimum = Parameters["MorphPositionMinimum"];
                MorphPositionScale = Parameters["MorphPositionScale"];
                MorphNormalMinimum = Parameters["MorphNormalMinimum"];
                MorphNormalScale = Parameters["MorphNormalScale"];
                Bones = Parameters["Bones"];
                WorldViewProjection = Parameters["WorldViewProjection"];
                FogVector = Parameters["FogVector"];
                FogColor = new ShaderVector(Parameters["FogColor"]);
                UvOffset = new ShaderVector(Parameters["UvOffset"]);
                MaterialAlphaMode = Parameters["MaterialAlphaMode"];
                AlphaCutoff = Parameters["AlphaCutoff"];
                WriteOpaqueDepth = new ShaderNumber(Parameters["WriteOpaqueDepth"]);
                GlobalOpacity = new ShaderNumber(Parameters["GlobalOpacity"]);
                TexturePremultiplied = new ShaderNumber(Parameters["TexturePremultiplied"]);
                MaterialColor = new ShaderVector(Parameters["MaterialColor"]);
                IsTranslucent = new ShaderNumber(Parameters["IsTranslucent"]);
                TwoSidedLight = Parameters["TwoSidedLight"];
                HasNormals = Parameters["HasNormals"];
                TransformNormals = Parameters["TransformNormals"];
                SelfIllumination = Parameters["SelfIllumination"];
                LightingEnabled = new ShaderNumber(Parameters["LightingEnabled"]);
                BrightestLight = new ShaderNumber(Parameters["BrightestLight"]);
                Ambient = new ShaderVector(Parameters["Ambient"]);
                LightCount = Parameters["LightCount"];
                LightDirections = Parameters["LightDirections"];
                LightColors = Parameters["LightColors"];
                PointLightCount = new ShaderNumber(Parameters["PointLightCount"]);
                PointLightPositionRadius = Parameters["PointLightPositionRadius"];
                PointLightColor = Parameters["PointLightColor"];
                PointLightFullDistance = Parameters["PointLightFullDistance"];
                PointLightWorld = Parameters["PointLightWorld"];
                PointLightNormalTransform = Parameters["PointLightNormalTransform"];
                AlphaPass = new ShaderNumber(Parameters["AlphaPass"]);
                ModelTexture = Parameters["ModelTexture"];
            }
        }

        internal sealed class GpuGeometry : IDisposable
        {
            public VertexBuffer Buffer;
            public IndexBuffer Indices;
            // The vertex of the buffer at each corner of the triangles.
            public int[] ArrayCornerVertex;
            public readonly Effect PartEffect;
            public readonly GpuShaderParameters Parameters;
            public bool PoseParametersDirty = true;
            public int ViewVersion;
            public int LightingVersion;
            public MorphTargetTexture Morph;
            public Vector3 MorphPositionMinimum;
            public Vector3 MorphPositionScale;
            public Vector3 MorphNormalMinimum;
            public Vector3 MorphNormalScale;
            public int MorphNormalOffset;
            public Vector3[] BasePositions;
            // Parts sorted on the CPU keep the position fractions of every target, three per vertex, in the texture's order.
            public ushort[] ArraySortMorphPosition;
            // Null for a part without bones.
            public SparseWeight8[] SkinWeights;
            // Null for a part that is not drawn back to front.
            public Vector3[] SortPositions;
            public Matrix[] Bones;
            public readonly Vector4[] MorphIndices;
            public readonly Vector4[] MorphWeights;
            public readonly int[] ArraySortMorphTarget;
            public readonly float[] ArraySortMorphWeight;
            public int SortMorphCount;
            public int TargetCount;

            public GpuGeometry(Effect SourceEffect)
            {
                PartEffect = SourceEffect.Clone();
                Parameters = new GpuShaderParameters(PartEffect.Parameters);
                MorphIndices = new Vector4[2];
                MorphWeights = new Vector4[2];
                ArraySortMorphTarget = new int[8];
                ArraySortMorphWeight = new float[8];
            }


            public void Dispose()
            {
                PartEffect.Dispose();
                if (Buffer != null)
                {
                    Buffer.Dispose();
                }
                if (Indices != null)
                {
                    Indices.Dispose();
                }
                if (Morph != null)
                {
                    lock (MorphTextureCache)
                    {
                        if (--Morph.References == 0)
                        {
                            MorphTextureCache.Remove(Morph.Key);
                            Morph.Texture.Dispose();
                        }
                    }
                    Morph = null;
                }
            }
        }

        internal sealed class MorphTargetTexture
        {
            public MorphTextureKey Key;
            public Texture2D Texture;
            public int References;
        }

        static Animated3DModel()
        {
            MorphTextureCache = new Dictionary<MorphTextureKey, MorphTargetTexture>();
        }


        private static MorphTargetTexture AcquireMorphTargetTexture(GraphicsDevice Device, int Width, int Height, ushort[] ArrayFraction)
        {
            using IncrementalHash Hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
#if WINDOWS_UAP
            Hash.AppendData(MemoryMarshal.AsBytes(ArrayFraction.AsSpan()).ToArray());
#else
            Hash.AppendData(MemoryMarshal.AsBytes(ArrayFraction.AsSpan()));
#endif
            MorphTextureKey Key = new MorphTextureKey(Device, Width, Height, BitConverter.ToString(Hash.GetHashAndReset()).Replace("-", string.Empty));
            lock (MorphTextureCache)
            {
                if (!MorphTextureCache.TryGetValue(Key, out MorphTargetTexture Entry))
                {
                    Entry = new MorphTargetTexture();
                    Entry.Key = Key;
                    Entry.Texture = new Texture2D(Device, Width, Height, false, SurfaceFormat.Rgba64);
                    Entry.Texture.SetData(ArrayFraction);
                    MorphTextureCache.Add(Key, Entry);
                }

                Entry.References++;
                return Entry;
            }
        }

        private struct GpuVertex : IVertexType
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector2 Uv;
            public float VertexIndex;
            public Vector4 Color;
            public Byte4 Indices0;
            public Byte4 Indices1;
            public Vector4 Weights0;
            public Vector4 Weights1;
            public static readonly VertexDeclaration Declaration;
            VertexDeclaration IVertexType.VertexDeclaration => Declaration;

            static GpuVertex()
            {
                Declaration = new VertexDeclaration(new VertexElement(0, VertexElementFormat.Vector3, VertexElementUsage.Position, 0), new VertexElement(12, VertexElementFormat.Vector3, VertexElementUsage.Normal, 0), new VertexElement(24, VertexElementFormat.Vector2,
                    VertexElementUsage.TextureCoordinate, 0), new VertexElement(32, VertexElementFormat.Single, VertexElementUsage.TextureCoordinate, 1), new VertexElement(36, VertexElementFormat.Vector4, VertexElementUsage.Color, 0), new VertexElement(52, VertexElementFormat.Byte4,
                    VertexElementUsage.BlendIndices, 0), new VertexElement(56, VertexElementFormat.Byte4, VertexElementUsage.BlendIndices, 1), new VertexElement(60, VertexElementFormat.Vector4, VertexElementUsage.BlendWeight, 0), new VertexElement(76, VertexElementFormat.Vector4,
                    VertexElementUsage.BlendWeight, 1));
            }

        }

        private void BuildGpuGeometry(GraphicsDevice Device)
        {
            if (!EnableGpu)
            {
                GpuFallbackReason = "CPU reference requested.";
                return;
            }

            // Rigid particles already carry a node matrix, a material-color track, and sometimes a
            // billboard. Those draw with the GPU matrix path. Raw opacity still needs the CPU shader.
            if (RawOpacityTracks.Count != 0)
            {
                GpuFallbackReason = "Raw opacity requires the CPU renderer.";
                return;
            }

            if (Device.GraphicsProfile != GraphicsProfile.HiDef)
            {
                GpuFallbackReason = "GPU animation requires HiDef.";
                return;
            }


            if (CurrentLighting.ListPointLight.Count > MaxGpuPointLights)
            {
                GpuFallbackReason = "More than four point lights requires the CPU renderer.";
                return;
            }

            // Validate every primitive before allocating so unsupported models retain the complete CPU path.
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                IGeometryTransform Transform = GetPartTransform(Part);
                int BoneCount;
                if (Transform is SkinnedTransform Skin)
                {
                    BoneCount = Skin.SkinMatrices.Count;
                }
                else
                {
                    BoneCount = 1;
                }
                if (Transform is not RigidTransform && Transform is not SkinnedTransform || BoneCount > 256)
                {
                    GpuFallbackReason = "Unsupported geometry transform or more than 256 bones.";
                    return;
                }

                foreach (SparseWeight8 Weights in Part.Geometry.ArraySkinWeight)
                {
                    if (Transform is SkinnedTransform && (!FloatingPoint.IsFinite(Weights.WeightSum) || Weights.WeightSum <= 0))
                    {
                        GpuFallbackReason = "A skinned vertex has no finite positive weight sum.";
                        return;
                    }

                    foreach ((int Index, float Weight) Weight in Weights.GetIndexedWeights())
                    {
                        if (Weight.Weight != 0 && (Weight.Index < 0 || Weight.Index >= BoneCount))
                        {
                            GpuFallbackReason = "Skin weights reference an invalid palette index.";
                            return;
                        }
                    }
                }

                if (Part.Geometry.MorphTargetCount > 0 && Transform is not MorphTransform)
                {
                    GpuFallbackReason = "A morph primitive requires a morph-capable geometry transform.";
                    return;
                }

                if (Part.Geometry.ArrayPositionDelta.Length > 4 * 1024 * 1024)
                {
                    GpuFallbackReason = "Morph data exceeds the per-primitive 64 MiB GPU budget.";
                    return;
                }
            }

            try
            {
                GpuEffect = Content.Load<Effect>("Shaders/AnimatedMesh").Clone();
                RigidGpuEffect = Content.Load<Effect>("Shaders/RigidMesh").Clone();
                foreach (AnimatedPart Part in ListAnimatedPart)
                {
                    BuildGpuPart(Device, Part);
                }

                UsesGpuMesh = true;
                UpdateGpuPose();
                // Nothing reads the geometry once the GPU has it, and the morph targets take the most memory of a model.
                foreach (AnimatedPart Part in ListAnimatedPart)
                {
                    Part.Geometry = null;
                    Part.SourceColors = null;
                    Part.SourceUV = null;
                    if (!KeepsPosedPositions(Part))
                    {
                        Part.Vertices = null;
                    }
                }
                DicGeometryByMesh.Clear();
            }
            catch
            {
                DisposeGpuGeometry();
                throw;
            }
        }

        private void BuildGpuPart(GraphicsDevice Device, AnimatedPart Part)
        {
            Effect PartEffect = RigidGpuEffect;
            int BoneCount = 1;
            if (GetPartTransform(Part) is SkinnedTransform Skin)
            {
                PartEffect = GpuEffect;
                BoneCount = Skin.SkinMatrices.Count;
            }
            GpuGeometry Gpu = new GpuGeometry(PartEffect);
            Part.Gpu = Gpu;
            Gpu.Bones = new Matrix[BoneCount];
            int Count = Part.Geometry.ArrayPosition.Length;
            Gpu.TargetCount = Part.Geometry.MorphTargetCount;
            Gpu.BasePositions = new Vector3[Count];
            if (GetPartTransform(Part) is SkinnedTransform)
            {
                Gpu.SkinWeights = Part.Geometry.ArraySkinWeight;
            }
            if (KeepsPosedPositions(Part))
            {
                Gpu.SortPositions = new Vector3[Count];
            }
            Vector3[] ArrayBaseNormals = new Vector3[Count];
            for (int V = 0; V < Count; V++)
            {
                Gpu.BasePositions[V] = ToXna(Part.Geometry.ArrayPosition[V]);
                if (Part.HasNormals)
                {
                    ArrayBaseNormals[V] = ToXna(Part.Geometry.ArrayNormal[V]);
                }
                else
                {
                    ArrayBaseNormals[V] = Vector3.Zero;
                }
            }

            if (Gpu.TargetCount > 0)
            {
                BuildMorphTargets(Device, Part.Geometry, Gpu, KeepsPosedPositions(Part));
            }

            int[] ArrayFirstCorner = ShareVertices(Part, Count);
            GpuVertex[] ArrayVertices = new GpuVertex[ArrayFirstCorner.Length];
            SparseWeight8 OneBoneWeights = SparseWeight8.Create((0, 1f));
            float Cos = MathF.Cos(Part.UVRotation), Sin = MathF.Sin(Part.UVRotation);
            for (int S = 0; S < ArrayVertices.Length; S++)
            {
                int I = ArrayFirstCorner[S];
                int V = Part.Indices[I];
                SparseWeight8 Weights = OneBoneWeights;
                if (Gpu.SkinWeights != null)
                {
                    Weights = Gpu.SkinWeights[V];
                }
                Vector2 Uv;
                if (Part.SourceUV == null)
                {
                    Uv = Part.Vertices[I].TextureCoordinate;
                }
                else
                {
                    Uv = Part.SourceUV[I] * Part.UVScale;
                }
                System.Numerics.Vector4 Color = Part.SourceColors[I];
                ArrayVertices[S] = new GpuVertex
                {
                    Position = Gpu.BasePositions[V], Normal = ArrayBaseNormals[V],
                    Uv = new Vector2(Cos * Uv.X + Sin * Uv.Y, -Sin * Uv.X + Cos * Uv.Y), VertexIndex = V,
                    Color = new Vector4(Color.X, Color.Y, Color.Z, Color.W),
                    Indices0 = new Byte4(SafeIndex(Weights.Index0, Weights.Weight0), SafeIndex(Weights.Index1, Weights.Weight1), SafeIndex(Weights.Index2, Weights.Weight2), SafeIndex(Weights.Index3, Weights.Weight3)),
                    Indices1 = new Byte4(SafeIndex(Weights.Index4, Weights.Weight4), SafeIndex(Weights.Index5, Weights.Weight5), SafeIndex(Weights.Index6, Weights.Weight6), SafeIndex(Weights.Index7, Weights.Weight7)),
                    Weights0 = new Vector4(Weights.Weight0, Weights.Weight1, Weights.Weight2, Weights.Weight3) / Weights.WeightSum,
                    Weights1 = new Vector4(Weights.Weight4, Weights.Weight5, Weights.Weight6, Weights.Weight7) / Weights.WeightSum
                };
            }

            Gpu.Buffer = new VertexBuffer(Device, GpuVertex.Declaration, ArrayVertices.Length, BufferUsage.WriteOnly);
            Gpu.Buffer.SetData(ArrayVertices);
            Gpu.Indices = new IndexBuffer(Device, IndexElementSize.ThirtyTwoBits, Gpu.ArrayCornerVertex.Length, BufferUsage.WriteOnly);
            Gpu.Indices.SetData(Gpu.ArrayCornerVertex);
            SetFixedParameters(Part);
        }

        // The triangles around a vertex share it. The buffer only has the vertices that this part uses, each with the first corner that shows it.
        private static int[] ShareVertices(AnimatedPart Part, int SourceVertexCount)
        {
            int[] ArraySharedVertex = new int[SourceVertexCount];
            Array.Fill(ArraySharedVertex, -1);
            List<int> ListFirstCorner = new List<int>();
            int[] ArrayCornerVertex = new int[Part.Indices.Length];
            for (int C = 0; C < ArrayCornerVertex.Length; C++)
            {
                int SourceVertex = Part.Indices[C];
                if (ArraySharedVertex[SourceVertex] == -1)
                {
                    ArraySharedVertex[SourceVertex] = ListFirstCorner.Count;
                    ListFirstCorner.Add(C);
                }

                ArrayCornerVertex[C] = ArraySharedVertex[SourceVertex];
            }

            Part.Gpu.ArrayCornerVertex = ArrayCornerVertex;
            return ListFirstCorner.ToArray();
        }

        // An opaque part is only drawn back to front while it fades.
        private void AddSortPositions(AnimatedPart Part)
        {
            GpuGeometry Gpu = Part.Gpu;
            Part.Vertices = new VertexPositionColorTexture[Part.Indices.Length];
            Gpu.SortPositions = new Vector3[Gpu.BasePositions.Length];
            Array.Copy(Gpu.BasePositions, Gpu.SortPositions, Gpu.BasePositions.Length);
            PoseSortPositions(Part);
        }

        // What the part keeps all its life.
        private void SetFixedParameters(AnimatedPart Part)
        {
            GpuShaderParameters ShaderParameters = Part.Gpu.Parameters;
            bool TwoSidedLight = Part.IsTranslucent || Part.IsAdditive;
            if (Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
            {
                TwoSidedLight = Part.DoubleSided;
            }

            ShaderParameters.MaterialAlphaMode.SetValue(Convert.ToInt32(Part.MaterialAlphaMode));
            ShaderParameters.AlphaCutoff.SetValue(Part.AlphaCutoff);
            ShaderParameters.TwoSidedLight.SetValue(Convert.ToSingle(TwoSidedLight));
            ShaderParameters.HasNormals.SetValue(Convert.ToSingle(Part.HasNormals));
            ShaderParameters.TransformNormals.SetValue(Convert.ToSingle(GetPartTransform(Part) is not SkinnedTransform));
            ShaderParameters.SelfIllumination.SetValue(Part.SelfIllumination);
        }

        // One texture holds the positions of every target, then their normals, as 16-bit fractions of the part's range.
        private static void BuildMorphTargets(GraphicsDevice Device, GltfPrimitiveGeometry Geometry, GpuGeometry Gpu, bool KeepSortPositions)
        {
            int Count = Gpu.BasePositions.Length;
            Vector3 PositionMinimum = new Vector3(float.MaxValue);
            Vector3 PositionMaximum = new Vector3(float.MinValue);
            Vector3 NormalMinimum = new Vector3(float.MaxValue);
            Vector3 NormalMaximum = new Vector3(float.MinValue);
            foreach (System.Numerics.Vector3 SourceDelta in Geometry.ArrayPositionDelta)
            {
                Vector3 PositionDelta = ToXna(SourceDelta);
                PositionMinimum = Vector3.Min(PositionMinimum, PositionDelta);
                PositionMaximum = Vector3.Max(PositionMaximum, PositionDelta);
            }

            foreach (System.Numerics.Vector3 SourceDelta in Geometry.ArrayNormalDelta)
            {
                Vector3 NormalDelta = ToXna(SourceDelta);
                NormalMinimum = Vector3.Min(NormalMinimum, NormalDelta);
                NormalMaximum = Vector3.Max(NormalMaximum, NormalDelta);
            }

            int TargetTexels = Geometry.ArrayPositionDelta.Length;
            Gpu.MorphPositionMinimum = PositionMinimum;
            Gpu.MorphPositionScale = PositionMaximum - PositionMinimum;
            Gpu.MorphNormalMinimum = NormalMinimum;
            Gpu.MorphNormalScale = NormalMaximum - NormalMinimum;
            Gpu.MorphNormalOffset = TargetTexels;
            if (KeepSortPositions)
            {
                Gpu.ArraySortMorphPosition = new ushort[TargetTexels * 3];
            }

            int Texels = TargetTexels * 2;
            int Width = Math.Min(4096, Texels);
            int Height = (Texels + Width - 1) / Width;
            ushort[] ArrayFraction = new ushort[Width * Height * 4];
            for (int V = 0; V < Count; V++)
            {
                for (int T = 0; T < Gpu.TargetCount; T++)
                {
                    int Texel = T * Count + V;
                    System.Numerics.Vector3 PositionDelta = Geometry.ArrayPositionDelta[V * Gpu.TargetCount + T];
                    ushort FractionX = ToMorphFraction(PositionDelta.X, Gpu.MorphPositionMinimum.X, Gpu.MorphPositionScale.X);
                    ushort FractionY = ToMorphFraction(PositionDelta.Y, Gpu.MorphPositionMinimum.Y, Gpu.MorphPositionScale.Y);
                    ushort FractionZ = ToMorphFraction(PositionDelta.Z, Gpu.MorphPositionMinimum.Z, Gpu.MorphPositionScale.Z);
                    ArrayFraction[Texel * 4] = FractionX;
                    ArrayFraction[Texel * 4 + 1] = FractionY;
                    ArrayFraction[Texel * 4 + 2] = FractionZ;
                    if (Gpu.ArraySortMorphPosition != null)
                    {
                        Gpu.ArraySortMorphPosition[Texel * 3] = FractionX;
                        Gpu.ArraySortMorphPosition[Texel * 3 + 1] = FractionY;
                        Gpu.ArraySortMorphPosition[Texel * 3 + 2] = FractionZ;
                    }

                    int NormalTexel = Gpu.MorphNormalOffset + Texel;
                    System.Numerics.Vector3 NormalDelta = Geometry.ArrayNormalDelta[V * Gpu.TargetCount + T];
                    ArrayFraction[NormalTexel * 4] = ToMorphFraction(NormalDelta.X, Gpu.MorphNormalMinimum.X, Gpu.MorphNormalScale.X);
                    ArrayFraction[NormalTexel * 4 + 1] = ToMorphFraction(NormalDelta.Y, Gpu.MorphNormalMinimum.Y, Gpu.MorphNormalScale.Y);
                    ArrayFraction[NormalTexel * 4 + 2] = ToMorphFraction(NormalDelta.Z, Gpu.MorphNormalMinimum.Z, Gpu.MorphNormalScale.Z);
                }
            }

            Gpu.Morph = AcquireMorphTargetTexture(Device, Width, Height, ArrayFraction);
        }

        private static ushort ToMorphFraction(float Value, float Minimum, float Scale)
        {
            if (Scale == 0)
            {
                return 0;
            }

            return Convert.ToUInt16((Value - Minimum) / Scale * ushort.MaxValue);
        }

        // Blended parts are drawn back to front, so their posed positions stay on the CPU.
        private static bool KeepsPosedPositions(AnimatedPart Part)
        {
            return Part.IsTranslucent || Part.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.Blend;
        }

        private static int SafeIndex(int Index, float Weight)
        {
            if (Weight == 0)
            {
                return 0;
            }
            else
            {
                return Index;
            }
        }
        private static int MorphIndex(int Index)
        {
            if (Index == MorphTransform.COMPLEMENT_INDEX)
            {
                return -1;
            }
            else
            {
                return Index;
            }
        }
        internal static Vector3 ToXna(System.Numerics.Vector3 V)
        {
            return new Vector3(V.X, V.Y, V.Z);
        }
        private static Matrix ToXna(System.Numerics.Matrix4x4 M)
        {
            if (!FloatingPoint.IsFinite(M.M11) || !FloatingPoint.IsFinite(M.M12) || !FloatingPoint.IsFinite(M.M13) || !FloatingPoint.IsFinite(M.M14) || !FloatingPoint.IsFinite(M.M21)
                || !FloatingPoint.IsFinite(M.M22) || !FloatingPoint.IsFinite(M.M23)
                || !FloatingPoint.IsFinite(M.M24) || !FloatingPoint.IsFinite(M.M31) || !FloatingPoint.IsFinite(M.M32) || !FloatingPoint.IsFinite(M.M33) || !FloatingPoint.IsFinite(M.M34)
                    || !FloatingPoint.IsFinite(M.M41) || !FloatingPoint.IsFinite(M.M42)
                || !FloatingPoint.IsFinite(M.M43) || !FloatingPoint.IsFinite(M.M44))
            {
                throw new InvalidDataException("An animated bone matrix is non-finite.");
            }

            return new Matrix(M.M11, M.M12, M.M13, M.M14, M.M21, M.M22, M.M23, M.M24, M.M31, M.M32, M.M33, M.M34, M.M41, M.M42, M.M43, M.M44);
        }

        private static void ValidateMorphWeight(GpuGeometry Gpu, int Index, float Weight)
        {
            if (Weight == 0)
            {
                return;
            }

            if (!FloatingPoint.IsFinite(Weight) || Index != MorphTransform.COMPLEMENT_INDEX && (Index < 0 || Index >= Gpu.TargetCount))
            {
                throw new InvalidDataException("An animated morph weight is non-finite or references an invalid target.");
            }
        }

        private void UpdateGpuPose()
        {
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                GpuGeometry Gpu = Part.Gpu;
                Gpu.PoseParametersDirty = true;
                IGeometryTransform Transform = GetPartTransform(Part);
                if (Transform is SkinnedTransform Skin)
                {
                    IReadOnlyList<System.Numerics.Matrix4x4> ListMatrices = Skin.SkinMatrices;
                    for (int B = 0; B < Gpu.Bones.Length; B++)
                    {
                        Gpu.Bones[B] = ToXna(ListMatrices[B]);
                    }
                }
                else
                {
                    Gpu.Bones[0] = ToXna(((RigidTransform)Transform).WorldMatrix);
                }

                if (Gpu.TargetCount > 0 && Transform is not MorphTransform)
                {
                    throw new InvalidDataException("A morph primitive requires a morph-capable geometry transform.");
                }

                MorphTransform MorphPose = Transform as MorphTransform;
                SparseWeight8 MorphWeights = default;
                if (MorphPose != null)
                {
                    MorphWeights = MorphPose.MorphWeights;
                }
                ValidateMorphWeight(Gpu, MorphWeights.Index0, MorphWeights.Weight0);
                ValidateMorphWeight(Gpu, MorphWeights.Index1, MorphWeights.Weight1);
                ValidateMorphWeight(Gpu, MorphWeights.Index2, MorphWeights.Weight2);
                ValidateMorphWeight(Gpu, MorphWeights.Index3, MorphWeights.Weight3);
                ValidateMorphWeight(Gpu, MorphWeights.Index4, MorphWeights.Weight4);
                ValidateMorphWeight(Gpu, MorphWeights.Index5, MorphWeights.Weight5);
                ValidateMorphWeight(Gpu, MorphWeights.Index6, MorphWeights.Weight6);
                ValidateMorphWeight(Gpu, MorphWeights.Index7, MorphWeights.Weight7);
                if (!KeepsPosedPositions(Part))
                {
                    continue;
                }

                Gpu.SortMorphCount = 0;
                if (Gpu.TargetCount > 0 && !MorphWeights.IsWeightless)
                {
                    AddSortMorphWeight(Gpu, MorphWeights.Index0, MorphWeights.Weight0);
                    AddSortMorphWeight(Gpu, MorphWeights.Index1, MorphWeights.Weight1);
                    AddSortMorphWeight(Gpu, MorphWeights.Index2, MorphWeights.Weight2);
                    AddSortMorphWeight(Gpu, MorphWeights.Index3, MorphWeights.Weight3);
                    AddSortMorphWeight(Gpu, MorphWeights.Index4, MorphWeights.Weight4);
                    AddSortMorphWeight(Gpu, MorphWeights.Index5, MorphWeights.Weight5);
                    AddSortMorphWeight(Gpu, MorphWeights.Index6, MorphWeights.Weight6);
                    AddSortMorphWeight(Gpu, MorphWeights.Index7, MorphWeights.Weight7);
                }

                // Keep exact posed triangle sorting, but only evaluate unique positions, never colours/normals.
                MorphSortPositions(Gpu, MorphPose != null && MorphPose.AbsoluteMorphTargets);
                PoseSortPositions(Part);
            }
        }

        private static void PoseSortPositions(AnimatedPart Part)
        {
            if (Part.Gpu.SkinWeights != null)
            {
                SkinSortPositions(Part.Gpu);
            }
            else
            {
                TransformSortPositions(Part.Gpu.SortPositions, Part.Gpu.Bones[0]);
            }

            SetSortedPartPositions(Part, Part.Gpu.SortPositions);
        }

        // The sort position loops run for every vertex of every animated creature, so they work on plain numbers instead of vector operators.
        private static void MorphSortPositions(GpuGeometry Gpu, bool Absolute)
        {
            Array.Copy(Gpu.BasePositions, Gpu.SortPositions, Gpu.BasePositions.Length);
            if (Gpu.SortMorphCount == 0)
            {
                return;
            }

            float BaseWeight = 0;
            for (int M = 0; M < Gpu.SortMorphCount; M++)
            {
                if (!Absolute || Gpu.ArraySortMorphTarget[M] == MorphTransform.COMPLEMENT_INDEX)
                {
                    BaseWeight += Gpu.ArraySortMorphWeight[M];
                }
            }

            Vector3[] ArrayPosition = Gpu.SortPositions;
            for (int V = 0; V < ArrayPosition.Length; V++)
            {
                ArrayPosition[V].X *= BaseWeight;
                ArrayPosition[V].Y *= BaseWeight;
                ArrayPosition[V].Z *= BaseWeight;
            }

            for (int M = 0; M < Gpu.SortMorphCount; M++)
            {
                if (Gpu.ArraySortMorphTarget[M] != MorphTransform.COMPLEMENT_INDEX)
                {
                    AddMorphTarget(Gpu, Gpu.ArraySortMorphTarget[M], Gpu.ArraySortMorphWeight[M]);
                }
            }
        }

        private static void AddMorphTarget(GpuGeometry Gpu, int TargetIndex, float Weight)
        {
            Vector3[] ArrayPosition = Gpu.SortPositions;
            ushort[] ArrayFraction = Gpu.ArraySortMorphPosition;
            float MinimumX = Gpu.MorphPositionMinimum.X * Weight;
            float MinimumY = Gpu.MorphPositionMinimum.Y * Weight;
            float MinimumZ = Gpu.MorphPositionMinimum.Z * Weight;
            float StepX = Gpu.MorphPositionScale.X * Weight / ushort.MaxValue;
            float StepY = Gpu.MorphPositionScale.Y * Weight / ushort.MaxValue;
            float StepZ = Gpu.MorphPositionScale.Z * Weight / ushort.MaxValue;
            int FractionIndex = TargetIndex * ArrayPosition.Length * 3;
            for (int V = 0; V < ArrayPosition.Length; V++)
            {
                ArrayPosition[V].X += MinimumX + ArrayFraction[FractionIndex] * StepX;
                ArrayPosition[V].Y += MinimumY + ArrayFraction[FractionIndex + 1] * StepY;
                ArrayPosition[V].Z += MinimumZ + ArrayFraction[FractionIndex + 2] * StepZ;
                FractionIndex += 3;
            }
        }

        private static void TransformSortPositions(Vector3[] ArrayPosition, Matrix Bone)
        {
            float M11 = Bone.M11;
            float M12 = Bone.M12;
            float M13 = Bone.M13;
            float M21 = Bone.M21;
            float M22 = Bone.M22;
            float M23 = Bone.M23;
            float M31 = Bone.M31;
            float M32 = Bone.M32;
            float M33 = Bone.M33;
            float M41 = Bone.M41;
            float M42 = Bone.M42;
            float M43 = Bone.M43;
            for (int V = 0; V < ArrayPosition.Length; V++)
            {
                float X = ArrayPosition[V].X;
                float Y = ArrayPosition[V].Y;
                float Z = ArrayPosition[V].Z;
                ArrayPosition[V].X = X * M11 + Y * M21 + Z * M31 + M41;
                ArrayPosition[V].Y = X * M12 + Y * M22 + Z * M32 + M42;
                ArrayPosition[V].Z = X * M13 + Y * M23 + Z * M33 + M43;
            }
        }

        private static void SkinSortPositions(GpuGeometry Gpu)
        {
            for (int V = 0; V < Gpu.SortPositions.Length; V++)
            {
                Vector3 Position = Gpu.SortPositions[V];
                Vector3 Result = Vector3.Zero;
                SparseWeight8 W = Gpu.SkinWeights[V];
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index0, W.Weight0);
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index1, W.Weight1);
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index2, W.Weight2);
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index3, W.Weight3);
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index4, W.Weight4);
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index5, W.Weight5);
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index6, W.Weight6);
                AddSkinPosition(ref Result, ref Position, Gpu.Bones, W.Index7, W.Weight7);
                Gpu.SortPositions[V] = Result / (W.Weight0 + W.Weight1 + W.Weight2 + W.Weight3 + W.Weight4 + W.Weight5 + W.Weight6 + W.Weight7);
            }
        }

        private static void SetSortedPartPositions(AnimatedPart Part, Vector3[] ArrayPosition)
        {
            VertexPositionColorTexture[] ArrayVertex = Part.Vertices;
            int[] ArrayIndex = Part.Indices;
            float SumX = 0;
            float SumY = 0;
            float SumZ = 0;
            float MinimumX = float.MaxValue;
            float MinimumY = float.MaxValue;
            float MinimumZ = float.MaxValue;
            float MaximumX = float.MinValue;
            float MaximumY = float.MinValue;
            float MaximumZ = float.MinValue;
            for (int V = 0; V < ArrayVertex.Length; V++)
            {
                Vector3 Position = ArrayPosition[ArrayIndex[V]];
                ArrayVertex[V].Position = Position;
                SumX += Position.X;
                SumY += Position.Y;
                SumZ += Position.Z;
                if (Position.X < MinimumX)
                {
                    MinimumX = Position.X;
                }
                if (Position.X > MaximumX)
                {
                    MaximumX = Position.X;
                }
                if (Position.Y < MinimumY)
                {
                    MinimumY = Position.Y;
                }
                if (Position.Y > MaximumY)
                {
                    MaximumY = Position.Y;
                }
                if (Position.Z < MinimumZ)
                {
                    MinimumZ = Position.Z;
                }
                if (Position.Z > MaximumZ)
                {
                    MaximumZ = Position.Z;
                }
            }

            Part.Centroid = new Vector3(SumX, SumY, SumZ) / ArrayVertex.Length;
            Part.Bounds = new BoundingBox(new Vector3(MinimumX, MinimumY, MinimumZ), new Vector3(MaximumX, MaximumY, MaximumZ));
        }

        private static void AddSortMorphWeight(GpuGeometry Gpu, int TargetIndex, float Weight)
        {
            if (Weight == 0)
            {
                return;
            }
            Gpu.ArraySortMorphTarget[Gpu.SortMorphCount] = TargetIndex;
            Gpu.ArraySortMorphWeight[Gpu.SortMorphCount] = Weight;
            ++Gpu.SortMorphCount;
        }

        private static void AddSkinPosition(ref Vector3 Sum, ref Vector3 Position, Matrix[] ArrayBone, int Index, float Weight)
        {
            if (Weight != 0)
            {
                ref Matrix Bone = ref ArrayBone[Index];
                float X = Position.X;
                float Y = Position.Y;
                float Z = Position.Z;
                Sum.X += (X * Bone.M11 + Y * Bone.M21 + Z * Bone.M31 + Bone.M41) * Weight;
                Sum.Y += (X * Bone.M12 + Y * Bone.M22 + Z * Bone.M32 + Bone.M42) * Weight;
                Sum.Z += (X * Bone.M13 + Y * Bone.M23 + Z * Bone.M33 + Bone.M43) * Weight;
            }
        }

        private void UpdateGpuView(Matrix WorldViewProjection, Vector4 FogVector)
        {
            if (GpuWorldViewProjection != WorldViewProjection || GpuFogVector != FogVector)
            {
                GpuWorldViewProjection = WorldViewProjection;
                GpuFogVector = FogVector;
                GpuViewVersion++;
            }
        }

        private void UpdateGpuLighting()
        {
            int LightCount = Math.Min(CurrentLighting.LightDirections.Length, CurrentLighting.LightColors.Length);
            bool Changed = LightCount != GpuLightCount;
            GpuLightCount = LightCount;
            for (int L = 0; L < GpuLightCount; L++)
            {
                Vector4 Direction = CurrentLighting.LightDirections[L];
                if (Direction.LengthSquared() > 0)
                {
                    Direction = Vector4.Normalize(Direction);
                }
                else
                {
                    Direction = Vector4.Zero;
                }

                if (LightDirections[L] != Direction || LightColors[L] != CurrentLighting.LightColors[L])
                {
                    LightDirections[L] = Direction;
                    LightColors[L] = CurrentLighting.LightColors[L];
                    Changed = true;
                }
            }

            for (int P = 0; P < CurrentLighting.ListPointLight.Count; P++)
            {
                PointLight ActivePointLight = CurrentLighting.ListPointLight[P];
                Vector4 PositionRadius = new Vector4(ActivePointLight.Position, ActivePointLight.Radius);
                if (ArrayPointLightPositionRadius[P] != PositionRadius || ArrayPointLightColor[P] != ActivePointLight.Color
                    || ArrayPointLightFullDistance[P] != ActivePointLight.FullDistance)
                {
                    ArrayPointLightFullDistance[P] = ActivePointLight.FullDistance;
                    ArrayPointLightPositionRadius[P] = PositionRadius;
                    ArrayPointLightColor[P] = ActivePointLight.Color;
                    Changed = true;
                }
            }

            if (Changed)
            {
                GpuLightingVersion++;
            }
        }

        private void DrawGpuPart(GraphicsDevice Device, AlphaTestEffect ReferenceEffect, AnimatedPart Part, bool Sorted)
        {
            GpuGeometry Gpu = Part.Gpu;
            GpuShaderParameters ShaderParameters = Gpu.Parameters;
            if (Gpu.PoseParametersDirty)
            {
                IGeometryTransform Transform = GetPartTransform(Part);
                SparseWeight8 Weights;
                if (Transform is MorphTransform Morph)
                {
                    Weights = Morph.MorphWeights;
                }
                else
                {
                    Weights = default;
                }
                Gpu.MorphIndices[0] = new Vector4(MorphIndex(Weights.Index0), MorphIndex(Weights.Index1), MorphIndex(Weights.Index2), MorphIndex(Weights.Index3));
                Gpu.MorphIndices[1] = new Vector4(MorphIndex(Weights.Index4), MorphIndex(Weights.Index5), MorphIndex(Weights.Index6), MorphIndex(Weights.Index7));
                Gpu.MorphWeights[0] = new Vector4(Weights.Weight0, Weights.Weight1, Weights.Weight2, Weights.Weight3);
                Gpu.MorphWeights[1] = new Vector4(Weights.Weight4, Weights.Weight5, Weights.Weight6, Weights.Weight7);
                ShaderParameters.MorphIndices.SetValue(Gpu.MorphIndices);
                ShaderParameters.MorphWeights.SetValue(Gpu.MorphWeights);
                ShaderParameters.MorphEnabled.SetValue(Convert.ToSingle(Gpu.TargetCount > 0 && !Weights.IsWeightless));
                ShaderParameters.MorphPositionEnabled.SetValue(Convert.ToSingle(Gpu.TargetCount > 0));
                ShaderParameters.MorphNormalEnabled.SetValue(Convert.ToSingle(Gpu.TargetCount > 0));
                if (Gpu.Morph != null)
                {
                    Texture2D MorphTexture = Gpu.Morph.Texture;
                    ShaderParameters.MorphTargets.SetValue(MorphTexture);
                    ShaderParameters.MorphSize.SetValue(new Vector4(MorphTexture.Width, MorphTexture.Height, Gpu.BasePositions.Length, Convert.ToSingle(((MorphTransform)Transform).AbsoluteMorphTargets)));
                    ShaderParameters.MorphNormalOffset.SetValue(Convert.ToSingle(Gpu.MorphNormalOffset));
                    ShaderParameters.MorphPositionMinimum.SetValue(Gpu.MorphPositionMinimum);
                    ShaderParameters.MorphPositionScale.SetValue(Gpu.MorphPositionScale);
                    ShaderParameters.MorphNormalMinimum.SetValue(Gpu.MorphNormalMinimum);
                    ShaderParameters.MorphNormalScale.SetValue(Gpu.MorphNormalScale);
                }

                ShaderParameters.Bones.SetValue(Gpu.Bones);
                Gpu.PoseParametersDirty = false;
            }

            if (Gpu.ViewVersion != GpuViewVersion)
            {
                Gpu.ViewVersion = GpuViewVersion;
                ShaderParameters.WorldViewProjection.SetValue(GpuWorldViewProjection);
                ShaderParameters.FogVector.SetValue(GpuFogVector);
            }

            if (Gpu.LightingVersion != GpuLightingVersion)
            {
                Gpu.LightingVersion = GpuLightingVersion;
                ShaderParameters.LightCount.SetValue(GpuLightCount);
                ShaderParameters.LightDirections.SetValue(LightDirections);
                ShaderParameters.LightColors.SetValue(LightColors);
                ShaderParameters.PointLightPositionRadius.SetValue(ArrayPointLightPositionRadius);
                ShaderParameters.PointLightColor.SetValue(ArrayPointLightColor);
                ShaderParameters.PointLightFullDistance.SetValue(ArrayPointLightFullDistance);
                ShaderParameters.PointLightWorld.SetValue(PointLightWorld);
                ShaderParameters.PointLightNormalTransform.SetValue(PointLightNormalTransform);
            }

            ShaderParameters.FogColor.SetValue(ReferenceEffect.FogColor);
            if (!TryGetAnimatedUVOffset(Part.MaterialIndex, out Vector2 Offset))
            {
                Offset = Part.UVOffset;
            }
            ShaderParameters.UvOffset.SetValue(ProjectEternity.Core.Graphics.GltfTextureCoordinates.Wrap(Offset));
            System.Numerics.Vector4 Material = SampleMaterialColor(Part);
            if (Part.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
            {
                Material.W *= ReferenceEffect.Alpha;
            }
            ShaderParameters.WriteOpaqueDepth.SetValue(WritesOpaqueDepth(Part));
            ShaderParameters.GlobalOpacity.SetValue(ReferenceEffect.Alpha);
            ShaderParameters.TexturePremultiplied.SetValue(Convert.ToSingle(PartTextureIsPremultiplied(Part)));
            ShaderParameters.MaterialColor.SetValue(new Vector4(Material.X, Material.Y, Material.Z, Material.W));
            ShaderParameters.IsTranslucent.SetValue(Convert.ToSingle(IsPartTranslucent(Part, ReferenceEffect.Alpha)));
            ShaderParameters.LightingEnabled.SetValue(Convert.ToSingle(CurrentLighting.Enabled));
            ShaderParameters.BrightestLight.SetValue(CurrentLighting.BrightestLight);
            ShaderParameters.Ambient.SetValue(CurrentLighting.Ambient);
            ShaderParameters.PointLightCount.SetValue(CurrentLighting.ListPointLight.Count);
            float AlphaPass;
            switch (ReferenceEffect.AlphaFunction)
            {
                case CompareFunction.Equal:
                    AlphaPass = 0f;
                    break;

                case CompareFunction.Less:
                    AlphaPass = 1f;
                    break;

                case CompareFunction.Greater:
                    AlphaPass = 3f;
                    break;

                default:
                    AlphaPass = 2f;
                    break;
            }
            ShaderParameters.AlphaPass.SetValue(AlphaPass);
            ShaderParameters.ModelTexture.SetValue(GetPartTexture(Part));
            SetCull(Device, Part, ReferenceEffect);
            Device.SetVertexBuffer(Gpu.Buffer);
            if (Sorted)
            {
                Device.Indices = Part.Part.Indices;
            }
            else
            {
                Device.Indices = Gpu.Indices;
            }
            foreach (EffectPass Pass in Gpu.PartEffect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                Device.SamplerStates[0] = Part.TextureSampler;
                Device.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Part.Part.TriangleCount);
            }

            Device.Indices = null;
        }

        private void DisposeGpuGeometry()
        {
            UsesGpuMesh = false;
            foreach (AnimatedPart Part in ListAnimatedPart)
            {
                if (Part.Gpu != null)
                {
                    Part.Gpu.Dispose();
                }
                Part.Gpu = null;
            }

            if (GpuEffect != null)
            {
                GpuEffect.Dispose();
            }
            GpuEffect = null;
            if (RigidGpuEffect != null)
            {
                RigidGpuEffect.Dispose();
            }
            RigidGpuEffect = null;
        }
    }
}
