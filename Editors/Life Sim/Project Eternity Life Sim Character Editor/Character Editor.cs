using System;
using System.IO;
using System.Linq;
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
        private enum ItemSelectionChoices { Nothing, Ancestry, Background, Class, Deity, Language, Capability, AIProfile, Skill, Skin,  };

        private ItemSelectionChoices ItemSelectionChoice;

        private DetailsEditor frmDetailsEditor;
        private CharacterQuotesEditor frmQuoteEditor;
        private RelationshipEditor frmRelationshipEditor;

        private PlayerCharacter LoadedCharacter;
        private readonly ToolStripMenuItem tsmAIProfile;
        private readonly ToolStripMenuItem tsmSetAIProfile;
        private readonly ToolStripMenuItem tsmClearAIProfile;

        public CharacterEditor()
        {
            InitializeComponent();
            ItemSelectionChoice = ItemSelectionChoices.Nothing;
            frmDetailsEditor = new DetailsEditor();

            tsmAIProfile = new ToolStripMenuItem("AI Profile: None");
            tsmSetAIProfile = new ToolStripMenuItem("Select AI Profile");
            tsmClearAIProfile = new ToolStripMenuItem("Clear AI Profile");
            tsmSetAIProfile.Click += tsmSetAIProfile_Click;
            tsmClearAIProfile.Click += tsmClearAIProfile_Click;
            tsmAIProfile.DropDownItems.Add(tsmSetAIProfile);
            tsmAIProfile.DropDownItems.Add(tsmClearAIProfile);
            menuStrip1.Items.Add(tsmAIProfile);
            ToolStripMenuItem StartingCombat = new ToolStripMenuItem("Starting Combat");
            StartingCombat.Click += tsmStartingCombat_Click;
            menuStrip1.Items.Add(StartingCombat);
            txtLevel.ValueChanged += txtLevel_ValueChanged;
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
            this.Text = ItemName + " - Character Editor";
            string CombatFactionId = frmDetailsEditor == null ? string.Empty : frmDetailsEditor.txtCombatFactionId.Text;
            if (!string.IsNullOrWhiteSpace(CombatFactionId))
            {
                CombatRelations.NormalizeFactionId(CombatFactionId);
            }
            bool SaveAs = !string.IsNullOrEmpty(FilePath)
                && !string.Equals(Path.GetFullPath(ItemPath), Path.GetFullPath(FilePath), StringComparison.OrdinalIgnoreCase);
            CharacterCombatLoadout StartingLoadout;
            List<SpellCard> ListStartingSpell = null;
            if (SaveAs)
            {
                StartingLoadout = CharacterCombatLoadout.Load(FilePath);
                string SourceSpellPath = Path.ChangeExtension(FilePath, ".pfs");
                if (File.Exists(SourceSpellPath))
                {
                    ListStartingSpell = SpellLoadout.Parse(File.ReadAllLines(SourceSpellPath));
                }
            }
            else
            {
                StartingLoadout = CharacterCombatLoadout.Load(ItemPath);
            }

            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS);

            BW.Write(txtName.Text);
            BW.Write(txtDescription.Text);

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
            BW.Write(LoadedCharacter.Background.RelativePath);
            BW.Write(LoadedCharacter.Class.RelativePath);
            BW.Write(LoadedCharacter.Deity.RelativePath);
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

            BW.Write(LoadedCharacter.AI.AIProfilePath ?? string.Empty);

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
                    BW.Write((string)frmQuoteEditor.lsMapQuotes.Items[Q]);

                BW.Write(frmQuoteEditor.lsVersusQuotes.Items.Count - 1);
                for (int Q = 1; Q < frmQuoteEditor.lsVersusQuotes.Items.Count; Q++)
                    BW.Write((string)frmQuoteEditor.lsVersusQuotes.Items[Q]);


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
            int StartingLevel = Math.Max(1, Convert.ToInt32(decimal.Truncate(txtLevel.Value)));
            if (SaveAs && StartingLoadout == null && StartingLevel == 1)
            {
                File.Delete(Path.ChangeExtension(ItemPath, ".pcl"));
            }
            else
            {
                if (StartingLoadout == null)
                {
                    StartingLoadout = new CharacterCombatLoadout();
                }

                StartingLoadout.Level = StartingLevel;
                StartingLoadout.Save(ItemPath);
            }

            if (SaveAs)
            {
                if (ListStartingSpell == null)
                {
                    File.Delete(Path.ChangeExtension(ItemPath, ".pfs"));
                }
                else
                {
                    SpellLoadout.Save(Path.ChangeExtension(ItemPath, ".pfs"), ListStartingSpell);
                }
            }
        }

        private void LoadCharacter(string CharacterPath)
        {
            LifeSimCharacterParams.Init();
            Name = GetContentItemName(CharacterPath, "Characters");

            LoadedCharacter = new PlayerCharacter(Name, null);

            this.Text = Name + " - Character Editor";

            txtName.Text = LoadedCharacter.Name;
            txtDescription.Text = LoadedCharacter.Description;

            txtAncestry.Text = LoadedCharacter.Ancestry.Name;
            txtBackground.Text = LoadedCharacter.Background.Name;
            txtClass.Text = LoadedCharacter.Class.Name;
            txtDeity.Text = LoadedCharacter.Deity.Name;
            tsmAIProfile.Text = string.IsNullOrEmpty(LoadedCharacter.AI.AIProfilePath)
                ? "AI Profile: None"
                : "AI Profile: " + LoadedCharacter.AI.AIProfilePath;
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
            decimal ShownLevel = LoadedCharacter.Level < 1 ? 1 : LoadedCharacter.Level;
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

        public override void DeleteItem()
        {
            CombatRelations.SaveCharacterFactionId(FilePath, string.Empty);
            string SpellFilePath = Path.ChangeExtension(FilePath, ".pfs");
            if (File.Exists(SpellFilePath))
            {
                File.Delete(SpellFilePath);
            }
            string LoadoutFilePath = Path.ChangeExtension(FilePath, ".pcl");
            if (File.Exists(LoadoutFilePath))
            {
                File.Delete(LoadoutFilePath);
            }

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

        private void tsmCombatSpells_Click(object sender, EventArgs e)
        {
            using (CombatSpellLoadoutEditor Editor = new CombatSpellLoadoutEditor(FilePath))
            {
                Editor.ShowDialog(this);
            }
        }

        private void tsmStartingCombat_Click(object sender, EventArgs e)
        {
            using (StartingCombatLoadoutEditor Editor = new StartingCombatLoadoutEditor(FilePath))
            {
                Editor.ShowDialog(this);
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
            txtSpeed.Text = "" + LoadedCharacter.Combat.SpeedFeet;
            txtSize.Text = LoadedCharacter.Ancestry == null ? "" : LoadedCharacter.Ancestry.Size.ToString();
            int SheetLevel = LoadedCharacter.Level < 1 ? 1 : LoadedCharacter.Level;
            txtDifficultyClass.Text = LoadedCharacter.Combat.StartingCombatLoadout != null
                && LoadedCharacter.Combat.StartingCombatLoadout.SpellRank != Proficiency.ProficiencyRanks.None
                ? "" + (10 + LoadedCharacter.Combat.CastingAbility + SheetLevel + LoadedCharacter.Combat.SpellProficiency)
                : "";
        }

        protected void ListMenuItemsSelected(List<string> Items)
        {
            if (Items == null)
                return;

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

                    case ItemSelectionChoices.Background:
                        Name = GetContentItemName(Items[I], "Character Backgrounds");
                        txtBackground.Text = Name;
                        CharacterBackground LoadedBackground = new CharacterBackground(Name);
                        LoadedCharacter.Background = LoadedBackground;
                        break;

                    case ItemSelectionChoices.Class:
                        Name = GetContentItemName(Items[I], "Classes");
                        txtClass.Text = Name;
                        CharacterClass LoadedClass = new CharacterClass(Name, null);
                        LoadedCharacter.Class = LoadedClass;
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
