using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The light a spell gives one item its user carries, gathered from the effects of its Spell Cast moment, such as a gemstone made to glow for good.
    // The items with one of the tags are the choices of the cast. The chosen copy sheds the light, a magical light of the cast rank that never burns out.
    public sealed class SpellItemLight
    {
        public readonly List<string> ListItemTag;
        public int BrightRadiusFeet;
        public int DimRadiusFeet;

        public SpellItemLight()
        {
            ListItemTag = new List<string>();
        }

        public bool IsRequested()
        {
            return ListItemTag.Count > 0;
        }

        public void Clear()
        {
            ListItemTag.Clear();
            BrightRadiusFeet = 0;
            DimRadiusFeet = 0;
        }

        // The paths of the carried items with one of the tags, once each, which the spell user chooses from.
        public List<string> GetCarriedItemPaths(PlayerCharacter SpellUser)
        {
            List<ItemInfo> ListCarried = new List<ItemInfo>();
            SpellUser.Inventory.CopyCarried(ListCarried);
            List<string> ListItemPath = new List<string>();
            foreach (ItemInfo CarriedStack in ListCarried)
            {
                Item CarriedItem = CarriedStack.OwnedItem;
                if (CarriedItem.AddedLight == null && !ListItemPath.Contains(CarriedItem.RelativePath) && HasTag(CarriedItem))
                {
                    ListItemPath.Add(CarriedItem.RelativePath);
                }
            }

            return ListItemPath;
        }

        // An item made in the world, such as a meal, has no tags.
        private bool HasTag(Item CarriedItem)
        {
            if (CarriedItem.ArrayTags == null)
            {
                return false;
            }

            foreach (string ItemTag in CarriedItem.ArrayTags)
            {
                foreach (string WantedTag in ListItemTag)
                {
                    if (string.Equals(ItemTag, WantedTag, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // One copy of the chosen item, apart from its stack, gets the light and is lit. Returns the copy.
        public Item LightItem(PlayerCharacter SpellUser, string ItemPath, int CastRank)
        {
            Item LitCopy = SpellUser.Inventory.TakeOwnCopy(SpellUser.Inventory.FindCarriedItem(ItemPath));
            LitCopy.AddedLight = new ItemLight(BrightRadiusFeet, DimRadiusFeet, false, 0f, string.Empty, false, CastRank);
            LitCopy.IsLit = true;
            LitCopy.RefreshCapabilityNames();
            return LitCopy;
        }
    }
}
