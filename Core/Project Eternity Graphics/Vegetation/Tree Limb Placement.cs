namespace ProjectEternity.Core.Graphics
{
    // How the limbs of one Limbs node are placed: their size, how far the trunk's own limbs turn around it, and the share of their
    // leaf cards that stay.
    public sealed class TreeLimbPlacement
    {
        public readonly float Scale;
        public readonly float Turn;
        public readonly float LeafDensity;

        public TreeLimbPlacement(float Scale, float Turn, float LeafDensity)
        {
            this.Scale = Scale;
            this.Turn = Turn;
            this.LeafDensity = LeafDensity;
        }
    }
}
