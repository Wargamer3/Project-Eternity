using System;
using ProjectEternity.Core;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Rendering;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BookCovers
    {

        private static readonly Lazy<Cover[]> ArrayCover = new Lazy<Cover[]>(LoadCovers);
        public sealed class Cover
        {
            public string Name { get; set; }
            public string Model { get; set; }
            public string Folder { get; set; }
            public bool UseEmbeddedArtwork { get; set; }

            public string SurfacePath(int Surface)
            {
                return Path.Combine(Folder, "Surface " + (Surface + 1).ToString("00", CultureInfo.InvariantCulture) + ".png");
            }
        }
        public static IReadOnlyList<Cover> Available => ArrayCover.Value;

        private static Cover[] LoadCovers()
        {
            string CoverFolder = Path.Combine("Sorcerer Street", "Book Covers");
            string ContentFolder = ContentPaths.GetReadPath("Content");
            string ArtworkRoot = Path.GetFullPath(Path.Combine(ContentFolder, CoverFolder));
            string[] ArrayPreviewPath = Directory.GetFiles(ArtworkRoot, "Surface 11.png", SearchOption.AllDirectories);
            Array.Sort(ArrayPreviewPath, StringComparer.Ordinal);
            List<Cover> ListCover = new List<Cover>();
            foreach (string PreviewPath in ArrayPreviewPath)
            {
                string ArtworkFolder = Path.GetDirectoryName(PreviewPath);
                string CoverId = ArtworkFolder.Substring(ArtworkRoot.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                ListCover.Add(new Cover
                {
                    Name = "Cover " + Path.GetFileName(ArtworkFolder),
                    Model = CoverId,
                    Folder = Path.Combine(CoverFolder, CoverId),
                    UseEmbeddedArtwork = ListCover.Count == 0,
                });
            }
            return ListCover.ToArray();
        }

        public static Cover GetCover(string BookModel)
        {
            return ArrayCover.Value[GetSelectedIndex(BookModel)];
        }

        public static int GetSelectedIndex(string BookModel)
        {
            Cover[] ArrayDefinition = ArrayCover.Value;
            for (int D = 0; D < ArrayDefinition.Length; D++)
            {
                if (ArrayDefinition[D].Model == BookModel)
                {
                    return D;
                }
            }
            return 0;
        }

        public static void Select(CardBook Book, int CoverNumber)
        {
            Book.BookModel = Available[CoverNumber - 1].Model;
            Book.LastModification = DateTime.UtcNow;
        }

        public const int SurfaceCount = 11;

        public static string SurfaceName(int Surface)
        {
            return "Book Surface " + (Surface + 1).ToString("00", CultureInfo.InvariantCulture);
        }
    }

    /// <summary>One presentation's cover textures. Only textures decoded by this session are owned here.</summary>
    public sealed class BookCoverBinding : IDisposable
    {
        private readonly Dictionary<string, Texture2D> DicBinding;
        private readonly List<Texture2D> ListOwnedTexture;
        private bool Disposed;
        public BookCovers.Cover Cover { get; }
        public IReadOnlyDictionary<string, Texture2D> Textures { get; }
        public int OwnedTextureCount => ListOwnedTexture.Count;

        public BookCoverBinding(GraphicsDevice Device, CardBook Book, string ContentRoot = "Content")
        {
            DicBinding = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            ListOwnedTexture = new List<Texture2D>();
            Cover = BookCovers.GetCover(Book.BookModel);
            Textures = new ReadOnlyDictionary<string, Texture2D>(DicBinding);
            if (!Cover.UseEmbeddedArtwork)
            {
                Dictionary<string, Texture2D> DicTextureByHash = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
                for (int S = 0; S < BookCovers.SurfaceCount; S++)
                {
                    byte[] ArrayImageByte = File.ReadAllBytes(ProjectEternity.Core.ContentPaths.GetReadPath(Path.Combine(ContentRoot, Cover.SurfacePath(S))));
                    string Hash;
                    using (SHA256 Digest = SHA256.Create())
                    {
                        Hash = BitConverter.ToString(Digest.ComputeHash(ArrayImageByte)).Replace("-", string.Empty);
                    }
                    if (!DicTextureByHash.TryGetValue(Hash, out Texture2D Texture))
                    {
                        using MemoryStream Stream = new MemoryStream(ArrayImageByte, false);
                        Texture = Texture2D.FromStream(Device, Stream);
                        Texture.Name = Cover.Name + " " + BookCovers.SurfaceName(S);
                        DicTextureByHash.Add(Hash, Texture);
                        ListOwnedTexture.Add(Texture);
                    }
                    DicBinding.Add(BookCovers.SurfaceName(S), Texture);
                }
            }
        }

        // The first cover keeps the artwork embedded in the model, so its surfaces have no texture here.
        public bool HasSurfaceTexture(int Surface)
        {
            return DicBinding.ContainsKey(BookCovers.SurfaceName(Surface));
        }

        public Texture2D GetSurfaceTexture(int Surface)
        {
            return DicBinding[BookCovers.SurfaceName(Surface)];
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }
            Disposed = true;
            foreach (Texture2D OwnedTexture in ListOwnedTexture)
            {
                OwnedTexture.Dispose();
            }
            ListOwnedTexture.Clear();
            DicBinding.Clear();
        }
    }
}
