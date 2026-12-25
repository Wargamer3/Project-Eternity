namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One item of the game's tables: its COM line (CDataCommon: type, stack_num, max_num, icon, message, attribute), its English name and,
    /// for the items that are used, its ITEM line of itemdat.cfg (CDataItem: use_flags, action_flags, target_flags, value[3]).
    /// </summary>
    public class DarkCloud2ItemInfo
    {
        /// <summary>
        /// ConvertUsedItemType: what a COM type is once in the bag.
        /// </summary>
        public enum UsedTypes { None, Weapon, Costume, RidepodPart, Attachment, Item, GiftBox, Fish, Boiled }

        /// <summary>
        /// ITEM_DATA types the used types are told apart by.
        /// </summary>
        public const int TypeMaxWeapon = 1;
        public const int TypeMaxGun = 2;
        public const int TypeMonicaWeapon = 3;
        public const int TypeMonicaArmband = 4;
        public const int TypeMaxClothes = 5;
        public const int TypeMaxHat = 6;
        public const int TypeMonicaBoots = 10;
        public const int TypeRidepodCore = 11;
        public const int TypeRidepodArm = 13;
        public const int TypeRidepodLeg = 14;
        public const int TypeRidepodEnergyPack = 15;
        public const int TypeCrystal = 16;
        public const int TypeSpectrum = 17;
        public const int TypeBadgeBox = 21;
        public const int TypeDungeonKey = 26;
        public const int TypeKeyItem = 27;
        public const int TypeAquarium = 29;
        public const int TypeCoin = 19;
        public const int TypeGeoramaMaterial = 20;
        public const int TypeGiftBox = 28;
        public const int TypeFish = 30;
        public const int TypeLure = 32;
        public const int TypeMonsterDrop = 34;
        public const int TypeBoiled = 35;

        /// <summary>
        /// ITEM_ATTRIBUTE_TRUSH: the item can be thrown away; ITEM_ATTRIBUTE_SPECTOL_TRANS: it can be Spectrumized; ITEM_ATTRIBUTE_GEORAMA_MATERIA: listed among the materials of a dungeon's floor;
        /// ITEM_ATTRIBUTE_UNIQUE: an item held no more than max_num times, picked up or not.
        /// </summary>
        public const int AttributeTrush = 0x1;
        public const int AttributeSpectrumize = 0x2;
        public const int AttributeBait = 0x4;
        public const int AttributeMaterial = 0x10;
        public const int AttributeUnique = 0x40;

        /// <summary>
        /// ITEM_ACTION bits: used on its target, thrown, drunk as water, eaten.
        /// </summary>
        public const int ActionUse = 0x1;
        public const int ActionThrow = 0x2;
        public const int ActionThrowOther = 0x4;
        public const int ActionDrinkWater = 0x8;
        public const int ActionEat = 0x10;

        /// <summary>
        /// ITEM_TARGET bits: Max, Monica, the ridepod, an owned weapon, monsters.
        /// </summary>
        public const int TargetMax = 0x2;
        public const int TargetMonica = 0x4;
        public const int TargetRidepod = 0x8;
        public const int TargetMonster = 0x10;
        public const int TargetWeapon = 0x20;
        public const int TargetEnemy = 0x40;

        /// <summary>
        /// ITEM_USE_FLAG bits the mod reads: restores health, repairs, fills the ABS, and the cure-all that _DATAITEM spreads into the cures.
        /// </summary>
        public const int UseRestoreHP = 0x100;
        public const int UseRepair = 0x400;
        public const int UseFillAbs = 0x1000;
        public const int UseAddPower = 0x400000;
        public const int UseCureAll = 0x800000;
        public const int UseCures = 0x8000 | 0x20000 | 0x80000 | 0x200000 | 0x4000000 | 0x10000000;

        public int ItemNumber;
        public int Type;
        public int ListNumber;

        /// <summary>
        /// active_set: the item can go into an active slot.
        /// </summary>
        public int ActiveSet;
        public int StackCount;
        public int Maximum;
        public int IconTexture;
        public int IconNumber;
        public int MessageNumber;
        public string FileName;
        public int Attribute;
        public string Name;

        public bool HasUse;
        public int UseFlags;
        public int ActionFlags;
        public int TargetFlags;
        public readonly int[] ArrayValue;

        public DarkCloud2ItemInfo()
        {
            ItemNumber = 0;
            Type = 0;
            ListNumber = 0;
            ActiveSet = 0;
            StackCount = 1;
            Maximum = 0;
            IconTexture = 0;
            IconNumber = -1;
            MessageNumber = 0;
            FileName = string.Empty;
            Attribute = 0;
            Name = string.Empty;
            HasUse = false;
            UseFlags = 0;
            ActionFlags = 0;
            TargetFlags = 0;
            ArrayValue = new int[3];
        }

        /// <summary>
        /// ConvertUsedItemType.
        /// </summary>
        public UsedTypes UsedType
        {
            get
            {
                UsedTypes Result = UsedTypes.None;
                if (Type > 0 && Type < TypeMaxClothes)
                {
                    Result = UsedTypes.Weapon;
                }
                else if (Type >= TypeMaxClothes && Type < TypeRidepodCore)
                {
                    Result = UsedTypes.Costume;
                }
                else if (Type > TypeRidepodCore && Type <= TypeRidepodEnergyPack)
                {
                    Result = UsedTypes.RidepodPart;
                }
                else if ((Type >= TypeCrystal && Type <= TypeCoin) || Type == TypeMonsterDrop)
                {
                    Result = UsedTypes.Attachment;
                }
                else if (Type == TypeRidepodCore || Type >= TypeGeoramaMaterial)
                {
                    Result = UsedTypes.Item;
                }

                if (Type == TypeGiftBox)
                {
                    Result = UsedTypes.GiftBox;
                }
                else if (Type == TypeFish)
                {
                    Result = UsedTypes.Fish;
                }
                else if (Type == TypeBoiled)
                {
                    Result = UsedTypes.Boiled;
                }

                return Result;
            }
        }

        /// <summary>
        /// CheckTypeEnableStack: items, and the attachments but the spectrumised ones and the Monster Drop, pile up in one cell.
        /// </summary>
        public bool IsStackable
        {
            get
            {
                UsedTypes ItemUsedType = UsedType;
                if (ItemUsedType == UsedTypes.Item)
                {
                    return true;
                }

                if (ItemUsedType == UsedTypes.Attachment)
                {
                    return ItemNumber != DarkCloud2ItemTable.ItemSpectol && ItemNumber != DarkCloud2ItemTable.ItemMonsterDrop;
                }

                return false;
            }
        }
    }
}
