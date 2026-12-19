using System;
using System.IO;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ArenaDeployableEditor : BaseEditor
    {
        private ArenaDeployable EditedDeployable;

        public ArenaDeployableEditor()
        {
            InitializeComponent();
        }

        public ArenaDeployableEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                EditedDeployable = new ArenaDeployable();
                EditedDeployable.Name = Path.GetFileNameWithoutExtension(FilePath);
                SaveItem(FilePath, EditedDeployable.Name);
            }
            else
            {
                EditedDeployable = new ArenaDeployable(GetContentItemName(FilePath));
            }

            Text = EditedDeployable.Name + " - Arena Deployable Editor";
            pgDeployable.SelectedObject = EditedDeployable;
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimArenaDeployables }, "Life Sim/Arena Deployables/", new string[] { ArenaDeployable.FileExtension }, typeof(ArenaDeployableEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedDeployable.Write(BW);
            Text = ItemName + " - Arena Deployable Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        private static string GetContentItemName(string ItemPath)
        {
            string RootPath = Path.Combine("Content", "Life Sim", "Arena Deployables");
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null);
        }
    }
}
