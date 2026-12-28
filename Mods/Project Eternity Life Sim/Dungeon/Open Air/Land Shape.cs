namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the land of an open dungeon floor is like: how its ground rolls, what closes it, and what people see past that. Every height is in meters.
    public sealed class LandShape
    {
        // How high its ground lies, over the bottom of the world's sea.
        public readonly float Level;
        // How much the ground people walk on rises and falls.
        public readonly float RollHeight;
        // The banks that close it, on average.
        public readonly float BankHeight;
        public readonly float HillHeight;
        public readonly float RangeHeight;
        // Out of the places where a tree can grow, how many have one: in the woods past the banks, and where people walk.
        public readonly float WoodShare;
        public readonly float LoneTreeShare;

        public LandShape(float Level, float RollHeight, float BankHeight, float HillHeight, float RangeHeight, float WoodShare, float LoneTreeShare)
        {
            this.Level = Level;
            this.RollHeight = RollHeight;
            this.BankHeight = BankHeight;
            this.HillHeight = HillHeight;
            this.RangeHeight = RangeHeight;
            this.WoodShare = WoodShare;
            this.LoneTreeShare = LoneTreeShare;
        }
    }
}
