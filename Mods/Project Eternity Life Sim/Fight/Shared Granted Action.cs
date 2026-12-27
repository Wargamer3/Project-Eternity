namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The uses of an action a spell grants to every creature it affects, counted for all of them together.
    public sealed class SharedGrantedAction
    {
        // Out of a fight, no round limits its uses.
        public const int NoRound = -1;

        private readonly int MaximumUses;
        private readonly bool OncePerRound;
        public int UseCount;
        private int LastUseRound;

        public SharedGrantedAction(int MaximumUses, bool OncePerRound)
        {
            this.MaximumUses = MaximumUses;
            this.OncePerRound = OncePerRound;
            LastUseRound = NoRound;
        }

        public bool CanUse(int Round)
        {
            return !IsOver() && (!OncePerRound || Round == NoRound || LastUseRound != Round);
        }

        public void Use(int Round)
        {
            UseCount++;
            LastUseRound = Round;
        }

        public bool IsOver()
        {
            return MaximumUses > 0 && UseCount >= MaximumUses;
        }
    }
}
