using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.CardEditor
{
    public partial class SpellCardEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Skill, Animation };

        private ItemSelectionChoices ItemSelectionChoice;
        private readonly List<string> AdditionalSpells;
        private readonly List<string> AdditionalSpellAnimations;

        public SpellCardEditor()
        {
            AdditionalSpells = new List<string>();
            AdditionalSpellAnimations = new List<string>();
            InitializeComponent();
            FilePath = null;

            cboRarity.SelectedIndex = 0;
            pgPresentation.SelectedObject = new SpellAnimationSettings();
        }

        public SpellCardEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                cboRarity.SelectedIndex = 0;
                cboType.SelectedIndex = 0;
                FileStream fs = File.Create(FilePath);
                fs.Close();
                SaveItem(FilePath, FilePath);
            }

            LoadCard(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathSorcererStreetCardsSpells, EditorHelper.GUIRootPathSorcererStreetCards }, "Sorcerer Street/Spell Cards/", new string[] { ".pec" }, typeof(SpellCardEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            SpellAnimationSettings AnimationSettings = null;
            if (cbPresentation.Checked)
            {
                if (string.IsNullOrWhiteSpace(txtSkill.Text))
                {
                    throw new InvalidDataException("A presentation requires a spell skill.");
                }

                AnimationSettings = (SpellAnimationSettings)pgPresentation.SelectedObject;
                AnimationSettings.Visual = txtActivationAnimation.Text;
                AnimationSettings.ResolveAssets();
            }

            //Create the Part file.
            using FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            using BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);
            BW.Write(txtFlavorText.Text);
            BW.Write(txtTags.Text);
            BW.Write(cbDoublecast.Checked);
            BW.Write(cbHidden.Checked);
            BW.Write((int)txtMagicCost.Value);
            BW.Write((byte)txtCardSacrificed.Value);
            BW.Write((byte)cboRarity.SelectedIndex);
            BW.Write((byte)cboType.SelectedIndex);
            if (string.IsNullOrEmpty(txtSkill.Text))
            {
                BW.Write(checked((byte)AdditionalSpells.Count));
            }
            else
            {
                BW.Write(checked((byte)(AdditionalSpells.Count + 1)));
                BW.Write(txtSkill.Text);
                BW.Write(txtActivationAnimation.Text);
            }

            for (int S = 0; S < AdditionalSpells.Count; S++)
            {
                BW.Write(AdditionalSpells[S]);
                BW.Write(AdditionalSpellAnimations[S]);
            }

            SpellAnimationSettings.WriteCardData(BW, AnimationSettings);
            FS.Close();
            BW.Close();
        }

        private void LoadCard(string UnitPath)
        {
            Name = UnitPath.Substring(0, UnitPath.Length - 4).Substring(36);
            SpellCard LoadedCard = new SpellCard(Name, null, BaseSkillRequirement.DicDefaultRequirement, BaseEffect.DicDefaultEffect, AutomaticSkillTargetType.DicDefaultTarget, ManualSkillTarget.DicDefaultTarget);

            AdditionalSpells.Clear();
            AdditionalSpellAnimations.Clear();
            for (int S = 1; S < LoadedCard.ListSpellName.Count; S++)
            {
                AdditionalSpells.Add(LoadedCard.ListSpellName[S]);
                AdditionalSpellAnimations.Add(LoadedCard.ListSpellActivationAnimationPath[S]);
            }

            this.Text = LoadedCard.Name + " - Project Eternity Spell Card Editor";

            txtName.Text = LoadedCard.Name;
            txtDescription.Text = LoadedCard.Description;
            txtFlavorText.Text = LoadedCard.FlavorText;
            txtTags.Text = LoadedCard.Tags;
            cbDoublecast.Checked = LoadedCard.Doublecast;
            cbHidden.Checked = LoadedCard.IsHidden;

            txtMagicCost.Value = LoadedCard.MagicCost;
            txtCardSacrificed.Value = LoadedCard.DiscardCost;
            cboRarity.SelectedIndex = (int)LoadedCard.Rarity;
            cboType.SelectedIndex = (int)LoadedCard.SpellType;

            if (LoadedCard.ListSpellName.Count > 0)
            {
                txtSkill.Text = LoadedCard.ListSpellName[0];
                txtActivationAnimation.Text = LoadedCard.ListSpellActivationAnimationPath[0];
            }
            cbPresentation.Checked = LoadedCard.AnimationSettings != null;
            SpellAnimationSettings AnimationSettings = LoadedCard.AnimationSettings;
            if (AnimationSettings == null)
            {
                AnimationSettings = new SpellAnimationSettings();
            }

            pgPresentation.SelectedObject = AnimationSettings;
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            try
            {
                SaveItem(FilePath, null);
            }
            catch (Exception Error) when (Error is IOException || Error is InvalidDataException || Error is ArgumentException)
            {
                MessageBox.Show(this, Error.Message, "Unable to save spell card", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSetSkill_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Skill;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetSpells));
        }

        private void btnSetActivationAnimation_Click(object sender, EventArgs e)
        {
            if (cbPresentation.Checked)
            {
                string Asset = BrowsePresentationAsset("Spell effects (*.pea;*.glb)|*.pea;*.glb");
                if (Asset != null)
                {
                    txtActivationAnimation.Text = Asset;
                }

                return;
            }

            ItemSelectionChoice = ItemSelectionChoices.Animation;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations));
        }

        private void cbPresentation_CheckedChanged(object sender, EventArgs e)
        {
            pgPresentation.Enabled = cbPresentation.Checked;
            btnBrowsePresentationAudio.Enabled = cbPresentation.Checked;
        }

        private void btnBrowsePresentationAudio_Click(object sender, EventArgs e)
        {
            GridItem SelectedProperty = pgPresentation.SelectedGridItem;
            string Property = null;
            if (SelectedProperty != null && SelectedProperty.PropertyDescriptor != null)
            {
                Property = SelectedProperty.PropertyDescriptor.Name;
            }
            if (Property != nameof(SpellAnimationSettings.Announcement) && Property != nameof(SpellAnimationSettings.Sound))
            {
                MessageBox.Show(this, "Select Announcement or Sound in the presentation properties first.", "Spell presentation", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string Asset = BrowsePresentationAsset("Audio|*.mp3;*.wav;*.ogg");
            if (Asset == null)
            {
                return;
            }

            SpellAnimationSettings AnimationSettings = (SpellAnimationSettings)pgPresentation.SelectedObject;
            if (Property == nameof(SpellAnimationSettings.Announcement))
            {
                AnimationSettings.Announcement = Asset;
            }
            else
            {
                AnimationSettings.Sound = Asset;
            }

            pgPresentation.Refresh();
        }

        private string BrowsePresentationAsset(string Filter)
        {
            string ContentRoot = Path.GetFullPath("Content");
            using (OpenFileDialog Dialog = new OpenFileDialog
            {
                Filter = Filter,
                InitialDirectory = ContentRoot
            }

            )
            {
                if (Dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return null;
                }

                string Asset = Path.GetRelativePath(ContentRoot, Dialog.FileName);
                if (Path.IsPathRooted(Asset) || Asset == ".." || Asset.StartsWith(".." + Path.DirectorySeparatorChar))
                {
                    MessageBox.Show(this, "Choose an asset inside the game's Content folder.", "Spell presentation", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return null;
                }

                return Asset;
            }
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
                    case ItemSelectionChoices.Skill:
                        if (Items[I] == null)
                        {
                            txtSkill.Text = string.Empty;
                        }
                        else
                        {
                            Name = Items[I].Substring(0, Items[I].Length - 4).Substring(31);
                            txtSkill.Text = Name;
                        }

                        break;

                    case ItemSelectionChoices.Animation:
                        Name = Items[I].Substring(0, Items[I].Length - 4).Substring(19);
                        txtActivationAnimation.Text = Name;
                        break;
                }
            }
        }
    }
}
