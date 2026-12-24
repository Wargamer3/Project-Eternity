using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;

namespace ProjectEternity.Editors.BrightSkyImport
{
    /// <summary>
    /// Imports the weapons, attachments and monsters of the player's Dark Cloud disc into Content/Bright Sky.
    /// The disc must first be extracted and unpacked with the Dark Cloud Explorer, and its models exported to glTF for the dungeons.
    /// </summary>
    public partial class DarkCloudImportEditor : BaseEditor
    {
        private readonly List<DarkCloudImport.Languages> ListLanguage;

        public DarkCloudImportEditor()
        {
            InitializeComponent();

            ListLanguage = new List<DarkCloudImport.Languages>();
            ListLanguage.Add(DarkCloudImport.Languages.EnglishUS);
            ListLanguage.Add(DarkCloudImport.Languages.EnglishUK);
            ListLanguage.Add(DarkCloudImport.Languages.French);
            ListLanguage.Add(DarkCloudImport.Languages.German);
            ListLanguage.Add(DarkCloudImport.Languages.Italian);
            ListLanguage.Add(DarkCloudImport.Languages.Spanish);

            foreach (DarkCloudImport.Languages ActiveLanguage in ListLanguage)
            {
                cboLanguage.Items.Add(ActiveLanguage.ToString());
            }

            cboLanguage.SelectedIndex = 0;
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[0], "Dark Cloud Import", new string[0], typeof(DarkCloudImportEditor)),
            };

            return Info;
        }

        private void btnExtractedFolder_Click(object sender, EventArgs e)
        {
            string SelectedFolder = GetSelectedFolder("Folder holding the extracted disc files (" + DarkCloudImport.ExecutableName + ")", txtExtractedFolder.Text);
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
            string SelectedFolder = GetSelectedFolder("Folder of the Dark Cloud Explorer's glTF export (glTF)", txtGltfFolder.Text);
            if (SelectedFolder.Length > 0)
            {
                txtGltfFolder.Text = SelectedFolder;
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            DarkCloudImport ActiveImport = new DarkCloudImport(txtExtractedFolder.Text, txtUnpackedFolder.Text, ListLanguage[cboLanguage.SelectedIndex]);

            ActiveImport.Files.AreReplaced = chkReplace.Checked;

            string MissingFilePath = ActiveImport.GetMissingFilePath();
            if (MissingFilePath.Length > 0)
            {
                txtReport.Text = "Missing file: " + MissingFilePath;
                return;
            }

            Cursor = Cursors.WaitCursor;
            string Report = ActiveImport.Import();

            DarkCloudAssetCopy ActiveAssetCopy = new DarkCloudAssetCopy(txtUnpackedFolder.Text, txtGltfFolder.Text);
            foreach (string ReportLine in ActiveAssetCopy.Copy())
            {
                Report += Environment.NewLine + ReportLine;
            }

            txtReport.Text = Report;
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
