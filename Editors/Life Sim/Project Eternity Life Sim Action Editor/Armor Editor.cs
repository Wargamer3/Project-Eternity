using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ArmorEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Spell, Skill, Skin, Trait };

        private ItemSelectionChoices ItemSelectionChoice;

        public ArmorEditor()
        {
            InitializeComponent();
            cboCategory.Items.Add("Unarmored");
            cboCategory.Items.Add("Light Armor");
            cboCategory.Items.Add("Medium Armor");
            cboCategory.Items.Add("Heavy Armor");
            cboGroup.Items.Add("");
            cboGroup.Items.Add("Chain");
            cboGroup.Items.Add("Cloth");
            cboGroup.Items.Add("Composite");
            cboGroup.Items.Add("Leather");
            cboGroup.Items.Add("Plate");
            cboGroup.Items.Add("Skeletal");
            cboGroup.Items.Add("Wood");
            cboCategory.SelectedIndex = 0;
            cboGroup.SelectedIndex = 0;
        }

        public ArmorEditor(string FilePath, object[] Params)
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
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimArmors }, "Life Sim/Armors/", new string[] { ".pea" }, typeof(ArmorEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Armor Editor";

            Armor EditedArmor = new Armor();
            EditedArmor.Name = txtName.Text;
            EditedArmor.Description = txtDescription.Text;
            EditedArmor.Bulk = txtBulk.Text;
            EditedArmor.ItemBonus = Convert.ToInt32(txtArmorClass.Value);
            EditedArmor.DexCap = Convert.ToInt32(txtDexCap.Value);
            EditedArmor.CheckPenalty = Convert.ToInt32(txtCheckPenalty.Value);
            EditedArmor.SpeedPenaltyFeet = Convert.ToInt32(txtSpeedPenalty.Value);
            EditedArmor.StrengthRequirement = Convert.ToInt32(txtStrength.Value);
            EditedArmor.Category = Convert.ToString(cboCategory.SelectedItem);
            EditedArmor.Group = Convert.ToString(cboGroup.SelectedItem);
            foreach (object TraitRow in lsTraits.Items)
            {
                EditedArmor.ListTraitsRelativePath.Add(TraitRow.ToString());
            }

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);
            EditedArmor.Write(BW);
            BW.Close();
            FS.Close();
        }

        private void LoadCharacter(string ArmorPath)
        {
            Name = Path.GetFileNameWithoutExtension(ArmorPath);
            Armor LoadedArmor = new Armor(File.OpenRead(ArmorPath));

            this.Text = LoadedArmor.Name + " - Armor Editor";

            txtName.Text = LoadedArmor.Name;
            txtDescription.Text = LoadedArmor.Description;
            txtBulk.Text = LoadedArmor.Bulk;
            txtArmorClass.Value = LoadedArmor.ItemBonus;
            txtDexCap.Value = LoadedArmor.DexCap;
            txtCheckPenalty.Value = LoadedArmor.CheckPenalty;
            txtSpeedPenalty.Value = LoadedArmor.SpeedPenaltyFeet;
            txtStrength.Value = LoadedArmor.StrengthRequirement;
            if (!cboCategory.Items.Contains(LoadedArmor.Category))
            {
                cboCategory.Items.Add(LoadedArmor.Category);
            }
            cboCategory.SelectedItem = LoadedArmor.Category;
            if (!cboGroup.Items.Contains(LoadedArmor.Group))
            {
                cboGroup.Items.Add(LoadedArmor.Group);
            }
            cboGroup.SelectedItem = LoadedArmor.Group;
            foreach (string TraitPath in LoadedArmor.ListTraitsRelativePath)
            {
                lsTraits.Items.Add(TraitPath);
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        private void btnAddTrait_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Trait;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimTraits));
        }

        private void btnRemoveTrait_Click(object sender, EventArgs e)
        {
            if (lsTraits.SelectedIndex >= 0)
            {
                lsTraits.Items.RemoveAt(lsTraits.SelectedIndex);
            }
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
