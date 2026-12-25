namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What a room of a drawn floor is like.
    public sealed class DungeonDrawnRoom
    {
        const char FolderSeparator = '/';

        // What it is built like.
        public readonly DungeonTheme Theme;
        // What stands in it and who lives there. Null for one that is chosen for its use when the floor is built.
        public readonly DungeonRoomKind Kind;

        public DungeonDrawnRoom(DungeonTheme Theme, DungeonRoomKind Kind)
        {
            this.Theme = Theme;
            this.Kind = Kind;
        }

        // The one that was saved with this name: a theme, or the path of a kind of room, which starts with its theme. A kind whose file is gone leaves the theme.
        public static DungeonDrawnRoom GetNamedRoom(string Name)
        {
            DungeonTheme NamedTheme = DungeonTheme.GetNamedTheme(Name.Split(FolderSeparator)[0]);
            return new DungeonDrawnRoom(NamedTheme, NamedTheme.GetNamedRoomKind(Name));
        }

        // For a room that is kept: that of the kind it was already kept as, or a new one.
        public string GetOfferedName()
        {
            if (Kind != null && Kind.Drawing != null)
            {
                return Kind.Name;
            }

            int Number = 1;
            while (Theme.GetNamedRoomKind(Theme.Name + FolderSeparator + Theme.Name + " Room " + Number) != null)
            {
                Number++;
            }

            return Theme.Name + " Room " + Number;
        }

        public string GetName()
        {
            if (Kind == null)
            {
                return Theme.Name;
            }

            return Kind.RelativePath;
        }
    }
}
