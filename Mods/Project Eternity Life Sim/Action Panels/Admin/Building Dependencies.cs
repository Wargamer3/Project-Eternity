using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The files a building needs besides its own pieces, as paths under the game folder with forward slashes: the models, the buffers
    // and images a glTF model names beside it, the fire and smoke animations its pieces play and the sounds they loop. Also the catalog
    // names the build catalog does not know. Only files under Content are packaged and imported; a model elsewhere is listed apart.
    sealed class BuildingDependencies
    {
        const string ContentFolder = "Content/";
        const uint GlbMagic = 0x46546C67;
        const uint GlbJsonChunk = 0x4E4F534A;

        // Every file under Content, in the order the pieces name them.
        public readonly List<string> ListFiles;
        public readonly List<string> ListModelFiles;
        public readonly List<string> ListPresent;
        // Absent here but held by the package being previewed or imported.
        public readonly List<string> ListPackaged;
        public readonly List<string> ListMissing;
        public readonly List<string> ListOutsideContent;
        public readonly List<string> ListUnknownNames;
        readonly Dictionary<string, int> DicPieceCountByFile;

        public BuildingDependencies()
        {
            ListFiles = new List<string>();
            ListModelFiles = new List<string>();
            ListPresent = new List<string>();
            ListPackaged = new List<string>();
            ListMissing = new List<string>();
            ListOutsideContent = new List<string>();
            ListUnknownNames = new List<string>();
            DicPieceCountByFile = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        }

        // The dependencies of the pieces, checked against the files of this game.
        public static BuildingDependencies GetLocalDependencies(IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            BuildingDependencies Dependencies = new BuildingDependencies();
            Dependencies.AddPieces(Buildings, Furniture);
            Dependencies.AddLocalModelResources();
            Dependencies.SortByPresence(new List<string>());
            return Dependencies;
        }

        // The path under the game folder with forward slashes. An absolute path under the game folder becomes relative; a path elsewhere
        // stays absolute or starts with "..".
        public static string GetRelativePath(string FilePath)
        {
            string FullPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, FilePath));
            return Path.GetRelativePath(AppContext.BaseDirectory, FullPath).Replace('\\', '/');
        }

        public static bool IsInContent(string RelativePath)
        {
            return !Path.IsPathRooted(RelativePath) && RelativePath.StartsWith(ContentFolder, StringComparison.OrdinalIgnoreCase);
        }

        public static string GetLocalPath(string RelativePath)
        {
            return Path.Combine(AppContext.BaseDirectory, RelativePath);
        }

        // The fire animation the piece's catalog item plays, or null.
        public static string GetFireAnimation(FurnitureItem Furnishing)
        {
            CatalogItem Card = BuildCatalog.Find(Furnishing.Interaction);
            if (Card == null)
            {
                return null;
            }
            return Card.FireAnimation;
        }

        // Whether the model is a glTF file, whose buffers and images may be files beside it.
        public static bool IsGltf(string ModelFile)
        {
            string Extension = Path.GetExtension(ModelFile);
            return string.Equals(Extension, ".gltf", StringComparison.OrdinalIgnoreCase) || string.Equals(Extension, ".glb", StringComparison.OrdinalIgnoreCase);
        }

        public static bool ContainsPath(List<string> ListPaths, string RelativePath)
        {
            foreach (string KnownPath in ListPaths)
            {
                if (string.Equals(KnownPath, RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        public void AddPieces(IList<BuildingItem> Buildings, IList<FurnitureItem> Furniture)
        {
            foreach (BuildingItem Building in Buildings)
            {
                AddPieceFile(Building.Model, true);
                AddEffect(ChimneySmoke.GetSmokeAnimation(Building.Model));
            }
            foreach (FurnitureItem Furnishing in Furniture)
            {
                AddPieceFile(Furnishing.Model, true);
                AddEffect(GetFireAnimation(Furnishing));
                AddEffect(ChimneySmoke.GetSmokeAnimation(Furnishing.Model));
                if (Furnishing.HasSound())
                {
                    AddPieceFile(Furnishing.SoundFile, false);
                }
                bool IsNamedProp = Furnishing.Kind != BoxKind.DoorLeaf && !string.IsNullOrEmpty(Furnishing.Interaction);
                if (IsNamedProp && BuildCatalog.Find(Furnishing.Interaction) == null && !ListUnknownNames.Contains(Furnishing.Interaction))
                {
                    ListUnknownNames.Add(Furnishing.Interaction);
                }
            }
        }

        // Adds the buffers and images named by each glTF model of this game. Models found only in a package are read by the package.
        public void AddLocalModelResources()
        {
            foreach (string ModelFile in ListModelFiles)
            {
                string LocalFile = GetLocalPath(ModelFile);
                if (IsGltf(ModelFile) && File.Exists(LocalFile))
                {
                    using (FileStream ModelStream = File.OpenRead(LocalFile))
                    {
                        AddModelResources(ModelFile, ModelStream);
                    }
                }
            }
        }

        // Adds the files a .gltf or .glb model names by URI, relative to the model's folder. Embedded data URIs need no file.
        public void AddModelResources(string ModelFile, Stream ModelStream)
        {
            byte[] ArrayJson = GetGltfJson(ModelFile, ModelStream);
            if (ArrayJson.Length == 0)
            {
                return;
            }
            string ModelFolder = Path.GetDirectoryName(ModelFile);
            using (MemoryStream JsonStream = new MemoryStream(ArrayJson))
            {
                using (JsonDocument Document = JsonDocument.Parse(JsonStream))
                {
                    AddResourceUris(Document.RootElement, "buffers", ModelFolder);
                    AddResourceUris(Document.RootElement, "images", ModelFolder);
                }
            }
        }

        // Splits the files into those this game has, those the package holds and those found nowhere.
        public void SortByPresence(List<string> ListPackageFiles)
        {
            ListPresent.Clear();
            ListPackaged.Clear();
            ListMissing.Clear();
            foreach (string DependencyFile in ListFiles)
            {
                if (File.Exists(GetLocalPath(DependencyFile)))
                {
                    ListPresent.Add(DependencyFile);
                }
                else if (ContainsPath(ListPackageFiles, DependencyFile))
                {
                    ListPackaged.Add(DependencyFile);
                }
                else
                {
                    ListMissing.Add(DependencyFile);
                }
            }
            ListPresent.Sort(StringComparer.OrdinalIgnoreCase);
            ListPackaged.Sort(StringComparer.OrdinalIgnoreCase);
            ListMissing.Sort(StringComparer.OrdinalIgnoreCase);
        }

        public string GetSummary()
        {
            string Summary = ListFiles.Count + " files: " + ListPresent.Count + " present";
            if (ListPackaged.Count > 0)
            {
                Summary += ", " + ListPackaged.Count + " to add";
            }
            Summary += ", " + ListMissing.Count + " missing";
            if (ListUnknownNames.Count > 0)
            {
                Summary += ", " + ListUnknownNames.Count + " unknown catalog names";
            }
            if (ListOutsideContent.Count > 0)
            {
                Summary += ", " + ListOutsideContent.Count + " models outside Content";
            }
            return Summary + ".";
        }

        // One line per file or name, problems first.
        public List<string> GetReportLines()
        {
            List<string> ListLines = new List<string>();
            foreach (string MissingFile in ListMissing)
            {
                ListLines.Add("Missing: " + DescribeFile(MissingFile));
            }
            foreach (string UnknownName in ListUnknownNames)
            {
                ListLines.Add("Unknown catalog name: " + UnknownName);
            }
            foreach (string OutsideFile in ListOutsideContent)
            {
                ListLines.Add("Outside Content: " + OutsideFile);
            }
            foreach (string PackagedFile in ListPackaged)
            {
                ListLines.Add("Added from the package: " + DescribeFile(PackagedFile));
            }
            foreach (string PresentFile in ListPresent)
            {
                ListLines.Add("Present: " + DescribeFile(PresentFile));
            }
            return ListLines;
        }

        string DescribeFile(string DependencyFile)
        {
            int PieceCount = DicPieceCountByFile[DependencyFile];
            if (PieceCount == 0)
            {
                return DependencyFile;
            }
            return DependencyFile + " (" + PieceCount + ")";
        }

        void AddPieceFile(string FilePath, bool IsModel)
        {
            if (!string.IsNullOrEmpty(FilePath))
            {
                AddFile(FilePath, IsModel, 1);
            }
        }

        void AddEffect(string AnimationName)
        {
            if (!string.IsNullOrEmpty(AnimationName))
            {
                AddFile(TavernEffects.GetAnimationFile(AnimationName), false, 1);
            }
        }

        void AddFile(string FilePath, bool IsModel, int PieceCount)
        {
            string RelativePath = GetRelativePath(FilePath);
            if (!IsInContent(RelativePath))
            {
                if (!ContainsPath(ListOutsideContent, FilePath))
                {
                    ListOutsideContent.Add(FilePath);
                }
                return;
            }
            int KnownCount;
            if (!DicPieceCountByFile.TryGetValue(RelativePath, out KnownCount))
            {
                ListFiles.Add(RelativePath);
                if (IsModel)
                {
                    ListModelFiles.Add(RelativePath);
                }
            }
            DicPieceCountByFile[RelativePath] = KnownCount + PieceCount;
        }

        void AddResourceUris(JsonElement Root, string ArrayName, string ModelFolder)
        {
            JsonElement JsonResources;
            if (!Root.TryGetProperty(ArrayName, out JsonResources) || JsonResources.ValueKind != JsonValueKind.Array)
            {
                return;
            }
            foreach (JsonElement Resource in JsonResources.EnumerateArray())
            {
                JsonElement JsonUri;
                if (Resource.ValueKind != JsonValueKind.Object || !Resource.TryGetProperty("uri", out JsonUri) || JsonUri.ValueKind != JsonValueKind.String)
                {
                    continue;
                }
                string ResourceUri = JsonUri.GetString();
                if (ResourceUri.Length > 0 && !ResourceUri.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    AddFile(Path.Combine(ModelFolder, Uri.UnescapeDataString(ResourceUri)), false, 0);
                }
            }
        }

        // The JSON of a .gltf file, or the JSON chunk of a .glb file. Empty when the .glb does not start with its JSON chunk.
        static byte[] GetGltfJson(string ModelFile, Stream ModelStream)
        {
            if (string.Equals(Path.GetExtension(ModelFile), ".gltf", StringComparison.OrdinalIgnoreCase))
            {
                using (MemoryStream JsonCopy = new MemoryStream())
                {
                    ModelStream.CopyTo(JsonCopy);
                    return JsonCopy.ToArray();
                }
            }
            using (BinaryReader Reader = new BinaryReader(ModelStream, Encoding.UTF8, true))
            {
                if (Reader.ReadUInt32() != GlbMagic)
                {
                    return Array.Empty<byte>();
                }
                Reader.ReadUInt32(); // Container version.
                Reader.ReadUInt32(); // Whole file length.
                int JsonLength = Reader.ReadInt32();
                if (Reader.ReadUInt32() != GlbJsonChunk)
                {
                    return Array.Empty<byte>();
                }
                return Reader.ReadBytes(JsonLength);
            }
        }
    }
}
