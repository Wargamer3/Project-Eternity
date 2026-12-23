using System;
using System.IO;
using System.Text;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Edits one Bright Sky attachment: what it adds to the weapon it is put in.
    /// </summary>
    public partial class AttachmentEditor : BaseEditor
    {
        private Attachment ActiveAttachment;

        public AttachmentEditor()
        {
            InitializeComponent();
        }

        public AttachmentEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveAttachment = new Attachment();
                SaveItem(FilePath, FilePath);
            }

            LoadAttachment(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(Attachment.ContentPath);

            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathBrightSkyAttachments }, "Bright Sky/Attachments/", new string[] { Attachment.FileExtension }, typeof(AttachmentEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ItemPath));
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveAttachment.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void LoadAttachment(string AttachmentFilePath)
        {
            string AttachmentPath = GetRelativePath(AttachmentFilePath);

            ActiveAttachment = new Attachment(AttachmentPath);
            FillPages();
            Text = AttachmentPath + " - Attachment Editor";
        }

        private void FillPages()
        {
            FieldPage GeneralPage = new FieldPage("General", ItemFields.CreateAttachmentPanel(), ActiveAttachment);
            tcAttachment.TabPages.Clear();
            tcAttachment.TabPages.Add(GeneralPage);
            PropertyPage.AddOtherPage(tcAttachment, ActiveAttachment, GeneralPage.GetPropertyNames());
        }

        /// <summary>
        /// The path the game uses for the file: relative to the content folder of its kind, without the extension.
        /// </summary>
        private static string GetRelativePath(string ItemFilePath)
        {
            string RelativePath = ItemFilePath.Replace("\\", "/");

            int ContentIndex = RelativePath.IndexOf(Attachment.ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                RelativePath = RelativePath.Substring(ContentIndex + Attachment.ContentPath.Length);
            }

            if (RelativePath.EndsWith(Attachment.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = RelativePath.Substring(0, RelativePath.Length - Attachment.FileExtension.Length);
            }

            return RelativePath;
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            SaveItem(FilePath, null);
        }
    }
}
