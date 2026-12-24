using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// Imports what Dark Cloud 2's dungeons need from the player's disc into Content/Bright Sky 2.
    /// The disc must first be extracted and unpacked with the Dark Cloud 2 Explorer, and its models exported to glTF.
    /// </summary>
    public partial class DarkCloud2ImportEditor : BaseEditor
    {
        public DarkCloud2ImportEditor()
        {
            InitializeComponent();
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[0], "Dark Cloud 2 Import", new string[0], typeof(DarkCloud2ImportEditor)),
            };

            return Info;
        }

        private void btnExtractedFolder_Click(object sender, EventArgs e)
        {
            string SelectedFolder = GetSelectedFolder("Folder holding the extracted disc files (" + DarkCloud2Import.ExecutableName + ")", txtExtractedFolder.Text);
            if (SelectedFolder.Length > 0)
            {
                txtExtractedFolder.Text = SelectedFolder;
            }
        }

        private void btnUnpackedFolder_Click(object sender, EventArgs e)
        {
            string SelectedFolder = GetSelectedFolder("Folder holding the unpacked DATA.DAT files (DATA_unpacked)", txtUnpackedFolder.Text);
            if (SelectedFolder.Length > 0)
            {
                txtUnpackedFolder.Text = SelectedFolder;
            }
        }

        private void btnGltfFolder_Click(object sender, EventArgs e)
        {
            string SelectedFolder = GetSelectedFolder("Folder of the Dark Cloud 2 Explorer's glTF export (glTF)", txtGltfFolder.Text);
            if (SelectedFolder.Length > 0)
            {
                txtGltfFolder.Text = SelectedFolder;
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            DarkCloud2Import ActiveImport = new DarkCloud2Import(txtExtractedFolder.Text, txtUnpackedFolder.Text, txtGltfFolder.Text);

            ActiveImport.Files.AreReplaced = chkReplace.Checked;

            string MissingFilePath = ActiveImport.GetMissingFilePath();
            if (MissingFilePath.Length > 0)
            {
                txtReport.Text = "Missing file: " + MissingFilePath;
                return;
            }

            Cursor = Cursors.WaitCursor;
            List<string> ListReport = ActiveImport.Import();
            string KeptReport = ActiveImport.Files.GetReport();
            if (KeptReport.Length > 0)
            {
                ListReport.Insert(0, KeptReport);
            }

            txtReport.Text = string.Join(Environment.NewLine, ListReport);
            Cursor = Cursors.Default;
        }

        private static string GetSelectedFolder(string Description, string InitialFolder)
        {
            FolderBrowserDialog FolderDialog = new FolderBrowserDialog();
            FolderDialog.Description = Description;
            FolderDialog.UseDescriptionForTitle = true;

            if (Directory.Exists(InitialFolder))
            {
                FolderDialog.SelectedPath = InitialFolder;
            }

            if (FolderDialog.ShowDialog() == DialogResult.OK)
            {
                return FolderDialog.SelectedPath;
            }

            return string.Empty;
        }
    }
}
