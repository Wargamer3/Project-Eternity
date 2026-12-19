namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A branch grown on another one, between the parent's sections SectionIndex and SectionIndex + 1, SectionFraction of the way.
    /// </summary>
    public sealed class SpeedTreeBranchChild
    {
        public readonly int SectionIndex;
        public readonly float SectionFraction;
        public readonly SpeedTreeBranch Branch;

        public SpeedTreeBranchChild(int SectionIndex, float SectionFraction, SpeedTreeBranch Branch)
        {
            this.SectionIndex = SectionIndex;
            this.SectionFraction = SectionFraction;
            this.Branch = Branch;
        }
    }
}
