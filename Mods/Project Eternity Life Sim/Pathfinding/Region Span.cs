namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A span of walkable ground and the cell it stands over.
    public readonly struct RegionSpan
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Span;

        public RegionSpan(int X, int Y, int Span)
        {
            this.X = X;
            this.Y = Y;
            this.Span = Span;
        }
    }
}
