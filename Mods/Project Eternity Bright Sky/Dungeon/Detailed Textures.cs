using System;
using System.IO;
using System.Collections.Generic;
using System.Security.Cryptography;
using Microsoft.Xna.Framework.Graphics;
using SharpGLTF.Schema2;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Larger and sharper pictures for the maps, worn over the game's own: a PNG named after the MD5 of the picture it stands for. The models keep the game's
    /// pictures, so that without the folder everything is as it was. A picture is read once for all the models that wear it.
    /// </summary>
    public class DetailedTextures
    {
        private const string FileExtension = ".png";

        /// <summary>
        /// Where the pictures are. A folder that is not there turns them off.
        /// </summary>
        public static string FolderPath = "Content/Bright Sky/Detailed Textures/";

        /// <summary>
        /// By name and least opacity drawn; null for a picture that has no larger one.
        /// </summary>
        private readonly Dictionary<string, Texture2D> DicTextureByName;

        public DetailedTextures()
        {
            DicTextureByName = new Dictionary<string, Texture2D>();
        }

        /// <summary>
        /// The path of the picture that stands for Original, or an empty string.
        /// </summary>
        public static string GetFilePath(Image Original)
        {
            if (Original == null || !Directory.Exists(FolderPath))
            {
                return string.Empty;
            }

            string FilePath = FolderPath + GetName(Original) + FileExtension;
            if (!File.Exists(FilePath))
            {
                return string.Empty;
            }

            return FilePath;
        }

        private static string GetName(Image Original)
        {
            using (MD5 Hasher = MD5.Create())
            {
                return BitConverter.ToString(Hasher.ComputeHash(Original.Content.Content.ToArray())).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        /// <summary>
        /// The larger picture of each material of Root that has one.
        /// </summary>
        public Dictionary<int, Texture2D> GetTextures(GraphicsDevice g, ModelRoot Root)
        {
            Dictionary<int, Texture2D> DicTexture = new Dictionary<int, Texture2D>();
            if (!Directory.Exists(FolderPath))
            {
                return DicTexture;
            }

            foreach (Material ActiveMaterial in Root.LogicalMaterials)
            {
                int TextureIndex = DungeonMapTextures.GetBaseColorTexture(ActiveMaterial);
                if (TextureIndex < 0 || Root.LogicalTextures[TextureIndex].PrimaryImage == null)
                {
                    continue;
                }

                Texture2D DetailedTexture = GetTexture(g, Root.LogicalTextures[TextureIndex].PrimaryImage, CutoutTextureLevels.GetReference(ActiveMaterial));
                if (DetailedTexture != null)
                {
                    DicTexture.Add(ActiveMaterial.LogicalIndex, DetailedTexture);
                }
            }

            return DicTexture;
        }

        private Texture2D GetTexture(GraphicsDevice g, Image Original, int Reference)
        {
            string Name = GetName(Original);
            string Key = Name + "|" + Reference;
            Texture2D DetailedTexture;
            if (DicTextureByName.TryGetValue(Key, out DetailedTexture))
            {
                return DetailedTexture;
            }

            string FilePath = FolderPath + Name + FileExtension;
            if (File.Exists(FilePath))
            {
                GltfImage DetailedImage = new GltfImage(g, File.ReadAllBytes(FilePath), Name, GltfImage.ColorProcessings.Premultiplied, 0f);
                DetailedTexture = DetailedImage.Texture;
                if (Reference > 0 && DetailedImage.HasTransparency)
                {
                    CutoutTextureLevels.SetLevels(DetailedTexture, Reference);
                }
            }

            DicTextureByName.Add(Key, DetailedTexture);
            return DetailedTexture;
        }

        public void Clear()
        {
            foreach (Texture2D ActiveTexture in DicTextureByName.Values)
            {
                if (ActiveTexture != null)
                {
                    ActiveTexture.Dispose();
                }
            }

            DicTextureByName.Clear();
        }
    }
}
