using System;
using System.IO;
using System.Text;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyCharacterEditor
{
    /// <summary>
    /// Edits one Bright Sky monster: stats, damage taken and rewards.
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
            pgMonster.SelectedObject = ActiveMonster;
            Text = MonsterPath + " - Monster Editor";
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
            SaveItem(FilePath, null);
        }
    }
}
