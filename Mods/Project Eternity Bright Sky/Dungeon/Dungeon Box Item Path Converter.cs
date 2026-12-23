using System;
using System.IO;
using System.ComponentModel;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Lists the files a box item's path can name in the editor's drop-down: the items, attachments or weapons of its kind.
    /// </summary>
    public class DungeonBoxItemPathConverter : StringConverter
    {
        public override bool GetStandardValuesSupported(ITypeDescriptorContext Context)
        {
            return true;
        }

        public override bool GetStandardValuesExclusive(ITypeDescriptorContext Context)
        {
            return false;
        }

        public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext Context)
        {
            List<string> ListPath = new List<string>();

            // The property grid hands the edited item as a plain object, or an array when several are selected.
            DungeonBoxItem EditedItem = Context.Instance as DungeonBoxItem;
            if (EditedItem != null)
            {
                ListPath = GetListPath(DungeonBoxItem.GetContentPath(EditedItem.Kind), DungeonBoxItem.GetFileExtension(EditedItem.Kind));
            }

            return new StandardValuesCollection(ListPath);
        }

        /// <summary>
        /// The files of a content folder and its subfolders, as the paths the game names them by, in alphabetical order.
        /// </summary>
        public static List<string> GetListPath(string ContentPath, string FileExtension)
        {
            List<string> ListPath = new List<string>();
            if (!Directory.Exists(ContentPath))
            {
                return ListPath;
            }

            foreach (string FoundFilePath in Directory.GetFiles(ContentPath, "*" + FileExtension, SearchOption.AllDirectories))
            {
                string RelativePath = Path.GetRelativePath(ContentPath, FoundFilePath).Replace("\\", "/");
                ListPath.Add(RelativePath.Substring(0, RelativePath.Length - FileExtension.Length));
            }

            ListPath.Sort(StringComparer.OrdinalIgnoreCase);
            return ListPath;
        }
    }
}
