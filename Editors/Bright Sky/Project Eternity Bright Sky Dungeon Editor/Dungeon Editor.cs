using System;
using System.IO;
using System.Text;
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
    /// Edits one Bright Sky dungeon: the monsters of its floors, what its treasure boxes and shops hold, the Happy Clown's presents, its Atla and
    /// where boxes can stand, each on its own tab.
    /// </summary>
    public partial class DungeonEditor : BaseEditor
    {
        private const string GUIRootPathBrightSkyDungeons = "Bright Sky/Dungeons";
        private const int NumberWidth = 50;
        private const int ShortWidth = 62;
        private const int MediumWidth = 75;
        private const int MediumNameWidth = 115;
        private const int NameWidth = 180;
        private const int LongWidth = 230;

        private DungeonDefinition ActiveDungeon;
        private readonly List<DungeonDefinition> ListOtherDungeon;

        public DungeonEditor()
        {
            InitializeComponent();
            ListOtherDungeon = new List<DungeonDefinition>();
        }

        public DungeonEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            if (!File.Exists(FilePath))
            {
                ActiveDungeon = new DungeonDefinition();
                SaveItem(FilePath, FilePath);
            }

            LoadDungeon(FilePath);
        }

        public override EditorInfo[] LoadEditors()
        {
            Directory.CreateDirectory(DungeonDefinition.ContentPath);

            EditorInfo[] Info = new EditorInfo[]
            {
                new EditorInfo(new string[] { GUIRootPathBrightSkyDungeons }, "Bright Sky/Dungeons/", new string[] { DungeonDefinition.FileExtension }, typeof(DungeonEditor)),
            };

            return Info;
        }

        public void SaveItem(string ItemPath, string ItemName, bool ForceOverwrite = false)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ItemPath));
            FileStream FS = new FileStream(ItemPath, FileMode.Create, FileAccess.Write);
            BinaryWriter BW = new BinaryWriter(FS, Encoding.UTF8);

            ActiveDungeon.Save(BW);

            BW.Close();
            FS.Close();
        }

        private void LoadDungeon(string DungeonFilePath)
        {
            string DungeonPath = GetRelativePath(DungeonFilePath);

            ActiveDungeon = new DungeonDefinition(DungeonPath);
            Text = DungeonPath + " - Dungeon Editor";
            FillPages();
        }

        /// <summary>
        /// The path the game uses for the file: relative to the content folder of its kind, without the extension.
        /// </summary>
        private static string GetRelativePath(string ItemFilePath)
        {
            string RelativePath = ItemFilePath.Replace("\\", "/");

            int ContentIndex = RelativePath.IndexOf(DungeonDefinition.ContentPath, StringComparison.OrdinalIgnoreCase);
            if (ContentIndex >= 0)
            {
                RelativePath = RelativePath.Substring(ContentIndex + DungeonDefinition.ContentPath.Length);
            }

            if (RelativePath.EndsWith(DungeonDefinition.FileExtension, StringComparison.OrdinalIgnoreCase))
            {
                RelativePath = RelativePath.Substring(0, RelativePath.Length - DungeonDefinition.FileExtension.Length);
            }

            return RelativePath;
        }

        #region Pages

        private void FillPages()
        {
            tcDungeon.TabPages.Clear();
            FieldPage GeneralPage = new FieldPage("General", DungeonFields.CreateGeneralPanel(), ActiveDungeon);
            tcDungeon.TabPages.Add(GeneralPage);
            tcDungeon.TabPages.Add(CreateMonsterPage());
            tcDungeon.TabPages.Add(CreateBoxPage());
            tcDungeon.TabPages.Add(CreateShopPage());
            tcDungeon.TabPages.Add(CreateClownPage());
            tcDungeon.TabPages.Add(CreateAtlaPage());
            tcDungeon.TabPages.Add(CreateBoxAreaPage());
            tcDungeon.TabPages.Add(CreateScriptItemPage());
            tcDungeon.TabPages.Add(CreateEventModelPage());
            tcDungeon.TabPages.Add(CreateTrapCirclePage());
            PropertyPage.AddOtherPage(tcDungeon, ActiveDungeon, GeneralPage.GetPropertyNames());
        }

        private ElementPage CreateMonsterPage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Floors", ActiveDungeon.ListFloorMonsterSet));
            ListSource.Add(CreateSource("Back floors", ActiveDungeon.ListBackFloorMonsterSet));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Floor", ElementColumn.ColumnKinds.Property, nameof(DungeonMonsterSet.Floor), NumberWidth));
            ListColumn.Add(new ElementColumn("Placed", ElementColumn.ColumnKinds.Property, nameof(DungeonMonsterSet.MonsterCount), NumberWidth));
            ListColumn.Add(new ElementColumn("Monsters", ElementColumn.ColumnKinds.Elements, nameof(DungeonMonsterSet.ListMonster), LongWidth));

            List<ElementColumn> ListMonsterColumn = new List<ElementColumn>();
            ListMonsterColumn.Add(new ElementColumn("Monster", ElementColumn.ColumnKinds.Property, nameof(DungeonMonsterChoice.Path), NameWidth));
            return CreatePage("Monsters", nameof(ActiveDungeon.ListFloorMonsterSet), new ElementList("Floors", ListColumn, false, false), ListSource,
                CreateSection(DungeonFields.CreateMonsterSetPanel()),
                new List<string> { nameof(DungeonMonsterSet.ListMonster) },
                new ElementList("Monsters of the floor", ListMonsterColumn, true, false),
                CreateSection(DungeonFields.CreateMonsterPanel()));
        }

        private ElementPage CreateBoxPage()
        {
            List<FirstSmallBoxes> ListFirstSmallBoxes = new List<FirstSmallBoxes>();
            ListFirstSmallBoxes.Add(new FirstSmallBoxes(ActiveDungeon));

            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Floors", ActiveDungeon.ListBoxItemSet));
            ListSource.Add(CreateSource("Back floors", ActiveDungeon.ListBackFloorBoxItemSet));
            ListSource.Add(new DungeonElementSource(ActiveDungeon, "First small boxes", ListFirstSmallBoxes, true));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Floors", ElementColumn.ColumnKinds.Text, string.Empty, NameWidth));

            // The first small boxes have nothing to edit but their items.
            ElementSection ListSection = new ElementSection(new List<FieldPanel> { DungeonFields.CreateBoxItemSetPanel(), new FieldPanel(typeof(FirstSmallBoxes)) });
            return CreatePage("Treasure boxes", nameof(ActiveDungeon.ListBoxItemSet), new ElementList("Lists", ListColumn, false, false), ListSource,
                ListSection,
                new List<string> { nameof(DungeonBoxItemSet.ListItem) },
                new ElementList("Items of the list", CreateItemColumns(), true, false),
                CreateSection(DungeonFields.CreateBoxItemPanel()));
        }

        private ElementPage CreateShopPage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Shops", ActiveDungeon.ListShop));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Number", ElementColumn.ColumnKinds.Property, nameof(DungeonShop.Number), ShortWidth));
            ListColumn.Add(new ElementColumn("Goods", ElementColumn.ColumnKinds.Count, nameof(DungeonShop.ListGoods), ShortWidth));
            return CreatePage("Shops", nameof(ActiveDungeon.ListShop), new ElementList("Shops", ListColumn, true, false), ListSource,
                CreateSection(DungeonFields.CreateShopPanel()),
                new List<string> { nameof(DungeonShop.ListGoods) },
                new ElementList("Goods of the shop", CreateItemColumns(), true, false),
                CreateSection(DungeonFields.CreateBoxItemPanel()));
        }

        private ElementPage CreateClownPage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Lists", ActiveDungeon.ListClownItemSet));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Floors", ElementColumn.ColumnKinds.Text, string.Empty, LongWidth));

            List<ElementColumn> ListNumberColumn = new List<ElementColumn>();
            ListNumberColumn.Add(new ElementColumn("Item", ElementColumn.ColumnKinds.Text, string.Empty, LongWidth));
            return CreatePage("Happy Clown", nameof(ActiveDungeon.ListClownItemSet), new ElementList("Lists", ListColumn, false, false), ListSource,
                CreateSection(DungeonFields.CreateClownItemSetPanel()),
                new List<string> { nameof(DungeonClownItemSet.ListBigItemNumber), nameof(DungeonClownItemSet.ListSmallItemNumber) },
                new ElementList("Presents of the list", ListNumberColumn, true, false),
                CreateSection(DungeonFields.CreateClownItemPanel()));
        }

        /// <summary>
        /// The floors and the event script name an Atla by its line in the table.
        /// </summary>
        private ElementPage CreateAtlaPage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Atla", ActiveDungeon.ListAtla));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Line", ElementColumn.ColumnKinds.Index, string.Empty, NumberWidth));
            ListColumn.Add(new ElementColumn("Id", ElementColumn.ColumnKinds.Property, nameof(DungeonAtla.Id), NumberWidth));
            ListColumn.Add(new ElementColumn("Floor", ElementColumn.ColumnKinds.Property, nameof(DungeonAtla.Floor), NumberWidth));
            ListColumn.Add(new ElementColumn("Count", ElementColumn.ColumnKinds.Property, nameof(DungeonAtla.Count), NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(DungeonAtla.Name), LongWidth));
            return CreatePage("Atla", nameof(ActiveDungeon.ListAtla), new ElementList("Atla", ListColumn, true, true), ListSource,
                CreateSection(DungeonFields.CreateAtlaPanel()));
        }

        private ElementPage CreateBoxAreaPage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Box areas", ActiveDungeon.ListBoxArea));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Part", ElementColumn.ColumnKinds.Property, nameof(DungeonBoxArea.PartNumber), ShortWidth));
            ListColumn.Add(new ElementColumn("Direction", ElementColumn.ColumnKinds.Property, nameof(DungeonBoxArea.Direction), ShortWidth));
            ListColumn.Add(new ElementColumn("Rectangles", ElementColumn.ColumnKinds.Count, nameof(DungeonBoxArea.ListRect), MediumWidth));

            List<ElementColumn> ListRectColumn = new List<ElementColumn>();
            ListRectColumn.Add(new ElementColumn("Rectangle", ElementColumn.ColumnKinds.Text, string.Empty, LongWidth));
            return CreatePage("Box areas", nameof(ActiveDungeon.ListBoxArea), new ElementList("Areas", ListColumn, true, false), ListSource,
                CreateSection(DungeonFields.CreateBoxAreaPanel()),
                new List<string> { nameof(DungeonBoxArea.ListRect) },
                new ElementList("Rectangles of the area", ListRectColumn, true, false),
                CreateSection(DungeonFields.CreateBoxRectPanel()));
        }

        private ElementPage CreateScriptItemPage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Script items", ActiveDungeon.ListScriptItem));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Number", ElementColumn.ColumnKinds.Property, nameof(DungeonScriptItem.Number), ShortWidth));
            ListColumn.Add(new ElementColumn("Kind", ElementColumn.ColumnKinds.Property,
                nameof(DungeonScriptItem.Item) + "." + nameof(DungeonBoxItem.Kind), MediumWidth));
            ListColumn.Add(new ElementColumn("Refused %", ElementColumn.ColumnKinds.Property,
                nameof(DungeonScriptItem.Item) + "." + nameof(DungeonBoxItem.RefusalRate), MediumWidth));
            ListColumn.Add(new ElementColumn("Item", ElementColumn.ColumnKinds.Property,
                nameof(DungeonScriptItem.Item) + "." + nameof(DungeonBoxItem.Path), NameWidth));
            return CreatePage("Script items", nameof(ActiveDungeon.ListScriptItem), new ElementList("Script items", ListColumn, true, true), ListSource,
                CreateSection(DungeonFields.CreateScriptItemPanel()));
        }

        private ElementPage CreateEventModelPage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Event models", ActiveDungeon.ListEventModel));

            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Model", ElementColumn.ColumnKinds.Property, nameof(DungeonEventModel.ModelName), MediumNameWidth));
            ListColumn.Add(new ElementColumn("Settings", ElementColumn.ColumnKinds.Property, nameof(DungeonEventModel.ConfigName), MediumNameWidth));
            ListColumn.Add(new ElementColumn("Motions", ElementColumn.ColumnKinds.Count, nameof(DungeonEventModel.ListMotion), ShortWidth));
            ListColumn.Add(new ElementColumn("Pack", ElementColumn.ColumnKinds.Property, nameof(DungeonEventModel.PackPath), LongWidth));
            List<ElementColumn> ListMotionColumn = new List<ElementColumn>();
            ListMotionColumn.Add(new ElementColumn("Element", ElementColumn.ColumnKinds.Text, string.Empty, NameWidth));
            return CreatePage("Event models", nameof(ActiveDungeon.ListEventModel), new ElementList("Event models", ListColumn, true, true), ListSource,
                CreateSection(DungeonFields.CreateEventModelPanel()),
                new List<string> { nameof(DungeonEventModel.ListMotion), nameof(DungeonEventModel.ListTextureGroup), nameof(DungeonEventModel.ListMotionSound) },
                new ElementList("Motions of the model", ListMotionColumn, true, false),
                MotionFields.CreateMotionSection("Motion"));
        }

        private ElementPage CreateTrapCirclePage()
        {
            List<ElementSource> ListSource = new List<ElementSource>();
            ListSource.Add(CreateSource("Groups", ActiveDungeon.ListTrapCircleTextureGroup));
            return CreatePage("Trap circles", nameof(ActiveDungeon.ListTrapCircleTextureGroup), TextureGroupColumns.CreateGroupList(), ListSource,
                MotionFields.CreateTextureGroupSection(),
                new List<string> { nameof(MonsterTextureGroup.ListFrame) },
                TextureGroupColumns.CreateFrameList(),
                new ElementSection(new List<FieldPanel>()));
        }

        /// <summary>
        /// A page described as the property that holds its first list, whose elements hold no list.
        /// </summary>
        private ElementPage CreatePage(string Title, string PropertyName, ElementList MainList, List<ElementSource> ListSource, ElementSection MainSection)
        {
            return CreatePage(Title, PropertyName, MainList, ListSource, MainSection, new List<string>(), null, null);
        }

        private ElementPage CreatePage(string Title, string PropertyName, ElementList MainList, List<ElementSource> ListSource, ElementSection MainSection,
            List<string> ListChildProperty, ElementList ChildList, ElementSection ChildSection)
        {
            string Description = TypeDescriptor.GetProperties(ActiveDungeon)[PropertyName].Description;
            ElementPage NewPage = new ElementPage(Title, Description, MainList, ListSource, MainSection, ListChildProperty, ChildList, ChildSection);
            NewPage.ElementChanged += ElementPage_ElementChanged;
            return NewPage;
        }

        private static ElementSection CreateSection(FieldPanel pnlFields)
        {
            return new ElementSection(new List<FieldPanel> { pnlFields });
        }

        private ElementSource CreateSource(string GroupName, IList ListElement)
        {
            return new DungeonElementSource(ActiveDungeon, GroupName, ListElement, false);
        }

        private static List<ElementColumn> CreateItemColumns()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Kind", ElementColumn.ColumnKinds.Property, nameof(DungeonBoxItem.Kind), MediumWidth));
            ListColumn.Add(new ElementColumn("Refused %", ElementColumn.ColumnKinds.Property, nameof(DungeonBoxItem.RefusalRate), MediumWidth));
            ListColumn.Add(new ElementColumn("Item", ElementColumn.ColumnKinds.Property, nameof(DungeonBoxItem.Path), NameWidth));
            return ListColumn;
        }

        #endregion

        /// <summary>
        /// Gives a box item the model the game's files name for its new path, which any dungeon's lists hold; a weapon has none.
        /// </summary>
        private void UpdateModelPath(DungeonBoxItem ChangedItem)
        {
            if (ChangedItem.Kind == DungeonBoxItem.BoxItemKinds.Weapon)
            {
                ChangedItem.ModelPath = string.Empty;
                return;
            }

            if (ListOtherDungeon.Count == 0)
            {
                foreach (string DungeonPath in DungeonBoxItemPathConverter.GetListPath(DungeonDefinition.ContentPath, DungeonDefinition.FileExtension))
                {
                    ListOtherDungeon.Add(new DungeonDefinition(DungeonPath));
                }
            }

            foreach (DungeonDefinition ActiveOtherDungeon in ListOtherDungeon)
            {
                DungeonBoxItem KnownItem = ActiveOtherDungeon.GetItemOfPath(ChangedItem.Kind, ChangedItem.Path);
                if (KnownItem != null)
                {
                    ChangedItem.ModelPath = KnownItem.ModelPath;
                    return;
                }
            }

            ChangedItem.ModelPath = string.Empty;
        }

        /// <summary>
        /// A page can show what was edited on another: the presents show the script items' names.
        /// </summary>
        private void tcDungeon_Selected(object sender, TabControlEventArgs e)
        {
            ElementPage OpenedPage = e.TabPage as ElementPage;
            if (OpenedPage != null)
            {
                OpenedPage.RefreshElements();
            }
        }

        private void ElementPage_ElementChanged(object sender, ElementChangedEventArgs e)
        {
            DungeonBoxItem ChangedItem = DungeonElementSource.GetBoxItem(e.ChangedElement);
            if (ChangedItem != null && (e.PropertyName == nameof(DungeonBoxItem.Path) || e.PropertyName == nameof(DungeonBoxItem.Kind)))
            {
                UpdateModelPath(ChangedItem);
            }
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            SaveItem(FilePath, null);
        }
    }
}
