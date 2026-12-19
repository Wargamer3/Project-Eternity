namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// Something the career opens for the garage and the craft select, as the original's player profile keeps it (SetUnlocks, 0x82cc89b0 in
    /// default.xex): a place in a list of the content. The category is an upgrade category of the customization file, such as Wings, or Paint Sets,
    /// Emblem Sets or Classes; the index is the place in that category's list, from 0. A paint belongs to the paint set its PaintSet field names,
    /// an emblem set and a class are their places in the customization file's emblem sets and the ship select file's classes.
    /// </summary>
    public class RacingCareerUnlock
    {
        public const string ClassesCategory = "Classes";
        public const string PaintSetsCategory = "Paint Sets";
        public const string EmblemSetsCategory = "Emblem Sets";

        public readonly string Category;
        public readonly int Index;

        public RacingCareerUnlock(string Category, int Index)
        {
            this.Category = Category;
            this.Index = Index;
        }
    }
}
