namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The stairs of a dungeon floor, and where each leads.
    public static class DungeonStairs
    {
        public enum Destinations { Outside, FloorAbove, FloorBelow }

        public const string ExitName = "Dungeon Exit";
        public const string UpName = "Dungeon Stairs Up";
        public const string DownName = "Dungeon Stairs Down";

        // The piece of furniture people take to get there.
        public static string GetFurnitureName(Destinations Destination)
        {
            switch (Destination)
            {
                case Destinations.FloorAbove:
                    return UpName;

                case Destinations.FloorBelow:
                    return DownName;

                default:
                    return ExitName;
            }
        }
    }
}
