using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Windows.Forms;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.SorcererStreetScreen;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ItemCard;
using static ProjectEternity.GameScreens.SorcererStreetScreen.CreatureCard;

namespace ProjectEternity.Editors.CardEditor
{
    public partial class CreatureCardEditor : BaseEditor
    {
        private enum ItemSelectionChoices { SkillAnimation, Skill, Spell, SpellAnimation };

        private ItemSelectionChoices ItemSelectionChoice;
        private readonly List<string> AdditionalSpells;
        private readonly List<string> AdditionalSpellAnimations;
        private SpellPresentation TerritoryPresentation;

        public CreatureCardEditor()
        {
            AdditionalSpells = new List<string>();
            AdditionalSpellAnimations = new List<string>();
            InitializeComponent();
            Button PresentationButton = new Button
            {
                Text = "Presentation...",
                Location = new System.Drawing.Point(7, 367),
                Size = new System.Drawing.Size(130, 20)
            };
            PresentationButton.Click += EditTerritoryPresentation;
            gbCreatureInformation.Controls.Add(PresentationButton);
            FilePath = null;

            cboRarity.SelectedIndex = 0;
            cboSubtype.SelectedIndex = 0;
        }

        public CreatureCardEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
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
                new EditorInfo(new string[] { EditorHelper.GUIRootPathSorcererStreetCardsCreatures, EditorHelper.GUIRootPathSorcererStreetCards }, "Sorcerer Street/Creature Cards/", new string[] { ".pec" }, typeof(CreatureCardEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            if (TerritoryPresentation != null)
            {
                if (string.IsNullOrWhiteSpace(txtSpell.Text))
                {
                    throw new InvalidDataException("A territory presentation requires a territory ability.");
                }

                TerritoryPresentation.Visual = txtSpellAnimation.Text;
                TerritoryPresentation.ResolveAssets();
            }

            //Create the Part file.
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);
            BW.Write((int)txtMagicCost.Value);
            BW.Write((byte)txtCardSacrificed.Value);
            BW.Write((byte)cboRarity.SelectedIndex);
            BW.Write(txtAttackAnimation.Text);
            BW.Write((int)txtMaxHP.Value);
            BW.Write((int)txtMaxST.Value);
            BW.Write(cboSubtype.Text);
            BW.Write(txtSkill.Text);
            BW.Write(decimal.ToInt32(txtManualSpellCost.Value));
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

        #region Affinities
            List<byte> ListAffinity = new List<byte>();
            if (cbAffinityNeutral.Checked)
            {
                ListAffinity.Add((byte)ElementalAffinity.Neutral);
            }

            if (cbAffinityFire.Checked)
            {
                ListAffinity.Add((byte)ElementalAffinity.Fire);
            }

            if (cbAffinityWater.Checked)
            {
                ListAffinity.Add((byte)ElementalAffinity.Water);
            }

            if (cbAffinityEarth.Checked)
            {
                ListAffinity.Add((byte)ElementalAffinity.Earth);
            }

            if (cbAffinityAir.Checked)
            {
                ListAffinity.Add((byte)ElementalAffinity.Air);
            }

            BW.Write(ListAffinity.Count);
            for (int A = 0; A < ListAffinity.Count; ++A)
            {
                BW.Write(ListAffinity[A]);
            }

        #endregion
        #region Land Limits
            List<byte> ListLandLimit = new List<byte>();
            if (cbLandLimitNeutral.Checked)
            {
                ListLandLimit.Add((byte)ElementalAffinity.Neutral);
            }

            if (cbLandLimitFire.Checked)
            {
                ListLandLimit.Add((byte)ElementalAffinity.Fire);
            }

            if (cbLandLimitWater.Checked)
            {
                ListLandLimit.Add((byte)ElementalAffinity.Water);
            }

            if (cbLandLimitEarth.Checked)
            {
                ListLandLimit.Add((byte)ElementalAffinity.Earth);
            }

            if (cbLandLimitAir.Checked)
            {
                ListLandLimit.Add((byte)ElementalAffinity.Air);
            }

            BW.Write(ListLandLimit.Count);
            for (int A = 0; A < ListLandLimit.Count; ++A)
            {
                BW.Write(ListLandLimit[A]);
            }

        #endregion
        #region Item Limits
            List<byte> ListItemLimit = new List<byte>();
            if (cbItemLimitWeapon.Checked)
            {
                ListItemLimit.Add((byte)ItemTypes.Weapon);
            }

            if (cbItemLimitArmor.Checked)
            {
                ListItemLimit.Add((byte)ItemTypes.Armor);
            }

            if (cbItemLimitTools.Checked)
            {
                ListItemLimit.Add((byte)ItemTypes.Tools);
            }

            if (cbItemLimitScrolls.Checked)
            {
                ListItemLimit.Add((byte)ItemTypes.Scrolls);
            }

            BW.Write(ListItemLimit.Count);
            for (int A = 0; A < ListItemLimit.Count; ++A)
            {
                BW.Write(ListItemLimit[A]);
            }

        #endregion
            //Terrain Requirements
            BW.Write(5);
            BW.Write((byte)ElementalAffinity.Neutral);
            BW.Write((int)txtNeutral.Value);
            BW.Write((byte)ElementalAffinity.Fire);
            BW.Write((int)txtFire.Value);
            BW.Write((byte)ElementalAffinity.Water);
            BW.Write((int)txtWater.Value);
            BW.Write((byte)ElementalAffinity.Earth);
            BW.Write((int)txtEarth.Value);
            BW.Write((byte)ElementalAffinity.Air);
            BW.Write((int)txtAir.Value);
            if (TerritoryPresentation != null)
            {
                SpellPresentation.WriteCardData(BW, TerritoryPresentation);
            }

            FS.Close();
            BW.Close();
        }

        private void LoadCard(string UnitPath)
        {
            Name = UnitPath.Substring(0, UnitPath.Length - 4).Substring(39);
            CreatureCard LoadedCard = new CreatureCard(Name, null, BaseSkillRequirement.DicDefaultRequirement, BaseEffect.DicDefaultEffect, AutomaticSkillTargetType.DicDefaultTarget, Core.Skill.ManualSkillTarget.DicDefaultTarget);
            TerritoryPresentation = LoadedCard.TerritoryPresentation;
            AdditionalSpells.Clear();
            AdditionalSpellAnimations.Clear();
            for (int S = 1; S < LoadedCard.ListSpellName.Count; S++)
            {
                AdditionalSpells.Add(LoadedCard.ListSpellName[S]);
                AdditionalSpellAnimations.Add(LoadedCard.ListSpellActivationAnimationPath[S]);
            }

            this.Text = LoadedCard.Name + " - Project Eternity Creature Card Editor";
            txtName.Text = LoadedCard.Name;
            txtDescription.Text = LoadedCard.Description;
            txtMagicCost.Value = LoadedCard.MagicCost;
            cboRarity.SelectedIndex = (int)LoadedCard.Rarity;
            txtCardSacrificed.Value = LoadedCard.DiscardCardRequired;
            txtAttackAnimation.Text = LoadedCard.AttackAnimationPath;
            txtMaxHP.Value = LoadedCard.MaxHP;
            txtMaxST.Value = LoadedCard.CurrentST;
            if (!cboSubtype.Items.Contains(LoadedCard.Subtype))
            {
                cboSubtype.Items.Add(LoadedCard.Subtype);
            }

            cboSubtype.SelectedItem = LoadedCard.Subtype;
            txtSkill.Text = LoadedCard.SkillChainName;
            txtManualSpellCost.Value = LoadedCard.TerritoryAbilityCost;
            if (LoadedCard.ListSpellName.Count > 0)
            {
                txtSpell.Text = LoadedCard.ListSpellName[0];
                txtSpellAnimation.Text = LoadedCard.ListSpellActivationAnimationPath[0];
            }

        #region Affinities
            if (LoadedCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Contains(ElementalAffinity.Neutral))
            {
                cbAffinityNeutral.Checked = true;
            }

            if (LoadedCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Contains(ElementalAffinity.Fire))
            {
                cbAffinityFire.Checked = true;
            }

            if (LoadedCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Contains(ElementalAffinity.Water))
            {
                cbAffinityWater.Checked = true;
            }

            if (LoadedCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Contains(ElementalAffinity.Earth))
            {
                cbAffinityEarth.Checked = true;
            }

            if (LoadedCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).ArrayElementAffinity.Contains(ElementalAffinity.Air))
            {
                cbAffinityAir.Checked = true;
            }

        #endregion
        #region Land Limits
            if (LoadedCard.ArrayLandLimit.Contains(ElementalAffinity.Neutral))
            {
                cbLandLimitNeutral.Checked = true;
            }

            if (LoadedCard.ArrayLandLimit.Contains(ElementalAffinity.Fire))
            {
                cbLandLimitFire.Checked = true;
            }

            if (LoadedCard.ArrayLandLimit.Contains(ElementalAffinity.Water))
            {
                cbLandLimitWater.Checked = true;
            }

            if (LoadedCard.ArrayLandLimit.Contains(ElementalAffinity.Earth))
            {
                cbLandLimitEarth.Checked = true;
            }

            if (LoadedCard.ArrayLandLimit.Contains(ElementalAffinity.Air))
            {
                cbLandLimitAir.Checked = true;
            }

        #endregion
        #region Item Limits
            if (LoadedCard.ArrayItemLimit.Contains(ItemTypes.Weapon))
            {
                cbItemLimitWeapon.Checked = true;
            }

            if (LoadedCard.ArrayItemLimit.Contains(ItemTypes.Armor))
            {
                cbItemLimitArmor.Checked = true;
            }

            if (LoadedCard.ArrayItemLimit.Contains(ItemTypes.Tools))
            {
                cbItemLimitTools.Checked = true;
            }

            if (LoadedCard.ArrayItemLimit.Contains(ItemTypes.Scrolls))
            {
                cbItemLimitScrolls.Checked = true;
            }

        #endregion
        #region Terrain Requirements
            if (LoadedCard.DicTerrainRequiement.ContainsKey(ElementalAffinity.Neutral))
            {
                txtNeutral.Value = LoadedCard.DicTerrainRequiement[ElementalAffinity.Neutral];
            }

            if (LoadedCard.DicTerrainRequiement.ContainsKey(ElementalAffinity.Fire))
            {
                txtFire.Value = LoadedCard.DicTerrainRequiement[ElementalAffinity.Fire];
            }

            if (LoadedCard.DicTerrainRequiement.ContainsKey(ElementalAffinity.Water))
            {
                txtWater.Value = LoadedCard.DicTerrainRequiement[ElementalAffinity.Water];
            }

            if (LoadedCard.DicTerrainRequiement.ContainsKey(ElementalAffinity.Earth))
            {
                txtEarth.Value = LoadedCard.DicTerrainRequiement[ElementalAffinity.Earth];
            }

            if (LoadedCard.DicTerrainRequiement.ContainsKey(ElementalAffinity.Air))
            {
                txtAir.Value = LoadedCard.DicTerrainRequiement[ElementalAffinity.Air];
            }
        #endregion
        }

        private void btnSetAttackAnimation_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.SkillAnimation;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathAnimations));
        }

        private void btnSetSkill_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Skill;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathSorcererStreetSkillChains));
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

        private void EditTerritoryPresentation(object Sender, EventArgs Args)
        {
            SpellPresentation Draft = TerritoryPresentation?.Copy() ?? new SpellPresentation();
            Draft.Visual = txtSpellAnimation.Text;
            using Form Dialog = new Form
            {
                Text = "Territory Ability Presentation",
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new System.Drawing.Size(440, 360)
            };
            PropertyGrid Grid = new PropertyGrid
            {
                Dock = DockStyle.Fill,
                SelectedObject = Draft,
                ToolbarVisible = false
            };
            FlowLayoutPanel Buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Bottom,
                Height = 36
            };
            Button Visual = new Button
            {
                Text = "Visual..."
            };
            Button Audio = new Button
            {
                Text = "Audio..."
            };
            Button Save = new Button
            {
                Text = "Apply",
                DialogResult = DialogResult.OK
            };
            Button Clear = new Button
            {
                Text = "Clear",
                DialogResult = DialogResult.No
            };
            Button Cancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel
            };
            Buttons.Controls.AddRange(new Control[] { Visual, Audio, Save, Clear, Cancel });
            Dialog.Controls.Add(Grid);
            Dialog.Controls.Add(Buttons);
            Dialog.AcceptButton = Save;
            Dialog.CancelButton = Cancel;
            Visual.Click += (_, _) => BrowseAsset(null);
            Audio.Click += (_, _) =>
            {
                string Property = Grid.SelectedGridItem?.PropertyDescriptor?.Name;
                if (Property != nameof(SpellPresentation.Sound) && Property != nameof(SpellPresentation.Announcement))
                {
                    MessageBox.Show(Dialog, "Select Sound or Announcement first.");
                    return;
                }

                BrowseAsset(Property);
            };
            void BrowseAsset(string Property)
            {
                string Content = Path.GetFullPath("Content");
                using OpenFileDialog Picker = new OpenFileDialog
                {
                    InitialDirectory = Content,
                    Filter = Property == null ? "Effects|*.pefx;*.glb" : "Audio|*.wav;*.mp3;*.ogg"
                };
                if (Picker.ShowDialog(Dialog) != DialogResult.OK)
                {
                    return;
                }

                string Relative = Path.GetRelativePath(Content, Picker.FileName);
                if (Relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal) || Path.IsPathRooted(Relative))
                {
                    MessageBox.Show(Dialog, "Choose an asset inside Content.");
                    return;
                }

                if (Property == nameof(SpellPresentation.Sound))
                {
                    Draft.Sound = Relative;
                }
                else if (Property == nameof(SpellPresentation.Announcement))
                {
                    Draft.Announcement = Relative;
                }
                else
                {
                    Draft.Visual = Relative;
                }

                Grid.Refresh();
            }

            Save.Click += (_, _) =>
            {
                try
                {
                    Draft.ResolveAssets();
                }
                catch (Exception Error)when (Error is IOException || Error is InvalidDataException || Error is ArgumentException)
                {
                    Dialog.DialogResult = DialogResult.None;
                    MessageBox.Show(Dialog, Error.Message);
                }
            };
            DialogResult Result = Dialog.ShowDialog(this);
            if (Result == DialogResult.OK)
            {
                TerritoryPresentation = Draft;
                txtSpellAnimation.Text = Draft.Visual;
            }
            else if (Result == DialogResult.No)
            {
                TerritoryPresentation = null;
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
                    case ItemSelectionChoices.SkillAnimation:
                        Name = Items[I].Substring(0, Items[I].Length - 4).Substring(19);
                        txtAttackAnimation.Text = Name;
                        break;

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

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, null);
        }
    }
}
