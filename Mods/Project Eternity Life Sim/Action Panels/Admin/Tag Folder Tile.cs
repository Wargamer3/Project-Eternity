namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A folder shown above an editor list, with the number of entries it holds and the first of them, whose preview its tile shows.
    public sealed class TagFolderTile
    {
        internal readonly string Name;
        internal readonly string FirstEntry;
        internal int EntryCount;

        internal TagFolderTile(string Name, string FirstEntry)
        {
            this.Name = Name;
            this.FirstEntry = FirstEntry;
            EntryCount = 1;
        }
    }
}
