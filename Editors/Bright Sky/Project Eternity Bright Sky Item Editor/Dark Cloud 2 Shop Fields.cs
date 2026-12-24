using ProjectEternity.Editors.BrightSkyControls;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// The fields of the Dark Cloud 2 shop editor.
    /// </summary>
    public static class DarkCloud2ShopFields
    {
        private const int ColumnWidth = 340;
        private const int LabelWidth = 90;

        public static FieldPanel CreateShopPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2ShopEntry));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbShop = pnlFields.AddGroup("Shop", LabelWidth);
            gbShop.AddField("Name", nameof(DarkCloud2ShopEntry.Name));
            return pnlFields;
        }

        public static FieldPanel CreateGoodPanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2ShopGood));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbGood = pnlFields.AddGroup("Sold by the shop", LabelWidth);
            gbGood.AddField("Item", nameof(DarkCloud2ShopGood.ItemNumber));
            gbGood.AddField("First chapter", nameof(DarkCloud2ShopGood.FirstChapter));
            gbGood.AddField("Last chapter", nameof(DarkCloud2ShopGood.LastChapter));
            return pnlFields;
        }

        public static FieldPanel CreatePricePanel()
        {
            FieldPanel pnlFields = new FieldPanel(typeof(DarkCloud2ItemPrice));
            pnlFields.StartColumn(ColumnWidth);
            FieldGroup gbPrice = pnlFields.AddGroup("Prices", LabelWidth);
            gbPrice.AddField("Item", nameof(DarkCloud2ItemPrice.ItemNumber));
            gbPrice.AddField("Buy price", nameof(DarkCloud2ItemPrice.BuyPrice));
            gbPrice.AddField("Sell price", nameof(DarkCloud2ItemPrice.SellPrice));
            gbPrice.AddField("First chapter", nameof(DarkCloud2ItemPrice.FirstChapter));
            gbPrice.AddField("Last chapter", nameof(DarkCloud2ItemPrice.LastChapter));
            return pnlFields;
        }
    }
}
