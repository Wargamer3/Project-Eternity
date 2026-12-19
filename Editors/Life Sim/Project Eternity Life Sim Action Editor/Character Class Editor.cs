using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class CharacterClassEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Trait, Language, Proficiency,  };

        private ItemSelectionChoices ItemSelectionChoice;

        private bool AllowEvents = true;

        public CharacterClassEditor()
        {
            InitializeComponent();
            foreach (PlayerCharacter.CharacterStats Attribute in Enum.GetValues(typeof(PlayerCharacter.CharacterStats)))
            {
                if (Attribute != PlayerCharacter.CharacterStats.Free)
                {
                    lsKeyAttributes.Items.Add(Attribute);
                }
            }
        }

        public CharacterClassEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadClass(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimCharacterClasses }, "Life Sim/Classes/", new string[] { ".pec" }, typeof(CharacterClassEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Class Editor";

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);
            BW.Write((byte)txtBaseHP.Value);
            BW.Write(Convert.ToByte(lsKeyAttributes.CheckedItems.Count));
            foreach (PlayerCharacter.CharacterStats Attribute in lsKeyAttributes.CheckedItems)
            {
                BW.Write(Convert.ToByte(Attribute));
            }

            BW.Write((byte)lsTraits.Items.Count);
            foreach (string ActiveTrait in lsTraits.Items)
            {
                BW.Write(ActiveTrait);
            }

            BW.Write((byte)lsLanguages.Items.Count);
            foreach (string ActiveLanguage in lsLanguages.Items)
            {
                BW.Write(ActiveLanguage);
            }

            BW.Write((byte)lsProficiencies.Items.Count);
            foreach (ProficiencyLink ActiveProficiency in lsProficiencies.Items)
            {
                ActiveProficiency.Write(BW);
            }

            BW.Write((byte)lsUnlockables.Items.Count);
            foreach (Unlockable ActiveUnlockable in lsUnlockables.Items)
            {
                ActiveUnlockable.Write(BW);
            }

            FS.Close();
            BW.Close();
        }

        private void LoadClass(string ClassPath)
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

            Name = ClassPath.Substring(0, ClassPath.Length - 4).Substring(25);

            CharacterClass LoadedClass = new CharacterClass(Name, null);

            this.Text = Name + " - Class Editor";

            txtName.Text = LoadedClass.Name;
            txtDescription.Text = LoadedClass.Description;

            txtBaseHP.Value = LoadedClass.BaseHP;
            foreach (PlayerCharacter.CharacterStats Attribute in LoadedClass.ListKeyAttribute)
            {
                int Index = lsKeyAttributes.Items.IndexOf(Attribute);
                if (Index >= 0)
                {
                    lsKeyAttributes.SetItemChecked(Index, true);
                }
            }

            foreach (string ActiveTrait in LoadedClass.ListTraitsRelativePath)
            {
                lsTraits.Items.Add(ActiveTrait);
            }

            foreach (string ActiveLanguage in LoadedClass.ListLanguageRelativePath)
            {
                lsLanguages.Items.Add(ActiveLanguage);
            }

            foreach (ProficiencyLink ActiveProficiency in LoadedClass.DicProficiencyLevelByName.Values)
            {
                lsProficiencies.Items.Add(ActiveProficiency);
            }

            foreach (Unlockable ActiveUnlockable in LoadedClass.ListUnlockable)
            {
                lsUnlockables.Items.Add(ActiveUnlockable);
            }

            if (lsUnlockables.Items.Count > 0)
            {
                lsUnlockables.SelectedIndex = 0;
            }

            cbUnlockableType.Enabled = lsUnlockables.Items.Count > 0;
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

        #region Lists

        private void btnAddTrait_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Trait;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimTraits));
        }

        private void btnRemoveTrait_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsTraits);
        }

        private void btnAddLanguage_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Language;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimLanguages));
        }

        private void btnRemoveLanguage_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsLanguages);
        }

        private void btnAddProficiency_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Proficiency;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimProficiencies));
        }

        private void btnDeleteProficiency_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsProficiencies);
        }

        private void lsProficiencies_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lsProficiencies.SelectedIndex >= 0 && AllowEvents)
            {
                AllowEvents = false;

                ProficiencyLink SelectedProficiency = (ProficiencyLink)lsProficiencies.Items[lsProficiencies.SelectedIndex];
                cbProficiencyRank.SelectedIndex = (byte)SelectedProficiency.ProficiencyRank;

                AllowEvents = true;
            }
        }

        private void cbProficiencyRank_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lsProficiencies.SelectedIndex >= 0 && AllowEvents)
            {
                AllowEvents = false;

                ProficiencyLink SelectedProficiency = (ProficiencyLink)lsProficiencies.Items[lsProficiencies.SelectedIndex];
                SelectedProficiency.ProficiencyRank = (Proficiency.ProficiencyRanks)cbProficiencyRank.SelectedIndex;

                //Force text refresh
                for (int P = 0; P < lsProficiencies.Items.Count; ++P)
                {
                    lsProficiencies.Items[P] = lsProficiencies.Items[P];
                }

                AllowEvents = true;
            }
        }

        private void btnAddUnlockable_Click(object sender, EventArgs e)
        {
            Unlockable NewUnlockable = new Unlockable();
            NewUnlockable.ItemToUnlock = LifeSimCharacterParams.DicUnlockableItemTypeByName[cbUnlockableType.Items[0].ToString()].Copy();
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

            if (lsUnlockables.SelectedItem != null && cbUnlockableType.SelectedItem != null)
            {
                AllowEvents = false;

                Unlockable SelectedUnlockable = (Unlockable)lsUnlockables.SelectedItem;

                SelectedUnlockable.ItemToUnlock = LifeSimCharacterParams.DicUnlockableItemTypeByName[cbUnlockableType.SelectedItem.ToString()].Copy();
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
                UnlockRequirementEvaluator NewRequirement = LifeSimCharacterParams.DicRequirementByName[cbRequirementType.Items[0].ToString()].Copy();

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

            if (lsUnlockRequirements.SelectedItem != null && cbRequirementType.SelectedItem != null)
            {
                AllowEvents = false;

                Unlockable SelectedUnlockable = (Unlockable)lsUnlockables.SelectedItem;

                SelectedUnlockable.ListUnlockRequirement[lsUnlockRequirements.SelectedIndex] = LifeSimCharacterParams.DicRequirementByName[cbRequirementType.SelectedItem.ToString()].Copy();
                lsUnlockRequirements.Items[lsUnlockRequirements.SelectedIndex] = lsUnlockRequirements.Items[lsUnlockRequirements.SelectedIndex];
                pgRequirement.SelectedObject = SelectedUnlockable.ListUnlockRequirement[lsUnlockRequirements.SelectedIndex];

                AllowEvents = true;
            }
        }

        #endregion

        protected void ListMenuItemsSelected(List<string> Items)
        {
            if (Items == null)
            {
                return;
            }

            foreach (string SelectedPath in Items)
            {
                if (string.IsNullOrEmpty(SelectedPath))
                {
                    continue;
                }

                string RelativePath = Path.ChangeExtension(SelectedPath, null);
                switch (ItemSelectionChoice)
                {
                    case ItemSelectionChoices.Trait:
                        lsTraits.Items.Add(RelativePath.Substring("Content/Life Sim/Traits/".Length));
                        break;

                    case ItemSelectionChoices.Language:
                        lsLanguages.Items.Add(RelativePath.Substring("Content/Life Sim/Languages/".Length));
                        break;

                    case ItemSelectionChoices.Proficiency:
                        SelectOrAddProficiency(RelativePath.Substring("Content/Life Sim/Proficiencies/".Length));
                        break;
                }
            }
        }

        private void SelectOrAddProficiency(string ProficiencyPath)
        {
            foreach (ProficiencyLink ActiveProficiency in lsProficiencies.Items)
            {
                if (ActiveProficiency.LinkedProficiencyRelativePath == ProficiencyPath)
                {
                    lsProficiencies.SelectedItem = ActiveProficiency;
                    return;
                }
            }

            lsProficiencies.SelectedIndex = lsProficiencies.Items.Add(new ProficiencyLink(ProficiencyPath));
        }
    }
}
