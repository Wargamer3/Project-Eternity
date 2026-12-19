namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIInvasionTrialColumn
    {
        public readonly Card Item;
        public readonly int ItemCost;
        public int Wins;
        public int Stalemates;
        public int Deaths;
        public int DamagingTrials;

        public AIInvasionTrialColumn(Card Item, int ItemCost)
        {
            this.Item = Item;
            this.ItemCost = ItemCost;
        }
    }
}
