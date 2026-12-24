using System;
using System.IO;
using System.Windows.Forms;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// Edits the items of Dark Cloud 2: their names, texts and limits, what using them does and what the attachments give. The game keeps them in shared tables.
    /// </summary>
    public partial class DarkCloud2ItemEditor : BaseEditor
    {
        private const string GUIRootPath = "Bright Sky 2/Items";
        private const string ListedName = "Items";
        private const string TableExtension = ".cfg";
        private const int NumberWidth = 40;
        private const int NameWidth = 180;

        private DarkCloud2ItemList ActiveItems;

        public DarkCloud2ItemEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2ItemEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            LoadItems();
        }

        /// <summary>
        /// One entry: the tables hold every item.
        /// </summary>
        public override EditorInfo[] LoadEditors()
        {
            string TableFolder = "Bright Sky 2/Data/" + BrightSky2Content.MenuDataFolder;
            Directory.CreateDirectory("Content/" + TableFolder);

            EditorInfo ItemInfo = new EditorInfo(new string[] { GUIRootPath }, TableFolder, new string[] { TableExtension }, typeof(DarkCloud2ItemEditor), false);
            Dictionary<string, string> DicPathByName = new Dictionary<string, string>();
            DicPathByName.Add(ListedName, "Content/" + TableFolder);
            ItemInfo.ItemContainer = new ItemContainer(GUIRootPath + "/", "Content/" + TableFolder, DicPathByName);
            return new EditorInfo[] { ItemInfo };
        }

        private void LoadItems()
        {
            List<string> ListLoadError = new List<string>();
            ActiveItems = new DarkCloud2ItemList(ListLoadError);
            Text = "Items - Dark Cloud 2 Item Editor";

            // Saving tables read in part would lose the rest of them.
            tsmSave.Enabled = ListLoadError.Count == 0;
            if (ListLoadError.Count > 0)
            {
                MessageBox.Show(string.Join("\n", ListLoadError));
            }

            tcItem.TabPages.Clear();
            tcItem.TabPages.Add(CreateItemPage());
        }

        private ElementPage CreateItemPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ItemEntry.Number), NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ItemEntry.Name), NameWidth));

            List<ElementSource> ListSource = new List<ElementSource>();
            for (int G = 0; G < ActiveItems.GroupCount; ++G)
            {
                ListSource.Add(new ElementSource(DarkCloud2ItemList.GetGroupName(G), ActiveItems.GetGroup(G), true));
            }

            List<FieldPanel> ListPanel = new List<FieldPanel>
            {
                DarkCloud2ItemFields.CreateItemPanel(), DarkCloud2ItemFields.CreateUsedItemPanel(), DarkCloud2ItemFields.CreateAttachmentPanel()
            };
            return new ElementPage("Items", "Every item of the game. Their prices are in the shop editor; the values of a weapon or a ridepod part in its own file.",
                new ElementList("Items", ListColumn, false, true), ListSource, new ElementSection(ListPanel));
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            ActiveItems.Save();
        }
    }
}
