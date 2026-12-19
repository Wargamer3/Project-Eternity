using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A saved group shared as a standard zip: the group file and every file it needs, each at its path under the game folder, and
    // nothing else. Import reads the group inside to know what it needs, adds the files this game does not have and never replaces one.
    static class BuildingPackage
    {
        const string GroupEntryFolder = "Content/Life Sim/Catalog/Groups/";
        const string GroupExtension = ".bin";
        const string PackageExtension = ".zip";

        public static string PackageFolder
        {
            get
            {
                return Path.Combine(AppContext.BaseDirectory, "Content", "Life Sim", "Catalog", "Packages");
            }
        }

        // The names of the packages in the Packages folder, sorted, without their extension.
        public static List<string> GetPackageNames()
        {
            List<string> ListNames = new List<string>();
            if (!Directory.Exists(PackageFolder))
            {
                return ListNames;
            }
            string[] ArrayFiles = Directory.GetFiles(PackageFolder, "*" + PackageExtension);
            Array.Sort(ArrayFiles, StringComparer.OrdinalIgnoreCase);
            foreach (string PackageFile in ArrayFiles)
            {
                if (string.Equals(Path.GetExtension(PackageFile), PackageExtension, StringComparison.OrdinalIgnoreCase))
                {
                    ListNames.Add(Path.GetFileNameWithoutExtension(PackageFile));
                }
            }
            return ListNames;
        }

        // Writes Packages/<GroupName>.zip with the group and the files it needs that this game has. Models kept by absolute path under
        // the game folder are written relative in the packaged copy, so they resolve wherever it is imported. The saved group is not changed.
        public static bool Export(string GroupName, bool Overwrite, out string Message)
        {
            string GroupFile = Path.Combine(SceneGroup.GroupFolder, GroupName + GroupExtension);
            if (!SceneGroup.IsValidGroupName(GroupName) || !File.Exists(GroupFile))
            {
                Message = "There is no saved group named " + GroupName + ".";
                return false;
            }
            string PackageFile = Path.Combine(PackageFolder, GroupName + PackageExtension);
            if (File.Exists(PackageFile) && !Overwrite)
            {
                Message = GroupName + " is already packaged. Replace the package or rename the group.";
                return false;
            }
            BuildResult Group = StructureFile.ReadGroup(GroupFile, true);
            if (Group == null)
            {
                Message = "The saved group is empty or incomplete.";
                return false;
            }
            foreach (PlacedPiece Member in CatalogLayout.Pieces(Group.AddBuilding, Group.AddFurniture))
            {
                MakeModelRelative(Member);
            }
            BuildingDependencies Dependencies = BuildingDependencies.GetLocalDependencies(Group.AddBuilding, Group.AddFurniture);

            Directory.CreateDirectory(PackageFolder);
            string TemporaryFile = Path.Combine(PackageFolder, Path.GetRandomFileName());
            using (FileStream PackageStream = new FileStream(TemporaryFile, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                using (ZipArchive Archive = new ZipArchive(PackageStream, ZipArchiveMode.Create))
                {
                    ZipArchiveEntry GroupEntry = Archive.CreateEntry(GroupEntryFolder + GroupName + GroupExtension);
                    using (Stream EntryStream = GroupEntry.Open())
                    {
                        StructureFile.WriteGroup(EntryStream, Group);
                    }
                    foreach (string PresentFile in Dependencies.ListPresent)
                    {
                        Archive.CreateEntryFromFile(BuildingDependencies.GetLocalPath(PresentFile), PresentFile);
                    }
                }
            }
            File.Move(TemporaryFile, PackageFile, Overwrite);

            Message = "Packaged " + GroupName + " with " + Dependencies.ListPresent.Count + " files in Catalog/Packages.";
            if (Dependencies.ListMissing.Count > 0)
            {
                Message += " Missing here, not included: " + string.Join(", ", Dependencies.ListMissing) + ".";
            }
            if (Dependencies.ListOutsideContent.Count > 0)
            {
                Message += " Outside Content, not included: " + string.Join(", ", Dependencies.ListOutsideContent) + ".";
            }
            if (Dependencies.ListUnknownNames.Count > 0)
            {
                Message += " Unknown catalog names: " + string.Join(", ", Dependencies.ListUnknownNames) + ".";
            }
            return true;
        }

        // What importing the package would do: the files it adds, those already here and those missing from both. Message names the group
        // and says whether import is possible.
        public static BuildingDependencies Preview(string PackageName, out string Message)
        {
            string PackageFile = Path.Combine(PackageFolder, PackageName + PackageExtension);
            if (!SceneGroup.IsValidGroupName(PackageName) || !File.Exists(PackageFile))
            {
                Message = "There is no package named " + PackageName + ".";
                return new BuildingDependencies();
            }
            using (ZipArchive Archive = ZipFile.OpenRead(PackageFile))
            {
                ZipArchiveEntry GroupEntry = GetGroupEntry(Archive);
                if (GroupEntry == null)
                {
                    Message = "The package must hold one saved group in " + GroupEntryFolder + ".";
                    return new BuildingDependencies();
                }
                BuildResult Group = ReadGroupEntry(GroupEntry);
                if (Group == null)
                {
                    Message = "The packaged group is empty or incomplete.";
                    return new BuildingDependencies();
                }
                BuildingDependencies Dependencies = GetPackagedDependencies(Archive, Group);
                string GroupFileName = Path.GetFileName(GroupEntry.FullName.Replace('\\', '/'));
                string GroupName = Path.GetFileNameWithoutExtension(GroupFileName);
                if (File.Exists(Path.Combine(SceneGroup.GroupFolder, GroupFileName)))
                {
                    Message = "A saved group named " + GroupName + " already exists. Rename it before importing. " + Dependencies.GetSummary();
                }
                else
                {
                    Message = "Importing adds the group " + GroupName + ". " + Dependencies.GetSummary();
                }
                return Dependencies;
            }
        }

        // Adds the packaged group to the Groups folder and the packaged files this game lacks. Refuses when a group with its name exists.
        public static bool Import(string PackageName, out string Message)
        {
            string PackageFile = Path.Combine(PackageFolder, PackageName + PackageExtension);
            if (!SceneGroup.IsValidGroupName(PackageName) || !File.Exists(PackageFile))
            {
                Message = "There is no package named " + PackageName + ".";
                return false;
            }
            using (ZipArchive Archive = ZipFile.OpenRead(PackageFile))
            {
                ZipArchiveEntry GroupEntry = GetGroupEntry(Archive);
                if (GroupEntry == null)
                {
                    Message = "The package must hold one saved group in " + GroupEntryFolder + ".";
                    return false;
                }
                string GroupFileName = Path.GetFileName(GroupEntry.FullName.Replace('\\', '/'));
                string GroupName = Path.GetFileNameWithoutExtension(GroupFileName);
                string GroupFile = Path.Combine(SceneGroup.GroupFolder, GroupFileName);
                if (File.Exists(GroupFile))
                {
                    Message = "A saved group named " + GroupName + " already exists. Rename it, then import again.";
                    return false;
                }
                BuildResult Group = ReadGroupEntry(GroupEntry);
                if (Group == null)
                {
                    Message = "The packaged group is empty or incomplete.";
                    return false;
                }
                BuildingDependencies Dependencies = GetPackagedDependencies(Archive, Group);
                foreach (string PackagedFile in Dependencies.ListPackaged)
                {
                    string LocalFile = BuildingDependencies.GetLocalPath(PackagedFile);
                    Directory.CreateDirectory(Path.GetDirectoryName(LocalFile));
                    GetEntry(Archive, PackagedFile).ExtractToFile(LocalFile, false);
                }
                Directory.CreateDirectory(SceneGroup.GroupFolder);
                GroupEntry.ExtractToFile(GroupFile, false);

                Message = "Imported " + GroupName + ": added " + Dependencies.ListPackaged.Count + " files, " + Dependencies.ListPresent.Count + " were already here";
                if (Dependencies.ListMissing.Count > 0)
                {
                    Message += ", still missing: " + string.Join(", ", Dependencies.ListMissing);
                }
                if (Dependencies.ListUnknownNames.Count > 0)
                {
                    Message += ". Unknown catalog names: " + string.Join(", ", Dependencies.ListUnknownNames);
                }
                Message += ".";
                return true;
            }
        }

        static void MakeModelRelative(PlacedPiece Member)
        {
            if (string.IsNullOrEmpty(Member.Model) || !Path.IsPathRooted(Member.Model))
            {
                return;
            }
            string RelativePath = BuildingDependencies.GetRelativePath(Member.Model);
            if (BuildingDependencies.IsInContent(RelativePath))
            {
                Member.Model = RelativePath;
            }
        }

        // The one entry directly in the Groups folder with a valid group name, or null when there is none or more than one.
        static ZipArchiveEntry GetGroupEntry(ZipArchive Archive)
        {
            ZipArchiveEntry GroupEntry = null;
            foreach (ZipArchiveEntry Entry in Archive.Entries)
            {
                string EntryPath = Entry.FullName.Replace('\\', '/');
                if (!EntryPath.StartsWith(GroupEntryFolder, StringComparison.OrdinalIgnoreCase) || EntryPath.IndexOf('/', GroupEntryFolder.Length) >= 0)
                {
                    continue;
                }
                string EntryName = EntryPath.Substring(GroupEntryFolder.Length);
                if (!string.Equals(Path.GetExtension(EntryName), GroupExtension, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (GroupEntry != null || !SceneGroup.IsValidGroupName(Path.GetFileNameWithoutExtension(EntryName)))
                {
                    return null;
                }
                GroupEntry = Entry;
            }
            return GroupEntry;
        }

        static BuildResult ReadGroupEntry(ZipArchiveEntry GroupEntry)
        {
            using (MemoryStream GroupStream = new MemoryStream())
            {
                using (Stream EntryStream = GroupEntry.Open())
                {
                    EntryStream.CopyTo(GroupStream);
                }
                GroupStream.Position = 0;
                return StructureFile.ReadGroup(GroupStream, GroupEntry.FullName, true);
            }
        }

        // The group's dependencies sorted against this game and the package. A glTF model only the package holds is read from it for the
        // buffers and images it names.
        static BuildingDependencies GetPackagedDependencies(ZipArchive Archive, BuildResult Group)
        {
            BuildingDependencies Dependencies = new BuildingDependencies();
            Dependencies.AddPieces(Group.AddBuilding, Group.AddFurniture);
            Dependencies.AddLocalModelResources();
            foreach (string ModelFile in Dependencies.ListModelFiles)
            {
                ZipArchiveEntry ModelEntry = GetEntry(Archive, ModelFile);
                if (ModelEntry != null && BuildingDependencies.IsGltf(ModelFile) && !File.Exists(BuildingDependencies.GetLocalPath(ModelFile)))
                {
                    using (Stream ModelStream = ModelEntry.Open())
                    {
                        Dependencies.AddModelResources(ModelFile, ModelStream);
                    }
                }
            }
            List<string> ListEntryPaths = new List<string>();
            foreach (ZipArchiveEntry Entry in Archive.Entries)
            {
                ListEntryPaths.Add(Entry.FullName.Replace('\\', '/'));
            }
            Dependencies.SortByPresence(ListEntryPaths);
            return Dependencies;
        }

        // The entry at the path under the game folder, or null.
        static ZipArchiveEntry GetEntry(ZipArchive Archive, string RelativePath)
        {
            foreach (ZipArchiveEntry Entry in Archive.Entries)
            {
                if (string.Equals(Entry.FullName.Replace('\\', '/'), RelativePath, StringComparison.OrdinalIgnoreCase))
                {
                    return Entry;
                }
            }
            return null;
        }
    }
}
