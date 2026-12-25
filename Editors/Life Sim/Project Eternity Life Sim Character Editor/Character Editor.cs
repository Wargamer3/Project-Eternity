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
    public partial class CharacterEditor : BaseEditor
    {
        private enum ItemSelectionChoices { Nothing, Ancestry, Heritage, Background, Class, Deity, Language, Capability, AIProfile, Skill, Skin,  };

        private ItemSelectionChoices ItemSelectionChoice;

        private DetailsEditor frmDetailsEditor;
        private CharacterQuotesEditor frmQuoteEditor;
        private RelationshipEditor frmRelationshipEditor;

        private PlayerCharacter LoadedCharacter;

        public CharacterEditor()
        {
            InitializeComponent();
            ItemSelectionChoice = ItemSelectionChoices.Nothing;
            frmDetailsEditor = new DetailsEditor();
        }

        public CharacterEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                FileStream fs = File.Create(FilePath);
                fs.Close();
                LoadedCharacter = new PlayerCharacter(null, null, Microsoft.Xna.Framework.Vector3.Zero);
                cbSex.SelectedIndex = 0;
                SaveItem(FilePath, FilePath);
            }

            LoadCharacter(this.FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimCharacters }, "Life Sim/Characters/", new string[] { ".pec" }, typeof(CharacterEditor), true, null, true),
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimPortraitSprites }, "Life Sim/Characters/Portrait Sprites/", new string[] { ".xnb" }, typeof(ProjectEternityImageViewer), false),
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimMapSprites }, "Life Sim/Characters/Map Sprites/", new string[] { ".xnb" }, typeof(ProjectEternityImageViewer), false),
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimCharacterModels }, "Life Sim/Characters/Models/", new string[] { ".glb" }, typeof(ProjectEternityImageViewer), false, null, true),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            ReadKeyAttributeChoice();
            if (LoadedCharacter.Class.ListKeyAttribute.Count > 0 && LoadedCharacter.KeyAttribute == PlayerCharacter.CharacterStats.Free)
            {
                MessageBox.Show(this, "Choose a key attribute before saving.", "Character Editor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                cbKeyAttribute.Focus();
                return;
            }

            foreach (LevelUpChoice ActiveChoice in LoadedCharacter.GetLevelUpChoices())
            {
                string Selection = LoadedCharacter.GetLevelUpSelection(ActiveChoice.Name);
                if (!ActiveChoice.Allows(Selection) && ActiveChoice.ListOption.Count > 0)
                {
                    MessageBox.Show(this, "Choose an option for " + ActiveChoice.Name + " in Progression before saving.", "Character Editor",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
            }

            this.Text = ItemName + " - Character Editor";
            string CombatFactionId = string.Empty;
            if (frmDetailsEditor != null)
            {
                CombatFactionId = frmDetailsEditor.txtCombatFactionId.Text;
            }
            if (!string.IsNullOrWhiteSpace(CombatFactionId))
            {
                CombatRelations.NormalizeFactionId(CombatFactionId);
            }
            CharacterCombatLoadout StartingLoadout = LoadedCharacter.Combat.StartingCombatLoadout;
            if (StartingLoadout != null)
            {
                StartingLoadout.Validate();
            }
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);
            CharacterCombatLoadout.Write(BW, StartingLoadout);

            if (frmDetailsEditor == null)
            {
                BW.Write("");
                BW.Write("");
                BW.Write("");
                BW.Write("");
            }
            else
            {
                BW.Write(frmDetailsEditor.txtPortraitSprite.Text);
                BW.Write(frmDetailsEditor.txtMapSprite.Text);
                BW.Write(frmDetailsEditor.txt3DModel.Text);
                BW.Write(frmDetailsEditor.txtTags.Text);
            }

            BW.Write(LoadedCharacter.Ancestry.RelativePath);
            string HeritagePath = string.Empty;
            if (LoadedCharacter.Heritage != null)
            {
                HeritagePath = LoadedCharacter.Heritage.RelativePath;
            }
            BW.Write(HeritagePath);
            BW.Write(LoadedCharacter.Background.RelativePath);
            BW.Write(LoadedCharacter.Class.RelativePath);
            BW.Write(LoadedCharacter.Deity.RelativePath);
            BW.Write(Convert.ToByte(LoadedCharacter.KeyAttribute));
            BW.Write(Math.Max(1, decimal.ToInt32(txtLevel.Value)));
            LoadedCharacter.WriteLevelUpSelections(BW);
            LevelGain.WriteList(BW, LoadedCharacter.ListLevelGain);
            BW.Write((byte)txtAge.Value);
            BW.Write((byte)cbSex.SelectedIndex);

            BW.Write((byte)lsLanguages.Items.Count);
            foreach (string ActiveLanguage in lsLanguages.Items)
            {
                BW.Write(ActiveLanguage);
            }

            #region Skills

            BW.Write((byte)lsCapabilities.Items.Count);
            foreach(string ActiveCapability in lsCapabilities.Items)
            {
                BW.Write(ActiveCapability);
            }

            string AIProfilePath = LoadedCharacter.AI.AIProfilePath;
            if (AIProfilePath == null)
            {
                AIProfilePath = string.Empty;
            }
            BW.Write(AIProfilePath);

            BW.Write((byte)lsPassiveSkills.Items.Count);
            foreach (string ActiveSpell in lsPassiveSkills.Items)
            {
                BW.Write(ActiveSpell);
            }

            #endregion

            if (frmRelationshipEditor == null)
            {
                BW.Write((byte)0);
            }
            else
            {
                frmRelationshipEditor.Save(BW);
            }

            #region Quotes

            if (frmQuoteEditor == null)
            {
                BW.Write(0);
                BW.Write(0);
                BW.Write(0);
            }
            else
            {
                BW.Write(frmQuoteEditor.lsMapQuotes.Items.Count - 1);
                for (int Q = 1; Q < frmQuoteEditor.lsMapQuotes.Items.Count; Q++)
                {
                    BW.Write((string)frmQuoteEditor.lsMapQuotes.Items[Q]);
                }

                BW.Write(frmQuoteEditor.lsVersusQuotes.Items.Count - 1);
                for (int Q = 1; Q < frmQuoteEditor.lsVersusQuotes.Items.Count; Q++)
                {
                    BW.Write((string)frmQuoteEditor.lsVersusQuotes.Items[Q]);
                }


                BW.Write((byte)frmQuoteEditor.lvBaseQuotes.Items.Count);

                QuoteSet Quotes;
                //Base quotes
                for (int I = 0; I < frmQuoteEditor.lvBaseQuotes.Items.Count; I++)
                {
                    if (frmQuoteEditor == null)
                    {
                        BW.Write(0);
                    }
                    else
                    {
                        Quotes = (QuoteSet)frmQuoteEditor.lvBaseQuotes.Items[I].Tag;
                        Quotes.Write(BW);
                    }
                }
            }

            #endregion

            FS.Close();
            BW.Close();
            CombatRelations.SaveCharacterFactionId(ItemPath, CombatFactionId);
        }

        private void LoadCharacter(string CharacterPath)
        {
            LifeSimCharacterParams.Init();
            LifeSimCharacterParams.PrepareChoices();
            Name = GetContentItemName(CharacterPath, "Characters");

            LoadedCharacter = new PlayerCharacter(Name, null);

            this.Text = Name + " - Character Editor";

            txtName.Text = LoadedCharacter.Name;
            txtDescription.Text = LoadedCharacter.Description;

            txtAncestry.Text = LoadedCharacter.Ancestry.Name;
            txtHeritage.Text = string.Empty;
            if (LoadedCharacter.Heritage != null)
            {
                txtHeritage.Text = LoadedCharacter.Heritage.Name;
            }
            txtBackground.Text = LoadedCharacter.Background.Name;
            txtClass.Text = LoadedCharacter.Class.Name;
            LoadKeyAttributeChoices(LoadedCharacter.KeyAttribute);
            txtDeity.Text = LoadedCharacter.Deity.Name;
            tsmAIProfile.Text = "AI Profile: None";
            if (!string.IsNullOrEmpty(LoadedCharacter.AI.AIProfilePath))
            {
                tsmAIProfile.Text = "AI Profile: " + LoadedCharacter.AI.AIProfilePath;
            }
            txtAge.Value = LoadedCharacter.Age;
            cbSex.SelectedIndex = (int)LoadedCharacter.CharacterSex;

            frmQuoteEditor = new CharacterQuotesEditor();
            frmDetailsEditor = new DetailsEditor();
            frmRelationshipEditor = new RelationshipEditor(LoadedCharacter.ArrayRelationshipBonus);

            frmDetailsEditor.txtMapSprite.Text = LoadedCharacter.SpriteMapPath;
            frmDetailsEditor.txtPortraitSprite.Text = LoadedCharacter.SpritPortraitPath;
            frmDetailsEditor.txt3DModel.Text = LoadedCharacter.Model3DPath;
            frmDetailsEditor.txtTags.Text = LoadedCharacter.Tags;
            frmDetailsEditor.txtCombatFactionId.Text = LoadedCharacter.Combat.CombatFactionId;

            UpdateStats();
            decimal ShownLevel = Math.Max(1, LoadedCharacter.Level);
            if (ShownLevel > txtLevel.Maximum)
            {
                txtLevel.Maximum = ShownLevel;
            }

            txtLevel.Value = ShownLevel;

            for (int A = 0; A < LoadedCharacter.ArrayCapabilityPath.Length; ++A)
            {
                lsCapabilities.Items.Add(LoadedCharacter.ArrayCapabilityPath[A]);
            }

            for (int S = 0; S < LoadedCharacter.ArrayPassiveSkill.Length; ++S)
            {
                lsPassiveSkills.Items.Add(LoadedCharacter.ArrayPassiveSkill[S]);
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath, Path.GetFileName(FilePath));
        }

        private void progressionToolStripMenuItem_Click(object Sender, EventArgs Args)
        {
            using (LevelUpChoicesEditor Editor = new LevelUpChoicesEditor(LoadedCharacter))
            {
                if (Editor.ShowDialog(this) == DialogResult.OK)
                {
                    UpdateStats();
                }
            }
        }

        private void tsmUniqueTraits_Click(object sender, EventArgs e)
        {
            using (CharacterLevelGainsEditor Editor = new CharacterLevelGainsEditor(LoadedCharacter))
            {
                Editor.ShowDialog(this);
            }

            UpdateStats();
        }

        public override void DeleteItem()
        {
            CombatRelations.SaveCharacterFactionId(FilePath, string.Empty);
            base.DeleteItem();
        }

        private void tsmDetails_Click(object sender, EventArgs e)
        {
            frmDetailsEditor.ShowDialog();
        }

        private void tsmQuotes_Click(object sender, EventArgs e)
        {
            frmQuoteEditor.ShowDialog();
        }

        private void tsmRelationships_Click(object sender, EventArgs e)
        {
            frmRelationshipEditor.ShowDialog();
        }

        private void tsmStartingCombat_Click(object sender, EventArgs e)
        {
            using (StartingCombatLoadoutEditor Editor = new StartingCombatLoadoutEditor(FilePath, LoadedCharacter.Combat.StartingCombatLoadout))
            {
                if (Editor.ShowDialog(this) == DialogResult.OK)
                {
                    LoadedCharacter.Combat.StartingCombatLoadout = Editor.Loadout;
                }
            }
        }

        private void tsmSetAIProfile_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.AIProfile;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimAIProfiles));
        }

        private void tsmClearAIProfile_Click(object sender, EventArgs e)
        {
            LoadedCharacter.AI.AIProfilePath = string.Empty;
            LoadedCharacter.AI.AIProfile = new CharacterAIProfile();
            tsmAIProfile.Text = "AI Profile: None";
        }

        private void btnSetAncestry_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Ancestry;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimAncestries));
        }

        private void btnSetHeritage_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Heritage;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimCharacterHeritages));
        }

        private void btnSetBackground_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Background;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimCharacterBackgrounds));
        }

        private void btnSetClass_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Class;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimCharacterClasses));
        }

        private void btnSetDeity_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Deity;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimCharacterDeities));
        }

        private void btnAddLanguage_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Language;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimLanguages));
        }

        private void btnRemoveLanguage_Click(object sender, EventArgs e)
        {
            if (lsLanguages.SelectedIndex >= 0)
            {
                lsLanguages.Items.RemoveAt(lsLanguages.SelectedIndex);
            }
        }

        #region Skills

        private void lsCapabilities_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void btnAddCapability_Click(object sender, EventArgs e)
        {
            ItemSelectionChoice = ItemSelectionChoices.Capability;
            ListMenuItemsSelected(EditorHelper.ShowContextMenuWithItem(EditorHelper.GUIRootPathLifeSimCapabilities));
        }

        private void btnDeleteCapability_Click(object sender, EventArgs e)
        {
            if (lsCapabilities.SelectedIndex >= 0)
            {
                lsCapabilities.Items.RemoveAt(lsCapabilities.SelectedIndex);
            }
        }

        private void lsPassiveSkills_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void btnAddSkill_Click(object sender, EventArgs e)
        {

        }

        private void btnDeleteSkill_Click(object sender, EventArgs e)
        {

        }

        #endregion

        private void txtLevel_ValueChanged(object sender, EventArgs e)
        {
            if (LoadedCharacter == null)
            {
                return;
            }

            LoadedCharacter.Level = (int)txtLevel.Value;
            UpdateStats();
        }

        private void UpdateStats()
        {
            LoadedCharacter.Init();
            txtClassDC.Text = "";
            if (LoadedCharacter.KeyAttribute != PlayerCharacter.CharacterStats.Free)
            {
                foreach (ProficiencyLink ActiveProficiency in LoadedCharacter.Class.DicProficiencyLevelByName.Values)
                {
                    if (ActiveProficiency.LinkedProficiency.UsesKeyAttribute
                        && LoadedCharacter.DicProficiencyLevelByName.TryGetValue(ActiveProficiency.LinkedProficiencyRelativePath, out ProficiencyLink ClassDc))
                    {
                        txtClassDC.Text = ClassDc.GetValue(LoadedCharacter).ToString();
                        break;
                    }
                }
            }
            txtHP.Text = "" + LoadedCharacter.MaxHP;
            txtArmorClass.Text = "" + LoadedCharacter.Combat.AC;
            txtSTR.Text = "" + LoadedCharacter.STR;
            txtCON.Text = "" + LoadedCharacter.CON;
            txtDEX.Text = "" + LoadedCharacter.DEX;
            txtINT.Text = "" + LoadedCharacter.INT;
            txtWIS.Text = "" + LoadedCharacter.WIS;
            txtCHA.Text = "" + LoadedCharacter.CHA;
            txtFortitude.Text = "" + LoadedCharacter.Combat.Fortitude;
            txtReflex.Text = "" + LoadedCharacter.Combat.Reflex;
            txtWill.Text = "" + LoadedCharacter.Combat.Will;
            txtPerception.Text = "" + LoadedCharacter.Combat.Perception;
            txtInitiative.Text = "" + LoadedCharacter.Combat.Perception;
            txtSpeed.Text = LoadedCharacter.Combat.GetSpeedFeet().ToString();
            txtSize.Text = string.Empty;
            if (LoadedCharacter.Ancestry != null)
            {
                txtSize.Text = LoadedCharacter.CreatureSize.GetSize().ToString();
            }
            txtDifficultyClass.Text = string.Empty;
            if (LoadedCharacter.Combat.HasSlotSpellcastingSource())
            {
                txtDifficultyClass.Text = LoadedCharacter.Combat.SpellDifficultyClass(LoadedCharacter.Combat.SlotSpellcastingSourceName).ToString();
            }
        }

        private void LoadKeyAttributeChoices(PlayerCharacter.CharacterStats SavedChoice)
        {
            cbKeyAttribute.Items.Clear();
            foreach (PlayerCharacter.CharacterStats Attribute in LoadedCharacter.Class.ListKeyAttribute)
            {
                cbKeyAttribute.Items.Add(Attribute);
            }

            cbKeyAttribute.Enabled = cbKeyAttribute.Items.Count > 0;
            cbKeyAttribute.SelectedItem = SavedChoice;
            if (cbKeyAttribute.Items.Count == 1)
            {
                cbKeyAttribute.SelectedIndex = 0;
            }
            ReadKeyAttributeChoice();
        }

        private void ReadKeyAttributeChoice()
        {
            if (cbKeyAttribute.SelectedItem != null && Enum.TryParse(cbKeyAttribute.SelectedItem.ToString(), out PlayerCharacter.CharacterStats Attribute))
            {
                LoadedCharacter.SetKeyAttribute(Attribute);
            }
        }

        private void cbKeyAttribute_SelectionChangeCommitted(object Sender, EventArgs Args)
        {
            ReadKeyAttributeChoice();
            UpdateStats();
        }

        private void cbKeyAttribute_Format(object Sender, ListControlConvertEventArgs Args)
        {
            switch (Args.ListItem.ToString())
            {
                case "STR":
                    Args.Value = "Strength";
                    break;

                case "DEX":
                    Args.Value = "Dexterity";
                    break;

                case "CON":
                    Args.Value = "Constitution";
                    break;

                case "INT":
                    Args.Value = "Intelligence";
                    break;

                case "WIS":
                    Args.Value = "Wisdom";
                    break;

                case "CHA":
                    Args.Value = "Charisma";
                    break;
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
                    case ItemSelectionChoices.Ancestry:
                        Name = GetContentItemName(Items[I], "Ancestries");
                        txtAncestry.Text = Name;
                        CharacterAncestry LoadedAncestry = new CharacterAncestry(Name, null);
                        LoadedCharacter.Ancestry = LoadedAncestry;
                        break;

                    case ItemSelectionChoices.Heritage:
                        Name = GetContentItemName(Items[I], "Heritages");
                        txtHeritage.Text = Name;
                        LoadedCharacter.Heritage = new CharacterHeritage(Name);
                        break;

                    case ItemSelectionChoices.Background:
                        Name = GetContentItemName(Items[I], "Character Backgrounds");
                        txtBackground.Text = Name;
                        CharacterBackground LoadedBackground = new CharacterBackground(Name);
                        LoadedCharacter.Background = LoadedBackground;
                        break;

                    case ItemSelectionChoices.Class:
                        Name = GetContentItemName(Items[I], "Classes");
                        PlayerCharacter.CharacterStats SavedChoice = PlayerCharacter.CharacterStats.Free;
                        if (LoadedCharacter.Class.RelativePath == Name)
                        {
                            SavedChoice = LoadedCharacter.KeyAttribute;
                        }
                        else
                        {
                            LoadedCharacter.ClearLevelUpSelections();
                        }
                        txtClass.Text = Name;
                        CharacterClass LoadedClass = new CharacterClass(Name, null);
                        LoadedCharacter.Class = LoadedClass;
                        LoadedCharacter.SetKeyAttribute(SavedChoice);
                        LoadKeyAttributeChoices(SavedChoice);
                        break;

                    case ItemSelectionChoices.Deity:
                        Name = GetContentItemName(Items[I], "Deities");
                        txtDeity.Text = Name;
                        CharacterDeity LoadedDeity = new CharacterDeity(Name, null);
                        LoadedCharacter.Deity = LoadedDeity;
                        break;

                    case ItemSelectionChoices.Language:
                        Name = GetContentItemName(Items[I], "Languages");
                        lsLanguages.Items.Add(Name);
                        break;

                    case ItemSelectionChoices.Capability:
                        Name = GetContentItemName(Items[I], "Capabilities");
                        lsCapabilities.Items.Add(Name);
                        break;

                    case ItemSelectionChoices.AIProfile:
                        Name = GetContentItemName(Items[I], "AI Profiles");
                        LoadedCharacter.AI.AIProfilePath = Name;
                        LoadedCharacter.AI.AIProfile = new CharacterAIProfile(Name);
                        LoadedCharacter.AI.AIProfile.LoadBehaviorSets();
                        tsmAIProfile.Text = "AI Profile: " + Name;
                        break;
                }

                UpdateStats();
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
