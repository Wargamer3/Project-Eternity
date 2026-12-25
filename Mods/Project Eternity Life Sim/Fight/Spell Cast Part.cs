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

        public SpellCastPart(int Rank, string SpentSpellPath, bool LeavesOutGestures)
        {
            this.Rank = Rank;
            this.SpentSpellPath = SpentSpellPath;
            this.LeavesOutGestures = LeavesOutGestures;
        }
    }
}
