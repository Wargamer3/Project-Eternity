namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The slots a source gives every day for one spell list, such as the slots any wizard spell can use or the ones only curriculum spells can.
    // An empty list name means any spell. The slots at the highest rank follow the highest rank the source's other slots reach, as a divine font does.
    public sealed class SpellSlotPool
    {
        public readonly string SourceName;
        public readonly string SpellListName;
        public readonly int[] ArrayCountByRank;
        public int HighestRankCount;

        public SpellSlotPool(string SourceName, string SpellListName, int RankCount)
        {
            this.SourceName = SourceName;
            this.SpellListName = SpellListName;
            ArrayCountByRank = new int[RankCount];
        }

        public bool HasSameSlots(SpellSlotPool OtherPool)
        {
            if (HighestRankCount != OtherPool.HighestRankCount)
            {
                return false;
            }

            for (int R = 0; R < ArrayCountByRank.Length; ++R)
            {
                if (ArrayCountByRank[R] != OtherPool.ArrayCountByRank[R])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
