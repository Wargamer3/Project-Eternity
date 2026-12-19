using System;
using System.IO;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ArenaCreatureEditor : BaseEditor
    {
        private ArenaCreature EditedCreature;

        public ArenaCreatureEditor()
        {
            InitializeComponent();
        }

        public ArenaCreatureEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                EditedCreature = new ArenaCreature();
                EditedCreature.Name = Path.GetFileNameWithoutExtension(FilePath);
                SaveItem(FilePath, EditedCreature.Name);
            }
            else
            {
                EditedCreature = new ArenaCreature(GetContentItemName(FilePath));
            }

            Text = EditedCreature.Name + " - Arena Creature Editor";
            pgCreature.SelectedObject = EditedCreature;
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimArenaCreatures }, "Life Sim/Arena Creatures/", new string[] { ArenaCreature.FileExtension }, typeof(ArenaCreatureEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedCreature.Write(BW);
            Text = ItemName + " - Arena Creature Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        private static string GetContentItemName(string ItemPath)
        {
            string RootPath = Path.Combine("Content", "Life Sim", "Arena Creatures");
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null);
        }
    }
}
