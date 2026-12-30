namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // How much a spell lowers a need of each creature it reaches (LifeNeedCare).
    public sealed class SpellNeedRelief
    {
        public readonly LifeNeeds Need;
        public readonly int Amount;
        // What is left of the need at best.
        public readonly int LeastLeft;

        public SpellNeedRelief(LifeNeeds Need, int Amount, int LeastLeft)
        {
            this.Need = Need;
            this.Amount = Amount;
            this.LeastLeft = LeastLeft;
        }
    }
}
