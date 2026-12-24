using System.IO;
using System.Windows.Forms;

namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A kind of content file that no editor lists, such as a model: the Set button opens the folder it is in.
    /// </summary>
    public class DiskFile : ContentFile
    {
        private readonly string KindName;
        private readonly string FileExtension;
        private readonly bool KeepsExtension;

        /// <summary>
        /// Some of the game's paths keep the extension, those of the scripts, and some do not.
        /// </summary>
        public DiskFile(string KindName, string ContentPath, string FileExtension, bool KeepsExtension)
            : base(string.Empty, ContentPath, FileExtension)
        {
            this.KindName = KindName;
            this.FileExtension = FileExtension;
            this.KeepsExtension = KeepsExtension;
        }

        public override string PickPath()
        {
            using (OpenFileDialog FilePicker = new OpenFileDialog())
            {
                FilePicker.InitialDirectory = Path.GetFullPath(ContentPath);
                FilePicker.Filter = KindName + " (*" + FileExtension + ")|*" + FileExtension;
                FilePicker.RestoreDirectory = true;
                if (FilePicker.ShowDialog() != DialogResult.OK)
                {
                    return null;
                }

                return GetGamePath(FilePicker.FileName);
            }
        }

        /// <summary>
        /// The path the game knows a file of the disk by.
        /// </summary>
        public virtual string GetGamePath(string PickedPath)
        {
            string RelativePath = GetRelativePath(PickedPath);
            if (!KeepsExtension && RelativePath.EndsWith(FileExtension))
            {
                return RelativePath.Substring(0, RelativePath.Length - FileExtension.Length);
            }

            return RelativePath;
        }
    }
}
