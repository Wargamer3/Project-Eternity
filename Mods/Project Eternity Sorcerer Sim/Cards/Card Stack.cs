namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// The copies of one card in a pile.
    /// </summary>
    public sealed class CardStack
    {
        public readonly string CardType;
        // Relative to the folder of its card type, without its extension.
        public readonly string CardPath;
        public int CopyCount;

        public CardStack(string CardType, string CardPath, int CopyCount)
        {
            this.CardType = CardType;
            this.CardPath = CardPath;
            this.CopyCount = CopyCount;
        }
    }
}
