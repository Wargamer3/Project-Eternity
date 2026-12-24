using System;
using System.Collections.Generic;
using ProjectEternity.Editors.BrightSkyControls;
using ProjectEternity.GameScreens.BrightSkyScreen;

namespace ProjectEternity.Editors.BrightSkyDungeonEditor
{
    /// <summary>
    /// The names of what the rules of the villages only hold as numbers.
    /// </summary>
    public class VillageNames
    {
        public static readonly string[] ArrayVillageName = { "Sindain", "Balance Valley", "Veniccio", "Heim Rada", "Moon Flower Palace" };

        private const int OtherType = 99;

        /// <summary>
        /// A part, or none of them.
        /// </summary>
        public readonly NamedNumberConverter Part;

        /// <summary>
        /// A house, or any of them.
        /// </summary>
        public readonly NamedNumberConverter House;
        public readonly NamedNumberConverter PartType;
        public readonly NamedNumberConverter Resident;
        public readonly NamedNumberConverter HousePaint;
        public readonly NamedNumberConverter WishPaint;
        public readonly NamedNumberConverter Corner;
        public readonly NamedNumberConverter Village;
        public readonly NamedNumberConverter EveryVillage;
        public readonly NamedNumberConverter PaintPlace;

        public VillageNames(List<VillagePartEntry> ListPart, DarkCloud2Townspeople Townspeople, List<VillageResident> ListResident)
        {
            SortedDictionary<int, string> DicPart = new SortedDictionary<int, string>();
            SortedDictionary<int, string> DicHouse = new SortedDictionary<int, string>();
            DicPart.Add(0, "None");
            DicHouse.Add(0, "Any house");
            foreach (VillagePartEntry ActivePart in ListPart)
            {
                DicPart.Add(ActivePart.Number, ActivePart.Name);
                if (ActivePart.IsHouse)
                {
                    DicHouse.Add(ActivePart.Number, ActivePart.Name);
                }
            }

            SortedDictionary<int, string> DicResident = new SortedDictionary<int, string>();
            DicResident.Add(VillageRule.AnyResident, "Not needed");
            DicResident.Add(VillageRule.Anyone, "Anyone");
            foreach (VillageResident ActiveResident in ListResident)
            {
                DicResident.Add(ActiveResident.Number, Townspeople.GetName(ActiveResident.Number));
            }

            Part = CreateConverter(DicPart);
            House = CreateConverter(DicHouse);
            Resident = CreateConverter(DicResident);
            PartType = new NamedNumberConverter(new int[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, OtherType },
                new string[] { "None", "House", "Tree", "Chimney", "Lamp", "Shed or well", "Torch", "Gate", "Fence", "Block", "Stairs", "Other" });
            HousePaint = new NamedNumberConverter(new int[] { -1, 0, 1, 2, 3, 4, 5, 6, 7, 8 },
                new string[] { "Not needed", "Red", "Blue", "Yellow", "Green", "Orange", "Purple", "Pink", "Black", "Not blue, green or purple" });
            WishPaint = new NamedNumberConverter(new int[] { 0, 1, 2, 3, 4, 5, 6, 7 },
                new string[] { "Red", "Blue", "Yellow", "Green", "Orange", "Purple", "Pink", "Black" });
            Corner = new NamedNumberConverter(new int[] { 0, 1, 2, 3 }, new string[] { "North west", "North east", "South west", "South east" });
            PaintPlace = new NamedNumberConverter(new int[] { 0, 1 }, new string[] { "First colour", "Second colour, or the only one" });
            Village = new NamedNumberConverter(new int[] { 0, 1, 2, 3, 4 }, ArrayVillageName);
            string[] ArrayEveryName = new string[ArrayVillageName.Length + 1];
            ArrayEveryName[0] = "Every village";
            Array.Copy(ArrayVillageName, 0, ArrayEveryName, 1, ArrayVillageName.Length);
            EveryVillage = new NamedNumberConverter(new int[] { VillageWish.EveryVillage, 0, 1, 2, 3, 4 }, ArrayEveryName);
        }

        private static NamedNumberConverter CreateConverter(SortedDictionary<int, string> DicName)
        {
            return new NamedNumberConverter(new List<int>(DicName.Keys).ToArray(), new List<string>(DicName.Values).ToArray());
        }
    }
}
