namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The stairs of a dungeon floor, and where each leads.
    public static class DungeonStairs
    {
        public enum Destinations { Outside, FloorAbove, FloorBelow }

        public const string ExitName = "Dungeon Exit";
        public const string UpName = "Dungeon Stairs Up";
        public const string DownName = "Dungeon Stairs Down";
        // The same under the open sky, where each is in a doorway.
        public const string ExitDoorwayName = "Dungeon Doorway Out";
        public const string UpDoorwayName = "Dungeon Doorway Up";
        public const string DownDoorwayName = "Dungeon Doorway Down";

        public static bool IsDoorway(string FurnitureName)
        {
            return FurnitureName == ExitDoorwayName || FurnitureName == UpDoorwayName || FurnitureName == DownDoorwayName;
        }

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
