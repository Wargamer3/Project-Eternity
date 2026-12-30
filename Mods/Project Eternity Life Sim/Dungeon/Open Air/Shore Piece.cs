namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something that the sea leaves along a shore, by its name in the build catalog.
    public sealed class ShorePiece
    {
        public readonly string Name;
        // How many cells a side of the ground it takes has.
        public readonly int Cells;
        // How far from the edge of the water it lies, in meters: under 0 in the sea.
        public readonly float LeastInland;
        public readonly float MostInland;
        // How many of them a floor has at most.
        public readonly int Count;

        public ShorePiece(string Name, int Cells, float LeastInland, float MostInland, int Count)
        {
            this.Name = Name;
            this.Cells = Cells;
            this.LeastInland = LeastInland;
            this.MostInland = MostInland;
            this.Count = Count;
        }
    }
}
