using System;
using System.IO;
using System.Collections;
using System.Windows.Forms;
using System.ComponentModel;
using System.Collections.Generic;
using ProjectEternity.Core.Editor;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// Edits one Dark Cloud 2 dungeon: the titles, medals and monsters of its floors on a tab, and the items of its treasure boxes on another. A
    /// dungeon is not one file: the game keeps it in four tables.
    /// </summary>
    public partial class DarkCloud2DungeonEditor : BaseEditor
    {
        private const string GUIRootPath = "Bright Sky 2/Dungeons";
        private const string TableExtension = ".cfg";
        private const int NumberWidth = 50;
        private const int MediumWidth = 85;
        private const int NameWidth = 180;

        private GridDungeonDefinition ActiveDungeon;

        public DarkCloud2DungeonEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2DungeonEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            string DungeonName = Path.GetFileNameWithoutExtension(FilePath);
            foreach (GridDungeon ListedDungeon in GridDungeon.ArrayDungeon)
            {
                if (GetDungeonName(ListedDungeon) == DungeonName)
                {
                    LoadDungeon(ListedDungeon);
                }
            }
        }

        /// <summary>
        /// The dungeons are listed by their names, not by the files of the folder.
        /// </summary>
        public override EditorInfo[] LoadEditors()
        {
            string TableFolder = "Bright Sky 2/Data/" + BrightSky2Content.MenuDataFolder;
            Directory.CreateDirectory("Content/" + TableFolder);

            EditorInfo DungeonInfo = new EditorInfo(new string[] { GUIRootPath }, TableFolder, new string[] { TableExtension }, typeof(DarkCloud2DungeonEditor), false);
            Dictionary<string, string> DicPathByName = new Dictionary<string, string>();
            foreach (GridDungeon ListedDungeon in GridDungeon.ArrayDungeon)
            {
                string TaskPath = BrightSky2Content.GetFloorTaskPath(ListedDungeon.Number);
                if (File.Exists(TaskPath))
                {
                    DicPathByName.Add(GetDungeonName(ListedDungeon), TaskPath);
                }
            }

            DungeonInfo.ItemContainer = new ItemContainer(GUIRootPath + "/", "Content/" + TableFolder, DicPathByName);
            return new EditorInfo[] { DungeonInfo };
        }

        private static string GetDungeonName(GridDungeon NamedDungeon)
        {
            return NamedDungeon.Number + " " + NamedDungeon.Title;
        }

        private void LoadDungeon(GridDungeon ListedDungeon)
        {
            List<string> ListLoadError = new List<string>();
            ActiveDungeon = new GridDungeonDefinition(ListedDungeon.Number, ListLoadError);
            Text = GetDungeonName(ListedDungeon) + " - Dark Cloud 2 Dungeon Editor";

            // Saving a dungeon read in part would empty the rest of its tables.
            tsmSave.Enabled = ListLoadError.Count == 0;
            if (ListLoadError.Count > 0)
            {
                MessageBox.Show(string.Join("\n", ListLoadError));
            }

            tcDungeon.TabPages.Clear();
            tcDungeon.TabPages.Add(CreateFloorPage());
            tcDungeon.TabPages.Add(CreateGroupPage());
        }

        private ElementPage CreateFloorPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Floor", ElementColumn.ColumnKinds.Property, nameof(GridFloorDefinition.Number), NumberWidth));
            ListColumn.Add(new ElementColumn("Title", ElementColumn.ColumnKinds.Property, nameof(GridFloorDefinition.Title), NameWidth));
            ListColumn.Add(new ElementColumn("Monsters", ElementColumn.ColumnKinds.Count, nameof(GridFloorDefinition.ListMonster), MediumWidth));

            List<ElementColumn> ListChildColumn = new List<ElementColumn>();
            ListChildColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Text, string.Empty, NameWidth));
            return new ElementPage("Floors", GetDescription(nameof(GridDungeonDefinition.ListFloor)), new ElementList("Floors", ListColumn, false, false),
                CreateSources("Floors", ActiveDungeon.ListFloor),
                new ElementSection(new List<FieldPanel> { DarkCloud2DungeonFields.CreateFloorPanel() }),
                new List<string> { nameof(GridFloorDefinition.ListMonster), nameof(GridFloorDefinition.ListPrize) },
                new ElementList("Monsters and prizes of the floor", ListChildColumn, true, false),
                new ElementSection(new List<FieldPanel> { DarkCloud2DungeonFields.CreateMonsterPanel(), DarkCloud2DungeonFields.CreatePrizePanel() }));
        }

        private ElementPage CreateGroupPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Group", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2TreasureGroup.Number), MediumWidth));
            ListColumn.Add(new ElementColumn("Items", ElementColumn.ColumnKinds.Count, nameof(DarkCloud2TreasureGroup.ListItem), MediumWidth));

            List<ElementColumn> ListItemColumn = new List<ElementColumn>();
            ListItemColumn.Add(new ElementColumn("Item", ElementColumn.ColumnKinds.Text, string.Empty, NameWidth));
            ListItemColumn.Add(new ElementColumn("Rank", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2TreasureItem.Rank), NumberWidth));
            return new ElementPage("Treasure boxes", GetDescription(nameof(GridDungeonDefinition.ListTreasureGroup)),
                new ElementList("Groups", ListColumn, false, false),
                CreateSources("Groups", ActiveDungeon.ListTreasureGroup),
                new ElementSection(new List<FieldPanel> { DarkCloud2DungeonFields.CreateGroupPanel() }),
                new List<string> { nameof(DarkCloud2TreasureGroup.ListItem) },
                new ElementList("Items of the group", ListItemColumn, true, false),
                new ElementSection(new List<FieldPanel> { DarkCloud2DungeonFields.CreateItemPanel() }));
        }

        private static string GetDescription(string PropertyName)
        {
            return TypeDescriptor.GetProperties(typeof(GridDungeonDefinition))[PropertyName].Description;
        }

        /// <summary>
        /// The page's only list, one of the dungeon's own.
        /// </summary>
        private List<ElementSource> CreateSources(string GroupName, IList ListElement)
        {
            return new List<ElementSource> { new DarkCloud2DungeonSource(ActiveDungeon, GroupName, ListElement, false) };
        }

        /// <summary>
        /// A floor shows whether its groups are still there after a change on the other tab.
        /// </summary>
        private void tcDungeon_Selected(object sender, TabControlEventArgs e)
        {
            ElementPage OpenedPage = e.TabPage as ElementPage;
            if (OpenedPage != null)
            {
                OpenedPage.RefreshElements();
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            ActiveDungeon.Save();
        }
    }
}
