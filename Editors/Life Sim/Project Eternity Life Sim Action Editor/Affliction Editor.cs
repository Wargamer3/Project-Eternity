using System;
using System.IO;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class AfflictionEditor : BaseEditor
    {
        // The affliction being edited: the grid edits all of it, its stages, their damage and their conditions included.
        private Affliction EditedAffliction;

        public AfflictionEditor()
        {
            InitializeComponent();
            EditedAffliction = new Affliction();
            pgAffliction.SelectedObject = EditedAffliction;
        }

        public AfflictionEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream FS = File.Create(FilePath);
                FS.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadAffliction(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimAfflictions }, "Life Sim/Afflictions/", new string[] { ".peaf" }, typeof(AfflictionEditor), true, null, false),
            };
            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Affliction Editor";
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);
            EditedAffliction.Write(BW);
            BW.Close();
            FS.Close();
        }

        private void LoadAffliction(string AfflictionPath)
        {
            Name = AfflictionPath.Substring(0, AfflictionPath.Length - 5).Substring(29);
            EditedAffliction = new Affliction(Name);
            pgAffliction.SelectedObject = EditedAffliction;
            this.Text = Name + " - Affliction Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }
    }
}
