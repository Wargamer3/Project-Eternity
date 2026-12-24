using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the title's extras look for in a save without going on with it: the party's bag with its aquarium, and the flags of the story. The values are read in
    /// the order the screen writes them.
    /// </summary>
    public class BrightSky2SavedParty
    {
        private readonly PartyBag Bag;
        private readonly Dictionary<int, int> DicFlagByNumber;

        public BrightSky2SavedParty(byte[] ArrayGameData)
        {
            Bag = new PartyBag();
            DicFlagByNumber = new Dictionary<int, int>();
            BinaryReader BR = new BinaryReader(new MemoryStream(ArrayGameData));

            // The time played, the options, the clock, the place whether it is the map of the dungeon and where the party stands.
            BR.ReadDouble();
            new DarkCloud2Options().Load(BR);
            new WorldClock().Load(BR);
            BR.ReadInt32();
            BR.ReadInt32();
            BR.ReadString();
            BR.ReadInt32();
            BR.ReadBoolean();
            BR.ReadInt32();
            BrightSky2SaveData.ReadPosition(BR);
            BR.ReadSingle();
            BrightSky2SaveData.ReadPosition(BR);
            BrightSky2SaveData.ReadPosition(BR);
            BR.ReadInt32();

            Bag.Load(BR);
            int MemberCount = BR.ReadInt32();
            for (int M = 0; M < MemberCount; ++M)
            {
                BR.ReadInt32();
                BrightSky2SaveData.SkipMember(BR);
            }

            // The progress of the story and whether the party is locked, then who is in it.
            BR.ReadInt32();
            BR.ReadBoolean();
            BrightSky2SaveData.ReadNumbers(BR, new List<int>());
            BrightSky2SaveData.ReadValues(BR, DicFlagByNumber);
        }

        /// <summary>
        /// The parties of all the saves.
        /// </summary>
        public static List<BrightSky2SavedParty> ReadAll(BrightSky2SaveFile[] ArrayFile)
        {
            List<BrightSky2SavedParty> ListParty = new List<BrightSky2SavedParty>();
            foreach (BrightSky2SaveFile ActiveFile in ArrayFile)
            {
                if (ActiveFile.IsPresent)
                {
                    ListParty.Add(new BrightSky2SavedParty(BrightSky2SaveFile.ReadGameData(ActiveFile.Slot)));
                }
            }

            return ListParty;
        }

        private bool HasFlag(int FlagNumber)
        {
            int Flag;
            return DicFlagByNumber.TryGetValue(FlagNumber, out Flag) && Flag != 0;
        }

        /// <summary>
        /// The title's Free Race opens with a save that knows the races of the Finny Frenzy.
        /// </summary>
        public static bool IsRaceKnown(List<BrightSky2SavedParty> ListParty)
        {
            foreach (BrightSky2SavedParty ActiveParty in ListParty)
            {
                if (ActiveParty.HasFlag(DarkCloud2Tour.RaceFlag))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// CheckOmake: whether a save finished the seventh chapter, with the clothes such saves have found added to ListFoundItem.
        /// </summary>
        public static bool FindClothes(List<BrightSky2SavedParty> ListParty, List<int> ListFoundItem)
        {
            bool HasLateSave = false;
            foreach (BrightSky2SavedParty ActiveParty in ListParty)
            {
                if (!ActiveParty.HasFlag(PalmBrinksRoom.SeventhChapterEndFlag))
                {
                    continue;
                }

                HasLateSave = true;
                foreach (int FoundItem in ActiveParty.Bag.ListFoundClothes)
                {
                    if (!ListFoundItem.Contains(FoundItem))
                    {
                        ListFoundItem.Add(FoundItem);
                    }
                }
            }

            return HasLateSave;
        }

        /// <summary>
        /// SetModeMenuDrawItemBoard(4): the fish of the aquarium's first tank, then those of the bag.
        /// </summary>
        public List<PartyBagSlot> GetFish(DarkCloud2ItemTable ItemTable)
        {
            List<PartyBagSlot> ListFish = new List<PartyBagSlot>();
            foreach (PartyBagSlot ActiveSlot in Bag.Fishing.ArrayTank[DarkCloud2PartyFishing.TankFirst])
            {
                if (!ActiveSlot.IsEmpty)
                {
                    ListFish.Add(ActiveSlot);
                }
            }

            foreach (PartyBagSlot ActiveSlot in Bag.ArraySlot)
            {
                if (!ActiveSlot.IsEmpty && ItemTable.GetInfo(ActiveSlot.ItemNumber).Type == DarkCloud2ItemInfo.TypeFish)
                {
                    ListFish.Add(ActiveSlot);
                }
            }

            return ListFish;
        }
    }
}
