using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ShieldEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Spell, Skill, Skin,  };

        private ItemSelectionChoices ItemSelectionChoice;

        public ShieldEditor()
        {
            InitializeComponent();
        }

        public ShieldEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                txtName.Text = Path.GetFileNameWithoutExtension(FilePath);
                SaveItem(FilePath, txtName.Text);
            }

            LoadCharacter(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimShields }, "Life Sim/Shields/", new string[] { ".pes" }, typeof(ShieldEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Shield Editor";

            Shield EditedShield = new Shield();
            EditedShield.Name = txtName.Text;
            EditedShield.Description = txtDescription.Text;
            EditedShield.Bulk = txtBulk.Text;
            EditedShield.RaisedBonus = Convert.ToInt32(txtArmorClass.Value);
            EditedShield.Hardness = Convert.ToInt32(txtHardness.Value);
            EditedShield.HitPoints = Convert.ToInt32(txtHitPoints.Value);
            EditedShield.BrokenThreshold = Convert.ToInt32(txtBrokenThreshold.Value);
            EditedShield.SpeedPenaltyFeet = Convert.ToInt32(txtSpeedPenalty.Value);

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);
            EditedShield.Write(BW);
            BW.Close();
            FS.Close();
        }

        private void LoadCharacter(string ShieldPath)
        {
            Name = Path.GetFileNameWithoutExtension(ShieldPath);

            Shield LoadedShield = new Shield(File.OpenRead(ShieldPath));

            this.Text = LoadedShield.Name + " - Shield Editor";

            txtName.Text = LoadedShield.Name;
            txtDescription.Text = LoadedShield.Description;
            txtBulk.Text = LoadedShield.Bulk;
            txtArmorClass.Value = LoadedShield.RaisedBonus;
            txtHardness.Value = LoadedShield.Hardness;
            txtHitPoints.Value = LoadedShield.HitPoints;
            txtBrokenThreshold.Value = LoadedShield.BrokenThreshold;
            txtSpeedPenalty.Value = LoadedShield.SpeedPenaltyFeet;

        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        #region Skills

        private void lsActions_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void btnAddAction_Click(object sender, EventArgs e)
        {

        }

        private void btnSetAction_Click(object sender, EventArgs e)
        {

        }

        private void btnDeleteAction_Click(object sender, EventArgs e)
        {

        }

        private void txtActionCost_ValueChanged(object sender, EventArgs e)
        {

        }

        private void lsPassiveSkills_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void btnAddSkill_Click(object sender, EventArgs e)
        {

        }

        private void btnSetSkill_Click(object sender, EventArgs e)
        {

        }

        private void btnDeleteSkill_Click(object sender, EventArgs e)
        {

        }

        #endregion

        protected void ListMenuItemsSelected(List<string> Items)
        {
            if (Items == null)
            {
                return;
            }

            string Name;
            for (int I = 0; I < Items.Count; I++)
            {
                switch (ItemSelectionChoice)
                {
                    case ItemSelectionChoices.Spell:
                        break;

                    case ItemSelectionChoices.Skill:
                        break;
                }
            }
        }
    }
}
