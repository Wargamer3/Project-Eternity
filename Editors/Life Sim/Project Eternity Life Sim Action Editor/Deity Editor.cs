using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class DeityEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Category, FavoredWeapon };

        private ItemSelectionChoices ItemSelectionChoice;
        private bool AllowEvents = true;

        public DeityEditor()
        {
            InitializeComponent();
        }

        public DeityEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadDeity(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimCharacterDeities }, "Life Sim/Deities/", new string[] { ".ped" }, typeof(DeityEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Deity Editor";

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);

            BW.Write(txtCategory.Text);
            BW.Write(txtEdicts.Text);
            BW.Write(txtAnathema.Text);
            BW.Write(txtAreasOfConcern.Text);
            BW.Write(txtReligiousSymbol.Text);
            BW.Write(txtSacredAnimal.Text);
            BW.Write(txtSacredColors.Text);

            BW.Write(rbDeity.Checked);
            if (rbDeity.Checked)
            {
                BW.Write(txtParentPanthenon.Text);
            }
            else
            {
                BW.Write((byte)lsPanthenonMembers.Items.Count);
                for (int M = 0; M < lsPanthenonMembers.Items.Count; ++M)
                {
                    BW.Write(lsPanthenonMembers.Items[M].ToString());
                }
            }

            BW.Write(txtDivineAttribute.Text);
            BW.Write(txtDivineSkill.Text);

            string[] ArrayFavoredWeapon = txtFavoredWeapon.Text.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            BW.Write((byte)ArrayFavoredWeapon.Length);
            foreach (string FavoredWeapon in ArrayFavoredWeapon)
            {
                BW.Write(FavoredWeapon);
            }

            BW.Write((byte)lsDomains.Items.Count);
            for (int M = 0; M < lsDomains.Items.Count; ++M)
            {
                BW.Write(lsDomains.Items[M].ToString());
            }

            BW.Write((byte)lsAlternateDomains.Items.Count);
            for (int M = 0; M < lsAlternateDomains.Items.Count; ++M)
            {
                BW.Write(lsAlternateDomains.Items[M].ToString());
            }

            BW.Write((byte)lsClericSpells.Items.Count);
            foreach (DevoteeSpell ActiveSpell in lsClericSpells.Items)
            {
                ActiveSpell.Write(BW);
            }

            BW.Write((byte)lsUnlockables.Items.Count);
            foreach (Unlockable ActiveUnlockable in lsUnlockables.Items)
            {
                ActiveUnlockable.Write(BW);
            }

            BW.Write(txtDivineIntercessionDescription.Text);
            BW.Write(txtMinorBoon.Text);
            BW.Write(txtModerateBoon.Text);
            BW.Write(txtMajorBoon.Text);
            BW.Write(txtMinorCurse.Text);
            BW.Write(txtModerateCurse.Text);
            BW.Write(txtMajorCurse.Text);

            FS.Close();
            BW.Close();
        }

        private void LoadDeity(string DeityPath)
        {
            LifeSimCharacterParams.Init();
            foreach (UnlcokableItemType ActiveUnlockableType in LifeSimCharacterParams.DicUnlockableItemTypeByName.Values)
            {
                cbUnlockableType.Items.Add(ActiveUnlockableType);
            }

            foreach (UnlockRequirementEvaluator ActiveRequirement in LifeSimCharacterParams.DicRequirementByName.Values)
            {
                cbRequirementType.Items.Add(ActiveRequirement);
            }

            Name = DeityPath.Substring(0, DeityPath.Length - 4).Substring(25);

            CharacterDeity LoadedDeity = new CharacterDeity(Name, null);

            this.Text = Name + " - Deity Editor";

            txtName.Text = LoadedDeity.Name;
            txtDescription.Text = LoadedDeity.Description;

            txtCategory.Text = LoadedDeity.DeityCategoryRelativePath;
            txtEdicts.Text = LoadedDeity.DeityEdicts;
            txtAnathema.Text = LoadedDeity.DeityAnathema;
            txtAreasOfConcern.Text = LoadedDeity.AreaOfCocern;
            txtReligiousSymbol.Text = LoadedDeity.ReligiousSymbol;
            txtSacredAnimal.Text = LoadedDeity.SacredAnimal;
            txtSacredColors.Text = LoadedDeity.SacredColors;

            if (LoadedDeity.ParentPantheon != null)
            {
                txtParentPanthenon.Text = LoadedDeity.ParentPantheon;
            }
            else
            {
                rbPanthenon.Checked = true;
                foreach (string PantheonMemberPath in LoadedDeity.ListPantheonMember)
                {
                    lsPanthenonMembers.Items.Add(PantheonMemberPath);
                }
            }

            txtDivineAttribute.Text = LoadedDeity.DevoteeBenefits.DivineAttributeRelativePath;
            txtDivineSkill.Text = LoadedDeity.DevoteeBenefits.DivineSkillRelativePath;
            txtFavoredWeapon.Text = string.Join("|", LoadedDeity.DevoteeBenefits.ListFavoriteWeapon);

            foreach (string DomainPath in LoadedDeity.DevoteeBenefits.ListDomainRelativePath)
            {
                lsDomains.Items.Add(DomainPath);
            }

            foreach (string AlternateDomainPath in LoadedDeity.DevoteeBenefits.ListAlternateDomainRelativePath)
            {
                lsAlternateDomains.Items.Add(AlternateDomainPath);
            }

            foreach (DevoteeSpell ActiveSpell in LoadedDeity.DevoteeBenefits.ListSpell)
            {
                lsClericSpells.Items.Add(ActiveSpell);
            }

            foreach (Unlockable ActiveUnlockable in LoadedDeity.DevoteeBenefits.ListUnlockable)
            {
                lsUnlockables.Items.Add(ActiveUnlockable);
            }

            if (lsUnlockables.Items.Count > 0)
            {
                lsUnlockables.SelectedIndex = 0;
            }

            cbUnlockableType.Enabled = lsUnlockables.Items.Count > 0;

            txtDivineIntercessionDescription.Text = LoadedDeity.DivineIntercession.Description;
            txtMinorBoon.Text = LoadedDeity.DivineIntercession.MinorBoon;
            txtModerateBoon.Text = LoadedDeity.DivineIntercession.ModerateBoon;
            txtMajorBoon.Text = LoadedDeity.DivineIntercession.MajorBoon;
            txtMinorCurse.Text = LoadedDeity.DivineIntercession.MinorCurse;
            txtModerateCurse.Text = LoadedDeity.DivineIntercession.ModerateCurse;
            txtMajorCurse.Text = LoadedDeity.DivineIntercession.MajorCurse;
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }

        private static void DeleteItemFromList(ListBox ActiveListBox)
        {
            if (ActiveListBox.SelectedIndex >= 0)
            {
                int LastIndex = ActiveListBox.SelectedIndex;

                ActiveListBox.Items.RemoveAt(LastIndex);

                if (ActiveListBox.Items.Count > 0)
                {
                    if (ActiveListBox.Items.Count >= LastIndex)
                    {
                        ActiveListBox.SelectedIndex = ActiveListBox.Items.Count - 1;
                    }
                    else
                    {
                        ActiveListBox.SelectedIndex = LastIndex;
                    }
                }
            }
        }

        private void btnAddUnlockable_Click(object sender, EventArgs e)
        {
            Unlockable NewUnlockable = new Unlockable();
            NewUnlockable.ItemToUnlock = (UnlcokableItemType)cbUnlockableType.Items[0];
            lsUnlockables.Items.Add(NewUnlockable);
            lsUnlockables.SelectedIndex = lsUnlockables.Items.Count - 1;

            cbUnlockableType.Enabled = true;
        }

        private void btnDeleteUnlockable_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsUnlockables);

            cbUnlockableType.Enabled = lsUnlockables.Items.Count > 0;
            cbUnlockableType.Text = string.Empty;
            cbUnlockableType.SelectedIndex = -1;
        }

        private void lsUnlockables_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            if (lsUnlockables.SelectedItem != null)
            {
                AllowEvents = false;

                Unlockable SelectedUnlockable = (Unlockable)lsUnlockables.SelectedItem;

                cbUnlockableType.Text = SelectedUnlockable.ItemToUnlock.ToString();
                pgUnlockable.SelectedObject = SelectedUnlockable.ItemToUnlock;

                gbUnlockableRequirements.Enabled = true;

                lsUnlockRequirements.Items.Clear();

                foreach (UnlockRequirementEvaluator ActiveRequirement in ((Unlockable)lsUnlockables.SelectedItem).ListUnlockRequirement)
                {
                    lsUnlockRequirements.Items.Add(ActiveRequirement);
                }

                AllowEvents = true;

                if (lsUnlockRequirements.Items.Count > 0)
                {
                    lsUnlockRequirements.SelectedIndex = 0;
                }
            }
            else
            {
                cbUnlockableType.Enabled = false;
                pgUnlockable.SelectedObject = null;
                gbUnlockableRequirements.Enabled = false;

                lsUnlockRequirements.Items.Clear();
                pgRequirement.SelectedObject = null;
                cbRequirementType.Enabled = false;
                cbRequirementType.SelectedIndex = -1;
            }
        }

        private void cbUnlockableType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            if (lsUnlockables.SelectedItem != null)
            {
                AllowEvents = false;

                Unlockable SelectedUnlockable = (Unlockable)lsUnlockables.SelectedItem;

                SelectedUnlockable.ItemToUnlock = (UnlcokableItemType)cbUnlockableType.SelectedItem;
                lsUnlockables.Items[lsUnlockables.SelectedIndex] = lsUnlockables.Items[lsUnlockables.SelectedIndex];
                pgUnlockable.SelectedObject = SelectedUnlockable.ItemToUnlock;

                AllowEvents = true;
            }
        }

        private void lsUnlockRequirements_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            if (lsUnlockRequirements.SelectedItem != null)
            {
                AllowEvents = false;

                Unlockable SelectedUnlockable = (Unlockable)lsUnlockables.SelectedItem;

                cbRequirementType.Text = SelectedUnlockable.ListUnlockRequirement[lsUnlockRequirements.SelectedIndex].ToString();
                pgRequirement.SelectedObject = SelectedUnlockable.ListUnlockRequirement[lsUnlockRequirements.SelectedIndex];

                AllowEvents = true;
            }
            else
            {
                pgRequirement.SelectedObject = null;
                cbRequirementType.Enabled = false;
            }
        }

        private void btnAddUnlockRequirement_Click(object sender, EventArgs e)
        {
            if (lsUnlockables.SelectedItem != null)
            {
                UnlockRequirementEvaluator NewRequirement = (UnlockRequirementEvaluator)cbRequirementType.Items[0];

                Unlockable SelectedUnlockable = (Unlockable)lsUnlockables.SelectedItem;

                SelectedUnlockable.ListUnlockRequirement.Add(NewRequirement);
                lsUnlockRequirements.Items.Add(NewRequirement);
                lsUnlockRequirements.SelectedIndex = lsUnlockRequirements.Items.Count - 1;

                cbRequirementType.Enabled = true;
            }
        }

        private void btnDeleteUnlockRequirement_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsUnlockRequirements);

            cbRequirementType.Enabled = lsUnlockRequirements.Items.Count > 0;
            cbRequirementType.Text = string.Empty;
            cbRequirementType.SelectedIndex = -1;
        }

        private void cbRequirementType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            if (lsUnlockRequirements.SelectedItem != null)
            {
                AllowEvents = false;

                Unlockable SelectedUnlockable = (Unlockable)lsUnlockables.SelectedItem;

                SelectedUnlockable.ListUnlockRequirement[lsUnlockRequirements.SelectedIndex] = (UnlockRequirementEvaluator)cbRequirementType.SelectedItem;
                lsUnlockRequirements.Items[lsUnlockRequirements.SelectedIndex] = lsUnlockRequirements.Items[lsUnlockRequirements.SelectedIndex];
                pgRequirement.SelectedObject = SelectedUnlockable.ListUnlockRequirement[lsUnlockRequirements.SelectedIndex];

                AllowEvents = true;
            }
        }


        private void btnSetCategory_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Category;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimCharacterDeityCategories));
        }

        private void btnSetFavoredWeapon_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.FavoredWeapon;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimWeapons));
        }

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
                    case ItemSelectionChoices.Category:
                        Name = Items[I].Substring(0, Items[I].Length - 5).Substring(34);
                        txtCategory.Text = Name;
                        break;

                    case ItemSelectionChoices.FavoredWeapon:
                        Name = Items[I].Substring(0, Items[I].Length - 4).Substring(25);
                        if (txtFavoredWeapon.Text.Length > 0)
                        {
                            Name = txtFavoredWeapon.Text + "|" + Name;
                        }

                        txtFavoredWeapon.Text = Name;
                        break;
                }
            }
        }

        private void lsActions_SelectedIndexChanged(object sender, EventArgs e)
        {

        }
    }
}
