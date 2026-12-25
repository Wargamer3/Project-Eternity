using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // Edits the rules of a world. Every row of the table is something each character gains at a level: the level can be typed in the table, past 20 as well.
    public partial class WorldRulesEditor : BaseEditor
    {
        private const int LevelColumn = 0;
        private const int GainColumn = 1;
        private const int DetailsColumn = 2;
        private const string NewGainTypeName = "Automatic Bonus";

        private WorldRules EditedRules;
        private bool AllowEvents = true;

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

            List<string> ListGainTypeName = new List<string>(LifeSimCharacterParams.DicUnlockableItemTypeByName.Keys);
            ListGainTypeName.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string GainTypeName in ListGainTypeName)
            {
                cbGainType.Items.Add(GainTypeName);
            }

            Text = EditedRules.Name + " - World Rules Editor";
            pgRules.SelectedObject = EditedRules;
            foreach (string IgnoredTraitPath in EditedRules.ListIgnoredWeaponTraitPath)
            {
                lsIgnoredTraits.Items.Add(IgnoredTraitPath);
            }

            ShowLevelGains(0);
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
            SortLevelGains();
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);
            EditedRules.Write(BW);
            Text = ItemName + " - World Rules Editor";
        }

        // The gains of a level keep their order: a choice can depend on the one before it.
        private void SortLevelGains()
        {
            for (int G = 1; G < EditedRules.ListLevelGain.Count; G++)
            {
                LevelGain MovedGain = EditedRules.ListLevelGain[G];
                int Position = G;
                while (Position > 0 && EditedRules.ListLevelGain[Position - 1].Level > MovedGain.Level)
                {
                    --Position;
                }

                EditedRules.ListLevelGain.RemoveAt(G);
                EditedRules.ListLevelGain.Insert(Position, MovedGain);
            }
        }

        private void ShowLevelGains(int SelectedIndex)
        {
            AllowEvents = false;
            dgvLevelGains.Rows.Clear();
            foreach (LevelGain ActiveGain in EditedRules.ListLevelGain)
            {
                dgvLevelGains.Rows.Add(ActiveGain.Level, ActiveGain.Gain.UnlcokableTypeName, GetDetails(ActiveGain.Gain));
            }

            if (SelectedIndex >= 0 && SelectedIndex < dgvLevelGains.Rows.Count)
            {
                dgvLevelGains.CurrentCell = dgvLevelGains.Rows[SelectedIndex].Cells[LevelColumn];
            }

            AllowEvents = true;
            ShowSelectedGain();
        }

        // The settings of a gain as text, without those left empty or off.
        private static string GetDetails(UnlcokableItemType Gain)
        {
            List<string> ListDetail = new List<string>();
            foreach (PropertyDescriptor Setting in TypeDescriptor.GetProperties(Gain))
            {
                string SettingText = Setting.Converter.ConvertToString(Setting.GetValue(Gain));
                if (!string.IsNullOrEmpty(SettingText) && SettingText != bool.FalseString)
                {
                    ListDetail.Add(Setting.Name + ": " + SettingText);
                }
            }

            return string.Join(", ", ListDetail);
        }

        private int GetSelectedIndex()
        {
            if (dgvLevelGains.CurrentCell == null)
            {
                return -1;
            }

            return dgvLevelGains.CurrentCell.RowIndex;
        }

        private void ShowSelectedGain()
        {
            int SelectedIndex = GetSelectedIndex();
            bool HasSelection = SelectedIndex >= 0;
            AllowEvents = false;
            cbGainType.Enabled = HasSelection;
            btnCopyGain.Enabled = HasSelection;
            btnRemoveGain.Enabled = HasSelection;
            if (HasSelection)
            {
                UnlcokableItemType SelectedGain = EditedRules.ListLevelGain[SelectedIndex].Gain;
                cbGainType.SelectedItem = SelectedGain.UnlcokableTypeName;
                pgGain.SelectedObject = SelectedGain;
            }
            else
            {
                cbGainType.SelectedIndex = -1;
                pgGain.SelectedObject = null;
            }

            AllowEvents = true;
        }

        private void AddLevelGain(int Level, UnlcokableItemType Gain)
        {
            int Position = GetSelectedIndex() + 1;
            EditedRules.ListLevelGain.Insert(Position, new LevelGain(Level, Gain));
            ShowLevelGains(Position);
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            dgvLevelGains.EndEdit();
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
            ShowLevelGains(GetSelectedIndex());
        }

        private void btnAddGain_Click(object sender, EventArgs e)
        {
            int Level = 1;
            int SelectedIndex = GetSelectedIndex();
            if (SelectedIndex >= 0)
            {
                Level = EditedRules.ListLevelGain[SelectedIndex].Level;
            }

            AddLevelGain(Level, LifeSimCharacterParams.DicUnlockableItemTypeByName[NewGainTypeName].Copy());
        }

        private void btnCopyGain_Click(object sender, EventArgs e)
        {
            LevelGain CopiedGain = EditedRules.ListLevelGain[GetSelectedIndex()];
            AddLevelGain(CopiedGain.Level + 1, CopiedGain.Gain.Copy());
        }

        private void btnRemoveGain_Click(object sender, EventArgs e)
        {
            int SelectedIndex = GetSelectedIndex();
            EditedRules.ListLevelGain.RemoveAt(SelectedIndex);
            ShowLevelGains(Math.Min(SelectedIndex, EditedRules.ListLevelGain.Count - 1));
        }

        private void dgvLevelGains_SelectionChanged(object sender, EventArgs e)
        {
            if (AllowEvents)
            {
                ShowSelectedGain();
            }
        }

        // Text that is no level puts the level back.
        private void dgvLevelGains_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            DataGridViewCell LevelCell = dgvLevelGains.Rows[e.RowIndex].Cells[LevelColumn];
            LevelGain EditedGain = EditedRules.ListLevelGain[e.RowIndex];
            int TypedLevel;
            if (int.TryParse(Convert.ToString(LevelCell.Value), out TypedLevel) && TypedLevel >= 1)
            {
                EditedGain.Level = TypedLevel;
            }

            LevelCell.Value = EditedGain.Level;
        }

        private void cbGainType_SelectedIndexChanged(object sender, EventArgs e)
        {
            int SelectedIndex = GetSelectedIndex();
            if (!AllowEvents || SelectedIndex < 0 || cbGainType.SelectedItem == null)
            {
                return;
            }

            LevelGain ChangedGain = EditedRules.ListLevelGain[SelectedIndex];
            ChangedGain.Gain = LifeSimCharacterParams.DicUnlockableItemTypeByName[cbGainType.SelectedItem.ToString()].Copy();
            pgGain.SelectedObject = ChangedGain.Gain;
            ShowGainText(SelectedIndex);
        }

        private void pgGain_PropertyValueChanged(object s, PropertyValueChangedEventArgs e)
        {
            ShowGainText(GetSelectedIndex());
        }

        private void ShowGainText(int GainIndex)
        {
            UnlcokableItemType ShownGain = EditedRules.ListLevelGain[GainIndex].Gain;
            dgvLevelGains.Rows[GainIndex].Cells[GainColumn].Value = ShownGain.UnlcokableTypeName;
            dgvLevelGains.Rows[GainIndex].Cells[DetailsColumn].Value = GetDetails(ShownGain);
        }

        private void btnAddIgnoredTrait_Click(object sender, EventArgs e)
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

                string TraitPath = Path.ChangeExtension(SelectedPath, null).Substring("Content/Life Sim/Traits/".Length).Replace('\\', '/');
                EditedRules.ListIgnoredWeaponTraitPath.Add(TraitPath);
                lsIgnoredTraits.Items.Add(TraitPath);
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

        private static string GetContentItemName(string ItemPath)
        {
            string RelativePath = Path.GetRelativePath(WorldRules.FolderPath, ItemPath).Replace('\\', '/');
            return RelativePath.Substring(0, RelativePath.Length - WorldRules.FileExtension.Length);
        }
    }
}
