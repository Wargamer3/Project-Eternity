namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A border tree SetDummyTree places around a Dark Cloud 2 floor: o00 in the ring touching the floor, o01 in the ring outside it.
    /// Its cell can lie outside the grid, by up to two cells.
    /// </summary>
    public class GridFloorTree
    {
        public const string InnerTreePart = "o00";
        public const string OuterTreePart = "o01";

        public readonly int Column;
        public readonly int Row;
        public readonly bool IsInner;

        public GridFloorTree(int Column, int Row, bool IsInner)
        {
            this.Column = Column;
            this.Row = Row;
            this.IsInner = IsInner;
        }
    }
}
