using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // Edits the rules of a world: its numbers and names, the feats and spells it has or reads from other files, and what every character gains by level.
    public partial class WorldRulesEditor : BaseEditor
    {
        private const string ContentFolderPath = "Content/Life Sim/";

        private WorldRules EditedRules;

        public WorldRulesEditor()
        {
            InitializeComponent();
        }

        public WorldRulesEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            LifeSimCharacterParams.Init();
            if (!File.Exists(FilePath))
            {
                EditedRules = new WorldRules();
                EditedRules.Name = Path.GetFileNameWithoutExtension(FilePath);
                SaveItem(FilePath, EditedRules.Name);
            }
            else
            {
                EditedRules = new WorldRules(GetContentItemName(FilePath));
            }

            Text = EditedRules.Name + " - World Rules Editor";
            pgRules.SelectedObject = EditedRules;
            foreach (string IgnoredTraitPath in EditedRules.ListIgnoredWeaponTraitPath)
            {
                lsIgnoredTraits.Items.Add(IgnoredTraitPath);
            }

            ShowContentFolders();
            foreach (ContentReplacement ActiveReplacement in EditedRules.ListContentReplacement)
            {
                dgvReplacements.Rows.Add(ActiveReplacement.PrintedPath, ActiveReplacement.ReplacementPath);
            }

            tblLevelGains.ShowGains(EditedRules.ListLevelGain);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimWorldRules }, "Life Sim/Rules/", new string[] { WorldRules.FileExtension }, typeof(WorldRulesEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedRules.Write(BW);
            Text = ItemName + " - World Rules Editor";
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            tblLevelGains.FinishEditing();
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        // The folders that exist, and those the rules name whose files are gone.
        private void ShowContentFolders()
        {
            List<string> ListFolder = RuleContent.GetFolders();
            foreach (string ContentFolder in EditedRules.ListContentFolder)
            {
                if (!ListFolder.Contains(ContentFolder))
                {
                    ListFolder.Add(ContentFolder);
                }
            }

            foreach (string ShownFolder in ListFolder)
            {
                lsContentFolders.Items.Add(ShownFolder, EditedRules.ListContentFolder.Contains(ShownFolder));
            }
        }

        private void lsContentFolders_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            string ChangedFolder = lsContentFolders.Items[e.Index].ToString();
            EditedRules.ListContentFolder.Remove(ChangedFolder);
            if (e.NewValue == CheckState.Checked)
            {
                EditedRules.ListContentFolder.Add(ChangedFolder);
            }
        }

        private void btnAddIgnoredTrait_Click(object sender, EventArgs e)
        {
            foreach (string TraitPath in SelectContent(EditorHelper.GUIRootPathLifeSimTraits))
            {
                string IgnoredTraitPath = TraitPath.Substring("Traits/".Length);
                EditedRules.ListIgnoredWeaponTraitPath.Add(IgnoredTraitPath);
                lsIgnoredTraits.Items.Add(IgnoredTraitPath);
            }
        }

        private void btnRemoveIgnoredTrait_Click(object sender, EventArgs e)
        {
            if (lsIgnoredTraits.SelectedIndex < 0)
            {
                return;
            }

            EditedRules.ListIgnoredWeaponTraitPath.RemoveAt(lsIgnoredTraits.SelectedIndex);
            lsIgnoredTraits.Items.RemoveAt(lsIgnoredTraits.SelectedIndex);
        }

        private void btnReplaceFeat_Click(object sender, EventArgs e)
        {
            AddReplacement(EditorHelper.GUIRootPathLifeSimFeats);
        }

        private void btnReplaceSpell_Click(object sender, EventArgs e)
        {
            AddReplacement(EditorHelper.GUIRootPathLifeSimSpells);
        }

        private void btnReplaceTrait_Click(object sender, EventArgs e)
        {
            AddReplacement(EditorHelper.GUIRootPathLifeSimTraits);
        }

        // Asks for the printed one, then for the one that takes its place.
        private void AddReplacement(string RootPath)
        {
            List<string> ListPrintedPath = SelectContent(RootPath);
            if (ListPrintedPath.Count == 0)
            {
                return;
            }

            List<string> ListReplacementPath = SelectContent(RootPath);
            if (ListReplacementPath.Count > 0)
            {
                AddReplacement(new ContentReplacement(ListPrintedPath[0], ListReplacementPath[0]));
            }
        }

        // A printed one has a single replacement: the new one takes the place of the last.
        private void AddReplacement(ContentReplacement NewReplacement)
        {
            for (int R = EditedRules.ListContentReplacement.Count - 1; R >= 0; R--)
            {
                if (EditedRules.ListContentReplacement[R].PrintedPath == NewReplacement.PrintedPath)
                {
                    RemoveReplacement(R);
                }
            }

            EditedRules.ListContentReplacement.Add(NewReplacement);
            dgvReplacements.Rows.Add(NewReplacement.PrintedPath, NewReplacement.ReplacementPath);
        }

        private void RemoveReplacement(int ReplacementIndex)
        {
            EditedRules.ListContentReplacement.RemoveAt(ReplacementIndex);
            dgvReplacements.Rows.RemoveAt(ReplacementIndex);
        }

        private void btnRemoveReplacement_Click(object sender, EventArgs e)
        {
            if (dgvReplacements.CurrentCell != null)
            {
                RemoveReplacement(dgvReplacements.CurrentCell.RowIndex);
            }
        }

        // The paths chosen in the list of the editor, from the folder of their kind and without extension, such as Feats/Pathfinder 2e/Toughness.
        private static List<string> SelectContent(string RootPath)
        {
            List<string> ListContentPath = new List<string>();
            List<string> ListSelectedPath = EditorHelper.ShowContextMenuWithItem(RootPath);
            if (ListSelectedPath == null)
            {
                return ListContentPath;
            }

            foreach (string SelectedPath in ListSelectedPath)
            {
                if (!string.IsNullOrEmpty(SelectedPath))
                {
                    ListContentPath.Add(Path.ChangeExtension(SelectedPath, null).Replace('\\', '/').Substring(ContentFolderPath.Length));
                }
            }

            return ListContentPath;
        }

        private static string GetContentItemName(string ItemPath)
        {
            string RelativePath = Path.GetRelativePath(WorldRules.FolderPath, ItemPath).Replace('\\', '/');
            return RelativePath.Substring(0, RelativePath.Length - WorldRules.FileExtension.Length);
        }
    }
}
