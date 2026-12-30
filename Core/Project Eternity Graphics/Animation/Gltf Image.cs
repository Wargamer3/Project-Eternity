using System.IO;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using SharpGLTF.Schema2;

namespace ProjectEternity.Core.Graphics
{
    public sealed class GltfPreparedModel
    {
        internal readonly GltfSceneData Scene;
        public readonly SharpGLTF.Runtime.SceneTemplate IsolatedSceneTemplate;
        internal readonly Dictionary<int, GltfPreparedImage> DicImages;

        public GltfPreparedModel(string FilePath, GltfModelImportOptions Options, HashSet<string> SetResidentImages)
        {
            Scene = new GltfSceneData(FilePath, Options);
            IsolatedSceneTemplate = Scene.CreateSceneTemplate(true);
            DicImages = new Dictionary<int, GltfPreparedImage>();
            Dictionary<string, GltfPreparedImage> DicSources = new Dictionary<string, GltfPreparedImage>();
            foreach (Mesh SourceMesh in Scene.RenderMeshes())
            {
                foreach (MeshPrimitive Surface in SourceMesh.Primitives)
                {
                    GltfMeshData Geometry = Scene.GetMesh(Surface);
                    GltfMaterialData Material = Scene.GetMaterial(Surface.Material);
                    if (Options.UseRigidLighting && !Options.KeepMeshVertices && Scene.Root.LogicalAnimations.Count == 0 && Geometry.PreparedRigid == null
                        && Geometry.Joints == null && Surface.MorphTargetsCount == 0 && Geometry.Positions != null && Geometry.ListVertexIndex.Count > 0)
                    {
                        Geometry.PreparedRigid = new GltfModel.RigidGeometry(Surface, Geometry, Material, Material.UvOffset, true);
                    }
                    if (Geometry.Joints != null && Geometry.Positions != null && Geometry.ListVertexIndex.Count > 0 && Geometry.PreparedSkinned == null)
                    {
                        Geometry.PreparedSkinned = new GltfSkinnedGeometry(Surface, Geometry, Material, Material.UvOffset);
                    }
                    AddImage(Material.Texture, Options, SetResidentImages, DicSources);
                    if (Surface.Material != null && Options.LoadMaterialMaps)
                    {
                        System.Nullable<MaterialChannel> MetallicRoughness = Surface.Material.FindChannel("MetallicRoughness");
                        if (MetallicRoughness.HasValue)
                        {
                            AddImage(MetallicRoughness.Value.Texture, Options, SetResidentImages, DicSources);
                        }
                    }
                    if (Surface.Material != null && Options.LoadNormalMaps)
                    {
                        System.Nullable<MaterialChannel> Normal = Surface.Material.FindChannel("Normal");
                        if (Normal.HasValue)
                        {
                            AddImage(Normal.Value.Texture, Options, SetResidentImages, DicSources);
                        }
                    }
                    if (Surface.Material != null)
                    {
                        System.Nullable<MaterialChannel> Emissive = Surface.Material.FindChannel("Emissive");
                        if (Emissive.HasValue && !Emissive.Value.HasDefaultContent)
                        {
                            AddImage(Emissive.Value.Texture, Options, SetResidentImages, DicSources);
                        }
                    }
                }
            }
        }

        // Decodes a texture the model will ask for, once per image content: textures with the same picture share one GPU image.
        void AddImage(SharpGLTF.Schema2.Texture Source, GltfModelImportOptions Options, HashSet<string> SetResidentImages, Dictionary<string, GltfPreparedImage> DicSources)
        {
            if (Source == null || Source.PrimaryImage == null || DicImages.ContainsKey(Source.LogicalIndex))
            {
                return;
            }

            ReadOnlyMemory<byte> Data = Source.PrimaryImage.Content.Content;
            string Key = GltfImageCache.GetKey(Data, Options.ColorProcessing, Options.AlphaCoverageReference);
            if (!DicSources.TryGetValue(Key, out GltfPreparedImage Image))
            {
                string Name = Source.Name;
                if (string.IsNullOrWhiteSpace(Name))
                {
                    Name = "Texture " + Source.LogicalIndex.ToString();
                }

                Image = new GltfPreparedImage(Key, Name, Data, Options.ColorProcessing, Options.AlphaCoverageReference, SetResidentImages.Contains(Key));
                DicSources.Add(Key, Image);
            }
            DicImages.Add(Source.LogicalIndex, Image);
        }
    }

    // A picture decoded away from the GPU, so any thread can prepare it.
    public sealed class GltfPreparedImage
    {
        internal readonly string Key;
        public readonly string Name;
        internal readonly byte[] ArrayPixels;
        internal readonly int Width;
        internal readonly int Height;
        internal readonly bool Transparent;
        internal readonly bool Black;
        // The mip levels under ArrayPixels, built while the model prepares.
        internal readonly List<byte[]> ListMipPixels;

        public GltfPreparedImage(string Key, string Name, ReadOnlyMemory<byte> Source, GltfImage.ColorProcessings ColorProcessing, float AlphaCoverageReference, bool Resident)
        {
            this.Key = Key;
            this.Name = Name;
            if (Resident)
            {
                return;
            }
            using MemoryStream Stream = new MemoryStream(Source.ToArray(), false);
            ArrayPixels = Texture2D.DecodeImage(Stream, out Width, out Height);
            GltfImage.ProcessPixels(ArrayPixels, ColorProcessing, out Transparent, out Black);
            ListMipPixels = TextureMipChain.GetLevels(ArrayPixels, Width, Height, ColorProcessing == GltfImage.ColorProcessings.Premultiplied, AlphaCoverageReference);
        }
    }

    // A texture UploadImages fills over several frames, and the first of its rows still to send.
    public sealed class GltfImageUpload
    {
        public readonly Texture2D Texture;
        public int NextRow;

        public GltfImageUpload(GraphicsDevice Device, GltfPreparedImage Source)
        {
            Texture = new Texture2D(Device, Source.Width, Source.Height, true, SurfaceFormat.Color);
        }
    }

    public sealed class GltfImageCache : IDisposable
    {
        private readonly GraphicsDevice Device;
        private readonly Dictionary<string, GltfImage> DicImages;
        // The images UploadImages is sending. Several models can send theirs over the same frames, so each image keeps its own progress.
        private readonly Dictionary<string, GltfImageUpload> DicUploadByKey;

        public GltfImageCache(GraphicsDevice Device)
        {
            this.Device = Device;
            DicImages = new Dictionary<string, GltfImage>();
            DicUploadByKey = new Dictionary<string, GltfImageUpload>();
        }

        public GltfImage GetImage(ReadOnlyMemory<byte> Source, string ImageName, GltfImage.ColorProcessings ColorProcessing, float AlphaCoverageReference)
        {
            string Key = GetKey(Source, ColorProcessing, AlphaCoverageReference);
            if (!DicImages.TryGetValue(Key, out GltfImage SharedImage))
            {
                SharedImage = new GltfImage(Device, Source.ToArray(), ImageName, ColorProcessing, AlphaCoverageReference);
                DicImages.Add(Key, SharedImage);
            }
            return SharedImage;
        }

        // The same picture decoded with another alpha convention or coverage reference is another GPU image.
        internal static string GetKey(ReadOnlyMemory<byte> Source, GltfImage.ColorProcessings ColorProcessing, float AlphaCoverageReference)
        {
            using (IncrementalHash Hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256))
            {
                Hash.AppendData(Source.ToArray());
                string Processing = ColorProcessing.ToString();
                if (AlphaCoverageReference > 0f)
                {
                    Processing += "Coverage" + AlphaCoverageReference.ToString(System.Globalization.CultureInfo.InvariantCulture);
                }

                return Processing + BitConverter.ToString(Hash.GetHashAndReset()).Replace("-", string.Empty);
            }
        }

        public HashSet<string> GetResidentKeys()
        {
            return new HashSet<string>(DicImages.Keys);
        }

        // Whether every image of the prepared model is on the GPU, so creating the model uploads none.
        public bool HoldsImages(GltfPreparedModel PreparedModel)
        {
            foreach (GltfPreparedImage PreparedImage in PreparedModel.DicImages.Values)
            {
                if (!DicImages.ContainsKey(PreparedImage.Key))
                {
                    return false;
                }
            }

            return true;
        }

        // Sends the prepared model's missing images to the GPU, a band of rows at a time, until about ByteBudget bytes went out. Called
        // once per frame, a model with large textures spreads its uploads over several frames instead of stalling one.
        public void UploadImages(GltfPreparedModel PreparedModel, int ByteBudget)
        {
            int Budget = ByteBudget;
            foreach (GltfPreparedImage PreparedImage in PreparedModel.DicImages.Values)
            {
                if (DicImages.ContainsKey(PreparedImage.Key))
                {
                    continue;
                }

                if (Budget <= 0)
                {
                    return;
                }

                if (!DicUploadByKey.TryGetValue(PreparedImage.Key, out GltfImageUpload ImageUpload))
                {
                    ImageUpload = new GltfImageUpload(Device, PreparedImage);
                    DicUploadByKey.Add(PreparedImage.Key, ImageUpload);
                }

                int RowBytes = PreparedImage.Width * 4;
                int Rows = Math.Min(PreparedImage.Height - ImageUpload.NextRow, Math.Max(1, Budget / RowBytes));
                Microsoft.Xna.Framework.Rectangle Band = new Microsoft.Xna.Framework.Rectangle(0, ImageUpload.NextRow, PreparedImage.Width, Rows);
                ImageUpload.Texture.SetData(0, Band, PreparedImage.ArrayPixels, ImageUpload.NextRow * RowBytes, Rows * RowBytes);
                ImageUpload.NextRow += Rows;
                Budget -= Rows * RowBytes;
                if (ImageUpload.NextRow < PreparedImage.Height)
                {
                    return;
                }

                // The smaller levels add a third of the first level's bytes. They go out with its last band.
                GltfImage.SetMipLevels(ImageUpload.Texture, PreparedImage.ListMipPixels);
                DicImages.Add(PreparedImage.Key, new GltfImage(ImageUpload.Texture, PreparedImage));
                DicUploadByKey.Remove(PreparedImage.Key);
            }
        }

        internal GltfImage GetImage(GltfPreparedImage Source, string ImageName)
        {
            if (!DicImages.TryGetValue(Source.Key, out GltfImage SharedImage))
            {
                SharedImage = new GltfImage(Device, Source, ImageName);
                DicImages.Add(Source.Key, SharedImage);
            }
            return SharedImage;
        }

        // Gives back the images no model shows any more. An image prepared for a model that isn't created yet counts as unused, and one prepared as
        // resident isn't decoded, so call this only while no model is being prepared.
        public void ReleaseUnusedImages()
        {
            List<string> ListUnusedKey = new List<string>();
            foreach (KeyValuePair<string, GltfImage> ImageEntry in DicImages)
            {
                if (ImageEntry.Value.ModelCount == 0)
                {
                    ListUnusedKey.Add(ImageEntry.Key);
                }
            }

            foreach (string UnusedKey in ListUnusedKey)
            {
                DicImages[UnusedKey].Texture.Dispose();
                DicImages.Remove(UnusedKey);
            }

            // An image half sent belongs to a model that won't be created.
            DisposeUploads();
        }

        public void Dispose()
        {
            foreach (GltfImage SharedImage in DicImages.Values)
            {
                SharedImage.Texture.Dispose();
            }
            DicImages.Clear();
            DisposeUploads();
        }

        private void DisposeUploads()
        {
            foreach (GltfImageUpload ImageUpload in DicUploadByKey.Values)
            {
                ImageUpload.Texture.Dispose();
            }

            DicUploadByKey.Clear();
        }
    }

    public sealed class GltfImage
    {
        public enum ColorProcessings { Straight, Premultiplied, ClearTransparent }

        public readonly Texture2D Texture;
        public readonly bool HasTransparency;
        public readonly bool IsBlack;
        // How many times the models that share the image took it and did not give it back.
        public int ModelCount;

        public GltfImage(GraphicsDevice Device, byte[] ArrayImage, string ImageName, ColorProcessings ColorProcessing, float AlphaCoverageReference)
        {
            using MemoryStream Stream = new MemoryStream(ArrayImage, false);
            int Width;
            int Height;
            byte[] ArrayPixels = Texture2D.DecodeImage(Stream, out Width, out Height);
            ProcessPixels(ArrayPixels, ColorProcessing, out HasTransparency, out IsBlack);
            Texture = new Texture2D(Device, Width, Height, true, SurfaceFormat.Color);
            Texture.SetData(ArrayPixels);
            SetMipLevels(Texture, TextureMipChain.GetLevels(ArrayPixels, Width, Height, ColorProcessing == ColorProcessings.Premultiplied, AlphaCoverageReference));
            Texture.Name = ImageName;
        }

        // A prepared image whose texture UploadImages already filled.
        internal GltfImage(Texture2D Texture, GltfPreparedImage Source)
        {
            this.Texture = Texture;
            Texture.Name = Source.Name;
            HasTransparency = Source.Transparent;
            IsBlack = Source.Black;
        }

        public GltfImage(GraphicsDevice Device, GltfPreparedImage Source, string ImageName)
        {
            Texture = new Texture2D(Device, Source.Width, Source.Height, true, SurfaceFormat.Color);
            Texture.SetData(Source.ArrayPixels);
            SetMipLevels(Texture, Source.ListMipPixels);
            Texture.Name = ImageName;
            HasTransparency = Source.Transparent;
            IsBlack = Source.Black;
        }

        // Fills the texture's levels after the first one.
        internal static void SetMipLevels(Texture2D Texture, List<byte[]> ListMipPixels)
        {
            for (int L = 0; L < ListMipPixels.Count; L++)
            {
                Texture.SetData(L + 1, null, ListMipPixels[L], 0, ListMipPixels[L].Length);
            }
        }

        internal static void ProcessPixels(byte[] ArrayPixels, ColorProcessings ColorProcessing, out bool Transparent, out bool Black)
        {
            Transparent = false;
            Black = true;
            for (int P = 3; P < ArrayPixels.Length; P += 4)
            {
                Transparent |= ArrayPixels[P] != 255;
                Black &= ArrayPixels[P] == 0 || (ArrayPixels[P - 3] | ArrayPixels[P - 2] | ArrayPixels[P - 1]) == 0;
            }
            if (ColorProcessing == ColorProcessings.Premultiplied)
            {
                DefaultColorProcessors.PremultiplyAlpha(ArrayPixels);
            }
            else if (ColorProcessing == ColorProcessings.ClearTransparent)
            {
                DefaultColorProcessors.ZeroTransparentPixels(ArrayPixels);
            }
        }
    }
}
