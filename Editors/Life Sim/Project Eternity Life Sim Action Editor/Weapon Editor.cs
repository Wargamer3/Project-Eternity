using System;
using System.IO;
using System.Globalization;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    public partial class WeaponEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Trait, Capability, Skill, Skin, BaseWeapon };

        // The first line of the list of the techniques, for a weapon that names none.
        private const string UsualTechniqueText = "As its base weapon, or as its group";

        private ItemSelectionChoices ItemSelectionChoice;
        private WeaponVisual Visual;

        public WeaponEditor()
        {
            InitializeComponent();
        }

        public WeaponEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            cboTechnique.Items.Add(UsualTechniqueText);
            foreach (string TechniqueName in WeaponTechniqueNameConverter.GetNames())
            {
                cboTechnique.Items.Add(TechniqueName);
            }

            cboTechnique.SelectedIndex = 0;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                cbHands.SelectedIndex = 0;
                cbWeaponType.SelectedIndex = 0;
                cbCategory.SelectedIndex = 0;
                cbGroup.SelectedIndex = 0;
                SaveItem(FilePath, FilePath);
            }

            LoadWeapon(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimWeapons }, "Life Sim/Weapons/", new string[] { ".pew" }, typeof(WeaponEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            if (Visual != null)
            {
                Visual.Validate();
            }

            this.Text = ItemName + " - Weapon Editor";

            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);

            BW.Write((byte)lsTraits.Items.Count);
            for (int T = 0; T < lsTraits.Items.Count; ++T)
            {
                BW.Write(lsTraits.Items[T].ToString());
            }

            BW.Write(txtDamage.Text);
            BW.Write(txtBulk.Text);

            BW.Write((byte)cbHands.SelectedIndex);
            BW.Write((byte)cbWeaponType.SelectedIndex);
            BW.Write((byte)cbCategory.SelectedIndex);
            BW.Write((byte)cbGroup.SelectedIndex);

            string Range = txtRange.Text;
            if (float.TryParse(Range, NumberStyles.Float, CultureInfo.CurrentCulture, out float RangeMeters))
            {
                Range = RangeMeters.ToString(CultureInfo.InvariantCulture);
            }
            BW.Write(Range);
            BW.Write((byte)txtReload.Value);
            BW.Write(txtMaterial.Text);
            BW.Write(txtBaseWeapon.Text);

            BW.Write((byte)lsCapabilities.Items.Count);
            foreach (string ActiveCapability in lsCapabilities.Items)
            {
                BW.Write(ActiveCapability);
            }
            BW.Write(Visual != null);
            if (Visual != null)
            {
                Visual.Write(BW);
            }

            string TechniqueName = string.Empty;
            if (cboTechnique.SelectedIndex > 0)
            {
                TechniqueName = cboTechnique.Text;
            }

            BW.Write(TechniqueName);
        }

        private void EditVisual(object Sender, EventArgs Args)
        {
            WeaponVisual Edited = new WeaponVisual();
            if (Visual != null)
            {
                Edited = Visual.Copy();
            }
            using (WeaponModelEditor Dialog = new WeaponModelEditor(Edited))
            {
                if (Dialog.ShowDialog(this) == DialogResult.OK)
                {
                    Edited.Validate();
                    Visual = null;
                    if (!string.IsNullOrWhiteSpace(Edited.ModelPath))
                    {
                        Visual = Edited;
                    }
                }
            }
        }

        private void LoadWeapon(string WeaponPath)
        {
            LifeSimCharacterParams.Init();
            Name = WeaponPath.Substring(0, WeaponPath.Length - 4).Substring(25);

            Weapon LoadedWeapon = new Weapon(Name, null);
            Visual = LoadedWeapon.Visual;

            this.Text = Name + " - Weapon Editor";

            txtName.Text = LoadedWeapon.Name;
            txtDescription.Text = LoadedWeapon.Description;

            foreach (string ActiveTrait in LoadedWeapon.ListTraitsRelativePath)
            {
                lsTraits.Items.Add(ActiveTrait);
            }

            txtDamage.Text = LoadedWeapon.Damage;
            txtBulk.Text = LoadedWeapon.Bulk;

            cbHands.SelectedIndex = (byte)LoadedWeapon.HandType;
            cbWeaponType.SelectedIndex = (byte)LoadedWeapon.WeaponType;
            cbCategory.SelectedIndex = (byte)LoadedWeapon.WeaponCategory;
            cbGroup.SelectedIndex = (byte)LoadedWeapon.WeaponGroup;

            txtRange.Text = LoadedWeapon.Range;
            txtReload.Value = LoadedWeapon.Reload;
            txtMaterial.Text = LoadedWeapon.Material;
            txtBaseWeapon.Text = LoadedWeapon.BaseWeaponPath;
            if (LoadedWeapon.TechniqueName.Length > 0)
            {
                cboTechnique.SelectedItem = LoadedWeapon.TechniqueName;
            }

            for (int A = 0; A < LoadedWeapon.ArrayCapabilityPath.Length; ++A)
            {
                lsCapabilities.Items.Add(LoadedWeapon.ArrayCapabilityPath[A]);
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

        private void btnSetBaseWeapon_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.BaseWeapon;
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

                    case ItemSelectionChoices.BaseWeapon:
                        txtBaseWeapon.Text = Items[I].Substring(0, Items[I].Length - 4).Substring(25);
                        break;
                }
            }
        }
    }
}
