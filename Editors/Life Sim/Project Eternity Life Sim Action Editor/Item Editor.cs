using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class ItemEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Trait, Capability, Skill, Skin, };

        private ItemSelectionChoices ItemSelectionChoice;

        public ItemEditor()
        {
            InitializeComponent();
        }

        public ItemEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadCharacter(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimItems }, "Life Sim/Items/", new string[] { ".pei" }, typeof(ItemEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            this.Text = ItemName + " - Item Editor";

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);

            BW.Write((byte)lsTraits.Items.Count);
            for (int T = 0; T < lsTraits.Items.Count; ++T)
            {
                BW.Write(lsTraits.Items[T].ToString());
            }

            BW.Write(txtBulk.Text);
            string[] ArrayTag = txtTags.Text.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
            BW.Write(Convert.ToByte(ArrayTag.Length));
            foreach (string ActiveTag in ArrayTag)
            {
                BW.Write(ActiveTag);
            }

            BW.Write((byte)lsCapabilities.Items.Count);
            foreach (string ActiveCapability in lsCapabilities.Items)
            {
                BW.Write(ActiveCapability);
            }

            BW.Write(Convert.ToInt32(txtHeldSpellRank.Value));
            BW.Write(txtHeldSpellPath.Text);
            BW.Write(Convert.ToInt32(txtUsesPerDay.Value));
            List<string> ListStaffSpellLine = new List<string>();
            foreach (string StaffSpellLine in txtStaffSpells.Lines)
            {
                if (StaffSpellLine.Trim().Length > 0)
                {
                    ListStaffSpellLine.Add(StaffSpellLine.Trim());
                }
            }

            BW.Write(Convert.ToUInt16(ListStaffSpellLine.Count));
            foreach (string StaffSpellLine in ListStaffSpellLine)
            {
                int Separator = StaffSpellLine.IndexOf(' ');
                BW.Write(Convert.ToInt32(StaffSpellLine.Substring(0, Separator)));
                BW.Write(StaffSpellLine.Substring(Separator + 1).Trim());
            }

            BW.Write(Convert.ToInt32(txtLightBright.Value));
            BW.Write(Convert.ToInt32(txtLightDim.Value));
            BW.Write(cbLightCone.Checked);
            BW.Write(Convert.ToSingle(txtLightBurnHours.Value));
            BW.Write(txtLightFuel.Text.Trim());
            BW.Write(cbLightConsumed.Checked);
            BW.Write(Convert.ToInt32(txtLightRank.Value));
            FS.Close();
            BW.Close();
        }

        private void LoadCharacter(string ItemPath)
        {
            LifeSimCharacterParams.Init();
            Name = ItemPath.Substring(0, ItemPath.Length - 4).Substring(23);

            Item LoadedItem = new Item(Name, null);

            this.Text = Name + " - Item Editor";

            txtName.Text = LoadedItem.Name;
            txtDescription.Text = LoadedItem.Description;

            foreach (string ActiveTrait in LoadedItem.ListTraitsRelativePath)
            {
                lsTraits.Items.Add(ActiveTrait);
            }

            txtBulk.Text = LoadedItem.Bulk;
            txtHeldSpellRank.Value = LoadedItem.HeldSpellRank;
            txtHeldSpellPath.Text = LoadedItem.HeldSpellPath;
            txtUsesPerDay.Value = LoadedItem.UsesPerDay;
            List<string> ListStaffSpellLine = new List<string>();
            foreach (StaffSpell ListedSpell in LoadedItem.ListStaffSpell)
            {
                ListStaffSpellLine.Add(ListedSpell.Rank + " " + ListedSpell.SpellPath);
            }

            txtStaffSpells.Lines = ListStaffSpellLine.ToArray();
            txtLightBright.Value = LoadedItem.Light.BrightRadiusFeet;
            txtLightDim.Value = LoadedItem.Light.DimRadiusFeet;
            cbLightCone.Checked = LoadedItem.Light.IsCone;
            txtLightBurnHours.Value = Convert.ToDecimal(LoadedItem.Light.BurnHours);
            txtLightFuel.Text = LoadedItem.Light.FuelItemPath;
            cbLightConsumed.Checked = LoadedItem.Light.ConsumedWhenBurntOut;
            txtLightRank.Value = LoadedItem.Light.Rank;
            txtTags.Text = string.Join(", ", LoadedItem.ArrayTags);

            for (int A = 0; A < LoadedItem.ArrayCapabilityPath.Length; ++A)
            {
                lsCapabilities.Items.Add(LoadedItem.ArrayCapabilityPath[A]);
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

        private void btnAddTrait_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Trait;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimTraits));
        }

        private void btnRemoveTrait_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsTraits);
        }

        private void btnAddCapability_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Capability;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimCapabilities));
        }

        private void btnDeleteCapability_Click(object sender, EventArgs e)
        {
            DeleteItemFromList(lsCapabilities);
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
                    case ItemSelectionChoices.Trait:
                        Name = Items[I].Substring(0, Items[0].Length - 4).Substring(24);
                        lsTraits.Items.Add(Name);
                        break;

                    case ItemSelectionChoices.Capability:
                        Name = Items[I].Substring(0, Items[0].Length - 4).Substring(35);
                        lsCapabilities.Items.Add(Name);
                        break;

                    case ItemSelectionChoices.Skill:
                        break;
                }
            }
        }
    }
}
