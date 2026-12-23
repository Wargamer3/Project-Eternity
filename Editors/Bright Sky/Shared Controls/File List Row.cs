namespace ProjectEternity.Editors.BrightSkyControls
{
    /// <summary>
    /// A list of files of the content: Add lets the user pick one.
    /// </summary>
    public class FileListRow : ValueListRow
    {
        private readonly ContentFile NamedFile;

        public FileListRow(string Title, string PropertyPath, ContentFile NamedFile)
            : base(Title, PropertyPath)
        {
            this.NamedFile = NamedFile;
        }

        protected override object CreateValue()
        {
            string PickedPath = NamedFile.PickPath();
            if (string.IsNullOrEmpty(PickedPath))
            {
                return null;
            }

            return PickedPath;
        }

        protected override void ShowSelectedValue()
        {
        }
    }
}
