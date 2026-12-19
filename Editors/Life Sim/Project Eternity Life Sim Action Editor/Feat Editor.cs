using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class FeatEditor : BaseEditor
    {
        private readonly List<UnlockRequirementEvaluator> ListPrerequisite;
        private readonly List<Unlockable> ListUnlockable;
        private bool AllowEvents;

        public FeatEditor()
        {
            ListPrerequisite = new List<UnlockRequirementEvaluator>();
            ListUnlockable = new List<Unlockable>();
            AllowEvents = true;
            InitializeComponent();

            foreach (string CategoryName in Enum.GetNames(typeof(Proficiency.ProficiencyCategories)))
            {
                clbSubjectCategories.Items.Add(CategoryName);
                clbSkillCategories.Items.Add(CategoryName);
            }
        }

        public FeatEditor(string FilePath, object[] Params)
            : this()
        {
            LifeSimCharacterParams.Init();
            List<string> ListUnlockableTypeName = new List<string>(LifeSimCharacterParams.DicUnlockableItemTypeByName.Keys);
            ListUnlockableTypeName.Sort(StringComparer.Ordinal);
            foreach (string UnlockableTypeName in ListUnlockableTypeName)
            {
                cbUnlockableType.Items.Add(UnlockableTypeName);
            }

            List<string> ListRequirementTypeName = new List<string>(LifeSimCharacterParams.DicRequirementByName.Keys);
            ListRequirementTypeName.Sort(StringComparer.Ordinal);
            foreach (string RequirementTypeName in ListRequirementTypeName)
            {
                cbPrerequisiteType.Items.Add(RequirementTypeName);
                cbRequirementType.Items.Add(RequirementTypeName);
            }

            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadFeat(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimFeats }, "Life Sim/Feats/", new string[] { ".peft" }, typeof(FeatEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Feat Editor";

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            Feat Saving = new Feat();
            Saving.Name = txtName.Text;
            Saving.Description = txtDescription.Text;
            Saving.Level = Convert.ToByte(txtLevel.Value);
            foreach (string ActiveTraitPath in lsTraits.Items)
            {
                Saving.ListTraitsRelativePath.Add(ActiveTraitPath);
            }

            Saving.ListPrerequisite = ListPrerequisite;
            Saving.SkillChainName = txtSkillChain.Text;
            Saving.ListUnlockable = ListUnlockable;
            Saving.IsRepeatable = ckRepeatable.Checked;
            Saving.SubjectMustBeTrained = ckSubjectMustBeTrained.Checked;
            foreach (int CheckedIndex in clbSubjectCategories.CheckedIndices)
            {
                Saving.ListSubjectCategory.Add((Proficiency.ProficiencyCategories)CheckedIndex);
            }

            foreach (string ActiveLine in txtSubjects.Lines)
            {
                if (ActiveLine.Trim().Length > 0)
                {
                    Saving.ListSubject.Add(ActiveLine.Trim());
                }
            }

            foreach (int CheckedIndex in clbSkillCategories.CheckedIndices)
            {
                Saving.ListSkillCategory.Add((Proficiency.ProficiencyCategories)CheckedIndex);
            }

            foreach (string ActiveLine in txtSkills.Lines)
            {
                if (ActiveLine.Trim().Length > 0)
                {
                    Saving.ListSkillPath.Add(ActiveLine.Trim());
                }
            }

            Saving.Write(BW);

            FS.Close();
            BW.Close();
        }

        private void LoadFeat(string FeatFilePath)
        {
            string FeatPath = GetContentItemName(FeatFilePath, "Feats");

            Feat LoadedFeat = new Feat(FeatPath);

            this.Text = FeatPath + " - Feat Editor";

            txtName.Text = LoadedFeat.Name;
            txtDescription.Text = LoadedFeat.Description;
            txtLevel.Value = LoadedFeat.Level;
            txtSkillChain.Text = LoadedFeat.SkillChainName;

            lsTraits.Items.Clear();
            foreach (string ActiveTraitPath in LoadedFeat.ListTraitsRelativePath)
            {
                lsTraits.Items.Add(ActiveTraitPath);
            }

            ListPrerequisite.Clear();
            lsPrerequisites.Items.Clear();
            foreach (UnlockRequirementEvaluator LoadedPrerequisite in LoadedFeat.ListPrerequisite)
            {
                ListPrerequisite.Add(LoadedPrerequisite);
                lsPrerequisites.Items.Add(LoadedPrerequisite);
            }

            ListUnlockable.Clear();
            lsUnlockables.Items.Clear();
            foreach (Unlockable LoadedUnlockable in LoadedFeat.ListUnlockable)
            {
                ListUnlockable.Add(LoadedUnlockable);
                lsUnlockables.Items.Add(LoadedUnlockable);
            }

            ckRepeatable.Checked = LoadedFeat.IsRepeatable;
            ckSubjectMustBeTrained.Checked = LoadedFeat.SubjectMustBeTrained;
            for (int C = 0; C < clbSubjectCategories.Items.Count; ++C)
            {
                clbSubjectCategories.SetItemChecked(C, LoadedFeat.ListSubjectCategory.Contains((Proficiency.ProficiencyCategories)C));
            }

            txtSubjects.Lines = LoadedFeat.ListSubject.ToArray();
            for (int C = 0; C < clbSkillCategories.Items.Count; ++C)
            {
                clbSkillCategories.SetItemChecked(C, LoadedFeat.ListSkillCategory.Contains((Proficiency.ProficiencyCategories)C));
            }

            txtSkills.Lines = LoadedFeat.ListSkillPath.ToArray();
        }

        private static string GetContentItemName(string ItemPath, string ItemFolder)
        {
            string RootPath = Path.Combine("Content", "Life Sim", ItemFolder);
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null).Replace('\\', '/');
        }

        private void btnAddTrait_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedTrait = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimTraits);
            if (ListSelectedTrait == null)
            {
                return;
            }

            foreach (string SelectedTrait in ListSelectedTrait)
            {
                if (SelectedTrait != null)
                {
                    lsTraits.Items.Add(GetContentItemName(SelectedTrait, "Traits"));
                }
            }
        }

        private void btnRemoveTrait_Click(object sender, EventArgs e)
        {
            if (lsTraits.SelectedIndex >= 0)
            {
                lsTraits.Items.RemoveAt(lsTraits.SelectedIndex);
            }
        }

        // A new prerequisite starts as the first requirement type: the type list changes it.
        private void btnAddPrerequisite_Click(object sender, EventArgs e)
        {
            UnlockRequirementEvaluator NewPrerequisite = LifeSimCharacterParams.DicRequirementByName[cbPrerequisiteType.Items[0].ToString()].Copy();
            ListPrerequisite.Add(NewPrerequisite);
            lsPrerequisites.Items.Add(NewPrerequisite);
            lsPrerequisites.SelectedIndex = lsPrerequisites.Items.Count - 1;
        }

        private void btnDeletePrerequisite_Click(object sender, EventArgs e)
        {
            int P = lsPrerequisites.SelectedIndex;
            if (P < 0)
            {
                return;
            }

            ListPrerequisite.RemoveAt(P);
            lsPrerequisites.Items.RemoveAt(P);
        }

        private void lsPrerequisites_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            AllowEvents = false;
            if (lsPrerequisites.SelectedIndex >= 0)
            {
                UnlockRequirementEvaluator SelectedPrerequisite = ListPrerequisite[lsPrerequisites.SelectedIndex];
                cbPrerequisiteType.Text = SelectedPrerequisite.RequirementTypeName;
                pgPrerequisite.SelectedObject = SelectedPrerequisite;
            }
            else
            {
                cbPrerequisiteType.SelectedIndex = -1;
                pgPrerequisite.SelectedObject = null;
            }

            AllowEvents = true;
        }

        private void cbPrerequisiteType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents || lsPrerequisites.SelectedIndex < 0 || cbPrerequisiteType.SelectedItem == null)
            {
                return;
            }

            UnlockRequirementEvaluator NewPrerequisite = LifeSimCharacterParams.DicRequirementByName[cbPrerequisiteType.SelectedItem.ToString()].Copy();
            ListPrerequisite[lsPrerequisites.SelectedIndex] = NewPrerequisite;
            pgPrerequisite.SelectedObject = NewPrerequisite;

            // Assigning the item makes the list show the new type name.
            AllowEvents = false;
            lsPrerequisites.Items[lsPrerequisites.SelectedIndex] = NewPrerequisite;
            AllowEvents = true;
        }

        // A new unlock starts as the first item type: the type list changes it.
        private void btnAddUnlockable_Click(object sender, EventArgs e)
        {
            Unlockable NewUnlockable = new Unlockable();
            NewUnlockable.ItemToUnlock = LifeSimCharacterParams.DicUnlockableItemTypeByName[cbUnlockableType.Items[0].ToString()].Copy();
            ListUnlockable.Add(NewUnlockable);
            lsUnlockables.Items.Add(NewUnlockable);
            lsUnlockables.SelectedIndex = lsUnlockables.Items.Count - 1;
        }

        private void btnDeleteUnlockable_Click(object sender, EventArgs e)
        {
            int U = lsUnlockables.SelectedIndex;
            if (U < 0)
            {
                return;
            }

            ListUnlockable.RemoveAt(U);
            lsUnlockables.Items.RemoveAt(U);
        }

        private void lsUnlockables_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            AllowEvents = false;
            lsUnlockRequirements.Items.Clear();
            pgRequirement.SelectedObject = null;
            cbRequirementType.SelectedIndex = -1;
            if (lsUnlockables.SelectedIndex >= 0)
            {
                Unlockable SelectedUnlockable = ListUnlockable[lsUnlockables.SelectedIndex];
                cbUnlockableType.Text = SelectedUnlockable.ItemToUnlock.UnlcokableTypeName;
                pgUnlockable.SelectedObject = SelectedUnlockable.ItemToUnlock;
                gbUnlockableRequirements.Enabled = true;
                foreach (UnlockRequirementEvaluator ActiveRequirement in SelectedUnlockable.ListUnlockRequirement)
                {
                    lsUnlockRequirements.Items.Add(ActiveRequirement);
                }
            }
            else
            {
                cbUnlockableType.SelectedIndex = -1;
                pgUnlockable.SelectedObject = null;
                gbUnlockableRequirements.Enabled = false;
            }

            AllowEvents = true;
            if (lsUnlockRequirements.Items.Count > 0)
            {
                lsUnlockRequirements.SelectedIndex = 0;
            }
        }

        private void cbUnlockableType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents || lsUnlockables.SelectedIndex < 0 || cbUnlockableType.SelectedItem == null)
            {
                return;
            }

            Unlockable SelectedUnlockable = ListUnlockable[lsUnlockables.SelectedIndex];
            SelectedUnlockable.ItemToUnlock = LifeSimCharacterParams.DicUnlockableItemTypeByName[cbUnlockableType.SelectedItem.ToString()].Copy();
            pgUnlockable.SelectedObject = SelectedUnlockable.ItemToUnlock;

            // Assigning the item again makes the list show its new type name.
            AllowEvents = false;
            lsUnlockables.Items[lsUnlockables.SelectedIndex] = SelectedUnlockable;
            AllowEvents = true;
        }

        private void lsUnlockRequirements_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents)
            {
                return;
            }

            AllowEvents = false;
            if (lsUnlockRequirements.SelectedIndex >= 0)
            {
                UnlockRequirementEvaluator SelectedRequirement = ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement[lsUnlockRequirements.SelectedIndex];
                cbRequirementType.Text = SelectedRequirement.RequirementTypeName;
                pgRequirement.SelectedObject = SelectedRequirement;
            }
            else
            {
                cbRequirementType.SelectedIndex = -1;
                pgRequirement.SelectedObject = null;
            }

            AllowEvents = true;
        }

        // A new requirement starts as the first requirement type: the type list changes it.
        private void btnAddUnlockRequirement_Click(object sender, EventArgs e)
        {
            if (lsUnlockables.SelectedIndex < 0)
            {
                return;
            }

            UnlockRequirementEvaluator NewRequirement = LifeSimCharacterParams.DicRequirementByName[cbRequirementType.Items[0].ToString()].Copy();
            ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement.Add(NewRequirement);
            lsUnlockRequirements.Items.Add(NewRequirement);
            lsUnlockRequirements.SelectedIndex = lsUnlockRequirements.Items.Count - 1;
        }

        private void btnDeleteUnlockRequirement_Click(object sender, EventArgs e)
        {
            int R = lsUnlockRequirements.SelectedIndex;
            if (R < 0)
            {
                return;
            }

            ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement.RemoveAt(R);
            lsUnlockRequirements.Items.RemoveAt(R);
        }

        private void cbRequirementType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (!AllowEvents || lsUnlockRequirements.SelectedIndex < 0 || cbRequirementType.SelectedItem == null)
            {
                return;
            }

            UnlockRequirementEvaluator NewRequirement = LifeSimCharacterParams.DicRequirementByName[cbRequirementType.SelectedItem.ToString()].Copy();
            ListUnlockable[lsUnlockables.SelectedIndex].ListUnlockRequirement[lsUnlockRequirements.SelectedIndex] = NewRequirement;
            pgRequirement.SelectedObject = NewRequirement;

            // Assigning the item makes the list show the new type name.
            AllowEvents = false;
            lsUnlockRequirements.Items[lsUnlockRequirements.SelectedIndex] = NewRequirement;
            AllowEvents = true;
        }

        private void btnSetSkillChain_Click(object sender, EventArgs e)
        {
            List<string> ListSelectedChain = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimEffectChains);
            if (ListSelectedChain == null)
            {
                return;
            }

            foreach (string SelectedChain in ListSelectedChain)
            {
                if (SelectedChain == null)
                {
                    txtSkillChain.Text = string.Empty;
                }
                else
                {
                    txtSkillChain.Text = GetContentItemName(SelectedChain, "Effect Chains");
                }
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }
    }
}
