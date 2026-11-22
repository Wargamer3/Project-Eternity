using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Graphics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Rendering
{
    public interface IEffectTextureBindings
    {
        void BindMaterialTexture(string MaterialName, Texture2D Texture);
    }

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

        private bool IsGltfMetadata;

        public string FileName;
        public IReadOnlyList<byte[]> ImageBytes;
        public bool IsEffect { get; private set; }
        public bool Empty { get; private set; }
        public bool Renderless { get; private set; }
        public float FramesPerSecond { get; private set; }
        public int DefaultAnimationIndex { get; private set; }
        public string DefaultAnimation { get; private set; }
        public IReadOnlyList<EffectAnimation> Animations { get; private set; }
        public IReadOnlyList<EffectImage> Images { get; private set; }
        public IReadOnlyList<EffectMaterial> Materials { get; private set; }
        public IReadOnlyList<EffectBillboard> Billboards { get; private set; }
        /// <summary>Embedded model data for native effects; glTF playback uses the source model.</summary>
        public EffectModelData Model { get; set; }
        internal int[] TextureToImage { get; set; }



        public VisualEffectAnimation()
        {
            Animations = Array.Empty<EffectAnimation>();
            Images = Array.Empty<EffectImage>();
            Materials = Array.Empty<EffectMaterial>();
            Billboards = Array.Empty<EffectBillboard>();
            TextureToImage = Array.Empty<int>();
            FileName = "";
            ImageBytes = new byte[0][];
        }

        public static VisualEffectAnimation FromFile(string FilePath)
        {
            using (FileStream Stream = File.OpenRead(FilePath))
            {
                VisualEffectAnimation Document = FromData(Stream);
                Document.FileName = Path.GetFileName(FilePath);
                return Document;
            }
        }

        public static VisualEffectAnimation FromData(Stream Stream)
        {
            using (BinaryReader BR = new BinaryReader(Stream, Encoding.UTF8, true))
            {
                bool IsEffect = BR.ReadBoolean();
                bool EmptyEffect = BR.ReadBoolean();
                bool Renderless = BR.ReadBoolean();
                float FramesPerSecond = BR.ReadSingle();
                int DefaultAnimationIndex = BR.ReadInt32();
                string DefaultAnimation = ReadOptional(BR);

                int ArrayAnimationCount = BR.ReadInt32();
                VisualEffectAnimation.EffectAnimation[] ArrayAnimation = new VisualEffectAnimation.EffectAnimation[ArrayAnimationCount];
                for (int A = 0; A < ArrayAnimationCount; A++)
                {
                    int AnimationIndex = BR.ReadInt32();
                    string Name = ReadOptional(BR);
                    float Duration = BR.ReadSingle();
                    bool UvOnly = BR.ReadBoolean();

                    ArrayAnimation[A] = new VisualEffectAnimation.EffectAnimation(AnimationIndex, Name, Duration, UvOnly);
                }

                int ArrayImageByteCount = BR.ReadInt32();
                VisualEffectAnimation.EffectImage[] ArrayImage = new VisualEffectAnimation.EffectImage[ArrayImageByteCount];
                byte[][] ArrayImageByte = new byte[ArrayImageByteCount][];
                for (int I = 0; I < ArrayImageByteCount; I++)
                {
                    int ImageIndex = BR.ReadInt32();
                    string Sha256 = BR.ReadString();
                    string Name = ReadOptional(BR);
                    int Length = BR.ReadInt32();
                    byte[] ArrayBytes = BR.ReadBytes(Length);

                    ArrayImage[I] = new VisualEffectAnimation.EffectImage(ImageIndex, Sha256, Name);
                    ArrayImageByte[I] = ArrayBytes;
                }

                int ArrayMaterialCount = BR.ReadInt32();
                VisualEffectAnimation.EffectMaterial[] ArrayMaterial = new VisualEffectAnimation.EffectMaterial[ArrayMaterialCount];
                for (int M = 0; M < ArrayMaterialCount; M++)
                {
                    ArrayMaterial[M] = ReadMaterial(BR);
                }

                int ListBillboardCount = BR.ReadInt32();
                List<VisualEffectAnimation.EffectBillboard> ListBillboard = new List<VisualEffectAnimation.EffectBillboard>(ListBillboardCount);
                for (int B = 0; B < ListBillboardCount; B++)
                {
                    string Node = BR.ReadString();
                    string Mode = BR.ReadString();
                    if (string.IsNullOrEmpty(Node))
                    {
                        continue;
                    }

                    if (Mode != "spherical" && Mode != "verticalProjected")
                    {
                        continue;
                    }

                    ListBillboard.Add(new VisualEffectAnimation.EffectBillboard(Node, Mode));
                }

                VisualEffectAnimation Document = new VisualEffectAnimation
                {
                    IsEffect = IsEffect,
                    Empty = EmptyEffect,
                    Renderless = Renderless,
                    FramesPerSecond = FramesPerSecond,
                    DefaultAnimationIndex = DefaultAnimationIndex,
                    DefaultAnimation = DefaultAnimation,
                    Animations = ArrayAnimation,
                    Images = ArrayImage,
                    Materials = ArrayMaterial,
                    Billboards = ListBillboard.ToArray(),
                    ImageBytes = ArrayImageByte
                };

                if (BR.ReadBoolean())
                {
                    Document.Model = EffectModelBinary.Read(BR);
                }

                return Document;
            }
        }

        public void Save(string FilePath)
        {
            if (IsGltfMetadata)
            {
                CheckEditableModel();
            }

            FileName = Path.GetFileName(FilePath);
            using (MemoryStream Buffer = new MemoryStream())
            {
                Save(Buffer);
                string FullPath = Path.GetFullPath(FilePath);
                string Temporary = FullPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(Temporary, Buffer.ToArray());
                    if (File.Exists(FullPath))
                    {
                        File.Replace(Temporary, FullPath, null);
                    }
                    else
                    {
                        File.Move(Temporary, FullPath);
                    }
                }
                finally
                {
                    if (File.Exists(Temporary))
                    {
                        File.Delete(Temporary);
                    }
                }
            }
        }

        public void Save(Stream Stream)
        {
            if (IsGltfMetadata)
            {
                CheckEditableModel();
            }

            if (Model != null)
            {
                Model.Validate(this);
            }

            using (BinaryWriter BW = new BinaryWriter(Stream, Encoding.UTF8, true))
            {
                BW.Write(IsEffect);
                BW.Write(Empty);
                BW.Write(Renderless);
                BW.Write(FramesPerSecond);
                BW.Write(DefaultAnimationIndex);
                WriteOptional(BW, DefaultAnimation);

                BW.Write(Animations.Count);
                for (int A = 0; A < Animations.Count; A++)
                {
                    VisualEffectAnimation.EffectAnimation Animation = Animations[A];
                    BW.Write(Animation.Index);
                    WriteOptional(BW, Animation.Name);
                    BW.Write(Animation.Duration);
                    BW.Write(Animation.UvOnly);
                }

                BW.Write(Images.Count);
                for (int I = 0; I < Images.Count; I++)
                {
                    VisualEffectAnimation.EffectImage Image = Images[I];
                    byte[] ArrayBytes = ImageBytes[I];
                    BW.Write(Image.Index);
                    BW.Write(TextOrEmpty(Image.Sha256));
                    WriteOptional(BW, Image.Name);
                    BW.Write(ArrayBytes.Length);
                    BW.Write(ArrayBytes);
                }

                BW.Write(Materials.Count);
                for (int M = 0; M < Materials.Count; M++)
                {
                    WriteMaterial(BW, Materials[M]);
                }

                BW.Write(Billboards.Count);
                for (int B = 0; B < Billboards.Count; B++)
                {
                    VisualEffectAnimation.EffectBillboard Billboard = Billboards[B];
                    BW.Write(TextOrEmpty(Billboard.Node));
                    BW.Write(TextOrEmpty(Billboard.Mode));
                }

                BW.Write(Model != null);
                if (Model != null)
                {
                    EffectModelBinary.Write(BW, Model);
                }
            }
        }

        public void AddQuad()
        {
            CheckEditableModel();

            if (Model == null)
            {
                Model = new EffectModelData();
            }

            if (Animations.Count == 0)
            {
                VisualEffectAnimation.EffectAnimation Animation = new VisualEffectAnimation.EffectAnimation(0, "Effect", 1, false);
                FramesPerSecond = 60;
                DefaultAnimationIndex = 0;
                DefaultAnimation = "Effect";
                Animations = new VisualEffectAnimation.EffectAnimation[] { Animation };
            }

            List<VisualEffectAnimation.EffectMaterial> ListMaterial = new List<VisualEffectAnimation.EffectMaterial>(Materials);

            int MaterialIndex = ListMaterial.Count;

            VisualEffectAnimation.EffectMaterial Material = new VisualEffectAnimation.EffectMaterial(MaterialIndex, "Quad material " + MaterialIndex, 0, 1, 1, System.Numerics.Vector4.One, Vector2.Zero, Vector2.One, 0, -1, null, new VisualEffectAnimation.EffectCurve4[0], null,
                new VisualEffectAnimation.EffectCurve2[0]);

            ListMaterial.Add(Material);
            IsEffect = true;
            Empty = false;
            Renderless = false;
            Materials = ListMaterial;

            EffectMesh Mesh = new EffectMesh();
            Mesh.Name = "Quad " + Model.Meshes.Count;
            EffectPrimitive Part = new EffectPrimitive();
            Part.Material = MaterialIndex;
            Part.Indices = new int[] { 0, 1, 2, 0, 2, 3 };
            Part.Attributes.Add("POSITION", new EffectAttribute { Components = 3, Values = new float[] { -32f, -32, 0, 32, -32, 0, 32, 32, 0, -32, 32, 0 } });
            Part.Attributes.Add("TEXCOORD_0", new EffectAttribute { Components = 2, Values = new float[] { 0f, 1, 1, 1, 1, 0, 0, 0 } });
            Part.Attributes.Add("COLOR_0", new EffectAttribute { Components = 4, Values = new float[] { 1f, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 } });
            Mesh.Primitives.Add(Part);
            Model.Nodes.Add(new EffectNode { Name = Mesh.Name, Mesh = Model.Meshes.Count });
            if (Model.RootNodes != null)
            {
                List<int> ListRoot = new List<int>(Model.RootNodes);
                ListRoot.Add(Model.Nodes.Count - 1);
                Model.RootNodes = ListRoot.ToArray();
            }

            Model.Meshes.Add(Mesh);
        }

        private void CheckEditableModel()
        {
            if (IsGltfMetadata || (Model == null && IsEffect))
            {
                string Message = "Reimport this legacy effect before adding geometry.";
                if (IsGltfMetadata)
                {
                    Message = "glTF playback metadata cannot be saved as a native effect or used to add geometry.";
                }
                throw new InvalidOperationException(Message);
            }
        }

        public void AddEmitter()
        {
            AddQuad();
            EffectEmitter Emitter = new EffectEmitter();
            Emitter.Name = "Emitter " + (Model.ListEmitter.Count + 1);
            Emitter.TemplateNode = Model.Nodes.Count - 1;
            Emitter.ParticleCount = 12;
            Model.ListEmitter.Add(Emitter);
        }

        public void AddMovement(int NodeIndex)
        {
            if (Model == null || NodeIndex < 0 || NodeIndex >= Model.Nodes.Count)
            {
                throw new InvalidOperationException("Select an effect node first.");
            }

            for (int T = 0; T < Model.Tracks.Count; T++)
            {
                EffectNodeTrack Track = Model.Tracks[T];
                if (Track.Node == NodeIndex && Track.Animation == DefaultAnimationIndex && Track.Property == "translation")
                {
                    throw new InvalidOperationException("This node already has a movement track. Edit its samples under Node tracks.");
                }
            }

            EffectNode Node = Model.Nodes[NodeIndex];
            EffectNodeTrack Movement = new EffectNodeTrack();
            Movement.Node = NodeIndex;
            Movement.Animation = DefaultAnimationIndex;
            Movement.Property = "translation";
            Movement.Times = new float[] { 0f, Animations[DefaultAnimationIndex].Duration };
            Movement.Values = new float[][]
            {
                new float[] { Node.X, Node.Y, Node.Z },
                new float[] { Node.X, Node.Y + 64, Node.Z }
            };
            Model.Tracks.Add(Movement);
        }

        public void SetMaterialImage(int MaterialIndex, byte[] Bytes, string Name)
        {
            if (Bytes == null || Bytes.Length == 0)
            {
                throw new InvalidDataException("The selected image is empty.");
            }

            List<VisualEffectAnimation.EffectImage> ListImage = new List<VisualEffectAnimation.EffectImage>(Images);
            ListImage.Add(new VisualEffectAnimation.EffectImage(ListImage.Count, Hash(Bytes), Name));
            List<byte[]> ListByte = new List<byte[]>(ImageBytes);
            ListByte.Add((byte[])Bytes.Clone());
            ImageBytes = ListByte;
            Materials[MaterialIndex].Image = ListImage.Count - 1;
            Images = ListImage;
        }

        public void AddFade(int MaterialIndex)
        {
            VisualEffectAnimation.EffectMaterial Material = Materials[MaterialIndex];
            for (int C = 0; C < Material.Color.Count; C++)
            {
                VisualEffectAnimation.EffectCurve4 Curve = Material.Color[C];
            }

            float Duration = Animations[DefaultAnimationIndex].Duration;

            System.Numerics.Vector4 Color = Material.BaseColor;
            Vector4 Clear = new Vector4(Color.X, Color.Y, Color.Z, 0);
            Vector4 Opaque = new Vector4(Color.X, Color.Y, Color.Z, Color.W);
            List<VisualEffectAnimation.EffectCurve4> ListCurve = new List<VisualEffectAnimation.EffectCurve4>(Material.Color)
            {
                new VisualEffectAnimation.EffectCurve4(DefaultAnimationIndex, CurveInterpolations.Linear, new float[] { 0f, Duration * 0.5f, Duration }, new Vector4[] { Clear, Opaque, Clear }, Array.Empty<Vector4>(), Array.Empty<Vector4>())
            };
            Material.Color = ListCurve;
        }

        private static VisualEffectAnimation.EffectMaterial ReadMaterial(BinaryReader BR)
        {
            int Index = BR.ReadInt32();
            string Name = ReadOptional(BR);
            int RenderMode = BR.ReadInt32();
            MaterialAlphaModes[] ArrayAlphaMode = { MaterialAlphaModes.OpaqueAndBlend, MaterialAlphaModes.Opaque, MaterialAlphaModes.Mask, MaterialAlphaModes.Blend };
            MaterialAlphaModes AlphaMode = ArrayAlphaMode[BR.ReadByte()];
            float AlphaCutoff = BR.ReadSingle();
            bool DoubleSided = BR.ReadBoolean();
            float Opacity = BR.ReadSingle();
            float SelfIllumination = BR.ReadSingle();
            System.Numerics.Vector4 BaseColor = new System.Numerics.Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
            Vector2 UvOffset = ReadVector2(BR);
            Vector2 UvScale = ReadVector2(BR);
            float UvRotation = BR.ReadSingle();
            int Image = BR.ReadInt32();
            VisualEffectAnimation.EffectPlaylist Playlist = null;
            if (BR.ReadBoolean())
            {
                float FramesPerSecond = BR.ReadSingle();
                int[] ArrayFrames = ReadInts(BR);
                float SceneFramesPerSecond = BR.ReadSingle();
                int[] ArraySceneFrames = null;
                if (BR.ReadBoolean())
                {
                    ArraySceneFrames = ReadInts(BR);
                }

                if (ArrayFrames.Length >= 2 && FramesPerSecond > 0)
                {
                    Playlist = new VisualEffectAnimation.EffectPlaylist(FramesPerSecond, ArrayFrames, SceneFramesPerSecond, ArraySceneFrames);
                }
            }

            int ColorCount = BR.ReadInt32();
            VisualEffectAnimation.EffectCurve4[] ArrayColor = new VisualEffectAnimation.EffectCurve4[ColorCount];
            for (int C = 0; C < ColorCount; C++)
            {
                ArrayColor[C] = ReadCurve4(BR);
            }

            VisualEffectAnimation.EffectCurve1 RawOpacity = null;
            if (BR.ReadBoolean())
            {
                RawOpacity = ReadCurve1(BR);
            }

            int UvCount = BR.ReadInt32();
            VisualEffectAnimation.EffectCurve2[] ArrayUvOffset = new VisualEffectAnimation.EffectCurve2[UvCount];
            for (int U = 0; U < UvCount; U++)
            {
                ArrayUvOffset[U] = ReadCurve2(BR);
            }

            return new VisualEffectAnimation.EffectMaterial(Index, Name, RenderMode, Opacity, SelfIllumination, BaseColor, UvOffset, UvScale, UvRotation, Image, Playlist, ArrayColor, RawOpacity, ArrayUvOffset) { AlphaMode = AlphaMode, AlphaCutoff = AlphaCutoff, DoubleSided = DoubleSided };
        }

        private static void WriteMaterial(BinaryWriter BW, VisualEffectAnimation.EffectMaterial Material)
        {
            BW.Write(Material.Index);
            WriteOptional(BW, Material.Name);
            BW.Write(Material.RenderMode);
            BW.Write(Convert.ToByte(Material.AlphaMode));
            BW.Write(Material.AlphaCutoff);
            BW.Write(Material.DoubleSided);
            BW.Write(Material.Opacity);
            BW.Write(Material.SelfIllumination);
            BW.Write(Material.BaseColor.X);
            BW.Write(Material.BaseColor.Y);
            BW.Write(Material.BaseColor.Z);
            BW.Write(Material.BaseColor.W);
            WriteVector2(BW, Material.UvOffset);
            WriteVector2(BW, Material.UvScale);
            BW.Write(Material.UvRotation);
            BW.Write(Material.Image);
            BW.Write(Material.Playlist != null);
            if (Material.Playlist != null)
            {
                BW.Write(Material.Playlist.FramesPerSecond);
                WriteInts(BW, Material.Playlist.Frames);
                BW.Write(Material.Playlist.SceneFramesPerSecond);
                BW.Write(Material.Playlist.SceneFrameIndices != null);
                if (Material.Playlist.SceneFrameIndices != null)
                {
                    WriteInts(BW, Material.Playlist.SceneFrameIndices);
                }
            }

            BW.Write(Material.Color.Count);
            for (int C = 0; C < Material.Color.Count; C++)
            {
                WriteCurve4(BW, Material.Color[C]);
            }

            BW.Write(Material.RawOpacity != null);
            if (Material.RawOpacity != null)
            {
                WriteCurve1(BW, Material.RawOpacity);
            }

            BW.Write(Material.UvOffsetCurve.Count);
            for (int U = 0; U < Material.UvOffsetCurve.Count; U++)
            {
                WriteCurve2(BW, Material.UvOffsetCurve[U]);
            }
        }

        private static VisualEffectAnimation.EffectCurve1 ReadCurve1(BinaryReader BR)
        {
            int AnimationIndex = BR.ReadInt32();
            bool Linear = BR.ReadBoolean();
            int Count = BR.ReadInt32();
            float[] ArrayTimes = new float[Count];
            float[] ArrayValues = new float[Count];
            for (int T = 0; T < Count; T++)
            {
                ArrayTimes[T] = BR.ReadSingle();
                ArrayValues[T] = BR.ReadSingle();
            }

            return new VisualEffectAnimation.EffectCurve1(AnimationIndex, Linear, ArrayTimes, ArrayValues);
        }

        private static VisualEffectAnimation.EffectCurve2 ReadCurve2(BinaryReader BR)
        {
            int AnimationIndex = BR.ReadInt32();
            CurveInterpolations[] ArrayInterpolation = { CurveInterpolations.Step, CurveInterpolations.Linear, CurveInterpolations.CubicSpline };
            CurveInterpolations Interpolation = ArrayInterpolation[BR.ReadByte()];
            int Count = BR.ReadInt32();
            float[] ArrayTimes = new float[Count];
            Vector2[] ArrayValues = new Vector2[Count];
            Vector2[] ArrayInTangent = Array.Empty<Vector2>();
            Vector2[] ArrayOutTangent = Array.Empty<Vector2>();
            if (Interpolation == CurveInterpolations.CubicSpline)
            {
                ArrayInTangent = new Vector2[Count];
                ArrayOutTangent = new Vector2[Count];
            }
            for (int T = 0; T < Count; T++)
            {
                ArrayTimes[T] = BR.ReadSingle();
                ArrayValues[T] = ReadVector2(BR);
                if (Interpolation == CurveInterpolations.CubicSpline)
                {
                    ArrayInTangent[T] = ReadVector2(BR);
                    ArrayOutTangent[T] = ReadVector2(BR);
                }
            }
            float Duration = BR.ReadSingle();
            Vector2 LoopDelta = ReadVector2(BR);
            bool AccumulateLoops = BR.ReadBoolean();
            return new VisualEffectAnimation.EffectCurve2(AnimationIndex, Interpolation, ArrayTimes, ArrayValues, Duration, LoopDelta, AccumulateLoops, ArrayInTangent, ArrayOutTangent);
        }

        private static VisualEffectAnimation.EffectCurve4 ReadCurve4(BinaryReader BR)
        {
            int AnimationIndex = BR.ReadInt32();
            CurveInterpolations[] ArrayInterpolation = { CurveInterpolations.Step, CurveInterpolations.Linear, CurveInterpolations.CubicSpline };
            CurveInterpolations Interpolation = ArrayInterpolation[BR.ReadByte()];
            int Count = BR.ReadInt32();
            float[] ArrayTimes = new float[Count];
            Vector4[] ArrayValues = new Vector4[Count];
            Vector4[] ArrayInTangent = Array.Empty<Vector4>();
            Vector4[] ArrayOutTangent = Array.Empty<Vector4>();
            if (Interpolation == CurveInterpolations.CubicSpline)
            {
                ArrayInTangent = new Vector4[Count];
                ArrayOutTangent = new Vector4[Count];
            }
            for (int T = 0; T < Count; T++)
            {
                ArrayTimes[T] = BR.ReadSingle();
                ArrayValues[T] = ReadVector4(BR);
                if (Interpolation == CurveInterpolations.CubicSpline)
                {
                    ArrayInTangent[T] = ReadVector4(BR);
                    ArrayOutTangent[T] = ReadVector4(BR);
                }
            }
            return new VisualEffectAnimation.EffectCurve4(AnimationIndex, Interpolation, ArrayTimes, ArrayValues, ArrayInTangent, ArrayOutTangent);
        }

        private static void WriteCurve1(BinaryWriter BW, VisualEffectAnimation.EffectCurve1 Curve)
        {
            BW.Write(Curve.AnimationIndex);
            BW.Write(Curve.Linear);
            BW.Write(Curve.Times.Length);
            for (int T = 0; T < Curve.Times.Length; T++)
            {
                BW.Write(Curve.Times[T]);
                BW.Write(Curve.Values[T]);
            }
        }

        private static void WriteCurve2(BinaryWriter BW, VisualEffectAnimation.EffectCurve2 Curve)
        {
            BW.Write(Curve.AnimationIndex);
            BW.Write(Convert.ToByte(Curve.Interpolation));
            BW.Write(Curve.Times.Length);
            for (int T = 0; T < Curve.Times.Length; T++)
            {
                BW.Write(Curve.Times[T]);
                WriteVector2(BW, Curve.Values[T]);
                if (Curve.Interpolation == CurveInterpolations.CubicSpline)
                {
                    WriteVector2(BW, Curve.ArrayInTangent[T]);
                    WriteVector2(BW, Curve.ArrayOutTangent[T]);
                }
            }
            BW.Write(Curve.Duration);
            WriteVector2(BW, Curve.LoopDelta);
            BW.Write(Curve.AccumulateLoops);
        }

        private static void WriteCurve4(BinaryWriter BW, VisualEffectAnimation.EffectCurve4 Curve)
        {
            BW.Write(Curve.AnimationIndex);
            BW.Write(Convert.ToByte(Curve.Interpolation));
            BW.Write(Curve.Times.Length);
            for (int T = 0; T < Curve.Times.Length; T++)
            {
                BW.Write(Curve.Times[T]);
                WriteVector4(BW, Curve.Values[T]);
                if (Curve.Interpolation == CurveInterpolations.CubicSpline)
                {
                    WriteVector4(BW, Curve.ArrayInTangent[T]);
                    WriteVector4(BW, Curve.ArrayOutTangent[T]);
                }
            }
        }

        private static int[] ReadInts(BinaryReader BR)
        {
            int Count = BR.ReadInt32();
            int[] ArrayValues = new int[Count];
            for (int V = 0; V < Count; V++)
            {
                ArrayValues[V] = BR.ReadInt32();
            }

            return ArrayValues;
        }

        private static void WriteInts(BinaryWriter BW, int[] Values)
        {
            BW.Write(Values.Length);
            for (int V = 0; V < Values.Length; V++)
            {
                BW.Write(Values[V]);
            }
        }

        private static Vector4 ReadVector4(BinaryReader BR)
        {
            return new Vector4(BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle(), BR.ReadSingle());
        }

        private static void WriteVector4(BinaryWriter BW, Vector4 Value)
        {
            BW.Write(Value.X);
            BW.Write(Value.Y);
            BW.Write(Value.Z);
            BW.Write(Value.W);
        }

        private static Vector2 ReadVector2(BinaryReader BR)
        {
            return new Vector2(BR.ReadSingle(), BR.ReadSingle());
        }

        private static void WriteVector2(BinaryWriter BW, Vector2 Value)
        {
            BW.Write(Value.X);
            BW.Write(Value.Y);
        }

        private static void WriteOptional(BinaryWriter BW, string Value)
        {
            BW.Write(Value != null);
            if (Value != null)
            {
                BW.Write(Value);
            }
        }

        private static string ReadOptional(BinaryReader BR)
        {
            if (BR.ReadBoolean())
            {
                return BR.ReadString();
            }

            return null;
        }

        private static string TextOrEmpty(string Value)
        {
            if (Value == null)
            {
                return "";
            }

            return Value;
        }

        private static string Hash(byte[] Bytes)
        {
            using (IncrementalHash Hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                Hash.AppendData(Bytes);
                return BitConverter.ToString(Hash.GetHashAndReset()).Replace("-", string.Empty);
            }
        }


        /// <summary>Extracts playback metadata; the returned definition cannot be saved as a native effect.</summary>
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
            Definition.IsGltfMetadata = true;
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

        public Vector4 SampleColor(int MaterialIndex, int AnimationIndex, float Time)
        {
            EffectMaterial Material = FindMaterial(MaterialIndex);
            foreach (EffectCurve4 Curve in Material.Color)
            {
                if (Curve.AnimationIndex != AnimationIndex)
                {
                    continue;
                }

                Vector4 Value = Curve.Sample(Time);
                if (Material.RawOpacity != null && Material.RawOpacity.AnimationIndex == AnimationIndex)
                {
                    Value.W = Material.RawOpacity.Sample(Time);
                }

                return Value;
            }

            Vector4 Color = new Vector4(Material.BaseColor.X, Material.BaseColor.Y, Material.BaseColor.Z, Material.BaseColor.W);
            Color.W *= Material.Opacity;
            return Color;
        }

        public bool TrySampleUvOffset(int MaterialIndex, int AnimationIndex, double AnimationTime, double UvTime, out Vector2 Offset)
        {
            EffectMaterial Material = FindMaterial(MaterialIndex);
            Offset = Vector2.Zero;
            if (Material == null)
            {
                return false;
            }

            Vector2? Ambient = null;
            foreach (EffectCurve2 Curve in Material.UvOffsetCurve)
            {
                bool UvOnly = Curve.AnimationIndex >= 0 && Curve.AnimationIndex < Animations.Count && Animations[Curve.AnimationIndex].UvOnly;
                if (Curve.AnimationIndex == AnimationIndex)
                {
                    double CurveTime = AnimationTime;
                    if (UvOnly && Curve.AccumulateLoops)
                    {
                        CurveTime = UvTime;
                    }
                    Offset = SampleUv(Curve, CurveTime);
                    return true;
                }

                if (Ambient == null && UvOnly && Curve.AccumulateLoops)
                {
                    Ambient = SampleUv(Curve, UvTime);
                }
            }

            if (Ambient == null)
            {
                return false;
            }

            Offset = Ambient.Value;
            return true;
        }

        public string ActiveTextureName(int MaterialIndex, double AnimationTime, double UvTime)
        {
            EffectMaterial Material = FindMaterial(MaterialIndex);
            if (Material == null)
            {
                return null;
            }

            if (Material.Playlist == null)
            {
                if (Material.Image < 0)
                {
                    return null;
                }
                else
                {
                    return Images[Material.Image].Name;
                }
            }

            EffectPlaylist Playlist = Material.Playlist;
            int FrameIndex;
            if (Playlist.SceneFrameIndices != null)
            {
                int Frame = (int)Math.Min(Math.Floor(AnimationTime * Playlist.SceneFramesPerSecond), Playlist.SceneFrameIndices.Length - 1);
                FrameIndex = Playlist.SceneFrameIndices[Math.Max(0, Frame)];
            }
            else
            {
                double Clock;
                if (IsEffect)
                {
                    Clock = AnimationTime;
                }
                else
                {
                    Clock = UvTime;
                }
                long Frame = (long)Math.Floor(Clock * Playlist.FramesPerSecond);
                int Length = Playlist.Frames.Length;
                FrameIndex = (int)(((Frame % Length) + Length) % Length);
            }

            return Images[Playlist.Frames[FrameIndex]].Name;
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

        private static Vector2 SampleUv(EffectCurve2 Curve, double Time)
        {
            double Loops = 0;
            if (Curve.AccumulateLoops)
            {
                Time = GltfTextureCoordinates.GetLoopTime(Time, Curve.Duration, out Loops);
            }
            return GltfTextureCoordinates.GetLoopOffset(Curve.Sample(Convert.ToSingle(Time)), Curve.LoopDelta, Loops);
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
            private MaterialAlphaModes _AlphaMode;
            private float _AlphaCutoff;
            private bool _DoubleSided;
            private IReadOnlyList<EffectCurve2> _UvOffsetCurve;

            public EffectMaterial(int Index, string Name, int RenderMode, float Opacity, float SelfIllumination, System.Numerics.Vector4 BaseColor, Vector2 UvOffset, Vector2 UvScale, float UvRotation,
                int Image, EffectPlaylist Playlist, EffectCurve4[] Color, EffectCurve1 RawOpacity, EffectCurve2[] UvOffsetTracks)
            {
                _AlphaCutoff = 0.5f;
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
            public System.Drawing.Color Tint
            {
                get
                {
                    return System.Drawing.Color.FromArgb((int)(Math.Clamp(BaseColor.W, 0, 1) * 255), (int)(Math.Clamp(BaseColor.X, 0, 1) * 255), (int)(Math.Clamp(BaseColor.Y, 0, 1) * 255), (int)(Math.Clamp(BaseColor.Z, 0, 1) * 255));
                }

                set
                {
                    BaseColor = new System.Numerics.Vector4(value.R / 255f, value.G / 255f, value.B / 255f, value.A / 255f);
                }
            }
            public Vector2 UvOffset { get; set; }
            public Vector2 UvScale { get; set; }
            public float UvRotation { get; set; }
            public int Image { get; set; }
            public EffectPlaylist Playlist { get; }
            public IReadOnlyList<EffectCurve4> Color { get; set; }
            public EffectCurve1 RawOpacity { get; }

            #region Properties

            [System.ComponentModel.Category("Material")]
            [System.ComponentModel.Description("Choose opaque drawing, alpha cutoff, blended drawing, or separate opaque and blended passes.")]
            [System.ComponentModel.DefaultValue(MaterialAlphaModes.OpaqueAndBlend)]
            public MaterialAlphaModes AlphaMode
            {
                get
                {
                    return _AlphaMode;
                }
                set
                {
                    _AlphaMode = value;
                }
            }

            [System.ComponentModel.Category("Material")]
            [System.ComponentModel.Description("The minimum alpha kept by a mask material before applying draw opacity.")]
            [System.ComponentModel.DefaultValue(0.5f)]
            public float AlphaCutoff
            {
                get
                {
                    return _AlphaCutoff;
                }
                set
                {
                    _AlphaCutoff = value;
                }
            }

            [System.ComponentModel.Category("Material")]
            [System.ComponentModel.Description("Draw and light both sides of a standard material.")]
            [System.ComponentModel.DefaultValue(false)]
            public bool DoubleSided
            {
                get
                {
                    return _DoubleSided;
                }
                set
                {
                    _DoubleSided = value;
                }
            }

            [System.ComponentModel.Category("UV animation")]
            [System.ComponentModel.Description("UV offset curves with their authored interpolation and optional displacement per loop.")]
            public IReadOnlyList<EffectCurve2> UvOffsetCurve
            {
                get
                {
                    return _UvOffsetCurve;
                }
                set
                {
                    _UvOffsetCurve = value;
                }
            }

            #endregion
        }
    }
}
