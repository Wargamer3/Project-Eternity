using System;
using System.Collections.Generic;
using ProjectEternity.Core.Graphics;
using System.Security.Cryptography;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Rendering
{

    /// <summary>
    /// Effect animation, material, image, billboard and model data.
    /// </summary>
    public sealed class VisualEffectAnimation
    {
        public enum CurveInterpolations { Step, Linear, CubicSpline }
        public enum MaterialAlphaModes { OpaqueAndBlend, Opaque, Mask, Blend }

        private sealed class MaterialColorCurve
        {
            public readonly int MaterialIndex;
            public readonly EffectCurve4 Curve;

            public MaterialColorCurve(int MaterialIndex, EffectCurve4 Curve)
            {
                this.MaterialIndex = MaterialIndex;
                this.Curve = Curve;
            }
        }

        private sealed class MaterialUvCurve
        {
            public readonly int MaterialIndex;
            public readonly EffectCurve2 Curve;

            public MaterialUvCurve(int MaterialIndex, EffectCurve2 Curve)
            {
                this.MaterialIndex = MaterialIndex;
                this.Curve = Curve;
            }
        }

        public IReadOnlyList<byte[]> ImageBytes;
        public bool IsEffect { get; internal set; }
        public bool Empty { get; internal set; }
        public bool Renderless { get; internal set; }
        public float FramesPerSecond { get; internal set; }
        public int DefaultAnimationIndex { get; internal set; }
        public string DefaultAnimation { get; internal set; }
        public IReadOnlyList<EffectAnimation> Animations { get; internal set; }
        public IReadOnlyList<EffectImage> Images { get; internal set; }
        public IReadOnlyList<EffectMaterial> Materials { get; internal set; }
        public IReadOnlyList<EffectBillboard> Billboards { get; internal set; }
        internal int[] TextureToImage { get; set; }



        public VisualEffectAnimation()
        {
            Animations = Array.Empty<EffectAnimation>();
            Images = Array.Empty<EffectImage>();
            Materials = Array.Empty<EffectMaterial>();
            Billboards = Array.Empty<EffectBillboard>();
            TextureToImage = Array.Empty<int>();
            ImageBytes = new byte[0][];
        }

        internal bool UsesStraightImages()
        {
            foreach (EffectMaterial Material in Materials)
            {
                if (Material.AlphaMode != MaterialAlphaModes.OpaqueAndBlend)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Extracts animation and material metadata for glTF playback.</summary>
        public static VisualEffectAnimation FromModel(ModelRoot Model, IEffectGltfMetadata Metadata = null)
        {
            return FromModel(new GltfSceneData(Model), Metadata);
        }

        public static VisualEffectAnimation FromModel(GltfSceneData ModelData, IEffectGltfMetadata Metadata = null)
        {
            ModelRoot Model = ModelData.Root;
            if (Metadata == null)
            {
                Metadata = NeutralEffectMetadata.Instance;
            }

            VisualEffectAnimation Definition = new VisualEffectAnimation();
            List<EffectImage> ListImages = new List<EffectImage>();
            Dictionary<string, int> DicHashes = new Dictionary<string, int>(StringComparer.Ordinal);
            int[] ArrayTextureToImage = new int[Model.LogicalTextures.Count];
            for (int L = 0; L < Model.LogicalTextures.Count; L++)
            {
                SharpGLTF.Schema2.Texture SourceTexture = Model.LogicalTextures[L];
                byte[] ArrayBytes = SourceTexture.PrimaryImage.Content.Content.ToArray();
                string Digest;
                using (IncrementalHash Hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
                {
                    Hash.AppendData(ArrayBytes);
                    Digest = BitConverter.ToString(Hash.GetHashAndReset()).Replace("-", string.Empty);
                }

                if (!DicHashes.TryGetValue(Digest, out int ImageIndex))
                {
                    ImageIndex = ListImages.Count;
                    DicHashes.Add(Digest, ImageIndex);
                    ListImages.Add(new EffectImage(ImageIndex, Digest, TextureName(Model, SourceTexture, Metadata)));
                }

                ArrayTextureToImage[L] = ImageIndex;
            }


            System.Text.Json.Nodes.JsonObject EffectData = Metadata.Effect(Model);
            bool IsEffect = EffectData != null;
            int DefaultAnimation = 0;
            if (IsEffect)
            {
                if (EffectData["animationIndex"] is System.Text.Json.Nodes.JsonValue AnimationValue)
                {
                    AnimationValue.TryGetValue(out DefaultAnimation);
                }


                Definition.Empty = ReadBool(EffectData, "empty");
                Definition.Renderless = ReadBool(EffectData, "renderless");
                if (EffectData["framesPerSecond"] is System.Text.Json.Nodes.JsonValue Rate && Rate.TryGetValue(out float FramesPerSecond) && FloatingPoint.IsFinite(FramesPerSecond))
                {
                    Definition.FramesPerSecond = FramesPerSecond;
                }
            }


            List<EffectAnimation> ListAnimations = new List<EffectAnimation>();
            List<MaterialColorCurve> ListColorTrack = new List<MaterialColorCurve>();
            List<MaterialUvCurve> ListUvTrack = new List<MaterialUvCurve>();
            foreach (GltfMaterialAnimation MaterialAnimation in ModelData.ListMaterialAnimation)
            {
                if (MaterialAnimation.ColorSampler != null)
                {
                    ListColorTrack.Add(new MaterialColorCurve(MaterialAnimation.MaterialIndex, ReadCurve4(MaterialAnimation.ColorSampler, MaterialAnimation.AnimationIndex)));
                }
                if (MaterialAnimation.UvSampler != null)
                {
                    ListUvTrack.Add(new MaterialUvCurve(MaterialAnimation.MaterialIndex, ReadCurve2(MaterialAnimation)));
                }
            }

            foreach (Animation ActiveAnimation in Model.LogicalAnimations)
            {
                int Index = ActiveAnimation.LogicalIndex;
                string Name;
                if (string.IsNullOrWhiteSpace(ActiveAnimation.Name))
                {
                    Name = null;
                }
                else
                {
                    Name = ActiveAnimation.Name;
                }
                bool UvOnly = ModelData.ArrayUvOnlyAnimation[Index];
                ListAnimations.Add(new EffectAnimation(Index, Name, ActiveAnimation.Duration, UvOnly));
            }


            List<EffectMaterial> ListMaterials = new List<EffectMaterial>();
            foreach (Material Material in Model.LogicalMaterials)
            {
                GltfMaterialData MaterialData = ModelData.GetMaterial(Material);
                int Image = -1;
                if (MaterialData.Texture != null)
                {
                    Image = ArrayTextureToImage[MaterialData.Texture.LogicalIndex];
                }
                Vector2 UvOffset = MaterialData.UvOffset;
                Vector2 UvScale = MaterialData.UvScale;
                float UvRotation = MaterialData.UvRotation;

                List<EffectCurve4> ListMaterialColorCurve = new List<EffectCurve4>();
                foreach (MaterialColorCurve ColorTrack in ListColorTrack)
                {
                    if (ColorTrack.MaterialIndex == Material.LogicalIndex)
                    {
                        ListMaterialColorCurve.Add(ColorTrack.Curve);
                    }
                }
                List<EffectCurve2> ListMaterialUvCurve = new List<EffectCurve2>();
                foreach (MaterialUvCurve UvTrack in ListUvTrack)
                {
                    if (UvTrack.MaterialIndex == Material.LogicalIndex)
                    {
                        ListMaterialUvCurve.Add(UvTrack.Curve);
                    }
                }
                EffectCurve4[] ArrayColorCurve = ListMaterialColorCurve.ToArray();
                EffectCurve2[] ArrayUvCurve = ListMaterialUvCurve.ToArray();
                System.Numerics.Vector4 BaseColor = MaterialData.Color;

                EffectMaterial ImportedMaterial = new EffectMaterial(Material.LogicalIndex, Material.Name, ReadRenderMode(Material, Metadata),
                    ReadMaterialFloat(Material, "opacity", 1, Metadata), ReadMaterialFloat(Material, "selfIllumination", 0, Metadata), BaseColor, UvOffset, UvScale, UvRotation, Image,
                    ReadPlaylist(Material, ArrayTextureToImage, Metadata), ArrayColorCurve, ReadRawOpacity(Material, Model, ArrayColorCurve, Metadata), ArrayUvCurve);
                ImportedMaterial.AlphaCutoff = MaterialData.AlphaCutoff;
                ImportedMaterial.DoubleSided = MaterialData.DoubleSided;
                if (Metadata.Material(Material) == null)
                {
                    switch (MaterialData.Alpha)
                    {
                        case AlphaMode.OPAQUE:
                            ImportedMaterial.AlphaMode = MaterialAlphaModes.Opaque;
                            break;

                        case AlphaMode.MASK:
                            ImportedMaterial.AlphaMode = MaterialAlphaModes.Mask;
                            break;

                        case AlphaMode.BLEND:
                            ImportedMaterial.AlphaMode = MaterialAlphaModes.Blend;
                            break;
                    }
                }
                ListMaterials.Add(ImportedMaterial);
            }


            List<EffectBillboard> ListBillboards = new List<EffectBillboard>();
            foreach (Node Node in Model.LogicalNodes)
            {
                System.Text.Json.Nodes.JsonNode Billboard = Metadata.Billboard(Node);
                if (Billboard is System.Text.Json.Nodes.JsonValue Mode && Mode.TryGetValue<string>(out string Value) && (Value == "spherical" || Value == "verticalProjected")
                    && !string.IsNullOrEmpty(Node.Name) && Node.VisualParent == null)
                {
                    int NodeNameCount = 0;
                    foreach (Node ModelNode in Model.LogicalNodes)
                    {
                        if (ModelNode.Name == Node.Name)
                        {
                            NodeNameCount++;
                        }
                    }
                    if (NodeNameCount == 1)
                    {
                        ListBillboards.Add(new EffectBillboard(Node.Name, Value));
                    }
                }
            }


            Definition.IsEffect = IsEffect;
            Definition.DefaultAnimationIndex = DefaultAnimation;
            if (ListAnimations.Count == 0)
            {
                Definition.DefaultAnimation = null;
            }
            else
            {
                Definition.DefaultAnimation = ListAnimations[DefaultAnimation].Name;
            }

            Definition.Animations = ListAnimations;
            Definition.Images = ListImages;
            Definition.Materials = ListMaterials;
            Definition.Billboards = ListBillboards;
            Definition.TextureToImage = ArrayTextureToImage;
            return Definition;
        }

        public EffectMaterial FindMaterial(int Index)
        {
            if (Index < 0 || Index >= Materials.Count || Materials[Index].Index != Index)
            {
                return null;
            }

            return Materials[Index];
        }

        internal static float Sample(float[] Times, float[] Values, bool Linear, float Time)
        {
            int Index = Array.BinarySearch(Times, Time);
            if (Index >= 0)
            {
                return Values[Index];
            }

            Index = ~Index;
            if (Index == 0)
            {
                return Values[0];
            }

            if (Index == Times.Length || !Linear)
            {
                return Values[Index - 1];
            }

            double Fraction = ((double)Time - Times[Index - 1]) / ((double)Times[Index] - Times[Index - 1]);
            return (float)(Values[Index - 1] * (1 - Fraction) + Values[Index] * Fraction);
        }

        private static string TextureName(ModelRoot Model, SharpGLTF.Schema2.Texture Texture, IEffectGltfMetadata Metadata)
        {
            bool IsEffect = Metadata.Effect(Model) != null;
            if (!string.IsNullOrWhiteSpace(Texture.Name) && (!IsEffect || !string.Equals(Texture.Name, "texture", StringComparison.OrdinalIgnoreCase)))
            {
                return Texture.Name;
            }

            string ImageName = null;
            if (Texture.PrimaryImage != null)
            {
                ImageName = Texture.PrimaryImage.Name;
            }
            if (!string.IsNullOrWhiteSpace(ImageName) && (!IsEffect || !string.Equals(ImageName, "image", StringComparison.OrdinalIgnoreCase)
                && !string.Equals(ImageName, "texture", StringComparison.OrdinalIgnoreCase)))
            {
                return ImageName;
            }

            foreach (Material Material in Model.LogicalMaterials)
            {
                if (string.IsNullOrWhiteSpace(Material.Name))
                {
                    continue;
                }
                System.Nullable<MaterialChannel> BaseColorChannel = Material.FindChannel("BaseColor");
                if (BaseColorChannel.HasValue && BaseColorChannel.Value.Texture == Texture)
                {
                    return Material.Name;
                }

                System.Text.Json.Nodes.JsonObject Playlist = Metadata.Playlist(Material);
                if (Playlist != null && Playlist["textures"] is System.Text.Json.Nodes.JsonArray Frames)
                {
                    for (int F = 0; F < Frames.Count; F++)
                    {
                        if (Frames[F] is System.Text.Json.Nodes.JsonValue Value && Value.TryGetValue<int>(out int Index) && Index == Texture.LogicalIndex)
                        {
                            return $"{Material.Name}#{F}";
                        }
                    }
                }
            }

            return $"Texture {Texture.LogicalIndex}";
        }

        private static bool ReadBool(System.Text.Json.Nodes.JsonObject Extras, string Name)
        {
            return Extras[Name] is System.Text.Json.Nodes.JsonValue Value && Value.TryGetValue<bool>(out bool Flag) && Flag;
        }

        private static int ReadRenderMode(Material Material, IEffectGltfMetadata Metadata)
        {
            return Metadata.RenderMode(Material);
        }

        private static float ReadMaterialFloat(Material Material, string Name, float Fallback, IEffectGltfMetadata Metadata)
        {
            if (Metadata.Material(Material)is not System.Text.Json.Nodes.JsonObject MaterialData || MaterialData[Name] is not System.Text.Json.Nodes.JsonValue Value
                || !Value.TryGetValue(out float Result) || !FloatingPoint.IsFinite(Result))
            {
                return Fallback;
            }

            return Result;
        }

        private static EffectPlaylist ReadPlaylist(Material Material, int[] TextureToImage, IEffectGltfMetadata Metadata)
        {
            if (Metadata.Playlist(Material)is not System.Text.Json.Nodes.JsonObject Sequence || Sequence["textures"] is not System.Text.Json.Nodes.JsonArray FrameArray
                || Sequence["framesPerSecond"] is not System.Text.Json.Nodes.JsonValue Rate || !Rate.TryGetValue(out float FramesPerSecond))
            {
                return null;
            }

            if (!FloatingPoint.IsFinite(FramesPerSecond) || FramesPerSecond < 0)
            {
                return null;
            }

            int[] ArrayFrames = new int[FrameArray.Count];
            for (int F = 0; F < ArrayFrames.Length; F++)
            {
                System.Text.Json.Nodes.JsonValue Value = (System.Text.Json.Nodes.JsonValue)FrameArray[F];
                int Texture;
                Value.TryGetValue(out Texture);
                ArrayFrames[F] = TextureToImage[Texture];
            }

            int[] ArraySceneFrames = null;
            float SceneRate = 0;
            if (Sequence["frameIndices"] != null || Sequence["frameIndicesPerSecond"] != null)
            {
                System.Text.Json.Nodes.JsonArray Indices = (System.Text.Json.Nodes.JsonArray)Sequence["frameIndices"];
                System.Text.Json.Nodes.JsonValue SceneRateValue = (System.Text.Json.Nodes.JsonValue)Sequence["frameIndicesPerSecond"];
                SceneRateValue.TryGetValue(out SceneRate);
                ArraySceneFrames = new int[Indices.Count];
                for (int S = 0; S < ArraySceneFrames.Length; S++)
                {
                    System.Text.Json.Nodes.JsonValue Value = (System.Text.Json.Nodes.JsonValue)Indices[S];
                    Value.TryGetValue(out ArraySceneFrames[S]);
                }
            }

            if (ArrayFrames.Length <= 1 || FramesPerSecond <= 0)
            {
                return null;
            }

            return new EffectPlaylist(FramesPerSecond, ArrayFrames, SceneRate, ArraySceneFrames);
        }

        private static EffectCurve1 ReadRawOpacity(Material Material, ModelRoot Model, EffectCurve4[] Colors, IEffectGltfMetadata Metadata)
        {
            System.Text.Json.Nodes.JsonNode RawMetadata = Metadata.Opacity(Material);
            if (RawMetadata is not System.Text.Json.Nodes.JsonObject Raw)
            {
                return null;
            }

            if (Raw["version"] is not System.Text.Json.Nodes.JsonValue Version || !Version.TryGetValue<int>(out int V) || V != 1
                || Raw["animationIndex"] is not System.Text.Json.Nodes.JsonValue AnimationValue || !AnimationValue.TryGetValue<int>(out int AnimationIndex)
                || Raw["interpolation"] is not System.Text.Json.Nodes.JsonValue ModeValue || !ModeValue.TryGetValue<string>(out string Mode) || Mode != "LINEAR" && Mode != "STEP"
                || Raw["times"] is not System.Text.Json.Nodes.JsonArray Times || Raw["values"] is not System.Text.Json.Nodes.JsonArray Values || Times.Count < 2 || Times.Count != Values.Count)
            {
                return null;
            }

            float Duration = Model.LogicalAnimations[AnimationIndex].Duration;
            float[] ArrayTime = new float[Times.Count];
            float[] ArrayOpacity = new float[Values.Count];
            for (int T = 0; T < ArrayTime.Length; T++)
            {
                System.Text.Json.Nodes.JsonValue TimeValue = (System.Text.Json.Nodes.JsonValue)Times[T];
                System.Text.Json.Nodes.JsonValue OpacityValue = (System.Text.Json.Nodes.JsonValue)Values[T];
                TimeValue.TryGetValue<float>(out ArrayTime[T]);
                OpacityValue.TryGetValue<float>(out ArrayOpacity[T]);
            }

            if (ArrayTime[0] != 0 || Math.Abs(ArrayTime[ArrayTime.Length - 1] - Duration) > 1e-5)
            {
                return null;
            }

            bool HasColorAnimation = false;
            foreach (EffectCurve4 ColorCurve in Colors)
            {
                if (ColorCurve.AnimationIndex == AnimationIndex)
                {
                    HasColorAnimation = true;
                    break;
                }
            }
            if (!HasColorAnimation)
            {
                return null;
            }
            return new EffectCurve1(AnimationIndex, Mode == "LINEAR", ArrayTime, ArrayOpacity);
        }

        private static EffectCurve4 ReadCurve4(IAnimationSampler<System.Numerics.Vector4> Sampler, int AnimationIndex)
        {
            CurveInterpolations Interpolation = CurveInterpolations.Step;
            List<float> ListTime = new List<float>();
            List<Vector4> ListValue = new List<Vector4>();
            List<Vector4> ListInTangent = new List<Vector4>();
            List<Vector4> ListOutTangent = new List<Vector4>();
            if (Sampler.InterpolationMode == AnimationInterpolationMode.CUBICSPLINE)
            {
                Interpolation = CurveInterpolations.CubicSpline;
                foreach ((float Key, (System.Numerics.Vector4 TangentIn, System.Numerics.Vector4 Value, System.Numerics.Vector4 TangentOut) Value) AnimationKey in Sampler.GetCubicKeys())
                {
                    ListTime.Add(AnimationKey.Key);
                    System.Numerics.Vector4 Value = AnimationKey.Value.Value;
                    System.Numerics.Vector4 InTangent = AnimationKey.Value.TangentIn;
                    System.Numerics.Vector4 OutTangent = AnimationKey.Value.TangentOut;
                    ListValue.Add(new Vector4(Value.X, Value.Y, Value.Z, Value.W));
                    ListInTangent.Add(new Vector4(InTangent.X, InTangent.Y, InTangent.Z, InTangent.W));
                    ListOutTangent.Add(new Vector4(OutTangent.X, OutTangent.Y, OutTangent.Z, OutTangent.W));
                }
            }
            else
            {
                if (Sampler.InterpolationMode == AnimationInterpolationMode.LINEAR)
                {
                    Interpolation = CurveInterpolations.Linear;
                }
                foreach ((float Key, System.Numerics.Vector4 Value) AnimationKey in Sampler.GetLinearKeys())
                {
                    ListTime.Add(AnimationKey.Key);
                    System.Numerics.Vector4 Value = AnimationKey.Value;
                    ListValue.Add(new Vector4(Value.X, Value.Y, Value.Z, Value.W));
                }
            }
            return new EffectCurve4(AnimationIndex, Interpolation, ListTime.ToArray(), ListValue.ToArray(), ListInTangent.ToArray(), ListOutTangent.ToArray());
        }

        private static EffectCurve2 ReadCurve2(GltfMaterialAnimation MaterialAnimation)
        {
            IAnimationSampler<System.Numerics.Vector2> Sampler = MaterialAnimation.UvSampler;
            int AnimationIndex = MaterialAnimation.AnimationIndex;
            CurveInterpolations Interpolation = CurveInterpolations.Step;
            List<float> ListTime = new List<float>();
            List<Vector2> ListValue = new List<Vector2>();
            List<Vector2> ListInTangent = new List<Vector2>();
            List<Vector2> ListOutTangent = new List<Vector2>();
            if (Sampler.InterpolationMode == AnimationInterpolationMode.CUBICSPLINE)
            {
                Interpolation = CurveInterpolations.CubicSpline;
                foreach ((float Key, (System.Numerics.Vector2 TangentIn, System.Numerics.Vector2 Value, System.Numerics.Vector2 TangentOut) Value) AnimationKey in Sampler.GetCubicKeys())
                {
                    ListTime.Add(AnimationKey.Key);
                    System.Numerics.Vector2 Value = AnimationKey.Value.Value;
                    System.Numerics.Vector2 InTangent = AnimationKey.Value.TangentIn;
                    System.Numerics.Vector2 OutTangent = AnimationKey.Value.TangentOut;
                    ListValue.Add(new Vector2(Value.X, Value.Y));
                    ListInTangent.Add(new Vector2(InTangent.X, InTangent.Y));
                    ListOutTangent.Add(new Vector2(OutTangent.X, OutTangent.Y));
                }
            }
            else
            {
                if (Sampler.InterpolationMode == AnimationInterpolationMode.LINEAR)
                {
                    Interpolation = CurveInterpolations.Linear;
                }
                foreach ((float Key, System.Numerics.Vector2 Value) AnimationKey in Sampler.GetLinearKeys())
                {
                    ListTime.Add(AnimationKey.Key);
                    System.Numerics.Vector2 Value = AnimationKey.Value;
                    ListValue.Add(new Vector2(Value.X, Value.Y));
                }
            }
            GltfUvAnimation UvAnimation = MaterialAnimation.CreateUvAnimation();
            return new EffectCurve2(AnimationIndex, Interpolation, ListTime.ToArray(), ListValue.ToArray(), UvAnimation.Duration, UvAnimation.LoopDelta, UvAnimation.AccumulateLoops, ListInTangent.ToArray(), ListOutTangent.ToArray());
        }

        private static Vector2 SampleCurve(float[] Times, Vector2[] Values, bool Linear, float Time)
        {
            int Index = Array.BinarySearch(Times, Time);
            if (Index >= 0)
            {
                return Values[Index];
            }

            Index = ~Index;
            if (Index == 0)
            {
                return Values[0];
            }

            if (Index == Times.Length || !Linear)
            {
                return Values[Index - 1];
            }

            float Fraction = (Time - Times[Index - 1]) / (Times[Index] - Times[Index - 1]);
            return Values[Index - 1] * (1 - Fraction) + Values[Index] * Fraction;
        }

        private static Vector4 SampleCurve(float[] Times, Vector4[] Values, bool Linear, float Time)
        {
            int Index = Array.BinarySearch(Times, Time);
            if (Index >= 0)
            {
                return Values[Index];
            }

            Index = ~Index;
            if (Index == 0)
            {
                return Values[0];
            }

            if (Index == Times.Length || !Linear)
            {
                return Values[Index - 1];
            }

            float Fraction = (Time - Times[Index - 1]) / (Times[Index] - Times[Index - 1]);
            return Values[Index - 1] * (1 - Fraction) + Values[Index] * Fraction;
        }

        public sealed class EffectAnimation
        {
            public EffectAnimation(int Index, string Name, float Duration, bool UvOnly)
            {
                this.Index = Index;
                this.Name = Name;
                this.Duration = Duration;
                this.UvOnly = UvOnly;
            }

            public int Index { get; }
            public string Name { get; }
            public float Duration { get; }
            public bool UvOnly { get; }
        }

        public sealed class EffectImage
        {
            public EffectImage(int Index, string Sha256, string Name)
            {
                this.Index = Index;
                this.Sha256 = Sha256;
                this.Name = Name;
            }

            public int Index { get; }
            public string Sha256 { get; }
            public string Name { get; }
        }

        public sealed class EffectBillboard
        {
            public EffectBillboard(string Node, string Mode)
            {
                this.Node = Node;
                this.Mode = Mode;
            }

            public string Node { get; }
            public string Mode { get; }
        }

        public sealed class EffectPlaylist
        {
            public EffectPlaylist(float FramesPerSecond, int[] Frames, float SceneFramesPerSecond, int[] SceneFrameIndices)
            {
                this.FramesPerSecond = FramesPerSecond;
                this.Frames = Frames;
                this.SceneFramesPerSecond = SceneFramesPerSecond;
                this.SceneFrameIndices = SceneFrameIndices;
            }

            public float FramesPerSecond { get; }
            public int[] Frames { get; }
            public float SceneFramesPerSecond { get; }
            public int[] SceneFrameIndices { get; }
        }

        public sealed class EffectCurve1
        {
            public EffectCurve1(int AnimationIndex, bool Linear, float[] Times, float[] Values)
            {
                this.AnimationIndex = AnimationIndex;
                this.Linear = Linear;
                this.Times = Times;
                this.Values = Values;
            }

            public int AnimationIndex { get; }
            public bool Linear { get; }
            public float[] Times { get; }
            public float[] Values { get; }

            public float Sample(float Time)
            {
                return VisualEffectAnimation.Sample(Times, Values, Linear, Time);
            }
        }

        public sealed class EffectCurve2
        {
            public int AnimationIndex { get; }
            public CurveInterpolations Interpolation { get; }
            public float[] Times { get; }
            public Vector2[] Values { get; }
            public Vector2[] ArrayInTangent { get; }
            public Vector2[] ArrayOutTangent { get; }
            public float Duration { get; }
            public Vector2 LoopDelta { get; }
            public bool AccumulateLoops { get; }


            public EffectCurve2(int AnimationIndex, CurveInterpolations Interpolation, float[] Times, Vector2[] Values, float Duration, Vector2 LoopDelta, bool AccumulateLoops, Vector2[] ArrayInTangent, Vector2[] ArrayOutTangent)
            {
                this.AnimationIndex = AnimationIndex;
                this.Interpolation = Interpolation;
                this.Times = Times;
                this.Values = Values;
                this.ArrayInTangent = ArrayInTangent;
                this.ArrayOutTangent = ArrayOutTangent;
                this.Duration = Duration;
                this.LoopDelta = LoopDelta;
                this.AccumulateLoops = AccumulateLoops;
            }

            public Vector2 Sample(float Time)
            {
                if (Interpolation != CurveInterpolations.CubicSpline)
                {
                    return SampleCurve(Times, Values, Interpolation == CurveInterpolations.Linear, Time);
                }
                int KeyIndex = Array.BinarySearch(Times, Time);
                if (KeyIndex >= 0)
                {
                    return Values[KeyIndex];
                }
                KeyIndex = ~KeyIndex;
                if (KeyIndex == 0)
                {
                    return Values[0];
                }
                else if (KeyIndex == Times.Length)
                {
                    return Values[Times.Length - 1];
                }
                float SegmentDuration = Times[KeyIndex] - Times[KeyIndex - 1];
                float Fraction = (Time - Times[KeyIndex - 1]) / SegmentDuration;
                return Vector2.Hermite(Values[KeyIndex - 1], ArrayOutTangent[KeyIndex - 1] * SegmentDuration, Values[KeyIndex], ArrayInTangent[KeyIndex] * SegmentDuration, Fraction);
            }
        }

        public sealed class EffectCurve4
        {
            public int AnimationIndex { get; }
            public CurveInterpolations Interpolation { get; }
            public float[] Times { get; }
            public Vector4[] Values { get; }
            public Vector4[] ArrayInTangent { get; }
            public Vector4[] ArrayOutTangent { get; }


            public EffectCurve4(int AnimationIndex, CurveInterpolations Interpolation, float[] Times, Vector4[] Values, Vector4[] ArrayInTangent, Vector4[] ArrayOutTangent)
            {
                this.AnimationIndex = AnimationIndex;
                this.Interpolation = Interpolation;
                this.Times = Times;
                this.Values = Values;
                this.ArrayInTangent = ArrayInTangent;
                this.ArrayOutTangent = ArrayOutTangent;
            }

            public Vector4 Sample(float Time)
            {
                if (Interpolation != CurveInterpolations.CubicSpline)
                {
                    return SampleCurve(Times, Values, Interpolation == CurveInterpolations.Linear, Time);
                }
                int KeyIndex = Array.BinarySearch(Times, Time);
                if (KeyIndex >= 0)
                {
                    return Values[KeyIndex];
                }
                KeyIndex = ~KeyIndex;
                if (KeyIndex == 0)
                {
                    return Values[0];
                }
                else if (KeyIndex == Times.Length)
                {
                    return Values[Times.Length - 1];
                }
                float SegmentDuration = Times[KeyIndex] - Times[KeyIndex - 1];
                float Fraction = (Time - Times[KeyIndex - 1]) / SegmentDuration;
                return Vector4.Hermite(Values[KeyIndex - 1], ArrayOutTangent[KeyIndex - 1] * SegmentDuration, Values[KeyIndex], ArrayInTangent[KeyIndex] * SegmentDuration, Fraction);
            }
        }

        public sealed class EffectMaterial
        {
            public EffectMaterial(int Index, string Name, int RenderMode, float Opacity, float SelfIllumination, System.Numerics.Vector4 BaseColor, Vector2 UvOffset, Vector2 UvScale, float UvRotation,
                int Image, EffectPlaylist Playlist, EffectCurve4[] Color, EffectCurve1 RawOpacity, EffectCurve2[] UvOffsetTracks)
            {
                AlphaCutoff = 0.5f;
                this.Index = Index;
                this.Name = Name;
                this.RenderMode = RenderMode;
                this.Opacity = Opacity;
                this.SelfIllumination = SelfIllumination;
                this.BaseColor = BaseColor;
                this.UvOffset = UvOffset;
                this.UvScale = UvScale;
                this.UvRotation = UvRotation;
                this.Image = Image;
                this.Playlist = Playlist;
                this.Color = Color;
                this.RawOpacity = RawOpacity;
                this.UvOffsetCurve = UvOffsetTracks;
            }

            public int Index { get; }
            public string Name { get; set; }
            public int RenderMode { get; set; }
            public float Opacity { get; set; }
            public float SelfIllumination { get; set; }
            public System.Numerics.Vector4 BaseColor { get; set; }
            public Vector2 UvOffset { get; set; }
            public Vector2 UvScale { get; set; }
            public float UvRotation { get; set; }
            public int Image { get; set; }
            public EffectPlaylist Playlist { get; }
            public IReadOnlyList<EffectCurve4> Color { get; set; }
            public EffectCurve1 RawOpacity { get; }
            public MaterialAlphaModes AlphaMode { get; set; }
            public float AlphaCutoff { get; set; }
            public bool DoubleSided { get; set; }
            public IReadOnlyList<EffectCurve2> UvOffsetCurve { get; set; }
        }
    }
}
