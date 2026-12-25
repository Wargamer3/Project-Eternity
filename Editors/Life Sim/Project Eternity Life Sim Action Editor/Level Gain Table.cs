using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // A table of what characters gain by level, for the rules of a world or for one character. The level can be typed in the table, past 20 as well.
    public partial class LevelGainTable : UserControl
    {
        private const int LevelColumn = 0;
        private const int GainColumn = 1;
        private const int DetailsColumn = 2;
        private const string NewGainTypeName = "Automatic Bonus";

        private List<LevelGain> ListLevelGain;
        private bool AllowEvents = true;

        public LevelGainTable()
        {
            InitializeComponent();
            ListLevelGain = new List<LevelGain>();
        }

        // The table edits the list itself.
        public void ShowGains(List<LevelGain> ListLevelGain)
        {
            this.ListLevelGain = ListLevelGain;
            List<string> ListGainTypeName = new List<string>(LifeSimCharacterParams.DicUnlockableItemTypeByName.Keys);
            ListGainTypeName.Sort(StringComparer.OrdinalIgnoreCase);
            cbGainType.Items.Clear();
            foreach (string GainTypeName in ListGainTypeName)
            {
                cbGainType.Items.Add(GainTypeName);
            }

            ShowLevelGains(0);
        }

        // Keeps the level being typed and puts the gains in the order of their levels.
        public void FinishEditing()
        {
            dgvLevelGains.EndEdit();
            SortLevelGains();
            ShowLevelGains(GetSelectedIndex());
        }

        // The gains of a level keep their order: a choice can depend on the one before it.
        private void SortLevelGains()
        {
            for (int G = 1; G < ListLevelGain.Count; G++)
            {
                LevelGain MovedGain = ListLevelGain[G];
                int Position = G;
                while (Position > 0 && ListLevelGain[Position - 1].Level > MovedGain.Level)
                {
                    --Position;
                }

                ListLevelGain.RemoveAt(G);
                ListLevelGain.Insert(Position, MovedGain);
            }
        }

        private void ShowLevelGains(int SelectedIndex)
        {
            AllowEvents = false;
            dgvLevelGains.Rows.Clear();
            foreach (LevelGain ActiveGain in ListLevelGain)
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
                UnlcokableItemType SelectedGain = ListLevelGain[SelectedIndex].Gain;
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
            ListLevelGain.Insert(Position, new LevelGain(Level, Gain));
            ShowLevelGains(Position);
        }

        private void btnAddGain_Click(object sender, EventArgs e)
        {
            int Level = 1;
            int SelectedIndex = GetSelectedIndex();
            if (SelectedIndex >= 0)
            {
                Level = ListLevelGain[SelectedIndex].Level;
            }

            AddLevelGain(Level, LifeSimCharacterParams.DicUnlockableItemTypeByName[NewGainTypeName].Copy());
        }

        private void btnCopyGain_Click(object sender, EventArgs e)
        {
            LevelGain CopiedGain = ListLevelGain[GetSelectedIndex()];
            AddLevelGain(CopiedGain.Level + 1, CopiedGain.Gain.Copy());
        }

        private void btnRemoveGain_Click(object sender, EventArgs e)
        {
            int SelectedIndex = GetSelectedIndex();
            ListLevelGain.RemoveAt(SelectedIndex);
            ShowLevelGains(Math.Min(SelectedIndex, ListLevelGain.Count - 1));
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
            LevelGain EditedGain = ListLevelGain[e.RowIndex];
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

            LevelGain ChangedGain = ListLevelGain[SelectedIndex];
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
            UnlcokableItemType ShownGain = ListLevelGain[GainIndex].Gain;
            dgvLevelGains.Rows[GainIndex].Cells[GainColumn].Value = ShownGain.UnlcokableTypeName;
            dgvLevelGains.Rows[GainIndex].Cells[DetailsColumn].Value = GetDetails(ShownGain);
        }
    }
}
