namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// Two leaves of a level of detail that the next level may merge into one: a leaf and the closest free leaf after it.
    /// </summary>
    public sealed class SpeedTreeLeafPair
    {
        public readonly SpeedTreeLeaf FirstLeaf;
        public readonly SpeedTreeLeaf SecondLeaf;

        public SpeedTreeLeafPair(SpeedTreeLeaf FirstLeaf, SpeedTreeLeaf SecondLeaf)
        {
            this.FirstLeaf = FirstLeaf;
            this.SecondLeaf = SecondLeaf;
        }
    }
}
