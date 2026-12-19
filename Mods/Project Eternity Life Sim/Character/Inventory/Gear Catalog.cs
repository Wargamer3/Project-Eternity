using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The weapons, armors, shields and items in the content folders. A gear path is relative to its kind's folder, with '/' and without
    // the extension, which is how the gear constructors and the character saves name it.
    public static class GearCatalog
    {
        public enum GearKinds { Weapon, Armor, Shield, Item }

        public static string GetFolder(GearKinds Kind)
        {
            switch (Kind)
            {
                case GearKinds.Weapon:
                    return "Content/Life Sim/Weapons";

                case GearKinds.Armor:
                    return "Content/Life Sim/Armors";

                case GearKinds.Shield:
                    return "Content/Life Sim/Shields";

                default:
                    return "Content/Life Sim/Items";
            }
        }

        public static string GetExtension(GearKinds Kind)
        {
            switch (Kind)
            {
                case GearKinds.Weapon:
                    return ".pew";

                case GearKinds.Armor:
                    return ".pea";

                case GearKinds.Shield:
                    return ".pes";

                default:
                    return ".pei";
            }
        }

        // Lists that mix kinds start each row with its kind's folder name, such as Weapons/Fist.
        public static string GetRowPrefix(GearKinds Kind)
        {
            switch (Kind)
            {
                case GearKinds.Weapon:
                    return "Weapons/";

                case GearKinds.Armor:
                    return "Armors/";

                case GearKinds.Shield:
                    return "Shields/";

                default:
                    return "Items/";
            }
        }

        // Splits a row of a mixed list into its kind and its gear path. False when the row names no kind.
        public static bool ReadRow(string Row, out GearKinds Kind, out string GearPath)
        {
            foreach (GearKinds RowKind in Enum.GetValues<GearKinds>())
            {
                string Prefix = GetRowPrefix(RowKind);
                if (Row.StartsWith(Prefix, StringComparison.Ordinal))
                {
                    Kind = RowKind;
                    GearPath = Row.Substring(Prefix.Length);
                    return true;
                }
            }

            Kind = GearKinds.Item;
            GearPath = "";
            return false;
        }

        public static void CopyPaths(GearKinds Kind, List<string> ListGearPath)
        {
            ListGearPath.Clear();
            string Folder = GetFolder(Kind);
            if (!Directory.Exists(Folder))
            {
                return;
            }

            string Extension = GetExtension(Kind);
            foreach (string FilePath in Directory.EnumerateFiles(Folder, "*" + Extension, SearchOption.AllDirectories))
            {
                string RelativePath = Path.GetRelativePath(Folder, FilePath).Replace(Path.DirectorySeparatorChar, '/');
                ListGearPath.Add(RelativePath.Substring(0, RelativePath.Length - Extension.Length));
            }
            ListGearPath.Sort(StringComparer.OrdinalIgnoreCase);
        }

        public static bool HasFile(GearKinds Kind, string GearPath)
        {
            return GearPath.Length > 0 && File.Exists(GetFolder(Kind) + "/" + GearPath + GetExtension(Kind));
        }

        // The gear path a name stands for, ignoring case: the path itself, then a file named so, with or without its [AoN n] reference,
        // then the first file whose name holds the name. Empty when nothing has it.
        public static string FindPath(GearKinds Kind, string Name)
        {
            if (string.IsNullOrEmpty(Name))
            {
                return "";
            }
            if (HasFile(Kind, Name))
            {
                return Name;
            }

            List<string> ListGearPath = new List<string>();
            CopyPaths(Kind, ListGearPath);
            string PartialPath = "";
            foreach (string GearPath in ListGearPath)
            {
                string FileName = GearPath.Substring(GearPath.LastIndexOf('/') + 1);
                string ShortName = FileName;
                int ReferenceStart = FileName.IndexOf(" [", StringComparison.Ordinal);
                if (ReferenceStart > 0)
                {
                    ShortName = FileName.Substring(0, ReferenceStart);
                }
                if (string.Equals(FileName, Name, StringComparison.OrdinalIgnoreCase) || string.Equals(ShortName, Name, StringComparison.OrdinalIgnoreCase))
                {
                    return GearPath;
                }
                if (PartialPath.Length == 0 && FileName.IndexOf(Name, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    PartialPath = GearPath;
                }
            }

            return PartialPath;
        }
    }
}
