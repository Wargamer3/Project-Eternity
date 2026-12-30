namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a trait or a feat makes its owner grow to for good, and how much farther it reaches then.
    public sealed class PassiveGrowth
    {
        public readonly CharacterAncestry.CharacterSizes Size;
        private readonly int ReachFeet;
        // The same for a creature that is Tiny without it.
        private readonly int TinyReachFeet;

        public PassiveGrowth(CharacterAncestry.CharacterSizes Size, int ReachFeet, int TinyReachFeet)
        {
            this.Size = Size;
            this.ReachFeet = ReachFeet;
            this.TinyReachFeet = TinyReachFeet;
        }

        public int GetReachFeet(CharacterAncestry.CharacterSizes OwnSize)
        {
            if (OwnSize == CharacterAncestry.CharacterSizes.Tiny)
            {
                return TinyReachFeet;
            }

            return ReachFeet;
        }
    }
}
