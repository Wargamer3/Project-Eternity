namespace ProjectEternity.Core.Graphics
{
    // A cell of a TreePointGrid along its three axes.
    public struct TreeGridCell
    {
        public readonly int X;
        public readonly int Y;
        public readonly int Z;

        public TreeGridCell(int X, int Y, int Z)
        {
            this.X = X;
            this.Y = Y;
            this.Z = Z;
        }
    }
}
