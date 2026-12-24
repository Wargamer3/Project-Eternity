using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What the party has for its fishing: the bait on each rod, the records, the entries of the running contest and the aquarium's three tanks
    /// (CUserDataManager's esa, fish_record and aquarium, and CFishingTournament).
    /// </summary>
    public class DarkCloud2PartyFishing
    {
        /// <summary>
        /// The aquarium's tanks: the one of the caught fish, the one to train, where fish crowded together fight, and the one of a pair.
        /// </summary>
        public const int TankFirst = 0;
        public const int TankSecond = 1;
        public const int TankBreed = 2;
        public const int TankCount = 3;

        public const int RodBait = 0;
        public const int RodLure = 1;
        private const int RodCount = 2;

        /// <summary>
        /// The contest takes ten fish and weighs the best three; Rank is the rank of the last one.
        /// </summary>
        public const int ContestEntryLimit = 10;
        private const int ContestWeighedCount = 3;

        /// <summary>
        /// Every six hours crowded in the second tank a fish gains a point in battle and loses 5 of its health while it has more than 15.
        /// </summary>
        private const int CrowdHours = 6;
        private const int CrowdHealthLoss = 5;
        private const int CrowdLowestHealth = 15;
        public const float DayHours = 24f;

        public static readonly int[] ArrayTankSize = { 6, 4, 2 };

        public readonly PartyBagSlot[] ArrayBait;
        public readonly PartyBagSlot[][] ArrayTank;
        public readonly List<DarkCloud2FishRecord> ListRecord;
        public readonly List<DarkCloud2ContestEntry> ListContestEntry;
        public int ContestRank;
        public int ActiveTank;
        public readonly DarkCloud2Tour Tour;

        public DarkCloud2PartyFishing()
        {
            ArrayBait = CreateSlots(RodCount);
            ArrayTank = new PartyBagSlot[TankCount][];
            for (int T = 0; T < TankCount; ++T)
            {
                ArrayTank[T] = CreateSlots(ArrayTankSize[T]);
            }

            ListRecord = new List<DarkCloud2FishRecord>();
            ListContestEntry = new List<DarkCloud2ContestEntry>();
            ContestRank = 0;
            ActiveTank = TankFirst;
            Tour = new DarkCloud2Tour();
        }

        private static PartyBagSlot[] CreateSlots(int Count)
        {
            PartyBagSlot[] ArraySlot = new PartyBagSlot[Count];
            for (int S = 0; S < Count; ++S)
            {
                ArraySlot[S] = new PartyBagSlot();
            }

            return ArraySlot;
        }

        public void Save(BinaryWriter BW)
        {
            foreach (PartyBagSlot ActiveBait in ArrayBait)
            {
                ActiveBait.Save(BW);
            }

            foreach (PartyBagSlot[] ActiveTankSlots in ArrayTank)
            {
                foreach (PartyBagSlot ActiveSlot in ActiveTankSlots)
                {
                    ActiveSlot.Save(BW);
                }
            }

            BW.Write(ListRecord.Count);
            foreach (DarkCloud2FishRecord ActiveRecord in ListRecord)
            {
                BW.Write(ActiveRecord.ItemNumber);
                BW.Write(ActiveRecord.Size);
                BW.Write(ActiveRecord.PreviousSize);
                BW.Write(ActiveRecord.Weight);
                BW.Write(ActiveRecord.PreviousWeight);
                BW.Write(ActiveRecord.Count);
            }

            BW.Write(ListContestEntry.Count);
            foreach (DarkCloud2ContestEntry ActiveEntry in ListContestEntry)
            {
                BW.Write(ActiveEntry.ItemNumber);
                BW.Write(ActiveEntry.Size);
                BW.Write(ActiveEntry.Weight);
            }

            BW.Write(ContestRank);
            BW.Write(ActiveTank);
            Tour.Save(BW);
        }

        public void Load(BinaryReader BR)
        {
            foreach (PartyBagSlot ActiveBait in ArrayBait)
            {
                ActiveBait.Load(BR);
            }

            foreach (PartyBagSlot[] ActiveTankSlots in ArrayTank)
            {
                foreach (PartyBagSlot ActiveSlot in ActiveTankSlots)
                {
                    ActiveSlot.Load(BR);
                }
            }

            ListRecord.Clear();
            int RecordCount = BR.ReadInt32();
            for (int R = 0; R < RecordCount; ++R)
            {
                DarkCloud2FishRecord LoadedRecord = new DarkCloud2FishRecord(BR.ReadInt32());
                LoadedRecord.Size = BR.ReadSingle();
                LoadedRecord.PreviousSize = BR.ReadSingle();
                LoadedRecord.Weight = BR.ReadSingle();
                LoadedRecord.PreviousWeight = BR.ReadSingle();
                LoadedRecord.Count = BR.ReadInt32();
                ListRecord.Add(LoadedRecord);
            }

            ListContestEntry.Clear();
            int EntryCount = BR.ReadInt32();
            for (int E = 0; E < EntryCount; ++E)
            {
                int EntryItem = BR.ReadInt32();
                int EntrySize = BR.ReadInt32();
                ListContestEntry.Add(new DarkCloud2ContestEntry(EntryItem, EntrySize, BR.ReadInt32()));
            }

            ContestRank = BR.ReadInt32();
            ActiveTank = BR.ReadInt32();
            Tour.Load(BR);
        }

        /// <summary>
        /// ClearFatigue for the tanks.
        /// </summary>
        public void RestFish()
        {
            foreach (PartyBagSlot[] ActiveTankSlots in ArrayTank)
            {
                foreach (PartyBagSlot ActiveSlot in ActiveTankSlots)
                {
                    ActiveSlot.Fish.Rest();
                }
            }
        }

        /// <summary>
        /// GetFishRecord: the record of a fish, made with its first catch.
        /// </summary>
        public DarkCloud2FishRecord GetRecord(int ItemNumber)
        {
            foreach (DarkCloud2FishRecord ActiveRecord in ListRecord)
            {
                if (ActiveRecord.ItemNumber == ItemNumber)
                {
                    return ActiveRecord;
                }
            }

            DarkCloud2FishRecord NewRecord = new DarkCloud2FishRecord(ItemNumber);
            ListRecord.Add(NewRecord);
            return NewRecord;
        }

        /// <summary>
        /// GetActiveEsa for the item of a rod: what it carries, 0 for nothing.
        /// </summary>
        public int GetBaitItem(int RodItem)
        {
            PartyBagSlot Bait = ArrayBait[RodBait];
            if (RodItem == DarkCloud2ItemTable.ItemLureRod)
            {
                Bait = ArrayBait[RodLure];
            }

            if (Bait.IsEmpty)
            {
                return 0;
            }

            return Bait.ItemNumber;
        }

        /// <summary>
        /// SearchAqua1NotUsed: the first empty place of a tank, or null.
        /// </summary>
        public PartyBagSlot GetEmptyPlace(int Tank)
        {
            foreach (PartyBagSlot ActiveSlot in ArrayTank[Tank])
            {
                if (ActiveSlot.IsEmpty)
                {
                    return ActiveSlot;
                }
            }

            return null;
        }

        public int GetFishCount(int Tank)
        {
            int Total = 0;
            foreach (PartyBagSlot ActiveSlot in ArrayTank[Tank])
            {
                if (!ActiveSlot.IsEmpty)
                {
                    ++Total;
                }
            }

            return Total;
        }

        /// <summary>
        /// FishIntoAquarium: moves a fish into an empty place of a tank.
        /// </summary>
        public static void MoveFish(PartyBagSlot Source, PartyBagSlot Place, int Day, float Hour)
        {
            Place.Clear();
            Place.Swap(Source);
            Place.Fish.TankDay = Day;
            Place.Fish.TankHour = Hour;
        }

        /// <summary>
        /// CheckHaigouTankSex: the pair's tank takes one fish of each sex.
        /// </summary>
        public bool CanBreed(DarkCloud2Fish NewFish)
        {
            foreach (PartyBagSlot ActiveSlot in ArrayTank[TankBreed])
            {
                if (!ActiveSlot.IsEmpty && ActiveSlot.Fish.Sex == NewFish.Sex)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// RefreshParam: what the time that passed did to the fish. ElapsedUnits is in 60ths of a second of play.
        /// </summary>
        public void RefreshTanks(int ElapsedUnits, int Day, float Hour, Random FishRandom)
        {
            foreach (PartyBagSlot[] ActiveTankSlots in ArrayTank)
            {
                foreach (PartyBagSlot ActiveSlot in ActiveTankSlots)
                {
                    ActiveSlot.Fish.Timer = Math.Max(0, ActiveSlot.Fish.Timer - ElapsedUnits);
                }
            }

            bool IsCrowded = GetFishCount(TankSecond) > 1;
            foreach (PartyBagSlot ActiveSlot in ArrayTank[TankSecond])
            {
                if (ActiveSlot.IsEmpty)
                {
                    continue;
                }

                DarkCloud2Fish CrowdedFish = ActiveSlot.Fish;
                int HoursInTank = (int)((Day - CrowdedFish.TankDay) * DayHours + Hour - CrowdedFish.TankHour);
                bool IsTired = false;
                while (IsCrowded && HoursInTank >= CrowdHours)
                {
                    if (CrowdedFish.Health > CrowdLowestHealth)
                    {
                        ++CrowdedFish.ArrayStat[(int)DarkCloud2Fish.Stats.Battle];
                        CrowdedFish.AddHealth(-CrowdHealthLoss);
                        CrowdedFish.LimitStats(FishRandom);
                    }

                    HoursInTank -= CrowdHours;
                    IsTired = true;
                }

                if (IsTired)
                {
                    CrowdedFish.TankDay = Day;
                    CrowdedFish.TankHour = Hour;
                    if (Hour - HoursInTank < 0f)
                    {
                        --CrowdedFish.TankDay;
                    }
                }
            }
        }

        /// <summary>
        /// CheckElectricFish: the place in the first tank of a fish the electric worm changed, or null.
        /// </summary>
        public PartyBagSlot GetElectricFish()
        {
            foreach (PartyBagSlot ActiveSlot in ArrayTank[TankFirst])
            {
                if (!ActiveSlot.IsEmpty && ActiveSlot.Fish.HasFlag(DarkCloud2Fish.FlagElectric))
                {
                    return ActiveSlot;
                }
            }

            return null;
        }

        /// <summary>
        /// CalcTopWeight: what the three heaviest fish of the contest weigh together.
        /// </summary>
        public int GetContestWeight()
        {
            ListContestEntry.Sort(CompareEntries);
            int Total = 0;
            for (int E = 0; E < Math.Min(ContestWeighedCount, ListContestEntry.Count); ++E)
            {
                Total += ListContestEntry[E].Weight;
            }

            return Total;
        }

        private static int CompareEntries(DarkCloud2ContestEntry First, DarkCloud2ContestEntry Second)
        {
            return Second.Weight.CompareTo(First.Weight);
        }
    }
}
