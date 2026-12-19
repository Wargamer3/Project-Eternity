using System.Numerics;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// One section of the branch a frond follows, as the frond engine records it (0x40 bytes): position, frame, wind weights and wind matrices.
    /// </summary>
    public sealed class SpeedTreeFrondSection
    {
        public readonly Vector3 Position;
        public readonly SpeedTreeMatrix3 Matrix;
        public readonly float PrimaryWindWeight;
        public readonly float SecondaryWindWeight;
        public readonly int PrimaryWindIndex;
        public readonly int SecondaryWindIndex;

        public SpeedTreeFrondSection(SpeedTreeSection SourceSection, int PrimaryWindIndex, int SecondaryWindIndex)
        {
            Position = SourceSection.Position;
            Matrix = SourceSection.Matrix;
            PrimaryWindWeight = SourceSection.PrimaryWindWeight;
            SecondaryWindWeight = SourceSection.SecondaryWindWeight;
            this.PrimaryWindIndex = PrimaryWindIndex;
            this.SecondaryWindIndex = SecondaryWindIndex;
        }
    }
}
