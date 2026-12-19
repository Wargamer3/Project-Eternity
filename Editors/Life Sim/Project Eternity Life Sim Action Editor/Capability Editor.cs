using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;
using System.Windows.Forms;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class CapabilityEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Trait };

        private ItemSelectionChoices ItemSelectionChoice;

        public CapabilityEditor()
        {
            InitializeComponent();
        }

        public CapabilityEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                LifeSimCharacterParams.Init();
                AddExtraAction(null);
                SaveItem(FilePath, FilePath);
                tabControlActions.TabPages[0].Dispose();
            }

            LoadCapability(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimCapabilities }, "Life Sim/Capabilities/", new string[] { ".pecap" }, typeof(CapabilityEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Capability Editor";

            if (tabControlActions.TabPages.Count == 0)
            {
                throw new InvalidOperationException("A capability must contain at least one player activation effect.");
            }

            foreach (TabPage ActiveTab in tabControlActions.TabPages)
            {
                if (!(ActiveTab.Tag is ActionEffect))
                {
                    throw new InvalidOperationException("Every capability must have a configured player activation effect.");
                }
            }

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);

            BW.Write((byte)lsTraits.Items.Count);
            foreach (string ActiveTrait in lsTraits.Items)
            {
                BW.Write(ActiveTrait);
            }

            BW.Write((byte)txtActionCost.Value);

            BW.Write((byte)tabControlActions.TabPages.Count);
            foreach (TabPage ActiveTab in tabControlActions.TabPages)
            {
                ((ActionEffect)ActiveTab.Tag).Write(BW);
            }

            FS.Close();
            BW.Close();
        }

        private void LoadCapability(string CapabilityPath)
        {
            LifeSimCharacterParams.Init();

            Name = GetContentItemName(CapabilityPath, "Capabilities");

            CharacterCapability LoadedCapability = new CharacterCapability(Name, null);

            this.Text = Name + " - Capability Editor";

            txtName.Text = LoadedCapability.Name;
            txtDescription.Text = LoadedCapability.Description;

            foreach (string ActiveTrait in LoadedCapability.ListTraitsRelativePath)
            {
                lsTraits.Items.Add(ActiveTrait);
            }

            txtActionCost.Value = LoadedCapability.ActionCost;
            foreach (ActionEffect ActiveActionEffect in LoadedCapability.ListActionEffect)
            {
                AddExtraAction(ActiveActionEffect);
            }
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

        private void AddExtraAction(ActionEffect SelectedActionEffect)
        {
            PropertyGrid pgAction = new PropertyGrid();
            Button btnRemoveAction = new Button();
            ComboBox cbActionType = new ComboBox();
            GroupBox gbActionDetail = new GroupBox();
            TabPage tabSkills = new TabPage();
            ActionEffect EffectInstance = SelectedActionEffect;
            bool Initializing = true;
            gbActionDetail.SuspendLayout();
            tabSkills.SuspendLayout();

            // 
            // gbActionDetail
            // 
            gbActionDetail.Controls.Add(btnRemoveAction);
            gbActionDetail.Controls.Add(cbActionType);
            gbActionDetail.Location = new System.Drawing.Point(6, 6);
            gbActionDetail.Name = "gbActionDetail" + tabSkills.Controls.Count;
            gbActionDetail.Size = new System.Drawing.Size(256, 103);
            gbActionDetail.TabIndex = 68;
            gbActionDetail.TabStop = false;
            gbActionDetail.Text = "Action Details";
            tabControlActions.TabPages.Add(tabSkills);
            tabSkills.Controls.Add(pgAction);
            tabSkills.Controls.Add(gbActionDetail);

            // 
            // pgAction
            // 
            pgAction.Location = new System.Drawing.Point(6, 115);
            pgAction.Name = "pgAction" + tabSkills.Controls.Count;
            pgAction.Size = new System.Drawing.Size(255, 236);
            pgAction.TabIndex = 80;
            // 
            // cbActionType
            // 
            cbActionType.DropDownStyle = ComboBoxStyle.DropDownList;
            cbActionType.FormattingEnabled = true;
            cbActionType.Location = new System.Drawing.Point(6, 19);
            cbActionType.Name = "cbActionType" + tabSkills.Controls.Count;
            cbActionType.Size = new System.Drawing.Size(244, 21);
            cbActionType.TabIndex = 0;
            cbActionType.SelectedIndexChanged += (Sender, EventArg) =>
            {
                if (Initializing)
                {
                    return;
                }

                ActionEffect SelectedEffect = cbActionType.SelectedItem as ActionEffect;
                if (SelectedEffect == null)
                {
                    return;
                }

                EffectInstance = CloneEffect(SelectedEffect);
                pgAction.SelectedObject = EffectInstance;
                tabSkills.Tag = EffectInstance;
            };
            foreach (ActionEffect ActiveEffect in LifeSimCharacterParams.DicActionEffect.Values)
            {
                cbActionType.Items.Add(ActiveEffect);
            }
            // 
            // btnRemoveAction
            // 
            btnRemoveAction.Location = new System.Drawing.Point(131, 46);
            btnRemoveAction.Name = "btnRemoveAction" + tabSkills.Controls.Count;
            btnRemoveAction.Size = new System.Drawing.Size(119, 23);
            btnRemoveAction.TabIndex = 2;
            btnRemoveAction.Text = "Remove Action";
            btnRemoveAction.UseVisualStyleBackColor = true;
            btnRemoveAction.Click += (Sender, EventArg) =>
            {
                if (tabControlActions.TabPages.Count > 1)
                {
                    tabControlActions.TabPages.Remove(tabSkills);
                }
            };
            // 
            // tabSkills
            // 
            tabSkills.Location = new System.Drawing.Point(4, 22);
            tabSkills.Name = "tabSkills";
            tabSkills.Padding = new System.Windows.Forms.Padding(3);
            tabSkills.Size = new System.Drawing.Size(267, 357);
            tabSkills.TabIndex = 0;
            tabSkills.Text = "First Action";
            tabSkills.UseVisualStyleBackColor = true;


            gbActionDetail.ResumeLayout(false);
            tabSkills.ResumeLayout(false);

            if (SelectedActionEffect != null)
            {
                for (int i = 0; i < cbActionType.Items.Count; i++)
                {
                    ActionEffect ActiveEffect = (ActionEffect)cbActionType.Items[i];
                    if (ActiveEffect.EffectTypeName == SelectedActionEffect.EffectTypeName)
                    {
                        cbActionType.SelectedIndex = i;
                        break;
                    }
                }
            }
            else if (cbActionType.Items.Count > 0)
            {
                cbActionType.SelectedIndex = 0;
            }

            Initializing = false;
            if (EffectInstance == null && cbActionType.SelectedItem is ActionEffect DefaultEffect)
            {
                EffectInstance = CloneEffect(DefaultEffect);
            }

            pgAction.SelectedObject = EffectInstance;
            tabSkills.Tag = EffectInstance;
            cbActionType.Enabled = cbActionType.Items.Count > 0;
            pgAction.Enabled = EffectInstance != null;
        }

        private static ActionEffect CloneEffect(ActionEffect Prototype)
        {
            using (MemoryStream Buffer = new MemoryStream())
            {
                using (BinaryWriter BW = new BinaryWriter(Buffer, Encoding.UTF8, true))
                {
                    Prototype.DoWrite(BW);
                }

                Buffer.Position = 0;
                using (BinaryReader BR = new BinaryReader(Buffer, Encoding.UTF8, true))
                {
                    return Prototype.LoadCopy(BR);
                }
            }
        }

        #region Buttons

        private void btnAddTrait_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Trait;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimTraits));
        }

        private void btnRemoveTrait_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsTraits);
        }

        private void btnAddExtraAction_Click(object sender, EventArgs e)
        {
            AddExtraAction(null);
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
                        Name = GetContentItemName(Items[I], "Traits");
                        lsTraits.Items.Add(Name);
                        break;

                }
            }
        }

        private static string GetContentItemName(string ItemPath, string ItemFolder)
        {
            string RootPath = Path.Combine("Content", "Life Sim", ItemFolder);
            string RelativePath = Path.GetRelativePath(RootPath, ItemPath);
            return Path.ChangeExtension(RelativePath, null);
        }
    }
}
