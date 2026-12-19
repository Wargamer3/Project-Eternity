using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What restoring a checkpoint would change in the map, compared file by file in the background: which chunks and buildings differ,
    // whether lots, roads, the town or the map settings differ, and the playtests and bookmarks each side holds. Caches the game rebuilds
    // on its own are left out.
    public sealed class WorldCheckpointPreview
    {
        const int ListedChunks = 8;

        public readonly WorldCheckpoint Checkpoint;
        public readonly List<string> ListLines;
        readonly string MapFolder;
        readonly Task<List<string>> Comparing;

        public WorldCheckpointPreview(WorldSlot Slot, WorldCheckpoint Checkpoint)
        {
            this.Checkpoint = Checkpoint;
            ListLines = new List<string>();
            MapFolder = Path.GetFullPath(Slot.Folder);
            Comparing = Task.Run(Compare);
        }

        // Copies the finished comparison into the lines once, and says whether it is done.
        public bool IsReady()
        {
            if (!Comparing.IsCompleted)
            {
                return false;
            }
            if (ListLines.Count == 0)
            {
                ListLines.AddRange(Comparing.GetAwaiter().GetResult());
            }
            return true;
        }

        List<string> Compare()
        {
            List<string> ListResult = new List<string>();
            List<string> ListChunks = new List<string>();
            int ChangedBuildings = 0;
            List<string> ListOther = new List<string>();
            Dictionary<string, bool> DicChangedByFile = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            AddFiles(MapFolder, DicChangedByFile);
            AddFiles(Checkpoint.Folder, DicChangedByFile);
            foreach (string RelativePath in DicChangedByFile.Keys)
            {
                if (!HasDifference(Path.Combine(MapFolder, RelativePath), Path.Combine(Checkpoint.Folder, RelativePath)))
                {
                    continue;
                }
                string Normalized = RelativePath.Replace('\\', '/');
                if (Normalized.StartsWith("Chunks/", StringComparison.OrdinalIgnoreCase))
                {
                    ListChunks.Add(Path.GetFileNameWithoutExtension(Normalized).Replace('_', ','));
                }
                else if (Normalized.StartsWith("Structures/", StringComparison.OrdinalIgnoreCase))
                {
                    ChangedBuildings++;
                }
                else
                {
                    ListOther.Add(GetFileLabel(Normalized));
                }
            }
            if (ListChunks.Count == 0 && ChangedBuildings == 0 && ListOther.Count == 0)
            {
                ListResult.Add("The checkpoint matches the saved map.");
                return ListResult;
            }
            if (ListChunks.Count > 0)
            {
                ListChunks.Sort(StringComparer.Ordinal);
                string Shown = string.Join("  ", ListChunks.GetRange(0, Math.Min(ListedChunks, ListChunks.Count)));
                if (ListChunks.Count > ListedChunks)
                {
                    Shown += "  ...";
                }
                ListResult.Add(ListChunks.Count + " chunk(s) go back: " + Shown);
            }
            if (ChangedBuildings > 0)
            {
                ListResult.Add(ChangedBuildings + " building file(s) go back.");
            }
            foreach (string OtherLabel in ListOther)
            {
                if (!ListResult.Contains(OtherLabel))
                {
                    ListResult.Add(OtherLabel);
                }
            }
            AddSettingsLines(ListResult);
            return ListResult;
        }

        // The playtests and bookmarks before and after the restore, read from both map settings files.
        void AddSettingsLines(List<string> ListResult)
        {
            WorldSlot Current = WorldSlot.ReadFolder(MapFolder, false);
            WorldSlot Restored = WorldSlot.ReadFolder(Checkpoint.Folder, false);
            ListResult.Add("Playtests: " + Current.Playtests.Count + " now, " + Restored.Playtests.Count + " after.");
            ListResult.Add("Camera bookmarks: " + Current.ListBookmarks.Count + " now, " + Restored.ListBookmarks.Count + " after.");
            if (Current.DisplayName != Restored.DisplayName)
            {
                ListResult.Add("Map name: " + Current.DisplayName + " now, " + Restored.DisplayName + " after.");
            }
        }

        static void AddFiles(string Folder, Dictionary<string, bool> DicChangedByFile)
        {
            string LastGoodFolder = Path.Combine(Folder, "Last Good") + Path.DirectorySeparatorChar;
            foreach (string FilePath in Directory.EnumerateFiles(Folder, "*", SearchOption.AllDirectories))
            {
                string RelativePath = Path.GetRelativePath(Folder, FilePath);
                if (FilePath.StartsWith(LastGoodFolder, StringComparison.OrdinalIgnoreCase) || IsRebuiltCache(RelativePath))
                {
                    continue;
                }
                DicChangedByFile[RelativePath] = true;
            }
        }

        // Files the game writes again from the map on its own, and files a save is still writing.
        static bool IsRebuiltCache(string RelativePath)
        {
            string Name = Path.GetFileName(RelativePath);
            return RelativePath.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || string.Equals(Name, "canopy.bin", StringComparison.OrdinalIgnoreCase)
                || string.Equals(Name, "horizon.bin", StringComparison.OrdinalIgnoreCase) || RelativePath.StartsWith("Lighting", StringComparison.OrdinalIgnoreCase);
        }

        static bool HasDifference(string CurrentPath, string RestoredPath)
        {
            bool HasCurrent = File.Exists(CurrentPath);
            bool HasRestored = File.Exists(RestoredPath);
            if (HasCurrent != HasRestored)
            {
                return true;
            }
            FileInfo CurrentInfo = new FileInfo(CurrentPath);
            FileInfo RestoredInfo = new FileInfo(RestoredPath);
            if (CurrentInfo.Length != RestoredInfo.Length)
            {
                return true;
            }
            byte[] ArrayCurrent = File.ReadAllBytes(CurrentPath);
            byte[] ArrayRestored = File.ReadAllBytes(RestoredPath);
            for (int B = 0; B < ArrayCurrent.Length; B++)
            {
                if (ArrayCurrent[B] != ArrayRestored[B])
                {
                    return true;
                }
            }
            return false;
        }

        static string GetFileLabel(string RelativePath)
        {
            string Name = Path.GetFileName(RelativePath).ToLowerInvariant();
            switch (Name)
            {
                case "world.bin":
                    return "Map settings go back: playtests, bookmarks, Catalog links, weather and entrances.";

                case "lots.bin":
                    return "Lots go back.";

                case "roads.bin":
                    return "Roads go back.";

                case "cities.bin":
                    return "Town residents and schedules go back.";

                case "minimap.png":
                    return "The map preview changes.";

                default:
                    return RelativePath + " changes.";
            }
        }
    }
}
