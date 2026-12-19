using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One thing on a shop's board or in the player's hand there: an item copy, a weapon or an attachment, as the shop's cells hold them
    /// (MENU_ITEMDATA). Its value is the table price, a weapon's with its attachments' (CalItemMoney, WeaponCalMoney).
    /// </summary>
    public class ShopGoods
    {
        public enum GoodsKinds { Item, Weapon, Attachment }

        public readonly GoodsKinds Kind;
        public readonly OwnedItem Item;
        public readonly OwnedWeapon Weapon;
        public readonly Attachment Attachment;

        public ShopGoods(OwnedItem Item)
        {
            Kind = GoodsKinds.Item;
            this.Item = Item;
            Weapon = null;
            Attachment = null;
        }

        public ShopGoods(OwnedWeapon Weapon)
        {
            Kind = GoodsKinds.Weapon;
            Item = null;
            this.Weapon = Weapon;
            Attachment = null;
        }

        public ShopGoods(Attachment Attachment)
        {
            Kind = GoodsKinds.Attachment;
            Item = null;
            Weapon = null;
            this.Attachment = Attachment;
        }

        /// <summary>
        /// The board page it goes on (WhatIsKindofItem): items 0, weapons 1, attachments 2.
        /// </summary>
        public int Page
        {
            get
            {
                return (int)Kind;
            }
        }

        /// <summary>
        /// The object the player's boards hold: the item copy, the weapon or the attachment.
        /// </summary>
        public object Owned
        {
            get
            {
                if (Kind == GoodsKinds.Item)
                {
                    return Item;
                }

                if (Kind == GoodsKinds.Weapon)
                {
                    return Weapon;
                }

                return Attachment;
            }
        }

        public string Name
        {
            get
            {
                if (Kind == GoodsKinds.Item)
                {
                    return Item.Definition.Name;
                }

                if (Kind == GoodsKinds.Weapon)
                {
                    return Weapon.Name;
                }

                return Attachment.Name;
            }
        }

        public string Description
        {
            get
            {
                if (Kind == GoodsKinds.Item)
                {
                    return Item.Definition.Description;
                }

                if (Kind == GoodsKinds.Weapon)
                {
                    return Weapon.Definition.Description;
                }

                return Attachment.Description;
            }
        }

        /// <summary>
        /// What a shop asks for it (Sell false) or pays for it (Sell true): the table price, plus a weapon's attachments' table prices.
        /// </summary>
        public int GetPrice(bool IsSelling)
        {
            if (Kind == GoodsKinds.Item)
            {
                return GetPrice(Item.Definition.BuyPrice, Item.Definition.SellPrice, IsSelling);
            }

            if (Kind == GoodsKinds.Attachment)
            {
                return GetPrice(Attachment.BuyPrice, Attachment.SellPrice, IsSelling);
            }

            int Price = GetPrice(Weapon.Definition.BuyPrice, Weapon.Definition.SellPrice, IsSelling);
            foreach (Attachment ActiveAttachment in Weapon.ListAttachment)
            {
                Price += GetPrice(ActiveAttachment.BuyPrice, ActiveAttachment.SellPrice, IsSelling);
            }

            return Price;
        }

        private static int GetPrice(int BuyPrice, int SellPrice, bool IsSelling)
        {
            if (IsSelling)
            {
                return SellPrice;
            }

            return BuyPrice;
        }

        /// <summary>
        /// DrawIconParts: its 32 by 32 icon with the faint shadow.
        /// </summary>
        public void DrawIcon(CustomSpriteBatch g, BrightSkyInterface Interface, int X, int Y, int Alpha)
        {
            if (Kind == GoodsKinds.Item)
            {
                Interface.DrawItemIcon(g, Item.Definition, X, Y, BrightSkyInterface.IconSize, Alpha);
            }
            else if (Kind == GoodsKinds.Weapon)
            {
                Interface.DrawWeaponIcon(g, Weapon.Definition, X, Y, BrightSkyInterface.IconSize, Alpha);
            }
            else
            {
                Interface.DrawAttachmentIcon(g, Attachment, X, Y, BrightSkyInterface.IconSize, Alpha);
            }
        }
    }
}
