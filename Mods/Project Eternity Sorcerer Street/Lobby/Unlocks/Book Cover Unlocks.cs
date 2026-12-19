using System.Collections.Generic;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class BookCoverUnlocks
    {
        public const string BookCoverType = "BookCover";

        private static readonly object LockObject = new object();
        private static readonly Dictionary<string, ItemUnlockConditions> DicUnlockConditionsByBookCover = new Dictionary<string, ItemUnlockConditions>();

        public static void ReadUnlockHeader(string BookModel, Dictionary<string, string> DicHeaderValue)
        {
            lock (LockObject)
            {
                DicUnlockConditionsByBookCover[BookModel] = new ItemUnlockConditions(DicHeaderValue);
            }
        }

        public static bool IsBookCoverUnlocked(string BookModel, Player CoverOwner)
        {
            ItemUnlockConditions CoverUnlockConditions;
            lock (LockObject)
            {
                if (!DicUnlockConditionsByBookCover.TryGetValue(BookModel, out CoverUnlockConditions))
                {
                    return true;
                }
            }

            return SorcererStreetUnlockConditionsEvaluator.IsValid(CoverUnlockConditions, CoverOwner);
        }

        public static List<BookCovers.Cover> GetUnlockedBookCovers(Player CoverOwner)
        {
            List<BookCovers.Cover> ListUnlockedCover = new List<BookCovers.Cover>();
            foreach (BookCovers.Cover AvailableCover in BookCovers.Available)
            {
                if (IsBookCoverUnlocked(AvailableCover.Model, CoverOwner))
                {
                    ListUnlockedCover.Add(AvailableCover);
                }
            }

            return ListUnlockedCover;
        }
    }
}
