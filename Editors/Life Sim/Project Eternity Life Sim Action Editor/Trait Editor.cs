using System;
using System.IO;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.ImageViewer;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class TraitEditor : BaseEditor
    {
        private readonly List<Unlockable> ListUnlockable;
        private bool AllowEvents;

        public TraitEditor()
        {
            ListUnlockable = new List<Unlockable>();
            AllowEvents = true;
            InitializeComponent();
        }

        public TraitEditor(string FilePath, object[] Params)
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
                cbRequirementType.Items.Add(RequirementTypeName);
            }

            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadTrait(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimTraits }, "Life Sim/Traits/", new string[] { ".pet" }, typeof(TraitEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Trait Editor";

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            Trait Saving = new Trait();
            Saving.Name = txtName.Text;
            Saving.Description = txtDescription.Text;
            Saving.SkillChainName = txtSkillChain.Text;
            Saving.ListUnlockable = ListUnlockable;
            foreach (string ActiveLine in txtGroups.Lines)
            {
                if (ActiveLine.Trim().Length > 0)
                {
                    Saving.ListGroup.Add(ActiveLine.Trim());
                }
            }

            Saving.Write(BW);

            FS.Close();
            BW.Close();
        }

        private void LoadTrait(string TraitPath)
        {
            Name = TraitPath.Substring(0, TraitPath.Length - 4).Substring(24);

            Trait LoadedTrait = new Trait(Name);

            this.Text = Name + " - Trait Editor";

            txtName.Text = LoadedTrait.Name;
            txtDescription.Text = LoadedTrait.Description;
            txtSkillChain.Text = LoadedTrait.SkillChainName;
            ListUnlockable.Clear();
            lsUnlockables.Items.Clear();
            foreach (Unlockable LoadedUnlockable in LoadedTrait.ListUnlockable)
            {
                ListUnlockable.Add(LoadedUnlockable);
                lsUnlockables.Items.Add(LoadedUnlockable);
            }

            txtGroups.Lines = LoadedTrait.ListGroup.ToArray();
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
                    txtSkillChain.Text = SelectedChain.Substring(0, SelectedChain.Length - 5).Substring(31);
                }
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileNameWithoutExtension(FilePath));
        }
    }
}
