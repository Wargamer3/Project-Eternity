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
    /// Edits one Bright Sky monster: stats, damage taken and rewards, then its motions, shots and other lists, each on its own tab.
    /// </summary>
    public partial class MonsterEditor : BaseEditor
    {
        private Monster ActiveMonster;

        public MonsterEditor()
        {
            InitializeComponent();
        }

        public MonsterEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveMonster = new Monster();
                SaveItem(FilePath, FilePath);
            }

            LoadMonster(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(Monster.ContentPath);

            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathBrightSkyMonsters }, "Bright Sky/Monsters/", new string[] { Monster.FileExtension }, typeof(MonsterEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ItemPath));
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveMonster.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void LoadMonster(string MonsterFilePath)
        {
            string MonsterPath = GetRelativePath(MonsterFilePath);

            ActiveMonster = new Monster(MonsterPath);
            FillPages();
            Text = MonsterPath + " - Monster Editor";
        }

        /// <summary>
        /// The monster's values, then a tab for each of its lists.
        /// </summary>
        private void FillPages()
        {
            FieldPage GeneralPage = new FieldPage("General", CharacterFields.CreateMonsterPanel(), ActiveMonster);
            List<string> ListShownProperty = GeneralPage.GetPropertyNames();
            ListShownProperty.Add(nameof(Monster.ListMotion));
            ListShownProperty.Add(nameof(Monster.ListShot));
            ListShownProperty.Add(nameof(Monster.ListAttachment));
            ListShownProperty.Add(nameof(Monster.ListTextureGroup));

            tcMonster.TabPages.Clear();
            tcMonster.TabPages.Add(GeneralPage);
            tcMonster.TabPages.Add(CharacterLists.CreatePage("Motions", ActiveMonster, new List<string> { nameof(Monster.ListMotion) },
                CharacterLists.CreateMotionList("Motions"), MotionFields.CreateMotionSection("Motion")));
            tcMonster.TabPages.Add(CharacterLists.CreatePage("Shots", ActiveMonster, new List<string> { nameof(Monster.ListShot) },
                CharacterLists.CreateShotList(), CharacterLists.CreateSection(CharacterFields.CreateShotPanel()), new List<string> { nameof(MonsterShot.ListMotion) },
                CharacterLists.CreateMotionList("Motions of the shot"), MotionFields.CreateMotionSection("Motion of the shot")));
            tcMonster.TabPages.Add(CharacterLists.CreatePage("Attached models", ActiveMonster, new List<string> { nameof(Monster.ListAttachment) },
                CharacterLists.CreateAttachmentList(), CharacterLists.CreateSection(CharacterFields.CreateAttachmentPanel()),
                new List<string> { nameof(MonsterAttachment.ListMotion) }, CharacterLists.CreateMotionList("Motions of the model"),
                MotionFields.CreateMotionSection("Motion of the model")));
            tcMonster.TabPages.Add(CharacterLists.CreatePage("Texture animations", ActiveMonster, new List<string> { nameof(Monster.ListTextureGroup) },
                TextureGroupColumns.CreateGroupList(), MotionFields.CreateTextureGroupSection(), new List<string> { nameof(MonsterTextureGroup.ListFrame) },
                TextureGroupColumns.CreateFrameList(), new ElementSection(new List<FieldPanel>())));
            PropertyPage.AddOtherPage(tcMonster, ActiveMonster, ListShownProperty);
        }

        /// <summary>
        /// The path the game uses for the file: relative to the content folder of its kind, without the extension.
        /// </summary>
        private static string GetRelativePath(string ItemFilePath)
        {
            string RelativePath = ItemFilePath.Replace("\\", "/");

            int ContentIndex = RelativePath.IndexOf(Monster.ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                RelativePath = RelativePath.Substring(ContentIndex + Monster.ContentPath.Length);
            }

            if (RelativePath.EndsWith(Monster.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = RelativePath.Substring(0, RelativePath.Length - Monster.FileExtension.Length);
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
