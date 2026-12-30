namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How a spell is cast as part of another action, as one its user channels through a blow: at a set rank, from the slot of a spell its user holds, or from none.
    public sealed class SpellCastPart
    {
        public readonly int Rank;
        // The spell whose slot the cast spends, which can be another one that it replaces. Empty when it spends nothing.
        public readonly string SpentSpellPath;
        // Cast without its gestures, it gives those who watch no opening.
        public readonly bool LeavesOutGestures;
        // The result its target has without rolling its save, as one the blow that carries the spell already hit.
        public bool HasGivenDegree;
        public StrikeDegree GivenDegree;
        // The circumstance penalty of its target to the save against it.
        public int SavePenalty;
        // The rank of the slot spent, when it isn't that of the cast, as for a spell that duplicates a weaker one. 0 for the same.
        public int SpentRank;
        // The spellcasting the cast belongs to, for a spell that duplicates one from another. Empty for the one that has the spell.
        public string SourceName;

        public SpellCastPart(int Rank, string SpentSpellPath, bool LeavesOutGestures)
        {
            this.Rank = Rank;
            this.SpentSpellPath = SpentSpellPath;
            this.LeavesOutGestures = LeavesOutGestures;
            SourceName = string.Empty;
        }

        public int GetSpentRank()
        {
            if (SpentRank > 0)
            {
                return SpentRank;
            }

            return Rank;
        }
    }
}
