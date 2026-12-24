namespace ProjectEternity.Editors.BrightSkyItemEditor
{
    /// <summary>
    /// A line that the files of several chapters in a row share: an item a shop sells, or an item and its prices. Its first value is the item.
    /// </summary>
    public class DarkCloud2ChapterRange
    {
        public readonly int[] ArrayValue;
        public readonly int FirstChapter;
        public int LastChapter;

        public DarkCloud2ChapterRange(int[] ArrayValue, int Chapter)
        {
            this.ArrayValue = ArrayValue;
            FirstChapter = Chapter;
            LastChapter = Chapter;
        }

        public bool HasValues(int[] ArrayOtherValue)
        {
            for (int V = 0; V < ArrayValue.Length; ++V)
            {
                if (ArrayValue[V] != ArrayOtherValue[V])
                {
                    return false;
                }
            }

            return true;
        }
    }
}
