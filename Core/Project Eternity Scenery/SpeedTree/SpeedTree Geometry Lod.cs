using System.Collections.Generic;

namespace ProjectEternity.Core.Scenery
{
    /// <summary>
    /// The strips of one level of detail of a CIndexedGeometry: each strip's start and length in the level's index list.
    /// Finish (82885B40) only gathers these into the arrays the renderer reads, with the level's triangle count; a strip starting past the indices gets no pointer.
    /// </summary>
    public sealed class SpeedTreeGeometryLod
    {
        private const int StripTriangleOffset = 2;

        public readonly List<int> ListStripStart;
        public readonly List<int> ListStripLength;
        public readonly List<int> ListStripIndex;

        public SpeedTreeGeometryLod()
        {
            ListStripStart = new List<int>();
            ListStripLength = new List<int>();
            ListStripIndex = new List<int>();
        }

        /// <summary>
        /// The triangles the level's strips draw, as Finish counts them: two less than each strip's length, for strips longer than two.
        /// </summary>
        public int GetTriangleCount()
        {
            int TriangleCount = 0;
            foreach (int StripLength in ListStripLength)
            {
                if (StripLength > StripTriangleOffset)
                {
                    TriangleCount += StripLength - StripTriangleOffset;
                }
            }

            return TriangleCount;
        }
    }
}
