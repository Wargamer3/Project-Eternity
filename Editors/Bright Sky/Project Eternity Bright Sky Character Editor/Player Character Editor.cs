using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// Edits one Bright Sky character: its values by subject, then its motions, hits, shots and steps, each on its own tab.
    /// </summary>
    public partial class PlayerCharacterEditor : BaseEditor
    {
        private PlayerCharacter ActiveCharacter;

        public PlayerCharacterEditor()
        {
            InitializeComponent();
        }

        public PlayerCharacterEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveCharacter = new PlayerCharacter();
                SaveItem(FilePath, FilePath);
            }

            LoadCharacter(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(PlayerCharacter.ContentPath);

            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathBrightSkyCharacters }, "Bright Sky/Characters/", new string[] { PlayerCharacter.FileExtension }, typeof(PlayerCharacterEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ItemPath));
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveCharacter.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void LoadCharacter(string CharacterFilePath)
        {
            string CharacterPath = GetRelativePath(CharacterFilePath);

            ActiveCharacter = new PlayerCharacter(CharacterPath);
            FillPages();
            Text = CharacterPath + " - Character Editor";
        }

        private void FillPages()
        {
            List<string> ListShownProperty = new List<string>();
            tcCharacter.TabPages.Clear();
            AddFieldPage("General", CharacterFields.CreateGeneralPanel(), ListShownProperty);
            AddFieldPage("Body", CharacterFields.CreateBodyPanel(), ListShownProperty);
            AddFieldPage("Attacks", CharacterFields.CreateAttackPanel(), ListShownProperty);
            AddFieldPage("Eye camera", CharacterFields.CreateEyeCameraPanel(), ListShownProperty);

            AddListPage("Motions", new List<string> { nameof(PlayerCharacter.ListMotion), nameof(PlayerCharacter.ListHandMotion) },
                CharacterLists.CreateMotionList("Motions"), MotionFields.CreateMotionSection("Motion"), ListShownProperty);

            // The many motion numbers keep the property grid.
            PropertyPage MotionPage = new PropertyPage("Motion numbers", ActiveCharacter, new List<string> { "Motions", "Motion keys" }, ListShownProperty);
            tcCharacter.TabPages.Add(MotionPage);
            ListShownProperty.AddRange(MotionPage.GetPropertyNames());

            ElementSection HitChildSection = new ElementSection(new List<FieldPanel> { CharacterFields.CreateHitFramePanel(), CharacterFields.CreateSoundPanel() });
            AddListPage("Hits", new List<string> { nameof(PlayerCharacter.ListComboHit), nameof(PlayerCharacter.ListChargeHit) },
                CharacterLists.CreateHitList(), CharacterLists.CreateSection(CharacterFields.CreateHitPanel()),
                new List<string> { nameof(PlayerHit.ListHitFrame), nameof(PlayerHit.ListSound) },
                CharacterLists.CreateTextList("Frames and sounds of the hit"), HitChildSection, ListShownProperty);

            // So do the shot steps: each kind of attack uses other values of the forty-eight they have.
            AddListPage("Shot steps", new List<string> { nameof(PlayerCharacter.ListShotStep) }, CharacterLists.CreateShotStepList(),
                new ElementSection(new List<FieldPanel>()), new List<string> { nameof(PlayerShotStep.ListSound) },
                CharacterLists.CreateTextList("Sounds of the step"), CharacterLists.CreateSection(CharacterFields.CreateSoundPanel()), ListShownProperty);
            AddListPage("Shots", new List<string> { nameof(PlayerCharacter.ListShot) }, CharacterLists.CreateShotList(),
                CharacterLists.CreateSection(CharacterFields.CreateShotPanel()), new List<string> { nameof(MonsterShot.ListMotion) },
                CharacterLists.CreateMotionList("Motions of the shot"), MotionFields.CreateMotionSection("Motion of the shot"), ListShownProperty);
            AddListPage("Foot steps", new List<string> { nameof(PlayerCharacter.ListFootStep) }, CharacterLists.CreateFootStepList(),
                CharacterLists.CreateSection(CharacterFields.CreateFootStepPanel()), ListShownProperty);
            AddListPage("Dust keys", new List<string> { nameof(PlayerCharacter.ListDustKey) }, CharacterLists.CreateDustKeyList(),
                CharacterLists.CreateSection(CharacterFields.CreateDustKeyPanel()), ListShownProperty);
            PropertyPage.AddOtherPage(tcCharacter, ActiveCharacter, ListShownProperty);
        }

        /// <summary>
        /// Adds a tab and tells which of the character's properties it shows.
        /// </summary>
        private void AddFieldPage(string Title, FieldPanel pnlFields, List<string> ListShownProperty)
        {
            tcCharacter.TabPages.Add(new FieldPage(Title, pnlFields, ActiveCharacter));
            ListShownProperty.AddRange(pnlFields.GetPropertyNames());
        }

        private void AddListPage(string Title, List<string> ListPropertyName, ElementList MainList, ElementSection MainSection, List<string> ListShownProperty)
        {
            AddListPage(Title, ListPropertyName, MainList, MainSection, new List<string>(), null, null, ListShownProperty);
        }

        private void AddListPage(string Title, List<string> ListPropertyName, ElementList MainList, ElementSection MainSection, List<string> ListChildProperty,
            ElementList ChildList, ElementSection ChildSection, List<string> ListShownProperty)
        {
            tcCharacter.TabPages.Add(CharacterLists.CreatePage(Title, ActiveCharacter, ListPropertyName, MainList, MainSection, ListChildProperty, ChildList,
                ChildSection));
            ListShownProperty.AddRange(ListPropertyName);
        }

        /// <summary>
        /// The path the game uses for the file: relative to the content folder of its kind, without the extension.
        /// </summary>
        private static string GetRelativePath(string ItemFilePath)
        {
            string RelativePath = ItemFilePath.Replace("\\", "/");

            int ContentIndex = RelativePath.IndexOf(PlayerCharacter.ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                RelativePath = RelativePath.Substring(ContentIndex + PlayerCharacter.ContentPath.Length);
            }

            if (RelativePath.EndsWith(PlayerCharacter.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = RelativePath.Substring(0, RelativePath.Length - PlayerCharacter.FileExtension.Length);
            }

            return RelativePath;
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            SaveItem(FilePath, null);
        }
    }
}
