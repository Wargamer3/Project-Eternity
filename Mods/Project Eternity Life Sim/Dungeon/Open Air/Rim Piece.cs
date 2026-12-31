namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Something left near the rim of an island, by its name in the build catalog.
    public sealed class RimPiece
    {
        public readonly string Name;
        // How many cells a side of the ground it takes has.
        public readonly int Cells;
        // How many cells its middle lies inside the rim.
        public readonly float LeastInside;
        public readonly float MostInside;
        // How many of them a floor has at most.
        public readonly int Count;
        // Whether it stands along the rim, its front toward the open sky. The others are turned any way.
        public readonly bool FacesSky;

        public RimPiece(string Name, int Cells, float LeastInside, float MostInside, int Count, bool FacesSky)
        {
            this.Name = Name;
            this.Cells = Cells;
            this.LeastInside = LeastInside;
            this.MostInside = MostInside;
            this.Count = Count;
            this.FacesSky = FacesSky;
        }
    }
}
