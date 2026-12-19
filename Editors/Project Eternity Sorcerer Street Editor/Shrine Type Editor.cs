using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.SorcererStreetShrineEditor
{
    public partial class ShrineTypeEditor : BaseEditor
    {
        private readonly List<string> ListEventPath;

        public ShrineTypeEditor()
        {
            ListEventPath = new List<string>();
            InitializeComponent();
            FilePath = null;
        }

        public ShrineTypeEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream FS = File.Create(FilePath);
                FS.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadShrineType(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathSorcererStreetShrines }, "Sorcerer Street/Shrines/", new string[] { ShrineType.FileExtension }, typeof(ShrineTypeEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            BW.Write(ListEventPath.Count);
            foreach (string EventPath in ListEventPath)
            {
                BW.Write(EventPath);
            }
        }

        private void LoadShrineType(string ShrineTypeFilePath)
        {
            string ShrineTypeName = ShrineTypeFilePath.Substring(ShrineType.FolderPath.Length, ShrineTypeFilePath.Length - ShrineType.FolderPath.Length - ShrineType.FileExtension.Length);
            ShrineType LoadedShrineType = new ShrineType(ShrineTypeName);

            this.Text = LoadedShrineType.Name + " - Project Eternity Shrine Type Editor";

            ListEventPath.Clear();
            ListEventPath.AddRange(LoadedShrineType.ListEventPath);
            ShowEvents(-1);
        }

        private void ShowEvents(int SelectedEventIndex)
        {
            lstEvent.Items.Clear();
            for (int E = 0; E < ListEventPath.Count; E++)
            {
                lstEvent.Items.Add((E + 1) + ". " + ListEventPath[E]);
            }

            lstEvent.SelectedIndex = SelectedEventIndex;
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, null);
        }

        private void btnAddEvent_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedItem = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetShrineEvents);
            if (ListSelectedItem == null)
            {
                return;
            }

            int InsertionIndex = ListEventPath.Count;
            if (lstEvent.SelectedIndex >= 0)
            {
                InsertionIndex = lstEvent.SelectedIndex + 1;
            }

            foreach (string SelectedItem in ListSelectedItem)
            {
                if (SelectedItem != null)
                {
                    ListEventPath.Insert(InsertionIndex, SelectedItem.Substring(ShrineEvent.FolderPath.Length, SelectedItem.Length - ShrineEvent.FolderPath.Length - ShrineEvent.FileExtension.Length));
                    InsertionIndex++;
                }
            }

            ShowEvents(InsertionIndex - 1);
        }

        private void btnRemoveEvent_Click(object sender, EventArgs e)
        {
            int SelectedEventIndex = lstEvent.SelectedIndex;
            if (SelectedEventIndex < 0)
            {
                return;
            }

            ListEventPath.RemoveAt(SelectedEventIndex);
            ShowEvents(Math.Min(SelectedEventIndex, ListEventPath.Count - 1));
        }

        private void btnMoveEventUp_Click(object sender, EventArgs e)
        {
            int SelectedEventIndex = lstEvent.SelectedIndex;
            if (SelectedEventIndex <= 0)
            {
                return;
            }

            string MovedEventPath = ListEventPath[SelectedEventIndex];
            ListEventPath[SelectedEventIndex] = ListEventPath[SelectedEventIndex - 1];
            ListEventPath[SelectedEventIndex - 1] = MovedEventPath;
            ShowEvents(SelectedEventIndex - 1);
        }

        private void btnMoveEventDown_Click(object sender, EventArgs e)
        {
            int SelectedEventIndex = lstEvent.SelectedIndex;
            if (SelectedEventIndex < 0 || SelectedEventIndex >= ListEventPath.Count - 1)
            {
                return;
            }

            string MovedEventPath = ListEventPath[SelectedEventIndex];
            ListEventPath[SelectedEventIndex] = ListEventPath[SelectedEventIndex + 1];
            ListEventPath[SelectedEventIndex + 1] = MovedEventPath;
            ShowEvents(SelectedEventIndex + 1);
        }
    }
}
