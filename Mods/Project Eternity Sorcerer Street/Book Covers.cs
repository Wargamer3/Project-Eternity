using System;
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

        private static readonly Lazy<Cover[]> ArrayCover;
        public sealed class Cover
        {
            public string Name { get; set; }
            public string Model { get; set; }
            public string Folder { get; set; }
            public bool UseEmbeddedArtwork { get; set; }

            public string SurfacePath(int Surface)
            {
                if (Surface < 0 || Surface >= 11)
                {
                    throw new ArgumentOutOfRangeException(nameof(Surface));
                }
                return Path.Combine(Folder, "Surface " + (Surface + 1).ToString("00", CultureInfo.InvariantCulture) + ".png");
            }
        }
        public static IReadOnlyList<Cover> Available => ArrayCover.Value;

        static BookCovers()
        {
            ArrayCover = new Lazy<Cover[]>(LoadCovers);
        }


        private static Cover[] LoadCovers()
        {
            string CatalogPath = Path.Combine("Content", "Sorcerer Street", "Book Covers.json");
            Cover[] ArrayDefinition = System.Text.Json.JsonSerializer.Deserialize<Cover[]>(File.ReadAllText(ProjectEternity.Core.ContentPaths.GetReadPath(CatalogPath)));
            if (ArrayDefinition == null || ArrayDefinition.Length == 0)
            {
                throw new InvalidDataException("The book cover catalog is empty.");
            }
            return ArrayDefinition;
        }

        public static Cover Resolve(string BookModel)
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
            if (Book == null)
            {
                throw new ArgumentNullException(nameof(Book));
            }
            if (CoverNumber < 1 || CoverNumber > Available.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(CoverNumber));
            }
            Book.BookModel = Available[CoverNumber - 1].Model;
            Book.LastModification = DateTime.UtcNow;
        }

        public static string MaterialName(int Surface)
        {
            if (Surface < 0 || Surface >= 11)
            {
                throw new ArgumentOutOfRangeException(nameof(Surface));
            }
            return "book_001_" + (Surface + 1).ToString("00", CultureInfo.InvariantCulture) + ".png";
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
            if (Device == null)
            {
                throw new ArgumentNullException(nameof(Device));
            }
            if (Book == null)
            {
                throw new ArgumentNullException(nameof(Book));
            }
            Cover = BookCovers.Resolve(Book.BookModel);
            Textures = new ReadOnlyDictionary<string, Texture2D>(DicBinding);
            try
            {
                if (!Cover.UseEmbeddedArtwork)
                {
                    Dictionary<string, Texture2D> DicTextureByHash = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
                    for (int S = 0; S < 11; S++)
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
                            Texture.Name = Cover.Name + " " + BookCovers.MaterialName(S);
                            DicTextureByHash.Add(Hash, Texture);
                            ListOwnedTexture.Add(Texture);
                        }
                        DicBinding.Add(BookCovers.MaterialName(S), Texture);
                    }
                }
                // Take a snapshot so changing a book later cannot mutate an animation already in progress.
                foreach (KeyValuePair<string, Texture2D> Override in Book.EffectTextures)
                {
                    if (Override.Value == null || Override.Value.IsDisposed || Override.Value.GraphicsDevice != Device)
                    {
                        throw new ArgumentException("Book texture overrides must be live textures on the presentation graphics device.", nameof(Book));
                    }
                    DicBinding[Override.Key] = Override.Value;
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void Apply(IEffectTextureBindings Effect)
        {
            if (Disposed)
            {
                throw new ObjectDisposedException(nameof(BookCoverBinding));
            }
            if (Effect == null)
            {
                throw new ArgumentNullException(nameof(Effect));
            }
            foreach (KeyValuePair<string, Texture2D> Texture in DicBinding)
            {
                Effect.BindMaterialTexture(Texture.Key, Texture.Value);
            }
        }

        public void Dispose()
        {
            if (Disposed)
            {
                return;
            }
            Disposed = true;
            foreach (Texture2D Texture in ListOwnedTexture)
            {
                Texture.Dispose();
            }
            ListOwnedTexture.Clear();
            DicBinding.Clear();
        }
    }
}
