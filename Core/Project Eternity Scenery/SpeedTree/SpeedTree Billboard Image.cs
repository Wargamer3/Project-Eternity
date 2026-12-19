namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One of the 360-degree billboard images the game draws for a tree (828656A8, 825F2108): the composite map's billboard region it shows,
    /// the alpha test value that fades it (84 drawn fully, 255 gone), and its four vertices.
    /// </summary>
    public sealed class SpeedTreeBillboardImage
    {
        public readonly int RegionIndex;
        public readonly float AlphaTest;
        public readonly SpeedTreeVertex[] ArrayVertex;

        public SpeedTreeBillboardImage(int RegionIndex, float AlphaTest)
        {
            this.RegionIndex = RegionIndex;
            this.AlphaTest = AlphaTest;
            ArrayVertex = new SpeedTreeVertex[SpeedTreeBillboardCamera.CornerCount];
        }
    }
}
