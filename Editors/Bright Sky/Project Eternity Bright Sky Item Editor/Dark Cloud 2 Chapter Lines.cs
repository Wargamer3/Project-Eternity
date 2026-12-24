using System.Collections.Generic;

namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// The lines of the same list in the files of the chapters, put together: the lines of a chapter among them are those of its file, in their order.
    /// </summary>
    public class DarkCloud2ChapterLines
    {
        public readonly List<DarkCloud2ChapterRange> ListRange;

        public DarkCloud2ChapterLines()
        {
            ListRange = new List<DarkCloud2ChapterRange>();
        }

        /// <summary>
        /// Adds the lines of the next chapter. One the chapter before has too goes on; one that is new comes after the line before it, and after those of the
        /// same item.
        /// </summary>
        public void AddChapter(int Chapter, List<int[]> ListLine)
        {
            int Place = 0;
            foreach (int[] ActiveLine in ListLine)
            {
                int RangeIndex = Place;
                while (RangeIndex < ListRange.Count && (ListRange[RangeIndex].LastChapter != Chapter - 1 || !ListRange[RangeIndex].HasValues(ActiveLine)))
                {
                    ++RangeIndex;
                }

                if (RangeIndex < ListRange.Count)
                {
                    ListRange[RangeIndex].LastChapter = Chapter;
                    Place = RangeIndex + 1;
                    continue;
                }

                while (Place < ListRange.Count && ListRange[Place].ArrayValue[0] == ActiveLine[0])
                {
                    ++Place;
                }

                ListRange.Insert(Place, new DarkCloud2ChapterRange(ActiveLine, Chapter));
                ++Place;
            }
        }
    }
}
