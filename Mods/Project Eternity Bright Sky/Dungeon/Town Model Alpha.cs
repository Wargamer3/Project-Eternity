using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Memory;
using SharpGLTF.Schema2;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a town's or a house's parts leave out of their pictures: LoadMapObject gives the frames of a part's first level of detail an alpha
    /// reference of 0x40, half of the PS2's full opacity, which only a frame's own code changes. A picture that is either there or not is cut at
    /// that reference, as a frame with the code a40 is; one that fades keeps blending, without its texels under the reference.
    /// </summary>
    public static class TownModelAlpha
    {
        private enum PictureKinds { Whole, Cut, Faded, Faint }

        private const float Reference = 0.5f;
        private const int ReferenceByte = 128;
        private const int TexelSize = 4;
        private const int AlphaByte = 3;
        private const char MaterialCodeSeparator = '@';
        private const string ReferenceMark = "aref";
        private const string SourceFlagsName = "rsm";
        private const string SourceReferenceName = "alphaReference";
        private const string ColorAttributeName = "COLOR_0";
        private const string BaseColorName = "BaseColor";

        /// <summary>
        /// The pictures read before, by what they hold: the parts of a town share most of theirs.
        /// </summary>
        private static readonly Dictionary<string, PictureKinds> DicKindByPicture = new Dictionary<string, PictureKinds>();

        /// <summary>
        /// Before the engine builds the first level of detail of a part.
        /// </summary>
        public static void Prepare(GraphicsDevice g, ModelRoot Root)
        {
            HashSet<int> SetFadedMaterial = GetFadedMaterials(Root);
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                MaterialChannel? Channel = ActiveMaterial.FindChannel(BaseColorName);
                if (!BrightSkyModelMetadata.IsBlendedWithDepth(ActiveMaterial) || HasOwnReference(ActiveMaterial) || !Channel.HasValue || Channel.Value.Texture == null
                    || Channel.Value.Texture.PrimaryImage == null)
                {
                    continue;
                }

                Image Picture = Channel.Value.Texture.PrimaryImage;
                PictureKinds Kind = GetKind(g, Picture);
                if (Kind == PictureKinds.Cut && Channel.Value.Color.W >= 1f && !SetFadedMaterial.Contains(ActiveMaterial.LogicalIndex))
                {
                    ActiveMaterial.Alpha = AlphaMode.MASK;
                    ActiveMaterial.AlphaCutoff = Reference;
                }
                else if (Kind == PictureKinds.Faint && !IsWornWithOwnReference(Root, Picture))
                {
                    DropFaintTexels(g, Picture);
                }
            }
        }

        /// <summary>
        /// The materials worn by points that fade themselves.
        /// </summary>
        private static HashSet<int> GetFadedMaterials(ModelRoot Root)
        {
            HashSet<int> SetFadedMaterial = new HashSet<int>();
            foreach (Mesh ActiveMesh in Root.LogicalMeshes)
            {
                foreach (MeshPrimitive ActivePrimitive in ActiveMesh.Primitives)
                {
                    Accessor ColorAccessor = ActivePrimitive.GetVertexAccessor(ColorAttributeName);
                    if (ActivePrimitive.Material == null || ColorAccessor == null || ColorAccessor.Dimensions != DimensionType.VEC4)
                    {
                        continue;
                    }

                    foreach (System.Numerics.Vector4 ActiveColor in ColorAccessor.AsVector4Array())
                    {
                        if (ActiveColor.W < 1f)
                        {
                            SetFadedMaterial.Add(ActivePrimitive.Material.LogicalIndex);
                            break;
                        }
                    }
                }
            }

            return SetFadedMaterial;
        }

        /// <summary>
        /// Whether the frame's name gives the reference (aXX).
        /// </summary>
        private static bool HasOwnReference(Material ActiveMaterial)
        {
            JsonObject Extras = ActiveMaterial.Extras as JsonObject;
            if (Extras != null)
            {
                JsonObject SourceFlags = Extras[SourceFlagsName] as JsonObject;
                if (SourceFlags != null && SourceFlags[SourceReferenceName] != null)
                {
                    return true;
                }
            }

            if (ActiveMaterial.Name == null)
            {
                return false;
            }

            int CodeStart = ActiveMaterial.Name.IndexOf(MaterialCodeSeparator);
            return CodeStart >= 0 && ActiveMaterial.Name.IndexOf(ReferenceMark, CodeStart, StringComparison.Ordinal) >= 0;
        }

        private static bool IsWornWithOwnReference(ModelRoot Root, Image Picture)
        {
            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                MaterialChannel? Channel = ActiveMaterial.FindChannel(BaseColorName);
                if (ActiveMaterial.Alpha != AlphaMode.MASK && HasOwnReference(ActiveMaterial) && Channel.HasValue && Channel.Value.Texture != null
                    && Channel.Value.Texture.PrimaryImage == Picture)
                {
                    return true;
                }
            }

            return false;
        }

        private static PictureKinds GetKind(GraphicsDevice g, Image Picture)
        {
            string Key;
            using (MD5 Hash = MD5.Create())
            {
                Key = BitConverter.ToString(Hash.ComputeHash(Picture.Content.Content.ToArray()));
            }

            PictureKinds Kind;
            if (DicKindByPicture.TryGetValue(Key, out Kind))
            {
                return Kind;
            }

            Texture2D PictureTexture = Load(g, Picture);
            byte[] ArrayPixel = new byte[PictureTexture.Width * PictureTexture.Height * TexelSize];
            PictureTexture.GetData(ArrayPixel);
            PictureTexture.Dispose();
            Kind = GetKind(ArrayPixel);
            DicKindByPicture.Add(Key, Kind);
            return Kind;
        }

        private static PictureKinds GetKind(byte[] ArrayPixel)
        {
            PictureKinds Kind = PictureKinds.Whole;
            for (int P = AlphaByte; P < ArrayPixel.Length; P += TexelSize)
            {
                byte Alpha = ArrayPixel[P];
                if (Alpha == 0)
                {
                    if (Kind == PictureKinds.Whole)
                    {
                        Kind = PictureKinds.Cut;
                    }
                }
                else if (Alpha < ReferenceByte)
                {
                    return PictureKinds.Faint;
                }
                else if (Alpha < byte.MaxValue)
                {
                    Kind = PictureKinds.Faded;
                }
            }

            return Kind;
        }

        private static void DropFaintTexels(GraphicsDevice g, Image Picture)
        {
            Texture2D PictureTexture = Load(g, Picture);
            byte[] ArrayPixel = new byte[PictureTexture.Width * PictureTexture.Height * TexelSize];
            PictureTexture.GetData(ArrayPixel);
            for (int P = AlphaByte; P < ArrayPixel.Length; P += TexelSize)
            {
                if (ArrayPixel[P] < ReferenceByte)
                {
                    ArrayPixel[P] = 0;
                }
            }

            PictureTexture.SetData(ArrayPixel);
            using (MemoryStream PictureStream = new MemoryStream())
            {
                PictureTexture.SaveAsPng(PictureStream, PictureTexture.Width, PictureTexture.Height);
                Picture.Content = new MemoryImage(PictureStream.ToArray());
            }

            PictureTexture.Dispose();
        }

        private static Texture2D Load(GraphicsDevice g, Image Picture)
        {
            using (Stream PictureStream = Picture.Content.Open())
            {
                return Texture2D.FromStream(g, PictureStream);
            }
        }
    }
}
