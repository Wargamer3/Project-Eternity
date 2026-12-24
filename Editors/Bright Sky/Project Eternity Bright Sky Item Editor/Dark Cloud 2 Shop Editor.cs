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
    /// Edits the shops of Dark Cloud 2, what they sell in each chapter, and the prices of the items.
    /// </summary>
    public partial class DarkCloud2ShopEditor : BaseEditor
    {
        private const string GUIRootPath = "Bright Sky 2/Shops";
        private const string ListedName = "Shops";
        private const string TableExtension = ".cfg";
        private const int NumberWidth = 40;
        private const int PriceWidth = 60;
        private const int CurrencyWidth = 80;
        private const int NameWidth = 150;
        private const int ItemWidth = 180;

        private DarkCloud2ShopList ActiveShops;

        public DarkCloud2ShopEditor()
        {
            InitializeComponent();
        }

        public DarkCloud2ShopEditor(string FilePath, object[] Params)
            : this()
        {
            this.FilePath = FilePath;
            LoadShops();
        }

        /// <summary>
        /// One entry: the game keeps every shop in the same files.
        /// </summary>
        public override EditorInfo[] LoadEditors()
        {
            string TableFolder = "Bright Sky 2/Data/" + BrightSky2Content.MenuDataFolder;
            Directory.CreateDirectory("Content/" + TableFolder);

            EditorInfo ShopInfo = new EditorInfo(new string[] { GUIRootPath }, TableFolder, new string[] { TableExtension }, typeof(DarkCloud2ShopEditor), false);
            Dictionary<string, string> DicPathByName = new Dictionary<string, string>();
            DicPathByName.Add(ListedName, "Content/" + TableFolder);
            ShopInfo.ItemContainer = new ItemContainer(GUIRootPath + "/", "Content/" + TableFolder, DicPathByName);
            return new EditorInfo[] { ShopInfo };
        }

        private void LoadShops()
        {
            List<string> ListLoadError = new List<string>();
            ActiveShops = new DarkCloud2ShopList(ListLoadError);
            Text = "Shops - Dark Cloud 2 Shop Editor";

            // Saving tables read in part would lose the rest of them.
            tsmSave.Enabled = ListLoadError.Count == 0;
            if (ListLoadError.Count > 0)
            {
                MessageBox.Show(string.Join("\n", ListLoadError));
            }

            tcShop.TabPages.Clear();
            tcShop.TabPages.Add(CreateShopPage());
            tcShop.TabPages.Add(CreatePricePage());
        }

        private ElementPage CreateShopPage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("No.", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ShopEntry.Number), NumberWidth));
            ListColumn.Add(new ElementColumn("Name", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ShopEntry.Name), NameWidth));
            ListColumn.Add(new ElementColumn("Paid with", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ShopEntry.Currency), CurrencyWidth));

            List<ElementColumn> ListGoodColumn = new List<ElementColumn>();
            ListGoodColumn.Add(new ElementColumn("Chapters", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ShopGood.Chapters), PriceWidth));
            ListGoodColumn.Add(new ElementColumn("Item", ElementColumn.ColumnKinds.Text, string.Empty, ItemWidth));
            return new ElementPage("Shops", "What each shop sells, and during which chapters. The game always has these shops. An item without a price on the Prices tab is free.",
                new ElementList("Shops", ListColumn, false, false), new List<ElementSource> { new DarkCloud2ShopSource("Shops", ActiveShops.ListShop, true) },
                new ElementSection(new List<FieldPanel> { DarkCloud2ShopFields.CreateShopPanel() }), new List<string> { nameof(DarkCloud2ShopEntry.ListGood) },
                new ElementList("Goods of the shop", ListGoodColumn, true, false), new ElementSection(new List<FieldPanel> { DarkCloud2ShopFields.CreateGoodPanel() }));
        }

        private ElementPage CreatePricePage()
        {
            List<ElementColumn> ListColumn = new List<ElementColumn>();
            ListColumn.Add(new ElementColumn("Chapters", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ItemPrice.Chapters), PriceWidth));
            ListColumn.Add(new ElementColumn("Buy", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ItemPrice.BuyPrice), PriceWidth));
            ListColumn.Add(new ElementColumn("Sell", ElementColumn.ColumnKinds.Property, nameof(DarkCloud2ItemPrice.SellPrice), PriceWidth));
            ListColumn.Add(new ElementColumn("Item", ElementColumn.ColumnKinds.Text, string.Empty, ItemWidth));
            return new ElementPage("Prices", "What every shop asks for an item and gives for it. An item whose price changes with the story has a line for each price.",
                new ElementList("Prices", ListColumn, true, true), new List<ElementSource> { new DarkCloud2ShopSource("Prices", ActiveShops.ListPrice, false) },
                new ElementSection(new List<FieldPanel> { DarkCloud2ShopFields.CreatePricePanel() }));
        }

        private void tsmSave_Click(object sender, EventArgs e)
        {
            // Clicking the menu does not leave the field being typed in.
            Validate();
            ActiveShops.Save();
        }
    }
}
