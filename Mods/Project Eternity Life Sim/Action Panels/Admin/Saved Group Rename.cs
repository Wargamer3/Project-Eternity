using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Renames a saved group with its variants and points the open map at the new name: its Catalog placements, favorites and recent
    // assets. Renaming a variant renames that variant alone. The map's links are saved with the map.
    static class SavedGroupRename
    {
        public static bool Rename(string OldName, string RequestedName, out string Message)
        {
            string NewName = RequestedName.Trim();
            if (!SceneGroup.IsValidGroupName(NewName))
            {
                Message = "Enter a valid group name (1 to 80 characters).";
                return false;
            }
            if (NewName == OldName)
            {
                Message = "The group already has that name.";
                return false;
            }
            string OldSource = CatalogLayout.Prefix + OldName;
            string OldFile = CatalogLayout.SourcePath(OldSource);
            if (OldFile == null || !File.Exists(OldFile))
            {
                Message = "There is no saved group named " + OldName + ".";
                return false;
            }
            bool RenamesVariants = OldName.IndexOf(CatalogLayout.VariantSeparator, StringComparison.Ordinal) < 0;
            if (RenamesVariants && NewName.IndexOf(CatalogLayout.VariantSeparator, StringComparison.Ordinal) >= 0)
            {
                Message = "A group name cannot hold" + CatalogLayout.VariantSeparator + "which separates variants.";
                return false;
            }

            List<string> ListRenamedSources = new List<string>();
            ListRenamedSources.Add(OldSource);
            if (RenamesVariants)
            {
                string VariantStart = OldName + CatalogLayout.VariantSeparator;
                foreach (string GroupFile in Directory.GetFiles(SceneGroup.GroupFolder, "*.bin"))
                {
                    string GroupName = Path.GetFileNameWithoutExtension(GroupFile);
                    if (GroupName.StartsWith(VariantStart, StringComparison.Ordinal) && string.Equals(Path.GetExtension(GroupFile), ".bin", StringComparison.OrdinalIgnoreCase))
                    {
                        ListRenamedSources.Add(CatalogLayout.Prefix + GroupName);
                    }
                }
            }
            foreach (string RenamedSource in ListRenamedSources)
            {
                string NewSource = GetRenamedSource(RenamedSource, OldName, NewName, RenamesVariants);
                string NewFile = CatalogLayout.SourcePath(NewSource);
                if (NewFile == null || !SceneGroup.IsValidGroupName(NewSource.Substring(CatalogLayout.Prefix.Length)))
                {
                    Message = NewSource.Substring(CatalogLayout.Prefix.Length) + " is too long or not a valid group name.";
                    return false;
                }
                bool SameFile = string.Equals(NewFile, CatalogLayout.SourcePath(RenamedSource), StringComparison.OrdinalIgnoreCase);
                if (File.Exists(NewFile) && !SameFile)
                {
                    Message = "A saved group named " + NewSource.Substring(CatalogLayout.Prefix.Length) + " already exists.";
                    return false;
                }
            }

            foreach (string RenamedSource in ListRenamedSources)
            {
                File.Move(CatalogLayout.SourcePath(RenamedSource), CatalogLayout.SourcePath(GetRenamedSource(RenamedSource, OldName, NewName, RenamesVariants)));
            }

            int UpdatedPlacements = 0;
            foreach (CatalogPlacement Link in WorldStream.Slot.CatalogPlacements)
            {
                string NewSource = GetRenamedSource(Link.Source, OldName, NewName, RenamesVariants);
                if (NewSource != Link.Source)
                {
                    Link.Source = NewSource;
                    UpdatedPlacements++;
                }
            }
            bool RenamedAssets = RenameAssets(WorldStream.Slot.ListFavoriteAssets, OldName, NewName, RenamesVariants);
            RenamedAssets |= RenameAssets(WorldStream.Slot.ListRecentAssets, OldName, NewName, RenamesVariants);
            if (UpdatedPlacements > 0 || RenamedAssets)
            {
                WorldStream.Slot.CatalogLinksNeedSave = true;
            }

            Message = "Renamed " + OldName + " to " + NewName;
            if (ListRenamedSources.Count > 1)
            {
                Message += " with " + (ListRenamedSources.Count - 1) + " variants";
            }
            Message += ". Updated " + UpdatedPlacements + " placements on this map; save the map to keep them. Other maps still name " + OldName + ".";
            return true;
        }

        // The source with the renamed group, or the source itself when it is not the group or, when variants follow, one of its variants.
        public static string GetRenamedSource(string Source, string OldName, string NewName, bool RenamesVariants)
        {
            string OldSource = CatalogLayout.Prefix + OldName;
            if (Source == OldSource)
            {
                return CatalogLayout.Prefix + NewName;
            }
            if (RenamesVariants && Source.StartsWith(OldSource + CatalogLayout.VariantSeparator, StringComparison.Ordinal))
            {
                return CatalogLayout.Prefix + NewName + Source.Substring(OldSource.Length);
            }
            return Source;
        }

        static bool RenameAssets(List<string> ListAssetNames, string OldName, string NewName, bool RenamesVariants)
        {
            bool Renamed = false;
            for (int A = 0; A < ListAssetNames.Count; A++)
            {
                string NewAssetName = GetRenamedSource(ListAssetNames[A], OldName, NewName, RenamesVariants);
                if (NewAssetName != ListAssetNames[A])
                {
                    ListAssetNames[A] = NewAssetName;
                    Renamed = true;
                }
            }
            return Renamed;
        }
    }
}
