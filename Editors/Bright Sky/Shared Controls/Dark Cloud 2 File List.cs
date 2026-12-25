using System;
using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// The files of Dark Cloud 2 as the editors list them: the game's codes, such as wm001, followed by the name of what they hold.
    /// </summary>
    public static class DarkCloud2FileList
    {
        public const string MonsterRootPath = "Bright Sky 2/Monsters";
        public const string WeaponRootPath = "Bright Sky 2/Weapons";
        public const string WeaponEffectRootPath = "Bright Sky 2/Weapon Effects";
        public const string CharacterRootPath = "Bright Sky 2/Characters";
        private const string ContentRootPath = "Content/";

        /// <summary>
        /// Every file of a kind, relative to its folder, without the extension.
        /// </summary>
        public static List<string> GetRelativePaths(string ContentPath, string FileExtension)
        {
            List<string> ListRelativePath = new List<string>();
            Directory.CreateDirectory(ContentPath);
            foreach (string FilePath in Directory.GetFiles(ContentPath, "*" + FileExtension, SearchOption.AllDirectories))
            {
                string RelativePath = Path.GetRelativePath(ContentPath, FilePath).Replace('\\', '/');
                ListRelativePath.Add(RelativePath.Substring(0, RelativePath.Length - FileExtension.Length));
            }

            ListRelativePath.Sort(StringComparer.OrdinalIgnoreCase);
            return ListRelativePath;
        }

        /// <summary>
        /// A list with the names given for each path. The game's tables name the files: a new one would not be used.
        /// </summary>
        public static EditorInfo CreateInfo(string GUIRootPath, string ContentPath, string FileExtension, Type EditorType, Dictionary<string, string> DicNameByPath)
        {
            Dictionary<string, string> DicPathByListedName = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> NamedFile in DicNameByPath)
            {
                DicPathByListedName.Add(GetListedName(NamedFile.Key, NamedFile.Value), ContentPath + NamedFile.Key + FileExtension);
            }

            EditorInfo Info = new EditorInfo(new string[] { GUIRootPath }, ContentPath.Substring(ContentRootPath.Length), new string[] { FileExtension }, EditorType, false);
            Info.ItemContainer = new ItemContainer(GUIRootPath + "/", ContentPath, DicPathByListedName);
            return Info;
        }

        /// <summary>
        /// The relative path of a listed file, whose path ends with the name it is listed by. The path of the file itself works too.
        /// </summary>
        public static string GetRelativePath(string ListedPath, string ContentPath, string FileExtension)
        {
            string ListedName = ListedPath.Replace('\\', '/');
            int ContentIndex = ListedName.IndexOf(ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                ListedName = ListedName.Substring(ContentIndex + ContentPath.Length);
            }

            string FoundPath = string.Empty;
            foreach (string RelativePath in GetRelativePaths(ContentPath, FileExtension))
            {
                bool IsListed = ListedName == RelativePath + FileExtension || ListedName.StartsWith(RelativePath + " ");
                if (IsListed && RelativePath.Length > FoundPath.Length)
                {
                    FoundPath = RelativePath;
                }
            }

            return FoundPath;
        }

        /// <summary>
        /// A slash in a name would make a folder of it. A file named after what it holds is not named twice.
        /// </summary>
        public static string GetListedName(string RelativePath, string Name)
        {
            string FileName = RelativePath.Substring(RelativePath.LastIndexOf('/') + 1);
            if (Name.Length == 0 || FileName.StartsWith(Name))
            {
                return RelativePath;
            }

            return RelativePath + " " + Name.Replace('/', '-');
        }
    }
}
