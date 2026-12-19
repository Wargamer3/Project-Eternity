using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// A branch grown as a frond instead of a tube (SpeedTreeRT's 0x23c-byte frond record): the sections it follows,
    /// its length along them, the width and texture of its blades and their angle,
    /// then the rank that orders it for the levels of detail, its first vertex and how many vertices go across it.
    /// </summary>
    public sealed class SpeedTreeFrond
    {
        public readonly int ReservedSectionCount;
        public readonly List<SpeedTreeFrondSection> ListSection;
        public float Length;
        public float Width;
        public int TextureIndex;
        public float Angle;
        public float RadiusScaledLength;
        public float LodKey;
        public int FirstVertexIndex;
        public int ProfileVertexCount;

        public SpeedTreeFrond(int ReservedSectionCount)
        {
            this.ReservedSectionCount = ReservedSectionCount;
            ListSection = new List<SpeedTreeFrondSection>();
        }
    }
}
