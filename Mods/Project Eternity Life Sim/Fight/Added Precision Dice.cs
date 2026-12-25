namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Precision dice a Strike deals on top of its usual ones, of which only the best count.
    public sealed class AddedPrecisionDice
    {
        public readonly int DiceCount;
        public readonly int DiceFaces;
        // Only a Strike that already deals precision damage has them, as for a sneak attack that found a weak point.
        public readonly bool NeedsPrecisionDice;

        public AddedPrecisionDice(int DiceCount, int DiceFaces, bool NeedsPrecisionDice)
        {
            this.DiceCount = DiceCount;
            this.DiceFaces = DiceFaces;
            this.NeedsPrecisionDice = NeedsPrecisionDice;
        }
    }
}
