using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.Editors.CardEditor
{
    public partial class ItemCardEditor : BaseEditor
    {
        private enum ItemSelectionChoices { SkillAnimation, Skill, Spell, SpellAnimation };

        private ItemSelectionChoices ItemSelectionChoice;
        private readonly List<string> AdditionalSpells;
        private readonly List<string> AdditionalSpellAnimations;

        public ItemCardEditor()
        {
            AdditionalSpells = new List<string>();
            AdditionalSpellAnimations = new List<string>();
            InitializeComponent();
            FilePath = null;

            cboRarity.SelectedIndex = 0;
        }

        public ItemCardEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                cboRarity.SelectedIndex = 0;
                cboCategory.SelectedIndex = 0;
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
                new EditorInfo(new string[] { EditorHelper.GUIRootPathSorcererStreetCardsItems, EditorHelper.GUIRootPathSorcererStreetCards }, "Sorcerer Street/Item Cards/", new string[] { ".pec" }, typeof(ItemCardEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            //Create the Part file.
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);

            BW.Write((int)txtMagicCost.Value);
            BW.Write((byte)cboRarity.SelectedIndex);
            BW.Write((byte)cboCategory.SelectedIndex);

            BW.Write(txtSkill.Text);
            BW.Write(txtAttackAnimation.Text);
            if (chkInvaderDeathVoiceOnly.Checked)
            {
                BW.Write(BattleCardDeathAnimation.VoiceOnlyAnimationPath);
            }
            else
            {
                BW.Write(txtInvaderDeathAnimation.Text);
            }
            if (chkDefenderDeathVoiceOnly.Checked)
            {
                BW.Write(BattleCardDeathAnimation.VoiceOnlyAnimationPath);
            }
            else
            {
                BW.Write(txtDefenderDeathAnimation.Text);
            }

            if (string.IsNullOrEmpty(txtSpell.Text))
            {
                BW.Write(checked((byte)AdditionalSpells.Count));
            }
            else
            {
                BW.Write(checked((byte)(AdditionalSpells.Count + 1)));
                BW.Write(txtSpell.Text);
                BW.Write(txtSpellAnimation.Text);
            }
            for (int S = 0; S < AdditionalSpells.Count; S++)
            {
                BW.Write(AdditionalSpells[S]);
                BW.Write(AdditionalSpellAnimations[S]);
            }

            FS.Close();
            BW.Close();
        }

        private void LoadCard(string UnitPath)
        {
            Name = UnitPath.Substring(0, UnitPath.Length - 4).Substring(35);
            ItemCard LoadedCard = new ItemCard(Name, null, BaseSkillRequirement.DicDefaultRequirement, BaseEffect.DicDefaultEffect, AutomaticSkillTargetType.DicDefaultTarget, Core.Skill.ManualSkillTarget.DicDefaultTarget);

            AdditionalSpells.Clear();
            AdditionalSpellAnimations.Clear();
            for (int S = 1; S < LoadedCard.ListSpellName.Count; S++)
            {
                AdditionalSpells.Add(LoadedCard.ListSpellName[S]);
                AdditionalSpellAnimations.Add(LoadedCard.ListSpellActivationAnimationPath[S]);
            }

            this.Text = LoadedCard.Name + " - Project Eternity Item Card Editor";

            txtName.Text = LoadedCard.Name;
            txtDescription.Text = LoadedCard.Description;
            txtSkill.Text = LoadedCard.SkillChainName;
            txtAttackAnimation.Text = LoadedCard.ItemActivationAnimationPath;
            txtInvaderDeathAnimation.Text = string.Empty;
            chkInvaderDeathVoiceOnly.Checked = LoadedCard.InvaderDeathAnimationPath == BattleCardDeathAnimation.VoiceOnlyAnimationPath;
            if (!chkInvaderDeathVoiceOnly.Checked)
            {
                txtInvaderDeathAnimation.Text = LoadedCard.InvaderDeathAnimationPath;
            }
            txtDefenderDeathAnimation.Text = string.Empty;
            chkDefenderDeathVoiceOnly.Checked = LoadedCard.DefenderDeathAnimationPath == BattleCardDeathAnimation.VoiceOnlyAnimationPath;
            if (!chkDefenderDeathVoiceOnly.Checked)
            {
                txtDefenderDeathAnimation.Text = LoadedCard.DefenderDeathAnimationPath;
            }

            txtMagicCost.Value = LoadedCard.MagicCost;
            cboRarity.SelectedIndex = (int)LoadedCard.Rarity;
            cboCategory.SelectedIndex = (int)LoadedCard.ItemType;
            if (LoadedCard.ListSpellName.Count > 0)
            {
                txtSpell.Text = LoadedCard.ListSpellName[0];
                txtSpellAnimation.Text = LoadedCard.ListSpellActivationAnimationPath[0];
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, null);
        }

        private void btnSetSkill_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Skill;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetSkillChains));
        }

        private void btnSetAttackAnimation_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.SkillAnimation;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations));
        }

        private void btnSetSpell_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Spell;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetSpells));
        }

        private void btnSetActivationAnimation_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.SpellAnimation;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations));
        }

        private void chkDeathVoiceOnly_CheckedChanged(object sender, EventArgs e)
        {
            txtInvaderDeathAnimation.Enabled = !chkInvaderDeathVoiceOnly.Checked;
            btnSetInvaderDeathAnimation.Enabled = !chkInvaderDeathVoiceOnly.Checked;
            txtDefenderDeathAnimation.Enabled = !chkDefenderDeathVoiceOnly.Checked;
            btnSetDefenderDeathAnimation.Enabled = !chkDefenderDeathVoiceOnly.Checked;
        }

        private void btnSetInvaderDeathAnimation_Click(object sender, EventArgs e)
        {
            List<string> ListAnimationFile = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations);
            if (ListAnimationFile != null && ListAnimationFile.Count > 0 && ListAnimationFile[0] != null)
            {
                string AnimationFile = ListAnimationFile[0];
                txtInvaderDeathAnimation.Text = AnimationFile.Substring(19, AnimationFile.Length - 23);
            }
        }

        private void btnSetDefenderDeathAnimation_Click(object sender, EventArgs e)
        {
            List<string> ListAnimationFile = EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations);
            if (ListAnimationFile != null && ListAnimationFile.Count > 0 && ListAnimationFile[0] != null)
            {
                string AnimationFile = ListAnimationFile[0];
                txtDefenderDeathAnimation.Text = AnimationFile.Substring(19, AnimationFile.Length - 23);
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
                            Name = Items[I].Substring(0, Items[I].Length - 5).Substring(37);
                            txtSkill.Text = Name;
                        }

                        break;

                    case ItemSelectionChoices.SkillAnimation:
                        Name = Items[I].Substring(0, Items[I].Length - 4).Substring(19);
                        txtAttackAnimation.Text = Name;
                        break;

                    case ItemSelectionChoices.Spell:
                        if (Items[I] == null)
                        {
                            txtSpell.Text = string.Empty;
                        }
                        else
                        {
                            Name = Items[I].Substring(0, Items[I].Length - 4).Substring(31);
                            txtSpell.Text = Name;
                        }

                        break;

                    case ItemSelectionChoices.SpellAnimation:
                        Name = Items[I].Substring(0, Items[I].Length - 4).Substring(19);
                        txtSpellAnimation.Text = Name;
                        break;
                }
            }
        }
    }
}
