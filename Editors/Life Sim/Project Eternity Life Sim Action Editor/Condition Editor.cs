using System;
using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ConditionEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Trait, Action, Skill, Skin,  };

        private ItemSelectionChoices ItemSelectionChoice;
        // The condition being edited: the grid edits its rules, the other controls its name, description and disabled traits.
        private Condition EditedCondition;

        public ConditionEditor()
        {
            InitializeComponent();
            EditedCondition = new Condition();
            pgRules.SelectedObject = EditedCondition;
            gbBaseStats.Hide();
            gbBonusStats.Hide();
            gbRangeStats.Hide();
            tabControl1.Hide();
            groupBox2.Text = "Traits to Disable";
        }

        public ConditionEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadCondition(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimConditions }, "Life Sim/Conditions/", new string[] { ".pec" }, typeof(ConditionEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Condition Editor";

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            EditedCondition.Name = txtName.Text;
            EditedCondition.Description = txtDescription.Text;
            EditedCondition.ListTraitToDisable.Clear();
            for (int T = 0; T < lsTraits.Items.Count; ++T)
            {
                EditedCondition.ListTraitToDisable.Add(lsTraits.Items[T].ToString());
            }

            EditedCondition.Write(BW);
            FS.Close();
            BW.Close();
        }

        private void LoadCondition(string ConditionPath)
        {
            Name = ConditionPath.Substring(0, ConditionPath.Length - 4).Substring(28);

            EditedCondition = new Condition(Name);
            pgRules.SelectedObject = EditedCondition;

            this.Text = Name + " - Condition Editor";

            txtName.Text = EditedCondition.Name;
            txtDescription.Text = EditedCondition.Description;
            lsTraits.Items.AddRange(EditedCondition.ListTraitToDisable.ToArray());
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
                    case ItemSelectionChoices.Trait:
                        Name = Items[I].Substring(0, Items[I].Length - 4).Substring(24);
                        if (!lsTraits.Items.Contains(Name))
                        {
                            lsTraits.Items.Add(Name);
                        }
                        break;

                    case ItemSelectionChoices.Action:
                        break;

                    case ItemSelectionChoices.Skill:
                        break;
                }
            }
        }
    }
}
