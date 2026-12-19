using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ArenaClassEditor : BaseEditor
    {
        private ArenaClass EditedClass;

        public ArenaClassEditor()
        {
            InitializeComponent();
        }

        public ArenaClassEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                EditedClass = new ArenaClass();
                EditedClass.Name = Path.GetFileNameWithoutExtension(FilePath);
                SaveItem(FilePath, EditedClass.Name);
            }
            else
            {
                EditedClass = new ArenaClass(GetContentItemName(FilePath));
            }

            Text = EditedClass.Name + " - Arena Class Editor";
            pgClass.SelectedObject = EditedClass;
            foreach (string TraitPath in EditedClass.ListTraitPath)
            {
                lsTraits.Items.Add(TraitPath);
            }
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimArenaClasses }, "Life Sim/Arena Classes/", new string[] { ArenaClass.FileExtension }, typeof(ArenaClassEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedClass.Write(BW);
            Text = ItemName + " - Arena Class Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        private void btnAddTrait_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedPath = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimTraits);
            if (ListSelectedPath == null)
            {
                return;
            }

            foreach (string SelectedPath in ListSelectedPath)
            {
                if (string.IsNullOrEmpty(SelectedPath))
                {
                    continue;
                }

                string TraitPath = Path.ChangeExtension(SelectedPath, null).Substring("Content/Life Sim/Traits/".Length);
                EditedClass.ListTraitPath.Add(TraitPath);
                lsTraits.Items.Add(TraitPath);
            }
        }

        private void btnRemoveTrait_Click(object sender, EventArgs e)
        {
            if (lsTraits.SelectedIndex < 0)
            {
                return;
            }

            EditedClass.ListTraitPath.RemoveAt(lsTraits.SelectedIndex);
            lsTraits.Items.RemoveAt(lsTraits.SelectedIndex);
        }

        private static string GetContentItemName(string ItemPath)
        {
            string RootPath = Path.Combine("Content", "Life Sim", "Arena Classes");
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null);
        }
    }
}
