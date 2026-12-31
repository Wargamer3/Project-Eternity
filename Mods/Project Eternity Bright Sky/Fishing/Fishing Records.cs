using System;
using System.Collections.Generic;
using System.IO;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What a save keeps of fishing (CSaveData): the points to exchange, the 64 largest catches, the largest first, and whether a Garayan was ever
    /// caught.
    /// </summary>
    public class FishingRecords
    {
        public const int MaximumPoints = 9999;
        public const int RankCount = 64;

        public readonly List<FishingRank> ListRank;

        /// <summary>
        /// mardan_garayan_caught.
        /// </summary>
        public int GarayanCount;

        /// <summary>
        /// The last fish caught, for the villagers' quests, which take it: its kind (FishKind.NoKind for none) and its size.
        /// </summary>
        public int CaughtKind;
        public int CaughtSize;
        private int _Points;

        public FishingRecords()
        {
            CaughtKind = FishKind.NoKind;
            CaughtSize = 0;
            ListRank = new List<FishingRank>();
            GarayanCount = 0;
            _Points = 0;
        }

        public int Points
        {
            get
            {
                return _Points;
            }

            set
            {
                _Points = Math.Max(0, Math.Min(MaximumPoints, value));
            }
        }

        /// <summary>
        /// A catch: its points added and its size ranked (AddFishingPoint, SetFishingRank). A full list gives up its smallest, even for a
        /// smaller one.
        /// </summary>
        public void AddCatch(int Kind, int Size, int CatchPoints)
        {
            CaughtKind = Kind;
            CaughtSize = Size;
            Points += CatchPoints;
            if (FishKind.IsGarayan(Kind))
            {
                ++GarayanCount;
            }

            if (ListRank.Count >= RankCount)
            {
                ListRank.RemoveAt(ListRank.Count - 1);
            }

            int Place = ListRank.Count;
            while (Place > 0 && ListRank[Place - 1].Size < Size)
            {
                --Place;
            }

            ListRank.Insert(Place, new FishingRank(Kind, Size));
        }

        /// <summary>
        /// GetFishingRank: null past the last catch.
        /// </summary>
        public FishingRank GetRank(int Place)
        {
            if (Place < 0 || Place >= ListRank.Count)
            {
                return null;
            }

            return ListRank[Place];
        }

        public void Clear()
        {
            Points = 0;
            GarayanCount = 0;
            ListRank.Clear();
        }

        public void Write(BinaryWriter BW)
        {
            BW.Write(Points);
            BW.Write(GarayanCount);
            BW.Write(ListRank.Count);
            foreach (FishingRank ActiveRank in ListRank)
            {
                BW.Write(ActiveRank.Kind);
                BW.Write(ActiveRank.Size);
            }
        }

        public void Read(BinaryReader BR)
        {
            ListRank.Clear();
            Points = BR.ReadInt32();
            GarayanCount = BR.ReadInt32();
            int SavedRankCount = BR.ReadInt32();
            for (int R = 0; R < SavedRankCount; ++R)
            {
                int Kind = BR.ReadInt32();
                int Size = BR.ReadInt32();
                ListRank.Add(new FishingRank(Kind, Size));
            }
        }
    }
}
