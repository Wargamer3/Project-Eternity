using System;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A kind of content file that a field names, and how its Set button lets the user pick one.
    /// </summary>
    public class ContentFile
    {
        private readonly string GUIRootPath;
        protected readonly string ContentPath;
        private readonly string FileExtension;

        public ContentFile(string GUIRootPath, string ContentPath, string FileExtension)
        {
            this.GUIRootPath = GUIRootPath;
            this.ContentPath = ContentPath;
            this.FileExtension = FileExtension;
        }

        /// <summary>
        /// The path the game uses for the file the user picks: relative to the content folder of its kind, without the extension.
        /// Empty when they pick none, null when they cancel.
        /// </summary>
        public virtual string PickPath()
        {
            List<string> ListPickedPath = EditorHelper.ShowContextMenuWithItem(GUIRootPath, null, false, GetExtraNames());
            if (ListPickedPath == null || ListPickedPath.Count == 0)
            {
                return null;
            }

            if (ListPickedPath[0] == null)
            {
                return string.Empty;
            }

            string RelativePath = GetRelativePath(ListPickedPath[0]);
            if (RelativePath.EndsWith(FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = RelativePath.Substring(0, RelativePath.Length - FileExtension.Length);
            }

            return RelativePath;
        }

        /// <summary>
        /// Names the user can also pick, beside the files of the folder.
        /// </summary>
        protected virtual string[] GetExtraNames()
        {
            return Array.Empty<string>();
        }

        protected string GetRelativePath(string PickedPath)
        {
            string RelativePath = PickedPath.Replace("\\", "/");
            int ContentIndex = RelativePath.IndexOf(ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                return RelativePath.Substring(ContentIndex + ContentPath.Length);
            }

            return RelativePath;
        }
    }
}
