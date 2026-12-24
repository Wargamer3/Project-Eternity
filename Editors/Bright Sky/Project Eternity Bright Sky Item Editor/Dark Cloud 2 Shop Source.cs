using System.Collections;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// A list of the shop editor. It knows which goods and prices name an item that there is not.
    /// </summary>
    public class DarkCloud2ShopSource : ElementSource
    {
        public DarkCloud2ShopSource(string GroupName, IList ListElement, bool IsFixed)
            : base(GroupName, ListElement, IsFixed)
        {
        }

        public override bool IsMissing(object ShownObject)
        {
            DarkCloud2ShopGood CheckedGood = ShownObject as DarkCloud2ShopGood;
            if (CheckedGood != null)
            {
                return !DarkCloud2Names.HasItem(CheckedGood.ItemNumber);
            }

            DarkCloud2ItemPrice CheckedPrice = ShownObject as DarkCloud2ItemPrice;
            return CheckedPrice != null && !DarkCloud2Names.HasItem(CheckedPrice.ItemNumber);
        }

        protected override ElementSource CreateChildSource(string ChildGroupName, IList ListChild)
        {
            return new DarkCloud2ShopSource(ChildGroupName, ListChild, false);
        }
    }
}
