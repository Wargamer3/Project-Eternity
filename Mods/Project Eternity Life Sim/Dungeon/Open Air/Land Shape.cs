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
        // The height the first trees grow at, and the one the palms end at.
        public readonly float LowestTree;
        public readonly float PalmEnd;
        // Over the sea, the height grass begins at and the one there is no sand from.
        public readonly float SandStart;
        public readonly float SandEnd;
        // How far up its shores the color of the sand goes, next to those of a small world.
        public readonly float ShoreScale;
        // Whether the sea is on one side of the floor itself.
        public readonly bool HasCoast;
        // Whether the floor is made of islands in the open sky.
        public readonly bool HasIslands;

        // An island whose floor is far from the sea.
        public LandShape(float Level, float RollHeight, float BankHeight, float HillHeight, float RangeHeight, float WoodShare, float LoneTreeShare)
            : this(Level, RollHeight, BankHeight, HillHeight, RangeHeight, WoodShare, LoneTreeShare, 1.6f, 0f, 0.1875f, 1.375f, 4f, false)
        {
        }

        public LandShape(float Level, float RollHeight, float BankHeight, float HillHeight, float RangeHeight, float WoodShare, float LoneTreeShare, float LowestTree, float PalmEnd, float SandStart,
            float SandEnd, float ShoreScale, bool HasCoast)
        {
            this.Level = Level;
            this.RollHeight = RollHeight;
            this.BankHeight = BankHeight;
            this.HillHeight = HillHeight;
            this.RangeHeight = RangeHeight;
            this.WoodShare = WoodShare;
            this.LoneTreeShare = LoneTreeShare;
            this.LowestTree = LowestTree;
            this.PalmEnd = PalmEnd;
            this.SandStart = SandStart;
            this.SandEnd = SandEnd;
            this.ShoreScale = ShoreScale;
            this.HasCoast = HasCoast;
        }

        // Islands this high over the sea.
        public LandShape(float Level, float RollHeight, float LoneTreeShare)
            : this(Level, RollHeight, 0f, 0f, 0f, 0f, LoneTreeShare)
        {
            HasIslands = true;
        }
    }
}
