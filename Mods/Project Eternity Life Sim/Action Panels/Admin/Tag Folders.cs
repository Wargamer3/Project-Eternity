using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The folders an editor list is grouped in, made from the tags of its entries. Tags are split by ", " and each tag is a path of folders split by "/",
    // as the unit shop groups units. The list shows the open folder's sub-folders above its entries; a folder holds every entry tagged with it or with
    // a folder under it. The top shows the folders and the entries without a tag. A list that is not grouped, such as a search, lists every entry.
    public sealed class TagFolders
    {
        const string TagSeparator = ", ";
        const char FolderSeparator = '/';

        // The sub-folders of the open folder, sorted by name, with the number of entries each holds.
        internal readonly List<TagFolderTile> ListTile;
        // Empty at the top.
        internal string OpenPath = "";
        // Whether the list is grouped in folders this time. A search lists every entry instead.
        internal bool IsGrouping;

        internal TagFolders()
        {
            ListTile = new List<TagFolderTile>();
        }

        // Starts listing the entries again, in folders or not.
        internal void Start(bool Grouping)
        {
            ListTile.Clear();
            IsGrouping = Grouping;
        }

        // Whether the list shows the entry, by its tags. Counts the entry in the sub-folders of the open folder that hold it.
        internal bool Shows(string Entry, string Tags)
        {
            if (!IsGrouping)
            {
                return true;
            }

            string[] ArrayTag = Tags.Split(TagSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (OpenPath.Length == 0)
            {
                foreach (string EntryTag in ArrayTag)
                {
                    CountEntry(GetFirstFolder(EntryTag), ArrayTag, EntryTag, Entry);
                }
                return ArrayTag.Length == 0;
            }

            bool InOpenFolder = false;
            string OpenPrefix = OpenPath + FolderSeparator;
            foreach (string EntryTag in ArrayTag)
            {
                if (EntryTag == OpenPath)
                {
                    InOpenFolder = true;
                }
                else if (EntryTag.StartsWith(OpenPrefix, StringComparison.Ordinal))
                {
                    InOpenFolder = true;
                    CountEntry(GetFirstFolder(EntryTag.Substring(OpenPrefix.Length)), ArrayTag, EntryTag, Entry);
                }
            }
            return InOpenFolder;
        }

        static string GetFirstFolder(string TagPath)
        {
            int Separator = TagPath.IndexOf(FolderSeparator);
            if (Separator < 0)
            {
                return TagPath;
            }
            return TagPath.Substring(0, Separator);
        }

        // An entry counts once in a folder, even when several of its tags lead into it. The first entry a folder holds stands for it on its tile.
        void CountEntry(string FolderName, string[] ArrayTag, string CountedTag, string Entry)
        {
            foreach (string EarlierTag in ArrayTag)
            {
                if (EarlierTag == CountedTag)
                {
                    break;
                }
                if (IsUnder(EarlierTag, FolderName))
                {
                    return;
                }
            }

            int InsertIndex = ListTile.Count;
            for (int T = 0; T < ListTile.Count; T++)
            {
                int Order = string.Compare(ListTile[T].Name, FolderName, StringComparison.OrdinalIgnoreCase);
                if (Order == 0)
                {
                    ListTile[T].EntryCount++;
                    return;
                }
                if (Order > 0)
                {
                    InsertIndex = T;
                    break;
                }
            }
            ListTile.Insert(InsertIndex, new TagFolderTile(FolderName, Entry));
        }

        // Whether a tag leads into the open folder's sub-folder.
        bool IsUnder(string EntryTag, string FolderName)
        {
            string FolderPath = FolderName;
            if (OpenPath.Length > 0)
            {
                FolderPath = OpenPath + FolderSeparator + FolderName;
            }
            return EntryTag == FolderPath || EntryTag.StartsWith(FolderPath + FolderSeparator, StringComparison.Ordinal);
        }

        internal void Open(int TileIndex)
        {
            string FolderName = ListTile[TileIndex].Name;
            if (OpenPath.Length == 0)
            {
                OpenPath = FolderName;
            }
            else
            {
                OpenPath += FolderSeparator + FolderName;
            }
        }

        // Goes up to the folder holding the open one.
        internal void Back()
        {
            int Separator = OpenPath.LastIndexOf(FolderSeparator);
            if (Separator < 0)
            {
                OpenPath = "";
            }
            else
            {
                OpenPath = OpenPath.Substring(0, Separator);
            }
        }

        // A row named by its path, shown without the open folder's path in front.
        internal string GetShownLabel(string Row)
        {
            if (!IsGrouping || OpenPath.Length == 0 || !Row.StartsWith(OpenPath + FolderSeparator, StringComparison.Ordinal))
            {
                return Row;
            }
            return Row.Substring(OpenPath.Length + 1);
        }

        internal string GetPathLabel()
        {
            if (OpenPath.Length == 0)
            {
                return "All";
            }
            return "All > " + OpenPath.Replace(FolderSeparator.ToString(), " > ");
        }
    }
}
