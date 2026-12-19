using System;
using System.IO;
using System.Text;
using System.Windows.Forms;
using ProjectEternity.Core.Editor;
using ProjectEternity.GameScreens.LifeSimScreen;

namespace ProjectEternity.Editors.LifeSimCharacterEditor
{
    // Edits one bestiary entry: the printed numbers, strikes and abilities of a creature loaded as a character.
    public sealed class BestiaryEditor : BaseEditor
    {
        private readonly PropertyGrid EntryGrid;
        private BestiaryEntry ActiveEntry;

        public BestiaryEditor()
        {
            MenuStrip EditorMenu = new MenuStrip();
            ToolStripMenuItem SaveMenuItem = new ToolStripMenuItem("Save");
            SaveMenuItem.Click += SaveMenuItem_Click;
            EditorMenu.Items.Add(SaveMenuItem);

            EntryGrid = new PropertyGrid();
            EntryGrid.Dock = DockStyle.Fill;

            Controls.Add(EntryGrid);
            Controls.Add(EditorMenu);
            MainMenuStrip = EditorMenu;
            ClientSize = new System.Drawing.Size(480, 640);
        }

        public BestiaryEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            ActiveEntry = new BestiaryEntry();
            if (File.Exists(FilePath))
            {
                FileStream FS = new FileStream(FilePath, FileMode.Open, FileAccess.Read);
                BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);
                ActiveEntry.Read(BR);
                BR.Close();
                FS.Close();
            }
            else
            {
                string DirectoryPath = Path.GetDirectoryName(FilePath);
                if (!string.IsNullOrEmpty(DirectoryPath))
                {
                    Directory.CreateDirectory(DirectoryPath);
                }

                ActiveEntry.Name = Path.GetFileNameWithoutExtension(FilePath);
                SaveItem(FilePath);
            }

            EntryGrid.SelectedObject = ActiveEntry;
            Text = Path.GetFileName(FilePath) + " - Bestiary Editor";
        }

        public override EditorInfo[] LoadEditors()
        {
            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathLifeSimBestiary }, "Life Sim/Bestiary/", new string[] { ".pebe" }, typeof(BestiaryEditor), true, null, false),
            };

            return Info;
        }

        public void SaveItem(string ItemPath)
        {
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);
            ActiveEntry.Write(BW);
            BW.Close();
            FS.Close();
        }

        private void SaveMenuItem_Click(object sender, EventArgs e)
        {
            SaveItem(FilePath);
        }
    }
}
