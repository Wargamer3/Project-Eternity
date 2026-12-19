using System;
using ProjectEternity.Core;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework.Content;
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
                return Folder + "/Surface " + (Surface + 1).ToString("00", CultureInfo.InvariantCulture);
            }
        }
        public static IReadOnlyList<Cover> Available => ArrayCover.Value;

        private static Cover[] LoadCovers()
        {
            string CoverFolder = Path.Combine("Sorcerer Street", "Book Covers");
            string ContentFolder = ContentPaths.GetReadPath("Content");
            string ArtworkRoot = Path.GetFullPath(Path.Combine(ContentFolder, CoverFolder));
            string[] ArrayPreviewPath = Directory.GetFiles(ArtworkRoot, "Surface 11.xnb", SearchOption.AllDirectories);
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
                    Folder = "Sorcerer Street/Book Covers/" + CoverId,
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

    public sealed class BookCoverBinding
    {
        private readonly Dictionary<string, Texture2D> DicBinding;
        public BookCovers.Cover Cover { get; }
        public IReadOnlyDictionary<string, Texture2D> Textures { get; }

        public BookCoverBinding(ContentManager Content, CardBook Book)
        {
            DicBinding = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            Cover = BookCovers.GetCover(Book.BookModel);
            Textures = new ReadOnlyDictionary<string, Texture2D>(DicBinding);
            if (!Cover.UseEmbeddedArtwork)
            {
                for (int S = 0; S < BookCovers.SurfaceCount; S++)
                {
                    DicBinding.Add(BookCovers.SurfaceName(S), Content.Load<Texture2D>(Cover.SurfacePath(S)));
                }
            }
        }

        public bool HasSurfaceTexture(int Surface)
        {
            return DicBinding.ContainsKey(BookCovers.SurfaceName(Surface));
        }

        public Texture2D GetSurfaceTexture(int Surface)
        {
            return DicBinding[BookCovers.SurfaceName(Surface)];
        }
    }
}
