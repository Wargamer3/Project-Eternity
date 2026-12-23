using System;
using System.IO;
using System.Text;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Edits one Bright Sky item: how the menus sort it, what using it does and how it sits in a quick-use slot.
    /// </summary>
    public partial class ItemEditor : BaseEditor
    {
        private Item ActiveItem;

        public ItemEditor()
        {
            InitializeComponent();
        }

        public ItemEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveItem = new Item();
                SaveItem(FilePath, FilePath);
            }

            LoadItem(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(Item.ContentPath);

            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { EditorHelper.GUIRootPathBrightSkyItems }, "Bright Sky/Items/", new string[] { Item.FileExtension }, typeof(ItemEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ItemPath));
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveItem.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void LoadItem(string ItemFilePath)
        {
            string ItemPath = GetRelativePath(ItemFilePath);

            ActiveItem = new Item(ItemPath);
            FillPages();
            Text = ItemPath + " - Item Editor";
        }

        private void FillPages()
        {
            FieldPage GeneralPage = new FieldPage("General", ItemFields.CreateItemPanel(), ActiveItem);
            tcItem.TabPages.Clear();
            tcItem.TabPages.Add(GeneralPage);
            PropertyPage.AddOtherPage(tcItem, ActiveItem, GeneralPage.GetPropertyNames());
        }

        /// <summary>
        /// The path the game uses for the file: relative to the content folder of its kind, without the extension.
        /// </summary>
        private static string GetRelativePath(string ItemFilePath)
        {
            string RelativePath = ItemFilePath.Replace("\\", "/");

            int ContentIndex = RelativePath.IndexOf(Item.ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                RelativePath = RelativePath.Substring(ContentIndex + Item.ContentPath.Length);
            }

            if (RelativePath.EndsWith(Item.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = RelativePath.Substring(0, RelativePath.Length - Item.FileExtension.Length);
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
