namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The part of the index list one level of detail of a tree part draws (the mesh element the game fills, its +0xE0 to +0xEC):
    /// the first index, the triangle count, and the lowest and highest vertex the triangles use.
    /// </summary>
    public sealed class SpeedTreeDrawRange
    {
        public int FirstIndex;
        public int TriangleCount;
        public uint MinVertex;
        public uint MaxVertex;
    }
}
