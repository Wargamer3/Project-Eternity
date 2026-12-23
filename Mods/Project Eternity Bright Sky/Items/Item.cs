using System;
using System.IO;
using System.Text;
using System.ComponentModel;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An item the player carries in the dungeon: food, drinks, things to throw, powders, keys and goods.
    /// Its values follow a row of the game's item list (ITEM_DATA): how menus sort it, what using it does, how much it gives,
    /// and how it sits in a quick-use slot. SpecialEffect names the items whose use the game handles one by one.
    /// </summary>
    public class Item
    {
        /// <summary>
        /// The groups the menus sort items by (ItemSortKey).
        /// </summary>
        public enum ItemCategories { None, Food, Throw, Powder, Quest, KeyItem, Goods, Fish, Rotten }

        /// <summary>
        /// What using the item does (ITEM_DATA's use flags). The five elements only matter for gems and Holy Water thrown at monsters.
        /// </summary>
        [Flags]
        public enum ItemUses
        {
            None = 0,
            Fire = 0x1,
            Ice = 0x2,
            Thunder = 0x4,
            Wind = 0x8,
            Holy = 0x10,
            PermanentBoost = 0x20,
            HealHP = 0x40,
            Drink = 0x80,
            Freeze = 0x100,
            Poison = 0x200,
            Curse = 0x400,
            Goo = 0x800,
            Stamina = 0x1000,
            CureFreeze = 0x4000,
            CurePoison = 0x8000,
            CureCurse = 0x10000,
            CureGoo = 0x20000,
        }

        /// <summary>
        /// What kind of item it is (ITEM_DATA's kind flags). Restores means it heals or quenches by its amount;
        /// RandomAmount adds up to SecondAmount - 1 to it. A Kept item cannot be thrown away.
        /// </summary>
        [Flags]
        public enum ItemKinds
        {
            None = 0,
            HasEffect = 0x1,
            Thrown = 0x2,
            Restores = 0x4,
            Marked = 0x8,
            Kept = 0x10,
            RandomAmount = 0x20,
        }

        /// <summary>
        /// How the item sits in a quick-use slot: copies stack up to 9, it sits alone, or it never goes in one.
        /// </summary>
        public enum QuickSlotRules { Stacks, Alone, Never }

        /// <summary>
        /// What using the item from a quick-use slot does (CActiveItemPack::CheckStatusType): it is drunk, eaten or thrown,
        /// it is the feather that speeds the player while held, or nothing happens.
        /// </summary>
        public enum QuickUses { None, Drink, Eat, Throw, Feather }

        /// <summary>
        /// Items the game handles one by one rather than through their flags.
        /// HealWithThirst heals Amount and costs 20 water. Revive brings a fallen character back with half HP, even from a quick slot.
        /// RepairWeapon fully repairs the weapon it is used on, and AutoRepairWeapon does it from a quick slot when the weapon breaks.
        /// PowerUpWeapon raises the weapon a level and empties its sockets. Escape lets the player leave the dungeon, StandIn changes
        /// a fallen character. AddPackSlots, AddMaximumHP and AddMaximumWater raise those by Amount. The four amulets each ward off one ailment from a
        /// quick slot (the game checks items 132 to 135 by number in BtCheckDamageProc).
        /// FavouriteFood raises the defense of the one character whose favourite food it is. SpeedBoost is the feather.
        /// </summary>
        public enum SpecialEffects
        {
            None,
            HealWithThirst,
            Revive,
            RepairWeapon,
            AutoRepairWeapon,
            PowerUpWeapon,
            Escape,
            StandIn,
            AddPackSlots,
            AddMaximumHP,
            AddMaximumWater,
            FreezeAmulet,
            CurseAmulet,
            GooAmulet,
            PoisonAmulet,
            FavouriteFood,
            SpeedBoost,
        }

        /// <summary>
        /// What a thrown item does where it lands (CMainItemModel::Step). A Blow hurts the first monster within 8 units for ThrowDamage over 5 ticks,
        /// with the ailment of its Freeze, Poison or Goo use. A Blast is the bomb's explosion: ThrowDamage to monsters and to Toan within 20 units.
        /// A Burst is the gem effect: every ThrowWait + 1 ticks for ThrowTicks - 1 ticks (or as long as it shows when ThrowTicks is NoThrowTicks)
        /// it hurts monsters within 10 units for ThrowDamage with the element of its use, only Undead ones when HurtsOnlyUndead. It shows the
        /// ThrowMotion of ThrowModelPath once. The damage of a Blast or a Burst is multiplied by the dungeon's number, counted from 1.
        /// </summary>
        public enum ThrowEffects { None, Blow, Blast, Burst }

        /// <summary>
        /// What time does to a copy in the pack (CMenuItemStep::CheckItemVolume). One that Melts loses 1 of its volume a second and keeps those
        /// next to it fresh; one that Rots loses 1 a second too, unless something melts next to it. At 0 the copy becomes AgedItemPath.
        /// </summary>
        public enum AgingRules { Lasts, Melts, Rots }

        public const string ContentPath = "Content/Bright Sky/Items/";
        public const string FileExtension = ".bsi";
        public const int NoThrowMotion = -1;
        public const int NoThrowTicks = -1;

        public readonly string RelativePath;

        private string _Name;
        private string _Description;
        private ItemCategories _Category;
        private ItemUses _Uses;
        private ItemKinds _Kinds;
        private int _Amount;
        private int _SecondAmount;
        private QuickSlotRules _QuickSlotRule;
        private QuickUses _QuickUse;
        private SpecialEffects _SpecialEffect;
        private int _IconIndex;
        private ThrowEffects _ThrowEffect;
        private int _ThrowDamage;
        private int _ThrowTicks;
        private int _ThrowWait;
        private bool _HurtsOnlyUndead;
        private string _ThrowModelPath;
        private int _ThrowMotionIndex;
        private MonsterMotion _ThrowMotion;
        private int _BuyPrice;
        private int _SellPrice;
        private AgingRules _AgingRule;
        private string _AgedItemPath;

        public Item()
        {
            RelativePath = string.Empty;
            _Name = string.Empty;
            _Description = string.Empty;
            _IconIndex = -1;
            _ThrowModelPath = string.Empty;
            _ThrowMotionIndex = NoThrowMotion;
            _ThrowMotion = new MonsterMotion();
            _BuyPrice = 0;
            _SellPrice = 0;
            _AgingRule = AgingRules.Lasts;
            _AgedItemPath = string.Empty;
        }

        /// <summary>
        /// ItemPath is relative to Content/Bright Sky/Items, without the extension.
        /// </summary>
        public Item(string ItemPath)
        {
            RelativePath = ItemPath;

            FileStream FS = new FileStream(ContentPath + ItemPath + FileExtension, FileMode.Open, FileAccess.Read);
            BinaryReader BR = new BinaryReader(FS, Encoding.UTF8);

            Load(BR);

            BR.Close();
            FS.Close();
        }

        public Item(BinaryReader BR)
        {
            RelativePath = string.Empty;
            Load(BR);
        }

        private void Load(BinaryReader BR)
        {
            _Name = BR.ReadString();
            _Description = BR.ReadString();
            _Category = (ItemCategories)BR.ReadByte();
            _Uses = (ItemUses)BR.ReadInt32();
            _Kinds = (ItemKinds)BR.ReadInt32();
            _Amount = BR.ReadInt32();
            _SecondAmount = BR.ReadInt32();
            _QuickSlotRule = (QuickSlotRules)BR.ReadByte();
            _QuickUse = (QuickUses)BR.ReadByte();
            _SpecialEffect = (SpecialEffects)BR.ReadByte();
            _IconIndex = BR.ReadInt32();
            _ThrowEffect = (ThrowEffects)BR.ReadByte();
            _ThrowDamage = BR.ReadInt32();
            _ThrowTicks = BR.ReadInt32();
            _ThrowWait = BR.ReadInt32();
            _HurtsOnlyUndead = BR.ReadBoolean();
            _ThrowModelPath = BR.ReadString();
            _ThrowMotionIndex = BR.ReadInt32();
            _ThrowMotion = new MonsterMotion(BR);
            _BuyPrice = BR.ReadInt32();
            _SellPrice = BR.ReadInt32();
            _AgingRule = (AgingRules)BR.ReadByte();
            _AgedItemPath = BR.ReadString();
        }

        public void Save(BinaryWriter BW)
        {
            BW.Write(_Name);
            BW.Write(_Description);
            BW.Write((byte)_Category);
            BW.Write((int)_Uses);
            BW.Write((int)_Kinds);
            BW.Write(_Amount);
            BW.Write(_SecondAmount);
            BW.Write((byte)_QuickSlotRule);
            BW.Write((byte)_QuickUse);
            BW.Write((byte)_SpecialEffect);
            BW.Write(_IconIndex);
            BW.Write((byte)_ThrowEffect);
            BW.Write(_ThrowDamage);
            BW.Write(_ThrowTicks);
            BW.Write(_ThrowWait);
            BW.Write(_HurtsOnlyUndead);
            BW.Write(_ThrowModelPath);
            BW.Write(_ThrowMotionIndex);
            _ThrowMotion.Save(BW);
            BW.Write(_BuyPrice);
            BW.Write(_SellPrice);
            BW.Write((byte)_AgingRule);
            BW.Write(_AgedItemPath);
        }

        /// <summary>
        /// Whether both describe one item of the content. A shop or a save may read an item's file again, so two descriptions of it can go around.
        /// </summary>
        public bool IsSameItem(Item Other)
        {
            if (Other == null)
            {
                return false;
            }

            return Other == this || (RelativePath.Length > 0 && RelativePath == Other.RelativePath);
        }

        public bool HasUse(ItemUses Use)
        {
            return (_Uses & Use) == Use;
        }

        public bool HasKind(ItemKinds Kind)
        {
            return (_Kinds & Kind) == Kind;
        }

        public bool IsAmulet()
        {
            return _SpecialEffect == SpecialEffects.FreezeAmulet || _SpecialEffect == SpecialEffects.CurseAmulet || _SpecialEffect == SpecialEffects.GooAmulet
                || _SpecialEffect == SpecialEffects.PoisonAmulet;
        }

        #region Properties

        [Category("General"),
        Description("Name shown in the menus."),
        DefaultValue("")]
        public string Name
        {
            get
            {
                return _Name;
            }
            set
            {
                _Name = value;
            }
        }

        [Category("General"),
        Description("Text shown under the name in the menus. A character's name between braces, {Toan}, shows the name the player gave it."),
        DefaultValue("")]
        public string Description
        {
            get
            {
                return _Description;
            }
            set
            {
                _Description = value;
            }
        }

        [Category("General"),
        Description("Group the menus sort the item by."),
        DefaultValue(ItemCategories.None)]
        public ItemCategories Category
        {
            get
            {
                return _Category;
            }
            set
            {
                _Category = value;
            }
        }

        [Category("General"),
        Description("Cell of the item icon sheet (32 by 32 cells, 8 per row), or -1 for none."),
        DefaultValue(-1)]
        public int IconIndex
        {
            get
            {
                return _IconIndex;
            }
            set
            {
                _IconIndex = value;
            }
        }

        [Category("Shop"),
        Description("What a shop asks for it (PriceList's buy_price), in gilda; 0 for nothing."),
        DefaultValue(0)]
        public int BuyPrice
        {
            get
            {
                return _BuyPrice;
            }
            set
            {
                _BuyPrice = value;
            }
        }

        [Category("Shop"),
        Description("What a shop pays for it (PriceList's sell_price), in gilda; a weapon sells for its attachments' prices."),
        DefaultValue(0)]
        public int SellPrice
        {
            get
            {
                return _SellPrice;
            }
            set
            {
                _SellPrice = value;
            }
        }

        [Category("Use"),
        Description("What using the item does."),
        DefaultValue(ItemUses.None)]
        public ItemUses Uses
        {
            get
            {
                return _Uses;
            }
            set
            {
                _Uses = value;
            }
        }

        [Category("Use"),
        Description("What kind of item it is: whether it has an effect, is thrown, restores by its amount, has a random amount or cannot be thrown away."),
        DefaultValue(ItemKinds.None)]
        public ItemKinds Kinds
        {
            get
            {
                return _Kinds;
            }
            set
            {
                _Kinds = value;
            }
        }

        [Category("Use"),
        Description("First amount of the effect: HP healed, water restored, slots or maximum added."),
        DefaultValue(0)]
        public int Amount
        {
            get
            {
                return _Amount;
            }
            set
            {
                _Amount = value;
            }
        }

        [Category("Use"),
        Description("Second amount of the effect, or the random range added to the first."),
        DefaultValue(0)]
        public int SecondAmount
        {
            get
            {
                return _SecondAmount;
            }
            set
            {
                _SecondAmount = value;
            }
        }

        [Category("Use"),
        Description("Effect the game handles for this item alone."),
        DefaultValue(SpecialEffects.None)]
        public SpecialEffects SpecialEffect
        {
            get
            {
                return _SpecialEffect;
            }
            set
            {
                _SpecialEffect = value;
            }
        }

        [Category("Quick slot"),
        Description("Whether copies stack in a quick-use slot, sit alone, or never go in one."),
        DefaultValue(QuickSlotRules.Stacks)]
        public QuickSlotRules QuickSlotRule
        {
            get
            {
                return _QuickSlotRule;
            }
            set
            {
                _QuickSlotRule = value;
            }
        }

        [Category("Quick slot"),
        Description("What using the item from a quick-use slot does."),
        DefaultValue(QuickUses.None)]
        public QuickUses QuickUse
        {
            get
            {
                return _QuickUse;
            }
            set
            {
                _QuickUse = value;
            }
        }

        [Category("Throw"),
        Description("What the item does where it lands when thrown."),
        DefaultValue(ThrowEffects.None)]
        public ThrowEffects ThrowEffect
        {
            get
            {
                return _ThrowEffect;
            }
            set
            {
                _ThrowEffect = value;
            }
        }

        [Category("Throw"),
        Description("Damage of the hit, the explosion or each hit of the burst in the first dungeon, before the monster's defense. An explosion or a burst is multiplied by the dungeon's number."),
        DefaultValue(0)]
        public int ThrowDamage
        {
            get
            {
                return _ThrowDamage;
            }
            set
            {
                _ThrowDamage = value;
            }
        }

        [Category("Throw"),
        Description("Life of a burst: it hurts until this many ticks have passed. -1 hurts as long as the burst shows."),
        DefaultValue(0)]
        public int ThrowTicks
        {
            get
            {
                return _ThrowTicks;
            }
            set
            {
                _ThrowTicks = value;
            }
        }

        [Category("Throw"),
        Description("Ticks a burst waits after each hit."),
        DefaultValue(0)]
        public int ThrowWait
        {
            get
            {
                return _ThrowWait;
            }
            set
            {
                _ThrowWait = value;
            }
        }

        [Category("Throw"),
        Description("Whether a burst only hurts Undead monsters."),
        DefaultValue(false)]
        public bool HurtsOnlyUndead
        {
            get
            {
                return _HurtsOnlyUndead;
            }
            set
            {
                _HurtsOnlyUndead = value;
            }
        }

        [Category("Throw"),
        Description("Effect model a burst shows, such as dun/effect/maseki_ex for dun/effect/maseki_ex.chr. Empty for none."),
        DefaultValue("")]
        public string ThrowModelPath
        {
            get
            {
                return _ThrowModelPath;
            }
            set
            {
                _ThrowModelPath = value;
            }
        }

        [Category("Throw"),
        Description("Motion of the effect model the burst plays once; the burst ends with it. -1 for none."),
        DefaultValue(NoThrowMotion)]
        public int ThrowMotionIndex
        {
            get
            {
                return _ThrowMotionIndex;
            }
            set
            {
                _ThrowMotionIndex = value;
            }
        }

        [Category("Throw"),
        Description("Key frames of that motion and the frames it advances each tick (KEY in the effect's cfg).")]
        public MonsterMotion ThrowMotion
        {
            get
            {
                return _ThrowMotion;
            }
            set
            {
                _ThrowMotion = value;
            }
        }

        [Category("Aging"),
        Description("What time does to a copy in the pack: nothing, melt and keep those next to it fresh, or rot. Its amount is the seconds it takes."),
        DefaultValue(AgingRules.Lasts)]
        public AgingRules AgingRule
        {
            get
            {
                return _AgingRule;
            }
            set
            {
                _AgingRule = value;
            }
        }

        [Category("Aging"),
        Description("Item a melted or rotten copy becomes, as a path in Content/Bright Sky/Items. Empty when nothing is left of it."),
        DefaultValue("")]
        public string AgedItemPath
        {
            get
            {
                return _AgedItemPath;
            }
            set
            {
                _AgedItemPath = value;
            }
        }

        #endregion
    }
}
