namespace ProjectEternity.Core.Graphics
{
    // A span of the binary buffer a TreeGlbWriter fills; a Target of 0 leaves it out, as for images.
    public sealed class TreeGlbBufferView
    {
        public readonly long Offset;
        public readonly long Length;
        public readonly int Target;

        public TreeGlbBufferView(long Offset, long Length, int Target)
        {
            this.Offset = Offset;
            this.Length = Length;
            this.Target = Target;
        }
    }
}
