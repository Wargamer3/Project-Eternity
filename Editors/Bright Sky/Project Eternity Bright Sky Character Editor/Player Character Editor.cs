using System;
using System.IO;
using System.Text;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// Edits one Bright Sky character: stats, body, motions and attack.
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
            pgCharacter.SelectedObject = ActiveCharacter;
            Text = CharacterPath + " - Character Editor";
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
            SaveItem(FilePath, null);
        }
    }
}
