namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One thing Max or Monica wears: the head item hung from the skeleton (LoadPack and SetRef), or the shoes or the clothes that take the place
    /// of the meshes of the same names (LoadSkin).
    /// </summary>
    public class CostumePiece
    {
        public enum Kinds { Head, Feet, Clothes }

        public const int KindCount = 3;

        /// <summary>
        /// CHARA_EQUIP: the head, the feet and the clothes come after the two weapons.
        /// </summary>
        private const int TypeMaxClothes = DarkCloud2ItemInfo.TypeMaxClothes;
        private const int TypeMaxHead = DarkCloud2ItemInfo.TypeMaxHat;
        private const int TypeMaxFeet = 7;
        private const int TypeMonicaClothes = 8;
        private const int TypeMonicaHead = 9;

        /// <summary>
        /// GetCharaDefaultWeapon's English row, by character then kind.
        /// </summary>
        private static readonly int[][] ArrayStartingItem = { new int[] { 111, 117, 260 }, new int[] { 123, 129, 263 } };

        /// <summary>
        /// What Monica wears at the castle (SetChrEquipDirect of a new game), by kind.
        /// </summary>
        private static readonly int[] ArrayPrincessItem = { 127, 133, 266 };

        public readonly Kinds Kind;
        public readonly int CharacterNumber;
        public readonly string FilePath;

        public CostumePiece(Kinds Kind, int CharacterNumber, string FilePath)
        {
            this.Kind = Kind;
            this.CharacterNumber = CharacterNumber;
            this.FilePath = FilePath;
        }

        /// <summary>
        /// The kind an item type of the clothes (ITEM_DATA_MAX_CLOTHES to ITEM_DATA_MONICA_BOOTS) is.
        /// </summary>
        public static Kinds GetKind(int ItemType)
        {
            if (ItemType == TypeMaxClothes || ItemType == TypeMonicaClothes)
            {
                return Kinds.Clothes;
            }

            if (ItemType == TypeMaxHead || ItemType == TypeMonicaHead)
            {
                return Kinds.Head;
            }

            return Kinds.Feet;
        }

        /// <summary>
        /// ConvertUsedItemType: whether an item type is something Max or Monica wears.
        /// </summary>
        public static bool IsWorn(int ItemType)
        {
            return ItemType >= TypeMaxClothes && ItemType <= DarkCloud2ItemInfo.TypeMonicaBoots;
        }

        /// <summary>
        /// Who wears that item type.
        /// </summary>
        public static int GetOwner(int ItemType)
        {
            if (ItemType <= TypeMaxFeet)
            {
                return ActionCharacter.CharacterMax;
            }

            return ActionCharacter.CharacterMonica;
        }

        /// <summary>
        /// What a character wears when it joins, by kind; nothing but for Max and Monica.
        /// </summary>
        public static int[] GetStartingItems(int CharacterNumber)
        {
            int[] ArrayItem = new int[KindCount];
            if (CharacterNumber == ActionCharacter.CharacterMax || CharacterNumber == ActionCharacter.CharacterMonica)
            {
                ArrayStartingItem[CharacterNumber].CopyTo(ArrayItem, 0);
            }

            return ArrayItem;
        }

        public static int[] GetPrincessItems()
        {
            int[] ArrayItem = new int[KindCount];
            ArrayPrincessItem.CopyTo(ArrayItem, 0);
            return ArrayItem;
        }
    }
}
