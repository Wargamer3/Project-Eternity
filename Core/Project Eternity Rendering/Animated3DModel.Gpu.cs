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
        private readonly struct MorphTextureKey : IEquatable<MorphTextureKey>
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

        private readonly bool EnableGpu = true;
        private Effect GpuEffect;
        private Matrix GpuWorldViewProjection;
        private int GpuLightCount;
        private readonly Vector4[] LightDirections;
        private readonly Vector3[] LightColors;
        private static readonly Dictionary<MorphTextureKey, MorphTextures> MorphTextureCache;
        public bool UsesGpuMesh { get; private set; }
        public string GpuFallbackReason { get; private set; }

        private sealed partial class AnimatedPart
        {
            public GpuGeometry Gpu;
        }

        private sealed class GpuShaderParameters
        {
            public readonly EffectParameter MorphIndices;
            public readonly EffectParameter MorphWeights;
            public readonly EffectParameter MorphEnabled;
            public readonly EffectParameter MorphPositionEnabled;
            public readonly EffectParameter MorphNormalEnabled;
            public readonly EffectParameter MorphPositions;
            public readonly EffectParameter MorphNormals;
            public readonly EffectParameter MorphSize;
            public readonly EffectParameter Bones;
            public readonly EffectParameter WorldViewProjection;
            public readonly EffectParameter UvOffset;
            public readonly EffectParameter MaterialAlphaMode;
            public readonly EffectParameter AlphaCutoff;
            public readonly EffectParameter GlobalOpacity;
            public readonly EffectParameter TexturePremultiplied;
            public readonly EffectParameter MaterialColor;
            public readonly EffectParameter IsTranslucent;
            public readonly EffectParameter TwoSidedLight;
            public readonly EffectParameter HasNormals;
            public readonly EffectParameter TransformNormals;
            public readonly EffectParameter SelfIllumination;
            public readonly EffectParameter LightingEnabled;
            public readonly EffectParameter Ambient;
            public readonly EffectParameter LightCount;
            public readonly EffectParameter LightDirections;
            public readonly EffectParameter LightColors;
            public readonly EffectParameter AlphaPass;
            public readonly EffectParameter ModelTexture;

            public GpuShaderParameters(EffectParameterCollection Parameters)
            {
                MorphIndices = Parameters["MorphIndices"];
                MorphWeights = Parameters["MorphWeights"];
                MorphEnabled = Parameters["MorphEnabled"];
                MorphPositionEnabled = Parameters["MorphPositionEnabled"];
                MorphNormalEnabled = Parameters["MorphNormalEnabled"];
                MorphPositions = Parameters["MorphPositions"];
                MorphNormals = Parameters["MorphNormals"];
                MorphSize = Parameters["MorphSize"];
                Bones = Parameters["Bones"];
                WorldViewProjection = Parameters["WorldViewProjection"];
                UvOffset = Parameters["UvOffset"];
                MaterialAlphaMode = Parameters["MaterialAlphaMode"];
                AlphaCutoff = Parameters["AlphaCutoff"];
                GlobalOpacity = Parameters["GlobalOpacity"];
                TexturePremultiplied = Parameters["TexturePremultiplied"];
                MaterialColor = Parameters["MaterialColor"];
                IsTranslucent = Parameters["IsTranslucent"];
                TwoSidedLight = Parameters["TwoSidedLight"];
                HasNormals = Parameters["HasNormals"];
                TransformNormals = Parameters["TransformNormals"];
                SelfIllumination = Parameters["SelfIllumination"];
                LightingEnabled = Parameters["LightingEnabled"];
                Ambient = Parameters["Ambient"];
                LightCount = Parameters["LightCount"];
                LightDirections = Parameters["LightDirections"];
                LightColors = Parameters["LightColors"];
                AlphaPass = Parameters["AlphaPass"];
                ModelTexture = Parameters["ModelTexture"];
            }
        }

        private sealed class GpuGeometry : IDisposable
        {
            public VertexBuffer Buffer;
            public readonly Effect PartEffect;
            public readonly GpuShaderParameters Parameters;
            public bool PoseParametersDirty = true;
            public MorphTextures Morph;
            public Texture2D Positions => Morph.Positions;
            public Texture2D Normals => Morph.Normals;
            public Vector3[] BasePositions;
            public System.Numerics.Vector3[][] PositionDeltas;
            public SparseWeight8[] SkinWeights;
            public Vector3[] SortPositions;
            public Matrix[] Bones;
            public readonly Vector4[] MorphIndices;
            public readonly Vector4[] MorphWeights;
            public readonly int[] ArraySortMorphTarget;
            public readonly float[] ArraySortMorphWeight;
            public int SortMorphCount;
            public int TargetCount;
            public bool HasMorphPositions;
            public bool HasMorphNormals;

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
                if (Morph != null)
                {
                    lock (MorphTextureCache)
                    {
                        if (--Morph.References == 0)
                        {
                            MorphTextureCache.Remove(Morph.Key);
                            Morph.Positions.Dispose();
                            Morph.Normals.Dispose();
                        }
                    }
                    Morph = null;
                }
            }
        }

        private sealed class MorphTextures
        {
            public MorphTextureKey Key;
            public Texture2D Positions;
            public Texture2D Normals;
            public int References;
        }

        static Animated3DModel()
        {
            MorphTextureCache = new Dictionary<MorphTextureKey, MorphTextures>();
        }


        private static MorphTextures AcquireMorphTextures(GraphicsDevice Device, int Width, int Height, Vector4[] Positions, Vector4[] Normals)
        {
            using IncrementalHash Hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
#if WINDOWS_UAP
            Hash.AppendData(MemoryMarshal.AsBytes(Positions.AsSpan()).ToArray());
            Hash.AppendData(MemoryMarshal.AsBytes(Normals.AsSpan()).ToArray());
#else
            Hash.AppendData(MemoryMarshal.AsBytes(Positions.AsSpan()));
            Hash.AppendData(MemoryMarshal.AsBytes(Normals.AsSpan()));
#endif
            MorphTextureKey Key = new MorphTextureKey(Device, Width, Height, BitConverter.ToString(Hash.GetHashAndReset()).Replace("-", string.Empty));
            lock (MorphTextureCache)
            {
                if (!MorphTextureCache.TryGetValue(Key, out MorphTextures Entry))
                {
                    Entry = new MorphTextures { Key = Key };
                    try
                    {
                        Entry.Positions = new Texture2D(Device, Width, Height, false, SurfaceFormat.Vector4);
                        int NormalWidth = Width;
                        int NormalHeight = Height;
                        if (Normals.Length == 1)
                        {
                            NormalWidth = 1;
                            NormalHeight = 1;
                        }
                        Entry.Normals = new Texture2D(Device, NormalWidth, NormalHeight, false, SurfaceFormat.Vector4);
                        Entry.Positions.SetData(Positions);
                        Entry.Normals.SetData(Normals);
                        MorphTextureCache.Add(Key, Entry);
                    }
                    catch
                    {
                        if (Entry.Positions != null)
                        {
                            Entry.Positions.Dispose();
                        }
                        if (Entry.Normals != null)
                        {
                            Entry.Normals.Dispose();
                        }
                        throw;
                    }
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

                for (int V = 0; V < Part.Decoder.VertexCount; V++)
                {
                    SparseWeight8 Weights = Part.Decoder.GetSkinWeights(V);
                    if (Transform is SkinnedTransform && (!FloatingPoint.IsFinite(Weights.WeightSum) || Weights.WeightSum <= 0))
                    {
                        GpuFallbackReason = "A skinned vertex has no finite positive weight sum.";
                        return;
                    }

                    foreach ((int Index, float Weight) Weight in Part.Decoder.GetSkinWeights(V).GetIndexedWeights())
                    {
                        if (Weight.Weight != 0 && (Weight.Index < 0 || Weight.Index >= BoneCount))
                        {
                            GpuFallbackReason = "Skin weights reference an invalid palette index.";
                            return;
                        }
                    }
                }

                if (Part.Decoder.MorphTargetsCount > 0 && Transform is not MorphTransform)
                {
                    GpuFallbackReason = "A morph primitive requires a morph-capable geometry transform.";
                    return;
                }

                if ((long)Part.Decoder.MorphTargetsCount * Part.Decoder.VertexCount > 4 * 1024 * 1024)
                {
                    GpuFallbackReason = "Morph data exceeds the per-primitive 128 MiB GPU budget.";
                    return;
                }
            }

            try
            {
                GpuEffect = Content.Load<Effect>("Shaders/AnimatedMesh").Clone();
                foreach (AnimatedPart Part in ListAnimatedPart)
                {
                    BuildGpuPart(Device, Part);
                }

                UsesGpuMesh = true;
                UpdateGpuPose();
            }
            catch
            {
                DisposeGpuGeometry();
                throw;
            }
        }

        private void BuildGpuPart(GraphicsDevice Device, AnimatedPart Part)
        {
            GpuGeometry Gpu = new GpuGeometry(GpuEffect);
            Part.Gpu = Gpu;
            int BoneCount = 1;
            if (GetPartTransform(Part) is SkinnedTransform Skin)
            {
                BoneCount = Skin.SkinMatrices.Count;
            }
            Gpu.Bones = new Matrix[BoneCount];
            int Count = Part.Decoder.VertexCount;
            Gpu.TargetCount = Part.Decoder.MorphTargetsCount;
            Gpu.BasePositions = new Vector3[Count];
            Gpu.SkinWeights = new SparseWeight8[Count];
            Gpu.SortPositions = new Vector3[Count];
            Gpu.PositionDeltas = new System.Numerics.Vector3[Count][];
            Vector3[] ArrayBaseNormals = new Vector3[Count];
            System.Numerics.Vector3[][] ArrayNormalDeltas = new System.Numerics.Vector3[Count][];
            for (int V = 0; V < Count; V++)
            {
                Gpu.BasePositions[V] = ToXna(Part.Decoder.GetPosition(V));
                if (Part.HasNormals)
                {
                    ArrayBaseNormals[V] = ToXna(Part.Decoder.GetNormal(V));
                }
                else
                {
                    ArrayBaseNormals[V] = Vector3.Zero;
                }
                Gpu.SkinWeights[V] = Part.Decoder.GetSkinWeights(V);
                // Decoder delta enumerables can share scratch storage; copy each vertex immediately.
                Gpu.PositionDeltas[V] = CopyDeltas(Part.Decoder.GetPositionDeltas(V));
                ArrayNormalDeltas[V] = CopyDeltas(Part.Decoder.GetNormalDeltas(V));
            }

            Gpu.HasMorphPositions = Gpu.PositionDeltas[0].Length > 0;
            Gpu.HasMorphNormals = ArrayNormalDeltas[0].Length > 0;
            if (Gpu.TargetCount > 0)
            {
                int Texels = checked(Count * Gpu.TargetCount);
                int Width = Math.Min(4096, Texels);
                int Height = (Texels + Width - 1) / Width;
                Vector4[] ArrayPositions = new Vector4[Width * Height];
                Vector4[] ArrayNormals;
                if (Gpu.HasMorphNormals)
                {
                    ArrayNormals = new Vector4[Width * Height];
                }
                else
                {
                    ArrayNormals = new Vector4[1];
                }
                for (int T = 0; T < Gpu.TargetCount; T++)
                {
                    for (int V = 0; V < Count; V++)
                    {
                        Vector3 PositionDelta = Vector3.Zero;
                        if (T < Gpu.PositionDeltas[V].Length)
                        {
                            PositionDelta = ToXna(Gpu.PositionDeltas[V][T]);
                        }
                        ArrayPositions[T * Count + V] = new Vector4(PositionDelta, 0);
                    }
                }

                if (Gpu.HasMorphNormals)
                {
                    for (int T = 0; T < Gpu.TargetCount; T++)
                    {
                        for (int V = 0; V < Count; V++)
                        {
                            Vector3 NormalDelta = Vector3.Zero;
                            if (T < ArrayNormalDeltas[V].Length)
                            {
                                NormalDelta = ToXna(ArrayNormalDeltas[V][T]);
                            }
                            ArrayNormals[T * Count + V] = new Vector4(NormalDelta, 0);
                        }
                    }
                }

                Gpu.Morph = AcquireMorphTextures(Device, Width, Height, ArrayPositions, ArrayNormals);
            }

            GpuVertex[] ArrayVertices = new GpuVertex[Part.Vertices.Length];
            float Cos = MathF.Cos(Part.UVRotation), Sin = MathF.Sin(Part.UVRotation);
            for (int I = 0; I < ArrayVertices.Length; I++)
            {
                int V = Part.Indices[I];
                SparseWeight8 Weights;
                if (GetPartTransform(Part) is SkinnedTransform)
                {
                    Weights = Gpu.SkinWeights[V];
                }
                else
                {
                    Weights = SparseWeight8.Create((0, 1f));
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
                ArrayVertices[I] = new GpuVertex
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
        private static System.Numerics.Vector3[] CopyDeltas(IReadOnlyList<System.Numerics.Vector3> Source)
        {
            if (Source == null || Source.Count == 0)
            {
                return Array.Empty<System.Numerics.Vector3>();
            }

            System.Numerics.Vector3[] ArrayCopy = new System.Numerics.Vector3[Source.Count];
            for (int I = 0; I < ArrayCopy.Length; I++)
            {
                ArrayCopy[I] = Source[I];
            }

            return ArrayCopy;
        }
        private static Vector3 ToXna(System.Numerics.Vector3 V)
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
                if (!Part.IsTranslucent && Part.MaterialAlphaMode == VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
                {
                    continue;
                }

                bool HasMorph = Gpu.HasMorphPositions && !MorphWeights.IsWeightless;
                bool Absolute = MorphPose != null && MorphPose.AbsoluteMorphTargets;
                Gpu.SortMorphCount = 0;
                if (HasMorph)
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
                for (int V = 0; V < Gpu.BasePositions.Length; V++)
                {
                    Vector3 Position = Gpu.BasePositions[V];
                    if (HasMorph)
                    {
                        Position = Vector3.Zero;
                        for (int M = 0; M < Gpu.SortMorphCount; M++)
                        {
                            int TargetIndex = Gpu.ArraySortMorphTarget[M];
                            Vector3 Value = Gpu.BasePositions[V];
                            if (TargetIndex != MorphTransform.COMPLEMENT_INDEX)
                            {
                                Vector3 Delta = ToXna(Gpu.PositionDeltas[V][TargetIndex]);
                                if (Absolute)
                                {
                                    Value = Delta;
                                }
                                else
                                {
                                    Value = Value + Delta;
                                }
                            }
                            Position += Value * Gpu.ArraySortMorphWeight[M];
                        }
                    }

                    if (Transform is SkinnedTransform)
                    {
                        Vector3 Result = Vector3.Zero;
                        SparseWeight8 W = Gpu.SkinWeights[V];
                        AddSkinPosition(ref Result, Gpu, Position, W.Index0, W.Weight0);
                        AddSkinPosition(ref Result, Gpu, Position, W.Index1, W.Weight1);
                        AddSkinPosition(ref Result, Gpu, Position, W.Index2, W.Weight2);
                        AddSkinPosition(ref Result, Gpu, Position, W.Index3, W.Weight3);
                        AddSkinPosition(ref Result, Gpu, Position, W.Index4, W.Weight4);
                        AddSkinPosition(ref Result, Gpu, Position, W.Index5, W.Weight5);
                        AddSkinPosition(ref Result, Gpu, Position, W.Index6, W.Weight6);
                        AddSkinPosition(ref Result, Gpu, Position, W.Index7, W.Weight7);
                        Gpu.SortPositions[V] = Result / (W.Weight0 + W.Weight1 + W.Weight2 + W.Weight3 + W.Weight4 + W.Weight5 + W.Weight6 + W.Weight7);
                    }
                    else
                    {
                        Gpu.SortPositions[V] = Vector3.Transform(Position, Gpu.Bones[0]);
                    }
                }

                for (int I = 0; I < Part.Vertices.Length; I++)
                {
                    Part.Vertices[I].Position = Gpu.SortPositions[Part.Indices[I]];
                }

                ComputeBounds(Part);
            }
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

        private static void AddSkinPosition(ref Vector3 Sum, GpuGeometry Gpu, Vector3 Position, int Index, float Weight)
        {
            if (Weight != 0)
            {
                Sum += Vector3.Transform(Position, Gpu.Bones[Index]) * Weight;
            }
        }

        private void UpdateGpuLighting()
        {
            GpuLightCount = Math.Min(8, Math.Min(CurrentLighting.LightDirections.Length, CurrentLighting.LightColors.Length));
            for (int L = 0; L < GpuLightCount; L++)
            {
                Vector4 Direction = CurrentLighting.LightDirections[L];
                if (Direction.LengthSquared() > 0)
                {
                    LightDirections[L] = Vector4.Normalize(Direction);
                }
                else
                {
                    LightDirections[L] = Vector4.Zero;
                }
                LightColors[L] = CurrentLighting.LightColors[L];
            }

        }

        private void DrawGpuPart(GraphicsDevice Device, AlphaTestEffect ReferenceEffect, AnimatedPart Part, bool Sorted)
        {
            if (CurrentLighting.LightDirections.Length > 8 || CurrentLighting.LightColors.Length > 8)
            {
                throw new NotSupportedException("The board animation shader supports up to eight lights.");
            }

            GpuGeometry Gpu = Part.Gpu;
            GpuShaderParameters ShaderParameters = Gpu.Parameters;
            IGeometryTransform Transform = GetPartTransform(Part);
            if (Gpu.PoseParametersDirty)
            {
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
                ShaderParameters.MorphPositionEnabled.SetValue(Convert.ToSingle(Gpu.HasMorphPositions));
                ShaderParameters.MorphNormalEnabled.SetValue(Convert.ToSingle(Gpu.HasMorphNormals));
                if (Gpu.TargetCount > 0)
                {
                    ShaderParameters.MorphPositions.SetValue(Gpu.Positions);
                    ShaderParameters.MorphNormals.SetValue(Gpu.Normals);
                    ShaderParameters.MorphSize.SetValue(new Vector4(Gpu.Positions.Width, Gpu.Positions.Height, Gpu.BasePositions.Length, Convert.ToSingle(((MorphTransform)Transform).AbsoluteMorphTargets)));
                }

                ShaderParameters.Bones.SetValue(Gpu.Bones);
                Gpu.PoseParametersDirty = false;
            }
            ShaderParameters.WorldViewProjection.SetValue(GpuWorldViewProjection);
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
            ShaderParameters.MaterialAlphaMode.SetValue(Convert.ToInt32(Part.MaterialAlphaMode));
            ShaderParameters.AlphaCutoff.SetValue(Part.AlphaCutoff);
            ShaderParameters.GlobalOpacity.SetValue(ReferenceEffect.Alpha);
            ShaderParameters.TexturePremultiplied.SetValue(Convert.ToSingle(PremultipliedTextures));
            ShaderParameters.MaterialColor.SetValue(new Vector4(Material.X, Material.Y, Material.Z, Material.W));
            ShaderParameters.IsTranslucent.SetValue(Convert.ToSingle(Part.IsTranslucent || ReferenceEffect.Alpha < 1));
            bool TwoSidedLight = Part.IsTranslucent || Part.IsAdditive;
            if (Part.MaterialAlphaMode != VisualEffectAnimation.MaterialAlphaModes.OpaqueAndBlend)
            {
                TwoSidedLight = Part.DoubleSided;
            }
            ShaderParameters.TwoSidedLight.SetValue(Convert.ToSingle(TwoSidedLight));
            ShaderParameters.HasNormals.SetValue(Convert.ToSingle(Part.HasNormals));
            ShaderParameters.TransformNormals.SetValue(Convert.ToSingle(Transform is not SkinnedTransform));
            ShaderParameters.SelfIllumination.SetValue(Part.SelfIllumination);
            ShaderParameters.LightingEnabled.SetValue(Convert.ToSingle(CurrentLighting.Enabled));
            ShaderParameters.Ambient.SetValue(CurrentLighting.Ambient);
            ShaderParameters.LightCount.SetValue(GpuLightCount);
            ShaderParameters.LightDirections.SetValue(LightDirections);
            ShaderParameters.LightColors.SetValue(LightColors);
            float AlphaPass;
            switch (ReferenceEffect.AlphaFunction)
            {
                case CompareFunction.Equal:
                    AlphaPass = 0f;
                    break;

                case CompareFunction.Less:
                    AlphaPass = 1f;
                    break;

                default:
                    AlphaPass = 2f;
                    break;
            }
            ShaderParameters.AlphaPass.SetValue(AlphaPass);
            Texture2D ModelTexture = Part.Part.Texture;
            if (ModelTexture == null)
            {
                ModelTexture = WhiteTexture;
            }
            ShaderParameters.ModelTexture.SetValue(ModelTexture);
            SetCull(Device, Part, ReferenceEffect);
            Device.SetVertexBuffer(Gpu.Buffer);
            if (Sorted)
            {
                Device.Indices = Part.Part.Indices;
            }
            else
            {
                Device.Indices = null;
            }
            foreach (EffectPass Pass in Gpu.PartEffect.CurrentTechnique.Passes)
            {
                Pass.Apply();
                if (Sorted)
                {
                    Device.DrawIndexedPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, 0, Part.Part.TriangleCount);
                }
                else
                {
                    Device.DrawPrimitives(Microsoft.Xna.Framework.Graphics.PrimitiveType.TriangleList, 0, Part.Part.TriangleCount);
                }
            }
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
        }
    }
}
